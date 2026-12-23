from pathlib import Path
import bpy
import math
from mathutils import Vector, Quaternion

ROOT=Path(r'D:\GitHub\School\Slime-Rancher-Like\Slime-Rancher-Like')
SRC=ROOT/'ArtReference/MoonmistWetland'
ART=ROOT/'Assets/00.Main/02.Art/Models/MoonmistSlimes'
ART.mkdir(exist_ok=True)
src=SRC/'BuildMoonmistWetland.py'
code=src.read_text(encoding='utf-8').split("def pond_shelf():",1)[0]
code=code.replace("bpy.data.scenes.new('Moonmist Wetland')","bpy.data.scenes.new('Moonmist Slime Accessories')")
code=code.replace("'Moonmist_'+key","'WetSlime_'+key")
exec(compile(code,str(src),'exec'))
ART=ROOT/'Assets/00.Main/02.Art/Models/MoonmistSlimes'
SWATCH={
  'Stem':'557D68','Green':'8FC376','GreenPale':'C3DA8B','Amber':'EBC06C','AmberPale':'FFF1AA',
  'Coral':'D96F72','CoralPale':'F4AB8B','Foxglove':'6F98A5','Banner':'568B83','BannerFold':'396A70',
  'Thread':'EAD2A3','ThreadShade':'B78C6F','Tag':'D3A76B','Tape':'EFD8A1','TapeLight':'F9EDC8',
  'TapeFold':'BC9869','Float':'F2A557','FloatShade':'DA704E','FloatIvory':'F9DC9A','Handle':'465D79',
  'HandleLight':'6D8BA0','Pod':'A7BF7B','PodShade':'76966C','PodLight':'CAD29B','Pea':'CBD38D',
  'Copper':'D58B67','Oxide':'79938C','CopperLight':'F0B785','CopperShade':'9D605A',
  'LampFrame':'768676','LampBronze':'CF9C62','LampGlass':'B6DEB6','LampCore':'FFF1A3','LampGlow':'FDE793'
}
groups=[]
def bind(obj,parent,world=False):
    if world:
        bpy.context.view_layer.update()
        matrix=obj.matrix_world.copy()
        obj.parent=parent
        bpy.context.view_layer.update()
        obj.matrix_world=matrix
    else: obj.parent=parent
    return obj
def actor(name,x,z):
    result=marker(name,(x,z,0))
    groups.append(result)
    return result
def socket(parent,name):
    return bind(marker('Socket_'+name,(0,0,0)),parent)
def part(parent,label,recipe):
    return bind(bundle(label,recipe),parent)
def motion(parent,label,at,recipe):
    p=bind(marker('Motion_'+label,at),parent)
    return part(p,label+' art',recipe)
def turn_profile(name, rings, keys, n=24, cap_start=True, cap_end=True):
    pts=[(math.cos(a*math.tau/n)*r,math.sin(a*math.tau/n)*r,y) for y,r in rings for a in range(n)]
    faces=[]; colors=[]
    for j in range(len(rings)-1):
        for a in range(n):
            b=(a+1)%n
            faces.append((j*n+a,j*n+b,(j+1)*n+b,(j+1)*n+a))
            colors.append(keys[j%len(keys)])
    if cap_start:
        faces.append(tuple(reversed(range(n))));colors.append(keys[0])
    if cap_end:
        faces.append(tuple(range((len(rings)-1)*n,len(rings)*n)));colors.append(keys[-1])
    return mesh(name,pts,faces,colors,True)
def line(name,pts,r,k,n=8):
    for a,b in zip(pts,pts[1:]): rod(name,a,b,r,r*.97,k,n,True)
