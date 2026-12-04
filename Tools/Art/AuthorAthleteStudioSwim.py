"""Inspect and derive editable Studio crawl Actions from the existing motion library."""
import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from AuthorProfessionalFlutter import flutter

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "SourceAssets/Athletes/WPS_Animations_001/Blender"
OUTPUT = ROOT / "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A4"
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
SIDES = ("l", "r")
ARM = ("clavicle", "upperarm", "lowerarm", "hand")
CYCLES = (("WaterPoloFreestyle", "StudioHeadUpFreestyle", 84),
          ("WaterPoloSprint", "StudioSprintFreestyle", 65))
# The first five targets retain the established entry, catch, pull and push.
# During recovery the pole stays above and outside the wrist trajectory.
STROKE = (
    (.00, (.035, -.467, -.055), (.23, -.22, .19), (.00, .15, 1.)),
    (.12, (.075, -.315, -.243), (.29, -.23, .01), (.10, -.71, .72)),
    (.26, (.014, -.035, -.357), (.37, -.07, -.13), (.19, -.96, .17)),
    (.42, (.054, .290, -.291), (.37, .17, -.13), (.24, -.91, .35)),
    (.53, (.125, .421, -.126), (.30, .22, .12), (.40, -.50, .74)),
    (.65, (.199, .229, .105), (.30, .086, .37), (.75, .04, .64)),
    (.77, (.222, -.059, .137), (.263, -.052, .415), (.54, .21, .81)),
    (.89, (.120, -.312, .088), (.302, -.147, .302), (.17, .19, .97)),
)


def assign(rig, action):
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]


def angle(a, b):
    return math.degrees(2. * math.acos(min(1., abs(a.dot(b)))))


def phase_of(frame, span, side):
    return (frame / span + (0.5 if side == "r" else 0.0)) % 1.


def smooth(low, high, value):
    t = max(0., min(1., (value - low) / (high - low)))
    return t * t * (3. - 2. * t)


def profile(phase):
    idx = max(i for i, row in enumerate(STROKE) if row[0] <= phase)
    a, b, c, d = (STROKE[(idx + i) % len(STROKE)] for i in (-1, 0, 1, 2))
    ta, tb = a[0] - (a[0] > b[0]), b[0]
    tc = c[0] + (c[0] < tb)
    td = d[0] + (d[0] < tc)
    span = tc - tb
    t = (phase - tb) / span
    t2, t3 = t * t, t * t * t
    for va, vb, vc, vd in zip(a[1:], b[1:], c[1:], d[1:]):
        va, vb, vc, vd = map(Vector, (va, vb, vc, vd))
        yield ((2*t3-3*t2+1)*vb + (t3-2*t2+t)*span*(vc-va)/(tc-ta)
               + (-2*t3+3*t2)*vc + (t3-t2)*span*(vd-vb)/(td-tb))


def rotate(bone, orientation):
    bone.matrix = Matrix.Translation(bone.head) @ orientation.to_matrix().to_4x4()
    bpy.context.view_layer.update()


def aim(bone, baseline, direction, rest_normal, normal, max_twist=None):
    axis = direction.normalized()
    swing = baseline.normalized().rotation_difference(axis)
    before = swing @ rest_normal
    before = (before - axis * before.dot(axis)).normalized()
    after = (normal - axis * normal.dot(axis)).normalized()
    twist = math.atan2(axis.dot(before.cross(after)), before.dot(after))
    if max_twist is not None:
        # Soften the recovery roll before it can pull the axilla across the chest.
        twist = math.atan2(math.sin(twist) * max_twist, (1. - max_twist) + max_twist * math.cos(twist))
    rotate(bone, Quaternion(axis, twist) @ swing @ bone.bone.matrix_local.to_quaternion())


