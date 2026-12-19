"""Export the four fitted guild figures to private G128 runtime kits."""
from pathlib import Path
import struct
import bpy
import numpy as np
import bmesh
import sys
from mathutils import Matrix, Vector

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
dest = yard/'Runtime'
if '--riverside' in sys.argv:
    dest = yard/'Runtime'/'Riverside'
    dest.mkdir(exist_ok=True)
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Cast/Party.blend'
axes = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
jointnames=['hips','chest','head']+[k+'.'+side for side in 'LR' for k in ('upper','fore','hand','thigh','shin','boot')]
assert len(jointnames)==15

def vectors(mesh, matrix):
    n=len(mesh.loops)
    vi=np.empty(n,'i')
    mesh.loops.foreach_get('vertex_index',vi)
    vertices=np.empty((len(mesh.vertices),3),'f')
    mesh.vertices.foreach_get('co',vertices.ravel())
    normals=np.empty((n,3),'f')
    mesh.corner_normals.foreach_get('vector',normals.ravel())
    uv=np.zeros((n,2),'f')
    if mesh.uv_layers.active:
        mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
    m=np.array(matrix,dtype='f')
    vertices=vertices@m[:3,:3].T+m[:3,3]
    normals=normals@np.linalg.inv(m[:3,:3])
    normals/=np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-8)
    _,first,index=np.unique(np.column_stack((vi,uv,normals.round(4))),axis=0,return_index=True,return_inverse=True)
    return vi[first],np.column_stack((vertices[vi[first]],normals[first],uv[first])),index

def weights(o,rig,ancestor):
    table=np.zeros((len(o.data.vertices),15),'f')
    for v in o.data.vertices:
        for link in v.groups:
            name=o.vertex_groups[link.group].name
            bone=rig.data.bones.get(name)
            while bone and bone.name not in jointnames:
                bone=bone.parent
            if bone:
                table[v.index,jointnames.index(bone.name)] += link.weight
    missing=table.sum(axis=1)<.001
    table[missing,ancestor]=1
    order=np.argsort(-table,axis=1)[:,:4]
    weight=np.take_along_axis(table,order,axis=1)
    return order,weight/weight.sum(axis=1,keepdims=True)

def ancestor_joint(o,rig):
    while o and o!=rig:
        if o.parent==rig and o.parent_type=='BONE':
            b=rig.data.bones.get(o.parent_bone)
            while b and b.name not in jointnames:
                b=b.parent
            if b: return jointnames.index(b.name)
        o=o.parent
    return 0

def material_info(mat):
    if not mat or not mat.use_nodes:
        return (.35,.32,.28),''
    shader=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    if not shader: return (.35,.32,.28),''
    color=shader.inputs['Base Color']
    image=color.links[0].from_node.image if color.links and color.links[0].from_node.type=='TEX_IMAGE' else None
    if image:
        return (1,1,1),image.name
    if color.links:
        # Procedural materials supply a representative viewport tint. The
        # unconnected shader default is often white and loses cloth colors.
        return tuple(mat.diffuse_color)[:3],''
    return tuple(color.default_value)[:3],''

