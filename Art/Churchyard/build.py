"""Local isolated Crossfire scene. Run from the project root in background Blender."""
from pathlib import Path
import bpy, bmesh, math, sys, zipfile, random, json
import numpy as np
import xml.etree.ElementTree as ET
from mathutils import Vector
from math import sin,cos,pi
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
import layout as field
field.verify()
root=here.parents[1]
assert root==Path.cwd() and (root/'Game_Decisions.json').exists()
assert bpy.app.background and not bpy.data.filepath
out=root/'Unity/Logs/Churchyard'
out.mkdir(exist_ok=True,parents=True)
sources=Path.home()/'Downloads'
random.seed(111)
u=random.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
def collection(name):
    c=bpy.data.collections.new(name)
    s.collection.children.link(c)
    return c
place=collection('01   |   Old village')
earth=collection('02   |   Meadow')
blocks=collection('03   |   Crossfire obstacles')
ink=collection('04   |   Hexes and sample route')
stage=collection('05   |   Lighting and views')
def obj(c,n,data):
    o=bpy.data.objects.new(n,data)
    c.objects.link(o)
    return o
def mesh(c,n,v,f,m,uv=None):
    me=bpy.data.meshes.new(n)
    me.from_pydata(v,[],f)
    me.materials.append(m)
    if uv is not None:
        layer=me.uv_layers.new()
        for l in me.loops: layer.data[l.index].uv=uv[l.vertex_index]
    me.update()
    return obj(c,n,me)
def mat(name,color,light=0):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    m.diffuse_color=(*color,1)
    b.inputs['Base Color'].default_value=m.diffuse_color
    b.inputs['Roughness'].default_value=.85
    if light:
        b.inputs['Emission Color'].default_value=m.diffuse_color
        b.inputs['Emission Strength'].default_value=light
    return m
def tex(m,file,slot='Base Color'):
    t=m.node_tree
    a=t.nodes.new('ShaderNodeTexImage')
    a.image=bpy.data.images.load(str(file),check_existing=True)
    a.location=(-630,len(t.nodes)*-310+900)
    b=t.nodes.get('Principled BSDF')
    if slot!='Base Color': a.image.colorspace_settings.name='Non-Color'
    if slot=='Normal':
        d=t.nodes.new('ShaderNodeNormalMap')
        d.location=(-280,-450)
        t.links.new(a.outputs[0],d.inputs['Color'])
        a=d
    t.links.new(a.outputs[0],b.inputs[slot])

# Read only the named binary buffers and the rear row of triangles.
p=sources/'re4-village-map'
with zipfile.ZipFile(p/'source/re4_village_8mb.zip') as z:
    doc=json.loads(z.read('scene.gltf'))
    raw=z.read('scene.bin')
