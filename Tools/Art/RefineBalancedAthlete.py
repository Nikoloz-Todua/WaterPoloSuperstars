"""Create the 33A.1 calibrated skin, matte briefs fits and same-pose comparison."""

import json
import math
from pathlib import Path
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from InspectAthleteSources import ROOT, SOURCE, aim, area, bounds, import_fbx, maps_for, original_models
from PrepareNextGenerationAthlete import Fit, Part, headgear, load_map, material, normalized, segment_map, smooth, validate
from RebuildCompetitionBriefs import boundary_loops


ATHLETE = "WPS_Athlete_002"
ART = ROOT / "Assets/ProductionAthletes/NextGeneration" / ATHLETE
OUT = ART / "Refinement"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A1"

# Heights are measured in the normalized source A-pose. The side and rear cuts have
# independent curves. Keep the inner-leg seam below the source's covered saddle.
PATTERNS = {
    "Compact": (1.049, .879, .73, .875, .72),
    "Standard": (1.067, .873, .66, .867, .67),
    "Higher": (1.085, .869, .62, .862, .62),
}
SHOULDER_DIRECTIONS = {
    "Lowered": (.09, -.08, -.99),
    "Forward": (.38, -.90, -.14),
    "Elevated": (.43, -.03, .90),
    "Loaded": (.71, .54, .45),
}


def skin_surface(obj):
    coords = [obj.matrix_world @ v.co for v in obj.data.vertices]
    low, high = bounds(coords)
    scale = 1.9 / (high[2] - low[2])
    center = Vector(((low[0] + high[0]) * .5, 0., low[2]))
    obj.data.calc_loop_triangles()
    return [(p - center) * scale for p in coords]


def influence_sum(weights, transforms):
    result = Matrix(((0., 0., 0., 0.),) * 4)
    for name, weight in weights:
        result += transforms[name] * weight
    return result


class AnatomicalFit(Fit):
    """Use one sampled anatomical reference for inverse skinning and comparison."""

    def __init__(self, rig, recipe, points, edges):
        super().__init__(rig, recipe)
        self.reference = dict.fromkeys(self.bones, Matrix.Identity(4))
        for side, sign in (("l", 1), ("r", -1)):
            arm, names, maps, _ = self.arm_pose[side]
            self.reference.update(zip(names[:3], maps))
            for name in self.bones:
                if any(name.startswith(digit + "_") for digit in ("thumb", "index", "middle", "ring", "pinky")) and name.endswith("_" + side):
                    self.reference[name] = maps[2]
            clavicle = f"clavicle_{side}"
            shoulder = self.bones[names[0]]
            moved = arm[0] - shoulder
            # Pin the sternum and permit a small displacement of the scapular arch.
            self.reference[clavicle] = Matrix.Translation(Vector((moved.x * .55, moved.y * .5, moved.z * .52)))
            names = [f"{name}_{side}" for name in ("thigh", "calf", "foot", "ball_leaf")]
            target = [self.bones[n] for n in names]
            leg = [Vector((p[0] * sign, p[1], p[2])) for p in recipe["leg"]]
            for i in range(3):
                self.reference[names[i]] = segment_map(target[i], target[i+1], leg[i], leg[i+1])
            self.reference[f"ball_{side}"] = self.reference[names[2]]
        weights = [dict(self.sample(p)) for p in points]
        neighbors = [set() for _ in points]
        for a, b in edges:
            neighbors[a].add(b)
            neighbors[b].add(a)
        relaxation = [
            .56 * smooth(.136, .193, abs(p.x)) * (1. - smooth(.31, .385, abs(p.x))) *
            smooth(1.24, 1.37, p.z) * (1. - smooth(1.54, 1.63, p.z)) for p in points
        ]
        for _ in range(9):
            edited = list(weights)
            for i, neighborhood in enumerate(neighbors):
                rate = relaxation[i]
                if rate < .001 or not neighborhood:
                    continue
                value = {name: weight * (1. - rate) for name, weight in weights[i].items()}
                for j in sorted(neighborhood):
                    for name, weight in weights[j].items():
                        value[name] = value.get(name, 0.) + weight * rate / len(neighborhood)
                edited[i] = dict(normalized(value))
            weights = edited
        self.authored_weights = {point_key(p): normalized(values) for p, values in zip(points, weights)}
        self.roundtrip = []

    def sample(self, point):
        # Allocation and hands retain the landmark-driven basis. No old rest vertex
        # positions are used in the new body.
        _, base = super().bind(point)
        weights = dict(base)
        x, _, z = point
        side = "l" if x >= 0 else "r"
        upper = f"upperarm_{side}"
        share = weights.get(upper, 0.)
        if 0. < share < 1.:
            shoulder = smooth(1.33, 1.51, z) * (1. - smooth(1.58, 1.64, z))
            clavicle = 2.5 * share * (1. - share) * shoulder
            for name in (upper, "spine_02", "spine_03", "neck_01"):
                if name in weights:
                    removed = weights[name] * clavicle
                    weights[name] -= removed
                    joint = f"clavicle_{side}"
                    weights[joint] = weights.get(joint, 0.) + removed
        return normalized(weights)

    def bind(self, point):
        weights = self.authored_weights.get(point_key(point))
        if weights is None:
            weights = self.sample(point)
        deformation = influence_sum(weights, self.reference)
        result = deformation.inverted() @ point
        self.roundtrip.append((deformation @ result - point).length)
        return result, weights