def stretch_body(bones, phase, sprint):
    beat = math.tau * phase
    pitch = math.radians(81. if sprint else 79.)
    roll = math.radians((13. if sprint else 11.) * math.sin(beat - .32))
    lean = Quaternion(X, pitch + math.radians(.72 * math.cos(2. * beat)))
    pelvis = bones["pelvis"]
    rotate(pelvis, lean @ Quaternion(Z, roll * .37) @ pelvis.bone.matrix_local.to_quaternion())
    upper = bones["spine_03"]
    rotate(upper, Quaternion(lean @ Z, roll * .63) @ upper.matrix.to_quaternion())
    neck = bones["neck_01"]
    rotate(neck, Quaternion(X, -pitch * .61) @ neck.matrix.to_quaternion())
    head = bones["Head"]
    rotate(head, Quaternion(X, math.radians(8. + 1.1 * math.cos(beat * 2.))) @ head.bone.matrix_local.to_quaternion())


def stroke_arm(bones, phase, side, sprint):
    suffix = "l" if side > 0 else "r"
    upper, elbow, hand = (bones[f"{part}_{suffix}"] for part in ARM[1:])
    wrist, pole, dorsal = profile(phase)
    if sprint:
        # Higher turnover with a shorter reach and a deeper, firmer catch.
        wrist.y = .93 * wrist.y + .016
        wrist.z *= 1.12 if wrist.z < 0. else 1.03
        pole.y *= .94
    wrist.x *= side
    pole.x *= side
    dorsal.x *= side
    upper_axis = elbow.bone.head_local - upper.bone.head_local
    forearm_axis = hand.bone.head_local - elbow.bone.head_local
    arm_len, forearm_len = upper_axis.length, forearm_axis.length
    distance = max(abs(arm_len - forearm_len) + .01, min(wrist.length, arm_len + forearm_len - .011))
    axis = wrist.normalized()
    pole = pole - axis * pole.dot(axis)
    along = (arm_len**2 - forearm_len**2 + distance**2) / (2. * distance)
    joint = axis * along + pole.normalized() * math.sqrt(max(0., arm_len**2 - along**2))
    forearm = axis * distance - joint
    recovery = smooth(.50, .63, phase) * (1. - smooth(.87, .99, phase))
    aim(upper, upper_axis, joint, -Y, forearm, max_twist=1. - .22 * recovery)
    aim(elbow, forearm_axis, forearm, -Y, -joint)
    middle, index, little = (bones[f"{digit}_01_{suffix}"].bone.head_local for digit in ("middle", "index", "pinky"))
    fingers = middle - hand.bone.head_local
    palm = fingers.cross(index - little).normalized() * side
    hand_direction = (forearm.normalized() + dorsal * (-.12 + .23 * recovery)).normalized()
    # Anatomical dorsal direction can be nearly parallel to the stroke in the
    # pull. Mix with the arm plane smoothly before making the hand frame.
    normal = dorsal - hand_direction * dorsal.dot(hand_direction)
    inside = joint - hand_direction * joint.dot(hand_direction)
    normal += inside.normalized() * (.18 * (1. - min(1., normal.length)))
    aim(hand, fingers, hand_direction, -palm, normal)


def author(scene, rig, original, name, frames, sprint):
    source = bpy.data.actions[original]
    action = source.copy()
    action.name = name
    action.use_fake_user = True
    assign(rig, action)
    scene.frame_start, scene.frame_end = 0, frames
    source_rotations = ["pelvis", "spine_03", "neck_01", "Head"]
    source_rotations += [f"{part}_{side}" for side in SIDES for part in ARM[1:]]
    source_rotations += [f"{part}_{side}" for side in SIDES for part in ("thigh", "calf", "foot", "ball")]
    previous = {}
    for frame in range(frames + 1):
        scene.frame_set(frame)
        phase = (frame % frames) / frames
        flutter(phase, sprint)
        stretch_body(rig.pose.bones, phase, sprint)
        for side, suffix in ((1, "l"), (-1, "r")):
            stroke_arm(rig.pose.bones, phase_of(frame, frames, suffix), side, sprint)
        for joint in source_rotations:
            bone = rig.pose.bones[joint]
            rotation = bone.rotation_quaternion.copy()
            if joint in previous and previous[joint].dot(rotation) < 0.:
                rotation.negate()
                bone.rotation_quaternion = rotation
            previous[joint] = rotation
            bone.keyframe_insert("rotation_quaternion", frame=frame, group=joint)
    bag = action.layers[0].strips[0].channelbag(action.slots[0])
    for curve in bag.fcurves:
        for key in curve.keyframe_points:
            key.interpolation = "LINEAR"
    return action