def leaf_blade(label,bend,tone,lighter):
    pts=[]; faces=[]; styles=[]
    for i in range(8):
        t=i/7
        spread=.105*(math.sin(math.pi*t)**.83)+.005
        x=bend*t*t
        y=.364*t
        z=-.026-.16*t*t
        pts.extend([(x-spread,z,y-.026*t),(x,z+.025*math.sin(math.pi*t),y+.023*math.sin(math.pi*t)),(x+spread,z-.022,y-.019*t)])
    for i in range(7):
        a=i*3
        for off in (0,1):
            p=(a+off,a+off+1,a+off+4,a+off+3)
            faces.extend((p,tuple(reversed(p))))
            styles.extend((tone if off==0 else lighter,tone))
    mesh(label,pts,faces,styles,True)
    path=[pts[i*3+1] for i in range(8)]
    line('leaf rib',[(x,z+.012,h) for x,z,h in path],.009,'Stem',6)
    for i in (2,3,4,5):
        a=pts[i*3+1]
        for end in (pts[(i+1)*3],pts[(i+1)*3+2]):
            line('fine vein',[a,(end[0]*.87+a[0]*.13,end[1]+.009,end[2]+.01)],.0039,'Stem',5)

leaves_owner=actor('SignalLeaf',-2.85,1.14)
leaf_root=socket(leaves_owner,'Head')
def collar():
    orb('leaf calyx',0,0,.028,.139,.124,.079,['Stem','Green'],14,6)
    for i,d in enumerate((-.077,0,.077)):
        rod('leaf petiole',(d*.64,-.013,.018),(d,.003,.090-i*.010),.022,.019,'Stem',7)
part(leaf_root,'Leaf calyx',collar)
for label,loc,bend,color,light in (
  ('GreenLeaf',(-.075,.013,.065),-.152,'Green','GreenPale'),('AmberLeaf',(0,-.032,.078),.022,'Amber','AmberPale'),
  ('CoralLeaf',(.080,-.010,.057),.169,'Coral','CoralPale')):
    motion(leaf_root,label,loc,lambda l=label,b=bend,c=color,d=light:leaf_blade(l,b,c,d))

knot_owner=actor('KnotPennant',-.96,1.14)
pennant=socket(knot_owner,'Back')
def knot_mount():
    orb('Mosscloth saddle',0,-.054,.062,.223,.118,.157,['BannerFold','Banner','Banner'],16,7)
    rod('Brass crossbar',(-.212,-.14,.217),(.214,-.127,.234),.049,.045,'Tag',10,True)
    for sign in (-1,1):
        orb('Crossbar tip',sign*.202,-.133,.228,.054,.057,.060,['Tag','Tape'],10,6)
part(pennant,'Pennant tie and crossbar',knot_mount)
def cloth():
    p=[(-.202,-.022,0),(-.074,-.028,.023),(.078,-.015,.019),(.191,-.003,0),
       (-.158,-.142,-.119),(-.072,-.186,-.121),(.047,-.154,-.109),(.155,-.111,-.131),
       (-.126,-.303,-.213),(-.054,-.271,-.190),(.013,-.205,-.151),(.094,-.272,-.200),(.134,-.277,-.219)]
    f=[(0,1,5,4),(1,2,6,5),(2,3,7,6),(4,5,9,8),(5,6,10,9),(6,7,12,11,10)]
    k=['Banner','Foxglove','BannerFold','Banner','Foxglove','BannerFold']
    mesh('Forked folded pennant',p,f+[tuple(reversed(i)) for i in f],k+k)
    line('Cloth binding',[p[0],p[4],p[8],p[9],p[10],p[11],p[12],p[7],p[3]],.010,'Thread',6)
    line('Folded diagonal seam',[p[1],p[5],p[10]],.011,'BannerFold',6)
    for side in (-1,1):
        line('Trailing tied cord',[(0,-.037,.012),(side*.050,-.119,-.02),(side*.036,-.204,-.096),(side*.031,-.335,-.163)],.019,'Thread',9)
        orb('Tassel end',side*.031,-.34,-.166,.038,.051,.046,['ThreadShade','Thread'],11,6)
    orb('Overhand knot',0,-.174,-.07,.061,.051,.046,['ThreadShade','Thread'],10,7)
motion(pennant,'Pennant', (0,-.145,.218),cloth)

