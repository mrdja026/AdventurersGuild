"""Export the Riverside ward staff and five-second practice loop in metres."""
import bpy
from pathlib import Path
from mathutils import Matrix
import struct
import numpy as np

here=Path(__file__).resolve().parent
assert bpy.app.background and Path(bpy.data.filepath).resolve()==here/'Riverside.blend'
out=here.parents[1]/'Unity/Logs/EnvironmentIntake/Yard/Practice.bin'
out.parent.mkdir(exist_ok=True,parents=True)
scene=bpy.context.scene
rig=scene.objects['Mira | controls']
names=['hips','chest','head']+[part+'.'+side for side in 'LR' for part in ('upper','fore','hand','thigh','shin','boot')]
axes=Matrix(((-1,0,0),(0,0,1),(0,-1,0)))
scene.frame_set(68)
ref=rig.pose.bones['staff'].matrix.copy()
graph=bpy.context.evaluated_depsgraph_get()
parts=[]
groups={}
count=0
for obj in bpy.data.collections['Warding implements'].objects:
    if obj.type!='MESH' or obj.hide_render:continue
    ob=obj.evaluated_get(graph)
    mesh=ob.data
    mesh.calc_loop_triangles()
    transform=np.array(axes.to_4x4()@Matrix.Translation(-ref.translation)@ob.matrix_world,dtype='f')
    pos=np.empty((len(mesh.vertices),3),'f')
    norm=np.empty_like(pos)
    mesh.vertices.foreach_get('co',pos.ravel())
    mesh.vertices.foreach_get('normal',norm.ravel())
    pos=pos@transform[:3,:3].T+transform[:3,3]
    norm=norm@np.linalg.inv(transform[:3,:3])
    norm/=np.maximum(1e-6,np.linalg.norm(norm,axis=1,keepdims=True))
    parts.append(np.column_stack((pos,norm,np.zeros((len(pos),2),'f'))))
    triangles=np.empty((len(mesh.loop_triangles),3),'i')
    mesh.loop_triangles.foreach_get('vertices',triangles.ravel())
    idx=np.empty(len(triangles),'i')
    mesh.loop_triangles.foreach_get('material_index',idx)
    for i in np.unique(idx):
        mat=mesh.materials[i]
        groups.setdefault(mat,[]).append(triangles[idx==i,::-1]+count)
    count+=len(pos)
assert 0<count<250000 and len(groups)<=32
with out.open('wb') as f:
    f.write(b'WARD138!')
    f.write(struct.pack('<i',count))
    f.write(np.concatenate(parts).astype('<f4').tobytes())
    f.write(struct.pack('<i',len(groups)))
    for mat,faces in groups.items():
        t=np.concatenate(faces)
        assert t.max()<count and t.min()>=0
        f.write(struct.pack('<i',t.size))
        f.write(t.astype('<i4').tobytes())
        f.write(struct.pack('<3fii',*mat.diffuse_color[:3],-1,0))
    for frame in range(1,122):
        scene.frame_set(frame)
        for name in names+['staff']:
            bone=rig.pose.bones[name]
            rest=ref if name=='staff' else bone.bone.matrix_local
            rotation=bone.matrix.to_3x3()@rest.to_3x3().inverted()
            q=(axes@rotation@axes.transposed()).to_quaternion().normalized()
            p=axes@bone.head
            assert abs(q.magnitude-1)<1e-5 and p.length<4
            f.write(struct.pack('<7f',*p,q.x,q.y,q.z,q.w))
    f.write(b'END')
print('Practice',count,len(groups),out)
