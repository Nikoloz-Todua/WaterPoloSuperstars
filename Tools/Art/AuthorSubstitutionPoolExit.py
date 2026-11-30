"""Author the deck-grip exit on a new copy of the production ceremony rig."""
from math import radians
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from AuthorReserveBench import arm, orient
from AuthorProfessionalDeck import deck_foot, ease, leg_reach
from AuthorProfessionalFlutter import BONES, RIG, ROOT, SCENE, X, bpy, Matrix, Quaternion, Vector

CLIP = "WPS_Substitution_PoolExit"
FRAMES = 144


def pose(t):
    lift = ease((t - .085) / .49)
    advance = ease((t - .23) / .58)
    stand = ease((t - .68) / .32)
    grip = ease(t/.095) * (1 - ease((t-.70)/.19))
    hips = BONES["pelvis"]
    pelvis = Vector((-.038 * grip, .31 - .88 * advance, -1.15 + 1.52*lift + .56*stand))
    hips.matrix = Matrix.Translation(pelvis) @ (
        Quaternion(X, radians(14 + 32 * lift * (1-stand))) @ hips.bone.matrix_local.to_quaternion()
    ).to_matrix().to_4x4()
    bpy.context.view_layer.update()
    orient("spine_01", 8 + 39*lift*(1-stand))
    orient("spine_02", 12 + 32*lift*(1-stand))
    orient("spine_03", 8 + 26*lift*(1-stand))
    orient("Head", -5 + 12*stand)
    for sign, side, delay in ((1., "l", 0.), (-1., "r", .11)):
        plant = ease((t-.38-delay)/.27)
        thigh, calf, foot, toe, point, rotation, extension = deck_foot(side, 0, False)
        point.x = sign * .15
        point.y = .44 - (.89 if side == "l" else 1.01) * plant
        point.z += (-1.59 + .36*lift) * (1-plant) + .12*4*plant*(1-plant)
        leg_reach((thigh, calf, foot, toe, point, rotation, extension))
        wrist = pelvis + Vector((sign*.27, -.11, .16+.15*(1-stand)))
        wrist = wrist.lerp(Vector((sign*.234, -.075, .062)), grip)
        arm(side, wrist, Vector((sign*.6, .21, -.62)))


def main():
    action = bpy.data.actions.new(CLIP)
    action.use_fake_user = True
    RIG.animation_data.action = action
    SCENE.frame_end = FRAMES
    for frame in range(FRAMES + 1):
        SCENE.frame_set(frame)
        for bone in BONES:
            bone.rotation_mode = "QUATERNION"
            bone.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        pose(frame/FRAMES)
        for bone in BONES:
            if bone.name != "root":
                bone.keyframe_insert("rotation_quaternion", frame=frame, group=bone.name)
        BONES["pelvis"].keyframe_insert("location", frame=frame, group="pelvis")

    bpy.ops.object.select_all(action="DESELECT")
    RIG.hide_set(False)
    RIG.select_set(True)
    bpy.context.view_layer.objects.active = RIG
    bpy.ops.export_scene.fbx(
        filepath=str(ROOT / "Assets/Resources/CeremonialMotion" / (CLIP + ".fbx")),
        use_selection=True, object_types={"ARMATURE"}, add_leaf_bones=False, bake_anim=True,
        bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0.,
        axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL")
    SCENE.frame_set(70)
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_SubstitutionExit_001.blend"),
        compress=True, copy=True)


if __name__ == "__main__":
    main()
