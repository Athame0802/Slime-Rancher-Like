"""Model the Echolime Cavern, verify the routes, and export the Blender and FBX assets."""

from collections import Counter
from dataclasses import dataclass
import json
import math
from pathlib import Path
import random
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


SOURCE = Path(__file__).resolve().parent
ART = SOURCE.parents[1] / 'Assets/00.Main/02.Art/Models/EcholimeCavern'
ART.mkdir(parents=True, exist_ok=True)
RNG = random.Random(97226)
COLORS = {
    'Slate': ('444957', .86), 'SlatePale': ('636575', .81), 'Shale': ('4C5264', .92),
    'Chalk': ('C8BAA9', .83), 'Cream': ('E7D6BC', .78), 'Flint': ('8F818C', .85),
    'Lilac': ('A27EA9', .79), 'PaleLilac': ('C5ACC4', .72), 'Rim': ('E4CEAE', .58),
    'WetStone': ('4D626F', .53), 'Turquoise': ('60A8AC', .45), 'Pool': ('327E91', .28),
    'ChalkFloor': ('AA9D9A', .85), 'LowerFloor': ('6E6C78', .89), 'CaveFloor': ('938591', .83),
    'PurpleCrystal': ('927BD4', .31), 'PurpleTip': ('D6B9FF', .27), 'BlueCrystal': ('79CDD8', .31),
    'IvoryCrystal': ('F6DFC3', .25), 'IvoryTip': ('FFF3D8', .26), 'AmberCrystal': ('E6A75D', .36),
    'AmberTip': ('FFE39D', .33), 'Iron': ('554C5B', .53), 'Rust': ('A56850', .77),
    'Wood': ('8D685B', .83), 'WoodEdge': ('C99C79', .69), 'Moss': ('749484', .79),
    'MossLight': ('ADC39C', .74), 'Soil': ('665367', .86),
}
LUMINOUS = {'PurpleTip': .19, 'BlueCrystal': .14, 'IvoryTip': .22, 'AmberTip': .26}
LIMESTONE = ('Slate', 'Flint', 'Chalk', 'Cream', 'PaleLilac', 'SlatePale')
DEEP_STONE = ('Slate', 'WetStone', 'SlatePale', 'Flint', 'Chalk', 'Shale')
WHITE_VEIN = ('Flint', 'Chalk', 'PaleLilac', 'Cream', 'Rim', 'Chalk')

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Echolime Cavern'
scene.unit_settings.system = 'METRIC'
scene.world = bpy.data.worlds.new('Cavern ambient')
scene.world.color = (.14, .11, .15)


def collection(name):
    result = bpy.data.collections.new(name)
    scene.collection.children.link(result)
    return result


floors = collection('01 Walkable terrain')
walls = collection('02 Solid rock walls')
roofs = collection('03 Closed cave roofs')
habitats = collection('04 Habitat geology and foliage')
details = collection('05 Mine props and resonance fixtures')
anchors = collection('06 Gameplay and export markers')
light_rig = collection('07 Interior lighting and cameras')
overview_lights = collection('08 Cutaway lighting only')

root = bpy.data.objects.new('EcholimeCavern', None)
anchors.objects.link(root)
root['scale'] = '1 Blender unit = 1 metre'
root['entry'] = 'D1 entrance faces south. The export origin is centered in the cave footprint.'
root['geometry'] = 'Terrain_* meshes, including ceilings and cliff faces, are closed collision solids.'
terrain = []
portal_heads = {}
PORTAL_JAMB_DEPTH = .62
TUNNEL_CAP_INSET = .48