def point_key(point):
    return tuple(round(x, 7) for x in point)


def neighbors(positions, faces):
    adjacent = [set() for _ in positions]
    for face in faces:
        for a, b in zip(face, face[1:] + face[:1]):
            adjacent[a].add(b)
            adjacent[b].add(a)
    return [tuple(sorted(group)) for group in adjacent]


def relax_baked_waist(points, mesh):
    """Soften the old lip where a lower fit reveals the molded in source waistband."""
    neighbors_by_vertex = neighbors(points, [tuple(face.vertices) for face in mesh.polygons])
    rates = []
    for x, y, z in points:
        back = smooth(-.035, .105, y)
        center = 1.082 + .017 * back
        rates.append(.42 * (1. - smooth(.006, .047, abs(z - center))) * (1. - smooth(.174, .232, abs(x))))
    current = list(points)
    for _ in range(8):
        updated = list(current)
        for i, rate in enumerate(rates):
            ring = neighbors_by_vertex[i]
            if not ring or rate <= .001:
                continue
            step = current[i].lerp(sum((current[j] for j in ring), Vector()) / len(ring), rate) - points[i]
            updated[i] = points[i] + (step.normalized() * .0038 if step.length > .0038 else step)
        current = updated
    return current


def shoulder_reference(fit, side, direction):
    upper = fit.rig.data.bones[f"upperarm_{side}"]
    elbow = fit.bones[f"lowerarm_{side}"]
    shoulder = fit.bones[upper.name]
    x, y, z = direction
    outward = Vector((x if side == "l" else -x, y, z)).normalized()
    rotation = (elbow - shoulder).normalized().rotation_difference(outward).to_matrix().to_4x4()
    rotation.translation = shoulder - rotation.to_3x3() @ shoulder
    transforms = dict.fromkeys(fit.bones, Matrix.Identity(4))
    transforms[upper.name] = rotation
    for bone in upper.children_recursive:
        transforms[bone.name] = rotation
    return transforms


