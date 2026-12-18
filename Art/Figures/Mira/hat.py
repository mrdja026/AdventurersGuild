"""Mira's folded travelling hat, in metres. Front is -Y."""
import math
from math import sin, cos, pi, tau
import bpy
from mathutils import Vector


def surface(name, low, high, rough, metal=0, grain=850, relief=.00028, sheen=0):
    mat = bpy.data.materials.new("Mira | " + name)
    mat.diffuse_color = (*high, 1)
    mat.roughness = rough
    mat.metallic = metal
    mat.use_nodes = True
    nodes, link = mat.node_tree.nodes, mat.node_tree.links.new
    bs = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs['Metallic'].default_value = metal
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Sheen Weight'].default_value = sheen
    tex = nodes.new('ShaderNodeTexCoord')
    tex.location = -1020, 0
    def noise(scale, y):
        n = nodes.new('ShaderNodeTexNoise')
        n.location = -780, y
        n.inputs['Scale'].default_value = scale
        n.inputs['Detail'].default_value = 4
        link(tex.outputs['Object'], n.inputs['Vector'])
        return n.outputs['Fac']
    pigment = nodes.new('ShaderNodeValToRGB')
    pigment.location = -490, 270
    for el, x, color in zip(pigment.color_ramp.elements, (.29, .72), (low, high)):
        el.position = x
        el.color = (*color, 1)
    fibers = noise(grain, -125)
    pigment_source = noise(39, 270)
    if grain > 500:
        fleck = nodes.new('ShaderNodeMixRGB')
        fleck.location = -510, 40
        fleck.inputs[0].default_value = .68
        link(pigment_source, fleck.inputs[1])
        link(fibers, fleck.inputs[2])
        pigment.location = -270, 320
        pigment_source = fleck.outputs[0]
    link(pigment_source, pigment.inputs[0])
    link(pigment.outputs[0], bs.inputs['Base Color'])
    bump = nodes.new('ShaderNodeBump')
    bump.location = -430, -100
    bump.inputs['Strength'].default_value = .42
    bump.inputs['Distance'].default_value = relief
    link(fibers, bump.inputs['Height'])
    link(bump.outputs['Normal'], bs.inputs['Normal'])
    return mat


felt = surface('Mulberry felt', (.029,.006,.046), (.093,.022,.115), .79, grain=615, relief=.00054, sheen=.115)
hide = surface('Oiled chestnut', (.023,.006,.004), (.121,.041,.015), .48, grain=430)
edge = surface('Aubergine binding', (.018,.004,.023), (.071,.015,.039), .52, sheen=.08)
gilt = surface('Old gilt', (.155,.058,.014), (.75,.412,.123), .34, .85, 350, .000065)
silk = surface('Ochre silk embroidery', (.232,.108,.034), (.79,.50,.19), .51, .26, sheen=.1)
jade = surface('Mottled chrysocolla', (.001,.047,.051), (.012,.392,.295), .20, .18, 130, .000023)


