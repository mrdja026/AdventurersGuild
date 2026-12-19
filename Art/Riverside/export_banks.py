"""Extract the original Riverside shore, paving, meadow and instanced woodland."""
from pathlib import Path
import struct
import bpy
import numpy as np

root=Path(__file__).resolve().parents[2]
assert bpy.app.background and Path(bpy.data.filepath).resolve()==root/'Art/Riverside/Riverside.blend'
out=root/'Unity/Logs/EnvironmentIntake/Yard/Banks.bin'
out.parent.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene
scene.frame_set(68)
graph=bpy.context.evaluated_depsgraph_get()

def read(collection,field,dtype,width):
    data=np.empty((len(collection),width),dtype)
    collection.foreach_get(field,data.ravel())
    return data

def write_mesh(f,items,kind):
    o=items[0].evaluated_get(graph)
    mesh=o.data
    mesh.calc_loop_triangles()
    v=read(mesh.vertices,'co','f',3)
    n=read(mesh.vertices,'normal','f',3)
    t=read(mesh.loop_triangles,'vertices','i',3)
    m=read(mesh.loop_triangles,'material_index','i',1).ravel()
    colors=np.array([mat.diffuse_color[:3] for mat in mesh.materials])
    if kind==2:
        for i,mat in enumerate(mesh.materials):
            ramp=next(node for node in mat.node_tree.nodes if node.type=='VALTORGB').color_ramp
            colors[i]=ramp.evaluate(.52)[:3]
    tint=np.full((len(v),4),255,'u1')
    tint[t.ravel(),:3]=np.repeat(np.clip(colors[m]**.5*255,0,255).astype('u1'),3,axis=0)
    if kind==1:
        tint[:]=[98,0,255,255]
    if kind==0:
        moss=read(mesh.attributes['Moss'].data,'value','f',1).ravel()
        tint[:,0]=np.clip((1-moss)*255,0,255)
        tint[:,1:]=[150,0,255]
        # Blend into the flat playable courtyard along the northern edge.
        fade=np.clip((v[:,1]+2.5)/1.85,0,1)
        v[:,2]*=fade
        v[:,2]-=(1-fade)*.006
    if kind!=4:
        keep=v[t,1].max(axis=1)> (-2.85 if kind==0 else -3.08)
        t=t[keep]
        used,indices=np.unique(t.ravel(),return_inverse=True)
        v,n,tint,t=v[used],n[used],tint[used],indices.reshape(-1,3)
    data=np.empty(len(v),[('p','<f4',3),('n','<f4',3),('c','u1',4)])
    data['p']=v[:,[0,2,1]]*[-1,1,-1]
    data['n']=n[:,[0,2,1]]*[-1,1,-1]
    data['c']=tint
    assert np.isfinite(v).all() and np.isfinite(n).all() and t.max()<len(v)
    print(o.name,len(v),len(t),len(items),flush=True)
    f.write(struct.pack('<4i',kind,len(v),t.size,len(items)))
    f.write(data.tobytes())
    f.write(t[:,::-1].astype('<i4').tobytes())
    for item in items:
        x,y,z=item.location
        a,b,c=item.scale
        assert abs(item.rotation_euler.x)+abs(item.rotation_euler.y)<.0001
        f.write(struct.pack('<7f',1.55-x,z,-10.66-y,-np.degrees(item.rotation_euler.z),a,c,b))

objects=[]
for ob in bpy.data.collections['Riverside | stone and water'].objects:
    objects.append(([ob],0 if ob.name.startswith('Banks') else 1 if ob.name.startswith('River') else 2))
for ob in bpy.data.collections['Meadows | wildflowers and rushes'].objects:
    objects.append(([ob],3))
trees={}
for ob in bpy.data.collections['Woodland | alder reach'].objects:
    x,y,z=ob.location
    if y<0 or y>21 or abs(x)>12:continue
    trees.setdefault(ob.data.name,[]).append(ob)
objects.extend((group,4) for group in trees.values())
with out.open('wb') as f:
    f.write(b'BANK138!')
    f.write(struct.pack('<i',len(objects)))
    for items,kind in objects:write_mesh(f,items,kind)
    f.write(b'END')
