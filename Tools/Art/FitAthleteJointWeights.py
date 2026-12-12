"""Fit existing joint influences against sampled Studio skin transforms. Scratch output only."""
import sys
from pathlib import Path

import bpy
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import FitAthleteDeepHip as calibration
from FitAthleteArticulation import blended_frame, transform
from RefineAthleteLowerBody import weights_for_body


def fit_patch(points, triangles, weight, names, pair, samples, guide):
    """Transfer weight within an existing pair, retaining the original influence budget."""
    first, second = (names.index(bone) for bone in pair)
    movable = guide & (weight[:, first] > 0) & (weight[:, second] > 0)
    faces = triangles[movable[triangles].any(axis=1)]
    ids, local = np.unique(faces, return_inverse=True)
    a, b, c = local.reshape(-1, 3).T
    rest = points[ids]
    area = np.linalg.norm(np.cross(rest[b]-rest[a], rest[c]-rest[a]), axis=1)
    base, velocity = [], []
    for matrices, posed in samples:
        base.append(transform(blended_frame(matrices, weight[ids]), posed[ids]))
        diff = matrices[second] - matrices[first]
        velocity.append(posed[ids] @ diff[:3, :3].T + diff[:3, 3])
    base, velocity = np.array(base), np.array(velocity)
    low = -np.minimum(.18, weight[ids, second]) * movable[ids]
    high = np.minimum(.18, weight[ids, first]) * movable[ids]
    delta = np.zeros(len(ids))
    moment = np.zeros_like(delta)
    variance = np.zeros_like(delta)
    for step in range(1, 91):
        posed = base + delta[None, :, None] * velocity
        ab, ac = posed[:, b]-posed[:, a], posed[:, c]-posed[:, a]
        normal = np.cross(ab, ac)
        length = np.maximum(1e-12, np.linalg.norm(normal, axis=2))
        ratio = length / np.maximum(1e-12, area)
        # Penalize excessive area strain, regularize the actual spatial edges
        # as well so that preserving area cannot reward a thin long triangle.
        strength = np.log(np.clip(ratio, .05, 5)) / np.maximum(length, 1e-10)
        normal *= (strength / length)[:, :, None]
        gb, gc = np.cross(ac, normal), np.cross(normal, ab)
        for edge, bind_edge, grad in ((ab, rest[b]-rest[a], gb), (ac, rest[c]-rest[a], gc)):
            square = np.maximum(1e-12, np.sum(edge*edge, axis=2))
            grad += .5 * edge * (np.log(square / np.maximum(1e-12, np.sum(bind_edge**2, axis=1))) / square)[:, :, None]
        gradient = 1.2 * delta
        for idx, g in ((a, -gb-gc), (b, gb), (c, gc)):
            slope = (g * velocity[:, idx]).sum(axis=2).mean(axis=0)
            gradient += np.bincount(idx, slope, minlength=len(ids))
        moment = .9 * moment + .1 * gradient
        variance = .99 * variance + .01 * gradient**2
        delta = np.clip(delta - .008 * moment/(1-.9**step) /
                        (np.sqrt(variance/(1-.99**step))+1e-8), low, high)
    weight[ids, first] -= delta
    weight[ids, second] += delta
    print(pair, 'moved', np.count_nonzero(abs(delta) > .001), 'peak transfer', max(abs(delta)))


