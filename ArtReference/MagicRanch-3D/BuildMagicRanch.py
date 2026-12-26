"""Build editable ranch and prop scenes and a Unity FBX.

Run from Blender in background mode with --python pointing to this file.
Pass -- --render to render the previews, including a transparent building view.
"""

import json
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


HERE = Path(__file__).resolve().parent
MODELS = HERE / "Models"
GAME = HERE.parents[1] / "Assets"
UNITY = GAME / "00.Main/02.Art/Models/MagicRanch"
TAU = math.tau

PALETTE = {
    "Cream": ("F3E4C9", .42, 0), "Porcelain": ("FFEDD0", .26, 0),
    "Jade": ("347C67", .32, 0), "JadeDark": ("24594D", .41, 0),
    "Mint": ("ABD2B5", .31, 0), "MintLight": ("C2DEC5", .32, 0),
    "Honey": ("E8B774", .43, 0), "HoneyLight": ("F4CF93", .45, 0),
    "HoneyShade": ("C69355", .48, 0), "Brass": ("EAB957", .31, .5),
    "Grass": ("8EAE53", .84, 0), "Leaf": ("80AC4F", .5, 0),
    "LeafLight": ("A4C467", .45, 0), "LeafDark": ("638E42", .53, 0),
    "Soil": ("866748", .79, 0), "Stone": ("CDB89A", .64, 0),
    "StoneLight": ("DECBB0", .61, 0), "Hay": ("F5CD77", .62, 0),
    "HayDeep": ("D6A450", .64, 0), "Terracotta": ("CB8865", .55, 0),
    "Water": ("6BDADE", .13, .08), "WaterLight": ("AAF1E8", .26, 0),
    "Globe": ("CFDE9C", .28, 0), "Interior": ("674E36", .83, 0)
}


def linear(channel):
    return channel / 12.92 if channel <= .04045 else ((channel + .055) / 1.055) ** 2.4


def material(name, color, roughness, metal=0):
    rgba = tuple(linear(int(color[i:i+2], 16) / 255) for i in (0, 2, 4)) + (1,)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = rgba
    shader = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metal
    return mat


def group(name, parent=None, at=(0, 0, 0), collection=None):
    obj = bpy.data.objects.new(name, None)
    (collection or parent.users_collection[0]).objects.link(obj)
    obj.parent = parent
    obj.location = at
    obj.empty_display_size = .12
    return obj