def put(name, data, mat):
    obj = bpy.data.objects.new("Hat | " + name, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def lathe(name, rings, mat, thickness=0, steps=128):
    verts = [fn(i*tau/steps) for fn in rings for i in range(steps)]
    faces = []
    for j in range(len(rings)-1):
        for i in range(steps):
            k = j*steps + i
            l = j*steps + (i+1)%steps
            faces.append((k,l,l+steps,k+steps))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj = put(name, mesh, mat)
    obj.modifiers.new('Felt shaping', 'SUBSURF').levels = 1
    obj.modifiers[-1].render_levels = 1
    if thickness:
        solid = obj.modifiers.new('Turned lining', 'SOLIDIFY')
        solid.thickness = thickness
    return obj


def cord(name, mat, radius, lines, closed=False):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = 2
    for line in lines:
        sp = curve.splines.new('POLY')
        sp.points.add(len(line)-1)
        for pt, xyz in zip(sp.points, line):
            pt.co = (*xyz, 1)
        sp.use_cyclic_u = closed
    return put(name, curve, mat)


def ring(fn, count=240):
    return [fn(i*tau/count) for i in range(count)]


def waves(a):
    return .0022*sin(3*a+.8) + .0012*sin(5*a-1)


def brim(a, t, delta=0):
    # The upturned front clears her eyebrows. The back dips to meet the cape.
    w = .006*sin(3*a+.16) + .004*cos(5*a+1.2)
    x = (.11+(.147+w)*t)*sin(a)
    y = .012-(.128+(.114+w)*t)*cos(a)
    sweep = .033*cos(a-.27)+.021*sin(2*a-1.3)+.017*cos(3*a+.7)+.004*sin(6*a+1)
    z = 1.655+waves(a)-.006*sin(pi*t)+t**1.55*sweep+.007*t**5
    return Vector((x,y,z+delta))


def crown(a, x, y, z, rx, ry, tip, crease):
    # Rotate each section in the XZ plane as the crown flops over.
    theta = math.radians(tip)
    r = 1 + crease*(.053*sin(5*a+13*z)+.032*cos(8*a-31*z)+.014*cos(13*a+9*z))
    p = rx*r*sin(a)
    fold = crease*(.009*sin(2*a+18*z)+.004*cos(3*a-12*z))
    return (x+p*cos(theta), .012+y-ry*r*cos(a), z+waves(a)*min(1,rx/.07)+fold-p*sin(theta))


profile = [
    (0,0,1.657,.109,.127,0,0), (0,0,1.662,.108,.126,0,0),
    (0,0,1.699,.102,.119,0,0), (0,0,1.703,.102,.119,0,.05),
    (-.002,0,1.71,.109,.124,0,.3), (-.005,.003,1.719,.108,.122,0,.55),
    (-.005,.005,1.726,.098,.113,0,.55), (-.004,.005,1.729,.1,.114,0,.65),
    (-.009,.007,1.741,.101,.111,0,.85), (-.009,.011,1.749,.097,.108,0,.85),
    (-.004,.016,1.78,.086,.095,3,.8), (.006,.02,1.79,.078,.088,4,.94),
    (.011,.022,1.792,.077,.085,6,1), (.011,.022,1.797,.082,.089,7,1),
    (.019,.027,1.807,.076,.08,12,.87), (.028,.029,1.836,.064,.066,19,.65),
    (.045,.031,1.866,.056,.056,30,.7), (.054,.03,1.879,.046,.051,36,.55),
    (.065,.028,1.885,.043,.047,46,.58), (.07,.027,1.891,.047,.048,48,.58),
    (.093,.026,1.906,.034,.039,59,.45), (.113,.023,1.916,.027,.033,68,.47),
    (.142,.021,1.925,.022,.026,80,.33), (.163,.016,1.926,.014,.018,96,.22),
    (.183,.01,1.921,.009,.011,115,.12), (.196,.007,1.912,.003,.004,129,0),
    (.199,.005,1.909,.0005,.0005,129,0)]
shape = [lambda a,t=i/22:brim(a,t) for i in range(22,-1,-1)]
shape += [lambda a,p=p:crown(a,*p) for p in profile]
lathe('Crushed crown and brim', shape, felt, .0032)
cord('Rolled edge', edge, .0034, [ring(lambda a:brim(a,1,-.0015))], True)
cord('Gilt welt', gilt, .00064, [ring(lambda a:brim(a,.976,.00064))], True)
cord('Pick stitching', silk, .00047,
     [[brim(tau*(i+t)/280,.945,.0004) for t in (0,.32,.65)] for i in range(280)])


def band(a, t, d=0):
    return Vector(((.112-.006*t+d)*sin(a), .012-(.13-.007*t+d)*cos(a),
                   1.661+.041*t+waves(a)+.001*t*sin(4*a)))


lathe('Chestnut hatband', [lambda a,t=t:band(a,t) for t in (0,.04,.5,.96,1)], hide, .0028)
cord('Piped leather', hide, .00165, [ring(lambda a:band(a,k)) for k in (0,1)], True)
cord('Couched braid', silk, .00072, [ring(lambda a:band(a,k,.0004)) for k in (.11,.89)], True)
cord('Band tooling', gilt, .00044,
     [ring(lambda a:band(a,.5+s*.27*sin(a*17),.00042), 850) for s in (1,-1)], True)
cord('Leaves', silk, .00052, [
    [band((i+.5+.2*cos(a))*pi/17, .5+.122*sin(a),.00052) for a in (tau*j/16 for j in range(16))]
    for i in range(34) if i != 32], True)


# Gold compass clasp and a convex stone on the face of the hatband.
bearing = -.28
front = Vector((sin(bearing),-cos(bearing),.16)).normalized()
east = Vector((cos(bearing),sin(bearing),0))
up = front.cross(east)
center = band(bearing,.5,.002)


def local(x, z, depth=0):
    return center+x*east+z*up+depth*front


def bezel(a, r, depth):
    return local(r*.84*cos(a), r*sin(a), depth)


def jewel(a, t):
    return bezel(a,.011*sin(t),.004-.006*cos(t))


lathe('Chased gold setting', [lambda a,p=p:bezel(a,*p) for p in (
    (.001,-.002),(.015,-.002),(.0155,0),(.015,.003),(.013,.004),(.001,.004))], gilt, steps=48)
lathe('Cabochon', [lambda a,t=i*pi/18:jewel(a,t) for i in range(19)], jade, steps=48)
cord('Beaded frame', gilt, .0011,
     [ring(lambda a:bezel(a,r,.004),80) for r in (.011,.015)], True)
cord('Sunburst', gilt, .00116,
     [[bezel((i+t)*tau/12,r,.0015) for t,r in ((-.45,.014),(0,.025 if i%3==0 else .019),(.45,.014))]
      for i in range(12)])