def shoulder_deltas(part, body, fit, loaded):
    # Relax the *deformed* surface toward its calibrated differential geometry,
    # then invert that small correction back into the exported bind space.
    reference = [Vector(p) for p in part.points]
    rest = [v.co.copy() for v in body.data.vertices]
    links = neighbors(reference, part.faces)
    weights = [[(body.vertex_groups[g.group].name, g.weight) for g in v.groups] for v in body.data.vertices]
    rates = [
        .50 * smooth(.095, .172, abs(p.x)) * (1. - smooth(.302, .398, abs(p.x))) *
        smooth(1.18, 1.355, p.z) * (1. - smooth(1.54, 1.66, p.z)) for p in reference
    ]
    reference_diff = [
        p - sum((reference[j] for j in links[i]), Vector()) / len(links[i]) if links[i] else Vector()
        for i, p in enumerate(reference)
    ]
    result = {}
    for side in ("l", "r"):
        active = [i for i, p in enumerate(reference) if rates[i] > .0005 and (p.x > 0) == (side == "l")]
        area = set(active)
        area.update(j for i in active for j in links[i])
        for label, heading in SHOULDER_DIRECTIONS.items():
            measured = side == "r" and label == "Loaded"
            pose = loaded if measured else shoulder_reference(fit, side, heading)
            matrices = {i: influence_sum(weights[i], pose) for i in area}
            target = {i: matrices[i] @ rest[i] for i in area}
            starting = dict(target)
            details = {
                i: matrices[i].to_3x3() @ influence_sum(weights[i], fit.reference).to_3x3().inverted() @ reference_diff[i]
                for i in active
            }
            for _ in range(20 if measured else 14):
                corrected = dict(target)
                for i in active:
                    average = sum((target[j] for j in links[i]), Vector()) / len(links[i])
                    displacement = target[i].lerp(average + details[i], rates[i]) - starting[i]
                    limit = (.031 if measured else .028) * min(1., rates[i] / .22)
                    corrected[i] = starting[i] + (displacement.normalized() * limit if displacement.length > limit else displacement)
                target = corrected
            offsets = {}
            for i in active:
                offset = matrices[i].to_3x3().inverted() @ (target[i] - starting[i])
                offsets[point_key(reference[i])] = offset.normalized() * .037 if offset.length > .037 else offset
            result["Shoulder_" + side.upper() + "_" + label] = offsets
    return result


def add_shoulders(body, part, shapes):
    body.shape_key_add(name="Basis", from_mix=False)
    for name, offsets in shapes.items():
        shape = body.shape_key_add(name=name, from_mix=False)
        shape.slider_max = 1.
        shape.value = 0.
        for i, point in enumerate(part.points):
            if point in offsets:
                shape.data[i].co = body.data.vertices[i].co + offsets[point]


def sampled_poses(contact_sample):
    def matrix(numbers):
        return Matrix([numbers[i:i+4] for i in range(0, 16, 4)])
    return {bone["name"]: matrix(bone["matrix"]) for bone in contact_sample["bones"]}


def add_loaded_contact(body, contact_sample, poses):
    center = Vector([contact_sample["meshBallCenter"][axis] for axis in "xyz"])
    radius = contact_sample["meshBallRadius"]
    # This FBX conversion mirrors mesh-local X. The other axis change sits on
    # the renderer transform and is already accounted for in the measured matrices.
    reflection = Matrix.Diagonal(Vector((-1., 1., 1.)))
    shape = body.shape_key_add(name="LoadedWristRelief", from_mix=False)
    shape.value = 0.
    offsets = []
    for v in body.data.vertices:
        if not -.965 < v.co.x < -.555:
            continue
        weights = [(body.vertex_groups[g.group].name, g.weight) for g in v.groups]
        if not all(name in poses for name, _ in weights):
            continue
        transform = influence_sum(weights, poses)
        distance = transform @ (reflection @ v.co) - center
        amount = min(.020, max(0., radius - .0015 - distance.length))
        if amount > .00001:
            delta = reflection @ transform.to_3x3().inverted() @ distance.normalized() * amount
            shape.data[v.index].co = v.co + delta
            offsets.append(delta.length)
    if not offsets:
        raise ValueError("Loaded-contact calibration did not intersect this mesh.")
    return {"vertices": len(offsets), "maxBindOffsetM": max(offsets), "ballRadiusM": radius}


def check_correctives(body):
    keys = body.data.shape_keys
    basis = keys.reference_key.data
    for target in list(keys.key_blocks)[1:]:
        offset = max((v.co - base.co).length for v, base in zip(target.data, basis))
        if target.value != 0. or offset > .039:
            raise ValueError(f"{body.name}/{target.name} is outside its scoped zero-default mesh correction: {offset:.5f} m.")


