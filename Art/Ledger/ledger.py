"""G116. Transform the owner's supplied low-poly journal in a new background file."""
import bpy
import bmesh
from math import pi, sin, cos
from mathutils import Vector, Matrix
from pathlib import Path
import sys
import zipfile

root = Path(__file__).resolve().parents[2]
out = root/'Unity/Logs/Ledger'
assert bpy.app.background and not bpy.data.filepath and (root/'Game_Decisions.json').is_file()
bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
s.name = 'Riverside | Guild ledger'
s.world = bpy.data.worlds.new('Dusk')
s.world.color = (.11,.14,.22)
with zipfile.ZipFile(Path.home()/'Downloads/gravity-falls-mystery-journal-low-poly/source/GF_Book1.zip') as z:
    (out/'BooksNo1.fbx').write_bytes(z.read('GF_Book1/BooksNo1.fbx'))
bpy.ops.wm.fbx_import(filepath=str(out/'BooksNo1.fbx'))
names = ['Cube']+['Cube.%03d'%i for i in range(1,14) if i not in (2,3)]
for o in list(s.objects):
    if o.name not in names+['Book','Cube.002','Cube.003']:
        bpy.data.objects.remove(o,do_unlink=True)


def material(name,lo,hi=None,scale=6,metal=0,rough=.48,img=None):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*lo,1)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    link = m.node_tree.links.new
    b = next(i for i in nodes if i.type=='BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*lo,1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if hi:
        tex = nodes.new('ShaderNodeTexCoord')
        tex.location = (-1150,0)
        vec = tex.outputs['Generated']
        if name=='Oak':
            stretch = nodes.new('ShaderNodeVectorMath')
            stretch.operation = 'MULTIPLY'
            stretch.location = (-940,0)
            stretch.inputs[1].default_value = (1,17,3)
            link(vec,stretch.inputs[0])
            vec = stretch.outputs[0]
        def grain(freq,y):
            noise = nodes.new('ShaderNodeTexNoise')
            noise.location = (-730,y)
            noise.inputs['Scale'].default_value = freq
            noise.inputs['Detail'].default_value = 5
            link(vec,noise.inputs['Vector'])
            return noise.outputs['Fac']
        ramp = nodes.new('ShaderNodeValToRGB')
        ramp.location = (-460,220)
        for a,t,c in zip(ramp.color_ramp.elements,[.27,.72],[lo,hi]):
            a.position,a.color=t,(*c,1)
        link(grain(scale,210),ramp.inputs[0])
        link(ramp.outputs[0],b.inputs['Base Color'])
        bump = nodes.new('ShaderNodeBump')
        bump.location = (-445,-120)
        bump.inputs['Strength'].default_value = .38
        bump.inputs['Distance'].default_value = .009
        link(grain(scale*23,-145),bump.inputs['Height'])
        link(bump.outputs[0],b.inputs['Normal'])
    if img is not None:
        image = nodes.new('ShaderNodeTexImage')
        image.location = (-390,200)
        image.image = bpy.data.images.load(str(out/f'leaf-{img}.png'))
        image.image.pack()
        link(image.outputs[0],b.inputs['Base Color'])
    return m


gold = material('Burnished brass',(.24,.087,.024),(.71,.37,.11),7,.70,.31)
light = material('Gilding',(.92,.62,.24),metal=.59,rough=.31)
hide = material('Oxblood hide',(.023,.003,.002),(.143,.022,.009),6,0,.42)
field = material('Verdigris',(.003,.019,.022),(.018,.16,.145),8,0,.34)
paper = material('Vellum',(.58,.375,.175))
oak = material('Oak',(.013,.006,.004),(.129,.044,.013),8)
leaves = [material(f'Folio {i+1}',(.75,.57,.29),img=i) for i in range(6)]


def bevel(o,width):
    m=o.modifiers.new('Edges','BEVEL')
    m.width=width
    m.segments=3
    m.harden_normals=True


def adapt(name,title,z,mat):
    obj = s.objects[name]
    world = obj.matrix_world.copy()
    obj.animation_data_clear()
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.name = title
    obj['source'] = 'BooksNo1.fbx / '+name
    mesh = obj.data
    mesh.materials.clear()
    mesh.materials.append(mat)
    for v in mesh.vertices:
        a,b,c = world@v.co
        v.co = ((37.717-b)*.1,a*.1,(c-.255)*.1-z)
    obj.location.z = z
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00005)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    return obj


def plate(o,parent,mat,pos,width):
    o.parent=parent
    o.location=pos
    o.data.materials.append(mat)
    if width:
        bevel(o,width)
    return o


def box(parent,pos,size,mat,width=.004):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o=bpy.context.object
    o.name=mat.name
    o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return plate(o,parent,mat,pos,width)


