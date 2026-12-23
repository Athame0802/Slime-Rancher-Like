"""Model the windmill's roofed cliff and its two sliding stone panels in Blender."""

from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
SOURCE = HERE / "WindmillCliff.blend"
STAGING = Path(sys.argv[sys.argv.index("--") + 1]).resolve() if "--" in sys.argv else None

bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(str(SOURCE), link=False) as (source, output):
    output.collections = ["Windmill Cliff Model"]
collection = output.collections[0]
bpy.context.scene.collection.children.link(collection)
root = collection.objects["WindmillCliffArt"]
for obj in list(collection.objects):
    if obj != root and not obj.name.startswith("Lever"):
        bpy.data.objects.remove(obj, do_unlink=True)


def rock(name, vertices, faces, colors, pivot=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([Vector(v) - Vector(pivot) for v in vertices], [], faces)
    keys = list(dict.fromkeys(colors))
    for color in keys:
        mesh.materials.append(bpy.data.materials[color])
    for face, color in zip(mesh.polygons, colors):
        face.material_index = keys.index(color)

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    assert all(edge.is_manifold and edge.is_contiguous for edge in bm.edges), name
    assert bm.calc_volume(signed=True) > 0, name
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    mesh.calc_loop_triangles()
    triangles = [tuple(t.vertices) for t in mesh.loop_triangles]
    assert all(t.area > .000001 for t in mesh.loop_triangles), name
    tree = BVHTree.FromPolygons([v.co for v in mesh.vertices], triangles, all_triangles=True)
    assert not any(i < j and not set(triangles[i]).intersection(triangles[j]) for i, j in tree.overlap(tree)), name

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = root
    obj.location = pivot
    collection.objects.link(obj)
    return obj


# Positive X goes into the cliff. The outer rock and hollow chamber are one closed mesh.
outer = [(-3.19, -.43), (-3.24, .77), (-2.97, 2.42), (-2.83, 3.84), (-2.46, 4.92),
         (-1.93, 5.42), (-.92, 5.62), (.02, 5.80), (.93, 5.58), (1.79, 5.70),
         (2.51, 5.17), (2.89, 3.85), (3.10, 1.55), (3.27, -.43)]
inner = [(-1.47, .055), (-1.47, .78), (-1.42, 1.58), (-1.37, 1.97), (-1.15, 2.30),
         (-.83, 2.54), (-.41, 2.67), (.04, 2.72), (.49, 2.64), (.87, 2.50),
         (1.16, 2.31), (1.37, 1.95), (1.47, .82), (1.47, .055)]
front_warp = (.06, .16, .12, -.09, .03, .28, .09, -.10, .14, .28, -.07, -.08, .09, .23)
stone = "RockLilac"
cool = "RockBlue"
warm = "RockWarm"
moss = "Grass"
glint = "GrassLight"
moss_shadow = "GrassShade"


def exterior(depth, width, crown, drift, ridge):
    return [(depth + front_warp[j] * ridge, across * width * .84 + drift, height * crown if height > 0 else height)
            for j, (across, height) in enumerate(outer)]


def chamber(depth, width, crown, drift):
    sill = .055 if depth < 0 else .17
    return [(depth + front_warp[j] * .29, across * width + drift, max(sill, height * crown))
            for j, (across, height) in enumerate(inner)]


lip = exterior(-.02, 1, 1, 0, 1)
mouth = chamber(-.13, 1, 1, 0)
cut = [tuple(Vector(a).lerp(Vector(b), .12 if 4 <= j <= 10 else .52) + Vector((.025 * (-1) ** j, 0, .045 * (-1) ** j)))
       for j, (a, b) in enumerate(zip(lip, mouth))]
sections = [exterior(5.45, .84, .88, .14, .62), exterior(4.48, .99, .98, -.04, -.88),
            exterior(2.82, 1.02, 1.02, .14, 1.14), exterior(1.20, 1.03, 1.04, -.08, -.70), lip,
            cut, mouth, chamber(.51, 1.02, .99, -.02), chamber(2.35, 1.04, 1.05, .08),
            chamber(3.97, 1.00, .95, -.06), chamber(4.58, .87, .91, .05)]
size = len(outer)
vertices = [v for section in sections for v in section]
faces = [tuple(range(size))]
colors = [cool]
for row in range(len(sections) - 1):
    for j in range(size):
        nxt = (j + 1) % size
        faces.append((row*size+j, row*size+nxt, (row+1)*size+nxt, (row+1)*size+j))
        if row < 4 and 5 <= j <= 8:
            colors.append((moss, moss_shadow, glint, moss)[(j + row) % 4])
        elif row == 4 and 4 <= j <= 9:
            colors.append((moss_shadow, moss, moss, glint, moss, moss_shadow)[j - 4])
        elif row > 5:
            colors.append((cool, stone, stone, warm)[(j * 3 + row) % 4])
        elif row >= 4:
            colors.append(stone)
        else:
            colors.append((stone, stone, cool, warm, stone, cool)[(j + row * 2) % 6])
faces.append(tuple(range(len(vertices) - size, len(vertices))))
colors.append(cool)
rock("CliffFace", vertices, faces, colors)


# The panels share the cliff palette and follow the inner contour. The center seam is slightly irregular.
seam = [(.009, .055), (.018, .69), (-.025, 1.35), (.027, 1.91), (-.015, 2.38), (.023, 2.72)]
for name, border, sign in (("DoorSlabFar", inner[:8], -1), ("DoorSlabNear", list(reversed(inner[7:])), 1)):
    edge = [(across * .994, height - .006) for across, height in border[:-1]]
    outline = edge + [(across + sign * .009, height) for across, height in reversed(seam)]
    sides = len(outline)
    front = [(-.23 + .025 * (j % 3), across, height) for j, (across, height) in enumerate(outline)]
    back = [(x + .26, across, height) for x, across, height in front]
    panels = [tuple(range(sides)), tuple(range(sides, sides * 2))]
    panels += [(j, (j+1) % sides, (j+1) % sides + sides, j + sides) for j in range(sides)]
    rock(name, front + back, panels, [stone, cool] + [stone] * sides, (0, sign * .72, 0))


# Flat stone chips and a few grasses break up the rim of the monolith.
for i, (depth, across, height, width) in enumerate(((.29, -.94, 5.54, .18), (.46, -.37, 5.64, .16),
                                                    (1.06, 1.16, 5.74, .16), (1.36, 1.77, 5.67, .19),
                                                    (2.23, -.58, 5.68, .20), (3.53, .83, 5.73, .17))):
    for j in range(3):
        y = across * .84 + (j-1)*width*.85
        x = depth + (.04 if j == 1 else 0)
        peak = height + .30 + .13*(j == 1)
        verts = [(x, y - width*.31, height-.15), (x+.105, y + width*.30, height-.15),
                 (x+.20, y, height-.13), (x+.07, y + (j-1)*width, peak)]
        rock(f"CrestGrass_{i}_{j}", verts, [(0,1,2),(0,3,1),(1,3,2),(2,3,0)], [moss_shadow,moss,glint,moss])

for obj in collection.objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = root

output = STAGING or PROJECT / "Assets/00.Main/02.Art/Models/DewwindMeadow"
output.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(output / "WindmillCliff.fbx"), use_selection=True,
                        axis_forward="-Z", axis_up="Y", add_leaf_bones=False, bake_anim=False,
                        mesh_smooth_type="FACE", path_mode="RELATIVE", object_types={"MESH", "EMPTY"})
bpy.data.libraries.write(str((STAGING or HERE) / SOURCE.name), {collection}, fake_user=True)
