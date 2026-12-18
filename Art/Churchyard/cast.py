"""G114. Private cast portrait with the three owner-supplied downloads.

blender --background --factory-startup --disable-autoexec --python-exit-code 1
        --python Art/Churchyard/cast.py -- final
Omit 'final' for the low-resolution proof.
"""
import bpy
import numpy as np
import sys
import zipfile
from math import radians
from mathutils import Vector, Matrix
from pathlib import Path

root = Path(__file__).resolve().parents[2]
assert bpy.app.background and not bpy.data.filepath and (root/'Game_Decisions.json').exists()
out = root/'Unity/Logs/Churchyard/Cast'
assert out.resolve().is_relative_to(root)
print('Factory startup, output', out)
out.mkdir(parents=True, exist_ok=True)
downloads = Path.home()/'Downloads'
priest = downloads/'corrupted-fallen-priest-dark-fantasy'
mira = root/'Art/Figures/Mira/Mira.blend'
bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
s.name = 'Guild | Realistic cast'
s.world = bpy.data.worlds.new('Clouds')
s.world.color = (.095,.125,.175)
s.render.engine = 'CYCLES'
s.cycles.samples = 4
s.cycles.use_denoising = True
s.cycles.max_bounces = 4
s.cycles.sample_clamp_indirect = 4
prefs = bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type = 'OPTIX'
prefs.refresh_devices()
if any(d.type=='OPTIX' for d in prefs.devices):
    for d in prefs.devices:
        d.use = d.type=='OPTIX'
    s.cycles.device = 'GPU'
    s.cycles.denoiser = 'OPTIX'
s.view_settings.look = 'AgX - Medium High Contrast'

def repose(points):
    # Blend the shoulder rotation into the mantle, leave the torso and cape in place.
    x,y,z = points.T
    radius = np.abs(x)
    def fade(t):
        a = np.clip(t,0,1)
        return a*a*(3-2*a)
    arm = fade((radius-.126)/.174)*fade((z+.6*radius-1.24)/.14)
    angle = np.where(x>0,.74,.75)*arm
    dx = radius-.195
    dz = z-1.365
    x[:] = np.sign(x)*(.195+dx*np.cos(angle)+dz*np.sin(angle))
    z[:] = 1.365+dz*np.cos(angle)-dx*np.sin(angle)
    bend = arm*np.maximum(radius-.35,0)
    y -= bend*np.where(x>0,.24,.48)
    z += bend*.09

def model(name, path, x, y, height, turn):
    if path.suffix=='.zip':
        with zipfile.ZipFile(path) as z:
            fbx = 'tripo_convert_d03ec570-144a-49d0-a86c-8be37c8e5eff.fbx'
            (out/fbx).write_bytes(z.read(fbx))
            folder = out/(Path(fbx).stem+'.fbm')
            folder.mkdir(exist_ok=True)
            for suffix in ['basecolor','metallic','normal','roughness']:
                filename = 'Zyklus4_Zeile1_'+suffix+'.JPEG'
                (folder/filename).write_bytes(z.read(folder.name+'/'+filename))
        bpy.ops.wm.fbx_import(filepath=str(out/fbx))
    else:
        bpy.ops.import_scene.gltf(filepath=str(path))
    print([(ob.name,ob.type) for ob in bpy.context.selected_objects])
    obj, = [ob for ob in bpy.context.selected_objects if ob.type=='MESH']
    obj.name = name
    mesh = obj.data
    mesh.transform(obj.matrix_world)
    points = np.empty((len(mesh.vertices),3), dtype=np.float32)
    mesh.vertices.foreach_get('co',points.ravel())
    print(name, points.shape, points.min(axis=0), points.max(axis=0))
    points -= (points.min(axis=0)+points.max(axis=0))/2
    points *= height / np.ptp(points[:,2])
    points[:,2] += height/2
    obj.parent = None
    obj.matrix_world = Matrix.Translation((x,y,-.009)) @ Matrix.Rotation(radians(turn),4,'Z')
    if name=='Vuk':
        repose(points)
        if mesh.has_custom_normals:
            bpy.context.view_layer.objects.active = obj
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    mesh.vertices.foreach_set('co',points.ravel())
    if name=='Vuk':
        # The separate UV islands meet at the sleeve. Weld before smoothing.
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.remove_doubles(threshold=.00002)
        bpy.ops.object.mode_set(mode='OBJECT')
        for p in mesh.polygons:
            p.use_smooth = True
        soft = obj.modifiers.new('Relax creases','SMOOTH')
        soft.factor = .4
        soft.iterations = 2
    mesh.update()
    return obj

model('Milos', downloads/'iron-vagabond-the-nameless-swordsman/source/IRON_BOUND_COMMON.glb',-1.41,.0,1.9,13)
model('Iva', priest/'source/Zyklus4_Zeile1.zip',-.32,-.075,1.82,12)
model('Vuk', downloads/'the-hooded-wanderer/source/model.glb',.565,.08,1.78,-10)
with bpy.data.libraries.load(str(mira)) as (source,dest):
    dest.collections = [n for n in source.collections if not n.startswith('Studio')]
