"""Build the editable coach and its Unity export from the supplied Meshy maps.

Run Blender in background with PoolsideOfficial.blend as the read-only reference:
blender -b <PoolsideOfficial.blend> --python Tools/Art/PrepareProfessionalCoach.py
"""
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

root = Path(__file__).resolve().parents[2]
source = root / "SourceAssets/Coaches/WPS_Coach_001"
export = root / "Assets/Equipment/ProfessionalCoach"
export.mkdir(parents=True, exist_ok=True)
blend = source / "Blender"
blend.mkdir(exist_ok=True)
path, = source.rglob("Meshy_AI_Navy_Polo_Athletic_Outfit_20261129_texture.fbx")
rig = bpy.data.objects["Armature"]
rig.animation_data_clear()
for obj in list(bpy.context.scene.objects):
    if obj != rig:
        bpy.data.objects.remove(obj, do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(path))
coach, = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
points = [coach.matrix_world @ v.co for v in coach.data.vertices]
bottom = min(v.z for v in points)
scale = 1.82 / (max(v.z for v in points) - bottom)
points = [Vector((v.x * scale, v.y * scale, (v.z - bottom) * scale)) for v in points]
coach.name = coach.data.name = "Coach Body"
coach.matrix_world = Matrix.Identity(4)


def fade(a, b, x):
    t = max(0., min(1., (x - a) / (b - a)))
    return t * t * (3. - 2. * t)


def landmarks(side):
    return [Vector((side*x, y, z)) for x, y, z in
            ((.185,.050,1.455),(.326,.051,1.255),(.439,-.015,1.009),(.479,-.028,.901))]


def target_arm(side):
    return [Vector((side*x, y, z)) for x, y, z in
            ((.181,.052,1.451),(.424,.056,1.451),(.695,.052,1.451),(.81,.047,1.451))]


bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
for side, suffix in ((1, "l"), (-1, "r")):
    bones = rig.data.edit_bones
    target = target_arm(side)
    for i, role in enumerate(("upperarm", "lowerarm", "hand")):
        bone = bones[f"{role}_{suffix}"]
        bone.head = target[i]
        bone.tail = target[i+1]
    bones[f"clavicle_{suffix}"].tail = target[0]
    hip = Vector((side*.118,.035,.933))
    knee = Vector((side*.154,.031,.513))
    ankle = Vector((side*.180,.062,.103))
    toe = Vector((side*.188,-.071,.033))
    for role, a, b in (("thigh",hip,knee),("calf",knee,ankle),("foot",ankle,toe),
                       ("ball",toe,toe+Vector((0,-.070,0)))):
        bone = bones[f"{role}_{suffix}"]
        bone.head, bone.tail = a, b
bpy.ops.object.mode_set(mode="OBJECT")


def axis_map(p, a, b, c, d):
    direction = (b-a).normalized()
    along = (p-a).dot(direction)
    normal = p-a-direction*along
    return c + (d-c)*(along/(b-a).length) + direction.rotation_difference((d-c).normalized()) @ normal


groups = {}
for vertex, p in zip(coach.data.vertices, points):
    side, suffix = (1,"l") if p.x >= 0 else (-1,"r")
    x, z = abs(p.x), p.z
    orig, goal = landmarks(side), target_arm(side)
    # The sleeve shares the shoulder deformation across the first ring of fabric.
    inner = .187 + .24 * max(0., 1.38-z)
    sleeve = fade(inner, inner + .105, x) * fade(.79,.85,z) * (1-fade(1.50,1.58,z))
    elbow = fade(-.052,.065,(p-orig[1]).dot((orig[2]-orig[0]).normalized()))
    wrist = fade(-.036,.040,(p-orig[2]).dot((orig[3]-orig[1]).normalized()))
    arm = (1-elbow, elbow*(1-wrist), elbow*wrist)
    mapped = sum((axis_map(p,*orig[i:i+2],*goal[i:i+2])*w for i,w in enumerate(arm)), Vector())
    vertex.co = p.lerp(mapped, sleeve)
    leg = (1-sleeve) * (1-fade(.78,1.00,z))
    calf = 1-fade(.467,.560,z)
    shoe = 1-fade(.081,.163,z)
    toe = (1-fade(-.089,-.037,p.y)) * (1-fade(.045,.080,z))
    torso = 1-leg-sleeve
    gates = (1.,fade(.94,1.10,z),fade(1.08,1.25,z),fade(1.24,1.43,z),
             fade(1.48,1.59,z),fade(1.55,1.64,z),0.)
    weights = [(f"{name}_{suffix}", sleeve*w) for name,w in zip(("upperarm","lowerarm","hand"),arm)]
    weights += [(f"{name}_{suffix}", leg*w) for name,w in
                (("thigh",1-calf),("calf",calf*(1-shoe)),("foot",calf*shoe*(1-toe)),("ball",calf*shoe*toe))]
    weights += [(name,torso*(gates[i]-gates[i+1])) for i,name in
                enumerate(("pelvis","spine_01","spine_02","spine_03","neck_01","Head"))]
    weights = sorted((item for item in weights if item[1] > .0001), key=lambda item: -item[1])[:4]
    total = sum(w for _,w in weights)
    for name,w in weights:
        if name not in groups:
            groups[name] = coach.vertex_groups.new(name=name)
        groups[name].add([vertex.index],w/total,"REPLACE")

