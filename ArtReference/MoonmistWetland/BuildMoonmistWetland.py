import bpy, math, random, json
from pathlib import Path
from mathutils import Vector, Quaternion
from mathutils.geometry import tessellate_polygon

ROOT=Path(r'D:\GitHub\School\Slime-Rancher-Like\Slime-Rancher-Like')
ART=ROOT/'Assets/00.Main/02.Art/Models/MoonmistWetland'
SRC=ROOT/'ArtReference/MoonmistWetland'
ART.mkdir(exist_ok=True)
SRC.mkdir(exist_ok=True)
rng=random.Random(7295)
scene=bpy.data.scenes.new('Moonmist Wetland')
bpy.context.window.scene=scene
geo=scene.collection
SWATCH={
 'Peat':'496B6B','PeatEdge':'36565E','Mud':'597577','Grass':'6F9376','GrassLight':'85A286','Moss':'8CA174',
 'Slate':'66788C','SlateBlue':'647D8A','SlateEdge':'4B6073','Violet':'788398','EdgeDark':'435A70',
 'Deck':'AD8C74','DeckPale':'B79D83','DeckDeep':'846E67','Rope':'D9BD83','Copper':'B87C5F','DarkCopper':'635A63',
 'Lamp':'FFD698','LampPearl':'F1ECCA','GlassSky':'8BBCCA','Reed':'73764D','ReedLight':'A9AF77','ReedHead':'736151',
 'Trunk':'54636D','Cypress':'4E7A76','CypressLight':'719590','Needles':'607F87','Lily':'829C84','Bud':'E3B5B8',
 'Moon':'C5D7C1','Water':'699DA7','LotusCream':'F3D47C','LotusShade':'BD924E','LotusHole':'795C57',
 'DuckTeal':'518579','DuckSoot':'506777','DuckWing':'81918C','DuckChest':'C4927D','DuckGold':'F0B55F',
 'Meat':'C77778','Fat':'F3CEAF','Fish':'4A6F91','FishDark':'344C75','FishBright':'B6E3DD','Eye':'253C4D'}
MAT={}
def xyz(p):
    x,z,h=p
    return Vector((-x,-z,h))
def lin(x): return x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4
def material(key):
    if key in MAT: return MAT[key]
    h=SWATCH[key]
    c=tuple(lin(int(h[i:i+2],16)/255) for i in (0,2,4))+(1,)
    m=bpy.data.materials.get('Moonmist_'+key) or bpy.data.materials.new('Moonmist_'+key)
    m.diffuse_color=c
    m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=c
    bs.inputs['Roughness'].default_value=.78 if key not in ('GlassSky','Water','Lamp','FishBright') else .32
    if key in ('Lamp','LampPearl'):
        bs.inputs['Emission Color'].default_value=c
        bs.inputs['Emission Strength'].default_value=1.35
    MAT[key]=m
    return m
def stable_name(obj,name):
    previous=bpy.data.objects.get(name)
    if previous is not None and previous!=obj and not previous.users_scene:
        previous.name=name+' (previous export)'
    obj.name=name

def mesh(name, pts, faces, keys, smooth=False):
    m=bpy.data.meshes.new(name)
    m.from_pydata([xyz(p) for p in pts], [], faces)
    m.update()
    o=bpy.data.objects.new(name,m)
    bpy.context.scene.collection.objects.link(o)
    stable_name(o,name)
    for key in dict.fromkeys(keys): m.materials.append(material(key))
    slots={s.name: i for i,s in enumerate(m.materials)}
    for poly,key in zip(m.polygons,keys):
        poly.material_index=slots['Moonmist_'+key]
        poly.use_smooth=smooth
    return o
def marker(name,p):
    o=bpy.data.objects.new(name,None)
    o.location=xyz(p)
    o.empty_display_size=.4
    bpy.context.scene.collection.objects.link(o)
    stable_name(o,name)
    return o
def ring(x,z,rx,rz,n=18,jitter=.09,angle=0):
    pts=[]
    for i in range(n):
        a=2*math.pi*i/n
        dx,dz=math.cos(a)*rx,math.sin(a)*rz
        j=1+rng.uniform(-jitter,jitter)
        pts.append((x+j*(dx*math.cos(angle)-dz*math.sin(angle)),z+j*(dx*math.sin(angle)+dz*math.cos(angle))))
    return pts
