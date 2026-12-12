"""Fit Athlete 002's local surface from AnatomicalReconstructionVerification.Before.

Run in background Blender with the production Blend open. Stage both outputs in
Temp. The runtime continues to use the production pose drivers and GPU skinning.
"""
import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import FitAthleteDeepHip as calibration
from FitAthleteArticulation import blended_frame, ease_contact, intersections, transform
from FitAthleteStructuralHip import blender_skin_comparison, local_pivot, rest_patch_audit
from RefineAthleteLowerBody import smooth, weights_for_body
from RefineBalancedAthlete import export

SCRATCH = calibration.ROOT / "Temp/Wps33A7A"
EVIDENCE = calibration.ROOT / "docs/Evidence/Milestone33A7A"


def polar_frames(frame):
    # Strip the scale/shear of the chordal blend. Correct the rare reflection.
    u, _, vt = np.linalg.svd(frame[:, :, :3])
    u[:, :, -1] *= np.linalg.det(u @ vt)[:, None]
    return u @ vt


def differential_surface(points, baseline, rotation, anchor, guide, edges):
    """Solve a screened Poisson surface with transported bind-space edge vectors."""
    a, b = edges.T
    edge = points[b] - points[a]
    cost = 1 / np.maximum(.008, np.linalg.norm(edge, axis=1))
    size = len(points)
    degree = np.bincount(a, cost, size) + np.bincount(b, cost, size)
    desired = np.einsum("vij,vj->vi", (rotation[a] + rotation[b]) * .5, edge)
    # A patch boundary is fixed. The reconstructed interior retains a weak
    # attachment to its volume reference while neighboring edges share strain.
    surface = baseline.copy()
    for _ in range(65):
        error = (surface[b] - surface[a] - desired) * cost[:, None]
        force = np.stack([np.bincount(a, d, size) - np.bincount(b, d, size) for d in error.T], axis=1)
        surface += .74 * (force / np.maximum(1., degree[:, None]) + .045 * (anchor - surface)) * guide[:, None]
    return surface


def regions(points, weights, names):
    x, y, z = points.T
    masks = []
    for side, sign in (("l", 1), ("r", -1)):
        lateral = sign * x
        hip = smooth(.012, .071, lateral) * smooth(.659, .783, z) * (1 - smooth(1.016, 1.142, z))
        hip *= 1 - smooth(.20, .255, lateral)
        shoulder = smooth(.055, .165, lateral) * smooth(1.19, 1.37, z) * (1 - smooth(1.56, 1.635, z))
        limb = weights[:, names.index("upperarm_" + side)] + weights[:, names.index("lowerarm_" + side)]
        wrist_free = 1 - smooth(.05, .48, weights[:, names.index("hand_" + side)])
        masks += [hip, np.maximum(shoulder, smooth(.12, .80, limb)) * wrist_free]
    return masks


def field_skin(points, matrices, names, side, upper, seed):
    """Carry each vertex's bind isovalue through a smooth union of tissue fields."""
    sign = 1 if side == 0 else -1
    suffix = "l" if side == 0 else "r"
    if upper:
        # Pectoral/lat mass, soft deltoid cap, humeral belly and proximal forearm.
        parts = [("spine_03", (.112,.013,1.434),(.137,.120,.154)),
                 ("clavicle_"+suffix,(.194,.032,1.492),(.097,.089,.089)),
                 ("upperarm_"+suffix,(.267,.041,1.422),(.080,.079,.149)),
                 ("upperarm_"+suffix,(.316,.042,1.316),(.062,.064,.125)),
                 ("lowerarm_"+suffix,(.383,.021,1.202),(.054,.055,.099))]
        smoothing = .046
    else:
        parts = [("pelvis",(.093,.017,.997),(.137,.132,.18)),
                 ("pelvis",(.108,.062,.920),(.110,.090,.103)),
                 ("thigh_"+suffix,(.118,.005,.834),(.112,.111,.205))]
        smoothing = .082
    def evaluate(surface, posed):
        result = grad = None
        for bone, center, radii in parts:
            frame = matrices[names.index(bone)]
            rotation = frame[:3,:3] if posed else np.eye(3)
            origin = rotation @ (np.array(center)*[sign,1,1])
            if posed: origin += frame[:3,3]
            # Tilt the arm ellipsoids along the fitted upper/lower-arm shaft.
            orientation = np.eye(3)
            if upper and "arm_" in bone:
                angle = -.47*sign
                orientation = np.array([[np.cos(angle),0,np.sin(angle)],[0,1,0],[-np.sin(angle),0,np.cos(angle)]])
            axes = rotation @ orientation
            q = ((surface-origin)@axes) / radii
            length = np.maximum(1e-7,np.linalg.norm(q,axis=1))
            scale = min(radii)
            distance = (length-1)*scale
            normal = (q / (length[:,None]*radii))@axes.T * scale
            if result is None:
                result, grad = distance, normal
            else:
                h = np.clip(.5+.5*(distance-result)/smoothing,0,1)
                result = h*result + (1-h)*distance-smoothing*h*(1-h)
                grad = h[:,None]*grad+(1-h[:,None])*normal
        return result, grad
    iso,_ = evaluate(points,False)
    result=seed.copy()
    for _ in range(5):
        value,normal=evaluate(result,True)
        error=np.clip(iso-value,-.018,.018)
        result+=normal*(error/np.maximum(.18,np.einsum("ij,ij->i",normal,normal)))[:,None]
    return result



