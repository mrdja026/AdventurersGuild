"""Original courtyard foliage. Run in Blender with --background --factory-startup."""
from math import sin, cos, pi
from random import Random
from pathlib import Path
import json
import bpy
from mathutils import Vector as V

base = Path(__file__).resolve().parent
out = base.parents[1] / 'Unity/Assets/Guild/Resources/Courtyard'
assert bpy.app.background and not bpy.data.filepath and (base.parents[1]/'Game_Decisions.json').exists()
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
rng=Random(321)
u = rng.uniform
materials = {}
palette = {}
for category, shades in {
    'Moss':'475134 627041 849056 9fa057',
    'Leaf':'364729 485b2d 617b36 78953e 94aa4b aebf59 c5ca67',
    'Autumn':'6a351c 85421a a94f17 bd6618 db871a e6a02e f1bd45',
    'Fir':'15372d 224735 2a5741 35694b 467b52 5e8e59 759d61',
    'Fern':'2e472c 3f5b32 527338 6a8d3e 8ca649 b2c955 cfd373',
    'Slate':'4b4846 605c54 77736c 8e897c a79d8d c1b49f',
    'Bark':'392b22 50372a 694e37 866443'
}.items():
    for i, shade in enumerate(shades.split()):
        name=category+str(i)
        rgb=list(bytes.fromhex(shade))
        palette['Wild'+name]=rgb
        m=bpy.data.materials.new('Wild'+name)
        m.use_nodes=True
        m.diffuse_color=[((v/255+.055)/1.055)**2.4 for v in rgb]+[1]
        next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=m.diffuse_color
        materials[name]=m
(base/'palette.json').write_text(json.dumps(palette,indent=2)+'\n')

verts, faces, slots=[],[],[]
Z=V((0,0,1))
def radial(a):
    return V((cos(a),sin(a),0))

def polygon(points,m):
    faces.append(tuple(range(len(verts),len(verts)+len(points))))
    slots.append(m)
    verts.extend(points)

def join(a,b,color):
    for i in range(len(a)):
        polygon((a[i-1],a[i],b[i],b[i-1]),color(i))

def wood(points,widths,n=6):
    # Polygonal bole bent along the branch. High contrast fluting at the roots.
    axis=(points[-1]-points[0]).normalized()
    x=axis.orthogonal().normalized()
    y=axis.cross(x)
    colors=['Bark'+rng.choice('0112223') for _ in range(n)]
    prev=None
    for p,r in zip(points,widths):
        ring=[p+r*(cos(2*pi*i/n)*x+sin(2*pi*i/n)*y) for i in range(n)]
        if prev: join(prev,ring,lambda i:colors[i])
        else: polygon(list(reversed(ring)), 'Bark0')
        prev=ring
    polygon(prev,'Bark2')

def shade(kind,num):
    return kind+str(min(6,max(0,int(num))))

def tuft(p,length,width,height,a,kind,tone):
    # Asymmetric mass with small folded leaf fans cutting into the silhouette.
    x=radial(a)*length
    y=radial(a+pi/2)*width
    z=Z*height
    def point(angle): return x*cos(angle)+y*sin(angle)
    n=6
    angles=[i*2*pi/n+u(-.21,.21) for i in range(n)]
    rim=[p+point(t)*u(.82,1.13)+z*u(-.32,.13) for t in angles]
    cap=[p+point(t)*u(.50,.81)+z*u(.53,.93) for t in angles]
    top=p+z*1.09+x*u(-.27,.39)
    bottom=p-z*.89
    for i in range(n):
        polygon((bottom,rim[i],rim[i-1]),shade(kind,tone+u(-2,-.62)))
        polygon((cap[i-1],cap[i],top),shade(kind,tone+u(.41,2.21)))
        polygon((rim[i-1],rim[i],cap[i]),shade(kind,tone+u(-.53,.93)))
        polygon((rim[i-1],cap[i],cap[i-1]),shade(kind,tone+u(-.24,1.15)))
    for j in range(5):
        t=u(0,2*pi)
        d=point(t)
        ortho=point(t+pi/2)
        root=p+d*.73+z*u(-.31,.52)
        end=root+d*u(.47,.79)+z*u(-.35,.36)
        mid=root.lerp(end,.51)
        right=mid-ortho*.23+z*.13
        left=mid+ortho*.23+z*.13
        color=shade(kind,tone+u(.14,1.63))
        polygon((root,right,end),color)
        polygon((root,end,left),color)
        polygon((root,end,right),shade(kind,tone-1))
        polygon((root,left,end),shade(kind,tone-1))

