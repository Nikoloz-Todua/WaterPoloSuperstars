"""Bake Athlete 002's pose correctives from matched Unity Studio samples."""
import csv
import json
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from RefineAthleteLowerBody import smooth, weights_for_body
from RefineBalancedAthlete import ART, ROOT, export


EVIDENCE = ROOT / "docs/Evidence/Milestone33A4B"
OUTPUT = ART / "Studio Pilot"
REFLECTION = np.diag([-1., 1., 1., 1.])


def rows(file):
    with (EVIDENCE / file).open(newline="") as source:
        return list(csv.DictReader(source))


def sample_key(row):
    return row["move"], int(row["phase"])


def load_poses(names, shapes):
    matrices, weights, rotations = {}, {}, {}
    for row in rows("Before-skin-matrices.csv"):
        name = row["bone"]
        if name not in names:
            continue
        frame = matrices.setdefault(sample_key(row), np.repeat(np.eye(4)[None], len(names), axis=0))
        matrix = np.eye(4)
        matrix[:3] = [[float(row[f"m{i}{j}"]) for j in range(4)] for i in range(3)]
        frame[names.index(name)] = REFLECTION @ matrix @ REFLECTION
    for row in rows("Before-shape-weights.csv"):
        name = row["shape"].rsplit(".", 1)[-1]
        if name in shapes:
            weights.setdefault(sample_key(row), np.zeros(len(shapes)))[shapes.index(name)] = float(row["weight"]) * .01
    for row in rows("Before-joint-rotations.csv"):
        rotations.setdefault(row["joint"], {})[sample_key(row)] = [float(row[c]) for c in "xyzw"]
    return matrices, weights, rotations


def cross_quaternion(a, b):
    return np.column_stack((a[:, 0] * b[:, 0] - np.sum(a[:, 1:] * b[:, 1:], axis=1),
                            a[:, 0:1] * b[:, 1:] + b[:, 0:1] * a[:, 1:] + np.cross(a[:, 1:], b[:, 1:])))


def dual_skin(points, matrix, weights):
    real = np.array([tuple(Matrix(m).to_quaternion().normalized()) for m in matrix])
    dual = .5 * cross_quaternion(np.column_stack((np.zeros(len(matrix)), matrix[:, :3, 3])), real)
    signs = np.where(real[weights.argmax(axis=1)] @ real.T < 0., -1., 1.)
    real_blend, dual_blend = (weights * signs) @ real, (weights * signs) @ dual
    norm = np.linalg.norm(real_blend, axis=1, keepdims=True)
    real_blend /= norm
    dual_blend /= norm
    axis = real_blend[:, 1:]
    rotated = points + 2. * np.cross(axis, np.cross(axis, points) + real_blend[:, :1] * points)
    return rotated + 2. * cross_quaternion(dual_blend, real_blend * [1., -1., -1., -1.])[:, 1:]


def shoulder_fit(points, weights, names, side, sign):
    x, depth, z = points.T
    x *= sign
    patch = (smooth(.068, .141, x) * (1. - smooth(.39, .47, x)) *
             smooth(1.16, 1.31, z) * (1. - smooth(1.58, 1.65, z)))
    arm, clavicle, chest = [names.index(n) for n in (f"upperarm_{side}", f"clavicle_{side}", "spine_03")]
    target = weights.copy()
    # Anchor the medial pec and lat while letting the lateral cap carry rotation.
    pec = (1. - smooth(-.06, .045, depth)) * (1. - smooth(.207, .275, x))
    lat = smooth(.025, .132, depth) * (1. - smooth(.200, .268, x))
    transfer = target[:, arm] * (.82 * pec + .49 * lat)
    target[:, arm] -= transfer
    target[:, chest] += transfer
    cap = smooth(.194, .258, x) * smooth(1.385, 1.498, z) * (1. - smooth(1.57, 1.64, z))
    transfer = target[:, chest] * .48 * cap
    target[:, chest] -= transfer
    target[:, arm] += transfer
    transfer = target[:, clavicle] * .38 * cap
    target[:, clavicle] -= transfer
    target[:, arm] += transfer
    # Retain roundness on the shoulder cap. The axillary fold needs local compression.
    return patch, target, .17 + .77 * cap


