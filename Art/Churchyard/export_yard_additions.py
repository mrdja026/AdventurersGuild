"""Create an optional local yard kit from the owner's original archives."""
import bpy, numpy as np, zipfile, io, tempfile, subprocess, struct, xml.etree.ElementTree as ET
from pathlib import Path
base=Path(__file__).resolve().parents[2]/'Unity/Logs/EnvironmentIntake/Yard'
base.mkdir(parents=True,exist_ok=True)
downloads=Path.home()/'Downloads'
assert bpy.app.background

def image_png(image):
 if not image: return b''
 image.scale(1024,1024)
 image.file_format='PNG'
 image.filepath_raw=str(temp/'image.png')
 image.save()
 return (temp/'image.png').read_bytes()

def write_model(f, chunks):
 # chunks: vertices Nx8, triangle corner index Nx3, optional png
 vertices=[]; groups=[]
 for v,tri,img,col in chunks:
  baseindex=sum(len(x) for x in vertices);vertices.append(v);groups.append((tri+baseindex,img,col))
 v=np.concatenate(vertices).astype('f'); lo=v[:,:3].min(0);hi=v[:,:3].max(0)
 v[:,:3]-=(lo+hi)*.5;v[:,:3]/=max(hi-lo)
 # Indexed deduplication avoids exceeding the runtime reader limit.
 v,reverse=np.unique(v.round(5),axis=0,return_inverse=True)
 assert len(v)<250000 and len(groups)<=32,(len(v),len(groups))
 def put(x):f.write(struct.pack('<i',x))
 put(len(v));f.write(v.astype('<f4').tobytes());put(len(groups))
 texture_index=0
 for tri,img,col in groups:
  tri=reverse[tri].astype('<i4');put(tri.size);f.write(tri.tobytes())
  f.write(struct.pack('<fff',*col));put(texture_index if img else -1);put(len(img));f.write(img)
  if img: texture_index+=1
 print('model',len(v),len(groups),hi-lo,flush=True)

def object_chunks(objects,crop=False):
 chunks=[]
 for o in objects:
  m=o.data;m.calc_loop_triangles();vi=np.empty(len(m.loops),'i');m.loops.foreach_get('vertex_index',vi)
  v=np.empty((len(m.vertices),3),'f');m.vertices.foreach_get('co',v.ravel())
  mat=np.array(o.matrix_world,dtype='f');v=v@mat[:3,:3].T+mat[:3,3]
  norm=np.empty((len(m.loops),3),'f');m.corner_normals.foreach_get('vector',norm.ravel());norm=norm@np.linalg.inv(mat[:3,:3]);norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
  uv=np.zeros((len(vi),2),'f')
  if m.uv_layers.active:m.uv_layers.active.data.foreach_get('uv',uv.ravel())
  tri=np.empty((len(m.loop_triangles),3),'i');m.loop_triangles.foreach_get('loops',tri.ravel())
  mids=np.empty(len(tri),'i');m.loop_triangles.foreach_get('material_index',mids)
  if crop:
   center=(v.min(0)+v.max(0))*.5
   points=v[vi[tri]].mean(1); keep=np.linalg.norm(points[:,:2]-center[:2],axis=1)<1.5
   tri=tri[keep];mids=mids[keep]
  v=v[:,[0,2,1]];v[:,0]*=-1;v[:,2]*=-1
  norm=norm[:,[0,2,1]];norm[:,0]*=-1;norm[:,2]*=-1
  combined=np.column_stack((v[vi],norm,uv))
  for idx in np.unique(mids):
   material=m.materials[idx] if idx<len(m.materials) else None
   img=None
   if material and material.use_nodes:
    nodes=material.node_tree.nodes
    bsdf=next((n for n in nodes if n.type=='BSDF_PRINCIPLED'),None)
    if bsdf and bsdf.inputs['Base Color'].is_linked:
     node=bsdf.inputs['Base Color'].links[0].from_node
     if node.type=='TEX_IMAGE':img=node.image
   # Never use arbitrary images here: normal and metallic/roughness maps
   # are data, not base color, and render purple when shown as albedo.
   col=(1,1,1) if img else tuple(bsdf.inputs['Base Color'].default_value)[:3] if material and material.use_nodes and bsdf else tuple(material.diffuse_color)[:3] if material else (.5,.4,.3)
   selected=tri[mids==idx,::-1]
   if len(selected):
    used,remap=np.unique(selected,return_inverse=True)
    chunks.append((combined[used],remap.reshape(-1,3),image_png(img),col))
 return chunks