def bank(name, outline, top, bottom, cover='Grass', edge='PeatEdge', taper=.90, relief=.08, inset=.80):
    n=len(outline)
    cx=sum(x for x,z in outline)/n
    cz=sum(z for x,z in outline)/n
    def pt(i,fac,h):
        x,z=outline[i]
        return(cx+(x-cx)*fac,cz+(z-cz)*fac,h)
    p=[]
    for fac,h in [(taper,bottom),(1.,top-.24),(inset,top)]:
        p.extend(pt(i,fac,h+(rng.uniform(-relief,relief) if fac!=inset else 0)) for i in range(n))
    p.append((cx,cz,top))
    f=[]; k=[]
    for j in range(n):
        a=(j+1)%n
        for b in (0,n):
            f.extend(((b+j,b+a,b+n+a),(b+j,b+n+a,b+n+j)))
            k.extend((edge, rng.choice((edge,'Peat','SlateBlue'))))
        f.append((3*n,2*n+j,2*n+a))
        k.append(cover if cover not in ('Grass','Moss') or j%4 else 'GrassLight')
    f.append(tuple(reversed(range(n))))
    k.append(edge)
    return mesh(name,p,f,k)
def ellipse(name,x,z,rx,rz,top,bottom,cover='Grass',edge='PeatEdge',**kw):
    return bank(name,ring(x,z,rx,rz,kw.pop('n',18),kw.pop('jitter',.10),kw.pop('angle',0)),top,bottom,cover,edge,**kw)
def box(name,x,z,h,w,d,th,color,ang=0):
    c,s=math.cos(ang),math.sin(ang)
    base=[(-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2)]
    p=[(x+u*c-v*s,z+u*s+v*c,h+q*th/2) for q in (-1,1) for u,v in base]
    return mesh(name,p,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],[color]*6)
def rod(name,a,b,ra,rb,k,n=7,smooth=False):
    a,b=Vector(a),Vector(b)
    v=(b-a).normalized()
    q=v.cross(Vector((0,0,1)) if abs(v.z)<.9 else Vector((0,1,0))).normalized()
    w=v.cross(q)
    p=[tuple(c+(q*math.cos(2*math.pi*i/n)+w*math.sin(2*math.pi*i/n))*r) for c,r in ((a,ra),(b,rb)) for i in range(n)]
    f=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]+[tuple(reversed(range(n))),tuple(range(n,2*n))]
    return mesh(name,p,f,[k]*len(f),smooth)
