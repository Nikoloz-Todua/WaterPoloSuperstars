"""Fit an athlete-specific grip to the actual skin and Unity bind frames.

Run ProfessionalBallHandlingVerification.Audit in Unity, then use Blender 5.2
background Python with the editable body. --refit-skin stages a Blend and FBX
in Temp with the finger weights corrected. --write exports the grip calibration.
"""
import csv
from heapq import heappop, heappush
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.kdtree import KDTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from RefineAthleteLowerBody import weights_for_body

ROOT = Path(__file__).resolve().parents[2]
SCRATCH = ROOT / "Temp/Wps33A5B"
RADIUS = .110
DIGITS = ("thumb", "index", "middle", "ring", "pinky")


def unit(value):
    return value / max(1e-9, np.linalg.norm(value))


def vector(value):
    return dict(zip("xyz", np.round(value, 8).tolist()))


def read_hand(side, body, groups, weights):
    rows = [row for row in csv.DictReader((SCRATCH / "hand-joints.csv").open()) if row["side"] == side]
    joints = {row["bone"]: np.vstack((np.array([[float(row[f"m{i}{j}"]) for j in range(4)]
                                               for i in range(3)]), [0., 0., 0., 1.])) for row in rows}
    names = [row["bone"] for row in rows]
    parent = dict((row["bone"], row["parent"]) for row in rows)
    surface = [row for row in csv.DictReader((SCRATCH / "hand-surface.csv").open()) if row["side"] == side]
    coords = np.array([[float(row[k]) for k in "xyz"] for row in surface])
    ids = np.array([int(row["index"]) for row in surface])
    tree = KDTree(len(body.data.vertices))
    for vertex in body.data.vertices:
        tree.insert(vertex.co, vertex.index)
    tree.balance()
    source = np.array([[float(row["mesh_" + k]) for k in "xyz"] for row in surface]) * [-1., 1., 1.]
    matches = [tree.find(Vector(point)) for point in source]
    mapping = np.array([match[1] for match in matches])
    error = max(match[2] for match in matches)
    if error > .00005:
        raise ValueError(f"Unity and Blender bind surface reference differs by {error:.6f} m.")
    local_weights = np.zeros((len(ids), len(names)))
    for index, name in enumerate(names):
        if name in groups:
            local_weights[:, index] = weights[mapping, groups.index(name)]
    vertices = {int(source_id): i for i, source_id in enumerate(mapping)}
    edges = np.array([(vertices[a], vertices[b]) for edge in body.data.edges for a, b in (edge.vertices[:],)
                      if a in vertices and b in vertices])
    return names, parent, joints, ids, coords, local_weights, edges, mapping


def ease(lo, hi, value):
    t = np.clip((value - lo) / (hi - lo), 0., 1.)
    return t * t * (3. - 2. * t)


def connected_regions(mask, neighbors):
    unseen = set(np.flatnonzero(mask))
    regions = []
    while unseen:
        region = [min(unseen)]
        unseen.remove(region[0])
        for current in region:
            for other, _ in neighbors[current]:
                if other in unseen:
                    unseen.remove(other)
                    region.append(other)
        regions.append(region)
    return regions


def surface_distance(seeds, neighbors):
    distance = np.full(len(neighbors), np.inf)
    queue = [(0., i) for i in seeds]
    for i in seeds:
        distance[i] = 0.
    while queue:
        cost, vertex = heappop(queue)
        if cost != distance[vertex]:
            continue
        for other, length in neighbors[vertex]:
            candidate = cost + length
            if candidate < distance[other]:
                distance[other] = candidate
                heappush(queue, (candidate, other))
    return distance