def oak(kind):
    trunk=[V((0,0,0)),V((.065,.04,.41)),V((-.12,.08,1.6)),V((.10,-.15,2.7)),V((.23,-.10,3.8)),V((0,.1,4.95))]
    wood(trunk,[.41,.27,.231,.173,.115,.05],9)
    for i in range(6):
        x=radial(i*1.047)
        wood([trunk[1],x*.41+Z*.102,x*u(.65,.96)+Z*.035],[.18,.12,.022],5)
    for i in range(10):
        a=i*2.4+u(-.18,.18)
        d=radial(a)
        side=radial(a+pi/2)
        root=trunk[2].lerp(trunk[4],i/10)
        end=d*(1.88-i*.092)+Z*(2.85+i*.207+u(-.27,.21))
        mid=root.lerp(end,.55)+side*u(-.3,.3)-Z*.18
        wood([root,mid,end],[.151-i*.006,.104-i*.004,.044],6)
        tone=2.1+i*.18+u(-.4,.59)
        tuft(end, .83,.84,.66,a,kind,tone)
        for k in (-1,1):
            p=end+side*(k*u(.47,.74))+Z*u(-.22,.33)-d*u(.05,.54)
            wood([mid,p],[.06,.021],4)
            tuft(p,.68,.66,.57,a+k*.66,kind,tone+u(-.31,.59))
        tuft(end+d*.44+side*u(-.36,.36)+Z*.22,.52,.44,.46,a,kind,tone+.71)
        tuft(end-d*.55+Z*.56,.68,.62,.45,a,kind,tone+1.12)
    tuft(trunk[-1],1.06,.9,.87,.5,kind,4.33)
    for i in range(7):
        tuft(trunk[-1]+radial(i)*.54+Z*u(.24,.54),.58,.58,.49,i,kind,u(4,5))

def fir():
    wood([V((0,0,0)),Z*.28,Z*4,Z*5.28],[.27,.187,.083,.019],8)
    for i in range(8):
        reach=1.61-.163*i
        z=1.57+i*.507
        for j in range(8):
            a=2*pi*j/8+i*1.63+u(-.16,.16)
            x=radial(a)*reach*u(.83,1.14)
            y=radial(a+pi/2)*reach
            root=Z*(z+u(-.1,.1))
            end=root+x-Z*u(.32,.69)
            if i<3: wood([root,end],[.049,.016],4)
            for k in (0,-1,1):
                # Drooping, tapered boughs with pointed sprays, angled to catch light.
                p=root if not k else root.lerp(end,.34)-Z*.01
                tip=end if not k else end-x*.13+y*(k*u(.21,.43))+Z*u(-.15,.11)
                center=p.lerp(tip,.52)
                width=.246 if not k else .155
                mid=center+Z*(reach*width)
                left=center+y*width
                right=center-y*width
                under=center-Z*.127
                tone=i*.29+u(1.9,3.25)-abs(k)*.58
                for at,prev in ((left,p),(tip,left),(right,tip),(p,right)):
                    polygon((prev,mid,at),shade('Fir',tone+u(-.82,1.41)))
                    polygon((at,under,prev),shade('Fir',tone-1.7))
    for i in range(5):
        tuft(Z*5.23+radial(i*1.26)*.092,.207,.183,.57,i*1.26,'Fir',4.1)

def rock():
    for x,y,h,w,d in [(0,0,1.14,.89,.73),(.79,.08,.77,.57,.51),(-.74,-.24,.68,.71,.58),
                      (.34,-.58,.57,.65,.42),(-.72,.41,.97,.58,.45),(1,-.44,.29,.47,.41),
                      (-.56,-.72,.31,.56,.3),(-1,.52,.42,.51,.43)]:
        n=rng.randint(6,9)
        rim=[radial((i+u(-.21,.21))*2*pi/n)*V((w,d,1))*u(.81,1.11) for i in range(n)]
        prev=None
        for z,s in [(0,.87),(.53,1.04),(.91,.83),(1,.58)]:
            ring=[V((x-z*.17,y+z*.056,h*z))+r*s+Z*h*z*u(-.074,.074) for r in rim]
            if prev:
                for i in range(n):
                    tint='Moss' if z==1 and rng.random()<.47 else 'Slate'
                    polygon((prev[i-1],prev[i],ring[i]),tint+rng.choice('0123'))
                    polygon((prev[i-1],ring[i],ring[i-1]),tint+rng.choice('123'))
            else: polygon(list(reversed(ring)),'Slate0')
            prev=ring
        polygon(prev,rng.choice(['Moss2','Slate4','Slate5']))

def bush():
    for i in range(17):
        a=i*2.4
        p=radial(a)*u(.38,.61)+Z*u(.22,.43) if i>4 else radial(a)*.2+Z*.61
        tuft(p,u(.26,.45),.30,.32,a,'Fern',1.38+p.z*4.71)

def export(name,offset):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate()
    keys=sorted(set(slots))
    for k in keys:
        mesh.materials.append(materials[k])
    for face,m in zip(mesh.polygons,slots):
        face.material_index=keys.index(m)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.context.view_layer.update()
    print(name,tuple(obj.dimensions),len(mesh.loop_triangles),keys)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True,bake_anim=False,use_metadata=False)
    obj.select_set(False)
    obj.location.x=offset
    verts.clear()
    faces.clear()
    slots.clear()

oak('Leaf')
export('Oak',-5.6)
fir()
export('Fir',0)
oak('Autumn')
export('GoldOak',5.6)
rock()
export('Rock',2.4)
bush()
export('Bush',-2.36)
bpy.ops.wm.save_as_mainfile(filepath=str(base/'Wild.blend'),compress=True)