def surface(name, parent, vertices, faces, color, smooth=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(data)
    bm.free()
    obj = bpy.data.objects.new(name, data)
    parent.users_collection[0].objects.link(obj)
    obj.parent = parent
    obj.data.materials.append(MATS[color])
    for poly in obj.data.polygons:
        poly.use_smooth = smooth
    return obj


def ring_mesh(name, parent, rings, color, smooth=True):
    count = len(rings[0])
    faces = [tuple(reversed(range(count)))]
    for row in range(len(rings) - 1):
        for col in range(count):
            i = row * count + col
            j = row * count + (col + 1) % count
            faces.append((i, j, j + count, i + count))
    faces.append(tuple(range((len(rings) - 1) * count, len(rings) * count)))
    return surface(name, parent, [p for ring in rings for p in ring], faces, color, smooth)


def rounded_points(w, d, radius, steps=7):
    r = min(radius, w / 2 - .0001, d / 2 - .0001)
    for x, y, angle in (
        (w/2-r, -d/2+r, -math.pi/2), (w/2-r, d/2-r, 0),
        (-w/2+r, d/2-r, math.pi/2), (-w/2+r, -d/2+r, math.pi)
    ):
        for i in range(steps + 1):
            a = angle + math.pi * i / (steps * 2)
            yield x + r * math.cos(a), y + r * math.sin(a)


def rounded_shape(name, parent, at, profiles, color):
    rings = [[(x, y, z) for x, y in rounded_points(w, d, r)] for z, w, d, r in profiles]
    obj = ring_mesh(name, parent, rings, color)
    obj.location = at
    return obj


def board(name, parent, at, size, color, bevel=.045, angle=0):
    w, d, h = size
    b = min(bevel, w * .22, d * .22, h * .33)
    rings = [(-h/2,w-2*b,d-2*b,b),(-h/2+b*.28,w-b*.68,d-b*.68,b*1.35),
             (-h/2+b,w,d,b*1.6),(h/2-b,w,d,b*1.6),
             (h/2-b*.28,w-b*.68,d-b*.68,b*1.35),(h/2,w-2*b,d-2*b,b)]
    obj = rounded_shape(name, parent, at, rings, color)
    obj.rotation_euler.z = angle
    return obj


def pebble(name, parent, at, scale, color, angle=0, tilt=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=1)
    obj = bpy.context.object
    for coll in list(obj.users_collection):
        coll.objects.unlink(obj)
    parent.users_collection[0].objects.link(obj)
    obj.name = name
    obj.parent = parent
    obj.location = at
    obj.scale = scale
    obj.rotation_euler.z = angle
    obj.rotation_euler.y = tilt
    obj.data.materials.append(MATS[color])
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def lathe(name, parent, at, profile, color, segments=40, closed=False):
    rings = [[(r * math.cos(TAU * i / segments), r * math.sin(TAU * i / segments), z)
             for i in range(segments)] for r, z in profile]
    if closed:
        faces = []
        for row in range(len(rings)):
            a,b=row*segments,((row+1)%len(rings))*segments
            for i in range(segments):
                j=(i+1)%segments
                faces.append((a+i,a+j,b+j,b+i))
        obj=surface(name,parent,[p for ring in rings for p in ring],faces,color)
    else:
        obj = ring_mesh(name, parent, rings, color)
    obj.location = at
    return obj


def tube(name, parent, points, radius, color, sides=10):
    pts = [Vector(p) for p in points]
    cross = []
    for i, p in enumerate(pts):
        tangent = (pts[min(i+1, len(pts)-1)] - pts[max(0, i-1)]).normalized()
        axis = Vector((0, 1, 0)) if abs(tangent.y) < .9 else Vector((0, 0, 1))
        u = tangent.cross(axis).normalized()
        v = tangent.cross(u)
        cross.append([tuple(p + radius * (u*math.cos(TAU*j/sides) + v*math.sin(TAU*j/sides))) for j in range(sides)])
    return ring_mesh(name, parent, cross, color)


def column(name, parent, x, y):
    root = group(name, parent, (x, y, 0))
    board("Ivory footing",root,(0,0,.035),(.34,.34,.14),"Cream",.055)
    board("Jade pillar",root,(0,0,.387),(.251,.251,.68),"Jade",.042)
    board("Cushion cap",root,(0,0,.754),(.299,.299,.135),"Mint",.052)
    pebble("Front brass roundel",root,(0,-.126,.61),(.05,.021,.048),"Brass")
    return root


def rail(name, parent, path):
    root = group(name, parent)
    points = [Vector((x, y, 0)) for x, y in path]
    for level, color in ((.385,"Honey"),(.618,"HoneyLight")):
        rings = []
        for i, position in enumerate(points):
            tangent = (points[min(i+1,len(points)-1)] - points[max(0,i-1)]).normalized()
            side = Vector((-tangent.y,tangent.x,0))
            rings.append([tuple(position + side*x + Vector((0,0,level+z)))
                          for x,z in rounded_points(.133,.159,.038,4)])
        ring_mesh("Rounded upper rail" if level > .5 else "Rounded lower rail", root, rings, color)
    return root


def fence_prop(root):
    for x in (-.76,.76):
        column("Fence pillar",root,x,0)
    rail("Fence slats",root,[(-.68,0),(.68,0)])
    for x in (-.23,.24):
        board("Vertical slat",root,(x,.007,.504),(.117,.10,.295),"Honey",.017)


def gate(root):
    board("Rounded lower frame",root,(0,0,.207),(1.02,.13,.128),"Jade",.024)
    for x in (-.431,.431):
        board("Jade jamb",root,(x,0,.444),(.104,.133,.52),"Jade",.025)
    for i in range(5):
        x=(i-2)*.165
        top=.702 + .081*(1-(x/.44)**2)
        board("Ivory gate slat",root,(x,.018,(.263+top)/2),(.149,.077,top-.263),
              "Cream" if i%2 else "Porcelain",.018)
    xvals=[-.445+i*.89/18 for i in range(19)]
    tube("Mint arched gate crest",root,[(x,0,.718+.108*(1-(x/.445)**2)) for x in xvals],.073,"Mint",12)
    for z in (.29,.62):
        board("Raised brass hinge",root,(-.465,-.071,z),(.23,.058,.117),"Brass",.022)
        for x in (-.526,-.407):
            pebble("Hinge rivet",root,(x,-.107,z),(.018,.012,.018),"HoneyLight")
    pebble("Gate latch",root,(.35,-.099,.442),(.079,.064,.076),"Brass")


def deep_tray(root, hay):
    is_feed = hay is not None
    color = "Cream" if is_feed else "Honey"
    height = .25 if is_feed else .185
    rounded_shape("Deep beveled container",root,(0,0,0),[
        (.068,1.28,.736,.125),(.118,1.43,.85,.17),(height-.035,1.50,.928,.19),
        (height+.025,1.51,.927,.19),(height+.062,1.45,.878,.16),
        (height+.052,1.321,.748,.115),(height+.007,1.28,.705,.091),
        (.132,1.205,.641,.10)
    ],color)
    board("Ivory lining",root,(0,0,.149),(1.195,.641,.04),"Porcelain",.054)
    for x in (-.53,.53):
        for y in (-.244,.244):
            board("Jade tray foot",root,(x,y,.052),(.253,.195,.12),"JadeDark",.04)
    if is_feed:
        for x in (-.44,.44):
            board("Mint rim clasp",root,(x,-.445,.249),(.15,.095,.235),"Mint",.036)
            pebble("Brass clasp stud",root,(x,-.50,.237),(.047,.020,.047),"Brass")
        if hay:
            straw(root,(0,0,.178),(.58,.29),67)
    else:
        for x in (-.52,.52):
            points = [(x,.29*math.cos(math.pi*i/19),.245+.19*math.sin(math.pi*i/19)) for i in range(20)]
            tube("Mint tray handle",root,points,.047,"Mint",12)
            for y in (-.29,.29):
                pebble("Brass handle mount",root,(x,y,.258),(.083,.078,.061),"Brass")


def straw(root, at, size, count):
    rng=random.Random(51)
    x,y,z=at
    for i in range(count):
        offset_x=rng.uniform(-size[0],size[0])
        offset_y=rng.uniform(-size[1],size[1])
        angle=rng.uniform(-math.pi,math.pi)
        length=rng.uniform(.10,.28)
        a=(math.cos(angle)*length, math.sin(angle)*length)
        bow=rng.uniform(.025,.08)
        h=z+.043*(1+math.cos(math.pi*offset_x/size[0]))
        tube("Bent straw",root,[(x+offset_x-a[0]*.5,y+offset_y-a[1]*.5,h),
             (x+offset_x,y+offset_y,h+bow),(x+offset_x+a[0]*.5,y+offset_y+a[1]*.5,h+.018)],
             rng.uniform(.009,.020),"Hay" if i%4 else "HayDeep",6)


def badge(root, xyz, scale=1):
    x,y,z=xyz
    for sign in (-1,1):
        pebble("Brass sprout leaf",root,(x+sign*.080*scale,y,z+.064*scale),
               (.096*scale,.024*scale,.047*scale),"Brass",tilt=-sign*.52)
    pebble("Sprout stem",root,(x,y-.008,z),(.029*scale,.023*scale,.049*scale),"Brass")


def bowl(root):
    lathe("Ivory ceramic foot",root,(0,0,0),[(.24,.02),(.278,.027),(.294,.054),(.278,.084),(.24,.09)],"Cream")
    lathe("Rounded mint pottery",root,(0,0,0),[(.226,.072),(.275,.091),(.33,.146),(.353,.216),(.35,.273),
          (.334,.311),(.299,.323),(.269,.297),(.262,.22),(.24,.135),(.195,.12)],"Mint")
    lathe("Dark jade rolled lip",root,(0,0,0),[(.326,.29),(.353,.305),(.361,.337),(.35,.362),
          (.323,.374),(.291,.362),(.28,.342),(.286,.315),(.313,.30)],"Jade",closed=True)
    lathe("Turquoise water fill",root,(0,0,0),[(.259,.258),(.285,.277),(.281,.281),(.218,.276),(.11,.272),(.015,.273)],"Water")
    tube("Water rim caustic",root,[(.204*math.cos(a),.204*math.sin(a),.277) for a in
         [math.pi*.29+i*.070 for i in range(21)]],.005,"WaterLight",8)
    badge(root,(0,-.342,.194),.55)


def clover(root, at, size, phase):
    x,y,z=at
    for k in range(3):
        a=phase+TAU*k/3
        u,v=math.cos(a),math.sin(a)
        pebble("Clover leaf",root,(x+u*size*.48,y+v*size*.48,z+size*.12),
               (size*.66,size*.46,size*.145),("Leaf","LeafLight","LeafDark")[k],a,-.12)
        vein=group("Leaf vein", root,(x,y,z))
        tube("Pressed leaf vein", vein,[(u*t*size,v*t*size,size*(.21+.03*t)) for t in (.3,.56,.79)],
             size*.018,"LeafLight",5)


def planter(root):
    lathe("Planter ceramic foot",root,(0,0,0),[(.405,.015),(.463,.03),(.477,.063),(.45,.091)],"Cream")
    lathe("Terracotta pot",root,(0,0,0),[(.39,.074),(.433,.11),(.46,.313),(.453,.373),(.411,.382),(.377,.33),(.322,.13)],"Terracotta")
    lathe("Honey rim",root,(0,0,0),[(.433,.331),(.474,.342),(.491,.375),(.476,.416),(.433,.429),
          (.406,.42),(.394,.398),(.405,.365)],"HoneyLight",closed=True)
    lathe("Potting soil",root,(0,0,0),[(.366,.34),(.403,.365),(.397,.378),(.13,.382)],"Soil")
    for i in range(12):
        a=TAU*i/12
        tube("Fluted terracotta seam",root,[(.428*math.cos(a),.428*math.sin(a),.123),
             (.46*math.cos(a),.46*math.sin(a),.309)],.009,"Terracotta",6)
    for i,(x,y,h) in enumerate([(-.21,-.12,.23),(.19,-.105,.19),(-.15,.15,.27),(.17,.168,.23),(0,.015,.39)]):
        tube("Clover stem",root,[(x*.68,y*.68,.357),(x,y,.375+h)],.019,"LeafDark",7)
        clover(root,(x,y,.37+h),.15 if i!=4 else .19,i*.73)
    for x in (-.24,.24):
        board("Mint strap",root,(x,-.402,.36),(.15,.074,.166),"Mint",.03)
        pebble("Strap brass rivet",root,(x,-.443,.314),(.046,.022,.046),"Brass")


def lantern(root):
    board("Layered ivory pedestal lower",root,(.25,0,.067),(.54,.49,.134),"Cream",.071)
    board("Layered ivory pedestal upper",root,(.25,0,.143),(.425,.397,.135),"Porcelain",.054)
    board("Jade standing post",root,(.25,0,.587),(.207,.217,.89),"Jade",.039)
    board("Lower brass cuff",root,(.25,0,.218),(.253,.255,.118),"Brass",.029)
    board("Upper brass cuff",root,(.25,0,.978),(.255,.25,.125),"Brass",.028)
    rings = []
    for i in range(25):
        a=math.pi*.5*i/24
        x=-.262+.512*math.cos(a)
        z=1.053+.512*math.sin(a)
        rings.append([(x+u*math.cos(a),v,z+u*math.sin(a))
                      for u,v in rounded_points(.217,.201,.047,5)])
    ring_mesh("Curved jade lantern neck",root,rings,"Jade")
    board("Mint inset at end",root,(-.274,0,1.553),(.171,.206,.198),"Mint",.046)
    board("Brass suspender",root,(-.235,0,1.555),(.114,.237,.219),"Brass",.034)
    pebble("Suspender bolt",root,(-.238,-.121,1.577),(.040,.018,.038),"HoneyLight")
    tube("Brass suspension loop",root,[(-.241+.061*math.cos(TAU*i/24),0,1.393+.076*math.sin(TAU*i/24))
                                      for i in range(25)],.017,"Brass")
    pebble("Glazed seed lantern orb",root,(-.24,0,1.087),(.222,.221,.236),"Globe")
    lathe("Jade crown",root,(-.24,0,0),[(.202,1.211),(.209,1.236),(.173,1.279),
         (.117,1.322),(.091,1.326),(.071,1.31)],"Jade")
    lathe("Brass crown edge",root,(-.24,0,0),[(.192,1.213),(.207,1.214),(.205,1.232),(.192,1.236)],"Brass")
    lathe("Lower ceramic knob",root,(-.24,0,0),[(.075,.838),(.118,.856),(.126,.874),(.118,.904),(.088,.913)],"Jade")


def hutch(root):
    for x in (-.72,.72):
        for y in (-.49,.49):
            board("Ivory raised foot",root,(x,y,.165),(.235,.23,.295),"Cream",.037)
    board("Raised hutch sill",root,(0,0,.316),(1.81,1.448,.16),"Porcelain",.053)
    board("Warm interior floor",root,(0,.007,.426),(1.632,1.312,.075),"HoneyShade",.027)
    for x in (-.773,.773):
        board("Ivory side wall",root,(x,.041,.767),(.131,1.317,.759),"Cream",.028)
        for z in (.57,.815,1.037):
            board("Wall slat groove",root,(x*1.09,.061,z),(.017,1.267,.021),"StoneLight",.003)
    board("Back wall",root,(0,.637,.772),(1.60,.147,.779),"Cream",.03)
    board("Shelter interior shade",root,(0,.543,.728),(1.397,.045,.695),"Interior",.01)
    for x in (-.803,.803):
        for y in (-.605,.6):
            board("Jade corner frame",root,(x,y,.766),(.185,.19,.81),"Jade",.035)
            board("Gold post collar",root,(x,y,1.102),(.204,.205,.095),"Brass",.024)
    for y in (-.66,.667):
        board("Roof sill",root,(0,y,1.112),(1.69,.151,.13),"Jade",.022)
    # Front arch frames a real opening; the roof and the cavity remain separate pieces.
    segments = 24
    outer, inner = [], []
    for i in range(segments + 1):
        a = math.pi * i / segments
        outer.append((.802*math.cos(a),-.638,1.101+.635*math.sin(a)))
        inner.append((.422*math.cos(a),-.638,.918+.303*math.sin(a)))
    for x in (-.632,.632):
        board("Front ivory side panel",root,(x,-.645,.728),(.367,.081,.66),"Cream",.014)
    arch_faces = [(i,i+1,i+segments+2,i+segments+1) for i in range(segments)]
    surface("Arch above doorway",root,outer+inner,arch_faces,"Cream",False)
    surface("Rear arch closure",root,[(x,.674,z) for x,_,z in outer], [tuple(range(len(outer)))],"Mint",False)
    entry = [(-.423,-.709,.454),(-.423,-.709,.917)]
    entry += [(.423*math.cos(math.pi-a*math.pi/24),-.709,.918+.306*math.sin(a*math.pi/24)) for a in range(1,25)]
    entry += [(.423,-.709,.454)]
    tube("Ivory rounded doorway trim",root,entry,.054,"Porcelain",12)
    for j,(start,end) in enumerate([(-.748,-.29),(-.288,.229),(.231,.744)]):
        roof_rows=[]
        for i in range(31):
            a=math.pi*i/30
            roof_rows.append([(.932*math.cos(a),start,1.105+.700*math.sin(a)),
                  (.932*math.cos(a),end,1.105+.700*math.sin(a)),
                  (.846*math.cos(a),end,1.100+.612*math.sin(a)),
                  (.846*math.cos(a),start,1.100+.612*math.sin(a))])
        ring_mesh("Curved mint roof panel",root,roof_rows,"Mint" if j != 1 else "MintLight")
    for y in (-.75,.75):
        tube("Ivory barrel roof edge",root,
             [(.922*math.cos(math.pi*i/34),y,1.105+.687*math.sin(math.pi*i/34)) for i in range(35)],
             .065,"Porcelain",12)
    badge(root,(0,-.665,1.312),.68)
    stair=group("Hutch ramp",root,(0,-1.02,.236))
    stair.rotation_euler.x=math.radians(28)
    board("Ramp plank base",stair,(0,0,0),(.69,.745,.097),"Honey",.027)
    for i in range(5):
        board("Rounded ramp grip",stair,(0,-.312+i*.156,.061),(.665,.045,.038),"HoneyLight",.010)
    for x in (-.355,.355):
        board("Ivory ramp rail",stair,(x,0,.020),(.078,.792,.131),"Cream",.02)
    straw(root,(0,-.370,.441),(.34,.235),34)


def build_ranch(scene):
    collection = bpy.data.collections.new("Magic Ranch — assembly")
    scene.collection.children.link(collection)
    root=group("MagicRanch",collection=collection)
    yard=group("Base and stone entrance",root)
    rounded_shape("Ivory rounded plinth",yard,(0,.43,0),[(-.108,5.39,3.96,.48),(-.078,5.63,4.20,.58),
                  (.026,5.66,4.225,.60),(.070,5.58,4.151,.56),(.083,5.37,3.98,.48)],"Cream")
    rounded_shape("Lime paddock bed",yard,(0,.43,0),[(.078,5.42,4.00,.51),(.138,5.48,4.044,.53),
                  (.174,5.37,3.946,.51),(.178,5.05,3.647,.44)],"Grass")
    for x,y,s,a in [(0,-1.67,.99,.15),(-.234,-1.926,.74,-.21),(.242,-2.129,.80,.08)]:
        board("Entrance stepping stone",yard,(x,y,.047),(.63*s,.359*s,.11),"StoneLight" if x else "Stone",.086,a)
    pads=group("Three magic worker pads",root)
    for x,y in [(-1.58,-3.34),(0,-2.85),(1.58,-3.34)]:
        rounded_shape("Rounded mint seat frame",pads,(x,y,0),[(.006,1.03,.925,.18),(.026,1.087,.977,.22),
                      (.064,1.04,.925,.205)],"Mint")
        rounded_shape("Ivory seat surface",pads,(x,y,0),[(.06,.854,.755,.144),(.073,.83,.729,.14)],"Porcelain")
    rear=group("Hutch with stairs and arched entry",root,(-1.38,1.34,.178))
    hutch(rear)
    lighting=group("Freestanding seed lantern",root,(1.55,1.70,.178))
    lantern(lighting)
    vessel=group("Water bowl",root,(-1.95,-.86,.178)); bowl(vessel)
    vase=group("Clover planter",root,(2.03,.105,.177)); planter(vase)
    hay=group("Hay bed",root,(.84,-.31,.178))
    pebble("Soil patch",hay,(0,0,.012),(.529,.434,.028),"Soil")
    straw(hay,(0,0,.057),(.42,.34),95)
    decoration=group("Clover and grass edging",root)
    for x,y,size in [(-2.26,1.05,.086),(-2.29,.25,.107),(1.89,1.26,.087),(1.54,-1.15,.082),
                     (-.94,-1.035,.097),(.21,1.80,.096),(-1.59,-1.23,.092)]:
        clover(decoration,(x,y,.179),size,x*3)
    rng=random.Random(47)
    for x,y in [(-2.36,.42),(-2.04,1.80),(-.98,1.91),(-.59,.91),
                (.45,1.96),(2.22,1.22),(2.31,.60),(1.84,-.66),(-1.45,-1.20),(-.60,-1.19)]:
        for i in range(4):
            a=rng.uniform(0,TAU)
            length=rng.uniform(.055,.16)
            height=rng.uniform(.055,.102)
            pebble("Tapered grass tuft",decoration,(x+.032*math.cos(a),y+.032*math.sin(a),.179+height/2),
                   (length*.62,.027,height*.71),"LeafLight" if i%3==0 else "Leaf",a, -.65)
    fence=group("Paddock perimeter",root,(0,0,.145))
    points=[(.61,-1.391),(1.61,-1.391),(2.46,-1.13),(2.54,-.14),(2.54,1.30),
            (2.24,2.277),(1.25,2.33),(0,2.33),(-1.25,2.33),(-2.24,2.277),
            (-2.54,1.30),(-2.54,-.14),(-2.46,-1.13),(-1.61,-1.391),(-.61,-1.391)]
    for x,y in points:
        column("Paddock pillar",fence,x,y)
    for i,(a,b) in enumerate(zip(points,points[1:])):
        x,y=a; u,v=b
        mid=((x+u)*.5,(y+v)*.5)
        if i in (1,4,9,12):
            mid=(mid[0]*1.029,mid[1]*1.039)
        rail("Perimeter bay",fence,[a,mid,b])
    door=group("Mint swing gate",root,(-.57,-1.399,.145))
    # The open gate stays on its hinge and leaves the front approach clear in game.
    door.rotation_euler.z=math.radians(66)
    gate(group("Gate leaf",door,(.515,0,0)))
    feed_bench=group("Feed and live animal tray",root,(2.28,-2.10,.26))
    board("Feed teal stand",feed_bench,(0,0,-.132),(.86,.61,.265),"JadeDark",.069)
    deep_tray(feed_bench,False)
    harvest_bench=group("Harvest tray",root,(-2.28,-2.10,.26))
    board("Harvest teal stand",harvest_bench,(0,0,-.132),(.86,.61,.265),"JadeDark",.069)
    deep_tray(harvest_bench,None)
    anchors=group("Gameplay anchors",root)
    for name,at in {
        "Intake": (2.28,-2.10,.43), "Harvest": (-2.28,-2.10,.43),
        "Home1": (-1.26,.19,.184), "Home2": (.265,1.064,.184), "Home3": (1.34,.79,.184),
        "Nursery": (-.55,-.71,.184), "Lantern": (1.31,1.70,1.265),
    }.items():
        group("Anchor_"+name,anchors,at)
    return root


def build_decorations(scene):
    shelf=bpy.data.collections.new("Reusable ranch decoration collections")
    scene.collection.children.link(shelf)
    specs=[
        ("Fence Section",(-2.65,1.3,0),fence_prop),
        ("Hay Feeding Trough",(0,1.3,0),lambda root:deep_tray(root,True)),
        ("Ceramic Water Bowl",(2.65,1.3,0),bowl),
        ("Clover Planter",(-2.65,-1.05,0),planter),
        ("Seed Lantern",(0,-1.05,0),lantern),
        ("Harvest Tray",(2.65,-1.05,0),lambda root:deep_tray(root,None)),
    ]
    for name,pos,build in specs:
        collection=bpy.data.collections.new(name)
        shelf.children.link(collection)
        collection.asset_mark()
        collection.instance_offset=pos
        obj=group(name,collection=collection)
        build(obj)
        obj.location=pos


def setup_studio(scene, target, camera_at, width, transparent=False):
    studio=bpy.data.collections.new(scene.name+" — render studio")
    scene.collection.children.link(studio)
    camera=bpy.data.objects.new("Orthographic camera",bpy.data.cameras.new("Orthographic camera"))
    studio.objects.link(camera)
    camera.location=camera_at
    camera.rotation_euler=(Vector(target)-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.type="ORTHO"
    camera.data.ortho_scale=width
    scene.camera=camera
    world=bpy.data.worlds.new(scene.name+" — fill")
    world.use_nodes=True
    node=next(n for n in world.node_tree.nodes if n.type=="BACKGROUND")
    node.inputs["Color"].default_value=(.51,.56,.65,1)
    node.inputs["Strength"].default_value=.32
    scene.world=world
    for name,where,power,size,color in [
        ("Warm key",(-3,-5,9),1230,7,(1,.88,.74)),
        ("Soft sky",(6,-1,6),790,6,(.75,.86,1)),
        ("Warm rim",(0,6,7),1450,5,(1,.90,.73))]:
        light=bpy.data.lights.new(name,"AREA")
        light.energy=power
        light.shape="DISK"
        light.size=size
        light.color=color
        obj=bpy.data.objects.new(name,light)
        studio.objects.link(obj)
        obj.location=where
        obj.rotation_euler=(Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()
    if not transparent:
        ground=group("Studio floor",collection=studio)
        board("Seamless warm grey background",ground,(0,0,-.057),(180,180,.10),"Studio",.03)
    scene.render.engine="CYCLES"
    scene.cycles.samples=20
    scene.cycles.use_denoising=True
    scene.render.film_transparent=transparent
    scene.render.image_settings.file_format="PNG"
    scene.render.image_settings.color_mode="RGBA" if transparent else "RGB"
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform="AgX"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space=area.spaces.active
                space.region_3d.view_distance=10
                space.region_3d.view_location=target
                space.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
                space.shading.color_type="MATERIAL"


def export_assembled_fbx(scene, assembly, path, prefix="Ranch"):
    bpy.context.window.scene=scene
    bpy.context.view_layer.update()
    depsgraph=bpy.context.evaluated_depsgraph_get()
    export=bpy.data.collections.new("Temporary FBX export")
    scene.collection.children.link(export)
    root=group(prefix+"Model",collection=export)
    for part in assembly.children:
        if part.name == "Gameplay anchors":
            for anchor in part.children:
                group("Runtime_"+anchor.name,root,tuple(anchor.matrix_world.translation))
            continue
        meshes=[obj for obj in part.children_recursive if obj.type=="MESH"]
        if not meshes:
            continue
        mesh_name=prefix+"Mesh_"+part.name
        merged=bpy.data.objects.new(mesh_name,bpy.data.meshes.new(mesh_name))
        export.objects.link(merged)
        bpy.ops.object.select_all(action="DESELECT")
        for obj in meshes:
            data=bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph))
            if obj.matrix_world.to_3x3().determinant()<0:
                data.flip_normals()
            data.transform(obj.matrix_world)
            copy=bpy.data.objects.new(obj.name+" export",data)
            export.objects.link(copy)
            copy.select_set(True)
        merged.select_set(True)
        bpy.context.view_layer.objects.active=merged
        bpy.ops.object.join()
        merged.parent=root
    bpy.ops.object.select_all(action="DESELECT")
    for obj in export.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward="-Z",axis_up="Y",
        bake_anim=False,add_leaf_bones=False,object_types={"MESH","EMPTY"},mesh_smooth_type="FACE")
    for obj in list(export.objects):
        bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.collections.remove(export)


