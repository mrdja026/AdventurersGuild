"""Terrain, stream and exposed stones. World coordinates are metres."""
import bpy, random, math, bmesh
from math import sin,cos,pi,tau,exp,sqrt,atan2
from mathutils import Vector as V, noise
from pathlib import Path

def shore(x,far=False):
    if far:
        return 7.06+.55*sin(.72*x+1.2)+.15*cos(1.7*x)+.35*sin(.43*x)
    return 1.72+.52*sin(.93*x)+.17*cos(1.7*x)+.18*sin(2.3*x)

def clamp(t):return min(1,max(0,t))

def land(x,y):
    d=max(shore(x)-y,y-shore(x,True))
    bridge=clamp(1-(abs(x-4.55)-.81)*2.8)
    if bridge and 1<y<7.8:
        d+=bridge*max(0,(1.59-y if y<4 else y-7.11)-d)
    return d

def track(x,y):
    if y<4:
        return min(math.hypot(x,y)-1.21,abs(y-.18*x+.3*sin(x*1.25))-.55 if x>0 else 10,
                   abs(x+.73+.05*y)-.54 if y<0 else 10)
    return min(abs(x-4.55)-.85,abs(y-8.54-.11*x)-.8,abs(x-1.25)-.92 if y>8.45 else 10)

def h(x,y):
    d=land(x,y)
    field=clamp((math.hypot(x,y)-1.08)*1.5)
    offset=.064*sin(x*3+y*2)+.037*cos(7*x-y)+.018*sin(9*y+x*4)+.025*sin(6*x-4*y)
    rise=clamp((d-.23)*1.8)*clamp((track(x,y)+.35)*1.45)
    if y>9.43 and -2.7<x<5.12 and y<16.85:rise=0
    bank=clamp((.23-d)*1.27)
    z=rise*(.116+offset)+field*offset*.092-.96*bank + .32*bank*sin(x*2-y*.6)**2
    z+=clamp((abs(x)-6)/6)*(.34+.23*cos(y*1.4))*clamp(d*1.7)
    z+=max(y-16.6,0)*(.18+.09*sin(.71*x))
    return z-.065*clamp((1.22-math.hypot(x,y))*14)

def color(code):
    return tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(code))+(1.,)

def shader(name,base,rough=.74):
    m=bpy.data.materials.new(name);m.diffuse_color=color(base);m.use_nodes=True
    b=next(o for o in m.node_tree.nodes if o.type=='BSDF_PRINCIPLED')
    b.inputs[0].default_value=m.diffuse_color;b.inputs['Roughness'].default_value=rough
    return m,b

def node(m,typ,x,y):
    o=m.node_tree.nodes.new('ShaderNode'+typ);o.location=(x,y);return o

def wire(m,src,dst):
    m.node_tree.links.new(src,dst)

def texture(m,coords,freq,loc):
    n=node(m,'TexNoise',*loc);n.inputs['Scale'].default_value=freq
    n.inputs['Detail'].default_value=5;n.inputs['Roughness'].default_value=.65
    wire(m,coords,n.inputs[0])
    return n.outputs[0]

def stone_mat(name,c,d,scale=3.6,wet=False):
    m,b=shader(name,c,.28 if wet else .75)
    pos=node(m,'NewGeometry',-1140,0).outputs[0]
    tex=texture(m,pos,scale,(-860,180))
    ramp=node(m,'ValToRGB',-530,260)
    for i,elem in enumerate(ramp.color_ramp.elements):
        elem.position=.28+.44*i;elem.color=color([c,d][i])
    wire(m,tex,ramp.inputs[0]);wire(m,ramp.outputs[0],b.inputs[0])
    micro=texture(m,pos,104,(-845,-210))
    bump=node(m,'Bump',-350,-200);bump.inputs['Distance'].default_value=.004
    wire(m,micro,bump.inputs['Height']);wire(m,bump.outputs[0],b.inputs['Normal'])
    return m

def make(name,vertices,faces,mats,indices=None,smooth=False):
    me=bpy.data.meshes.new(name);me.from_pydata(vertices,[],faces)
    for mat in mats:me.materials.append(mat)
    if indices is not None:me.polygons.foreach_set('material_index',indices)
    if smooth:me.polygons.foreach_set('use_smooth',[True]*len(faces))
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
    return ob

