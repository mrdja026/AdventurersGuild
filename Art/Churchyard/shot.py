"""G122. Fit the Rogue and bow on a background copy of the G120 field."""
from pathlib import Path
import json
from math import pi, sin, sqrt
import zipfile

import bmesh
import bpy
from mathutils import Vector as V, Matrix, Quaternion as Q

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
out = yard/'Wizbang'
out.mkdir(exist_ok=True)
s = bpy.context.scene
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Gnasher/Ward.blend'
assert s.name=='Crossfire | The last ward'
s.name = 'Crossfire | Marked shot'
text = bpy.data.texts['Round · events.json']
record = json.loads(text.as_string())
event = record['actions'][3]
assert (event['actor'],event['target'],event['release'],event['impact'])==(8,3,367,380)
target = V(event['strike'])
root = s.objects['Wizbang']
col = root.users_collection[0]
path = {}
for f in range(298,345):
    s.frame_set(f)
    path[f] = root.matrix_world.translation.copy()
s.frame_set(1)
# Keep the original travel samples. Stance and facing now come from the new rig.
root.animation_data_clear()
root.matrix_basis = Matrix.Identity(4)
for f,pos in path.items():
    root.location = pos
    root.keyframe_insert('location',frame=f)
for o in list(root.children_recursive):
    bpy.data.objects.remove(o,do_unlink=True)
with bpy.data.libraries.load(str(yard/'Retarget/Motion.blend')) as (a,b):
    b.collections = ['Rogue']
rogue = b.collections[0]
col.children.link(rogue)
for ob in list(rogue.objects):
    if ob.name in ('knife_geo','shield_geo','allGeo'):
        bpy.data.objects.remove(ob,do_unlink=True)
rig = rogue.objects['Rogue | motion']
rig.name = 'Wizbang | Rogue'
rig.animation_data_clear()
rig.parent = root
rig.matrix_basis = Matrix.Scale(.01,4)
rig.hide_set(True)
mask = rogue.objects['head_geo'].data.materials[0].node_tree
eyes = mask.nodes.new('ShaderNodeTexImage')
eyes.image = bpy.data.images.load(str(yard/'Retarget/Inputs/rogueCH_Head_Emiss.1001.png'))
eyes.image.pack()
shader = next(n for n in mask.nodes if n.type=='BSDF_PRINCIPLED')
mask.links.new(eyes.outputs[0],shader.inputs['Emission Color'])
shader.inputs['Emission Strength'].default_value = 1.35
for b in rig.pose.bones:
    b.matrix_basis = Matrix.Identity(4)
    b.rotation_mode = 'QUATERNION'

def prop(name,data,parent=None):
    o = bpy.data.objects.new('Wizbang | '+name,data)
    col.objects.link(o)
    o.parent = parent
    return o

def paint(name,color,metal=0):
    m = bpy.data.materials.new('Yew | '+name)
    m.diffuse_color = (*color,1)
    bs = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value = (*color,1)
    bs.inputs['Metallic'].default_value = metal
    bs.inputs['Roughness'].default_value = .39 if metal else .62
    return m

# The package points at different filenames. Read only the named model and maps.
with zipfile.ZipFile(yard/'SourceModels/rigged-bow-arrow.zip') as z:
    fbx = z.extract('source/bow.fbx',out)
    maps = {k:z.extract('textures/WoodQuarteredChiffon001_'+k+'_1K.jpeg',out)
            for k in ('COL','NRM')}