def hip_fit(points, weights, names, side, sign):
    x, depth, z = points.T
    x *= sign
    patch = (smooth(.009, .083, x) * (1. - smooth(.237, .288, x)) *
             smooth(.68, .784, z) * (1. - smooth(.97, 1.047, z)))
    pelvis, femur = [names.index(n) for n in ("pelvis", f"thigh_{side}")]
    rear = smooth(.01, .137, depth)
    medial = 1. - smooth(.038, .119, x)
    transition = .914 - .016 * rear - .056 * medial
    thigh = (1. - smooth(transition - .109, transition + .109, z))
    target = weights.copy()
    movable = target[:, pelvis] + target[:, femur]
    target[:, femur] = movable * thigh
    target[:, pelvis] = movable - target[:, femur]
    # The anterior crease can compress. Give the rear more volume support.
    return patch, target, .27 + .55 * rear


def smooth_edges(surface, edge_a, edge_b, edge_length, patch, extent):
    original = surface.copy()
    degree = np.bincount(edge_a, minlength=len(surface)) + np.bincount(edge_b, minlength=len(surface))
    for _ in range(11):
        edge = surface[edge_b] - surface[edge_a]
        length = np.linalg.norm(edge, axis=1)
        bounded = np.clip(length, .76 * edge_length, 1.29 * edge_length)
        adjustment = edge * ((length - bounded) / np.maximum(length, 1e-8))[:, None]
        total = np.column_stack([np.bincount(edge_a, weights=adjustment[:, axis], minlength=len(surface)) -
                                 np.bincount(edge_b, weights=adjustment[:, axis], minlength=len(surface))
                                 for axis in range(3)])
        surface += total * (.58 * patch / np.maximum(1, degree))[:, None]
    surface[~extent] = original[~extent]
    return surface


def angle(a, b):
    return np.degrees(2. * np.arccos(np.clip(np.abs(a @ b.T), 0., 1.)))


def response(rotation, centers, neutral, threshold):
    # Dot range is cheaper to reproduce in the player than acos per channel.
    start = np.cos(np.radians(threshold[0] / 2.))
    full = np.cos(np.radians(threshold[1] / 2.))
    gate = 1. - smooth(full, start, np.abs(rotation @ neutral))
    shape = smooth(np.cos(np.radians(56. / 2.)), np.cos(np.radians(12. / 2.)), np.abs(rotation @ centers.T))
    return shape * (gate / np.maximum(1., shape.sum(axis=1)))[:, None]


def limit_offset_gradient(offsets, edge_a, edge_b, edge_lengths, influence, limit):
    """Keep neighboring bind deltas continuous across short tessellation edges."""
    degree = np.bincount(edge_a, minlength=len(offsets)) + np.bincount(edge_b, minlength=len(offsets))
    for _ in range(20):
        diff = offsets[edge_b] - offsets[edge_a]
        lengths = np.linalg.norm(diff, axis=1)
        excess = np.maximum(0., 1. - edge_lengths * limit / np.maximum(lengths, 1e-8))
        adjustment = diff * excess[:, None]
        total = np.column_stack([np.bincount(edge_a, weights=adjustment[:, axis], minlength=len(offsets)) -
                                 np.bincount(edge_b, weights=adjustment[:, axis], minlength=len(offsets))
                                 for axis in range(3)])
        offsets += total * (.51 * influence / np.maximum(1, degree))[:, None]


def triangle_areas(points, faces):
    a, b, c = points[faces].transpose(1, 0, 2)
    return np.linalg.norm(np.cross(b - a, c - a), axis=1)