def pose_atlas(poses, profile, keys):
    import gzip
    from mathutils import Quaternion
    bones = {}
    with gzip.open(SCRATCH/"Before-bones.csv.gz","rt") as data:
        for line in data:
            move,frame,bone,_,_,_,x,y,z,w=line.strip().split(",")
            bones.setdefault((move,int(frame)),{})[bone]=Quaternion(tuple(map(float,(w,x,y,z)))).normalized()
    atlas, new_groups, retired = {}, [], []
    for side, letter in enumerate(("L","R")):
        full = ("Left","Right")[side]
        for upper in (True,):
            joint = full+("UpperArm" if upper else "UpperLeg")
            originals=[g for g in profile["groups"] if g["joint"]==joint and not g.get("fieldContact")]
            channels=[c["shape"] for g in originals for c in g["channels"]]
            if not upper: channels.append("Hip_"+letter+"_Seated")
            retired+=channels
            names = ["Muscle_"+joint+"_"+str(i+1) for i in range(12 if upper else 5)]
            ref = "spine_03" if upper else "pelvis"
            limb = ("upperarm_" if upper else "thigh_")+letter.lower()
            support = ("clavicle_" if upper else "thigh_")+letter.lower()
            order=list(poses)
            def relative(bone):
                return np.array([tuple(bones[p][ref].inverted() @ bones[p][bone]) for p in order])
            q, q2 = relative(limb),relative(support)
            neutral=q[order.index(("Standing",16))]
            distance = 1-(.82*abs(q@q.T)+.18*abs(q2@q2.T))
            gate = 1-smooth(np.cos(np.radians(51 if upper else 47)/2),np.cos(np.radians(21 if upper else 19)/2),abs(q@neutral))
            eligible = (gate>.45) & np.array([p[1]%4==0 for p in order])
            # Start with a high-load sample. Add the most distinct uncovered pose.
            nearest=1-abs(q@neutral)
            centers=[]
            for _ in names:
                j=int(np.argmax(np.where(eligible, nearest,-1)))
                centers.append(j)
                nearest=np.minimum(nearest,distance[j])
            near,far=16, (96 if upper else 69)
            basis=smooth(np.cos(np.radians(far)/2),np.cos(np.radians(near)/2),1-distance[:,centers])
            basis*= (gate/np.maximum(1,basis.sum(axis=1)))[:,None]
            def unity(v):return dict(zip("wxyz",map(float,v)))
            group=dict(joint=joint,neutral=unity(neutral),neutralStart=21 if upper else 19,
                       neutralEnd=51 if upper else 47,nearAngle=near,farAngle=far,fullPoseWeight=True,
                       supportJoint=full+"Shoulder" if upper else "",
                       channels=[dict(shape=n,center=unity(q[j]),supportCenter=unity(q2[j])) for n,j in zip(names,centers)])
            new_groups.append(group)
            atlas[(side,upper)]=(names,dict(zip(order,basis)),channels)
    profile["groups"]=new_groups+[g for g in profile["groups"] if g.get("fieldContact") or "Leg" in g["joint"]]
    (SCRATCH/"Athlete002Articulation.json").write_text(json.dumps(profile,indent=2)+"\n")
    return atlas,retired



