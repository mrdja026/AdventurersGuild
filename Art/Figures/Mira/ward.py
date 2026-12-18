"""Mira's eightfold ward. All transforms are keyed, with no handlers or simulation."""

from math import cos, pi, sin, tau
from random import Random

import bpy
from mathutils import Matrix, Vector


def _ease(frame, start, end):
    t = max(0., min(1., (frame - start) / (end - start)))
    return t*t*(3. - 2.*t)


def _polar(angle, radius, z=0.):
    return (radius*cos(angle), radius*sin(angle), z)


def _arc(radius, a=0., length=tau, z=0., steps=144):
    return [_polar(a + length*i/steps, radius, z) for i in range(steps+1)]


def _key(item, prop, frame, value):
    setattr(item, prop, value)
    item.keyframe_insert(data_path=prop, frame=frame)


def _scale(obj, frame, factor):
    _key(obj, 'scale', frame, (max(.0001, factor),)*3)


def _ink(name, rgb, level, envelope):
    mat = bpy.data.materials.new('Ward | ' + name)
    mat.diffuse_color = (*rgb, 1.)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    nodes.clear()
    shader = nodes.new('ShaderNodeEmission')
    shader.inputs['Color'].default_value = (*rgb, 1.)
    output = nodes.new('ShaderNodeOutputMaterial')
    output.location.x = 225
    mat.node_tree.links.new(shader.outputs[0], output.inputs['Surface'])
    for f, strength in envelope:
        _key(shader.inputs['Strength'], 'default_value', f, level*strength)
    return mat


