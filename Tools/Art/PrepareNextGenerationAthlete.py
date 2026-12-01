"""Produce a reviewable, rig-bound athlete from read-only Meshy inputs and a fit recipe."""

import argparse
from collections import Counter
import json
import math
from pathlib import Path
import shutil
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from InspectAthleteSources import EVIDENCE, ROOT, SOURCE, aim, area, bounds, import_fbx, maps_for, original_models


def smooth(lo, hi, value):
    t = max(0., min(1., (value - lo) / (hi - lo)))
    return t * t * (3. - 2. * t)


def normalized(weights):
    best = sorted(((name, value) for name, value in weights.items() if value > .0001),
                  key=lambda item: -item[1])[:4]
    total = sum(value for name, value in best)
    if not total:
        raise ValueError("No valid skin influence")
    return [(name, value / total) for name, value in best]


def remap(p, start, end, dest, dest_end):
    axis = (end - start).normalized()
    along = (p - start).dot(axis)
    radial = p - start - axis * along
    return dest.lerp(dest_end, along / (end - start).length) + axis.rotation_difference(
        (dest_end - dest).normalized()) @ radial


def segment_map(start, end, dest, dest_end):
    axis = (end - start).normalized()
    magnification = (dest_end - dest).length / (end - start).length
    scale = Matrix.Identity(3)
    for i in range(3):
        for j in range(3):
            scale[i][j] += (magnification - 1.) * axis[i] * axis[j]
    rotation = axis.rotation_difference((dest_end - dest).normalized()).to_matrix() @ scale
    matrix = rotation.to_4x4()
    matrix.translation = dest - rotation @ start
    return matrix


