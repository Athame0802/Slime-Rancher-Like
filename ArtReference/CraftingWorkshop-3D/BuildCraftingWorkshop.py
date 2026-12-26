"""Author the workshop, its six modular props, and the construction preview in Blender."""

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.with_name("MagicRanch-3D")))
import BuildMagicRanch as art
from BuildMagicRanch import board, group, lathe, pebble, ring_mesh, rounded_points, rounded_shape, surface, tube

MODELS = HERE / "Models"
ASSETS = HERE.parents[1] / "Assets"
UNITY = ASSETS / "00.Main/02.Art/Models/CraftingWorkshop"
MODEL_PREVIEWS = MODELS / "ModelPreviews"
TAU = math.tau
PALETTE = {
    "Ivory": ("F3E3C8", .35, 0), "LightIvory": ("FFF1D9", .31, 0),
    "Shade": ("A98B64", .55, 0), "Jade": ("32765E", .33, 0),
    "DeepJade": ("235445", .36, 0), "Mint": ("AACFB4", .29, 0),
    "PaleMint": ("C4DDC4", .37, 0), "Sage": ("9FAD72", .76, 0),
    "Wood": ("E2AC6D", .40, 0), "LightWood": ("EDBC7E", .43, 0),
    "WoodEdge": ("B87D4E", .50, 0), "Brass": ("E7B554", .28, .55),
    "Clay": ("C88360", .48, 0), "DarkClay": ("A4654B", .53, 0),
    "Steel": ("B7BEB1", .27, .60), "DarkGap": ("69513C", .74, 0),
    "GlassTint": ("BDD1B3", .19, .04)
}


def collar(name, root, at, size):
    board(name,root,at,size,"Brass",.049)
    x,y,z=at
    for offset in (-.22,.22):
        pebble("Brass collar pin",root,(x+offset*size[0]*2,y-size[1]/2,z),
               (.048,.022,.047),"Brass")


def turned_x(name, root, at, profile, color, angle=0):
    obj=lathe(name,root,at,profile,color,24)
    obj.rotation_euler.y=math.pi/2
    obj.rotation_euler.z=angle
    return obj


def curved_press(press):
    for x in (-.38,.38):
        for y in (-.25,.25):
            board("Ivory foot",press,(x,y,.046),(.176,.166,.103),"Ivory",.038)
    board("Jade metal base",press,(0,0,.123),(1.02,.735,.148),"Jade",.055)
    board("Ivory skirt",press,(0,0,.203),(.984,.679,.094),"LightIvory",.035)
    board("Replaceable work pad",press,(.10,-.027,.279),(.635,.53,.094),"Wood",.055)
    for x in (-.128,.328):
        for y in (-.212,.154):
            pebble("Bed pin",press,(x,y,.329),(.044,.043,.017),"Brass")
    bends=[(-.34,.232),(-.35,.331),(-.351,.457),(-.341,.591),(-.319,.694),(-.285,.76),(-.24,.814),
           (-.174,.854),(-.10,.877),(-.022,.885),(.078,.882)]
    cross=[]
    for i,(x,z) in enumerate(bends):
        x0,z0=bends[max(0,i-1)]
        x1,z1=bends[min(len(bends)-1,i+1)]
        normal=Vector((z1-z0,0,x0-x1)).normalized()
        cross.append([(x+normal.x*a,y,.0+z+normal.z*a) for a,y in rounded_points(.184,.294,.055,6)])
    ring_mesh("Ivory curved cast frame",press,cross,"Ivory")
    board("Jade frame gusset",press,(-.347,-.148,.356),(.16,.055,.257),"Jade",.034)
    for z in (.298,.424):
        pebble("Casting bolt",press,(-.346,-.184,z),(.036,.018,.036),"Brass")
    axis=group("Press ram",press,(.099,-.012,0))
    lathe("Round jade ram guides",axis,(0,0,0),[(.151,.879),(.167,.90),(.166,.997),(.135,1.02)],"Jade")
    lathe("Upper capped column",axis,(0,0,0),[(.10,1.012),(.108,1.091),(.098,1.143),(.079,1.159)],"Jade")
    lathe("Brass ram rod",axis,(0,0,0),[(.052,.549),(.067,.562),(.066,.884),(.056,.896)],"Brass")
    lathe("Ivory round die",axis,(0,0,0),[(.106,.486),(.131,.498),(.137,.538),(.118,.559)],"LightIvory")
    lathe("Brass tension cap",axis,(0,0,0),[(.099,1.158),(.129,1.170),(.130,1.197),(.109,1.215)],"Brass")
    lever=group("Pivoting brass handle",press,(.072,-.172,1.065))
    pebble("Lever pivot",lever,(0,0,0),(.102,.060,.102),"Brass")
    tube("Curved lever",lever,[(.007,-.026,.016),(.111,-.034,.028),(.242,-.039,.070),
         (.364,-.041,.118),(.425,-.039,.142)],.041,"Brass",12)
    pebble("Rounded mint grip",lever,(.438,-.041,.149),(.17,.068,.065),"Mint",tilt=-.31)


