"""Mira's ward drill. Run only from a background copy of the approved study."""
from pathlib import Path
from math import sin, cos, tau, pi, radians, sqrt
from mathutils import Vector as V, Matrix as M, Euler
import sys
import bpy

here = Path(__file__).resolve().parent
project = here.parents[2]
source = here/'Mira.blend'
assert bpy.app.background and Path(bpy.data.filepath).resolve() == source
assert (project/'Game_Decisions.json').is_file()
sys.path.insert(0,str(here))
sys.dont_write_bytecode = True
import drape, fingers, ward

scene = bpy.context.scene
scene.name = 'Mira | Hold the line'
scene.frame_start, scene.frame_end, scene.render.fps = 1,120,24
scene.render.fps_base = 1
scene.render.resolution_x = 1280
scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
scene.render.filepath = '//../../../Unity/Logs/MiraWard/Follow/mira-'
scene.cycles.samples = 18
scene.cycles.use_denoising = True
scene.render.use_persistent_data = True
scene.render.use_motion_blur = False
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGB'
scene.render.image_settings.compression = 18
log = project/'Unity/Logs/MiraWard'
log.mkdir(exist_ok=True,parents=True)
args = sys.argv[sys.argv.index('--')+1:]
ident = M.Identity(4)
T = M.Translation

def rotation(x=0,y=0,z=0):
    return Euler(tuple(map(radians,(x,y,z)))).to_matrix().to_4x4()

def pivot(point,mat):
    return T(point) @ mat @ T(-V(point))

def ease(a,b,f):
    t = max(0,min(1,(f-a)/(b-a)))
    return t*t*(3-2*t)

def span(f,a,b,c,d):
    return ease(a,b,f)*(1-ease(c,d,f))

def bell(f,peak,w):
    return .5+.5*cos(pi*min(1,abs(f-peak)/w))

def centre(obj):
    return obj.matrix_world @ (sum(map(V,obj.bound_box),V())/8)

def library(prefix):
    return next(c for c in scene.collection.children if c.name.startswith(prefix))

# Rest landmarks in the original workshop coordinates. Local +Y points along a bone.
shoulders = {'R':V((-.161,.011,1.354)), 'L':V((.161,.011,1.354))}
elbows = {'R':V((-.247,-.015,.995)), 'L':V((.25,-.015,1.01))}
wrists = {'R':V((-.343,-.213,1.087)), 'L':V((.323,-.265,1.135))}
ankles = {'R':V((-.115,-.066,.086)), 'L':V((.119,.055,.086))}
knees = {'R':V((-.119,-.092,.509)), 'L':V((.114,.029,.509))}
thighs = {'R':V((-.089,0,.91)), 'L':V((.089,0,.91))}
staff_base = V((-.395,-.265,0))
orb = V((.36,-.346,1.31))
neck = V((0,.01,1.486))
hip = V((0,0,.96))
rib = V((0,0,1.059))
controls = bpy.data.collections.new('Animation | controls')
scene.collection.children.link(controls)
data = bpy.data.armatures.new('Mira | skeleton')
rig = bpy.data.objects.new('Mira | controls',data)
controls.objects.link(rig)
rig.show_in_front = True
data.display_type = 'OCTAHEDRAL'
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')

def add(name,head,tail,parent=None):
    bone = data.edit_bones.new(name)
    bone.head,bone.tail = head,tail
    if parent:
        bone.parent = data.edit_bones[parent]
    return bone

add('root',(0,0,0),(0,.19,0))
add('hips',hip,(0,.12,.96),'root')
add('chest',rib,neck,'hips')
add('head',neck,(0,.012,1.696),'chest')
add('locks',(0,.026,1.55),(0,.19,1.314),'head')
for side in ('L','R'):
    add('upper.'+side,shoulders[side],elbows[side],'chest')
    add('fore.'+side,elbows[side],wrists[side],'upper.'+side)
    add('hand.'+side,wrists[side],wrists[side]+V((0,-.108,0)),'fore.'+side)
    add('thigh.'+side,thighs[side],knees[side],'hips')
    add('shin.'+side,knees[side],ankles[side],'thigh.'+side)
    add('boot.'+side,ankles[side],ankles[side]+V((0,-.14,-.05)),'shin.'+side)