def motif(coords,z,mat,thick=.012):
    n=len(coords)
    mesh=bpy.data.meshes.new('Tooling')
    mesh.from_pydata([(x,y,t) for t in [0,thick] for x,y in coords],[],
                     [list(reversed(range(n))),list(range(n,2*n))]+
                     [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)])
    o=bpy.data.objects.new('Tooling',mesh)
    s.collection.objects.link(o)
    return plate(o,cover,mat,(1.41,0,z),.003)


def print_side(obj,i,front):
    mesh=obj.data
    uv=mesh.uv_layers.active or mesh.uv_layers.new()
    mesh.materials.append(leaves[i])
    for face in mesh.polygons:
        if face.normal.z*(1 if front else -1) < .95:
            continue
        face.material_index=len(mesh.materials)-1
        for j in face.loop_indices:
            x,y,_=mesh.vertices[mesh.loops[j].vertex_index].co
            uv.data[j].uv=(x/2.68 if front else 1-x/2.68,y/4.15+.5)


cover=adapt('Cube.002','Front board',.2613,hide)
back=adapt('Cube.003','Back board',0,hide)
spine=adapt('Book','Spine',.161,hide)
for o in (cover,back,spine):
    bevel(o,.011)
# An inset lining inside the front board
liner=box(cover,(1.39,0,-.009),(2.65,4.12,.005),paper,.002)
print_side(liner,0,False)
for face in liner.data.polygons:
    if face.normal.z<-.95:
        for j in face.loop_indices:
            x,y,_=liner.data.vertices[liner.data.loops[j].vertex_index].co
            liner.data.uv_layers.active.data[j].uv=(.5-x/2.65,.5+y/4.12)

# Pair of inlaid rules, bound corners and studs
for k in [.122,.157]:
    for sign in (-1,1):
        box(cover,(1.41+sign*(1.41-k),0,.065),(.012,4.2-2*k,.009),gold)
        box(cover,(1.41,sign*(2.1-k),.065),(2.82-2*k,.012,.009),gold)
for a in (-1,1):
    for b in (-1,1):
        coords=[(1.395*a,2.08*b),(.94*a,2.08*b),(1.395*a,1.625*b)]
        motif(coords[::a*b],.063,gold,.023)
        for u,v in [(1.3,1.99),(1.14,2),(1.31,1.82)]:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=.03)
            plate(bpy.context.object,cover,light,(1.41+a*u,b*v,.087),0)
for radius,mat in [(1,gold),(.94,field),(.85,light),(.835,field)]:
    outline=[(-.67,.69),(-.67,.01),(-.56,-.32),(-.36,-.55),(0,-.8),
             (.36,-.55),(.56,-.32),(.67,.01),(.67,.69),(.32,.69),(0,.84),(-.32,.69)]
    motif([(radius*x,radius*y) for x,y in outline],.064+.17*(1-radius),mat,.012)
# Sun over the river gate
for k in range(12):
    t=k*pi/6
    pts=[(.15,t-.138),(.31 if k%3==0 else .24,t),(.15,t+.138)]
    motif([(r*cos(u),.324+r*sin(u)) for r,u in pts],.102,light)
motif([(.128*cos(k*pi/14),.324+.128*sin(k*pi/14)) for k in range(28)],.103,gold)
for a in (-1,1):
    box(cover,(1.41+.31*a,-.087,.116),(.14,.25,.021),light)
    for dx in (-.06,.06):
        box(cover,(1.41+.31*a+dx,.065,.116),(.042,.082,.021),light)
for i in range(13):
    t=i*pi/12
    box(cover,(1.41+.227*cos(t),-.22+.215*sin(t),.115),(.059,.072,.022),gold).rotation_euler.z=t
for k in range(2):
    x=.29-.09*k
    wave=[(-x+i*x/17,-.30-.106*k+.024*sin(i*pi/8)) for i in range(35)]
    motif(wave+[(u,v+.032) for u,v in reversed(wave)],.103,light)
for a in (-1,1):
    for j in range(13):
        t=-.93+j*.147
        x,y=.96*a*cos(t),sin(t)
        leaf=[(0,-.106),(.052,0),(.019,.122),(-.048,.016)]
        motif([(x+u*cos(t*a-.49*a)-v*sin(t*a-.49*a),y+u*sin(t*a-.49*a)+v*cos(t*a-.49*a)) for u,v in leaf],.068,gold)
font=bpy.data.fonts.load('C:/Windows/Fonts/georgiab.ttf')
for words,y,width in [('ADVENTURERS’',1.40,2.04),('G U I L D',1.075,1.14),('R I V E R S I D E',-1.16,1.53),('—   I   —',-1.53,.64)]:
    bpy.ops.object.text_add()
    o=bpy.context.object
    o.data.font=font
    o.data.body=words
    o.data.align_x=o.data.align_y='CENTER'
    bpy.context.view_layer.update()
    o.data.size=width/o.dimensions.x
    o.data.extrude=.004
    o.data.bevel_depth=.0016
    bpy.ops.object.convert(target='MESH')
    plate(o,cover,light,(1.41,y,.068),0)