def assembly_jig(jig):
    for x in (-.467,.467):
        for y in (-.31,.31):
            board("Ivory foot",jig,(x,y,.036),(.189,.166,.096),"Ivory",.041)
    board("Honey assembly frame",jig,(0,0,.144),(1.225,.912,.178),"Wood",.062)
    board("Recessed jade border",jig,(0,.011,.242),(.948,.683,.040),"Jade",.026)
    board("Pale assembly mat",jig,(0,.011,.259),(.832,.566,.020),"PaleMint",.025)
    for x in (-.489,.489):
        y = -.183 if x > 0 else .149
        board("Brass clamp rail",jig,(x,y,.27),(.147,.392,.057),"Brass",.025)
        board("Guide channel",jig,(x,y,.301),(.049,.236,.008),"DarkGap",.01)
        board("Adjustable clamp",jig,(x,y+.069,.332),(.161,.098,.071),"Brass",.021)
        lathe("Clamp screw",jig,(x,y+.068,0),[(.027,.362),(.035,.37),(.035,.428),(.027,.437)],"Brass",16)
        for angle in (0,math.pi/2):
            board("Mint grip wing",jig,(x,y+.068,.448),(.143,.054,.052),"Mint",.019,angle=angle)
    handle=[(-.21*math.cos(math.pi*i/20),.398,.229+.144*math.sin(math.pi*i/20)) for i in range(21)]
    tube("Jade lifting handle",jig,handle,.046,"Jade",12)
    for x in (-.211,.211):
        board("Ivory handle mount",jig,(x,.398,.251),(.115,.102,.072),"Ivory",.022)


def perforated_panel(root,w,h,cols,rows):
    # Adjacent cells share their outer corners. The front and back rims of each
    # circular hole are bridged, so this is real through-hole geometry.
    vertices, faces, lookup = [], [], {}
    dx,dz=w/cols,h/rows
    radius=min(dx,dz)*.147
    thickness=.083
    count=16

    def vertex(x,y,z):
        position=(round(x,6),round(y,6),round(z,6))
        if position not in lookup:
            lookup[position]=len(vertices)
            vertices.append(position)
        return lookup[position]

    for col in range(cols):
        for row in range(rows):
            cx=(col+.5)*dx-w/2
            cz=(row+.5)*dz
            loops=[[],[],[],[]]
            for i in range(count):
                a=TAU*i/count
                u,v=math.cos(a),math.sin(a)
                factor=1/max(abs(u),abs(v))
                ox,oz=cx+u*factor*dx/2,cz+v*factor*dz/2
                ix,iz=cx+u*radius,cz+v*radius
                for loop,p in zip(loops,[(ox,-thickness/2,oz),(ix,-thickness/2,iz),
                                          (ox,thickness/2,oz),(ix,thickness/2,iz)]):
                    loop.append(vertex(*p))
            outer,inner,back,back_inner=loops
            for i in range(count):
                j=(i+1)%count
                faces.extend([(outer[i],outer[j],inner[j],inner[i]),(back[j],back[i],back_inner[i],back_inner[j]),
                              (inner[i],inner[j],back_inner[j],back_inner[i])])
                ax,_,az=vertices[outer[i]]
                bx,_,bz=vertices[outer[j]]
                edge=(abs(ax-bx)<.00001 and abs(abs(ax)-w/2)<.00001) or (
                    abs(az-bz)<.00001 and (az<.00001 or abs(az-h)<.00001))
                if edge:
                    faces.append((outer[j],outer[i],back[i],back[j]))
    return surface("Ivory board with drilled holes",root,vertices,faces,"Ivory",False)