def orb(name,x,z,h,rx,rz,ry,keys,n=10,m=6,turn=0):
    p=[(x,z,h-ry)]
    for j in range(1,m):
        t=-math.pi/2+math.pi*j/m
        for i in range(n):
            a=2*math.pi*i/n
            u=math.cos(a)*rx*math.cos(t)
            v=math.sin(a)*rz*math.cos(t)
            p.append((x+u*math.cos(turn)-v*math.sin(turn),z+u*math.sin(turn)+v*math.cos(turn),h+ry*math.sin(t)))
    p.append((x,z,h+ry))
    f=[]; col=[]
    for i in range(n):
        a=(i+1)%n
        f.extend(((0,1+a,1+i),(len(p)-1,1+(m-2)*n+i,1+(m-2)*n+a)))
        col.extend((keys[0],keys[-1]))
        for j in range(m-2):
            f.append((j*n+1+i,j*n+1+a,(j+1)*n+1+a,(j+1)*n+1+i))
            col.append(keys[min(len(keys)-1,1+j*len(keys)//m)])
    return mesh(name,p,f,col,True)
def bundle(label, fn):
    old=set(bpy.context.scene.objects)
    fn()
    obs=[o for o in bpy.context.scene.objects if o not in old and o.type=='MESH']
    if not obs: return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    bpy.ops.object.join()
    o=bpy.context.object
    stable_name(o,label)
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return o
def leaves(name,p,end,width,key,drop=.12):
    a,b=Vector(p),Vector(end)
    v=b-a
    side=Vector((-v.y,v.x,0))
    if side.length<.0001: side=Vector((.3,.9,0))
    side.normalize()
    m=a.lerp(b,.56)+Vector((0,0,drop))
    return mesh(name,[tuple(a),tuple(m-side*width),tuple(m+Vector((0,0,.05))),tuple(m+side*width),tuple(b)],[(0,2,1),(0,3,2),(1,2,4),(2,3,4)],[key]*4)
def tuft(x,z,h,size=1):
    for i in range(rng.randint(3,6)):
        a=rng.uniform(0,6.28)
        dx,dz=math.cos(a),math.sin(a)
        length=rng.uniform(.45,1.08)*size
        leaves('reed leaf',(x+rng.uniform(-.1,.1),z+rng.uniform(-.1,.1),h),(x+dx*length*.43,z+dz*length*.43,h+length),.056*size,rng.choice(('Reed','ReedLight','Moss')))
    if rng.random()<.6:
        length=rng.uniform(.75,1.25)*size
        a=(x+.18*size,z-.13*size,h+length)
        rod('rush stem',(x,z,h),a,.021*size,.020*size,'Reed',5)
        rod('brown cattail',a,(a[0]+.033,a[1]-.025,a[2]+.27*size),.064*size,.041*size,'ReedHead',7,True)
def cypress(x,z,h,size):
    lean=rng.uniform(-.9,.9)*size
    a=(x,z,h); b=(x+lean*.4,z+.15*size,h+2.6*size); c=(x+lean,z+.38*size,h+5.4*size)
    rod('root flare',a,b,.40*size,.22*size,'Trunk',9)
    rod('trunk',b,c,.22*size,.08*size,'Trunk',9)
    for i in range(4):
        angle=rng.uniform(0,6.28)
        d=(x+math.cos(angle)*size*1.1,z+math.sin(angle)*size*1.1,h-.08)
        rod('cypress root',(x,z,h+.52*size),d,.13*size,.028*size,'Trunk',6)
    for i in range(4):
        a0=rng.uniform(0,6.28); r=rng.uniform(.22,.72)*size
        dd=(x+lean+math.cos(a0)*r,z+.38*size+math.sin(a0)*r,h+(3.55+i*.59)*size)
        orb('mist cypress canopy',*dd,rng.uniform(1.18,1.94)*size,rng.uniform(1.02,1.55)*size,(1.42-i*.16)*size,['Cypress','Needles',rng.choice(('CypressLight','Cypress'))],11,6)
def lily(x,z,h,size,bloom):
    p=[(x,z,h)]+[(x+math.cos(i*.58)*size,z+math.sin(i*.58)*size,h+.012*math.sin(i)) for i in range(11)]
    mesh('split lily leaf',p,[(0,i,i+1) for i in range(1,11)],['Lily']*10)
    if bloom:
        for i in range(6):
            a=i*math.tau/6
            leaves('lily petal',(x,z,h+.037),(x+math.cos(a)*size*.44,z+math.sin(a)*size*.44,h+.10),size*.13,'Bud',.04)
        orb('lily pollen',x,z,h+.076,.11*size,.11*size,.073*size,['Lamp','LotusCream'],8,4)
def bridge(label, points, width=3.6, rails=True, logs=False):
    for s,(a,b) in enumerate(zip(points,points[1:])):
        ax,az,ah=a; bx,bz,bh=b
        length=math.hypot(bx-ax,bz-az)
        if length<.01: continue
        ux,uz=(bx-ax)/length,(bz-az)/length
        vx,vz=-uz,ux
        # Contiguous closed walking volume. The deck mesh cuts cleanly across the ramp slope.
        p=[(x+side*vx*(width*.5+.14), z+side*vz*(width*.5+.14), h+lift)
           for lift in (-.21,0) for (x,z,h),side in ((a,1),(a,-1),(b,-1),(b,1))]
        f=[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
        mesh('Walk_'+label+'_'+str(s),p,f,['DeckDeep']*6)
        def pieces():
            pieces=max(2,math.ceil(length/(.47 if logs else .46)))
            for i in range(pieces):
                t=(i+.5)/pieces
                x,z=ax+t*(bx-ax),az+t*(bz-az)
                h=ah+t*(bh-ah)-.025
                if logs:
                    rod('lashed log',(x+vx*width*.52,z+vz*width*.52,h-.085),(x-vx*width*.52,z-vz*width*.52,h-.085),.182,.168,rng.choice(('Deck','DeckDeep','DeckPale')),8)
                else:
                    box('worn board',x,z,h,width+rng.uniform(-.12,.16),length/pieces*.935,.10,rng.choice(('Deck','Deck','DeckPale','DeckDeep')),math.atan2(vz,vx))
            if not rails: return
            count=max(2,math.ceil(length/3.4)+1)
            for side in (-1,1):
                prev=None
                for j in range(count):
                    t=j/(count-1)
                    x,z=ax+t*(bx-ax)+side*vx*(width*.5-.06),az+t*(bz-az)+side*vz*(width*.5-.06)
                    h=ah+t*(bh-ah)
                    rod('stilt',(x,z,min(-.49,h-.4)),(x,z,h+.94),.111,.104,'DeckDeep',7)
                    box('post cap',x,z,h+.96,.31,.31,.096,'DeckPale',.13)
                    rod('rope band',(x,z,h+.74),(x,z,h+.82),.123,.123,'Rope',9)
                    if prev:
                        mid=(.5*(prev[0]+x),.5*(prev[1]+z),.5*(prev[2]+h+.84)-.13)
                        rod('rope',prev,mid,.024,.025,'Rope',5)
                        rod('rope',mid,(x,z,h+.84),.025,.024,'Rope',5)
                    prev=(x,z,h+.84)
        bundle('Art_'+label+'_'+str(s),pieces)
        if rails:
            for side in (-1,1):
                xoff,zoff=side*vx*(width*.5-.03),side*vz*(width*.5-.03)
                marker('Rail_'+label+'_'+str(s)+'_'+str(side)+'_A',(ax+xoff,az+zoff,ah+.49))
                marker('Rail_'+label+'_'+str(s)+'_'+str(side)+'_B',(bx+xoff,bz+zoff,bh+.49))
    for j,(x,z,h) in enumerate(points[1:-1]):
        # A deck landing fills the seam where two angled segments meet.
        ellipse('Walk_'+label+'_Joint'+str(j),x,z,width*.73,width*.73,h,h-.25,'Deck','DeckDeep',n=8,jitter=0,inset=.98,relief=0)
def lantern(tag,x,z,h,style=0,short=False):
    y=h+(.69 if short else 1.48)
    def parts():
        rod('lamp post',(x,z,h),(x,z,y+.22),.089,.068,'DeckDeep',8)
        box('lamp foot',x,z,h+.074,.34,.34,.15,'Slate')
        rod('copper base',(x,z,y-.16),(x,z,y-.1),.275,.247,'DarkCopper',6)
        rod('glowing panes',(x,z,y-.09),(x,z,y+.22),.181,.164,'Lamp' if style!=2 else 'LampPearl',6,True)
        rod('arched cap',(x,z,y+.21),(x,z,y+.43),.274,.076,'Copper',6)
        orb('cap bead',x,z,y+.43,.083,.083,.083,['Copper','Lamp'],8,4)
        for i in range(4):
            a=i*math.tau/4+math.pi/4
            u,v=math.cos(a)*.19,math.sin(a)*.19
            rod('frame stay',(x+u,z+v,y-.12),(x+u*.9,z+v*.9,y+.23),.026,.023,'DarkCopper',5)
        if not short:
            # Reed fan, ascending steps and moss discs identify the three branches.
            if style==0:
                for i in range(3):
                    rod('reed emblem',(x,z-.27,y-.11),(x+(i-1)*.15,z-.28,y+.2-(abs(i-1)*.07)),.018,.017,'LampPearl',6)
            elif style==1:
                for i in range(3):
                    box('step emblem',x+(i-1)*.108,z-.256,y-.08+i*.09,.118,.046,.066,'LampPearl')
            else:
                for i in range(3):
                    orb('moss emblem',x+(i-1)*.113,z-.27,y-.026+(.083 if i==1 else 0),.065,.025,.058,['Lamp','LampPearl'],8,4)
    bundle('Lantern_'+tag,parts)
    marker('Light_'+tag,(x,z,y+.05))
def shelter(name,x,z,h,width,depth):
    w,d=width/2,depth/2
    box('Walk_'+name+'_Floor',x,z,h-.14,width,depth,.28,'Deck')
    for u in (-1,1):
        for v in (-1,1):
            rod('post',(x+u*w*.84,z+v*d*.83,h),(x+u*w*.84,z+v*d*.83,h+2.84),.14,.12,'DeckDeep',9)
            rod('stilt',(x+u*w*.84,z+v*d*.83,h),(x+u*w*.84,z+v*d*.83,h-1.9),.18,.21,'DeckDeep')
    for u in (-1,1):
        rod('eaves',(x+u*w*1.08,z-d*1.1,h+2.6),(x+u*w*1.08,z+d*1.1,h+2.6),.13,.13,'Copper',7)
    # Share the ridge and tile edges, then close the roof with an underside and fascia.
    profile=[(-1.11,2.59),(-.69,3.14),(0,3.88),(.69,3.14),(1.11,2.59)]
    p=[(x+offset*w,z-d*1.11+i*depth*2.22/26,h+rise)
       for i in range(14) for offset,rise in profile]
    f,keys=[],[]
    for i in range(13):
        for j in (1,0,2,3):
            a=i*5+j
            f.append((a,a+1,a+6,a+5))
            keys.append(rng.choice(('Cypress','SlateBlue','Needles') if j in (1,2) else ('SlateBlue','Violet','Needles')))
    count=len(p)
    p.extend((px,pz,ph-.09) for px,pz,ph in p[:count])
    f.extend(tuple(index+count for index in reversed(face)) for face in f[:])
    keys.extend(keys[:])
    last_row=count-5
    rim=list(range(5))
    rim.extend(range(9,count,5))
    rim.extend(range(count-2,last_row-1,-1))
    rim.extend(range(last_row-5,0,-5))
    for a,b in zip(rim,rim[1:]+rim[:1]):
        f.append((b,a,a+count,b+count))
        keys.append('SlateEdge')
    mesh('roof tiles',p,f,keys)
    rod('roof ridge',(x,z-d*1.15,h+3.87),(x,z+d*1.15,h+3.87),.127,.135,'Copper',8)
    for u in (-1,1):
        box('bench',x+u*w*.64,z+.17,h+.32,.80,depth*.66,.16,'DeckPale')
def pond_shelf():
    n=28
    outer=ring(25.3,-3.2,6.8,5.6,n,.085)
    inner=ring(24.1,-4.3,1.98,1.40,n,0,.17)
    pts=[(25.3+(x-25.3)*.92,-3.2+(z+3.2)*.92,-.77) for x,z in outer]
    pts += [(x,z,.36) for x,z in outer]
    pts += [(25.3+(x-25.3)*.91,-3.2+(z+3.2)*.91,.60) for x,z in outer]
    pts += [(x,z,.60) for x,z in inner]
    pts += [(24.1+(x-24.1)*.81,-4.3+(z+4.3)*.82,-.06) for x,z in inner]
    faces=[]; keys=[]
    for k,key in enumerate(('SlateEdge','SlateBlue','Moss','SlateBlue')):
        for i in range(n):
            j=(i+1)%n
            a=k*n+i; b=k*n+j
            faces.extend(((a,b,b+n),(a,b+n,a+n)))
            keys.extend((key,key))
    faces.extend((tuple(reversed(range(n))),tuple(range(4*n,5*n))))
    keys.extend(('PeatEdge','Mud'))
    return mesh('Land_E3_PondShelf',pts,faces,keys)

def ground_water():
    lake=ring(0,2,49,39,49,.035)
    bank('Land_Basin',lake,-.64,-4.65,'Mud','PeatEdge',taper=.91,relief=.12,inset=.975)
    poly=[(x*.983,2+(z-2)*.98,.14) for x,z in lake]
    v=[xyz(p) for p in poly]
    idx={tuple(vv):i for i,vv in enumerate(v)}
    faces=[tuple(vv if isinstance(vv,int) else idx[tuple(vv)] for vv in t) for t in tessellate_polygon([v])]
    mesh('Water_Moonmist',poly,faces,['Water']*len(faces))
    ellipse('Land_E1_EntryHill',0,-34,10,7.6,1.03,-.92,'Grass','SlateEdge',inset=.86)
    ellipse('Land_E1_DryRest',-5.2,-34,4.5,3.9,1.28,.15,'Moss','Peat',inset=.87)
    ellipse('Land_E5_Central',0,-.3,10.2,8.7,1.24,-.73,'Grass','SlateEdge',inset=.91)
    ellipse('Land_E2_Reed',-27,1.0,11.8,8.9,.79,-.8,'Grass','Peat',inset=.89)
    ellipse('Land_E2_LogNook',-17.5,-5.9,4.1,3.9,.57,-.71,'Moss','Peat',inset=.90)
    ellipse('Land_E3_Stone',27.0,5.8,10,8,2.24,-.79,'SlateBlue','SlateEdge',inset=.91)
    pond_shelf()
    ellipse('Land_E3_Station',31,10.9,5.3,3.54,2.56,.28,'Slate','SlateEdge',inset=.88)
    ellipse('Land_E4_MossLower',-24,23,6.3,6.3,.94,-.73,'Moss','PeatEdge',inset=.90)
    ellipse('Land_E4_MossHigh',-11.3,25.2,5.7,6,2.41,-.70,'Moss','SlateBlue',inset=.88)
    ellipse('Land_E5_Pavilion',8.4,28.1,7,7,2.36,-.85,'Grass','SlateEdge',taper=.80,inset=.86)
    ellipse('Land_E5_BackCliff',8.7,33.65,6.12,2.65,5.6,-.57,'SlateBlue','SlateEdge',inset=.79)
    for i,(x,z,rx,rz,h) in enumerate(((-40,-24,6,8,1.3),(-42,-9,4,6,1.7),(-42,13,5,8,1.1),(-30,34,8,4,1.25),
              (-13,36,6,3.8,1.4),(25,32,7,5,1.45),(40,19,5,6,2.2),(41,-10,6,8,1.5),(27,-27,8,5.8,1.65))):
        ellipse('Land_Rim_'+str(i),x,z,rx,rz,h,-2.05,'Moss','SlateEdge',inset=.80)
ground_water()
marker('Anchor_Entrance',(0,-40,.88))
marker('Anchor_Gate',(0,-40.4,.88))
marker('Anchor_Interior',(0,-20,1.32))
marker('Anchor_Region',(0,1,0))
bridge('EntranceBoardwalk',[(0,-39.6,1.03),(0,-30.2,1.10),(0,-7.43,1.28)],4.42)
bridge('EntranceRest',[(0,-35,1.1),(-5.1,-34,1.29)],2.4,False)
bridge('OuterEast',[(3.75,-34.1,1.10),(10.5,-29.2,2.84),(25.8,-25.6,3.64),(40,-15.2,3.72),(42.8,4.2,3.72),(38.1,18.2,3.86),(26.2,31.6,4.0),(19.0,35.8,4.0)],3.35)
bridge('OuterNorth',[(19.0,35.8,4.0),(2,39.0,4.0),(-16.0,36.9,3.98),(-32.8,34.3,3.83),(-41.8,24.0,3.70),(-43.5,11.5,3.63)],3.35)
bridge('OuterReturn',[(-43.5,11.5,3.63),(-43.7,-4.6,3.45),(-38.0,-18.6,3.10),(-27.6,-29.4,2.94),(-13.6,-34.5,2.88),(-8,-37.2,2.00),(-4.4,-36.8,1.31)],3.35)
bridge('ReedLogs',[(-7.6,-2.0,1.22),(-15.8,-3.8,.66),(-21.8,-2.5,.80)],2.76,False,True)
bridge('DuckRest',[(-30.0,2.8,.80),(-29.0,4.2,.83),(-28.06,5.23,.83)],1.95,False)
bridge('ReedSlope',[(-32.7,3.8,.84),(-37.1,5.1,1.75),(-43.6,8.7,3.63)],3.30,False)
bridge('WetStoneEntry',[(7.62,1.6,1.26),(12.2,.82,.69),(16.43,1.26,.42)],3.28,False)
for i in range(8):
    x=16.45+.48*i
    z=2.55+.35*i
    h=.45+.225*i
    ellipse('Walk_SunkenStep_'+str(i),x,z,1.19,2.2,h,-.51,'SlateBlue' if i%2 else 'Slate','SlateEdge',n=9,jitter=.1,angle=.21,relief=.02,inset=.92)
bridge('StoneReturn',[(30.1,10,2.54),(35.5,13.4,3.16),(39.8,13.4,3.82)],3.05,True)
bridge('PondDescent',[(27.3,1.95,2.24),(30.2,-2.8,1.22),(28.8,-5.5,.61)],2.91,False)
bridge('MossTrail',[(-5.2,5.8,1.22),(-9.7,11.9,.87),(-15.6,15.1,.77)],2.90,False)
ellipse('Walk_MossLanding',-17.4,16.6,3.3,2.25,.72,-.61,'Moss','Peat',inset=.89)
ellipse('Walk_MossFerry_1',-20.1,18.9,1.55,1.42,.84,-.22,'Moss','SlateBlue',n=11,inset=.88)
bridge('MossRaisedLink',[(-15.0,23.1,2.42),(-16.5,21.5,1.96)],2.25,False)
ellipse('Walk_MossFerry_2',-18.8,23.4,1.65,1.50,1.34,-.28,'Moss','SlateBlue',n=11,inset=.90)
bridge('MossOuterLink',[(-9.9,28.7,2.41),(-12.8,33.9,3.40),(-16.0,36.9,3.98)],2.65,True)
for idx,(a,b) in enumerate((((-17.8,16.3,.66),(-23.6,21.6,.78)),((-22.8,23.5,1.01),(-14.1,23.2,2.21)))):
    rod('Ferry guide rope',a,b,.049,.045,'Rope',7)
    for x,z,h in (a,b):
        rod('Ferry mooring',(x,z,h-.67),(x,z,h+.33),.10,.12,'DeckDeep',8)
        orb('oil marker',x,z,h+.35,.13,.13,.091,['Lamp','LampPearl'],8,4)
for n,x,z,y,s,short in [
 ('EntryLeft',-2.05,-38.15,1.01,0,True),('EntryRight',2.02,-34.88,1.05,1,True),('Approach',2.02,-20,1.19,0,True),
 ('Reed',-27.25,1.55,.79,0,False),('Stone',26.4,7.1,2.24,1,False),('Moss',-11.9,25.2,2.41,2,False),
 ('Pavilion',10.4,26.8,2.36,2,False),('OuterEast',42.1,5.6,3.76,1,True),('OuterNorth',-21,36.7,3.92,2,True),
 ('OuterWest',-44.75,9.7,3.60,0,True),('ReedFork',-12.0,-2.8,.99,0,True),('Central',3.24,-3.55,1.24,2,True),
 ('Pond',28.1,-6.5,.60,1,True),('Mooring',-17.3,15.85,.73,2,True)]:
    lantern(n,x,z,y,s,short)
# Central bronze bell, three mirrors, entrance dry rest and the separated final pavilion.
def bell_parts():
    x,z,h=0.8,.8,1.23
    for side in (-1,1):
        rod('bell column',(x+side*1.58,z,h),(x+side*1.58,z,h+3.63),.18,.13,'DeckDeep',9)
        rod('bell knee',(x+side*1.58,z,h+2.51),(x+side*.84,z,h+3.51),.105,.08,'Deck',7)
        ellipse('bell foundation',x+side*1.57,z,.44,.47,h+.18,h-.06,'SlateBlue','SlateEdge',n=8,inset=.91)
    rod('swing beam',(x-2.0,z,h+3.68),(x+2.0,z,h+3.68),.16,.16,'Deck',8)
    rod('hanger',(x,z,h+3.18),(x,z,h+3.65),.102,.11,'Copper',9)
    rod('bell crown',(x,z,h+3.06),(x,z,h+3.2),.44,.29,'Copper',16,True)
    rod('bell shoulders',(x,z,h+2.63),(x,z,h+3.07),.59,.43,'Copper',18,True)
    rod('bell flare',(x,z,h+2.30),(x,z,h+2.64),.81,.585,'Copper',18,True)
    rod('bell lip',(x,z,h+2.24),(x,z,h+2.32),.839,.825,'DarkCopper',18,True)
    rod('bell rope',(x,z,h+1.04),(x,z,h+2.38),.027,.030,'Rope',7)
    orb('rope knot',x,z,h+1.03,.12,.11,.13,['Rope','DeckPale'],9,5)
    for i,(mx,mz) in enumerate(((-3.7,1.27),(4.7,2.05),(.8,5.05))):
        ellipse('mirror plinth',mx,mz,.73,.69,h+.29,h-.045,'SlateBlue','SlateEdge',n=10)
        rod('mirror bronze back',(mx,mz-.07,h+.76),(mx,mz+.12,h+1.03),.62,.62,'DarkCopper',16,True)
        rod('mirror face',(mx,mz+.12,h+1.03),(mx,mz+.164,h+1.085),.544,.546,'GlassSky',16,True)
        orb('branch stud',mx,mz-.36,h+.54,.11,.08,.11,['LampPearl','Lamp'],7,4)
bundle('Landmark_MoonBell',bell_parts)
bundle('Landmark_DryRest',lambda:shelter('Rest',-5.35,-34.8,1.29,4.0,3.4))
bundle('Landmark_Pavilion',lambda:shelter('Pavilion',8.48,28.1,2.46,7.4,6.1))
# Separate collider-only floors coincide with the shelter floor boards in the models.
box('Walk_DryRestFloor',-5.35,-34.8,1.20,4.0,3.4,.18,'DeckDeep')
box('Walk_PavilionFloor',8.48,28.1,2.34,7.4,6.1,.24,'DeckDeep')
ellipse('Walk_BellLanding',5.2,7.72,2.35,2.52,1.28,-.59,'Slate','SlateEdge',n=11,inset=.91)
ellipse('Walk_PavilionLanding',8,22.28,3.0,2.05,2.44,-.81,'Slate','SlateEdge',n=12,inset=.92)
for x,z,h in ((5.2,8.6,1.3),(8,21.0,2.40)):
    for side in (-1,1):
        rod('Bridge mooring',(x+side*1.13,z,h-.5),(x+side*1.13,z,h+.63),.14,.13,'DarkCopper',9)
        orb('Bridge anchor jewel',x+side*1.13,z,h+.64,.13,.13,.11,['Copper','Moon'],8,4)
marker('Feature_Bell',(0.8,.8,2.4))
marker('Feature_BridgeFrom',(5.2,8.95,1.28))
marker('Feature_BridgeTo',(8.01,20.95,2.44))
marker('Feature_Legend',(8.48,28.65,2.46))
# Vegetation is clustered at the edge of habitat floors and around the outer border.
groves=[(-38,-26,1.3,1.44),(-42,-26,1.3,1.22),(-42,-10,1.7,1.56),(-38,14,1.1,1.39),(-43,16,1.1,1.49),
        (-33,34,1.25,1.42),(-26.7,34,1.25,1.14),(-13,36.6,1.4,1.54),(-5,37,.14,1.37),
        (28,32,1.45,1.31),(39,21,2.2,1.52),(41,19,2.2,1.24),(42.7,-8.36,1.5,1.58),
        (31,-28,1.65,1.10),(24,-27,1.65,1.37),(-31,7,.78,1.11),(-32,-5.1,.8,1.06),(-22.6,7.3,.82,1.0),(-26.7,26.8,.98,.88)]
for i,(x,z,y,s) in enumerate(groves):
    bundle('Plants_Cypress_'+str(i),lambda x=x,z=z,y=y,s=s:cypress(x,z,y,s))
    marker('Trunk_'+str(i),(x,z,y+1.20*s)).scale=(s,s,s)
def reeds(x,z,h,n,spread):
    for i in range(n):
        a=rng.uniform(0,math.tau);r=math.sqrt(rng.random())*spread
        tuft(x+r*math.cos(a),z+r*math.sin(a),h,rng.uniform(.54,1.19))
for i,(x,z,h,n,spread) in enumerate(((-34,.3,.72,27,2.4),(-29,6.0,.75,15,1.55),(-26.7,-5.6,.55,20,1.85),
        (-19.8,4.8,.53,22,1.65),(-20.2,-10,.28,15,1.55),(-7,-6.0,.98,13,1.45),(6.8,-4.17,.96,14,1.66),
        (20.3,-6.5,.28,21,1.65),(25.7,-7.4,.33,15,2.0),(19.5,3.4,.38,11,1.45),
        (-28.5,23.8,.61,19,1.50),(-9.3,27.5,2.41,14,1.39),(-7,-38.2,.77,19,1.3),(8.0,-35.1,.81,16,1.63),
        (-26,-23.9,.10,18,1.8),(14.3,-17,.13,18,1.9),(27,23.5,.11,17,2.05),(-28.5,11.3,.14,15,1.55))):
    bundle('Plants_Rushes_'+str(i),lambda x=x,z=z,h=h,n=n,spread=spread:reeds(x,z,h,n,spread))
def water_garden():
    for x,z,m in [(-21.5,9.6,12),(-35,12.6,9),(-6,15,9),(12.8,13.3,9),(21,-10,11),(13.2,-14.7,7),(-16.5,-18.9,12),(-13.2,20.5,7),(18,20.6,7)]:
        for j in range(m):
            a=rng.uniform(0,math.tau);r=rng.uniform(.2,2.2)
            lily(x+r*math.cos(a),z+r*math.sin(a),.167,rng.uniform(.21,.48),j%4==0)
bundle('Plants_WaterLilies',water_garden)
for i,(x,z,y) in enumerate(((-8.1,-30,1.02),(-9,-38,.65),(-4,-6,.98),(4,4,1.21),(-31,-3.1,.8),(-25,6.8,.78),(-21,19.1,.84),
          (-27.5,25.8,.91),(-9.2,22.9,2.4),(23.9,9.7,2.24),(29.9,8.64,2.25),(25.2,11.9,2.23),(30.0,-6.1,.61),(9.4,32.7,2.36))):
    ellipse('Land_WornRock_'+str(i),x,z,rng.uniform(.46,.88),rng.uniform(.34,.71),y+rng.uniform(.39,.83),y-.33,
            rng.choice(('Slate','SlateBlue','Moss')),'SlateEdge',n=9,angle=rng.uniform(-.6,.6),inset=.64)
# Six height-bounded habitats and two resupplying food points in each.
for name,p in [('E1_OuterDeck',(-17.0,-33.21,2.88)),('E2_ReedIsland',(-27.5,.15,.79)),('E3_Station',(31,10.8,2.56)),('E3_PondShelf',(25.7,-3.62,.60)),
               ('E4_MossShoal',(-24.5,23.55,.94)),('E4_MossCrown',(-10.5,24.45,2.41)),('E5_LanternIsland',(3.15,.41,1.24))]:
    marker('Habitat_'+name,p)
food=[
 ('E1_OuterDeck','Lotus',(-14.54,-33.08,2.89)),('E1_OuterDeck','Lotus',(-18.51,-32.03,2.89)),
 ('E2_ReedIsland','Lotus',(-25.8,-3.17,.79)),('E2_ReedIsland','Lotus',(-25.0,-2.25,.79)),('E2_ReedIsland','Duck',(-29.3,3.96,.79)),
 ('E3_Station','Lotus',(31.44,10.40,2.56)),('E3_Station','Duck',(33.0,10.81,2.56)),
 ('E3_PondShelf','Fish',(24.1,-4.3,.61)),('E3_PondShelf','Fish',(24.52,-4.23,.61)),
 ('E4_MossShoal','Lotus',(-25.3,22,.94)),('E4_MossShoal','Duck',(-24.0,24.55,.94)),
 ('E4_MossCrown','Lotus',(-10.3,26,2.41)),('E4_MossCrown','Lotus',(-8.69,24.94,2.41)),
 ('E5_LanternIsland','Lotus',(4.84,-1.11,1.24)),('E5_LanternIsland','Lotus',(4.4,.02,1.24))]
for i,(hab,foodtype,p) in enumerate(food):
    marker(f'Food_{i:02d}_{foodtype}_{hab}',p)
def export(objects,path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active=next(iter(objects))
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH','EMPTY'},
            axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
export(list(scene.objects),ART/'MoonmistWetland.fbx')
scene.world=bpy.data.worlds.new('Wetland twilight')
scene.world.color=(.17,.24,.29)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            st=area.spaces.active
            st.shading.type='SOLID'
            st.shading.color_type='MATERIAL'
            st.overlay.show_overlays=False
            st.region_3d.view_distance=117
            st.region_3d.view_location=(0,0,0)
            st.region_3d.view_rotation=Quaternion((.8205,.4933,.2054,.2080)).normalized()
bpy.data.libraries.write(str(SRC/'MoonmistWetland.blend'),{scene},fake_user=True,compress=True)
(ART/'Moonmist Palette.json').write_text(json.dumps({'colors':[{'name':'Moonmist_'+k,'hex':'#'+v,'roughness': .32 if k in ('GlassSky','Water','Lamp','FishBright') else .78,'metallic': .21 if k in ('Copper','DarkCopper') else 0} for k,v in SWATCH.items()]},indent=2),encoding='utf-8')
print('Wetland exported:',len(scene.objects),'objects',sum(len(o.data.polygons) for o in scene.objects if o.type=='MESH'),'polygons')
