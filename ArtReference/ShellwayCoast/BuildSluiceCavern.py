"""Build the beach's sluice cavern with Blender in background mode."""

from pathlib import Path
import json
import random
import sys

import bmesh
import bpy
from mathutils.bvhtree import BVHTree


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
OUTPUT = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else None
STEM = "ShellwaySluiceCavern"
GAME = PROJECT / "Assets/00.Main/02.Art/Models/ShellwayCoast"
PALETTE = json.loads((GAME / (STEM + ".colors.json")).read_text(encoding="utf-8"))["colors"]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "Shellway Sluice Cavern"
collection = bpy.data.collections.new("Sluice Cavern Geometry")
scene.collection.children.link(collection)
root = bpy.data.objects.new("ShellwaySluiceCavernArt", None)
collection.objects.link(root)
rng = random.Random(406)


def linear(value):
    return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4


materials = []
for style in PALETTE:
    hex_color = style["hex"]
    material = bpy.data.materials.new(style["name"])
    color = tuple(linear(int(hex_color[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (1,)
    material.diffuse_color = color
    material.use_nodes = True
    surface = material.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = color
    surface.inputs["Roughness"].default_value = style["roughness"]
    materials.append(material)


def solid(name, verts, faces, colors):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    indices = sorted(set(colors))
    for index in indices:
        mesh.materials.append(materials[index])
    for face, color in zip(mesh.polygons, colors):
        face.material_index = indices.index(color)

    # Explicit triangles preserve the rock faces when Unity imports and cooks the mesh.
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
    triangles = [tuple(triangle.vertices) for triangle in mesh.loop_triangles]
    assert all(triangle.area > .00001 for triangle in mesh.loop_triangles), name
    tree = BVHTree.FromPolygons([vertex.co for vertex in mesh.vertices], triangles, all_triangles=True)
    assert not any(i < j and not set(triangles[i]).intersection(triangles[j]) for i, j in tree.overlap(tree)), name

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = root
    collection.objects.link(obj)
    return obj


def loft(name, sections, band_colors, ends):
    size = len(sections[0])
    vertices = [vertex for section in sections for vertex in section]
    faces, colors = [], []
    for row in range(len(sections) - 1):
        for i in range(size):
            j = (i + 1) % size
            faces.append((row * size + i, row * size + j, (row + 1) * size + j, (row + 1) * size + i))
            colors.append(rng.choice(band_colors(row, i)))
    faces.extend([tuple(range(size)), tuple(range(len(vertices) - size, len(vertices)))])
    colors.extend(ends)
    return solid(name, vertices, faces, colors)


# Coordinates in this file are metres from the entrance. Increasing X leads deeper inside.
inner_profile = [(-1, -5.8), (-.98, -.6), (-.89, 1.6), (-.72, 3.5), (-.41, 5.85),
                 (-.10, 6.85), (.23, 6.73), (.57, 5.53), (.83, 3.35), (.98, .1), (1, -5.8)]
outer_profile = [(-1.56, -6.12), (-1.48, -.8), (-1.26, 2.8), (-1.08, 5.1), (-.83, 8.15),
                 (-.49, 10.1), (-.07, 9.25), (.34, 8.8), (.73, 7.3), (1.25, 3.1), (1.62, -6.12)]


def arch(station, center, half_width, headroom, face, verge):
    def row(profile, outer):
        vertices = []
        for i, (side, height) in enumerate(profile):
            lateral = side * half_width if not outer else side * (half_width + verge)
            if height > 0:
                height = height * headroom + (rng.uniform(-.18, .28) if outer else 0)
            depth = face[i] if outer else face[i] * .27 + .26
            vertices.append((station + depth, center + lateral, height))
        return vertices

    return row(inner_profile, False) + list(reversed(row(outer_profile, True)))


sections = [
    arch(.1, -.35, 3.95, .89, [0, .6, -.5, .35, -.1, .32, .65, .27, .45, -.18, -.35], .2),
    arch(2.8, 2.42, 4.35, 1.03, [.25, -.2, .18, -.28, .4, -.28, .25, 0, -.38, .3, .04], .36),
    arch(5.5, 5.40, 5.02, 1.12, [-.3, .2, .1, .25, -.4, .29, -.31, .22, .27, -.19, .1], .28),
    arch(8.7, 9.2, 5.78, 1.38, [.3, -.23, .2, -.18, .34, .2, -.28, .29, -.32, .15, -.12], .25),
    arch(13.1, 10.1, 6.60, 1.85, [-.38, .2, -.23, .32, .59, -.55, .22, -.16, .35, -.25, .2], .38),
    arch(19.8, 10.35, 6.44, 2.04, [.28, -.11, .47, -.48, .3, .54, -.36, .42, -.22, .16, -.17], .28),
    arch(24.9, 10.19, 5.90, 1.94, [.18, -.25, -.31, .26, -.31, .39, -.25, .22, -.31, .15, .07], .33),
    arch(28.7, 10.25, 5.20, 1.42, [.15, .12, .08, .25, -.2, 0, .12, -.13, -.25, .12, .26], .18),
]


def arch_colors(row, band):
    if band < 10:
        return (0, 1, 2) if row < 2 else (0, 0, 1, 4)
    return (1, 2, 2, 3) if band > 10 else (0, 1)


loft("Terrain_CaveArch", sections, arch_colors, (2, 0))


def floor(name, samples):
    sections = []
    for station, center, width, grade, offset in samples:
        sections.append([
            (station, center - width, grade - .22),
            (station + offset * .5, center - width * .52, grade),
            (station + offset, center, grade),
            (station + offset * .5, center + width * .52, grade),
            (station, center + width, grade - .19),
            (station - .12, center + width * .92, -5.7),
            (station - .18, center - width * .88, -5.7),
        ])
    loft(name, sections, lambda row, band: (1, 2, 2, 3) if band < 4 else (0, 1, 4), (1, 2))


floor("Terrain_BeachApproach", [(-6.0, -.9, 1.73, -1.60, .16), (-3.6, -.78, 2.06, -1.32, -.10),
                              (-.25, -.28, 3.06, -.88, .12), (2.9, 2.31, 3.63, -.59, .19),
                              (5.5, 5.36, 4.61, -.31, -.12), (8.4, 8.79, 5.26, -.24, .18),
                              (10.98, 10.18, 5.6, -.24, .25)])
floor("Terrain_InnerLanding", [(22.25, 10.2, 5.84, -.24, -.14), (24.25, 10.19, 5.28, -.24, .15),
                             (26.42, 10.19, 4.94, -.24, -.14), (29.23, 10.17, 4.49, -.24, .1)])


def bulkhead(name, x, depth, profile, shade):
    # Offset paired sections to keep the gate jambs irregular and the opening square at floor height.
    sections = [[(x + end * depth + jitter, lateral, height) for lateral, height, jitter in profile] for end in (0, 1)]
    loft(name, sections, lambda row, band: shade, (shade[0], shade[-1]))


bulkhead("Terrain_SluiceLeft", 24.04, 1.42,
         [(3.5, -1, -.18), (8.83, -1, .16), (8.83, 2.63, -.04), (8.5, 6.9, .30),
          (7.18, 10.7, .06), (5.2, 10.36, -.12), (3.6, 6.7, -.27)], (1, 4, 0))
bulkhead("Terrain_SluiceRight", 24.11, 1.34,
         [(11.57, -1, .23), (17.12, -1, -.15), (17.24, 6.8, -.25), (15.11, 10.4, .38),
          (13.07, 10.45, .05), (11.9, 6.33, -.22), (11.57, 2.6, -.03)], (1, 4, 0))
bulkhead("Terrain_SluiceLintel", 24.04, 1.44,
         [(8.35, 2.54, -.04), (12.04, 2.54, -.05), (12.98, 8.8, .12), (13.61, 11.7, .16),
          (10.1, 14.13, .09), (7.3, 11.59, -.03), (7.44, 7.94, -.14)], (1, 4, 0))
bulkhead("Terrain_RearWall", 27.65, 1.40,
         [(4.8, -5.3, -.42), (15.6, -5.3, 0), (15.76, 4.4, .65), (14.14, 8.97, .2),
          (11.6, 11.3, -.14), (8.5, 10.7, .22), (6.1, 7.73, .29), (4.5, 3.8, -.1)], (0, 4, 1))


# Sparse mineral seams mark the dark passage and reflect the two banks of the water.
def cluster(name, x, lateral, height, size):
    offsets = ((-.15, -.09, .9), (.14, -.11, .67), (.04, .16, .76))
    for i, (ox, oy, reach) in enumerate(offsets):
        w = size * (.23 + i * .03)
        p, q = x + ox * size, lateral + oy * size
        vertices = [(p - w, q, height), (p, q - w, height + .025), (p + w, q, height), (p, q + w, height + .01),
                    (p + .14 * size, q - .06 * size, height + reach * size)]
        solid(f"Calcite_{name}_{i + 1}", vertices, [(0, 1, 2, 3), (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)],
              [2, 5, 3, 5, 3])


cluster("Mouth", 3.39, -.91, -.57, .64)
cluster("Bank", 9.42, 13.47, -.26, .68)
cluster("Inner", 23.26, 13.40, -.25, .79)
cluster("Chamber", 26.20, 8.15, -.25, .72)

for obj in collection.objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = root

art = OUTPUT or HERE
game = OUTPUT or GAME
art.mkdir(parents=True, exist_ok=True)
game.mkdir(parents=True, exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(art / (STEM + ".blend")))
bpy.ops.export_scene.fbx(filepath=str(game / (STEM + ".fbx")), use_selection=True, add_leaf_bones=False,
                        axis_forward="-Z", axis_up="Y", bake_anim=False, mesh_smooth_type="FACE",
                        use_mesh_modifiers=True, path_mode="RELATIVE", object_types={"MESH", "EMPTY"})
