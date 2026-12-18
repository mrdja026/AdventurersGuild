import bpy, pathlib
from mathutils import Vector
# Run with Blender in background mode on Miniatures.blend. The original scene is never saved.
import sys
root=pathlib.Path(__file__).resolve().parents[2]
path=root/'Art/Figures/Miniatures.blend'
assert bpy.app.background and pathlib.Path(bpy.data.filepath).resolve()==path.resolve()
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=10
s.cycles.use_denoising=True
s.render.resolution_x=420
s.render.resolution_y=520
s.render.resolution_percentage=100
s.render.film_transparent=True
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
s.world=bpy.data.worlds.new('Sky')
s.world.color=(.45,.41,.36)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
target=Vector((0,0,1.04))
objs=list(s.objects)
for name,xyz,power,color in [('Sun',(3,-4,5),380,(1,.84,.62)),('Bounce',(-3,-2,3),180,(.75,.87,1)),('Rim',(0,2,4),540,(1,.8,.56))]:
 bpy.ops.object.light_add(type='AREA',location=xyz)
 l=bpy.context.object
 l.rotation_euler=(target-l.location).to_track_quat('-Z','Y').to_euler()
 l.data.energy=power
 l.data.color=color
 l.data.size=3.2
bpy.ops.object.camera_add(location=(-3.1,-8,3.2))
cam=bpy.context.object
cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=2.42
s.camera=cam
heroes=['milos','iva','vuk','mira','tara','bora','rada','dara']
requested=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else heroes
for name in heroes:
 if name not in requested: continue
 selected=[o for o in objs if o.name.startswith(name+'_') and not o.name.endswith('_ChopAxe')]
 for o in objs: o.hide_render=o not in selected
 pelvis=next(o for o in selected if o.name.endswith('_Pelvis'))
 delta=Vector((pelvis.location.x,pelvis.location.y,0))
 for o in selected:o.location-=delta
 s.render.filepath=str(root/'Unity/Assets/Guild/Resources/Folio'/(name+'.png'))
 bpy.ops.render.render(write_still=True)
