"""Check a reopened G117 scene against the G113 replay. Use --beats for a quick pass."""
import json
import math
import sys
from collections import defaultdict
from itertools import combinations
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

here = Path(__file__).resolve().parent
out = here.parents[1]/'Unity/Logs/Churchyard'
assert bpy.app.background and Path(bpy.data.filepath).resolve() in (
    out/'Field/Fit.blend', out/'Field/Crossfire.blend', out/'Field/Final.blend')
sys.dont_write_bytecode = True
sys.path.insert(0, str(here))
import layout

s = bpy.context.scene
record = json.loads(bpy.data.texts['Round · events.json'].as_string())
timing = json.loads((out/'Replay/timing.json').read_text(encoding='utf8'))
assert all(record[k] == v for k,v in timing.items() if k != 'actions')
assert len(record['actions']) == 9 and (s.frame_start,s.frame_end,s.render.fps) == (1,914,24)
assert not bpy.data.libraries and all(i.packed_file for i in bpy.data.images if i.source == 'FILE')
roots = {o['Unit']:o for o in s.objects if 'Unit' in o}
assert set(roots) == set(range(9))
rigs = [s.objects[u['name']+' | controls'] for u in record['units'][:4]]
assert [len(r.pose.bones) for r in rigs] == [16,18,18,55]
events = record['actions']
beats = {1,s.frame_end}
waypoints = {}
endpoints = {}
for turn,e,ref in zip(record['turns'], events, timing['actions']):
    assert all(e[k]==v for k,v in ref.items() if k not in ('origin','strike'))
    assert e['before'] + (1 if e['heal'] else -1)*e['amount'] == e['after']
    beats.update([e['start'],e['arrival'],e['release'],e['impact'],e['end']])
    beats.update(range(e['start']+3,e['arrival'],6))
    root = roots[e['actor']]
    for j,h in enumerate(turn['path']):
        f = e['start']+18*j+3 if j else e['start']
        if j+1 == len(turn['path']):
            f = e['arrival']
        beats.add(f)
        waypoints[f] = root,h
    if e['action'] in ('Ice lance','Marked shot'):
        ice = e['action']=='Ice lance'
        obj = s.objects['Ice | Lance' if ice else 'Arrow | Broadhead']
        endpoints[e['impact']] = obj,Vector((0,0,.5 if ice else 0)),Vector(e['strike'])

# Bounds on evaluated geometry reject distant actors and pieces before building
# any trees. For dense skins, discard triangles entirely outside a clipping
# plane of the other object's world box. This keeps the source triangles intact.
topology = {}


def points(o):
    coords = np.empty((len(o.data.vertices),3),dtype='f')
    o.data.vertices.foreach_get('co',coords.ravel())
    m = np.asarray(o.matrix_world,dtype='f')
    return np.einsum('ij,kj->ik',coords,m[:3,:3])+m[:3,3]


def floor_level(o):
    ob = o.evaluated_get(graph)
    m = ob.matrix_world
    # The three one-piece meshes stay upright in object space. Their
    # evaluated bottom bounds already give the exact lowest vertex.
    if abs(m[2][0])+abs(m[2][1])<1e-7:
        return min((m @ Vector(p)).z for p in ob.bound_box)
    return float(points(ob)[:,2].min())


def triangles(o):
    if o.name not in topology:
        t = np.empty((len(o.data.loop_triangles),3),dtype='i')
        o.data.loop_triangles.foreach_get('vertices',t.ravel())
        topology[o.name] = t
    return topology[o.name]


def surface(o,lo,hi):
    if len(o.data.vertices)<25000:
        if o.name not in trees:
            trees[o.name] = BVHTree.FromPolygons(points(o).tolist(),triangles(o).tolist(),all_triangles=True)
        return trees[o.name]
    if o.name not in world:
        world[o.name] = points(o)
    p = world[o.name]
    outside = np.zeros(len(p),dtype='B')
    for i in range(3):
        x = p[:,i]
        if x.min() > hi[i] or x.max() < lo[i]:
            return None
        outside |= (x < lo[i]).astype('B') << (2*i)
        outside |= (x > hi[i]).astype('B') << (2*i+1)
    faces = triangles(o)
    a,b,c = faces.T
    selected = faces[(outside[a] & outside[b] & outside[c]) == 0]
    if not len(selected):
        return None
    ids, index = np.unique(selected.ravel(),return_inverse=True)
    return BVHTree.FromPolygons(p[ids].tolist(),index.reshape(-1,3).tolist(),all_triangles=True)


def bounds(objects):
    obs = [o.evaluated_get(graph) for o in objects]
    boxes = np.array([o.bound_box for o in obs],dtype='f')
    mat = np.array([o.matrix_world for o in obs],dtype='f')
    xy = np.einsum('ijk,ilk->ijl',boxes,mat[:,:3,:3])+mat[:,None,:3,3]
    lo,hi = xy.min(1)-.0001,xy.max(1)+.0001
    return obs,lo,hi,lo.min(0),hi.max(0)