def refit_skin(side, body, groups, weights):
    names, _, joints, _, points, local, edges, mapping = read_hand(side, body, groups, weights)
    index, little = (joints[f"{digit}_01_{side}"][:3, 3] for digit in ("index", "pinky"))
    forward = unit(index + little)
    across = unit(index - little - forward * np.dot(forward, index - little))
    along, lateral = points @ forward, points @ across
    angle = np.cross(forward, across)
    outward = points @ angle * (1 if side == "r" else -1)
    neighbors = [[] for _ in points]
    for a, b in edges:
        length = np.linalg.norm(points[a] - points[b])
        neighbors[a].append((b, length))
        neighbors[b].append((a, length))

    # Separate actual tips on the surface before tracing each digit back to its web.
    # Nearest bind bones alone misidentify the longer and laterally offset fingers.
    finger_seeds = [r for r in connected_regions((along > .150) & (outward < .004), neighbors) if len(r) >= 12]
    finger_seeds.sort(key=lambda r: lateral[r].mean(), reverse=True)
    if len(finger_seeds) != 4:
        raise ValueError(f"Expected four finger tips for {side}, found {[len(r) for r in finger_seeds]}.")
    thumb_seed = np.flatnonzero((along > .117) & (lateral > .060) & (outward > .003))
    if len(thumb_seed) < 12:
        raise ValueError(f"Missing thumb tip for {side}.")
    palm = names.index(f"hand_{side}")
    shares = local.sum(axis=1)
    # Unity duplicates vertices at seams. Use the connected source vertex for
    # each duplicate so seam vertices cannot receive a different digit label.
    representatives = {int(vertex): i for i, vertex in enumerate(mapping)}
    representative = [representatives[int(vertex)] for vertex in mapping]
    distances = np.array([surface_distance(s, neighbors) for s in (thumb_seed, *finger_seeds)])
    labels = np.argmin(distances[:, representative], axis=0)
    connected = np.isfinite(distances[:, representative].min(axis=0))
    replaced = np.zeros_like(local)
    replaced[:, palm] = shares
    for i, digit in enumerate(DIGITS):
        part = np.flatnonzero((labels == i) & connected & (shares > .99999))
        slots = [names.index(f"{digit}_0{k}_{side}") for k in (1, 2, 3)]
        centers = np.array([joints[names[s]][:3, 3] for s in slots])
        direction = unit(centers[2] - centers[0]) if i == 0 else forward
        start, mid, end = centers @ direction
        location = points[part] @ direction
        if i == 0:
            # Keep the thenar pad attached to the palm at the thumb base.
            mcp = (ease(start + .012, mid + .006, location) * ease(.039, .068, lateral[part]) *
                   ease(-.007, .009, outward[part]))
            offset = 0.
        else:
            offset = (.009, .012, .009, .010)[i - 1]
            mcp = ease(start - .010, start + .030, location)
        pip = ease(mid + offset - .012, mid + offset + .013, location)
        dip = ease(end + offset - .010, end + offset + .011, location)
        replaced[part, palm] -= shares[part] * mcp
        replaced[np.ix_(part, slots)] = shares[part, None] * np.column_stack(
            (mcp * (1. - pip), mcp * pip * (1. - dip), mcp * pip * dip))

    slots = [groups.index(name) for name in names if name in groups]
    used = [names.index(groups[slot]) for slot in slots]
    changed = np.flatnonzero(connected & (shares > .99999) & (np.max(abs(replaced - local), axis=1) > .002))
    visited = set()
    for i in changed:
        vertex = int(mapping[i])
        if vertex in visited:
            continue
        visited.add(vertex)
        values = replaced[i, used]
        values /= values.sum()
        for slot, value in zip(slots, values):
            if value > 1.e-6:
                body.vertex_groups[slot].add([vertex], float(value), "REPLACE")
            elif weights[vertex, slot] > 0.:
                body.vertex_groups[slot].remove([vertex])
    return len(visited)


