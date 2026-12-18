"""Local Cycles pass on a saved rig study. No writes to the .blend."""
import bpy
from pathlib import Path
import sys

out = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Cast'
assert bpy.app.background and Path(bpy.data.filepath).resolve() in (out/'Fit.blend',out/'Party.blend')
s = bpy.context.scene
assert s.name == 'Guild | Four in motion'
folder, width, samples, *frames = sys.argv[sys.argv.index('--')+1:]
prefs = bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type = 'OPTIX'
    prefs.refresh_devices()
    for d in prefs.devices:
        d.use = d.type == 'OPTIX'
    if any(d.use for d in prefs.devices):
        s.cycles.device = 'GPU'
        s.cycles.denoiser = 'OPTIX'
except TypeError:
    s.cycles.device = 'CPU'
    s.cycles.denoiser = 'OPENIMAGEDENOISE'
s.cycles.samples = int(samples)
s.cycles.use_denoising = True
s.cycles.max_bounces = 3
s.render.resolution_x = int(width)
s.render.resolution_y = int(width)*5//12
assert (out/folder).resolve().parent == out
s.render.filepath = str(out/folder/'cast-')
for frame in frames:
    start, _, end = frame.partition('-')
    s.frame_start = int(start)
    s.frame_end = int(end or start)
    bpy.ops.render.render(animation=True)
