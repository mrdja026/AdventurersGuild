"""Mira's ash staff, ward stone and gloves. Run in the character builder's scene."""
import bpy
import bmesh
from math import cos, sin, pi, tau
from mathutils import Vector as V


def surface(name, dark, light, roughness, metal=0., frequency=14., grain=.00012,
            glow=0., scale=(1., 1., 1.)):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*light, 1.)
    mat.use_nodes = True
    mat.metallic = metal
    mat.roughness = roughness
    nodes, link = mat.node_tree.nodes, mat.node_tree.links.new
    shader = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    shader.location = (300, 60)
    next(n for n in nodes if n.type == 'OUTPUT_MATERIAL').location = (660, 60)
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metal
    geo = nodes.new('ShaderNodeTexCoord')
    geo.location = (-1050, 50)
    mul = nodes.new('ShaderNodeVectorMath')
    mul.operation = 'MULTIPLY'
    mul.inputs[1].default_value = scale
    mul.location = (-810, 50)
    link(geo.outputs['Object'], mul.inputs[0])

    def noise(freq, height):
        node = nodes.new('ShaderNodeTexNoise')
        node.location = (-580, height)
        node.inputs['Scale'].default_value = freq
        node.inputs['Detail'].default_value = 5
        node.inputs['Distortion'].default_value = 1.85 if glow else .25
        link(mul.outputs[0], node.inputs['Vector'])
        return node.outputs['Fac']

    ramp = nodes.new('ShaderNodeValToRGB')
    ramp.location = (-260, 180)
    link(noise(frequency, 300), ramp.inputs[0])
    for stop, position, color in zip(ramp.color_ramp.elements, (.32, .69), (dark, light)):
        stop.position = position
        stop.color = (*color, 1.)
    link(ramp.outputs[0], shader.inputs['Base Color'])
    if grain:
        bump = nodes.new('ShaderNodeBump')
        bump.location = (-230, -200)
        bump.inputs['Strength'].default_value = .27
        bump.inputs['Distance'].default_value = grain
        link(noise(850., -190), bump.inputs['Height'])
        link(bump.outputs[0], shader.inputs['Normal'])
    if glow:
        ramp.color_ramp.elements.new(.53).color = (.008, .23, .19, 1.)
        ramp.color_ramp.elements.new(.73).color = (.78, 1., .96, 1.)
        shader.inputs['Coat Weight'].default_value = .48
        shader.inputs['Coat Roughness'].default_value = .09
        shader.inputs['Emission Strength'].default_value = glow
        link(ramp.outputs[0], shader.inputs['Emission Color'])
    return mat


gold = surface('Staff • rubbed electrum', (.155, .048, .009), (.93, .55, .195), .28, .88, 78.)
bronze = surface('Staff • darkened brass', (.031, .012, .004), (.33, .139, .034), .34, .84, 56.)
wood = surface('Staff • oiled ash', (.022, .006, .002), (.29, .086, .019), .38, frequency=4.,
               scale=(26., 22., 1.))
hide = surface('Glove • saddle calf', (.031, .008, .004), (.173, .061, .023), .54, frequency=67.)
edge = surface('Glove • burnished welt', (.009, .003, .002), (.058, .017, .007), .43)
thread = surface('Glove • flax', (.125, .055, .022), (.49, .27, .112), .63, grain=0.)
gem = surface('Staff • beryl', (.002, .043, .052), (.17, .97, .89), .115, .27, 12., 0., 1.16)
jade = surface('Ward • clouded jade', (.001, .046, .045), (.16, 1., .67), .15, .25, 16., 0., 1.84,
               (1., 1., 2.25))