def build_ward(scene, samples):
    """Use the orb's world centres at frames 1–121. Return the new collection."""
    collection = bpy.data.collections.new('Ward | eightfold seal')
    scene.collection.children.link(collection)
    rng = Random(2901)
    strike = Vector((-.428, -.308, .008))
    normal = Vector((.596, -.791, .21)).normalized()
    right = Vector((-normal.y, normal.x, 0.)).normalized()
    basis = Matrix((right, normal.cross(right), normal)).transposed()
    centre = Vector((.88, -.98, 1.24))
    pulse = [(1, 0), (50, 0), (54, .68), (63, 1.65), (68, 1.06), (76, .92),
             (83, 1.08), (91, .66), (99, .17), (101, 0), (121, 0)]
    water = _ink('tide', (.008, .78, .67), 4.4, pulse)
    white = _ink('spindrift', (.17, .95, .86), 7., pulse)
    gold = _ink('gilt', (1., .47, .064), 3.4, pulse)
    mist = _ink('undertone', (.015, .55, .55), 1.8, pulse)
    impact = _ink('resonance', (.035, .94, .76), 5.1,
                  [(1, 0), (29, 0), (30, 1.1), (34, .65), (39, .11), (42, 0), (121, 0)])

    def add(name, data=None, parent=None):
        obj = bpy.data.objects.new('Ward | ' + name, data)
        collection.objects.link(obj)
        obj.parent = parent
        if data is None:
            obj.empty_display_size = .045
        if obj.type in ('CURVE', 'MESH'):
            # Tiny emissive shapes otherwise act as extremely noisy light sources.
            # The broader animated spill lamp provides their illumination.
            obj.visible_shadow = obj.visible_diffuse = obj.visible_volume_scatter = False
        return obj

    def curves(name, paths, material, width, parent=None, taper=False):
        shape = bpy.data.curves.new(name, 'CURVE')
        shape.dimensions = '3D'
        shape.bevel_depth = width
        shape.bevel_resolution = 0
        shape.use_fill_caps = True
        shape.materials.append(material)
        for path in paths:
            line = shape.splines.new('POLY')
            line.points.add(len(path)-1)
            for k, (point, co) in enumerate(zip(line.points, path)):
                point.co = (*co, 1.)
                if taper:
                    point.radius = .05 + .95*sin(pi*k/(len(path)-1))**.63
        return add(name, shape, parent)

    def animate(obj, first, last, spin, scale):
        for f in (1, first-1, last+1, 121):
            _scale(obj, f, 0.)
            _key(obj, 'rotation_euler', f, (0., 0., 0. if f != last+1 else spin*(last+1-first)))
        for f in range(first, last+1):
            _scale(obj, f, scale(f))
            _key(obj, 'rotation_euler', f, (0., 0., spin * (f-first)))

    def lamp(name, rgb, size, envelope):
        light = bpy.data.lights.new(name, 'POINT')
        light.color = rgb
        light.shadow_soft_size = size
        light.use_shadow = False
        for frame, power in envelope:
            _key(light, 'energy', frame, power)
        return add(name, light)

    # Impact at the staff heel. Different radii and lifetimes break up the ripple.
    lamp('heel flash', (.05, .87, .79), .09, [(1, 0), (29, 0), (30, 5.5), (33, 1.8),
                                              (38, 0), (121, 0)]).location = strike + Vector((0., 0., .07))
    for i in range(2):
        arcs = [_arc(.14+i*.08, a*tau/5, 1.15-i*.22, steps=24) for a in range(5)]
        ring = curves('heel ripple', arcs, impact, .002, taper=True)
        ring.location = strike
        animate(ring, 30+i, 39+i, .055-i*.085, lambda f: 1.-((40-f)/11)**2)
        for f, w in [(30, .0022), (35, .0015), (40, .00004), (121, .0022)]:
            _key(ring.data, 'bevel_depth', f, w)
    sparks = []
    for i in range(17):
        a, r, h = rng.uniform(0, tau), rng.uniform(.037, .136), rng.uniform(.013, .103)
        sparks.append([_polar(a, r*k, h*k) for k in (.74, .93, 1.)])
    obj = curves('heel sparks', sparks, impact, .0016, taper=True)
    animate(obj, 30, 39, .01, lambda f: .38 + (f-30)*.115)
    for f in range(30, 40):
        _key(obj, 'location', f, strike-Vector((0., 0., .0018*(f-30)**2)))
    _key(obj, 'location', 121, strike)

    # A travelling aperture. The hand launches it and the crest then hangs in space.
    root = add('outward push')
    root.rotation_euler = basis.to_euler()
    spill = lamp('reflected light', (.028, .93, .79), .265, [(1, 0), (37, 0),
                 (48, 2.7), (55, 7.), (62, 27.), (66, 19.), (77, 14.), (85, 12.),
                 (92, 5.), (100, 0), (121, 0)])
    for f in range(1, 122):
        hand = Vector(samples[f])
        reach = _ease(f, 52, 69)
        drift = (.031*sin((f-68)*.139) + .122*_ease(f, 83, 101))*reach
        pos = hand.lerp(centre, reach) + normal*drift
        _key(root, 'location', f, pos if 51 <= f <= 101 else (0., 0., 0.))
        bounce = hand.lerp(pos, .49) if f < 101 else hand
        _key(spill, 'location', f, bounce + Vector((0., 0., .081)))
        radius = .132 + .868*_ease(f, 51, 64) + .07*sin(pi*_ease(f, 56, 68))
        radius += .012*sin((f-65)*.36)*reach + .145*_ease(f, 83, 101)
        _scale(root, f, radius if 52 <= f < 101 else 0.)

    # The primary lines draw themselves in opposite directions. The intervening
    # space stays open so the hand and the target remain visible through the seal.
    for i, (r, w, mat) in enumerate([(.547, .0038, water), (.53, .00155, gold),
                                      (.458, .002, water), (.406, .0012, mist)]):
        line = curves('protective circle', [_arc(r, pi*i/2, tau*(-1)**i)], mat, w, root)
        for f, start, end in [(1, 0., 0.), (51+i, 0., 0.), (59+i, 0., 1.),
                              (83+i, 0., 1.), (94+i, 1., 1.), (121, 0., 0.)]:
            _key(line.data, 'bevel_factor_start', f, start)
            _key(line.data, 'bevel_factor_end', f, end)

    petals, lozenges, rays, marks, crosses = [], [], [], [], []
    for i in range(8):
        a = i*pi/4
        petals.append([_polar(a + (pi/4)*t, .471-.226*sin(pi*t)**1.8, .002)
                       for t in (k/40 for k in range(41))])
        for sign in (-1., 1.):
            lozenges.append([_polar(a+sign*theta, r, .006) for theta, r in
                             [(0., .421), (.049, .494), (0., .565)]])
            rays.append([_polar(a+sign*theta, r, .009) for theta, r in
                         [(0., .475), (.021, .494), (0., .53)]])
        rays.append(_arc(.503, a+.079, pi/4-.158, .001, 35))
        crosses.extend([[_polar(a+pi/8, r) for r in (.194, .311)],
                        [_polar(a+pi/8+t, .252) for t in (-.131, .131)]])
        for j in range(1, 10):
            angle = a + j*pi/40
            marks.append([_polar(angle, .468), _polar(angle, .49 if j % 2 else .478)])

    outer = add('circumference', parent=root)
    inner = add('tracery', parent=root)
    curves('lanterns', lozenges, gold, .0026, outer)
    curves('spearheads', rays, white, .00235, outer, True)
    curves('graduations', marks, gold, .00185, outer)
    curves('rosette', petals, gold, .00235, inner, True)
    curves('crosses', crosses, gold, .00135, inner)
    curves('lattice', [[_polar(i*pi*3/4, .45) for i in range(9)]], water, .00158, inner)
    animate(outer, 55, 95, .012, lambda f: _ease(f, 54, 65))
    animate(inner, 55, 93, -.008, lambda f: _ease(f, 54, 64))
    for obj in [*outer.children, *inner.children]:
        width = obj.data.bevel_depth
        for f, factor in [(1, 1.), (82, 1.), (89, .45), (93, .027), (121, 1.)]:
            _key(obj.data, 'bevel_depth', f, width*factor)

    # Counter-rotating streaks travel above and below the plane of the ward.
    for j in range(5):
        paths = []
        for k in range(3):
            start = j*1.17 + k*tau/3
            length = rng.uniform(.43, 1.96)
            paths.append([_polar(start + length*t, .412 + j*.037 + .045*sin(pi*t+j),
                                 .115*sin(start+4*t)) for t in (i/38 for i in range(39))])
        arc = curves('tracer', paths, (white, water, gold, water, white)[j],
                     .0018+j*.00026, root, True)
        animate(arc, 52+j, 94+j, (-1)**j*(.037+j*.01),
                lambda f: .72+.28*_ease(f, 51, 64)+.11*_ease(f, 79, 98))
        for f, w in [(1, .002), (72, .0028), (84+j, .0024), (94+j, .00006), (121, .002)]:
            _key(arc.data, 'bevel_depth', f, w)

    # Batch motes in small clouds, each with its own velocity, birth and falloff.
    for i in range(15):
        start = 53+int(2.66*i)
        end = min(100, start+rng.randint(11, 19))
        lines = []
        for _ in range(22):
            a, r = rng.uniform(0, tau), rng.uniform(.235, .55)
            z, length = rng.uniform(-.14, .145), rng.uniform(.004, .04)
            lines.append([_polar(a + t*length, r+t*length*.6, z) for t in (0., .58, 1.)])
        motes = curves('drifting embers', lines, (white, gold, water)[i % 3],
                       .0025, root, True)
        animate(motes, start, end, .024, lambda f: .81+.63*(f-start)/(end-start))
        for f in range(start, end+1):
            t = (f-start)/(end-start)
            _key(motes, 'location', f, (0., .07*t-.144*t*t, .186*t))
            _key(motes.data, 'bevel_depth', f, .00002+.0036*sin(t*pi))
        _key(motes, 'location', 121, (0., 0., 0.))
        _key(motes.data, 'bevel_depth', 121, .00002)
    return collection
