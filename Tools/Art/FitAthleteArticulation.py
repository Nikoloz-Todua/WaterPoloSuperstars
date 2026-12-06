"""Fit Athlete 002's shoulder and hip surface to measured Unity joint poses.

Run in Blender 5.2 with NextGenerationPilot_33A4B.blend open. Only the
separate 33A.4C source, FBX and corrective profile are written.
"""
import csv
import gzip
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from RefineAthleteDynamicAnatomy import angle, limit_offset_gradient, shoulder_fit, smooth, triangle_areas, weights_for_body
from RefineBalancedAthlete import ART, ROOT, export
from BuildIntegratedPilot import dual_transform


EVIDENCE = ROOT / "docs/Evidence/Milestone33A4C"
FOLDER = ART / "Studio Pilot"
REFLECTION = np.diag([-1., 1., 1., 1.])
SHOULDER_MOTIONS = {"Swimming", "Sprint", "Shoot", "Pass", "Possession", "Block", "Goalkeeper", "Receive"}
HIP_MOTIONS = {"Sitting", "Eggbeater", "Shoot", "Pass", "Possession", "Block", "Goalkeeper", "Jump"}


def read_rows(name):
    path = EVIDENCE / name
    reader = gzip.open(path, "rt", newline="") if path.suffix == ".gz" else path.open(newline="")
    with reader as file:
        yield from csv.DictReader(file)


def key(row):
    return row["move"], int(row["phase"])


def load_poses(names, shape_names):
    index = {name: i for i, name in enumerate(names)}
    shape_indices = {name: i for i, name in enumerate(shape_names)}
    matrices, shapes, joint = {}, {}, {}
    for row in read_rows("Before-skin-matrices.csv.gz"):
        i = index.get(row["bone"])
        if i is None:
            continue
        pose = key(row)
        if pose not in matrices:
            matrices[pose] = np.repeat(np.eye(4)[None], len(names), axis=0)
        matrix = np.eye(4)
        matrix[:3] = [[float(row[f"m{a}{b}"]) for b in range(4)] for a in range(3)]
        matrices[pose][i] = REFLECTION @ matrix @ REFLECTION
    for row in read_rows("Before-shape-weights.csv.gz"):
        pose = key(row)
        if pose not in shapes:
            shapes[pose] = np.zeros(len(shape_names))
        i = shape_indices.get(row["shape"].rsplit(".", 1)[-1])
        if i is not None:
            shapes[pose][i] = .01 * float(row["weight"])
    for row in read_rows("Before-joint-rotations.csv"):
        joint.setdefault(row["joint"], {})[key(row)] = np.array([float(row[c]) for c in "xyzw"])
    return matrices, shapes, joint


def blended_frame(matrix, weights):
    return np.einsum("vb,bij->vij", weights, matrix[:, :3])


def transform(frame, points):
    return np.einsum("vij,vj->vi", frame[:, :, :3], points) + frame[:, :, 3]


def humeral_roll(matrix, arm, chest, axis):
    """Measure humeral roll after aligning the rest upper-arm axis to the posed axis."""
    actual = Matrix(matrix[arm]).to_quaternion().normalized()
    trunk = Matrix(matrix[chest]).to_quaternion().normalized()
    spindle = actual @ axis
    swing = trunk @ axis.rotation_difference(trunk.inverted() @ spindle)
    twist = swing.inverted() @ actual
    radians = (2. * math.atan2(Vector((twist.x, twist.y, twist.z)).dot(axis), twist.w) + math.pi) % math.tau - math.pi
    return math.degrees(radians)


def patch_guide(points, sign, shoulder):
    x, depth, z = points.T
    x = x * sign
    if shoulder:
        return (smooth(.069, .145, x) * (1. - smooth(.363, .485, x)) *
                smooth(1.14, 1.30, z) * (1. - smooth(1.57, 1.67, z)) *
                (.55 + .45 * (1. - smooth(.28, .38, x))))
    return (smooth(.006, .074, x) * (1. - smooth(.235, .297, x)) *
            smooth(.665, .783, z) * (1. - smooth(.979, 1.061, z)) *
            (.57 + .43 * smooth(-.16, .09, depth)))