def limit_hip_distortion(authored, ids, faces, points, current_poses, response, edge_a, edge_b):
    bind_area = triangle_areas(points, faces)
    good = bind_area > 1e-8
    faces, bind_area = faces[good], bind_area[good]
    degree = np.maximum(1, np.bincount(edge_a, minlength=len(points)) + np.bincount(edge_b, minlength=len(points)))
    for _ in range(6):
        penalty = np.zeros(authored.shape[:2])
        for (current, skin), basis in zip(current_poses, response):
            offset = np.einsum("s,svd->vd", basis, authored[:, ids])
            displaced = current.copy()
            displaced[ids] += np.einsum("vij,vj->vi", skin, offset)
            before = triangle_areas(current, faces) / bind_area
            after = triangle_areas(displaced, faces) / bind_area
            compressed = np.minimum(.40, before - .013) - after
            stretched = after - np.maximum(1.91, before + .042)
            excess = np.maximum(0., np.maximum(compressed * 5.2, stretched * .75))
            if not np.any(excess > .01):
                continue
            local = np.zeros(len(points))
            np.maximum.at(local, faces.ravel(), np.repeat(excess, 3))
            neighbor = np.bincount(edge_a, weights=local[edge_b], minlength=len(points))
            neighbor += np.bincount(edge_b, weights=local[edge_a], minlength=len(points))
            local = np.maximum(local, .68 * neighbor / degree)
            penalty = np.maximum(penalty, basis[:, None] * local[None, :])
        authored *= (1. - np.clip(penalty, 0., .56))[:, :, None]


def solve_patch(points, source_weights, names, mesh_edges, mesh_faces, old_delta, poses, measured, side, sign, shoulder):
    prefix = "Deltoid" if shoulder else "HipFlex"
    uses = ("Swimming", "Sprint", "Block", "Goalkeeper", "Shoot", "Pass") if shoulder else ("Sitting", "Eggbeater", "Possession", "Block", "Goalkeeper")
    joint = ("Left" if side == "l" else "Right") + ("UpperArm" if shoulder else "UpperLeg")
    rotations = measured[joint]
    neutral = np.asarray(rotations["Standing", 9])
    keys = [key for key in rotations if key[0] in uses and key[1] % 2 == 0]
    sampled = np.asarray([rotations[k] for k in keys])
    threshold = (25., 59.) if shoulder else (32., 57.)
    focus = [i for i, key in enumerate(keys) if key[0] in uses[:2] and angle(sampled[i], neutral) > threshold[1]]
    selected = [focus[0]]
    for _ in range(5 if shoulder else 3):
        distance = angle(sampled[focus], sampled[selected]).min(axis=1)
        if distance.max() < 21.:
            break
        selected.append(focus[int(distance.argmax())])
    centers = sampled[selected]
    fit = shoulder_fit if shoulder else hip_fit
    patch, target_weights, volume = fit(points.copy(), source_weights, names, side, sign)
    edge_a, edge_b = mesh_edges.T
    edge_length = np.linalg.norm(points[edge_a] - points[edge_b], axis=1)
    good_edges = (patch[edge_a] + patch[edge_b] > .002) & (edge_length > .0001)
    extent = patch > .001
    ids = np.flatnonzero(extent)
    p, sw, tw = points[ids], source_weights[ids], target_weights[ids]
    output = []
    metrics = []
    current_poses = []
    for key in keys:
        matrix, old_weights = poses[0][key], poses[1][key]
        blend = np.einsum("vb,bij->vij", source_weights, matrix[:, :3])
        original = np.einsum("vij,vj->vi", blend[:, :, :3], points) + blend[:, :, 3]
        current_delta = np.einsum("s,svd->vd", old_weights, old_delta)
        current = original + np.einsum("vij,vj->vi", blend[:, :, :3], current_delta)
        if not shoulder:
            current_poses.append((current, blend[ids, :, :3]))
        adjusted = np.einsum("vb,bij->vij", tw, matrix[:, :3])
        linear = np.einsum("vij,vj->vi", adjusted[:, :, :3], p) + adjusted[:, :, 3]
        dual = dual_skin(p, matrix, tw)
        target = current.copy()
        target[ids] += (linear + (dual - linear) * volume[ids, None] - current[ids]) * patch[ids, None]
        target = smooth_edges(target, edge_a[good_edges], edge_b[good_edges], edge_length[good_edges], patch, extent)
        difference = target[ids] - current[ids]
        inverse = np.linalg.pinv(blend[ids, :, :3], rcond=.23)
        offset = np.einsum("vij,vj->vi", inverse, difference)
        cap = .065 if shoulder else .058
        offset *= np.minimum(1., cap / np.maximum(1e-8, np.linalg.norm(offset, axis=1)))[:, None]
        output.append(offset)
        metrics.append(float(np.linalg.norm(difference, axis=1).max()))

    basis = response(sampled, centers, neutral, threshold)
    importance = np.asarray([1. if key[0] in uses[:2] else .47 for key in keys])
    regularized = basis.T * importance
    coefficients = np.linalg.solve(regularized @ basis + .18 * np.eye(len(centers)),
                                   regularized @ np.asarray(output).reshape(len(keys), -1))
    authored = np.zeros((len(centers), len(points), 3))
    authored[:, ids] = coefficients.reshape(len(centers), len(ids), 3)
    authored *= np.minimum(1., .078 / np.maximum(1e-8, np.linalg.norm(authored, axis=2)))[:, :, None]
    for offset in authored:
        offset *= .83 if shoulder else .59
        limit_offset_gradient(offset, edge_a[good_edges], edge_b[good_edges], edge_length[good_edges],
                              np.minimum(1., patch * 4.), .52 if shoulder else .39)
    if not shoulder:
        faces = mesh_faces[np.any(patch[mesh_faces] > .02, axis=1)]
        limit_hip_distortion(authored, ids, faces, points, current_poses, basis, edge_a[good_edges], edge_b[good_edges])
        for offset in authored:
            limit_offset_gradient(offset, edge_a[good_edges], edge_b[good_edges], edge_length[good_edges],
                                  np.minimum(1., patch * 4.), .36)
    channels = [{"shape": f"{prefix}_{side.upper()}_{i+1}",
                 "center": dict(zip("xyzw", map(float, centers[i])))} for i in range(len(centers))]
    group = {"joint": joint, "neutral": dict(zip("xyzw", map(float, neutral))),
             "neutralStart": float(threshold[0]), "neutralEnd": float(threshold[1]), "channels": channels}
    summary = {"joint": joint, "affectedVertices": len(ids), "targetPoses": [keys[i] for i in selected],
               "maximumTargetDisplacementMeters": max(metrics)}
    return group, authored, summary