def grid(name,points,n,m,mat):
    faces=[(i,i+1,i+n+2,i+n+1) for j in range(m) for i in range(j*(n+1),j*(n+1)+n)]
    return make(name,points,faces,[mat],smooth=True)

def earth():
    m,b=shader('Footpath | alluvial soil and meadow','76664A')
    uv=node(m,'TexCoord',-1270,80).outputs['Object']
    images=Path(__file__).resolve().parents[2]/'Unity/Assets/Guild/Resources/Courtyard'
    blend=node(m,'MixRGB',-390,350)
    attr=node(m,'Attribute',-900,780);attr.attribute_name='Moss'
    wire(m,attr.outputs['Fac'],blend.inputs[0])
    for i,(path,sz) in enumerate([('rock_path',.31),('aerial_grass_rock',.146)]):
        dim=node(m,'VectorMath',-1000,380-i*340);dim.operation='SCALE'
        dim.inputs['Scale'].default_value=sz
        wire(m,uv,dim.inputs[0])
        tex=node(m,'TexImage',-760,380-i*340)
        tex.image=bpy.data.images.load(str(images/(path+'.jpg')))
        tex.image.pack();wire(m,dim.outputs[0],tex.inputs[0]);wire(m,tex.outputs[0],blend.inputs[i+1])
    tint=node(m,'MixRGB',-155,320);tint.blend_type='MULTIPLY'
    tint.inputs[0].default_value=.63;tint.inputs[2].default_value=(.56,.41,.29,1)
    wire(m,blend.outputs[0],tint.inputs[1]);wire(m,tint.outputs[0],b.inputs[0])
    bump=node(m,'Bump',-170,-80);bump.inputs['Distance'].default_value=.029
    wire(m,blend.outputs[0],bump.inputs['Height']);wire(m,bump.outputs[0],b.inputs['Normal'])
    n,k=430,335
    def space(i,r,edge,p):
        f=i/r*2-1
        return f*edge+f**3*p
    xs=[space(i,n,11.7,15) for i in range(n+1)]
    ys=[5+space(i,k,9,13) for i in range(k+1)]
    pts=[];moss=[]
    for y in ys:
        for x in xs:
            pts.append((x,y,h(x,y)))
            moss.append(clamp((track(x,y)+.08+.13*sin(5*x+y)+.08*cos(17*y-3*x))*2)*clamp(land(x,y)*3))
    ob=grid('Banks | trodden paths',pts,n,k,m)
    ob.data.attributes.new('Moss','FLOAT','POINT').data.foreach_set('value',moss)

def river():
    m,b=shader('River | clear riffles','1E5149',.076)
    b.inputs['Transmission Weight'].default_value=.51
    b.inputs['IOR'].default_value=1.333
    b.inputs['Coat Weight'].default_value=.52
    b.inputs['Coat Roughness'].default_value=.065
    pos=node(m,'NewGeometry',-1490,0).outputs[0]
    last=None
    for i,(x,y,amount) in enumerate([(1.,3.4,.046),(4.9,12.,.009)]):
        coord=node(m,'VectorMath',-1240,280-i*540);coord.operation='MULTIPLY'
        coord.inputs[1].default_value=(x,y,1);wire(m,pos,coord.inputs[0])
        flow=node(m,'VectorMath',-1010,280-i*540);flow.operation='ADD'
        wire(m,coord.outputs[0],flow.inputs[0])
        for f in range(1,122,3):
            a=tau*(f-1)/120
            flow.inputs[1].default_value=(.67*cos(a+i),.36*sin(a+i),.47*sin(a))
            flow.inputs[1].keyframe_insert(data_path='default_value',frame=f)
        tex=texture(m,flow.outputs[0],1,(-750,280-i*540))
        bump=node(m,'Bump',-460+i*220,200-i*460)
        bump.inputs['Distance'].default_value=amount
        wire(m,tex,bump.inputs['Height'])
        if last:wire(m,last,bump.inputs['Normal'])
        last=bump.outputs[0]
    wire(m,last,b.inputs['Normal'])
    n,k=300,102
    points=[]
    for j in range(k+1):
        for i in range(n+1):
            x=i*40/n-20;y=-.3+9*j/k
            points.append((x,y,-.38+.007*sin(x*5+sin(y*8))+.006*cos(y*13-2*x+sin(4*x+y))))
    stream=grid('River | silver current',points,n,k,m)
    stream.shape_key_add(name='Basis')
    for name,phase in [('Crosscurrent',0),('Eddy',pi/2)]:
        key=stream.shape_key_add(name=name)
        for p in key.data:
            x,y,z=p.co;p.co.z+=.011*sin(5*x+phase+sin(6*y))+.008*cos(10*y-x*4+phase+1.4*sin(x+y*2))
        for f in range(1,122,5):
            key.value=.5+.5*cos(tau*(f-1)/120+phase)
            key.keyframe_insert(data_path='value',frame=f)
    return stream

