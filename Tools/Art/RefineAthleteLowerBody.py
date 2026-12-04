"""Build a localized 002 skinning variant from NextGenerationPilot_33A3B.blend.

Run with Blender's Python. The pose table comes from AthleteLowerBodyVerification.Before.
The Unity model and editable result have separate paths from the approved source.
"""
import argparse
from collections import Counter
import csv
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from RefineBalancedAthlete import ART, ATHLETE, ROOT, SOURCE, export
from BuildIntegratedPilot import dual_transform

EVIDENCE = ROOT / "docs/Evidence/Milestone33A4"
OUTPUT = ART / "Studio Pilot"


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0., 1.)
    return t * t * (3. - 2. * t)


def weights_for_body(body):
    names = [g.name for g in body.vertex_groups]
    weights = np.zeros((len(body.data.vertices), len(names)), dtype=np.float32)
    for vertex in body.data.vertices:
        for group in vertex.groups:
            weights[vertex.index, group.group] = group.weight
    return names, weights


def pose_table(path, names):
    poses = {}
    # Studio FBX stores Blender height in mesh-local Z and reflects X.
    reflection = np.diag([-1., 1., 1., 1.])
    with path.open(newline="") as file:
        for row in csv.DictReader(file):
            if int(row["phase"]) % 3 != 0 or row["move"] in ("Shoot", "Pass", "Receive", "Fake", "Steal"):
                continue
            key = row["move"], int(row["phase"])
            if row["bone"] not in names:
                continue
            transforms = poses.setdefault(key, np.repeat(np.eye(4)[None, :, :], len(names), axis=0))
            matrix = np.eye(4)
            for i in range(3):
                for j in range(4):
                    matrix[i, j] = float(row[f"m{i}{j}"])
            transforms[names.index(row["bone"])] = reflection @ matrix @ reflection
    return poses


def hip_weights(points, weights, names, anchors, hip_width, hip_center, rear_drop, knee_width):
    x, y, z = points.T
    result = weights.copy()
    # Keep the central pelvic sling, let the upper lateral thigh follow the
    # femur, and transition across the rear crease lower than the front.
    inward = 1. - smooth(.016, .135, abs(x))
    rear = smooth(-.035, .122, y)
    transition = hip_center - rear_drop * rear - .066 * inward
    thigh_total = 1. - smooth(transition - hip_width, transition + hip_width, z)
    across_saddle = smooth(.80, .85, z)
    left = (x >= 0) * (1. - across_saddle) + smooth(-.046, .046, x) * across_saddle
    leg_bones = [names.index(f"{bone}_{side}") for side in ("l", "r")
                 for bone in ("thigh", "calf", "foot", "ball")]
    retained = result[:, leg_bones].sum(axis=1) + result[:, names.index("pelvis")]
    if np.any(retained > 1.0001):
        raise ValueError("Source weights are not normalized.")
    lower = (z < 1.04) & (retained > .96)
    for index in leg_bones:
        result[lower, index] = 0.
    for side, lateral in (("l", left), ("r", 1. - left)):
        hip, knee, ankle = [anchors[f"{bone}_{side}"] for bone in ("thigh", "calf", "foot")]
        axis = (ankle - hip) / np.linalg.norm(ankle - hip)
        along = (points - knee) @ axis
        shin = smooth(-knee_width, knee_width, along)
        leg = thigh_total * lateral * retained
        result[lower, names.index("thigh_" + side)] = (leg * (1. - shin))[lower]
        result[lower, names.index("calf_" + side)] = (leg * shin)[lower]
    result[lower, names.index("pelvis")] = ((1. - thigh_total) * retained)[lower]
    # Keep the existing ankle, toe and lower calf shape. Blend into it below
    # the knee and back into the unchanged waist above the fitted hip.
    influence = smooth(.33, .42, z) * (1. - smooth(1.008, 1.04, z)) * lower
    result = weights + (result - weights) * influence[:, None]
    result[result < .002] = 0.
    # The blend boundary can introduce more than Unity's four skin influences.
    keep = np.argsort(result, axis=1)[:, -4:]
    normalized = np.zeros_like(result)
    np.put_along_axis(normalized, keep, np.take_along_axis(result, keep, axis=1), axis=1)
    normalized /= normalized.sum(axis=1, keepdims=True)
    normalized[influence <= 0.] = weights[influence <= 0.]
    return normalized, influence > 0.


def seated_offsets(points, chosen, names, pose_names, frame):
    transforms = {name: Matrix(entry) for name, entry in zip(pose_names, frame)}
    offsets = []
    for side, sign in (("l", 1.), ("r", -1.)):
        delta = np.zeros_like(points)
        x, y, z = points.T
        # Keep the waist, knee and opposite leg fixed. Fade the corrective
        # across the medial saddle and the transitions into unmixed skin.
        region = (smooth(.014, .097, x * sign) * (1. - smooth(.221, .289, abs(x))) *
                  smooth(.685, .795, z) * (1. - smooth(.951, 1.025, z)))
        for i in np.flatnonzero(region > .001):
            weights = [(names[g], float(chosen[i, g])) for g in np.flatnonzero(chosen[i])]
            if not weights or any(name not in transforms for name, _ in weights):
                continue
            point = Vector(points[i])
            linear = sum((transforms[name] * weight for name, weight in weights), Matrix(((0.,) * 4,) * 4))
            target = dual_transform(point, weights, transforms)
            correction = linear.to_3x3().inverted_safe() @ (target - linear @ point)
            if correction.length > .055:
                correction = correction.normalized() * .055
            delta[i] = np.array(correction) * region[i]
        offsets.append(delta)
    return offsets


