"""Verify G125 selector and held poses, optionally render named frames."""
import sys
from pathlib import Path
import bpy

p = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Forms'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==p/'Kaede.blend'
s = bpy.context.scene
assert not bpy.data.libraries
assert all(i.packed_file for i in bpy.data.images if i.source=='FILE')
names = ('Gnasher | chubby_body','Kaede')
def geometry(f):
    s.frame_set(f)
    graph = bpy.context.evaluated_depsgraph_get()
    return [len(s.objects[n].evaluated_get(graph).data.vertices) for n in names]
assert s['Kaede']
arm = s.objects['Kaede | controls']
assert len(arm.pose.bones)==16 and s.objects['Kaede'].find_armature()==arm
for choice in (False,True):
    s['Kaede'] = choice
    s.update_tag()
    for f in range(s.frame_start,s.frame_end+1):
        wizard,kaede = geometry(f)
        assert bool(wizard)==(not choice or f<887 or f>941),(f,wizard)
        assert bool(kaede)==(choice and 887<f<941),(f,kaede)
        if choice and 897<=f<=932:
            ob=s.objects['Kaede'].evaluated_get(bpy.context.evaluated_depsgraph_get())
            assert kaede==len(s.objects['Kaede'].data.vertices)
            if f in (897,914,932):
                assert 0<=ob.bound_box[0][2]<.006
        if not choice:
            assert s.objects['Radiance'].hide_render and s.objects['Haze'].hide_render
print('PASS: enabled and disabled on every frame',flush=True)
if '--' in sys.argv:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    try:
        prefs.compute_device_type = 'OPTIX'
        prefs.refresh_devices()
        for device in prefs.devices:
            device.use = device.type=='OPTIX'
        if any(d.use for d in prefs.devices):
            s.cycles.device = 'GPU'
            s.cycles.denoiser = 'OPTIX'
    except TypeError:
        pass
    s.render.use_persistent_data = True
    s.cycles.max_bounces = 3
    s.cycles.samples = 18
    s.cycles.use_denoising = True
    s.render.image_settings.file_format = 'PNG'
    s.render.filepath = str(p/'Frames/kaede-')
    for span in sys.argv[sys.argv.index('--')+1:]:
        a,_,b = span.partition('-')
        s.frame_start,s.frame_end = int(a),int(b or a)
        bpy.ops.render.render(animation=True)