def author():
    body = bpy.data.objects["AthleteBody"]
    rig = body.parent
    points = np.array([tuple(v.co) for v in body.data.vertices])
    edges = np.array([tuple(e.vertices) for e in body.data.edges])
    body.data.calc_loop_triangles()
    faces = np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    names, weights = weights_for_body(body)
    existing = list(body.data.shape_keys.key_blocks)[1:]
    delta = np.array([[tuple(p.co) for p in s.data] for s in existing]) - points
    matrices, old_shapes, rotations = load_poses(names, [s.name for s in existing])
    groups, summaries = [], []
    for shoulder in (True, False):
        for side, sign in (("l", 1.), ("r", -1.)):
            group, offsets, summary = solve_patch(points, weights, names, edges, faces, delta, (matrices, old_shapes),
                                                   rotations, side, sign, shoulder)
            groups.append(group)
            summaries.append(summary)
            for channel, values in zip(group["channels"], offsets):
                key = body.shape_key_add(name=channel["shape"], from_mix=False)
                key.value = 0.
                for i in np.flatnonzero(np.linalg.norm(values, axis=1) > .0001):
                    key.data[i].co += Vector(values[i])
    assert np.array_equal(points, np.array([tuple(v.co) for v in body.data.vertices]))
    assert np.array_equal(weights, weights_for_body(body)[1])
    assert np.array_equal(delta, np.array([[tuple(p.co) for p in s.data] for s in existing]) - points)
    export(OUTPUT / "StudioAthleteDynamic.fbx", [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(bpy.data.filepath).with_name("NextGenerationPilot_33A4B.blend")), compress=True)
    (Path(__file__).parent / "Athlete002DynamicCorrectives.json").write_text(json.dumps({"groups": groups}, indent=2) + "\n")
    (EVIDENCE / "Anatomy-fit.json").write_text(json.dumps(summaries, indent=2) + "\n")
    print(json.dumps(summaries))


if __name__ == "__main__":
    author()
