"""Fit the production hip residuals from AthleteDeepHipVerification.Before.

Open the current production Blend in Blender background mode and pass -- --write
to update its two hip keys and the existing FBX. Without that flag, report the
fit and the diagnostic alternatives without saving either asset.
"""

import csv
import gzip
import json
from pathlib import Path
import sys

import bpy
from mathutils import Matrix
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from FitAthleteArticulation import REFLECTION, blended_frame, constrain_area, fair_ridges, transform
from RefineAthleteDynamicAnatomy import hip_fit, limit_offset_gradient, smooth, triangle_areas, weights_for_body
from RefineBalancedAthlete import ROOT, export

SOURCE = ROOT / "SourceAssets/Athletes/WPS_Athlete_002/Blender/NextGenerationPilot_33A4C.blend"
FBX = ROOT / "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/StudioAthleteArticulation.fbx"
CALIBRATION = ROOT / "Temp/Wps33A5A"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A5A"
SHAPES = ("Articulation_LeftUpperLeg_5", "Articulation_RightUpperLeg_5")
ONSET, FULL = 52., 90.


def read_calibration(names, keys):
    bone_indices = {bone: i for i, bone in enumerate(names)}
    shape_indices = {name: i for i, name in enumerate(keys)}
    matrices, values = {}, {}
    with gzip.open(CALIBRATION / "Before-skin-matrices.csv.gz", "rt", newline="") as file:
        for r in csv.DictReader(file):
            bone = bone_indices.get(r["bone"])
            if bone is None:
                continue
            pose = r["move"], int(r["phase"])
            matrix = np.eye(4)
            matrix[:3] = [[float(r[f"m{a}{b}"]) for b in range(4)] for a in range(3)]
            matrices.setdefault(pose, np.repeat(np.eye(4)[None], len(names), axis=0))[bone] = REFLECTION @ matrix @ REFLECTION
    with gzip.open(CALIBRATION / "Before-shape-weights.csv.gz", "rt", newline="") as file:
        for r in csv.DictReader(file):
            shape = shape_indices.get(r["shape"].rsplit(".", 1)[-1])
            if shape is not None:
                values.setdefault((r["move"], int(r["phase"])), np.zeros(len(keys)))[shape] = float(r["weight"]) / 100.
    with (EVIDENCE / "Before-pose-samples.csv").open(newline="") as file:
        angles = {(r["pose"], int(r["frame"])): np.array([float(r["left_deg"]), float(r["right_deg"])])
                  for r in csv.DictReader(file)}
    return matrices, values, angles


def quaternion_product(a, b):
    return np.concatenate(((a[..., :1] * b[..., :1] - np.sum(a[..., 1:] * b[..., 1:], axis=-1, keepdims=True)),
                           a[..., :1] * b[..., 1:] + b[..., :1] * a[..., 1:] +
                           np.cross(a[..., 1:], b[..., 1:])), axis=-1)


def dual_quaternion_skin(matrices, weights, points):
    rotation = np.array([tuple(Matrix(matrix).to_quaternion().normalized()) for matrix in matrices])
    translation = np.column_stack((np.zeros(len(matrices)), matrices[:, :3, 3]))
    dual = .5 * quaternion_product(translation, rotation)
    reference = rotation[weights.argmax(axis=1)]
    aligned = np.where(reference @ rotation.T < 0., -weights, weights)
    real_part, dual_part = aligned @ rotation, aligned @ dual
    norm = np.linalg.norm(real_part, axis=1, keepdims=True)
    real_part /= norm
    dual_part /= norm
    conjugate = real_part * np.array([1., -1., -1., -1.])
    rotated = quaternion_product(quaternion_product(real_part, np.column_stack((np.zeros(len(points)), points))), conjugate)
    return rotated[:, 1:] + 2. * quaternion_product(dual_part, conjugate)[:, 1:]


def region_guide(points, side):
    lateral, depth, height = points.T
    lateral = lateral * (1. if side == 0 else -1.)
    return (smooth(.015, .064, lateral) * (1. - smooth(.219, .264, lateral)) *
            smooth(.735, .836, height) * (1. - smooth(.973, 1.032, height)) *
            (.88 + .12 * smooth(-.14, .07, depth)))