old = set(s.objects)
bpy.ops.wm.fbx_import(filepath=fbx)
s.render.fps,s.render.fps_base = 24,1
assets = {o.name:o for o in set(s.objects)-old}
bow,wood,handle = [assets[k] for k in ('Armature','Cylinder','Cylinder.001')]
# Reuse the broadhead, quills and hit sparks already in this replay.
bpy.data.objects.remove(assets['Cone'],do_unlink=True)
arrow = s.objects['Arrow | Broadhead']
arrow.animation_data_clear()
yew = paint('Heartwood',(.32,.105,.034))
tree = yew.node_tree
bs = next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
for key,file in maps.items():
    tex = tree.nodes.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load(file)
    tex.image.pack()
    if key=='COL':
        stain = tree.nodes.new('ShaderNodeMixRGB')
        stain.blend_type = 'MULTIPLY'
        stain.inputs[0].default_value = 1
        stain.inputs[2].default_value = (.275,.112,.051,1)
        tree.links.new(tex.outputs[0],stain.inputs[1])
        tree.links.new(stain.outputs[0],bs.inputs['Base Color'])
    else:
        tex.image.colorspace_settings.name = 'Non-Color'
        normal = tree.nodes.new('ShaderNodeNormalMap')
        normal.inputs['Strength'].default_value = .42
        tree.links.new(tex.outputs[0],normal.inputs['Color'])
        tree.links.new(normal.outputs[0],bs.inputs['Normal'])
brass = paint('Worn brass',(.48,.235,.065),.71)
linen = paint('Waxed linen',(.74,.52,.28))
leather = paint('Oxblood',(.105,.026,.012))
for ob,name in [(bow,'Bow rig'),(wood,'Yew'),(handle,'Leather grip')]:
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    col.objects.link(ob)
    ob.name = 'Wizbang | '+name
    if ob!=bow:
        for i,m in enumerate([yew,linen,brass if ob==wood else leather]):
            ob.data.materials[i] = m
bow.hide_set(True)
# Sample the maker's limb motion and the two string loops before retiming it.
samples = {}
for f in range(1,27):
    s.frame_set(f)
    mesh = wood.evaluated_get(bpy.context.evaluated_depsgraph_get())
    ids = {i for p in mesh.data.polygons if p.material_index==1 for i in p.vertices}
    pts = [mesh.matrix_world@mesh.data.vertices[i].co for i in ids]
    def loop(sign):
        ring = [p for p in pts if p.z*sign>2]
        return sum(ring,V())/len(ring)
    samples[f] = ({b.name:b.matrix_basis.copy() for b in bow.pose.bones},loop(1),loop(-1))
bow.animation_data_clear()
bow.parent = root
bow.rotation_mode = 'QUATERNION'
bow.scale = (.256,)*3
bm = bmesh.new()
bm.from_mesh(wood.data)
bmesh.ops.delete(bm,geom=[v for v in bm.verts if all(p.material_index==1 for p in v.link_faces)],context='VERTS')
bm.to_mesh(wood.data)
bm.free()
# Replace the short original center draw with a full-length serving.
curve = bpy.data.curves.new('Linen','CURVE')
curve.dimensions = '3D'
curve.bevel_depth = .0075
curve.bevel_resolution = 2
curve.materials.append(linen)
line = curve.splines.new('POLY')
line.points.add(2)
string = prop('Serving',curve,bow)
bpy.data.orphans_purge(do_recursive=True)

Z = V((0,0,1))
Y = V((0,1,0))
X = V((1,0,0))
def ease(f,a,b):
    x = min(1,max(0,(f-a)/(b-a)))
    return x*x*(3-2*x)

def yaw(a):
    return Q(Z,a)

def basis(forward,up):
    x = forward.normalized()
    y = up.cross(x).normalized()
    return Matrix((x,y,x.cross(y))).transposed().to_quaternion()

def key(ob,*names):
    for name in names:
        ob.keyframe_insert(name,frame=f)

def position(frame):
    return path[min(344,max(298,frame))]

def angle(frame):
    return pi/3*(1-ease(frame,315,328))

# Bone transforms below are absolute rest-to-pose rotations in armature axes.
rest = {b.name:b.head_local*.01 for b in rig.data.bones}
previous = {}
def point(name):
    if name in loc:
        return loc[name]
    parent = rig.data.bones[name].parent.name
    loc[name] = point(parent)+rotation(parent)@(rest[name]-rest[parent])
    return loc[name]

