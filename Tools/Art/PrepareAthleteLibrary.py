"""Blender 5.2, background. Build only explicit recipe IDs, never the production pilot."""
from pathlib import Path
from types import SimpleNamespace
import json
import sys
import math

import bpy
import numpy as np
from mathutils import Matrix, Vector, Quaternion
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from RefineBalancedAthlete import (ROOT, Fit, Part, import_fbx, original_models, skin_surface, maps_for,
    smooth, neighbors, point_key, triangles, make_mesh, export, image_pixels, texel_coordinates, smooth_field)
from PrepareNextGenerationAthlete import normalized
from RebuildPilotAnatomicalRig import fit_skeleton, DIGITS
from FinishAnatomicalPilot import fit_cap
from FitAthleteBallGrip import fit_digit, unit, vector, weights_for_body

RECIPES = json.loads((HERE / "AthleteLibrary.json").read_text(encoding="utf-8-sig"))
OUT = ROOT / "Assets/AthleteLibrary"
REPORTS = ROOT / "docs/Evidence/Milestone33B1"
SIDES = (("l", 1), ("r", -1))


def mark_arms(points, graph):
    # Trace each hand through its elbow, stopping below the first connection to the chest.
    for level in (1.34, 1.30, 1.26, 1.22, 1.18):
        unseen = {i for i, p in enumerate(points) if p.z < level}
        arms = set()
        while unseen:
            region = [unseen.pop()]
            for i in region:
                for j in graph[i]:
                    if j in unseen:
                        unseen.remove(j)
                        region.append(j)
            if len(region) > 120 and min(points[i].z for i in region) > .6:
                arms.update(region)
        if len(arms) > 660:
            return arms, level
    raise ValueError("Check hand/torso connectivity")