def render(scene,path,width,height):
    scene.render.resolution_x=width
    scene.render.resolution_y=height
    scene.render.filepath=str(path)
    bpy.context.window.scene=scene
    bpy.ops.render.render(write_still=True)


def main():
    global MATS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    MODELS.mkdir(exist_ok=True)
    MATS={name:material("Ranch_"+name,*values) for name,values in PALETTE.items()}
    MATS["Studio"]=material("Warm grey background","CFC5B9",.86)
    ranch=bpy.context.scene
    ranch.name="Magic Ranch"
    assembly=build_ranch(ranch)
    setup_studio(ranch,(0,-.35,.28),(6.2,-9.8,7.8),8.65)
    ranch.render.resolution_x=1280
    ranch.render.resolution_y=1060
    decor=bpy.data.scenes.new("Ranch Decorations")
    bpy.context.window.scene=decor
    build_decorations(decor)
    setup_studio(decor,(0,.0,.38),(.8,-9.0,9.6),8.7)
    decor.render.resolution_x=1240
    decor.render.resolution_y=850
    bpy.context.window.scene=ranch
    export_assembled_fbx(ranch,assembly,UNITY / "Magic Ranch.fbx")
    (UNITY / "Ranch Palette.json").write_text(json.dumps({"colors": [
        {"name":"Ranch_"+name,"hex":color,"roughness":roughness,"metallic":metal}
        for name,(color,roughness,metal) in PALETTE.items()
    ]}, indent=2)+"\n",encoding="utf-8")
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS / "MagicRanch.blend"))
    if "--render" in sys.argv:
        render(ranch,MODELS / "MagicRanchPreview.png",1280,1060)
        render(decor,MODELS / "RanchDecorationsPreview.png",1240,850)
        icon=bpy.data.scenes.new("Transparent construction icon")
        icon.collection.children.link(assembly.users_collection[0])
        setup_studio(icon,(0,-.30,.43),(4.3,-8.4,8.2),7.65,True)
        destination = MODELS / "ModelPreviews"
        destination.mkdir(exist_ok=True)
        render(icon,destination / "BuildRanch.png",320,320)


if __name__ == "__main__":
    main()
