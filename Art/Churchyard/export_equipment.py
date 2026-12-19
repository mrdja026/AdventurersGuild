"""Export private held gear for the local G129 player."""
from pathlib import Path
import struct
import bpy
import numpy as np
from mathutils import Matrix, Vector

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
dest = yard/'Runtime'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Retarget/Motion.blend'
axes = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
def put(f,*items):
    f.write(struct.pack('<'+'i'*len(items),*items))
def floats(f,items):
    f.write(np.asarray(items,dtype='<f4').tobytes())
def model(f,ob,align=None,align_to=Vector((0,1,0))):
    mesh=ob.data
    mesh.calc_loop_triangles()
    n=len(mesh.loops)
    vi=np.empty(n,'i')
    mesh.loops.foreach_get('vertex_index',vi)
    pos=np.empty((len(mesh.vertices),3),'f')
    mesh.vertices.foreach_get('co',pos.ravel())
    normal=np.empty((n,3),'f')
    mesh.corner_normals.foreach_get('vector',normal.ravel())
    uv=np.zeros((n,2),'f')
    if mesh.uv_layers.active: mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
    convert=axes@ob.matrix_world
    if align is not None:
        rotation=(axes.to_3x3()@align).rotation_difference(align_to)
        convert=rotation.to_matrix().to_4x4()@convert
    mat=np.asarray(convert,dtype='f')
    pos=pos@mat[:3,:3].T+mat[:3,3]
    normal=normal@np.linalg.inv(mat[:3,:3])
    normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-8)
    pos-= (pos.min(axis=0)+pos.max(axis=0))/2
    dims=pos.max(axis=0)-pos.min(axis=0)
    pos/=max(dims)
    _,first,index=np.unique(np.column_stack((vi,uv,normal.round(4))),axis=0,return_index=True,return_inverse=True)
    vertices=np.column_stack((pos[vi[first]],normal[first],uv[first]))
    tris=np.empty((len(mesh.loop_triangles),3),'i')
    mesh.loop_triangles.foreach_get('loops',tris.ravel())
    slots=np.empty(len(tris),'i')
    mesh.loop_triangles.foreach_get('material_index',slots)
    put(f,len(vertices))
    floats(f,vertices)
    groups=np.unique(slots)
    put(f,len(groups))
    maps={}
    for slot in groups:
        faces=index[tris[slots==slot,::-1]]
        put(f,faces.size)
        f.write(faces.astype('<i4').tobytes())
        mat=mesh.materials[slot]
        surf=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        base=surf.inputs['Base Color']
        node=base.links[0].from_node if base.links else None
        image=node.image if node and node.type=='TEX_IMAGE' else None
        if image is None and node:
            # Arcanexus mixes its base map with ambient occlusion.
            image=next((n.image for n in mat.node_tree.nodes
                        if n.type=='TEX_IMAGE' and n.image and 'BaseColor' in n.image.name),None)
        floats(f,[1,1,1] if image else tuple(mat.diffuse_color)[:3])
        key=image.name if image else ''
        if key and key not in maps:
            maps[key]=len(maps)
            copy=image.copy()
            if max(copy.size)>1024:
                factor=1024/max(copy.size)
                copy.scale(*(max(1,round(x*factor)) for x in copy.size))
            path=dest/'Gear-map.png'
            copy.file_format='PNG'
            copy.save(filepath=str(path))
            data=path.read_bytes()
            assert data.startswith(b'\x89PNG')
            put(f,maps[key],len(data))
            f.write(data)
            bpy.data.images.remove(copy)
        else: put(f,maps.get(key,-1),0)
    print('Gear',ob.name,'dimensions',dims,'verts',len(vertices),'slots',len(groups),flush=True)

for name in ('Viking | motion','Rogue | motion'):
    rig=bpy.data.objects[name]
    rig.animation_data_clear()
    rig.data.pose_position='REST'
bpy.context.scene.frame_set(1)
bpy.context.view_layer.update()
with (dest/'Gear.bin').open('wb') as f:
    f.write(b'GEAR129!')
    for name in ('axe_lp','shield_geo','knife_geo'):
        model(f,bpy.data.objects[name])
    bpy.ops.wm.open_mainfile(filepath=str(yard/'Gnasher/Ward.blend'),use_scripts=False)
    bpy.context.scene.frame_set(876)
    model(f,bpy.data.objects['Ward | Arcanexus'])
    bpy.ops.wm.open_mainfile(filepath=str(dest/'SwordCut.blend'),use_scripts=False)
    blade=bpy.data.objects['Milos | detached blade sample']
    base=Vector((-.48,-.02,1.10))
    direction=(Vector((-.679,-.32,1.23))-base).normalized()
    def colored(name,color,metal):
        mat=bpy.data.materials.new(name)
        mat.diffuse_color=(*color,1)
        p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        p.inputs['Base Color'].default_value=(*color,1)
        p.inputs['Metallic'].default_value=metal
        return mat
    steel=colored('Sword | steel',(.3,.32,.35),.8)
    leather=colored('Sword | leather',(.09,.03,.012),.05)
    def rod(label,start,end,r,mat):
        d=end-start
        bpy.ops.mesh.primitive_cylinder_add(vertices=20,radius=r,depth=d.length,location=(start+end)/2)
        o=bpy.context.object
        o.name=label
        o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
        o.data.materials.append(mat)
        return o
    side=direction.cross(Vector((0,0,1))).normalized()
    pieces=[rod('Grip',base-direction*.18,base,.021,leather),
            rod('Guard',base-side*.105,base+side*.105,.012,steel),
            rod('Pommel',base-direction*.20,base-direction*.175,.027,steel)]
    bpy.ops.object.select_all(action='DESELECT')
    blade.select_set(True)
    for o in pieces: o.select_set(True)
    bpy.context.view_layer.objects.active=blade
    bpy.ops.object.join()
    model(f,blade,direction)
    bpy.ops.wm.open_mainfile(filepath=str(yard/'Wizbang/Shot.blend'),use_scripts=False)
    bpy.context.scene.frame_set(361)
    arrow=bpy.data.objects['Arrow | Broadhead']
    model(f,arrow,arrow.matrix_world.to_3x3()@Vector((0,0,1)))
    bpy.ops.wm.open_mainfile(filepath=str(yard/'Cast/Party.blend'),use_scripts=False)
    parent=bpy.data.objects['Pocket grimoire']
    copies=[]
    for ob in parent.children_recursive:
        if ob.type not in ('MESH','CURVE'): continue
        graph=bpy.context.evaluated_depsgraph_get()
        mesh=bpy.data.meshes.new_from_object(ob.evaluated_get(graph))
        copy=bpy.data.objects.new(ob.name+' | gear',mesh)
        bpy.context.scene.collection.objects.link(copy)
        copy.matrix_world=ob.matrix_world.copy()
        copies.append(copy)
    bpy.ops.object.select_all(action='DESELECT')
    for o in copies: o.select_set(True)
    bpy.context.view_layer.objects.active=copies[0]
    bpy.ops.object.join()
    book=copies[0]
    world=[book.matrix_world@v.co for v in book.data.vertices]
    dims=[max(p[i] for p in world)-min(p[i] for p in world) for i in range(3)]
    thin=min(range(3),key=lambda i:dims[i])
    normal=Vector((int(thin==0),int(thin==1),int(thin==2)))
    model(f,book,normal,Vector((0,0,1)))
    f.write(b'END')