class Bind:
    def __init__(self, rig, profile, points, edges):
        self.rig = rig
        self.arm, self.leg = profile[:4], profile[5:9]
        self.arm = [Vector(p) * .001 for p in self.arm]
        self.leg = [Vector(p) * .001 for p in self.leg]
        thumb = Vector((*profile[4], 0))
        seed = Fit(rig, dict(arm=self.arm, leg=self.leg, thumbSide=thumb, armSeparation=[]))
        for side, sign in SIDES:
            raw, names, maps, inv = seed.arm_pose[side]
            wrist = seed.bones[names[2]]
            rest = Fit.hand_frame(seed.bones[names[3]] - wrist,
                                  seed.bones['index_01_'+side] - seed.bones['pinky_01_'+side])
            across = Vector((thumb.x * sign, thumb.y, 0))
            hand = Fit.hand_frame(raw[3] - raw[2], across)
            length = (raw[3]-raw[2]).length / (seed.bones[names[3]] - wrist).length
            transform = (hand @ Matrix.Diagonal(Vector((length, .97, .97))) @ rest.transposed()).to_4x4()
            transform.translation = raw[2] - transform.to_3x3() @ wrist
            maps[2] = transform
        self.bones = fit_skeleton(rig, seed)
        graph = neighbors(points, edges)
        arms, cut = mark_arms(points, graph)
        self.axes = Fit.hand_frame(self.arm[3]-self.arm[2], thumb).transposed()
        self.reach = (self.arm[3]-self.arm[2]).length
        # Use the actual breadth of each palm and local finger surface, including curled hands.
        hand = np.array([self.axes @ (Vector((abs(p.x),p.y,p.z)) - self.arm[2])
                         for i,p in enumerate(points) if i in arms])
        section = hand[(hand[:,0] > .064) & (hand[:,0] < .125),1]
        low, high = np.quantile(section, [.015,.95])
        self.width = np.clip(high-low,.080,.115)
        self.mid = low + self.width*.47
        self.fit_digits(hand)
        base = [self.weights(p, i in arms, cut) for i,p in enumerate(points)]
        weights = base
        for _ in range(9):
            updated = []
            for p,adj,original in zip(points,graph,base):
                t = .86 * smooth(.07,.17,abs(p.x))*smooth(.41,.31,abs(p.x))*smooth(1.26,1.38,p.z)*smooth(1.65,1.55,p.z)
                if t < .001 or not adj:
                    updated.append(original)
                    continue
                combo = {k:w*(1-t) for k,w in original.items()}
                for j in adj:
                    for k,w in weights[j].items():
                        combo[k] = combo.get(k,0)+t*w/len(adj)
                updated.append(combo)
            weights = updated
        self.table = {point_key(p):normalized(w) for p,w in zip(points,weights)}

    def fit_digits(self, hand):
        # Finger paths are in an orthogonal wrist frame, then reflected into the paired rig.
        self.paths = []
        for d, name in enumerate(DIGITS):
            span = self.reach
            offsets = [.60,.32,.095,-.13,-.35]
            shift = self.mid + offsets[d]*self.width
            target = span * (.69, .95, 1., .94, .83)[d]
            near = hand[(abs(hand[:,1]-shift)<.016) & (hand[:,0]>.58*span)]
            if len(near)>3:
                target = np.clip(np.quantile(near[:,0],.975),target-.017,target+.012)
            path = []
            for j, frac in enumerate((.51,.74,.89,1.) if d else (.25,.49,.76,1.)):
                along = target*frac
                lateral = shift if d else self.mid+self.width*(.23,.39,.51,.60)[j]
                samples = hand[np.argsort((hand[:,0]-along)**2+(hand[:,1]-lateral)**2)[:12]]
                depth = np.median(samples[:,2])
                path.append(Vector((along,lateral,depth)))
            self.paths.append(path)
        bpy.context.view_layer.objects.active = self.rig
        bpy.ops.object.mode_set(mode='EDIT')
        inv = self.rig.matrix_world.inverted()
        for side, sign in SIDES:
            for name,path in zip(DIGITS,self.paths):
                chain = [self.arm[2]+self.axes.transposed() @ p for p in path]
                for j,p in enumerate(chain):
                    p.x *= sign
                    label = name+('_0'+str(j+1) if j<3 else '_04_leaf')+'_'+side
                    bone = self.rig.data.edit_bones[label]
                    delta = inv @ p - bone.head
                    bone.translate(delta)
                    self.bones[label] = p
        bpy.ops.object.mode_set(mode='OBJECT')
        bpy.context.view_layer.update()

    def fingers(self,p,side):
        q = self.axes @ (p-self.arm[2])
        digit = min(range(5),key=lambda i:min((q-v).length for v in self.paths[i]))
        a,b,c,_ = self.paths[digit]
        bend = smooth(a.x-.015,a.x+.019,q.x)
        if digit==0:
            bend *= smooth(self.mid+.027,self.mid+.047,q.y)
        mid = smooth(b.x-.013,b.x+.013,q.x)
        end = smooth(c.x-.010,c.x+.009,q.x)
        values = {'hand_'+side:1.-bend}
        for k,w in enumerate((1-mid,mid*(1-end),mid*end)):
            values[f'{DIGITS[digit]}_0{k+1}_{side}'] = w*bend
        return values

    def weights(self,point,arm,cut):
        side = 'l' if point.x>=0 else 'r'
        p = Vector((abs(point.x),point.y,point.z))
        x,y,z = p
        sh,el,wr,tip = self.arm
        centre = sh.x-.018 + (sh.z-z)*(el.x-sh.x)/(sh.z-el.z)*.81
        span = .062 if z>1.37 else .037
        blend = smooth(cut-.045,cut+.028,z)
        a = ((1-blend)*float(arm)+blend*smooth(centre-span,centre+span,x))*smooth(sh.z+.136,sh.z+.045,z)
        elbow = smooth(-.063,.059,(p-el).dot((wr-sh).normalized()))
        wrist = smooth(-.042,.028,(p-wr).dot((tip-el).normalized()))
        w = {'upperarm_'+side:a*(1-elbow),'lowerarm_'+side:a*elbow*(1-wrist)}
        if a*elbow*wrist>.00001:
            w.update({k:v*a*elbow*wrist for k,v in self.fingers(p,side).items()})
        hip,knee,ankle,toe=self.leg
        leg = max(smooth(hip.z+.068,hip.z-.151,z)*smooth(.009,hip.x*.91,x),
                  smooth(hip.z-.154,hip.z-.214,z))*(1-a)
        k = smooth(knee.z+.083,knee.z-.073,z)
        f = smooth(ankle.z+.067,ankle.z-.033,z)
        t = smooth(ankle.y-.102,toe.y+.015,y)
        w.update({'thigh_'+side:leg*(1-k),'calf_'+side:leg*k*(1-f),
                  'foot_'+side:leg*k*f*(1-t),'ball_'+side:leg*k*f*t})
        collar = (1-a)*.38*smooth(.08,.19,x)*smooth(.31,.24,x)*smooth(1.39,1.54,z)*smooth(1.64,1.57,z)
        w['clavicle_'+side] = collar
        gates = [1,smooth(1.,1.14,z),smooth(1.12,1.29,z),smooth(1.24,1.42,z),smooth(1.51,1.62,z),smooth(1.60,1.68,z),0]
        for i,name in enumerate(('pelvis','spine_01','spine_02','spine_03','neck_01','Head')):
            w[name] = (1-a-leg-collar)*(gates[i]-gates[i+1])
        return {k:v for k,v in w.items() if v>.00001}

    def bind(self,p):
        return p,self.table[point_key(p)]