def linear_rgb(hex_color):
    encoded = [int(hex_color[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in encoded)


def material(key, color, roughness):
    result = bpy.data.materials.new('Echolime_' + key)
    rgb = linear_rgb(color)
    result.diffuse_color = (*rgb, 1)
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    surface = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
    surface.inputs['Base Color'].default_value = (*rgb, 1)
    surface.inputs['Roughness'].default_value = roughness
    if key in LUMINOUS:
        surface.inputs['Emission Color'].default_value = (*rgb, 1)
        surface.inputs['Emission Strength'].default_value = LUMINOUS[key]
    if roughness >= .78 and key not in ('Moss', 'MossLight', 'Wood'):
        grain = nodes.new('ShaderNodeTexNoise')
        coord = nodes.new('ShaderNodeTexCoord')
        grain.inputs['Scale'].default_value = 4.1
        grain.inputs['Detail'].default_value = 2.7
        links.new(coord.outputs['Object'], grain.inputs['Vector'])
        hues = nodes.new('ShaderNodeValToRGB')
        hues.color_ramp.elements[0].position = .24
        hues.color_ramp.elements[0].color = (*(v * .78 for v in rgb), 1)
        hues.color_ramp.elements[1].position = .83
        hues.color_ramp.elements[1].color = (*(min(1, v * 1.09) for v in rgb), 1)
        links.new(grain.outputs['Fac'], hues.inputs['Fac'])
        links.new(hues.outputs['Color'], surface.inputs['Base Color'])
    return result


materials = {key: material(key, *style) for key, style in COLORS.items()}


def marker(name, point, **properties):
    obj = bpy.data.objects.new(name, None)
    anchors.objects.link(obj)
    obj.parent = root
    obj.location = point
    obj.empty_display_type = 'CIRCLE'
    obj.empty_display_size = .28
    for key, value in properties.items():
        obj[key] = value
    return obj


def mesh(name, points, faces, colors, group, solid=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], faces)
    slots = list(dict.fromkeys(colors))
    for key in slots:
        data.materials.append(materials[key])
    for polygon, key in zip(data.polygons, colors, strict=True):
        polygon.material_index = slots.index(key)
    bm = bmesh.new()
    bm.from_mesh(data)
    if solid:
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    assert all(face.calc_area() > .0000001 for face in bm.faces), name
    if solid:
        assert all(edge.is_manifold and edge.is_contiguous for edge in bm.edges), name
        assert bm.calc_volume(signed=True) > .000001, name
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    group.objects.link(obj)
    obj.parent = root
    if name.startswith('Terrain_'):
        terrain.append(obj)
    return obj


def mesh_bvh(objects):
    vertices = []
    faces = []
    owners = []
    for obj in objects:
        offset = len(vertices)
        vertices.extend(v.co.copy() for v in obj.data.vertices)
        faces.extend(tuple(offset+i for i in polygon.vertices) for polygon in obj.data.polygons)
        owners.extend([obj.name]*len(obj.data.polygons))
    return BVHTree.FromPolygons(vertices, faces, all_triangles=True), owners


def loft(name, sections, skin, caps, group):
    count = len(sections[0])
    points = [vertex for section in sections for vertex in section]
    faces = [tuple(reversed(range(count)))]
    colors = [caps[0]]
    for ring in range(len(sections) - 1):
        bands = skin if isinstance(skin[0], str) else skin[ring]
        for i in range(count):
            j = (i + 1) % count
            k = ring * count
            faces.append((k + i, k + j, k + j + count, k + i + count))
            colors.append(bands[i])
    faces.append(tuple(range(len(points) - count, len(points))))
    colors.append(caps[1])
    return mesh(name, points, faces, colors, group)


def outline(x0, x1, y0, y1, chamfer):
    c = chamfer
    return [(x0+c, y0), (x1-c, y0), (x1, y0+c), (x1, y1-c),
            (x1-c, y1), (x0+c, y1), (x0, y1-c), (x0, y0+c)]


def slab(name, points, bottom, top, floor_color, sides, group=floors):
    # A small lower bevel gives visible ledges a layered edge without creating an intermediate foothold.
    center = sum((Vector(p) for p in points), Vector((0, 0))) / len(points)
    def ring(level, scale):
        return [(*center.lerp(Vector(p), scale), level) for p in points]
    sections = [ring(bottom, .985), ring(bottom + (top - bottom) * .25, .995), ring(top, 1)]
    bands = [tuple(sides[i % len(sides)] for i in range(len(points))),
             tuple(sides[(i + 1) % len(sides)] for i in range(len(points)))]
    return loft(name, sections, bands, (sides[0], floor_color), group)


@dataclass(frozen=True)
class Portal:
    side: int
    center: float
    width: float
    clearance: float = 3.6


def portal_key(point):
    return round(point.x, 4), round(point.y, 4)


def wall_profile(point, outward, bottom, top, thickness, irregularity):
    span = top - bottom
    bulge = irregularity
    inclination = .083 * span * bulge * math.sin(point.x*.61 + point.y*.82)
    inner = ((0, -.14), (-.28*bulge, span*.19 + inclination*.46), (.34*bulge, span*.35 + inclination*.91),
             (-.34*bulge, span*.57 + inclination), (-.49*bulge, span*.78 + inclination*.69),
             (-.16*bulge, span*.95 + inclination*.33), (0, span))
    section = [(*(point + outward * amount), bottom + height) for amount, height in inner]
    section.extend(((*(point + outward * thickness), top), (*(point + outward * thickness), bottom-.14)))
    return section


def wall_strip(name, a, b, outward, bottom, top, tones, irregularity=1.0, jambs=(False, False)):
    length = (b - a).length
    cuts = max(1, round(length / 2.5))
    sections = []
    bands = []
    for i in range(cuts + 1):
        cut = a.lerp(b, i / cuts)
        variation = 0 if i in (0, cuts) else RNG.uniform(.55, 1.3) * irregularity
        # Bevel the back of each jamb so it clears the connecting tunnel at a bend.
        at_jamb = (i == 0 and jambs[0]) or (i == cuts and jambs[1])
        thickness = PORTAL_JAMB_DEPTH if at_jamb else 1.6
        sections.append(wall_profile(cut, outward, bottom, top, thickness, variation))
        if i == cuts:
            continue
        layers = list(tones)
        if i % 4 == 2:
            layers[1] = 'WetStone' if tones == DEEP_STONE else 'Lilac'
        bands.append(layers + [tones[-1], tones[0], tones[0]])
    return loft('Terrain_Wall_' + name, sections, bands, (tones[0], tones[0]), walls)


def chamber_vault(name, rim, center, springline):
    points = []
    for ratio, lift in ((1.0,-.06),(.73,.54),(.37,1.05)):
        for i, boundary in enumerate(rim):
            edge = center.lerp(Vector(boundary),ratio)
            uneven = 0 if ratio==1 else math.sin(i*1.9) * .23
            points.append((*edge,springline + lift + uneven))
    count = len(rim)
    points.append((center.x+.21,center.y-.32,springline+1.21))
    lower_count = len(points)
    points += [(x,y,z+1.07) for x,y,z in points[:]]
    faces, colors = [], []
    for r in range(2):
        for i in range(count):
            a,b = r*count+i, r*count+(i+1)%count
            faces.append((a,b,b+count,a+count))
            colors.append(('Shale','Slate','SlatePale','Flint')[(2*r + i)%4])
    for i in range(count):
        faces.append((2*count+i, 2*count+(i+1)%count, lower_count-1))
        colors.append('Slate' if i%2==0 else 'SlatePale')
    faces += [tuple(i+lower_count for i in face) for face in faces[:]]
    colors += ['Shale'] * len(colors)
    for i in range(count):
        j = (i+1)%count
        faces.append((i,j,j+lower_count,i+lower_count))
        colors.append('Shale')
    return mesh('Terrain_Roof_' + name, points, faces, colors, roofs)


def room(name, bounds, floor, ceiling, tone, strata, portals):
    x0, x1, y0, y1 = bounds
    rim = outline(x0, x1, y0, y1, 1.75)
    slab('Terrain_Floor_' + name, rim, floor - 1.05, floor, tone, strata[:3])
    roof_points = [(x + (x - (x0+x1)*.5) * .045, y + (y - (y0+y1)*.5) * .052) for x, y in rim]
    chamber_vault(name, roof_points, Vector(((x0+x1)*.5,(y0+y1)*.5)), ceiling)
    for side, pa in enumerate(rim):
        start, end = Vector(pa), Vector(rim[(side+1) % len(rim)])
        outward = Vector((end.y - start.y, start.x - end.x)).normalized()
        side_portals = [portal for portal in portals if portal.side == side]
        axis = 0 if side in (0, 4) else 1
        spans = []
        for portal in side_portals:
            center = (portal.center - start[axis]) / (end[axis] - start[axis])
            extent = portal.width / (end - start).length
            spans.append((center-extent, center+extent, portal.clearance))
            portal_heads[portal_key(start.lerp(end, center))] = floor + portal.clearance
        cursor = 0.0
        for i, (low, high, clearance) in enumerate(sorted(spans)):
            assert cursor < low < high < 1, (name, side, spans)
            wall_strip(f'{name}_{side}_{i}', start.lerp(end, cursor), start.lerp(end, low), outward,
                       floor, ceiling, strata, jambs=(i > 0, True))
            wall_strip(f'{name}_Lintel_{side}_{i}', start.lerp(end, low), start.lerp(end, high), outward,
                       floor + clearance + .14, ceiling, strata, .28)
            cursor = high
        wall_strip(f'{name}_{side}_End', start.lerp(end, cursor), end, outward,
                   floor, ceiling, strata, jambs=(bool(spans), False))


def stations(points, spacing=1.4):
    """Sample straight legs with shared mitered cross sections at the bends."""
    controls = [Vector(p) for p in points]
    directions = [(b-a).xy.normalized() for a, b in zip(controls, controls[1:])]
    normals = [Vector((-d.y, d.x)) for d in directions]
    # The miter projects to unit width on both legs. Rotating a fixed-width
    # section through a tight inside bend folds the wall and roof over themselves.
    miters = [normals[0]]
    miters.extend((a+b)/(1+a.dot(b)) for a,b in zip(normals,normals[1:]))
    miters.append(normals[-1])
    result = [(controls[0], miters[0])]

    def add(point, leg):
        start = controls[leg]
        delta = controls[leg+1] - start
        t = (point-start).dot(delta) / delta.length_squared
        result.append((point, miters[leg].lerp(miters[leg+1], t)))

    def line_to(point, leg):
        previous = result[-1][0]
        steps = max(1, math.ceil((point - previous).length / spacing))
        for i in range(1, steps+1):
            add(previous.lerp(point, i/steps), leg)

    for leg, (a, b, c) in enumerate(zip(controls[:-2], controls[1:-1], controls[2:])):
        cut = min((b-a).length*.35, (c-b).length*.35, 1.85)
        before, after = b+(a-b).normalized()*cut, b+(c-b).normalized()*cut
        line_to(before, leg)
        add(before.lerp(b, .5), leg)
        add(b, leg)
        add(b.lerp(after, .5), leg+1)
        add(after, leg+1)
    line_to(controls[-1], len(controls)-2)
    return result


def recess_tunnel_caps(track, shells):
    for endpoint, neighbor in ((0,1),(-1,-2)):
        origin = track[endpoint][0].xy
        if portal_key(origin) not in portal_heads:
            continue
        outward = (track[neighbor][0].xy-origin).normalized()
        # Recess the caps and compress the nearby shell along the portal axis.
        # Moving only the cap can pass the next wall section on a tight bend.
        blend_depth = 1.0
        for sections in shells:
            for i, section in enumerate(sections):
                recessed = []
                for x,y,z in section:
                    point = Vector((x,y))
                    depth = (point-origin).dot(outward)
                    remaining = max(0, 1-depth/blend_depth)
                    recessed.append((*(point+outward*TUNNEL_CAP_INSET*remaining), z))
                sections[i] = recessed


def tunnel(name, points, width, top, tone, strata):
    track = stations(points)
    bases, sides, lids = [], [[], []], []
    data = []
    for i, (position, lateral) in enumerate(track):
        p = position.xy
        height = position.z
        endpoint = min(i, len(track)-1-i)
        irregular = RNG.uniform(.45, 1.15) * min(1, endpoint * .5, width / 2.2)
        flare = math.sin(i*.86) * .13 * min(1, endpoint)
        span = width + flare
        data.append((position, lateral, span))
        left, right = p + lateral * span, p - lateral * span
        bases.append([(*left, height-.83), (*right, height-.83), (*right, height), (*left, height)])
        high = height + top
        wall_top, roof_edge, roof_ridge = high, high-.035, high+.32
        if endpoint == 0 and (head := portal_heads.get(portal_key(p))) is not None:
            # Keep the reveal slightly wider than the tunnel and the tunnel
            # ceiling above the lintel where their surfaces overlap.
            span -= .018
            left, right = p + lateral * span, p - lateral * span
            high = head
            wall_top, roof_edge, roof_ridge = head+.06, head+.02, head+.04
        for j, sign in enumerate((1, -1)):
            sides[j].append(wall_profile(p+sign*lateral*span, sign*lateral, height, wall_top, 1.23, irregular))
        lids.append([(*(left+lateral*.17), roof_edge), (*p, roof_ridge), (*(right-lateral*.17), roof_edge),
                     (*(right-lateral*.17), high+1.03), (*(left+lateral*.17), high+1.03)])
    recess_tunnel_caps(track, [*sides, lids])
    # Overlap each portal floor slightly below room grade, so the join has neither a falling gap nor coplanar faces.
    for endpoint, neighbor in ((0,1),(-1,-2)):
        direction = (track[endpoint][0]-track[neighbor][0]).xy.normalized()*.17
        end_section = [(x,y,z-.012) for x,y,z in bases[endpoint]]
        lip = [(x+direction.x,y+direction.y,z-.018) for x,y,z in end_section]
        bases[endpoint] = end_section
        if endpoint == 0:
            start_lip = lip
        else:
            end_lip = lip
    loft('Terrain_Path_' + name, [start_lip,*bases,end_lip], ('Slate', 'Flint', tone, 'SlatePale'), (tone, tone), floors)
    for index, band in enumerate(sides):
        layer_bands = [tuple('Lilac' if j%6==3 and k==2 else tone for k, tone in enumerate(strata))
                       + (strata[-1], strata[0], strata[0]) for j in range(len(track) - 1)]
        loft(f'Terrain_TunnelWall_{name}_{index}', band, layer_bands, (strata[0], strata[0]), walls)
    loft('Terrain_TunnelRoof_' + name, lids, ('SlatePale', 'Slate', 'Shale', 'Shale', 'Shale'), ('Slate', 'Slate'), roofs)
    return data


def block(name, at, size, angle, key, group=details):
    center = Vector(at)
    right = Vector((math.cos(angle), math.sin(angle))) * (size[0]*.5)
    forward = Vector((-math.sin(angle), math.cos(angle))) * (size[1]*.5)
    points = [tuple(center.xy + off) for off in (-right-forward, right-forward, right+forward, -right+forward)]
    return slab(name, points, center.z-size[2]*.5, center.z+size[2]*.5, key, (key,), group)


def crystal(name, p, r, h, primary, tip, lean=(.1, .1), group=habitats):
    point = Vector(p)
    slant = Vector((*lean, 0.0))
    angle = RNG.randrange(7) * .27
    radial = [Vector((math.cos(angle+i*math.tau/6), math.sin(angle+i*math.tau/6), 0)) for i in range(6)]
    sections = [[point+radial[i]*r*.79 for i in range(6)],
                [point+slant*.22 + radial[i]*r for i in range(6)],
                [point+slant*.76 + radial[i]*r*.85 for i in range(6)]]
    for section, offset in zip(sections, (0, h*.16, h*.70)):
        for v in section:
            v.z += offset
    vertices = [v for section in sections for v in section]
    vertices.append(point+slant+Vector((0, 0, h)))
    faces, colors = [(5,4,3,2,1,0)], [primary]
    for row in range(2):
        for j in range(6):
            a, b = row*6+j, row*6+(j+1)%6
            faces.append((a,b,b+6,a+6))
            colors.append(primary if j%3 else tip)
    for i in range(6):
        faces.append((12+i,12+(i+1)%6,18))
        colors.append(tip if i%3 else primary)
    return mesh(name, vertices, faces, colors, group)


def cluster(name, point, scale, primary, tip):
    x, y, z = point
    for i, (dx, dy, r, h) in enumerate(((0,0,.36,1.58),(.43,-.22,.24,.87),(-.29,.25,.24,1.13),
                                       (-.44,-.22,.18,.56),(.18,.34,.18,.65))):
        crystal(name+f'_{i+1}', (x+dx*scale,y+dy*scale,z-.035), r*scale, h*scale, primary, tip,
                ((dx + .16)*scale, (dy + .045)*scale))


def rock(name, point, radius, height, colors, hanging=False):
    x, y, z = point
    turn = RNG.uniform(-1, 1)
    ring = [(math.cos(i * math.tau / 7 + turn)*RNG.uniform(.83, 1.14),
             math.sin(i * math.tau / 7 + turn)*RNG.uniform(.83, 1.14)) for i in range(7)]
    vertical = -1 if hanging else 1
    sections = []
    for level, scale in ((0,.74),(.18,1),(.54,.83),(.83,.47),(1,.11)):
        sections.append([(x+radius*(u*scale+.13*level),y+radius*(v*scale-.11*level),
                          z+vertical*height*(level + (.045*u if 0<level<1 else 0))) for u,v in ring])
    tone_bands = [tuple(colors[(j//2 + row) % len(colors)] for j in range(7)) for row in range(4)]
    return loft(name, sections, tone_bands, (colors[0], colors[-1]), roofs if hanging else habitats)


def natural_arch(name, x, y, ground, half_width, lintel, colors):
    sections = []
    for i in range(11):
        theta = i*math.pi/10
        inward = Vector((math.cos(theta),0,math.sin(theta)))
        center = Vector((x+half_width*inward.x,y,ground+lintel+.46*inward.z))
        profile = ((-.18,-.31),(.09,-.44),(.42,-.28),(.68,.03),(.61,.29),(.10,.36),(-.19,.25))
        sections.append([center+offset*inward+Vector((0,depth,0)) for offset,depth in profile])
    bands = [tuple(colors[(i//2+j//2)%len(colors)] for j in range(7)) for i in range(10)]
    loft(name,sections,bands,(colors[0],colors[-1]),details)


def dot_inlay(name, center, radius, key):
    x, y, z = center
    return slab(name, [(x+radius*math.cos(i*math.tau/9), y+radius*math.sin(i*math.tau/9)) for i in range(9)],
                z-.025, z+.029, key, (key,), details)


def population(code, point, footprint, food_points, encounter='wild'):
    marker('Habitat_'+code, point, half_width=footprint[0], half_depth=footprint[1],
           height_range=.36, encounter=encounter)
    for index, (food, location) in enumerate(food_points, 1):
        marker(f'Food_{code}_{index}_{food}', location, regrow_seconds=90)


D1 = (Portal(6, -25, 2.3), Portal(2, -24, 2.2), Portal(0, 0, 2.4), Portal(4, .5, 1.35, 2.94))
D2 = (Portal(0, 26, 2.2), Portal(4, 26, 2.2))
D3 = (Portal(0, -26, 2.3), Portal(4, -26, 2.3))
D4 = (Portal(6, 18, 2.3), Portal(2, 19.7, 2.2), Portal(2, 25.05, 1.14, 2.70), Portal(4, 6, 1.65))
D5 = (Portal(6, 35, 1.65), Portal(2, 35, 1.62, 3.35))
vault_portals = (Portal(6, 35, 1.62, 3.35), Portal(0, 34, 1.14, 2.70))
room('D1_Railhead', (-9,9,-33,-19), 0, 4.8, 'CaveFloor', LIMESTONE, D1)
room('D1_CompassNook', (-11,-3,-17,-8), .42, 3.7, 'ChalkFloor', LIMESTONE, (Portal(2,-13.4,1.35,2.75),))
room('D2_ChalkGallery', (17,35,-7,10), 2.55, 7.95, 'ChalkFloor', LIMESTONE, D2)
room('D3_CartHall', (-35,-17,-9,10), -2.65, 2.05, 'LowerFloor', DEEP_STONE, D3)
room('D4_ResonanceChamber', (-14,14,11,28), -.4, 7.35, 'CaveFloor', LIMESTONE, D4)
room('D5_Antechamber', (12,25,29,40), .05, 5.65, 'ChalkFloor', WHITE_VEIN, D5)
room('D5_WhiteVeinVault', (29,40,29,40), .05, 6.15, 'ChalkFloor', WHITE_VEIN, vault_portals)

entry = tunnel('Abandoned_Haulway', [(0,-36,0),(0,-33,0)], 2.4, 3.6, 'LowerFloor', LIMESTONE)
upper_in = tunnel('Upper_Ascent', [(9,-24,0),(13,-24,.28),(18,-22,.9),(23,-19,1.64),(26,-14,2.26),(26,-7,2.55)],
                   2.2, 3.6, 'ChalkFloor', LIMESTONE)
lower_in = tunnel('Lower_CartDescent', [(-9,-25,0),(-13,-25,-.24),(-18,-27,-.98),(-23,-28,-1.80),
                   (-27,-24,-2.58),(-26,-18,-2.65),(-26,-9,-2.65)], 2.3, 3.6, 'LowerFloor', DEEP_STONE)
upper_out = tunnel('Upper_ReturnStair', [(26,10,2.55),(26,14,2.52),(24,17.8,1.89),(21,19.7,.91),
                   (18,19.7,-.02),(14,19.7,-.4)], 2.2, 3.6, 'ChalkFloor', LIMESTONE)
lower_out = tunnel('Lower_ShelterReturn', [(-26,10,-2.65),(-26,13,-2.43),(-24,16,-1.86),
                   (-21,18,-1.1),(-17,18,-.54),(-14,18,-.4)], 2.3, 3.6, 'LowerFloor', DEEP_STONE)
compass = tunnel('Compass_Dogleg', [(.5,-19,0),(.5,-17.2,.35),(.45,-16.15,.42),(-.15,-14.6,.42),
                 (-1.65,-13.4,.42),(-3,-13.4,.42)],
                 1.35, 2.75, 'CaveFloor', LIMESTONE)
door_approach = tunnel('Resonant_Door_Dogleg', [(6,28,-.4),(6,31,-.26),(8,35,.05),(12,35,.05)],
                       1.65, 3.6, 'ChalkFloor', WHITE_VEIN)
door_sill = tunnel('WhiteVein_DoorSill', [(25,35,.05),(29,35,.05)], 1.62, 3.35, 'ChalkFloor', WHITE_VEIN)
vault_return = tunnel('Vault_BackWay', [(34,29,.05),(34,26,.05),(31.4,24.0,.3),(27.5,23.5,.52),
                      (23,25.05,.32),(18,25.05,.24),(14,25.05,-.4)], 1.14, 2.70, 'ChalkFloor', WHITE_VEIN)

# Roof-high spurs extend from the junction walls. The open ends leave room for a deliberate turn.
slab('Terrain_Baffle_D1_Railhead', [(2.45,-19.09),(1.76,-22.2),(1.81,-24.75),(2.29,-26.52),
     (3.12,-27.20),(3.86,-26.85),(4.5,-23.46),(4.37,-19.09)], -.25, 4.88, 'Slate', LIMESTONE, walls)
slab('Terrain_Baffle_D1_CompassNook', [(-3.68,-19.08),(-3.81,-21.6),(-3.5,-23.85),(-2.89,-25.15),
     (-2.34,-24.68),(-1.87,-22.84),(-1.97,-19.08)], -.25, 4.87, 'Slate', LIMESTONE, walls)
slab('Terrain_Baffle_D4_Chamber', [(-1.6,10.94),(1.14,10.94),(1.03,16.75),(.48,20.2),
     (-.25,22.2),(-1.03,22.06),(-1.58,19.48),(-2.03,14.8)], -.68, 7.39, 'Slate', LIMESTONE, walls)
slab('Terrain_Baffle_D4_EastSpur', [(14.12,21.95),(14.12,23.48),(11.18,23.63),(8.35,23.94),
     (6.85,23.39),(6.23,22.89),(6.65,22.36),(9.09,21.98)], -.64, 7.39, 'Slate', LIMESTONE, walls)

# Isolated habitat terraces. The two steep shelf fronts keep their full height above the approach.
slab('Terrain_Cliff_D4_HammerShelf', [(-11.4,23),(-3.05,23),(-2.3,23.62),(-2.3,27.94),
     (-12.48,27.94),(-12.48,24.0)], -.69, 1.72, 'Chalk', ('Slate','Flint','Chalk'))
slab('Terrain_Cliff_D2_AboveChalk', outline(29.2,34.85,-.7,5.3,.72), 2.19, 4.65, 'Cream', ('Flint','Chalk','PaleLilac'))
slab('Terrain_Shelter_D3_SideBench', outline(-33,-27,3.25,8.5,.82), -2.91, -2.29, 'SlatePale', DEEP_STONE[:3])
slab('Terrain_WhiteVein_Pedestal', outline(33,38.2,33.2,37.6,.77), -.17, .49, 'Cream', WHITE_VEIN[:3])
block('Terrain_Compass_FirstStep', (.48,-17.65,.32), (1.20,1.28,.18), .1,'Flint',floors)
block('Terrain_Compass_SecondStep', (.10,-14.87,.46), (1.18,1.10,.19), -.32,'Chalk',floors)

population('D1_Railhead', (-4,-28.45,0), (2.5,2.5), [
    ('WhiteVeinMushroom',(-6.35,-30.6,0)),('WhiteVeinMushroom',(-6.2,-27.55,0)),('WhiteVeinMushroom',(-2.05,-30.1,0))])
population('D2_PurpleGallery', (22,.65,2.55), (3.05,5.0), [
    ('EchoBerry',(19.2,-2.75,2.55)),('EchoBerry',(19.6,3.2,2.55)),('WhiteVeinMushroom',(24.7,4.65,2.55))])
population('D3_ShelterBench', (-30.45,5.7,-2.29), (2.05,1.8), [
    ('GlassLoach',(-30.8,3.64,-2.29)),('GlassLoach',(-31.8,4.2,-2.29)),('WhiteVeinMushroom',(-32.3,6.65,-2.29))])
population('D4_CentralChamber', (7.4,16,-.4), (3.75,3.15), [
    ('WhiteVeinMushroom',(8.4,13.55,-.4)),('WhiteVeinMushroom',(9.4,15.5,-.4)),('EchoBerry',(4.7,13.5,-.4))])
population('D4_HammerShelf', (-7.5,25.2,1.72), (2.6,1.36), [
    ('WhiteVeinMushroom',(-9.4,26.1,1.72)),('WhiteVeinMushroom',(-9.7,24.4,1.72)),('EchoBerry',(-5.7,26.4,1.72))],
    'special')
population('D5_WhiteVeinVault', (35.5,35.4,.49), (1.45,1.4), [
    ('WhiteVeinMushroom',(33.95,36.5,.49)),('WhiteVeinMushroom',(37.3,36.0,.49)),('EchoBerry',(36.2,33.94,.49))],
    'legendary')
for name, point in (
    ('Entry_AbandonedHaulway',(0,-35.65,0)), ('Bond_CompassFlower',(-7.0,-12.5,.42)),
    ('Encounter_HammerEcho',(-7.22,25.16,1.72)), ('Encounter_WhiteVein',(35.64,35.45,.49)),
    ('Trigger_TrainingPlate',(.10,-23.15,.08)), ('Trigger_Rockfall',(-23.7,-1.8,-2.65)),
    ('Reset_LowerShelter',(-29.1,4.6,-2.29)), ('Lever_PreviewSequence',(23.15,37.55,.85)),
    ('Gate_Root_WhiteVein',(26.7,35,.05)), ('Marker_VaultReturn',(34,26.3,.05)),
):
    marker(name, point)


def tuning_stone(label, point, crystal_tones, pips):
    x, y, z = point
    slab('Resonance_Base_'+label, outline(x-.75,x+.75,y-.66,y+.66,.22), z-.14, z+.26, 'Flint', ('Slate', 'Chalk'), details)
    crystal('Resonance_Stone_'+label, (x, y, z+.22), .41, 1.05, *crystal_tones, lean=(.10,.045), group=details)
    for i in range(pips):
        dot_inlay(f'Resonance_Pip_{label}_{i+1}', (x+(i-(pips-1)*.5)*.24,y-.51,z+.26), .079, crystal_tones[1])
    marker('Interact_Resonance_'+label, (x,y-.52,z+.66), tone_order=pips)


tuning_stone('Low', (-20.9,3.1,-2.65), ('BlueCrystal','IvoryTip'), 1)
tuning_stone('High', (30.6,7.85,2.55), ('PurpleCrystal','PurpleTip'), 3)
tuning_stone('Middle', (1.5,21.8,-.4), ('AmberCrystal','AmberTip'), 2)


def mining_rails(point, length, number, z):
    x,y = point
    for i in range(number):
        py = y + (i+.5) * length / number
        block('Rail_Sleeper', (x,py,z+.055), (1.67,.17,.105), RNG.uniform(-.065,.065), 'Wood')
    for offset in (-.51,.51):
        block('Rail_Iron', (x+offset,y+length*.5,z+.108), (.08,length,.095), 0, 'Iron')


mining_rails((0,-35.8), 11.5, 15, 0)
mining_rails((-24,-8.65), 15.4, 19, -2.65)


def wheel(name, center, radius):
    cx,cy,cz = center
    contours = [(cx+.095, radius*.54), (cx+.095,radius), (cx-.095,radius), (cx-.095,radius*.54)]
    vertices = [(x,cy+r*math.cos(i*math.tau/12),cz+r*math.sin(i*math.tau/12)) for x,r in contours for i in range(12)]
    faces, colors = [], []
    for band in range(4):
        for j in range(12):
            a,b = band*12+j, band*12+(j+1)%12
            faces.append((a,b,(b+12)%48,(a+12)%48))
            colors.append('Rust' if band in (0,2) else 'Iron')
    mesh(name, vertices, faces, colors, details)
    block('Cart_Hub', center, (.25,.17,.17), 0, 'Iron')


def cart(x,y,z):
    body = [(x-.58,y-.83),(x+.58,y-.83),(x+.58,y+.83),(x-.58,y+.83)]
    midpoint = Vector((x,y))
    contours = [(z+.46,.83),(z+1.02,1.12),(z+1.07,.95),(z+.60,.71)]
    points = [(*midpoint.lerp(Vector(p), scale), height) for height,scale in contours for p in body]
    faces, colors = [(3,2,1,0),(12,13,14,15)], ['Iron','Wood']
    for i in range(3):
        for j in range(4):
            a,b = i*4+j, i*4+(j+1)%4
            faces.append((a,b,b+4,a+4))
            colors.append(('Wood','Rust','WoodEdge')[i])
    mesh('Old_Cart_Basket', points, faces, colors, details)
    for sign in (-1,1):
        for axle in (-.52,.52):
            wheel('Old_Cart_Wheel',(x+sign*.62,y+axle,z+.33),.31)


cart(-24.03,1.8,-2.65)
block('Old_Tool_Rack', (-7.7,-21.55,.9),(1.35,.23,1.8),-.22,'Wood')

pool_outline = [(-32,-.8),(-31.1,-1.74),(-29.2,-1.68),(-27.5,-.95),(-27.2,.5),
                (-27.65,2.25),(-29.5,2.73),(-31.45,2.29),(-32.6,1.19)]
slab('Shallow_Aquifer', pool_outline, -2.68, -2.621, 'Pool', ('WetStone',), habitats)
for i in range(7):
    x,y = pool_outline[i]
    rock('Waterworn_Shelf_Rim', (x,y,-2.642), RNG.uniform(.17,.36), RNG.uniform(.10,.23), ('WetStone','Turquoise','SlatePale'))

# The door leaves are individual solids so the open animation can move them from their hinges.
for side in (-1,1):
    mid = 35 + side*.73
    shape = [(26.69, mid-.72), (26.96,mid-.72), (27.0,mid+.72), (26.68,mid+.72)]
    slab(f'Gate_WhiteVein_Leaf_{side:+}', shape, .05, 2.96, 'Cream', ('Chalk','Flint','PaleLilac'), details)
    block('Door_Jamb', (26.65,35+side*1.51,1.60), (.61,.26,3.12), .03*side,'Chalk')
block('Door_Lintel', (26.65,35,3.12), (.68,3.18,.41), 0,'Chalk')
for i in range(3):
    crystal(f'Door_Inlay_{i+1}', (26.32,34.58+i*.42,3.13), .082,.19,'AmberCrystal','AmberTip',(0,.02),details)
block('Door_Sequence_Handle_Base', (23.15,37.55,.29), (.76,.71,.46), -.19,'Flint')
block('Door_Sequence_Handle', (23.15,37.55,.67), (.22,.43,.37), -.19,'Rust')
for sign in (-1, 1):
    block('Vault_Return_Ladder_Rail', (33.24+sign*.32,28.92,.92), (.092,.11,1.67), 0,'WoodEdge')
for i in range(5):
    block('Vault_Return_Ladder_Rung', (33.24,28.88,.35+i*.26), (.66,.075,.084), 0,'Iron')

for i, ((x,y,z), size) in enumerate([((.06,-23.15,.041),2.0),((22.5,-4.1,2.59),1.56),
                                        ((-24.05,-4.25,-2.609),1.79),((-.9,16,-.357),1.9)]):
    name = f'Resonance_Floor_Plate_{i+1}'
    slab(name, outline(x-size*.5,x+size*.5,y-.57,y+.57,.23), z-.07,z+.029,'Flint',('Slate','Rim'),details)
    for dx in (-.49,0,.49):
        dot_inlay(name+'_Inlay', (x+dx,y,z+.031), .095, 'Rim')


def arrange_geology():
    groups = [
        ('Railhead_Echo', [(-7.6,-31.3,0), (7.8,-31.25,0),(-7.35,-21.0,0)], .53,'AmberCrystal','AmberTip'),
        ('Compass_Geode',[(-9.35,-15.2,.42),(-9.4,-10,.42),(-4.6,-9.4,.42)], .85,'BlueCrystal','IvoryTip'),
        ('Chalk_Amethyst',[(18.4,-3.5,2.55),(18.7,5.1,2.55),(32.95,3.16,4.65),(33.3,-3.8,2.55),
                           (31.7,8.67,2.55),(22.15,7.65,2.55)], 1.14,'PurpleCrystal','PurpleTip'),
        ('Cart_Aquifer',[(-33.35,.3,-2.65),(-32.6,8.15,-2.29),(-19,-4.9,-2.65),(-19.35,7.05,-2.65)], .78,'BlueCrystal','IvoryTip'),
        ('Resonance_Amber',[(-11.45,26.67,1.72),(-3.76,26.5,1.72),(-10.9,13,-.4),(11.7,13.06,-.4),
                            (12.2,26.05,-.4)], 1.32,'AmberCrystal','AmberTip'),
        ('Vault_Calcite',[(30.45,30.65,.05),(38.75,31,.05),(37.1,38.4,.05),(30.75,38.35,.05),
                          (38.45,35.7,.05),(36.85,37,.49)], 1.11,'IvoryCrystal','IvoryTip'),
    ]
    for name, sites, scale, base, tip in groups:
        for i, point in enumerate(sites):
            cluster(name+f'_{i+1}',point,scale*RNG.uniform(.73,1.23),base,tip)

    rim_sites = [(-7.2,-28,.0),(-5.9,-20.84,0),(6.5,-20.67,0),(19.3,.55,2.55),
                 (33.48,4.0,4.65),(32.8,8.69,2.55),(-33.42,-4.8,-2.65),(-32.52,3.72,-2.29),
                 (-19.27,5.1,-2.65),(-12.41,24.78,1.72),(12.86,16,-.4),(-5.9,12.15,-.4),
                 (13.4,38.35,.05),(23.7,31.9,.05),(38.1,38.1,.05)]
    for x,y,z in rim_sites:
        rock('Limestone_Boulder', (x,y,z-.19), RNG.uniform(.60,1.24),RNG.uniform(.72,1.38),('Flint','Chalk','PaleLilac'))
        for j in range(4):
            rock('Cave_Fragments', (x+RNG.uniform(-1.1,1.1),y+RNG.uniform(-1.1,1.1),z-.035),
                 RNG.uniform(.09,.30), RNG.uniform(.06,.21), ('WetStone','Flint','Chalk'))

    ceiling, _ = mesh_bvh(roofs.objects)
    for x,y,z,r,h in ((-5.6,-29.3,4.82,.55,1.43),(6.75,-22.4,4.82,.68,1.79),(18.9,-1.2,7.97,.86,2.06),
                      (29.8,5.13,7.97,.74,1.73),(-31,-6.15,2.07,.61,1.47),(-21,-2.55,2.07,.57,1.08),
                      (-9.8,25.8,7.36,.87,2.06),(1.35,23.15,7.36,.75,2.29),(10.8,14.4,7.36,1.04,2.48),
                      (13.95,37.35,5.67,.53,1.19),(34.05,37.8,6.17,.55,1.65),(37.17,32.2,6.17,.71,1.93)):
        under = ceiling.ray_cast(Vector((x,y,z-2)), Vector((0,0,1)), 4)[0]
        assert under is not None, (x,y)
        rock('Ceiling_Stalactite',(x,y,under.z+.25),r,h,('Slate','Chalk','Rim'),True)


arrange_geology()


def set_dressing():
    for y in (-31.6,-26.05):
        for sign in (-1,1):
            block('Haulway_Timber_Jamb', (sign*2.63,y,1.58),(.30,.36,3.15),0,'Wood')
            block('Haulway_Base_Strap', (sign*2.63,y,.34),(.35,.40,.14),0,'Iron')
        block('Haulway_Timber_Header', (0,y,3.15),(5.5,.43,.32),0,'WoodEdge')

    for x,y,z,tone in ((-8.1,-27.5,0,'Rim'),(7.83,-25.34,0,'Rim'),(.89,-20.1,0,'Turquoise'),
                        (18.3,2.9,2.55,'PurpleTip'),(-31.4,8.05,-2.29,'BlueCrystal'),
                        (2.14,26.65,-.4,'AmberTip'),(22.72,38.51,.05,'IvoryTip')):
        slab('Route_Stone', outline(x-.26,x+.26,y-.24,y+.24,.1), z-.03,z+.30,'Flint',('Slate','Flint'),details)
        dot_inlay('Route_Stone_Calcite', (x,y,z+.31), .17, tone)

    natural_arch('Cart_Flowstone_Arch',-26,9.75,-2.65,2.37,2.85,('SlatePale','WetStone','Flint','Chalk'))
    natural_arch('Amethyst_Flowstone_Arch',26,-6.78,2.55,2.21,2.86,('Chalk','Cream','PaleLilac','Flint'))
    natural_arch('Compass_Flowstone_Arch',.50,-19.2,0,1.43,2.36,('Chalk','Flint','PaleLilac'))
    for x,y,z,r,h,shades in ((-34.6,-3.15,-2.80,1.73,4.18,('WetStone','SlatePale','Shale')),
                              (-18.2,8.9,-2.8,1.38,3.91,('Slate','Flint','Chalk')),
                              (18.35,7.95,2.50,1.38,4.56,('Chalk','Cream','PaleLilac')),
                              (33.86,-4.65,2.50,1.44,3.96,('Flint','Chalk','PaleLilac')),
                              (-12.64,13.18,-.48,1.1,4.13,('Flint','Chalk','PaleLilac')),
                              (-11.84,26.69,1.66,1.29,4.15,('Rim','Chalk','Cream')),
                              (38.79,38.55,.02,1.0,4.67,('Flint','Rim','IvoryCrystal'))):
        rock('Limestone_Flowstone_Buttress',(x,y,z),r,h,shades)

    # Small living details sit around feeding clearings and beside the aquifer rather than across paths.
    for x,y,z in ((-6.3,-30.65,0),(-6.09,-27.55,0),(18.92,-2.75,2.55),(19.45,3.32,2.55),
                  (-31.2,4.05,-2.29),(-32.2,6.6,-2.29),(9.17,15.55,-.4),(-9.5,26.1,1.72),
                  (37.3,36,.49),(33.96,36.5,.49)):
        for i in range(3):
            dx,dy = RNG.uniform(-.21,.21), RNG.uniform(-.21,.21)
            h = RNG.uniform(.13,.26)
            stem = (x+dx,y+dy,z)
            crystal('Cave_Tiny_Stem',stem,.046,h,'Flint','Rim',(0,.02))
            rock('Cave_Mushroom_Cap', (stem[0],stem[1],z+h*.67),h*.76,h*.60,('Lilac','PaleLilac','Chalk'))
    for x,y,z in ((-6,-31,0),(19.6,-2,2.55),(-29,2.79,-2.65),(12.75,23,-.4),(34.12,32.52,.05)):
        for i in range(5):
            rock('Cave_Moss', (x+RNG.uniform(-.46,.46),y+RNG.uniform(-.44,.44),z-.02),
                 RNG.uniform(.10,.27),RNG.uniform(.046,.115),('WetStone','Moss','MossLight'))

    for label, route in (('Upper',upper_in[2:-2]+upper_out[2:-2]),('Lower',lower_in[2:-2]+lower_out[2:-2])):
        for i, (p,lateral,span) in enumerate(route[::4]):
            sign = -1 if i % 2 else 1
            bank = p.xy + lateral * sign * (span-.36)
            rock(label+'_Tunnel_Flowstone', (*bank,p.z-.06),RNG.uniform(.20,.46), RNG.uniform(.31,.83),
                 ('WetStone','SlatePale','Flint') if label=='Lower' else ('Flint','Chalk','Cream'))


set_dressing()


def cross_section_samples(track, heights):
    for p, left, width in track[2:-2:2]:
        for side in (-.68,0,.68):
            position = p.xy + left * (side*width)
            for eye in heights:
                yield Vector((*position, p.z+eye))


def chamber_samples(x, y_min, y_max, z, heights):
    for y in range(y_min,y_max,2):
        for dx in (-1.5,0,1.5):
            for eye in heights:
                yield Vector((x+dx,y,z+eye))


def jump_height(hertz, double):
    elapsed = 0
    velocity, height, highest = 5.10,0,0
    remaining = double
    while elapsed < 3:
        if velocity <= 0 and remaining:
            velocity = 5.55
            remaining = False
        velocity -= 9.81 / hertz
        height += velocity / hertz
        highest = max(highest, height)
        if height < 0:
            break
        elapsed += 1/hertz
    return highest


def verify():
    for obj in terrain:
        if not obj.name.startswith(('Terrain_TunnelWall_', 'Terrain_TunnelRoof_', 'Terrain_Path_')):
            continue
        solid, _ = mesh_bvh([obj])
        faces = [set(polygon.vertices) for polygon in obj.data.polygons]
        for a, b in solid.overlap(solid):
            assert not faces[a].isdisjoint(faces[b]), ('self-intersecting tunnel mesh', obj.name, a, b)

    field, owners = mesh_bvh(terrain)
    floor_samples = 0
    routes = (entry,upper_in,lower_in,upper_out,lower_out,compass,door_approach,door_sill,vault_return)
    for track in routes:
        for i, (p, left, width) in enumerate(track):
            for lane in (-.61,0,.61):
                x,y = p.xy + left * (width*lane)
                if i in (0,len(track)-1):
                    neighbor = track[1 if i==0 else -2][0]
                    inward = (neighbor-p).xy.normalized()*.035
                    x,y = x+inward.x,y+inward.y
                point = Vector((x,y,p.z+1.17))
                hit, normal, index, distance = field.ray_cast(point, Vector((0,0,-1)), 1.54)
                assert hit is not None and abs(hit.z-p.z)<.29 and normal.z>.73, (point,hit,normal,owners[index] if hit else None)
                crown, _, crown_index, _ = field.ray_cast(point, Vector((0,0,1)), 8)
                assert crown is not None and crown.z-hit.z>2.38, (
                    'ceiling clearance', point, hit, crown, owners[crown_index] if crown is not None else None)
                floor_samples += 1

    chamber_crossings = (
        [(0,-32,0),(0,-29.1,0),(5.3,-29.1,0),(6.3,-26.74,0),(8.6,-24.12,0)],
        [(0,-32,0),(-5.42,-28.55,0),(-8.7,-25,0)],
        [(0,-31,0),(.32,-24.5,0),(.5,-19.25,0)],
        [(-13.65,18,-.4),(-6.0,20.43,-.4),(-2.87,21.35,-.4),(-1.59,23.12,-.4),(2.9,24.1,-.4),(5.96,27.65,-.4)],
        [(13.65,19.7,-.4),(7.18,19.7,-.4),(3.08,20.97,-.4),(2.2,23.8,-.4),(5.96,27.65,-.4)],
        [(13.65,25.05,-.4),(9.35,25.72,-.4),(6.62,25.7,-.4),(5.96,27.65,-.4)],
    )
    for route in chamber_crossings:
        for a, b in zip(route, route[1:]):
            start, end = Vector(a), Vector(b)
            delta = end-start
            right = Vector((-delta.y,delta.x,0)).normalized()
            for offset in (-.44,0,.44):
                eye = start + offset*right + Vector((0,0,1.50))
                collision, _, index, _ = field.ray_cast(eye,delta.normalized(),delta.length)
                assert collision is None, ('blocked chamber path', a,b,offset,collision,owners[index])
                for i in range(math.ceil(delta.length*2)+1):
                    fraction = min(1, i*.5/delta.length)
                    point = eye + delta*fraction
                    ground = field.ray_cast(point,Vector((0,0,-1)),1.65)[0]
                    assert ground is not None and abs(ground.z-start.z)<.14, ('chamber path floor',point,ground)
                    floor_samples += 1

    eye_heights = (1.55, 2.45)
    low_ceiling_eyes = (1.45, 2.1)
    upper = list(cross_section_samples(upper_in,eye_heights))+list(chamber_samples(26,-5,8,2.55,eye_heights))+list(cross_section_samples(upper_out,eye_heights))
    lower = list(cross_section_samples(lower_in,eye_heights))+list(chamber_samples(-25,-7,9,-2.65,eye_heights))+list(cross_section_samples(lower_out,eye_heights))
    nook = list(cross_section_samples(compass,low_ceiling_eyes))+list(chamber_samples(-7,-15,-10,.42,low_ceiling_eyes))
    main_door = list(cross_section_samples(door_approach,low_ceiling_eyes))+list(chamber_samples(19,32,39,.05,low_ceiling_eyes))
    side_door = list(cross_section_samples(vault_return,low_ceiling_eyes))
    occlusion_count = 0
    for label, first, second in (('Upper/Lower',upper,lower),('Upper/Compass',upper,nook),
                                  ('Lower/Compass',lower,nook),('Door/Return',main_door,side_door),
                                  ('Upper/Return',upper,side_door)):
        for start in first:
            for end in second:
                delta = end - start
                hit = field.ray_cast(start,delta.normalized(),delta.length-.025)[0]
                assert hit is not None, ('visible branch', label, tuple(start), tuple(end))
                occlusion_count += 1

    for x,y,floor,top in ((-7.6,23,-.4,1.72), (31.55,-.7,2.55,4.65)):
        for height in (.08,.45,.9,1.35,1.94):
            start = Vector((x,y-1.1,floor+height))
            hit, normal, index, _ = field.ray_cast(start,Vector((0,1,0)),1.6)
            assert hit is not None and 'Terrain_Cliff' in owners[index] and abs(normal.z)<.12, (start,hit,normal)
        landing = Vector((x,y+1.12,top+1.2))
        hit = field.ray_cast(landing,Vector((0,0,-1)),1.3)[0]
        assert hit is not None and abs(hit.z-top)<.02, (landing, hit)

    jumps = [(hz,jump_height(hz,False),jump_height(hz,True)) for hz in (30,60,120)]
    assert all(single+.5<2.10 and double>2.12 for _,single,double in jumps), jumps
    tags = Counter(obj.name.split('_')[1] for obj in anchors.objects if obj.name.startswith('Food_'))
    assert len(tags)==5 and tags['D4']==6 and all(amount==3 for tag,amount in tags.items() if tag!='D4'), tags
    root['validated_floor_samples'] = floor_samples
    root['validated_cross_route_sightlines'] = occlusion_count
    print(f'ECHOLIME VERIFIED: {len(terrain)} closed terrain solids, {floor_samples} walkable samples, '
          f'{occlusion_count} blocked cross-route sightlines, 6 habitat markers and 18 food sites')
    print('ECHOLIME JUMP HEIGHTS (Hz, basic, double):', jumps)


def point_light(group, name, point, color, power, size):
    data = bpy.data.lights.new(name, 'POINT')
    data.color = color
    data.energy = power
    data.shadow_soft_size = size
    obj = bpy.data.objects.new(name,data)
    group.objects.link(obj)
    obj.location = point


def aim(obj, target):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()


def camera(name, eye, target, ortho=None):
    data = bpy.data.cameras.new(name)
    data.lens = 25.5
    data.clip_end = 360
    obj = bpy.data.objects.new(name,data)
    light_rig.objects.link(obj)
    obj.location = eye
    aim(obj,target)
    if ortho:
        data.type = 'ORTHO'
        data.ortho_scale = ortho
    return obj


def presentation():
    for name, at, tone, lumens, size in (
        ('Railhead_Aperture',(0,-31.6,4.05),(1,.80,.61),2130,1.54),
        ('Railhead_Lamp',(-6.6,-21.8,2.77),(1,.64,.31),620,.54),
        ('Upper_Entrance',(12.4,-24,2.49),(.86,.72,1),410,.7),
        ('Upper_Zig',(22.1,-19,4.01),(.77,.70,1),690,.85),
        ('Lower_Descent',(-18.4,-26.6,1.16),(.62,.78,1),470,.77),
        ('Lower_Bend',(-26.44,-19.01,-.12),(.42,.85,1),540,.79),
        ('Compass_Alcove',(-8.3,-12.78,2.08),(.35,.90,1),450,.53),
        ('Chalk_Ceiling',(25.3,1.1,7.15),(1,.85,.64),2800,1.28),
        ('Chalk_Amethyst',(19.45,4.7,3.77),(.63,.42,1),770,.72),
        ('Chalk_Ledge',(33.4,2.2,6.06),(.80,.65,1.0),830,.73),
        ('Cart_Wet_Entrance',(-25.3,-7.3,.89),(.58,.73,1),730,.62),
        ('Cart_Amber',(-22.31,.3,-.05),(1,.60,.36),780,.73),
        ('Cart_Pool',(-31.5,2.0,-1.03),(.33,.83,1),910,.78),
        ('Cart_Return',(-25.04,14.8,.38),(.51,.83,1),630,.47),
        ('Upper_End',(23.5,18.4,4.5),(.82,.66,1),580,.81),
        ('Chamber_Warm_Shaft',(-5.95,23.18,6.22),(1,.73,.46),2550,1.35),
        ('Chamber_Cool_Fill',(8.9,19.9,5.84),(.63,.79,1),1910,1.33),
        ('Chamber_Shelf',(-9.40,25.8,3.35),(.98,.60,.38),760,.63),
        ('Door_Path',(8.48,34.67,2.86),(.80,.80,1),570,.46),
        ('Door_Warm_Attic',(22.85,34.90,4.26),(1,.75,.55),1540,.87),
        ('Vault_Calcite',(35.3,35.5,5.2),(1,.88,.68),2960,.95),
        ('Vault_Bounce',(38.15,36.4,2.05),(.71,.81,1),570,.79),
        ('Vault_Back_Accent',(31.5,23.9,2.36),(.70,.76,1),540,.76),
    ):
        point_light(light_rig,name,at,tone,lumens,size)

    for name, angle, energy, color in (
        ('Cutaway_Key',(math.radians(27), math.radians(-22),-.35),1.8,(1,.84,.74)),
        ('Cutaway_Fill',(math.radians(34),math.radians(40),2.2),.77,(.67,.76,1)),
    ):
        data = bpy.data.lights.new(name,'SUN')
        data.energy = energy
        data.angle = .085
        data.color = color
        obj = bpy.data.objects.new(name,data)
        overview_lights.objects.link(obj)
        obj.rotation_euler = angle

    overview = camera('Camera_Cutaway',(81,-103,148),(2.7,3.5,0),117)
    lower = camera('Camera_LowerCart',(-25.9,-8.05,-.91),(-24,3.8,-1.17))
    chamber = camera('Camera_CentralResonance',(-9.9,15.25,1.54),(-7.52,24.1,2.26))
    cutaway = scene.view_layers.new('Cutaway | roof hidden')
    cutaway.layer_collection.children[roofs.name].exclude = True
    interior = scene.view_layers[0]
    interior.name = 'Interior | complete cave'
    interior.layer_collection.children[overview_lights.name].exclude = True
    scene.camera = overview
    settings = scene.render
    settings.engine = 'BLENDER_EEVEE'
    settings.resolution_x = 1240
    settings.resolution_y = 960
    settings.resolution_percentage = 100
    scene.eevee.taa_render_samples = 24
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = .55
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                viewport = area.spaces.active
                viewport.clip_end = 450
                viewport.overlay.show_extras = False
                view = viewport.region_3d
                view.view_location = (1,2,0)
                view.view_distance = 107
                view.view_rotation = overview.rotation_euler.to_quaternion()
                view.view_perspective = 'ORTHO'
                viewport.shading.color_type = 'MATERIAL'
    return (overview, lower, chamber), (cutaway, interior)


verify()
cameras, layers = presentation()
bpy.context.window.view_layer = layers[1]
bpy.ops.object.select_all(action='DESELECT')
for obj in scene.objects:
    if obj == root or obj.parent == root:
        obj.select_set(True)
bpy.context.view_layer.objects.active = root
bpy.ops.export_scene.fbx(filepath=str(ART/'EcholimeCavern.fbx'), use_selection=True, add_leaf_bones=False,
                         axis_forward='-Z', axis_up='Y', bake_anim=False, mesh_smooth_type='FACE',
                         use_custom_props=True, object_types={'MESH','EMPTY'})
(ART/'Echolime Palette.json').write_text(json.dumps({'colors':[
    {'name':'Echolime_'+key,'hex':'#'+color,'roughness':roughness,'emission':LUMINOUS.get(key,0)}
    for key,(color,roughness) in COLORS.items()]},indent=2)+'\n',encoding='utf-8')
bpy.ops.object.select_all(action='DESELECT')
bpy.context.window.view_layer = layers[0]
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'EcholimeCavern.blend'))

if '--' in sys.argv:
    target = Path(sys.argv[sys.argv.index('--')+1]).resolve()
    target.mkdir(parents=True,exist_ok=True)
    for shot, layer, path in ((cameras[0],layers[0],'Cutaway'),(cameras[1],layers[1],'LowerCart'),
                              (cameras[2],layers[1],'ResonanceChamber')):
        scene.camera = shot
        scene.render.filepath = str(target/(path+'.png'))
        bpy.ops.render.render(write_still=True, layer=layer.name)