def read(i):
    a=doc['accessors'][i]
    b=doc['bufferViews'][a['bufferView']]
    n={'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]
    return np.frombuffer(raw,{5125:'<u4',5126:'<f4'}[a['componentType']],a['count']*n,
        b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
for i,m in enumerate(doc['meshes'][:97]):
    part=m['primitives'][0]
    a=part['attributes']
    v=read(a['POSITION'])
    faces=read(part['indices']).reshape(-1,3)
    x,h,z=v[faces].mean(axis=1).T
    faces=faces[(x>-5)&(x<25)&(z<-12.3)&(h>.08)&(v[faces][:,:,2].max(axis=1)<-11.8)]
    if len(faces)==0: continue
    ids,f=np.unique(faces,return_inverse=True)
    x,h,z=v[ids].T
    vertices=np.stack([(x-10)*.85,5.65-(z+12.3)*.85,h*.85-.08],axis=1)
    uv=read(a['TEXCOORD_0'])[ids].copy()
    uv[:,1]=1-uv[:,1]
    m=mat('Village %02d'%i,(.25,.18,.12))
    info=doc['materials'][part['material']]['pbrMetallicRoughness']
    if 'baseColorTexture' in info:
        src=doc['textures'][info['baseColorTexture']['index']]['source']
        name=doc['images'][src]['uri']
        file=out/('village-%03d.png'%i)
        with zipfile.ZipFile(p/'source/re4_village_8mb.zip') as z:
            file.write_bytes(z.read(name))
        tex(m,file)
    mesh(place,'North row %02d'%i,vertices.tolist(),f.reshape(-1,3).tolist(),m,uv)

p=sources/'grave-stones'
with zipfile.ZipFile(p/'source/model.zip') as z:
    stones=ET.fromstring(z.read('model/model.dae')).findall('.//{*}mesh')
grave=mat('Weathered monuments',(.45,.39,.33))
for file,slot in [('albedo.jpeg','Base Color'),('normal.png','Normal'),('roughness.jpeg','Roughness')]:
    tex(grave,p/'textures'/('Graves_'+file),slot)
def marker(i,x,y,height,c):
    d=stones[i]
    arrays=d.findall('.//{*}float_array')
    v=np.fromstring(arrays[0].text,sep=' ').reshape(-1,3)
    uv=np.fromstring(arrays[-1].text,sep=' ').reshape(-1,2)
    faces=np.fromstring(d.find('.//{*}p').text,sep=' ',dtype=int).reshape(-1,3)
    v=(v-(v.min(axis=0)+v.max(axis=0))/2)*height/np.ptp(v[:,1])
    v=v[:,[2,0,1]]
    v[:,0]*=-1
    v[:,1]*=-1
    o=mesh(c,'Gravestone %d'%i,v.tolist(),faces.tolist(),grave,uv)
    o.location=(x,y,height/2-.05)
    o.rotation_euler.z=u(-.25,.25)
    return o
for q,i,h in [(-1,3,1.25),(0,4,1.72),(1,5,1.39)]:
    marker(i,q*1.56,0,h,blocks)
for x,y,i,h in [(-9.5,3,6,1.85),(-9.8,1.6,3,1.3),(9.4,-2,4,1.6),(9.6,-.7,5,1.3),(-6.8,5.8,1,3),(7.4,5.7,2,2.5)]:
    marker(i,x,y,h,place)


def terrain(name,colors,scale,strength):
    m=mat(name,colors[1])
    t=m.node_tree
    b=t.nodes.get('Principled BSDF')
    n=t.nodes.new('ShaderNodeTexNoise')
    n.location=(-740,200)
    n.inputs['Scale'].default_value=scale
    n.inputs['Detail'].default_value=9
    n.inputs['Roughness'].default_value=.71
    a=t.nodes.new('ShaderNodeTexCoord')
    a.location=(-970,200)
    t.links.new(a.outputs['Object'],n.inputs['Vector'])
    r=t.nodes.new('ShaderNodeValToRGB')
    r.location=(-420,200)
    r.color_ramp.elements.new(.49)
    for el,pos,col in zip(r.color_ramp.elements,[.32,.49,.62],colors):
        el.position=pos
        el.color=(*col,1)
    t.links.new(n.outputs[0],r.inputs[0])
    t.links.new(r.outputs[0],b.inputs[0])
    d=t.nodes.new('ShaderNodeBump')
    d.location=(-410,-90)
    d.inputs['Strength'].default_value=.52
    d.inputs['Distance'].default_value=strength
    t.links.new(n.outputs[0],d.inputs['Height'])
    t.links.new(d.outputs[0],b.inputs['Normal'])
    return m
soil=terrain('Worn heath',[(.034,.045,.012),(.135,.106,.064),(.33,.26,.16)],.62,.075)
flint=terrain('Split limestone',[(.027,.023,.019),(.16,.155,.14),(.44,.41,.31)],3.7,.025)
mesh(earth,'Church path',[(-20,-20,0),(20,-20,0),(20,20,0),(-20,20,0)],[(0,1,2,3)],soil)
def rock(x,y,r,c,high=1):
    bm=bmesh.new()
    bmesh.ops.create_icosphere(bm,subdivisions=3,radius=1)
    for v in bm.verts:
        a,b,d=v.co
        k=u(.93,1.05)
        v.co=(r*k*(max(-.83,min(.81,a))+.1*d),r*k*max(-.72,min(.65,b)),
            high*r*k*min(.91+.27*a,.69-.12*b,d+.28))
    bm.normal_update()
    me=bpy.data.meshes.new('Lichen')
    bm.to_mesh(me)
    bm.free()
    me.materials.append(flint)
    o=obj(c,'Flint',me)
    o.location=(x,y,0)
    o.rotation_euler.z=u(-pi,pi)
    return o
for a in sorted(field.rocks):
    x,y=field.point(a)
    rock(x+.055,y-.036,.65,blocks,1.98)
    rock(x+.36,y-.34,.29,blocks,1.55)
for _ in range(95):
    x,y=u(-11,11),u(-7.5,6)
    if abs(x)>9 or abs(y)>5.35:
        size=min(u(.16,.82),max(abs(x)-8.62,abs(y)-5))
        rock(x,y,size,earth)
for _ in range(270):
    rock(u(-10,10),u(-6,6),u(.013,.082),earth,.53)

# Uneven tussocks and straw around the paths and old stone footings.
for i,col in enumerate([(.12,.139,.034),(.28,.225,.056),(.061,.083,.016),(.4,.3,.11)]):
    v,f=[],[]
    for _ in range(1650):
        x,y=u(-11,11),u(-7.5,7)
        rim=abs(x)>8.4 or abs(y)>4.85 or (abs(x)<2.3 and abs(y)<.47) or min(math.dist((x,y),field.point(a)) for a in field.rocks)<.89
        if not rim and u(0,1)>.15:continue
        size=u(.1,.43) if rim else u(.03,.092)
        for _ in range(16):
            a=u(0,2*pi)
            dx,dy=cos(a)*size,sin(a)*size
            b=u(.04,.56)
            px,py=x+b*dx,y+b*dy
            h=size*u(.48,1.27)
            k=len(v)
            v.extend([(px-.042*dy,py+.042*dx,0),(px+.042*dy,py-.042*dx,0),
                (px+.32*dx+.03*dy,py+.32*dy-.03*dx,.63*h),
                (px+.32*dx-.03*dy,py+.32*dy+.03*dx,.63*h),(px+.78*dx,py+.78*dy,h)])
            f.extend([(k,k+1,k+2,k+3),(k+3,k+2,k+4)])
    mesh(earth,'Sedge',v,f,mat('Sedge',col))

def cylinder(name,x,y,z,r,h,m):
    v=[(x+r*sin(i*pi/6),y+r*cos(i*pi/6),k) for k in [z,z+h] for i in range(12)]
    f=[(i,i+12,(i+1)%12+12,(i+1)%12) for i in range(12)]
    mesh(earth,name,v,f+[tuple(reversed(range(12,24)))],m)
wax=mat('Tallow',(.86,.64,.35))
flame=mat('Flame',(1,.48,.08),11)
for x,y,h in [(-.43,-.41,.21),(-.54,-.29,.14),(.46,-.43,.16),(-1.91,-.32,.19),(1.89,-.32,.15)]:
    cylinder('Votive',x,y,0,.057,h,wax)
    cylinder('Fire',x,y,h,.017,.055,flame)

# Clumps of low heath flowers punctuate the rough border.
for color in [(.46,.16,.42),(.75,.52,.70),(.84,.72,.32)]:
    v,f=[],[]
    for _ in range(38):
        x,y=random.choice([(u(-10,10),random.choice([-1,1])*u(5.22,6.4)),
                           (random.choice([-1,1])*u(8.9,10.3),u(-6,6))])
        for j in range(22):
            px,py=x+u(-.33,.33),y+u(-.33,.33)
            h=u(.11,.35)
            k=len(v)
            v.extend([(px-.007,py,0),(px+.007,py,0),(px+.012,py,h),(px-.012,py,h)])
            f.append((k,k+1,k+2,k+3))
            for i in range(5):
                a=i*2*pi/5
                dx,dy=cos(a)*.033,sin(a)*.033
                k=len(v)
                v.extend([(px,py,h),(px+dx+.53*dy,py+dy-.53*dx,h+.022),
                          (px+dx-.53*dy,py+dy+.53*dx,h+.022)])
                f.append((k,k+1,k+2))
    mesh(earth,'Heather',v,f,mat('Bells',color))

def line(name,paths,width,m):
    d=bpy.data.curves.new(name,'CURVE')
    d.dimensions='3D'
    d.bevel_depth=width
    d.bevel_resolution=1
    d.materials.append(m)
    for pts in paths:
        sp=d.splines.new('POLY')
        sp.points.add(len(pts)-1)
        for p,v in zip(sp.points,pts):p.co=(*v,1)
    return obj(ink,name,d)
def ring(h,r=.84,z=.032,n=6):
    x,y=field.point(h)
    return [(x+r*sin(a*2*pi/n),y+r*cos(a*2*pi/n),z) for a in range(n+1)]
jade=mat('Mint',(.07,.94,.68),2.1)
gold=mat('Honey',(.95,.43,.059),1.2)
red=mat('Vermilion',(.98,.105,.048),1.4)
line('Footing',[ring(a,.896) for a in sorted(field.free)],.009,mat('Bone',(.49,.42,.28),.23))
line('Cover and rocks',[ring(a) for a in sorted(field.rocks|field.cover)],.019,gold)
for group,color in [(field.heroes-{field.route[0]},jade),(field.band,red)]:
    line('Deployment',[ring(h,.34,.058,36) for h in sorted(group)],.028,color)
actor=line('Rogue • sample move',[ring((0,0),.34,.058,36)],.038,jade)
s.frame_start=1
s.frame_end=96
s.render.fps=24
for step,h in enumerate(field.route):
    actor.location=(*field.point(h),0)
    frame=step*24+1
    s.timeline_markers.new('Step %d'%step,frame=frame)
    for t in [frame,frame+8]:
        actor.keyframe_insert('location',frame=t)
s.frame_set(1)
line('Rogue',[ring(h,.765,.047) for h in field.route],.021,jade)
for a,b in zip(field.route,field.route[1:]):
    x,y=field.point(a)
    X,Y=field.point(b)
    d=Vector((X-x,Y-y,0)).normalized()
    w=Vector((-d.y,d.x,0))
    p=Vector((x,y,.074))
    line('Step',[[p+.44*d,p+1.18*d],[p+.93*d+.16*w,p+1.18*d,p+.93*d-.16*w]],.038,jade)

def camera(name,loc,target,scale=None):
    o=obj(stage,name,bpy.data.cameras.new(name))
    o.location=loc
    o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    if scale:
        o.data.type='ORTHO'
        o.data.ortho_scale=scale
    return o
s.camera=camera('Crossfire',(0,-18,25),(0,.81,0),21.6)
camera('Memorial',(-2.7,-7,2.3),(0,0,.76))
s.world=bpy.data.worlds.new('Sky')
s.world.color=(.54,.71,1)
sun=obj(stage,'Dusk',bpy.data.lights.new('Sun','SUN'))
sun.data.energy=4
sun.data.color=(1,.78,.51)
sun.data.angle=.1
sun.rotation_euler=Vector((.92,.65,-.83)).to_track_quat('-Z','Y').to_euler()
for x,y,z in [(-6.6,5.15,1.4),(5.8,5.15,1.2),(-.55,-.41,.24)]:
    light=obj(stage,'Votive',bpy.data.lights.new('Votive','POINT'))
    light.location=x,y,z
    light.data.energy=110 if z>1 else 7
    light.data.color=(1,.39,.086)
    light.data.shadow_soft_size=.15
s.render.engine='CYCLES'
s.cycles.use_denoising=True
s.cycles.max_bounces=4
s.render.resolution_x=1920
s.render.resolution_y=1200
s.render.resolution_percentage=100
s.cycles.samples=24
s.view_settings.look='AgX - Medium High Contrast'
s.render.filepath=str(out/'Churchyard.png')
if 'finish' in sys.argv:
    bpy.data.texts.new('Churchyard | Credits and playback').write(
        (here/'README.md').read_text(encoding='utf-8-sig'))
    bpy.context.preferences.filepaths.save_version=0
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.region_3d.view_perspective='CAMERA'
            space.overlay.show_overlays=False
            space.shading.color_type='MATERIAL'
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Churchyard.blend'),compress=True)
else:
    s.render.resolution_percentage=55
    s.cycles.samples=5
    s.render.filepath=str(out/'test.png')
pref=bpy.context.preferences.addons['cycles'].preferences
pref.compute_device_type='OPTIX'
pref.refresh_devices()
for d in pref.devices:d.use=d.type=='OPTIX'
s.cycles.device='GPU'
bpy.ops.render.render(write_still=True)
s.camera=s.objects['Memorial']
ink.hide_render=True
s.render.filepath=str(out/('Memorial.png' if 'finish' in sys.argv else 'close-test.png'))
bpy.ops.render.render(write_still=True)