def tool_board(root, width=1.64, height=1.20):
    panel=group("Drilled pegboard",root,(0,0,.111))
    perforated_panel(panel,width-.12,height-.103,9 if width<2 else 15,6)
    rim=[(-width/2,0,.108),(-width/2,0,height-.148),(-width/2+.025,0,height-.064),
         (-width/2+.104,0,height+.006),(width/2-.104,0,height+.006),
         (width/2-.025,0,height-.064),(width/2,0,height-.148),(width/2,0,.108)]
    tube("Jade rounded pegboard frame",root,rim,.055,"Jade",12)
    board("Lower jade frame",root,(0,.005,.103),(width+.109,.122,.143),"Jade",.032)
    for x in (-width/2,width/2):
        board("Ivory foot",root,(x,0,.048),(.235,.352,.094),"Ivory",.040)
        board("Mint foot clasp",root,(x,-.003,.306),(.134,.153,.157),"Mint",.030)
        pebble("Brass foot rivet",root,(x,-.087,.305),(.031,.014,.030),"Brass")
    y=-.104
    z=height*.80
    hang=[-.33*width,-.12*width,.102*width,.326*width]
    for x in hang:
        tube("Peg hook",root,[(x,-.028,z+.025),(x,-.125,z+.026),(x,-.156,z-.009),
                             (x,-.146,z-.054)],.018,"Brass",10)
        pebble("Brass hook mount",root,(x,-.058,z+.039),(.04,.023,.041),"Brass")
    x=hang[0]
    turned_x("Mint mallet head",root,(x-.15,y-.066,z-.104),
             [(.081,0),(.099,.025),(.098,.276),(.081,.302)],"Mint")
    tube("Mallet handle",root,[(x+.014,y-.086,z-.112),(x+.01,y-.076,z-.237),
                              (x-.022,y-.07,z-.417)],.038,"Wood",12)
    x=hang[1]
    board("Brush handle",root,(x,y-.035,z-.15),(.064,.046,.271),"Jade",.017)
    board("Brass ferrule",root,(x,y-.035,z-.32),(.156,.065,.086),"Brass",.014)
    for i in range(9):
        board("Brush bristle bundle",root,(x+(i-4)*.015,y-.035,z-.410),(.016,.042,.108),
              "LightIvory",.005)
    x=hang[2]
    board("Beech ruler",root,(x,y-.034,z-.228),(.112,.052,.425),"LightWood",.020)
    for i in range(10):
        board("Ruler etched notch",root,(x-.041+(i%3)*.007,y-.062,z-.097-.032*i),
              (.038-(i%3)*.012,.004,.007),"WoodEdge",.001)
    x=hang[3]
    for sign in (-1,1):
        tube("Round nose plier jaw",root,[(x,y-.042,z-.142),(x+sign*.067,y-.041,z-.063),
                                         (x+sign*.051,y-.043,z+.012)],.028,"Steel",10)
        tube("Jade plier grip",root,[(x,y-.055,z-.142),(x+sign*.051,y-.063,z-.223),
                                    (x+sign*.091,y-.084,z-.325),(x+sign*.105,y-.084,z-.373)],.038,"DeepJade",10)
    pebble("Brass plier pivot",root,(x,y-.091,z-.139),(.048,.023,.045),"Brass")


def material_bin(root, filled=False):
    for x in (-.332,.332):
        for y in (-.267,.267):
            board("Deep teal box foot",root,(x,y,.043),(.165,.153,.098),"DeepJade",.03)
    rounded_shape("Deep ivory material container",root,(0,0,0),[
        (.09,.77,.636,.092),(.147,.817,.697,.113),(.732,.881,.749,.113),(.781,.887,.754,.122),
        (.814,.839,.701,.111),(.805,.740,.611,.107),(.758,.696,.582,.09),
        (.201,.641,.55,.074)
    ],"Ivory")
    rounded_shape("Mint bottom metal strap",root,(0,0,0),[
        (.11,.809,.66,.092),(.143,.847,.705,.105),(.22,.847,.705,.105),(.235,.816,.682,.09)
    ],"Mint")
    for x in (-.36,.36):
        board("Mint folded corner strap",root,(x,-.346,.697),(.167,.111,.217),"Mint",.025)
        pebble("Round brass strap bolt",root,(x,-.406,.712),(.043,.018,.041),"Brass")
        pebble("Lower brass strap bolt",root,(x,-.356,.179),(.026,.014,.028),"Brass")
    if not filled:
        return
    stock=board("Square timber blank",root,(-.195,.052,.556),(.237,.22,.647),"Wood",.020)
    stock.rotation_euler.x=math.radians(12)
    spun=turned_x("Round timber blank",root,(.147,-.104,.417),
                  [(.205,0),(.225,.021),(.226,.128),(.204,.154)],"LightWood",angle=math.pi/2)
    spun.rotation_euler.x=.19