def stabilize_surface(surface, anchor, guide, edge_a, edge_b, lengths, shoulder):
    """Project overstressed edges back into a bounded local range around the fitted target."""
    degree = np.bincount(edge_a, minlength=len(surface)) + np.bincount(edge_b, minlength=len(surface))
    blend = (.72 * guide / np.maximum(1, degree))[:, None]
    lower = .68 if shoulder else .72
    upper = 1.36 if shoulder else 1.32
    for _ in range(22):
        d = surface[edge_b] - surface[edge_a]
        length = np.linalg.norm(d, axis=1)
        bounded = np.clip(length, lower * lengths, upper * lengths)
        value = d * ((length - bounded) / np.maximum(length, 1e-9))[:, None]
        residual = np.column_stack([
            np.bincount(edge_a, weights=value[:, k], minlength=len(surface)) -
            np.bincount(edge_b, weights=value[:, k], minlength=len(surface)) for k in range(3)])
        surface += residual * blend + (anchor - surface) * (.035 * guide)[:, None]
    return surface


def fair_ridges(surface, undeformed, guide, edge_a, edge_b, lengths):
    """Relax folds while retaining the rest mesh's broad anatomical detail."""
    coupling = 1. / np.maximum(.007, lengths)
    degree = np.bincount(edge_a, weights=coupling, minlength=len(surface)) + np.bincount(edge_b, weights=coupling, minlength=len(surface))
    def laplacian(points):
        delta = (points[edge_b] - points[edge_a]) * coupling[:, None]
        accum = np.column_stack([np.bincount(edge_a, weights=delta[:, k], minlength=len(surface)) -
                                 np.bincount(edge_b, weights=delta[:, k], minlength=len(surface)) for k in range(3)])
        return accum / np.maximum(1e-9, degree)[:, None]
    rest_curvature = np.linalg.norm(laplacian(undeformed), axis=1)
    anchor = surface.copy()
    for _ in range(13):
        tendency = laplacian(surface)
        curvature = np.linalg.norm(tendency, axis=1)
        sharp = smooth(.0018, .010, curvature - .76 * rest_curvature)
        step = .45 * guide * sharp
        surface += tendency * step[:, None] + (anchor - surface) * (.024 * guide)[:, None]
    return surface


def ease_contact(surface, rest, faces, guide, edge_a, edge_b):
    """Separate opposing tissue charts at crossing triangles, then diffuse the offsets."""
    triangles = faces.tolist()
    degree = np.maximum(1, np.bincount(edge_a, minlength=len(surface)) + np.bincount(edge_b, minlength=len(surface)))
    centers_at_rest = rest[faces].mean(axis=1)
    for _ in range(6):
        tree = BVHTree.FromPolygons([Vector(p) for p in surface], triangles, all_triangles=True)
        overlaps = np.array([(a, b) for a, b in tree.overlap(tree) if a < b], dtype=int)
        if not overlaps.size:
            break
        a, b = overlaps.T
        apart = ~np.any(faces[a, :, None] == faces[b, None, :], axis=(1, 2))
        apart &= np.linalg.norm(centers_at_rest[a] - centers_at_rest[b], axis=1) > .019
        a, b = a[apart], b[apart]
        if not len(a):
            break
        p0, p1, p2 = surface[faces].transpose(1, 0, 2)
        face_normal = np.cross(p1 - p0, p2 - p0)
        face_normal /= np.maximum(1e-9, np.linalg.norm(face_normal, axis=1))[:, None]
        centers = (p0 + p1 + p2) / 3.
        direction = face_normal[a] - face_normal[b]
        length = np.linalg.norm(direction, axis=1)
        direction /= np.maximum(.001, length)[:, None]
        overlap = np.einsum("ij,ij->i", centers[b] - centers[a], direction)
        amount = np.minimum(.010, .5 * np.maximum(.0018, .0025 - overlap)) * smooth(.46, 1.42, length)
        direction *= amount[:, None]
        ia, ib = faces[a].ravel(), faces[b].ravel()
        count = np.maximum(1, np.bincount(ia, minlength=len(surface)) + np.bincount(ib, minlength=len(surface)))
        shift = np.column_stack([
            (np.bincount(ib, weights=np.repeat(direction[:, k], 3), minlength=len(surface)) -
             np.bincount(ia, weights=np.repeat(direction[:, k], 3), minlength=len(surface))) / count for k in range(3)])
        linked = np.column_stack([
            (np.bincount(edge_a, weights=shift[edge_b, k], minlength=len(surface)) +
             np.bincount(edge_b, weights=shift[edge_a, k], minlength=len(surface))) / degree for k in range(3)])
        surface += (.72 * shift + .28 * linked) * guide[:, None]
    return surface