def rotation(name):
    while name not in rot:
        name = rig.data.bones[name].parent.name
    return rot[name]

def pose():
    for name,delta in rot.items():
        bone = rig.pose.bones[name]
        base = bone.bone.matrix_local.to_quaternion()
        parent = rotation(bone.parent.name) if bone.parent else Q()
        q = base.inverted()@parent.inverted()@delta@base
        if name in previous and previous[name].dot(q)<0:
            q.negate()
        previous[name] = q
        bone.rotation_quaternion = q
        key(bone,'rotation_quaternion')
        if name=='pelvis':
            bone.location = base.inverted()@((loc[name]-rest[name])*100)
            key(bone,'location')

def solve(a,b,c,goal,pole):
    start = point(a)
    ray = goal-start
    axis = ray.normalized()
    u,v = rest[b]-rest[a],rest[c]-rest[b]
    length = min(ray.length,u.length+v.length-.0001)
    along = (length**2+u.length_squared-v.length_squared)/(2*length)
    bend = (pole-axis*axis.dot(pole)).normalized()
    joint = axis*along+bend*sqrt(max(0,u.length_squared-along**2))
    # Match the plane of the elbow and knee to avoid twisting the sleeves.
    plane = u.cross(v)
    normal = joint.cross(axis)
    for name,orig,dst in [(a,u,joint),(b,v,axis*length-joint)]:
        rot[name] = basis(dst,normal)@basis(orig,plane).inverted()
    return (point(c)-goal).length

def foot(frame,side):
    sign = 1 if side=='l' else -1
    # Fixed footholds straddle the turn. The final two are open to the target.
    marks = [(299,position(299)+yaw(angle(299))@V((0,-sign*.145,.086)),angle(299)-pi/2)]
    for t in range(305 if sign<0 else 311,343,12):
        if t>=335:
            marks.append((t,position(342)+V((-.225*sign,-.025*sign,.086)),pi+.50+.36*sign))
        else:
            marks.append((t,position(t+3)+yaw(angle(t+3))@V((0,-sign*.116,.086)),angle(t+3)-pi/2))
    for (a,p,r),(b,q,t) in zip(marks,marks[1:]):
        if frame<=b:
            w = ease(frame,b-6,b)
            return p.lerp(q,w)+Z*(.115*sin(pi*w)),yaw(r).slerp(yaw(t),w)
    return marks[-1][1],yaw(marks[-1][2])

def fingers(side,anchor,direction,vertical,open_hand):
    hand = 'hand_'+side
    def digit(k):
        return rest[k+'_'+side]
    forward = (digit('middle_01')-rest[hand]).normalized()
    up = digit('index_01')-digit('pinky_01')
    palm = basis(direction,vertical)@basis(forward,up).inverted()
    rot[hand] = palm
    sign = 1 if side=='l' else -1
    inward = forward.cross(up).normalized()*sign
    # Curl the fingers around the stave, or hook the serving at the nock.
    for digit_name in ('index','middle','ring','pinky'):
        for i,bend in enumerate((.73,1.99,2.97),1):
            k = digit_name+'_0'+str(i)+'_'+side
            bend *= 1-.83*open_hand
            axis = forward.cross(inward).normalized()
            rot[k] = palm@Q(axis,bend)
    offset = forward*(.094 if sign==1 else .098)+inward*.020
    return anchor-palm@offset

