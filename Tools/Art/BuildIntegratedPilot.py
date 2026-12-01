"""Prepare the 33A.2 pilot from covered source geometry and its original UV map."""

import argparse
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from RefineBalancedAthlete import (
    ART, ATHLETE, ROOT, SOURCE, AnatomicalFit, Part, SHOULDER_DIRECTIONS,
    add_loaded_contact, add_shoulders, export, headgear, image_pixels, import_fbx,
    influence_sum, load_map, make_mesh, maps_for, material, neighbors, original_models,
    point_key, sampled_poses, skin_look, skin_surface,
    smooth, smooth_field, texel_coordinates, triangles, validate,
)

OUT = ART / "Integrated Pilot"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A2"
PALETTES = {
    "Navy": ("19365a", "19365a", "plain"),
    "Red": ("a72230", "a72230", "plain"),
    "White": ("e3e6e9", "e3e6e9", "plain"),
    "Black": ("202126", "202126", "plain"),
    "Stripes": ("183c66", "e8d5a0", "stripes"),
    "Two Tone": ("9c252d", "302134", "two-tone"),
    "Wave": ("173c63", "56aeb5", "wave"),
}


def color(hex_rgb):
    return np.array([int(hex_rgb[i:i+2], 16) / 255. for i in (0, 2, 4)])


def save_texture(name, pixels, data=False):
    height, width, _ = pixels.shape
    image = bpy.data.images.new(name, width, height, alpha=data)
    if data:
        image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    image.filepath_raw = str(OUT / (name + ".png"))
    image.file_format = "PNG"
    image.save()
    return image


def garment_maps(source, maps, palettes, logo_path):
    base = image_pixels(load_map(maps["baseColor"]))
    rough = image_pixels(load_map(maps["roughness"], True))
    h, w, _ = base.shape
    xyz = np.zeros((h, w, 3), dtype=np.float32)
    occupied = np.zeros((h, w), dtype=bool)
    region = np.zeros((h, w), dtype=bool)
    for triangle in source:
        texels = texel_coordinates(triangle, w, h)
        if texels is None:
            continue
        px, py, bary = texels
        occupied[py, px] = True
        points = np.array([p for p, _ in triangle])
        if points[:, 2].min() > 1.16 or points[:, 2].max() < .79 or np.abs(points[:, 0]).min() > .29:
            continue
        position = bary @ points
        inside = (np.abs(position[:, 0]) < .26) & (position[:, 2] > .80) & (position[:, 2] < 1.13)
        xyz[py[inside], px[inside]] = position[inside]
        region[py[inside], px[inside]] = True
    chroma = (base[:, :, 0] - base[:, :, 2]) / np.maximum(.01, base[:, :, 0] + base[:, :, 2])
    alpha = (1. - smooth_field(.245, .272, chroma)) * region * occupied
    covered = int((alpha > .99).sum())
    # Fill UV gutters with the same mapped artwork so bilinear filtering and mips
    # cannot recover the original gray between disjoint islands within the fabric.
    skin_margin = occupied & (alpha < .001)
    for _ in range(3):
        previous = skin_margin.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            skin_margin |= np.roll(previous, shift, axis)
    for _ in range(8):
        previous = alpha.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            nearby = np.roll(previous, shift, axis)
            take = ~occupied & ~skin_margin & (alpha < .001) & (nearby > .01)
            alpha[take] = nearby[take]
            xyz[take] = np.roll(xyz, shift, axis)[take]
    active = alpha > .001
    x, y, z = xyz[active].T
    influence = alpha[active, None]
    luminance = base[active, :3] @ np.array([.2126, .7152, .0722])
    # Remove the source's gray albedo while retaining low-contrast woven seams and creases.
    detail = np.clip(1. + (luminance - .475) * .76, .76, 1.19)
    side = np.abs(x)
    stripes = smooth_field(.148, .155, side) * (1. - smooth_field(.169, .176, side))
    wave_line = 1.028 + np.sin(x * 19. + (y > .02) * 1.2) * .024
    designs = {
        "plain": np.zeros_like(x),
        "stripes": stripes,
        "two-tone": smooth_field(1.011, 1.021, z),
        "wave": smooth_field(.011, .017, z - wave_line) * (1. - smooth_field(.035, .041, z - wave_line)),
    }
    # A small front-hip crest. Coordinates are body-space panel coordinates projected into each source UV.
    u, v = (x + .112) / .017, (z - 1.051) / .019
    logo = (np.maximum(np.abs(u), np.abs(v) + .38 * np.abs(u)) < .92) & (y < -.01)
    if logo_path:
        stamp = image_pixels(load_map(logo_path))
        sh, sw, _ = stamp.shape
        bounds = (np.abs(u) < 1.) & (np.abs(v) < 1.) & (y < -.01)
        logo_pixels = np.zeros((len(x), 4))
        logo_pixels[bounds] = stamp[((v[bounds] + 1.) * .5 * sh).astype(int),
                                    ((u[bounds] + 1.) * .5 * sw).astype(int)]
    images = {}
    for name, (primary, secondary, design) in palettes.items():
        blend = designs[design][:, None]
        rgb = (color(primary) * (1. - blend) + color(secondary) * blend) * detail[:, None]
        if name == "Wave":
            rgb[logo] = color("eadeb6")
            if logo_path:
                rgb = rgb * (1. - logo_pixels[:, 3:]) + logo_pixels[:, :3] * logo_pixels[:, 3:]
        packed = base.copy()
        packed[active, :3] = base[active, :3] * (1. - influence) + np.clip(rgb, 0., 1.) * influence
        assert np.array_equal(packed[~active], base[~active])
        images[name] = save_texture(name, packed)
    gloss = np.zeros_like(rough)
    gloss[:, :, 3] = np.clip(1. - rough[:, :, 0], .16, .38) * (1. - alpha) + .17 * alpha
    smoothness = save_texture("Fabric Smoothness", gloss, True)
    return images, smoothness, {"affectedTexels": int(active.sum()), "fullCoverageTexels": covered,
                                "paddingTexels": int((active & ~occupied).sum()),
                                "outsideMaskPixelsIdenticalBeforeEncoding": True}