add('staff',staff_base,staff_base+V((0,0,1.93)),'hand.R')
add('focus',orb,orb+V((0,.09,0)),'hand.L')
drape.bones(add)
fingers.bones(add)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()

def rigid(obj,name):
    # Use a rest-space inverse for parts whose pivots lie away from the joint.
    bone=data.bones[name]
    obj.parent=rig
    obj.parent_type='BONE'
    obj.parent_bone=name
    obj.matrix_parent_inverse=(bone.matrix_local @ T((0,bone.length,0))).inverted()

def sideof(obj):
    return 'L' if centre(obj).x>0 else 'R'

def deform(obj,fn):
    if obj.type=='CURVE':
        graph=bpy.context.evaluated_depsgraph_get()
        geo=bpy.data.meshes.new_from_object(obj.evaluated_get(graph),depsgraph=graph)
        new=bpy.data.objects.new(obj.name,geo)
        obj.users_collection[0].objects.link(new)
        new.matrix_world=obj.matrix_world
        name=obj.name
        bpy.data.objects.remove(obj,do_unlink=True)
        obj=new
        obj.name=name
    groups={}
    mat=obj.matrix_world.copy()
    for v in obj.data.vertices:
        a,b,k=fn(mat@v.co,v.index)
        for g,w in ((a,1-k),(b,k)):
            if w<=0:continue
            if g not in groups:groups[g]=obj.vertex_groups.new(name=g)
            groups[g].add([v.index],w,'REPLACE')
    obj.parent=rig
    obj.matrix_world=mat
    mod=obj.modifiers.new('Skin','ARMATURE')
    mod.object=rig
    mod.use_deform_preserve_volume=True
    obj.modifiers.move(len(obj.modifiers)-1,0)

def wrap(p,i):
    return ('hips','chest',ease(1.069,1.245,p.z))

def mantle(p,i):
    # Lift the outer shoulder fabric as the arm swings forward.
    k=ease(.144,.261,abs(p.x))*(1-ease(1.28,1.395,p.z))
    return ('chest','upper.L' if p.x>0 else 'upper.R',k*.48)

for o in list(library('Portrait').objects):
    if o.name.startswith('Mira | face'):
        deform(o,lambda p,i:('chest','head',ease(1.425,1.487,p.z)))
    else:rigid(o,'head')
for o in library('Millinery').objects:rigid(o,'head')
for o in library('Hair').objects:
    rigid(o,'head')
    # The lower hair stays editable as curves. Bias motion towards the ends.
    mod=o.modifiers.new('Follow through','HOOK')
    mod.object=rig
    mod.subtarget='locks'
    mod.matrix_inverse=data.bones['locks'].matrix_local.inverted()@o.matrix_world
    mod.center=o.matrix_world.inverted()@V((0,.118,1.204))
    mod.falloff_radius=.394
    mod.falloff_type='SMOOTH'
    mod.vertex_indices_set(list(range(sum(len(sp.points) for sp in o.data.splines))))
for o in library('Travel').objects:
    if not o.parent:rigid(o,'hips' if o.name=='Field kit' else 'boot.'+sideof(o))
