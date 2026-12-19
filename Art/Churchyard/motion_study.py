"""Build the local side-by-side retarget study from private G118 models."""
import bpy
import sys
from pathlib import Path
from mathutils import Vector as V, Matrix
import numpy as np

here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0,str(here))
import retarget as rt

out = here.parents[1]/'Unity/Logs/Churchyard/Retarget'
files = out/'Inputs'
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Guild | Shared motion'


def fbx(path):
    before = set(scene.objects)
    bpy.ops.wm.fbx_import(filepath=str(path))
    added = set(scene.objects)-before
    rig, = [o for o in added if o.type=='ARMATURE']
    return rig,added


def action_for(rig,name,poses):
    action = bpy.data.actions.new(rig.name+' • '+name)
    slot = action.slots.new('OBJECT',rig.name)
    layer = action.layers.new(name)
    bag = layer.strips.new(type='KEYFRAME').channelbag(slot,ensure=True)
    def write(path,values):
        for i,val in enumerate(zip(*values)):
            curve = bag.fcurves.new(path,index=i)
            keys = curve.keyframe_points
            keys.add(len(val))
            keys.foreach_set('co',np.column_stack((np.arange(1,len(val)+1),val)).astype('f').ravel())
            for point in keys:
                point.interpolation = 'LINEAR'
            curve.update()
    for key in poses[0]:
        bone = rig.pose.bones[key]
        bone.rotation_mode = 'QUATERNION'
        rots = [frame[key][0] for frame in poses]
        for i in range(1,len(rots)):
            if rots[i-1].dot(rots[i])<0:
                rots[i].negate()
        write(bone.path_from_id('rotation_quaternion'),rots)
        if poses[0][key][1] is not None:
            write(bone.path_from_id('location'),[frame[key][1] for frame in poses])
    return action


def layout(rig,objects,name,x):
    rig.animation_data_clear()
    for b in rig.pose.bones:
        b.matrix_basis = Matrix.Identity(4)
    rig.name = name+' | motion'
    rig.hide_set(True)
    col = bpy.data.collections.new(name)
    scene.collection.children.link(col)
    for ob in objects:
        if ob.type=='MESH':
            ob.animation_data_clear()
            if ob.hide_render:
                ob.hide_set(True)
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        col.objects.link(ob)
    rig.location.x = x


def bake(rig,original=False):
    rest = rt.bind(rig)
    fix = rt.alignment(ref,rest)
    track = rig.animation_data_create().nla_tracks.new()
    track.name = 'Shared movements'
    start = 1
    for label,length in rt.CLIPS:
        poses = [rt.rebase(m,ref,rig,rest,fix,original) for m in moves[label]]
        # Leave each strip on its last visible sample. An overlapping
        # end key can otherwise mask frame one of the next action.
        if label=='Run':
            poses = poses*2
        action = action_for(rig,label,poses)
        strip = track.strips.new(label,start,action)
        strip.name = label
        strip.extrapolation = 'NOTHING'
        if original:
            scene.timeline_markers.new(label,frame=start)
        start += len(poses)
    scene.frame_end = start-1


viking,vik = fbx(files/'Viking.fbx')
ref = rt.bind(viking)
moves = {}
for (label,length),source in zip(rt.CLIPS,['walk','run','attack2','block']):
    clip,objects = fbx(files/f'Viking@{source}.fbx')
    moves[label] = rt.capture(clip,ref,length)
    for ob in objects:
        bpy.data.objects.remove(ob,do_unlink=True)
moves['Cast'] = rt.cast(ref,{k:Matrix.Identity(4) for k in ref})
rogue,rog = fbx(out.parent/'SourceModels/rogue_all.fbx')
bpy.context.view_layer.objects.active = rogue
bpy.ops.object.mode_set(mode='EDIT')
rt.repair_pivots(rogue.data.edit_bones)
bpy.ops.object.mode_set(mode='OBJECT')
with bpy.data.libraries.load(str(files/'wizard.blend')) as (src,dest):
    dest.objects = src.objects
wizard, = [ob for ob in dest.objects if ob.type=='ARMATURE']
wiz = list(dest.objects)
for ob in wiz:
    scene.collection.objects.link(ob)

