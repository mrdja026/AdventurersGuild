"""Bake fixed-angle Cycles lighting onto actual 3D battle scenery. No units or UI."""
from pathlib import Path
import importlib
import struct
import sys
import math
import bpy
import numpy as np

here=Path(__file__).resolve().parent
root=here.parents[1]
yard=root/'Unity/Logs/Churchyard'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Churchyard.blend'
sys.dont_write_bytecode=True
sys.path.insert(0,str(here))
import layout

# HexField.cs: cover, then impassable stones. Checked against the match at load time.
fields={
    'BrokenWall':('wall_scene',[(-2,-1),(-3,1)],[(0,-2),(0,2)],(0,5.49,1.06)),
    'SplitPatrol':('patrol_scene',[(-1,-2),(0,2)],[(1,-1),(-1,1)],(-1.58,5.30,.85)),
    'Crossfire':('crossfire_scene',sorted(layout.cover),sorted(layout.rocks),(-6.55,5.13,.02))
}
mission=sys.argv[sys.argv.index('--')+1]
module,cover,rocks,lantern=fields[mission]
out=yard/'Fields'
out.mkdir(exist_ok=True)
s=bpy.context.scene
s.frame_set(1)
for o in list(s.objects):
    if o.name.startswith('North row') or o.type=='CURVE':
        bpy.data.objects.remove(o,do_unlink=True)
    elif mission!='Crossfire' and o.name.startswith(('Votive','Fire')):
        bpy.data.objects.remove(o,do_unlink=True)
importlib.import_module(module).dress(s)
assert not any(o.name.startswith('North row') for o in s.objects)
if mission!='Crossfire':
    lamp=bpy.data.lights.new('Beacon','POINT')
    lamp.energy=72
    lamp.color=(1,.42,.12)
    lamp.shadow_soft_size=.21
    o=bpy.data.objects.new('Beacon',lamp)
    s.collection.objects.link(o)
    o.location=(lantern[0],lantern[1],lantern[2]+.45)
s.camera=s.objects['Crossfire']
cam=s.camera
assert cam.data.type=='ORTHO' and abs(cam.data.ortho_scale-21.6)<.001
bpy.context.view_layer.update()
graph=bpy.context.evaluated_depsgraph_get()
positions=[]
faces=[]
count=0
for ob in list(s.objects):
    if ob.hide_render or ob.type not in ('MESH','CURVE') or ob.name=='Church path':continue
    obj=ob.evaluated_get(graph)
    mesh=obj.to_mesh()
    if mesh is None:continue
    mesh.calc_loop_triangles()
    v=np.empty((len(mesh.vertices),3),'f')
    mesh.vertices.foreach_get('co',v.ravel())
    tri=np.empty((len(mesh.loop_triangles),3),'i')
    mesh.loop_triangles.foreach_get('vertices',tri.ravel())
    matrix=np.array(obj.matrix_world,dtype='f')
    v=v@matrix[:3,:3].T+matrix[:3,3]
    positions.append(v[:,[0,2,1]])
    faces.append(tri[:,::-1]+count)
    count+=len(v)
    obj.to_mesh_clear()
vertices=np.concatenate(positions)
indices=np.concatenate(faces)
assert np.isfinite(vertices).all() and indices.min()>=0 and indices.max()<count
assert 100000<count<3000000 and 100000<len(indices)<3500000
print(mission,count,'vertices',len(indices),'triangles',flush=True)
if '--check' in sys.argv:sys.exit(0)

# Extra border allows different display aspect ratios without stretching the field.
# Bake only the static environment. Unity draws the grid, live shadows and units.
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for d in prefs.devices:d.use=d.type=='OPTIX'
    if any(d.use for d in prefs.devices):s.cycles.device='GPU'
except (TypeError,RuntimeError):
    s.cycles.device='CPU'
s.render.engine='CYCLES'
s.cycles.samples=24
s.cycles.use_denoising=True
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGB'
s.render.image_settings.color_depth='8'
def render(path,w,h,scale):
    s.render.filepath=str(path)
    s.render.resolution_x=w
    s.render.resolution_y=h
    cam.data.ortho_scale=scale
    bpy.ops.render.render(write_still=True)
image=out/(mission+'Light.png')
render(image,4096,2560,28.8)
with (out/(mission+'.bin')).open('wb') as f:
    f.write(b'FIELD139')
    for cells in (cover,rocks):
        f.write(struct.pack('<i',len(cells)))
        for q,r in cells:f.write(struct.pack('<2i',q,r))
    f.write(struct.pack('<3f',lantern[0],lantern[2],lantern[1]))
    f.write(struct.pack('<ii',count,indices.size))
    f.write(vertices.astype('<f4').tobytes())
    f.write(indices.astype('<i4').tobytes())
    data=image.read_bytes()
    f.write(struct.pack('<i',len(data)))
    f.write(data)
    f.write(b'END')

# Render an independent comparison frame with physical Blender grid curves.
for name,cells,r,z,width,color,energy in [
    ('Bone',layout.board-set(cover+rocks),.896,.032,.009,(.49,.42,.28),.23),
    ('Honey',cover+rocks,.84,.032,.019,(.95,.43,.059),1.2)]:
    mat=bpy.data.materials.new(name+' inlay')
    mat.use_nodes=True
    node=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    node.inputs['Base Color'].default_value=(*color,1)
    node.inputs['Emission Color'].default_value=(*color,1)
    node.inputs['Emission Strength'].default_value=energy
    curve=bpy.data.curves.new(name,'CURVE')
    curve.dimensions='3D'
    curve.bevel_depth=width
    curve.bevel_resolution=1
    curve.materials.append(mat)
    for h in cells:
        x,y=layout.point(h)
        line=curve.splines.new('POLY')
        line.points.add(5)
        line.use_cyclic_u=True
        for i,p in enumerate(line.points):
            p.co=(x+r*math.sin(i*math.pi/3),y+r*math.cos(i*math.pi/3),z,1)
    s.collection.objects.link(bpy.data.objects.new(name,curve))
render(out/(mission+'.png'),1920,1200,21.6)