def shell(name, rings, mat, smooth=True, bevel=0., sub=0):
    n = len(rings[0])
    last = (len(rings)-1)*n
    verts = [v for ring in rings for v in ring]
    faces = [(j+i, j+(i+1)%n, j+n+(i+1)%n, j+n+i)
             for j in range(0, last, n) for i in range(n)]
    faces.extend([tuple(reversed(range(n))), tuple(range(last, last+n))])
    center = sum(map(V, verts), V()) / len(verts)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([V(v)-center for v in verts], [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ob.location = center
    bpy.context.collection.objects.link(ob)
    mesh.materials.append(mat)
    if smooth:
        for face in mesh.polygons:
            face.use_smooth = True
    if bevel:
        mod = ob.modifiers.new('Edge glints', 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        if smooth:
            mod.harden_normals = True
    if sub:
        mod = ob.modifiers.new('Soft folds', 'SUBSURF')
        mod.levels = mod.render_levels = sub
    return ob


def sweep(name, path, radii, mat, across=(1, 0, 0), aspect=1., sub=1, n=12):
    path = list(map(V, path))
    rings = []
    assert len(path) == len(radii)
    axis = V(across)
    for i, (p, r) in enumerate(zip(path, radii)):
        tangent = (path[min(len(path)-1, i+1)]-path[max(0, i-1)]).normalized()
        if abs(tangent.dot(axis)) > .999:
            axis = tangent.orthogonal()
        side = tangent.cross(axis).normalized()
        axis = side.cross(tangent)
        rings.append([p + r*(cos(tau*j/n)*axis + aspect*sin(tau*j/n)*side) for j in range(n)])
    return shell(name, rings, mat, sub=sub)


def cord(name, path, r, mat):
    return sweep(name, path, [r]*len(path), mat, sub=0, n=8)


X, Y = -.395, -.265


def polar(a, r, z):
    return (X+r*cos(a), Y+r*sin(a), z)


def lathe(name, levels, mat, n=48, bevel=.00036):
    return shell(name, [[polar(i*tau/n, r, z) for i in range(n)] for z, r in levels],
                 mat, n > 16, bevel)


def ferrule(z, h, r, mat=gold):
    lathe('Staff • turned collar', [(z, r-.0013), (z+.001, r), (z+h-.001, r),
                                     (z+h, r-.0013)], mat)


lathe('Staff • heartwood', [(.002, .012), (.08, .012), (.41, .013), (.915, .015),
                            (1.269, .015), (1.52, .0135), (1.65, .019), (1.69, .02)], wood)
lathe('Staff • heel', [(0., .009), (.006, .013), (.062, .014), (.078, .015)], bronze)
for z in (.012, .057, .065, .076, .122, .925, 1.27, 1.519, 1.53):
    ferrule(z, .006, .016 if z < .8 else .017)
lathe('Staff • leather binding', [(.954, .016), (1.249, .016)], edge)
cord('Staff • spiral wrap', [polar(i*tau/24, .0159, .96+i*.0005) for i in range(565)], .001, hide)
for z in (.94, 1.241):
    ferrule(z, .019, .0188, bronze)
    for offset in (0., .015):
        ferrule(z+offset, .004, .0195)

lathe('Staff • crown', [(1.594, .016), (1.624, .022), (1.661, .023),
                        (1.69, .032), (1.71, .048), (1.725, .045),
                        (1.741, .021), (1.762, .015)], bronze, 12)
for z, h, r in [(1.593, .008, .019), (1.621, .006, .024), (1.662, .01, .027),
                (1.706, .009, .047), (1.719, .006, .046), (1.747, .01, .021)]:
    ferrule(z, h, r)
for i in range(8):
    a = tau*i/8
    sweep('Staff • acanthus', [polar(a, r, z) for r, z in
          [(.013, 1.56), (.014, 1.6), (.022, 1.63), (.023, 1.665), (.031, 1.691), (.047, 1.713)]],
          [.0003, .003, .004, .004, .003, .002], gold)
for a in (0., pi, pi/2, -pi/2):
    side = abs(cos(a)) > .9
    tangent = V((-sin(a), cos(a), 0.))
    fork = [(1.682, .026), (1.724, .039), (1.763, .065), (1.809, .093),
            (1.85, .091), (1.89, .079), (1.915, .067)] if side else [
                (1.677, .025), (1.712, .041), (1.742, .048), (1.758, .045), (1.781, .037)]
    sweep('Staff • gilt talon', [polar(a, r, z) for z, r in fork],
          [.008, .017, .014, .012, .011, .007, .0004] if side else [.009, .017, .012, .007, .0004],
          gold, tangent, .71)
    if side:
        for direction in (-1, 1):
            # Two sprung claws on each side retain the crystal at the girdle.
            spring = [(1.838+direction*h, r) for h, r in
                      [(.035, .082), (.023, .083), (.012, .08),
                       (.002, .067), (.0, .05)]]
            sweep('Staff • claw', [polar(a, r, z) for z, r in spring],
                  [.0017, .0035, .0032, .0044, .006], gold, tangent)
        for sign in (-1, 1):
            line = [V(polar(a, r, z))+sign*tangent*y for z, r, y in
                    [(1.705, .024, .011), (1.736, .044, .019), (1.769, .061, .016),
                     (1.799, .081, .016), (1.836, .079, .011), (1.858, .078, .005),
                     (1.87, .084, 0.)]]
            sweep('Staff • fine tracery', line, [.001, .003, .0035, .002, .0027, .003, .001], gold)

shell('Staff • cut river crystal',
      [[polar((i+f)*tau/8, r, z) for i in range(8)]
       for z, r, f in [(1.75, .004, .5), (1.811, .06, 0.), (1.846, .061, 0.),
                       (1.858, .059, 0.), (1.93, .003, .5)]], gem, False, .0008)
for k in range(2):
    cord('Staff • girdle', [polar(tau*i/8, .0617, 1.835+k*.006) for i in range(9)], .00145, gold)
for i in range(8):
    a = tau*i/8
    for sign in (-1, 1):
        cord('Staff • fretwork', [polar(a, .0614, 1.838+sign*.015),
                                  polar(a+pi/8, .0568, 1.838),
                                  polar(a+pi/4, .0614, 1.838+sign*.015)], .0008, gold)

ball = bmesh.new()
bmesh.ops.create_uvsphere(ball, u_segments=64, v_segments=40, radius=.069)
ball_mesh = bpy.data.meshes.new('Ward • jade focus')
ball.to_mesh(ball_mesh)
ball.free()
stone = bpy.data.objects.new('Ward • jade focus', ball_mesh)
stone.location = (.36, -.346, 1.31)
bpy.context.collection.objects.link(stone)
stone.data.materials.append(jade)
for polygon in stone.data.polygons:
    polygon.use_smooth = True
light = bpy.data.lights.new('Ward • spill', 'POINT')
light.color = (.065, .91, .78)
light.energy = 1.65
light.shadow_soft_size = .046
spill = bpy.data.objects.new('Ward • spill', light)
spill.location = (.311, -.33, 1.244)
bpy.context.collection.objects.link(spill)


def glove_cuff(wrist, elbow):
    p = V(wrist)
    a = (p-V(elbow)).normalized()
    levels = [(-.06, .039), (-.054, .041), (-.043, .039), (-.025, .031),
              (-.009, .033), (.006, .03), (.013, .034)]
    sweep('Glove • gathered cuff', [p+t*a for t, r in levels],
          [r for t, r in levels], hide, aspect=.89, n=24)
    for t, width, r, mat in [(-.056, .006, .042, edge), (-.048, .003, .04, thread),
                             (-.022, .021, .0355, edge), (-.019, .004, .0362, gold),
                             (-.006, .004, .0362, gold)]:
        sweep('Glove • piping', [p+(t+f*width)*a for f in (0, .02, .98, 1.)], [r]*4,
              mat, aspect=.9, n=24)


def digit(path, radius, axis):
    """Taper over the knuckles, leaving a little extra hide at each bend."""
    path = [V(p) for p in path]
    points, widths = [path[0]], [1.08*radius]
    for i in range(1, len(path)-1):
        r = radius*(1.04-.25*i/len(path))
        points.extend([path[i].lerp(path[i-1], .21), path[i], path[i].lerp(path[i+1], .23)])
        widths.extend([r*.94, r*1.11, r*.96])
    tip = path[-1]
    points.extend([tip.lerp(path[-2], .32), tip, tip+(tip-path[-2]).normalized()*radius*.42])
    widths.extend([.81*radius, .75*radius, .32*radius])
    sweep('Glove • finger', points, widths, hide, axis, 1.03)
    sweep('Glove • seam', [p + V(axis)*w*.933 for p, w in zip(points[1:-2], widths[1:-2])],
          [.00055]*(len(points)-3), edge, n=6)


glove_cuff((-.343, -.213, 1.087), (-.247, -.015, .995))
sweep('Glove • closed palm', [(-.329, -.193, 1.077), (-.35, -.219, 1.093),
      (-.373, -.23, 1.111), (-.4, -.231, 1.119), (-.421, -.25, 1.121),
      (-.426, -.262, 1.12)], [.027, .032, .042, .048, .045, .038], hide, (0, 0, 1), .48)
for i, dz in enumerate((.033, .011, -.01, -.0295)):
    z = 1.12+dz
    digit([(-.418, -.245, z), (-.425, -.266, z+.001), (-.411, -.291, z),
           (-.389, -.296, z-.005), (-.374-.002*i, -.281, z-.012)],
          (.0117, .0115, .0109, .0095)[i], (0, 0, 1))
digit([(-.363, -.224, 1.117), (-.356, -.244, 1.142), (-.36, -.265, 1.145),
       (-.367, -.282, 1.131), (-.382, -.29, 1.119)], .0148, (0, 0, 1))

glove_cuff((.323, -.265, 1.135), (.25, -.015, 1.01))
sweep('Glove • open palm', [(.313, -.246, 1.122), (.326, -.269, 1.137),
      (.337, -.294, 1.153), (.347, -.316, 1.16), (.353, -.342, 1.163),
      (.356, -.362, 1.169), (.358, -.371, 1.172)],
      [.025, .029, .039, .045, .049, .044, .036], hide, (1, 0, 0), .48)
for i, (dx, length, rise) in enumerate([(.03, .073, .058), (.008, .085, .049),
                                       (-.014, .078, .046), (-.034, .061, .037)]):
    x = .357+dx
    y = -.356 + (.007 if i == 3 else 0.)
    digit([(x, y, 1.16), (x+.005, y-.022, 1.171),
           (x+.013+dx*.21, y-length*.73, 1.167+rise*.34),
           (x+.016+dx*.3, y-length*.95, 1.166+rise*.68),
           (x+.014+dx*.37, y-length, 1.166+rise)], [.0113, .0116, .0106, .009][i], (1, 0, 0))
digit([(.365, -.312, 1.153), (.39, -.314, 1.163), (.411, -.316, 1.183),
       (.423, -.336, 1.201), (.423, -.356, 1.213)], .015, (0, 1, 0))
for i in (-1, 0, 1):
    pts = [(.325+i*.012, -.277, 1.127), (.334+i*.018, -.304, 1.136+i*i*.001),
           (.347+i*.022, -.332, 1.14+i*i*.003), (.354+i*.024, -.355, 1.147+i*i*.003)]
    cord('Glove • welt', pts, .0013, edge)
    for a, b in zip(pts, pts[1:]):
        for k in range(4):
            v = V((0, 0, -.0012))
            cord('Glove • stitches', [V(a).lerp(V(b), (k+t)/4)+v for t in (0., .55)], .00045, thread)