def correctives(body,fit):
    body.shape_key_add(name='Basis')
    # Restore volume lost to linear skinning. Compute the local offset from the
    # two-segment rotation and this mesh's actual weights around each pivot.
    for side,sign in SIDES:
        for joint,poses in [('upperarm',{'Lowered':(.09,-.08,-.99),'Forward':(.38,-.90,-.14),
                                         'Elevated':(.43,-.03,.90),'Loaded':(.71,.54,.45)}),
                            ('thigh',{'Aquatic':(.48,-.69,-.55),'Deep':(.4,-.91,.22),'Seated':(.07,-1,0)})]:
            shoulder = joint=='upperarm'
            origin = fit.bones[joint+'_'+side]
            axis = (fit.bones[('lowerarm' if shoulder else 'calf')+'_'+side]-origin).normalized()
            for label,d in poses.items():
                prefix = 'Shoulder' if shoulder else 'Hip' if label=='Seated' else 'HipContour'
                key = body.shape_key_add(name=f'{prefix}_{side.upper()}_{label}',from_mix=False)
                key.value = 0
                rot = axis.rotation_difference(Vector((sign*d[0],d[1],d[2])).normalized())
                for v in body.data.vertices:
                    delta = v.co-origin
                    if delta.length>.205:continue
                    w = sum(g.weight for g in v.groups if body.vertex_groups[g.group].name==joint+'_'+side)
                    if not .01<w<.99:continue
                    linear = Matrix.Identity(3)*(1-w)+rot.to_matrix()*w
                    loss = Quaternion().slerp(rot,w) @ delta - linear @ delta
                    fix = linear.inverted_safe() @ loss * (.68*smooth(.205,.097,delta.length))
                    if fix.length>.026:fix = fix.normalized()*.026
                    key.data[v.index].co += fix


