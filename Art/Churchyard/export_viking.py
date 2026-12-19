"""Export the supplied Viking and wizard as separate local Unity test kits."""
from pathlib import Path
import bpy
import numpy as np
import struct
from mathutils import Matrix

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
dest = yard/'Runtime'
dest.mkdir(exist_ok=True)
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Retarget/Motion.blend'
axes = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
joints = ['pelvis','chest','head']+[k+'_'+side for side in 'lr'
          for k in ('upperarm','lowerarm','hand','thigh','calf','foot')]

def write_ints(stream,*values):
    stream.write(struct.pack('<'+'i'*len(values),*values))

def write_floats(stream,values):
    stream.write(np.asarray(values,dtype='<f4').tobytes())

def export(label,names):
    rig = bpy.data.objects[label+' | motion']
    wizard = label=='Wizard'
    actual = {'pelvis':'Hips','chest':'UpperChest','head':'Head'} if wizard else {
        'pelvis':'pelvis','chest':'spine_03','head':'head'}
    for side,prefix in [('l','Left'),('r','Right')]:
        for k,part in [('upperarm','UpperArm'),('lowerarm','LowerArm'),
                       ('hand','Hand'),('thigh','UpperLeg'),('calf','LowerLeg'),('foot','Foot')]:
            actual[k+'_'+side] = prefix+part if wizard else k+'_'+side
    lookup = {actual[name]:i for i,name in enumerate(joints)}
    if wizard:
        lookup.update(Spine=0,Chest=1,Neck=2)
        for side,prefix in [('l','Left'),('r','Right')]:
            for part, target in [('SkirtFront','thigh_'),('SkirtBack','thigh_'),
                                 ('SkirtFrontLower','calf_'),('SkirtBackLower','calf_')]:
                lookup[prefix+part]=joints.index(target+side)
    else:
        lookup.update(spine_01=0,spine_02=1,neck_01=2)
    assert all(actual[name] in rig.data.bones for name in joints)
    objects = [bpy.data.objects[name] for name in names]
    maps,parts,vertices,indices,weights = {},{},[],[],[]
    with (dest/(label+'.bin')).open('wb') as stream:
        stream.write(b'GUILD128')
        write_floats(stream,[axes@(rig.data.bones[actual[k]].head_local*rig.scale.x) for k in joints])
        for ob in objects:
            assert ob.type=='MESH' and ob.find_armature()==rig,ob.name
            mesh=ob.data
            group_map={}
            for group in ob.vertex_groups:
                bone=rig.data.bones.get(group.name)
                while bone and bone.name not in lookup:
                    bone=bone.parent
                if bone: group_map[group.index]=lookup[bone.name]
            table=np.zeros((len(mesh.vertices),len(joints)),dtype='f')
            for vertex in mesh.vertices:
                for entry in vertex.groups:
                    if entry.group in group_map:
                        table[vertex.index,group_map[entry.group]]+=entry.weight
            sums=table.sum(axis=1)
            if np.any(sums<1e-8):
                # Some imported FBXs contain unused unweighted vertices.
                table[sums<1e-8,0]=1
                print(ob.name,'unweighted vertices',int((sums<1e-8).sum()),flush=True)
            bone=np.argsort(-table,axis=1)[:,:4]
            weight=np.take_along_axis(table,bone,axis=1)
            weight/=weight.sum(axis=1,keepdims=True)
            n=len(mesh.loops)
            vi=np.empty(n,'i')
            mesh.loops.foreach_get('vertex_index',vi)
            pos=np.empty((len(mesh.vertices),3),'f')
            mesh.vertices.foreach_get('co',pos.ravel())
            normal=np.empty((n,3),'f')
            mesh.corner_normals.foreach_get('vector',normal.ravel())
            uv=np.zeros((n,2),'f')
            if mesh.uv_layers.active:
                mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
            world=np.array(Matrix.Scale(rig.scale.x,4)@axes@rig.matrix_world.inverted()@ob.matrix_world,dtype='f')
            pos=pos@world[:3,:3].T+world[:3,3]
            normal=normal@np.linalg.inv(world[:3,:3])
            normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-8)
            _,first,remap=np.unique(np.column_stack((vi,uv,normal.round(4))),axis=0,return_index=True,return_inverse=True)
            ids=vi[first]
            first_vertex=sum(len(v) for v in vertices)
            vertices.append(np.column_stack((pos[ids],normal[first],uv[first])))
            indices.append(bone[ids])
            weights.append(weight[ids])
            triangles=np.empty((len(mesh.loop_triangles),3),'i')
            mesh.loop_triangles.foreach_get('loops',triangles.ravel())
            slots=np.empty(len(triangles),'i')
            mesh.loop_triangles.foreach_get('material_index',slots)
            for slot in np.unique(slots):
                assert slot<len(mesh.materials) and mesh.materials[slot]
                parts.setdefault(mesh.materials[slot],[]).append(remap[triangles[slots==slot,::-1]]+first_vertex)
        data=np.concatenate(vertices)
        assert len(data)<=250000,(label,len(data))
        write_ints(stream,len(data))
        write_floats(stream,data)
        stream.write(np.concatenate(indices).astype('u1').tobytes())
        write_floats(stream,np.concatenate(weights))
        write_ints(stream,len(parts))
        for mat,face_groups in parts.items():
            faces=np.concatenate(face_groups)
            write_ints(stream,faces.size)
            stream.write(faces.astype('<i4').tobytes())
            surf=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
            base=surf.inputs['Base Color']
            image=base.links[0].from_node.image if base.links and base.links[0].from_node.type=='TEX_IMAGE' else None
            write_floats(stream,[1,1,1] if image else list(base.default_value)[:3])
            key=image.name if image else ''
            if key and key not in maps:
                maps[key]=len(maps)
                copied=image.copy()
                if max(copied.size)>1024:
                    ratio=1024/max(copied.size)
                    copied.scale(*(max(1,round(t*ratio)) for t in copied.size))
                path=dest/(label+'-map.png')
                copied.file_format='PNG'
                copied.save(filepath=str(path))
                blob=path.read_bytes()
                assert blob.startswith(b'\x89PNG')
                write_ints(stream,maps[key],len(blob))
                stream.write(blob)
                bpy.data.images.remove(copied)
            else:
                write_ints(stream,maps.get(key,-1),0)
        stream.write(b'END')
    print(label,'vertices',len(data),'materials',len(parts),'bounds',data[:,:3].min(0),data[:,:3].max(0),flush=True)
    print('Materials',[(m.name,i) for i,m in enumerate(parts)],flush=True)

scene=bpy.context.scene
scene.frame_set(1)
for ob in (bpy.data.objects['Viking | motion'],bpy.data.objects['Wizard | motion']):
    ob.data.pose_position='REST'
    ob.animation_data_clear()
bpy.context.view_layer.update()
viking = [o.name for o in bpy.data.collections['Viking'].all_objects
          if o.type=='MESH' and o.name not in ('axe_lp','shield_lp')]
export('Viking',sorted(viking))
export('Wizard',['wizard_outfit','wizard_head','wizard_beard'])