def dual_transform(point, influences, transforms):
    real, dual = np.zeros(4), np.zeros(4)
    reference = None
    for name, weight in influences:
        pose = transforms[name]
        rotation = pose.to_quaternion().normalized()
        if reference is None:
            reference = rotation
        signed = weight if reference.dot(rotation) >= 0. else -weight
        translation = Quaternion((0., *pose.translation))
        real += signed * np.array(rotation)
        dual += .5 * signed * np.array(translation @ rotation)
    length = np.linalg.norm(real)
    rotation = Quaternion(real / length)
    translation = Quaternion(dual / length) @ rotation.conjugated()
    return rotation @ point + 2. * Vector((translation.x, translation.y, translation.z))


def shoulder_shapes(part, body, fit, loaded, samples, reflection):
    """Convert a local volume-preserving target to ordinary Unity blend shape deltas."""
    source = [Vector(p) for p in part.points]
    rest = [v.co.copy() for v in body.data.vertices]
    adjacency = neighbors(source, part.faces)
    weights = [[(body.vertex_groups[g.group].name, g.weight) for g in v.groups] for v in body.data.vertices]
    inverse_a = {name: matrix.inverted() for name, matrix in fit.reference.items()}
    rates = [smooth(.09, .156, abs(p.x)) * (1. - smooth(.313, .428, abs(p.x))) *
             smooth(1.16, 1.32, p.z) * (1. - smooth(1.53, 1.655, p.z)) for p in source]
    result = {}
    for side in ("l", "r"):
        patch = {i for i, p in enumerate(source) if (p.x > 0) == (side == "l") and rates[i] > .001}
        calibration = {"Lowered": "Lowered", "Forward": "Forward" + side.upper(),
                       "Elevated": "Elevated", "Loaded": "LoadedL"}
        for label in SHOULDER_DIRECTIONS:
            sampled = loaded if side == "r" and label == "Loaded" else sampled_poses(samples[calibration[label]])
            poses = dict.fromkeys(fit.bones, Matrix.Identity(4))
            poses.update({name: reflection @ pose @ reflection for name, pose in sampled.items()})
            relative = {name: poses[name] @ inv for name, inv in inverse_a.items()}
            gradients = {}
            extent = patch | {j for i in patch for j in adjacency[i]}
            original = {i: influence_sum(weights[i], poses) @ rest[i] for i in extent}
            surface = dict(original)
            for i in patch:
                linear = influence_sum(weights[i], poses)
                gradients[i] = linear.to_3x3().inverted()
                target = dual_transform(source[i], weights[i], relative)
                surface[i] = original[i].lerp(target, .52 * rates[i])
            # The one-ring edges carry source stretch limits. A Laplacian-only
            # fairing pass shrank deltoid detail and pinched the axilla further.
            links = {i: [(j, (source[j] - source[i]).length) for j in adjacency[i]] for i in patch}
            for _ in range(30):
                edited = dict(surface)
                for i in patch:
                    adjustment = Vector()
                    for j, target_length in links[i]:
                        edge = surface[j] - surface[i]
                        length = edge.length
                    if length > .000005:
                            keep = max(.89 * target_length, min(1.22 * target_length, length))
                            adjustment += edge * ((length - keep) / length)
                    delta = surface[i] + adjustment * (.85 * rates[i] / len(links[i])) - original[i]
                    limit = .046 * min(1., rates[i] * 2.5)
                    edited[i] = original[i] + delta.normalized() * min(limit, delta.length)
                surface = edited
            offsets = {}
            # Upright comparisons showed the corrected bind weights give a
            # smoother original silhouette than adding a large lowered morph.
            gain = {"Lowered": .10, "Forward": .72, "Elevated": .87, "Loaded": .54}[label]
            for i in patch:
                value = gradients[i] @ (surface[i] - original[i])
                offsets[i] = value.normalized() * min(value.length, .065) * gain
            result[f"Shoulder_{side.upper()}_{label}"] = {point_key(source[i]): offset for i, offset in offsets.items()}
    return result


