"""G132 churchyard art kit. Read the owner's scan and packed grave study."""
from pathlib import Path
import tempfile,zipfile,io,struct,hashlib,sys
import bpy
import numpy as np
from mathutils import Matrix

root=Path(__file__).resolve().parents[2]
yard=root/'Unity/Logs/Churchyard'
dest=yard/'Runtime'
out=root/'Unity/Logs/EnvironmentIntake/Church'
dest.mkdir(exist_ok=True,parents=True)
out.mkdir(exist_ok=True,parents=True)
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Churchyard.blend'
scan=Path.home()/'Downloads/ruined-medieval-church-chapel-cemetery-scan.zip'
print('Graves source SHA256',hashlib.file_digest((yard/'Churchyard.blend').open('rb'),'sha256').hexdigest(),flush=True)
axes=Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))

def model(f,obj,matrix,mult=1,absolute=False):
 mesh=obj.data
 mesh.calc_loop_triangles()
 n=len(mesh.loops)
 vi=np.empty(n,'i')
 mesh.loops.foreach_get('vertex_index',vi)
 pos=np.empty((len(mesh.vertices),3),'f')
 mesh.vertices.foreach_get('co',pos.ravel())
 normal=np.empty((n,3),'f')
 mesh.corner_normals.foreach_get('vector',normal.ravel())
 uv=np.zeros((n,2),'f')
 if mesh.uv_layers.active:mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
 m=np.array(matrix,dtype='f')
 pos=pos@m[:3,:3].T+m[:3,3]
 normal=normal@np.linalg.inv(m[:3,:3])
 normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-8)
 # Root at the centre of the ground footprint, with the source dimensions.
 if not absolute:
  pos[:,0]-=(pos[:,0].max()+pos[:,0].min())*.5
  pos[:,2]-=(pos[:,2].max()+pos[:,2].min())*.5
  pos[:,1]-=pos[:,1].min()
 pos*=mult
 _,first,index=np.unique(np.column_stack((vi,uv,normal.round(4))),axis=0,return_index=True,return_inverse=True)
 data=np.column_stack((pos[vi[first]],normal[first],uv[first]))
 assert len(data)<250000,(obj.name,len(data))
 tris=np.empty((len(mesh.loop_triangles),3),'i')
 mesh.loop_triangles.foreach_get('loops',tris.ravel())
 slots=np.empty(len(tris),'i')
 mesh.loop_triangles.foreach_get('material_index',slots)
 def put(*items):f.write(struct.pack('<'+'i'*len(items),*items))
 def floats(items):f.write(np.asarray(items,dtype='<f4').tobytes())
 put(len(data));floats(data)
 groups=np.unique(slots);put(len(groups))
 maps={}
 for slot in groups:
  ids=index[tris[slots==slot,::-1]]
  put(ids.size);f.write(ids.astype('<i4').tobytes())
  mat=mesh.materials[slot]
  bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
  socket=bs.inputs['Base Color']
  node=socket.links[0].from_node if socket.links else None
  img=node.image if node and node.type=='TEX_IMAGE' else None
  floats((1,1,1) if img else tuple(mat.diffuse_color)[:3])
  name=img.name if img else ''
  if name and name not in maps:
   maps[name]=len(maps)
   copy=img.copy()
   if max(copy.size)>1024:
    ratio=1024/max(copy.size);copy.scale(*(max(1,round(v*ratio)) for v in copy.size))
   temp=out/'texture.png'
   copy.file_format='PNG';copy.save(filepath=str(temp))
   contents=temp.read_bytes()
   assert contents.startswith(b'\x89PNG') and len(contents)<8388608
   put(maps[name],len(contents));f.write(contents)
   bpy.data.images.remove(copy)
  else:put(maps.get(name,-1),0)
 print('EXPORTED',obj.name,len(data),len(tris),'bounds',pos.min(0),pos.max(0),flush=True)