def summarize_surface(surface, faces, bind_area):
    ratios = triangle_areas(surface, faces) / bind_area
    return int((ratios < .35).sum()), int((ratios > 2.).sum())


def fit(points, normals, weights, names, offsets, faces, edges, matrices, values, angles):
    guides = np.array([region_guide(points, side) for side in range(2)])
    support = guides.max(axis=0)
    ids = np.flatnonzero(support > .002)
    ea, eb = edges.T
    lengths = np.linalg.norm(points[ea] - points[eb], axis=1)
    useful = ((support[ea] + support[eb]) > .003) & (lengths > .0002)
    ea, eb, lengths = ea[useful], eb[useful], lengths[useful]
    reference_faces = faces[np.any(support[faces] > .16, axis=1)]
    bind_area = np.maximum(1e-8, triangle_areas(points, reference_faces))
    alternate_weights = weights.copy()
    for side, name in enumerate(("l", "r")):
        _, alternative, _ = hip_fit(points.copy(), weights, names, name, 1. if side == 0 else -1.)
        alternate_weights += .45 * guides[side, :, None] * (alternative - weights)
    selected = [k for k, a in angles.items() if k[1] % (5 if k[0] == "Sweep" else 3) == 0 and a.max() > 56.]
    basis, reference, targets, comparisons = [], [], [], []
    reference_names = ("Sitting", "Eggbeater", "Possession", "Receive", "Pass", "Shoot", "Sweep")
    for index, (name, phase) in enumerate(selected):
        key = name, phase
        bone_matrices = matrices[key]
        linear = blended_frame(bone_matrices, weights)
        posed_rest = points + np.einsum("s,svd->vd", values[key], offsets)
        baseline = transform(linear, posed_rest)
        dqs = dual_quaternion_skin(bone_matrices, weights, posed_rest)
        trial_weights = transform(blended_frame(bone_matrices, alternate_weights), posed_rest)

        volume = dqs - baseline
        posed_normal = np.einsum("vij,vj->vi", linear[:, :, :3], normals)
        posed_normal /= np.maximum(1e-8, np.linalg.norm(posed_normal, axis=1, keepdims=True))
        outward = np.einsum("vi,vi->v", volume, posed_normal)
        # Add localized support along the skin normal. Use the volume-preserving diagnostic
        # to direct the displacement, but cap its tangential pull around the garment edge.
        support_depth = (.009 + .57 * np.clip(outward, 0., .030)) * support
        tangent = volume - outward[:, None] * posed_normal
        tangent *= np.minimum(1., .035 / np.maximum(1e-8, np.linalg.norm(tangent, axis=1)))[:, None]
        target = baseline + support_depth[:, None] * posed_normal + (.19 * support)[:, None] * tangent
        target = fair_ridges(target, points, support * .65, ea, eb, lengths)
        basis.append(smooth(ONSET, FULL, angles[key]))
        reference.append((baseline, linear[ids, :, :3], name, phase))
        targets.append(target)
        if name in reference_names:
            comparisons.append((index, name, summarize_surface(baseline, reference_faces, bind_area),
                                summarize_surface(trial_weights, reference_faces, bind_area),
                                summarize_surface(dqs, reference_faces, bind_area)))

    basis = np.asarray(basis)
    authored = np.zeros((2, len(points), 3))
    for side, guide in enumerate(guides):
        columns = np.where(guide[ids] > .002)[0]
        normal = np.zeros((len(columns), 3, 3))
        rhs = np.zeros((len(columns), 3))
        for i, (baseline, matrix, _, _) in enumerate(reference):
            amount = basis[i, side]
            if amount <= 0.:
                continue
            frame = matrix[columns] * amount
            transpose = frame.transpose(0, 2, 1)
            normal += transpose @ frame
            rhs += np.einsum("vij,vj->vi", transpose, (targets[i] - baseline)[ids[columns]])
        authored[side, ids[columns]] = np.linalg.solve(normal + .23 * np.eye(3), rhs[..., None])[..., 0]
    constrain_area(authored, basis, reference, ids, reference_faces, bind_area, support, shoulder=False)
    for side, guide in enumerate(guides):
        limit_offset_gradient(authored[side], ea, eb, lengths, guide, .65)
        authored[side] *= smooth(.002, .16, guide)[:, None]
        length = np.linalg.norm(authored[side], axis=1)
        authored[side] *= np.minimum(1., .037 / np.maximum(1e-8, length))[:, None]

    audit = {"onset_degrees": ONSET, "full_degrees": FULL, "fit_samples": len(selected), "selected_regions": {}}
    _, depth, height = points.T
    front_crease = np.exp(-((height - .846) / .048) ** 2 - ((depth + .083) / .051) ** 2)
    rear_crease = np.exp(-((height - .888) / .060) ** 2 - ((depth - .087) / .060) ** 2)
    side_thigh = np.exp(-((height - .873) / .069) ** 2 - ((depth + .027) / .097) ** 2)
    for side, guide in enumerate(guides):
        sign = 1. if side == 0 else -1.
        front = guide * front_crease
        rear = guide * rear_crease
        pad = np.column_stack((sign * guide * side_thigh * .004,
                               -.031 * front + .005 * rear,
                               .018 * front + .009 * rear))
        authored[side] = .20 * authored[side] + pad
        limit_offset_gradient(authored[side], ea, eb, lengths, guide, .47)
        authored[side] *= smooth(.002, .14, guide)[:, None]
    for name in reference_names:
        rows = []
        for i, pose, baseline_stress, weights_stress, dqs_stress in comparisons:
            if pose != name:
                continue
            baseline, linear, _, _ = reference[i]
            result = baseline.copy()
            result[ids] += np.einsum("vij,vj->vi", linear, np.einsum("s,svj->vj", basis[i], authored[:, ids]))
            rows.append((baseline_stress, weights_stress, dqs_stress, summarize_surface(result, reference_faces, bind_area)))
        array = np.asarray(rows)
        if len(rows):
            audit["selected_regions"][name] = dict(zip(("baseline", "weights_trial", "dq_diagnostic", "fitted"),
                                                      array.max(axis=0).tolist()))
    audit["max_bind_delta_mm"] = (1000. * np.linalg.norm(authored, axis=2).max(axis=1)).round(2).tolist()
    audit["changed_vertices"] = (np.linalg.norm(authored, axis=2) > .00002).sum(axis=1).tolist()
    return authored, audit


