"""G119. Fit the owner's plate and round shield to the saved Crossfire choreography."""
import math
import subprocess
import sys
import tempfile
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector as V

root = Path(__file__).resolve().parents[2]
yard = root/'Unity/Logs/Churchyard'
out = yard/'Fizzle'
assert bpy.app.background and Path(bpy.data.filepath).resolve() == yard/'Field/Final.blend'
out.mkdir(exist_ok=True)
source = Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path.home()/'Downloads'
armor = source/'modular-medieval-armor'
scene = bpy.context.scene
scene.name = 'Crossfire | Fizzle • Shield bash'
scene.frame_set(780)
actor = scene.objects['Fizzle']
parts = {o.name.split(' | ')[1]:o for o in actor.children}
kit = bpy.data.collections.new('Fizzle • Harness')
scene.collection.children.link(kit)


def imported(op, path):
    before = set(scene.objects)
    op(filepath=str(path))
    bpy.context.view_layer.update()
    return [o for o in scene.objects if o not in before and o.type=='MESH']


def finish(ob, name):
    # Keep the suit self-contained, including the individual surface maps.
    mat = bpy.data.materials.new('Plate • '+name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.location = (80,240)
    for index,(key,slot) in enumerate([('BC','Base Color'),('Metallic','Metallic'),
                                        ('Roughness','Roughness'),('N','Normal')]):
        tex = nodes.new('ShaderNodeTexImage')
        tex.location = (-620,420-index*305)
        tex.image = bpy.data.images.load(str(armor/'textures'/f'T_{name}_{key}.png'))
        if key!='BC':
            tex.image.colorspace_settings.name = 'Non-Color'
        tex.image.pack()
        socket = tex.outputs['Color']
        if key=='N':
            normal = nodes.new('ShaderNodeNormalMap')
            normal.location = (-235,-400)
            normal.inputs['Strength'].default_value = .72
            links.new(socket,normal.inputs['Color'])
            socket = normal.outputs['Normal']
        links.new(socket,bsdf.inputs[slot])
    ob.data.materials.clear()
    ob.data.materials.append(mat)


fps = scene.render.fps, scene.render.fps_base
with tempfile.TemporaryDirectory(dir=out) as tmp:
    fbx = Path(tmp)/'Armor.fbx'
    fbx.write_bytes(subprocess.check_output(['tar.exe','-xOf',str(armor/'source/Armor.zip'),'Armor/Armor.fbx']))
    pieces = imported(bpy.ops.wm.fbx_import,fbx)
scene.render.fps, scene.render.fps_base = fps
assert len(pieces)==6
shield, = imported(bpy.ops.import_scene.gltf,source/'medieval-shield/source/shield.glb')
# In the GLB, the boss faces -X. Center the board and turn the boss toward -Y.
grip = parts['GearR']
board = Matrix.Translation((0,-.158,0)) @ Matrix.Rotation(math.pi/2,4,'Z') @ Matrix.Scale(.325,4)
shield.data.transform(board @ Matrix.Translation((.0338,-.0039,-.4925)) @ shield.matrix_world)
grip.data = shield.data
# The game figure uses object-level palette overrides. Use the GLB material.
grip.material_slots[0].link = 'DATA'
assert grip.material_slots[0].material == shield.data.materials[0]

# Keep the original sword silhouette and give it the same sheen as the plate.
sword = parts['GearL']
for slot,tone,metal in zip(sword.material_slots,[(.07,.027,.014),(.31,.18,.068),(.28,.32,.36)],[0,.84,.94]):
    mat = slot.material = bpy.data.materials.new('Fizzle • '+slot.name)
    mat.diffuse_color = (*tone,1)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (*tone,1)
    bsdf.inputs['Metallic'].default_value = metal
    bsdf.inputs['Roughness'].default_value = .32 if metal else .62
bpy.data.objects.remove(shield,do_unlink=True)
for key,part in parts.items():
    if key not in ('GearR','GearL'):
        part.hide_render = True
        part.hide_set(True)

# The lead wrist follows a slightly shorter path to let the new boss meet
# Iva at the existing beat. The round's original hand keys remain available.
for f,dy,dz in [(768,0,0),(774,.014,.047),(777,.032,.087),(778,.048,.094),
                (779,.044,.1),(780,.062,.1),(781,.010,.1),(782,-.019,.096),(784,-.023,.08),(793,0,0)]:
    grip.delta_location = grip.matrix_basis.to_quaternion() @ V((0,dy,dz))
    grip.keyframe_insert('delta_location',frame=f)


def link(name,data,parent):
    ob = bpy.data.objects.new('Fizzle | '+name,data)
    kit.objects.link(ob)
    ob.parent = parent
    return ob


def handle(name,parent,offset):
    ob = link(name,None,parent)
    ob.empty_display_size = .02
    ob.location = offset
    ob.hide_set(True)
    return ob


# Fit to existing shoulder, knee and foot paths. A target at each end
# lets the vambraces follow the new grip without pulling the whole torso.
rig = link('Plate rig',bpy.data.armatures.new('Harness'),actor)
targets = {}


def joint(key,origin,scale=(1,1,1),tip=None,end=None,offset=(0,0,0),parent=None):
    origin = V(origin)
    dest = V(tip) if tip else origin+V((0,.125,0))
    target = handle(key+' socket',parent or parts[key],offset)
    target.scale = scale
    targets[key] = (origin,dest,target,end)
    return target


joint('Chest',(0,0,1.012),(1.14,1.14,.936))
joint('Pelvis',(0,0,.926),(1.14,1.14,.936))
joint('Head',(0,0,1.549),(1.09,1.09,1.06),offset=(0,0,-.007))
for side,k in [('R',1),('L',-1)]:
    boot = joint('Foot'+side,(k*.166,.025,.125),(1.12,1.08,1.14))
    knee = (k*.149,-.002,.486)
    shin = joint('Shin'+side,knee,tip=(k*.166,.025,.125),end=boot)
    joint('Thigh'+side,(k*.105,0,.926),tip=knee,end=shin)
    hand = joint('Hand'+side,(k*.524,-.023,1.081),(1.08,1.08,1.08),
                 offset=(0,.044,0),parent=parts['Gear'+side])
    if side=='L':
        blade = V((-.19147,-.45393,-.30361)).normalized()
        lateral = V((.61,-.46,.65)).cross(blade).normalized()
        hand.rotation_mode = 'QUATERNION'
        hand.rotation_quaternion = Matrix((lateral,blade.cross(lateral),blade)).transposed().to_quaternion()
        hand.location = hand.rotation_quaternion @ V((0,.085,0))
    elbow = (k*.365,.039,1.246)
    forearm = joint('Forearm'+side,elbow,tip=(k*.524,-.023,1.081),end=hand)
    joint('Arm'+side,(k*.207,.019,1.45),tip=elbow,end=forearm,offset=(-k*.026,0,0))
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
for key,(start,tip,anchor,end) in targets.items():
    b = rig.data.edit_bones.new(key)
    b.head,b.tail = start,tip
bpy.ops.object.mode_set(mode='OBJECT')
for key,(start,tip,anchor,end) in targets.items():
    b = rig.pose.bones[key]
    if end:
        bpy.context.view_layer.update()
        local = parts[key].matrix_world.inverted() @ end.matrix_world.translation - anchor.location
        anchor.rotation_mode = 'QUATERNION'
        anchor.rotation_quaternion = (tip-start).rotation_difference(local) @ b.bone.matrix_local.to_quaternion()
        anchor.scale = (1.11,1,1.11)
    b.constraints.new('COPY_TRANSFORMS').target = anchor
    if end:
        stretch = b.constraints.new('STRETCH_TO')
        stretch.target = end
        stretch.rest_length = (tip-start).length
        stretch.volume = 'NO_VOLUME'
rig.hide_set(True)


def fade(v,lo,hi):
    t = min(1,max(0,(v-lo)/(hi-lo)))
    return t*t*(3-2*t)


def fist(v,k):
    # Curl the fingers around a vertical handle in palm coordinates.
    x,y,z = v.x*k-.524,v.y+.023,v.z-1.081
    u,w = .68*x-.733*z,.733*x+.68*z
    angle = min(3.62,max(0,(u-.079)/.038))
    r = .038 + w
    v.x = k*(.524+r*math.cos(angle)-.038*max(0,1-u/.068))
    v.y = -.023-min(.079,u)-r*math.sin(angle)
    v.z = 1.081-y-.022


def weights(name,v):
    x,y,z = v
    side,k = ('R',1) if x>0 else ('L',-1)
    x = abs(x)
    if name=='Helmet':
        return {'Head':1}
    if name=='Shoulders':
        a = .72*fade(x,.09,.31)
        return {'Arm'+side:a,'Chest':1-a}
    if name=='Gloves':
        fist(v,k)
        return {'Hand'+side:1}
    if name=='Arms':
        a = fade(x-z,-1.009,-.775)
        return {'Arm'+side:1-a,'Forearm'+side:a}
    if name=='Legs':
        boot = 1-fade(z,.081,.192)
        thigh = fade(z,.4,.565)
        return {'Foot'+side:boot,'Thigh'+side:thigh,'Shin'+side:1-boot-thigh}
    if name=='Breastplate':
        chest = fade(z,.907,1.07)
        thigh = (1-fade(z,.73,.92))*fade(x,.025,.16)*.83
        return {'Chest':chest,'Pelvis':1-chest-thigh,'Thigh'+side:thigh}
    raise ValueError(name)


for ob in pieces:
    name = ob.name.split('.')[0]
    finish(ob,name)
    ob.data.transform(ob.matrix_world)
    ob.parent = rig
    ob.matrix_parent_inverse = ob.matrix_basis = Matrix.Identity(4)
    for col in list(ob.users_collection):
        col.objects.unlink(ob)
    kit.objects.link(ob)
    ob.name = 'Fizzle | '+name+' • plate'
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    bm.to_mesh(ob.data)
    bm.free()
    groups = {k:ob.vertex_groups.new(name=k) for k in targets}
    for v in ob.data.vertices:
        for key,w in weights(name,v.co).items():
            if w>0:
                groups[key].add([v.index],w,'REPLACE')
    mod = ob.modifiers.new('Plate articulation','ARMATURE')
    mod.object = rig
    ob.data.update()

# Add an iron bow handle on the flat back of the round shield.
bar = bpy.data.curves.new('Shield handle','CURVE')
bar.dimensions = '3D'
bar.bevel_depth,bar.bevel_resolution = .017,4
spline = bar.splines.new('POLY')
spline.points.add(5)
for pt,(y,z) in zip(spline.points,[(-.14,-.145),(-.055,-.138),(-.037,-.11),
                                  (-.037,.11),(-.055,.138),(-.14,.145)]):
    pt.co = (0,y,z,1)
bar.materials.append(bpy.data.materials['FigIron'])
link('Shield handle',bar,grip)

# Keep the other combatants in the replay and its collision checks, but
# take the two bystanders out of this close-up.
for name in ('Milos | path','Vuk | path'):
    for ob in scene.objects[name].children_recursive:
        ob.visible_camera = ob.visible_shadow = ob.visible_diffuse = ob.visible_glossy = False
        ob.hide_set(True)


def bounce(label,position,at,size,power,color):
    data = bpy.data.lights.new(label,'AREA')
    data.energy,data.size,data.color = power,size,color
    ob = link(label,data,None)
    ob.location = position
    ob.rotation_euler = (V(at)-ob.location).to_track_quat('-Z','Y').to_euler()


bounce('Cloud break',(.45,-.95,3.9),(-1.9,-2,1.13),3.7,182,(.82,.91,1))
bounce('North sky',(-2.56,.85,2.7),(-1.55,-2.66,1.08),2.3,169,(1,.84,.64))
cam = link('Strike camera',bpy.data.cameras.new('Strike'),None)
scene.camera = cam
cam.data.lens = 54
cam.data.dof.use_dof = True
cam.data.dof.aperture_fstop = 2.2
cam.data.clip_start = .05
cam.data.passepartout_alpha = 1
for f,center,direction,d in [
    (759,(-1.89,-2.08,1.01),(.38,.92,.38),5.11),
    (773,(-1.91,-2.04,1.04),(.51,.86,.39),4.85),
    (780,(-1.98,-1.9,1.025),(.66,.75,.395),4.72),
    (784,(-2.01,-1.85,1.0),(.70,.71,.41),4.79),
    (812,(-1.98,-1.93,.94),(.85,.53,.44),5.4)]:
    cam.data.dof.focus_distance = d
    cam.data.keyframe_insert('dof.focus_distance',frame=f)
    view = V(direction).normalized()
    cam.location = V(center)+view*d
    cam.rotation_euler = (-view).to_track_quat('-Z','Y').to_euler()
    cam.keyframe_insert('location',frame=f)
    cam.keyframe_insert('rotation_euler',frame=f)
scene.render.resolution_x,scene.render.resolution_y = 1440,900
scene.render.resolution_percentage = 100
scene.use_preview_range = True
scene.frame_preview_start,scene.frame_preview_end = 759,812
scene.timeline_markers.new('Contact • Iva',frame=780)
scene.frame_set(780)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_perspective = 'CAMERA'
            space.region_3d.view_camera_zoom = 15
            space.overlay.show_overlays = False
            space.shading.type = 'SOLID'
            space.shading.color_type = 'TEXTURE'
            space.shading.light = 'STUDIO'
            space.shading.show_cavity = True
            space.shading.show_specular_highlight = True
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active = cam
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Bash.blend'),compress=True)

