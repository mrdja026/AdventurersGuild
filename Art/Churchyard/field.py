"""G117. Assemble a new scene on a background copy of the G113 replay."""
from math import sin,cos,tau
from mathutils import Vector as V, Matrix
from pathlib import Path
import json,sys
import bpy

here = Path(__file__).resolve().parent
out = here.parents[1]/'Unity/Logs/Churchyard'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==out/'First-Round.blend'
sys.dont_write_bytecode = True
sys.path.insert(0,str(here))
import field_poses, layout, spells, impacts
s = bpy.context.scene
assert s.name=='Crossfire | Clash at dusk' and s.frame_end==914
s.name = 'Crossfire | The guild takes the field'
folder = out/'Field'
folder.mkdir(exist_ok=True)
final = 'final' in sys.argv
path = folder/('Final.blend' if final else 'Fit.blend')
if final and path.exists():
    raise FileExistsError(path)
text = bpy.data.texts['Round · events.json']
record = json.loads(text.as_string())
assert record==json.loads((out/'Replay/timing.json').read_text(encoding='utf8'))
reference = json.loads((out/'Replay/round.json').read_text(encoding='utf8'))
for e,r in zip(record['actions'],reference['actions'],strict=True):
    assert all(e[k]==v for k,v in r.items())
events = record['actions']
team = next(c for c in s.collection.children if c.name.startswith('06 '))
fx = next(c for c in s.collection.children if c.name.startswith('08 '))
for ob in list(fx.objects):
    if ob.name!='Drawstring' and not ob.name.startswith('Bash |'):
        bpy.data.objects.remove(ob,do_unlink=True)
for col in list(team.children):
    for ob in list(col.objects):
        bpy.data.objects.remove(ob,do_unlink=True)
    bpy.data.collections.remove(col)
bpy.data.orphans_purge(do_recursive=True)
names = [u['name'] for u in record['units'][:4]]
with bpy.data.libraries.load(str(out/'Cast/Party.blend')) as (src,dst):
    dst.collections = [c for c in src.collections if c.split(' | ')[0] in names]
assert len(dst.collections)==4
rigs = {}
for col in dst.collections:
    team.children.link(col)
    for c in list(col.children):
        if c.name.startswith('Ward |'):
            col.children.unlink(c)
    name = col.name.partition(' |')[0]
    i = names.index(name)
    rig, = [o for o in col.all_objects if o.type=='ARMATURE']
    rigs[i] = rig
    event = next(e for e in events if e['actor']==i)
    turn = next(t for t in record['turns'] if t['actor']==i)
    points = [V((*layout.point(h),0)) for h in turn['path']]
    motion = field_poses.movement(i,points,event['start'])
    assert motion.end==event['arrival']
    actor = bpy.data.objects.new(name+' | path',None)
    col.objects.link(actor)
    col.name = name+' | '+record['units'][i]['role']
    actor['Unit'],actor['Start'],actor['Finish'] = i,motion.start,motion.end
    actor['Role'] = record['units'][i]['role']
    actor.empty_display_size = .1
    field_poses.bake(i,actor,rig,motion)
    print('Baked',name,flush=True)
    if i==3:
        mark = next(o for o in col.objects if o.name.startswith('Mira | stage'))
        assert not any(o.parent==mark for o in col.all_objects)
        bpy.data.objects.remove(mark,do_unlink=True)


