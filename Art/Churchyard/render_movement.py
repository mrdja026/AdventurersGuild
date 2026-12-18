"""Render the moving company in Cycles. Input file is never modified."""
from pathlib import Path
import bpy, sys
base=Path(__file__).resolve().parents[2]
out=base/'Unity/Logs/Churchyard'
fight=Path(bpy.data.filepath).resolve() in (out/'First-Round.blend',out/'Rehearsal.blend')
assert bpy.app.background and (fight or Path(bpy.data.filepath).resolve() in (out/'Crossfire.blend',out/'Patrol-test.blend'))
s=bpy.context.scene
cam,width,samples,*frames=sys.argv[sys.argv.index('--')+1:]
s.camera=s.objects[{'wide':'Crossfire','near':'Follow the turn','film':'Round camera'}[cam]]
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for d in prefs.devices:d.use=d.type=='OPTIX'
    if any(d.use for d in prefs.devices):s.cycles.device='GPU'
except TypeError:pass
if s.cycles.device=='GPU':s.cycles.denoiser='OPTIX'
s.cycles.samples=int(samples)
s.cycles.max_bounces=2
s.cycles.use_adaptive_sampling=False
s.cycles.use_denoising=True
s.render.use_persistent_data=True
s.render.resolution_x=int(width)
s.render.resolution_y=int(width)*5//8
s.render.image_settings.file_format='PNG'
s.render.image_settings.compression=20
s.render.filepath=str(out/(('round-' if fight else '')+cam+width)/'turn-')
for frame in frames:
    start,sep,end=frame.partition('-')
    s.frame_start=int(start)
    s.frame_end=int(end or start)
    bpy.ops.render.render(animation=True)
