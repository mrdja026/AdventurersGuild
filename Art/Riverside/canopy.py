"""Seeded deciduous and evergreen trees in metres, each a single instancable mesh."""

import math
import random

import bpy
from mathutils import Vector


UP = Vector((0, 0, 1))
PHI = 2.399963
PALETTE = {
    "oak": [(0.027, .061, .012), (.055, .108, .016), (.098, .155, .021),
            (.17, .212, .033), (.28, .275, .041), (.49, .278, .037)],
    "willow": [(.041, .084, .028), (.08, .14, .041), (.136, .196, .042),
               (.195, .248, .058), (.31, .34, .083), (.53, .41, .085)],
    "fir": [(.012, .036, .024), (.018, .058, .036), (.026, .081, .045),
            (.043, .114, .056), (.095, .165, .059), (.18, .199, .064)],
}


def polar(angle, r=1, z=0):
    return Vector((math.cos(angle)*r, math.sin(angle)*r, z))


def material(name, color, leaf):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    tree = mat.node_tree
    link = tree.links.new

    def node(key, x, y):
        item = tree.nodes.new("ShaderNode" + key)
        item.location = (x, y)
        return item

    surface = tree.nodes.get("Principled BSDF")
    surface.inputs["Roughness"].default_value = .55 if leaf else .87
    surface.inputs["Specular IOR Level"].default_value = .17
    surface.inputs["Base Color"].default_value = mat.diffuse_color
    if leaf:
        # A separate transmitted lobe catches the warm sky on the shaded side.
        output = tree.nodes.get("Material Output")
        output.location.x = 800
        soft = node("BsdfTranslucent", 80, 390)
        soft.inputs[0].default_value = (color[0]*1.55, color[1]*1.42, color[2]*.89, 1)
        mix = node("MixShader", 530, 220)
        mix.inputs[0].default_value = .34
        link(surface.outputs[0], mix.inputs[1])
        link(soft.outputs[0], mix.inputs[2])
        link(mix.outputs[0], output.inputs[0])
    else:
        # Stretch ridges along the trunk, then mottle with patches of lichen.
        coord = node("TexCoord", -1270, 200)
        scale = node("VectorMath", -1060, 200)
        scale.operation = 'MULTIPLY'
        scale.inputs[1].default_value = (1, 1, .16)
        link(coord.outputs['Object'], scale.inputs[0])
        ridges = node("TexNoise", -840, 200)
        ridges.inputs["Scale"].default_value = 14
        ridges.inputs["Detail"].default_value = 6
        ridges.inputs["Roughness"].default_value = .68
        ridges.inputs["Distortion"].default_value = .38
        link(scale.outputs[0], ridges.inputs[0])
        moss = node("TexNoise", -840, 600)
        moss.inputs["Scale"].default_value = 3.9
        moss.inputs["Detail"].default_value = 7
        link(coord.outputs["Object"], moss.inputs[0])
        threshold = node("Math", -590, 610)
        threshold.operation = 'GREATER_THAN'
        threshold.inputs[1].default_value = .608
        link(moss.outputs[0], threshold.inputs[0])
        bark = node("ValToRGB", -600, 200)
        bark.color_ramp.elements[0].position = .34
        bark.color_ramp.elements[0].color = (.016, .01, .006, 1)
        bark.color_ramp.elements.new(.49).color = (*color, 1)
        bark.color_ramp.elements[-1].position = .68
        bark.color_ramp.elements[-1].color = (.29, .222, .159, 1)
        link(ridges.outputs[0], bark.inputs[0])
        mix = node("MixRGB", -270, 360)
        mix.inputs[2].default_value = (.139, .155, .082, 1)
        link(threshold.outputs[0], mix.inputs[0])
        link(bark.outputs[0], mix.inputs[1])
        link(mix.outputs[0], surface.inputs["Base Color"])
        bump = node("Bump", -270, -60)
        bump.inputs["Strength"].default_value = .72
        bump.inputs["Distance"].default_value = .043
        link(ridges.outputs[0], bump.inputs['Height'])
        link(bump.outputs[0], surface.inputs["Normal"])
    return mat