def make_mesh(part, fit=None, pose=None):
    mesh = bpy.data.meshes.new(part.name)
    positions = [Vector(p) for p in part.points]
    rest = [fit.bind(p) for p in positions] if fit else [(p, []) for p in positions]
    if pose:
        rest = [(influence_sum(weights, pose) @ p, []) for p, weights in rest]
    mesh.from_pydata([p for p, _ in rest], [], part.faces)
    mesh.update()
    for mat in part.materials:
        mesh.materials.append(mat)
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly, values, slot in zip(mesh.polygons, part.uv, part.slots):
        poly.material_index = slot
        poly.use_smooth = True
        for loop, value in zip(poly.loop_indices, values):
            uv_layer.data[loop].uv = value
    obj = bpy.data.objects.new(part.name, mesh)
    bpy.context.collection.objects.link(obj)
    if fit and not pose:
        groups = {}
        for i, (_, weights) in enumerate(rest):
            for name, weight in weights:
                if name not in groups:
                    groups[name] = obj.vertex_groups.new(name=name)
                groups[name].add([i], weight, "REPLACE")
        obj.parent = fit.rig
        obj.matrix_parent_inverse = fit.rig.matrix_world.inverted()
        obj.modifiers.new("66-bone production rig", "ARMATURE").object = fit.rig
    return obj


def triangles(mesh, points):
    mesh.calc_loop_triangles()
    layer = mesh.uv_layers.active
    return [[(points[v], layer.data[l].uv.copy()) for v, l in zip(triangle.vertices, triangle.loops)]
            for triangle in mesh.loop_triangles]


def image_pixels(image):
    width, height = image.size
    result = np.zeros((height, width, 4), dtype=np.float32)
    image.pixels.foreach_get(result.ravel())
    return result


def smooth_field(a, b, values):
    t = np.clip((values - a) / (b - a), 0., 1.)
    return t * t * (3. - 2. * t)


def texel_coordinates(triangle, width, height):
    mapping = np.array([list(uv) for _, uv in triangle], dtype=float)
    mapping = mapping * (width, height) - .5
    low = np.maximum(0, np.floor(mapping.min(axis=0)).astype(int))
    high = np.minimum(np.array([width - 1, height - 1]), np.ceil(mapping.max(axis=0)).astype(int))
    xx, yy = np.meshgrid(np.arange(low[0], high[0] + 1), np.arange(low[1], high[1] + 1))
    a, b, c = mapping
    edge1, edge2 = b - a, c - a
    det = edge1[0] * edge2[1] - edge1[1] * edge2[0]
    if abs(det) < 1e-5:
        return None
    wx = ((xx - a[0]) * edge2[1] - (yy - a[1]) * edge2[0]) / det
    wy = (edge1[0] * (yy - a[1]) - edge1[1] * (xx - a[0])) / det
    keep = (wx >= -.012) & (wy >= -.012) & (wx + wy <= 1.012)
    return xx[keep], yy[keep], np.stack((1. - wx[keep] - wy[keep], wx[keep], wy[keep]), axis=1)