def classify(side, names, joints, ids, points, weights):
    hand = weights[:, names.index("hand_" + side)]
    index = joints[f"index_01_{side}"][:3, 3]
    little = joints[f"pinky_01_{side}"][:3, 3]
    distal = unit((index + little) * .5)
    normal = unit(np.cross(distal, index - little)) * (1 if side == "r" else -1)
    across = unit(np.cross(normal, distal))
    length = np.dot(index + little, distal) * .5
    width = abs(np.dot(index - little, across))
    palm = ((hand > .5) & (points @ distal > length * .26) & (points @ distal < length * 1.10)
            & (abs(points @ across) < width * .55))
    metrics = {"palm": ids[palm]}
    subsets = {}
    for digit in DIGITS:
        names_in_digit = [name for name in names if name.startswith(digit + "_")]
        slots = [names.index(name) for name in names_in_digit]
        dominance = weights[:, slots].sum(axis=1)
        mask = dominance > .49
        last = joints[names_in_digit[-2]][:3, 3]
        tip = joints[names_in_digit[-1]][:3, 3]
        along = (points - last) @ unit(tip - last)
        # Use the distal visible skin, since some leaf markers extend past the mesh.
        at_tip = mask & (along >= np.quantile(along[mask], .72))
        metrics[digit] = ids[mask]
        metrics[digit + "_tip"] = ids[at_tip]
        subsets[digit] = (slots, mask, at_tip)
    if any(len(group) < 3 for group in metrics.values()):
        raise ValueError(f"Hand regions missing on {side}: {[(k, len(v)) for k, v in metrics.items()]}")
    return distal, normal, across, length, width, palm, metrics, subsets


def axis_rotate(axis, degrees):
    return np.array(Quaternion(Vector(axis), np.radians(degrees)).to_matrix())


def fit_digit(digit, points, w, slots, mask, tip, names, parent, joints, normal, center, edges, surface=False):
    local = []
    for k, slot in enumerate(slots):
        name = names[slot]
        bind = joints[name]
        prior = joints[parent[name]]
        transform = np.linalg.inv(prior) @ bind
        if k < 3:
            shaft = unit(joints[names[slots[k + 1]]][:3, 3] - bind[:3, 3])
            curl = prior[:3, :3].T @ unit(np.cross(shaft, normal))
            spread = prior[:3, :3].T @ normal
        else:
            curl, spread = None, None
        local.append((bind, transform, curl, spread))
    influence = w[:, slots].sum(axis=1)
    patch_edges = edges[(influence[edges].max(axis=1) > .24) & (influence[edges].min(axis=1) > .015)]
    extent = mask.copy()
    extent[patch_edges.ravel()] = True
    selection = points[extent]
    weights = w[extent][:, slots]
    measured = mask[extent]
    tip_subset = tip[extent]
    remap = np.cumsum(extent) - 1
    a, b = remap[patch_edges].T
    bind_lengths = np.linalg.norm(selection[b] - selection[a], axis=1)
    useful = bind_lengths > .0025
    a, b, bind_lengths = a[useful], b[useful], bind_lengths[useful]
    bind_points = [((selection - bind[:3, 3]) @ bind[:3, :3]) for bind, _, _, _ in local]

    def skin(params):
        before = joints[parent[names[slots[0]]]]
        result = selection * (1. - weights.sum(axis=1, keepdims=True))
        for k, ((_, transform, curl, spread), points) in enumerate(zip(local, bind_points)):
            m = transform.copy()
            if k < 3:
                bend = axis_rotate(curl, params[k])
                if k == 0:
                    bend = axis_rotate(spread, params[3]) @ bend
                m[:3, :3] = bend @ m[:3, :3]
            before = before @ m
            result += (points @ before[:3, :3].T + before[:3, 3]) * weights[:, k, None]
        return result

    hand_sign = 1 if names[slots[0]].endswith("_r") else -1
    fan = hand_sign * dict(thumb=0., index=7., middle=1., ring=-4., pinky=-9.)[digit]
    preferred = np.array([14., 13., 8., 0.] if digit != "thumb" else [10., 12., 8., -4.])
    limits = np.array([[0., 44.], [0., 43.], [0., 32.], [-18., 18.]])
    if digit != "thumb":
        limits[3] = [-9., 9.]
    if surface:
        preferred = np.array([16., 13., 9., fan] if digit != "thumb" else [5., 12., 10., -8. * hand_sign])
        # The open side digits support a broader base at water level. The
        # optimizer absorbs the changed lateral reach through flexion.
        spread = preferred[3]
        limits[3] = [spread - 2.5, spread + 2.5]

    def cost(angles):
        posed = skin(angles)
        residual = (np.linalg.norm(posed - center, axis=1) - RADIUS) * 1000.
        penetration = np.maximum(0., .55 - residual[measured])
        pad = np.quantile(np.abs(residual[tip_subset]), .20)
        regularization = np.sum((angles - preferred) ** 2) + 1.5 * np.sum(np.diff(angles[:3]) ** 2)
        ratio = np.linalg.norm(posed[b] - posed[a], axis=1) / bind_lengths
        stretch = np.maximum(0., ratio - 1.26)
        crease = np.maximum(0., .70 - ratio)
        distortion = 23. * np.quantile(stretch, .96) ** 2 + 32. * np.mean(stretch ** 2 + crease ** 2)
        return (3. * penetration.max() ** 2 + 4. * (penetration ** 2).mean() +
                pad ** 2 * .52 + regularization * .012 + distortion)

    best = preferred.copy()
    winner = cost(best)
    for step in (9., 4., 2., 1., .5):
        for _ in range(6):
            improved = False
            for dim in range(4):
                for sign in (-1., 1.):
                    candidate = best.copy()
                    candidate[dim] = np.clip(candidate[dim] + sign * step, *limits[dim])
                    score = cost(candidate)
                    if score < winner - 1e-7:
                        winner, best, improved = score, candidate, True
            if not improved:
                break
    fitted = skin(best)
    distance = np.linalg.norm(fitted - center, axis=1) - RADIUS
    edge_ratio = np.linalg.norm(fitted[b] - fitted[a], axis=1) / bind_lengths
    report = {
        "min_surface_mm": round(float(distance[measured].min() * 1000), 2),
        "closest_tip_mm": round(float(distance[tip_subset][np.argmin(abs(distance[tip_subset]))] * 1000), 2),
        "pad_vertices_within_3mm": int((abs(distance[tip_subset]) <= .003).sum()),
        "edge_length_p95_ratio": round(float(np.quantile(edge_ratio, .95)), 3),
        "angles_deg": best.tolist(),
    }
    fit = []
    for k in range(3):
        rest = Matrix(local[k][1]).to_quaternion().normalized()
        # A representative skin point on each phalanx provides a cheap early
        # follow-through clearance check in Unity. Favor vertices whose skin
        # follows this bone closely.
        candidates = np.flatnonzero(measured & (weights[:, k] >= .65))
        if not candidates.size:
            candidates = np.flatnonzero(measured & (weights[:, k] >= weights[measured, k].max() - .015))
        pad_vertex = candidates[np.argmin(distance[candidates])]
        fit.append(dict(bone=names[slots[k]], curlAxis=vector(local[k][2]), spreadAxis=vector(local[k][3]),
                        rest=dict(x=rest.x, y=rest.y, z=rest.z, w=rest.w),
                        curl=float(best[k]), spread=float(best[3]) if k == 0 else 0.,
                        openSpread=fan if k == 0 else 0., clearancePoint=vector(bind_points[k][pad_vertex])))
    return fit, report, winner


def fit(side, body, names, weights):
    names, parent, joints, ids, points, w, edges, _ = read_hand(side, body, names, weights)
    distal, normal, across, length, width, palm, metrics, subsets = classify(side, names, joints, ids, points, w)
    best = None
    for along in (.78, .91, 1.04, 1.16):
        for offset in (-.10, 0., .10, .20):
            tangent = distal * length * along + across * width * offset
            plane = points[palm] @ normal
            radial = points[palm] - tangent - plane[:, None] * normal
            excess = RADIUS ** 2 - (radial ** 2).sum(axis=1)
            contact = (plane + np.sqrt(np.maximum(0., excess))).max()
            center = tangent + (contact + .001) * normal
            shapes, scores, cost = [], {}, 0.
            for digit, (slots, mask, tip) in subsets.items():
                shape, score, error = fit_digit(digit, points, w, slots, mask, tip, names, parent, joints, normal, center, edges)
                shapes.extend(shape)
                scores[digit] = score
                cost += error
            if best is None or cost < best[0]:
                best = (cost, center, shapes, scores)
    _, center, shapes, scores = best
    surface_best = None
    for along in (.91, 1.04, 1.16):
        for offset in (-.10, 0., .10, .20):
            tangent = distal * length * along + across * width * offset
            plane = points[palm] @ normal
            radial = points[palm] - tangent - plane[:, None] * normal
            contact = (plane + np.sqrt(np.maximum(0., RADIUS ** 2 - (radial ** 2).sum(axis=1)))).max()
            water_center = tangent + (contact + .001) * normal
            water_shapes, water_scores, water_cost = [], {}, 0.
            for digit, (slots, mask, tip) in subsets.items():
                shape, score, error = fit_digit(digit, points, w, slots, mask, tip, names, parent,
                                                joints, normal, water_center, edges, surface=True)
                water_shapes.extend(shape)
                water_scores[digit] = score
                water_cost += error
            if surface_best is None or water_cost < surface_best[0]:
                surface_best = (water_cost, water_center, water_shapes, water_scores)
    _, water_center, water_shapes, water_scores = surface_best
    for joint, water_joint in zip(shapes, water_shapes):
        joint.update(surfaceCurl=water_joint["curl"], surfaceSpread=water_joint["spread"])
    report = {"bind_palm_length_mm": round(float(length * 1000), 2),
              "bind_knuckle_width_mm": round(float(width * 1000), 2),
              "bind_finger_reach_mm": round(float((points @ distal).max() * 1000), 2),
              "samples": {name: len(group) for name, group in metrics.items()},
              "fit": scores, "surface_fit": water_scores}
    with (SCRATCH / ("right-hand-regions.csv" if side == "r" else "left-hand-regions.csv")).open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(("region", "index"))
        for name, group in metrics.items():
            writer.writerows((name, vertex) for vertex in group)
    thumb = joints[f"thumb_01_{side}"][:3, 3]
    thumb_side = across if np.dot(thumb, across) > 0. else -across
    return {"palm": vector(center - normal * RADIUS), "surfacePalm": vector(water_center - normal * RADIUS),
            "hasSurfaceFit": True, "palmNormal": vector(normal),
            "fingerDirection": vector(distal), "thumbSide": vector(thumb_side), "joints": shapes}, report


def main():
    body = bpy.data.objects["AthleteBody"]
    groups, weights = weights_for_body(body)
    calibration, measurements = {}, {}
    refit = "--refit-skin" in sys.argv
    for side, name in (("r", "right"), ("l", "left")):
        changed = refit_skin(side, body, groups, weights) if refit else 0
        groups, weights = weights_for_body(body)
        calibration[name], measurements[name] = fit(side, body, groups, weights)
        if refit:
            measurements[name]["reweighted_vertices"] = changed
    (SCRATCH / "Grip-fit.json").write_text(json.dumps(measurements, indent=2) + "\n")
    if "--write" in sys.argv:
        art = ROOT / "Tools/Art/Athlete002BallGrip.json"
        art.write_text(json.dumps(calibration, indent=2) + "\n")
    if refit:
        from RefineBalancedAthlete import export
        rig = body.find_armature()
        export(SCRATCH / "StudioAthleteArticulation.fbx",
               [rig, body, bpy.data.objects["WaterPoloCap"], bpy.data.objects["CapNumber"]])
        filepath = Path(bpy.data.filepath)
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(SCRATCH / filepath.name), compress=True)
        (SCRATCH / "Athlete002BallGrip.json").write_text(json.dumps(calibration, indent=2) + "\n")
    print(json.dumps(measurements))


if __name__ == "__main__":
    main()
