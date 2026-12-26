"""Build the Emberglass Canyon slime accessories and food meshes for the Unity prefabs."""

import json
import math
from pathlib import Path
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector


HERE = Path(__file__).resolve().parent
GAME = HERE.parents[1] / "Assets/00.Main/02.Art/Models/EmberglassWildlife"
GAME.mkdir(parents=True, exist_ok=True)
SURFACES = GAME / "FoodSurfaces"
SURFACES.mkdir(exist_ok=True)

FOOD_SURFACES = {
    "RootRind": ("RootSkin", "RootKnot", "RootFacet", "RootStripe"),
    "RootLeaf": ("RootLeaf", "LeafVein"),
    "MushroomCap": ("MushroomTop", "MushroomShade", "MushroomRim", "MushroomSpot"),
    "MushroomStem": ("Stem", "StemShade", "Gills"),
    "QuailMeat": ("Flesh", "FleshShade", "Fat"),
    "QuailSkin": ("QuailSkin", "SkinFacet"),
}
FOOD_TEXTURES = {key: surface for surface, keys in FOOD_SURFACES.items() for key in keys}


def channels(code):
    return tuple(int(code[i:i + 2], 16) for i in (0, 2, 4))


def rgba(code, alpha=1):
    def linear(n):
        value = n / 255
        return value / 12.92 if value <= .04045 else ((value + .055) / 1.055) ** 2.4

    return tuple(linear(n) for n in channels(code)) + (alpha,)


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "Emberglass Canyon wildlife"
palette = {}
materials = {}
roots = []
collection = None
root = None


def surface_noise(rng, size, cells):
    # Wrap the sample lattice so both edges of the loft sample the same texture.
    coordinate = np.arange(size) * cells / size
    start = coordinate.astype(int)
    end = (start + 1) % cells
    blend = coordinate - start
    blend = blend * blend * (3 - 2 * blend)
    row = blend[:, None]
    lattice = rng.uniform(-1, 1, (cells, cells))
    lower = lattice[np.ix_(start, start)] * (1 - blend) + lattice[np.ix_(start, end)] * blend
    upper = lattice[np.ix_(end, start)] * (1 - blend) + lattice[np.ix_(end, end)] * blend
    return lower * (1 - row) + upper * row


def surface_image(name, pixels, colorspace):
    size = pixels.shape[0]
    image = bpy.data.images.new(name, width=size, height=size, alpha=False)
    image.colorspace_settings.name = colorspace
    rgba_pixels = np.ones((size, size, 4), dtype=np.float32)
    rgba_pixels[:, :, :3] = pixels
    image.pixels.foreach_set(rgba_pixels.ravel())
    image.filepath_raw = str(SURFACES / (name + ".png"))
    image.file_format = "PNG"
    image.save()
    image.pack()
    return image


def build_food_surfaces():
    size = 256
    v, u = np.mgrid[:size, :size] * (math.tau / size)
    for index, name in enumerate(FOOD_SURFACES):
        rng = np.random.default_rng(78 + index)
        broad = surface_noise(rng, size, 5)
        fine = surface_noise(rng, size, 25)
        pores = np.maximum(surface_noise(rng, size, 52), 0) ** 3
        if name == "RootRind":
            ridges = (.5 + .5 * np.sin(8 * v + .55 * np.sin(3 * u) + 2.4 * broad + .6 * fine)) ** 6
            relief = .32 * broad + .17 * fine - .34 * ridges - .42 * pores
        elif name == "RootLeaf":
            veins = (.5 + .5 * np.cos(9 * v - 4 * np.abs(np.sin(u)) + 1.4 * broad)) ** 9
            relief = .29 * broad + .12 * fine + (.24 + .12 * broad) * veins
        elif name == "MushroomCap":
            relief = .54 * broad + .29 * fine - .65 * pores
        elif name == "MushroomStem":
            fibers = np.sin(23 * u + .75 * np.sin(2 * v) + 2 * broad + .5 * fine)
            relief = .32 * broad + .18 * fine + .18 * fibers
        elif name == "QuailMeat":
            fibers = np.sin(18 * v + 2 * u + 3.0 * broad + .5 * fine)
            relief = .39 * broad + .16 * fine + (.10 + .07 * broad) * fibers + .03 * fibers ** 5
        else:
            relief = .37 * broad + .23 * fine - .88 * pores

        tint = np.clip(.82 + .35 * relief, .50, 1)
        srgb = 1.055 * tint ** (1 / 2.4) - .055
        normal = np.stack((2.4 * (np.roll(relief, 1, axis=1) - np.roll(relief, -1, axis=1)),
                           2.4 * (np.roll(relief, 1, axis=0) - np.roll(relief, -1, axis=0)),
                           np.ones_like(relief)), axis=2)
        normal /= np.linalg.norm(normal, axis=2, keepdims=True)
        yield name, (surface_image(name, srgb[:, :, None], "sRGB"),
                     surface_image(name + "_Normal", normal * .5 + .5, "Non-Color"))