def fit_cap(parts, points, faces, body):
    shell, numbers = (next(p for p in parts if p.name == name) for name in ("WaterPoloCap", "CapNumber"))
    tree = BVHTree.FromPolygons(points, faces, all_triangles=True)
    cloth = {i for p in shell.data.polygons if p.material_index == 0 for i in p.vertices}
    center = Vector((0., .016, 1.761))
    changes = []
    for v in shell.data.vertices:
        p = v.co.copy()
        if v.index in cloth:
            radial = (p - center).normalized()
            # Intersect from outside toward the skull, including the original short hair.
            hit, _, _, _ = tree.ray_cast(center + radial * .32, -radial, .32)
            if hit is not None and hit.z > 1.687 and (hit - p).length < .049:
                clearance = .0045
                edge = smooth(1.689, 1.735, p.z)
                v.co = p.lerp(hit + radial * clearance, edge)
                changes.append((p - v.co).length)
        else:
            if abs(p.x) > .082 and p.z > 1.68:
                ear = Vector((math.copysign(.09, p.x), .018, 1.725))
                shrink = smooth(.081, .11, abs(p.x)) * smooth(1.679, 1.71, p.z)
                xyz = Vector((.62, .79, .78))
                v.co = p.lerp(ear + Vector(tuple((p - ear)[i] * xyz[i] for i in range(3))), shrink)
            elif p.z < 1.69:
                chin = Vector((0., -.016, 1.686))
                radial = (p - chin).normalized()
                hit, _, _, _ = tree.ray_cast(chin + radial * .19, -radial, .19)
                if hit is not None and hit.z > 1.63 and (hit - p).length < .035 and (hit - p).dot(radial) > -.002:
                    v.co = hit + radial * .003
    # Place the printed side panels just outside the corresponding cloth.
    cloth_faces = [tuple(p.vertices) for p in shell.data.polygons if p.material_index == 0]
    cloth_tree = BVHTree.FromPolygons([v.co for v in shell.data.vertices], cloth_faces)
    for v in numbers.data.vertices:
        p = v.co.copy()
        direction = Vector((math.copysign(1., p.x), 0., 0.))
        hit, _, _, _ = cloth_tree.ray_cast(Vector((0., p.y, p.z)) + direction * .25, -direction, .25)
        v.co.x = hit.x + direction.x * .0018 if hit is not None else p.x * .94
    hair = body.shape_key_add(name="CappedHair", from_mix=False)
    recessed = []
    for vertex in body.data.vertices:
        p = vertex.co
        if p.z < 1.767:
            continue
        radial = (p - center).normalized()
        hit, _, _, _ = cloth_tree.ray_cast(center + radial * .22, -radial, .22)
        if hit is None:
            continue
        amount = min(.015, max(0., (p - hit).dot(radial) + .006))
        amount *= smooth(1.767, 1.798, p.z)
        if amount > .00005:
            hair.data[vertex.index].co -= radial * amount
            recessed.append(amount)
    return {"sampledClothVertices": len(changes), "maximumClothMoveM": max(changes),
            "recessedScalpVertices": len(recessed), "maximumScalpMoveM": max(recessed, default=0.)}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--palettes", type=Path, help="JSON mapping kit names to primary hex, secondary hex and design")
    parser.add_argument("--logo", type=Path, help="Small RGBA crest for the wave kit")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    OUT.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    path = dict(original_models())[ATHLETE]
    source = next(o for o in import_fbx(path) if o.type == "MESH")
    points = skin_surface(source)
    source_triangles = triangles(source.data, points)
    maps = maps_for(path)
    palettes = json.loads(args.palettes.read_text()) if args.palettes else PALETTES
    images, _, mask_report = garment_maps(source_triangles, maps, palettes, args.logo)
    normal = load_map(maps["normal"], True)
    skin = skin_look("Integrated matte kit", images["Navy"], normal)
    raw_skin = skin_look("Original Meshy", load_map(maps["baseColor"]), normal)
    previous = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT / "SourceAssets/SwimmerAnimation/character_ual.glb"))
    imported = set(bpy.context.scene.objects) - previous
    rig = next(o for o in imported if o.type == "ARMATURE")
    for obj in imported - {rig}:
        bpy.data.objects.remove(obj, do_unlink=True)
    recipe_path = Path(__file__).with_name("Athlete002Fit.json")
    recipe = json.loads(recipe_path.read_text())
    # The old minimum 14 mm chest-to-arm transition was too abrupt below the
    # deltoid. Spread the axilla and clavicle transition across the intact mesh.
    recipe["armSeparation"] = [.213, .025, 1.13, 1.24, .035, .039, 1.327, 1.477]
    fit = AnatomicalFit(rig, recipe, points, [tuple(e.vertices) for e in source.data.edges])
    part = Part("AthleteBody", [skin])
    for triangle in source_triangles:
        part.append([(p, uv, 0.) for p, uv in triangle], 0)
    body = make_mesh(part, fit)
    calibration = json.loads(Path(__file__).with_name("Athlete002LoadedGrip.json").read_text())
    loaded = sampled_poses(calibration)
    reflection = Matrix.Diagonal(Vector((-1., 1., 1., 1.)))
    samples = json.loads(Path(__file__).with_name("Athlete002ShoulderSamples.json").read_text())
    shapes = shoulder_shapes(part, body, fit, loaded, samples, reflection)
    add_shoulders(body, part, shapes)
    contact = add_loaded_contact(body, calibration, loaded)
    cap, _ = material("Fitted matte cap", (.027, .092, .26), .76)
    trim, _ = material("Ear guards and strap", (.051, .126, .32), .70)
    number, _ = material("Number carrier", (.052, .13, .40), .68)
    equipment = headgear(fit, cap, trim, number)
    cap_report = fit_cap(equipment, [Vector(p) for p in part.points], part.faces, body)
    part.materials = [raw_skin]
    part.name = "MeshyReference"
    raw = make_mesh(part)
    calibrated = make_mesh(part, fit, fit.reference)
    calibrated.name = "CalibratedReference"
    bpy.data.objects.remove(source, do_unlink=True)
    bpy.context.view_layer.update()
    parts = [body, *equipment]
    record = {"originalTriangles": len(source_triangles), "parts": validate(parts, fit), "rigBones": len(fit.bones),
              "mask": mask_report, "cap": cap_report, "loadedWristRelief": contact,
              "aPoseRoundTripMaxM": max(fit.roundtrip), "correctives": len(shapes) + 2}
    (EVIDENCE / "blender-geometry.json").write_text(json.dumps(record, indent=2))
    export(OUT / "IntegratedAthlete.fbx", [rig, *parts])
    export(OUT / "IntegratedReference.fbx", [raw, calibrated])
    raw.hide_set(True)
    calibrated.hide_set(True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A2.blend"))


if __name__ == "__main__":
    main()
