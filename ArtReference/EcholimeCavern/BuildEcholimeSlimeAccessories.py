"""Build the wearable meshes for the Echolime slimes' shared Unity bodies."""

import json
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
ART = HERE.parents[1] / 'Assets/00.Main/02.Art/Models/EcholimeSlimes'
ART.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Echolime Slime Accessories'
palette = {
    'SlabDark': ('595665', .91), 'SlabEdge': ('887B87', .8), 'SlabTop': ('B7A8A1', .76),
    'Rubber': ('713A3B', .92), 'RubberEdge': ('9B5350', .84), 'Bronze': ('D49A65', .52),
    'Amethyst': ('8562B9', .38), 'AmethystLight': ('C69CEC', .32), 'AmethystDark': ('59417C', .57),
    'MagnetRed': ('C27469', .41), 'MagnetBlue': ('6D87AB', .4), 'MagnetIron': ('BFB5AB', .45),
    'Cord': ('6F566B', .84), 'Cotton': ('D9F4DF', .96), 'CottonShade': ('A5D5C0', .89),
    'Topaz': ('E5A359', .36), 'TopazLight': ('FFE09A', .28), 'TopazDark': ('AD6948', .48),
    'Calcite': ('EFE2DB', .44), 'CalciteShade': ('A896AC', .64), 'Pearl': ('FFF8E8', .32),
    'Petal': ('70B6BB', .55), 'PetalLight': ('B7E5D9', .45), 'PetalPurple': ('AC94CE', .48),
}


def color(code):
    values = [int(code[i:i+2],16)/255 for i in (0,2,4)]
    return (*(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in values),1)


materials = {}
for key,(code,roughness) in palette.items():
    material = bpy.data.materials.new('EcholimeSlime_'+key)
    material.diffuse_color = color(code)
    material.use_nodes = True
    surface = next(node for node in material.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    surface.inputs['Base Color'].default_value = material.diffuse_color
    surface.inputs['Roughness'].default_value = roughness
    materials[key] = material


def empty(name, parent=None, at=(0,0,0)):
    result = bpy.data.objects.new(name,None)
    scene.collection.objects.link(result)
    result.parent = parent
    result.location = at
    result.empty_display_size = .045
    return result


def mesh(name, points, faces, tones, parent, smooth=False):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points,[],faces)
    slots = list(dict.fromkeys(tones))
    for tone in slots:
        data.materials.append(materials[tone])
    bm = bmesh.new()
    for p,tone in zip(data.polygons,tones,strict=True):
        p.material_index = slots.index(tone)
        p.use_smooth = smooth
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges), name
    assert all(f.calc_area() > 1e-9 for f in bm.faces), name
    bm.to_mesh(data)
    bm.free()
    obj = bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.parent = parent
    return obj


def loft(name, rings, tones, parent, hollow=False, smooth=False):
    sides = len(rings[0])
    vertices = [point for ring in rings for point in ring]
    faces, chips = [], []
    count = len(rings) if hollow else len(rings)-1
    for i in range(count):
        for j in range(sides):
            k = (j+1)%sides
            a,b = i*sides, ((i+1)%len(rings))*sides
            faces.append((a+j,a+k,b+k,b+j))
            tone = tones[i]
            chips.append(tone if isinstance(tone,str) else tone[j%len(tone)])
    if not hollow:
        faces += [tuple(reversed(range(sides))),tuple(range(len(vertices)-sides,len(vertices)))]
        chips += list(tones[-2:])
    return mesh(name, vertices, faces, chips, parent, smooth)


def ring(name, profile, tones, parent, sides=24, axis=2, at=(0,0,0), hollow=False, smooth=False):
    coordinates = []
    for h,r in profile:
        points = [(r*math.cos(j*math.tau/sides), r*math.sin(j*math.tau/sides),h) for j in range(sides)]
        if axis == 0:
            points = [(z,x,y) for x,y,z in points]
        coordinates.append([Vector(p)+Vector(at) for p in points])
    return loft(name,coordinates,tones,parent,hollow,smooth)