food_surfaces = dict(build_food_surfaces())


def mat(key, hex_color, roughness=.42, metallic=0, opacity=1, emission=0):
    name = "EmberglassWildlife_" + key
    color = rgba(hex_color, opacity)
    material = bpy.data.materials.new(name)
    material.diffuse_color = color
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Alpha"].default_value = opacity
    shader.inputs["Emission Color"].default_value = color
    shader.inputs["Emission Strength"].default_value = emission
    if opacity < 1:
        material.surface_render_method = "BLENDED"
    surface = FOOD_TEXTURES.get(key)
    if surface:
        tree = material.node_tree
        albedo, normal = food_surfaces[surface]
        texture = tree.nodes.new("ShaderNodeTexImage")
        texture.image = albedo
        texture.location = (-640, 240)
        tint = tree.nodes.new("ShaderNodeMixRGB")
        tint.blend_type = "MULTIPLY"
        tint.inputs[0].default_value = 1
        tint.inputs[1].default_value = color
        tint.location = (-270, 240)
        tree.links.new(texture.outputs["Color"], tint.inputs[2])
        tree.links.new(tint.outputs["Color"], shader.inputs["Base Color"])
        texture = tree.nodes.new("ShaderNodeTexImage")
        texture.image = normal
        texture.location = (-640, -80)
        bump = tree.nodes.new("ShaderNodeNormalMap")
        bump.inputs["Strength"].default_value = .45
        bump.location = (-270, -80)
        tree.links.new(texture.outputs["Color"], bump.inputs["Color"])
        tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    materials[key] = material
    palette[key] = dict(name=name, hex="#" + hex_color, roughness=roughness, metallic=metallic,
                        opacity=opacity, emission=emission)
    if surface:
        palette[key]["texture"] = surface


mat("AmberGlass", "FFAD57", .21, opacity=.42)
mat("Gold", "F9BD5B", .35, .12)
mat("GoldShade", "B87954", .40, .25)
mat("GoldLight", "FFDA83", .32, .06)
mat("Terra", "BC826D", .52)
mat("TerraLight", "D69E80", .48)
mat("Soot", "635263", .66)
mat("Ash", "7F7184", .71)
mat("AshLight", "ABA0AC", .65)
mat("AshDark", "514959", .68)
mat("StonePink", "B69AA5", .62)
mat("Copper", "A96461", .41, .16)
mat("DialIvory", "FFE2B2", .35)
mat("DialMarks", "AA775F", .39)
mat("Needle", "D15E5C", .39)
mat("Wick", "684257", .52)
mat("Char", "68434F", .61)
mat("CoreOrange", "FF874A", .32, emission=.92)
mat("CoreGold", "FFC465", .26, emission=1.46)
mat("RootSkin", "716881", .62)
mat("RootKnot", "544C63", .62)
mat("RootFacet", "948A9E", .65)
mat("RootLeaf", "8F859F", .55)
mat("LeafVein", "C5AABB", .57)
mat("RootStripe", "EF9A65", .48, emission=.18)
mat("Flesh", "EA9C88", .41)
mat("FleshShade", "BF766D", .45)
mat("Fat", "FFD6B2", .41)
mat("QuailSkin", "70586A", .59)
mat("SkinFacet", "9D7783", .57)
mat("Stem", "A9A0AE", .61)
mat("StemShade", "7B718B", .62)
mat("Gills", "D7A9A3", .66)
mat("MushroomTop", "E67C59", .44)
mat("MushroomShade", "BD5758", .50)
mat("MushroomRim", "F3A371", .48)
mat("MushroomSpot", "FFCF74", .51)


def start(name, position, category):
    global collection, root
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    root = bpy.data.objects.new(name, None)
    collection.objects.link(root)
    root.location = position
    root.empty_display_size = .12
    roots.append((root, collection, category, Vector(position)))