def intersections(points, faces, region):
    ids = np.flatnonzero(region)
    tree = BVHTree.FromPolygons([Vector(p) for p in points], faces[ids].tolist(), all_triangles=True)
    pairs = tree.overlap(tree)
    return sum(a < b and not np.any(faces[ids[a], :, None] == faces[ids[b], None, :]) for a, b in pairs)


def constrain_area(authored, basis, references, ids, faces, rest_area, guide, shoulder):
    """Refit offsets after projecting newly overloaded triangles toward their prior area."""
    pinv = np.linalg.solve(basis.T @ basis + .42 * np.eye(len(authored)), basis.T)
    before_areas = [triangle_areas(item[0], faces) for item in references]
    inverse_skin = [np.linalg.pinv(item[1], rcond=.22) for item in references]
    for _ in range(7 if shoulder else 10):
        constraints = []
        for k, (current, skin, _, _) in enumerate(references):
            evaluated = current.copy()
            evaluated[ids] += np.einsum("vij,vj->vi", skin, np.einsum("s,svj->vj", basis[k], authored[:, ids]))
            a, b, c = evaluated[faces].transpose(1, 0, 2)
            raw_normal = np.cross(b-a, c-a)
            area = np.linalg.norm(raw_normal, axis=1)
            prior = before_areas[k]
            upper = np.maximum((1.78 if shoulder else 1.71) * rest_area, prior * 1.018)
            lower = np.minimum(.38 * rest_area, prior * .97)
            excess = area - np.clip(area, lower, upper)
            normal = raw_normal / np.maximum(1e-9, area)[:, None]
            db = np.cross(c-a, normal)
            dc = np.cross(normal, b-a)
            derivative = np.stack((-db-dc, db, dc), axis=1)
            mobility = guide[faces]
            norm = np.sum(derivative * derivative * mobility[:, :, None], axis=(1,2))
            correction = derivative * (-excess / np.maximum(norm, 1e-9))[:, None, None] * mobility[:, :, None]
            active = np.abs(excess) > 1e-8
            triangle_vertices = faces[active].ravel()
            counts = np.maximum(1., np.bincount(triangle_vertices, minlength=len(current)))
            shift = np.zeros_like(current)
            np.add.at(shift, triangle_vertices, correction[active].reshape(-1, 3))
            shift = (shift / counts[:, None])[ids]
            constraints.append(np.einsum("vij,vj->vi", inverse_skin[k], shift))
        step = pinv @ np.asarray(constraints).reshape(len(references), -1)
        authored[:, ids] += (.52 if shoulder else .64) * step.reshape(len(authored), len(ids), 3)


def response(rotations, centers, neutral, gate, near, far, support=None):
    full, start = np.cos(np.radians(np.array(gate)[::-1] * .5))
    active = 1. - smooth(full, start, np.abs(rotations @ neutral))
    proximity = np.abs(rotations @ centers.T)
    if support is not None:
        support_sample, support_centers = support
        # Similar humeral roll with a different clavicle frame still deforms differently.
        proximity = .82 * proximity + .18 * np.abs(support_sample @ support_centers.T)
    raw = smooth(np.cos(np.radians(far * .5)), np.cos(np.radians(near * .5)), proximity)
    return raw * (active / np.maximum(1., raw.sum(axis=1)))[:, None]


def quaternion_json(q):
    return dict(zip("xyzw", map(float, q)))