class Fit:
    def __init__(self, rig, options):
        self.rig = rig
        self.options = options
        self.arm_separation = options["armSeparation"]
        self.bones = {b.name: rig.matrix_world @ b.head_local for b in rig.data.bones}
        self.arm_pose = {}
        for side, sign in (("l", 1), ("r", -1)):
            source = [Vector((p[0] * sign, p[1], p[2])) for p in options["arm"]]
            names = [f"{name}_{side}" for name in ("upperarm", "lowerarm", "hand", "middle_04_leaf")]
            target = [self.bones[name] for name in names]
            maps = [segment_map(target[i], target[i+1], source[i], source[i+1]) for i in range(2)]
            axis, source_axis = target[3] - target[2], source[3] - source[2]
            rest = self.hand_frame(axis, self.bones[f"index_01_{side}"] - self.bones[f"pinky_01_{side}"])
            raw = self.hand_frame(source_axis, Vector(options["thumbSide"]))
            stretch = Matrix.Diagonal(Vector((source_axis.length / (axis.length * .92), 1., 1.)))
            hand_linear = raw @ stretch @ rest.transposed()
            hand_matrix = hand_linear.to_4x4()
            hand_matrix.translation = source[2] - hand_linear @ target[2]
            self.arm_pose[side] = (source, names, maps + [hand_matrix], hand_matrix.inverted())

    def chain(self, point, source, target, widths):
        anchors = [self.bones[name] for name in target]
        levels = [(point - source[i]).dot((source[i + 1] - source[i - 1]).normalized()) for i in (1, 2)]
        elbow, wrist = [smooth(-width, width, level) for width, level in zip(widths, levels)]
        shares = (1. - elbow, elbow * (1. - wrist), elbow * wrist)
        posed = Vector((0, 0, 0))
        weights = {}
        for i, share in enumerate(shares):
            if share <= 0:
                continue
            result = remap(point, source[i], source[i + 1], anchors[i], anchors[i + 1])
            weights[target[i]] = share
            posed += result * share
        return posed, weights

    @staticmethod
    def hand_frame(axis, thumb):
        axis = axis.normalized()
        transverse = (thumb - axis * thumb.dot(axis)).normalized()
        return Matrix((axis, transverse, axis.cross(transverse))).transposed()

    def finger_weights(self, result, target, side):
        wrist = self.bones[target[2]]
        index = self.bones[f"index_01_{side}"]
        pinky = self.bones[f"pinky_01_{side}"]
        axis = self.bones[f"middle_04_leaf_{side}"] - wrist
        rest = self.hand_frame(axis, index - pinky)
        local = rest.transposed() @ (result - wrist)
        nearest = []
        for digit in ("thumb", "index", "middle", "ring", "pinky"):
            names = [f"{digit}_0{i}_{side}" for i in (1, 2, 3)] + [f"{digit}_04_leaf_{side}"]
            for a, b in zip(names, names[1:]):
                origin, end = self.bones[a], self.bones[b]
                segment = end - origin
                phase = max(0., min(1., (result - origin).dot(segment) / segment.length_squared))
                distance = (result - (origin + segment * phase)).length
                nearest.append((distance, a, digit))
        distance, finger, digit = min(nearest)
        if digit == "thumb":
            activation = smooth(.039, .072, local.x) * smooth(.022, .047, local.y)
        else:
            activation = smooth(.089, .133, local.x)
        activation *= 1. - smooth(.022, .056, distance)
        return {target[2]: 1. - activation, finger: activation}

    def bind(self, point):
        x, y, z = point
        ax, sign = abs(x), (1 if x >= 0 else -1)
        side = "l" if sign == 1 else "r"
        leg_source = [Vector((p[0] * sign, p[1], p[2])) for p in self.options["leg"]]

        # Armpit boundary follows the pilot's measured silhouette. Avoid pulling ribs out into the arm.
        center_x, low_x, low_z, high_z, half_gap, bridge, bridge_z, shoulder_z = self.arm_separation
        center = center_x + low_x * (1. - smooth(low_z, high_z, z))
        blend = half_gap + bridge * smooth(bridge_z, shoulder_z, z)
        arm = smooth(center - blend, center + blend, ax)
        arm *= smooth(.77, .83, z)
        leg = (1. - smooth(.79, 1.025, z)) * smooth(.013, .108, ax)
        if z < .79:
            leg = max(leg, 1. - smooth(.72, .79, z))
        leg *= 1. - arm
        core = 1. - arm - leg
        # Calibrate shoulders and pelvis independently while keeping the approved head surface unchanged.
        torso = point + Vector((0, 0, -.025 * smooth(1.18, 1.45, z) * (1. - smooth(1.51, 1.67, z))))
        result = torso * core
        torso_bones = ("pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "Head")
        gates = (1., smooth(.99, 1.14, z), smooth(1.1, 1.29, z), smooth(1.24, 1.42, z),
                 smooth(1.50, 1.62, z), smooth(1.60, 1.68, z), 0.)
        weights = {name: core * (gates[i] - gates[i + 1]) for i, name in enumerate(torso_bones)}
        if arm > 0:
            source, targets, posed_maps, hand_rest = self.arm_pose[side]
            elbow = smooth(-.073, .063, (point - source[1]).dot((source[2] - source[0]).normalized()))
            wrist = smooth(-.057, .036, (point - source[2]).dot((source[3] - source[1]).normalized()))
            upper_share, lower_share, hand_share = arm * (1. - elbow), arm * elbow * (1. - wrist), arm * elbow * wrist
            weights[targets[0]], weights[targets[1]] = upper_share, lower_share
            if hand_share > 0:
                finger_weights = self.finger_weights(hand_rest @ point, targets, side)
                weights.update({name: weight * hand_share for name, weight in finger_weights.items()})
            # Invert the weighted source pose to preserve the original shape around the armpit and elbow.
            # Rotate the hand as its own rigid frame, which keeps the projected finger landmarks aligned.
            deformation = (Matrix.Translation(point - torso) * (1. - arm) + posed_maps[0] * upper_share +
                           posed_maps[1] * lower_share + posed_maps[2] * hand_share)
            fitted = deformation.inverted_safe() @ point
            # Limit inverse stretch where the source has little armpit topology for extreme poses.
            direct = torso * (1. - arm) + sum((matrix.inverted() @ point * share for matrix, share in
                zip(posed_maps, (upper_share, lower_share, hand_share))), Vector())
            result = direct.lerp(fitted, .50)
        if leg > 0:
            targets = [f"{name}_{side}" for name in ("thigh", "calf", "foot", "ball_leaf")]
            leg_point, leg_weights = self.chain(point, leg_source, targets, (.078, .06))
            # Add toe flexion without moving existing authored sole landmarks.
            toe = smooth(-.075, -.145, y) if z < .10 else 0.
            if targets[2] in leg_weights:
                leg_weights[f"ball_{side}"] = leg_weights[targets[2]] * toe
                leg_weights[targets[2]] *= 1. - toe
            result += leg_point * leg
            weights.update({name: weight * leg for name, weight in leg_weights.items()})
        return result, normalized(weights)

    def suit_distance(self, point):
        x, y, z = point
        front = 1. - smooth(-.055, .11, y)
        rear_z, rear_slope = self.options["rearLegOpening"]
        front_z, front_slope = self.options["frontLegOpening"]
        opening = (rear_z + rear_slope * abs(x)) * (1. - front) + (front_z + front_slope * abs(x)) * front
        waist = self.options["waistHeight"] + .008 * smooth(0., .175, abs(x))
        # Ignore hands intersecting the torso's height range in the source A-pose.
        return min(waist - z, z - opening, .325 - abs(x))


def material(name, color, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.)
    mat.use_nodes = True
    shader = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1.)
    shader.inputs["Roughness"].default_value = roughness
    return mat, shader


