"""Read original FBXs with Blender and render a three-angle source comparison."""

import hashlib
import json
import math
from pathlib import Path
import re
from collections import Counter

import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "SourceAssets/Athletes"
EVIDENCE = ROOT / "docs/Evidence/Milestone33A"


def original_models():
    for folder in sorted(SOURCE.iterdir()):
        if re.fullmatch(r"WPS_(?:Unique_)?Athlete_\d+", folder.name):
            files = sorted(p for p in folder.rglob("*.fbx") if "Blender" not in p.parts)
            if len(files) != 1:
                raise ValueError(f"{folder.name}: expected one source FBX, found {files}")
            yield folder.name, files[0]


def maps_for(path):
    """Classify only exact companions of this FBX, recursively listed separately."""
    return {role: path.with_name(path.stem + suffix + ".png")
            for role, suffix in (("baseColor", ""), ("normal", "_normal"),
                                 ("metallic", "_metallic"), ("roughness", "_roughness"),
                                 ("packedMetallicRoughness", "_metallic_roughness"), ("occlusion", "_ao"))
            if path.with_name(path.stem + suffix + ".png").is_file()}


def import_fbx(path):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    return sorted(set(bpy.context.scene.objects) - before, key=lambda obj: obj.name)


def bounds(points):
    return [[min(p[i] for p in points) for i in range(3)], [max(p[i] for p in points) for i in range(3)]]


def image_info(path):
    image = bpy.data.images.load(str(path), check_existing=True)
    return {"file": str(path.relative_to(ROOT)).replace("\\", "/"), "size": list(image.size),
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}


def mesh_info(obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    low, high = bounds(points)
    height = high[2] - low[2]
    center = (low[0] + high[0]) / 2
    # Weld coincident positions for component diagnostics. FBX may split UV seams.
    welded = {}
    index = [welded.setdefault(tuple(round(x / height, 5) for x in p), len(welded)) for p in points]
    parent = list(range(len(welded)))

    def root(i):
        while i != parent[i]:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    edges = Counter()
    for tri in mesh.loop_triangles:
        a, b, c = (index[i] for i in tri.vertices)
        for start, end in ((a, b), (b, c), (c, a)):
            parent[root(start)] = root(end)
            edges[tuple(sorted((start, end)))] += 1
    components = Counter(root(index[tri.vertices[0]]) for tri in mesh.loop_triangles)
    tree = KDTree(len(points))
    for i, p in enumerate(points):
        tree.insert(p, i)
    tree.balance()
    asymmetry = sorted(tree.find(Vector((2 * center - p.x, p.y, p.z)))[2] / height for p in points)
    uv = mesh.uv_layers.active
    uv_values = [(entry.uv.x, entry.uv.y) for entry in uv.data] if uv else []
    return {"name": obj.name, "triangles": len(mesh.loop_triangles), "vertices": len(points),
            "weldedVertices": len(welded), "heightM": height, "bounds": [low, high],
            "origin": list(obj.matrix_world.translation), "scale": list(obj.scale),
            "rotationDegrees": [math.degrees(a) for a in obj.rotation_euler],
            "materials": [m.name if m else None for m in mesh.materials],
            "components": len(components), "largestComponentTriangles": components.most_common(8),
            "boundaryEdges": sum(n == 1 for n in edges.values()),
            "nonManifoldEdges": sum(n > 2 for n in edges.values()),
            "degenerateFaces": sum(p.area < 1e-12 for p in mesh.polygons),
            "uvLayers": len(mesh.uv_layers), "uvOutside01": sum(min(p) < -.00001 or max(p) > 1.00001 for p in uv_values),
            "mirrorDistanceMedianPctHeight": 100 * asymmetry[len(points) // 2],
            "mirrorDistanceP95PctHeight": 100 * asymmetry[int(len(points) * .95)]}


def preview_material(path):
    mat = bpy.data.materials.new(path.stem)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = .68
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(path), check_existing=True)
    mat.node_tree.links.new(image.outputs["Color"], shader.inputs["Base Color"])
    return mat


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def area(name, position, target, power, size):
    data = bpy.data.lights.new(name, "AREA")
    data.energy, data.shape, data.size = power, "DISK", size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = position
    aim(obj, target)
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    results = []
    scene = bpy.context.scene
    for i, (identity, path) in enumerate(original_models()):
        objects = import_fbx(path)
        meshes = [obj for obj in objects if obj.type == "MESH"]
        if not meshes:
            raise ValueError(f"No mesh imported from {path}")
        maps = maps_for(path)
        files = [str(p.relative_to(SOURCE)).replace("\\", "/") for p in sorted((SOURCE / identity).rglob("*")) if p.is_file()]
        results.append({"id": identity, "files": files, "fbx": str(path.relative_to(ROOT)).replace("\\", "/"),
                        "fbxSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                        "objectTypes": dict(Counter(obj.type for obj in objects)),
                        "textures": {role: image_info(p) for role, p in maps.items()},
                        "meshes": [mesh_info(obj) for obj in meshes]})
        mat = preview_material(maps["baseColor"])
        points = [obj.matrix_world @ vertex.co for obj in meshes for vertex in obj.data.vertices]
        low, high = bounds(points)
        center = Vector(((high[0] + low[0]) / 2, (high[1] + low[1]) / 2, low[2]))
        scale = 1.9 / (high[2] - low[2])
        for obj in meshes:
            matrix = obj.matrix_world.copy()
            obj.parent = None
            obj.matrix_world.identity()
            for vertex in obj.data.vertices:
                vertex.co = (matrix @ vertex.co - center) * scale
            obj.data.materials.clear()
            obj.data.materials.append(mat)
            for poly in obj.data.polygons:
                poly.use_smooth = True
            obj.location.x = (i - 4.5) * 1.34
        for obj in objects:
            if obj.type != "MESH":
                obj.hide_render = True

    references = [image_info(p) for p in sorted((SOURCE / "References").iterdir()) if p.is_file()]
    (EVIDENCE / "source-inventory.json").write_text(json.dumps(
        {"blender": bpy.app.version_string, "athletes": results, "references": references}, indent=2))
    scene.world = bpy.data.worlds.new("Gallery world")
    scene.world.use_nodes = True
    next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.10, .13, .18, 1)
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 16
    scene.render.resolution_x, scene.render.resolution_y = 3400, 565
    camera = bpy.data.objects.new("Comparison camera", bpy.data.cameras.new("Comparison camera"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type, camera.data.ortho_scale = "ORTHO", 13.6
    for i in range(5):
        x = (i - 2) * 2.68
        area(f"Front {i}", (x - .8, -4, 3.8), (x, 0, 1), 210, 4)
        area(f"Rear {i}", (x + 1, 3, 2.7), (x, 0, 1), 160, 4)
    camera.location = (0, -11, .95)
    aim(camera, (0, 0, .95))
    for label, angle in (("Front", 0), ("Side", math.pi / 2), ("Rear", math.pi)):
        for obj in scene.objects:
            if obj.type == "MESH":
                obj.rotation_euler.z = angle
        scene.render.filepath = str(EVIDENCE / f"Blender-Source-Gallery-{label}.jpg")
        scene.render.image_settings.file_format = "JPEG"
        scene.render.image_settings.quality = 91
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
