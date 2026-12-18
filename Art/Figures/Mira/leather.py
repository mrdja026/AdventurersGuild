"""Mira's travel kit. Dimensions in metres, local front along -Y."""
import bpy
from math import sin, cos, pi, tau, copysign
from mathutils import Vector


def finish(name, rgb, grain=420, metal=0, rough=.51):
    mat = bpy.data.materials.new('Mira • ' + name)
    mat.diffuse_color = (*rgb, 1)
    mat.use_nodes = True
    nodes, connect = mat.node_tree.nodes, mat.node_tree.links.new
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    uv = nodes.new('ShaderNodeTexCoord')
    uv.location = (-920, 40)
    for index, scale in enumerate((38, grain)):
        n = nodes.new('ShaderNodeTexNoise')
        n.location = (-710, 230 - index*370)
        n.inputs['Scale'].default_value = scale
        n.inputs['Detail'].default_value = 4
        connect(uv.outputs['Object'], n.inputs['Vector'])
        if not index:
            ramp = nodes.new('ShaderNodeValToRGB')
            ramp.location = (-440, 230)
            for el, k, t in zip(ramp.color_ramp.elements, [.34, 1.56], [.24, .76]):
                el.position = t
                el.color = (*[c*k for c in rgb], 1)
            connect(n.outputs['Fac'], ramp.inputs['Fac'])
            connect(ramp.outputs[0], bsdf.inputs['Base Color'])
        else:
            bump = nodes.new('ShaderNodeBump')
            bump.location = (-440, -150)
            bump.inputs['Strength'].default_value = .24
            bump.inputs['Distance'].default_value = .00032 if not metal else .00008
            connect(n.outputs['Fac'], bump.inputs['Height'])
            connect(bump.outputs[0], bsdf.inputs['Normal'])
    return mat


boot = finish('Oiled calfskin', (.083, .030, .014))
dark = finish('Burnished edges', (.026, .009, .005))
tan = finish('Chestnut harness', (.168, .055, .018))
welt = finish('Cut edge', (.25, .108, .042))
thread = finish('Waxed linen', (.44, .291, .132))
gold = finish('Cast brass', (.55, .285, .07), 760, .84, .33)
gilt = finish('Gold tooling', (.77, .462, .143), 740, .72, .35)
cover = finish('Calf binding', (.101, .017, .029))
paper = finish('Deckle', (.476, .323, .158))
jade = finish('Malachite', (.009, .168, .121), 95, .26, .22)


def place(name, data, mat=None, pos=(0, 0, 0), spin=(0, 0, 0)):
    o = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(o)
    if mat:
        data.materials.append(mat)
    o.location, o.rotation_euler = pos, spin
    o.parent = parent
    return o


def loft(name, mat, sections, bevel=0, smooth=True):
    n, h = len(sections[0]), len(sections)
    faces = [(a+i, a+(i+1)%n, a+(i+1)%n+n, a+i+n)
             for a in range(0, n*(h-1), n) for i in range(n)]
    faces += [tuple(reversed(range(n))), tuple(range((h-1)*n, h*n))]
    data = bpy.data.meshes.new(name)
    data.from_pydata(sum(sections, []), [], faces)
    data.update()
    for p in data.polygons:
        p.use_smooth = smooth and len(p.vertices) == 4
    o = place(name, data, mat)
    if bevel:
        b = o.modifiers.new('Worn corners', 'BEVEL')
        b.width, b.segments, b.harden_normals = bevel, 3, True
        o.modifiers.new('Broad planes', 'WEIGHTED_NORMAL')
    return o


def box(name, mat, pos, size, bevel=.001, angle=0):
    u, v, w = (k*.5 for k in size)
    o = loft(name, mat, [[(-u,-v,z),(u,-v,z),(u,v,z),(-u,v,z)] for z in [-w,w]], bevel, False)
    o.location, o.rotation_euler.y = pos, angle
    return o


def lines(name, mat, r, paths, loop=False):
    data = bpy.data.curves.new(name, 'CURVE')
    data.dimensions = '3D'
    data.bevel_depth, data.bevel_resolution = r, 2
    data.use_fill_caps = not loop
    for path in paths:
        s = data.splines.new('POLY')
        s.points.add(len(path)-1)
        for p, v in zip(s.points, path):
            p.co = (*v, 1)
        s.use_cyclic_u = loop
    return place(name, data, mat)


def oval(x, y, z, u, v, n=48):
    return [(x+u*cos(i*tau/n), y+v*sin(i*tau/n), z) for i in range(n)]