duration = 13/24
gravity = Z*9.81
full = V((.032,.176,1.55))
aim = (target-position(367)-full+.5*duration**2*gravity).normalized()
tip = position(367)+full+aim*.77
velocity = (target-tip)/duration+.5*duration*gravity
event['origin'] = list(tip-aim*.12)
text.clear()
text.write(json.dumps(record,indent=2))
frames = range(298,408)
for f in frames:
    origin = position(f)
    turn = yaw(angle(f))
    settle = ease(f,327,343)
    run = ease(f,299,306)*(1-ease(f,333,343))
    lift = ease(f,339,357)*(1-ease(f,377,399))
    draw = ease(f,346,361)
    relax = ease(f,367,368)
    recoil = ease(f,367,370)*(1-ease(f,370,380))
    tension = draw*(1-relax)
    sway = run*sin((f-299)*pi/6)
    feet = {k:foot(f,k) for k in 'lr'}
    hip = turn@yaw(-pi/2-(pi/2-.56)*settle)
    center = turn@V((-.035*run,.032*sway,.935-.045*run-.019*abs(sway)+.013*lift))
    for k,(p,_) in feet.items():
        h = center+hip@(rest['thigh_'+k]-rest['pelvis'])
        l = (h-(p-origin)).xy.length
        center.z = min(center.z,p.z+.024+sqrt(max(.1,.853**2-l*l)))
    rot,loc = {'pelvis':hip},{'pelvis':center}
    for k,(p,r) in feet.items():
        solve('thigh_'+k,'calf_'+k,'foot_'+k,p-origin,r@(-Y))
        rot['foot_'+k] = r
    chest = turn@yaw(-pi/2-(pi/2-.63+.37*lift)*settle+.09*sway)
    head = turn@yaw(-pi/2-.24*settle)@Q(X,.07*lift-.07*run)
    for i in range(1,6):
        rot['spine_0'+str(i)] = hip.slerp(chest,i/5)@Q(X,-.22*run*i/5)
    for j,k in enumerate(('neck_01','neck_02','head')):
        rot[k] = chest.slerp(head,(j+1)/3)
    # Keep the shaft against the arrow shelf as the bow rises.
    low = V((-.26+.063*sway,.243*settle+.018,1.169+.025*sway-.035*run))
    nock = turn@low.lerp(full-X*(.19*(1-draw)),lift)
    direction = turn@V((-.97,-.12*run,-.24+.036*sway)).normalized().lerp(aim,lift).normalized()
    cant = -.57*(1-lift)-.07*lift+.08*recoil
    orientation = basis(-direction,Z)@Q(X,cant)
    up = orientation@Z
    depth = .12+.612*tension-.019*recoil
    grip = nock+direction*depth+orientation@V((0,.034,-.066))
    if f>367:
        grip += direction*(.612*lift+.026*recoil)
        nock = grip-direction*depth-orientation@V((0,.034,-.066))
    if f==368:
        # The string is still pushing the shaft on its first frame of travel.
        t = 1/24
        nock = tip+t*velocity-.5*t*t*gravity-(velocity-t*gravity).normalized()*.77-origin
    sample = 1+round(13*draw) if f<361 else min(26,14+f-361)
    bones,top,bottom = samples[sample]
    for b in bow.pose.bones:
        b.matrix_basis = bones[b.name]
        key(b,'location','rotation_quaternion','scale')
    bow.location = grip
    bow.rotation_quaternion = orientation
    key(bow,'location','rotation_quaternion')
    for pt,p in zip(line.points,(top,orientation.inverted()@(nock-grip)/.256,bottom)):
        pt.co = (*p,1)
        key(pt,'co')
    if f<=367:
        arrow.location = origin+nock+direction*.77
        arrow.rotation_quaternion = direction.to_track_quat('Z','Y')
    elif f<=380:
        t = (f-367)/24
        arrow.location = tip+t*velocity-.5*t*t*gravity
        arrow.rotation_quaternion = (velocity-t*gravity).to_track_quat('Z','Y')
    arrow.scale = (.56,.56,1) if f<=381 else (0,)*3
    key(arrow,'location','rotation_quaternion','scale')
    # On release the draw hand continues back to the ear before dropping.
    post = full+V((.108,.025,.008))*ease(f,367,371)
    right = nock if f<=367 else post.lerp(V((-.048,.328,1.026)),ease(f,372,397))
    for k,anchor,pole in [('l',grip,V((.05,-.31,-.78))),('r',right,V((.46+.47*lift,.96-.64*lift,-.56+.81*lift)))]:
        is_left = k=='l'
        wrist = fingers(k,anchor,direction if is_left else turn@V((-1,-.16,-.43*(1-lift))),
                        up if is_left else Z,0 if is_left else ease(f,367,370))
        error = solve('upperarm_'+k,'lowerarm_'+k,'hand_'+k,wrist,turn@pole)
        if error>.002:
            print('Reach',f,k,round(error,4))
    pose()