def headgear(body,rig,profile):
    head = json.loads((HERE/'Athlete002StudioHead.json').read_text())
    y,z = [v*.001 for v in profile[9]]
    head['shellCenter'] = [0,y,z]
    head['earCenter'] = [profile[10]*.001,y+.007,z+.010]
    head['printBounds'] = [y-.054,y+.009,z+.05,z+.093]
    head['clothClearance'] = .006
    tree = BVHTree.FromPolygons([v.co for v in body.data.vertices],[tuple(t.vertices) for t in body.data.polygons])
    strap = [[profile[10]*.001+.011,y+.005,z-.009]]
    # Project the strap onto the cheek and underside of the jaw.
    for x,dy,dz in [(.083,-.019,-.04),(.066,-.060,-.072),(.036,-.091,-.088),(0,-.099,-.092)]:
        pos,normal,_,_=tree.find_nearest(Vector((x,y+dy,z+dz)))
        pos += normal*.0055
        if not x:pos.x=0
        strap.append(list(pos))
    head['strapFromLeftGuard'] = strap
    cap,printing = fit_cap(body,rig,head)
    # For voluminous hair, fit cloth to a gently rounded compressed crown.
    # Retain the same pattern, border angles, ear assemblies, strap and UVs.
    rounded = len(profile)>13
    center = Vector(head['shellCenter'])
    if rounded:
        crown_radii = [n*.001 for n in profile[13]]
        head['compressedCrownRadii'] = crown_radii
        for v in cap.data.vertices:
            if v.index>=1281:break
            d = (v.co-center).normalized()
            r = sum((x/a)**2 for x,a in zip(d,crown_radii))**-.5
            v.co = center+d*r
        cloth = BVHTree.FromPolygons([v.co for v in cap.data.vertices],
                                     [tuple(t.vertices) for t in cap.data.polygons if t.material_index==0])
        for v in printing.data.vertices:
            s = 1 if v.co.x>0 else -1
            start = Vector((s*.18,v.co.y,v.co.z))
            pos = cloth.ray_cast(start,Vector((-s,0,0)),.18)[0]
            if pos is None:raise ValueError("Number panel missed cap")
            v.co.x = pos.x+s*.0013
    # Ear positions can differ across sides, particularly for tilted heads.
    # Fit the two guards and their strap anchors independently on the shared design.
    offsets = []
    for sign in (-1,1):
        radii = []
        for dy in (-.017,0,.017):
            for dz in (-.02,0,.02):
                hit = tree.ray_cast(Vector((sign*.20,y+.007+dy,z+.010+dz)),Vector((-sign,0,0)),.2)[0]
                if hit is not None:radii.append(abs(hit.x))
        radius = float(np.median(radii))+.001
        shift = radius - head['earCenter'][0]
        offsets.append(shift)
        for v in cap.data.vertices:
            if v.index<1281 or sign*v.co.x<=0:continue
            if v.index<1281+2*97:
                v.co.x += sign*shift
            else:
                v.co.x += sign*shift*smooth(.040,.090,abs(v.co.x))
    head['guardAdjustments'] = offsets
    # Only under cloth. Uncapped mesh and hairstyle are untouched.
    crown = BVHTree.FromPolygons([v.co for v in cap.data.vertices],
                                  [tuple(t.vertices) for t in cap.data.polygons if t.material_index==0])
    hair = body.data.shape_keys.key_blocks['CappedHair']
    center = Vector(head['shellCenter'])
    for v in body.data.vertices:
        if v.co.z < z+(.006 if rounded else .034):continue
        radial = (v.co-center).normalized()
        if rounded:
            # Include the vertices just below the hem so a coarse hair triangle
            # cannot bridge over the fabric. Fade at the temples and forehead.
            r = sum((x/a)**2 for x,a in zip(radial,crown_radii))**-.5
            front = max(0.,-radial.y)**3
            hem = z+.012+.039*front
            weight = smooth(hem-.008,hem+.013,v.co.z)
            hair.data[v.index].co = v.co-radial*max(0.,(v.co-center).length-r+.012)*weight
        else:
            hit = crown.ray_cast(center+radial*.25,-radial,.25)[0]
            if hit is not None:
                hair.data[v.index].co = v.co-radial*min(.024,max(.007,(v.co-hit).dot(radial)+.011))
    return [cap,printing],head