def buckler():
    # Board, bronze rim and forged iron boss. Origin is the left wrist.
    rig = rigs[0]
    b = rig.data.bones['hand.L']
    mesh = bpy.data.meshes.new('Riverside buckler')
    ob = bpy.data.objects.new('Milos | Buckler',mesh)
    rig.users_collection[0].objects.link(ob)
    for name,col,m in [('Oak',(.12,.04,.016),.05),('Steel',(.18,.21,.22),.72),
                       ('Brass',(.58,.31,.09),.76),('Enamel',(.025,.13,.135),.34)]:
        mat = bpy.data.materials.new('Buckler | '+name)
        mat.diffuse_color = (*col,1)
        p = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        p.inputs['Base Color'].default_value=(*col,1)
        p.inputs['Metallic'].default_value=m
        p.inputs['Roughness'].default_value=.39
        mesh.materials.append(mat)
    verts,faces,ids = [],[],[]
    def lathe(profile,x=0,z=0,n=56):
        for j,(radius,depth,slot) in enumerate(profile):
            base = len(verts)
            for k in range(n):
                a = tau*k/n
                verts.append((x+radius*cos(a),-depth,z+radius*sin(a)))
            if j:
                for k in range(n):
                    u,v = base+k,base+(k+1)%n
                    faces.append((u-n,v-n,v,u))
                    ids.append(slot)
    lathe([(0,-.012,0),(.237,-.012,0),(.244,0,1),(.244,.023,1),(.239,.029,2),
           (.213,.029,2),(.211,.022,1),(.165,.036,3),(.16,.037,2),(.099,.047,3),
           (.092,.057,2),(.081,.057,2),(.072,.081,1),(.052,.101,1),(.028,.112,1),(0,.116,1)])
    # Recess the fingers behind the board with a raised leather grip.
    lathe([(.044,-.012,1),(.029,-.076,0),(.039,-.093,0),(.039,-.106,2),(0,-.106,1)])
    for k in range(16):
        a = k*tau/16
        lathe([(.008,.029,0),(.006,.036,1),(0,.038,2)],.225*cos(a),.225*sin(a),8)
    mesh.from_pydata(verts,[],faces)
    mesh.polygons.foreach_set('material_index',ids)
    mesh.update()
    ob.parent = rig
    ob.parent_type = 'BONE'
    ob.parent_bone = b.name
    T = Matrix.Translation
    ob.matrix_parent_inverse = (b.matrix_local@T((0,b.length,0))).inverted()
    ob.matrix_basis = T(b.head_local+V((.026,-.145,-.052)))@Matrix.Rotation(1.04,4,'X')@T((0,-.073,0))


buckler()
bpy.data.orphans_purge(do_recursive=True)
v = bpy.context.view_layer
v.active_layer_collection = v.layer_collection.children[fx.name]
def bone(i,key):
    return rigs[i].matrix_world @ rigs[i].pose.bones[key].head

for e in events:
    act = e['action']
    if act not in ('Ice lance','Heal','Marked shot'):
        continue
    release,hit = e['release'],e['impact']
    s.frame_set(release)
    target = V(e['strike'])
    if act=='Ice lance':
        origin = bone(3,'focus')
        spells.ice(release,hit,origin,target)
    elif act=='Heal':
        origin = (bone(1,'hand.L')+bone(1,'hand.R'))/2 + V((0,.118,.035))
        spells.heal(release,hit,origin,target,bend=.39)
    else:
        origin = V(e['origin'])
        s.frame_set(hit)
        chest = bone(3,'chest')
        target = chest.lerp(bone(3,'head'),.51)+V((.097,.025,0))
        impacts.shot(release,hit,origin,target)
        s.frame_set(release)
        string = s.objects['Drawstring']
        arrow = s.objects['Arrow | Broadhead']
        nock = string.parent.matrix_world.inverted()@(arrow.matrix_world@V((0,0,-.77)))
        point = string.data.splines[0].points[1]
        for offset,draw in [(-6,1),(0,1),(1,-.15),(2,.08)]:
            point.co = (*V((0,.44,0)).lerp(nock,draw),1)
            point.keyframe_insert('co',frame=release+offset)
    e['origin'],e['strike'] = list(origin),list(target)
    print(act,origin,target,flush=True)

text.clear()
text.write(json.dumps(record,indent=2))
from field_camera import follow
follow(s)
s.frame_set(1)
s.sync_mode = 'FRAME_DROP'
s.render.filepath = '//Film/field-'
s.render.use_persistent_data = True
s['Playback'] = 'Round camera for the action, Crossfire for the full field. Space plays the nine turns.'
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        sp = a.spaces.active
        sp.camera = s.camera
        sp.region_3d.view_perspective = 'CAMERA'
        sp.region_3d.view_camera_zoom = 24
        sp.overlay.show_overlays = False
        sp.shading.color_type = 'TEXTURE'
bpy.context.preferences.filepaths.save_version = 0
print('Library users',[(lib.name,lib.users) for lib in bpy.data.libraries])
assert all(not o.library for o in s.objects)
bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