def stud(x, y, z, r, mat=gold):
    return loft('Rivet', mat, [oval(x, y, z+r*sin(i*.195), r*cos(i*.195), r*.54*cos(i*.195), 16)
                               for i in range(-8,9)])


def inlay(x, y, z, u, v, n=36):
    return [(x+u*cos(i*tau/n), y, z+v*sin(i*tau/n)) for i in range(n)]


def signed(t, p=.79):
    return copysign(abs(t)**p, t)


parent = None
for side, x, y in [(-1,-.115,-.066), (1,.119,.055)]:
    ankle = place('Road boot', None, pos=(x,y,0), spin=(0,0,side*.155))
    ankle.empty_display_size = .018
    parent = ankle

    # Across the foot from toe to heel. Shift the toe box towards the big toe.
    last = [(-.201,.009,.041),(-.194,.029,.055),(-.179,.043,.063),
            (-.158,.051,.068),(-.134,.052,.069),(-.119,.051,.073),
            (-.108,.049,.071),(-.102,.048,.077),(-.089,.046,.081),
            (-.082,.045,.079),(-.073,.044,.091),(-.052,.042,.106),
            (-.025,.040,.128),(0,.039,.138),(.029,.038,.125),
            (.047,.032,.109),(.055,.023,.098),(.060,.008,.074)]
    def foot(z, pad):
        return [(s*(w+pad)-side*.009*max(0,-d-.145)/.056, d, z+max(0,-d-.16)*.21)
                for s in (1,-1) for d,w,h in last[::s]]
    loft('Stacked sole', dark, [foot(.000,.003),foot(.015,.004)], .002)
    loft('Welt', welt, [foot(.014,.005),foot(.020,.005)], .001)
    loft('Upper', boot, [[(w*signed(cos(i*tau/32))-side*.009*max(0,-d-.145)/.056,d,
                             .019+(h-.019)*(.5-.5*signed(sin(i*tau/32),.67)))
                          for i in range(32)] for d,w,h in last], .0008)
    lines('Welt thread', thread, .00078, [foot(.020,.0025)], True)
    profile = [(.061,.036,.050),(.096,.041,.057),(.113,.043,.056),(.124,.047,.055),
               (.134,.041,.048),(.144,.045,.051),(.151,.043,.050),(.157,.048,.053),
               (.169,.041,.046),(.182,.046,.052),(.188,.044,.049),(.204,.045,.051),
               (.223,.044,.050),(.263,.049,.055),(.297,.054,.059),(.35,.055,.059)]
    def shaft(z, u, v):
        return [(a*(1+.027*cos(i*.78)), b, z+.005*sin(i*tau/48*2+z*45+side))
                for i,(a,b,_) in enumerate(oval(0,.005,z,u,v))]
    loft('Creased boot shaft', boot, [shaft(*q) for q in profile])
    for z,u,v in [(.115,.045,.060),(.282,.056,.063),(.339,.059,.065)]:
        loft('Boot straps', tan, [oval(0,.005,z+d,u,v) for d in (-.012,.012)], .0016)
        lines('Strap edge', welt, .00088, [oval(0,.005,z+d,u,v) for d in (-.01,.01)],True)
        lines('Strap ferrule', gold, .0023,
              [[(side*(u+.002),b,z+c) for b,c in [(-.02,-.014),(.008,-.014),(.008,.014),(-.02,.014)]]], True)
    lines('Toe cap seam', dark, .001,
          [[(.052*signed(cos(i*pi/28)),-.14,.043+.026*signed(sin(i*pi/28),.67))
            for i in range(29)]])
    parent = None

parent = place('Field kit', None)
parent.empty_display_size = .03
z = 1.038
def girdle(t, h=0, add=0):
    return ((.153+add-.20*h)*sin(t), -(.123+add-.12*h)*cos(t), z+h-.005*cos(t))


def ring(t):
    return [girdle(t,h,a) for a,h in [(-.004,-.032),(-.004,.032),(.004,.032),(.004,-.032)]]


loft('Harness', boot, [ring(i*tau/120) for i in range(121)], .001, False)
for sign in [-1,1]:
    lines('Rolled edge', welt, .0013, [[girdle(i*tau/120,sign*.03,.004) for i in range(120)]], True)
    lines('Saddle stitching', thread, .00053, [[girdle((i+j)*tau/150,sign*.025,.0042)
          for j in (0,.67)] for i in range(150)])
    for t in [.39,.78,1.37,2.03,2.58]:
        pos = girdle(sign*t,0,.006)
        loop = box('Keeper', tan, pos, (.019,.009,.069),.002)
        loop.rotation_euler = (-.16,0,sign*t)
        stud(*girdle(sign*t,0,.011),.004)