def trays(root):
    for x in (-.51,.51):
        for y in (-.257,.257):
            board("Jade tray footing",root,(x,y,.059),(.194,.174,.121),"Jade",.038)
    rounded_shape("Honey hand-tray rim",root,(0,0,0),[
        (.085,1.227,.743,.123),(.126,1.376,.86,.146),(.204,1.404,.896,.172),
        (.241,1.377,.869,.163),(.251,1.263,.75,.113),(.218,1.186,.681,.108),
        (.136,1.166,.656,.094)
    ],"Wood")
    board("Ivory tray insert",root,(0,0,.145),(1.176,.663,.043),"LightIvory",.036)
    for x in (-.503,.503):
        tube("Arched mint carry handle",root,[(x,.274*math.cos(math.pi*i/20),
              .232+.169*math.sin(math.pi*i/20)) for i in range(21)],.046,"Mint",12)
        for y in (-.274,.274):
            pebble("Brass handle collar",root,(x,y,.237),(.079,.076,.05),"Brass")


def cabinet(root, compact=False):
    w=3.53 if compact else 1.31
    h=.40 if compact else .92
    d=.57 if compact else .631
    rows=1 if compact else 2
    columns=3 if compact else 2
    board("Clay cabinet carcass",root,(0,.024,h*.51),(w-.136,d-.05,h*.82),"DarkClay",.038)
    board("Ivory cabinet cap",root,(0,0,h-.023),(w,d+.05,.113),"Ivory",.049)
    board("Ivory cabinet plinth",root,(0,0,.066),(w,d+.040,.113),"Ivory",.041)
    for side in (-1,1):
        x=side*(w/2-.073)
        board("Teal cabinet upright",root,(x,-d*.38,h*.5),(.14,.168,h-.12),"Jade",.033)
        board("Mint collar on cabinet top",root,(x,0,h-.006),(.198,d+.08,.132),"Mint",.045)
        pebble("Brass collar screw",root,(x,-d*.56,h-.018),(.044,.023,.041),"Brass")
    avail=w-.333
    drawer_w=avail/columns-.025
    drawer_h=(h-.207)/rows-.017
    for row in range(rows):
        for col in range(columns):
            x=(col-(columns-1)*.5)*avail/columns
            z=.126+drawer_h/2+row*((h-.207)/rows)
            opened=not compact and row==0 and col==1
            slide=group("Front drawer pulled open" if opened else "Drawer",root,(x,-.229 if opened else 0,z))
            if opened:
                board("Drawer bottom",slide,(0,-.146,-drawer_h*.44),(drawer_w-.024,.398,.050),"DarkClay",.024)
                for side in (-1,1):
                    board("Drawer inner side",slide,(side*(drawer_w/2-.036),-.151,.0),(.073,.377,drawer_h-.045),"Clay",.024)
            board("Rounded terracotta drawer face",slide,(0,-d*.439,0),(drawer_w,.106,drawer_h),"Clay",.035)
            pebble("Brass drawer pull",slide,(0,-d*.439-.077,0),(.051,.040,.050),"Brass")


def canopy(root):
    width=4.61
    for idx,(y0,y1) in enumerate([(.575,.997),(1.00,1.421),(1.423,1.836)]):
        rings=[]
        for i in range(39):
            x=-width*.5+i*width/38
            z=2.608+.517*(1-(2*x/width)**2)
            rings.append([(x,y0,z),(x,y1,z),(x,y1,z-.109),(x,y0,z-.109)])
        ring_mesh("Mint curved canopy panel",root,rings,"Mint" if idx!=1 else "PaleMint")
    for y in (.554,1.842):
        tube("Rounded canopy edge",root,[(-width*.5+i*width/38,y,2.577+.517*(1-(-1+i/19)**2))
              for i in range(39)],.058,"Mint",12)


