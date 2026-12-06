"""Measure and fit the local pelvis/femur transition from captured Unity poses.

Generate the calibration with AthleteStructuralHipVerification.Before. Run in
Blender background mode with the active 33A.4C source. The default run writes
diagnostics and disposable pose meshes. Pass -- --candidate to stage the Blend
and FBX under Temp for an explicit production import.
"""
import csv
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import FitAthleteDeepHip as previous
from FitAthleteArticulation import blended_frame, constrain_area, ease_contact, intersections, transform
from RefineAthleteDynamicAnatomy import limit_offset_gradient, triangle_areas
from RefineAthleteLowerBody import smooth, weights_for_body

ROOT = previous.ROOT
SCRATCH = ROOT / "Temp/Wps33A5A1"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A5A1"
previous.CALIBRATION, previous.EVIDENCE = SCRATCH, EVIDENCE

PELVIS, THIGHS = "pelvis", ("thigh_l", "thigh_r")
KEYS = previous.SHAPES
ONSET, AQUATIC, DEEP = 34., 65., 88.


def guide(points, side):
    x, y, z = points.T
    lateral = x * (1 if side == 0 else -1)
    depth = .17 + .83 * (1. - smooth(-.04, .10, y))
    return (smooth(.018, .096, lateral) * (1. - smooth(.215, .256, lateral)) * smooth(.725, .815, z) *
            (1. - smooth(.965, 1.043, z)) * depth)


def laplacian(points, a, b, coupling, degree):
    # Signed mesh Laplacian with cached adjacency weights.
    difference = (points[b] - points[a]) * coupling[:, None]
    return np.column_stack([np.bincount(a, weights=q, minlength=len(points)) -
                            np.bincount(b, weights=q, minlength=len(points))
                            for q in difference.T]) / degree[:, None]


def cross_edge_normals(points, faces, adjacency):
    u, v, w = points[faces].transpose(1, 0, 2)
    normal = np.cross(v - u, w - u)
    normal /= np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-12)
    return np.einsum("ij,ij->i", normal[adjacency[:, 0]], normal[adjacency[:, 1]])


def add_weight_delta(weights, slots, delta):
    trial = weights.copy()
    trial[:, slots[0]] -= delta.sum(axis=1)
    trial[:, slots[1:]] += delta
    return trial


def local_pivot(matrices, slots, offset):
    """Move the center of rotation, holding measured bone orientations fixed."""
    trial = matrices.copy()
    for side, slot in enumerate(slots[1:]):
        shift = offset * np.array([1. if side == 0 else -1., 1., 1.])
        trial[slot, :3, 3] += (matrices[slots[0], :3, :3] - matrices[slot, :3, :3]) @ shift
    return trial


def blender_skin_comparison(body, points, names, matrices):
    """Evaluate the actual Blender Armature modifier in both deformation modes."""
    rig = body.parent
    scene = bpy.context.scene
    armature = rig.copy()
    mesh = body.copy()
    mesh.data = body.data.copy()
    scene.collection.objects.link(armature)
    scene.collection.objects.link(mesh)
    armature.animation_data_clear()
    mesh.animation_data_clear()
    mesh.parent = armature
    mesh.shape_key_clear()
    mesh.data.vertices.foreach_set("co", points.ravel())
    modifier = next(mod for mod in mesh.modifiers if mod.type == "ARMATURE")
    modifier.object = armature
    bpy.context.view_layer.update()
    to_arm = armature.matrix_world.inverted() @ mesh.matrix_world
    to_mesh = to_arm.inverted()
    slots = {name: i for i, name in enumerate(names)}
    levels = sorted({len(bone.parent_recursive) for bone in armature.pose.bones})
    for level in levels:
        for bone in armature.pose.bones:
            if bone.name in slots and len(bone.parent_recursive) == level:
                bone.matrix = to_arm @ Matrix(matrices[slots[bone.name]]) @ to_mesh @ bone.bone.matrix_local
        bpy.context.view_layer.update()
    surfaces = []
    for preserve in (False, True):
        modifier.use_deform_preserve_volume = preserve
        bpy.context.view_layer.update()
        evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        surfaces.append(np.array([v.co[:] for v in evaluated.data.vertices]))
    scratch_mesh = mesh.data
    bpy.data.objects.remove(mesh, do_unlink=True)
    bpy.data.objects.remove(armature, do_unlink=True)
    bpy.data.meshes.remove(scratch_mesh)
    return surfaces