def audit(body):
    variant = SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A4.blend"
    with bpy.data.libraries.load(str(variant)) as (source, target):
        target.objects = ["AthleteBody", "WaterPoloCap", "CapNumber"]
    def mesh_signature(obj):
        data = obj.data
        return ([tuple(v.co) for v in data.vertices], [tuple(p.vertices) for p in data.polygons],
                [[tuple(item.uv) for item in layer.data] for layer in data.uv_layers])
    def skeleton(obj):
        return [(bone.name, tuple(bone.head_local), tuple(bone.tail_local), tuple(map(tuple, bone.matrix_local)))
                for bone in obj.parent.data.bones]
    def legacy_shapes(obj):
        return {shape.name: [tuple(p.co) for p in shape.data] for shape in obj.data.shape_keys.key_blocks
                if not shape.name.startswith("Hip_")}
    copying = target.objects[0]
    positions, faces, uvs = mesh_signature(body)
    next_positions, next_faces, next_uvs = mesh_signature(copying)
    face_edges = Counter(tuple(sorted((a, b))) for poly in faces for a, b in zip(poly, poly[1:] + poly[:1]))
    hip_edges = [fan for (a, b), fan in face_edges.items()
                 if all(abs(positions[i][0]) < .27 and .66 < positions[i][2] < 1.05 for i in (a, b))]
    report = {
        "bodyVertices": len(positions), "identicalBindPositions": positions == next_positions,
        "identicalPolygons": faces == next_faces, "identicalUVs": uvs == next_uvs,
        "identicalBoneBindFrames": skeleton(body) == skeleton(copying), "boneCount": len(skeleton(body)),
        "identicalExistingShapes": legacy_shapes(body) == legacy_shapes(copying),
        "identicalCapAndNumberMeshes": all(mesh_signature(bpy.data.objects[name]) == mesh_signature(copy)
                                           for name, copy in zip(("WaterPoloCap", "CapNumber"), target.objects[1:])),
        "hipRegionInternalEdges": len(hip_edges), "hipEdgeFans": dict(Counter(hip_edges)),
    }
    if any(report[key] is False for key in report if key.startswith("identical")):
        raise ValueError("A preserved bind surface or rig property changed.")
    (EVIDENCE / "Lower-body-source-audit.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))


def main():
    args = argparse.ArgumentParser()
    args.add_argument("--write", action="store_true")
    args.add_argument("--audit", action="store_true")
    args.add_argument("--parameters", nargs=4, type=float, metavar=("HIP_WIDTH", "HIP_HEIGHT", "REAR_DROP", "KNEE_WIDTH"))
    options = args.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    body = bpy.data.objects["AthleteBody"]
    if options.audit:
        audit(body)
        return
    rig = body.parent
    points = np.array([tuple(v.co) for v in body.data.vertices], dtype=np.float32)
    names, original = weights_for_body(body)
    anchors = {bone.name: np.array(tuple(body.matrix_world.inverted() @ rig.matrix_world @ bone.head_local))
               for bone in rig.data.bones}
    body.data.calc_loop_triangles()
    triangles = np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    centers = points[triangles].mean(axis=1)
    hip = (np.abs(centers[:, 0]) < .285) & (centers[:, 2] > .66) & (centers[:, 2] < 1.04)
    knee = (np.abs(centers[:, 0]) < .285) & (centers[:, 2] > .38) & (centers[:, 2] < .66)
    triangles = triangles[hip | knee]
    hip = hip[hip | knee]
    used, indices = np.unique(triangles, return_inverse=True)
    triangles = indices.reshape(-1, 3)
    pose_names = [name for name in names if name.startswith(("thigh", "calf", "foot", "ball", "pelvis", "spine"))]
    pose_indices = [names.index(name) for name in pose_names]
    poses = pose_table(EVIDENCE / "Before-skin-matrices.csv", pose_names)
    transforms = np.array(list(poses.values()), dtype=np.float32)
    xyz1 = np.column_stack([points[used], np.ones(len(used), dtype=np.float32)])
    transformed = np.einsum("pbjk,vk->pbvj", transforms[:, :, :3, :], xyz1, optimize=True)

    def area(vertices):
        faces = vertices[..., triangles, :]
        return np.linalg.norm(np.cross(faces[..., 1, :] - faces[..., 0, :], faces[..., 2, :] - faces[..., 0, :]), axis=-1)

    bind_areas = area(points[used])
    relevant = bind_areas > 1e-8
    hip &= relevant
    knee = ~hip & relevant

    def score(weights):
        skin = np.einsum("pbvj,vb->pvj", transformed, weights[used][:, pose_indices], optimize=True)
        ratios = area(skin) / np.maximum(bind_areas, 1e-8)
        return skin, ratios

    baseline_skin, baseline_ratios = score(original)
    poses_by_move = {move: [i for i, key in enumerate(poses) if key[0] == move] for move, _ in poses}

    def results(ratios):
        return {move: {
            "hipTrianglesAbove2xPeak": int((ratios[ids][:, hip] > 2.).sum(axis=1).max()),
            "hipTrianglesBelow035xPeak": int((ratios[ids][:, hip] < .35).sum(axis=1).max()),
            "hipMaxAreaRatio": round(float(ratios[ids][:, hip].max()), 3),
            "kneeTrianglesAbove2xPeak": int((ratios[ids][:, knee] > 2.).sum(axis=1).max()),
        } for move, ids in poses_by_move.items()}

    def evaluate(tuning):
        weights, changed = hip_weights(points, original, names, anchors, *tuning)
        skin, ratios = score(weights)
        stand_delta = np.linalg.norm(skin[poses_by_move["Standing"]] - baseline_skin[poses_by_move["Standing"]], axis=-1)
        hip_ratios = ratios[:, hip]
        knee_ratios = ratios[:, knee]
        cost = (np.maximum(hip_ratios - 1.70, 0.).mean() + .55 * np.maximum(.52 - hip_ratios, 0.).mean() +
                .65 * np.maximum(knee_ratios - 1.60, 0.).mean() + .50 * np.maximum(.43 - knee_ratios, 0.).mean() +
                4. * stand_delta.mean() + .35 * stand_delta.max())
        return cost, weights, changed, ratios, float(stand_delta.max())

    choices = [options.parameters] if options.parameters else [
        (width, height, rear, knee_width)
        for width in (.115, .145, .175)
        for height in (.865, .89, .915)
        for rear in (.025, .050)
        for knee_width in (.064, .092)
    ]
    best = min(((evaluate(tuning), tuning) for tuning in choices), key=lambda entry: entry[0][0])
    (cost, chosen, affected, ratios, standing_delta), tuning = best
    offsets = seated_offsets(points, chosen, names, pose_names, poses["Sitting", 9])
    seat = poses_by_move["Sitting"]
    best_seated = None
    for strength in (0., .35, .65, .90):
        shifted = xyz1.copy()
        shifted[:, :3] += (offsets[0][used] + offsets[1][used]) * strength
        joint_skin = np.einsum("pbjk,vk->pbvj", transforms[seat, :, :3, :], shifted, optimize=True)
        skin = np.einsum("pbvj,vb->pvj", joint_skin, chosen[used][:, pose_indices], optimize=True)
        samples = (area(skin) / np.maximum(bind_areas, 1e-8))[:, hip]
        objective = np.mean(np.maximum(.49-samples, 0.)) + .85 * np.mean(np.maximum(samples-1.87, 0.))
        if best_seated is None or objective < best_seated[0]:
            best_seated = objective, strength, samples
    _, seat_strength, seat_stats = best_seated
    report = {"tuning": tuning, "score": float(cost), "maxStandingDisplacementMeters": standing_delta,
              "changedVertices": int(np.sum(np.max(np.abs(chosen - original), axis=1) > 1e-5)),
              "baselineModel": results(baseline_ratios), "candidateModel": results(ratios),
              "originalHadCrossLegBelow800mm": int((((original[:, names.index("thigh_l")] > .02) & (points[:, 0] < -.035) |
                  (original[:, names.index("thigh_r")] > .02) & (points[:, 0] > .035)) & (points[:, 2] < .80)).sum()),
              "boneCenters": {n: anchors[n].tolist() for n in ("pelvis", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r")},
              "seated": {"strength": seat_strength, "hipTrianglesBelow035xPeak": int((seat_stats < .35).sum(axis=1).max()),
                         "hipTrianglesAbove2xPeak": int((seat_stats > 2.).sum(axis=1).max())}}
    print(json.dumps(report, indent=2))
    if not options.write:
        return
    for vertex in body.data.vertices:
        i = vertex.index
        if not affected[i]:
            continue
        for group in tuple(vertex.groups):
            body.vertex_groups[group.group].remove([i])
        for group in np.flatnonzero(chosen[i]):
            body.vertex_groups[int(group)].add([i], float(chosen[i, group]), "REPLACE")
    body.data.update()
    body.modifiers[0].use_deform_preserve_volume = False
    if seat_strength > 0.:
        for suffix, delta in zip(("L", "R"), offsets):
            shape = body.shape_key_add(name="Hip_" + suffix + "_Seated", from_mix=False)
            shape.value = 0.
            for i in np.flatnonzero(np.any(delta != 0., axis=1)):
                shape.data[i].co += Vector(delta[i] * seat_strength)
    export(OUTPUT / "StudioAthleteLowerBody.fbx", [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A4.blend"), compress=True)
    (EVIDENCE / "Lower-body-weight-fit.json").write_text(json.dumps(report, indent=2) + "\n")


if __name__ == "__main__":
    main()