def clear_sphere(pose,anchor,points,weights,joints,normal,names,parent,digits,wet):
    """Refine all influenced vertices together, including the webbing between digits."""
    def xyz(p):
        return np.array([p[k] for k in 'xyz'])
    centre = xyz(anchor)+normal*.110
    region = weights.sum(axis=1)>.001
    points,weights = points[region],weights[region]
    positions = points.copy()
    for i,(digit,slots,mask,tip) in enumerate(digits):
        hand = pose[i*3:i*3+3]
        keep = weights[:,slots].sum(axis=1)>.001
        coords = points[keep]
        bind = [joints[names[k]] for k in slots[:3]]
        local = [np.linalg.inv(joints[parent[names[k]]]) @ joints[names[k]] for k in slots[:3]]
        relative = [(coords-m[:3,3])@m[:3,:3] for m in bind]
        shares = weights[keep][:,slots[:3]]
        start = np.array([entry['curl'] for entry in hand]+[hand[0]['spread']])
        axes = [Vector(xyz(entry['curlAxis'])) for entry in hand]+[Vector(xyz(hand[0]['spreadAxis']))]
        def solve_angles(values):
            m = np.eye(4)
            result = coords*(1-shares.sum(axis=1)[:,None])
            for k in range(3):
                link = local[k].copy()
                rot = Quaternion(axes[k],math.radians(values[k]))
                if k==0:rot = Quaternion(axes[3],math.radians(values[3])) @ rot
                link[:3,:3] = np.array(rot.to_matrix())@link[:3,:3]
                m = m @ link
                result += (relative[k]@m[:3,:3].T+m[:3,3])*shares[:,k,None]
            return result

        def cost(values):
            gap = (np.linalg.norm(solve_angles(values)-centre,axis=1)-.110)*1000.
            # Reject intersecting fingertip and proximal vertices before optimizing spread.
            return max(0.,(.95 if wet else .5)-gap.min())**2*32 + (np.sum((values-start)**2)*.006
                    +abs(gap[tip[region][keep]].min())**2*.17)
        angles = start.copy()
        score = cost(angles)
        for step in (6.,3.,1.,.5):
            for _ in range(4):
                old = score
                for j in range(4):
                    for sign in (-1.,1.):
                        trial = angles.copy()
                        trial[j] += step*sign
                        if j==3 and abs(trial[j])>(26 if i==0 else 12):continue
                        if j<3 and (trial[j] < (-14 if j==0 else -4) or trial[j]>44):continue
                        candidate = cost(trial)
                        if candidate<score:
                            score,angles = candidate,trial
                if old==score:break
        for k in range(3):hand[k]['curl']=float(angles[k])
        hand[0]['spread']=float(angles[3])
        positions[keep] += solve_angles(angles)-coords

    radial = positions-centre
    depths = radial @ normal
    r2 = (radial**2).sum(axis=1)-depths**2
    clearance = .11095 if wet else .1104
    required = depths+np.sqrt(np.maximum(0,clearance**2-r2))
    correction = max(0.,required[r2<clearance**2].max())
    centre += normal*correction
    gap = (np.linalg.norm(positions-centre,axis=1)-.110)*1000
    return vector(centre-normal*.110),dict(clearanceMm=round(float(gap.min()),3),
        palmAdjustmentMm=round(float(correction*1000),3),
        nearestTipMm={digit:round(float(gap[tip[region]].min()),2) for digit,_,_,tip in digits})


