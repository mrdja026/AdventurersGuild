"""G120. The last turn of Crossfire, with a guest wizard and a borrowed staff."""
import bpy
from math import sin, cos, pi
from mathutils import Matrix, Vector as V, Quaternion
from pathlib import Path

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
out = yard/'Gnasher'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Fizzle/Bash.blend'
assert bpy.data.version >= (5,0,0)
s = bpy.context.scene
s.name = 'Crossfire | The last ward'
s.frame_set(1)
root = s.objects['Gnasher']
col = root.users_collection[0]
for ob in root.children:
    ob.hide_render = True
    ob.hide_set(True)
for name in ('Milos | path','Vuk | path'):
    for ob in s.objects[name].children_recursive:
        ob.visible_camera = ob.visible_shadow = ob.visible_diffuse = ob.visible_glossy = True
        ob.hide_set(False)
# Record the original seven steps before loading the high resolution rig.
path = {}
for f in range(822,865):
    s.frame_set(f)
    path[f] = [(root.matrix_world.inverted()@s.objects['Gnasher | Foot'+k].matrix_world.translation).copy()
               for k in 'LR']
s.frame_set(1)
source = out/'Chubby magic girl.blend'
before = set(bpy.data.texts)
with bpy.data.libraries.load(str(source)) as (src,dst):
    dst.objects = [n for n in src.objects if not n.startswith('WGT')]
for text in set(bpy.data.texts)-before:
    bpy.data.texts.remove(text,do_unlink=True)
for ob in dst.objects:
    if ob and ob.type in ('ARMATURE','MESH'):
        col.objects.link(ob)
        if ob.type=='ARMATURE':
            ob.hide_set(True)
rig, = [o for o in dst.objects if o and o.type=='ARMATURE' and 'Rigify' in o.name]
rig.parent = root
scale = .56
rig.scale = (scale/root.scale.x,)*3
rig.name = 'Gnasher | Ward controls'
bones = rig.pose.bones
girl = {ob.name.split('.')[0]:ob for ob in dst.objects if ob and ob.type=='MESH'}
for n,o in girl.items():
    o.name = 'Gnasher | '+n


def link(label,data,parent=None):
    ob = bpy.data.objects.new('Ward | '+label,data)
    col.objects.link(ob)
    ob.parent = parent
    return ob


def material(label,rgb,rough=.62,metal=0):
    mat = bpy.data.materials.new('Ward | '+label)
    mat.use_nodes = True
    mat.diffuse_color = (*rgb,1)
    surf = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    surf.inputs['Base Color'].default_value = mat.diffuse_color
    surf.inputs['Roughness'].default_value = rough
    surf.inputs['Metallic'].default_value = metal
    return mat,surf


# Fit an aubergine travelling layer under the original leather and hat.
tunic,cloth = material('Mulberry wool',(.088,.019,.052))
cloth.inputs['Sheen Weight'].default_value = .23
leggings,_ = material('Charcoal',(.024,.018,.028))
body = girl['chubby_body'].data
body.materials.append(tunic)
body.materials.append(leggings)
for face in body.polygons:
    x,y,z = face.center
    if z<1.58:
        face.material_index = 2
    elif z<2.535 and abs(x)<.728:
        face.material_index = 1
girl['bra'].hide_render = True
girl['bra'].hide_set(True)
skirt = girl['skirt'].data
skirt.materials[0] = tunic
for v in skirt.vertices:
    v.co.x *= 1.04
    v.co.y *= 1.05

# A short shoulder mantle, pinned at the throat and following the upper spine.
brass,_ = material('Old gold',(.45,.19,.049),.31,.77)
velvet,nap = material('Wine velvet',(.061,.01,.021),.76)
nap.inputs['Sheen Weight'].default_value=.18
N=80
rings=[(2.53,.168,.146,.05),(2.515,.172,.151,.05),(2.462,.292,.21,.029),
       (2.417,.362,.26,.015),(2.338,.407,.333,.0),(2.326,.409,.341,.0),
       (2.307,.409,.352,.0)]
verts=[]
for j,(z,rx,ry,cy) in enumerate(rings):
    for i in range(N):
        t=2*pi*i/N
        front=max(0,cos(t))
        fold=sin(12*t)*.009*j/6
        verts.append(((rx+fold)*sin(t),cy-(ry+fold)*cos(t),
                      z-.138*front**5*j/6+.054*sin(t)**2*j/6))
faces=[(i+j*N,(i+1)%N+j*N,(i+1)%N+(j+1)*N,i+(j+1)*N)
       for j in range(len(rings)-1) for i in range(N)]