def empty(name, position, parent=None):
    obj = bpy.data.objects.new(name, None)
    collection.objects.link(obj)
    obj.parent = parent or root
    obj.location = position
    obj.empty_display_size = .065
    return obj


def mesh(name, points, faces, colors, smooth=True, parent=None):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], faces)
    slots = list(dict.fromkeys(colors))
    for key in slots:
        data.materials.append(materials[key])
    for polygon, color in zip(data.polygons, colors):
        polygon.material_index = slots.index(color)
        polygon.use_smooth = smooth
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert all(edge.is_manifold and edge.is_contiguous for edge in bm.edges), name
    assert all(face.calc_area() > .000000001 for face in bm.faces), name
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.parent = parent or root
    return obj


def loft(name, sections, colors, ends=None, smooth=True, parent=None):
    count = len(sections[0])
    points = [point for section in sections for point in section]
    faces = [tuple(reversed(range(count)))]
    palette = [ends[0] if ends else colors[0]]
    for row, color in enumerate(colors):
        start = row * count
        for j in range(count):
            next_j = (j + 1) % count
            faces.append((start+j, start+next_j, start+count+next_j, start+count+j))
            palette.append(color[j] if isinstance(color, (list,tuple)) else color)
    faces.append(tuple(range(len(points)-count, len(points))))
    palette.append(ends[1] if ends else colors[-1])
    obj = mesh(name, points, faces, palette, smooth, parent)
    obj.data.polygons[0].use_smooth = False
    obj.data.polygons[-1].use_smooth = False
    if roots[-1][2] == "Food":
        unwrap_food_loft(obj.data, sections)
    return obj


def unwrap_food_loft(mesh, sections):
    count = len(sections[0])
    distances = [0]
    for previous, current in zip(sections, sections[1:]):
        length = sum(math.dist(a, b) for a, b in zip(previous, current)) / count
        distances.append(distances[-1] + length)

    uv = mesh.uv_layers.new(name="Surface").uv
    for face in mesh.polygons:
        if face.index in (0, len(mesh.polygons) - 1):
            # Project the two end faces across their widest plane.
            a, b = sorted(range(3), key=lambda axis: abs(face.normal[axis]))[:2]
            for loop in face.loop_indices:
                point = mesh.vertices[mesh.loops[loop].vertex_index].co
                uv[loop].vector = (point[a] * 2.4 + .5, point[b] * 2.4 + .5)
            continue

        corners = [divmod(mesh.loops[loop].vertex_index, count) for loop in face.loop_indices]
        seam = {column for _, column in corners} == {0, count - 1}
        for loop, (row, column) in zip(face.loop_indices, corners):
            u = 1 if seam and column == 0 else column / count
            uv[loop].vector = (u, distances[row] / distances[-1])


def lathe(name, at, profiles, colors, n=40, exponent=2, smooth=True, parent=None):
    x, y, height = at
    def axis(value):
        return math.copysign(abs(value)**(2/exponent),value)

    rings = [[(x+rx*axis(math.cos(j*math.tau/n)), y+ry*axis(math.sin(j*math.tau/n)), height+z)
              for j in range(n)] for z,rx,ry in profiles]
    return loft(name, rings, colors, smooth=smooth, parent=parent)


def ellipsoid(name, at, size, key, segments=24, rings=14, smooth=True, parent=None):
    obj = lathe(name, (0,0,0),
                [(size[2]*math.sin(angle), size[0]*math.cos(angle), size[1]*math.cos(angle))
                 for angle in [-1.55 + i*3.10/rings for i in range(rings+1)]],
                [key]*rings, segments, smooth=smooth, parent=parent)
    obj.location = at
    return obj


def tube(name, knots, radii, colors, n=10, parent=None):
    points = [Vector(point) for point in knots]
    sections = []
    for i, (point, radius) in enumerate(zip(points, radii)):
        axis = (points[min(i+1,len(points)-1)] - points[max(0,i-1)]).normalized()
        other = Vector((0,0,1)) if abs(axis.z) < .90 else Vector((0,1,0))
        u = axis.cross(other).normalized()
        v = axis.cross(u).normalized()
        rx, ry = radius if isinstance(radius, tuple) else (radius, radius)
        sections.append([tuple(point + u*math.cos(j*math.tau/n)*rx + v*math.sin(j*math.tau/n)*ry)
                         for j in range(n)])
    return loft(name, sections, colors, parent=parent)