def export(name):
    rig=bpy.context.scene.objects[name+' | controls']
    rig.data.pose_position='REST'
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()
    offset=rig.data.bones['hips'].head_local.copy()
    offset.z=0
    space=axes@Matrix.Translation(-offset)@rig.matrix_world.inverted()
    objects=[]
    for obj in list(rig.children_recursive):
        if name=='Mira' and obj.type=='CURVE' and not obj.hide_render and obj.name.startswith(('Lock','Hat | Couched braid')):
            # Hair locks and hat trim are bevelled curves parented to the
            # head. Convert evaluated geometry on a copy and retain the same
            # head attachment for the runtime skin.
            deps=bpy.context.evaluated_depsgraph_get()
            evaluated=obj.evaluated_get(deps)
            mesh=bpy.data.meshes.new_from_object(evaluated)
            copy=bpy.data.objects.new(obj.name+' | runtime',mesh)
            bpy.context.collection.objects.link(copy)
            copy.parent=rig
            copy.parent_type='BONE'
            copy.parent_bone='head'
            copy.matrix_world=obj.matrix_world.copy()
            bpy.context.view_layer.update()
            obj=copy
        if obj.type!='MESH' or obj.hide_render or obj.name.startswith(('Staff','Ward')):
            continue
        # The original scans are too dense for the game. Simplify a copy,
        # retaining vertex groups for deformation.
        if len(obj.data.vertices)>100000:
            copy=obj.copy()
            copy.data=obj.data.copy()
            bpy.context.collection.objects.link(copy)
            for m in list(copy.modifiers):
                copy.modifiers.remove(m)
            if name=='Milos' and obj.name=='Milos':
                # The scan has a sword inside the right hand. Replace that
                # hand on a runtime copy with a mirrored copy of the open
                # left hand, aligned to the existing wrist bone. The source
                # mesh and armature remain untouched.
                graft=obj.copy()
                graft.data=obj.data.copy()
                bpy.context.collection.objects.link(graft)
                for m in list(graft.modifiers):
                    graft.modifiers.remove(m)
                bm=bmesh.new()
                bm.from_mesh(copy.data)
                deform=bm.verts.layers.deform.active
                index=copy.vertex_groups['hand.R'].index
                bmesh.ops.delete(bm,geom=[v for v in bm.verts if v[deform].get(index,0)>.36],context='VERTS')
                bm.to_mesh(copy.data)
                bm.free()
                copy.data.update()
                bm=bmesh.new()
                bm.from_mesh(graft.data)
                deform=bm.verts.layers.deform.active
                source=graft.vertex_groups['hand.L'].index
                target=graft.vertex_groups['hand.R'].index
                bmesh.ops.delete(bm,geom=[v for v in bm.verts if v[deform].get(source,0)<=.36],context='VERTS')
                left,right=rig.data.bones['hand.L'],rig.data.bones['hand.R']
                mirror=Matrix.Diagonal((-1,1,1))
                rotation=(mirror@(left.tail_local-left.head_local)).rotation_difference(
                    right.tail_local-right.head_local).to_matrix()
                for v in bm.verts:
                    v.co=right.head_local+rotation@(mirror@(v.co-left.head_local))
                    v[deform].clear()
                    v[deform][target]=1.
                bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
                bm.to_mesh(graft.data)
                bm.free()
                graft.data.update()
                objects.append(graft)
            bpy.context.view_layer.objects.active=copy
            copy.select_set(True)
            mod=copy.modifiers.new('Runtime detail','DECIMATE')
            mod.ratio=60000/len(copy.data.vertices)
            bpy.ops.object.modifier_apply(modifier=mod.name)
            copy.select_set(False)
            obj=copy
        objects.append(obj)
    assert objects,name
    allverts,allbones,allweights=[],[],[]
    buckets={}
    mats={}
    for obj in objects:
        mesh=obj.data
        mesh.calc_loop_triangles()
        vi,data,look=vectors(mesh,space@obj.matrix_world)
        bone,weight=weights(obj,rig,ancestor_joint(obj,rig))
        tri=np.empty((len(mesh.loop_triangles),3),'i')
        mesh.loop_triangles.foreach_get('loops',tri.ravel())
        mi=np.empty(len(tri),'i')
        mesh.loop_triangles.foreach_get('material_index',mi)
        start=sum(len(x) for x in allverts)
        for i in np.unique(mi):
            mat=mesh.materials[i] if len(mesh.materials)>i else None
            rgb,image=material_info(mat)
            # Consolidate solid materials into a compact palette.
            if name=='Mira' and obj.name.startswith('Glove •'):
                key=('glove',*rgb)
            else:
                key=('tex',image) if image else ('rgb',*tuple(round(c*4)/4 for c in rgb))
            buckets.setdefault(key,[]).append(look[tri[mi==i,::-1]]+start)
            mats[key]=(rgb,image)
        allverts.append(data)
        allbones.append(bone[vi])
        allweights.append(weight[vi])
    verts=np.concatenate(allverts)
    assert len(verts)<250000,(name,len(verts))
    assert len(buckets)<=32,(name,len(buckets),list(buckets))
    maps={}
    path=dest/(name+'.bin')
    with path.open('wb') as f:
        def put(*items):f.write(struct.pack('<'+'i'*len(items),*items))
        def floats(items):f.write(np.array(items,'<f4').tobytes())
        f.write(b'GUILD128')
        floats([axes@(rig.data.bones[n].head_local-offset) for n in jointnames])
        put(len(verts))
        floats(verts)
        f.write(np.concatenate(allbones).astype('u1').tobytes())
        floats(np.concatenate(allweights))
        put(len(buckets))
        for key,arrays in buckets.items():
            faces=np.concatenate(arrays)
            put(faces.size)
            f.write(faces.astype('<i4').tobytes())
            rgb,image=mats[key]
            floats(rgb)
            if image and image not in maps:
                maps[image]=len(maps)
                img=bpy.data.images[image].copy()
                if max(img.size)>1024:
                    factor=1024/max(img.size)
                    img.scale(*(max(1,round(v*factor)) for v in img.size))
                png=dest/(name+'_temporary.png')
                img.file_format='PNG'
                img.save(filepath=str(png))
                contents=png.read_bytes()
                assert contents.startswith(b'\x89PNG')
                put(maps[image],len(contents))
                f.write(contents)
                bpy.data.images.remove(img)
            else:
                put(maps.get(image,-1),0)
        f.write(b'END')
    print('EXPORTED',name,len(verts),len(buckets),path.stat().st_size,flush=True)

for name in (('Mira',) if '--riverside' in sys.argv else ('Milos',) if '--milos' in sys.argv else ('Milos','Iva','Vuk','Mira')):
    export(name)