def run():
    if Path(bpy.data.filepath).resolve() != SOURCE.resolve():
        raise ValueError("Open the production 33A.4C Blend first.")
    body = bpy.data.objects["AthleteBody"]
    points = np.array([tuple(v.co) for v in body.data.vertices])
    normals = np.array([tuple(v.normal) for v in body.data.vertices])
    edges = np.asarray([tuple(e.vertices) for e in body.data.edges])
    body.data.calc_loop_triangles()
    faces = np.asarray([tuple(t.vertices) for t in body.data.loop_triangles])
    names, weights = weights_for_body(body)
    old = [key for key in list(body.data.shape_keys.key_blocks)[1:] if key.name not in SHAPES]
    offsets = np.asarray([[tuple(v.co) for v in key.data] for key in old]) - points
    matrices, values, angles = read_calibration(names, [key.name for key in old])
    authored, audit = fit(points, normals, weights, names, offsets, faces, edges, matrices, values, angles)
    print(json.dumps(audit, indent=2))
    if "--" not in sys.argv or "--write" not in sys.argv[sys.argv.index("--") + 1:]:
        return
    for i, name in enumerate(SHAPES):
        shape = body.data.shape_keys.key_blocks.get(name)
        if shape is None:
            shape = body.shape_key_add(name=name, from_mix=False)
        coordinates = points + authored[i]
        shape.data.foreach_set("co", coordinates.ravel())
        shape.value = 0.
    assert np.array_equal(points, np.asarray([tuple(v.co) for v in body.data.vertices]))
    assert np.array_equal(weights, weights_for_body(body)[1])
    assert np.array_equal(offsets, np.asarray([[tuple(v.co) for v in key.data] for key in old]) - points)
    export(FBX, [body.parent, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)
    (EVIDENCE / "fit-analysis.json").write_text(json.dumps(audit, indent=2) + "\n")


if __name__ == "__main__":
    run()