def repaired_maps(source_triangles, maps):
    base = image_pixels(load_map(maps["baseColor"]))
    normal = image_pixels(load_map(maps["normal"], True))
    rough = image_pixels(load_map(maps["roughness"], True))
    height, width, _ = base.shape
    zone = [tri for tri in source_triangles if all(abs(p.x) < .248 and .830 < p.z < 1.155 for p, _ in tri)]
    samples = []
    # Only strongly skin-colored points supply the local paint palette.
    for tri in zone:
        for weights in ((.78,.11,.11), (.11,.78,.11), (.11,.11,.78), (.34,.33,.33)):
            point = sum((p * w for (p, _), w in zip(tri, weights)), Vector())
            uv = sum((p * w for (_, p), w in zip(tri, weights)), Vector((0.,0.)))
            rgb = base[min(height - 1, int(uv.y * height)), min(width - 1, int(uv.x * width)), :3].copy()
            if rgb[0] - rgb[2] >= .265 and rgb[0] >= .56:
                samples.append((point, rgb))
    tree = KDTree(len(samples))
    for i, (point, _) in enumerate(samples):
        tree.insert(point, i)
    tree.balance()
    cache = {}
    mask = np.zeros((height, width), dtype=np.float32)
    palette = np.zeros((height, width, 3), dtype=np.float32)
    for tri in zone:
        pixels = texel_coordinates(tri, width, height)
        if pixels is None:
            continue
        x, y, bary = pixels
        rgb = base[y, x, :3]
        amount = 1. - smooth_field(.08, .264, rgb[:, 0] - rgb[:, 2])
        stronger = amount > mask[y, x]
        if not np.any(stronger):
            continue
        colors = []
        for point, _ in tri:
            key = point_key(point)
            if key not in cache:
                nearest = tree.find_n(point, 8)
                weights = [1. / max(.007, d) ** 2 for _, _, d in nearest]
                cache[key] = sum(samples[i][1] * w for (_, i, _), w in zip(nearest, weights)) / sum(weights)
            colors.append(cache[key])
        x, y, amount = x[stronger], y[stronger], amount[stronger]
        mask[y, x] = amount
        palette[y, x] = bary[stronger] @ colors
    # One texel of UV gutter padding keeps downsampled margins from restoring the gray.
    for _ in range(3):
        prior = mask.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            nearby = np.roll(prior, shift, axis) * .96
            border = (mask < .001) & (nearby > .08)
            mask[border] = nearby[border]
            palette[border] = np.roll(palette, shift, axis)[border]
    weight = mask[:, :, None]
    base[:, :, :3] = base[:, :, :3] * (1. - weight) + palette * weight
    normal[:, :, :3] = normal[:, :, :3] * (1. - weight) + np.array([.5, .5, 1.]) * weight
    packed = np.zeros_like(rough)
    packed[:, :, 3] = np.clip(1. - rough[:, :, 0], .16, .38) * (1. - mask) + .27 * mask
    def save(name, pixels, linear):
        image = bpy.data.images.new(name, width, height, alpha=True)
        if linear:
            image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set(pixels.ravel())
        image.filepath_raw = str(OUT / (name + ".png"))
        image.file_format = "PNG"
        image.save()
        image.pack()
        return image
    images = (save("RepairedAlbedo", base, False), save("RepairedNormal", normal, True),
              save("SkinSmoothness", packed, True))
    return images, int((mask > .025).sum())