scene.render.fps = 24
scene.render.fps_base = 1
layout(viking,vik,'Viking',-2.15)
layout(rogue,rog,'Rogue',0)
layout(wizard,wiz,'Wizard',2.15)
# The imported mantle's bottom edge follows the knees. Keep its panels
# together during a lunge by blending from hips to the middle spine.
mantle = scene.objects['mantle_geo']
for vert in mantle.data.vertices:
    z = (mantle.matrix_world@vert.co).z
    if z>1.34:
        continue
    t = min(1,max(0,(z-.84)/.5))
    for group in list(vert.groups):
        mantle.vertex_groups[group.group].remove([vert.index])
    mantle.vertex_groups['pelvis'].add([vert.index],1-t,'REPLACE')
    mantle.vertex_groups['spine_03'].add([vert.index],t,'REPLACE')

for r in [viking,rogue,wizard]:
    bake(r,r==viking)
    print('Baked',r.name,flush=True)
scene.frame_set(1)
# Translate the supplied TGA and packed ORM maps into Blender materials.
def surface(mat,base,normal=None,rough=None,metal=None,orm=None,alpha=None):
    mat.use_nodes=True
    nodes,links=mat.node_tree.nodes,mat.node_tree.links
    shader=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    for edge in list(links):
        if edge.to_node==shader:
            links.remove(edge)
    shader.inputs['Base Color'].default_value=(.21,.16,.12,1)
    shader.inputs['Roughness'].default_value=.57
    shader.inputs['Metallic'].default_value=0
    def image(name,y,raw=True):
        n=nodes.new('ShaderNodeTexImage')
        n.location=(-930,y)
        n.image=bpy.data.images.load(str(files/name),check_existing=True)
        if raw:n.image.colorspace_settings.name='Non-Color'
        return n.outputs
    color=image(base,480,False)
    links.new(color['Color'],shader.inputs['Base Color'])
    if alpha:
        links.new(color['Alpha'] if alpha==True else image(alpha,-970)['Color'],shader.inputs['Alpha'])
    if normal:
        n=nodes.new('ShaderNodeNormalMap')
        n.location=(-470,-300)
        n.inputs['Strength'].default_value=.56
        links.new(image(normal,-350)['Color'],n.inputs['Color'])
        links.new(n.outputs['Normal'],shader.inputs['Normal'])
    if orm:
        sep=nodes.new('ShaderNodeSeparateColor')
        sep.location=(-430,40)
        links.new(image(orm,95)['Color'],sep.inputs[0])
        links.new(sep.outputs[1],shader.inputs['Roughness'])
        links.new(sep.outputs[2],shader.inputs['Metallic'])
    if rough:links.new(image(rough,90)['Color'],shader.inputs['Roughness'])
    if metal:links.new(image(metal,-660)['Color'],shader.inputs['Metallic'])
    # Remove disconnected FBX importer placeholders.
    for n in list(nodes):
        if n.type=='TEX_IMAGE' and all(not o.is_linked for o in n.outputs):
            nodes.remove(n)


for group in ['axe','low_armor','top_armor','shield']:
    stem = 'viking_lp_'+group+'_'
    alpha = group.endswith('armor')
    surface(bpy.data.materials[group+'_mat'],stem+('BaseColor_Opacity.tga' if alpha else 'BaseColor.tga'),
            stem+'Normal.tga',stem+'Roughness.tga',stem+'Metalness.tga',alpha=alpha)
for name,stem in [('hands_mat','Hand'),('head_mat','Head'),('eyes_mat','Eye'),('sclera_mat','Eye')]:
    surface(bpy.data.materials[name],stem+'_Albedo.tga',stem+'_Normal.tga',
            stem+'_Roughness.tga' if stem!='Eye' else None)
for name,stem in [('test_hair','Hair'),('test_fur','Fur')]:
    surface(bpy.data.materials[name],stem+('_Albedo_Opacity.tga' if stem=='Hair' else '_BaseColor_Opacity.tga'),
            stem+'_Normal.tga',alpha=True)
for name in ['Cloth','LeatherA','LeatherB','Head','Metal']:
    stem = 'rogueCH_'+name+'_'
    surface(bpy.data.materials[name],stem+'BaseColor.1001.png',stem+'Normal.1001.png',
            orm=stem+'ORM.1001.png',alpha=stem+'Opacity.1001.png' if name=='Cloth' else None)


