# Reuse the wetland geometry and palette utilities without building another terrain.
from pathlib import Path
common = Path(__file__).with_name("BuildMoonmistWetland.py").read_text(encoding="utf-8")
preamble = common.split("def ground_water():", 1)[0]
preamble = preamble.replace("scene=bpy.data.scenes.new('Moonmist Wetland')", "scene=bpy.data.scenes.new('Moonmist Foods')")
exec(compile(preamble,__file__,"exec"))
import bpy
from mathutils import Vector

MODEL_PREVIEWS=SRC/'ModelPreviews'
def join(label, recipe): return bundle(label, recipe)
def cap_cut(part,a,b,r):
    tool=rod('Lotus hollow cutter',a,b,r,r,'LotusHole',12,True)
    mod=part.modifiers.new('Natural cavity','BOOLEAN')
    mod.operation='DIFFERENCE'
    mod.object=tool
    bpy.context.view_layer.objects.active=part
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(tool,do_unlink=True)

def lotus():
    a=orb('Golden main rhizome',-.06,0,.13,.30,.144,.135,['LotusShade','LotusCream','LotusCream'],20,9,-.24)
    orb('Root side lobe',-.22,.112,.087,.195,.092,.080,['LotusShade','LotusCream'],13,7,.59)
    rod('Joint between tubers',(-.06,0,.13),(.12,-.012,.12),.138,.125,'LotusShade',18,True)
    b=rod('Fresh root slice',(.102,-.030,.122),(.226,-.060,.125),.125,.124,'LotusCream',26,True)
    for i in range(7):
        a0=math.tau*i/7
        cap_cut(b,(.084,-.030+.071*math.cos(a0),.122+.071*math.sin(a0)),
                 (.25,-.063+.071*math.cos(a0),.125+.071*math.sin(a0)),.019 if i%2 else .022)
    cap_cut(b,(.086,-.03,.122),(.255,-.064,.125),.014)
    for i in range(3):
        rod('Rootlet',(-.27+i*.112,.063,.031),(-.32+i*.111,.125,-.015),.012,.004,'LotusShade',6)
    leaves('Lotus harvest leaf',(-.14,.034,.206),(-.31,.17,.33),.093,'Lily',.023)

def bed():
    ellipse('Shallow water loam',0,0,.67,.54,.030,-.16,'Mud','PeatEdge',n=13,inset=.92)
    for x,z,h,a in ((-.21,.09,.38,.8),(.27,.09,.36,2.5),(-.09,.28,.49,.2)):
        rod('Lotus stem',(x*.35,z*.41,.025),(x,z,h),.018,.014,'Reed',7,True)
        lily(x,z,h,.20,False)
        a0=(x+math.cos(a)*.14,z+math.sin(a)*.14,h+.029)
        rod('Lotus leaf vein',(x,z,h+.014),a0,.008,.004,'ReedLight',6)
    for x,z in ((.53,.17),(-.5,.08),(.35,-.32)):
        orb('Loam pebble',x,z,.044,.099,.077,.069,['Peat','SlateBlue'],8,4)
    marker('Harvest',(0,-.155,.032))
def meat():
    orb('Red breast meat',-.051,0,.13,.24,.162,.13,['Meat','Meat','Fat'],19,8,.23)
    orb('Second meat cut',.123,.043,.082,.151,.116,.082,['Meat','Meat','DuckChest'],15,7,-.2)
    leaves('Reed wrap',(-.203,-.12,.102),(.185,.109,.157),.089,'DuckTeal',.132)
    leaves('Reed wrap fold',(-.136,.145,.106),(.121,-.153,.105),.073,'Lily',.164)
    rod('Wrap tie',(-.045,-.01,.24),(.065,.074,.263),.028,.019,'ReedLight',8)
def duck():
    orb('Duck barrel',0,-.05,.237,.222,.335,.213,['DuckChest','DuckSoot','DuckTeal'],18,10)
    orb('Mallard breast',0,.159,.224,.174,.20,.168,['DuckChest','DuckChest','Fat'],16,8)
    orb('Head',0,.189,.494,.118,.147,.128,['DuckTeal','DuckTeal','DuckTeal'],18,9)
    rod('Pale neck ring',(0,.162,.372),(0,.174,.394),.099,.096,'LampPearl',15,True)
    orb('Broad beak',0,.326,.466,.098,.106,.047,['DuckGold','DuckGold','LotusCream'],14,7)
    for s in (-1,1):
        orb('Eye',s*.101,.255,.521,.032,.028,.027,['Eye','Eye'],9,6)
        orb('Eye gleam',s*.121,.264,.533,.009,.009,.009,['LampPearl','LampPearl'],7,4)
        orb('Folded wing',s*.156,-.144,.25,.096,.247,.115,['DuckTeal','DuckWing','DuckWing'],14,8,s*.16)
        leaves('Wing speculum',(s*.17,-.27,.24),(s*.215,-.05,.281),.047,'FishDark',.013)
        rod('Foot',(s*.086,.038,.024),(s*.106,.051,.153),.031,.025,'DuckGold',8,True)
        orb('Webbed toes',s*.093,.079,.019,.064,.10,.025,['DuckGold','DuckGold'],9,4)
    for i in range(4):
        x=(i-1.5)*.055
        leaves('Tail feather',(x,-.282,.286),(x*1.2,-.457,.355),.056,'DuckSoot',.01)