def skin_look(name, albedo, normal=None, strength=.30, roughness=.70):
    mat, shader = material(name, (.62,.40,.25), roughness)
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    color = nodes.new("ShaderNodeTexImage")
    color.image = albedo
    links.new(color.outputs["Color"], shader.inputs["Base Color"])
    if normal:
        image = nodes.new("ShaderNodeTexImage")
        image.image = normal
        bump = nodes.new("ShaderNodeNormalMap")
        bump.inputs["Strength"].default_value = strength
        links.new(image.outputs["Color"], bump.inputs["Color"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def contour(p, pattern):
    waist, f_height, f_rise, r_height, r_rise = pattern
    x, y, z = p
    ax = abs(x)
    front = 1. - smooth(-.060, .125, y)
    left = f_height + f_rise * ax
    right = r_height + r_rise * ax
    opening = right + (left - right) * front
    # A shallow anatomical waist tilt moves the side seam up, and the front center down.
    waist += .009 * smooth(0., .177, ax) + .007 * (1. - front)
    return min(waist - z, z - opening, .296 - ax)


def wrap_uv(positions):
    values = [(math.atan2(p.x, .027 - p.y) / math.tau + .5) % 1. for p in positions]
    if max(values) - min(values) > .5:
        values = [u + 1 if u < .5 else u for u in values]
    return [(u, (p.z - .84) / .27) for u, p in zip(values, positions)]


def split_surface(corners, intersections):
    skin, cloth = [], []
    for a, b in zip(corners, corners[1:] + corners[:1]):
        (cloth if a[2] >= 0 else skin).append(a)
        if (a[2] >= 0) == (b[2] >= 0):
            continue
        key = tuple(sorted((point_key(a[0]), point_key(b[0]))))
        ratio = a[2] / (a[2] - b[2])
        point = intersections.setdefault(key, a[0].lerp(b[0], ratio))
        corner = (point, a[1].lerp(b[1], ratio), 0.)
        cloth.append(corner)
        skin.append(corner)
    return skin, cloth


def refine_panel(part):
    """Build a standalone low-relief fabric panel with registered openings."""
    points = [Vector(p) for p in part.points]
    rings = boundary_loops(part.faces)
    if len(rings) != 3:
        raise ValueError(f"{part.name} requires one waist and two leg openings, found {len(rings)}")
    edges = {i for ring in rings for i in ring}
    adjacency = [set() for _ in points]
    for face in part.faces:
        for a, b in zip(face, face[1:] + face[:1]):
            adjacency[a].add(b)
            adjacency[b].add(a)
    # Relax the cloth interior toward the neutral supporting hull. The boundary and
    # its weights remain identical on both renderers. No enclosing skin shell is left underneath.
    refined = list(points)
    for _ in range(9):
        next_points = list(refined)
        for i, p in enumerate(refined):
            if i in edges:
                continue
            average = sum((refined[j] for j in sorted(adjacency[i])), Vector()) / len(adjacency[i])
            displaced = p.lerp(average, .46) - points[i]
            next_points[i] = points[i] + (displaced.normalized() * .0045 if displaced.length > .0045 else displaced)
        refined = next_points
    # Rebuild the cloth interior with shorter, less irregular edges. Lock all seams
    # and retain the UV-calibrated marker loops that can receive later bezels or piping.
    bm = bmesh.new()
    vertices = [bm.verts.new(p) for p in refined]
    bm.verts.index_update()
    for face in part.faces:
        bm.faces.new([vertices[i] for i in face])
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    interior = [face for face in bm.faces if all(v.index not in edges for v in face.verts)]
    interior_set = set(interior)
    bmesh.ops.beautify_fill(bm, faces=interior,
                          edges=[e for e in bm.edges if e.is_manifold and all(f in interior_set for f in e.link_faces)],
                          method="AREA")
    result = Part(part.name, part.materials)
    for poly in bm.faces:
        coords = [v.co.copy() for v in poly.verts]
        result.append([(p, Vector(uv), 0.) for p, uv in zip(coords, wrap_uv(coords))], 0)
    bm.free()
    return result


def cut_cloth(source_triangles, skin, cloth):
    suits = {}
    for name, pattern in PATTERNS.items():
        suffix = "" if name == "Standard" else name
        body = Part("AthleteBody" + suffix, [skin])
        front_and_rear = Part("CompetitionBriefs" + suffix, [cloth])
        intersections = {}
        for tri in source_triangles:
            corners = [(p, uv, contour(p, pattern)) for p, uv in tri]
            skin_polygon, cloth_polygon = split_surface(corners, intersections)
            body.append(skin_polygon, 0)
            front_and_rear.append(cloth_polygon, 0)
        body_seam = {tuple(body.points)[i] for loop in boundary_loops(body.faces) for i in loop}
        pre_seam = {tuple(front_and_rear.points)[i] for loop in boundary_loops(front_and_rear.faces) for i in loop}
        if body_seam != pre_seam:
            raise ValueError(f"{name} source cut mismatch: {list(body_seam-pre_seam)[:4]} and {list(pre_seam-body_seam)[:4]}")
        briefs = refine_panel(front_and_rear)
        cloth_seam = {tuple(briefs.points)[i] for loop in boundary_loops(briefs.faces) for i in loop}
        registered = {}
        for point in cloth_seam:
            original = min(body_seam, key=lambda seam: math.dist(point, seam))
            if math.dist(point, original) > 4e-7:
                raise ValueError(f"{name} lost skin/cloth seam registration at {point}, closest {original}, distance {math.dist(point, original):.8f}.")
            registered[point] = original
        if set(registered.values()) != body_seam or len(registered) != len(body_seam):
            raise ValueError(f"{name} has ambiguous skin/cloth seam registration.")
        briefs.points = {registered.get(point, point): i for point, i in briefs.points.items()}
        suits[name] = (body, briefs, len(body_seam))
    return suits


def export(filepath, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=str(filepath), use_selection=True, object_types={"ARMATURE", "MESH"},
                             add_leaf_bones=False, bake_anim=False, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE")


def frozen(obj, name, fit, mat):
    mesh = obj.data.copy()
    weights = [[(obj.vertex_groups[g.group].name, g.weight) for g in v.groups] for v in obj.data.vertices]
    matrix = obj.matrix_world
    for i, v in enumerate(mesh.vertices):
        point = matrix @ v.co
        v.co = influence_sum(weights[i], fit.reference) @ point
    mesh.update()
    mesh.materials.clear()
    mesh.materials.append(mat)
    for polygon in mesh.polygons:
        polygon.material_index = 0
        polygon.use_smooth = True
    result = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(result)
    return result


def views(looks):
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Calibrated comparison")
    scene.world.use_nodes = True
    next(node for node in scene.world.node_tree.nodes if node.type == "BACKGROUND").inputs[0].default_value = (.086,.10,.13,1.)
    camera = bpy.data.objects.new("Inspection", bpy.data.cameras.new("Inspection"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = "ORTHO"
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.render.resolution_x = 2520
    scene.render.resolution_y = 660
    scene.render.image_settings.file_format = "JPEG"
    scene.render.image_settings.quality = 93
    # Each athlete sees an identically arranged light set centered on its own display position.
    for i in range(len(looks)):
        x = (i - 2) * 1.36
        for obj in looks[i]:
            obj.location.x = x
    area("Wide key", (-2.8,-6,6.), (0,0,1.15), 1250, 9.)
    area("Wide fill", (3,-5,2.7), (0,0,1.15), 625, 8.)
    area("Wide rear", (0,4.3,4.4), (0,0,1.18), 940, 10.)
    for label, yaw, target, width in (("Front", 0., .94, 7.75), ("Side", math.pi/2, .94, 7.75),
                                     ("Rear", math.pi, .94, 7.75), ("Briefs", 0., 1.02, 7.4)):
        camera.location = (0,-9,target)
        aim(camera, (0,0,target))
        camera.data.ortho_scale = width
        for objects in looks:
            for obj in objects:
                obj.rotation_euler.z = yaw
        if label == "Briefs":
            scene.render.resolution_y = 340
            camera.data.ortho_scale = 3.8
            for i, objects in enumerate(looks):
                for obj in objects:
                    obj.location.x = (i - 2) * .69
        scene.render.filepath = str(EVIDENCE / f"Blender-A-Pose-{label}.jpg")
        bpy.ops.render.render(write_still=True)


def main():
    for folder in (OUT, EVIDENCE):
        folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    path = dict(original_models())[ATHLETE]
    source = next(obj for obj in import_fbx(path) if obj.type == "MESH")
    points = skin_surface(source)
    source_triangles = triangles(source.data, points)
    maps = maps_for(path)
    maps_refined, repaired_count = repaired_maps(source_triangles, maps)
    reference_skin = skin_look("Unedited source", load_map(maps["baseColor"]), load_map(maps["normal"], True))
    skin = skin_look("Pilot local texture repair", *maps_refined[:2])
    fabric, shader = material("Matte navy competition fabric", (.012,.035,.072), .80)
    shader.inputs["Specular IOR Level"].default_value = .24
    old_fabric, _ = material("33A comparison fabric", (.039,.126,.29), .38)
    cap_cloth, _ = material("Fitted cap", (.027,.092,.26), .70)
    cap_trim, _ = material("Ear guards and strap", (.051,.126,.32), .68)
    number, _ = material("Number carrier", (.052,.13,.40), .68)
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT / "SourceAssets/SwimmerAnimation/character_ual.glb"))
    imported = set(bpy.context.scene.objects) - before
    rig = next(obj for obj in imported if obj.type == "ARMATURE")
    for obj in imported - {rig}:
        bpy.data.objects.remove(obj, do_unlink=True)
    recipe = json.loads((Path(__file__).with_name("Athlete002Fit.json")).read_text())
    fit = AnatomicalFit(rig, recipe, points, [tuple(e.vertices) for e in source.data.edges])
    refined_points = relax_baked_waist(points, source.data)
    suits = cut_cloth(triangles(source.data, refined_points), skin, fabric)
    standard_part = suits["Standard"][0]
    standard_body = make_mesh(standard_part, fit)
    contact_sample = json.loads(Path(__file__).with_name("Athlete002LoadedGrip.json").read_text())
    poses = sampled_poses(contact_sample)
    reflection = Matrix.Diagonal(Vector((-1., 1., 1., 1.)))
    shoulders = shoulder_deltas(standard_part, standard_body, fit,
                                {name: reflection @ pose @ reflection for name, pose in poses.items()})
    parts = []
    contact_report = {}
    for body, briefs, _ in suits.values():
        actor = standard_body if body is standard_part else make_mesh(body, fit)
        add_shoulders(actor, body, shoulders)
        contact_report = add_loaded_contact(actor, contact_sample, poses)
        check_correctives(actor)
        parts.extend((actor, make_mesh(briefs, fit)))
    parts += headgear(fit, cap_cloth, cap_trim, number)
    archive = bpy.data.collections.new("Untouched source import")
    bpy.context.scene.collection.children.link(archive)
    for collection in list(source.users_collection):
        collection.objects.unlink(source)
    archive.objects.link(source)
    archive.hide_viewport = archive.hide_render = True
    stages = {}
    for name, (body, briefs, _) in suits.items():
        a_body = make_mesh(body, fit, fit.reference)
        a_briefs = make_mesh(briefs, fit, fit.reference)
        a_body.name = "ReferenceBody" + name
        a_briefs.name = "ReferenceBriefs" + name
        stages[name] = [a_body, a_briefs]
    raw = Part("MeshyReference", [reference_skin])
    for tri in source_triangles:
        raw.append([(p, uv, 0.) for p, uv in tri], 0)
    raw_obj = make_mesh(raw)
    imported = import_fbx(ART / "EquippedAthlete.fbx")
    old = [frozen(obj, "Previous" + obj.name, fit, reference_skin if obj.name == "AthleteBody" else old_fabric)
           for obj in imported if obj.name in ("AthleteBody.001", "CompetitionBriefs.001", "AthleteBody", "CompetitionBriefs")]
    # Blender adds suffixes because the revised parts use the same runtime names.
    for obj in old:
        obj.name = "PreviousBody" if "AthleteBody" in obj.name else "PreviousBriefs"
        obj.data.materials[0] = reference_skin if obj.name == "PreviousBody" else old_fabric
    for obj in reversed(imported):
        bpy.data.objects.remove(obj, do_unlink=True)
    if len(old) != 2:
        raise ValueError("The 33A baseline must supply both comparison parts.")
    bpy.context.view_layer.update()
    report = {"suits": {key: {"nominalWaistM": PATTERNS[key][0], "registeredSeamVertices": spec[2]} for key, spec in suits.items()},
              "repairedTexels": repaired_count, "aPoseRoundTripMaxM": max(fit.roundtrip),
              "correctives": [{"name": name, "vertices": len(offsets),
                                "maxBindOffsetM": max(offset.length for offset in offsets.values())}
                               for name, offsets in shoulders.items()],
              "maxWaistRelaxationM": max((p - q).length for p, q in zip(points, refined_points)),
              "loadedWristRelief": contact_report,
              "parts": validate(parts, fit), "rigBones": len(fit.bones)}
    (EVIDENCE / "blender-mesh-report.json").write_text(json.dumps(report, indent=2))
    export(OUT / "RefinedAthlete.fbx", [rig, *parts])
    export(OUT / "AnatomyReference.fbx", [raw_obj, *old, *(part for group in stages.values() for part in group)])
    comparators = bpy.data.collections.new("Calibrated A-pose comparison")
    bpy.context.scene.collection.children.link(comparators)
    looks = [[raw_obj], old, *stages.values()]
    for objects in looks:
        for obj in objects:
            for collection in list(obj.users_collection):
                collection.objects.unlink(obj)
            comparators.objects.link(obj)
    comparators.hide_viewport = comparators.hide_render = True
    for obj in parts:
        obj.hide_set(obj.name.endswith(("Compact", "Higher")))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / ATHLETE / "Blender/NextGenerationPilot_33A1.blend"))
    comparators.hide_render = False
    for obj in parts:
        obj.hide_render = True
    views(looks)


if __name__ == "__main__":
    main()
