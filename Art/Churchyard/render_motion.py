"""Render the in-place motion comparison in Cycles."""
from pathlib import Path
import bpy
import sys

out=Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Retarget'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==out/'Motion.blend'
s=bpy.context.scene
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for device in prefs.devices:
        device.use=device.type=='OPTIX'
    if any(d.use for d in prefs.devices):
        s.cycles.device='GPU'
        s.cycles.denoiser='OPTIX'
except TypeError:
    pass
s.cycles.samples=24
s.render.resolution_x,s.render.resolution_y=1600,750
s.cycles.max_bounces=3
s.cycles.use_denoising=True
s.render.use_persistent_data=True
s.render.filepath=str(out/'Frames/motion-')
s.render.image_settings.file_format='PNG'
s.render.image_settings.compression=10
bpy.ops.render.render(animation=True)