def crossfire():
 # The top-down lightmap contains ONLY the floor. Static meshes cast into
 # the bake and are exported separately, so the action camera can still tilt.
 scene=bpy.context.scene
 for o in scene.objects:
  if o.name.startswith('North row') or o.type=='CURVE':
   o.hide_render=True
  elif o.type=='MESH' and o.name!='Church path':
   o.visible_camera=False
 assert all(o.hide_render for o in scene.objects if o.name.startswith('North row'))
 scene.camera=bpy.data.objects['Crossfire']
 scene.camera.location=(0,0,28)
 scene.camera.rotation_euler=(0,0,0)
 scene.camera.data.ortho_scale=32
 scene.render.resolution_x=3840
 scene.render.resolution_y=2400
 scene.render.resolution_percentage=100
 scene.cycles.samples=16
 pref=bpy.context.preferences.addons['cycles'].preferences
 pref.compute_device_type='OPTIX'
 pref.refresh_devices()
 for d in pref.devices:d.use=d.type=='OPTIX'
 scene.cycles.device='GPU' if any(d.use for d in pref.devices) else 'CPU'
 image=out/'CrossfireSoil.png'
 scene.render.filepath=str(image)
 bpy.ops.render.render(write_still=True)
 # The original study faces north. Convert Blender (x,y,z) to Unity
 # (x,z,y) without rotating the board or recentering individual objects.
 north=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
 stones=sorted((o for o in scene.objects if o.name.startswith('Flint')),key=lambda o:o.name)
 graves=[o for o in scene.objects if o.name.startswith('Gravestone')]
 assert len(graves)==9 and len(stones)>270
 with (dest/'Crossfire.bin').open('wb') as f:
  f.write(b'FIELD138')
  data=image.read_bytes()
  f.write(struct.pack('<i',len(data)));f.write(data)
  for name in ('Sedge','Sedge.001','Sedge.002','Sedge.003','Heather','Heather.001','Heather.002'):
   o=scene.objects[name]
   model(f,o,north@o.matrix_world,absolute=True)
  for group in (stones[::2],stones[1::2],graves):
   bpy.ops.object.select_all(action='DESELECT')
   for o in group:o.select_set(True)
   bpy.context.view_layer.objects.active=group[0]
   bpy.ops.object.join()
   o=bpy.context.view_layer.objects.active
   model(f,o,north@o.matrix_world,absolute=True)
  f.write(b'END')
 print('WROTE',dest/'Crossfire.bin',flush=True)

if '--crossfire' in sys.argv:
 crossfire()
elif '--detail-only' not in sys.argv:
 print('Church source SHA256',hashlib.file_digest(scan.open('rb'),'sha256').hexdigest(),flush=True)
 with (dest/'Church.bin').open('wb') as f:
  f.write(b'CHURCH32')
 # Store the village-free chapel, then the original grave cover pieces.
  with tempfile.TemporaryDirectory(dir=out) as td:
   p=Path(td)
   with zipfile.ZipFile(scan) as z:
    with zipfile.ZipFile(io.BytesIO(z.read('source/Ruin_1.zip'))) as inner:
     for name in ['Ruin_1.obj','Ruin_1.mtl','Ruin_1 4k.jpg']:
      (p/name).write_bytes(inner.read(name))
   (p/'Ruin_1.jpg').write_bytes((p/'Ruin_1 4k.jpg').read_bytes())
   before=set(bpy.context.scene.objects)
   bpy.ops.wm.obj_import(filepath=str(p/'Ruin_1.obj'))
   obj,=[o for o in set(bpy.context.scene.objects)-before if o.type=='MESH']
   # The scan is Z-up. Undo Blender's standard Y-up OBJ conversion.
   model(f,obj,axes,.24)
  for name in ('Gravestone 3','Gravestone 4','Gravestone 5'):
   obj=bpy.data.objects[name]
   model(f,obj,axes@obj.matrix_world,.80)
  obj=bpy.data.objects['Flint']
  model(f,obj,axes@obj.matrix_world,.57)
  f.write(b'END')
 print('WROTE',dest/'Church.bin',flush=True)

if '--detail-only' in sys.argv:
 with (dest/'ChurchDetail.bin').open('wb') as f:
  f.write(b'CHURCH34')
  for name in ('Sedge','Sedge.001','Sedge.002','Sedge.003','Heather','Heather.001','Heather.002'):
   obj=bpy.data.objects[name]
   model(f,obj,axes@obj.matrix_world)
  # Join the original tiny scattered gravel into one draw call. Exclude all
  # larger flints so the study cannot introduce obstacles into battle lanes.
  bpy.ops.object.select_all(action='DESELECT')
  gravel=[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith('Flint') and max(o.dimensions)<.22]
  assert gravel
  for group in (gravel[::2],gravel[1::2]):
   bpy.ops.object.select_all(action='DESELECT')
   for o in group: o.select_set(True)
   bpy.context.view_layer.objects.active=group[0]
   bpy.ops.object.join()
   obj=bpy.context.view_layer.objects.active
   model(f,obj,axes@obj.matrix_world)
  f.write(b'END')
 print('WROTE',dest/'ChurchDetail.bin',flush=True)