def rest_patch_audit(points, weights, slots, faces, edges, rig):
    x, y, z = points.T
    lateral = abs(x)
    hip = (lateral > .035) & (lateral < .26) & (z > .78) & (z < 1.02)
    facing = {
        "anterior": hip & (y < -.055) & (lateral >= .078) & (lateral <= .19),
        "posterior": hip & (y > .076) & (lateral >= .078) & (lateral <= .19),
        "lateral": hip & (lateral > .19),
        "medial": hip & (lateral < .078),
    }
    right_left = np.where(x >= 0, weights[:, slots[1]], weights[:, slots[2]])
    report = {}
    for name, mask in facing.items():
        edge = edges[mask[edges].all(axis=1)]
        face = faces[mask[faces].any(axis=1)]
        lengths = np.linalg.norm(points[edge[:, 1]] - points[edge[:, 0]], axis=1)
        jump = abs(right_left[edge[:, 1]] - right_left[edge[:, 0]])
        slope = jump / np.maximum(lengths, 1e-8) / 1000.
        report[name] = {
            "vertices": int(mask.sum()), "incident_triangles": len(face),
            "edge_mm_p50_p95_max": (1000. * np.quantile(lengths, [.5, .95, 1.])).round(2).tolist(),
            "pelvis_mean": round(float(weights[mask, slots[0]].mean()), 4),
            "same_femur_mean": round(float(right_left[mask].mean()), 4),
            "femur_edge_jump_p95_max": np.quantile(jump, [.95, 1.]).round(4).tolist(),
            "femur_weight_per_mm_p95_max": np.quantile(slope, [.95, 1.]).round(4).tolist(),
        }
    report["bind_femoral_heads_mm"] = {}
    surface = BVHTree.FromPolygons([Vector(p) for p in points], faces.tolist(), all_triangles=True)
    for name in THIGHS:
        head = rig.data.bones[name].head_local
        distances = [surface.ray_cast(head, Vector(direction))[3] for direction in
                     ((1, 0, 0), (-1, 0, 0), (0, -1, 0), (0, 1, 0), (0, 0, 1), (0, 0, -1))]
        report["bind_femoral_heads_mm"][name] = {
            "head": [round(v * 1000, 2) for v in head],
            "distance_to_surface_along_right_left_front_back_up_down":
                [None if d is None else round(d * 1000, 2) for d in distances],
        }
    return report


