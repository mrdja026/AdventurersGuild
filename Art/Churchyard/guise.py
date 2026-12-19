"""G125. Optional transformation on a copy of the ward scene."""
from pathlib import Path
from math import pi, sin, cos, tau
from mathutils import Vector as V, Matrix
from random import Random
import json
import struct
import tempfile
import zipfile

import bpy
import numpy as np

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
out = yard/'Forms'
out.mkdir(exist_ok=True)
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Gnasher/Ward.blend'
s = bpy.context.scene
assert s.name=='Crossfire | The last ward'
s.name = 'Gnasher | Kaede'
s.frame_set(876)
root = s.objects['Gnasher']
actors = [x for x in root.children_recursive if not x.hide_render and x.type=='MESH']
rig = s.objects['Gnasher | Ward controls']
# Keep the performing wizard, including the controls used by the source rig.
keep = {root,rig,*actors,*[ob for ob in root.children_recursive if ob.type=='EMPTY']}
for ob in list(s.objects):
    if ob not in keep:
        bpy.data.objects.remove(ob,do_unlink=True)
for c in list(bpy.data.collections):
    if not any(ob in keep for ob in c.all_objects):
        bpy.data.collections.remove(c)
bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection
bpy.data.orphans_purge(do_recursive=True)
s.timeline_markers.clear()
s.use_preview_range = False
root.animation_data_clear()
root.matrix_basis = Matrix.Scale(.865,4)
s.frame_start,s.frame_end = 858,972
s.render.fps = 24
s.render.resolution_x,s.render.resolution_y = 1120,700
s.render.resolution_percentage = 100
s.render.filepath = '//Frames/forms-'
s.world = bpy.data.worlds.new('Night air')
s.world.use_nodes = True
bg = next(n for n in s.world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs[0].default_value = (.008,.016,.04,1)
s.view_settings.exposure = 0
s.sync_mode = 'FRAME_DROP'

def obj(name,data=None):
    o = bpy.data.objects.new(name,data)
    s.collection.objects.link(o)
    return o

def paint(name,rgb,metal=0,rough=.56,power=0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb,1)
    surf = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    surf.inputs['Base Color'].default_value = (*rgb,1)
    surf.inputs['Metallic'].default_value = metal
    surf.inputs['Roughness'].default_value = rough
    if power:
        surf.inputs['Emission Color'].default_value = (*rgb,1)
        surf.inputs['Emission Strength'].default_value = power
    return m

def load_form(archive,member,name):
    with zipfile.ZipFile(Path.home()/'Downloads'/archive) as z:
        data = z.read(member)
    assert data[:4]==b'glTF'
    size = struct.unpack_from('<I',data,12)[0]
    g = json.loads(data[20:20+size])
    assert all('uri' not in item for item in g['buffers']+g['images'])
    assert not g.get('animations') and not g.get('skins')
    if name=='Kaede':
        # The GLB is a parts sheet with a dozen spare expressions and a
        # detached costume. Restrict primitives to the assembled figure.
        primitives = g['meshes'][0]['primitives']
        assert len(primitives)==60
        g['meshes'][0]['primitives'] = [primitives[i] for i in [0,1,2,3,49,50,51,52,53,54,55,56,57]]
        blob = json.dumps(g,separators=(',',':')).encode()
        blob += b' '*(-len(blob)%4)
        data = struct.pack('<4sIIII',b'glTF',2,len(data)-size+len(blob),len(blob),0x4e4f534a)+blob+data[20+size:]
    before = set(s.objects)
    with tempfile.TemporaryDirectory(dir=out) as folder:
        p = Path(folder)/(name+'.glb')
        p.write_bytes(data)
        bpy.ops.import_scene.gltf(filepath=str(p))
    added = set(s.objects)-before
    body, = [o for o in added if o.type=='MESH']
    m = body.matrix_world.copy()
    body.parent = None
    body.matrix_basis = Matrix.Identity(4)
    body.data.transform(m)
    for o in added-{body}:
        bpy.data.objects.remove(o,do_unlink=True)
    body.rotation_mode = 'XYZ'
    body.name = name
    body.data.name = name+' | fitted'
    return body

kaede = load_form('kannagi-kaede-taimanin-squad.zip','source/114.glb','Kaede')
indigo = paint('Moon silk',(.027,.021,.065),.11,.44)
for i,m in enumerate(kaede.data.materials):
    if m.name.startswith('mat_skin'):
        kaede.data.materials[i] = indigo
    for n in m.node_tree.nodes:
        if n.type=='TEX_IMAGE' and n.image and not n.image.packed_file:
            n.image.pack()
for poly in kaede.data.polygons:
    poly.use_smooth = True

def light(name,p,energy,color,size):
    l = bpy.data.lights.new(name,'AREA')
    l.energy,l.color,l.size = energy,color,size
    o = obj(name,l)
    o.location = p
    o.rotation_euler = (V((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    return o
light('Warm key',(-2.5,-3.4,4.2),345,(1,.77,.56),3)
light('Rim',(1.3,1.4,2.9),480,(.27,.74,1),2.1)
light('Softbox',(2,-2,1.8),100,(.65,.7,1),2)
cam = obj('Guises',bpy.data.cameras.new('Guises'))
s.camera = cam
cam.data.lens = 54
def view(aim,eye):
    cam.location = eye
    cam.rotation_euler = (V(aim)-V(eye)).to_track_quat('-Z','Y').to_euler()

# Preserve the original wizard's cast. Hold the pose as the illusion takes
# shape, then let the wizard recover at the end of the transformation.
for o in (rig,s.objects['Ward | Arcanexus']):
    for layer in o.animation_data.action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for c in bag.fcurves:
                    for key in c.keyframe_points:
                        if key.co.x>=884:
                            key.co.x += 65
                    c.update()
kaede.scale = (1.094,)*3
kaede.rotation_euler.z = -.13
kaede.location.z = .002
def ease(t):
    t = min(1,max(0,t))
    return t*t*(3-2*t)

# The supplied GLB is an unrigged costume sheet. Bind the assembled body
# to a small local armature. Positions below are in the model's metre space.
bones = bpy.data.armatures.new('Kaede | joints')
arm = obj('Kaede | controls',bones)
bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,a,b,parent=None):
    k = bones.edit_bones.new(name)
    k.head,k.tail = a,b
    if parent:
        k.parent = bones.edit_bones[parent]
bone('pelvis',(0,0,.845),(0,0,.98))
bone('spine',(0,0,.98),(0,.019,1.155),'pelvis')
bone('chest',(0,.019,1.155),(0,.021,1.36),'spine')
bone('head',(0,.021,1.36),(0,0,1.593),'chest')
for k,j in [('_l',1),('_r',-1)]:
    a,b,c = (.147*j,.025,1.281),(.277*j,.04,1.09),(.405*j,.026,.932)
    bone('upperarm'+k,a,b,'chest')
    bone('lowerarm'+k,b,c,'upperarm'+k)
    bone('hand'+k,c,(.489*j,-.012,.79),'lowerarm'+k)
    a,b,c = (.084*j,.003,.897),(.072*j,-.002,.509),(.065*j,.042,.102)
    bone('thigh'+k,a,b,'pelvis')
    bone('calf'+k,b,c,'thigh'+k)
    bone('foot'+k,c,(.066*j,-.09,.029),'calf'+k)
bpy.ops.object.mode_set(mode='OBJECT')
arm.matrix_basis = kaede.matrix_basis.copy()
kaede.parent = arm
kaede.matrix_basis = Matrix.Identity(4)
arm.hide_set(True)
mod = kaede.modifiers.new('Fitted skeleton','ARMATURE')
mod.object = arm
mod.use_deform_preserve_volume = True
mesh = kaede.data
coords = np.empty((len(mesh.vertices),3),'f')
mesh.vertices.foreach_get('co',coords.ravel())
x,y,z = coords.T
def blend(a,b,v):
    t = np.clip((v-a)/(b-a),0,1)
    return t*t*(3-2*t)
# Keep belts and weapons with the pelvis and facial overlays with the skull.
ax = abs(x)
limb = blend(.125,.195,ax)*blend(.976,1.128,z)
limb = np.maximum(limb,blend(.218,.269,ax))
limb *= 1-blend(1.32,1.40,z)
limb[(y<-.075)&(z>1.1)&(ax<.187)] = 0
neck = blend(1.335,1.401,z)
spine = blend(.97,1.115,z)
rib = blend(1.09,1.211,z)
leg = 1-blend(.78,.945,z)
w = {'head':neck,'chest':(1-neck)*rib*(1-limb),
     'spine':spine*(1-rib)*(1-limb),'pelvis':(1-spine)*(1-leg)*(1-limb)}
for k,j in [('_l',1),('_r',-1)]:
    side = (x>=0) if j==1 else (x<0)
    elbow = blend(.235,.32,ax*.5+(1.367-z)*.5)
    wrist = blend(.38,.436,ax*.5+(1.337-z)*.5)
    amount = side*limb*(1-neck)
    w['upperarm'+k] = amount*(1-elbow)
    w['lowerarm'+k] = amount*elbow*(1-wrist)
    w['hand'+k] = amount*wrist
    amount = side*leg*(1-limb)
    knee = 1-blend(.452,.56,z)
    ankle = 1-blend(.076,.145,z)
    w['thigh'+k] = amount*(1-knee)
    w['calf'+k] = amount*knee*(1-ankle)
    w['foot'+k] = amount*ankle
assert np.max(np.abs(sum(w.values())-1))<.001
for name,weights in w.items():
    group = kaede.vertex_groups.new(name=name)
    bins = np.rint(weights*120).astype(int)
    for value in np.unique(bins):
        if value:
            group.add(np.flatnonzero(bins==value).tolist(),float(value/120),'REPLACE')

def animate(name,rx=0,ry=0,rz=0):
    p = arm.pose.bones[name]
    basis = p.bone.matrix_local.to_quaternion()
    q = Matrix.Rotation(rz,3,'Z')@Matrix.Rotation(rx,3,'X')@Matrix.Rotation(ry,3,'Y')
    p.rotation_mode = 'QUATERNION'
    p.rotation_quaternion = basis.inverted()@q.to_quaternion()@basis
    p.keyframe_insert('rotation_quaternion',frame=f)
for f in range(886,946):
    show = ease((f-890)/22)*(1-ease((f-920)/16))
    turn = ease((f-895)/24)
    breath = sin((f-895)*.165)
    animate('spine',rx=.018*breath,rz=.085*turn)
    animate('chest',rx=.023*breath,rz=-.21+.29*turn)
    animate('head',rx=-.15+.24*show,rz=.45-.32*turn+.44*show,ry=.068*breath)
    for side,j in [('_l',1),('_r',-1)]:
        spell = show if j==1 else 0
        animate('upperarm'+side,rx=-.08-.31*spell,ry=j*(.355-.252*spell-.036*breath))
        animate('lowerarm'+side,rx=-.22-.92*spell,ry=j*(.027-.19*spell))
        animate('hand'+side,rx=.11-.35*spell,ry=-j*.08)
        animate('thigh'+side,ry=-j*.116)
        animate('calf'+side,ry=j*.036)
        animate('foot'+side,ry=j*.08)
arm.animation_data.action.name = 'Kaede | Answer the ward'
s['Kaede'] = True
s.id_properties_ui('Kaede').update(description='Transform Gnasher into Kaede and back during the ward.')
s['Guide'] = 'Space plays the ward. Toggle Kaede in Scene Properties > Custom Properties.'
s['Playback'] = s['Guide']
def drive(socket,expression):
    driver = socket.driver_add('default_value').driver
    driver.type = 'SCRIPTED'
    var = driver.variables.new()
    var.name = 'choice'
    var.type = 'SINGLE_PROP'
    var.targets[0].id_type = 'SCENE'
    var.targets[0].id = s
    var.targets[0].data_path = '["Kaede"]'
    driver.expression = expression

# Each wave consumes one figure from the crown down, then rebuilds its
# counterpart from the feet upward. Both viewport and Cycles use real geometry.
def sweep(name,objects,expression):
    g = bpy.data.node_groups.new(name,'GeometryNodeTree')
    g.interface.new_socket(name='Geometry',in_out='INPUT',socket_type='NodeSocketGeometry')
    g.interface.new_socket(name='Geometry',in_out='OUTPUT',socket_type='NodeSocketGeometry')
    def make(kind,x,y):
        n = g.nodes.new(kind)
        n.location = (x,y)
        return n
    src = make('NodeGroupInput',-460,270)
    dst = make('NodeGroupOutput',650,270)
    owner = make('GeometryNodeSelfObject',-705,-150)
    info = make('GeometryNodeObjectInfo',-470,-150)
    pos = make('GeometryNodeInputPosition',-460,15)
    point = make('FunctionNodeTransformPoint',-235,0)
    sep = make('ShaderNodeSeparateXYZ',-40,0)
    test = make('ShaderNodeMath',156,0)
    test.operation = 'GREATER_THAN'
    drive(test.inputs[1],expression)
    cut = make('GeometryNodeDeleteGeometry',385,270)
    cut.domain = 'POINT'
    link = g.links.new
    link(owner.outputs[0],info.inputs[0])
    link(pos.outputs[0],point.inputs[0])
    link(info.outputs['Transform'],point.inputs['Transform'])
    link(point.outputs[0],sep.inputs[0])
    link(sep.outputs['Z'],test.inputs[0])
    link(test.outputs[0],cut.inputs['Selection'])
    link(src.outputs[0],cut.inputs['Geometry'])
    link(cut.outputs[0],dst.inputs[0])
    for ob in objects:
        mod = ob.modifiers.new(name,'NODES')
        mod.node_group = g

# A positive value is the world height that remains visible.
sweep('Return',actors,'3 if not choice else .22*max(887-frame,frame-941)-.035')
sweep('Become Kaede',[kaede],'.22*min(frame-887,941-frame)-.035 if choice else -1')

def cylinder(label,r,depth,loc,mat,n=96):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=depth,location=loc)
    o = bpy.context.object
    o.name = label
    o.data.materials.append(mat)
    bevel = o.modifiers.new('Soft edges','BEVEL')
    bevel.width = min(.018,depth*.23)
    bevel.segments = 3
    return o

stone = paint('Midnight slate',(.049,.068,.102),.21,.51)
gold = paint('Antique gold',(.46,.21,.057),.8,.34)
blue = paint('Verdigris',(.026,.105,.142),.55,.37)
aqua = paint('Moonfire',(.058,.68,1),.2,.3,3.6)
ember = paint('Sparks',(1,.42,.099),.28,.4,3.1)
def carve(mat,scale,weight):
    t = mat.node_tree
    noise = t.nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = scale
    bump = t.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = weight
    bump.inputs['Distance'].default_value = .023
    t.links.new(noise.outputs[0],bump.inputs['Height'])
    t.links.new(bump.outputs[0],next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED').inputs['Normal'])
carve(stone,44,.49)
carve(gold,68,.2)
cylinder('Dais',1.46,.22,(0,0,-.112),stone)
cylinder('Raised trim',1.47,.038,(0,0,-.055),gold)
cylinder('First step',1.78,.155,(0,0,-.292),stone)
cylinder('Floor',13,.24,(0,0,-.48),stone)
for i in range(11):
    a = (i-5)*.31
    x,y = 4.3*sin(a),4.3*cos(a)
    for z,r,d,m in [(1.4,.23,3.6,stone),(.02,.35,.46,blue),(.25,.32,.065,gold),(.35,.266,.16,stone),(2.31,.26,.075,gold)]:
        cylinder('Arcade',r,d,(x,y,z),m,12)
    cylinder('Sconce',.07,.102,(x*.91,y*.91,1.38),ember,8)
def line(label,mat,width):
    curve = bpy.data.curves.new(label,'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = width
    curve.bevel_resolution = 2
    curve.materials.append(mat)
    return obj(label,curve)
def trace(ob,points,cyclic=False):
    sp = ob.data.splines.new('POLY')
    sp.points.add(len(points)-1)
    for p,xyz in zip(sp.points,points):
        p.co = (*xyz,1)
    sp.use_cyclic_u = cyclic
def circle(r,z,a=0,b=tau,n=120):
    return [(r*cos(a+(b-a)*k/n),r*sin(a+(b-a)*k/n),z) for k in range(n+1)]
trim = line('Inlay',gold,.005)
for radius in (.94,1.01,1.28,1.32,1.427):
    trace(trim,circle(radius,.003))
for i in range(32):
    a = tau*i/32
    trace(trim,[(r*cos(t),r*sin(t),.004) for r,t in [(1.045,a),(1.14,a+.052),(1.242,a),(1.14,a-.052)]],True)
halo = line('Astral dial',gold,.008)
for r in (1.04,1.073,1.23):
    trace(halo,circle(r,0))
for i in range(48):
    a = tau*i/48
    trace(halo,[(r*cos(a),r*sin(a),0) for r in (1.074,1.19 if i%4==0 else 1.14)])
halo.rotation_euler.x = pi/2
halo.location = (0,1.85,1.16)
# Moving concentric bands and individual points of light follow the wave.
magic = obj('Illusion')
magic.empty_display_size = .08
ring = line('Circle of change',aqua,.006)
ring.parent = magic
for i in range(6):
    a = i*tau/6
    trace(ring,circle(.845,.015,a,a+.89,24))
    trace(ring,circle(.76,-.01,a+.3,a+1.22,24))
    trace(ring,[(r*cos(t),r*sin(t),z) for r,t,z in [(.83,a,0),(.9,a-.08,.085),(.955,a,0),(.9,a+.08,-.085)]],True)
trace(ring,circle(.682,.015))
sparks = line('Rising embers',ember,.005)
sparks.parent = magic
rng = Random(302)
for i in range(84):
    a,r,h = rng.uniform(0,tau),rng.uniform(.42,.94),rng.uniform(-.2,.22)
    x,y = r*cos(a),r*sin(a)
    trace(sparks,[(x,y,h),(x+.009,y,h+rng.uniform(.008,.052))])
flash = bpy.data.lights.new('Radiance','POINT')
flash.color = (.12,.59,1)
flash.shadow_soft_size = .55
glow = obj('Radiance',flash)
glow.parent = magic
glow.location = (0,-.5,.04)
for i in range(3):
    fc = magic.driver_add('scale',i).driver
    v = fc.variables.new()
    v.name = 'choice'
    v.targets[0].id_type = 'SCENE'
    v.targets[0].id = s
    v.targets[0].data_path = '["Kaede"]'
    fc.expression = '1 if choice else 0'
# Let light pool over the disappearing silhouette.
disc = cylinder('Light plane',.641,.026,(0,0,0),aqua)
disc.parent = magic
light_switch = glow.driver_add('hide_render').driver
v = light_switch.variables.new()
v.name = 'choice'
v.targets[0].id_type = 'SCENE'
v.targets[0].id = s
v.targets[0].data_path = '["Kaede"]'
light_switch.expression = 'not choice'
for f in range(858,973):
    dt = min(abs(f-t) for t in (887,941))
    fade = ease((12-dt)/4)
    magic.location.z = .22*dt+.01
    ring.rotation_euler.z = .135*f
    sparks.rotation_euler.z = -.063*f
    for ob in (ring,sparks,disc):
        ob.scale = (fade,)*3
        ob.keyframe_insert('scale',frame=f)
        ob.keyframe_insert('rotation_euler',frame=f)
    magic.keyframe_insert('location',frame=f)
    flash.energy = fade*(36+24*ease((5-dt)/5))
    flash.keyframe_insert('energy',frame=f)
    push = ease((f-891)/22)*(1-ease((f-920)/20))
    a = .23*sin((f-868)*.045)
    d = 5.95-1.92*push+.11*cos((f-858)*.046)
    view((.06*push,0,.997+.215*push),(sin(a)*d,-cos(a)*d,1.53))
    cam.keyframe_insert('location',frame=f)
    cam.keyframe_insert('rotation_euler',frame=f)

# Carry the same sign through the change. The second seal follows the
# animated hand, so changing the pose keeps the light in reach.
sign = obj('Hand seal')
sign.empty_display_size = .04
sign.parent = magic
inner = line('Moon',aqua,.0026)
rim = line('Sun',ember,.0019)
inner.parent = rim.parent = sign
for i in range(8):
    a = i*pi/4
    trace(inner,circle(.125,0,a,a+.68,18))
    trace(rim,circle(.153,0,a+.16,a+.79,18))
    trace(rim,[(r*cos(t),r*sin(t),0) for r,t in [(.13,a),(.16,a-.095),(.185,a),(.16,a+.095)]],True)
trace(inner,[(.103*cos(tau*3*i/8),.103*sin(tau*3*i/8),0) for i in range(8)],True)
trace(inner,circle(.036,0))
core = bpy.data.lights.new('Magic core','POINT')
core.color = (.16,.62,1)
core.shadow_soft_size = .15
orb = obj('Haze',core)
orb.parent = sign
orb.location = (0,0,.055)
for f in range(858,973):
    s.frame_set(f)
    q = ease((f-901)/11)*(1-ease((f-920)/9))
    p = ease((f-864)/10)*(1-ease((f-877)/6))
    hand = arm.matrix_world@arm.pose.bones['hand_l'].tail
    if f<890:
        center = rig.matrix_world@V((.566,-.777,2.36))
    else:
        center = hand+V((.026,-.036,.179))
    sign.location = center-magic.location
    sign.rotation_euler = (1.4,0,.03)
    sign.scale = (q+p,)*3
    sign.keyframe_insert('location',frame=f)
    sign.keyframe_insert('scale',frame=f)
    for o,d in [(rim,1),(inner,-1)]:
        o.rotation_euler.z = f*.029*d
        o.keyframe_insert('rotation_euler',frame=f)
    core.energy = (p+q)*2.9
    core.keyframe_insert('energy',frame=f)
drv = orb.driver_add('hide_render').driver
v = drv.variables.new()
v.name = 'choice'
v.targets[0].id_type = 'SCENE'
v.targets[0].id = s
v.targets[0].data_path = '["Kaede"]'
drv.expression = 'not choice'
cam.data.dof.use_dof = True
focus = obj('Portrait focus')
focus.location = (0,-.08,1.33)
cam.data.dof.focus_object = focus
cam.data.dof.aperture_fstop = 3.1
cam.data.passepartout_alpha = 1
for frame,label in [(858,'Gnasher'),(887,'Transform'),(914,'Kaede'),(941,'Return')]:
    s.timeline_markers.new(label,frame=frame)
comp = bpy.data.node_groups.new('Arc light','CompositorNodeTree')
s.compositing_node_group = comp
comp.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
layers = comp.nodes.new('CompositorNodeRLayers')
bloom = comp.nodes.new('CompositorNodeGlare')
for key,value in [('Type','Fog Glow'),('Threshold',1.25),('Strength',1.2),('Size',.54),('Saturation',1.26)]:
    bloom.inputs[key].default_value = value
output = comp.nodes.new('NodeGroupOutput')
layers.location.x,output.location.x = -350,350
comp.links.new(layers.outputs['Image'],bloom.inputs['Image'])
comp.links.new(bloom.outputs['Image'],output.inputs['Image'])
bpy.data.orphans_purge(do_recursive=True)
s.frame_set(914)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp = area.spaces.active
            sp.camera = cam
            sp.region_3d.view_perspective = 'CAMERA'
            sp.region_3d.view_camera_zoom = 12
            sp.overlay.show_overlays = False
            sp.shading.color_type = 'TEXTURE'
        elif area.type=='PROPERTIES':
            area.spaces.active.context = 'SCENE'
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active = cam
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Kaede.blend'),compress=False)