parcel_owner=actor('PaperParcel',.96,1.14)
parcel=socket(parcel_owner,'Head')
def tab():
    p=[(-.105,-.05,-.028),(.107,-.05,-.028),(-.107,.10,-.033),(.103,.10,-.033),
       (-.082,.193,.035),(.101,.191,.046),(-.063,.226,.078),(.098,.233,.097)]
    f=[(0,1,3,2),(2,3,5,4),(4,5,7,6)]
    mesh('Folded tape tab',p,f+[tuple(reversed(i)) for i in f],['Tape','Tape','TapeLight','TapeFold','TapeFold','TapeFold'])
    line('Raised folded tape edge',[p[4],p[6],p[7],p[5]],.007,'TapeLight',6)
part(parcel,'Tape pull tab',tab)

buoy_owner=actor('BuoyPack',2.85,1.14)
buoy=socket(buoy_owner,'BackHigh')
def buoy_shape():
    n=28; m=12
    pts=[]; faces=[]; keys=[]
    for i in range(n):
        a=i*math.tau/n
        for j in range(m):
            t=j*math.tau/m
            r=.244+.080*math.cos(t)
            x=math.cos(a)*r
            y=.155+math.sin(a)*r*.97
            z=-.081+math.sin(t)*.085+math.sin(a)*.078
            pts.append((x,z,y))
    for i in range(n):
        for j in range(m):
            a=(i+1)%n;b=(j+1)%m
            faces.append((i*m+j,i*m+b,a*m+b,a*m+j))
            keys.append('FloatIvory' if i in (3,4,5,12,13,22,23) else 'FloatShade' if j in (7,8,9) else 'Float')
    mesh('Braided orange float',pts,faces,keys,True)
    orb('Float inner pad',0,-.031,.15,.173,.064,.176,['FloatShade','Float','Float'],15,7)
    a=[(-.137,-.16,.359),(-.124,-.178,.439),(-.075,-.189,.489),(.071,-.189,.489),(.125,-.174,.432),(.144,-.155,.357)]
    line('Navy grab handle',a,.031,'Handle',10)
    line('Handle grip inlay',[(-.072,-.201,.493),(.068,-.201,.494)],.022,'HandleLight',9)
    for s in (-1,1):
        orb('Handle mount',s*.144,-.122,.348,.056,.055,.055,['Handle','HandleLight'],11,7)
part(buoy,'Buoy and carrying handle',buoy_shape)

pod_owner=actor('TransferPod',-1.89,-1.18)
def bag(sign):
    x=sign*.123
    orb('Peapod pouch',x,-.001,-.045,.144,.198,.237,['PodShade','Pod','PodLight'],18,9,sign*.41)
    for i in range(3):
        orb('Pea relief',x+sign*(.086 if i==1 else .067),.078,-.188+i*.129,.074,.114,.086,['PodShade','Pod','Pea'],13,7,sign*.34)
    a=[(sign*.057,.127,.121),(sign*.15,.166,.096),(sign*.233,.161,.02),(sign*.235,.133,-.092),(sign*.164,.118,-.207),(sign*.077,.061,-.267)]
    line('Pod seam',a,.013,'PodShade',7)
    line('Pouch piping',[(x+sign*.011,z+.019,y) for x,z,y in a],.009,'PodLight',6)
    rod('Leather loop',(sign*.013,-.036,.095),(sign*.102,.01,.179),.028,.033,'Tag',8)
    orb('Gold clasp',sign*.112,.127,.127,.044,.041,.045,['Tag','Tape'],10,6)
for s,kind in ((-1,'Left'),(1,'Right')):
    node=socket(pod_owner,kind)
    part(node,kind+' pea pouch',lambda s=s:bag(s))

dawn_owner=actor('DawnBell',0,-1.18)
bell=socket(dawn_owner,'Head')
def mount():
    orb('Bell velvet base',0,0,.021,.189,.179,.063,['Handle','HandleLight','CopperShade'],18,7)
    rod('Copper hanger',(0,0,.083),(0,0,.44),.033,.025,'CopperShade',10,True)
    rod('Vertical hanger rim',(-.105,.005,.392),(.107,.005,.392),.027,.027,'Copper',9,True)