def fit_folds(points, faces, weights, matrices, values, blocks, offsets, side, shoulder=False):
    """Fit two activated skin offsets in posed space while preserving edge lengths."""
    sign = 1 if side == 'l' else -1
    x, _, z = points.T
    mask = (sign*x > .018) & (sign*x < .26) & (z > .74) & (z < 1.06)
    if shoulder:
        mask = (sign*x > .075) & (sign*x < .35) & (z > 1.28) & (z < 1.615)
    ids, local = np.unique(faces[mask[faces].any(axis=1)], return_inverse=True)
    a,b,c = local.reshape(-1,3).T
    rest = points[ids]
    channels = [[key.name for key in blocks].index('HipContour_'+side.upper()+'_'+p) for p in ('Aquatic','Deep')]
    if shoulder:
        prefix = 'Articulation_'+('Left' if side=='l' else 'Right')+'UpperArm_'
        channels = [i for i,k in enumerate(blocks) if k.name.startswith(prefix)]
    edges = np.unique(np.sort(np.concatenate((np.stack((a,b),1),np.stack((a,c),1),np.stack((b,c),1))),axis=1),axis=0)
    # A rest-length-normalized graph Laplacian estimates the local surface bend.
    # Match its transported bind differential rather than smoothing toward zero.
    incident, neighbor = np.concatenate((edges,edges[:,::-1])).T
    order = np.argsort(incident)
    incident, neighbor = incident[order], neighbor[order]
    starts = np.searchsorted(incident,np.arange(len(ids)))
    distances=np.linalg.norm(rest[incident]-rest[neighbor],axis=1)
    adjacency=1/np.maximum(.005,distances)
    adjacency/=np.add.reduceat(adjacency,starts)[incident]
    def differential(coords):
        return coords - np.add.reduceat(coords[:,neighbor]*adjacency[None,:,None],starts,axis=1)
    area = np.maximum(1e-9,np.linalg.norm(np.cross(rest[b]-rest[a],rest[c]-rest[a]),axis=1))
    frames, baseline, activations = [], [], []
    for key,m in matrices.items():
        activation = values[key][channels]
        if key[1]%4 or activation.sum()<.01:
            continue
        frame = blended_frame(m,weights[ids])
        posed = rest + np.einsum('s,svj->vj', values[key], offsets[:,ids])
        frames.append(frame[:,:,:3])
        baseline.append(transform(frame,posed))
        activations.append(activation)
    base, frames, activation = np.array(baseline), np.array(frames), np.array(activations)
    u,_,vt=np.linalg.svd(frames)
    u[:,:,:,-1]*=np.linalg.det(u@vt)[:,:,None]
    reference=np.einsum('svij,vj->svi',u@vt,differential(rest[None])[0])
    delta = np.zeros((len(channels),len(ids),3))
    moment, variance = np.zeros_like(delta), np.zeros_like(delta)
    for step in range(1,101):
        posed = base + np.einsum('svij,svj->svi', frames, np.einsum('sk,kvj->svj',activation,delta))
        ab, ac = posed[:,b]-posed[:,a], posed[:,c]-posed[:,a]
        normal = np.cross(ab,ac)
        length = np.maximum(1e-10,np.linalg.norm(normal,axis=2))
        ratio = length / area
        normal *= (np.log(np.clip(ratio,.04,4))/length**2)[:,:,None]
        gb,gc = np.cross(ac,normal),np.cross(normal,ab)
        for edge,bind,grad in ((ab,rest[b]-rest[a],gb),(ac,rest[c]-rest[a],gc)):
            length2 = np.maximum(1e-10,np.sum(edge**2,axis=2))
            grad += edge*(.45*np.log(length2 / np.maximum(1e-10,np.sum(bind**2,axis=1))) / length2)[:,:,None]
        bend_error = differential(posed)-reference
        # The transpose distributes the centre error to its one-ring neighbors.
        reverse=np.lexsort((incident,neighbor))
        rev_starts=np.searchsorted(neighbor[reverse],np.arange(len(ids)))
        adjoint=bend_error-np.add.reduceat(bend_error[:,incident[reverse]]*adjacency[reverse][None,:,None],rev_starts,axis=1)
        bend_grad=np.einsum('svij,svi->svj',frames,adjoint)
        grad = 750*delta + 32000*np.einsum('sk,svj->kvj',activation,bend_grad)/len(base)
        for idx,direction in ((a,-gb-gc),(b,gb),(c,gc)):
            local_grad = np.einsum('sfij,sfi->sfj',frames[:,idx],direction)
            channel_grad = np.einsum('sk,sfj->kfj',activation,local_grad)/len(base)
            for k in range(len(channels)):
                np.add.at(grad[k],idx,channel_grad[k])
        moment = .9*moment+.1*grad
        variance = .99*variance+.01*grad**2
        delta -= .00055*moment/(1-.9**step)/(np.sqrt(variance/(1-.99**step))+1e-8)
        delta *= mask[ids][None,:,None]
        delta *= np.minimum(1,.014/np.maximum(1e-10,np.linalg.norm(delta,axis=2)))[:,:,None]
    for idx,d in zip(channels,delta):
        coords=points+offsets[idx]
        coords[ids]+=d
        blocks[idx].data.foreach_set('co',coords.ravel())


def run():
    scratch = calibration.ROOT / 'Temp/Wps33A7A1'
    if Path(bpy.data.filepath).resolve() != calibration.SOURCE.resolve():
        raise ValueError('Open the active production source in a background Blender process.')
    calibration.CALIBRATION = scratch
    calibration.EVIDENCE = calibration.ROOT / 'docs/Evidence/Milestone33A7A1'
    body = bpy.data.objects['AthleteBody']
    points = np.array([v.co[:] for v in body.data.vertices])
    blocks = list(body.data.shape_keys.key_blocks)[1:]
    offsets = np.array([[v.co[:] for v in key.data] for key in blocks])-points
    names, weights = weights_for_body(body)
    weights = weights.astype(float)
    original = weights.copy()
    matrices, values, _ = calibration.read_calibration(names, [k.name for k in blocks])
    body.data.calc_loop_triangles()
    faces = np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    samples = [(m, points + np.einsum('s,svj->vj', values[key], offsets))
               for key, m in matrices.items() if key[1] in (2, 10, 18, 26)]
    x, _, z = points.T
    for side, sign in [('l', 1), ('r', -1)]:
        lateral = sign*x
        fit_folds(points, faces, original, matrices, values, blocks, offsets, side)
        fit_patch(points, faces, weights, names, ('clavicle_'+side, 'upperarm_'+side), samples,
                  (lateral > .08) & (z > 1.26) & (z < 1.63))
        fit_folds(points, faces, weights, matrices, values, blocks, offsets, side, shoulder=True)
    if not np.allclose(weights.sum(axis=1), original.sum(axis=1)) or weights.min() < 0:
        raise ValueError('Invalid weights')
    for v, g in zip(*np.where(weights != original)):
        body.vertex_groups[int(g)].add([int(v)], float(weights[v,g]), 'REPLACE')
    calibration.export(scratch / calibration.FBX.name, [body.parent, body, bpy.data.objects['WaterPoloCap'], bpy.data.objects['CapNumber']])
    bpy.ops.wm.save_as_mainfile(filepath=str(scratch/calibration.SOURCE.name), compress=True, relative_remap=False)


if __name__ == '__main__':
    run()