def fish():
    orb('Rounded indigo crucian',0,.035,.135,.099,.258,.143,['Fish','Fish','FishDark'],24,11)
    rod('Caudal stem',(0,-.231,.131),(0,-.127,.128),.027,.055,'Fish',11,True)
    leaves('Upper tail lobe',(0,-.208,.132),(0,-.412,.235),.045,'FishDark',.013)
    leaves('Lower tail lobe',(0,-.205,.125),(0,-.409,.018),.044,'Fish',.01)
    leaves('Dorsal fin',(0,.127,.241),(0,-.117,.352),.043,'FishDark',.055)
    for s in (-1,1):
        leaves('Pelvic fin',(s*.071,.078,.107),(s*.154,-.072,.058),.045,'Fish',.018)
        orb('Golden-rimmed eye',s*.075,.223,.17,.028,.031,.034,['FishBright','FishBright'],11,6)
        orb('Pupil',s*.088,.227,.172,.023,.02,.025,['Eye','Eye'],11,6)
        for i in range(8):
            z=-.097+i*.032
            y=.207-.105*math.sin(i/7*math.pi)
            surface=math.sqrt(max(.06,1-((z-.035)/.258)**2-((y-.135)/.143)**2))
            orb('Crescent scale',s*(.10*surface+.002),z,y,.010,.024-i*.001,.015,
                ['FishBright','FishBright'],8,5,s*.09)
def pond():
    outer=ring(0,0,2.32,1.61,24,.062,.17)
    cx,cz=0,0
    n=len(outer); points=[]; f=[]; keys=[]
    for fac,h in ((1.0,-.18),(1.0,.07),(.83,.055),(.68,-.36),(.66,-.44)):
        points.extend((x*fac,z*fac,h) for x,z in outer)
    for j in range(4):
        for i in range(n):
            a=(i+1)%n
            f.append((j*n+i,j*n+a,(j+1)*n+a,(j+1)*n+i))
            keys.append('SlateBlue' if j<2 else 'Mud')
    f.append(tuple(range(4*n,5*n)));keys.append('Mud')
    f.append(tuple(reversed(range(n))));keys.append('PeatEdge')
    mesh('Stone basin moon pool',points,f,keys)
    mesh('Water surface moon pool',[(x*.889,z*.889,.015) for x,z in outer],[tuple(range(n))],['Water'])
    for i in (1,3,6,8,10,13,15,18,19,21,23):
        x,z=outer[i]
        orb('Pool rim cobble',x,z,.055,.24+rng.random()*.14,.22,.18,['SlateEdge','SlateBlue','Moss'],10,5)
    for x,z in ((-1.46,.57),(1.4,-.72),(.92,.97)):
        lily(x,z,.036,.30,True)
    for x,z in ((1.95,-.6),(-1.65,.91),(-.47,-1.39)):
        tuft(x,z,.056,.66)
food_starts={}
for name,fn in (('LanternLotus',lotus),('ReedDuckMeat',meat),('MoonScaleCrucian',fish),('WetlandLotusBed',bed),('ReedDuck',duck),('WetlandFishPond',pond)):
    old=set(scene.objects)
    fn()
    objs=[o for o in scene.objects if o not in old]
    if name not in ('WetlandLotusBed','WetlandFishPond'):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active=objs[0]
        bpy.ops.object.join()
        obj=bpy.context.object
        obj.name=name
        scene.cursor.location=(0,0,0)
        bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
        objs=[obj]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(ART/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},
          axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
    food_starts[name]=objs
for name,objs in food_starts.items():
    offsets={'LanternLotus':(-1.45,0,0),'ReedDuckMeat':(-.34,0,0),'MoonScaleCrucian':(.79,0,0),
              'WetlandLotusBed':(-1.5,1.43,0),'ReedDuck':(.20,1.43,0),'WetlandFishPond':(4.15,.2,0)}
    for obj in objs: obj.location+=xyz(offsets[name])
scene.world=bpy.data.worlds.new('Moonmist food studio')
scene.world.color=(.24,.25,.25)
bpy.data.libraries.write(str(SRC/'MoonmistFoods.blend'),{scene},fake_user=True,compress=True)
# Render each model on a transparent background from the stock/inventory viewing angle.
MODEL_PREVIEWS.mkdir(exist_ok=True)
bpy.ops.object.camera_add(location=(1.5,-2.65,2.21))
camera=bpy.context.object
camera.data.type='ORTHO'
camera.data.ortho_scale=.92
scene.camera=camera
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.color_type='MATERIAL'
scene.display.shading.light='STUDIO'
scene.display.shading.show_cavity=True
scene.display.shading.cavity_type='BOTH'
scene.display.shading.show_shadows=False
scene.view_settings.view_transform='Standard'
scene.render.film_transparent=True
scene.render.resolution_x=scene.render.resolution_y=256
scene.render.resolution_percentage=100
scene.render.image_settings.color_mode='RGBA'
for name in ('LanternLotus','ReedDuckMeat','MoonScaleCrucian'):
    obj=food_starts[name][0]
    for candidate in scene.objects:
        if candidate.type=='MESH': candidate.hide_render=(candidate!=obj)
    saved=obj.location.copy()
    obj.location=(0,0,0)
    camera.rotation_euler=(xyz((0,0,.135))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(MODEL_PREVIEWS/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    obj.location=saved
for candidate in scene.objects:
    candidate.hide_render=False
print('Exported three harvest items, live reed duck, lotus substrate, fish basin, and three model previews.')
