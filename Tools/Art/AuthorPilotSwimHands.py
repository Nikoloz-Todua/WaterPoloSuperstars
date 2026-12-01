"""Create editable free-stroke wrist variants without changing production Actions."""

import json
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "SourceAssets/Athletes/WPS_Animations_001/Blender"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A2/Blender-Wrist-Actions.json"
LIMIT = math.radians(19)


def hand_axis(rig, side):
    wrist = rig.pose.bones[f"hand_{side}"]
    forearm = rig.pose.bones[f"lowerarm_{side}"]
    knuckle = rig.pose.bones[f"middle_01_{side}"]
    return (wrist.head - forearm.head).normalized(), (knuckle.head - wrist.head).normalized()


def peak(rig, action):
    value = 0.
    start, end = action.frame_range
    for i in range((round(end - start) * 2) + 1):
        frame = start + i * .5
        bpy.context.scene.frame_set(int(frame), subframe=frame % 1.)
        for side in ("l", "r"):
            axis, hand = hand_axis(rig, side)
            value = max(value, math.degrees(axis.angle(hand)))
    return value


def variant(rig, original):
    rig.animation_data.action = original
    rig.animation_data.action_slot = original.slots[0]
    old_peak = peak(rig, original)
    copy = original.copy()
    copy.name = original.name + "_33A2_WristAligned"
    copy.use_fake_user = True
    rig.animation_data.action = copy
    rig.animation_data.action_slot = copy.slots[0]
    previous = {}
    first, last = [round(value) for value in copy.frame_range]
    for frame in range(first, last + 1):
        bpy.context.scene.frame_set(frame)
        for side in ("l", "r"):
            axis, hand = hand_axis(rig, side)
            bend = axis.angle(hand)
            if bend <= LIMIT:
                swing = Quaternion()
            else:
                target = axis.slerp(hand, LIMIT / bend)
                swing = hand.rotation_difference(target)
            wrist = rig.pose.bones[f"hand_{side}"]
            matrix = Matrix.Translation(wrist.head) @ swing.to_matrix().to_4x4() @ Matrix.Translation(-wrist.head)
            wrist.rotation_mode = "QUATERNION"
            wrist.matrix = matrix @ wrist.matrix
            rotation = wrist.rotation_quaternion.copy()
            if side in previous and rotation.dot(previous[side]) < 0.:
                rotation.negate()
                wrist.rotation_quaternion = rotation
            previous[side] = rotation
            wrist.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=wrist.name)
    channel = copy.layers[0].strips[0].channelbag(copy.slots[0])
    for curve in channel.fcurves:
        if curve.data_path in {f'pose.bones["hand_{side}"].rotation_quaternion' for side in ("l", "r")}:
            for key in curve.keyframe_points:
                key.interpolation = "LINEAR"
    return {"action": original.name, "variant": copy.name, "frames": [first, last],
            "beforePeakDegrees": old_peak, "afterPeakDegrees": peak(rig, copy)}


def main():
    bpy.ops.wm.open_mainfile(filepath=str(WORK / "WPS_AquaticMotion_001.blend"))
    bpy.context.preferences.filepaths.save_version = 0
    rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    records = [variant(rig, bpy.data.actions[name]) for name in ("WaterPoloFreestyle", "WaterPoloSprint")]
    bpy.context.scene.frame_set(0)
    EVIDENCE.parent.mkdir(parents=True, exist_ok=True)
    EVIDENCE.write_text(json.dumps(records, indent=2) + "\n", encoding="utf-8")
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK / "WPS_AquaticMotion_33A2.blend"))


if __name__ == "__main__":
    main()