box('Buckle leather', tan, (0,-.129,1.033),(.09,.012,.049),.004)
box('Brass buckle', gold,(0,-.137,1.033),(.084,.009,.063),.004)
box('Recess',dark,(0,-.142,1.033),(.071,.003,.051))
for i in [-1,1]:
    for j in [-1,1]:
        stud(i*.031,-.145,1.033+j*.021,.003,gilt)
lines('Compass rose',gilt,.0016,[inlay(0,-.146,1.033,.022,.022),
      [(u,-.146,1.033+v) for u,v in [(0,.026),(.009,.009),(.026,0),(.009,-.009),
                                      (0,-.026),(-.009,-.009),(-.026,0),(-.009,.009)]]],True)
stud(0,-.149,1.033,.011,gold)
stud(0,-.152,1.033,.008,jade)


def pouch(name, pos, rotation, size):
    global parent
    belt = parent
    parent = place(name,None,pos=pos,spin=rotation)
    parent.empty_display_size = .016
    parent.scale = (size,)*3
    def body(w,d,z):
        return [(w*signed(cos(i*tau/48),.49),d*signed(sin(i*tau/48),.51),
                 z+.0012*sin(i*tau/48*4+z*33)) for i in range(48)]
    loft('Soft gusset',boot,[body(*q) for q in [(.042,.017,-.062),(.054,.026,-.058),(.058,.029,-.049),
         (.058,.031,-.02),(.056,.028,.02),(.054,.024,.047),(.048,.019,.053)]])
    for x in [-.031,.031]:
        box('Hang strap',boot,(x,.016,.070),(.018,.009,.093),.003)
    box('Fold',tan,(0,0,.049),(.109,.055,.017),.008)
    def tip(x):
        return -.008+.022*(x/.055)**2
    loft('Satchel flap',tan,[[(x,-.034,tip(x)),(x,-.029,tip(x)),(x,-.026,.054),(x,-.031,.054)]
                              for x in [i*.0055 for i in range(-10,11)]],.0013)
    lines('Flap stitching',thread,.0007,[[(x,-.034,tip(x)+.003) for x in [i*.005,(i+.64)*.005]] for i in range(-10,10)])
    box('Clasp strap',boot,(0,-.035,-.004),(.022,.007,.053),.003)
    stud(0,-.04,-.012,.008)
    parent = belt


pouch('Herb satchel',(-.109,-.142,.935),(-.205,.11,-.55),1)
pouch('Coin pouch',(-.176,-.064,.961),(-.22,.08,-1.15),.74)
for t in [.63,.92]:
    line = [girdle(t,.026,.014),girdle(t,-.022,.022),(.113,-.154,.966)]
    lines('Tome slings',boot,.007,[line])

parent = place('Pocket grimoire',None,pos=(.123,-.150,.908),spin=(-.19,-.26,.56))
parent.empty_display_size = .02
box('Leaves',paper,(0,0,0),(.116,.034,.151),.002)
for side in [-1,1]:
    box('Leather board',cover,(0,side*.020,0),(.125,.006,.161),.002)
    for x in [-.054,.054]:
        for h in [-.072,.072]:
            box('Corner mount', gold,(x,side*.020,h),(.017,.008,.017),.001)
            stud(x,side*.025,h,.0025,gilt)
box('Spine',cover,(-.06,0,0),(.012,.046,.159),.005)
for h in [-.064,-.044,.044,.064]:
    box('Raised sewing bands',gold,(-.06,0,h),(.014,.049,.005),.002)
for pad in [0,.004]:
    lines('Leaf border',gilt,.00062,[[(i*(.049-pad),-.023,h*(.069-pad))
           for i,h in [(-1,-1),(1,-1),(1,1),(-1,1)]]],True)
lines('Orrery',gilt,.00085,[inlay(0,-.0235,0,.035,.035),inlay(0,-.0235,0,.031,.031),
      inlay(0,-.0235,0,.018,.05),inlay(0,-.0235,0,.035,.011),
      [(0,-.0235,.053),(.028,-.0235,0),(0,-.0235,-.053),(-.028,-.0235,0)]],True)
stud(0,-.024,0,.009)
stud(0,-.028,0,.006,jade)
box('Hasp',tan,(.054,0,0),(.023,.052,.016),.002)
stud(.048,-.027,0,.004)