for o in list(library('Robes').objects):
    if drape.owns(o):continue
    key=o.name.split('.')[0]
    side=sideof(o)
    if key=='Gathered sleeve':
        def sleeve(p,i):
            u=(i//52)/101
            if u<.32:return ('chest','upper.'+side,ease(.04,.28,u))
            return ('upper.'+side,'fore.'+side,ease(.47,.704,u))
        deform(o,sleeve)
    elif key in ('Vanbrace','Cuff trim','Interlaced cuff'):rigid(o,'fore.'+side)
    elif key in ('Doublet','Surcoat','Darts','Needlework'):deform(o,wrap)
    elif key.startswith('Stud'):rigid(o,'hips' if centre(o).z<1.14 else 'chest')
    elif key in ('Shoulder mantle','Mantle braid','Mantle brocade','Pearl stitch'):deform(o,mantle)
    elif key=='Wool stocking':
        # The studio stockings only bridge the gap above each boot. Limit
        # their hidden tops so bending the knee cannot pierce the coat.
        o.location.z=.337
        o.scale.z=.064
        rigid(o,'boot.'+side)
    else:rigid(o,'chest')
for o in library('Warding').objects:
    if o.name.startswith('Staff'):rigid(o,'staff')
    elif o.name.startswith('Ward'):rigid(o,'focus')
    elif o.name.startswith(('Glove • finger','Glove • seam')):continue
    elif o.name.startswith(('Glove • gathered cuff','Glove • piping')):rigid(o,'fore.'+sideof(o))
    else:rigid(o,'hand.'+sideof(o))
fingers.bind(rig)
drape.bind(rig)
bpy.context.view_layer.update()
print('Bound',len(data.bones),'bones',flush=True)

# Solve each two-link chain analytically before keying local transforms.
# Reach limits preserve limb lengths even with the knees compressed.
def chain(a,b,c,start,end,pole):
    d=(end-start).normalized()
    l1,l2=(a-b).length,(b-c).length
    reach=min((start-end).length,l1+l2-.0003)
    along=(reach**2+l1**2-l2**2)/(2*reach)
    across=sqrt(max(0,l1*l1-along*along))
    bent=(pole-d*d.dot(pole)).normalized()
    mid=start+along*d+across*bent
    finish=start+reach*d
    def link(x,y,p,q):
        rot=(y-x).rotation_difference(q-p).to_matrix().to_4x4()
        return T(p)@rot@T(-x)
    return link(a,b,start,mid),link(b,c,mid,finish),finish

last={}
def key(name,delta):
    bone=rig.pose.bones[name]
    rest=bone.bone.matrix_local
    parent=deltas[bone.parent.name] if bone.parent else ident
    local=rest.inverted()@parent.inverted()@delta@rest
    quat=local.to_quaternion()
    if name in last:quat.make_compatible(last[name])
    last[name]=quat
    bone.rotation_mode='QUATERNION'
    bone.rotation_quaternion=quat
    bone.location=local.translation
    for path in ('location','rotation_quaternion'):
        bone.keyframe_insert(data_path=path,frame=frame,group=name)
    deltas[name]=delta

def pose(f):
    phase=tau*(f-1)/120
    breathe=sin(phase*2)
    lift=span(f,5,21,23,31)
    charge=span(f,22,44,49,63)
    drive=span(f,48,63,82,111)
    impact=bell(f,32,6)
    recovery=bell(f,90,11)
    snap=bell(f,62,6)
    push=span(f,50,62,81,111)
    key('root',ident)
    offset=V((-.037*lift-.055*charge+.073*drive,
              .03*lift+.025*charge-.098*drive,
              -.013+.011*lift-.089*charge-.039*impact-.047*drive+.008*recovery+.002*breathe))
    hips=T(offset)@pivot(hip,rotation(z=6*charge-8*drive))
    key('hips',hips)
    spine=rotation(.75*breathe-5*lift+7*impact-5*charge+12*drive+3*snap,
                   -3*lift-6*charge+4*drive,9*charge-13*drive)
    chest=hips@pivot(rib,spine)
    key('chest',chest)
    # Keep sight on the target through the counter-rotation of the ribcage.
    gaze=rotation(1.1*breathe-5*lift+6*impact+3*charge-4*drive,
                  2*sin(phase)-5*charge, -5*lift+4*charge+7*drive)
    head=T(chest@neck)@gaze@T(-neck)
    key('head',head)
    key('locks',head@pivot((0,0,1.55),rotation(2*sin(phase*3)+5*bell(f,36,8)-8*bell(f,67,9)+4*recovery,
                                              3*sin(phase*2)-6*bell(f,71,12),2*breathe)))
    for side in ('L','R'):
        step=span(f,14,29,93,110) if side=='L' else 0
        liftfoot=(bell(f,21,7)+bell(f,101,8))*.057 if side=='L' else 0
        shoe=T((step*.049,-step*.098,liftfoot))@pivot(ankles[side],rotation(z=18*step))
        upper,lower,toe=chain(thighs[side],knees[side],ankles[side],hips@thighs[side],shoe@ankles[side],
                              V((.25 if side=='L' else -.25,-1,0)))
        key('thigh.'+side,upper)
        key('shin.'+side,lower)
        key('boot.'+side,shoe)
    # Contact is locked in world space through brace, release and recoil.
    plant=span(f,10,30,95,116)
    base=staff_base.lerp(V((-.428,-.308,0)),plant)
    base.z=.181*span(f,6,22,23,30)+.035*bell(f,104,10)
    staff=T(base)@rotation(6*lift,-5*lift,0)@T(-staff_base)
    wrist=staff@wrists['R']
    upper,lower,end=chain(shoulders['R'],elbows['R'],wrists['R'],chest@shoulders['R'],wrist,V((-.76,.55,-1)))
    assert (end-wrist).length<.001,(f,'staff hand out of reach',end-wrist)
    key('upper.R',upper)
    key('fore.R',lower)
    key('hand.R',staff)
    key('staff',staff)
    wrist=wrists['L']+V((.041*lift,-.038*lift,.011*breathe+.07*lift-.079*impact))
    wrist=wrist.lerp(V((.193,-.319,1.164)),charge)
    wrist=wrist.lerp(V((.536,-.604,1.215)) + V((.018,-.025,.02))*snap,push)
    upper,lower,end=chain(shoulders['L'],elbows['L'],wrists['L'],chest@shoulders['L'],wrist,V((.86,.35,-1)))
    key('upper.L',upper)
    key('fore.L',lower)
    # Rotate the palm from cradling the focus to a forward, fingers-up stop.
    roll=span(f,39,60,83,106)
    hand=T(end)@rotation(-6*lift+6*charge-33*push,0,-19*charge+17*push)@M.Rotation(radians(151*roll),4,(wrists['L']-elbows['L']).normalized())@T(-wrists['L'])
    key('hand.L',hand)
    center=end+(orb-wrists['L']) + V((.008*sin(phase*3),0,.013*breathe+.009*lift))
    center=center.lerp(end+V((.118,-.142,.054)),push)
    key('focus',T(center)@rotation(0,0,360*(f-1)/120)@T(-orb))
    fingers.pose(rig,frame)
    drape.pose(rig,frame)
    return center

samples={}
for frame in range(1,122):
    deltas={}
    samples[frame]=pose(1+(frame-1)%120)
rig.animation_data.action.name='Mira | Brace and project'
for f,label in [(1,'Breathe'),(21,'Raise'),(30,'Plant'),(47,'Brace'),(62,'Drive'),(76,'Hold'),(96,'Release'),(114,'Settle')]:
    scene.timeline_markers.new(label,frame=f)
print('Keys baked',flush=True)

seal=ward.build_ward(scene,samples)
# Keep bloom restricted to the bright spell filaments.
comp=bpy.data.node_groups.new('Ward | glow','CompositorNodeTree')
scene.compositing_node_group=comp
comp.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
layers=comp.nodes.new('CompositorNodeRLayers')
glow=comp.nodes.new('CompositorNodeGlare')
glow.inputs['Type'].default_value='Fog Glow'
glow.inputs['Threshold'].default_value=1.65
glow.inputs['Strength'].default_value=.86
glow.inputs['Size'].default_value=.55
glow.inputs['Saturation'].default_value=1.34
output=comp.nodes.new('NodeGroupOutput')
layers.location.x=-340
output.location.x=340
comp.links.new(layers.outputs['Image'],glow.inputs['Image'])
comp.links.new(glow.outputs['Image'],output.inputs['Image'])

def camera(name,direction,target,scale):
    cam=bpy.data.cameras.new(name)
    ob=bpy.data.objects.new(name,cam)
    library('Studio').objects.link(ob)
    ob.location=V(target)+V(direction)
    ob.rotation_euler=(-V(direction)).to_track_quat('-Z','Y').to_euler()
    if scale:
        cam.type='ORTHO'
        cam.ortho_scale=scale
    else:cam.lens=52
    return ob

follow=camera('05 | Staff and ward',(-.89,-5.49,.91),(.274,-.34,1.04),None)
high=camera('06 | Guild angle',(-2.1,-4.96,4.36),(.265,-.41,1.02),4.23)
scene.camera=follow
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        sp=a.spaces.active
        sp.overlay.show_overlays=False
        sp.region_3d.view_perspective='CAMERA'
        sp.shading.color_type='MATERIAL'
scene.render.film_transparent=False
scene.sync_mode='FRAME_DROP'
scene['Preview']='1–120 at 24 fps. Frame 121 closes the loop. Cameras 05 and 06.'
bpy.context.preferences.filepaths.save_version=0
if 'save' in args:
    path=here/'Mira-Ward.blend'
    if path.exists():
        raise FileExistsError(path)
    bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
else:
    path=log/'preview.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