def equip(side,label):
    # Measure the socket between the knuckles in closed-hand space.
    scene.frame_set(151)
    palm = rogue.pose.bones['hand_'+side]
    def digit(name):
        return palm.matrix.inverted() @ rogue.pose.bones[name+'_'+side].head
    grip = (digit('middle_01')+digit('middle_03'))*.5
    z = (digit('index_01')-digit('pinky_01')).normalized()
    x = (digit('middle_02')-digit('middle_03')).normalized()
    y = z.cross(x).normalized()
    axes = Matrix((y.cross(z),y,z)).transposed().to_4x4()
    bpy.ops.wm.fbx_import(filepath=str(files/(label+'.fbx')))
    obj = scene.objects[label+'_geo']
    obj.data.transform(obj.matrix_world)
    surface(obj.data.materials[0],label+'_BaseColor.1001.png',label+'_Normal.1001.png',
            orm=label+'_ORM.1001.png')
    obj.parent,obj.parent_type,obj.parent_bone = rogue,'BONE',palm.name
    obj.matrix_parent_inverse = Matrix.Identity(4)
    socket = grip-V((0,palm.length,0))
    if side=='l':
        # Match the original shield's facing as the fighter rotates the
        # wrist. This model's actual handle lies off center on its back.
        obj.rotation_mode='QUATERNION'
        for f in range(68,177):
            scene.frame_set(f)
            face = viking.pose.bones['shield_jnt'].matrix @ ref['shield_jnt'].inverted()
            local = palm.matrix.to_quaternion().inverted() @ face.to_quaternion()
            orient = local @ Matrix.Rotation(3.14159265,4,'Z').to_quaternion()
            if obj.rotation_quaternion.dot(orient)<0:
                orient.negate()
            obj.rotation_quaternion = orient
            obj.location = socket-orient@V((8.5,4.6,26.9))
            obj.scale = (100,)*3
            obj.keyframe_insert('rotation_quaternion',frame=f)
            obj.keyframe_insert('location',frame=f)
    else:
        obj.matrix_basis = (Matrix.Translation(socket) @ axes @
                            Matrix.Scale(100,4) @ Matrix.Translation((0,0,-.092)))
    for f,hidden in [(1,True),(68,False),(177,True)]:
        obj.hide_render = obj.hide_viewport = hidden
        obj.keyframe_insert('hide_render',frame=f)
        obj.keyframe_insert('hide_viewport',frame=f)
    bpy.data.collections['Rogue'].objects.link(obj)
    scene.collection.objects.unlink(obj)


equip('l','shield')
equip('r','knife')
scene.render.fps = 24
scene.render.fps_base = 1


# Measure the actual soles with the pose evaluated. Preserve the flight
# phase of the run and keep each contact at the same height on all rigs.
soles = [scene.objects[n] for n in ('body','boots_geo','wizard_outfit')]


def floor_z(ob):
    mesh = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    xyz = np.empty((len(mesh.data.vertices),3),dtype='f')
    mesh.data.vertices.foreach_get('co',xyz.ravel())
    return float(np.einsum('ij,j->i',xyz,np.asarray(mesh.matrix_world[2][:3])).min()+mesh.matrix_world[2][3])


def ground():
    offsets = {}
    for f in range(1,scene.frame_end+1):
        scene.frame_set(f)
        levels = [floor_z(ob) for ob in soles]
        height = .001+max(0,levels[0]-.005) if 68<=f<=101 else .001
        offsets[f]=[height-z for z in levels]
    for i,rig in enumerate([viking,rogue,wizard]):
        hip = rig.pose.bones[rt.aliases(rig)['pelvis']]
        dz = hip.bone.matrix_local.to_quaternion().inverted() @ V((0,0,1/rig.scale.x))
        for strip in rig.animation_data.nla_tracks[0].strips:
            bag = strip.action.layers[0].strips[0].channelbags[0]
            for curve in bag.fcurves:
                if curve.data_path!=hip.path_from_id('location'):
                    continue
                for j,k in enumerate(curve.keyframe_points):
                    k.co.y += dz[curve.array_index]*offsets[int(strip.frame_start)+j][i]
                curve.update()
    scene.frame_set(1)


ground()


def light(name,at,energy,tint,size):
    data=bpy.data.lights.new(name,'AREA')
    data.energy,data.color,data.size=energy,tint,size
    ob=bpy.data.objects.new(name,data)
    scene.collection.objects.link(ob)
    ob.location=at
    ob.rotation_euler=(V((0,0,1))-ob.location).to_track_quat('-Z','Y').to_euler()