def build_workshop(scene):
    collection=bpy.data.collections.new("Crafting workshop — editable build parts")
    scene.collection.children.link(collection)
    root=group("CraftingWorkshop",collection=collection)
    base=group("01 Foundation",root)
    rounded_shape("Ivory beveled foundation",base,(0,0,0),[
        (-.067,5.28,4.02,.41),(-.022,5.45,4.24,.45),(.064,5.43,4.22,.46),(.093,5.3,4.08,.42)
    ],"Ivory")
    rounded_shape("Sage worksite inset",base,(0,0,0),[
        (.079,5.17,3.95,.41),(.112,5.19,3.97,.42),(.132,5.12,3.88,.40)
    ],"Sage")
    frame=group("02 Legs and apron",root)
    for x in (-1.73,1.73):
        for y in (-.87,.29):
            board("Ivory square foot block",frame,(x,y,.205),(.363,.337,.156),"Ivory",.053)
            board("Jade bench leg",frame,(x,y,.592),(.262,.275,.771),"Jade",.047)
            board("Jade joinery brace",frame,(x,y-.07,.841),(.356,.311,.301),"Jade",.069)
            pebble("Visible bench rivet",frame,(x,y-.232,.845),(.048,.022,.048),"Brass")
    for y in (-.837,.245):
        board("Ivory bench apron",frame,(0,y,.91),(3.59,.137,.199),"Ivory",.036)
    rear=group("03 Rear columns",root)
    for x in (-1.994,1.994):
        board("Ivory column foundation shoe",rear,(x,1.316,.234),(.435,.433,.217),"Ivory",.065)
        board("Dark jade lower column cuff",rear,(x,1.316,.380),(.369,.369,.149),"DeepJade",.048)
        board("Thick deep jade column",rear,(x,1.316,1.435),(.317,.322,2.18),"Jade",.055)
        collar("Warm brass column collar",rear,(x,1.316,2.385),(.379,.405,.18))
        board("Upper mint cap",rear,(x,1.316,2.549),(.373,.370,.198),"Mint",.039)
    wall=group("04 Rear plank wall",root)
    for i in range(10):
        board("Warm ivory rear plank",wall,(0,1.425,.277+i*.228),(3.75,.128,.217),"Ivory" if i%3 else "LightIvory",.018)
    board("Rear jade cross rail",wall,(0,1.507,.63),(4.12,.10,.152),"Jade",.029)
    for x in (-1.40,-.63,.016,.622,1.397):
        pebble("Rear brass joint pin",wall,(x,1.567,.622),(.027,.013,.027),"Brass")
    top=group("05 Honey wood worktop",root)
    board("Main honey-wood work surface",top,(0,-.361,1.11),(4.23,1.696,.197),"Wood",.075)
    for i in range(5):
        board("Flush wood boards",top,(0,-1.016+i*.32,1.210),(3.985,.314,.041),
              "LightWood" if i in (0,3) else "Wood",.009)
    for side in (-1,1):
        board("Rounded bench breadboard end",top,(side*2.001,-.361,1.196),(.24,1.666,.093),"LightWood",.046)
    storage=group("06 Terracotta drawer bank",root,(0,.779,1.235))
    cabinet(storage,compact=True)
    board("Narrow supply shelf",storage,(0,-.031,.489),(3.80,.621,.150),"Wood",.046)
    tools=group("07 Ivory tool board",root,(0,1.175,1.761))
    tool_board(tools,3.70,.751)
    cap=group("08 Mint canopy panels",root)
    canopy(cap)
    press=group("09 Small tabletop press",root,(-1.162,-.461,1.221))
    curved_press(press)
    jig=group("10 Assembly jig",root,(1.034,-.494,1.225))
    assembly_jig(jig)
    feed=group("11 Ivory materials bin",root,(-1.957,-1.59,.13))
    material_bin(feed)
    tray=group("12 Finished goods tray",root,(1.896,-1.572,.13))
    trays(tray)
    shelf=group("13 Spool and parts pot",root,(0,0,1.801))
    for z in (.027,.256):
        lathe("Spool wood flange",shelf,(-1.35,.625,z),[(.087,0),(.134,.015),(.133,.046),(.118,.055)],"Wood",24)
    lathe("Twine spool",shelf,(-1.35,.625,0),[(.091,.062),(.098,.073),(.095,.253),(.084,.262)],"Ivory",24)
    tube("Wound twine",shelf,[(-1.35+.096*math.cos(i*TAU/17),.625+.096*math.sin(i*TAU/17),.068+i*.0017)
       for i in range(103)],.006,"LightIvory",7)
    lathe("Glazed supply pot",shelf,(1.47,.675,0),[(.087,.004),(.114,.016),(.124,.057),(.122,.21),
          (.102,.253),(.085,.263),(.075,.232),(.076,.053)],"GlassTint",28)
    lathe("Brass supply cap",shelf,(1.47,.675,0),[(.094,.241),(.107,.256),(.106,.285),(.097,.294)],"Brass",28)
    anchors=group("Gameplay anchors",root)
    group("Anchor_Intake",anchors,(-1.957,-1.59,.894))
    group("Anchor_Harvest",anchors,(1.896,-1.572,.283))
    return root


def build_props(scene):
    shelf=bpy.data.collections.new("Workshop decoration assets")
    scene.collection.children.link(shelf)

    def nested_bins(root):
        material_bin(root,filled=True)
        small=group("Short crate",root,(.72,-.46,0))
        small.scale=(.69,.70,.59)
        material_bin(small)

    for name,at,fn in (
        ("Bench Press",(-2.48,1.18,0),curved_press),
        ("Assembly Jig",(0,1.10,0),assembly_jig),
        ("Tool Pegboard",(2.48,1.18,0),tool_board),
        ("Material Bins",(-2.72,-1.04,0),nested_bins),
        ("Parts Cabinet",(0,-1.19,0),cabinet),
        ("Finished Goods Tray",(2.48,-1.19,0),trays)
    ):
        collection=bpy.data.collections.new(name)
        shelf.children.link(collection)
        collection.asset_mark()
        collection.instance_offset=at
        asset=group(name,at=at,collection=collection)
        fn(asset)