def calibrate(body,rig,side):
    # FBX and Unity use opposite local X. Work in Unity wrist space in metres.
    root = 'hand_'+side
    names = [root]+[digit+'_'+suffix+'_'+side for digit in DIGITS for suffix in ('01','02','03','04_leaf')]
    bones = rig.data.bones
    parent = {k:bones[k].parent.name for k in names}
    mirror = Matrix.Diagonal(Vector((-1,1,1,1)))
    world = rig.matrix_world
    wrist = mirror @ (world @ bones[root].matrix_local).inverted()
    joints = {k:np.array(wrist @ world @ bones[k].matrix_local @ mirror) for k in names}
    groups,weights=weights_for_body(body)
    w = np.stack([weights[:,groups.index(k)] if k in groups else np.zeros(len(weights)) for k in names],axis=1)
    points = np.array([wrist @ v.co for v in body.data.vertices])
    edges = np.array([tuple(e.vertices) for e in body.data.edges])
    index,little = [joints[k+'_01_'+side][:3,3] for k in ('index','pinky')]
    axis = unit(index+little)
    normal = unit(np.cross(axis,index-little))*(1 if side=='r' else -1)
    across = unit(np.cross(normal,axis))
    palm = (w[:,0]>.50)&(points@axis>.032)&(points@axis<.112)&(abs(points@across)<.037)
    if sum(palm)<5:raise ValueError('Missing palm')
    digits = []
    for i,digit in enumerate(DIGITS):
        slots = list(range(1+4*i,5+4*i))
        mask = w[:,slots].sum(axis=1)>.49
        if sum(mask)<4:raise ValueError(f'{digit}: only {sum(mask)} skin points')
        along = points @ axis
        tip = mask & (along >= np.quantile(along[mask],.72))
        digits.append((digit,slots,mask,tip))
    def solve(surface,away=0.):
        best = None
        for factor in (.88,1.08):
            offset = axis*np.linalg.norm(index+little)*.5*factor - across*np.sign(index@across)*away
            depth = points[palm]@normal
            shift = points[palm]-offset-depth[:,None]*normal
            contact = (depth+np.sqrt(np.maximum(0,.110**2-(shift**2).sum(axis=1)))).max()
            anchor = offset+normal*(contact+.001)
            entries,scores,total = [],{},0
            for digit,slots,mask,tip in digits:
                poses,score,cost = fit_digit(digit,points,w,slots,mask,tip,names,parent,joints,normal,anchor,edges,surface)
                entries.extend(poses)
                scores[digit]=score
                total+=cost
            if best is None or total<best[0]:
                best = total,entries,scores,vector(anchor-.110*normal)
        return best[1:]
    pose,dry,anchor = solve(False)
    water,wet_scores,water_anchor = solve(True)
    anchor,carry_fit = clear_sphere(pose,anchor,points,w,joints,normal,names,parent,digits,False)
    water_anchor,water_fit = clear_sphere(water,water_anchor,points,w,joints,normal,names,parent,digits,True)
    # Wide or deeply cupped thumb bases need a lateral change of the pocket,
    # not a permanently floating palm. Re-solve finger wrap around that pocket.
    for wet in (False,True):
        result = water_fit if wet else carry_fit
        for away in (.014,.024):
            if result['palmAdjustmentMm']<3:break
            entries,seed,contact = solve(wet,away)
            contact,refined = clear_sphere(entries,contact,points,w,joints,normal,names,parent,digits,wet)
            if refined['palmAdjustmentMm'] < result['palmAdjustmentMm']:
                result = refined
                if wet:water,wet_scores,water_anchor,water_fit = entries,seed,contact,refined
                else:pose,dry,anchor,carry_fit = entries,seed,contact,refined
    for a,b in zip(pose,water):
        a.update(surfaceCurl=b['curl'],surfaceSpread=b['spread'])
    data=dict(palm=anchor,surfacePalm=water_anchor,hasSurfaceFit=True,palmNormal=vector(normal),
              fingerDirection=vector(axis),thumbSide=vector(across if index@across>0 else -across),joints=pose)
    return data,dict(seedCarry=dry,seedSurface=wet_scores,carry=carry_fit,surface=water_fit,reachMm=round(float((points[w.sum(1)>.5]@axis).max())*1000,1))