with tempfile.TemporaryDirectory(dir=base) as td:
 temp=Path(td)
 with (base/'YardAdditions.bin').open('wb') as f:
  f.write(b'YARD134!')
  # Collada geometry is authored as five independently textured pieces with
  # common one-index attribute streams. Apply nested node matrices explicitly.
  with zipfile.ZipFile(downloads/'medieval-house.zip') as z:
   with zipfile.ZipFile(io.BytesIO(z.read('source/model.zip'))) as q:
    root=ET.fromstring(q.read('model/model.dae'));ns={'d':'http://www.collada.org/2005/11/COLLADASchema'}
    geometries={g.attrib['id']:g for g in root.findall('.//d:geometry',ns)};chunks=[]
    def visit(node,parent):
     local=node.find('d:matrix',ns); matrix=parent@(np.fromstring(local.text,sep=' ').reshape(4,4) if local is not None else np.eye(4))
     instance=node.find('d:instance_geometry',ns)
     if instance is not None:
      g=geometries[instance.attrib['url'][1:]]; mesh=g.find('d:mesh',ns);gid=g.attrib['id']
      def arr(s,n):return np.fromstring(mesh.find("d:source[@id='%s-%s']/d:float_array"%(gid,s),ns).text,sep=' ',dtype='f').reshape(-1,n)
      pos=arr('positions',3);norm=arr('normals',3);uv=arr('tex0',2)
      pos=pos@matrix[:3,:3].T+matrix[:3,3];norm=norm@np.linalg.inv(matrix[:3,:3]);norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
      # Collada source is Y-up: convert handedness for Unity.
      pos[:,2]*=-1;norm[:,2]*=-1
      poly=mesh.find('d:polylist',ns); inputs=poly.findall('d:input',ns);stride=max(int(i.attrib['offset']) for i in inputs)+1
      assert stride==1
      counts=np.fromstring(poly.find('d:vcount',ns).text,sep=' ',dtype='i');ix=np.fromstring(poly.find('d:p',ns).text,sep=' ',dtype='i')
      tris=[];at=0
      for count in counts:
       face=ix[at:at+count];at+=count
       for j in range(1,count-1):tris.append((face[0],face[j+1],face[j]))
      name=instance.find('.//d:instance_material',ns).attrib['target'][1:]
      path=temp/(name+'.jpg');path.write_bytes(q.read('model/textures/'+name+'_albedo.jpg'))
      image=bpy.data.images.load(str(path),check_existing=False)
      chunks.append((np.column_stack((pos,norm,uv)),np.array(tris,dtype='i'),image_png(image),(1,1,1)))
     for child in node.findall('d:node',ns):visit(child,matrix)
    for n in root.findall('.//d:visual_scene/d:node',ns):visit(n,np.eye(4))
    write_model(f,chunks)
  with zipfile.ZipFile(downloads/'blacksmith-forge.zip') as z:
   rar=temp/'forge.rar';rar.write_bytes(z.read(next(n for n in z.namelist() if n.endswith('.rar'))))
  subprocess.run([r'C:\Program Files\7-Zip\7z.exe','e','-y','-o'+str(temp),str(rar),'*.glb'],check=True,stdout=subprocess.DEVNULL)
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(next(temp.glob('*.glb'))))
  write_model(f,object_chunks([o for o in bpy.context.scene.objects if o.type=='MESH']))
  with zipfile.ZipFile(downloads/'natural-campfire-in-grass.zip') as z:
   with zipfile.ZipFile(io.BytesIO(z.read('source/grass-campfire.zip'))) as q:
    for name in q.namelist():
     if name.lower().endswith(('.fbx','.jpg')) and 'normal' not in name.lower(): (temp/Path(name).name).write_bytes(q.read(name))
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.wm.fbx_import(filepath=str(temp/'grass-campfire.fbx'))
  write_model(f,object_chunks([o for o in bpy.context.scene.objects if o.type=='MESH'],crop=True))
  f.write(b'END')
