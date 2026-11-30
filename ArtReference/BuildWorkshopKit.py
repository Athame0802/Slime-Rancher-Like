"""Author the editable workshop component meshes and the shared surface maps in Blender."""
import math
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

ROOT = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
MODELS = ROOT / "Assets/00.Main/02.Art/Models/Resources"
DEST = MODELS / "WorkshopKit"
SURFACES = MODELS / "WorkshopKitSurfaces"
DEST.mkdir(parents=True, exist_ok=True)
SURFACES.mkdir(parents=True, exist_ok=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

# Palette, surface family and roughness come from the two painted concept sheets.
PALETTE = {
    "Ivory": ("FFE8C5", "ceramic", .39), "Jade": ("468579", "enamel", .34),
    "Mint": ("AAD7B7", "enamel", .34), "Brass": ("E5AC4D", "brass", .30),
    "Brick": ("DF8669", "clay", .55), "Coral": ("F2A188", "cloth", .82),
    "Canvas": ("FFE6C1", "cloth", .83), "Iron": ("47535A", "metal", .51),
    "Stone": ("A39CA4", "stone", .64), "Bedrock": ("787785", "stone", .64),
    "Blue": ("8BAECA", "enamel", .36), "Glass": ("A8CCDA", "enamel", .15),
    "Lilac": ("C29BEE", "crystal", .20), "Crystal": ("76DCCB", "crystal", .17),
    "MintFacet": ("CBFFF1", "crystal", .16), "VioletFacet": ("ECDBFF", "crystal", .16),
    "Soil": ("91624C", "earth", .76), "Earth": ("BF9476", "earth", .76),
    "Wood": ("D6A977", "wood", .52), "DarkWood": ("AD7960", "wood", .60),
    "Pine": ("619767", "leaf", .47), "Leaf": ("88B269", "leaf", .46),
    "Lime": ("A9C972", "leaf", .45), "Carrot": ("FFA365", "carrot_root", .46),
    "CarrotLeaf": ("9ACE6D", "carrot_leaf", .48), "CarrotLeafLight": ("BDDF79", "carrot_leaf", .49),
    "CarrotScar": ("D58546", "vegetable", .55), "Cloth": ("EDC6D1", "cloth", .83),
    "Towel": ("9DBFD3", "cloth", .84), "Rattan": ("CD9762", "wood", .64),
    "Lamp": ("FFE6A5", "ceramic", .33), "Water": ("70CADD", "enamel", .27),
    "OreCopper": ("CE866D", "stone", .49), "OreIron": ("A0ADD1", "stone", .49),
    "Copper": ("DF9A72", "brass", .42), "Steel": ("B6C5D2", "metal", .36),
    "Sea": ("6FB3BF", "enamel", .33), "Foam": ("E1F3EA", "ceramic", .68),
    "Lava": ("EC7F43", "clay", .45), "Ember": ("FFBA63", "clay", .40),
    "Sand": ("D6AE79", "earth", .75)
}

CARROT_CREASES = ((-1.58,.382,.85,.008),(-.44,.257,.72,.006),(1.16,.354,.84,.008),
    (2.36,.195,.78,.006),(-2.44,.130,.74,.005),(.88,.078,.60,.003))

def rgb(hex_value):
    return np.array([int(hex_value[i:i+2], 16) / 255 for i in (0, 2, 4)])

def srgb_to_linear(value):
    return np.where(value <= .04045, value / 12.92, ((value + .055) / 1.055) ** 2.4)

def png(name, rgb_pixels, colorspace):
    size = rgb_pixels.shape[0]
    image = bpy.data.images.new(name, width=size, height=size, alpha=False)
    image.colorspace_settings.name = colorspace
    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = rgb_pixels
    image.pixels.foreach_set(rgba.ravel())
    image.filepath_raw = str(SURFACES / (name + ".png"))
    image.file_format = "PNG"
    image.save()
    return image

def smooth_noise(rng, size, spans):
    position=np.arange(size)*spans/size
    start=np.floor(position).astype(int)
    end=(start+1)%spans
    mix=position-start
    mix=mix*mix*(3-2*mix)
    lattice=rng.uniform(-1,1,(spans,spans))
    first=lattice[start[:,None],start[None,:]]*(1-mix)+lattice[start[:,None],end[None,:]]*mix
    second=lattice[end[:,None],start[None,:]]*(1-mix)+lattice[end[:,None],end[None,:]]*mix
    return first*(1-mix[:,None])+second*mix[:,None]

def texture_pair(name, color, family):
    size = 192
    v,u=np.mgrid[:size,:size]*(math.tau/size)
    rng=np.random.default_rng(sum((i+1)*ord(c) for i,c in enumerate(family)))
    broad=smooth_noise(rng,size,4)
    fine=smooth_noise(rng,size,15)
    grains=smooth_noise(rng,size,39)*.28+rng.normal(0,.075,(size,size))
    if family=="wood":
        lines=.43*np.sin(7*u+2.1*broad+.85*fine)+.28*np.sin(14*u+.6*np.cos(2*v)+1.8*broad)
        pattern=lines+broad*.34+grains*.23
        amount=.10
    elif family=="cloth":
        pattern=(np.sin(47*u)*.24+np.cos(49*v)*.23)+broad*.30+grains*.16
        amount=.045
    elif family in ("stone","earth","clay"):
        pattern=broad*.63+fine*.30+grains
        amount={"stone":.125,"earth":.15,"clay":.11}[family]
    elif family=="crystal":
        stripe=.5+.5*np.sin(2*u+v+.34*broad)
        pattern=broad*.30+stripe**7*.42
        amount=.08
    elif family in ("brass","metal"):
        pattern=broad*.40+fine*.21+np.cos(28*v+2*broad)*.14+grains*.13
        amount=.049
    else:
        pattern=broad*.48+fine*.14+grains*.12
        amount=.046
    tint = np.clip(color[None,None,:] * (1 + pattern[:,:,None]*amount) + pattern[:,:,None]*amount*.09, 0, 1)
    if family == "carrot_root":
        z=v/(1.72*math.tau)
        shoulder=np.clip((z-.13)/.37,0,1)
        shoulder=shoulder*shoulder*(3-2*shoulder)
        tint=rgb("FF8F4C")*(1-shoulder[:,:,None])+rgb("FFBB77")*shoulder[:,:,None]
        tint+=.022*(.60*broad+.29*fine+.11*grains)[:,:,None]
        for azimuth,center,width,depth in CARROT_CREASES:
            delta=(u-azimuth+math.pi)%math.tau-math.pi
            taper=np.cos(np.clip(delta/width,-1,1)*math.pi/2)**2
            stroke=(.19*taper*np.exp(-((z-center-.025*delta+.008*delta*delta)/.009)**2))[:,:,None]
            tint=tint*(1-stroke)+rgb("DF703D")*stroke
    elif family == "carrot_leaf":
        length=v/math.tau
        tip=np.clip((length-.035)/.42,0,1)
        bright=color+(1-color)*np.array((.14,.11,.19))
        tint=color*(1-tip[:,:,None])+bright*tip[:,:,None]
        vein=np.exp(-(np.cos(u)/.105)**2)*np.clip((length-.069)*13,0,1)*np.clip((.495-length)*12,0,1)
        side=np.clip((np.sin(u*2+length*63)+.91)*.53,0,1)**9
        paint_vein=(.076*vein+.012*side*tip)[:,:,None]
        tint+=paint_vein*np.array((1,.91,.67))+.014*(broad*.64+fine*.36)[:,:,None]
    tint=np.clip(tint,0,1)
    normal = np.stack(((np.roll(pattern,1,1)-np.roll(pattern,-1,1))*amount*.75,
        (np.roll(pattern,1,0)-np.roll(pattern,-1,0))*amount*.75, np.ones_like(pattern)),axis=2)
    normal /= np.linalg.norm(normal,axis=2,keepdims=True)
    return png(name, tint, "sRGB"), png(name+"_Normal", normal*.5+.5, "Non-Color")

def paint(name):
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    code, family, roughness = PALETTE[name]
    color = rgb(code)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = (*srgb_to_linear(color), 1)
    tree = mat.node_tree
    shader = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = {"brass":.48, "metal":.32, "crystal":.12}.get(family, 0)
    shader.inputs["Coat Weight"].default_value = .37 if family in ("crystal","enamel") else .12
    if name == "Glass":
        shader.inputs["Transmission Weight"].default_value = .86
    if name == "Lamp":
        shader.inputs["Emission Color"].default_value = mat.diffuse_color
        shader.inputs["Emission Strength"].default_value = .36
    color_image, normal_image = texture_pair(name, color, family)
    for index, img in enumerate((color_image,normal_image)):
        tex = tree.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.location = (-520, 200-260*index)
        if index == 0:
            tree.links.new(tex.outputs["Color"], shader.inputs["Base Color"])
            if family in ("carrot_root", "carrot_leaf"):
                tree.links.new(tex.outputs["Color"], shader.inputs["Emission Color"])
                shader.inputs["Emission Strength"].default_value = .13
        else:
            bump = tree.nodes.new("ShaderNodeNormalMap")
            bump.inputs["Strength"].default_value = .38
            bump.location = (-225,-65)
            tree.links.new(tex.outputs["Color"], bump.inputs["Color"])
            tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat

parts = []

def model(name, vertices, faces, colors, at=(0,0,0), smooth=True, bevel=0):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = at
    parts.append(obj)
    if isinstance(colors,str):
        colors = [colors]*len(faces)
    indices = {}
    for polygon, color in zip(data.polygons, colors):
        if color not in indices:
            indices[color] = len(data.materials)
            data.materials.append(paint(color))
        polygon.material_index = indices[color]
        polygon.use_smooth = smooth
    edit = bmesh.new()
    edit.from_mesh(data)
    bmesh.ops.recalc_face_normals(edit, faces=list(edit.faces))
    edit.to_mesh(data)
    edit.free()
    if bevel:
        mod = obj.modifiers.new("Machined edge fillets", "BEVEL")
        mod.width = bevel
        mod.segments = 3
        mod.harden_normals = True
        mod = obj.modifiers.new("Face-weighted normals", "WEIGHTED_NORMAL")
        mod.keep_sharp = True
    uv = data.uv_layers.new(name="Surface")
    for face in data.polygons:
        axes = sorted(range(3),key=lambda i: abs(face.normal[i]))[:2]
        for index in face.loop_indices:
            point = data.vertices[data.loops[index].vertex_index].co
            uv.data[index].uv = (point[axes[0]] * 1.9, point[axes[1]] * 1.9)
    return obj

def strip_uv(obj, seam_count, distances, repeats=1):
    # Keep markings continuous along loft and sweep sections, including on the wrap seam.
    layer=obj.data.uv_layers.active
    for polygon in obj.data.polygons:
        indices=[obj.data.loops[i].vertex_index for i in polygon.loop_indices]
        rows={i//seam_count for i in indices}
        if len(rows) != 2:
            continue
        columns=[i%seam_count for i in indices]
        wrapped=0 in columns and seam_count-1 in columns
        for loop,row,col in zip(polygon.loop_indices,(i//seam_count for i in indices),columns):
            u=seam_count if wrapped and col==0 else col
            layer.data[loop].uv=(repeats*u/seam_count,distances[row])

def bridges(count, rows):
    return [(r*count+i,r*count+(i+1)%count,(r+1)*count+(i+1)%count,(r+1)*count+i)
        for r in range(rows-1) for i in range(count)]

def rings(name, levels, color, at=(0,0,0), segments=28, smooth=True, distortion=0, thickness_closed=True):
    # Ring rows define height, two radii and an optional shifted center.
    verts = []
    for row, level in enumerate(levels):
        z,rx,ry,*shift = level
        cx,cy = shift if shift else (0,0)
        for j in range(segments):
            t=math.tau*j/segments
            ripple=1+distortion*(.65*math.cos(3*t+row*.84)+.33*math.sin(5*t-1.2))
            verts.append((cx+rx*math.cos(t)*ripple,cy+ry*math.sin(t)*ripple,z))
    faces=bridges(segments,len(levels))
    if thickness_closed:
        faces += [tuple(reversed(range(segments))),tuple(range(len(verts)-segments,len(verts)))]
    elif levels[0] != levels[-1]:
        last=len(verts)-segments
        faces += [(last+j,last+(j+1)%segments,(j+1)%segments,j) for j in range(segments)]
    obj=model(name,verts,faces,color,at,smooth)
    base_z=levels[0][0]
    strip_uv(obj,segments,[level[0]*1.35-base_z for level in levels],
        max(1,round(max(level[1] for level in levels)*2.2)))
    return obj

def soft_outline(width, depth, corner, segments=6):
    points=[]
    for i,(x,y) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        cx=x*(width/2-corner)
        cy=y*(depth/2-corner)
        for j in range(segments):
            t=(i+(j/(segments-1)))*math.pi/2
            points.append((cx+corner*math.cos(t),cy+corner*math.sin(t)))
    return points

def panel(name, p, size, color, r=.09, inset=.035):
    width,depth,height=size
    r=min(width*.48,depth*.48,r)
    edge=min(inset,width*.13,depth*.13,height*.42,r*.84)
    verts=[]
    rows=[(-height/2,edge),(-height/2+edge*.29,edge*.31),(-height/2+edge,0),
          (height/2-edge,0),(height/2-edge*.29,edge*.31),(height/2,edge)]
    for z,c in rows:
        verts.extend((x,y,z) for x,y in soft_outline(width-2*c,depth-2*c,r-c))
    n=24
    faces=bridges(n,len(rows))+[tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))]
    return model(name,verts,faces,color,p,True)

def plate(name, p, width, height, depth, color, radius=.08):
    obj=panel(name,p,(width,height,depth),color,radius,.03)
    obj.rotation_euler.x=math.pi/2
    return obj

def cuff(name,p,radius, height,color):
    return rings(name,[(-height/2,radius*.84,radius*.84),(-height*.40,radius*.95,radius*.95),
         (-height*.28,radius,radius),(height*.28,radius,radius),(height*.44,radius*.94,radius*.94),
         (height/2,radius*.86,radius*.86)],color,p)

def soft(name,p, size,color, asym=.06):
    sx,sy,sz=size
    profile=[(-.50,.028),(-.46,.40),(-.33,.74),(-.16,.94),(.05,1),(.24,.90),
             (.39,.67),(.48,.35),(.50,.025)]
    return rings(name,[(z*sz,r*sx/2,r*sy/2,(z+.2)*asym*sx,0) for z,r in profile],
        color,p,28,distortion=asym)

def tube(name, coordinates, radii, color, segments=12):
    verts=[]
    for i,(coord,rad) in enumerate(zip(coordinates,radii)):
        p=Vector(coord)
        forward=(Vector(coordinates[min(i+1,len(coordinates)-1)])-
            Vector(coordinates[max(0,i-1)])).normalized()
        across=forward.cross(Vector((0,1,0)))
        if across.length_squared<.01:
            across=forward.cross(Vector((1,0,0)))
        across.normalize()
        up=forward.cross(across)
        rx,ry=rad if isinstance(rad,tuple) else (rad,rad)
        for j in range(segments):
            t=math.tau*j/segments
            verts.append(p+across*(rx*math.cos(t))+up*(ry*math.sin(t)))
    origin=(Vector(coordinates[0])+Vector(coordinates[-1]))*.5
    obj=model(name,[v-origin for v in verts],bridges(segments,len(coordinates))+
        [tuple(reversed(range(segments))),tuple(range(len(verts)-segments,len(verts)))],color,origin)
    distances=[0]
    for i in range(1,len(coordinates)):
        distances.append(distances[-1]+(Vector(coordinates[i])-Vector(coordinates[i-1])).length*1.65)
    strip_uv(obj,segments,distances)
    return obj

def arc(name, rad, width, depth, z, y,color,start=0,end=math.pi,count=24):
    verts=[]
    # An octagonal section gives the trim its own molded highlight line.
    section=((0,-.33),(.17,-.5),(.83,-.5),(1,-.33),(1,.33),(.83,.5),(.17,.5),(0,.33))
    for i in range(count+1):
        t=start+(end-start)*i/count
        verts.extend(((rad+width*r)*math.cos(t), y+depth*d, z+(rad+width*r)*math.sin(t)) for r,d in section)
    return model(name,verts,bridges(8,count+1)+[tuple(reversed(range(8))),tuple(range(len(verts)-8,len(verts)))],color)

def exhibit(name,x,y):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.export_scene.fbx(filepath=str(DEST/(name+".fbx")),use_selection=True,add_leaf_bones=False,
        axis_forward="-Z",axis_up="Y",bake_anim=False,mesh_smooth_type="FACE",use_mesh_modifiers=True,
        path_mode="RELATIVE")
    group=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(group)
    for obj in parts:
        for collection in list(obj.users_collection):
            collection.objects.unlink(obj)
        group.objects.link(obj)
        obj.location += Vector((x,y,0))
    parts.clear()

def boulder(name,p,s,material="Stone",seed=0):
    # Large planes are cut at different elevations to form a weathered broken-stone silhouette.
    sx,sy,sz=s
    n=8
    verts=[]
    for row,(height,radius) in enumerate(((.02,.76),(.14,.99),(.53,1),(.81,.77),(.98,.42))):
        for i in range(n):
            t=math.tau*i/n+.11*seed
            r=radius*(1+.13*math.sin(i*1.91+seed)+.09*math.cos(i*3.1+row*.7))
            verts.append((sx*(r*math.cos(t)*.5+.10*height),sy*(r*math.sin(t)*.5-.06*height),
                sz*(height+max(0,.11*math.cos(2*t+seed))*(row in (2,3,4)))))
    faces=bridges(n,5)+[tuple(reversed(range(n))),tuple(range(n*4,n*5))]
    return model(name,verts,faces,material,p,False,min(s)*.065)

def gem(name,p,width,height,color,tip, twist=0):
    n=6
    verts=[]
    for row,(z,r,ox,oy) in enumerate(((0,.73,0,0),(.19,1,0,0),(.72,.97,.04,.04),(.96,.14,.18,-.05),(1,.015,.19,-.05))):
        for i in range(n):
            t=(i+.5)*math.tau/n+twist
            verts.append((width*(r*math.cos(t)*.5+ox),width*(r*math.sin(t)*.5+oy),
                height*(z+(row in (1,2))*math.sin(t*2+.7)*.058)))
    faces=bridges(n,5)+[tuple(reversed(range(n))),tuple(range(n*4,n*5))]
    colors=[tip if idx in (7,15,17,20,22) else color for idx in range(len(faces))]
    return model(name,verts,faces,colors,p,False,.012*height)

def leaf(name,start,end,width,depth,color):
    a,b=Vector(start),Vector(end)
    cu=(b-a)
    path=[a+cu*t+Vector((0,depth*math.sin(t*math.pi),0)) for t in (0,.17,.37,.59,.76,.93,1)]
    return tube(name,path,[(width*w,depth*w) for w in (.12,.53,.93,1,.81,.43,.028)],color,12)
# Garden produce. The harvested carrot shares the sprout's round shoulders and three padded leaves.
root_profile=np.array([(0,.003,.003,.036),(.005,.013,.012,.036),(.017,.022,.020,.033),(.038,.030,.027,.026),
    (.071,.043,.039,.019),(.118,.059,.054,.006),
    (.185,.074,.067,-.010),(.253,.101,.093,-.015),(.328,.126,.116,-.010),(.395,.145,.132,.001),
    (.431,.145,.132,.004),(.457,.130,.117,.004),(.478,.096,.085,.003),(.489,.053,.050,.003),(.493,.022,.022,.003)])
levels=np.linspace(0,.493,65)
profiles=np.array([np.interp(levels,root_profile[:,0],root_profile[:,i]) for i in range(1,4)]).T
profiles[1:-1]=(profiles[:-2]+profiles[1:-1]*2+profiles[2:])*.25
sections=48
vertices=[]
for z,(rx,ry,dx) in zip(levels,profiles):
    for i in range(sections):
        theta=i*math.tau/sections
        cut=0
        for azimuth,center,width,depth in CARROT_CREASES:
            delta=(theta-azimuth+math.pi)%math.tau-math.pi
            if abs(delta)<width:
                contour=math.cos(delta*math.pi/(width*2))**2
                notch=(z-center-.025*delta+.008*delta*delta)/.009
                cut+=depth*contour*math.exp(-notch*notch)
        c,s=math.cos(theta),math.sin(theta)
        taper=1+.016*math.sin(theta*3+z*11)
        vertices.append((dx+(rx*taper-cut)*c,(ry*taper-cut)*s,z))
faces=bridges(sections,len(levels)) + [tuple(reversed(range(sections))),tuple(range(len(vertices)-sections,len(vertices))) ]
root=model("Continuous carrot shoulder and tapered root",vertices,faces,"Carrot")
strip_uv(root,sections,levels*1.72)

def carrot_leaf(name, start, base, fuller, tip, width, material):
    start, base, fuller, tip=map(Vector,(start,base,fuller,tip))
    fractions=(0,.12,.25,.39,.52,.65,.77,.87,.94,.98,1)
    path=[start*(1-t)**3+3*base*(1-t)**2*t+3*fuller*(1-t)*t*t+tip*t**3 for t in fractions]
    widths=(.17,.24,.36,.58,.80,.94,1,.94,.74,.44,.025)
    resolution=24
    vertices=[]
    distances=[0]
    for i,(point,profile) in enumerate(zip(path,widths)):
        direction=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        across=direction.cross(Vector((0,1,0))).normalized()
        front=direction.cross(across)
        if i:
            distances.append(distances[-1]+(point-path[i-1]).length*1.65)
        for j in range(resolution):
            angle=j*math.tau/resolution
            co,si=math.cos(angle),math.sin(angle)
            vein=1+.19*math.exp(-(co/.17)**2)*math.sin(fractions[i]*math.pi)
            vertices.append(point+width*profile*(across*co+front*(.30*si*vein+.12*co*co)))
    faces=bridges(resolution,len(path))+[tuple(reversed(range(resolution))),
        tuple(range(len(vertices)-resolution,len(vertices))) ]
    leaf_mesh=model(name,vertices,faces,material)
    strip_uv(leaf_mesh,resolution,distances)

carrot_leaf("Left rounded carrot leaf",(-.022,0,.470),(-.050,-.018,.595),(-.169,-.038,.658),
    (-.221,-.019,.674),.067,"CarrotLeaf")
carrot_leaf("Tall rounded carrot leaf",(.008,.012,.477),(-.013,.030,.621),(.028,.045,.736),
    (.064,.039,.772),.064,"CarrotLeafLight")
carrot_leaf("Right rounded carrot leaf",(.026,-.012,.472),(.097,-.014,.586),(.156,-.056,.654),
    (.205,-.068,.679),.060,"CarrotLeaf")
exhibit("Carrot",-8,-6)

rings("Turnip bulb",[(.003,.012,.012),(.021,.050,.047),(.066,.091,.084),(.115,.131,.117),
    (.171,.141,.130),(.216,.134,.126),(.243,.115,.108)],"Ivory",distortion=.045)
rings("Violet shoulder",[(.202,.138,.128),(.246,.131,.121),(.288,.104,.101),(.31,.060,.056),
    (.318,.023,.022)],"Lilac",distortion=.035)
for x,y,z,c in ((-.124,0,.449,"Leaf"),(.018,.034,.529,"Lime"),(.119,-.035,.475,"Leaf")):
    leaf("Turnip leaf blade",(0,0,.31),(x,y,z),.045,.020,c)
exhibit("Turnip",-8.7,-6)

panel("Ivory planter foot",(0,0,.023),(1.02,.94,.055),"Ivory",.29)
panel("Terracotta planter body",(0,0,.056),(1.00,.92,.068),"Brick",.28)
points=soft_outline(.99,.91,.26)
tube("Rolled planter lip",[(x,y,.078) for x,y in points+[points[0],points[1]]],[.021]*26,"Wood")
for x in (-.30,0,.30):
    for y in (-.24,0,.24):
        soft("Mounded soil clod",(x,y,.059),(.35,.29,.12),"Soil",.13)
for x in (-.27,.27):
    for y in (-.40,.40):
        panel("Mint retaining strap",(x,y,.071),(.085,.105,.043),"Mint",.025,.009)
exhibit("SoilPatch",-6.3,-6)

# Grounded tree with fused, fluted branch junctions plus individually editable crowns.
trunk=[(0,.47,.43),( .09,.45,.4, .025,0),(.29,.32,.31,.015,0),(.63,.26,.24,-.015,.02),
    (1.01,.29,.26,-.018,.02),(1.37,.35,.30,.03,0),(1.69,.28,.25,.11,.03),(1.90,.12,.13,.16,.07)]
rings("Fluted tree trunk",trunk,"Wood",segments=35,distortion=.25)
for n in range(6):
    a=n*math.tau/6+.11
    dx,dy=math.cos(a),math.sin(a)
    tube("Flaring surface root",[(dx*.10,dy*.10,.42),(dx*.27,dy*.27,.22),
        (dx*.47,dy*.47,.10),(dx*.65,dy*.65,.045),(dx*.73,dy*.73,.038)],
        [(.17,.15),(.20,.15),(.176,.091),(.091,.038),(.019,.013)],"Wood")
for n,(p,end) in enumerate((((-.06,0,1.02),(-.91,.08,2.40)),((.05,0,1.17),(.72,.18,2.50)),
    ((0,.09,1.21),(-.17,.70,2.38)),((.08,-.11,1.12),(.28,-.68,2.09)))):
    mid=Vector(p).lerp(Vector(end),.52)+Vector((0,0,.09))
    tube("Forked bough",[p,mid,end],[.205,.142,.058],"Wood")
for i,(x,y,z,s) in enumerate(((0,0,2.63,1.96),(-.78,.09,2.17,1.70),(.78,-.04,2.14,1.56),
    (.16,-.7,2.27,1.64),(-.20,.74,2.32,1.58),(.53,.42,2.58,1.31),(-.55,-.46,2.40,1.39))):
    soft("Leaf crown lobe",(x,y,z),(s,s*.94,s*.91),("Leaf","Pine","Leaf","Lime","Pine","Leaf","Lime")[i],.092)
exhibit("MeadowTree",-8,-1.5)

boulder("Main weathered boulder",(-.12,.035,0),(.85,.64,.58),"Stone",2)
boulder("Small rounded flake",(.40,-.10,0),(.43,.40,.24),"Stone",7)
boulder("Buried slate chip",(.03,-.32,0),(.34,.28,.18),"Bedrock",11)
leaf("Crack-growing blade",(-.41,.18,.075),(-.65,.23,.35),.064,.034,"Pine")
leaf("Crack-growing blade",(-.40,.14,.07),(-.56,.02,.27),.068,.030,"Leaf")
exhibit("Pebbles",-5.7,-4.5)

# The quarry kit shares one material set with the ore specimens.
boulder("Left crystal host",(-.41,.16,0),(.67,.68,.46),"Bedrock",1)
boulder("Right crystal host",(.39,.12,.005),(.66,.61,.40),"Bedrock",5)
boulder("Front mineral seat",(.13,-.28,0),(.77,.65,.46),"Stone",6)
boulder("Quartz scree",(-.30,-.35,0),(.36,.30,.21),"Stone",12)
crystal=gem("Tall turquoise hexagonal crystal",(-.20,.03,.14),.56,1.01,"Crystal","MintFacet",.13)
crystal.rotation_euler.y=-.33
crystal=gem("Short amethyst crystal",(.25,.04,.19),.43,.66,"Lilac","VioletFacet",.32)
crystal.rotation_euler.y=.38
gem("Small sister crystal",(.06,.15,.25),.26,.48,"Crystal","MintFacet",.14)
exhibit("MineralCluster",-4.5,-4.5)

for name,metal,crystal,edge in (("CopperOre","OreCopper","OreCopper","Copper"),("IronOre","OreIron","OreIron","Steel")):
    boulder("Parted ore matrix",(0,0,-.13),(.37,.34,.245),metal,3)
    g=gem("Exposed mineral seam",(.016,-.023,.015),.18,.15,crystal,edge,.34)
    g.rotation_euler.y=.5
    gem("Satellite crystal seam",(-.108,.066,.013),.105,.085,crystal,edge)
    exhibit(name,-3.5 if name=="CopperOre" else -3.0,-6)

for name,metal in (("CopperIngot","Copper"),("IronIngot","Steel")):
    vertices=[]
    for z,scale in ((-.083,.79),(-.057,1),(.056,.83),(.082,.73)):
        vertices += [(x*scale,y*scale,z) for x,y in soft_outline(.36,.27,.060,5)]
    faces=bridges(20,4)+[tuple(reversed(range(20))),tuple(range(60,80))]
    model("Tapered cast ingot",vertices,faces,metal,bevel=.011)
    plate("Maker's stamp",(0,-.014,.082),.084,.067,.009,metal,.018).rotation_euler.x=0
    exhibit(name,-2.5 if name=="CopperIngot" else -2.0,-6)

# Thick dirt cut, terraced basalt, individual edged stones and mine rails.
rings("Uneven excavated earth apron",[(0,3.37,3.35),(.06,3.43,3.39),(.112,3.27,3.24)],
    "Earth",segments=60,distortion=.045)
rings("Lower slate cut",[(.048,2.23,2.16),(.16,2.29,2.12),(.23,2.0,2.05)],
    "Bedrock",segments=38,distortion=.07)
rings("Exposed slate shelves",[(.12,2.17,2.06),(.257,1.96,1.87),(.31,1.58,1.67)],
    "Stone",segments=34,distortion=.11)
for i in range(13):
    theta=math.tau*i/13
    stone=boulder("Rockfall rim block",(2.06*math.cos(theta),2.02*math.sin(theta),.10),
        (.54+.12*(i%4),.36+.08*(i%3),.15+.07*(i%3)),"Bedrock" if i%3 else "Stone",i)
    stone.rotation_euler.z=theta+.4
for side in (-1,1):
    panel("Level hoist bearing pad",(side*1.47,1.00,.185),(.78,.77,.15),"Stone",.12,.022)
panel("Level tray shelf",(-3.14,.69,.074),(1.81,1.33,.144),"Earth",.21,.026)
panel("Slate track ballast",(1.13,-1.56,.194),(1.19,2.03,.16),"Bedrock",.19,.027)
for i in range(6):
    panel("Rail timber sleeper",(1.13,-2.33+.31*i,.300),(1.08,.16,.137),"DarkWood",.04,.015)
for i in (-1,1):
    x=1.13+i*.37
    tube("Worn rail",[(x,-2.50,.393),(x,-1.87,.393),(x,-1.24,.393),(x,-.62,.393)],
        [(.028,.045)]*4,"Steel",12)
exhibit("QuarryTerrain",-6,7.0)

for side in (-1,1):
    x=side*1.47
    panel("Stone hoist foot",(x,0,.14),(.66,.67,.28),"Bedrock")
    post=panel("Jade timber hoist post",(x,0,1.22),(.38,.43,2.23),"Jade",.075)
    post.rotation_euler.y=side*.064
    brace=panel("Corner diagonal brace",(x-side*.24,0,1.95),(.16,.29,.72),"DarkWood",.035)
    brace.rotation_euler.y=-side*.69
    plate("Brass plate",(x,-.245,2.21),.41,.33,.083,"Brass")
    for side2 in (-1,1):
        soft("Brass bolt",(x+.106*side2,-.298,2.21),(.089,.079,.089),"Brass")
panel("Spanning joist",(0,0,2.23),(3.46,.45,.35),"Jade")
panel("Coping plate",(0,0,2.43),(3.59,.48,.112),"Stone",.06)
arc("Pulley wheel rim",.225,.086,.17,2.18,-.34,"Iron",0,math.tau,36)
for a in (.0,math.pi*.5,math.pi*.25,math.pi*.75):
    bar=plate("Hub spoke",(0,-.34,2.18),.48,.055,.080,"Brass",.022)
    bar.rotation_euler.y=a
soft("Pulley spindle",(0,-.46,2.18),(.21,.13,.21),"Brass")
tube("Hoist rope",[(0,-.35,2.33),(.12,-.37,1.89),(.17,-.37,1.54)],[.027,.025,.027],"DarkWood")
panel("Ore skip cradle",(.17,-.36,1.45),(.60,.49,.19),"Brick")
exhibit("QuarryHoist",-5,4.5)

panel("Ore cart underframe",(0,0,.20),(1.00,.75,.14),"Iron",.065)
panel("Ore cart lower hull",(0,0,.28),(.90,.68,.21),"Jade")
panel("Inset wooden lining",(0,0,.39),(.79,.60,.12),"DarkWood")
for sign in (-1,1):
    edge=panel("Splayed cart side",(0,sign*.33,.415),(.985,.10,.27),"Jade",.05)
    edge.rotation_euler.x=sign*.16
    panel("Ivory cart rim",(0,sign*.36,.55),(1.05,.128,.111),"Ivory",.054)
    edge=panel("Splayed cart end",(sign*.45,0,.415),(.115,.68,.28),"Jade",.047)
    edge.rotation_euler.y=-sign*.20
    panel("End rim",(sign*.485,0,.55),(.13,.77,.105),"Ivory",.05)
    for y in (-.31,.31):
        wheel=cuff("Cart wheel tread",(sign*.37,y,.163),.154,.11,"DarkWood")
        wheel.rotation_euler.y=math.pi/2
        hub=cuff("Brass wheel hub",(sign*.448,y,.163),.092,.059,"Brass")
        hub.rotation_euler.y=math.pi/2
gem("Loaded turquoise gem",(-.19,0,.41),.28,.38,"Crystal","MintFacet")
gem("Loaded lilac gem",(.22,-.06,.41),.24,.31,"Lilac","VioletFacet")
exhibit("OreCart",-2.7,-4.4)
# Furnace. Brick courses follow the dome, with each voussoir following a separate arc.
rings("Heatproof clay foundation",[(0,2.93,2.85),(.043,2.97,2.88),(.102,2.82,2.78)],"Earth",segments=52,distortion=.018)
for i in range(7):
    t=math.pi*i/6
    step=panel("Hearth apron inset tile",(1.75*math.cos(t),-.24-1.60*math.sin(t),.083),(.52,.42,.075),"Brick" if i%2 else "Ivory",.072)
    step.rotation_euler.z=math.pi/2-t
exhibit("SmelterApron",1.0,8.0)

panel("Ivory firebox plinth",(0,.075,.16),(2.86,2.15,.28),"Ivory",.30)
panel("Lower front hearth step",(0,-1.0,.11),(2.26,.65,.21),"Ivory",.20)
panel("Soot-darkened inner floor",(0,-.30,.31),(1.54,1.43,.13),"Iron",.14)
back_profile=[(-.96,.31),(.96,.31)] + [(.96*math.cos(i*math.pi/18), .91+.86*math.sin(i*math.pi/18)) for i in range(19)]
back_vertices=[(x,y,z) for y in (.335,.638) for x,z in back_profile]
back_n=len(back_profile)
back_faces=[(i, (i+1)%back_n, (i+1)%back_n+back_n, i+back_n) for i in range(back_n)]
back_faces.extend((tuple(reversed(range(back_n))),tuple(range(back_n,2*back_n))))
model("Soot-darkened arched fireback",back_vertices,back_faces,"Iron",smooth=False,bevel=.042)
for side in (-1,1):
    panel("Kiln masonry side",(1.08*side,.12,.69),(.50,1.73,.84),"Brick",.16)
    for row in range(2):
        for i in range(3):
            p=panel("Terracotta side brick",(side*(1.29-row*.022),-.60+i*.55+row*.065,.53+row*.32),
                (.19,.51,.285),"Brick",.045)
    for i in range(2):
        panel("Ivory ash-mouth jamb",(side*.896,-.96,.48+i*.31),(.31,.40,.30),"Ivory",.075)
    soft("Brass draft valve",(side*1.18,-.84,1.22),(.148,.092,.148),"Brass")
for i in range(9):
    arc("Ivory arch voussoir",.737,.291,.45,.87,-.973,"Ivory",
        i*math.pi/9+.012,(i+1)*math.pi/9-.012,6)
for k,y in enumerate((-.54,-.04,.44)):
    for i in range(9):
        arc("Curved firebrick shell course",.75,.46-.055*k,.485,.906,y,"Brick",
            i*math.pi/9+.013,(i+1)*math.pi/9-.013,6)
arc("Firebrick mortar under the crown",.758,.304,1.50,.904,-.055,"Brick",count=42)
arc("Recessed mortar behind the ivory arch",.768,.216,.315,.87,-.949,"Ivory",count=42)
# The chimney seats on this flat collar. Its skirt follows the barrel vault underneath.
saddle=[]
for band,(radius,height) in enumerate(((.525,0),(.503,.00),(.46,2.112),(.443,2.178),(.390,2.184),(.343,2.184),(.328,2.139),(.351,2.002))):
    for i in range(64):
        t=i*math.tau/64
        x=radius*math.cos(t)
        y=.12+radius*math.sin(t)
        if band < 2:
            crown=1.146-.054*max(-1,min(1,(y+.05)/.43))
            z=.906+math.sqrt(crown*crown-x*x)-(.052 if band==0 else .006)
        else:
            z=height
        saddle.append((x,y,z))
model("Vault-fitted chimney saddle",saddle,bridges(64,8),"Brick")
for i in range(4):
    x=(i-1.5)*.225
    tube("Charred split log",[(x-.10,-.61,.386),(x,-.63,.40),(x+.095,-.84,.37)],
        [(.072,.053),(.081,.063),(.054,.044)],"DarkWood",10)
exhibit("Firebox",-2.4,1.9)

cuff("Chimney ivory collar",(0,0,.075),.428,.15,"Ivory")
cuff("Chimney brass lower band",(0,0,.193),.425,.135,"Brass")
rings("Continuous recessed kiln flue",[(.208,.351,.351),(.42,.333,.333),(.61,.304,.304),
    (.82,.275,.275),(1.067,.245,.245)],"Brick",segments=40)
for row,(z,rx) in enumerate(((.287,.37),(.55,.334),(.82,.291))):
    for i in range(8):
        a=(i+.50*(row%2))*math.tau/8
        b=a+math.tau/8-.022
        vertices=[]
        for j in range(7):
            t=a+(b-a)*j/6
            for radius,height in ((rx-.045,z),(rx,z+.014),(rx-.034,z+.23),(rx-.083,z+.24)):
                vertices.append((radius*math.cos(t),radius*math.sin(t),height))
        model("Chimney curved kiln brick",vertices,bridges(4,7)+[(0,1,2,3),(24,25,26,27)],"Brick",bevel=.012)
cuff("Riveted chimney band",(0,0,1.084),.379,.126,"Brass")
for i in range(8):
    t=i*math.tau/8
    soft("Chimney rivet",(.367*math.cos(t),.367*math.sin(t),1.082),(.071,.071,.071),"Brass")
rings("Open chimney mouth",[(1.125,.427,.427),(1.18,.471,.471),(1.29,.461,.461),(1.32,.398,.398),
    (1.32,.329,.329),(1.257,.296,.296),(1.125,.299,.299)],"Ivory",thickness_closed=False)
cuff("Soot recess",(0,0,1.124),.297,.031,"Iron")
exhibit("Chimney",-1,-4.4)

# Washing station. Front shell, dished porthole, tub and textile accessories are independent.
panel("Chamfered laundry foundation",(0,-.25,.075),(6.26,3.30,.15),"Towel",.23)
for i in range(8):
    x=(i-3.5)*.693
    panel("Laundry inset tile",(x,-1.52,.146),(.67,.47,.050),"Ivory" if i%2 else "Blue",.054)
panel("Continuous enamel counter top",(0,.68,1.913),(6.09,1.31,.14),"Blue",.14)
exhibit("LaundryFoundation",5.5,7.1)

panel("Back of pressed enamel cabinet",(0,.551,.91),(1.77,.246,1.52),"Blue",.12)
panel("Ivory lower skirting",(0,0,.164),(1.828,1.43,.256),"Ivory",.165)
panel("Ivory control housing",(0,0,1.657),(1.82,1.432,.402),"Ivory",.178)
for side in (-1,1):
    panel("Deep enamel side panel",(side*.733,.062,.945),(.331,1.365,1.446),"Blue",.12)
    panel("Inset ivory side trim",(side*.879,.057,.961),(.045,.692,1.06),"Ivory",.058,.013)
    for y in (-.44,.43):
        cuff("Inset brass foot",(side*.631,y,.071),.104,.118,"Brass")
control = cuff("Program dial",(-.534,-.73,1.655),.117,.092,"Brass")
control.rotation_euler.x=math.pi/2
plate("Blue instrument panel",(.232,-.711,1.659),.596,.184,.062,"Blue")
for x in (-.292,.23,.39):
    button=cuff("Control pushbutton",(x,-.754,1.66),.046,.045,"Brass")
    button.rotation_euler.x=math.pi/2
arc("Recessed graphite gasket",.468,.082,.116,.92,-.671,"Iron",0,math.tau,64)
arc("Ivory enamel porthole surround",.524,.116,.187,.92,-.713,"Ivory",0,math.tau,56)
plate("Brass door catch",(.588,-.779,.92),.145,.236,.134,"Brass")
exhibit("WasherCabinet",1.25,1.55)

glass = rings("Glass seated behind the door lip",[(-.024,.001,.001),(-.020,.24,.24),(-.010,.424,.424),
    (0,.491,.491),(.012,.495,.495),(.021,.485,.485),(.012,.421,.421),(.002,.24,.24),(-.002,.001,.001)],
    "Glass",segments=64)
glass.rotation_euler.x=math.pi/2
exhibit("WasherGlass",.8,-4.8)

arc("Brushed steel drum rim",.431,.059,.153,0,-.02,"Steel",0,math.tau,64)
arc("Pressed steel inner cylinder",.405,.025,.32,0,.11,"Steel",0,math.tau,64)
for row in range(3):
    for i in range(16):
        t=(i+.5*row)*math.tau/16
        p=(.406*math.cos(t),.016+.129*row,.406*math.sin(t))
        soft("Perforation recess",p,(.027,.027,.023),"Iron")
for i in range(3):
    a=i*math.tau/3
    x,z=.386*math.sin(a),.386*math.cos(a)
    tube("Pressed lift fin",[(x,.246,z),(x*.92,.118,z*.92),(x,-.041,z)],
        [(.026,.035),(.050,.038),(.024,.030)],"Steel",10)
exhibit("WasherDrum",2.74,-4.65)

# The circular segment stays inside the rotating drum at every roll angle.
pool=[]
for i in range(29):
    angle=math.radians(203+134*i/28)
    pool.append((.378*math.cos(angle),.378*math.sin(angle)))
pool.extend((x,-.143+.018*math.cos(x*8)) for x in (.253,.172,.086,0,-.086,-.172,-.253))
water_vertices=[(x*shape,y,z*shape) for y,shape in ((-.078,.97),(-.065,1),(.19,1),(.213,.92)) for x,z in pool]
water_faces=bridges(len(pool),4)+[tuple(reversed(range(len(pool)))),tuple(range(len(pool)*3,len(pool)*4))]
model("Water below the porthole midline",water_vertices,water_faces,"Water",smooth=False,bevel=.009)
exhibit("WashWater",4,-4.7)

def linen(name, x, y, z, width, length, color):
    nx,ny=13,17
    verts=[]
    for i in range(ny):
        t=i/(ny-1)
        for j in range(nx):
            u=j/(nx-1)
            fold=(.025+.035*t)*math.cos((u-.07)*math.tau*3.5)
            verts.append(((u-.5)*width,fold+.11*math.sin(t*math.pi*.8),-t*length+.035*t*math.sin(u*math.tau*1.5)))
    faces=[(i*nx+j,i*nx+j+1,(i+1)*nx+j+1,(i+1)*nx+j) for i in range(ny-1) for j in range(nx-1)]
    cloth=model(name,verts,faces,color,(x,y,z),True)
    m=cloth.modifiers.new("Woven fabric thickness","SOLIDIFY")
    m.thickness=.018
    m=cloth.modifiers.new("Soft hem edge","BEVEL"); m.width=.006; m.segments=2
    for offset in (.026,.05):
        points=[(x+(j/(nx-1)-.5)*width,y+(.060-.035*offset)*math.cos((j/(nx-1)-.07)*math.tau*3.5)+.069,
            z-length+offset+.035*math.sin(j/(nx-1)*math.tau*1.5)) for j in range(nx)]
        tube("Raised linen hem",points,[.007]*nx,color,6)
    return cloth

for x in (-2.78,2.78):
    cuff("Rack post plinth",(x,0,.125),.142,.25,"Brass")
    tube("Laundry rack post",[(x,0,.14),(x,.018,1.73),(x,.022,2.79),(x,0,3.12)],
        [(.094,.088),(.071,.068),(.064,.067),(.052,.055)],"Blue")
    soft("Round rack finial",(x,0,3.14),(.183,.183,.169),"Ivory")
tube("Tensioned clothesline",[(-2.78,0,3.10),(-1.55,0,2.985),(0,0,2.914),(1.55,0,2.985),(2.78,0,3.10)],
    [.022]*5,"DarkWood")
for i in range(5):
    x=(i-2)*.99
    z=2.92+.023*(i-2)**2
    linen("Draped woven towel",x,-.038,z,.64,.545+.047*(i%3),("Cloth","Towel","Canvas")[i%3])
    for side in (-1,1):
        clip=plate("Wooden linen peg",(x+.247*side,-.075,z+.018),.089,.157,.081,"Wood",.035)
        clip.rotation_euler.y=side*.14
exhibit("LaundryRack",6.2,4.3)

basketOutline=soft_outline(.71,.64,.15)
for i,(z,ry) in enumerate(((.13,.92),(.235,.99),(.34,1.045),(.445,1.095))):
    for j,(x,y) in enumerate(basketOutline):
        a=Vector((x*ry,y*ry,z-(.009 if j%2 else 0)))
        x2,y2=basketOutline[(j+1)%len(basketOutline)]
        b=Vector((x2*ry,y2*ry,z+(.009 if j%2 else 0)))
        tube("Interleaved rattan strand",[a,a.lerp(b,.53)+Vector((0,0,.016)),b],
            [(.032,.048),(.041,.051),(.032,.049)],"Rattan",7)
panel("Basket inner lining",(0,0,.248),(.66,.58,.30),"DarkWood",.15)
panel("Woven basket foot",(0,0,.056),(.64,.56,.112),"Rattan",.15)
lip=[(x*1.1,y*1.1,.535) for x,y in basketOutline]
tube("Rolled cane basket lip",lip+[lip[0],lip[1]],[.044]*26,"Wood")
linen("Towel hanging from hamper",0,-.351,.556,.362,.37,"Towel")
panel("Folded linen in hamper",(.09,0,.525),(.46,.41,.115),"Canvas",.056)
exhibit("LaundryBasket",3.62,-3.30)

for kind,color in (("LaundryCloth","Cloth"),("CleanLaundryCloth","Towel")):
    panel("Lower turned seam",(0,0,-.036),(.358,.284,.084),color,.069,.025)
    panel("Folded textile upper",(0,0,.039),(.348,.271,.078),color,.067,.024)
    for y in (-.096,-.069):
        tube("Woven selvage",[(-.143,y,.074),(-.068,y,.078),(.073,y,.078),(.14,y,.072)],
            [.005]*4,"Canvas",6)
    exhibit(kind,5 if kind=="LaundryCloth" else 5.6,-6)
# Joinery and painted fabric of the counter stalls.
panel("Ration stall ivory foundation",(0,0,.13),(4.76,2.30,.26),"Ivory",.18)
panel("Terracotta counter case",(0,0,.51),(4.57,2.14,.63),"Brick",.18)
panel("Ivory worktop",(0,0,.897),(4.89,2.42,.229),"Ivory",.16)
for i in range(4):
    x=(i-1.5)*1.04
    plate("Raised counter moulding",(x,-1.075,.53),.93,.37,.055,"Wood",.07)
    plate("Inset terracotta counter panel",(x,-1.114,.53),.852,.302,.046,"Brick",.07)
for side in (-1,1):
    x=side*2.15
    for y in (-.82,.82):
        panel("Jade canopy post",(x,y,2.02),(.212,.236,2.00),"Jade",.062)
        panel("Jade post foot",(x,y,1.08),(.32,.314,.164),"Jade",.077)
        panel("Brass canopy collar",(x,y,2.824),(.32,.34,.19),"Brass",.060)
        soft("Post rivet",(x,y-.145,2.814),(.087,.067,.088),"Brass")
    panel("Mint food bin side",(side*.863,0,1.112),(.125,1.34,.19),"Mint",.055)
for y in (-.654,.654):
    panel("Mint food bin rim",(0,y,1.11),(1.77,.124,.19),"Mint",.053)
panel("Cream bin liner",(0,0,1.021),(1.7,1.33,.071),"Canvas",.145)
tube("Awning front rod",[(-2.57,-1.24,2.977),(-2.39,-1.24,2.977),(2.39,-1.24,2.977),(2.57,-1.24,2.977)],
    [.08,.072,.072,.08],"Wood")
for i in range(9):
    x=(i-4)*.555
    verts=[]
    count=17
    for j in range(count):
        u=j/(count-1)
        for k in range(7):
            t=k/6
            yy=.98-2.29*u
            zz=3.27-.32*u+.08*math.sin(math.pi*u)-.21*(max(0,u-.86)/.14)**1.6
            zz+=.043*math.sin(math.pi*t)*math.sin(math.pi*u*.9)
            yy-=.074*math.sin(math.pi*t)*(max(0,u-.74)/.26)**2
            verts.append((x+(t-.5)*.560,yy,zz))
    faces=[(j*7+k,j*7+k+1,(j+1)*7+k+1,(j+1)*7+k) for j in range(count-1) for k in range(6)]
    fabric=model("Tailored striped canopy panel",verts,faces,"Coral" if i%2==0 else "Canvas")
    mod=fabric.modifiers.new("Rolled fabric backing","SOLIDIFY")
    mod.thickness=.036
tube("Canopy top seam",[(-2.57,1.0,3.245),(-2.42,1.0,3.245),(2.42,1.0,3.245),(2.57,1.0,3.245)],
    [.076]*4,"Wood")
for x,y,z in ((-1.67,.23,1.02),(1.63,.26,1.02)):
    rings("Glazed pantry jar",[(0,.11,.11),(.06,.152,.150),(.18,.161,.16),(.27,.124,.128),(.30,.091,.093)],
        "Mint",(x,y,z))
    cuff("Jar lid",(x,y,z+.307),.128,.088,"Brass")
exhibit("RationStall",5.0,0.2)

plate("Terracotta sign rail",(0,0,-.145),1.14,.168,.18,"Brick")
arc("Cream molded arch sign",.266,.192,.206,-.131,0,"Ivory")
badge=cuff("Brass sign medallion",(0,-.112,.031),.248,.086,"Brass")
badge.rotation_euler.x=math.pi/2
dish=rings("Embossed bowl",[(0,.060,.047),(.036,.095,.059),(.093,.159,.061),(.104,.162,.062),
    (.105,.151,.054),(.094,.138,.042),(.05,.058,.016)],"Brass",(0,-.178,-.04),thickness_closed=False)
for x in (-.46,.46):
    panel("Sign mounting bracket",(x,0,-.192),(.143,.177,.125),"Brass",.029)
exhibit("BowlSign",6.63,-5.6)

panel("Stock tray terracotta underside",(0,0,-.131),(1.63,1.177,.152),"Brick",.178)
panel("Tray cream inset bed",(0,0,-.042),(1.47,1.005,.103),"Ivory",.155)
outline=soft_outline(1.575,1.111,.17)
tube("Rolled wooden tray rim",[(x,y,.014) for x,y in outline+[outline[0],outline[1]]],[.044]*26,"Wood")
for sx in (-1,1):
    tube("Mint curved tray handle",[(sx*.655,-.29,.033),(sx*.705,-.229,.126),(sx*.744,-.128,.171),
        (sx*.747,.114,.171),(sx*.714,.235,.113),(sx*.668,.282,.047)],[.046,.044,.045,.045,.045,.046],"Mint")
    for y in (-.283,.283):
        panel("Brass handle saddle",(sx*.671,y,.035),(.148,.118,.090),"Brass",.046)
    for y in (-.393,.393):
        panel("Jade tray foot",(sx*.552,y,-.226),(.24,.176,.108),"Jade",.064)
exhibit("StockTray",7.7,-5.50)

panel("Rounded terracotta chest plinth",(0,0,.136),(3.72,2.22,.256),"Brick",.19)
panel("Chest cavity floor",(0,0,.39),(3.53,1.97,.313),"Wood",.174)
for side in (-1,1):
    panel("Chest end timber",(side*1.655,0,.728),(.271,2.065,.741),"Jade",.14)
    panel("Chest face frame",(0,side*.984,.732),(3.55,.233,.742),"Jade",.14)
    for i in range(5):
        x=(i-2)*.64
        plate("Individually inlaid jade plank",(x,side*1.099,.741),.594,.569,.054,"Jade",.051)
    panel("Brass chest rim rail",(0,side*1.009,1.061),(3.64,.244,.157),"Brass",.067)
    for x in (-1.49,1.49):
        plate("Ivory corner band",(x,side*1.136,.741),.185,.682,.12,"Ivory",.042)
        for z in (.504,.989):
            soft("Corner band rivet",(x,side*1.205,z),(.076,.061,.076),"Brass")
# The curved planked lid is installed open to keep the stock visible when playing.
for i in range(6):
    x=(i-2.5)*.59
    sections=[(-.07,1.99),(.10,2.00),(.37,1.967),(.68,1.877),(.96,1.681),(1.164,1.350)]
    vertices=[]
    for y,z in sections:
        vertices += [(x-.292,y,z-.085),(x+.292,y,z-.085),(x+.292,y,z),(x-.292,y,z)]
    model("Curved enamel lid slat",vertices,bridges(4,len(sections))+[(0,1,2,3),(20,21,22,23)],"Jade",bevel=.028)
for x in (-1.51,1.51):
    tube("Ivory lid reinforcement",[(x,y,z+.005) for y,z in sections],[.083]*len(sections),"Ivory")
    cuff("Brass lid hinge",(x,.983,1.263),.125,.151,"Brass").rotation_euler.y=math.pi/2
plate("Recessed lock escutcheon",(0,-1.169,.946),.391,.31,.139,"Brass",.071)
soft("Lock recess",(0,-1.249,.952),(.086,.014,.096),"Iron")
exhibit("StorageChest",10,1.7)

panel("Vanilla wall panel",(0,0,1.011),(4,.56,2.02),"Ivory",.123)
panel("Vanilla recessed wall field",(0,-.271,1.04),(3.267,.11,1.503),"Ivory",.082)
panel("Molded wall footing",(0,0,.167),(4,.685,.326),"Ivory",.108)
# Coping has a gentle sag between pillars, like the meadow sheet.
tube("Mint wall coping",[(-2.0,0,1.987),(-1.85,0,1.994),(-1.44,0,1.978),(-.64,0,1.911),
    (.64,0,1.911),(1.44,0,1.978),(1.86,0,1.994),(2.0,0,1.987)],[(.329,.127)]*8,"Mint",20)
def pillar(x,y,z,scale=1):
    for name,rel,s,color in (("Vanilla column foot",.15,(.74,.72,.30),"Ivory"),
        ("Jade fluted shaft",1.16,(.492,.528,1.91),"Jade"),
        ("Mint capital",2.15,(.71,.68,.28),"Mint")):
        panel(name,(x,y,z+rel*scale),tuple(n*scale for n in s),color,.15*scale)
    cuff("Finial collar",(x,y,z+2.304*scale),.165*scale,.072*scale,"Ivory")
    soft("Brass column finial",(x,y,z+2.40*scale),(.281*scale,.28*scale,.234*scale),"Brass")
for x in (-1.69,1.69):
    pillar(x,-.115,0,.91)
exhibit("FactoryWall",-9,4.1)

def sconce(x,y,z,scale=1):
    plate("Sconce mounting plate",(x,y+.071*scale,z+.215*scale),.28*scale,.36*scale,.093*scale,"Jade")
    tube("Looped brass sconce arm",[(x,y+.077*scale,z+.26*scale),(x,y-.098*scale,z+.32*scale),
        (x,y-.221*scale,z+.176*scale)], [.04*scale]*3,"Brass")
    cuff("Brass lamp shade",(x,y-.223*scale,z+.124*scale),.202*scale,.109*scale,"Brass")
    soft("Ivory lamp diffuser",(x,y-.223*scale,z-.019*scale),(.302*scale,.297*scale,.286*scale),"Lamp")
for x in (-2.06,2.06):
    pillar(x,0,0,1.18)
    panel("Factory arch jamb",(x*.802,0,1.018),(.40,.61,2.04),"Ivory",.092)
    sconce(x*.804,-.348,1.657,.70)
arc("Factory entry masonry reveal",1.468,.349,.61,1.979,0,"Ivory")
arc("Molded ivory arch fascia",1.508,.271,.16,1.979,-.333,"Ivory")
arc("Mint factory crest",1.773,.141,.711,1.979,0,"Mint")
arc("Brass entry reveal line",1.474,.032,.062,1.979,-.397,"Brass")
exhibit("FactoryArch",.2,6.4)
sconce(0,0,0)
exhibit("WallSconce",8.2,-4.0)

for side in (-1,1):
    # Build each door in its own hinge coordinates, then hang the leaf open in the yard.
    hinge=Vector((side*1.47,0,0))
    first=len(parts)
    for i in range(6):
        offset=i*.246
        x=side*(1.47-offset-.123)
        roof=1.979+math.sqrt(max(0,1.395**2-x*x))
        height=roof-.076
        panel("Vertical jade door board",(x,0,.076+height*.5),(.238,.137,height),"Jade",.042,.022)
    for z in (.41,1.36):
        panel("Green door cross-rail",(side*.755,.097,z),(1.40,.112,.154),"Mint",.047)
    soft("Round brass door handle",(side*.237,-.116,1.19),(.172,.131,.172),"Brass")
    for z in (.37,1.62):
        tube("Brass strap hinge",[(side*1.448,.097,z),(side*1.38,.133,z),(side*1.235,.116,z)],
            [(.056,.036),(.064,.033),(.044,.025)],"Brass")
    turn=side*math.radians(78)
    rotation=Matrix.Rotation(turn,3,"Z")
    for obj in parts[first:]:
        obj.location=hinge+rotation@(obj.location-hinge)
        obj.rotation_euler.z+=turn
exhibit("FactoryDoors",10.6,7)

for i,(x,y,h,w) in enumerate(((-1.37,.18,1.45,.98),(-.63,.064,2.14,1.13),(.05,.148,2.62,1.29),
    (.84,.093,1.87,1.08),(1.47,.04,1.32,.85))):
    face=boulder("Weathered quarry ridge face",(x,y,0),(w,.72 if i%2 else .93,h),"Stone" if i%2 else "Bedrock",21+i)
    peak_x=w*.075
    hit, top, _, _ = face.ray_cast(Vector((peak_x,0,h*1.3)),Vector((0,0,-1)))
    if not hit:
        continue
    cap_z=top.z-.055
    moss=soft("Sod rooted to the ridge face",(x+peak_x,y,cap_z),(w*.51,.43,.19),"Leaf",.14)
    if i%2==0:
        for p in range(5):
            t=p*math.tau/5
            px, py=.051*math.cos(t), .051*math.sin(t)
            hit, surface, _, _ = moss.ray_cast(Vector((px,py,.30)),Vector((0,0,-1)))
            if hit:
                soft("Quarry wildflower petal",(x+peak_x+px,y+py,cap_z+surface.z+.011),
                    (.088,.093,.050),"Ivory")
        soft("Golden wildflower eye",(x+peak_x,y,cap_z+.111),(.068,.071,.061),"Brass")
exhibit("QuarryRidge",-9,8)


for z,rad,color in ((.055,.53,"Iron"),(.18,.49,"Brick"),(.81,.447,"Brick"),(.89,.49,"Brass"),(.96,.53,"Jade")):
    if color=="Brick" and z>.5:
        continue
    cuff("Industrial stack collar",(0,0,z),rad,.072,color)
rings("Tapered factory stack body",[(.13,.48,.48),(.38,.453,.453),(.84,.411,.411),(.91,.396,.396)],"Brick")
rings("Recessed stack cap",[(.905,.49,.49),(.945,.536,.536),(1.010,.527,.527),(1.025,.466,.466),
    (1.025,.379,.379),(.974,.362,.362),(.918,.366,.366)],"Jade",thickness_closed=False)
for i in range(6):
    t=i*math.tau/6
    soft("Stack brass collar rivet",(.49*math.cos(t),.49*math.sin(t),.884),(.08,.08,.013),"Brass")
exhibit("FactoryStack",8.45,6.3)

# Plot signs and guards are physical assets used during the assembly sequence.
panel("Build plot inlaid paving",(0,0,.009),(7.8,7.15,.020),"Earth",.27,.007)
panel("Jade build sign post",(0,0,.73),(.29,.31,1.42),"Jade",.072)
plate("Rounded build sign panel",(0,0,1.398),1.389,.661,.252,"Brass",.126)
for s in (-1,1):
    p=plate("Hammer enamel handle",(0,s*.152,1.347),.104,.389,.038,"Iron",.032)
    p.rotation_euler.y=s*.52
    p=plate("Hammer enamel head",(s*.112,s*.157,1.524),.411,.108,.043,"Iron",.039)
    p.rotation_euler.y=s*.52
for x in (-3.73,3.73):
    for y in (-3.39,3.39):
        cuff("Safety bollard",(x,y,.118),.149,.24,"Jade")
        soft("Brass bollard reflector",(x,y,.228),(.281,.275,.121),"Brass")
exhibit("ConstructionPlot",12,7)
for x in (-.465,.465):
    panel("Construction guard foot",(x,0,.071),(.251,.382,.144),"Iron",.058)
    panel("Construction guard upright",(x,0,.275),(.133,.184,.372),"Jade",.033)
plate("Amber safety rail",(0,0,.477),1.19,.313,.159,"Brass",.064)
for x in (-.316,0,.316):
    for side in (-1,1):
        p=plate("Ivory warning inlay",(x,side*.079,.48),.122,.242,.035,"Ivory",.037)
        p.rotation_euler.y=-.39*side
exhibit("ConstructionGuard",9,-3)

for i in range(-2,3):
    x=i*1.28
    panel("Locked gate picket",(x,0,1.81),(.125,.155,3.60),"Jade",.040)
    soft("Brass gate finial",(x,0,3.59),(.18,.183,.24),"Brass")
for z in (.45,2.64):
    panel("Mint gate rail",(0,0,z),(6.25,.175,.179),"Mint",.065)
plate("Pass lock plaque",(0,-.12,1.80),.52,.49,.21,"Brass",.112)
soft("Keyhole insert",(0,-.233,1.786),(.103,.023,.148),"Iron")
exhibit("FrontierBars",14.0,-1.0)
pillar(0,0,0,1.4)
exhibit("FrontierPost",11.7,-4.6)

verts=[(-.50,-.50,-.5),(.50,-.50,-.5),(.50,.50,-.5),(-.50,.50,-.5),
       (-.50,-.50,.50),(.50,-.50,.50),(.50,.50,.50),(-.50,.50,.50)]
model("Ground volume with flat collision-aligned top",verts,[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],"Earth",smooth=False)
exhibit("TerrainSurface",14.5,-5)
panel("Glazed pavement stone",(0,0,0),(1.0,1.0,1.0),"Ivory",.11,.025)
exhibit("PavingInsert",16,-5)

# Standalone shore and valley props use custom sections as well.
def shell_profile(j,i):
    u=i/24; a=(j/19-.5)*2.49
    rib=1+.067*math.cos(a*22)
    r=.511*u* rib
    return (r*math.sin(a),r*math.cos(a)-.20, .29*max(0,math.sin(math.pi*u*.92))*(.83+.17*math.cos(a)))
v=[shell_profile(j,i) for i in range(25) for j in range(20)]
f=[(i*20+j,i*20+j+1,(i+1)*20+j+1,(i+1)*20+j) for i in range(24) for j in range(19)]
shell=model("Fluted scallop shell",v,f,"Coral")
thickness=shell.modifiers.new("Rolled shell thickness","SOLIDIFY"); thickness.thickness=.032
exhibit("Shell",13,-5)
for i in range(4):
    z=(i-1.5)*.17
    tube("Curled shore foam trail",[(-.064,z,.02),(.009,z+.095,.045),(.078,z+.225,.052),(.133,z+.383,.018)],
        [(.022,.02),(.046,.025),(.046,.029),(.014,.011)],"Foam")
exhibit("ShoreFoam",14,-5)
panel("Shore water panel",(0,0,0),(1,1,1),"Sea",.11,.026)
exhibit("ShoreWater",15.2,-5)
rings("Lava inner pool",[(0,1.54,1.57),(.023,1.75,1.79),(.057,1.69,1.7)],"Lava",distortion=.11)
for i in range(8):
    t=i*math.tau/8
    boulder("Basalt lava lip",(1.59*math.cos(t),1.59*math.sin(t),.004),
        (.514,.51,.12+.029*(i%4)),"Bedrock",i+16)
for i in range(3):
    soft("Molten blister",(.32*math.cos(i*2.3),.68*math.sin(i*2.3),.050),(.58,.46,.065),"Ember")
exhibit("LavaVent",15,3)
boulder("Rock cliff section",(0,0,-.5),(1.04,1.03,1.005),"Bedrock",9)
exhibit("CliffFace",16.5,7)

references=bpy.data.collections.new("Concept sheets")
bpy.context.scene.collection.children.link(references)
for i,name in enumerate(("WorkshopConcept.png","MeadowConcept.png")):
    img=bpy.data.images.load(str(ROOT/"ArtReference"/name),check_existing=True)
    img.pack()
    obj=bpy.data.objects.new(name,None)
    obj.empty_display_type="IMAGE"
    obj.data=img
    obj.empty_display_size=9.5
    obj.location=(-6+13*i,11,5)
    obj.rotation_euler.x=math.pi/2
    references.objects.link(obj)
for img in bpy.data.images:
    if img.filepath_raw and Path(img.filepath_raw).parent==SURFACES:
        img.pack()
        img.filepath=bpy.path.relpath(str(SURFACES/(img.name+".png")),start=str(ROOT/"ArtReference"))
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=="VIEW_3D":
            region=area.spaces.active.region_3d
            region.view_distance=22
            region.view_location=(2,0,1)
            region.view_rotation=Vector((.64,-1,.68)).to_track_quat("Z","Y")
            area.spaces.active.shading.color_type="MATERIAL"
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/"ArtReference/WorkshopKit.blend"))
