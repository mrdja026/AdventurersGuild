"""Check the saved Blender study and its camera framing."""
import bpy
from pathlib import Path
import numpy as np

out = Path(__file__).resolve().parents[2]/'Unity/Logs/Ledger'
assert bpy.app.background and Path(bpy.data.filepath).resolve() == out/'Guild-Ledger.blend'
s = bpy.context.scene
assert s.name == 'Riverside | Guild ledger'
assert not bpy.data.libraries
assert len(bpy.data.images)==6
assert all(i.packed_file for i in bpy.data.images)
assert len([o for o in s.objects if 'source' in o])==15
assert (s.frame_start,s.frame_end,s.render.fps)==(1,120,24)
extreme = 0
for f in range(1,121):
    s.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    cam = s.camera
    projection = cam.calc_matrix_camera(dg, x=1280, y=800) @ cam.matrix_world.inverted()
    for obj in s.objects:
        if 'source' not in obj:
            continue
        ev = obj.evaluated_get(dg)
        pts = np.ones((len(ev.data.vertices),4))
        pts[:, :3] = [v.co[:] for v in ev.data.vertices]
        clip = pts @ np.array(projection @ ev.matrix_world).T
        pos = abs(clip[:,:2]/clip[:,3,None]).max()
        assert pos < 1, (f,obj.name,pos)
        extreme = max(pos,extreme)
assert all(abs(s.objects[name].rotation_euler.y+np.pi)<.0001
           for name in ('Front board','Leaf 01','Leaf 02'))
print('120 frames, six packed images, 15 adapted meshes. Minimum camera margin', (1-extreme)/2)
