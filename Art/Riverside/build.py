"""Build an independent riverside set around the saved ward animation."""
import bpy, sys, random, math
from mathutils import Vector as V
from pathlib import Path
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
root=here.parents[1]
sys.path.insert(0,str(here))
import banks, lodge, bridge, canopy

assert bpy.app.background and Path(bpy.data.filepath).resolve()==root/'Art/Figures/Mira/Mira-Ward.blend'
mode=sys.argv[sys.argv.index('--')+1]
assert mode in ('preview','save')
out=root/'Unity/Logs/Riverside/preview.blend' if mode=='preview' else here/'Riverside.blend'
if mode=='save' and out.exists(): raise FileExistsError(out)
out.parent.mkdir(exist_ok=True,parents=True)
s=bpy.context.scene
s.name='Riverside | Ward practice'
studio=bpy.data.collections['Studio | cameras and lights']
for o in list(studio.objects):bpy.data.objects.remove(o,do_unlink=True)
bpy.data.collections.remove(studio)
def group(name):
    col=bpy.data.collections.new(name)
    s.collection.children.link(col)
    layer=bpy.context.view_layer
    layer.active_layer_collection=layer.layer_collection.children[col.name]

def place(fn,location):
    before=set(s.objects)
    fn()
    for obj in s.objects:
        if obj not in before and not obj.parent:obj.location+=V(location)

group('Riverside | stone and water')
banks.earth()
banks.river()
banks.rocks()
banks.pavement()
group('The Crossed Keys | guild lodge')
place(lodge.build,(1.27,13.85,0))
group('Guild crossing | oak footbridge')
place(bridge.build,(4.55,4.34,0))
group('Woodland | alder reach')
r=random.Random(342)
trees={}
def tree(kind,x,y,scale,turn=0):
    if 5.48<x<19 and 8.6<y<17.2 and scale>.5:return
    if kind not in trees:
        ob=canopy.build(kind,r.randrange(400))
        trees[kind]=ob.data
    else:
        ob=bpy.data.objects.new(kind.title(),trees[kind]);bpy.context.collection.objects.link(ob)
    ob.location=(x,y,banks.h(x,y)-.05)
    ob.scale=(scale,scale,scale*r.uniform(.9,1.15))
    ob.rotation_euler[2]=turn
    return ob
tree('willow',-4.8,7.5,1.04,-.46)
tree('willow',17.22,7.94,1.1,.21)
tree('oak',-4.14,.27,.92,2)
tree('oak',6.95,.26,.77,0)
tree('oak',-5.3,11.4,1.3,1.6)
tree('fir',5.32,14.35,.66,4)
tree('oak',-9,-4.5,1.18,5)
for j in range(4):
    for i in range(-6,10):
        x=i*3.2+r.uniform(-.9,.9)
        y=16+3*j+r.random()*1.5
        tree('oak' if r.random()<.22 else 'fir',x,y,r.uniform(.8,1.62),r.random()*6)
for sign in (-1,1):
    for j in range(18):
        x=sign*r.uniform(8.4,19)
        y=r.choice([r.uniform(-5,.5),r.uniform(8.2,14.3)])
        tree(r.choice(['fir','oak']),x,y,r.uniform(.74,1.28),r.random()*6)

tree('willow',7.76,8.12,.94,.6).name='Bank willow'
for x,y,size in [(5.9,11.5,.36),(5.4,12.4,.43),(5.1,13.4,.31),(5.32,10.7,.18),(6,10.8,.28),
                 (-3,10.85,.25),(-3.8,10.53,.46),(7.1,9.9,.32),(7.8,10.4,.37)]:
    tree('oak',x,y,size,r.random()*6)
group('Meadows | wildflowers and rushes')
import plants
plants.build()
group('Morning | cameras and sunlight')
world=s.world=bpy.data.worlds.new('Early light | east valley')
world.use_nodes=True
b=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
sky=world.node_tree.nodes.new('ShaderNodeTexSky')
sky.location=(-480,0)
sky.sun_disc=False
sky.sun_elevation=.36
sky.sun_rotation=1.75
b.inputs[1].default_value=.425
world.node_tree.links.new(sky.outputs[0],b.inputs[0])
sun=bpy.data.lights.new('September | direct sun','SUN')
sun.energy=5.4
sun.angle=.075
sun.color=(1,.76,.48)
light=bpy.data.objects.new('September | direct sun',sun)
bpy.context.collection.objects.link(light)
light.location=(4,-8,7)
light.rotation_euler=V((-.53,1,-.84)).to_track_quat('-Z','Y').to_euler()
def shot(name,at,target,lens,focus=None):
    cam=bpy.data.cameras.new(name)
    o=bpy.data.objects.new(name,cam)
    bpy.context.collection.objects.link(o)
    o.location=at
    o.rotation_euler=(V(target)-V(at)).to_track_quat('-Z','Y').to_euler()
    if lens<20:cam.type='ORTHO';cam.ortho_scale=lens
    else:cam.lens=lens
    if focus:
        cam.dof.use_dof=True;cam.dof.focus_distance=(V(focus)-V(at)).length
        cam.dof.aperture_fstop=2.4
    return o
s.camera=shot('Riverbank',(-3.15,-6.64,3.12),(.53,.9,1.05),36,(0,0,1))
shot('Crossing',(-2.3,-8.1,3.15),(2.82,2.36,1.49),32)
shot('Practice',(-1.98,-4.34,1.64),(.37,-.19,.96),43,(0,0,1))
shot('Overlook',(-2.04,-14.65,15.4),(1.64,3.26,.62),14.7)
s.render.resolution_x=1920;s.render.resolution_y=1200;s.render.resolution_percentage=100
s.render.filepath='//../../Unity/Logs/Riverside/current-'
s.render.engine='CYCLES'
s.cycles.samples=48;s.cycles.use_denoising=True
s.cycles.max_bounces=5
s.cycles.device='CPU'
# Separate the far bank and treeline with a faint blue-grey mist pass.
world.mist_settings.start=6
world.mist_settings.depth=26
world.mist_settings.falloff='QUADRATIC'
s.view_layers[0].use_pass_mist=True
s.view_layers[0].update_render_passes()
comp=s.compositing_node_group
layers=comp.nodes.get('Render Layers')
glare=comp.nodes.get('Glare')
mist=comp.nodes.new('ShaderNodeMath');mist.operation='MULTIPLY'
mist.inputs[1].default_value=.255
mist.location=(-440,-260)
wash=comp.nodes.new('ShaderNodeMix');wash.data_type='RGBA'
wash.inputs[7].default_value=(.225,.303,.366,1)
wash.location=(-180,0)
layers.location=(-750,50)
glare.location=(90,80)
comp.nodes.get('Group Output').location=(420,80)
comp.links.new(layers.outputs['Mist'],mist.inputs[0])
comp.links.new(mist.outputs[0],wash.inputs[0])
comp.links.new(layers.outputs[0],wash.inputs[6])
comp.links.new(wash.outputs[2],glare.inputs[0])
s.frame_set(68)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active;sp.camera=s.camera
            sp.region_3d.view_perspective='CAMERA';sp.region_3d.view_camera_zoom=0
            sp.overlay.show_overlays=False
            sp.shading.type='SOLID';sp.shading.color_type='MATERIAL'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
