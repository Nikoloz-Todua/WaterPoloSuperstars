"""Bind the original 002 surface to a body-specific version of the 66-bone rig."""

import argparse
import csv
import json
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from RefineBalancedAthlete import (
    ART, ATHLETE, ROOT, SOURCE, Fit, Part, export, import_fbx, load_map,
    make_mesh, maps_for, neighbors, original_models, point_key, skin_look,
    skin_surface, smooth, triangles, validate,
)
from PrepareNextGenerationAthlete import normalized
from BuildIntegratedPilot import dual_transform

OUT = ART / "Anatomical Pilot"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A3"
DIGITS = ("thumb", "index", "middle", "ring", "pinky")


def fit_skeleton(rig, old_fit):
    """Move joint centers, carry the finger frames, and preserve paths and roll."""
    bpy.context.view_layer.objects.active = rig
    old = old_fit.bones
    centers = {name: point.copy() for name, point in old.items()}
    tips = {}
    palm_rotation = {}
    for side, sign in (("l", 1), ("r", -1)):
        source, names, frames, _ = old_fit.arm_pose[side]
        for name, point, following in zip(names, source, source[1:]):
            centers[name] = point
            tips[name] = following
        clavicle = f"clavicle_{side}"
        centers[clavicle] = Vector((sign * .073, .031, 1.524))
        tips[clavicle] = source[0]
        palm_rotation[names[2]] = frames[2].to_3x3().normalized().to_quaternion()
        for name in old:
            if name.startswith(DIGITS) and name.endswith("_" + side):
                centers[name] = frames[2] @ old[name]
                palm_rotation[name] = palm_rotation[names[2]]
        leg = [Vector((p[0] * sign, p[1], p[2])) for p in old_fit.options["leg"]]
        names = [f"{name}_{side}" for name in ("thigh", "calf", "foot", "ball_leaf")]
        centers.update(zip(names, leg))
        tips.update(zip(names, leg[1:]))
        centers[f"ball_{side}"] = leg[2].lerp(leg[3], .72)
        tips[f"ball_{side}"] = leg[3]

    inverse = rig.matrix_world.inverted()
    into_rig = inverse.to_quaternion()
    bpy.ops.object.mode_set(mode="EDIT")
    bones = rig.data.edit_bones
    original = {bone.name: (bone.head.copy(), bone.tail.copy(), bone.z_axis.copy()) for bone in bones}
    for bone in bones:
        bone.use_connect = False
    for bone in bones:
        name = bone.name
        head, tail, normal = original[name]
        new_head = inverse @ centers[name]
        if name in palm_rotation:
            rotation = into_rig @ palm_rotation[name] @ into_rig.inverted()
            new_tail = new_head + rotation @ (tail - head)
        elif name in tips:
            new_tail = inverse @ tips[name]
        else:
            new_tail = new_head + tail - head
        if name not in palm_rotation:
            rotation = (tail - head).normalized().rotation_difference((new_tail - new_head).normalized())
        bone.head, bone.tail = new_head, new_tail
        bone.align_roll(rotation @ normal)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()
    return centers