def load_map(path, data=False):
    image = bpy.data.images.load(str(path), check_existing=True)
    if data:
        image.colorspace_settings.name = "Non-Color"
    image.pack()
    return image


def skin_material(maps, output):
    mat, shader = material("Pilot Skin", (.59, .33, .21), .63)
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    base = nodes.new("ShaderNodeTexImage")
    base.image = load_map(maps["baseColor"])
    links.new(base.outputs["Color"], shader.inputs["Base Color"])
    normal = nodes.new("ShaderNodeTexImage")
    normal.image = load_map(maps["normal"], True)
    bump = nodes.new("ShaderNodeNormalMap")
    bump.inputs["Strength"].default_value = .56
    links.new(normal.outputs["Color"], bump.inputs["Color"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    rough = load_map(maps["roughness"], True)
    metal = load_map(maps["metallic"], True)
    def channel(image):
        pixels = np.empty(image.size[0] * image.size[1] * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        return pixels.reshape((-1, 4))[:, 0]
    roughness = channel(rough)
    metallic = channel(metal)
    smoothness = np.clip(1. - roughness, .18, .46)
    packed = bpy.data.images.new("Pilot Skin Metallic Smoothness", *rough.size, alpha=True)
    packed.colorspace_settings.name = "Non-Color"
    output_pixels = np.zeros((roughness.size, 4), dtype=np.float32)
    output_pixels[:, 3] = smoothness
    packed.pixels.foreach_set(output_pixels.reshape(-1))
    packed.filepath_raw = str(output / "SkinMetallicSmoothness.png")
    packed.file_format = "PNG"
    packed.save()
    packed.pack()
    shutil.copyfile(maps["baseColor"], output / "SkinAlbedo.png")
    shutil.copyfile(maps["normal"], output / "SkinNormal.png")
    return mat, {"sourceMetallicRange": [float(metallic.min()), float(metallic.max())],
                 "sourceRoughnessRange": [float(roughness.min()), float(roughness.max())],
                 "roughnessPercentiles": [float(v) for v in np.percentile(roughness, [5, 50, 95])]}


def clip(corners, threshold, keep_above):
    """Split by an interpolated contour with the same intersections on both meshes."""
    result = []
    for a, b in zip(corners, corners[1:] + corners[:1]):
        da, db = a[2] - threshold, b[2] - threshold
        inside_a, inside_b = (da >= 0) == keep_above, (db >= 0) == keep_above
        if inside_a:
            result.append(a)
        if inside_a != inside_b:
            t = da / (da - db)
            result.append((a[0].lerp(b[0], t), a[1].lerp(b[1], t), threshold))
    return result


class Part:
    def __init__(self, name, materials):
        self.name, self.materials = name, materials
        self.points, self.faces, self.uv, self.slots = {}, [], [], []

    def append(self, polygon, slot, uv_map=None):
        if len(polygon) < 3:
            return
        face = tuple(self.points.setdefault(tuple(round(c, 7) for c in corner[0]), len(self.points)) for corner in polygon)
        if len(set(face)) != len(face):
            return
        self.faces.append(face)
        self.uv.append([uv_map(p) if uv_map else uv for p, uv, d in polygon])
        self.slots.append(slot)

    def create(self, fit, *, headgear=False):
        data = bpy.data.meshes.new(self.name)
        records = sorted(zip(self.faces, self.uv, self.slots), key=lambda face: face[2])
        self.faces, self.uv, self.slots = map(list, zip(*records))
        rest = []
        for xyz in self.points:
            p = Vector(xyz)
            rest.append((p, [("Head", 1.)]) if headgear else fit.bind(p))
        if self.name in ("CompetitionBriefs", "AthleteBody"):
            neighbors = [set() for _ in rest]
            edges = Counter()
            for face in self.faces:
                for a, b in zip(face, face[1:] + face[:1]):
                    neighbors[a].add(b)
                    neighbors[b].add(a)
                    edges[tuple(sorted((a, b)))] += 1
            boundary = {i for edge, count in edges.items() if count == 1 for i in edge}
            if self.name == "CompetitionBriefs":
                # Relax Meshy cloth folds in the interior; keep the shared skinned boundary exact.
                binding = {i for face, slot in zip(self.faces, self.slots) if slot == 1 for i in face}
                rates = [.38 if i not in boundary and i not in binding else 0.0 for i in range(len(rest))]
            else:
                # Damp the local distortion where the source A-pose meets the T-pose at the axilla.
                rates = [.42 * smooth(.14, .203, abs(x)) * (1. - smooth(.31, .40, abs(x))) *
                         smooth(1.24, 1.35, z) * (1. - smooth(1.53, 1.62, z))
                         if i not in boundary else 0.0 for i, (x, y, z) in enumerate(self.points)]
            for _ in range(3):
                rest = [(p.lerp(sum((rest[j][0] for j in neighbors[i]), Vector()) / len(neighbors[i]), rates[i]), weights)
                        if rates[i] > 0 and neighbors[i] else (p, weights)
                        for i, (p, weights) in enumerate(rest)]
        data.from_pydata([p for p, _ in rest], [], self.faces)
        data.update()
        obj = bpy.data.objects.new(self.name, data)
        bpy.context.collection.objects.link(obj)
        layer = data.uv_layers.new(name="UVMap")
        for mat in self.materials:
            data.materials.append(mat)
        for face, uv, slot in zip(data.polygons, self.uv, self.slots):
            face.material_index = slot
            face.use_smooth = True
            for index, value in zip(face.loop_indices, uv):
                layer.data[index].uv = value
        groups = {}
        for i, (_, weights) in enumerate(rest):
            for name, weight in weights:
                if name not in groups:
                    groups[name] = obj.vertex_groups.new(name=name)
                groups[name].add([i], weight, "REPLACE")
        obj.parent = fit.rig
        obj.matrix_parent_inverse = fit.rig.matrix_world.inverted()
        obj.modifiers.new("Production 66-bone rig", "ARMATURE").object = fit.rig
        return obj


def clothing(source, fit, skin, cloth, trim):
    body = Part("AthleteBody", [skin])
    briefs = Part("CompetitionBriefs", [cloth, trim])
    mesh = source.data
    uv = mesh.uv_layers.active.data
    points = [source.matrix_world @ vertex.co for vertex in mesh.vertices]
    low, high = bounds(points)
    center = Vector(((low[0] + high[0]) * .5, 0., low[2]))
    scale = fit.options["heightMeters"] / (high[2] - low[2])
    points = [(point - center) * scale for point in points]
    distances = [fit.suit_distance(point) for point in points]

    for triangle in mesh.loop_triangles:
        corners = [(points[i], uv[j].uv.copy(), distances[i]) for i, j in zip(triangle.vertices, triangle.loops)]
        body.append(clip(corners, 0., False), 0)
        covered = clip(corners, 0., True)
        width = fit.options["suitWidthForUv"]
        # Separate front and back planar garment panels, with a deliberate UV seam.
        front = sum(p.y for p, _, _ in corners) <= .028
        def fabric_uv(p):
            u = (.25 if front else .75) + p.x / width * (.225 if front else -.225)
            return (u, (p.z - .81) / .34)
        briefs.append(clip(covered, .013, True), 0, fabric_uv)
        briefs.append(clip(covered, .013, False), 1, fabric_uv)
    return [body.create(fit), briefs.create(fit)]


def headgear(fit, cloth, trim, number):
    imported = import_fbx(ROOT / "Assets/ProductionAthletes/AuthenticEquipment/PremiumHeadgear.fbx")
    center, scale, offset = [Vector(fit.options[key]) for key in ("capCenter", "capScale", "capOffset")]
    result = []
    for obj in imported:
        if obj.type != "MESH":
            continue
        is_cap = len(obj.data.materials) == 2
        part = Part("WaterPoloCap" if is_cap else "CapNumber", [cloth, trim] if is_cap else [number])
        points = [center + ((obj.matrix_world @ vertex.co) - center) * scale + offset for vertex in obj.data.vertices]
        # Only the front crown needs extra clearance over the pilot's preserved buzz cut.
        for point in points:
            point.y -= .026 * smooth(1.785, 1.841, point.z) * (1. - smooth(-.065, -.014, point.y))
            if not is_cap:
                point.x += math.copysign(.006, point.x)
        uv = obj.data.uv_layers.active.data
        for poly in obj.data.polygons:
            part.append([(points[i], uv[j].uv.copy(), 0.) for i, j in zip(poly.vertices, poly.loop_indices)], poly.material_index)
        result.append(part.create(fit, headgear=True))
    for obj in reversed(imported):
        bpy.data.objects.remove(obj, do_unlink=True)
    return result


def validate(parts, fit):
    report = {}
    for obj in parts:
        obj.data.calc_loop_triangles()
        deviations = [abs(sum(g.weight for g in v.groups) - 1.) for v in obj.data.vertices]
        if not deviations or max(deviations) > .00001 or len(fit.bones) != 66:
            raise ValueError(f"Invalid rig or weights on {obj.name}")
        report[obj.name] = {"triangles": len(obj.data.loop_triangles), "vertices": len(obj.data.vertices),
                            "influenceCounts": dict(Counter(len(v.groups) for v in obj.data.vertices)),
                            "weightedBoneCount": len(obj.vertex_groups), "weightErrorMax": max(deviations),
                            "degenerateFaces": sum(p.area < 1e-11 for p in obj.data.polygons),
                            "bounds": bounds([obj.matrix_world @ v.co for v in obj.data.vertices])}
    return report


def renders(parts, evidence):
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Pilot studio")
    scene.world.use_nodes = True
    next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.10, .14, .21, 1.)
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    data = bpy.data.cameras.new("Pilot inspection")
    camera = bpy.data.objects.new("Pilot inspection", data)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    data.type = "ORTHO"
    area("Soft key", (-2, -3, 3.7), (0, 0, 1), 300, 3.)
    area("Soft fill", (2.5, -1, 2), (0, 0, 1.1), 150, 3.)
    area("Rear fill", (.2, 2.8, 3), (0, 0, 1), 300, 3.)
    scene.render.resolution_x = scene.render.resolution_y = 900
    scene.render.image_settings.file_format = "JPEG"
    scene.render.image_settings.quality = 93
    for label, eye, target, scale, worn in (
        ("Front", (0, -4, .95), (0, 0, .95), 2.08, True),
        ("Side", (4, 0, .95), (0, 0, .95), 2.08, True),
        ("Rear", (0, 4, .95), (0, 0, .95), 2.08, True),
        ("Face-Cap-Off", (.2, -4, 1.79), (0, 0, 1.78), .34, False),
        ("Cap-Fit", (2.6, -4, 2.05), (0, 0, 1.77), .39, True),
        ("Briefs-Front", (.37, -4, 1.10), (0, 0, 1.00), .57, True),
        ("Briefs-Rear", (-.45, 4, 1.10), (0, 0, 1.00), .57, True),
    ):
        for obj in parts:
            obj.hide_render = not worn and obj.name in ("WaterPoloCap", "CapNumber")
        camera.location = eye
        aim(camera, target)
        data.ortho_scale = scale
        scene.render.filepath = str(evidence / f"Blender-Pilot-{label}.jpg")
        bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--fit", type=Path, default=Path(__file__).with_name("Athlete002Fit.json"))
    parser.add_argument("--render", action="store_true")
    parser.add_argument("--evidence", type=Path)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    recipe = json.loads(options.fit.read_text())
    path = dict(original_models())[recipe["identity"]]
    output = ROOT / "Assets/ProductionAthletes/NextGeneration" / recipe["identity"]
    blend = SOURCE / recipe["identity"] / "Blender"
    evidence = (options.evidence or (EVIDENCE if recipe["identity"] == "WPS_Athlete_002" else
                                    ROOT / "Logs/AthletePreparation" / recipe["identity"])).resolve()
    for directory in (output, blend, evidence):
        directory.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    src = next(obj for obj in import_fbx(path) if obj.type == "MESH")
    src.data.calc_loop_triangles()
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT / "SourceAssets/SwimmerAnimation/character_ual.glb"))
    imported = set(bpy.context.scene.objects) - before
    rig = next(obj for obj in imported if obj.type == "ARMATURE")
    for obj in imported - {rig}:
        bpy.data.objects.remove(obj, do_unlink=True)
    fit = Fit(rig, recipe)
    skin, texture_report = skin_material(maps_for(path), output)
    cloth, _ = material("Briefs Main", (.025, .105, .32), .72)
    trim, _ = material("Briefs Binding", (.07, .26, .49), .70)
    cap, _ = material("Cap Fabric", (.04, .12, .44), .67)
    guards, _ = material("Guard and Binding", (.07, .23, .56), .64)
    number, _ = material("Number Preview Surface", (.07, .22, .48), .73)
    parts = clothing(src, fit, skin, cloth, trim) + headgear(fit, cap, guards, number)
    archive = bpy.data.collections.new("Original Meshy import (hidden from export)")
    bpy.context.scene.collection.children.link(archive)
    for collection in list(src.users_collection):
        collection.objects.unlink(src)
    archive.objects.link(src)
    archive.hide_viewport = archive.hide_render = True

    bpy.ops.object.select_all(action="DESELECT")
    for obj in [rig, *parts]:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.context.view_layer.update()
    report = {"athlete": recipe["identity"], "rigBones": len(rig.data.bones),
              "parts": validate(parts, fit), "textures": texture_report}
    (evidence / "pilot-preparation.json").write_text(json.dumps(report, indent=2))
    bpy.ops.export_scene.fbx(filepath=str(output / "EquippedAthlete.fbx"), use_selection=True,
                             object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
                             axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL",
                             mesh_smooth_type="FACE", use_mesh_modifiers=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(blend / "NextGenerationPilot.blend"))
    if options.render:
        renders(parts, evidence)


if __name__ == "__main__":
    main()