def fit_weights(points, weights, slots, guides, samples, edges, damping=1.):
    """Fit complementary pelvis and thigh changes against the pose field.

    The target relaxes only excessive curvature on the anterior tissue; changes
    to approved locomotion, protected posterior volume and sharp jumps in the
    new influence gradient are penalized.
    """
    a, b = edges.T
    length = np.linalg.norm(points[a] - points[b], axis=1)
    coupling = .012 / np.maximum(.006, length)
    degree = np.maximum(1e-8, np.bincount(a, weights=coupling, minlength=len(points)) +
                        np.bincount(b, weights=coupling, minlength=len(points)))
    bind_lap = np.linalg.norm(laplacian(points, a, b, coupling, degree), axis=1)
    total = np.zeros((len(points), 2))
    stiffness = np.full_like(total, .012 * damping)
    peak_guide = guides.max(axis=1)
    for pose, angles, matrices, posed_rest, stack, bare in samples:
        femur, pelvis = matrices[slots[1:], :3], matrices[slots[0], :3]
        leverage = np.column_stack([transform(np.broadcast_to(t - pelvis, (len(points), 3, 4)), posed_rest)
                                    for t in femur]).reshape(len(points), 2, 3)
        if pose in ("Standing", "Swimming", "Sprint"):
            stiffness += .20 * (leverage ** 2).sum(axis=2)
            continue
        activation = smooth(28., 70., angles)
        if activation.max() == 0.:
            continue
        lap = laplacian(bare, a, b, coupling, degree)
        stress = smooth(.0006, .005, np.linalg.norm(lap, axis=1) - bind_lap)
        target = lap * (7. * stress * peak_guide)[:, None]
        total += (leverage * target[:, None]).sum(axis=2) * activation[None, :]
        stiffness += (leverage ** 2).sum(axis=2) * activation[None, :]
    fitted = total / stiffness
    for _ in range(8):
        fitted += .29 * laplacian(fitted, a, b, coupling, degree)
    fitted *= guides
    existing = weights[:, slots[1:]]
    lower = np.maximum(-existing, -.21 * guides)
    # Guides do not overlap. Each pair trades weight against the same pelvis group.
    upper = np.minimum(weights[:, slots[0], None], .25 * guides)
    fitted = np.clip(fitted, lower, upper)
    fitted[abs(fitted) < .0015] = 0.
    return fitted


def bend_target(surface, rest, guide, a, b, coupling, degree):
    """Fair the sharp fold in evaluated space with signed, bounded displacement."""
    result = surface.copy()
    bind_detail = np.linalg.norm(laplacian(rest, a, b, coupling, degree), axis=1)
    for _ in range(30):
        curve = laplacian(result, a, b, coupling, degree)
        excess = np.linalg.norm(curve, axis=1) - .68 * bind_detail
        activation = guide * smooth(.00055, .0045, excess)
        result += .48 * activation[:, None] * curve
    return result


def refine_weight_strain(points, weights, slots, guides, initial, samples, edges):
    a, b = edges.T
    keep = guides[a].max(axis=1) + guides[b].max(axis=1) > .09
    a, b = a[keep], b[keep]
    length = np.maximum(.008, np.linalg.norm(points[b] - points[a], axis=1))
    coupling = .015 / length
    degree = np.maximum(1., np.bincount(a, weights=coupling, minlength=len(points)) +
                        np.bincount(b, weights=coupling, minlength=len(points)))
    original_femur = weights[:, slots[1:]]
    lower = np.maximum(-original_femur, -.12 * guides)
    upper = np.minimum(weights[:, slots[0], None], .18 * guides)
    fields = []
    for pose, angles, matrices, posed_rest, _, bare in samples:
        if pose in ("LeftSweep", "RightSweep") or angles.max() < 42.:
            continue
        field = np.stack([transform(
            np.broadcast_to(matrices[slot, :3] - matrices[slots[0], :3], (len(points), 3, 4)), posed_rest)
            for slot in slots[1:]], axis=1)
        dominant = np.where(points[a, 0] + points[b, 0] >= 0., 0, 1)
        priority = (.3 + .7 * smooth(42., 82., angles[dominant])) * np.maximum(guides[a].max(axis=1), guides[b].max(axis=1))
        fields.append((field[a], field[b], bare[b] - bare[a], priority))
    delta = initial.copy()
    for _ in range(46):
        grad = .85 * (delta - initial) - .17 * laplacian(delta, a, b, coupling, degree)
        for first, second, base, priority in fields:
            vector = base + np.einsum("esd,es->ed", second, delta[b]) - np.einsum("esd,es->ed", first, delta[a])
            mag = np.maximum(1e-7, np.linalg.norm(vector, axis=1))
            ratio = mag / length
            error = ratio - np.clip(ratio, .63, 1.34)
            direction = vector * (priority * error / (mag * length))[:, None]
            ga = np.einsum("esd,ed->es", first, direction)
            gb = np.einsum("esd,ed->es", second, direction)
            for side in range(2):
                grad[:, side] += .045 * (np.bincount(b, weights=gb[:, side], minlength=len(points)) -
                                         np.bincount(a, weights=ga[:, side], minlength=len(points))) / len(fields)
        delta = np.clip(delta - .055 * grad * guides, lower, upper)
    delta[abs(delta) < .0015] = 0.
    return delta


