"""Model the cave's three collectible foods and the fixed echo-berry vine."""

import json
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
ART = HERE.parents[1] / 'Assets/00.Main/02.Art/Models/EcholimeFoods'
ART.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Echolime Foods'

styles = {
    'BerrySkin': ('9D529A', .37), 'BerryShade': ('633C7C', .47), 'BerryBand': ('DF9ED5', .40),
    'BerryLeaf': ('6BA69A', .70), 'BerryLeafLight': ('A2C9A6', .60), 'Vine': ('5F786F', .76),
    'LoachSkin': ('86CFE1', .24), 'LoachBelly': ('BBEBEB', .29), 'LoachBack': ('569BB8', .32),
    'LoachFin': ('475D93', .53), 'FinRidge': ('718DB4', .44), 'Eye': ('322E57', .33), 'Glint': ('EEF7E6', .30),
    'MushroomCap': ('9385AD', .58), 'MushroomShade': ('665A83', .65), 'MushroomEdge': ('B7A8C5', .58),
    'MushroomVein': ('F5ECE2', .51), 'Gills': ('B7A1AD', .70), 'Stem': ('DBCCC9', .76),
}
opacity = {'LoachSkin': .71, 'LoachBelly': .84, 'LoachBack': .83}
materials = {}
for key, (hex_color, roughness) in styles.items():
    values = [int(hex_color[i:i+2], 16)/255 for i in (0,2,4)]
    rgb = [v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in values]
    mat = bpy.data.materials.new('EcholimeFood_'+key)
    mat.diffuse_color = (*rgb, opacity.get(key, 1))
    mat.use_nodes = True
    surface = next(node for node in mat.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    surface.inputs['Base Color'].default_value = mat.diffuse_color
    surface.inputs['Roughness'].default_value = roughness
    if key in opacity:
        mat.surface_render_method = 'BLENDED'
        surface.inputs['Alpha'].default_value = opacity[key]
    materials[key] = mat


def section_mesh(name, sections, bands, ends, smooth=True):
    size = len(sections[0])
    points = [point for section in sections for point in section]
    faces, tones = [tuple(reversed(range(size)))], [ends[0]]
    for k, tone in enumerate(bands):
        for i in range(size):
            a, b = k*size+i, k*size+(i+1)%size
            faces.append((a,b,b+size,a+size))
            tones.append(tone[i] if isinstance(tone,(list,tuple)) else tone)
    faces.append(tuple(range(len(points)-size,len(points))))
    tones.append(ends[1])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    slots = list(dict.fromkeys(tones))
    for key in slots:
        mesh.materials.append(materials[key])
    for polygon, key in zip(mesh.polygons, tones, strict=True):
        polygon.material_index = slots.index(key)
        polygon.use_smooth = smooth
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges), name
    assert all(f.calc_area() > .000000001 for f in bm.faces), name
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    return obj


def ring(name, profiles, tones, ends, at=(0,0,0), n=32):
    x,y,z = at
    return section_mesh(name, [[(x+rx*math.cos(i*math.tau/n),y+ry*math.sin(i*math.tau/n),z+h)
         for i in range(n)] for h,rx,ry in profiles], tones, ends)


