"""Render the moving company in Cycles. Input file is never modified."""
from pathlib import Path
import bpy, sys
base=Path(__file__).resolve().parents[2]
out=base/'Unity/Logs/Churchyard'
bash=Path(bpy.data.filepath).resolve()==out/'Fizzle/Bash.blend'
ward=Path(bpy.data.filepath).resolve()==out/'Gnasher/Ward.blend' or (bash and bpy.context.scene.name=='Crossfire | The last ward')
shot=Path(bpy.data.filepath).resolve()==out/'Wizbang/Shot.blend'
field=shot or ward or bash or Path(bpy.data.filepath).resolve() in (out/'Field/Fit.blend',out/'Field/Crossfire.blend',out/'Field/Final.blend')
fight=field or Path(bpy.data.filepath).resolve() in (out/'First-Round.blend',out/'Rehearsal.blend')
assert bpy.app.background and (fight or Path(bpy.data.filepath).resolve() in (out/'Crossfire.blend',out/'Patrol-test.blend'))
s=bpy.context.scene
cam,width,samples,*frames=sys.argv[sys.argv.index('--')+1:]
s.camera=s.objects[{'wide':'Crossfire','near':'Follow the turn','film':'Round camera','bash':'Fizzle | Strike camera','ward':'Ward | Last turn','shot':'Wizbang | Marked shot'}[cam]]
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
if field:
    folder='Proof' if Path(bpy.data.filepath).stem=='Fit' else 'Film'
    s.render.filepath=str(out/'Field'/folder/'field-')
    if shot:
        s.use_preview_range=False
        s.render.filepath=str(out/'Wizbang'/('Frames'+width)/'shot-')
    elif ward:
        s.use_preview_range=False
        s.render.filepath=str(out/'Gnasher'/('Frames'+width)/'ward-')
    elif bash:
        s.use_preview_range=False
        s.render.filepath=str(out/'Fizzle'/('Frames'+width)/'bash-')
    if 'proxy' in frames:
        # Thin the two dense scans before deformation in this render process only.
        frames.remove('proxy')
        for name,ratio in [('Milos',.22),('Iva',.066)]:
            ob=s.objects[name]
            bpy.context.view_layer.objects.active=ob
            mod=ob.modifiers.new('Movie detail','DECIMATE')
            mod.ratio=ratio
            ob.modifiers.move(len(ob.modifiers)-1,0)
            bpy.ops.object.modifier_apply(modifier=mod.name)
            print(name,len(ob.data.vertices),flush=True)
for frame in frames:
    start,sep,end=frame.partition('-')
    s.frame_start=int(start)
    s.frame_end=int(end or start)
    bpy.ops.render.render(animation=True)