def ball(name, at, scale, tone, parent):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10)
    obj = bpy.context.object
    obj.name = name
    obj.parent = parent
    obj.location = at
    obj.scale = scale
    obj.data.materials.append(materials[tone])
    for p in obj.data.polygons:
        p.use_smooth = True


root = empty('EcholimeAccessories')


def actor(name, x, y):
    return empty(name,root,(x,y,0))


slab = empty('Socket_Base',actor('StepStone',-3,1),(0,0,0))
footprint = [(-.40,-.38),(.29,-.42),(.49,-.23),(.54,.19),(.32,.39),(-.23,.43),(-.51,.25),(-.53,-.13)]
loft('Layered limestone footplate', [[(x*s,y*s,z) for x,y in footprint] for z,s in
     ((.012,.83),(.036,1),(.092,1.02),(.139,.88))],
     ['SlabDark',('SlabEdge','SlabDark'),'SlabEdge','SlabDark','SlabTop'],slab)

wheel = actor('WheelGel',-1,1)
for side,sign in (('Left',1),('Right',-1)):
    pivot = empty('Socket_'+side,wheel,(sign*.46,0,.38))
    ring('Rounded jujube rubber tire',[(sign*x,r) for x,r in ((-.063,.154),(-.041,.207),(.050,.216),(.105,.172),(.112,.125))],
         ['Rubber','Rubber','RubberEdge','Rubber','Rubber','RubberEdge'],pivot,32,axis=0,smooth=True)
    ring('Wheel inset hub',[(sign*x,r) for x,r in ((.109,.114),(.133,.096),(.140,.064))],
         ['SlabDark','Bronze','SlabDark','SlabEdge'],pivot,14,axis=0)
    for i in range(10):
        a=i*math.tau/10
        ball('Moulded tread lug',(sign*.063,.199*math.cos(a),.199*math.sin(a)),(.030,.024,.024),'RubberEdge',pivot)

crown = empty('Socket_Head',actor('CrystalSieve',1,1),(0,0,.9))
crown.rotation_euler.x = .24
ring('Open amethyst sieve rim',[(-.018,.168),(.047,.227),(.081,.253),(.114,.219),(.084,.192),(.017,.139)],
     ['AmethystDark','Amethyst','AmethystLight','Amethyst','AmethystDark','AmethystDark'],crown,12,hollow=True)
for i,x in enumerate((-.105,-.035,.035,.105)):
    y = math.sqrt(.159**2-x*x)
    rod = empty('Sieve crossbar pivot',crown,(x,0,.04))
    rod.rotation_euler.x = math.pi/2
    ring('Lavender sieve bar',[(-y,.013),(y,.013)],['AmethystLight','Amethyst','Amethyst'],rod,8)
for i in range(6):
    a=i*math.tau/6
    ring('Rim crystal',[(.075,.061),(.147,.052),(.194,.005)],
         ['Amethyst','AmethystLight','AmethystDark','AmethystLight'],crown,5,at=(.19*math.cos(a),.19*math.sin(a),0))

neck = empty('Socket_Pendant',actor('MagnetPendant',3,1),(0,-.45,.35))
moving = empty('Motion_Pendant',neck,(0,0,.120))
for i in range(5):
    for sign in (-1,1):
        ball('Cord bead',(sign*(.032+i*.030),.033+i*.018,.019+i*.028),(.017,.018,.018),'Cord',moving)
arcs = [math.radians(-65+i*290/20) for i in range(21)]
sections = []
for a in arcs:
    # The opening points diagonally to one side and the pale end caps show the split poles.
    sections.append([(math.cos(a)*r,y,math.sin(a)*r-.094) for r,y in
                     ((.123,-.054),(.154,-.027),(.153,.027),(.084,.027),(.079,-.025),(.095,-.054))])
loft('Split horseshoe magnet',sections,
     [('MagnetIron',)*6 if i in (0,1,18,19) else (('MagnetRed',)*6 if i<10 else ('MagnetBlue',)*6)
      for i in range(20)]+['MagnetIron','MagnetIron'],moving)
