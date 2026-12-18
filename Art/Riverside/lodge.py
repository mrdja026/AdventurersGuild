"""Riverside guild lodge. Local axes in metres, entrance looking down -Y."""
import bpy
from mathutils import Vector as V
from math import pi, sin, cos, tau, sqrt
from random import Random

X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))


def surface(name, color, scale, grain=(1, 1, 1), metal=0, glow=0):
    mat = bpy.data.materials.new('Lodge • ' + name)
    mat.use_nodes = True
    mat.diffuse_color = (*color, 1)
    nodes, link = mat.node_tree.nodes, mat.node_tree.links.new
    bs = nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value = metal
    bs.inputs['Roughness'].default_value = .34 if metal or glow else .83
    tex = nodes.new('ShaderNodeTexCoord')
    mult = nodes.new('ShaderNodeVectorMath')
    mult.operation = 'MULTIPLY'
    mult.inputs[1].default_value = grain
    link(tex.outputs['Object'], mult.inputs[0])
    noise = nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = scale
    noise.inputs['Detail'].default_value = 6
    noise.inputs['Roughness'].default_value = .67
    noise.inputs['Distortion'].default_value = .32
    link(mult.outputs[0], noise.inputs[0])
    ramp = nodes.new('ShaderNodeValToRGB')
    for stop, position, level in zip(ramp.color_ramp.elements, (.28, .69), (.31, 1.59)):
        stop.position = position
        stop.color = (*(v * level for v in color), 1)
    link(noise.outputs[0], ramp.inputs[0])
    link(ramp.outputs[0], bs.inputs['Base Color'])
    if glow:
        link(ramp.outputs[0], bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value = glow
    bump = nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .17 if glow else .49
    bump.inputs['Distance'].default_value = .004 if metal or glow else .015
    link(noise.outputs[0], bump.inputs['Height'])
    link(bump.outputs[0], bs.inputs['Normal'])
    for node, pos in zip((tex, mult, noise, ramp, bump), ((-1200, 0), (-1000, 0), (-810, 0), (-590, 250), (-480, -180))):
        node.location = pos
    return mat


def build():
    rng = Random(193)
    jitter = rng.uniform
    choose = rng.choice
    meshes = {}

    def add(mat, pts, faces):
        verts, polys = meshes.setdefault(mat, ([], []))
        k = len(verts)
        verts.extend(tuple(p) for p in pts)
        polys.extend(tuple(i+k for i in face) for face in faces)

    def sweep(mat, a, b):
        n = len(a)
        add(mat, a+b, [tuple(reversed(range(n))), tuple(range(n, n*2))] +
            [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)])

    def beam(mat, start, end, w, d=None, cut=.009, up=Z, rough=0):
        a, b = V(start), V(end)
        axis = (b-a).normalized()
        if abs(axis.dot(up)) > .999:
            up = Y
        u = up.cross(axis).normalized()
        v = axis.cross(u)
        h, w = (d or w)/2, w/2
        c = min(cut, w*.6, h*.6)
        profile = [(-w, -h), (w, -h), (w, h), (-w, h)] if not c else [
            (-w+c, -h), (w-c, -h), (w, -h+c), (w, h-c),
            (w-c, h), (-w+c, h), (-w, h-c), (-w, -h+c)]
        def endcap(p):
            return [p + u*(x+jitter(-rough,rough)) + v*(y+jitter(-rough,rough)) for x,y in profile]
        sweep(mat, endcap(a), endcap(b))

    def box(mat, x,y,z, w,d,h, cut=.009, rough=0):
        beam(mat, (x-w/2,y,z), (x+w/2,y,z), d,h, cut, rough=rough)

    def rod(mat, start, end, r, n=8):
        a,b = V(start), V(end)
        t = (b-a).normalized()
        u = t.orthogonal().normalized()*r
        v = t.cross(u)
        ring = [cos(i*tau/n)*u + sin(i*tau/n)*v for i in range(n)]
        sweep(mat,[a+q for q in ring],[b+q for q in ring])

    plaster = surface('Ochre limewash',(.48,.344,.179),2.4,(2,2,.8))
    oak = surface('Adze marks',(.114,.049,.021),4,(1,7,8))
    posts = surface('Rain-darkened oak',(.088,.041,.021),4,(8,8,1))
    honey = surface('Oiled chestnut',(.23,.093,.029),5,(9,8,1))
    iron = surface('Forged straps',(.049,.042,.035),19,metal=.68)
    brass = surface('Gilt',(.79,.432,.082),16,metal=.55)
    cloth = surface('Verdigris dye',(.012,.122,.112),9)
    mortar = surface('Mortar',(.124,.103,.079),9)
    stones = [surface('Riverstone '+str(i),c,6) for i,c in enumerate([
        (.242,.207,.162),(.312,.258,.186),(.184,.166,.142),(.195,.185,.17),(.345,.307,.254)])]
    clay = [surface('Kiln '+str(i),c,6) for i,c in enumerate([
        (.29,.069,.029),(.21,.05,.022),(.328,.087,.036),(.255,.067,.034),(.377,.113,.052)])]
    panes = [surface('Crown glass '+str(i),(.71,.305,.074),9,glow=g)
             for i,g in enumerate((.43,.84,1.3,2.2))]

    def masonry(cx,cy,width,depth,z,rows,spacing,length):
        box(mortar,cx,cy,z+spacing*rows/2,width-.07,depth-.07,spacing*rows)
        for i in range(rows):
            height = z+(i+.5)*spacing
            for side in (-1,1):
                for origin,axis,extent in [(V((cx,cy+side*(depth/2-.075),height)),X,width),
                                           (V((cx+side*(width/2-.075),cy,height)),Y,depth-.32)]:
                    x = -extent/2
                    while x < extent/2-.01:
                        nxt = x+jitter(.58,1.37)*length
                        if nxt > extent/2-length*.52:
                            nxt = extent/2
                        beam(choose(stones),origin+axis*(x+.005),origin+axis*(nxt-.005),
                             jitter(.165,.226),spacing-.01,jitter(.023,.052),rough=.012)
                        x = nxt

    masonry(0,0,7.51,5.11,-.24,5,.22,.47)
    box(plaster,0,0,2.405,7.4,5,3.1)
    tri = [V((0,y,z)) for y,z in [(-2.5,3.93),(2.5,3.93),(0,6.03)]]
    sweep(plaster,[p-X*3.7 for p in tri],[p+X*3.7 for p in tri])

    def window(origin,u,n,cols,rows,size):
        def p(x,z,d):
            return V(origin)+u*x+Z*z+n*d
        w,h = cols*size/2,rows*size/2
        def bar(mat,x1,z1,x2,z2,d,a,b):
            beam(mat,p(x1,z1,d),p(x2,z2,d),a,b,up=n,cut=min(a*.16,.008))
        bar(posts,-w-.055,0,w+.055,0,.023,h*2+.1,.07)
        for i in range(cols):
            for j in range(rows):
                x,z = (i+.5)*size-w,(j+.5)*size-h
                bar(choose(panes),x-size*.48,z,x+size*.48,z,.068,size*.96,.022)
        # Continuous diamond cames, clipped at each edge of the reveal.
        for slope in (-1,1):
            for i in range(cols+rows+1):
                b = i*size-w-h
                l,r = max(-w,-h-b),min(w,h-b)
                if r-l>.01:
                    bar(iron,l,slope*(l+b),r,slope*(r+b),.085,.016,.018)
        for x in (-w,0,w):
            bar(posts,x,-h,x,h,.099,.085,.128)
        for z in (-h,h):
            bar(oak,-w-.12,z,w+.12,z,.107,.114,.205)
        bar(oak,-w-.165,-h-.072,w+.165,-h-.072,.152,.067,.296)
        for x in (-w*.76,w*.76):
            beam(posts,p(x,-h-.305,.021),p(x,-h-.106,.246),.091)

    for s in (-1,1):
        y=s*2.51
        for z in (.92,2.83,3.87):
            box(oak,0,y,z,7.61,.19,.18,rough=.005)
        for x in (-3.63,-3,-1.56,-.91,.91,1.56,3,3.63):
            beam(posts,(x,y,.85),(x,y,3.97),.157,rough=.006)
            for h in (1.01,2.82,3.79):
                rod(iron,(x,y,h),(x,y+.116*s,h),.021)
        for f in (-1,1):
            for x in (1.56,3.62):
                beam(posts,(x*f,y,2.87),((x+.79*(1 if x<2 else -1))*f,y,3.83),.138)
            beam(posts,(3.63*f,y,1.01),(3*f,y,2.68),.137)
            window((2.28*f,s*2.5,1.91),X,Y*s,6,7,.184)
        x=3.71*s
        for z in (.92,2.83,3.87):
            beam(oak,(x,-2.56,z),(x,2.56,z),.185)
        for q in (-1,1):
            for a in (.49,1.87):
                beam(posts,(x,a*q,.91),(x,a*q,5.98-a*.84),.156)
            beam(posts,(x,q*2.43,1),(x,q*1.88,2.77),.135)
            beam(oak,(x,q*2.38,3.95),(x,0,5.97),.155)
            beam(posts,(x,q*1.86,3.93),(x,0,5.53),.134)
            window((s*3.7,q*1.18,1.91),Y,X*s,6,7,.177)
        window((s*3.7,0,4.77),Y,X*s,4,5,.164)

    def roof(top,axis,across,span,run,pitch,columns,rows,dormer=False):
        # A cambered tile section pitches forward over the head of the next course.
        crest = V(top)
        for sign in (-1,1):
            u = across*sign
            slope = u-Z*pitch
            normal = (Z+u*pitch).normalized()
            bottom = crest+run*slope
            beam(oak,crest-axis*span/2+slope*run/2-normal*.08,
                 crest+axis*span/2+slope*run/2-normal*.08,run*slope.length,.16,up=normal)
            beam(oak,bottom-axis*span/2-Z*.107,bottom+axis*span/2-Z*.107,.143,.224)
            for i in range(round(span/.46)+1):
                e = axis*(span*(i/round(span/.46)-.5))
                beam(oak,bottom+e-Z*.242,bottom+e-Z*.242-slope*.78,.124,.147)
            for a in (-1,1):
                e = axis*a*(span/2+.023)
                beam(oak,crest+e-Z*.078,bottom+e-Z*.078,.128,.231)
                rim = e+axis*a*.066-Z*.094
                beam(honey,crest+rim,bottom+rim,.038,.038)
            step,dx = run/rows,span/columns
            for j in range(rows):
                for i in range(columns+j%2):
                    left = max(0,i-.5*(j%2))*dx-span/2
                    right = min(columns,i+1-.5*(j%2))*dx-span/2
                    if dormer and left > 2.4-1.22*j*step:
                        continue
                    toe = (j+1)*step+jitter(-.012,.012)+.026
                    head = max(-.009,j*step-.061)
                    lift = jitter(.0,.012)
                    profile = []
                    for t,h in ((.014,.002),(.5,.022),(.986,.002),(.986,-.031),(.5,-.019),(.014,-.031)):
                        profile.append((left+t*(right-left),h+lift))
                    if axis.cross(normal).dot(slope)<0:
                        profile.reverse()
                    def edge(k,height):
                        return [crest+axis*x+slope*k+normal*(h+height) for x,h in profile]
                    sweep(choose(clay),edge(head,.016),edge(toe,.091))
        for i in range(columns):
            p = crest+axis*(span*(i/columns-.5)-.035)
            rod(choose(clay),p,p+axis*(span/columns+.061),jitter(.118,.131),12)
        for sign in (-1,1):
            face = axis*sign
            p = crest+face*(span/2+.097)-Z*.156
            rod(oak,p-face*.161,p,.155,8)
            rod(honey,p,p+face*.022,.117,8)
            rod(iron,p+face*.022,p+face*.046,.078,8)
            rod(brass,p+face*.046,p+face*.065,.038,8)

    roof((0,0,6.07),X,Y,8.44,2.98,.84,35,14)
    masonry(2.51,.75,.88,.81,4.86,11,.185,.321)
    for h,w in ((6.65,1),(6.88,1.05),(7,.93)):
        box(stones[2],2.51,.75,h,w,w-.05,.117,.022)
    for x in (2.33,2.69):
        rod(clay[1],(x,.75,7),(x,.75,7.36),.137,12)
        rod(clay[2],(x,.75,7.3),(x,.75,7.39),.165,12)
        rod(iron,(x,.75,7.37),(x,.75,7.397),.124,12)

    # Cross-gable over entrance. Its lower end passes through the main eaves.
    profile = [(-1.28,3.04),(1.28,3.04),(1.28,4.19),(0,5.57),(-1.28,4.19)]
    sweep(plaster,[V((x,-1.06,z)) for x,z in profile],[V((x,-3.085,z)) for x,z in profile])
    roof((0,-2.13,5.62),Y,X,2.57,1.51,1.06,12,7,True)
    for s in (-1,1):
        beam(posts,(s*1.24,-3.07,3.12),(s*1.24,-3.07,4.28),.17)
        beam(oak,(s*1.28,-3.07,4.17),(0,-3.07,5.53),.147)
        beam(posts,(s*1.19,-3.07,3.26),(s*.57,-3.07,4.21),.117)
    box(oak,0,-3.08,3.27,2.76,.205,.202)
    window((0,-3.085,4.064),X,-Y,6,6,.158)
    beam(posts,(0,-3.07,4.59),(0,-3.07,5.53),.141)

    # The porch shelters a double leaf door with a carved archivolt.
    for i in range(3):
        box(stones[i],0,-3.23-i*.135,.295-i*.131,2.83+i*.21,1.5+i*.27,.146,.025)
    for s in (-1,1):
        x=s*1.18
        box(stones[2],x,-3.65,.535,.36,.37,.353,.043)
        beam(posts,(x,-3.65,.66),(x,-3.65,2.68),.222,.218,.025)
        for z in (.746,2.33,2.55):
            box(oak,x,-3.65,z,.297,.29,.102)
        beam(oak,(x,-3.65,2.12),(.64*s,-3.65,2.68),.148)
        beam(oak,(x,-3.65,2),(x,-3.04,2.75),.141)
        beam(oak,(x,-3.65,2.67),(x,-2.38,3.25),.19)
    box(oak,0,-3.65,2.672,2.87,.212,.182)
    for i in range(15):
        x=(i-7)*.204
        beam(choose((posts,oak)),(x,-3.86,2.721),(x,-2.41,3.38),.202,.112)
        for j in range(6):
            y=-2.5-j*.233
            beam(choose(clay),(x,y,3.439-j*.106),(x,y-.319,3.326-j*.106),.202,.048,.014)

    box(posts,0,-2.629,1.32,1.591,.194,1.946)
    for i in range(12):
        x=(i-5.5)*.124
        h=2.011+sqrt(.748**2-x*x)
        beam(honey,(x,-2.74,.364),(x,-2.74,h),.121,.074)
    for s in (-1,1):
        beam(oak,(.78*s,-2.734,.37),(.78*s,-2.734,2.026),.185,.146)
        for z in (.64,1.88):
            box(iron,.491*s,-2.8,z,.59,.037,.078)
            box(iron,.211*s,-2.8,z,.074,.038,.14)
            for x in (.24,.52,.67):
                rod(brass,(s*x,-2.8,z),(s*x,-2.843,z),.017)
        box(iron,.134*s,-2.8,1.34,.107,.064,.173)
        for i in range(14):
            def handle(t):
                return (.134*s+.065*cos(t),-2.87,1.287+.071*sin(t))
            rod(brass,handle(i*tau/14),handle((i+1)*tau/14),.015)
    for i in range(22):
        def arch(t,r,y):
            return (r*cos(t),y,2.012+r*sin(t))
        a,b = i*pi/22,(i+1)*pi/22
        beam(oak,arch(a,.779,-2.73),arch(b,.779,-2.73),.139,.182)
        rod(honey,arch(a,.783,-2.808),arch(b,.783,-2.808),.026)

    def keys(center, scale):
        def line(a,b,r):
            rod(brass,center+scale*a,center+scale*b,scale*r)
        for s in (-1,1):
            axis = X*s*.65+Z*.76
            tangent = X*.76-Z*s*.65
            p = axis*.33
            line(-axis*.484,axis*.209,.038)
            for t in (-.458,-.377):
                line(axis*t,axis*t+tangent*s*.124,.03)
            for i in range(16):
                def bow(a):
                    return p+.138*(cos(a)*X+sin(a)*Z)
                line(bow(i*tau/16),bow((i+1)*tau/16),.03)

    for side in (-1,1):
        x=side*3.316
        rod(iron,(x-.397,-2.746,3.32),(x+.397,-2.746,3.32),.034)
        for a in (-.339,.339):
            rod(iron,(x+a,-2.746,3.32),(x+a,-2.5,3.32),.032)
        def flag(u,v):
            return V((x+.616*(u-.5)+.054*v*v,
                      -2.76+.042*sin(u*13+v*2)*(.3+v)-.091*v*v,
                      3.305-v*(1.757-.336*abs(u-.5)*2)))
        for i in range(20):
            for j in range(28):
                corners=[flag((i+a)/20,(j+b)/28) for a,b in ((0,0),(0,1),(1,1),(1,0))]
                add(brass if i in (1,18) or j in (1,26) else cloth,corners,[(0,1,2,3)])
        keys(V((x+.012,-2.836,2.55)),.531)

    # Projecting sign on a wrought bracket beneath the eaves.
    rod(iron,(-2.55,-2.48,3.044),(-2.55,-4.027,3.044),.043)
    rod(iron,(-2.55,-2.55,3.47),(-2.55,-3.49,3.044),.034)
    c=V((-2.55,-3.564,2.497))
    for a in (-.24,.24):
        rod(iron,c+X*a+Z*.332,c+X*a+Z*.546,.019)
    for mat,rad,offset in ((oak,.462,0),(brass,.409,.023),(cloth,.38,.034)):
        rod(mat,c+Y*.07,c-Y*(.063+offset),rad,12)
    keys(c-Y*.107,.689)

    # Old ivy clings to the masonry and creeps up the sheltered west face.
    leaves = [surface('Ivy '+str(i), col, 26) for i,col in enumerate((
        (.035,.061,.01),(.076,.117,.022),(.146,.174,.034),(.27,.214,.061)))]
    def ivy(origin, across, normal, width, height):
        for i in range(14):
            root = V(origin)+across*jitter(-.4,.4)*width+normal*jitter(.012,.058)
            length = height*jitter(.27,1.0)
            pieces = round(length/.09)
            old = root
            for j in range(pieces):
                q = (j+1)/pieces
                tip = root+q*length*Z+across*(.116*sin(q*6+i)+jitter(-.044,.044))
                rod(posts, old, tip, .009*(1-.58*q), 5)
                old = tip
                for side in (-1,1):
                    rise = jitter(-.8,.52)
                    size = jitter(.063,.137)*(1-.32*q)
                    a = (across*side+Z*rise+normal*jitter(.12,.88)).normalized()*size
                    b = normal.cross(a)*.56
                    p = tip+normal*.014
                    points = [p,p+a*.23-b*.73,p+a*.37-b*.49,p+a*.69-b,
                              p+a*.63-b*.37,p+a*1.37,p+a*.63+b*.37,
                              p+a*.69+b,p+a*.37+b*.49,p+a*.23+b*.73]
                    points.append(p+a*.52+normal*.025)
                    add(choose(leaves[:3] if j%4 else leaves),points,
                        [(k,(k+1)%10,10) for k in range(10)])
    ivy((-3.82,-2.19,-.06),Y,-X,.51,3.31)
    ivy((-3.82,.027,-.06),Y,-X,.54,2.5)
    ivy((-3.23,-2.62,-.06),X,-Y,1.11,1.42)
    ivy((2.28,-2.62,-.06),X,-Y,1.23,1.21)
    for mat,(verts,faces) in meshes.items():
        mesh=bpy.data.meshes.new(mat.name)
        mesh.from_pydata(verts,[],faces)
        mesh.materials.append(mat)
        mesh.update()
        obj=bpy.data.objects.new(mat.name,mesh)
        bpy.context.collection.objects.link(obj)