def construction_preview(model):
    scene=bpy.data.scenes.new("Construction Preview")
    bpy.context.window.scene=scene
    collection=bpy.data.collections.new("Assembly preview — linked meshes")
    scene.collection.children.link(collection)
    root=group("Workshop construction",collection=collection)
    parts=sorted((part for part in model.children if part.name!="Gameplay anchors"),key=lambda obj:obj.name)
    for i,part in enumerate(parts):
        track=group(part.name+" motion",root)
        rest=part.location.copy()
        rotation=part.rotation_euler.copy()
        clones={part:track}
        for source in part.children_recursive:
            clone=source.copy()
            collection.objects.link(clone)
            clone.parent=clones[source.parent]
            clones[source]=clone
        start=3+i*8
        landing=start+18
        settled=landing+13
        x=.34*math.sin(i*2.4)
        y=.29*math.cos(i*2.4)
        track.location=rest+Vector((x,y,1.67+.32*(i<8)))
        track.rotation_euler.x=rotation.x+.14
        track.rotation_euler.z=rotation.z+.11*math.cos(i*.9)
        track.scale=(.001,.001,.001)
        track.keyframe_insert("scale",frame=max(1,start-1))
        track.scale=(1,1,1)
        for channel in ("location","rotation_euler","scale"):
            track.keyframe_insert(channel,frame=start)
        track.location=rest
        track.rotation_euler=rotation
        for channel in ("location","rotation_euler"):
            track.keyframe_insert(channel,frame=landing)
        track.location=rest+Vector((0,0,.045))
        track.keyframe_insert("location",frame=landing+4)
        track.location=rest
        track.keyframe_insert("location",frame=settled)
    scene.frame_start=1
    scene.frame_end=145
    scene.render.fps=30
    scene.frame_set(145)
    art.setup_studio(scene,(0,-.15,.99),(6.1,-9.4,6.85),7.78)
    scene.render.resolution_x=940
    scene.render.resolution_y=870
    return scene


def alloy(root):
    rounded_shape("Warm alloy casting",root,(0,0,0),[
        (.006,.469,.285,.035),(.038,.507,.316,.049),(.121,.448,.273,.039),(.143,.414,.24,.034)
    ],"Brass")
    board("Small cooled seam",root,(0,0,.146),(.332,.029,.008),"WoodEdge",.005,angle=.15)


def wire(root):
    lathe("Beech wire spool hub",root,(0,0,0),[(.124,.014),(.151,.028),(.147,.047),
         (.112,.056),(.112,.227),(.148,.238),(.147,.265),(.118,.279)],"Wood",24)
    tube("Copper wire winding",root,[(.115*math.cos(TAU*i/20),.115*math.sin(TAU*i/20),.067+i*.00151)
         for i in range(102)],.013,"Brass",7)
    lathe("Upper brass socket",root,(0,0,0),[(.067,.267),(.069,.282),(.048,.29)],"Brass",20)


def fastener(root):
    for x,y,a in [(-.104,-.016,.22),(.117,.06,-.31)]:
        turned_x("Iron screw shank",root,(x-.128,y,.08),[(.038,0),(.042,.025),(.043,.192),(.029,.225)],"Steel",a)
        turned_x("Iron hex head",root,(x-.135,y,.08),[(.063,0),(.077,.013),(.069,.057)],"DeepJade",a)
        tube("Raised iron thread",root,[(x-.103+i*.00256,y+.042*math.cos(TAU*i/12),.08+.042*math.sin(TAU*i/12))
             for i in range(63)],.009,"Steel",6)


def woven_wire(root):
    tube("Ivory braided cable winding",root,[(.156*math.cos(TAU*i/28),.156*math.sin(TAU*i/28),.051+i*.00138)
          for i in range(87)],.030,"Ivory",10)
    tip=[(.142,.064,.168),(.213,.088,.178),(.258,.095,.158)]
    tube("Cable sleeve",root,tip,.029,"Jade",10)
    tube("Stripped copper end",root,[tip[-1],(.296,.097,.148)],.014,"Brass",8)
    for y in (-.145,.143):
        board("Jade cable tie",root,(0,y,.117),(.102,.065,.198),"Jade",.021)