rig.animation_data.action.name = 'Rogue • Marked shot'
bow.animation_data.action.name = 'Yew • Draw and release'

# Extend the existing set behind the reverse angle with linked scenery.
village = next(c for c in s.collection.children if c.name.startswith('01 '))
for ob in list(village.objects):
    if ob.name.startswith('North row'):
        back = ob.copy()
        back.name = ob.name.replace('North','South')
        village.objects.link(back)
        back.matrix_world = Matrix.Translation((3,-2,0))@Matrix.Rotation(pi,4,'Z')@ob.matrix_world
for ob in s.objects:
    if ob.get('Unit') in (0,1,2,4,6,7):
        for part in ob.children_recursive:
            part.visible_camera = False
            part.visible_shadow = False
            part.visible_diffuse = part.visible_glossy = False
            part.hide_set(True)
camera = prop('Marked shot',bpy.data.cameras.new('Marked shot'))
s.camera = camera
camera.data.lens = 54
camera.data.passepartout_alpha = 1
camera.data.dof.use_dof = True
camera.data.dof.aperture_fstop = 3.8
for f in range(329,408):
    a = ease(f,331,368)
    at = position(f)+V((-.18-.012*a,.115,1.005+.476*a))
    eye = at+V((-2.21+.68*a,4.36-1.03*a,1.15-.77*a))
    if 370<=f<378:
        t = (f-367)/24
        at = tip+t*velocity-.5*t*t*gravity+V((.21,0,0))
        eye = at+V((-.58,2.39,.68-.045*(f-370)))
    elif f>=378:
        w = ease(f,378,402)
        at = target+V((-.14*w,0,-.103-.074*w))
        eye = at+V((1.35+.4*w,3.66+.46*w,.53))
    camera.location = eye
    camera.rotation_euler = (at-eye).to_track_quat('-Z','Y').to_euler()
    key(camera,'location','rotation_euler')
    camera.data.dof.focus_distance = (at-eye).length
    key(camera.data,'dof.focus_distance')

for name,p,energy,color in [('Bounce',(-1.8,1.9,2.5),98,(1,.81,.63)),('Edge',(.6,-1.7,2.7),172,(.7,.84,1))]:
    light = bpy.data.lights.new(name,'AREA')
    light.energy,light.size,light.color = energy,2.2,color
    ob = prop(name,light,root)
    ob.location = p
    ob.rotation_euler = (Z*1.4-V(p)).to_track_quat('-Z','Y').to_euler()
s.frame_preview_start,s.frame_preview_end = 331,403
for f,label in [(361,'Anchor'),(367,'Loose'),(380,'Marked shot • Mira')]:
    s.timeline_markers.new(label,frame=f)
s.frame_set(365)
s['Playback'] = 'Space plays frames 331–403. Other fighters are hidden for this angle. Use Final.blend for the original round.'
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp = area.spaces.active
            sp.camera = camera
            sp.region_3d.view_perspective = 'CAMERA'
            sp.overlay.show_overlays = False
            sp.shading.color_type = 'TEXTURE'
bpy.context.view_layer.objects.active = camera
bpy.context.preferences.filepaths.save_version = 0
s.render.filepath = '//Frames/shot-'
print('Unpacked',[(i.name,i.filepath) for i in bpy.data.images if i.source=='FILE' and not i.packed_file])
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Shot.blend'),compress=False)