def compare(group,other):
    a,al,ah,la,ha = group
    b,bl,bh,lb,hb = other
    if np.any(la>hb) or np.any(lb>ha):
        return
    mask = np.all((al[:,None,:] <= bh) & (ah[:,None,:] >= bl),axis=2)
    for i,j in np.argwhere(mask):
        x = surface(a[i],bl[j],bh[j])
        if x is None:
            continue
        y = surface(b[j],al[i],ah[i])
        if y is not None and x.overlap(y):
            key = a[i].name,b[j].name
            if not contacts[key]:
                print('Contact',f,key,flush=True)
            contacts[key].append(f)


def solid(o):
    # Exclude decorative curve work (stitching, hair and the bowstring).
    return o.type=='MESH' and not o.hide_render


groups = [[o for o in roots[i].children_recursive if solid(o)] for i in range(9)]
assert all(groups) and s.objects['Milos | Buckler'] in groups[0]
for i in range(3):
    assert s.objects[record['units'][i]['name']] in groups[i]
boots = [o for o in groups[3] if o.parent and o.parent.name.startswith('Road boot')]
soles = [o for o in boots if o.name.startswith('Stacked sole')]
staff = [o for o in groups[3] if o.name.startswith('Staff')]
assert len(soles)==2 and staff
barriers = [o for o in next(c for c in s.collection.children if c.name.startswith('03 ')).objects if solid(o)]
contacts = defaultdict(list)
low = defaultdict(lambda:10.)
high = defaultdict(lambda:-10.)
closest = 100.
previous = {}
drift = 0.
beats.update(range(775,793))
beats.update(range(739,749))
frames = sorted(beats) if '--beats' in sys.argv else range(1,s.frame_end+1)
for f in frames:
    s.frame_set(f)
    if f in waypoints:
        root,h = waypoints[f]
        assert math.dist(root.matrix_world.translation.xy,layout.point(h)) < .12,(root.name,f,h)
    if f in endpoints:
        obj,offset,strike = endpoints[f]
        tip = obj.matrix_world @ offset
        assert (tip-strike).length < .002,(obj.name,tip,strike)
    graph = bpy.context.evaluated_depsgraph_get()
    world,trees = {},{}
    parts = [bounds(g) for g in groups]
    cover = bounds(barriers)
    for i,j in combinations(range(9),2):
        closest = min(closest,(roots[i].matrix_world.translation-roots[j].matrix_world.translation).length)
        compare(parts[i],parts[j])
    for p in parts:
        compare(p,cover)
    compare(bounds(staff),bounds(boots))
    # Whichever foot leads, at least one ankle stays locked on every pair
    # of consecutive frames. Check the saved world matrices including pivots.
    for r in rigs:
        ankles = [r.matrix_world @ r.pose.bones['boot.'+k].head for k in ('L','R')]
        if r in previous and previous[r][0]==f-1:
            step = min((a-b).length for a,b in zip(ankles,previous[r][1]))
            if step>max(.002,drift):
                print('Drift',r.name,f,step,flush=True)
            drift = max(drift,step)
        previous[r] = f,ankles
    for i,obj in enumerate([*rigs,s.objects['Staff • heel']]):
        candidates = [s.objects[record['units'][i]['name']]] if i<3 else soles if i==3 else [obj]
        level = min(map(floor_level,candidates))
        if level<min(-.02,low[obj.name]):
            print('Below ground',obj.name,f,level,flush=True)
        low[obj.name] = min(low[obj.name],float(level))
        high[obj.name] = max(high[obj.name],float(level))
    for e in (events[2],events[3]):
        if e['release']+2 <= f <= e['impact']:
            ice = e['action']=='Ice lance'
            projectile = bounds([s.objects['Ice | Lance' if ice else 'Arrow | Broadhead']])
            compare(projectile,cover)
            for i,body in enumerate(parts):
                if i != e['actor'] and (ice or i != e['target']):
                    compare(projectile,body)
    if f%100 == 0:
        print('Frame',f,flush=True)

print('Frames',len(frames),'nearest centers',closest,'ankle drift',drift,'floor min',dict(low),'max',dict(high))
impact = events[7]['impact']
shield = contacts.pop(('Iva','Fizzle | GearR'),[])
print('Shield contact',shield)
for key,values in contacts.items():
    print('Unexpected contact',key,len(values),values[:5],values[-1])
assert not contacts and closest>1.29
assert shield and all(abs(t-impact)<=3 for t in shield)
assert drift<.002
assert min(low.values())>-.02 and max(high[r.name] for r in rigs)<.02
print('PASS: replay, paths, solid obstacle, character and projectile checks')