coach.parent = rig
coach.modifiers.new("Coach skin", "ARMATURE").object = rig
for polygon in coach.data.polygons:
    polygon.use_smooth = True
coach.data.update()

def load(suffix, data=False):
    image = bpy.data.images.load(str(path.with_name(path.stem + suffix + ".png")))
    if data:
        image.colorspace_settings.name = "Non-Color"
    image.pack()
    return image


def pixels(image):
    w,h = image.size
    values = np.empty((h,w,4), np.float32)
    image.pixels.foreach_get(values.reshape(-1))
    return values


def write(values, name, colorspace):
    h,w,_ = values.shape
    image = bpy.data.images.new(name,w,h,alpha=True)
    image.colorspace_settings.name = colorspace
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(values.reshape(-1))
    image.file_format = "PNG"
    image.filepath_raw = str(export / (name + ".png"))
    image.save()
    return image


base, normal, rough, metal = (load(""),load("_normal",True),load("_roughness",True),load("_metallic",True))
color = pixels(base)
belt_to_collar = np.zeros(color.shape[:2], dtype=np.float32)
uv = coach.data.uv_layers.active.data
h,w = belt_to_collar.shape
# Only triangles in the original garment envelope can contribute to the UV mask.
for face in coach.data.polygons:
    world = [points[i] for i in face.vertices]
    if max(v.z for v in world) < .91 or min(v.z for v in world) > 1.62:
        continue
    xy = np.array([tuple(uv[i].uv) for i in face.loop_indices]) * (w,h)
    x0,y0 = np.maximum(0,np.floor(xy.min(axis=0)).astype(int))
    x1,y1 = np.minimum((w,h),np.ceil(xy.max(axis=0)).astype(int)+1)
    if x1<=x0 or y1<=y0:
        continue
    yy,xx = np.ogrid[y0:y1,x0:x1]
    a,b,c = xy
    ab,ac = b-a,c-a
    det = ab[0]*ac[1]-ab[1]*ac[0]
    if abs(det)<1e-7:
        continue
    u = ((xx+.5-a[0])*ac[1]-(yy+.5-a[1])*ac[0])/det
    v = (ab[0]*(yy+.5-a[1])-ab[1]*(xx+.5-a[0]))/det
    z = world[0].z+u*(world[1].z-world[0].z)+v*(world[2].z-world[0].z)
    patch = belt_to_collar[y0:y1,x0:x1]
    mask = (u>=-.02)&(v>=-.02)&(u+v<=1.02)&(z>.92)&(z<1.62)
    np.maximum(patch,mask,out=patch)
for _ in range(3):
    belt_to_collar = np.maximum.reduce([belt_to_collar]+[np.roll(belt_to_collar,d,axis) for d in (-1,1) for axis in (0,1)])
chroma = np.clip((color[:,:,2]-color[:,:,0]-.028)/.062,0,1)
color[:,:,3] = chroma*belt_to_collar
# The source colors already live in sRGB storage. Preserve their unassociated values.
packed = write(color,"CoachColor","sRGB")
pbr = pixels(metal)
pbr[:,:,1:3] = 0
pbr[:,:,3] = np.clip(1-pixels(rough)[:,:,0],.14,.48)
write(pbr,"CoachMetalSmooth","Non-Color")
import shutil
shutil.copyfile(path.with_name(path.stem+"_normal.png"),export/"CoachNormal.png")

material = bpy.data.materials.new("Coach textured polo and skin")
material.use_nodes=True
nodes, links = material.node_tree.nodes,material.node_tree.links
shader = next(node for node in nodes if node.type=="BSDF_PRINCIPLED")
for image, inp, loc in ((base,"Base Color",(-530,250)),(rough,"Roughness",(-530,0)),(metal,"Metallic",(-530,-240))):
    node=nodes.new("ShaderNodeTexImage")
    node.image=image
    node.location=loc
    links.new(node.outputs["Color"],shader.inputs[inp])
node=nodes.new("ShaderNodeTexImage")
node.image=normal
node.location=(-530,-480)
bump=nodes.new("ShaderNodeNormalMap")
bump.location=(-210,-450)
bump.inputs["Strength"].default_value=.55
links.new(node.outputs["Color"],bump.inputs["Color"])
links.new(bump.outputs["Normal"],shader.inputs["Normal"])
coach.data.materials.clear()
coach.data.materials.append(material)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
coach.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(blend / "WPS_Coach_001.blend"))
bpy.ops.export_scene.fbx(filepath=str(export / "WPS_Coach_001.fbx"),use_selection=True,
    object_types={"ARMATURE","MESH"},add_leaf_bones=False,bake_anim=False,
    axis_forward="-Z",axis_up="Y",apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="FACE")
print("Coach export:",len(coach.data.vertices),"vertices,",len(coach.data.polygons),"triangles,",
      round(max(v.co.z for v in coach.data.vertices)-min(v.co.z for v in coach.data.vertices),4),"m")