def reinforcement(root):
    board("Chamfered reinforced plate",root,(0,0,.056),(.45,.332,.11),"DeepJade",.044)
    board("Raised steel wear face",root,(0,0,.131),(.355,.245,.058),"Steel",.03)
    for x in (-.141,.141):
        for y in (-.092,.092):
            pebble("Alloy mounting rivet",root,(x,y,.166),(.035,.035,.018),"Brass")
    board("Alloy reinforcement spine",root,(0,0,.168),(.310,.051,.066),"Brass",.016)


def kit(root):
    board("Honey tool case",root,(0,0,.108),(.49,.335,.209),"Wood",.049)
    board("Jade tool case lid",root,(0,0,.231),(.491,.339,.076),"Jade",.033)
    tube("Mint loop handle",root,[(-.086*math.cos(math.pi*i/14),0,.264+.09*math.sin(math.pi*i/14))
         for i in range(15)],.022,"Mint",10)
    for x in (-.132,.132):
        board("Brass luggage latch",root,(x,-.169,.184),(.058,.038,.089),"Brass",.01)


def iron_plate(root):
    for z in (.028,.066,.105):
        board("Rolled iron sheet",root,(0,0,z),(.49,.309,.032),"Steel",.021)
    for x in (-.179,.179):
        for y in (-.095,.095):
            lathe("Countersunk mounting point",root,(x,y,0),
                  [(.030,.12),(.038,.127),(.036,.133),(.022,.135)],"DarkGap",14)


def alloy_terminal(root):
    board("Ivory terminal block",root,(0,0,.069),(.438,.236,.134),"Ivory",.037)
    board("Mint terminal cap",root,(0,0,.144),(.406,.216,.052),"Mint",.026)
    for x in (-.128,0,.128):
        lathe("Brass terminal socket",root,(x,0,0),
              [(.046,.166),(.047,.197),(.037,.209),(.021,.207),(.018,.175)],"Brass",20)
        board("Brass connector tongue",root,(x,-.129,.093),(.063,.105,.035),"Brass",.013)


def drive_module(root):
    board("Jade mounting chassis",root,(0,0,.061),(.451,.322,.123),"DeepJade",.044)
    lathe("Metal drive housing",root,(0,.01,0),
          [(.130,.11),(.174,.143),(.174,.221),(.148,.247)],"Steel",32)
    lathe("Jade rotating hub",root,(0,.01,0),
          [(.132,.239),(.137,.258),(.127,.28),(.045,.281)],"Jade",28)
    lathe("Brass shaft cap",root,(0,.01,0),
          [(.071,.273),(.070,.309),(.047,.326)],"Brass",24)
    for x in (-.171,.171):
        pebble("Brass chassis fastener",root,(x,-.104,.127),(.028,.028,.015),"Brass")


def precision_tool_set(root):
    board("Reinforced tool drawer",root,(0,0,.06),(.509,.328,.119),"DeepJade",.041)
    board("Ivory slotted interior",root,(0,0,.125),(.423,.238,.037),"Ivory",.024)
    lid=board("Mint precision case lid",root,(0,.149,.254),(.498,.275,.044),"Mint",.036)
    lid.rotation_euler.x=math.radians(77)
    for x in (-.162,.162):
        board("Brass hinge",root,(x,.149,.145),(.068,.036,.082),"Brass",.012)
    for i,(length,metal) in enumerate(((.237,"Steel"),(.292,"Brass"),(.208,"Steel"))):
        y=-.082+i*.081
        tube("Precision tool shaft",root,[(-.122,y,.156),(-.122+length,y,.156)],.014,metal,10)
        board("Precision grip",root,(-.118,y,.160),(.11,.041,.034),"Wood",.011)


PRODUCTS = [
    ("CopperIronAlloy",alloy),("CopperWire",wire),("IronFastener",fastener),
    ("WovenWire",woven_wire),("ReinforcedPart",reinforcement),("AssemblyKit",kit),
    ("IronPlate",iron_plate),("AlloyTerminal",alloy_terminal),("DriveModule",drive_module),
    ("PrecisionToolSet",precision_tool_set)
]


def build_products(scene):
    collection=bpy.data.collections.new("Crafted product meshes")
    scene.collection.children.link(collection)
    root=group("CraftedItems",collection=collection)
    add_product_models(root)
    return root


