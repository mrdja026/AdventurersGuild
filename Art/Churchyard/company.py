"""Reconstruct a simulation round in a new, self-contained Blender scene."""
import bpy, sys, json
from pathlib import Path
from math import pi, sin, cos, tau
from mathutils import Vector as V

sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
import layout
from stride import Stride, animate, heading, angle

base=here.parents[1]
out=base/'Unity/Logs/Churchyard'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==out/'Churchyard.blend'
mode=sys.argv[sys.argv.index('--')+1]
assert mode in ('test','save','rehearse','combat')
combat=mode in ('rehearse','combat')
dest=out/('Patrol-test.blend' if mode=='test' else 'Crossfire.blend')
if combat:
    import combat_round as fight
    dest=out/('Rehearsal.blend' if mode=='rehearse' else 'First-Round.blend')
if mode in ('save','combat') and dest.exists():raise FileExistsError(dest)
replay=(out/'Replay/moves.json').read_text(encoding='utf-8-sig')
data=json.loads(replay)
if combat:
    full=json.loads((out/'Replay/round.json').read_text(encoding='utf8'))
    assert all(full[k]==v for k,v in data.items())
    events=full['actions']
units=data['units']
turns=data['turns']
models={'Fighter':'milos','Cleric':'iva','Rogue':'vuk','Wizard':'mira','Ranger':'tara','Barbarian':'bora'}
assert len(units)==9 and {t['actor'] for t in turns}==set(range(9)) and len(turns)==9
s=bpy.context.scene
s.name='Crossfire | Clash at dusk' if combat else 'Crossfire | First round'
s.timeline_markers.clear()
s['Source']='Protect Casters · round 1 · seed '+str(data['seed'])
s['Playback']='Movement only. Space plays the nine turns. Timeline markers identify the acting character.'
def note(name,content):
    t=bpy.data.texts.new(name);t.write(content);t.use_fake_user=True
note('Crossfire · moves.json',replay)
if combat:s['Playback']='Space plays all nine turns. See the action markers and the embedded round record for results.'
note('Crossfire · movement',s['Source']+'\n'+s['Playback']+'\nSee Art/Churchyard for credits, sources and reproduction.')
ink=next(c for c in s.collection.children if c.name.startswith('04 '))
ink.name='04 | Footing and active paths'
for o in list(ink.objects):
    if o.name not in {'Footing','Cover and rocks'}:
        bpy.data.objects.remove(o,do_unlink=True)
for o in ink.objects:
    o.data.bevel_depth=.006 if o.name=='Footing' else .012
for name,level in [('Bone',.09),('Honey',.58)]:
    b=bpy.data.materials[name].node_tree.nodes.get('Principled BSDF')
    b.inputs['Emission Strength'].default_value=level

# Import only the required parts. The optional woodcutting axe stays out of battle.
with bpy.data.libraries.load(str(base/'Art/Figures/Miniatures.blend'),link=False,relative=False) as (src,dst):
    dst.objects=[o for o in src.objects if o.partition('_')[0] in models.values() and not o.endswith('_ChopAxe')]
source={name:{o.name.partition('_')[2]:o for o in dst.objects if o.name.startswith(name+'_')} for name in models.values()}
def new_team(label):
    c=bpy.data.collections.new(label);s.collection.children.link(c)
    return c
teams=[new_team('06 | The guild'),new_team('07 | Mercenary company')]

def livery(name,index):
    # Same cloth substitutions as Clearing.Recolour, with brass on gold details.
    name=name.removeprefix('Fig')
    for palette,replacement in [('Azure Pine Purple Teal Wine','Red'),('Moss Lilac Linen Red','Coal'),
                                ('Robin Jade Sun','Brass'),('Iron','Sole'),('Brass','Iron'),
                                ('Blush Tan Umber',('Umber','Tan','Blush')[index%3])]:
        if name in palette.split():return bpy.data.materials['Fig'+replacement]
    return bpy.data.materials['Fig'+name]

def cast(index,unit,motion,last):
    model=models[unit['role']]
    name=unit['name']
    root=bpy.data.objects.new(name,None)
    root.empty_display_type='PLAIN_AXES'
    root.empty_display_size=.17
    root['Role']=unit['role']
    root['Unit']=index
    root['Model']=model
    root['Start']=motion.start
    root['Finish']=motion.end
    size={'milos':.91,'iva':.855,'vuk':.86,'mira':.865,'bora':.97,'tara':.89}[model]
    root.scale=(size,)*3
    col=bpy.data.collections.new(name+' | '+unit['role'])
    teams[int(index>=4)].children.link(col)
    col.objects.link(root)
    bind={}
    parts={}
    origin=source[model]['Pelvis'].location.copy()
    origin.z=0
    for key,orig in source[model].items():
        obj=bpy.data.objects.new(name+' | '+key,orig.data)
        obj.parent=root;col.objects.link(obj)
        if index>=4:
            for slot in obj.material_slots:
                paint=livery(slot.material.name,index)
                slot.link='OBJECT'
                slot.material=paint
        parts[key]=obj
        bind[key]=orig.location-origin
    animate(index,model,root,parts,bind,motion,size,last,fight.Performance(index,events) if combat else None)

def xyz(h):
    return V((*layout.point(h),0))

