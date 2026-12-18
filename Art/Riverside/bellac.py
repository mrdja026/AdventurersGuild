"""Local noncommercial variant only. Supply the owner's source/model.zip."""
import bpy, sys, zipfile, tempfile, shutil
from mathutils import Matrix, Vector
from pathlib import Path
root=Path(__file__).resolve().parents[2]
folder=root/'Unity/Logs/Riverside'
source=Path(bpy.data.filepath).resolve()
assert bpy.app.background and source in (folder/'preview.blend',root/'Art/Riverside/Riverside.blend')
target=folder/('Bellac-test.blend' if source.stem=='preview' else 'Riverside-Bellac.blend')
if target.exists() and source.stem!='preview':raise FileExistsError(target)
archive=Path(sys.argv[sys.argv.index('--')+1])
credit="""Maisons médiévales, Bellac (87) by Archéomatique
https://sketchfab.com/3d-models/maisons-medievales-bellac-87-d7ef3849a5a94e2aaa22d28c9cd96844
CC BY-NC 4.0   https://creativecommons.org/licenses/by-nc/4.0/
Noncommercial study only. Reoriented, scaled, placed, shaded and relit in Blender.
The scan and texture are excluded from the game and reusable Riverside master.
"""
s=bpy.context.scene
s.name='Riverside | Bellac study (NC)'
s['Credits']=credit
t=bpy.data.texts.new('READ ME | Bellac credits');t.write(credit);t.use_fake_user=True
col=bpy.data.collections.new('Bellac | Archéomatique | CC BY-NC')
s.collection.children.link(col)
bpy.context.view_layer.active_layer_collection=bpy.context.view_layer.layer_collection.children[col.name]
before=set(s.objects)
with tempfile.TemporaryDirectory(dir=folder) as temp, zipfile.ZipFile(archive) as z:
    for name in ['model.obj','model.mtl','model.jpg']:
        assert z.getinfo(name).file_size<50000000
        with z.open(name) as src, open(Path(temp)/name,'wb') as dest:
            shutil.copyfileobj(src,dest)
    bpy.ops.wm.obj_import(filepath=str(Path(temp)/'model.obj'),forward_axis='Y',up_axis='Z')
    home,=set(s.objects)-before
    print('Survey triangles',len(home.data.polygons));assert 499000<len(home.data.polygons)<=499999
    home.name='Bellac | Archéomatique | CC BY-NC'
    home['Attribution']=credit
    home.data.name='Half-timbered houses'
    # Two perpendicular facade normals define the vertical of the survey.
    a=Vector((-.87778,.45566,-.14792))
    b=Vector((.46251,.86829,-.17934))
    up=a.cross(b).normalized();front=(a+b).normalized()
    orient=Matrix((up.cross(front),-front,up)).to_4x4()
    home.matrix_world=Matrix.Translation((11.82,15.38,3.52)) @ Matrix.Rotation(-.98,4,'Z') @ orient @ Matrix.Scale(.16,4)
    mat=home.active_material
    mat.name='Bellac | textured survey'
    tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
    tex.image.pack()
    tex.image.filepath='//model.jpg'
    mat.diffuse_color=(.53,.37,.22,1)
    bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    tint=mat.node_tree.nodes.new('ShaderNodeMixRGB')
    tint.blend_type='MULTIPLY'
    tint.inputs[0].default_value=1
    tint.inputs[2].default_value=(.61,.55,.47,1)
    mat.node_tree.links.new(tex.outputs[0],tint.inputs[1])
    mat.node_tree.links.new(tint.outputs[0],bs.inputs[0])
    bs.inputs['Roughness'].default_value=.93
    bs.inputs['Specular IOR Level'].default_value=.16
    assert tex.image.packed_file and bs.inputs[0].is_linked
for tree in list(bpy.data.collections['Woodland | alder reach'].objects):
    x,y,_=tree.location
    if 6.5<x<16 and 7<y<12:
        bpy.data.objects.remove(tree,do_unlink=True)
s.camera=s.objects['Crossing']
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.camera=s.camera
s.render.filepath='//Bellac-'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(target),compress=True)
