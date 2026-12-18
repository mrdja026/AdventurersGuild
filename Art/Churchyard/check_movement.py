"""Reopen the result and verify playback against the simulation and world geometry."""
import bpy, sys, json, hashlib, math
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from collections import Counter
import numpy as np
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
import layout

base=here.parents[1]
out=base/'Unity/Logs/Churchyard'
is_fight=Path(bpy.data.filepath).resolve() in (out/'First-Round.blend',out/'Rehearsal.blend')
assert bpy.app.background and (is_fight or Path(bpy.data.filepath).resolve() in (out/'Patrol-test.blend',out/'Crossfire.blend'))
for path,digest in [(out/'Churchyard.blend','51CF6A8564093EF51C9EF3FB539B0255F8B2DB5230C7749FE9F0A4761AAE7344'),
                    (base/'Art/Figures/Miniatures.blend','321857420D92D9455D158C1AD53D6977F8F50F788EB75411ACF47ACF7465D468')]:
    assert hashlib.sha256(path.read_bytes()).hexdigest().upper()==digest
s=bpy.context.scene
# A local append can retain weak provenance paths to Miniatures.blend.
assert not bpy.data.libraries and all(Path(p).resolve()==base/'Art/Figures/Miniatures.blend' for p in bpy.utils.blend_paths(absolute=True))
assert all(i.packed_file for i in bpy.data.images if i.source=='FILE')
assert not any(o.name.startswith(('Deployment','Rogue •','Step')) for o in s.objects)
moves=json.loads(bpy.data.texts['Crossfire · moves.json'].as_string())
assert moves==json.loads((out/'Replay/moves.json').read_text(encoding='utf8'))
people=[s.objects[u['name']] for u in moves['units']]
assert len(people)==9
parts={p:{o.name.split(' | ')[1]:o for o in p.children} for p in people}
blocks=next(c for c in s.collection.children if c.name.startswith('03 '))
def tree(o):
    return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[f.vertices[:] for f in o.data.polygons])
barriers={b:tree(b) for b in blocks.objects}
seq=sorted(people,key=lambda o:o['Start'])
hits=Counter()
ground=Counter()
lowest={}
closest=100
plant=0
for i,turn in enumerate(moves['turns']):
    p=people[turn['actor']]
    assert p==seq[i]
    route=[tuple(cell) for cell in turn['path']]
    assert all(b in layout.free and layout.distance(a,b)==1 for a,b in zip(route,route[1:]))
    for j,h in enumerate(route):
        f=p['Start'] if j==0 else p['Finish'] if j==len(route)-1 else p['Start']+18*j+3
        s.frame_set(f)
        assert math.dist(p.location.xy,layout.point(h))<.12,(p.name,j,f,p.location[:],h)
events=json.loads(bpy.data.texts['Round · events.json'].as_string())['actions'] if is_fight else []
prev={}
collisions=Counter()
contacts=[]
if is_fight:
    record=json.loads(bpy.data.texts['Round · events.json'].as_string())
    reference=json.loads((out/'Replay/round.json').read_text(encoding='utf8'))
    assert len(events)==len(reference['actions'])==9
    for e,m in zip(events,reference['actions']):
        assert all(e[k]==v for k,v in m.items())
        assert e['before']+(1 if e['heal'] else -1)*e['amount']==e['after']
        if e['action'] in ('Ice lance','Marked shot'):
            ice=e['action']=='Ice lance'
            obj=s.objects['Ice | Lance' if ice else 'Arrow | Broadhead']
            s.frame_set(e['impact'])
            tip=obj.matrix_world@V((0,0,.5 if ice else 0))
            assert (tip-V(e['strike'])).length<.002
            for f in range(e['release']+2,e['impact']+1):
                s.frame_set(f)
                projection=tree(obj)
                for b,wall in barriers.items():
                    assert not projection.overlap(wall),(f,b.name)
                for p in people:
                    if p['Unit']==e['actor'] or p['Unit']==e['target'] and not ice:continue
                    for o in parts[p].values():
                        if (obj.location-o.matrix_world.translation).length<2.2 and projection.overlap(tree(o)):
                            raise AssertionError((f,o.name))
    assert s.frame_end==914
shapes={}
for p in people:
    for o in parts[p].values():
        if o.data not in shapes:
            v=np.empty(len(o.data.vertices)*3,np.float32)
            o.data.vertices.foreach_get('co',v)
            shapes[o.data]=np.column_stack((v.reshape(-1,3),np.ones(len(v)//3,dtype=np.float32)))
topology={}
def actor_surface(p):
    v=[];faces=[];start=0
    for o in parts[p].values():
        local=shapes[o.data]
        v.append(local@np.asarray(o.matrix_world,dtype=np.float32)[:3].T)
        if p not in topology:
            faces.extend(tuple(start+n for n in poly.vertices) for poly in o.data.polygons)
            start+=len(local)
    return BVHTree.FromPolygons(np.vstack(v).tolist(),topology.setdefault(p,faces))

for f in range(1,s.frame_end+1):
    if '--beats' in sys.argv and not any(e['arrival']<=f<=e['end'] for e in events):continue
    s.frame_set(f)
    surfaces={}
    for i,p in enumerate(people):
        for q in people[i+1:]:
            closest=min(closest,(p.location-q.location).length)
        proximity=[q for q in people[i+1:] if (p.location-q.location).length<2.25]
        if proximity:
            if p not in surfaces:surfaces[p]=actor_surface(p)
            body=surfaces[p]
            for q in proximity:
                if q not in surfaces:surfaces[q]=actor_surface(q)
                if body.overlap(surfaces[q]):
                    for o in p.children:
                        a=tree(o)
                        for b in q.children:
                            if a.overlap(tree(b)):
                                if is_fight and f==events[7]['impact'] and (o.name,b.name)==('Iva | Chest','Fizzle | GearR'):
                                    contacts.append(f)
                                else:collisions[(o.name,b.name)]+=1
                    if f%5==0:print(f,p.name,q.name)
        touches=0
        for key,o in parts[p].items():
            if key.startswith(('Gear','Foot','Cape','Pelvis')):
                z=min((o.matrix_world@v.co).z for v in o.data.vertices)
                lowest[o.name]=min(z,lowest.get(o.name,100))
                if z<-.002:ground[o.name]+=1
                if key.startswith('Foot') and abs(z)<.001:
                    touches+=1
                    pos=o.matrix_world.translation
                    if o in prev and prev[o][0]==f-1:plant=max(plant,(pos-prev[o][1]).length)
                    prev[o]=(f,pos.copy())
            near=[b for b in barriers if (o.matrix_world.translation-b.location).length<2.45]
            if near:
                actor=tree(o)
                for b in near:
                    if actor.overlap(barriers[b]):hits[(o.name,b.name)]+=1
        if not touches:ground[p.name+" unplanted"]+=1
if is_fight:assert contacts==[events[7]['impact']],contacts
print('Between characters',collisions,'intentional shield strike',contacts)
print('Obstacle contacts:',hits,'below ground:',ground,'minimums:',sorted(lowest.items(),key=lambda x:x[1])[:4])
print('Nearest centers',closest,'plant drift',plant,'frames',s.frame_end)
assert closest>1.29 and plant<.001 and not hits and not ground and not collisions
print('PASS: 9 models, 18 moves, intact inputs, packed assets, ground contact and solid obstacle clearance')