mesh=bpy.data.meshes.new('Mantle')
mesh.from_pydata(verts,[],[tuple(reversed(f)) for f in faces])
mesh.materials.append(velvet)
mesh.materials.append(brass)
for poly in mesh.polygons:
    poly.use_smooth=True
    poly.material_index=int(poly.index//N in (0,4))
cape=link('Traveler mantle',mesh,rig)
group=cape.vertex_groups.new(name='DEF-spine.003')
group.add(range(len(verts)),1,'REPLACE')
cape.modifiers.new('Follow shoulders','ARMATURE').object=rig
cape.modifiers.new('Bound hem','SOLIDIFY').thickness=.012

# Fit the supplied Arcanexus to the closed hand without altering its source.
import tempfile
import zipfile
with tempfile.TemporaryDirectory(dir=out) as td:
    p=Path(td)/'staff.blend'
    with zipfile.ZipFile(yard/'SourceModels/gift_arcanexus_arcane_magic_staff_blender.zip') as z:
        p.write_bytes(z.read('GIFT Arcanexus Arcane Magic Staff.blend'))
    with bpy.data.libraries.load(str(p)) as (src,dst):
        dst.objects = ['SM_MS_Arcanexus']
wand, = dst.objects
col.objects.link(wand)
wand.name = 'Ward | Arcanexus'
wand.parent = root
base = min(v.co.z for v in wand.data.vertices)
for vertex in wand.data.vertices:
    vertex.co.z -= base
    # The original prop's thick shaft is sized for a larger grip.
    taper = min(1,max(0,(vertex.co.z-.30)/.31),max(0,(1.72-vertex.co.z)/.39))
    vertex.co.x *= .86-.43*taper
    vertex.co.y *= .86-.43*taper
wand.data.update()
wand.scale = (.836/root.scale.x,)*3
gem = next(n for n in wand.data.materials[0].node_tree.nodes if n.type=='BSDF_PRINCIPLED')


def ease(f,a,b):
    t = min(1,max(0,(f-a)/(b-a)))
    return t*t*(3-2*t)


def pose(name,p,q,f):
    b = bones[name]
    b.rotation_mode = 'QUATERNION'
    if p is not None:
        b.location = p
        b.keyframe_insert('location',frame=f)
    if q is not None:
        if b.rotation_quaternion.dot(q)<0:
            q = -q
        b.rotation_quaternion = q
        b.keyframe_insert('rotation_quaternion',frame=f)


def ik(name,position,rotation,f):
    rest = bones[name].bone.matrix_local
    pose(name,position-rest.translation,rest.to_quaternion().inverted()@rotation@rest.to_quaternion(),f)


def turn(x=0,y=0,z=0):
    return Quaternion((0,0,1),z) @ Quaternion((1,0,0),x) @ Quaternion((0,1,0),y)


def palm(side,forward,up):
    # Align knuckles and thumb to two axes in the hand's new pose.
    def axes(a,b):
        d = V(a).normalized()
        k = d.cross(V(b)).normalized()
        return Matrix((d,k.cross(d),k)).transposed()
    return (axes(forward,up) @ axes((side*.68,0,-.733),(0,-1,0)).transposed()).to_quaternion()


for side in 'RL':
    for digit in ['f_index','f_middle','f_ring','f_pinky']:
        b = bones[digit+'.01_master.'+side]
        b.scale.y = 1.39 if side=='R' else 1.037
        b.rotation_mode = 'XYZ'
        b.rotation_euler.x = -.68 if side=='R' else -.12

# Advance with the previous footfalls. Sink the hips into guard, set
# the heel of the staff, then lift the left palm toward the guild.
for f in range(810,915):
    t = f-822
    run = ease(f,822,827)*(1-ease(f,859,864))
    plant = ease(f,863,876)*(1-ease(f,885,903))
    guard = ease(f,863,875)*(1-ease(f,884,902))
    lift = ease(f,860,869)*(1-ease(f,869,876))
    breath = sin((f-802)*.102)
    beat = sin(t*pi/6)*run
    stride = cos(t*pi/6)*run
    feet = path[min(864,max(822,f))]
    for side,k,step in zip('LR',(1,-1),feet):
        pos = V((k*.373, .1+step.y*root.scale.x/scale, .179+(step.z-.135)*root.scale.x/scale))
        ik('foot_ik.'+side,pos,turn(),f)
    for side,sign in [('R',1),('L',-1)]:
        pose('upper_arm_ik.'+side,None,turn(0,sign*.29,0),f)
    drop = .031 + .084*run + .054*abs(beat) + .143*plant
    pose('torso',V((-.043*stride,-.071*plant,-drop+.008*breath)),turn(.10*run+.072*plant,0,.075*stride),f)
    pose('chest',None,turn(.048*plant+.018*breath,.022*beat,.105*stride-.19*guard),f)
    pose('head',None,turn(-.042*run+.056*plant,.15+.13*guard,-.04*breath),f)
    # Define the staff in wizard space. It remains still at full brace.
    tip = V((-.591-.048*plant-.11*run,-.422-.080*plant+.08*stride,.004+.12*run+.03*abs(beat)+.26*lift))
    tilt = turn(.034+.062*run+.029*beat,-.078-.036*lift+.083*run,.17)
    wand.location = tip*scale/root.scale.x
    wand.rotation_mode = 'QUATERNION'
    wand.rotation_quaternion = tilt
    wand.keyframe_insert('location',frame=f)
    wand.keyframe_insert('rotation_quaternion',frame=f)
    q = tilt @ palm(-1,(0,-1,0),(0,0,1))
    hold = tip + tilt @ V((0,0,1.048/scale))
    ik('hand_ik.R',hold - q@V((-.067,-.006,-.126)),q,f)
    loc = V((.452+.065*guard,-.282-.197*stride-.311*guard,1.778+.058*beat+.434*guard))
    open_hand = palm(1,(.08,-.57,-.93),(0,-1,.6)).slerp(palm(1,(.32,-.12,1),(-1,0,.17)),guard)
    ik('hand_ik.L',loc,open_hand,f)
    gem.inputs['Emission Strength'].default_value = 1.25+8*ease(f,866,876)*(1-ease(f,876,895))
    gem.inputs['Emission Strength'].keyframe_insert('default_value',frame=f)

# A brief defensive seal follows the open palm at the existing Brace cue.
ward = link('Seal',None,rig)
ward.empty_display_size = .015
ward.hide_set(True)
blue,shader = material('Glacier',(.06,.26,.49),.22,.42)
shader.inputs['Emission Color'].default_value=(.067,.62,1,1)
shader.inputs['Emission Strength'].default_value=3.2
ink = bpy.data.curves.new('Broken circles','CURVE')
ink.dimensions = '3D'
ink.bevel_depth = .0038
ink.bevel_resolution = 2
ink.materials.append(blue)
link('Brace',ink,ward)


def stroke(coords):
    line = ink.splines.new('POLY')
    line.points.add(len(coords)-1)
    for p,(r,t) in zip(line.points,coords):
        p.co = (r*cos(t),0,r*sin(t),1)


for j in range(8):
    t=j*pi/4
    for r,span in [(.252,.285),(.22,.385)]:
        stroke([(r,t+pi/8+span*(i/12-1)) for i in range(25)])
    stroke([(.232,t),(.26,t-.055),(.306 if j%2==0 else .278,t),(.26,t+.055),(.232,t)])
glint = bpy.data.lights.new('Palm light','POINT')
glint.color=(.18,.58,1)
glint.shadow_soft_size=.16
link('Reflection',glint,ward)
for f in range(863,902):
    w = ease(f,867,876)*(1-ease(f,883,897))
    ward.location = (.566,-.777,2.36)
    ward.scale=(w,)*3
    ward.rotation_euler = (-.24,(f-876)*.024,.08)
    for prop in ['location','scale','rotation_euler']:
        ward.keyframe_insert(prop,frame=f)
    glint.energy = w*3.6
    glint.keyframe_insert('energy',frame=f)

# The close camera travels ahead of the new wizard and settles at her mark.
camera = link('Last turn',bpy.data.cameras.new('Last turn'))
s.camera = camera
camera.data.lens = 53
camera.data.passepartout_alpha = 1
camera.data.dof.use_dof = True
camera.data.dof.aperture_fstop = 2.75
for f in range(812,915):
    s.frame_set(f)
    a = ease(f,820,881)
    at = root.matrix_world.translation+V((-.15,0,.96+.054*a))
    d = V((-1,-.56+.528*a,.52-.091*a)).normalized()
    distance = 6.05-1.02*a
    camera.location = at+d*distance
    camera.rotation_euler = (-d).to_track_quat('-Z','Y').to_euler()
    camera.keyframe_insert('location',frame=f)
    camera.keyframe_insert('rotation_euler',frame=f)
    camera.data.dof.focus_distance = distance
    camera.data.keyframe_insert('dof.focus_distance',frame=f)

for label,pos,energy,color in [('Daylight',(-2.7,-1.9,1.56),187,(1,.846,.7)),
                               ('Sky',(1.32,1.4,2.7),150,(.64,.79,1))]:
    light = bpy.data.lights.new(label,'AREA')
    light.energy,light.size,light.color = energy,3.1,color
    ob = link(label,light,root)
    ob.location = root.matrix_world.to_3x3().inverted()@V(pos)
    ob.rotation_euler = (V((0,0,1.5))-ob.location).to_track_quat('-Z','Y').to_euler()
s.frame_preview_start,s.frame_preview_end = 815,906
s.timeline_markers.new('Arcanexus • Brace',frame=876)
s.frame_set(876)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.camera = camera
bpy.context.view_layer.objects.active = camera
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Ward.blend'),compress=False)