def texture_set(folder,maps,surface,profile,size):
    def read(role,side):
        image = bpy.data.images.load(str(maps[role]),check_existing=False)
        image.colorspace_settings.name='Non-Color'
        image.scale(side,side)
        return image_pixels(image)

    def save(label,pixels,alpha=False):
        pixels = np.clip(pixels,0,1)
        image=bpy.data.images.new(label,pixels.shape[1],pixels.shape[0],alpha=alpha)
        image.colorspace_settings.name='Non-Color'
        image.pixels.foreach_set(np.ascontiguousarray(pixels,dtype=np.float32).ravel())
        image.filepath_raw = str(folder/(label+'.png'))
        image.file_format='PNG'
        image.save()
    save('Skin',read('baseColor',size))
    n = 1024
    save('Normal',read('normal',n))
    base = read('baseColor',n)
    rough = read('roughness',n)
    gloss = np.zeros_like(rough)
    gloss[:,:,3] = 1.-rough[:,:,0]
    save('Gloss',gloss,True)
    suit = np.zeros_like(base)
    width = profile[11]*.001
    chroma = (base[:,:,0]-base[:,:,2])/np.maximum(.01,base[:,:,0]+base[:,:,2])
    for tri in surface:
        if not any(.75<p.z<1.16 and abs(p.x)<.26 for p,_ in tri):continue
        data=texel_coordinates(tri,n,n)
        if data is None:continue
        x,y,bary=data
        position=bary@np.array([p for p,_ in tri])
        lateral=np.abs(position[:,0])/width
        zone = (position[:,2]>.768)&(position[:,2]<1.146)&(lateral<1.21)
        alpha=(1.-smooth_field(profile[12]*.42,profile[12]*.74,chroma[y,x]))*zone
        suit[y,x,0]=alpha
        suit[y,x,1]=smooth_field(.68,.72,lateral)*(1.-smooth_field(.87,.91,lateral))*(alpha>.01)
    for _ in range(2):
        old=suit.copy()
        for shift,axis in [(-1,0),(1,0),(-1,1),(1,1)]:
            candidate=np.roll(old,shift,axis)
            take=(candidate[:,:,0]>suit[:,:,0])&(chroma<profile[12]*.68)
            suit[take]=candidate[take]
    suit[:,:,3] = 1.
    save('Garment',suit)
    return int((suit[:,:,0]>.5).sum())


def build(identity):
    if not identity.startswith('WPS_') or identity in ('WPS_Athlete_001','WPS_Athlete_002'):
        raise ValueError(identity)
    profile = RECIPES[identity]
    path = dict(original_models())[identity]
    folder = OUT / identity
    folder.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    source = next(o for o in import_fbx(path) if o.type=='MESH')
    points = skin_surface(source)
    height = round(float(source.dimensions.z),3)
    if not 1.6<height<2.2:raise ValueError('Unexpected scale')
    surface = triangles(source.data,points)
    old = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT/'SourceAssets/SwimmerAnimation/character_ual.glb'))
    objects=set(bpy.context.scene.objects)-old
    rig=next(o for o in objects if o.type=='ARMATURE')
    rig.animation_data_clear()
    for obj in objects-{rig}:bpy.data.objects.remove(obj,do_unlink=True)
    fit=Bind(rig,profile,points,[tuple(e.vertices) for e in source.data.edges])
    part=Part('AthleteBody',[bpy.data.materials.new('Skin')])
    for tri in surface:part.append([(p,uv,0.) for p,uv in tri],0)
    body=make_mesh(part,fit)
    correctives(body,fit)
    cap,head=headgear(body,rig,profile)
    # Scale geometry, shape deltas and joint translations together, never the gameplay root.
    scale = height/1.9
    for obj in (body,*cap):
        obj.data.transform(Matrix.Scale(scale,4),shape_keys=True)
    rig.data.transform(Matrix.Scale(scale,4))
    bpy.context.view_layer.update()
    assert len(rig.data.bones)==66
    assert all(0<len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1.)<.0001 for v in body.data.vertices)
    grip={}
    summary=dict(height=height,cap=head,bones=len(rig.data.bones),vertices=len(body.data.vertices),
                 shapes=len(body.data.shape_keys.key_blocks)-1,palmWidthMm=round(float(fit.width*scale*1000),1))
    for side,hand in [('r','right'),('l','left')]:
        grip[hand],summary[hand]=calibrate(body,rig,side)
    summary['maskTexels']=texture_set(folder,maps_for(path),surface,profile,2048 if len(points)>7000 else 1024)
    (folder/'Grip.json').write_text(json.dumps(grip,indent=2)+'\n')
    export(folder/'Body.fbx',[rig,body,*cap])
    (REPORTS/(identity+'.json')).write_text(json.dumps(summary,indent=2)+'\n')
    print('PREPARED',identity,height,summary['maskTexels'],flush=True)


if __name__=='__main__':
    for candidate in sys.argv[sys.argv.index('--')+1:]:
        build(candidate)