def build(kind, seed):
    """Link one tree to the current collection. Willow crowns lean toward -Y."""
    colors = PALETTE[kind]
    rng = random.Random(seed)
    rand = rng.uniform
    verts, faces, slots = [], [], []
    phase = rand(0, math.tau)

    def stem(points, radius, sides=3, end=.12):
        start = len(verts)
        ridges = [rand(.84, 1.16) for _ in range(sides)]
        for i, p in enumerate(points):
            direction = (points[min(i+1, len(points)-1)] - points[max(i-1, 0)]).normalized()
            if not i:
                across = direction.orthogonal().normalized()
            out = direction.cross(across).normalized()
            across = out.cross(direction)
            t = i/(len(points)-1)
            size = radius[i] if isinstance(radius, list) else radius*(1-(1-end)*t)
            base = len(verts)
            for k in range(sides):
                angle = k*math.tau/sides + .47*t
                normal = math.cos(angle)*across + math.sin(angle)*out
                verts.append(p + normal*size*ridges[k]*rand(.95, 1.05))
                if i:
                    a, b = base+k, base+(k+1)%sides
                    faces.append((a-sides, b-sides, b, a))
                    slots.append(0)
        if sides > 4:
            faces.extend((tuple(reversed(range(start, start+sides))), tuple(range(base, base+sides))))
            slots.extend((0, 0))

    def blade(p, axis, width, tone):
        # The two halves meet in a raised vein. Vary roll independently of pitch.
        across = axis.cross(UP).normalized()
        normal = across.cross(axis).normalized()
        roll = rand(-1.05, 1.05)
        side = width*(math.cos(roll)*across + math.sin(roll)*normal)
        mid = p + axis*rand(.39, .59) - normal*(width*.27)
        i = len(verts)
        verts.extend((p, mid+side, p+axis, mid-side))
        faces.extend(((i, i+1, i+2), (i, i+2, i+3)))
        shade = max(1, min(6, round(tone + rand(-1.35, 1.35))))
        slots.extend((shade, shade))

    def spray(p, direction, tone):
        tip = p + direction
        stem([p, tip], .005, end=.36)
        a = rand(0, math.tau)
        for j in range(18):
            t = (j+1)/18
            axis = (polar(a+j*PHI, 1, rand(-.92, .58)) + direction*1.9).normalized()
            size = rand(.109, .188)
            width = rand(.115, .18) if kind == 'willow' else rand(.22, .33)
            blade(p.lerp(tip, t), axis*size, size*width, tone + .46*t)

    def frond(p, angle, length, tone):
        # Young willow shoots arc out at first, then hang in loose curtains.
        path = [p]
        drift = polar(angle, rand(.26, .57))
        for j in range(1, 8):
            t = j/7
            path.append(p + drift*(1-(1-t)**5) - UP*(length*t**1.22)
                        + polar(angle+1.57, .052*math.sin(10*t)) + Vector((.17*t, 0, 0)))
        stem(path, .008, end=.17)
        for j in range(61):
            t = (j+1)/61
            k = min(6, int(t*7))
            pos = path[k].lerp(path[k+1], t*7-k)
            vec = polar(angle+j*PHI, rand(.074, .145), rand(-.20, .052)-.06*t)
            blade(pos, vec, rand(.018, .031), tone+.85*t)

    def broadleaf(willow):
        lean = Vector((.22, -1.48, 0)) if willow else polar(phase, .47)
        trunk = []
        for j in range(19):
            t = j/18
            h = -.34 + t*(4.99 if willow else 6.51)
            bend = max(0, (t-.12)/.88)
            trunk.append(UP*h + lean*(bend+.12*math.sin(bend*5)) +
                         polar(phase+t*9, .24*math.sin(bend*7)))
        stem(trunk, [.54, .48, .417] + [.373*(1-j/17)**.73 for j in range(1, 17)], 24)
        for i in range(13):
            t = i/12
            a = phase + i*PHI + rand(-.24, .24)
            base = trunk[6+int(t*12)]
            reach = (2.57 if willow else 2.93)*rand(.8, 1.12)*(1-.85*t**3)
            rise = (rand(1.5, 2.39) if willow else rand(1.24, 2.48))*(1-.72*t**3)
            arm = [base]
            curve = rand(-.49, .49)
            for j in range(1, 10):
                f = j/9
                dz = rise*f + (.57 if willow else -.21)*math.sin(f*math.pi)
                arm.append(base + polar(a+curve*math.sin(3*f), reach*f, dz)
                           + polar(a+j*PHI, .10, rand(-.11, .11)))
            # Round the elbows without straightening the long sweep of the limb.
            arm[1:-1] = [p*.6 + (arm[j-1]+arm[j+1])*.2 for j,p in enumerate(arm[1:-1], 1)]
            stem(arm, .19-.128*t, 10)
            if not willow and i%2 == 0:
                snag = arm[3]
                elbow = snag + polar(a+1.25, .39, .17)
                stem([snag, elbow, elbow + polar(a+1.39, .15, .24)], .045, 6, .42)
                stem([elbow, elbow + polar(a+.54, .25, .038)], .016)
            for j in range(8):
                fork = arm[2+j] if willow else arm[4+round(j*5/7)]
                b = a + (-1)**j*rand(.39, 1.57)
                offset = polar(b, rand(.44, .97), rand(.1, .79))
                limb = [fork + offset*(k/4) + UP*(.17*math.sin(k*.85)) for k in range(5)]
                stem(limb, .042-.022*t, 5)
                tone = rand(1.45, 3.34) + .52*t
                if willow:
                    for n in range(3):
                        spray(limb[2+n], polar(b+PHI*n, .35, rand(.08, .32)), tone)
                    drop = min(min(p.z for p in limb[2:])-.32, rand(1.47, 3.56))
                    for k in range(6):
                        frond(limb[2+k%3], b+k*PHI, drop*rand(.63, 1), tone)
                else:
                    for k in range(4):
                        pos = limb[1+k]
                        c = b+k*PHI
                        v = polar(c, rand(.27, .59), rand(-.38, .58))
                        elbow = pos + v*.46 + polar(c+1.57, .094)
                        stem([pos, elbow, pos+v], .016)
                        for n in range(5):
                            pt = elbow.lerp(pos+v, n/4)
                            spray(pt, v*.35 + polar(c+n*PHI, rand(.19, .36), rand(-.23, .32)),
                                  tone + rand(-.65, .85))

    def fir():
        leader = [UP*(j*.30-.31) + polar(phase+j*.23, .004*j) for j in range(32)]
        stem(leader, [.32, .259] + [.213*(1-j/30)**.86 for j in range(30)], 16)
        for i in range(93):
            t = i/92
            a = phase+i*PHI + rand(-.24, .24)
            size = rand(.8, 1.14)*(1.83*(1-t)**.86+.089)
            root = leader[5+int(t*26)]
            arm = [root]
            for j in range(1, 9):
                f = j/8
                z = size*(-.41*math.sin(f*2.76)+.46*t*f) + .18*f
                arm.append(root + polar(a+rand(-.064,.064), f*size, z))
            stem(arm, .014+.038*(1-t), 5)
            for j in range(16):
                k = 1+j//2
                b = a + (-1)**j*rand(.63, 1.41)
                tone = rand(1.43, 2.89) + t
                v = polar(b, (.16+.23*size)*(1.26-.65*k/8), rand(-.21, .11)+.12*t)
                origin = arm[k]
                stem([origin, origin+v], .006)
                for n in range(33):
                    f = (n+1)/33
                    p = origin + v*f
                    axis = polar(b+(-1)**n*rand(.22, 1.54), rand(.067, .163), rand(-.126, .068))
                    blade(p, axis, rand(.014, .034), tone+f)

    for i in range(10):
        a = i*PHI+phase
        r = rand(.75, 1.35) * (.58 if kind == "fir" else 1)
        root = [polar(a, .08*r, .415*r), polar(a, .34*r, .21*r),
                polar(a+.14, .63*r, .105*r), polar(a, .94*r, .045*r),
                polar(a-.14, 1.25*r, -.22)]
        stem(root, .169*r, 9)
        stem([root[2], polar(a+.46, .91*r, .035), polar(a+.61, 1.34*r, -.13)], .071*r, 6)

    if kind == 'fir':
        fir()
    else:
        broadleaf(kind == 'willow')
    mesh = bpy.data.meshes.new(f"Riverside {kind} {seed}")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material("Riverbank | fissured bark", (.106, .071, .043), False))
    for k, color in enumerate(colors):
        mesh.materials.append(material(f"Riverbank | {kind} {k}", color, True))
    mesh.polygons.foreach_set("material_index", slots)
    mesh.polygons.foreach_set("use_smooth", [s == 0 for s in slots])
    mesh.update()
    obj = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj
