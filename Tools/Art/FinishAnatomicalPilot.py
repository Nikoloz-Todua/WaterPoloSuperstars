"""Build the Studio candidate from the approved editable 33A.3 baseline."""

import csv
import json
import math
from pathlib import Path
from types import SimpleNamespace
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from RefineBalancedAthlete import (ART, ATHLETE, ROOT, SOURCE, Part, export, image_pixels,
                                  load_map, maps_for, original_models, smooth, smooth_field,
                                  texel_coordinates, triangles)

OUT = ART / "Studio Pilot"
PROFILE = Path(__file__).with_name("Athlete002StudioHead.json")


def garment_mask(body):
    path = dict(original_models())[ATHLETE]
    albedo = image_pixels(load_map(maps_for(path)["baseColor"]))
    height, width, _ = albedo.shape
    occupied = np.zeros((height, width), dtype=bool)
    zone = np.zeros_like(occupied)
    stripe = np.zeros_like(occupied, dtype=np.float32)
    for face in triangles(body.data, [v.co.copy() for v in body.data.vertices]):
        covered = texel_coordinates(face, width, height)
        if covered is None:
            continue
        x, y, bary = covered
        occupied[y, x] = True
        position = bary @ np.array([v for v, _ in face])
        side, z = np.abs(position[:, 0]), position[:, 2]
        inside = (side < .26) & (z > .80) & (z < 1.13)
        zone[y, x] = inside
        stripe[y, x] = smooth_field(.136, .148, side) * (1. - smooth_field(.169, .180, side))
    chroma = (albedo[:, :, 0] - albedo[:, :, 2]) / np.maximum(.01, albedo[:, :, 0] + albedo[:, :, 2])
    alpha = (1. - smooth_field(.245, .272, chroma)) * zone * occupied
    stripe *= alpha > .001
    skin_margin = occupied & (alpha < .001)
    for _ in range(5):
        last = skin_margin.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            skin_margin |= np.roll(last, shift, axis)
    for _ in range(12):
        old, old_stripe = alpha.copy(), stripe.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            nearby = np.roll(old, shift, axis)
            take = ~occupied & ~skin_margin & (alpha < .001) & (nearby > .01)
            alpha[take] = nearby[take]
            stripe[take] = np.roll(old_stripe, shift, axis)[take]
    pixels = np.zeros_like(albedo)
    pixels[:, :, 0] = alpha
    pixels[:, :, 1] = stripe
    pixels[:, :, 3] = 1.
    image = bpy.data.images.new("Studio Garment Mask", width, height, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    image.filepath_raw = str(OUT / "Garment Mask.png")
    image.file_format = "PNG"
    image.save()
    return int((alpha > .01).sum())


def relax_recovery(body):
    """Reduce collapsed edges in the existing movement correctives only."""
    axis = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
    samples = {}
    path = ROOT / "docs/Evidence/Milestone33A3/unity-candidate-deformation.csv"
    with path.open(newline="") as file:
        for row in csv.DictReader(file):
            matrix = Matrix(tuple(tuple(float(row[f"m{i}{j}"]) for j in range(4)) for i in range(3)) +
                            ((0., 0., 0., 1.),))
            samples.setdefault((row["clip"], int(row["phase"])), {})[row["bone"]] = axis.inverted() @ matrix @ axis
    old_report = json.loads((ROOT / "docs/Evidence/Milestone33A3/anatomical-bind.json").read_text())
    vertices = [v.co.copy() for v in body.data.vertices]
    neighbors = [[] for _ in vertices]
    for a, b in (edge.vertices for edge in body.data.edges):
        length = (vertices[a] - vertices[b]).length
        neighbors[a].append((b, length))
        neighbors[b].append((a, length))
    summary = {}
    for shape in body.data.shape_keys.key_blocks:
        if shape.name.endswith(("Lowered", "Basis")):
            continue
        pose = samples[tuple(old_report["correctives"][shape.name]["pose"])]
        sign = 1 if "_L_" in shape.name else -1
        skin, sampled, weights = {}, {}, {}
        for vertex in body.data.vertices:
            point = vertex.co
            if not (.08 < sign * point.x < .45 and 1.25 < point.z < 1.68):
                continue
            group = [(body.vertex_groups[g.group].name, g.weight) for g in vertex.groups]
            if any(bone not in pose for bone, _ in group):
                continue
            deform = sum((pose[bone] * amount for bone, amount in group), Matrix(((0.,)*4,)*4))
            i = vertex.index
            skin[i] = deform
            sampled[i] = deform @ shape.data[i].co
            weights[i] = (smooth(.11, .19, sign * point.x) * (1. - smooth(.33, .41, sign * point.x)) *
                          smooth(1.30, 1.39, point.z) * (1. - smooth(1.54, 1.65, point.z)))
        target = {i: p.copy() for i, p in sampled.items()}
        for _ in range(16):
            next_target = dict(target)
            for i, p in target.items():
                if weights[i] < .01:
                    continue
                correction = Vector((0, 0, 0))
                count = 0
                for j, rest in neighbors[i]:
                    if j not in target:
                        continue
                    edge = target[j] - p
                    length = edge.length
                    if length > 1e-6:
                        correction += edge * ((length - max(.86 * rest, min(1.20 * rest, length))) / length)
                        count += 1
                if count:
                    delta = p + correction * (.72 * weights[i] / count) - sampled[i]
                    next_target[i] = sampled[i] + delta.normalized() * min(delta.length, .014)
            target = next_target
        largest = 0.
        for i, point in target.items():
            delta = skin[i].to_3x3().inverted_safe() @ (point - sampled[i])
            size = min(delta.length, .016)
            shape.data[i].co += delta.normalized() * size
            largest = max(largest, size)
        summary[shape.name] = largest
    return summary


def fit_cap(body, rig, profile):
    points = [v.co.copy() for v in body.data.vertices]
    skull = BVHTree.FromPolygons(points, [tuple(p.vertices) for p in body.data.polygons])
    center = Vector(profile["shellCenter"])
    cloth, guard, number = [bpy.data.materials.new(name) for name in ("Cap Cloth", "Cap Trim", "Cap Numbers")]
    shell, printing = Part("WaterPoloCap", [cloth, guard]), Part("CapNumber", [number])

    def face(part, points, slot=0, uvs=None):
        uv = uvs or [(0., 0.)] * len(points)
        part.append([(point, tex, 0.) for point, tex in zip(points, uv)], slot)

    def surface(direction, clearance, mesh=skull):
        hit, _, _, _ = mesh.ray_cast(center + direction * .25, -direction, .25)
        if hit is None:
            raise ValueError("Head fit ray missed at " + str(direction))
        return hit + direction * clearance

    def direction(polar, angle):
        return Vector((math.sin(polar) * math.sin(angle), -math.sin(polar) * math.cos(angle), math.cos(polar)))

    segments, rings = 64, 20
    crown = [surface(Vector((0, 0, 1)), profile["clothClearance"])]
    for i in range(1, rings + 1):
        for j in range(segments):
            angle = math.tau * j / segments
            rear = (1. - math.cos(angle)) / 2.
            side = math.sin(angle) ** 2
            limit = math.radians(profile["browAngle"] + profile["rearDrop"] * rear + profile["sideDrop"] * side)
            crown.append(surface(direction(limit * i / rings, angle), profile["clothClearance"]))
    for j in range(segments):
        following = (j + 1) % segments
        face(shell, [crown[0], crown[1 + j], crown[1 + following]])
        for i in range(rings - 1):
            lo, hi = 1 + i * segments, 1 + (i + 1) * segments
            face(shell, [crown[lo+j], crown[hi+j], crown[hi+following], crown[lo+following]])
    cloth_tree = BVHTree.FromPolygons([Vector(p) for p in shell.points], shell.faces)

    for sign in (-1, 1):
        ear = Vector(profile["earCenter"])
        ear.x *= sign
        contour = []
        for radius, depth in ((1., 0.), (.93, .007), (.70, .016), (.29, .019)):
            contour.append([ear + Vector((sign * depth, .032 * radius * math.cos(a * math.tau / 24),
                                          .037 * radius * math.sin(a * math.tau / 24))) for a in range(24)])
        for i in range(len(contour) - 1):
            for j in range(24):
                k = (j + 1) % 24
                quad = [contour[i][j], contour[i][k], contour[i+1][k], contour[i+1][j]]
                face(shell, quad if sign > 0 else quad[::-1], 1)
        for j in range(24):
            tri = [contour[-1][j], contour[-1][(j+1)%24], ear + Vector((.020 * sign, 0, 0))]
            face(shell, tri if sign > 0 else tri[::-1], 1)

        # Project the printed panel onto the curved cloth instead of floating it.
        print_grid = []
        near, far, bottom, top = profile["printBounds"]
        for y in range(5):
            for x in range(9):
                p = Vector((sign * .14, near + (far - near) * x / 8, bottom + (top - bottom) * y / 4))
                p, _, _, _ = cloth_tree.ray_cast(p, Vector((-sign, 0, 0)), .14)
                if p is None:
                    raise ValueError("Number panel exceeds the crown")
                print_grid.append(p + Vector((.0012 * sign, 0, 0)))
        for y in range(4):
            for x in range(8):
                ids = (y*9+x, y*9+x+1, (y+1)*9+x+1, (y+1)*9+x)
                if sign < 0:
                    ids = ids[::-1]
                face(printing, [print_grid[i] for i in ids],
                     uvs=[((i%9)/8 if sign < 0 else 1.-(i%9)/8, (i//9)/4) for i in ids])

    # One continuous strap, with tapered ends inserted into the two guards.
    half_strap = profile["strapFromLeftGuard"]
    strap = [Vector(point) for point in half_strap] + [Vector((-x, y, z)) for x, y, z in reversed(half_strap[:-1])]
    cross_sections = []
    for i, p in enumerate(strap):
        tangent = (strap[min(i+1, len(strap)-1)] - strap[max(0, i-1)]).normalized()
        normal = (p - Vector((0., 0., 1.706))).normalized()
        across = tangent.cross(normal).normalized()
        cross_sections.append([p + across * (.005 * math.cos(a * math.tau / 8)) +
                               normal * (.0017 * math.sin(a * math.tau / 8)) for a in range(8)])
    for a, b in zip(cross_sections, cross_sections[1:]):
        for j in range(8):
            k = (j+1)%8
            face(shell, [a[j], b[j], b[k], a[k]], 1)

    hair = body.shape_key_add(name="CappedHair", from_mix=False)
    hair.value = 0.
    for vertex in body.data.vertices:
        if vertex.co.z < 1.801:
            continue
        radial = (vertex.co - center).normalized()
        hit, _, _, _ = cloth_tree.ray_cast(center + radial * .25, -radial, .25)
        if hit is None:
            continue
        displacement = min(.007, max(0., (vertex.co - hit).dot(radial) + .0036))
        hair.data[vertex.index].co -= radial * displacement * smooth(1.801, 1.824, vertex.co.z)
    fit = SimpleNamespace(rig=rig)
    return [shell.create(fit, headgear=True), printing.create(fit, headgear=True)]


if __name__ == "__main__":
    bpy.context.preferences.filepaths.save_version = 0
    OUT.mkdir(parents=True, exist_ok=True)
    evidence = ROOT / "docs/Evidence/Milestone33A3B"
    evidence.mkdir(parents=True, exist_ok=True)
    body = bpy.data.objects["AthleteBody"]
    rig = body.parent
    report = {"correctiveDeltaMeters": relax_recovery(body), "coveredTexels": garment_mask(body)}
    cap = fit_cap(body, rig, json.loads(PROFILE.read_text()))
    report["triangles"] = {}
    for obj in [body, *cap]:
        obj.data.calc_loop_triangles()
        report["triangles"][obj.name] = len(obj.data.loop_triangles)
    export(OUT / "StudioAthlete.fbx", [rig, body, *cap])
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A3B.blend"))
    (evidence / "asset-build.json").write_text(json.dumps(report, indent=2) + "\n")