def piercing_ring(name, at, profile, colors, n=36, parent=None):
    x, y, z = at
    sections = [[(x+r*math.cos(j*math.tau/n), y+r*math.sin(j*math.tau/n), z+h) for j in range(n)]
                for h,r in profile]
    vertices = [v for ring in sections for v in ring]
    faces = []
    for band in range(len(sections)):
        a = band*n
        b = ((band+1)%len(sections))*n
        faces.extend((a+j,a+(j+1)%n,b+(j+1)%n,b+j) for j in range(n))
    return mesh(name, vertices, faces, [key for key in colors for _ in range(n)], parent=parent)


def plate(name, outline, y, depth, key, bevel=.015, parent=None):
    sections = [[(x, y + shift, z) for x,z in outline] for shift in (-depth/2,depth/2)]
    obj = loft(name, sections, [key], smooth=False, parent=parent)
    if bevel:
        select_only(obj)
        trim = obj.modifiers.new("Rounded profile edges", "BEVEL")
        trim.width = bevel
        trim.segments = 3
        bpy.ops.object.modifier_apply(modifier=trim.name)
        normal = obj.modifiers.new("Soft edge normals", "WEIGHTED_NORMAL")
        normal.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normal.name)
    return obj


def select_only(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def molten():
    start("MoltenThermometer",(-3.80,2.30,0),"Slime")
    for label, x, y, z, width in (("Top",.16,-.32,.75,.101), ("Middle",.21,-.36,.66,.145),
                                   ("Lower",.26,-.38,.57,.173)):
        mount = empty("Mount_Mark"+label,(x,y,z))
        knots = [(width*(i/6-.5),-.004,.22*width*(i/6-.5)) for i in range(7)]
        tube("Golden thermometer streak",knots,[.016]+[.023]*5+[.016],["GoldLight"]*6,n=12,parent=mount)


def chimney():
    start("ChimneyFlute",(-1.90,2.30,0),"Slime")
    mount = empty("Mount_Chimney",(0,0,.835))
    head = empty("Clay chimney",(-.032,.017,0),mount)
    head.rotation_euler = (.10,-.14,-.04)
    piercing_ring("Hollow clay whistle",(0,0,0),
                  [(-.008,.107),(.08,.093),(.159,.108),(.175,.080),(.151,.061),(.005,.065)],
                  ["Terra","Terra","TerraLight","TerraLight","Soot","Soot"],parent=head)
    piercing_ring("Rolled chimney collar",(0,0,0),
                  [(.144,.099),(.157,.123),(.178,.123),(.194,.104),(.192,.071),(.158,.066)],
                  ["Terra","TerraLight","TerraLight","TerraLight","Soot","Soot"],parent=head)
    ellipsoid("Soot seat",(0,0,.025),(.064,.064,.017),"Soot",parent=head)
    empty("VFX_Smoke",(0,0,.198),head)


def furnace():
    start("FurnaceSpatula",(0,2.30,0),"Slime")
    # FBX conversion reflects Blender X when the face is brought to Unity +Z.
    for sign, side in ((1,"Left"),(-1,"Right")):
        mount = empty("Mount_"+side+"Paddle",(sign*.44,-.10,.34))
        outline = [(sign*x,z) for x,z in ((-.08,-.068),(.05,-.092),(.185,-.065),(.29,.016),
                                         (.338,.129),(.306,.212),(.266,.207),(.153,.094),(.020,.023),(-.072,.034))]
        plate("Golden spatula wing",outline,0,.122,"Gold",.030,mount)
        tube("Paddle fold",[(sign*.074,-.065,-.031),(sign*.168,-.071,-.007),
                            (sign*.238,-.065,.051),(sign*.285,-.052,.140)],
             [.014,.024,.022,.012],["GoldLight"]*3,parent=mount)


def ash():
    start("AshInsulator",(1.90,2.30,0),"Slime")
    for sign, side in ((1,"Left"),(-1,"Right")):
        mount = empty("Mount_"+side+"Ash",(sign*.38,-.33,.41))
        outline = [(sign*x,z) for x,z in ((-.106,.084),(-.038,.124),(.073,.073),(.118,-.016),
                                          (.064,-.091),(-.029,-.101),(-.121,-.036))]
        middle = [(x,-.037-.25*sign*x,z) for x,z in outline]
        rear = [(x*.87,y+.103,z*.91) for x,y,z in middle]
        peak = [(x*.58,y-.055,z*.60) for x,y,z in middle]
        loft("Fractured ash plate",[rear,middle,peak],["AshDark","Ash"],("AshDark","AshLight"),False,mount)


def cobalt():
    start("GlassFilm",(3.8,2.30,0),"Slime")
    mount = empty("Mount_Ember",(0,-.37,.20))
    outline = [(-.107,-.066),(-.132,-.01),(-.104,.059),(-.065,.102),(-.071,.145),
               (-.028,.122),(.012,.070),(.055,.102),(.107,.042),(.128,-.014),(.088,-.075),(.008,-.094)]
    plate("Molten flame core",outline,0,.099,"CoreOrange",.025,mount)
    center = [(-.044,-.055),(-.056,-.014),(-.031,.022),(-.012,.066),(.019,.038),
              (.051,-.004),(.040,-.043),(.010,-.066)]
    plate("Golden ember center",center,-.043,.035,"CoreGold",.011,mount)
    ellipsoid("Cooled ember seat",(.012,.015,-.066),(.110,.052,.038),"Char",
              segments=11,rings=5,smooth=False,parent=mount)


def coin_box():
    start("CoinBox",(-3.80,-.05,0),"Slime")
    mount = empty("Mount_Slot",(0,-.37,.57))
    outer = [(-.219,-.042),(-.218,.043),(-.179,.063),(.186,.063),(.224,.040),(.225,-.041),(.190,-.064),(-.196,-.064)]
    plate("Brass coin slot frame",outer,0,.073,"Gold",.022,mount)
    slot = [(-.169,-.020),(-.169,.018),(-.142,.029),(.158,.029),(.170,.017),(.170,-.021),(.146,-.030),(-.150,-.030)]
    plate("Recessed coin opening",slot,-.041,.019,"Soot",.009,mount)
    tube("Slot rim highlight",[(-.164,-.036,.044),(0,-.043,.050),(.173,-.036,.045)],
         [.011,.017,.012],["GoldLight"]*2,parent=mount)


def scale_belly():
    start("ScaleBelly",(-1.90,-.05,0),"Slime")
    mount = empty("Mount_Dial",(0,-.53,.225))
    dial = empty("Tilted balance dial",(.011,0,0),mount)
    dial.rotation_euler.y = -.21
    bezel = [(-.220,-.078),(-.232,.006),(-.207,.071),(-.150,.098),(.153,.098),(.208,.071),
             (.232,.008),(.218,-.074),(.176,-.101),(-.171,-.101)]
    plate("Gauge metal bezel",bezel,0,.079,"GoldShade",.025,dial)
    plate("Ivory dial",[(x*.87,z*.79) for x,z in bezel],-.042,.020,"DialIvory",.007,dial)
    for i in range(7):
        a=.46+i*.364
        ticks = [(.147*math.cos(a),-.055,-.049+.116*math.sin(a)),
                 (.124*math.cos(a),-.055,-.049+.096*math.sin(a))]
        tube("Gauge tick",ticks,[.007,.007],["DialMarks"],n=8,parent=dial)
    arm = empty("Gauge needle pivot",(0,-.061,-.047),dial)
    arm.rotation_euler.y=.46
    plate("Needle",[(-.015,-.022),(-.014,.049),(0,.103),(.015,.053),(.014,-.022)],
          0,.017,"Needle",.004,arm)
    ellipsoid("Center pin",(0,-.011,0),(.019,.012,.019),"Gold",segments=16,rings=9,parent=arm)


def visor():
    start("HeatShieldGlass",(0,-.05,0),"Slime")
    mount = empty("Wearable_Visor",(0,0,0))
    steps = 41
    angles = [math.radians(-111+222*i/(steps-1)) for i in range(steps)]

    def cap(t):
        k = .32
        return math.sqrt(t*(2-t)/(1+k*k/3)) if t <= 1-k else math.sqrt(1-max(0,1+k-t)**3/(6*k*(1+k*k/3)))

    def ring(level, clearance):
        result = []
        for a in angles:
            flank = abs(math.sin(a))**3
            y = level - .26*flank*(1-level)/.39
            radius = .54*cap(y/.26235)*cap((1-y)/.7955)*(1-.03925*y)+clearance
            result.append((math.sin(a)*radius,-.95*math.cos(a)*radius,.91*y))
        return result

    levels = [.61,.67,.74,.82,.89,.945,.980,.992]
    sections = [ring(level,.036) for level in levels] + [ring(level,.018) for level in reversed(levels)]
    verts = [point for section in sections for point in section]
    rows = len(sections)
    faces = []
    colors = []
    for i in range(rows):
        a=i*steps
        b=((i+1)%rows)*steps
        faces.extend((a+j,a+j+1,b+j+1,b+j) for j in range(steps-1))
        colors.extend(["AmberGlass"]*(steps-1))
    faces.extend((tuple(i*steps for i in reversed(range(rows))),tuple((i+1)*steps-1 for i in range(rows))))
    colors.extend(("GoldShade","GoldShade"))
    mesh("Amber shield glass",verts,faces,colors,parent=mount)
    tube("Amber shield lower rail",ring(levels[0],.035),[.022]*steps,["Gold"]*(steps-1),n=10,parent=mount)
    crown = ring(levels[-1],.031)
    tube("Amber shield crown clasp",crown,[.016]*steps,["GoldLight"]*(steps-1),n=9,parent=mount)
    for sign, i in ((-1,3),(1,steps-4)):
        joint = ring(levels[0],.033)[i]
        ellipsoid("Copper shield hinge",joint,(.045,.053,.055),"Copper",segments=20,parent=mount)
        ellipsoid("Amber hinge stud",(joint[0]+sign*.036,joint[1],joint[2]),(.019,.030,.030),"Gold",parent=mount)


def dusk_wick():
    start("SunsetWick",(1.90,-.05,0),"Slime")
    mount = empty("Mount_Wick",(0,0,1.0))
    ellipsoid("Sunset wax seal",(0,0,0),(.087,.080,.029),"Gold",parent=mount)
    tube("Curved candle wick",[(0,0,-.004),(.005,.006,.067),(.020,.012,.130),(.047,.020,.184),(.066,.019,.213)],
         [.036,.028,.025,.021,.019],["Wick","Wick","Wick","Char"],n=13,parent=mount)
    ellipsoid("Wick tip ember",(.067,.019,.224),(.036,.030,.039),"CoreGold",segments=17,rings=10,parent=mount)


def rock_ear():
    start("RockEar",(3.80,-.05,0),"Slime")
    for sign, side in ((1,"Left"),(-1,"Right")):
        mount = empty("Mount_"+side+"Ear",(sign*.40,-.08,.583))
        outline = [(sign*x,z) for x,z in ((-.077,-.099),(.041,-.112),(.162,-.061),(.258,.058),
                                         (.302,.181),(.258,.211),(.120,.168),(.007,.103),(-.081,.053))]
        center_x, center_z = sign*.107,.036
        profile = [[(center_x+(x-center_x)*ratio,y,center_z+(z-center_z)*ratio) for x,z in outline]
                   for y,ratio in ((.086,.77),(.032,1),(-.084,.96),(-.132,.76))]
        loft("Layered rock ear",profile,["AshDark","Ash","AshLight"],("AshDark","Ash"),False,mount)
        inset = [(sign*x,z) for x,z in ((.026,-.027),(.101,.091),(.218,.151),(.246,.123),(.192,.037),(.115,-.044))]
        plate("Pink stone facet",inset,-.131,.031,"StonePink",.006,mount)


def ash_root():
    start("AshRoot",(-1.72,-2.45,0),"Food")
    profile = [(.008,.013,.014),(.046,.041,.034),(.106,.077,.061),(.184,.103,.083),
               (.27,.106,.089),(.345,.092,.083),(.391,.067,.066),(.420,.042,.046)]
    rings = []
    for z,rx,ry in profile:
        center = -.101*(1-z/.42)**1.7
        rings.append([(center+rx*math.cos(i*math.tau/28)*(1+.035*math.sin(5*i*math.tau/28)),
                       ry*math.sin(i*math.tau/28),z) for i in range(28)])
    loft("Slate root skin",rings,["RootSkin"]*(len(rings)-1),("RootKnot","RootFacet"))
    tube("Root amber seam",[(-.104,-.016,.033),(-.075,-.045,.098),(-.028,-.066,.141),
                            (-.037,-.083,.184),(.030,-.094,.231),(.009,-.092,.271),
                            (.035,-.074,.330),(.017,-.054,.380)],
         [.006,.011,.010,.016,.012,.013,.011,.006],["RootStripe"]*7,n=9)
    for i,(x,y,z) in enumerate(((-.089,-.061,.20),(.060,-.035,.272),(-.054,-.032,.355),(-.096,-.026,.116))):
        ellipsoid("Rind knot",(x,y,z),(.023,.014,.012),"RootFacet",segments=14,rings=8)
    for i,(end,lean) in enumerate((((-.149,.002,.544),-.040),((.016,.006,.628),-.027),((.168,.042,.555),.046))):
        x,y,z=end
        tube("Ash root leaf",[(0,0,.403),(x*.29,y*.42,.452),(x*.67,y*.71,z-.018),(x,y,z)],
             [(.012,.013),(.020,.044),(.018,.053),(.005,.006)],["RootLeaf"]*3,n=12)
        tube("Raised leaf vein",[(0,-.016,.419),(x*.37,y*.50-.017,.467),
                                (x*.69,y*.77-.017,z-.02),(x+lean*.05,y-.008,z-.004)],
             [.004,.006,.005,.002],["LeafVein"]*3,n=8)


def quail_meat():
    start("StonebackQuailMeat",(0,-2.45,0),"Food")
    n = 42
    def contour(factor,z):
        return [(factor*.267*math.cos(a)*(1+.085*math.sin(3*a)),
                 factor*.203*math.sin(a)*(1+.10*math.cos(3*a)),z+.012*math.cos(a*2))
                for a in [i*math.tau/n for i in range(n)]]

    loft("Boneless quail cut",[contour(scale,z) for scale,z in ((.67,.026),(.89,.055),(1,.098),(1,.150),(.917,.193),(.70,.205))],
         ["FleshShade","FleshShade","Flesh","Fat","Flesh"],("FleshShade","Flesh"))
    outline = [(-.228,.008),(-.229,.105),(-.163,.151),(-.060,.187),(.058,.172),
               (.097,.119),(.062,.062),(-.027,.035),(-.082,.052),(-.157,-.004)]
    skin = [[(x*scale,y*scale,z+abs(x)*.04) for x,y in outline] for scale,z in ((.97,.169),(1.01,.195),(.93,.220))]
    loft("Stoneback skin cap",skin,["QuailSkin","QuailSkin"],("FleshShade","QuailSkin"))
    facets = [((-.133,.091),.055,.043,.235),((-.061,.137),.053,.034,.235),
              ((.019,.115),.046,.027,.233),((-.192,.062),.036,.030,.233)]
    for (x,y),rx,ry,z in facets:
        ellipsoid("Stone marking",(x,y,z-.007), (rx,ry,.018),"SkinFacet",segments=7,rings=4,smooth=False)
    for line in [[(-.123,-.071,.210),(-.060,-.064,.216),(.005,-.088,.216),(.093,-.082,.208)],
                 [(-.038,-.113,.211),(.019,-.139,.207),(.091,-.127,.208),(.153,-.091,.210)]]:
        tube("Marbling",line,[.005,.012,.010,.004],["Fat"]*3,n=9)


def embercap():
    start("EmbercapMushroom",(1.72,-2.45,0),"Food")
    locations = [(-.162,.031,.255,.139),(.139,.067,.312,.152),(.014,-.058,.365,.190)]
    for index,(x,y,z,r) in enumerate(locations):
        tube(f"Ash stem {index+1}",[(x*.78,y*.75,.015),(x*.86,y*.88,z*.30),
                                    (x,y,z*.67),(x+.004,y,z-.016)],
             [.037,.056,.048,.047],["StemShade","Stem","Stem"],n=19)
        lathe(f"Ember cap {index+1}",(x,y,z),
                    [(-.045,r*.23,r*.205),(-.033,r*.72,r*.61),(-.020,r*.96,r*.82),
                     (.013,r,r*.866),(.066,r*.88,r*.76),(.110,r*.60,r*.57),
                     (.127,r*.37,r*.34),(.136,r*.07,r*.06)],
              ["Gills","Gills","MushroomRim","MushroomShade","MushroomTop","MushroomTop","MushroomTop"],n=40)
        for i,(dx,dy,dz,size) in enumerate(((-.43,-.1,.117,.021),(.29,-.40,.103,.018),(.26,.29,.113,.016),
                                            (-.12,.29,.127,.014),(-.32,-.40,.095,.012),(.02,-.26,.128,.017))):
            ellipsoid(f"Golden cap spot {i+1}",(x+dx*r,y+dy*r,z+dz),
                      (size*(.8+index*.1),size*.80,.009),"MushroomSpot",segments=14,rings=7)
        for j in range(10):
            a = math.tau*j/10
            tube("Mushroom gill",[(x+r*math.cos(a)*.34,y+r*math.sin(a)*.28,z-.044),
                                (x+r*math.cos(a)*.60,y+r*math.sin(a)*.51,z-.039),
                                (x+r*math.cos(a)*.82,y+r*math.sin(a)*.70,z-.028)],
                 [.003,.004,.002],["StemShade"]*2,n=6)


def gallery():
    studio = bpy.data.collections.new("Preview lighting and camera")
    scene.collection.children.link(studio)
    plane = bpy.data.meshes.new("Gallery backdrop")
    plane.from_pydata([(-200,-200,-.018),(200,-200,-.018),(200,200,-.018),(-200,200,-.018)],[],
                      [(0,1,2,3)])
    backdrop = bpy.data.objects.new("Gallery backdrop",plane)
    studio.objects.link(backdrop)
    mat("PreviewGround","EFE0D4",.80)
    backdrop.data.materials.append(materials["PreviewGround"])
    world = bpy.data.worlds.new("Warm studio")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.48,.53,.63,1)
    world.node_tree.nodes["Background"].inputs[1].default_value = .34
    scene.world = world

    def area(name, at, target, power, size, color):
        data = bpy.data.lights.new(name,"AREA")
        data.energy, data.shape, data.size, data.color = power,"DISK",size,color
        obj = bpy.data.objects.new(name,data)
        studio.objects.link(obj)
        obj.location = at
        obj.rotation_euler = (Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()

    area("Warm key",(-4,-5,8),(0,0,.3),1140,6.0,(1,.88,.80))
    area("Cool fill",(4,-1,6),(0,0,.3),660,5,(.74,.84,1))
    area("Pale rim",(-1,5,7),(0,0,.3),1080,6.0,(1,.82,.69))
    cam = bpy.data.objects.new("Canyon wildlife gallery",bpy.data.cameras.new("Canyon wildlife gallery"))
    studio.objects.link(cam)
    cam.location = (0,-14,12)
    target = Vector((0,.10,.36))
    cam.rotation_euler = (target-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 10.6
    scene.camera = cam
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.resolution_x = 1400
    scene.render.resolution_y = 840
    scene.render.resolution_percentage = 100
    for screen in bpy.data.screens:
        for area_view in screen.areas:
            if area_view.type == "VIEW_3D":
                view = area_view.spaces.active.region_3d
                view.view_location = target
                view.view_distance = 12
                view.view_rotation = cam.rotation_euler.to_quaternion()
                view.view_perspective = "ORTHO"


def export(model, group, category, position):
    model.location = (0,0,0)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    if category == "Food":
        # FoodItem sizes its colliders from the first renderer; bake the whole food into that mesh.
        for source in tuple(group.objects):
            if source.type != "MESH":
                continue
            copy = source.copy()
            copy.data = source.data.copy()
            group.objects.link(copy)
            copy.select_set(True)
            bpy.context.view_layer.objects.active = copy
        bpy.ops.object.join()
        merged = bpy.context.view_layer.objects.active
        merged.name = model.name + "_Mesh"
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    else:
        for obj in group.objects:
            obj.select_set(True)
    model.select_set(True)
    bpy.context.view_layer.objects.active = model
    bpy.ops.export_scene.fbx(filepath=str(GAME/(model.name+".fbx")),use_selection=True,
                             axis_forward="-Z",axis_up="Y",apply_scale_options="FBX_SCALE_UNITS",
                             bake_anim=False,add_leaf_bones=False,object_types={"MESH","EMPTY"},mesh_smooth_type="FACE")
    if category == "Food":
        bpy.data.objects.remove(merged,do_unlink=True)
    model.location = position


arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
food_export_only = "--food-only" in arguments
if food_export_only:
    arguments.remove("--food-only")

for create in (molten,chimney,furnace,ash,cobalt,coin_box,scale_belly,visor,dusk_wick,rock_ear,
               ash_root,quail_meat,embercap):
    create()
for model, group, category, position in roots:
    if not food_export_only or category == "Food":
        export(model,group,category,position)

def material_names(category):
    return {slot.material.name for _, group, kind, _ in roots if category == kind
            for obj in group.objects if obj.type == 'MESH' for slot in obj.material_slots}


food_only = material_names("Food") - material_names("Slime")
manifest = {
    "colors": [dict(style, foodOnly=style["name"] in food_only) for style in palette.values()],
    "models": [{"name": model.name, "food":category=="Food"} for model,_,category,_ in roots],
}
(GAME/"Emberglass Wildlife Palette.json").write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")
gallery()
bpy.ops.object.select_all(action="DESELECT")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/"EmberglassWildlife.blend"))
if arguments:
    scene.render.filepath = arguments[0]
    bpy.ops.render.render(write_still=True)
