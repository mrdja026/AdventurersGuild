"""G126–127. Bake the two private Blender fittings into a local Unity test kit."""
from pathlib import Path
import struct
import bpy
import numpy as np
from mathutils import Matrix

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
dest = yard/'Runtime'
dest.mkdir(exist_ok=True)
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Wizbang/Shot.blend'
# Blender -Y forward to Unity +Z forward. Mirror X and reverse winding.
axes = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
joints = ['pelvis','chest','head']+[k+'_'+side for side in 'lr' for k in
                                    ('upperarm','lowerarm','hand','thigh','calf','foot')]

def put(*values):
    stream.write(struct.pack('<'+'i'*len(values),*values))

def floats(values):
    stream.write(np.array(values,'<f4').tobytes())

def skin(o,rig,lookup):
    ids = {}
    for group in o.vertex_groups:
        bone = rig.data.bones.get(group.name)
        while bone and bone.name not in lookup:
            bone = bone.parent
        if bone:
            ids[group.index] = lookup[bone.name]
    table = np.zeros((len(o.data.vertices),len(joints)),dtype='f')
    for v in o.data.vertices:
        for link in v.groups:
            if link.group in ids:
                table[v.index,ids[link.group]] += link.weight
    order = np.argsort(-table,axis=1)[:,:4]
    weights = np.take_along_axis(table,order,axis=1)
    assert weights.sum(axis=1).min()>.1,o.name
    return order,weights/weights.sum(axis=1,keepdims=True)

def vector_data(mesh,world):
    n = len(mesh.loops)
    vi = np.empty(n,'i')
    mesh.loops.foreach_get('vertex_index',vi)
    pos = np.empty((len(mesh.vertices),3),'f')
    mesh.vertices.foreach_get('co',pos.ravel())
    normal = np.empty((n,3),'f')
    mesh.corner_normals.foreach_get('vector',normal.ravel())
    uv = np.zeros((n,2),'f')
    if mesh.uv_layers.active:
        mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
    mat = np.array(world,dtype='f')
    pos = pos@mat[:3,:3].T+mat[:3,3]
    normal = normal@np.linalg.inv(mat[:3,:3])
    normal /= np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-8)
    rows = np.column_stack((vi,uv,normal.round(4)))
    _,first,index = np.unique(rows,axis=0,return_index=True,return_inverse=True)
    return vi[first],np.column_stack((pos[vi[first]],normal[first],uv[first])),index.ravel()

def geometry(objects,rig=None):
    verts,weights,indices=[],[],[]
    parts = {}
    if rig:
        lookup = {k:i for i,k in enumerate(joints)}
        if 'spine_04' in rig.data.bones:
            lookup.update(spine_01=0,spine_02=0,spine_03=1,spine_04=1,spine_05=1,neck_01=2,neck_02=2)
            chest = 'spine_04'
        else:
            lookup['spine'] = 1
            chest = 'chest'
        floats([axes@(rig.data.bones[chest if k=='chest' else k].head_local*rig.scale.x) for k in joints])
    for o in objects:
        if rig:
            mesh = o.data
            world = axes@rig.matrix_world.inverted()@o.matrix_world
            world = Matrix.Scale(rig.scale.x,4)@world
        else:
            # Bow space +X is the string side, Z is the long axis.
            mesh = o.data
            world = Matrix(((0,1,0,0),(0,0,1,0),(-1,0,0,0),(0,0,0,1)))@o.matrix_world
        ids,data,lookup_index = vector_data(mesh,world)
        if rig:
            bone,w = skin(o,rig,lookup)
            indices.append(bone[ids])
            weights.append(w[ids])
        triangles = np.empty((len(mesh.loop_triangles),3),'i')
        mesh.loop_triangles.foreach_get('loops',triangles.ravel())
        materials = np.empty(len(triangles),'i')
        mesh.loop_triangles.foreach_get('material_index',materials)
        start = sum(len(v) for v in verts)
        for i in np.unique(materials):
            faces = lookup_index[triangles[materials==i,::-1]]+start
            parts.setdefault(mesh.materials[i],[]).append(faces)
        verts.append(data)
    data = np.concatenate(verts)
    put(len(data))
    floats(data)
    if rig:
        stream.write(np.concatenate(indices).astype('u1').tobytes())
        floats(np.concatenate(weights))
    put(len(parts))
    print('Export',len(data),len(parts),data[:,:3].min(0),data[:,:3].max(0),flush=True)
    for m,faces in parts.items():
        tri = np.concatenate(faces)
        put(tri.size)
        stream.write(tri.astype('<i4').tobytes())
        surf = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        base = surf.inputs['Base Color']
        image = base.links[0].from_node.image if base.links and base.links[0].from_node.type=='TEX_IMAGE' else None
        color = list(base.default_value)[:3] if not image else [1,1,1]
        if m.name=='Yew | Heartwood':
            color = [.26,.082,.024]
        floats(color)
        key = image.name if image else ''
        if key and key not in maps:
            maps[key] = len(maps)
            img = image.copy()
            if max(img.size)>1024:
                ratio = 1024/max(img.size)
                img.scale(*(max(1,round(t*ratio)) for t in img.size))
            png = dest/'map.png'
            img.file_format='PNG'
            img.save(filepath=str(png))
            content = png.read_bytes()
            assert content.startswith(b'\x89PNG')
            put(maps[key],len(content))
            stream.write(content)
            bpy.data.images.remove(img)
        else:
            put(maps.get(key,-1),0)
        print(m.name,key,flush=True)

maps = {}
with (dest/'Ranger.bin').open('wb') as stream:
    stream.write(b'GUILDR01')
    s = bpy.context.scene
    s.frame_set(341)
    rig = s.objects['Wizbang | Rogue']
    geometry(sorted(rig.children,key=lambda o:o.name),rig)
    bow=s.objects['Wizbang | Bow rig']
    graph = bpy.context.evaluated_depsgraph_get()
    pieces=[]
    for suffix in ('Yew','Leather grip','Serving'):
        o = s.objects['Wizbang | '+suffix].evaluated_get(graph)
        piece = bpy.data.objects.new(suffix,bpy.data.meshes.new_from_object(o))
        piece.matrix_world = Matrix.Scale(.256,4)@bow.matrix_world.inverted()@o.matrix_world
        pieces.append(piece)
    geometry(pieces)
    bpy.ops.wm.open_mainfile(filepath=str(yard/'Forms/Kaede.blend'),use_scripts=False)
    s = bpy.context.scene
    geometry([s.objects['Kaede']],s.objects['Kaede | controls'])
    stream.write(b'END')

