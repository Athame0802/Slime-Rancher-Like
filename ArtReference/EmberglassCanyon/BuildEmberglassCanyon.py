"""Author the traversable Emberglass Canyon meshes and export the Unity model."""

import json
import math
import random
from pathlib import Path
import sys
from array import array

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
GAME = HERE.parents[1] / "Assets/00.Main/02.Art/Models/EmberglassCanyon"
STEM = "EmberglassCanyon"
rng = random.Random(82431)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "Emberglass Canyon"
art = bpy.data.collections.new("Emberglass Canyon terrain and landmarks")
scene.collection.children.link(art)
root = bpy.data.objects.new(STEM, None)
art.objects.link(root)


def linear(channel):
    return channel / 12.92 if channel < .04045 else ((channel + .055) / 1.055) ** 2.4


materials = {}
rock_keys = {"Ash", "Cinder", "Basalt", "Deep", "Tuff", "Scarlet", "Ochre", "Slag"}


def rock_texture():
    source_path = HERE.parents[1] / "Assets/Runtime/Resources/Workshop/Basalt.png"
    source = bpy.data.images.load(str(source_path))
    source.colorspace_settings.name = "Non-Color"
    width, height = source.size
    pixels = array("f", [0]) * (width * height * 4)
    source.pixels.foreach_get(pixels)
    bpy.data.images.remove(source)
    for i in range(0, len(pixels), 4):
        luma = .2126 * pixels[i] + .7152 * pixels[i + 1] + .0722 * pixels[i + 2]
        detail = max(.82, min(1, .92 + 1.45 * (luma - .53)))
        pixels[i] = pixels[i + 1] = pixels[i + 2] = detail
        pixels[i + 3] = 1
    tint = bpy.data.images.new("Emberglass Rock", width, height, alpha=False, is_data=True)
    tint.filepath_raw = str(GAME / "Emberglass Rock.png")
    tint.file_format = "PNG"
    tint.pixels.foreach_set(pixels)
    tint.save()
    image = bpy.data.images.load(tint.filepath_raw)
    bpy.data.images.remove(tint)
    image.pack()
    return image


rock = rock_texture()
for style in json.loads((GAME / "Emberglass Palette.json").read_text(encoding="utf-8"))["colors"]:
    key = style["name"].removeprefix("Emberglass_")
    color = tuple(linear(int(style["hex"][i:i + 2], 16) / 255) for i in (1, 3, 5)) + (1,)
    mat = bpy.data.materials.new(style["name"])
    mat.diffuse_color = color
    mat.use_nodes = True
    surface = mat.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = color
    surface.inputs["Roughness"].default_value = style["roughness"]
    surface.inputs["Metallic"].default_value = style.get("metallic", 0)
    if key in rock_keys:
        tile = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tile.image = rock
        multiply = mat.node_tree.nodes.new("ShaderNodeMixRGB")
        multiply.blend_type = "MULTIPLY"
        multiply.inputs[0].default_value = 1
        multiply.inputs[1].default_value = color
        mat.node_tree.links.new(tile.outputs["Color"], multiply.inputs[2])
        mat.node_tree.links.new(multiply.outputs["Color"], surface.inputs["Base Color"])
    if key in {"Seam", "Frost"}:
        surface.inputs["Emission Color"].default_value = color
        surface.inputs["Emission Strength"].default_value = 1.15 if key == "Seam" else .15
    materials[key] = mat


def xyz(x, level, z):
    # Keep the design in the same east/up/north coordinates used by the Unity scene.
    return (-x, -z, level)