def pose_basis(angles):
    strength = smooth(ONSET, AQUATIC, angles)
    seated = smooth(AQUATIC, DEEP, angles)
    return np.column_stack((strength * (1. - seated), seated)).ravel()


def fit_residual(points, weights, slots, keys, offsets, guides, cache, matrices, angles, faces, edges, coupling, degree):
    # Keep the older seated and articulation channels, whose isolated renders
    # show useful support. The earlier 33A.4B and 33A.5A channels are replaced.
    retired = np.array([key.name.startswith("HipFlex_") or key.name in KEYS for key in keys])
    dynamic = np.array([key.name.startswith("HipFlex_") for key in keys])
    a, b = edges.T
    guide = guides.max(axis=1)
    lateral, depth, height = points.T
    # This narrow anterior band lies between the hem and the raised quadriceps.
    # Treat it separately from the crest, which the signed fairing moves down.
    trough = (np.exp(-((height - .904) / .036) ** 2 - ((depth + .096) / .038) ** 2) *
              smooth(.035, .095, abs(lateral)) * (1. - smooth(.188, .226, abs(lateral))))
    selected = np.flatnonzero(guide > .004)
    normals = np.zeros((len(selected), 12, 12))
    rhs = np.zeros((len(selected), 12))
    evaluations = {}
    contact = faces[(guide[faces].max(axis=1) > .12) & (points[faces, 1].mean(axis=1) < -.025)]
    area_faces = faces[guide[faces].max(axis=1) > .18]
    bind_area = np.maximum(1e-9, triangle_areas(points, area_faces))
    for key, (rest, _, _, values) in cache.items():
        pose, phase = key
        basis = pose_basis(angles[key])
        if basis.max() == 0.:
            continue
        m = matrices[key]
        frame = blended_frame(m, weights)
        underlying = points + np.einsum("s,svj->vj", values * ~retired, offsets)
        baseline = transform(frame, underlying)
        legacy = np.einsum("s,svj->vj", values * dynamic, offsets)
        legacy = np.einsum("vij,vj->vi", frame[:, :, :3], legacy)
        seed = baseline + .63 * legacy
        target = bend_target(seed, points, guide, a, b, coupling, degree)
        lift_axis = m[slots[0], :3, :3] @ np.array([0., -.24, .97])
        seated_strength = np.where(lateral >= 0., basis[1], basis[3])
        target += (trough * seated_strength * .018)[:, None] * lift_axis
        target = ease_contact(target, points, contact, guide, a, b)
        requested = target - baseline
        # Restore volume only where the signed fairing is lifting the crease.
        # The main signed fairing itself also relaxes the adjoining raised ridge.
        dq = previous.dual_quaternion_skin(m, weights, rest)
        lbs = transform(frame, rest)
        outward = dq - lbs
        dot = np.einsum("ij,ij->i", outward, requested)
        lift = smooth(.000015, .00022, dot) * guide
        requested += outward * (lift * .20)[:, None]
        length = np.linalg.norm(requested, axis=1)
        requested *= np.minimum(1., .051 / np.maximum(1e-9, length))[:, None]
        v = 2. if pose == "Sitting" else (.54 if "Sweep" in pose else 1.)
        column = np.repeat(guides[selected] > .004, 2, axis=1) * basis
        design = (frame[selected, :, None, :3] * column[:, None, :, None]).reshape(-1, 3, 12)
        transpose = design.transpose(0, 2, 1)
        normals += v * (transpose @ design)
        rhs += v * np.einsum("vij,vj->vi", transpose, requested[selected])
        evaluations[key] = (baseline, frame, basis, target)
    authored = np.zeros((4, len(points), 3))
    authored[:, selected] = np.linalg.solve(normals + .13 * np.eye(12), rhs[..., None])[..., 0].reshape(-1, 4, 3).transpose(1, 0, 2)
    edge_lengths = np.linalg.norm(points[a] - points[b], axis=1)
    picked = [key for key in evaluations if key[0] not in ("LeftSweep", "RightSweep") and
              key[1] % (10 if key[0] == "Sweep" else 8) == 0]
    refs = [(evaluations[key][0], evaluations[key][1][selected, :, :3], *key) for key in picked]
    constrain_area(authored, np.array([evaluations[key][2] for key in picked]), refs,
                   selected, area_faces, bind_area, guide, shoulder=False)
    for channel, correction in enumerate(authored):
        support = guides[:, channel // 2]
        correction *= smooth(.004, .28, support)[:, None]
        limit_offset_gradient(correction, a, b, edge_lengths, support, .69)
        length = np.linalg.norm(correction, axis=1)
        correction *= np.minimum(1., .058 / np.maximum(1e-9, length))[:, None]
    return retired, authored, evaluations


def statistics(surface, bind, faces, adjacency, crease, volume_faces):
    ratio = triangle_areas(surface, faces) / bind
    cos = cross_edge_normals(surface, faces, adjacency)
    crease_depth = np.linalg.norm(surface[crease[:, 1]] -
                                  (surface[crease[:, 0]] + surface[crease[:, 2]]) * .5, axis=1)
    # The same open patch and centroid-relative closure are used for every
    # variant. This is a local volume proxy, not an anatomical volume.
    patch = surface[volume_faces]
    patch -= patch.mean(axis=(0, 1))
    volume = np.einsum("ij,ij->i", patch[:, 0], np.cross(patch[:, 1], patch[:, 2])).sum() / 6.
    return [round(float(ratio.min()), 4), int((ratio < .35).sum()), int((ratio > 2.).sum()),
            round(float(np.degrees(np.arccos(np.clip(np.quantile(cos, .05), -1., 1.)))), 2),
            round(float(np.quantile(crease_depth, .95) * 1000), 2), round(float(abs(volume) * 1e6), 2)]


def run():
    body = bpy.data.objects["AthleteBody"]
    rig = body.parent
    points = np.array([v.co[:] for v in body.data.vertices])
    shape_keys = list(body.data.shape_keys.key_blocks)[1:]
    offsets = np.asarray([[v.co[:] for v in key.data] for key in shape_keys]) - points
    names, weights = weights_for_body(body)
    weights = weights.astype(float)
    slots = [names.index(name) for name in (PELVIS, *THIGHS)]
    body.data.calc_loop_triangles()
    all_faces = np.asarray([tuple(t.vertices) for t in body.data.loop_triangles])
    edges = np.asarray([tuple(e.vertices) for e in body.data.edges])
    guides = np.column_stack([guide(points, side) for side in range(2)])
    patch = guides.max(axis=1)
    a, b = edges.T
    length = np.linalg.norm(points[a] - points[b], axis=1)
    coupling = .012 / np.maximum(.006, length)
    degree = np.maximum(1e-8, np.bincount(a, weights=coupling, minlength=len(points)) +
                        np.bincount(b, weights=coupling, minlength=len(points)))
    face_centers = points[all_faces].mean(axis=1)
    x, y, z = face_centers.T
    faces = all_faces[(abs(x) > .03) & (z > .78) & (z < 1.015)]
    face_edges = {}
    for i, face in enumerate(faces):
        for j in range(3):
            edge = tuple(sorted((face[j], face[(j+1) % 3])))
            face_edges.setdefault(edge, []).append(i)
    adjacency = np.array([pair for edge, pair in face_edges.items() if len(pair) == 2 and patch[list(edge)].mean() > .35])
    volume_faces = faces[(points[faces].mean(axis=1)[:, 0] > .07) &
                         (points[faces].mean(axis=1)[:, 2] < .95)]
    # Three-vertex strands running across the crease in the anterior surface.
    neighbors = [[] for _ in points]
    for i, j in edges:
        neighbors[i].append(j)
        neighbors[j].append(i)
    crease = []
    for i in np.flatnonzero((points[:, 1] < -.065) & (points[:, 2] > .835) & (points[:, 2] < .95) & (patch > .45)):
        lower = [j for j in neighbors[i] if points[j, 2] < points[i, 2] - .005]
        upper = [j for j in neighbors[i] if points[j, 2] > points[i, 2] + .005]
        if not lower or not upper:
            continue
        best = max(((l, h) for l in lower for h in upper),
                   key=lambda pair: -np.dot(points[pair[0]] - points[i], points[pair[1]] - points[i]) /
                   (np.linalg.norm(points[pair[0]] - points[i]) * np.linalg.norm(points[pair[1]] - points[i])))
        crease.append((best[0], i, best[1]))
    crease = np.asarray(crease)
    reference_area = np.maximum(1e-9, triangle_areas(points, faces))
    matrices, values, angles = previous.read_calibration(names, [key.name for key in shape_keys])
    hip = np.array([k.name.startswith(("Hip_", "HipFlex_")) or "UpperLeg" in k.name for k in shape_keys])
    deep = np.array([k.name in KEYS for k in shape_keys])
    samples, cache = [], {}
    for key, angle in angles.items():
        pose, phase = key
        if phase % (5 if "Sweep" in pose else 4) and not (pose == "Sweep" and phase in (52, 87)):
            continue
        m, v = matrices[key], values[key]
        frame = blended_frame(m, weights)
        rest = points + np.einsum("s,svj->vj", v * ~hip, offsets)
        stack = transform(frame, points + np.einsum("s,svj->vj", v, offsets))
        bare = transform(frame, rest)
        cache[key] = (rest, stack, bare, v)
        samples.append((pose, angle, m, rest, stack, bare))
    trial = fit_weights(points, weights, slots, guides, samples, edges)
    delta = refine_weight_strain(points, weights, slots, guides, trial, samples, edges)
    candidate_weights = add_weight_delta(weights, slots, delta)
    retired, authored, evaluations = fit_residual(points, candidate_weights, slots, shape_keys, offsets,
                                                  guides, cache, matrices, angles, all_faces, edges, coupling, degree)
    audit = rest_patch_audit(points, weights, slots, all_faces, edges, rig)
    audit["transition_fit"] = {"vertices_changed": int(np.any(delta != 0., axis=1).sum()),
                               "weight_delta_range": [round(float(delta.min()), 5), round(float(delta.max()), 5)]}
    audit["residual_fit"] = {"ramp_degrees": [ONSET, AQUATIC, DEEP],
                             "affected_vertices_by_shape": (np.linalg.norm(authored, axis=2) > .00002).sum(axis=1).tolist(),
                             "max_bind_delta_mm": (1000. * np.linalg.norm(authored, axis=2).max(axis=1)).round(2).tolist()}
    audit["units"] = "meters unless specified"
    audit["metric_columns"] = ["min_area_ratio", "triangles_below_35pct", "triangles_above_200pct",
                                "dihedral_p95_deg", "anterior_strand_bend_p95_mm", "left_open_patch_volume_cm3",
                                "nonadjacent_anterior_triangle_pairs"]
    audit["matched_trials"] = {}
    variants = {"bind": points}
    key_list = [("Sitting", 16), ("Eggbeater", 8), ("Sweep", 30), ("Sweep", 52),
                ("Sweep", 60), ("Sweep", 70), ("Sweep", 80), ("Sweep", 87), ("Sweep", 90)]
    for key in key_list:
        m = matrices[key]
        rest, stack, bare, v = cache[key]
        new_frame = blended_frame(m, candidate_weights)
        weighted = transform(new_frame, rest)
        old_only = transform(blended_frame(m, weights), points + np.einsum("s,svj->vj", v * ~deep, offsets))
        weighted_old = transform(new_frame, points + np.einsum("s,svj->vj", v * ~deep, offsets))
        trials = {"all_current": stack, "no_hip": bare, "without_newest": old_only,
                  "weights_only": weighted, "weights_and_older_shapes": weighted_old,
                  "dual_quaternion": previous.dual_quaternion_skin(m, weights, rest)}
        if key in evaluations:
            base, frame, basis, target = evaluations[key]
            trials["retained_shapes_with_weights"] = base
            trials["candidate"] = base + np.einsum("vij,vj->vi", frame[:, :, :3], np.einsum("c,cvj->vj", basis, authored))
            trials["evaluated_target"] = target
        if key in (("Sitting", 16), ("Eggbeater", 8)):
            lbs, preserve = blender_skin_comparison(body, rest, names, m)
            trials["blender_armature_linear"] = lbs
            trials["blender_armature_preserve_volume"] = preserve
            active = patch > .18
            audit.setdefault("blender_skin_check", {})[f"{key[0]}-{key[1]}"] = {
                "linear_vs_unity_matrices_p95_mm": round(float(np.quantile(np.linalg.norm(lbs[active] - bare[active], axis=1), .95) * 1000), 3),
                "preserve_volume_vs_dual_quaternion_p95_mm": round(float(np.quantile(
                    np.linalg.norm(preserve[active] - trials["dual_quaternion"][active], axis=1), .95) * 1000), 3),
            }
        for axis, name in enumerate(("out", "rear", "up")):
            for shift in (-.018, .018):
                offset = np.zeros(3)
                offset[axis] = shift
                moved = local_pivot(m, slots, offset)
                trials[f"isolated_pivot_{name}_{shift * 1000:+.0f}mm"] = transform(blended_frame(moved, weights), rest)
        contact_region = (points[faces, 1].mean(axis=1) < -.025)
        result = {name: statistics(s, reference_area, faces, adjacency, crease, volume_faces) +
                  [intersections(s, faces, contact_region)] for name, s in trials.items()}
        audit["matched_trials"][f"{key[0]}-{key[1]}"] = result
        if key in (("Sitting", 16), ("Eggbeater", 8), ("Sweep", 90)):
            for name, surface in trials.items():
                variants[f"{key[0]}-{name}"] = surface
    np.savez_compressed(SCRATCH / "trials.npz", **variants)
    (EVIDENCE / "Structural-diagnostics.json").write_text(json.dumps(audit, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(audit["transition_fit"]))
    if "--candidate" in sys.argv:
        active = Path(bpy.data.filepath).resolve()
        baseline = (SCRATCH / "ProductionBaseline" / previous.SOURCE.name).resolve()
        if active not in (previous.SOURCE.resolve(), baseline) or not deep.any():
            raise ValueError("Load the active production Blend before creating the candidate.")
        changed = np.flatnonzero(np.any(delta != 0., axis=1))
        assert np.max(abs(candidate_weights.sum(axis=1) - 1.)) < 1e-5
        assert np.count_nonzero(candidate_weights, axis=1).max() <= 4
        for i in changed:
            for slot in slots:
                group = body.vertex_groups[slot]
                if candidate_weights[i, slot] > 0.:
                    group.add([int(i)], float(candidate_weights[i, slot]), "REPLACE")
                elif weights[i, slot] > 0.:
                    group.remove([int(i)])
        for key, remove in zip(shape_keys, retired):
            if remove:
                body.shape_key_remove(key)
        for name, correction in zip(("HipContour_L_Aquatic", "HipContour_L_Deep",
                                     "HipContour_R_Aquatic", "HipContour_R_Deep"), authored):
            key = body.shape_key_add(name=name, from_mix=False)
            key.data.foreach_set("co", (points + correction).ravel())
        assert np.array_equal(points, np.array([v.co[:] for v in body.data.vertices]))
        assert np.max(abs(weights_for_body(body)[1] - candidate_weights)) < 1e-7
        previous.export(SCRATCH / previous.FBX.name, [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(SCRATCH / active.name), compress=True)


if __name__ == "__main__":
    run()