bpy.ops.mesh.primitive_plane_add(size=140)
floor=bpy.context.object
floor.name='Slate'
mat=bpy.data.materials.new('Slate')
mat.use_nodes=True
mat.diffuse_color=(.043,.059,.078,1)
slate=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
slate.inputs['Base Color'].default_value=mat.diffuse_color
slate.inputs['Roughness'].default_value=.78
floor.data.materials.append(mat)
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.19,.215,.27)
light('Warm key',(-3,-4,5),650,(1,.79,.62),4)
light('Rim',(1,2.5,4.3),920,(.63,.79,1),3)
light('Bounce',(3,-3,2.8),310,(.77,.87,1),3)
scene.view_settings.look='AgX - Medium High Contrast'
scene.render.engine='CYCLES'
scene.render.film_transparent=False

# One gesture, with the effect positioned between the receiving rig's
# palms. The visual cue has no connection to the combat resolution.
for rig,tone in [(viking,(1,.33,.088)),(rogue,(.052,.92,.68)),(wizard,(.44,.27,1))]:
    names=rt.aliases(rig)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1)
    orb=bpy.context.object
    orb.name=rig.name+' | Spell'
    luminous=bpy.data.materials.new(orb.name)
    luminous.use_nodes=True
    luminous.diffuse_color=(*tone,1)
    node=next(n for n in luminous.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    node.inputs['Base Color'].default_value=(*tone,1)
    node.inputs['Emission Color'].default_value=(*tone,1)
    node.inputs['Emission Strength'].default_value=3.8
    orb.data.materials.append(luminous)
    glint=bpy.data.lights.new(orb.name,'POINT')
    glint.color=tone
    glint.shadow_soft_size=.14
    emitter=bpy.data.objects.new(orb.name+' | glow',glint)
    scene.collection.objects.link(emitter)
    for f in range(177,225):
        scene.frame_set(f)
        t=(f-177)/47
        amp=max(0,np.sin(np.pi*min(1,max(0,(t-.14)/.81))))**1.25
        hands=[rig.matrix_world@rig.pose.bones[names['hand_'+k]].head for k in ('l','r')]
        origin=(hands[0]+hands[1])*.5
        orb.location=origin+V((0,-.16-.49*max(0,(t-.65)/.35),.055))
        orb.scale=(.094*amp,)*3
        orb.rotation_euler.z=t*4
        emitter.location=orb.location+V((0,.02,.03))
        glint.energy=float(amp*18)
        for prop in ['location','scale','rotation_euler']:
            orb.keyframe_insert(prop,frame=f)
        emitter.keyframe_insert('location',frame=f)
        glint.keyframe_insert('energy',frame=f)
    orb.visible_shadow=False
scene.frame_set(1)

bpy.ops.object.camera_add(location=(0,-10,4.4))
cam = scene.camera = bpy.context.object
cam.rotation_euler = (V((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 6.85
scene.render.resolution_percentage = 100
scene.render.resolution_x,scene.render.resolution_y = 1280,600
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            view=area.spaces.active
            view.camera=cam
            view.region_3d.view_perspective='CAMERA'
            view.region_3d.view_camera_zoom=19
            view.overlay.show_overlays=False
            view.shading.color_type='TEXTURE'
            view.shading.show_cavity=True
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active=rogue
if 'test' in sys.argv:
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for d in prefs.devices:d.use=d.type=='OPTIX'
    scene.cycles.device='GPU'
    scene.cycles.samples=6
    scene.cycles.max_bounces=2
    scene.render.use_persistent_data=True
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=80
    scene.display.shading.show_cavity=True
    scene.display.shading.color_type='MATERIAL'
    for f in [75,115,158,212]:
        scene.frame_set(f)
        scene.render.filepath=str(out/f'check{f}.png')
        bpy.ops.render.render(write_still=True)
else:
    bpy.data.orphans_purge(do_recursive=True)
    for image in list(bpy.data.images):
        if image.source=='FILE' and not image.packed_file:
            if Path(bpy.path.abspath(image.filepath)).is_file():
                image.pack()
            elif image.users==0:
                bpy.data.images.remove(image)
            else:
                raise ValueError(image.name,image.filepath)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Motion.blend'),compress=True)
