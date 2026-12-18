"""Crossfire spell choreography in world metres, keyed for 24 fps."""
from math import cos, sin, pi, tau
from random import Random

import bpy
from mathutils import Vector as V


UP = V((0, 0, 1))


def _radial(a):
    return V((cos(a), sin(a), 0))


def _key(item, prop, value, frame):
    setattr(item, prop, value)
    item.keyframe_insert(data_path=prop, frame=frame)


def _object(name, data):
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.visible_shadow = False
    return obj


def _material(name, rgb, gain):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes['Principled BSDF'].inputs
    shader['Base Color'].default_value = mat.diffuse_color
    shader['Roughness'].default_value = .18
    shader['Emission Color'].default_value = mat.diffuse_color
    shader['Emission Strength'].default_value = gain
    return mat


def _gem(name, materials):
    # Two offset hexagonal girdles split the spear into alternating bright planes.
    verts = [(0, 0, -.5)]
    for radius, z, angle in ((.72, -.32, 0), (1, -.16, .33)):
        for i in range(6):
            verts.append(_radial(angle + i*tau/6)*radius + UP*(z + .039*(i%2)))
    verts.append((0, 0, .5))
    faces = []
    for i in range(6):
        a, b = 1+i, 1+(i+1)%6
        faces.extend([(0, b, a), (a, b, b+6), (a, b+6, a+6), (a+6, b+6, 13)])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    for mat in materials:
        mesh.materials.append(mat)
    for face in mesh.polygons:
        face.material_index = (face.index + face.index//8) % len(materials)
    mesh.update()
    return mesh


def _spark(name, gem, radius, length, axis, envelope):
    obj = _object(name, gem)
    obj.rotation_euler = axis.to_track_quat('Z', 'Y').to_euler()
    for f, weight in envelope:
        _key(obj, 'scale', V((radius, radius, length))*weight, f)
    return obj


def _lamp(name, color, keys):
    data = bpy.data.lights.new(name, 'POINT')
    data.color = color
    data.shadow_soft_size = .34
    obj = _object(name, data)
    for f, pos, watts in keys:
        _key(obj, 'location', pos, f)
        _key(obj, 'scale', (float(watts > 0),)*3, f)
        _key(data, 'energy', watts, f)


def _thread(name, mat, path, width, start, end, lag):
    # Draw and reel in a tapered filament along a fixed path. Key the two
    # ends independently so its wake stays behind the moving point of light.
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.materials.append(mat)
    curve.bevel_resolution = 1
    curve.use_fill_caps = True
    line = curve.splines.new('POLY')
    line.points.add(80)
    origin = path(0)
    for i, p in enumerate(line.points):
        t = i/80
        p.co = (*(path(t)-origin), 1)
        p.radius = .22 + .78*sin(pi*t)**.5
    obj = _object(name, curve)
    obj.location = origin
    for f, s in [(start, 0), (start+1, 1), (end+lag-1, 1), (end+lag, 0)]:
        _key(obj, 'scale', (s,)*3, f)
    for f in range(start, end+1):
        t = (f-start)/(end-start)
        _key(curve, 'bevel_factor_end', t, f)
        _key(curve, 'bevel_factor_start', t, f+lag)
    for f, s in [(start, 0), (start+2, 1), (end, 1), (end+lag, 0)]:
        _key(curve, 'bevel_depth', width*s, f)


def _gather(prefix, gem, rng, origin, release):
    for i in range(18):
        a = tau*i/18
        r = rng.uniform(.21, .46)
        h = rng.uniform(-.33, .33)
        start = release-rng.randint(7, 12)
        p = _spark(prefix+'Convergence', gem, .014, .063, UP,
                   [(start, 0), (start+3, 1), (release, 0)])
        for f in range(start, release+1):
            t = (release-f)/(release-start)
            _key(p, 'location', origin + (_radial(a-1.8*t)*r + UP*h)*t, f)


def ice(release, impact, origin, miss):
    """Mira's lance breaks at the missed shot's contact point on the ground."""
    rng = Random(113)
    frost = _material('Ice | Rime', (.055, .54, 1), 3)
    blue = _material('Ice | Glacier', (.015, .18, .74), 1.2)
    white = _material('Ice | Glint', (.38, .92, 1), 9)
    gem = _gem('Ice | Crystal', [frost, blue, white, frost, blue])
    fleck = _gem('Ice | Speck', [white])
    _gather('Ice | ', fleck, rng, origin, release)
    axis = (miss-origin).normalized()
    side = axis.cross(UP).normalized()
    high = side.cross(axis)
    duration = impact-release
    light = [(release-12, origin, 0), (release-4, origin, 60)]
    # The spear sprouts six swept barbs. Keep its tip exactly on the soil
    # at contact, with the longer tail still above the ground.
    for i in range(7):
        a = i*tau/6
        ray = side*cos(a) + high*sin(a)
        length = rng.uniform(.44, .71) if i else 1.24
        p = _spark('Ice | Barb' if i else 'Ice | Lance', gem,
                   .042 if i else .115, length, axis-ray*.31 if i else axis,
                   [(release-10+i, 0), (release, .28), (release+2, 1),
                    (impact, 1), (impact+1, 0)])
        for j in range(duration+1):
            t = j/duration
            pos = origin.lerp(miss-axis*.62, t)
            if i:
                pos += (ray*.128-axis*.202)*min(1, j*.5)
            else:
                light.append((release+j, pos + UP*.1, 130 if j < duration else 215))
            _key(p, 'location', pos, release+j)
    _lamp('Ice | Reflected light', (.105, .56, 1), light + [
        (impact+1, miss+UP*.23, 245), (impact+5, miss+UP*.29, 64),
        (impact+14, miss+UP*.23, 0)])
    for i in range(5):
        def wake(t):
            a = i*pi/2 + t*8
            r = (.15 if i else 0)*sin(t*pi)
            return origin.lerp(miss, t) + (side*cos(a)+high*sin(a))*r
        _thread('Ice | Wake', frost if i else white, wake, .009 if i else .022,
                release, impact, 4+i)
    for i in range(53):
        t = rng.uniform(.02, .91)
        f = release+round(t*duration)
        pos = origin.lerp(miss, t)
        drift = side*rng.uniform(-.29, .29) + high*rng.uniform(-.22, .24)
        p = _spark('Ice | Spindrift', gem if i%3 else fleck,
                   rng.uniform(.006, .022), rng.uniform(.05, .21), axis,
                   [(f, 0), (f+2, 1), (f+rng.randint(5, 10), 0)])
        _key(p, 'location', pos, f)
        _key(p, 'location', pos+drift+axis*.37, f+6)
    for i in range(42):
        # Ballistic fan biased in the direction of flight.
        d = rng.randint(7, 20)
        outward = _radial(i*2.4)*rng.uniform(.23, 1.17) + V((axis.x, axis.y, 0))*.22
        size = rng.uniform(.03, .27)
        p = _spark('Ice | Splinter', gem if i%3 else fleck, size*.156, size,
                   outward+UP*.53, [(impact-1, 0), (impact, .28),
                   (impact+2, 1), (impact+d, 0)])
        rot = V(p.rotation_euler)
        spin = V([rng.uniform(-4, 4) for _ in range(3)])
        for j in range(d+1):
            t = j/d
            z = .046 + .5*9.81*(d/24)**2*t*(1-t)
            _key(p, 'location', miss+outward*t+UP*z, impact+j)
            _key(p, 'rotation_euler', rot+spin*t, impact+j)


def heal(release, impact, origin, recipient, bend=0.):
    """Iva sends a golden braid to Mira and the light spirals up around her."""
    rng = Random(114)
    gold = _material('Heal | Amber', (1, .32, .022), 5)
    glint = _material('Heal | Candlelight', (1, .69, .18), 10)
    gem = _gem('Heal | Seed', [glint, gold, glint])
    _gather('Heal | ', gem, rng, origin, release)
    target = recipient+UP*1.03
    side = (target-origin).cross(UP).normalized()

    def arc(t):
        return origin.lerp(target, t)+(UP*.43+side*bend)*sin(pi*t)

    for i in range(3):
        def braid(t):
            a = i*pi + tau*t
            return arc(t) + (side*cos(a)+UP*sin(a))*(.119*sin(pi*t) if i else 0)
        _thread('Heal | Braid', gold if i else glint, braid,
                .011 if i else .024, release, impact, 8+i)
    seed = _spark('Heal | Blessing', gem, .094, .24, UP,
                  [(release-12, 0), (release, 1), (impact, 1), (impact+4, 0)])
    light = [(release-12, origin, 0), (release-4, origin, 53)]
    for f in range(release, impact+1):
        pos = arc((f-release)/(impact-release))
        _key(seed, 'location', pos, f)
        light.append((f, pos, 105))
    _lamp('Heal | Reflected light', (1, .52, .099), light + [
        (impact+3, target+side*.45, 160), (impact+9, target+side*.48+UP*.26, 93),
        (impact+24, target+side*.48+UP*.54, 0)])
    for i in range(2):
        def spiral(t):
            a = i*pi + t*tau*1.1
            return recipient + _radial(a)*(.34+.12*sin(pi*t)) + UP*(.18+1.45*t)
        _thread('Heal | Ascension', gold if i else glint, spiral,
                .009, impact, impact+15, 8)
    for i in range(64):
        a = rng.random()*tau
        r = rng.uniform(.29, .57)
        h = rng.uniform(.13, 1.37)
        start = impact+rng.randint(0, 9)
        end = start+rng.randint(9, 16)
        size = rng.uniform(.01, .029)
        p = _spark('Heal | Ember', gem, size, size*3, UP,
                   [(start, 0), (start+4, 1), (end, 0)])
        for f in range(start, end+1):
            t = (f-start)/(end-start)
            pos = recipient+_radial(a+.85*t)*r+UP*(h+.65*t)
            _key(p, 'location', pos, f)
