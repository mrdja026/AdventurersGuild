"""Verify all three rigs and five motion strips after opening the saved file."""
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector as V

here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0,str(here))
import retarget as rt

assert bpy.app.background
assert Path(bpy.data.filepath).resolve()==here.parents[1]/'Unity/Logs/Churchyard/Retarget/Motion.blend'
s = bpy.context.scene
assert not bpy.data.libraries
assert all(img.packed_file for img in bpy.data.images if img.source=='FILE')
assert (s.frame_start,s.frame_end,s.render.fps)==(1,224,24)
rigs = [s.objects[name+' | motion'] for name in ('Viking','Rogue','Wizard')]
maps = [rt.aliases(r) for r in rigs]
expected = [(1,68),(68,102),(102,142),(142,177),(177,225)]
for rig in rigs:
    strips = rig.animation_data.nla_tracks[0].strips
    assert [(st.frame_start,st.frame_end+1) for st in strips]==expected
    assert [st.name for st in strips]==[n for n,count in rt.CLIPS]
    assert all(st.action and st.action_slot for st in strips)
soles = [s.objects[n] for n in ('body','boots_geo','wizard_outfit')]
angles = []
levels = []
hands = []
errors = []
for f in range(1,225):
    s.frame_set(f)
    graph = bpy.context.evaluated_depsgraph_get()
    heights = []
    for source in soles:
        mesh = source.evaluated_get(graph)
        points = np.empty((len(mesh.data.vertices),3),dtype='f')
        mesh.data.vertices.foreach_get('co',points.ravel())
        assert np.isfinite(points).all()
        heights.append(float(np.einsum('ij,j->i',points,np.asarray(mesh.matrix_world[2][:3])).min()+mesh.matrix_world[2][3]))
    levels.append(heights)
    hands.append([tuple(r.matrix_world@r.pose.bones[m['hand_r']].head) for r,m in zip(rigs,maps)])
    for side in rt.SIDES:
        for a,b in rt.CHAINS:
            vs = []
            for r,m in zip(rigs,maps):
                bones = r.pose.bones
                vs.append((bones[m[b+'_'+side]].head-bones[m[a+'_'+side]].head).normalized())
            angles.extend(vs[0].angle(v) for v in vs[1:])
    for label,side,pivot in [('knife','r',(0,0,.092)),('shield','l',(.085,.046,.269))]:
        ob = s.objects[label+'_geo']
        assert ob.hide_render == (not 68<=f<=176)
        if not ob.hide_render:
            r=rigs[1]
            palm = (r.pose.bones['middle_01_'+side].head+r.pose.bones['middle_03_'+side].head)*.5
            errors.append((ob.matrix_world@V(pivot)-r.matrix_world@palm).length)

levels = np.asarray(levels)
contact = levels[np.r_[0:67,101:224]]
print('Maximum limb direction deviation (degrees)',np.degrees(max(angles)))
print('Sole range',levels.min(),levels.max(),'contact height error',np.abs(contact-.001).max())
print('Grip deviation (metres) including finger movement',max(errors))
print('Right wrist travel by action',np.round([np.ptp(np.array(hands)[a-1:b-1],axis=0).max(axis=1) for a,b in expected],3))
assert np.isfinite(angles).all() and max(angles)<.002
assert np.abs(contact-.001).max()<.002
assert levels.min()>-.002 and levels.max()<.22
assert max(errors)<.02
for a,b in expected:
    assert (np.ptp(np.array(hands)[a-1:b-1],axis=0).max(axis=1)>.09).all()
print('PASS • 224 frames • 15 motion strips')

