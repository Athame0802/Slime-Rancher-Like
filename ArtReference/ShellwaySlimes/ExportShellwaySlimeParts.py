import bpy, json
from pathlib import Path

project = Path(bpy.data.filepath).resolve().parents[2]
source = project / "ArtReference/ShellwaySlimes"
target = project / "Assets/00.Main/02.Art/Models/ShellwaySlimes"
target.mkdir(parents=True, exist_ok=True)
species = ("PebbleTowel", "CoralPincer", "SoapCrest", "SaltStar", "WaveDrum",
           "ShellHorn", "KelpKnot", "WaterClock", "FoamStamp", "FootprintInk")

def unity(vector):
    return [round(-vector.x, 6), round(vector.z, 6), round(-vector.y, 6)]

def export_mesh(obj, root):
    data = obj.data
    data.calc_loop_triangles()
    matrix = root.matrix_world.inverted() @ obj.matrix_world
    rotation = matrix.to_3x3().inverted().transposed()
    vertices, normals = [], []
    surfaces = [{"color": m.name.removeprefix("Coast_"), "triangles": []} for m in data.materials]
    indices = {}
    for triangle in data.loop_triangles:
        polygon = data.polygons[triangle.polygon_index]
        surface = surfaces[triangle.material_index]["triangles"]
        for index in (triangle.vertices[0], triangle.vertices[2], triangle.vertices[1]):
            normal = data.vertices[index].normal if polygon.use_smooth else polygon.normal
            key = (index, -1 if polygon.use_smooth else triangle.polygon_index)
            if key not in indices:
                indices[key] = len(vertices) // 3
                vertices += unity(matrix @ data.vertices[index].co)
                normals += unity((rotation @ normal).normalized())
            surface.append(indices[key])
    return {"name": obj.data.name, "vertices": vertices, "normals": normals, "surfaces": surfaces}

models = []
bpy.context.view_layer.update()
for name in species:
    group = bpy.data.collections[name]
    root = group.objects[name + "_Model"]
    meshes = [export_mesh(obj,root) for obj in group.objects
              if obj.type == "MESH" and not obj.name.startswith("Preview")]
    models.append({"name": name, "parts": meshes})
output = target / "ShellwaySlimeParts.json"
output.write_text(json.dumps({"models": models}, separators=(",", ":")), encoding="utf-8")
print("Exported", len(models), "slimes and", sum(len(model["parts"]) for model in models), "mesh parts")