def fit():
    if Path(bpy.data.filepath).resolve() != calibration.SOURCE.resolve():
        raise ValueError("Load the production source.")
    body = bpy.data.objects["AthleteBody"]
    rig = body.parent
    points = np.array([v.co[:] for v in body.data.vertices])
    blocks = list(body.data.shape_keys.key_blocks)[1:]
    keys = [key.name for key in blocks]
    offsets = np.array([[v.co[:] for v in key.data] for key in blocks]) - points
    names, weights = weights_for_body(body)
    weights = weights.astype(float)
    mask = regions(points, weights, names)
    edges = np.array([tuple(e.vertices) for e in body.data.edges])
    body.data.calc_loop_triangles()
    faces = np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    slots = [names.index(n) for n in ("pelvis", "thigh_l", "thigh_r")]
    calibration.CALIBRATION, calibration.EVIDENCE = SCRATCH, EVIDENCE
    matrices, values, angles = calibration.read_calibration(names, keys)
    report = {"bind_hip": rest_patch_audit(points, weights, slots, faces, edges, rig)}
    tree = BVHTree.FromPolygons([Vector(p) for p in points], faces.tolist(), all_triangles=True)
    report["shoulder_pivot"] = {}
    for side in ("l","r"):
        name = "upperarm_" + side
        head = rig.data.bones[name].head_local
        report["shoulder_pivot"][name] = {"position": list(head), "front_rear_up_m": [
            tree.ray_cast(head, Vector(d))[3] for d in ((0,-1,0),(0,1,0),(0,0,1))]}
    # Refit relative femur share through a longer band. The posterior
    # gluteal fold and medial opening have distinct heights and mobility.
    x, y, z = points.T
    candidate = weights.copy()
    for side, slot in enumerate(slots[1:]):
        mass = weights[:,slots[0]] + weights[:,slot]
        posterior = smooth(-.035,.08,y)
        medial = 1 - smooth(.045,.13,abs(x))
        hinge = .923 - .033 * posterior - .020 * medial
        thigh = mass * (1 - smooth(hinge-.093, hinge+.086, z))
        shift = np.clip(thigh - weights[:,slot], -.21, .21) * mask[2*side] * .19
        shift[(weights[:,slot] < .001) | (weights[:,slots[0]] < .001)] = 0
        candidate[:,slot] += shift
        candidate[:,slots[0]] -= shift
    changed = np.flatnonzero(np.max(abs(weights-candidate),axis=1) > 1e-7)
    report["weight_vertices"] = len(changed)
    report["max_weight_change"] = float(abs(weights-candidate).max())
    report["fit_hip"] = rest_patch_audit(points, candidate, slots, faces, edges, rig)
    for pose in [("Sitting",16),("Eggbeater",8),("Swimming",16)]:
        m = matrices[pose]
        linear, volume = blender_skin_comparison(body,points,names,m)
        surface = transform(blended_frame(m,weights),points+np.einsum("s,svj->vj",values[pose],offsets))
        region = (mask[0]+mask[2] if pose[0] != "Swimming" else mask[1]+mask[3])[faces].mean(axis=1)>.40
        bind_area = areas(points,faces[region])
        def stats(v):
            ratio = areas(v,faces[region])/bind_area
            return [int(sum(ratio<.35)),int(sum(ratio>2)),int(intersections(v,faces,region))]
        trials = {"all":stats(surface),"bare":stats(linear),"preserve_volume":stats(volume)}
        for tag in ("Seated","UpperLeg","HipContour","Deltoid","FieldArm","UpperArm","Shoulder"):
            active = np.array([tag in k for k in keys])
            trials["only_"+tag] = stats(transform(blended_frame(m,weights),points+np.einsum("s,svj->vj",values[pose]*active,offsets)))
        pivots = slots if pose[0] != "Swimming" else [names.index(n) for n in ("spine_03","upperarm_l","upperarm_r")]
        for axis, label in enumerate(("lateral","rear","up")):
            for shift in (-.012,.012):
                d=np.zeros(3)
                d[axis]=shift
                trials[label+str(shift)] = stats(transform(blended_frame(local_pivot(m,pivots,d),weights),points))
        report.setdefault("isolation",{})[str(pose)] = trials

    profile=json.loads((calibration.ROOT/"Tools/Art/Athlete002Articulation.json").read_text())
    atlas, retired = pose_atlas(matrices,profile,keys)
    additions = [name for new,_,_ in atlas.values() for name in new]
    keys += additions
    blank=np.zeros((len(additions),len(points),3))
    offsets=np.concatenate((offsets,blank))
    old_values={pose:np.concatenate((value,np.zeros(len(additions)))) for pose,value in values.items()}
    values={p:v.copy() for p,v in old_values.items()}
    for new,table,old in atlas.values():
        for p,v in values.items():
            v[[keys.index(k) for k in old]]=0
            v[[keys.index(k) for k in new]]=table[p]
    fitted = offsets.copy()
    # Use the measured animation-dependent coefficients directly. Simultaneous
    # regression accounts for the overlap between the anatomical and field fits.
    for ix, region in enumerate(mask):
        side = ix//2
        upper = ix%2
        letter = "R" if side else "L"
        full = "Right" if side else "Left"
        extra = [k for k in keys if k.startswith("Shoulder_"+letter) or
                 (upper and side and k.startswith("FieldArm_"))] if upper else [k for k in keys if k.startswith("HipContour_"+letter)]
        indices = [keys.index(k) for k in ((atlas[(side,True)][0] if upper else [])+extra)]
        ids = np.flatnonzero(region>.0001)
        inner = np.zeros(len(points),bool)
        inner[ids]=True
        local_edges = edges[inner[edges].any(axis=1)]
        patch = np.unique(local_edges)
        edge = np.searchsorted(patch,local_edges)
        guide = region[patch]
        original, w, c = points[patch], weights[patch], candidate[patch]
        deltas = offsets[:,patch]
        activations, targets = [], []
        for pose, m in matrices.items():
            # Odd frames never train the fit.
            if pose[1]%4: continue
            v = values[pose]
            frame = blended_frame(m,c)
            current = transform(frame, original+np.einsum("s,svj->vj",v,deltas))
            before = transform(blended_frame(m,w),original+np.einsum("s,svj->vj",old_values[pose],deltas))
            if pose[0]=="Standing":
                target = before
                importance = 14.
            else:
                bare = transform(frame,original)
                volume = calibration.dual_quaternion_skin(m,c,original)
                # A smooth muscle envelope displaces the hollow while its negative
                # branch also relaxes raised tissue. Keep a bounded normal response.
                seed = .67*volume + .33*before
                implicit = field_skin(original,m,names,side,upper,seed)
                anchor = .78*implicit + .22*current
                target = differential_surface(original,before,polar_frames(frame),anchor,guide,edge)
                # Transport the surface rather than adding a radial muscle bulge.
                # Keep the volume reference in the interior of the hinge.
                fraction = .49 if upper else .86
                target += (fraction*guide)[:,None]*(anchor-target)
                if not upper:
                    # Independently transport the two ends of each longitudinal
                    # skin strip and interpolate its tangents through the bend.
                    # The upper endpoint follows the pelvis, the lower the femur.
                    low,high=.665,1.145
                    t=np.clip((original[:,2]-low)/(high-low),0,1)[:,None]
                    lower=original.copy()
                    higher=original.copy()
                    lower[:,2]=low
                    higher[:,2]=high
                    thigh,hip=m[slots[side+1]],m[slots[0]]
                    lo=lower@thigh[:3,:3].T+thigh[:3,3]
                    hi=higher@hip[:3,:3].T+hip[:3,3]
                    span=np.minimum(high-low,np.linalg.norm(hi-lo,axis=1))[:,None]
                    ribbon=(2*t**3-3*t*t+1)*lo+(-2*t**3+3*t*t)*hi
                    ribbon+=span*((t**3-2*t*t+t)*thigh[:3,2]+(t**3-t*t)*hip[:3,2])
                    posterior=smooth(-.055,.045,original[:,1])
                    front_direction=-(1-t)*thigh[:3,1]-t*hip[:3,1]
                    front_direction/=np.maximum(.01,np.linalg.norm(front_direction,axis=1,keepdims=True))
                    deficit=np.einsum("ij,ij->i",ribbon-before,front_direction)
                    front=np.clip(deficit,-.015,.064)[:,None]*front_direction
                    back=.27*(implicit-before)
                    blend=smooth(18,76,angles[pose][side])*guide
                    target=before+blend[:,None]*((1-posterior[:,None])*front+posterior[:,None]*back)
                importance = 2.8 if pose[0]=="Sitting" and not upper else 1.
            delta = np.einsum("vij,vj->vi",np.linalg.pinv(frame[:,:,:3],rcond=.20),target-current)
            activations.append(v[indices]*importance)
            targets.append((delta*importance).reshape(-1))
        a = np.array(activations)
        solve = np.linalg.solve(a.T@a + .27*np.eye(len(indices)), a.T)
        corrections = (solve@np.array(targets)).reshape(len(indices),len(patch),3)
        maximum = .065 if upper else .085
        corrections *= np.minimum(1, maximum/np.maximum(1e-8,np.linalg.norm(corrections,axis=2)))[:,:,None]
        for i,delta in zip(indices,corrections):
            fitted[i,patch] += delta * smooth(.001,.20,guide)[:,None]
    assert np.isfinite(fitted).all() and abs(candidate.sum(axis=1)-1).max()<1e-5
    assert candidate.min() >= -1e-8 and (candidate>0).sum(axis=1).max()<=4
    for i in changed:
        for slot in slots:
            if candidate[i,slot]>0:
                body.vertex_groups[slot].add([int(i)],float(candidate[i,slot]),"REPLACE")
            elif weights[i,slot]>0:
                body.vertex_groups[slot].remove([int(i)])
    for name in additions:
        blocks.append(body.shape_key_add(name=name,from_mix=False))
    for i,k in enumerate(blocks):
        if k.name in retired:
            body.shape_key_remove(k)
            continue
        if np.any(fitted[i] != offsets[i]):
            k.data.foreach_set("co",(points+fitted[i]).ravel())
    report["channel_delta_mm"] = {k:round(float(d),3) for k,d in zip(keys,1000*np.linalg.norm(fitted-offsets,axis=2).max(axis=1))}
    report["sample_metrics"] = {}
    for pose in (("Standing",17),("Sitting",16),("Eggbeater",9),("Swimming",17),("Sprint",9),("Shoot",23),("Goalkeeper",9)):
        m,v=matrices[pose],values[pose]
        samples=[]
        for w,off,v in ((weights,offsets,old_values[pose]),(candidate,fitted,values[pose])):
            surf=transform(blended_frame(m,w),points+np.einsum("s,svj->vj",v,off))
            samples.append(surf)
        entry={"max_surface_delta_mm":float(1000*np.linalg.norm(samples[0]-samples[1],axis=1).max())}
        for label,guide in (("hip",mask[0]),("shoulder",mask[1]),("throw_arm",mask[3])):
            region=guide[faces].mean(axis=1)>.4
            f=faces[region]
            vals=[]
            for surf in samples:
                ratio=areas(surf,f)/areas(points,f)
                patch=surf[f].copy()
                patch-=patch.mean(axis=(0,1))
                vol=abs(np.einsum("ij,ij->i",patch[:,0],np.cross(patch[:,1],patch[:,2])).sum())/6
                vals.append([int(sum(ratio<.35)),int(sum(ratio>2)),int(intersections(surf,faces,region)),round(float(vol*1e6),2)])
            entry[label]=vals
        report["sample_metrics"][str(pose)]=entry
    (EVIDENCE/"Source-fit.json").write_text(json.dumps(report,indent=2)+"\n")
    export(SCRATCH/calibration.FBX.name,[rig,body,bpy.data.objects["WaterPoloCap"],bpy.data.objects["CapNumber"]])
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SCRATCH/calibration.SOURCE.name),compress=True,relative_remap=False)


def areas(points,faces):
    a,b,c = points[faces].transpose(1,0,2)
    return np.maximum(1e-10,np.linalg.norm(np.cross(b-a,c-a),axis=1))


if __name__ == "__main__":
    fit()