def add_product_models(root):
    present={item.name for item in root.children}
    for i,(name,fn) in enumerate(PRODUCTS):
        if name in present:
            continue
        item=group(name,root,((i%3-1)*.92,-(i//3)*.85,0))
        fn(item)


def export_products(scene,root):
    positions={item:item.location.copy() for item in root.children}
    try:
        for item in positions:
            item.location=(0,0,0)
        art.export_assembled_fbx(scene,root,UNITY / "Crafted Items.fbx",prefix="CraftingItem")
    finally:
        for item,position in positions.items():
            item.location=position


def product_icon(item,path):
    scene=bpy.data.scenes.new(item.name+" icon")
    bpy.context.window.scene=scene
    display=bpy.data.collections.new(item.name+" render")
    scene.collection.children.link(display)
    root=group(item.name+" model",collection=display)
    copies={item:root}
    for original in item.children_recursive:
        clone=original.copy()
        display.objects.link(clone)
        clone.parent=copies[original.parent]
        copies[original]=clone
    art.setup_studio(scene,(0,0,.14),(.39,-.68,.56),.72,True)
    for obj in scene.objects:
        if obj.type=="LIGHT":
            # The product is roughly a tenth of the workshop's size.
            obj.location *= .16
            obj.data.energy *= .0256
            obj.data.size *= .16
    scene.cycles.samples=12
    art.render(scene,path,168,168)


def update_products():
    bpy.ops.wm.open_mainfile(filepath=str(MODELS / "CraftingWorkshop.blend"))
    bpy.context.preferences.filepaths.save_version=0
    art.MATS={name:bpy.data.materials.get("Crafting_"+name) or art.material("Crafting_"+name,*values)
              for name,values in PALETTE.items()}
    scene=bpy.data.scenes["Crafted Products"]
    initial=bpy.context.window.scene
    bpy.context.window.scene=scene
    root=scene.objects["CraftedItems"]
    add_product_models(root)
    export_products(scene,root)
    if scene.camera is not None and scene.camera.data.ortho_scale < 4.5:
        scene.camera.location.y -= .72
        scene.camera.data.ortho_scale=4.5
    bpy.context.window.scene=initial
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS / "CraftingWorkshop.blend"))
    if "--render" in sys.argv:
        MODEL_PREVIEWS.mkdir(exist_ok=True)
        for item in root.children:
            path=MODEL_PREVIEWS / (item.name+".png")
            if not path.exists():
                product_icon(item,path)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    MODELS.mkdir(exist_ok=True)
    UNITY.mkdir(exist_ok=True)
    art.MATS={name:art.material("Crafting_"+name,*values) for name,values in PALETTE.items()}
    art.MATS["Studio"]=art.material("Warm grey background","CFC5B9",.86)
    workshop=bpy.context.scene
    workshop.name="Crafting Workshop"
    assembly=build_workshop(workshop)
    art.setup_studio(workshop,(0,-.15,.99),(6.1,-9.4,6.85),7.78)
    workshop.render.resolution_x=1240
    workshop.render.resolution_y=1110
    props=bpy.data.scenes.new("Crafting Decorations")
    bpy.context.window.scene=props
    build_props(props)
    art.setup_studio(props,(0,0,.52),(.8,-8.9,7.9),8.23)
    props.render.resolution_x=1240
    props.render.resolution_y=850
    construction_preview(assembly)
    art.export_assembled_fbx(workshop,assembly,UNITY / "Crafting Workshop.fbx",prefix="Crafting")
    products=bpy.data.scenes.new("Crafted Products")
    bpy.context.window.scene=products
    items=build_products(products)
    export_products(products,items)
    art.setup_studio(products,(0,-1.10,.125),(1.30,-3.12,3.0),4.5)
    (UNITY / "Crafting Palette.json").write_text(json.dumps({"colors":[
        {"name":"Crafting_"+name,"hex":color,"roughness":roughness,"metallic":metal}
        for name,(color,roughness,metal) in PALETTE.items()
    ]},indent=2)+"\n",encoding="utf-8")
    bpy.context.window.scene=workshop
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS / "CraftingWorkshop.blend"))
    if "--render" in sys.argv:
        art.render(workshop,MODELS / "CraftingWorkshopPreview.png",1240,1110)
        art.render(props,MODELS / "CraftingDecorationsPreview.png",1240,850)
        icon=bpy.data.scenes.new("Crafting build icon")
        icon.collection.children.link(assembly.users_collection[0])
        art.setup_studio(icon,(0,-.05,.90),(4.3,-9.6,7.8),7.10,True)
        MODEL_PREVIEWS.mkdir(exist_ok=True)
        art.render(icon,MODEL_PREVIEWS / "BuildCrafting.png",320,320)
        for item in items.children:
            product_icon(item,MODEL_PREVIEWS / (item.name+".png"))


if __name__=="__main__":
    if "--products-only" in sys.argv:
        update_products()
    else:
        main()