part(bell,'Belfry cushion',mount)
def ringing():
    # The closed revolved profile folds back into a hollow opening at the bottom lip.
    profile=[(-.299,.210),(-.304,.216),(-.288,.234),(-.268,.218),(-.246,.186),(-.178,.157),(-.076,.139),(-.023,.102),(.005,.063),
             (.005,.041),(-.031,.062),(-.084,.106),(-.182,.127),(-.257,.171),(-.285,.196),(-.299,.210)]
    turn_profile('Hollow brass bell',profile,['CopperShade','CopperLight','Copper','Copper','Copper','Copper','Copper','Oxide',
                    'Copper','CopperShade','CopperShade','CopperShade','CopperShade','CopperShade','CopperShade'],32,False,False)
    rod('Clapper wire',(0,0,-.097),(0,0,-.308),.013,.019,'CopperShade',8)
    orb('Bell clapper',0,0,-.305,.043,.044,.058,['CopperShade','CopperLight'],11,7)
motion(bell,'Bell',(0,0,.368),ringing)

lantern_owner=actor('MistLantern',1.89,-1.18)
lamp=socket(lantern_owner,'Inside')
def lantern():
    turn_profile('Lantern base',[(-.177,.105),(-.157,.119),(-.132,.102),(-.116,.092)],['LampFrame','LampBronze','LampFrame'],8)
    turn_profile('Lantern canopy',[(.10,.091),(.112,.116),(.136,.109),(.177,.055),(.179,.029)],['LampFrame','LampBronze','LampBronze','LampFrame'],8)
    for i in range(6):
        a=i*math.tau/6
        x,z=math.cos(a)*.081,math.sin(a)*.081
        rod('Thin lantern rib',(x,z,-.127),(x*.9,z*.9,.106),.012,.012,'LampFrame',6)
    orb('Warm lantern core',0,0,-.008,.062,.061,.095,['LampBronze','LampGlow','LampCore'],17,8)
    orb('Flame tip',-.015,.004,.063,.033,.033,.062,['LampGlow','LampCore'],14,7)
    rod('Lantern loop',(-.048,0,.17),(.048,0,.17),.018,.018,'LampBronze',8)
    orb('Filigree knob',0,0,.19,.039,.038,.039,['LampFrame','LampBronze'],9,6)
part(lamp,'Jade lantern with emissive core',lantern)

bpy.ops.object.select_all(action='DESELECT')
for obj in scene.objects: obj.select_set(True)
bpy.context.view_layer.objects.active=groups[0]
bpy.ops.export_scene.fbx(filepath=str(ART/'MoonmistSlimeAccessories.fbx'),use_selection=True,object_types={'MESH','EMPTY'},
    axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
(ART/'Moonmist Slime Palette.json').write_text(json.dumps({'colors':[{'name':'WetSlime_'+k,'hex':'#'+v,
                     'roughness':.42 if ('Copper' in k or k in ('LampBronze','Float','Handle')) else .74,
                     'metallic':.26 if ('Copper' in k or k=='LampBronze') else 0} for k,v in SWATCH.items()]},indent=2),encoding='utf-8')
scene.world=bpy.data.worlds.new('Moonmist accessory studio')
scene.world.color=(.28,.28,.28)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            st=area.spaces.active
            st.overlay.show_overlays=False
            st.shading.color_type='MATERIAL'
            st.region_3d.view_distance=9
            st.region_3d.view_location=(0,0,.35)
            st.region_3d.view_rotation=Quaternion((.9138,.3727,.1102,.1111)).normalized()
bpy.data.libraries.write(str(SRC/'MoonmistSlimeAccessories.blend'),{scene},fake_user=True,compress=True)
print([(o.name,len(o.children)) for o in groups],sum(len(o.data.polygons) for o in scene.objects if o.type=='MESH'))