def fit_field_arm(scratch):
    """Fit only the right-arm surface from the shared evaluated field poses."""
    body = bpy.data.objects["AthleteBody"]
    rig = body.find_armature()
    names, weights = weights_for_body(body)
    points = np.array([v.co[:] for v in body.data.vertices])
    keys = list(body.data.shape_keys.key_blocks)
    retained = [k for k in keys[1:] if not k.name.startswith("FieldArm_")]
    deltas = np.array([np.array([v.co[:] for v in k.data]) - points for k in retained])
    poses, active_shapes, rotations = {}, {}, {}
    name_index = {name: i for i, name in enumerate(names)}
    shape_index = {k.name: i for i, k in enumerate(retained)}

    def rows(name):
        with (scratch / f"upper-{name}.csv").open(newline="") as file:
            yield from csv.DictReader(file)

    for row in rows("matrices"):
        if row["bone"] not in name_index:
            continue
        frame = poses.setdefault(key(row), np.repeat(np.eye(4)[None], len(names), axis=0))
        matrix = np.eye(4)
        matrix[:3] = [[float(row[f"m{a}{b}"]) for b in range(4)] for a in range(3)]
        frame[name_index[row["bone"]]] = REFLECTION @ matrix @ REFLECTION
    for row in rows("shapes"):
        target = active_shapes.setdefault(key(row), np.zeros(len(retained)))
        index = shape_index.get(row["shape"].rsplit(".", 1)[-1])
        if index is not None:
            target[index] = float(row["weight"]) * .01
    for row in rows("joints"):
        rotations.setdefault(row["joint"], {})[key(row)] = [float(row[axis]) for axis in "xyzw"]

    elbow, wrist = (np.array(rig.data.bones[n].head_local) for n in ("lowerarm_r", "hand_r"))
    axis = wrist - elbow
    along = (points - elbow) @ axis / (axis @ axis)
    arm_weight = weights[:, [name_index[n] for n in ("upperarm_r", "lowerarm_r", "hand_r")]].sum(axis=1)
    right_arm = smooth(.72, .98, arm_weight) * (points[:, 0] < 0.)
    guides = (
        ("upper", "RightUpperArm", "UpperChest", patch_guide(points, -1., True), 7, .040),
        ("lower", "RightLowerArm", "RightUpperArm",
         right_arm * smooth(-.49, -.17, along) * (1. - smooth(.39, .70, along)), 5, .025),
        ("hand", "RightHand", "RightLowerArm",
         right_arm * smooth(.59, .89, along) * (1. - smooth(1.10, 1.25, along)), 5, .019),
    )
    ea, eb = np.array([e.vertices[:] for e in body.data.edges]).T
    length = np.linalg.norm(points[ea] - points[eb], axis=1)
    body.data.calc_loop_triangles()
    triangles = np.array([tri.vertices[:] for tri in body.data.loop_triangles])
    profiles, authored, measurements = [], {}, {}
    samples = list(poses)
    frames = []
    patch = np.flatnonzero(np.maximum.reduce([guide for _, _, _, guide, _, _ in guides]) > .004)
    influences = {i: [(names[j], float(weights[i, j])) for j in np.flatnonzero(weights[i])] for i in patch}
    shoulder_patch, shoulder_weights, _ = shoulder_fit(points.copy(), weights, names, "r", -1.)
    for sample in samples:
        posed_rest = points + np.einsum("s,svd->vd", active_shapes[sample], deltas)
        combined = blended_frame(poses[sample], weights)
        current = transform(combined, posed_rest)
        matrices = dict(zip(names, map(Matrix, poses[sample])))
        volume = current.copy()
        for i in patch:
            volume[i] = dual_transform(Vector(posed_rest[i]), influences[i], matrices)
        shoulder_surface = transform(blended_frame(poses[sample], shoulder_weights), posed_rest)
        frames.append((current, volume, combined, shoulder_surface))

    for label, joint, reference, guide, count, limit in guides:
        indices = np.flatnonzero(guide > .004)
        restricted = (np.maximum(guide[ea], guide[eb]) > .007) & (length > .0007)
        a, b, rest_length = ea[restricted], eb[restricted], length[restricted]
        affected_faces = np.any(guide[triangles] > .10, axis=1)
        sample_rotations = np.array([rotations[label][k] for k in samples])
        near, far = 12., 59. if label == "upper" else 70.
        centers = [samples.index(("Possession", 550))]
        while len(centers) < count:
            similarity = np.max(np.abs(sample_rotations @ sample_rotations[centers].T), axis=1)
            if similarity.min() > np.cos(np.radians(11.)):
                break
            centers.append(int(similarity.argmin()))
        basis = smooth(np.cos(np.radians(far * .5)), np.cos(np.radians(near * .5)),
                       np.abs(sample_rotations @ sample_rotations[centers].T))
        basis /= np.maximum(1., basis.sum(axis=1, keepdims=True))
        targets = []
        for current, volume, skinning, shoulder_surface in frames:
            relax = current + (.60 * guide[:, None]) * (volume - current)
            if label == "upper":
                # Keep the medial chest and lat anchored while letting the outer
                # cap turn with the humerus. Bake the result as a local residual.
                relax += (.44 * guide * shoulder_patch)[:, None] * (shoulder_surface - current)
            relax = fair_ridges(relax, points, guide, a, b, rest_length)
            relax = stabilize_surface(relax, relax.copy(), guide, a, b, rest_length, True)
            if label == "upper":
                relax = ease_contact(relax, points, triangles[affected_faces], guide, a, b)
            change = (relax - current)[indices]
            change *= np.minimum(1., limit / np.maximum(1.e-9, np.linalg.norm(change, axis=1)))[:, None]
            linear = skinning[indices, :, :3]
            targets.append(np.einsum("vij,vj->vi", np.linalg.pinv(linear, rcond=.20), change))
        residuals = np.linalg.solve(basis.T @ basis + .14 * np.eye(len(centers)),
                                    basis.T @ np.array(targets).reshape(len(samples), -1))
        channels = []
        offsets = np.zeros((len(centers), len(points), 3))
        offsets[:, indices] = residuals.reshape(len(centers), len(indices), 3)
        for i, center in enumerate(centers):
            offset = offsets[i]
            offset *= np.minimum(1., (limit * 1.45) / np.maximum(1.e-9, np.linalg.norm(offset, axis=1)))[:, None]
            limit_offset_gradient(offset, a, b, rest_length, guide, .52)
            name = f"FieldArm_{label}_{i + 1}"
            authored[name] = offset
            channels.append({"shape": name, "center": quaternion_json(sample_rotations[center])})
        profiles.append({"joint": joint, "referenceJoint": reference, "fieldContact": True,
                         "nearAngle": near, "farAngle": far, "channels": channels})
        before, after = [], []
        original_crossings, fitted_crossings = 0, 0
        for k, (current, _, frame, _) in enumerate(frames):
            result = current + np.einsum("vij,vj->vi", frame[:, :, :3], np.einsum("s,svj->vj", basis[k], offsets))
            before.append(np.linalg.norm(current[a] - current[b], axis=1) / rest_length)
            after.append(np.linalg.norm(result[a] - result[b], axis=1) / rest_length)
            if label == "upper":
                original_crossings += intersections(current, triangles, affected_faces)
                fitted_crossings += intersections(result, triangles, affected_faces)
        measurements[label] = {
            "vertices": len(indices), "samples": len(samples), "shapes": len(centers),
            "before_stretch_p95": round(float(np.quantile(before, .95)), 3),
            "after_stretch_p95": round(float(np.quantile(after, .95)), 3),
            "before_compression_p05": round(float(np.quantile(before, .05)), 3),
            "after_compression_p05": round(float(np.quantile(after, .05)), 3)
        }
        if label == "upper":
            measurements[label].update(before_crossing_pairs=original_crossings, after_crossing_pairs=fitted_crossings)
    for old in keys[1:]:
        if old.name.startswith("FieldArm_"):
            body.shape_key_remove(old)
    for name, offset in authored.items():
        shape = body.shape_key_add(name=name, from_mix=False)
        shape.data.foreach_set("co", (points + offset).ravel())
    data = json.loads((ROOT / "Tools/Art/Athlete002Articulation.json").read_text())
    data["groups"] = [group for group in data["groups"] if not group.get("fieldContact")] + profiles
    (scratch / "Athlete002Articulation.json").write_text(json.dumps(data, indent=2) + "\n")
    (scratch / "Upper-surface-fit.json").write_text(json.dumps(measurements, indent=2) + "\n")
    export(scratch / "StudioAthleteArticulation.fbx", [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(scratch / "UpperSurface.blend"), compress=True)


def fit_joint(points, edges, faces, weights, names, prior_offsets, frames, landmarks, side, sign, shoulder):
    matrices, prior_weights, rotations = frames
    label = "Left" if side == "l" else "Right"
    joint = label + ("UpperArm" if shoulder else "UpperLeg")
    support_joint = label + "Shoulder" if shoulder else None
    moves = SHOULDER_MOTIONS if shoulder else HIP_MOTIONS
    samples = [name for name in rotations[joint] if name[0] in moves and name[1] % 2 == 0]
    neutral = rotations[joint]["Standing", 12]
    sample = np.array([rotations[joint][k] for k in samples])
    supports = np.array([rotations[support_joint][k] for k in samples]) if shoulder else None
    gate = (27., 62.) if shoulder else (33., 58.)
    near, far = (19., 65.) if shoulder else (15., 58.)
    candidates = np.flatnonzero(angle(sample, neutral) > gate[0] + 12.)
    selected = [candidates[0]]
    if shoulder:
        for move, phase in (("Goalkeeper", 12), ("Shoot", 12), ("Swimming", 8 if side == "r" else 24)):
            anchor = samples.index((move, phase))
            if (angle(sample[anchor], sample[selected]).min() > 23. and angle(sample[anchor], neutral) > gate[0] + 10.):
                selected.append(anchor)
    for _ in range(8 if shoulder else 4):
        distance = angle(sample[candidates], sample[selected])
        if shoulder:
            distance = .82 * distance + .18 * angle(supports[candidates], supports[selected])
        error = distance.min(axis=1)
        if error.max() < (23. if shoulder else 19.) or len(selected) >= (8 if shoulder else 4):
            break
        selected.append(candidates[error.argmax()])
    support = (supports, supports[selected]) if shoulder else None
    basis = response(sample, sample[selected], neutral, gate, near, far, support)
    guide = patch_guide(points, sign, shoulder)
    ids = np.flatnonzero(guide > .001)
    ea, eb = edges.T
    lengths = np.linalg.norm(points[ea] - points[eb], axis=1)
    eligible = ((guide[ea] + guide[eb]) > .002) & (lengths > .0002)
    ea, eb, lengths = ea[eligible], eb[eligible], lengths[eligible]
    face_mask = np.any(guide[faces] > .09, axis=1)
    region = faces[face_mask]
    rest_area = np.maximum(1e-8, triangle_areas(points, region))
    training = []
    reference = []
    axis = (landmarks[f"lowerarm_{side}"] - landmarks[f"upperarm_{side}"]).normalized()
    arm_index, chest_index = names.index(f"upperarm_{side}"), names.index("spine_03")
    for k in samples:
        matrix = matrices[k]
        linear = blended_frame(matrix, weights)
        b_target = np.einsum("s,svd->vd", prior_weights[k], prior_offsets)
        current = transform(linear, points + b_target)
        roll = humeral_roll(matrix, arm_index, chest_index, axis) if shoulder else 0.
        target = fair_ridges(current.copy(), points, guide * (1. if shoulder else .77), ea, eb, lengths)
        target = stabilize_surface(target, target.copy(), guide * (1. if shoulder else .77), ea, eb, lengths, shoulder)
        if shoulder:
            target = ease_contact(target, points, region, guide, ea, eb)
        difference = target[ids] - current[ids]
        world_limit = .047 if shoulder else .028
        difference *= np.minimum(1., world_limit / np.maximum(1e-9, np.linalg.norm(difference, axis=1)))[:, None]
        skin = linear[ids, :, :3]
        delta = np.einsum("vij,vj->vi", np.linalg.pinv(skin, rcond=.20), difference)
        maximum = .077 if shoulder else .055
        delta *= np.minimum(1., maximum / np.maximum(1e-9, np.linalg.norm(delta, axis=1)))[:, None]
        training.append(delta)
        reference.append((current, skin, target, roll))
    importance = np.array([1.0 if name[0] in ("Swimming", "Sprint", "Sitting", "Eggbeater") else .78 for name in samples])
    weighted = basis.T * importance
    rhs = weighted @ np.asarray(training).reshape(len(samples), -1)
    coefficients = np.linalg.solve(weighted @ basis + .12*np.eye(len(selected)), rhs)
    authored = np.zeros((len(selected), len(points), 3))
    authored[:, ids] = coefficients.reshape(len(selected), len(ids), 3)
    for offset in authored:
        limit_offset_gradient(offset, ea, eb, lengths, np.minimum(1., 4.*guide), .64 if shoulder else .44)
    constrain_area(authored, basis, reference, ids, region, rest_area, guide, shoulder)
    summary = []
    for i in selected:
        current, skin, target, roll = reference[i]
        result = current.copy()
        result[ids] += np.einsum("vij,vj->vi", skin, np.einsum("s,svj->vj", basis[i], authored[:, ids]))
        diagnostics = {}
        for path, vertices in (("before", current), ("target", target), ("fitted", result)):
            ratio = triangle_areas(vertices, region) / rest_area
            diagnostics[path] = {"selfContactPairs": intersections(vertices, faces, face_mask),
                                 "stretch": int((ratio > 2.).sum()), "compression": int((ratio < .35).sum())}
        summary.append({"motion": samples[i][0], "phase": samples[i][1], "restRelativeSkinRollDegrees": round(roll, 1), "metrics": diagnostics})
    channels = []
    for index, i in enumerate(selected):
        channel = {"shape": f"Articulation_{joint}_{index+1}", "center": quaternion_json(sample[i])}
        if shoulder:
            channel["supportCenter"] = quaternion_json(supports[i])
        channels.append(channel)
    info = {"joint": joint, "neutral": quaternion_json(neutral), "neutralStart": gate[0], "neutralEnd": gate[1],
            "nearAngle": near, "farAngle": far, "supportJoint": support_joint or "", "channels": channels}
    return info, authored, summary


def run():
    source = Path(bpy.data.filepath)
    if source.name != "NextGenerationPilot_33A4B.blend":
        raise ValueError("Open NextGenerationPilot_33A4B.blend as the preserved input.")
    body = bpy.data.objects["AthleteBody"]
    rig = body.parent
    points = np.array([tuple(v.co) for v in body.data.vertices])
    edges = np.array([tuple(e.vertices) for e in body.data.edges])
    body.data.calc_loop_triangles()
    faces = np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    names, weights = weights_for_body(body)
    to_body = body.matrix_world.inverted() @ rig.matrix_world
    landmarks = {bone.name: to_body @ bone.head_local for bone in rig.data.bones}
    prior = list(body.data.shape_keys.key_blocks)[1:]
    prior_offsets = np.array([[tuple(p.co) for p in k.data] for k in prior]) - points
    frames = load_poses(names, [k.name for k in prior])
    profile = json.loads((Path(__file__).parent / "Athlete002DynamicCorrectives.json").read_text())
    groups, audits = profile["groups"], {}
    for shoulder in (True, False):
        for side, sign in (("l", 1.), ("r", -1.)):
            fit, deltas, metrics = fit_joint(points, edges, faces, weights, names, prior_offsets, frames, landmarks, side, sign, shoulder)
            groups.append(fit)
            audits[fit["joint"]] = metrics
            for channel, offsets in zip(fit["channels"], deltas):
                shape = body.shape_key_add(name=channel["shape"], from_mix=False)
                shape.value = 0.
                for i in np.flatnonzero(np.linalg.norm(offsets, axis=1) > .0001):
                    shape.data[i].co += Vector(offsets[i])
    assert np.array_equal(points, np.array([tuple(v.co) for v in body.data.vertices]))
    assert np.array_equal(weights, weights_for_body(body)[1])
    assert np.array_equal(prior_offsets, np.array([[tuple(p.co) for p in k.data] for k in prior]) - points)
    export(FOLDER / "StudioAthleteArticulation.fbx", [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(source.with_name("NextGenerationPilot_33A4C.blend")), compress=True)
    (Path(__file__).parent / "Athlete002Articulation.json").write_text(json.dumps({"groups": groups}, indent=2) + "\n")
    (EVIDENCE / "Surface-fit.json").write_text(json.dumps(audits, indent=2) + "\n")
    print({g["joint"]: len(g["channels"]) for g in groups})


if __name__ == "__main__":
    if "--field-arm" in sys.argv:
        scratch = Path(sys.argv[sys.argv.index("--samples") + 1]) if "--samples" in sys.argv else Path("Temp/Wps33A5C")
        fit_field_arm(ROOT / scratch)
    else:
        run()