def tube(name, points, radii, key):
    points = [Vector(p) for p in points]
    sections = []
    for i,(point,radius) in enumerate(zip(points,radii,strict=True)):
        tangent = (points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        a = tangent.cross(Vector((0,1,0))).normalized()
        if a.length_squared < .01:
            a = tangent.cross(Vector((1,0,0))).normalized()
        b = tangent.cross(a)
        sections.append([point+radius*(a*math.cos(j*math.tau/8)+b*math.sin(j*math.tau/8)) for j in range(8)])
    return section_mesh(name, sections, [key]*(len(points)-1), (key,key))


def blade(name, base, tip, width, key, edge):
    a,b = Vector(base),Vector(tip)
    direction = b-a
    cross = direction.cross(Vector((0,0,1))).normalized() * width
    lift = Vector((0,0,width*.23))
    sections = []
    for t,scale in ((0,.14),(.40,1),(.77,.64),(1,.05)):
        p = a+t*direction
        sections.append([p-cross*scale,p+lift*scale,p+cross*scale,p-lift*scale])
    return section_mesh(name,sections,[(key,edge,edge,key)]*3,(key,edge))


def berry():
    profile = [(.011,.076,.069),(.028,.129,.118),(.076,.174,.158),(.101,.187,.170),(.116,.191,.173),
               (.158,.195,.176),(.167,.195,.176),(.195,.190,.172),(.207,.187,.170),(.242,.169,.155),
               (.284,.135,.125),(.307,.092,.084),(.310,.043,.041)]
    ring('Purple echo berry with ring markings', profile, ['BerryShade','BerryShade','BerrySkin','BerryBand','BerrySkin',
         'BerryBand','BerrySkin','BerryBand','BerrySkin','BerrySkin','BerrySkin','BerryShade'], ('BerryShade','BerryShade'), n=40)
    tube('Berry stem',[(.001,0,.294),(.009,0,.339),(.028,.013,.371)], [.027,.022,.015],'Vine')
    blade('Berry calyx',(.017,.01,.34),(.169,-.01,.331),.054,'BerryLeaf','BerryLeafLight')
    blade('Berry calyx',(-.004,.012,.332),(-.114,.073,.317),.041,'BerryLeaf','BerryLeafLight')


def loach():
    rows = [(-.295,.014,.082,.012,.018),(-.23,.029,.089,.025,.026),(-.16,.038,.091,.039,.042),
            (-.072,.032,.111,.060,.066),(.021,.009,.115,.074,.077),(.112,-.024,.113,.068,.077),
            (.205,-.039,.106,.055,.061),(.261,-.034,.103,.037,.041),(.287,-.023,.102,.016,.023)]
    count = 20
    sections = [[(x,y+w*math.cos(i*math.tau/count),z+h*math.sin(i*math.tau/count)) for i in range(count)]
                for x,y,z,w,h in rows]
    body = tuple('LoachBack' if 3<=i<=7 else 'LoachBelly' if 12<=i<=17 else 'LoachSkin' for i in range(count))
    section_mesh('Curved translucent loach body',sections,[body]*(len(rows)-1),('LoachBack','LoachSkin'))
    for tip in ((-.422,.065,.166),(-.421,.069,.018)):
        blade('Split tail fin',(-.278,.021,.088),tip,.033,'LoachFin','FinRidge')
    blade('Dorsal fin',(.016,.010,.168),(-.147,.009,.260),.024,'LoachFin','FinRidge')
    for sign in (-1,1):
        y = -.035+sign*.049
        ring('Loach eye',[(0,.011,.012),(.009,.018,.017),(.022,.013,.013)],['Eye','Eye'],('Eye','Eye'),
             at=(.215,y,.126),n=16)
        ring('Eye catchlight',[(0,.004,.006),(.005,.006,.007)],['Glint'],('Glint','Glint'), at=(.215,y,.147),n=12)
        blade('Pectoral fin',(.126,-.03+sign*.036,.088),(-.051,-.012+sign*.155,.049),.027,'LoachFin','FinRidge')


def mushroom():
    for x,y,scale in ((-.059,.010,1),(.157,.04,.59)):
        def stretch(profiles):
            return [(z*scale,rx*scale,ry*scale) for z,rx,ry in profiles]
        ring('Mushroom stem',stretch([(.013,.059,.060),(.042,.067,.063),(.147,.052,.053),(.218,.044,.046)]),
             ['Gills','Stem','Stem'],('Gills','Stem'),(x,y,0),n=24)
        ring('Gray violet cap',stretch([(.157,.049,.053),(.176,.145,.131),(.202,.195,.177),(.228,.204,.186),
             (.277,.179,.164),(.327,.119,.109),(.357,.061,.055),(.363,.019,.022)]),
             ['Gills','Gills','MushroomEdge','MushroomShade','MushroomCap','MushroomCap','MushroomCap'],
             ('Gills','MushroomCap'),(x,y,0))
        for angle in (.34,2.56,4.49):
            p = lambda r,h,a: (x+scale*r*math.cos(a),y+scale*r*.9*math.sin(a),h*scale)
            tube('White branching cap vein',[p(.025,.367,angle-.11),p(.077,.354,angle),p(.129,.326,angle+.11),p(.163,.300,angle+.19)],
                 [.012*scale,.012*scale,.010*scale,.006*scale],'MushroomVein')
            tube('White branching cap vein',[p(.077,.354,angle),p(.099,.345,angle-.39),p(.137,.322,angle-.56)],
                 [.01*scale,.009*scale,.005*scale],'MushroomVein')


def vine():
    spine = [(0,0,.354),(.04,-.016,.59),(-.12,.016,.78),(-.42,.07,.99),(-.84,.09,1.04),
             (-1.24,-.015,1.19),(-1.73,-.06,1.47),(-2.44,0,1.56),(-2.73,.02,1.69)]
    tube('Wall climbing berry vine',spine,[.016,.022,.028,.032,.035,.038,.045,.054,.041],'Vine')
    for i,(x,y,z) in enumerate(spine[1:-1]):
        sign = -1 if i%2 else 1
        blade('Pointed vine leaf',(x,y,z),(x-.16,y+sign*.235,z-.09),.085,'BerryLeaf','BerryLeafLight')


for i,(name,build) in enumerate((('EchoBerry',berry),('GlassLoach',loach),('WhiteVeinMushroom',mushroom),('EchoBerryVine',vine))):
    previous = set(scene.objects)
    build()
    objects = [obj for obj in scene.objects if obj not in previous]
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    item = bpy.context.object
    item.name = name
    bpy.ops.export_scene.fbx(filepath=str(ART/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',
                             bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE',object_types={'MESH'})
    item.location = (i*.96,0,0) if i<3 else (2.70,1.1,0)

(ART/'Echolime Food Palette.json').write_text(json.dumps({'colors':[
    {'name':'EcholimeFood_'+key,'hex':'#'+hex_color,'roughness':roughness,'opacity':opacity.get(key,1)}
    for key,(hex_color,roughness) in styles.items()]},indent=2)+'\n',encoding='utf-8')
bpy.ops.object.select_all(action='DESELECT')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type != 'VIEW_3D':
            continue
        view = area.spaces.active
        view.shading.color_type = 'MATERIAL'
        view.region_3d.view_location = (1.1,.48,.53)
        view.region_3d.view_distance = 4.1
        view.region_3d.view_rotation = Vector((-.19,1,-.56)).to_track_quat('-Z','Y')
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'EcholimeFoods.blend'))