def key(o,f,t,location):
    o.rotation_euler.y=-t*pi
    o.location=location
    for k in ('location','rotation_euler'):
        o.keyframe_insert(data_path=k,frame=f)


def ease(f,start,d):
    t=min(1,max(0,(f-start)/d))
    return t*t*(3-2*t)


for f in range(1,121):
    t=ease(f,15,37)
    key(cover,f,t,(-.13*t,0,.2613-.135*t))
    key(spine,f,t*.5,(-.065*t,0,.161+.026*t))
for i,name in enumerate(names):
    z=.251-i*.0158
    o=adapt(name,f'Leaf {i+1:02}',z,paper)
    dz=min(v.co.z for v in o.data.vertices)
    for v in o.data.vertices:
        v.co.z=(v.co.z-dz)*.77-.005
    o.data.update()
    if i<3:
        print_side(o,2*i+1,True)
    if i<2:
        print_side(o,2*i+2,False)
        bm=bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.subdivide_edges(bm,edges=[e for e in bm.edges if abs(e.verts[0].co.x-e.verts[1].co.x)>.5],cuts=7,use_grid_fill=True)
        bm.to_mesh(o.data)
        bm.free()
        o.shape_key_add(name='Flat')
        bend=o.shape_key_add(name='Curl')
        for v in bend.data:
            u=v.co.x/2.67
            v.co.z+=.39*sin(u*pi)*(.85+.15*v.co.y)
        bevel(o,.001)
        for f in range(1,121):
            t=ease(f,55+24*i,22)
            key(o,f,t,(-.13*t,0,z*(1-t)+(.151+.017*i)*t))
            bend.value=sin(pi*t)
            bend.keyframe_insert(data_path='value',frame=f)
    else:
        bevel(o,.001)

for i in range(-6,7):
    box(None,(0,i*1.49,-.082),(22,1.488,.16),oak,.014)
bpy.data.orphans_purge(do_recursive=True)

def aim(o,p):
    o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()

for pos,power,color,size in [((-3,2,5),490,(1,.74,.49),3),((4,2,4),240,(.58,.75,1),2.8),((2,-4,3),175,(1,.6,.35),3)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object
    o.data.energy=power
    o.data.color=color
    o.data.size=size
    aim(o,(0,0,.3))
bpy.ops.object.camera_add()
cam=s.camera=bpy.context.object
cam.data.lens=36
for f,pos,target in [(1,(3.42,-3.74,7.43),(1.37,-.32,.2)),(14,(3.19,-3.45,7.6),(1.37,-.32,.2)),
                     (34,(1.5,-3.62,11.69),(.54,.11,.73)),(54,(.88,-3.11,10.59),(0,.06,.27)),
                     (87,(-.42,-3.27,10.96),(0,.12,.46)),(120,(-.84,-2.46,10.36),(0,-.10,.16))]:
    cam.location=pos
    aim(cam,target)
    cam.keyframe_insert(data_path='location',frame=f)
    cam.keyframe_insert(data_path='rotation_euler',frame=f)
for f,name in [(1,'Riverside'),(15,'Open'),(52,'Roster'),(77,'Postings'),(101,'Watch')]:
    s.timeline_markers.new(name,frame=f)
s.render.engine='CYCLES'
prefs=bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type='OPTIX'
prefs.refresh_devices()
for d in prefs.devices:
    d.use=d.type=='OPTIX'
if any(d.use for d in prefs.devices):
    s.cycles.device='GPU'
    s.cycles.denoiser='OPTIX'
s.render.use_persistent_data=True
s.cycles.samples=6
s.cycles.use_denoising=True
s.cycles.max_bounces=3
s.view_settings.look='AgX - Medium High Contrast'
s.frame_start,s.frame_end,s.render.fps=1,120,24
s.render.resolution_percentage=100
s.render.resolution_x,s.render.resolution_y=1280,800
s.render.filepath='//Frames/leaf-'
s.render.image_settings.color_mode='RGB'
s.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active
        sp.region_3d.view_perspective='CAMERA'
        sp.shading.color_type='TEXTURE'
        sp.overlay.show_overlays=False
if 'final' in sys.argv:
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Guild-Ledger.blend'),compress=True)
    s.cycles.samples=32
    s.render.resolution_x,s.render.resolution_y=1920,1200
    s.render.filepath=str(out/'Guild-Ledger.png')
    bpy.ops.render.render(write_still=True)
elif 'movie' in sys.argv:
    s.render.filepath=str(out/'Frames/leaf-')
    bpy.ops.render.render(animation=True)
else:
    s.render.resolution_percentage=65
    for f in (1,54,66,116,34):
        s.frame_set(f)
        s.render.filepath=str(out/f'proof-{f}.png')
        bpy.ops.render.render(write_still=True)
