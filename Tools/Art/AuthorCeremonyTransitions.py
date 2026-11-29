"""Author presentation-only Actions in a separate copy of the production motion source.

Run Blender with WPS_AquaticMotion_001.blend open and pass this file with --python.
"""
from math import pi, radians, sin
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from AuthorProfessionalFlutter import BONES, RIG, ROOT, SCENE, X, Y, Z, aim, set_pose, bpy, Matrix, Quaternion, Vector
from AuthorProfessionalDeck import upper_body, deck_foot, leg_reach, ease

DEST = ROOT / "Assets/Resources/CeremonialMotion"
DEST.mkdir(parents=True, exist_ok=True)
SOURCE = ROOT / "SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_CeremonyTransitions_001.blend"


def arm(side, upper, lower):
    shoulder, elbow, wrist = (BONES[f"{part}_{side}"] for part in ("upperarm", "lowerarm", "hand"))
    aim(shoulder, elbow, Vector(upper), -Y, -Y)
    aim(elbow, wrist, Vector(lower), -Y, -Y)
    set_pose(wrist, elbow.matrix.to_quaternion() @ elbow.bone.matrix_local.to_quaternion().inverted() @
             wrist.bone.matrix_local.to_quaternion())


def mix(a, b, w):
    return Vector(a).lerp(Vector(b), w)


def deck_pose(t):
    upper_body(t*.23, False)
    for side in ("l", "r"):
        leg_reach(deck_foot(side, 0, False))


def exchange(t):
    deck_pose(t)
    reach = ease((t-.10)/.42)*(1-ease((t-.72)/.28))
    take = ease((t-.54)/.34)
    for side, sign, hold in (("l",1.,1.-take),("r",-1.,take)):
        bent = max(hold, reach)
        arm(side, mix((sign*.13,-.10,-1),(sign*.19,-.45,-.85),bent),
            mix((sign*.08,-.16,-1),(sign*.08,-.98,-.04),bent))
    spine=BONES["spine_03"]
    set_pose(spine,Quaternion(X,radians(-3.0*reach)) @ spine.matrix.to_quaternion())


def high_five(t, side):
    deck_pose(t)
    up = ease(t/.42)*(1-ease((t-.64)/.36))
    sign = 1 if side == "l" else -1
    arm(side,mix((sign*.14,-.08,-1),(sign*.24,-.85,-.22),up),
        mix((sign*.03,-.19,-1),(sign*.06,-.27,.91),up))
    spine = BONES["spine_03"]
    set_pose(spine,Quaternion(Z,radians(-sign*5.5*up)) @ spine.matrix.to_quaternion())


def pelvis_pose(pitch, lowering=0):
    hip = BONES["pelvis"]
    orient = Quaternion(X,radians(pitch))
    hip.matrix = Matrix.Translation(hip.bone.head_local-Z*lowering) @ (orient @ hip.bone.matrix_local.to_quaternion()).to_matrix().to_4x4()
    bpy.context.view_layer.update()
    return orient


def swimming_legs(pitch, tuck, spread, flutter):
    aft = pitch @ -Z
    dorsal = pitch @ Y
    for sign, side in ((1,"l"),(-1,"r")):
        thigh, shin, foot, toes=(BONES[f"{name}_{side}"] for name in ("thigh","calf","foot","ball"))
        sweep=sin(flutter+sign*pi*.5)*.13
        upper=(aft + X*(sign*spread) - dorsal*(tuck*.72+sweep)).normalized()
        lower=(aft + dorsal*(tuck*1.24-sweep) + X*(sign*spread*.38)).normalized()
        aim(thigh,shin,upper,Y,dorsal)
        aim(shin,foot,lower,Y,dorsal)
        foot_axis=(lower-dorsal*.18).normalized()
        aim(foot,toes,foot_axis,Z,-dorsal)


def aquatic_entry(t):
    if t < .29:
        load=ease(t/.21)*(1-ease((t-.21)/.08))
        pelvis_pose(23*load,.18*load)
        for side, sign in (("l",1.),("r",-1.)):
            arm(side,(sign*.21,.31*load,-1),(sign*.13,-.31-.23*load,-1))
            leg_reach(deck_foot(side,0,False))
        return
    sub=ease((t-.46)/.27)
    reach=ease((t-.57)/.29)
    pose=pelvis_pose(8+73*sub)
    swimming_legs(pose,.09+.57*sin(pi*sub),.045+.14*sin(pi*sub),t*48)
    for side, sign in (("l",1.),("r",-1.)):
        opening=ease((t-.81)/.19)
        if side=="l":
            up=reach
        else:
            up=reach*(1-.91*opening)
        arm(side,mix((sign*.18,-.18,-1),(sign*.14,-.97,.07),up),
            mix((sign*.10,-.18,-1),(sign*.15,-.98,.11),up))
    head=BONES["Head"]
    set_pose(head,Quaternion(X,radians(-52*reach)) @ head.matrix.to_quaternion())


def vertical_thrust(t):
    load=ease(t/.36)
    kick=ease((t-.36)/.19)
    recover=ease((t-.57)/.43)
    legs_open=max(.48*recover, .55+.45*load-kick)
    pose=pelvis_pose((6+4*load)*(1-kick)-2*kick*(1-recover),.048*load*(1-kick))
    for side, sign in (("l",1.),("r",-1.)):
        thigh, shin, foot, toes=(BONES[f"{name}_{side}"] for name in ("thigh","calf","foot","ball"))
        upper=(pose @ Vector((sign*(.09+.78*legs_open),-.79*legs_open,-.95+.60*legs_open))).normalized()
        lower=(pose @ Vector((sign*(.06+.36*legs_open),.85*legs_open,-.94+.25*legs_open))).normalized()
        aim(thigh,shin,upper,Y,-Y)
        aim(shin,foot,lower,Y,-Y)
        aim(foot,toes,lower.lerp(Vector((sign*.72,-.68,0)),legs_open*.70),Z,-Y)
        scull=.50-.26*kick+.12*recover
        arm(side,(sign*(.37+.17*load),-.24,-.85),(sign*scull,-.40,-.44-.53*kick))


def author(name, frames, pose):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    RIG.animation_data.action = action
    SCENE.frame_end = frames
    for frame in range(frames+1):
        SCENE.frame_set(frame)
        for bone in BONES:
            bone.rotation_mode = "QUATERNION"
            bone.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        pose(frame/frames)
        for bone in BONES:
            if bone.name != "root":
                bone.keyframe_insert("rotation_quaternion", frame=frame, group=bone.name)
        BONES["pelvis"].keyframe_insert("location",frame=frame,group="pelvis")
    bpy.ops.export_scene.fbx(filepath=str(DEST / (name+".fbx")),use_selection=True,
        object_types={"ARMATURE"},add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,bake_anim_simplify_factor=0.,axis_forward="-Z",axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL")
    return action


def main():
    bpy.ops.object.select_all(action="DESELECT")
    RIG.hide_set(False)
    RIG.select_set(True)
    bpy.context.view_layer.objects.active = RIG
    clip = author("WPS_Ceremony_Pennants", 108, exchange)
    author("WPS_Ceremony_HighFiveLeft", 54, lambda t: high_five(t,"l"))
    author("WPS_Ceremony_HighFiveRight", 54, lambda t: high_five(t,"r"))
    author("WPS_Aquatic_Entry", 162, aquatic_entry)
    author("WPS_Aquatic_VerticalThrust", 90, vertical_thrust)
    RIG.animation_data.action = clip
    SCENE.frame_end = 108
    SCENE.frame_set(0)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE),compress=True)


if __name__ == "__main__":
    main()