def export(rig, path):
    bpy.ops.object.select_all(action="DESELECT")
    rig.hide_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0., axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL")


def analyze(scene, rig, frames, step=.5):
    records = []
    previous = {}
    for i in range(round(frames / step) + 1):
        f = i * step
        scene.frame_set(int(f), subframe=f % 1.)
        for side in SIDES:
            upper, elbow, hand = (rig.pose.bones[f"{part}_{side}"] for part in ARM[1:])
            knuckle = rig.pose.bones[f"middle_01_{side}"]
            forearm = (hand.head - elbow.head).normalized()
            fingers = (knuckle.head - hand.head).normalized()
            lag = (elbow.head - upper.head).copy()
            chest = rig.pose.bones["spine_03"].matrix.to_quaternion()
            elbow_vector = chest.inverted() @ lag
            rotations = [bone.rotation_quaternion.copy() for bone in (upper, elbow, hand)]
            if side in previous:
                earlier, earlier_elbow, earlier_travel = previous[side]
                travel = (elbow_vector - earlier_elbow).length
                records.append({"side": side, "phase": phase_of(f, frames, side),
                                "steps": [angle(a, b) for a, b in zip(earlier, rotations)],
                                "elbowTravelMeters": travel, "elbowTravelChangeMeters": abs(travel - earlier_travel),
                                "wristBendDegrees": math.degrees(forearm.angle(fingers))})
            else:
                travel = 0.
            previous[side] = rotations, elbow_vector, travel
    return records


def summary(records):
    recovery = [record for record in records if .51 <= record["phase"] <= .95]
    def peak(key, index=None):
        def value(entry):
            return entry[key] if index is None else entry[key][index]
        entry = max(recovery, key=value)
        return {"value": round(value(entry), 5), "phase": round(entry["phase"], 3), "side": entry["side"]}
    return {"upperArmStepDegrees": peak("steps", 0), "forearmStepDegrees": peak("steps", 1),
            "handStepDegrees": peak("steps", 2), "elbowTravelMeters": peak("elbowTravelMeters"),
            "elbowTravelChangeMeters": peak("elbowTravelChangeMeters"),
            "wristBendDegrees": round(max(r["wristBendDegrees"] for r in records), 2)}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    scene = bpy.context.scene
    report = {}
    for original, variant, frames in CYCLES:
        assign(rig, bpy.data.actions[original])
        report[original] = {"originalAction": summary(analyze(scene, rig, frames))}
        assign(rig, bpy.data.actions[original + "_33A2_WristAligned"])
        report[original]["wristAlignedAction"] = summary(analyze(scene, rig, frames))
        action = author(scene, rig, original, variant, frames, frames == 65)
        report[original]["candidateAction"] = summary(analyze(scene, rig, frames))
        if options.write:
            scene.frame_set(0)
            export(rig, OUTPUT / (variant + ".fbx"))
    print(json.dumps(report, indent=2))
    if options.write:
        bpy.context.preferences.filepaths.save_version = 0
        assign(rig, bpy.data.actions[CYCLES[0][1]])
        scene.frame_end = CYCLES[0][2]
        scene.frame_set(0)
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "WPS_AquaticMotion_33A4.blend"), compress=True)
        (EVIDENCE / "Blender-swim-recovery.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