ball('Pendant clasp',(0,-.005,.006),(.031,.026,.032),'MagnetIron',moving)

cotton = empty('Socket_Head',actor('CushionCotton',-3,-1),(0,0,.88))
for n,(x,y,z,r) in enumerate(((-.16,0,-.013,.142),(.155,.01,-.017,.135),(0,.098,.068,.152),
                             (-.046,-.095,.045,.145),(.085,-.079,.059,.119),(0,0,.153,.14),(-.11,.072,.106,.081))):
    ball('Cotton tuft',(x,y,z),(r,r*.93,r*.94),'CottonShade' if n in (0,1,6) else 'Cotton',cotton)

gem = empty('Socket_Head',actor('EchoHammer',-1,-1),(0,0,1.03))
gem.rotation_euler.y = .25
ring('Cut topaz headpiece',[(-.035,.103),(.088,.235),(.23,.176),(.31,.083)],
     [('TopazDark','Topaz'),('Topaz','TopazLight','Topaz'),('TopazLight','Topaz'), 'TopazDark','TopazLight'],gem,6)
for x in (-.158,.176):
    ring('Smaller topaz facet',[(-.025,.063),(.042,.092),(.124,.022)],['TopazDark','Topaz','TopazDark','TopazLight'],
         gem,5,at=(x,.006,0))

bell = empty('Socket_Head',actor('WhiteVeinBell',1,-1),(0,0,1.04))
ring('Hollow calcite bell crown',[(-.04,.189),(.028,.231),(.062,.207),(.151,.131),(.212,.083),
     (.21,.055),(.130,.070),(.035,.146),(-.026,.155)],
     [('Calcite','Pearl'),'Pearl','Calcite',('Calcite','CalciteShade'),'Pearl','CalciteShade',
      'CalciteShade','CalciteShade','Pearl'],bell,12,hollow=True)
ring('Calcite crown point',[(.197,.062),(.253,.043),(.288,.009)],['Calcite','Pearl','CalciteShade','Pearl'],bell,6)

flower = empty('Socket_Head',actor('CompassFlower',3,-1),(0,0,.99))
ring('Flower stem seat',[(-.024,.060),(.042,.071),(.108,.045)],['Petal','PetalLight','Petal','Petal'],flower,10)
rotor = empty('Motion_Compass',flower,(0,0,.095))
for i in range(5):
    a = i*math.tau/5
    axis, cross = Vector((math.cos(a),math.sin(a))), Vector((-math.sin(a),math.cos(a)))
    length = .44 if i==0 else .34
    sections = []
    for at,width,z in ((.037,.025,0),(.112,.052,.047),(.224,.040,.087),(length,.006,.17 if i==0 else .13)):
        mid = axis*at
        sections.append([(*mid+cross*w,z+rise) for w,rise in ((-width,0),(0,.037),(width,0),(0,-.023))])
    light = 'Pearl' if i==0 else 'PetalLight'
    loft('Long compass needle petal',sections,[('Petal','PetalPurple'),('PetalPurple',light),('Petal',light),'Petal',light],rotor)
ball('Flower centre',(0,0,.06),(.098,.098,.065),'Bronze',rotor)
ball('Flower centre pearl',(0,0,.107),(.059,.059,.032),'Pearl',rotor)

bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active = root
bpy.ops.export_scene.fbx(filepath=str(ART/'EcholimeAccessories.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',
                         bake_anim=False,add_leaf_bones=False,object_types={'EMPTY','MESH'},mesh_smooth_type='FACE')
(ART/'Echolime Slime Palette.json').write_text(json.dumps({'colors':[
    {'name':'EcholimeSlime_'+key,'hex':'#'+code,'roughness':roughness} for key,(code,roughness) in palette.items()
]},indent=2)+'\n',encoding='utf-8')
bpy.ops.object.select_all(action='DESELECT')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.shading.color_type = 'MATERIAL'
            view.overlay.show_extras = False
            view.region_3d.view_distance = 9
            view.region_3d.view_rotation = Vector((.16,1,-.58)).to_track_quat('-Z','Y')
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'EcholimeSlimeAccessories.blend'))
