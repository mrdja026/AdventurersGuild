"""Run in a fresh background Blender with the two downloaded archive paths after --."""
from pathlib import Path
import io, sys, zipfile, xml.etree.ElementTree as ET
import bpy
from mathutils import Vector, Matrix

here = Path(__file__).resolve().parent
out = here.parents[1] / "Unity/Assets/Guild/Resources/Courtyard"
out.mkdir(parents=True, exist_ok=True)
(out/'Props').mkdir(exist_ok=True)
source, collection = sys.argv[sys.argv.index('--') + 1:]
cache = here.parents[1] / 'Unity/Logs/Yard'
cache.mkdir(parents=True, exist_ok=True)
if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError('Start from a fresh headless Blender')
bpy.ops.wm.read_factory_settings(use_empty=True)
pack = zipfile.ZipFile(source)
fbx = cache / 'final.fbx'
fbx.write_bytes(pack.read("source/final.fbx"))
bpy.ops.import_scene.fbx(filepath=str(fbx), use_image_search=False)

def export(name, objects, pixels, suffix, height=0):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
        obj.data.transform(obj.matrix_world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)
    obj = objects[0]
    bpy.context.view_layer.objects.active = obj
    if len(objects)>1:
        bpy.ops.object.join()
    obj.name = name
    # Imported bound_box may still contain the original Maya coordinates.
    points = [v.co.copy() for v in obj.data.vertices]
    low = Vector(min(v[i] for v in points) for i in range(3))
    high = Vector(max(v[i] for v in points) for i in range(3))
    centre = (low + high)/2
    centre.z = low.z
    scale = height / (high.z-low.z) if height else 1
    obj.data.transform(Matrix.Scale(scale,4) @ Matrix.Translation(-centre))
    obj.data.materials.clear()
    mat = bpy.data.materials.new("Prop_"+name)
    obj.data.materials.append(mat)
    tex = out/'Props'/(name+suffix)
    tex.write_bytes(pixels)
    mat.use_nodes = True
    graph = mat.node_tree
    node = graph.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(tex))
    node.location = (-500,320)
    surface = next(n for n in graph.nodes if n.type == 'BSDF_PRINCIPLED')
    graph.links.new(node.outputs[0],surface.inputs[0])
    bpy.context.view_layer.update()
    assert abs(min(v.co.z for v in obj.data.vertices)) < .001, name
    print(name, [round(a,2) for a in obj.dimensions])
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True, bake_anim=False, path_mode='STRIP')
    obj.location.x = len(done)*3
    done.add(name)

done = set()
for name in ('Barrel','Dummy','ArcheryTarget','Palisade','Axe'):
    parts = [o for o in bpy.context.scene.objects if o.type=='MESH' and o.active_material.name=='M_'+name]
    path = next(n for n in pack.namelist() if n.lower().startswith('textures/'+name.lower()) and n.endswith('BaseColor.png'))
    export(name, parts, pack.read(path), '.png')
for obj in list(bpy.context.scene.objects):
    if obj.type!='MESH': bpy.data.objects.remove(obj,do_unlink=True)

# The second pack is an Assimp COLLADA export with identity node matrices,
# a single shared index stream per geometry and Y up.
archive = zipfile.ZipFile(io.BytesIO(zipfile.ZipFile(collection).read('source/model.zip')))
root = ET.fromstring(archive.read('model/model.dae'))
heights = dict(well=2.25, swordWall=1.65, spearRack=2.15, crate=.74, sheildWall=1.7, chest=.72)
for node in root.findall('.//{*}instance_geometry'):
    name = node.find('.//{*}instance_material').get('target')[1:-5]
    if name not in heights or name in done: continue
    key = node.get('url')[1:]
    mesh = root.find(f".//{{*}}geometry[@id='{key}']/{{*}}mesh")
    def stream(kind):
        return list(map(float,mesh.find(f"./{{*}}source[@id='{key}-{kind}']/{{*}}float_array").text.split()))
    coords, uvs = stream('positions'), stream('tex0')
    verts = [(x,-z,y) for x,y,z in zip(*[iter(coords)]*3)]
    faces, indices = [], iter(map(int,mesh.find('.//{*}p').text.split()))
    for count in map(int,mesh.find('.//{*}vcount').text.split()):
        faces.append(tuple(next(indices) for _ in range(count)))
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    uv = data.uv_layers.new()
    for loop in data.loops:
        i = 2*loop.vertex_index
        uv.data[loop.index].uv = uvs[i:i+2]
    obj = bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.update()
    export(name,[obj],archive.read(f'model/textures/{name}_SHDR_albedo.jpg'),'.jpg',heights[name])
assert len(done)==11
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.file.pack_all()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Yard.blend'),compress=True)
