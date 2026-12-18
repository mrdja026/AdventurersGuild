"""Reopen the performance and check the saved bindings and baked actions."""
import bpy
import numpy as np
from pathlib import Path

out = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Cast'
assert bpy.app.background and Path(bpy.data.filepath).resolve() in (out/'Party.blend',out/'Fit.blend')
s = bpy.context.scene
assert (s.frame_start,s.frame_end,s.render.fps) == (1,120,24)
assert not bpy.data.libraries and len(bpy.data.images)==6 and all(i.packed_file for i in bpy.data.images)
rigs = {o.name.split(' |')[0]:o for o in s.objects if o.type=='ARMATURE'}
assert {k:len(r.pose.bones) for k,r in rigs.items()} == {'Milos':16,'Iva':18,'Vuk':18,'Mira':55}
assert all(r.animation_data.action for r in rigs.values())
totals = dict.fromkeys(rigs,0)
for obj in s.objects:
    if obj.type!='MESH':
        continue
    for mod in obj.modifiers:
        if mod.type!='ARMATURE':
            continue
        assert mod.object in rigs.values()
        groups = {g.index for g in obj.vertex_groups if g.name in mod.object.data.bones}
        for v in obj.data.vertices:
            assert abs(1-sum(g.weight for g in v.groups if g.group in groups))<.0001,(obj.name,v.index)
        totals[mod.object.name.split(' |')[0]] += len(obj.data.vertices)
print('Skin weights',totals,flush=True)
assert all(totals.values())

planted, closure = 0., 0.
travel = dict.fromkeys(rigs,0.)
first = {}
soles = {}
min_gap = 10.
actors = ['Milos','Iva','Vuk']
for f in range(1,122):
    s.frame_set(f)
    graph = bpy.context.evaluated_depsgraph_get()
    for n,r in rigs.items():
        for b in r.pose.bones:
            mat = np.array(b.matrix)
            assert np.isfinite(mat).all()
            key = n,b.name
            if f==1:
                first[key] = mat
            delta = abs(mat-first[key]).max()
            if f==121:
                closure = max(closure,delta)
            if b.name in ('hand.L','hand.R'):
                travel[n] = max(travel[n],np.linalg.norm(mat[:3,3]-first[key][:3,3]))
            if b.name=='boot.R' or (b.name=='boot.L' and n!='Mira'):
                planted = max(planted,delta)
    # Use evaluated geometry to check the feet, lateral separation and sword.
    end = -10.
    for n in actors:
        ob = s.objects[n].evaluated_get(graph)
        verts = ob.data.vertices
        co = np.empty((len(verts),3),'f')
        verts.foreach_get('co',co.ravel())
        assert np.isfinite(co).all()
        if f==1:
            soles[n] = co[:,2]<.055
            first[n] = co[soles[n]]
            if n=='Milos':
                tip = co[:,0].argmin()
                hand = rigs[n].pose.bones['hand.R']
                point = np.linalg.inv(np.array(hand.matrix)) @ np.r_[co[tip],1]
        if n=='Milos':
            expected = (np.array(rigs[n].pose.bones['hand.R'].matrix) @ point)[:3]
            assert np.linalg.norm(co[tip]-expected)<.0001, (f,'blade')
        planted = max(planted,abs(co[soles[n]]-first[n]).max())
        row = ob.matrix_world[0]
        x = co[:,0]*row[0]+co[:,1]*row[1]+co[:,2]*row[2]+row[3]
        min_gap = min(min_gap,x.min()-end)
        end = x.max()
    staff = rigs['Mira'].pose.bones['staff']
    for p in (staff.head,staff.tail):
        min_gap = min(min_gap,(rigs['Mira'].matrix_world @ p).x-end)
print('Hand travel',travel,'loop',closure,'planted',planted,'horizontal gap',min_gap)
assert min(travel.values())>.2 and closure<1e-4 and planted<.001 and min_gap>.03
print('Passed 120 frames and loop endpoint')