def mesh(name, points, faces, colors, closed=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata([xyz(*point) for point in points], [], faces)
    keys = list(dict.fromkeys(colors))
    for key in keys:
        data.materials.append(materials[key])
    for polygon, color in zip(data.polygons, colors):
        polygon.material_index = keys.index(color)
    bm = bmesh.new()
    bm.from_mesh(data)
    if closed:
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    uv = bm.loops.layers.uv.new("Rock Tile")
    for face in bm.faces:
        axis = max(range(3), key=lambda i: abs(face.normal[i]))
        u, v = ((1, 2), (0, 2), (0, 1))[axis]
        for loop in face.loops:
            loop[uv].uv = (loop.vert.co[u] / 3.5, loop.vert.co[v] / 3.5)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    if closed:
        assert bm.calc_volume(signed=True) > 0, name
        assert all(edge.is_manifold and edge.is_contiguous for edge in bm.edges), name
    assert all(face.calc_area() > .000001 for face in bm.faces), name
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    art.objects.link(obj)
    obj.parent = root
    return obj


def marker(name, at, parent=root):
    obj = bpy.data.objects.new(name, None)
    art.objects.link(obj)
    obj.parent = parent
    obj.location = xyz(*at)
    obj.empty_display_type = "SPHERE"
    obj.empty_display_size = .35
    return obj


def loft(name, sections, skin, ends):
    count = len(sections[0])
    vertices = [point for section in sections for point in section]
    faces = [tuple(reversed(range(count)))]
    colors = [ends[0]]
    for band, palette in enumerate(skin):
        for i in range(count):
            j = (i + 1) % count
            a = band * count
            faces.append((a + i, a + j, a + count + j, a + count + i))
            colors.append(palette[i] if isinstance(palette, (list, tuple)) else palette)
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    colors.append(ends[1])
    return mesh(name, vertices, faces, colors)


def chamfer(x0, x1, z0, z1, cut):
    return [(x0 + cut, z0), (x1 - cut, z0), (x1, z0 + cut), (x1, z1 - cut),
            (x1 - cut, z1), (x0 + cut, z1), (x0, z1 - cut), (x0, z0 + cut)]


def terrace(name, outline, top, foot, surface, strata=("Deep", "Basalt", "Tuff"), sheer=False):
    cx = sum(p[0] for p in outline) / len(outline)
    cz = sum(p[1] for p in outline) / len(outline)
    span = top - foot
    if sheer:
        profiles = [(foot, 1), (top - .66 * span, 1), (top - .30 * span, 1), (top, 1)]
    else:
        profiles = [(foot, .93), (foot + .28 * span, 1.04), (top - .26 * span, 1.025), (top, 1)]
    rings = [[(cx + (x - cx) * s, y, cz + (z - cz) * s) for x, z in outline] for y, s in profiles]
    bands = [[color if i % 4 != 2 else strata[max(0, row - 1)] for i in range(len(outline))]
             for row, color in enumerate(strata)]
    return loft("Terrain_" + name, rings, bands, ("Deep", surface))


def rim(name, outline, height, outside):
    phases = [rng.uniform(-.42, .62) for _ in outline]
    crown = [height + rng.uniform(-.7, 1.4) for _ in outline]
    sections = []
    for band, level in enumerate((0, .26, .48, .70, .88, 1.0)):
        sections.append([(x + phase * math.sin(band * 1.18),
                          -11.6 + (top + 11.6) * level + phase * (band % 2),
                          z + outside * (.42 * band + phase * (band % 3) * .75))
                         for (x,z), phase, top in zip(outline, phases, crown)])
    strata = [("Deep", "Basalt"), ("Basalt", "Deep"), ("Basalt", "Tuff"),
              ("Tuff", "Basalt"), ("Scarlet", "Tuff")]
    faces = [[main if (i + band) % 4 else vein for i in range(len(outline))]
             for band, (main, vein) in enumerate(strata)]
    return loft("Terrain_" + name, sections, faces, ("Deep", "Tuff"))


def trail(name, spine, surface="Ash", side="Tuff", thickness=.75):
    sections = []
    for i, (x, y, z, width) in enumerate(spine):
        before = spine[max(0, i - 1)]
        after = spine[min(len(spine) - 1, i + 1)]
        dx, dz = after[0] - before[0], after[2] - before[2]
        scale = width / (2 * math.hypot(dx, dz))
        px, pz = -dz * scale, dx * scale
        sections.append([(x + px, y, z + pz), (x - px, y, z - pz),
                         (x - px, y - thickness, z - pz), (x + px, y - thickness, z + pz)])
    skin = [(surface, side, "Deep", side)] * (len(sections) - 1)
    return loft("Terrain_" + name, sections, skin, (side, side))


def ash_flecks(name, x, z, rx, rz, level, count, colors):
    points, faces, palette = [], [], []
    for _ in range(count):
        px = x + rng.uniform(-rx, rx)
        pz = z + rng.uniform(-rz, rz)
        size = rng.uniform(.05, .44)
        angle = rng.uniform(0, math.tau)
        corners = rng.randrange(3, 6)
        faces.append(tuple(range(len(points), len(points) + corners)))
        palette.append(rng.choice(colors))
        for i in range(corners):
            direction = angle + i * math.tau / corners
            points.append((px + math.cos(direction) * size, level + rng.random() * .004,
                           pz + math.sin(direction) * size * .44))
    mesh("Detail_" + name, points, faces, palette, closed=False)


def spire(name, x, level, z, width, depth, height, palette, collision=False):
    angle = rng.uniform(0, math.tau)
    count = rng.randrange(5, 8)
    contour = []
    for i in range(count):
        phase = angle + i * math.tau / count
        contour.append((math.cos(phase) * width * rng.uniform(.82, 1.15),
                        math.sin(phase) * depth * rng.uniform(.85, 1.13)))
    skew_x = rng.uniform(-.30, .30) * width
    skew_z = rng.uniform(-.30, .30) * depth
    levels = [(0, .87), (.22, 1), (.73, .81), (1, .40)]
    sections = []
    for row, (y, scale) in enumerate(levels):
        sections.append([(x + dx * scale + skew_x * y,
                          level + height * (y + (rng.uniform(-.095, .095) if row > 1 else 0)),
                          z + dz * scale + skew_z * y) for dx, dz in contour])
    skin = [[palette[min(row, len(palette) - 1)] if i % 3 else palette[(row + 1) % len(palette)]
             for i in range(count)] for row in range(3)]
    return loft(("Terrain_" if collision else "Detail_") + name, sections, skin, (palette[0], palette[-1]))


def beam(name, start, end, radius, color, sides=8):
    direction = (Vector(end) - Vector(start)).normalized()
    reference = Vector((0, 1, 0)) if abs(direction.y) < .95 else Vector((0, 0, 1))
    u = direction.cross(reference).normalized() * radius
    v = direction.cross(u)
    ends = []
    for point in (start, end):
        ends.append([tuple(Vector(point) + math.cos(i * math.tau / sides) * u +
                           math.sin(i * math.tau / sides) * v) for i in range(sides)])
    return loft("Detail_" + name, ends, [color], (color, color))


def arch(name, x, length, center, base, half_span, height, shell):
    # The arch is a closed U-shaped stone solid around an open walkable entrance.
    profile = [(-1, 0), (-1, .58), (-.84, .84), (-.46, .98), (.06, 1.06),
               (.59, .94), (.91, .73), (1, .53), (1, 0)]
    outer = [(z * (half_span + shell), h * (height + shell)) for z, h in profile]
    inner = [(z * half_span, h * height) for z, h in profile]
    rings = [[(p, base + h, center + z) for z, h in outer + list(reversed(inner))]
             for p in (x, x + length)]
    pattern = ["Basalt", "Tuff", "Tuff", "Scarlet", "Ochre", "Scarlet", "Tuff", "Basalt", "Deep"]
    return loft("Terrain_" + name, rings, [pattern + ["Deep", "Basalt", "Tuff", "Deep", "Basalt",
                                                     "Deep", "Tuff", "Basalt", "Deep"]], ("Tuff", "Basalt"))


def vent(name, x, y, z, turn):
    # Fractured crust and molten seams are part of the rock model.
    seam = [(-1.30, -.04), (-.47, .05), (-.04, -.18), (.60, .21), (1.19, .17)]
    points = [(x + a * math.cos(turn) - b * math.sin(turn),
               z + a * math.sin(turn) + b * math.cos(turn)) for a, b in seam]
    width = [.015, .090, .18, .085, .014]
    outlines = []
    for side in [-1, 1]:
        outlines.append([(a - side * width[i] * math.sin(turn), y + .026,
                          b + side * width[i] * math.cos(turn)) for i, (a, b) in enumerate(points)])
    mesh("Detail_" + name + "_fracture", outlines[0] + outlines[1],
         [(i, i + 1, i + 6, i + 5) for i in range(4)], ["Slag", "Seam", "Seam", "Slag"], False)
    for i, (a, b) in enumerate(points[1:4]):
        for side in (-1, 1):
            spire(name + "_crust", a - side * .29 * math.sin(turn), y - .03,
                  b + side * .29 * math.cos(turn), .22, .17, .21 + (i % 2) * .14,
                  ("Deep", "Basalt", "Tuff"))


# Lower ash route. Spawn grounds have level centers, independent of the connectors.
trail("Approach_from_Ember", [(-1.15, -.052, 0, 5.8), (3.8, -.052, 0, 6.3), (6.2, -.04, .25, 6.8)])
terrace("C1_Ash_entrance", [(2.9,-4.4),(5.5,-8.1),(12.5,-8.7),(19.5,-7.7),(21.4,-3.4),
                           (21,3.2),(17.6,8.8),(9.8,9.3),(4.3,6.4),(2.8,3.9)], 0, -8.4, "Ash")
trail("Ash_descent", [(19.25,-.07,.45,5.1),(23.9,-.72,.15,5.2),(28.8,-1.90,-.55,5.0),
                     (31.5,-1.91,-.2,4.7)], "Cinder")
terrace("C2_Red_bridge_basin", [(28.1,-3.7),(30.6,-6.7),(39.5,-7.5),(45.9,-5.4),(47.3,-1.7),
                              (46.8,4.8),(42.6,7.1),(34.9,7.6),(29,4.1)], -1.8, -10.8, "Cinder")
trail("Redstone_bridge", [(45.45,-1.87,.15,4.6),(50.4,-1.37,.4,4.15),(55.25,-.60,0,4.35),
                         (61.2,.12,-1.0,4.60),(66.3,.93,-.4,4.5),(70.2,2.20,-.05,4.9),
                         (73.4,2.20,.03,4.9)], "Scarlet", "Tuff", 1.08)
arch("Bridge_copper_arch", 54.4, 2.3, -.05, -.93, 2.16, 2.95, .89)

# The high north shelf and a roofed crossover connect both valley banks.
trail("North_ash_switchback", [(14.35,-.08,-6.6,3.35),(17.1,.52,-10.28,3.5),
                              (22.7,1.72,-13.5,3.7),(29.2,2.42,-14.9,3.75),
                              (36.1,3.84,-14.55,4.15),(39.4,4.11,-13.75,4.4)], "Cinder", "Basalt", 1.05)
terrace("C3_Glass_shelf", [(36.7,-15.8),(39.7,-18.95),(51.3,-19.75),(58.5,-18.24),(62.2,-14.82),
                         (61.2,-9.25),(55.3,-8.18),(43.7,-8.62),(38.5,-10.21)], 4.2, -8.6,
        "Glass", ("Deep", "Basalt", "Glass"))
trail("North_glass_switchback_to_basin", [(42.12,4.09,-9.73,3.4),(40.1,2.77,-7.74,3.2),
                                       (37.2,.8,-7.05,3.25),(33.3,-1.91,-5.55,3.35)],
      "Ash", "Glass", .85)
trail("High_iron_descent", [(58.35,4.11,-12.30,3.75),(62.0,3.98,-11.31,3.6),
                           (65.9,3.39,-9.5,3.65),(69.28,2.75,-7.7,3.75),(74.2,2.21,-5.6,3.8)],
      "Iron", "Basalt", .52)
arch("Cobalt_window_arch", 60.5, 1.3, -11.51, 3.75, 2.08, 2.63, .65)

trail("South_echo_shelf", [(33.85,-1.94,5.45,3.38),(37,-1.02,9.2,3.5),
                           (43.8,.24,13.05,3.75),(51.5,1.11,14.8,4.5),(60.0,1.92,13.5,4.05),
                           (65.9,2.12,10.35,3.7),(70.6,2.21,5.38,3.55),(73.5,2.22,3.2,3.6)],
      "Cinder", "Tuff", .95)
for i, (x,y,z) in enumerate([(53.85,-.67,4.74),(53.25,.02,8.01),(52.61,.58,11.34)]):
    terrace(f"Ember_hop_{i + 1}", chamfer(x-1.45,x+1.8,z-1.1,z+1.15,.47), y, -7.7,
            "Scarlet", ("Deep", "Tuff", "Scarlet"), sheer=True)

# The overlook has a freestanding sheer lip, 2.13 m above its approach.
terrace("C4_End_overlook", [(71.3,-4.7),(72.6,-7.9),(82.2,-8.25),(86.8,-4.9),(88.0,-.7),
                          (87.45,3.9),(83.9,7.2),(73.45,7.85),(71.5,4.65)], 2.3, -8.8,
        "Cinder", ("Deep", "Basalt", "Scarlet"))
terrace("Double_jump_obsidian_balcony", [(75.05,7.08),(75.8,6.65),(81.4,6.65),(82.18,7.42),
                                        (81.7,11.1),(79.7,12.8),(75.9,12.15),(74.65,9.97)],
        4.43, 1.6, "Glass", ("Deep", "Basalt", "Glass"), sheer=True)

# Cooling cavern and the sheltered high return. The north opening continues under the roof.
trail("Cooling_cave_approach", [(85.5,2.22,.1,5.5),(88.3,1.20,.12,5.3),
                               (91.3,-.47,.32,5.0),(94,-.98,.35,5.4)], "Basalt", "Tuff")
terrace("C5_Cooling_cave_floor", [(91.25,-4.6),(93.3,-7.5),(101.2,-7.42),(105.6,-4.95),
                                (107.2,-.8),(106.25,5.15),(102.8,7.3),(95.8,7.2),(92.05,4.8)],
        -.9, -9.5, "Glass", ("Deep", "Basalt", "Glass"))
arch("Cooling_cave_mouth", 92.6, 2.2, .1, -.94, 4.10, 4.42, 1.22)
terrace("Cooling_cave_roof", chamfer(93.5,108.2,-8.1,8.14,1.26), 6.3, 3.98,
        "Basalt", ("Deep", "Basalt", "Tuff"))
terrace("Cooling_cave_south_wall", chamfer(94.3,107.9,5.72,9.1,.7), 6.05, -3.1,
        "Basalt", ("Deep", "Basalt", "Tuff"))
terrace("Cooling_cave_north_jamb", chamfer(91.8,95.55,-9.1,-5.72,.64), 5.68, -2.8,
        "Basalt", ("Deep", "Basalt", "Tuff"))
terrace("Cooling_cave_north_return_wall", chamfer(101.85,108.1,-9.1,-5.73,.73), 5.85, -2.8,
        "Basalt", ("Deep", "Basalt", "Tuff"))
terrace("Cooling_cave_backwall", chamfer(103.8,109.2,-7.2,6.2,1.08), 6.2, -3.1,
        "Basalt", ("Deep", "Tuff", "Basalt"))
trail("Cooling_cave_north_return", [(98.59,-.99,-5.85,4.5),(98.49,-.72,-8.28,4.1),
                                  (98.31,.13,-11.65,4.1),(96.8,1.24,-15.06,4.2),
                                  (92.3,1.85,-17.0,4.55),(83.0,2.54,-17.36,4.1),
                                  (73.4,3.1,-17.43,4.0),(66.9,3.65,-16.5,4.3),
                                  (58.79,4.09,-15.55,4.25)], "Glass", "Basalt", 1.2)

# High perimeter strata flank the basin. The breaks align with paths, and high caps stay out of jumping range.
for side, segments in [(-1, [(7,27,8.1),(27.5,48,10.6),(48.2,71,11.2),(71.6,93.5,9.25),(94,108,9.7)]),
                       (1, [(6.8,29,9.9),(29.4,49.7,9.0),(50.05,72.5,11.1),(73.0,92,9.65),(92.4,108.2,10.8)])]:
    for i, (start, finish, height) in enumerate(segments):
        edge = side * (20.75 + (i % 2) * .85)
        profile = [(start - 1.6, edge + side * 4.4), (start + 1.3, edge + side * .85),
                   (start + (finish - start) * .36, edge - side * .26),
                   (start + (finish - start) * .65, edge + side * .75),
                   (finish - 2.45, edge - side * (.1 if i % 2 == 0 else .43)),
                   (finish + 1.25, edge + side * 2.8), (finish+.38, edge + side * 6.14),
                   (start + 1.75, edge + side * 7.15)]
        rim(f"Rim_{side}_{i}", profile, height, side)
        for j in range(3):
            x = start + (j + .75) * (finish - start) / 3.5
            spire(f"Rim_ridge_{side}_{i}_{j}", x, height - 3.95,
                  edge + side * (1.95 + rng.random() * 3.4), 1.7 + rng.random() * 2.8,
                  1.4 + rng.random() * 1.75, 3.5 + rng.random() * 5.0, ("Basalt", "Tuff", "Scarlet"))

terrace("Canyon_end_wall", [(106.0,-22.4),(110.12,-24.0),(112.6,-18.1),(113.5,8.4),
                          (111.8,22.4),(106.85,24.0),(106.72,10.2),(108.15,-5.6)],
        12.3, -7.7, "Tuff", ("Deep", "Basalt", "Scarlet"), sheer=True)
terrace("North_buttress_at_entrance", chamfer(2.7,14.1,-17.5,-9.65,1.7), 6.95, -7.1,
        "Tuff", ("Deep", "Basalt", "Tuff"), sheer=True)
terrace("South_buttress_at_entrance", chamfer(3.0,19.7,9.55,17.7,1.95), 7.75, -7.1,
        "Scarlet", ("Deep", "Basalt", "Tuff"), sheer=True)

# Layered bedrock and a molten seam remain visible well below the traversable canyon.
base = [(x,-11.9,z) for x,z in chamfer(1.9,111.0,-27,26,3.8)]
mesh("Detail_Ravine_bed", base, [tuple(range(len(base)))], ["Deep"], False)
lava = [(3,.3,3.1),(17,1.8,4.9),(29,1.0,6.2),(40,-1.4,5.8),(53,-.2,5.45),
        (68,4.4,5.55),(81,4.7,4.15),(94,3.3,4.85),(105,2.68,6.45)]
for name, material, scale, height in [("Lava_bank","Tuff",1.22,-11.87),("Lava_river","Slag",1,-11.80),
                                      ("Molten_channel","Seam",.60,-11.77)]:
    points = [(x, height, z + width * scale * side) for x,z,width in lava for side in (-1,1)]
    faces = [(i,i+2,i+3,i+1) for i in range(0,len(points)-2,2)]
    mesh("Detail_" + name, points, faces, [material] * len(faces), False)
for side in (-1,1):
    for i in range(12):
        x = 4.1 + i * 8.65 + rng.uniform(-1,1)
        z = (12.4 + rng.uniform(-2.4,2.4)) * side
        spire(f"Ravine_rock_{side}_{i}", x, -12.1, z, rng.uniform(2.4,4.7), rng.uniform(1.9,3.35),
              rng.uniform(3.8,7.8), ("Deep","Basalt","Tuff"))

# Closed support ribs and pockets give the main trail a layered ravine silhouette.
for index, (x,y,z,w,d,h) in enumerate([(25,-5.7,-4.4,2,1.8,5.4),(24,-5.8,4.6,2.4,2.7,5.9),
                                       (52,-7.0,3.7,2.6,2.4,7.3),(58,-7.2,-4.4,2.9,2.5,7.72),
                                       (62.7,-6.5,6.0,2.52,2.62,6.0),(44,-6.9,13.9,2.2,2.79,6.8),
                                       (57.5,-6.75,13.3,2.3,2.8,8.05),(68,-6.8,-17.5,2.4,2.48,9.7),
                                       (84.5,-7.1,-17.7,2.7,2.95,9.5),(16,-4.6,7.6,1.56,1.31,5.32)]):
    spire("Stratified_support_" + str(index), x, y, z, w, d, h,
          ("Deep", "Basalt", "Tuff"), True)

# Thin guard rails and pipe runs read as landmark silhouettes without obscuring the traversable edges.
for j in range(5):
    x = 56.45 + j * 2.67
    z = -10.45 - j * -.69
    y = 4.33 - j * .24
    beam("Foundry_deck_post", (x, y-.44, z), (x, y+.69, z), .061, "Iron")
    if j != 0:
        beam("Foundry_guard_rail", (x-2.67, y+.93, z-.69), (x, y+.69, z), .057, "Brass")
for j, x in enumerate((74.6, 77.05, 79.55, 81.96, 84.7)):
    z = -5.9 + (0 if j < 4 else .53)
    beam("Copper_pipe_bracket", (x, 2.29, z), (x, 2.92, z), .145, "Iron")
beam("Copper_pipe_overlook", (74.4, 2.80, -5.9), (82.7, 2.80, -5.9), .128, "Brass", 12)
beam("Copper_pipe_return", (82.7, 2.8, -5.9), (85.1, 2.8, -4.49), .119, "Brass", 12)

for j, (x, y, z, turn) in enumerate([(6.4,0,5.2,.75),(15.1,0,-6.14,.31),
                                    (31.85,-1.8,4.65,.64),(37.8,-1.8,-5.30,.29),
                                    (43.65,-1.8,4.27,-.6),(77.8,2.3,-5.02,.3)]):
    vent("Crucible_vent_" + str(j), x, y, z, turn)

for j, (x,y,z) in enumerate([(40,4.2,-16.85),(46.35,4.2,-17.42),(54.7,4.2,-17.42),(58.2,4.2,-11.1),
                             (75.8,4.43,11.35),(80.25,4.43,10.6),(95,-.9,4.8),(100.97,-.9,4.97),
                             (102.4,-.9,-3.2),(96.28,-.9,-4.64),(94.3,-.9,-4.1),
                             (45.2,4.2,-10.24),(49.5,4.2,-16.55)]):
    for i in range(4):
        spire(f"Cobalt_cluster_{j}_{i}", x + rng.uniform(-.43,.43), y - .105,
              z + rng.uniform(-.43,.43), rng.uniform(.13,.38), rng.uniform(.12,.31),
              rng.uniform(.37,1.43), ("Glass", "Teal", "Frost"))

for patch in [("Entrance",11,0,6.4,4.6,.014,75,("Cinder","Basalt","Tuff")),
              ("Basin",37,0,6.4,4.4,-1.786,73,("Ash","Basalt","Tuff")),
              ("Glass_shelf",49,-13.6,7.5,3.05,4.214,67,("Teal","Basalt","Cinder")),
              ("Overlook",78,0,5.6,4.20,2.314,60,("Ash","Tuff","Scarlet")),
              ("Cave",98,.25,3.7,3.7,-.886,57,("Teal","Basalt","Cinder")),
              ("Balcony",78.4,9.45,2.14,1.53,4.444,35,("Teal","Frost","Basalt"))]:
    ash_flecks(*patch)

habitat_food = [
    ("C1",(11,0,.25),[(7.1,0,-2.8),(12.55,0,3.95),(15.3,0,1.65)]),
    ("C2",(36.7,-1.8,.15),[(32.9,-1.8,.67),(37,-1.8,3.26),(41.12,-1.8,-2.55)]),
    ("C3",(49.3,4.2,-13.5),[(43.9,4.2,-12.05),(50.4,4.2,-15.95),(54.97,4.2,-12.05)]),
    ("C4",(79.1,2.3,-.45),[(74.72,2.3,-2.6),(78.4,2.3,2.0),(83.35,2.3,-1.38)]),
    ("C5",(98.4,-.9,-.08),[(95.5,-.9,.98),(98.8,-.9,3.35),(101.41,-.9,-2.25)]),
]
for tag, center, foods in habitat_food:
    habitat = marker("Habitat_" + tag, center)
    for i, (x,y,z) in enumerate(foods):
        kind = ("Root", "Mushroom", "Root")[i]
        marker("Food_" + tag + "_" + kind + str(i), (x-center[0],y-center[1],z-center[2]), habitat)
        for j in range(3):
            a = i * 2.1 + j * math.tau / 3
            spire("Ash_tuft", x + .3 * math.cos(a), y-.06, z + .3 * math.sin(a),
                  .085 + j * .02,.115,.145 + j * .034,("Root","Cinder","Leaf"))

marker("Landing_DoubleJump", (78.45,4.43,8.5))
marker("Takeoff_DoubleJump", (78.45,2.3,4.9))
marker("Light_CobaltShelf", (47.5,5.48,-15.1))
marker("Light_CoolingCave", (97.8,1.0,2.5))
marker("Light_CoolingReturn", (98.4,1.1,-5.2))
marker("Mechanism_C1_TrainingVent", (15.1,0,-6.14))
marker("Mechanism_C3_NorthValve", (57.8,4.2,-15.2))
marker("Mechanism_C3_SouthValve", (52.9,1.27,14.78))
marker("Mechanism_C4_MainLever", (84.9,2.3,-3.9))
marker("Mechanism_C5_RareSanctum", (100.6,-.9,.3))


def preview_setup():
    studio = bpy.data.collections.new("Canyon preview")
    scene.collection.children.link(studio)
    world = bpy.data.worlds.new("Coral canyon daylight")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.45,.48,.66,1)
    world.node_tree.nodes["Background"].inputs[1].default_value = .46
    scene.world = world
    sun_data = bpy.data.lights.new("Afternoon sun", "SUN")
    sun_data.energy = 2.25
    sun_data.color = (1,.82,.68)
    sun_data.angle = .14
    sun = bpy.data.objects.new("Afternoon sun",sun_data)
    studio.objects.link(sun)
    sun.rotation_euler = (.51,-.42,-.36)
    lamp_data = bpy.data.lights.new("Cave refraction", "POINT")
    lamp_data.energy = 340
    lamp_data.color = (.28,.85,1)
    lamp_data.shadow_soft_size = 2
    lamp = bpy.data.objects.new("Cave refraction",lamp_data)
    studio.objects.link(lamp)
    lamp.location = xyz(97.8,1.78,1.0)
    camera = bpy.data.objects.new("Canyon overview",bpy.data.cameras.new("Canyon overview"))
    studio.objects.link(camera)
    camera.location = xyz(7,85,65)
    target = Vector(xyz(57,1,0))
    camera.rotation_euler = (target-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 145
    camera.data.clip_end = 350
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1056
    scene.render.resolution_y = 680
    scene.render.resolution_percentage = 100
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active.region_3d
                view.view_distance = 108
                view.view_location = target
                view.view_rotation = camera.rotation_euler.to_quaternion()
                view.view_perspective = "ORTHO"


preview_setup()
for obj in art.objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = root
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(HERE / (STEM + ".blend")))
bpy.ops.export_scene.fbx(filepath=str(GAME / (STEM + ".fbx")), use_selection=True, add_leaf_bones=False,
                        axis_forward="-Z", axis_up="Y", bake_anim=False, mesh_smooth_type="FACE",
                        object_types={"MESH", "EMPTY"})
if "--" in sys.argv:
    scene.render.filepath = sys.argv[sys.argv.index("--")+1]
    bpy.ops.render.render(write_still=True)
