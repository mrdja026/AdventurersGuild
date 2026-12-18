"""Render the saved scene without modifying it. Pass Follow or Guild, width, samples, then frame numbers or start-end."""
from pathlib import Path
import sys
import bpy

base=Path(__file__).resolve().parents[3]
out=base/'Unity/Logs/MiraWard'
assert bpy.app.background and Path(bpy.data.filepath).resolve() in (
    out/'preview.blend',base/'Art/Figures/Mira/Mira-Ward.blend')
view,width,samples,*frames=sys.argv[sys.argv.index('--')+1:]
scene=bpy.context.scene
scene.camera=next(o for o in scene.objects if o.name.startswith({'Follow':'05 |','Guild':'06 |'}[view]))
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    scene.cycles.device='CPU'
    for device in prefs.devices:
        device.use=device.type=='OPTIX'
        if device.use:scene.cycles.device='GPU'
except TypeError:
    scene.cycles.device='CPU'
scene.cycles.samples=int(samples)
scene.render.resolution_x=int(width)
scene.render.resolution_y=int(width)*5//8
scene.render.use_persistent_data=True
scene.render.filepath=str(out/view/'mira-')
scene.cycles.use_adaptive_sampling=False
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.cycles.use_light_tree=True
for item in frames:
    start,_,end=item.partition('-')
    scene.frame_start=int(start)
    scene.frame_end=int(end or start)
    bpy.ops.render.render(animation=True)