print('Mira',dest.collections)
wizard = bpy.data.collections.new('Mira')
s.collection.children.link(wizard)
handle = bpy.data.objects.new('Mira', None)
wizard.objects.link(handle)
for c in dest.collections:
    wizard.children.link(c)
    for ob in c.objects:
        if not ob.parent:
            ob.parent = handle
handle.location = (1.54,.04,-.004)
handle.rotation_euler.z = radians(-19)
print('Images', [(i.name,list(i.size)) for i in bpy.data.images])

def aim(obj,target):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()

def lamp(name,p,target,energy,size,color):
    bpy.ops.object.light_add(type='AREA',location=p)
    o = bpy.context.object
    o.name = name
    aim(o,target)
    o.data.energy = energy
    o.data.color = color
    o.data.size = size

def backdrop():
    sections = [(-12,0),(2,0)] + [(2+1.5*np.sin(t),1.5-1.5*np.cos(t)) for t in np.linspace(.05,np.pi/2,30)] + [(3.5,9)]
    mesh = bpy.data.meshes.new('Sweep')
    mesh.from_pydata([(x,y,z) for y,z in sections for x in (-9,9)],[],
                     [(i,i+1,i+3,i+2) for i in range(0,len(sections)*2-2,2)])
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new('Slate',mesh)
    s.collection.objects.link(obj)
    mat = bpy.data.materials.new('Slate')
    mesh.materials.append(mat)
    nodes = mat.node_tree.nodes
    link = mat.node_tree.links.new
    bs = nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value = .67
    coord = nodes.new('ShaderNodeTexCoord')
    coord.location = (-990,120)
    def grain(scale,y):
        tex = nodes.new('ShaderNodeTexNoise')
        tex.location = (-760,y)
        tex.inputs['Scale'].default_value = scale
        tex.inputs['Detail'].default_value = 6
        link(coord.outputs['Object'],tex.inputs['Vector'])
        return tex.outputs[0]
    ramp = nodes.new('ShaderNodeValToRGB')
    ramp.location = (-480,230)
    low,high = ramp.color_ramp.elements
    low.position,low.color = .27,(.012,.016,.021,1)
    high.position,high.color = .73,(.074,.094,.11,1)
    link(grain(1.65,220),ramp.inputs[0])
    link(ramp.outputs[0],bs.inputs['Base Color'])
    bump = nodes.new('ShaderNodeBump')
    bump.location = (-400,-170)
    bump.inputs['Strength'].default_value = .52
    bump.inputs['Distance'].default_value = .012
    link(grain(54,-180),bump.inputs['Height'])
    link(bump.outputs[0],bs.inputs['Normal'])

backdrop()
lamp('Window',(-2.9,-3.4,3.8),(0,0,1.2),385,1.9,(1,.81,.64))
lamp('Sky',(2.7,-2.8,2.35),(0,0,1.3),160,3.2,(.6,.77,1))
lamp('Sun',(-1,1.75,3),(0,0,1.1),390,1.2,(1,.65,.37))
lamp('Glint',(2,1.5,2.6),(1,0,1.15),320,1.4,(.46,.71,1))
lamp('Mist',(0,1.6,1.4),(0,3.5,1.3),96,2.6,(.45,.76,.98))
bpy.ops.object.camera_add(location=(0,-10,1.39))
s.camera = bpy.context.object
aim(s.camera,(.02,0,.96))
s.camera.data.lens = 75
s.render.resolution_x = 1536
s.render.resolution_y = 804
s.render.resolution_percentage = 100
s.render.filepath = str(out/'proof.png')
if 'final' in sys.argv:
    s.camera.name = 'Company portrait'
    s.render.resolution_x = 2480
    s.render.resolution_y = 1300
    s.cycles.samples = 48
    s.render.filepath = '//Company.png'
    s.render.image_settings.color_mode = 'RGB'
    credits = bpy.data.texts.new('Cast and sources')
    credits.write("""Adventurers’ Guild  /  Company portrait
Private study  ·  Static figures in camera order

Milos  /  Fighter
Iron Vagabond — The Nameless Swordsman
IRON_BOUND_COMMON.glb

Iva  /  Cleric
Corrupted Fallen Priest — Dark Fantasy
Zyklus4_Zeile1.zip
tripo_convert_d03ec570-144a-49d0-a86c-8be37c8e5eff.fbx
Zyklus4_Zeile1 basecolor, metallic, normal and roughness maps

Vuk  /  Rogue
The Hooded Wanderer
model.glb  ·  Arms lowered for this portrait

Mira  /  Wizard
Guild character study  ·  Art/Figures/Mira/Mira.blend

The first three models come from the owner’s local downloads.
Their authors and redistribution permissions remain unverified.
""")
    bpy.ops.object.select_all(action='DESELECT')
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            sp = area.spaces.active
            sp.overlay.show_overlays = False
            sp.region_3d.view_perspective = 'CAMERA'
            sp.shading.color_type = 'TEXTURE'
    bpy.ops.file.pack_all()
    assert len(bpy.data.images)==6 and all(i.packed_file and i.size[0] for i in bpy.data.images)
    assert not any(o.type=='ARMATURE' for o in s.objects)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Company.blend'), compress=True)
bpy.ops.render.render(write_still=True)
