"""Export the supplied training props to a local, ignored player kit."""
import zipfile,tempfile,struct
from pathlib import Path
import bpy,numpy as np
from mathutils import Matrix,Vector
yard=Path(__file__).resolve().parents[2]/'Unity/Logs/EnvironmentIntake/Yard'
yard.mkdir(parents=True,exist_ok=True)
archive=Path.home()/'Downloads/medieval-training-grounds-game-environment.zip'
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
with tempfile.TemporaryDirectory(dir=yard) as td:
 with zipfile.ZipFile(archive) as z:
  fbx=Path(td)/'yard.fbx';fbx.write_bytes(z.read('source/final.fbx'))
  bpy.ops.wm.fbx_import(filepath=str(fbx))
  scene=bpy.context.scene
  def descendants(name):
   p=scene.objects[name]
   return [o for o in p.children_recursive if o.type=='MESH']
  groups=[descendants('Dummy'),descendants('ArcheryTarget.001'),[scene.objects['Palisade2']],[scene.objects['Barrel_low']]]
  mats=['Dummy_Dummy_BaseColor.png','ArcheryTarget_ArcheryTarget_BaseColor.png','Palisade_Palisade_BaseColor.png','barrel_Barrel_BaseColor.png']
  with (yard/'Yard.bin').open('wb') as f:
   f.write(b'YARD132!')
   def put(x): f.write(struct.pack('<i',x))
   for objects,img in zip(groups,mats):
    verts=[]; tris=[]
    for o in objects:
     mesh=o.data;mesh.calc_loop_triangles()
     vi=np.empty(len(mesh.loops),'i');mesh.loops.foreach_get('vertex_index',vi)
     v=np.empty((len(mesh.vertices),3),'f');mesh.vertices.foreach_get('co',v.ravel())
     mat=np.array(o.matrix_world,dtype='f'); v=v@mat[:3,:3].T+mat[:3,3];v=v[:,[0,2,1]];v[:,0]*=-1;v[:,2]*=-1
     normals=np.empty((len(mesh.loops),3),'f');mesh.corner_normals.foreach_get('vector',normals.ravel());normals=normals@np.linalg.inv(mat[:3,:3]);normals=normals[:,[0,2,1]];normals[:,0]*=-1;normals[:,2]*=-1
     normals/=np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-8)
     uv=np.zeros((len(vi),2),'f')
     if mesh.uv_layers.active:mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
     triangles=np.empty((len(mesh.loop_triangles),3),'i');mesh.loop_triangles.foreach_get('loops',triangles.ravel())
     tris.append(triangles[:,::-1]+sum(len(x) for x in verts))
     verts.append(np.column_stack((v[vi],normals,uv)))
    v=np.concatenate(verts);tri=np.concatenate(tris)
    lo=v[:,:3].min(0);hi=v[:,:3].max(0); v[:,:3]-=(lo+hi)*.5
    v[:,:3]/=max(hi-lo)
    assert len(v)<250000 and len(tri)*3<2000000
    put(len(v));f.write(v.astype('<f4').tobytes());put(1);put(tri.size);f.write(tri.astype('<i4').tobytes())
    f.write(struct.pack('<fff',1,1,1))
    image=z.read('textures/'+img);put(0);put(len(image));f.write(image)
    print(img,len(v),len(tri),hi-lo,flush=True)
   bpy.ops.wm.open_mainfile(filepath=str(Path('Art/Riverside/Riverside.blend').resolve()),use_scripts=False)
   for label in ('Lodge','Oak'):
    if label=='Lodge':
     objects=[o for o in bpy.data.collections['The Crossed Keys | guild lodge'].objects if o.type=='MESH']
    else:
     original=bpy.data.objects[label]
     copy=original.copy()
     copy.data=original.data.copy()
     bpy.context.collection.objects.link(copy)
     objects=[copy]
    vertices=[];groups={};colors={}
    for o in objects:
     mesh=o.data;mesh.calc_loop_triangles()
     vi=np.empty(len(mesh.loops),'i');mesh.loops.foreach_get('vertex_index',vi)
     v=np.empty((len(mesh.vertices),3),'f');mesh.vertices.foreach_get('co',v.ravel())
     mat=np.array(o.matrix_world,dtype='f');v=v@mat[:3,:3].T+mat[:3,3];v=v[:,[0,2,1]];v[:,0]*=-1;v[:,2]*=-1
     norms=np.empty((len(mesh.loops),3),'f');mesh.corner_normals.foreach_get('vector',norms.ravel())
     norms=norms@np.linalg.inv(mat[:3,:3]);norms=norms[:,[0,2,1]];norms[:,0]*=-1;norms[:,2]*=-1
     norms/=np.maximum(np.linalg.norm(norms,axis=1,keepdims=True),1e-8)
     uv=np.zeros((len(vi),2),'f')
     if mesh.uv_layers.active:mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
     tri=np.empty((len(mesh.loop_triangles),3),'i');mesh.loop_triangles.foreach_get('loops',tri.ravel())
     indexes=np.empty(len(tri),'i');mesh.loop_triangles.foreach_get('material_index',indexes)
     base=sum(len(x) for x in vertices)
     for i in np.unique(indexes):
      material=mesh.materials[i] if i<len(mesh.materials) else None
      col=tuple(material.diffuse_color)[:3] if material else (.25,.2,.15)
      key=tuple(round(x*5)/5 for x in col)
      groups.setdefault(key,[]).append(tri[indexes==i,::-1]+base)
      colors[key]=col
     vertices.append(np.column_stack((v[vi],norms,uv)))
    v=np.concatenate(vertices)
    # Collapse exact duplicates, preserving material indices on triangle groups.
    v,reverse=np.unique(v.round(5),axis=0,return_inverse=True)
    for key,arrays in groups.items():
     groups[key]=[reverse[t] for t in arrays]
    print('Riverside',len(v),'materials',len(groups),flush=True)
    assert len(v)<250000 and len(groups)<=32
    lo=v[:,:3].min(0);hi=v[:,:3].max(0);v[:,:3]-=(lo+hi)*.5;v[:,:3]/=max(hi-lo)
    put(len(v));f.write(v.astype('<f4').tobytes());put(len(groups))
    for key in groups:
     t=np.concatenate(groups[key]);put(t.size);f.write(t.astype('<i4').tobytes())
     f.write(struct.pack('<fff',*colors[key]));put(-1);put(0)
   f.write(b'END')