def trace(turn,path,motion):
    actor=turn['actor']
    # Only light the current path. Use one broken outline per tile plus direction chevrons.
    curve=bpy.data.curves.new('Route · '+units[actor]['name'],'CURVE')
    curve.dimensions='3D'
    curve.bevel_depth=.019
    curve.bevel_resolution=1
    curve.materials.append(bpy.data.materials['Mint' if actor<4 else 'Vermilion'])
    def line(pts):
        sp=curve.splines.new('POLY')
        sp.points.add(len(pts)-1)
        for pt,v in zip(sp.points,pts):pt.co=(*v,1)
    for p in path:
        corners=[p+V((sin(a*tau/6)*.77,cos(a*tau/6)*.77,.049)) for a in range(6)]
        for j,c in enumerate(corners):
            line([c.lerp(corners[j-1],.37),c,c.lerp(corners[(j+1)%6],.37)])
    for p,q in zip(path,path[1:]):
        d=(q-p).normalized()
        side=V((-d.y,d.x,0))
        tip=(p+q)*.5+d*.14+V((0,0,.064))
        line([tip-.26*d+side*.16,tip,tip-.26*d-side*.16])
    ob=bpy.data.objects.new(curve.name,curve);ink.objects.link(ob)
    for f,z in [(1,-.25),(motion.start-8,-.25),(motion.start-7,0),(motion.end+3,0),(motion.end+4,-.25)]:
        ob.location.z=z
        ob.keyframe_insert('location',index=2,frame=f)

positions=[tuple(u['start']) for u in units]
assert set(positions[:4])==layout.heroes and set(positions[4:])==layout.band
motions={}
cursor=20
for t in turns:
    i=t['actor']
    cells=[tuple(v) for v in t['path']]
    assert cells[0]==positions[i] and len(cells)>1
    assert all(h in layout.free and h not in positions and layout.distance(g,h)==1 for g,h in zip(cells,cells[1:]))
    points=list(map(xyz,cells))
    target=xyz(positions[t['target']])
    toward=pi*.5 if i<4 else -pi*.5
    face=angle(toward,heading(points[1]-points[0]),.55)
    aim=heading(target-points[-1]) if i!=t['target'] else toward
    finish=angle(heading(points[-1]-points[-2]),aim,.77)
    motion=motions[i]=Stride(cursor,points,face,finish)
    trace(t,points,motion)
    s.timeline_markers.new(units[i]['name']+'  /  '+str(len(cells)-1)+' hex',frame=cursor-7)
    positions[i]=cells[-1]
    if combat:
        event=events[len(motions)-1]
        cursor=fight.schedule(s,event,motion,target,units[i]['name'])
    else:cursor=motion.end+13
s.frame_start=1;s.frame_end=cursor+11;s.render.fps=24
for i,unit in enumerate(units):
    cast(i,unit,motions[i],s.frame_end)
for o in dst.objects:bpy.data.objects.remove(o,do_unlink=True)

# Preserve the tactical view and offer a second, closer moving camera.
stage=next(c for c in s.collection.children if c.name.startswith('05 '))
wide=s.objects['Crossfire']
wide.data.ortho_scale=20.6
wide.location=(0,-18,28)
wide.rotation_euler=(V((0,.4,.66))-wide.location).to_track_quat('-Z','Y').to_euler()
wide.data.passepartout_alpha=1
cam=bpy.data.objects.new('Follow the turn',bpy.data.cameras.new('Follow the turn'))
stage.objects.link(cam)
cam.data.type='ORTHO';cam.data.ortho_scale=10.8
cam.data.passepartout_alpha=1
offset=V((.75,-13,12.8))
cam.rotation_euler=(-offset).to_track_quat('-Z','Y').to_euler()
for turn in turns:
    m=motions[turn['actor']]
    for f,wt in [(m.start-7,.33),(m.end+5,.67)]:
        cam.location=offset+m.points[0].lerp(m.points[-1],wt)+V((0,0,.85))
        cam.keyframe_insert('location',frame=f)
# Editorial cuts between turns, avoiding a fast sweep across the whole field.
for layer in cam.animation_data.action.layers:
    for strip in layer.strips:
        for bag in strip.channelbags:
            for curve in bag.fcurves:
                for k,key in enumerate(curve.keyframe_points):
                    key.interpolation='CONSTANT' if k%2 else 'LINEAR'
s.camera=wide
s.frame_set(1)
s.render.filepath='//Crossfire/turn-'
s.render.resolution_x=1920;s.render.resolution_y=1200
s.render.resolution_percentage=100
s.world.color=(.64,.79,1)
sun=s.objects['Dusk'].data
sun.energy=4.8;sun.angle=.14
for mat in bpy.data.materials:
    if mat.name.startswith(('Village ','Weathered monuments')):
        nodes=mat.node_tree.nodes
        for node in nodes:
            if node.type=='TEX_IMAGE' and node.image.colorspace_settings.name=='sRGB':
                nodes.active=node
                break
if combat:
    fight.finish(s,events,motions,stage,wide,cam,mode,full)
    note('Round · events.json',json.dumps(full,indent=2))
    s.render.filepath='//Round/turn-'
    if mode=='combat':(out/'Replay/timing.json').write_text(json.dumps(full,indent=2),encoding='utf8')
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            sp=a.spaces.active
            sp.camera=s.camera;sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=16
            sp.overlay.show_overlays=False
            sp.shading.color_type='TEXTURE';sp.shading.show_object_outline=False
            sp.shading.show_shadows=True;sp.shading.shadow_intensity=.24
bpy.context.preferences.filepaths.save_version=0
print('Movement',[(units[i]['name'],m.start,m.end) for i,m in motions.items()],s.frame_end)
bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True)