def rocks():
    r=random.Random(219)
    mats=[stone_mat('Gneiss','302D29','A5977C'),stone_mat('Lichen','38392B','919262'),
          stone_mat('Granite','51483E','CDC3A5'),stone_mat('Schist','292E2D','676760'),
          stone_mat('Wet slate','20282D','787268',6,True)]
    masters=[]
    for i in range(15):
        bm=bmesh.new()
        bmesh.ops.create_icosphere(bm,subdivisions=3 if i<8 else 2,radius=1.)
        for v in bm.verts:
            p=v.co
            p*=1+.21*noise.noise(p*1.56+V((i,0,1)))+.044*r.random()
            p.z=min(p.z,.66+.1*p.x)
        bm.verts.index_update()
        masters.append(([v.co.copy() for v in bm.verts],[[v.index for v in f.verts] for f in bm.faces]))
        bm.free()
    pts=[];faces=[];ids=[]
    def stone(x,y,z,size,wet=False):
        v,f=r.choice(masters[:8] if size>.21 else masters[8:])
        p=len(pts);a=r.random()*tau;u=sin(a);w=cos(a)
        long=r.uniform(.68,1.37);height=r.uniform(.45,.98)
        for q in v:
            pts.append((x+size*(q.x*w-q.y*u*.78),y+size*(q.x*u+q.y*w*.78)*long,z+size*height*q.z))
        faces.extend(tuple(i+p for i in face) for face in f)
        ids.extend([4 if wet else r.randrange(4)]*len(f))
    for far in [False,True]:
        for j in range(680):
            x=r.uniform(-16,18);y=shore(x,far)+r.uniform(-.52,.53)
            if abs(x-4.55)<1.06:continue
            z=h(x,y);size=r.uniform(.033,.15) if j>158 else r.uniform(.12,.48)
            if z<-.5:z=-.48
            stone(x,y,z-.13*size,size,z<-.24)
    for j in range(1300):
        x=r.uniform(-4,8);y=r.uniform(-3,8)
        if math.hypot(x,y)<1.07:continue
        size=.011+.04*r.random()**3
        stone(x,y,h(x,y),size,land(x,y)<0)
    for x,y,size in [(-2.31,2.81,.53),(-1.57,2.58,.42),(2.4,3.45,.33),(2.15,3.38,.24),(6.2,4,.55),(-3.2,-.32,.64)]:
        stone(x,y,max(-.423,h(x,y)),size,True)
    make('Shore | water-worn boulders and gravel',pts,faces,mats,ids,True)

def pavement():
    r=random.Random(85)
    mats=[stone_mat('Flagstones '+str(i),a,b,7) for i,(a,b) in enumerate([
        ('4E4A41','AC9E84'),('4B4843','8E836F'),('62584D','A6987E')])]
    points=[];faces=[];ids=[]
    for low,high,count in [(.001,.25,3),(.258,.57,8),(.58,.935,13),(.95,1.115,18)]:
        shift=r.random()*pi
        for i in range(count):
            a=shift+i*tau/count+.006;b=shift+(i+1)*tau/count-.006
            floor=-.0005-r.random()*.002
            ind=r.randrange(3);idx=len(points)
            for z in [-.079,floor]:
                for rad,start,end in [(low,a,b),(high,b,a)]:
                    for step in range(7):
                        t=start+(end-start)*step/6
                        points.append((rad*cos(t),rad*sin(t),z))
            for j in range(14):
                k=(j+1)%14
                faces.append((idx+j,idx+j+14,idx+k+14,idx+k))
            for j in range(6):
                faces.append((idx+14+j,idx+14+13-j,idx+14+12-j,idx+15+j))
            ids.extend([ind]*20)
    obj=make('Practice | worn stone courses',points,faces,mats,ids)
    mod=obj.modifiers.new('Chipped edges','BEVEL');mod.width=.004;mod.segments=2
