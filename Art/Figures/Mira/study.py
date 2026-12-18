"""Build an independent studio study with Blender 5.3 --background --factory-startup."""
import bpy, sys, json, random, runpy
from pathlib import Path
from math import *
from mathutils import Vector as V, Matrix, Euler
from mathutils.bvhtree import BVHTree
from mathutils.geometry import interpolate_bezier
here=Path(__file__).resolve().parent
root=here.parents[2]
assert bpy.app.background and not bpy.data.filepath and (root/'Game_Decisions.json').exists()
out=root/'Unity/Logs/MiraReview'
out.mkdir(parents=True,exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
random.seed(426)
R=random.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.name='Mira | The ward keeper'
s.unit_settings.system='METRIC'
s.world=bpy.data.worlds.new('Overcast studio')
s.world.color=(.085,.114,.15)
s.render.engine='CYCLES'
s.cycles.samples=12 if 'final' not in args else 72
s.cycles.use_denoising=True
s.cycles.max_bounces=5
s.cycles.transparent_max_bounces=6
s.cycles.sample_clamp_indirect=4
try:
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    if any(d.type=='OPTIX' for d in prefs.devices):
        for d in prefs.devices: d.use=d.type=='OPTIX'
        s.cycles.device='GPU'
except Exception as e: print(e)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
def group(name):
    global coll
    coll=bpy.data.collections.new(name)
    s.collection.children.link(coll)
    bpy.context.view_layer.active_layer_collection=bpy.context.view_layer.layer_collection.children[coll.name]
def color(h):
    return tuple(((b/255+.055)/1.055)**2.4 for b in bytes.fromhex(h))
def mix(a,b,t):
    return tuple(x*(1-t)+y*t for x,y in zip(a,b))
def paint(name,h,rough=.5,metal=0,grain=0,depth=.0002,contrast=.36):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color(h),1)
    m.use_nodes=True
    n=m.node_tree.nodes; link=m.node_tree.links.new
    bs=next(o for o in n if o.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=rough
    bs.inputs['Metallic'].default_value=metal
    if grain:
        uv=n.new('ShaderNodeTexCoord');uv.location=(-1000,0)
        def tex(freq,y):
            noise=n.new('ShaderNodeTexNoise');noise.location=(-780,y)
            noise.inputs['Scale'].default_value=freq
            noise.inputs['Detail'].default_value=4
            link(uv.outputs['Object'],noise.inputs['Vector'])
            return noise.outputs[0]
        bump=n.new('ShaderNodeBump');bump.location=(-290,-300)
        bump.inputs['Strength'].default_value=.56
        bump.inputs['Distance'].default_value=depth
        link(tex(grain,-350),bump.inputs['Height']);link(bump.outputs[0],bs.inputs['Normal'])
        ramp=n.new('ShaderNodeValToRGB');ramp.location=(-470,200)
        for i,e in enumerate(ramp.color_ramp.elements):
            e.color=(*(a*(1+contrast*(2*i-1)) for a in color(h)),1);e.position=.24+i*.52
        link(tex(24,155),ramp.inputs[0]);link(ramp.outputs[0],bs.inputs['Base Color'])
    return m
def mesh(name,verts,faces,mat,sub=0,thick=0):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.materials.append(mat)
    obj=bpy.data.objects.new(name,data);coll.objects.link(obj)
    for p in data.polygons:p.use_smooth=True
    if sub:
        mod=obj.modifiers.new('Tailored smoothing','SUBSURF')
        mod.levels=min(1,sub);mod.render_levels=sub
    if thick:
        mod=obj.modifiers.new('Turned edge','SOLIDIFY')
        mod.thickness=thick;mod.offset=0
    return obj
def grid(name,fn,n,m,mat,closed=True,sub=1,thick=0):
    rows=n if closed else n+1
    verts=[fn(i/n,j/m) for j in range(m+1) for i in range(rows)]
    faces=[]
    for j in range(m):
        for i in range(n):
            a=j*rows+i;b=j*rows+(i+1)%rows
            faces.append((a,b,b+rows,a+rows))
    return mesh(name,verts,faces,mat,sub,thick)
def ball(name,loc,rad,mat,n=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=max(10,n//2),location=loc)
    o=bpy.context.object;o.name=name;o.scale=(rad,)*3 if isinstance(rad,float) else rad
    o.data.materials.append(mat)
    for p in o.data.polygons:p.use_smooth=True
    return o
def curves(name,paths,r,mat,sides=2):
    cu=bpy.data.curves.new(name,'CURVE')
    cu.dimensions='3D';cu.bevel_depth=r;cu.bevel_resolution=sides;cu.use_fill_caps=True
    for path in paths:
        path=list(path)
        line=cu.splines.new('POLY');line.points.add(len(path)-1)
        for pt,q in zip(line.points,path):
            pt.co=(*q[:3],1)
            if len(q)>3:pt.radius=max(.001,q[3])
    cu.materials.append(mat)
    o=bpy.data.objects.new(name,cu);coll.objects.link(o)
    return o
def line(name,points,r,mat,sides=2):return curves(name,[points],r,mat,sides)
def smooth(points,k=7):
    a=list(map(V,points));b=[]
    for i in range(len(a)-1):
        p=a[i];q=a[i+1]
        b+=interpolate_bezier(p,p+(q-a[max(i-1,0)])/6,q-(a[min(i+2,len(a)-1)]-p)/6,q,k+1)[:-1]
    return b+[a[-1]]
def profile(rows,t):
    i=0
    while i<len(rows)-2 and t>rows[i+1][0]:i+=1
    a=rows[i];b=rows[i+1]
    return mix(a[1:],b[1:],max(0,min(1,(t-a[0])/(b[0]-a[0]))))
def series(n):return [i/n for i in range(n+1)]
def matbs(mat):return next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
def cloth(name,h):
    m=paint(name,h,.69,0,930,.0011,.31)
    matbs(m).inputs['Sheen Weight'].default_value=.052
    return m
gold=paint('Beaten antique gold','CD9955',.32,.81,310,.00012,.55)
thread=paint('Or nué | gilt silk','D7AE63',.37,.54,610,.00022,.34)
bronze=paint('Oxidised bronze','654025',.38,.74,230)
jet=paint('Blackened brass','33242B',.34,.55,210)
stone=paint('Green tourmaline','168887',.15,.38,53,.0001,.8)
def part(name):exec(compile((here/name).read_text(encoding='utf8'),name,'exec'),globals())
part('face.py')
if (here/'robes.py').exists() and 'face' not in args:part('robes.py')
for filename,section in [('hat','Millinery'),('leather','Travel gear'),('relics','Warding implements')]:
    source=here/(filename+'.py')
    if source.is_file() and ('face' not in args or filename=='hat'):
        group(section)
        runpy.run_path(str(source))
# Turn the portrait as one assembly, in the direction of the spell.
pivot=V((0,0,1.508))
turn=Matrix.Translation(pivot) @ Euler((.137,-.014,.465)).to_matrix().to_4x4() @ Matrix.Translation(-pivot)
bpy.context.view_layer.update()
for c in s.collection.children:
    if c.name.startswith(('Portrait','Hair','Millinery')):
        for ob in c.objects:
            if not ob.parent:ob.matrix_world=turn@ob.matrix_world
group('Studio | cameras and lights')
def lamp(name,p,target,energy,size,c):
    bpy.ops.object.light_add(type='AREA',location=p)
    o=bpy.context.object;o.name=name
    o.rotation_euler=(V(target)-V(p)).to_track_quat('-Z','Y').to_euler()
    o.data.energy=energy;o.data.color=c;o.data.size=size
lamp('Window | key',(-1.8,-2.6,2.65),(0,0,1.26),164,1.36,(1,.81,.68))
lamp('Sky | fill',(2.5,-1.8,2.3),(0,0,1.36),65,2.3,(.64,.78,1))
lamp('Rim | sunset',(-1.05,1.25,2.6),(0,0,1.4),175,1.1,(1,.69,.4))
lamp('Rim | cool',(1.4,.95,1.8),(0,0,1.1),95,1.15,(.52,.74,1))
lamp('Eye light',(.16,-1.45,1.64),(0,0,1.55),11,.55,(1,.88,.82))
slate=paint('Indigo slate','343B44',.86,0,80,.00061,.16)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001))
base=bpy.context.object;base.name='Slate | ground';base.data.materials.append(slate)
def backdrop(t,u):
    a=t*tau
    r=5.6+1.3*sin(u*pi*.5)
    return (r*cos(a),r*sin(a),-.006+1.5*(1-cos(u*pi*.5))+6*u**9)
grid('Seamless sweep',backdrop,64,42,slate,True,1)
lamp('Backdrop glow',(-.62,3.8,1.7),(-1.4,6.9,2.9),87,2.6,(.45,.66,.82))
def camera(name,loc,at,lens):
    bpy.ops.object.camera_add(location=loc)
    o=bpy.context.object;o.name=name
    o.rotation_euler=(V(at)-V(loc)).to_track_quat('-Z','Y').to_euler()
    o.data.lens=lens;o.data.clip_start=.01
    return o
full=camera('01 | Mira',(1.18,-5.65,1.86),(0,-.06,.987),94)
bust=camera('02 | Character',(.588,-2.43,1.79),(-.013,-.088,1.466),79)
head=camera('03 | Expression',(.405,-1.02,1.604),(0,-.03,1.581),113)
back=camera('04 | Mantle',(-2.8,5.15,1.7),(0,0,.99),91)
for o in coll.objects:
    if o.type=='LIGHT':o.hide_select=True
    if o.type=='MESH':
        o.hide_set(True)
        o.hide_select=True
def render(cam,name,w,h):
    s.camera=cam;s.render.resolution_x=w;s.render.resolution_y=h
    s.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
if 'face' in args: render(head,'face',680,680)
elif 'final' in args:
    render(back,'Mantle',1120,1568)
    render(bust,'Mira-Portrait',1600,1520)
    render(full,'Mira',1500,2100)
    bpy.ops.object.select_all(action='DESELECT')
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':
            sp=a.spaces.active;sp.overlay.show_overlays=False
            sp.region_3d.view_perspective='CAMERA'
            sp.shading.color_type='MATERIAL'
    s.render.filepath='//../../../Unity/Logs/MiraReview/Mira.png'
    bpy.context.preferences.filepaths.save_version=0
    destination=here/'Mira.blend'
    if destination.exists():
        destination=out/'Mira-rebuild.blend'
        s.render.filepath='//Mira.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(destination),compress=True)
else:
    render(back,'reverse',580,812)
    render(full,'fit',700,980)
    render(bust,'close',820,780)
