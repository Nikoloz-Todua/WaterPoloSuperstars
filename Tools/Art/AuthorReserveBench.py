"""Bake reserve bench Actions on a copy of the production 66-bone rig.

Open WPS_CeremonyTransitions_001.blend in Blender 5.2 and run this file.
The ceremony source is read-only. The new blend keeps the editable bench Actions.
"""
from math import cos, pi, radians, sin
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from AuthorProfessionalFlutter import BONES, RIG, ROOT, SCENE, X, Y, Z, aim, set_pose, bpy, Matrix, Quaternion, Vector
from AuthorProfessionalDeck import deck_foot, ease, leg_reach

OUTPUT = ROOT / "Assets/Resources/BenchMotion"
SOURCE = ROOT / "SourceAssets/Athletes/WPS_Animations_001/Blender/WPS_ReserveBench_001.blend"


def orient(name, pitch, yaw=0.0, roll=0.0):
    bone = BONES[name]
    q = Quaternion(Z, radians(yaw)) @ Quaternion(Y, radians(roll)) @ Quaternion(X, radians(pitch))
    set_pose(bone, q @ bone.bone.matrix_local.to_quaternion())


def arm(side, target, elbow_bias):
    upper, fore, hand = (BONES[f"{part}_{side}"] for part in ("upperarm", "lowerarm", "hand"))
    axis = target - upper.head
    a = (fore.bone.head_local - upper.bone.head_local).length
    b = (hand.bone.head_local - fore.bone.head_local).length
    distance = min(a+b-.009, max(abs(a-b)+.009, axis.length))
    axis.normalize()
    pole = (elbow_bias-axis*elbow_bias.dot(axis)).normalized()
    along = (a*a-b*b+distance*distance)/(2*distance)
    elbow = upper.head + along*axis + pole*(max(0.,a*a-along*along)**.5)
    aim(upper, fore, elbow-upper.head, -Y, -Y)
    aim(fore, hand, target-elbow, -Y, -Y)
    base = fore.matrix.to_quaternion() @ fore.bone.matrix_local.to_quaternion().inverted()
    set_pose(hand, base @ hand.bone.matrix_local.to_quaternion())


def pose(phase, style):
    h = 2*pi*phase
    rise = phase if style == "Rise" else 1-phase if style == "Sit" else float(style == "Cheer")
    lift = ease((rise-.23)/.70)
    transfer = ease(rise/.70)
    sway = (1-lift)*sin(h)*(.022 if style == "Shift" else .006)
    nod = ease(phase/.23)*(1-ease((phase-.68)/.32)) if style == "Disappointed" else 0.
    adjusted = sin(h)**2 if style == "Shift" else 0.
    lean = {"Relaxed":7., "Focused":24., "Attentive":11., "Shift":10.,
            "Disappointed":13., "Clap":12.}.get(style, 9.)
    hinge = (lean+adjusted*7+nod*11)*(1-lift)+2*lift+24*sin(pi*transfer)**2
    hips = BONES["pelvis"]
    breath = cos(h)*.003 if style in ("Relaxed","Focused","Attentive","Shift") else 0.
    hip = Vector((sway, .039-.452*transfer, .559+.367*lift+breath))
    hips.matrix = Matrix.Translation(hip) @ (Quaternion(X,radians(3+9*lift-12*sin(pi*transfer))) @
        hips.bone.matrix_local.to_quaternion()).to_matrix().to_4x4()
    bpy.context.view_layer.update()
    orient("spine_01", hinge*.78, roll=adjusted*3)
    orient("spine_02", hinge, roll=adjusted*4)
    orient("spine_03", hinge+cos(h)*.7, yaw=adjusted*5, roll=adjusted*4)
    orient("Head", hinge*.17+nod*18+cos(h)*1.6, yaw=adjusted*11+sin(h)*3.5)
    applause = ease(phase/.16)*(1-ease((phase-.82)/.18))
    clap = cos(h*(3 if style == "Clap" else 2))
    for sign, side in ((1.,"l"),(-1.,"r")):
        thigh, calf, foot, toe, point, q, extension = deck_foot(side,0,False)
        point.x = sign*(.146+.016*(1-lift))
        point.y -= .487 if side == "l" else .459
        leg_reach((thigh,calf,foot,toe,point,q,extension))
        knee = calf.head
        wrist = Vector((sign*(abs(knee.x)+.026),knee.y+.075,knee.z+.09))
        if style == "Focused" and side == "r":
            wrist += Vector((.035,-.035,-.007))
        if style == "Shift":
            wrist += Vector((sign*.025,-.03,.036))*adjusted
        down = hip + Vector((sign*.263,-.025,-.136))
        wrist = wrist.lerp(down, lift)
        if style == "Clap":
            gesture = Vector((sign*(.073+.082*(1+clap)),-.50,.914))
            wrist = wrist.lerp(gesture, applause)
        if style == "Cheer":
            height = .42+.12*(1+clap) if side == "r" else .18+.08*(1+clap)
            gesture = hip+Vector((sign*(.29 if side=="l" else .22),-.34,height))
            wrist = wrist.lerp(gesture, applause)
        arm(side,wrist,Vector((sign*.54,.23,-1)))


def author(name, frames, style):
    action = bpy.data.actions.new("Bench_"+name)
    action.use_fake_user = True
    RIG.animation_data.action = action
    SCENE.frame_end = frames
    for frame in range(frames+1):
        SCENE.frame_set(frame)
        for bone in BONES:
            bone.rotation_mode = "QUATERNION"
            bone.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        pose(frame/frames,style)
        for bone in BONES:
            if bone.name != "root":
                bone.keyframe_insert("rotation_quaternion", frame=frame, group=bone.name)
        BONES["pelvis"].keyframe_insert("location",frame=frame,group="pelvis")
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (action.name+".fbx")),use_selection=True,
        object_types={"ARMATURE"},add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,bake_anim_simplify_factor=0.,axis_forward="-Z",axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL")
    return action


def main():
    OUTPUT.mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    RIG.hide_set(False)
    RIG.select_set(True)
    bpy.context.view_layer.objects.active = RIG
    clips = (
        ("Seated_Relaxed",180,"Relaxed"), ("Seated_Focused",168,"Focused"),
        ("Seated_Attentive",192,"Attentive"), ("Seated_Posture_Adjust",162,"Shift"),
        ("Seated_Clap",96,"Clap"), ("StandUp",60,"Rise"), ("Stand_Cheer",90,"Cheer"),
        ("SitDown",78,"Sit"), ("Disappointed",126,"Disappointed"),
    )
    actions = [author(*clip) for clip in clips]
    RIG.animation_data.action = actions[0]
    SCENE.frame_end = clips[0][1]
    SCENE.frame_set(36)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE),compress=True,copy=True)


if __name__ == "__main__":
    main()