class SourceBind:
    def __init__(self, old_fit, points, edges):
        self.rig = old_fit.rig
        self.options = old_fit.options
        self.bones = fit_skeleton(self.rig, old_fit)
        self.weights = {}
        self.old_fit = old_fit
        graph = neighbors(points, edges)
        limbs = self.classify_limbs(points, graph)
        seeds = [self.seed(p, limb) for p, limb in zip(points, limbs)]
        self.legacy_cross_weights = {"coreWithArmInfluence": 0, "armWithTorsoInfluence": 0}
        for point, limb in zip(points, limbs):
            if point.z >= 1.32:
                continue
            _, weights = old_fit.bind(point)
            arm_weight = sum(weight for name, weight in weights if name.startswith(("upperarm", "lowerarm", "hand", *DIGITS)))
            if limb == "core" and arm_weight > .01:
                self.legacy_cross_weights["coreWithArmInfluence"] += 1
            if limb in ("l", "r") and arm_weight < .99:
                self.legacy_cross_weights["armWithTorsoInfluence"] += 1
        weights = seeds
        for _ in range(15):
            updated = []
            for i, (point, seed, adjacent) in enumerate(zip(points, seeds, graph)):
                x, _, z = point
                # Diffuse on the continuous surface through the deltoid and axilla.
                # Keep the neckline, rib cage and distal humerus anchored.
                rate = (.93 * smooth(.08, .16, abs(x)) * (1. - smooth(.31, .42, abs(x))) *
                        smooth(1.29, 1.39, z) * (1. - smooth(1.54, 1.66, z)))
                if not adjacent or rate < .001:
                    updated.append(seed)
                    continue
                combined = {name: value * (1. - rate) for name, value in seed.items()}
                for j in adjacent:
                    for name, value in weights[j].items():
                        combined[name] = combined.get(name, 0.) + value * rate / len(adjacent)
                updated.append(combined)
            weights = updated
        self.weights = {point_key(p): normalized(w) for p, w in zip(points, weights)}

    @staticmethod
    def classify_limbs(points, graph):
        # The hands hang beside the thighs in this source. A spatial threshold
        # alone crosses that gap. Cut the graph just below the axilla and
        # classify each genuinely connected piece before weighting it.
        remaining = {i for i, p in enumerate(points) if p.z < 1.36}
        labels = [None] * len(points)
        while remaining:
            component = [remaining.pop()]
            for i in component:
                for j in graph[i]:
                    if j in remaining:
                        remaining.remove(j)
                        component.append(j)
            if min(points[i].z for i in component) < .5:
                label = "core"
            else:
                label = "l" if sum(points[i].x for i in component) > 0 else "r"
            for i in component:
                labels[i] = label
        if set(labels) != {None, "core", "l", "r"}:
            raise ValueError("Expected a torso and two disconnected arms below the source axilla")
        return labels

    def seed(self, point, limb):
        x, y, z = point
        side = "l" if x >= 0 else "r"
        source, names, _, hand_inverse = self.old_fit.arm_pose[side]
        # A wider oblique blend follows the front and rear axilla. Treat the
        # clavicle as a small shoulder-girdle influence, keeping core tissue on
        # the spine and the rounded outer deltoid on the upper arm.
        center = .248 - .038 * smooth(1.23, 1.46, z)
        center += .020 * smooth(-.02, .10, y)
        width = .023 + .037 * smooth(1.27, 1.44, z)
        arm = smooth(center - width, center + width, abs(x))
        if limb is not None:
            arm += ((1. if limb != "core" else 0.) - arm) * (1. - smooth(1.32, 1.36, z))
        arm *= 1. - smooth(1.55, 1.65, z)
        elbow = smooth(-.072, .063, (point - source[1]).dot((source[2] - source[0]).normalized()))
        wrist = smooth(-.036, .033, (point - source[2]).dot((source[3] - source[1]).normalized()))
        clavicle = (.32 * smooth(.09, .23, abs(x)) * (1. - smooth(.25, .31, abs(x))) *
                    smooth(1.40, 1.54, z) * (1. - smooth(1.55, 1.64, z)))
        leg = max((1. - smooth(.79, 1.025, z)) * smooth(.013, .108, abs(x)),
                  1. - smooth(.72, .79, z)) * (1. - arm)
        core = (1. - arm) * (1. - clavicle) - leg
        clavicle *= 1. - arm
        gates = (1., smooth(.99, 1.14, z), smooth(1.1, 1.29, z), smooth(1.24, 1.42, z),
                 smooth(1.50, 1.62, z), smooth(1.60, 1.68, z), 0.)
        weights = {name: core * (gates[i] - gates[i + 1]) for i, name in
                   enumerate(("pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "Head"))}
        weights[f"clavicle_{side}"] = clavicle
        weights[names[0]] = arm * (1. - elbow)
        weights[names[1]] = arm * elbow * (1. - wrist)
        if elbow * wrist * arm > .0001:
            for name, weight in self.old_fit.finger_weights(hand_inverse @ point, names, side).items():
                weights[name] = arm * elbow * wrist * weight
        if leg > 0.:
            names = [f"{name}_{side}" for name in ("thigh", "calf", "foot", "ball_leaf")]
            sign = 1 if side == "l" else -1
            source_leg = [Vector((sign * p[0], p[1], p[2])) for p in self.options["leg"]]
            _, leg_weights = self.old_fit.chain(point, source_leg, names, (.078, .06))
            toe = smooth(-.075, -.145, y) if z < .10 else 0.
            if names[2] in leg_weights:
                leg_weights[f"ball_{side}"] = leg_weights[names[2]] * toe
                leg_weights[names[2]] *= 1. - toe
            weights.update({name: value * leg for name, value in leg_weights.items()})
        return weights

    def bind(self, point):
        return point, self.weights[point_key(point)]


def bake_shoulders(body, poses_path, centers):
    """Bake localized volume recovery against the actual imported Humanoid poses."""
    rotations = {
        "Lowered": (.09, -.08, -.99),
        "Forward": (.38, -.90, -.14),
        "Elevated": (.43, -.03, .90),
        "Loaded": (.71, .54, .45),
    }
    axis = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
    poses = {}
    with poses_path.open(newline="") as file:
        for row in csv.DictReader(file):
            matrix = Matrix(tuple(tuple(float(row[f"m{i}{j}"]) for j in range(4)) for i in range(3)) +
                            ((0., 0., 0., 1.),))
            poses.setdefault((row["clip"], int(row["phase"])), {})[row["bone"]] = axis.inverted() @ matrix @ axis

    basis = body.shape_key_add(name="Basis")
    evidence = {}
    for side, sign in (("l", 1), ("r", -1)):
        upper, elbow = f"upperarm_{side}", f"lowerarm_{side}"
        directions = {}
        for key, pose in poses.items():
            arm = pose[upper] @ centers[upper]
            end = pose[elbow] @ centers[elbow]
            vector = pose["spine_03"].inverted().to_3x3() @ (end - arm)
            vector.x *= sign
            directions[key] = vector.normalized()
        for label, vector in rotations.items():
            wanted = Vector(vector).normalized()
            key = max(directions, key=lambda item: wanted.dot(directions[item]))
            pose = poses[key]
            shape = body.shape_key_add(name=f"Shoulder_{side.upper()}_{label}", from_mix=False)
            shape.value = 0.
            changes = []
            for vertex in body.data.vertices:
                point = basis.data[vertex.index].co
                rate = (smooth(.095, .172, sign * point.x) * (1. - smooth(.33, .415, sign * point.x)) *
                        smooth(1.287, 1.435, point.z) * (1. - smooth(1.55, 1.66, point.z)))
                if rate < .001:
                    continue
                weights = [(body.vertex_groups[group.group].name, group.weight) for group in vertex.groups]
                if any(name not in pose for name, _ in weights):
                    continue
                linear = sum((pose[name] * weight for name, weight in weights), Matrix(((0.,) * 4,) * 4))
                diff = dual_transform(point, weights, pose) - linear @ point
                delta = linear.to_3x3().inverted_safe() @ diff * (rate * .88)
                if delta.length > .032:
                    delta = delta.normalized() * .032
                shape.data[vertex.index].co += delta
                changes.append(delta.length)
            evidence[shape.name] = {"pose": list(key), "directionMatch": wanted.dot(directions[key]),
                                    "affectedVertices": len(changes), "maxBindOffsetMeters": max(changes, default=0.)}
    return evidence


def build(work, poses_path):
    work.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    path = dict(original_models())[ATHLETE]
    source = next(obj for obj in import_fbx(path) if obj.type == "MESH")
    points = skin_surface(source)
    maps = maps_for(path)
    skin = skin_look("Original Meshy gray", load_map(maps["baseColor"]), load_map(maps["normal"], True))
    surface = triangles(source.data, points)
    source_objects = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT / "SourceAssets/SwimmerAnimation/character_ual.glb"))
    imported = set(bpy.context.scene.objects) - source_objects
    rig = next(obj for obj in imported if obj.type == "ARMATURE")
    rig.animation_data_clear()
    for obj in imported - {rig}:
        bpy.data.objects.remove(obj, do_unlink=True)
    recipe = json.loads(Path(__file__).with_name("Athlete002Fit.json").read_text())
    recipe["armSeparation"] = [.213, .025, 1.13, 1.24, .035, .039, 1.327, 1.477]
    old_fit = Fit(rig, recipe)
    fit = SourceBind(old_fit, points, [tuple(edge.vertices) for edge in source.data.edges])
    part = Part("AthleteBody", [skin])
    for triangle in surface:
        part.append([(p, uv, 0.) for p, uv in triangle], 0)
    body = make_mesh(part, fit)
    source.name = "Original Meshy FBX (hidden)"
    source.hide_render = True
    source.hide_set(True)
    # Unity's baseline is ordinary linear skinning. Compare that first.
    body.modifiers[0].use_deform_preserve_volume = False
    report = {"body": validate([body], fit), "bones": len(fit.bones),
              "legacyCrossWeightsBelow132cm": fit.legacy_cross_weights,
              "shoulderWristCenters": {name: list(p) for name, p in fit.bones.items()
                                      if name.startswith(("upperarm", "lowerarm", "clavicle", "hand"))},
              "maxBindVertexChangeMeters": max((v.co - Vector(p)).length for v, p in zip(body.data.vertices, part.points))}
    if poses_path:
        report["correctives"] = bake_shoulders(body, poses_path, fit.bones)
    (EVIDENCE / "anatomical-bind.json").write_text(json.dumps(report, indent=2) + "\n")
    export(work / "AnatomicalAthlete.fbx", [rig, body])
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A3.blend"))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, default=OUT)
    parser.add_argument("--poses", type=Path, help="Unity candidate deformation CSV used to bake shoulder shapes")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    build(args.output.resolve(), args.poses)
