"""Riverside's oak footbridge. Call build() in the desired collection, Z up."""

import math
from random import Random

import bpy
from mathutils import Vector


def _surface(name, low, high, grain, roughness=.76, metal=0, glow=0):
    mat = bpy.data.materials.new("Crossing | " + name)
    mat.diffuse_color = (*high, 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    wire = mat.node_tree.links.new
    shader = nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metal
    if glow:
        shader.inputs["Emission Color"].default_value = (*high, 1)
        shader.inputs["Emission Strength"].default_value = glow

    def node(kind, x, y):
        n = nodes.new("ShaderNode" + kind)
        n.location = (x, y)
        return n

    # Distort in physical space first, then stretch the fibres down the timber.
    coord = node("TexCoord", -1390, 190).outputs["Object"]
    warp = node("TexNoise", -1180, -70)
    warp.inputs["Scale"].default_value = 4.4
    warp.inputs["Detail"].default_value = 2
    wire(coord, warp.inputs["Vector"])
    bend = node("VectorMath", -955, 85)
    bend.operation = "MULTIPLY_ADD"
    wire(warp.outputs["Color"], bend.inputs[0])
    bend.inputs[1].default_value = (.037,) * 3
    wire(coord, bend.inputs[2])
    scale = node("VectorMath", -755, 85)
    scale.operation = "MULTIPLY"
    wire(bend.outputs[0], scale.inputs[0])
    scale.inputs[1].default_value = grain
    fibre = node("TexNoise", -550, 85)
    wire(scale.outputs[0], fibre.inputs["Vector"])
    fibre.inputs["Scale"].default_value = 1
    fibre.inputs["Detail"].default_value = 5
    fibre.inputs["Roughness"].default_value = .59
    ramp = node("ValToRGB", -312, 210)
    for stop, pos, rgb in zip(ramp.color_ramp.elements, (.31, .69), (low, high)):
        stop.position = pos
        stop.color = (*rgb, 1)
    wire(fibre.outputs[0], ramp.inputs[0])
    wire(ramp.outputs[0], shader.inputs["Base Color"])
    bump = node("Bump", -298, -118)
    bump.inputs["Strength"].default_value = .44
    bump.inputs["Distance"].default_value = .002 if metal else .006
    wire(fibre.outputs[0], bump.inputs["Height"])
    wire(bump.outputs[0], shader.inputs["Normal"])
    return mat


class _Parts:
    """Batch small pieces of the same finish while keeping joinery editable."""

    def __init__(self, name, material, bevel=0):
        self.name, self.material, self.bevel = name, material, bevel
        self.verts, self.faces = [], []

    def loft(self, rings):
        start = len(self.verts)
        n = len(rings[0])
        self.faces.append(tuple(reversed(range(start, start + n))))
        for i, ring in enumerate(rings):
            a = len(self.verts)
            self.verts.extend(ring)
            if i:
                for j in range(n):
                    p, q = a + j, a + (j + 1) % n
                    self.faces.append((p - n, q - n, q, p))
        self.faces.append(tuple(range(a, a + n)))

    def turned(self, x, y, z, profile, sides=8, angle=0):
        self.loft([[(x + r * math.cos(angle + math.tau * i / sides),
                     y + r * math.sin(angle + math.tau * i / sides), z + h)
                    for i in range(sides)] for h, r in profile])

    def timber(self, a, b, w, d, cut=.009):
        self.path([a, b], _octagon(w, d, cut))

    def tube(self, points, r, sides=6):
        self.path(points, [(r * math.cos(i * math.tau / sides),
                            r * math.sin(i * math.tau / sides)) for i in range(sides)])

    def path(self, points, section):
        points = list(map(Vector, points))
        rings = []
        axis = (points[-1] - points[0]).normalized()
        u = Vector((1, 0, 0)) if abs(axis.x) < .94 else Vector((0, 1, 0))
        for i, p in enumerate(points):
            tangent = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            v = tangent.cross(u).normalized()
            u = v.cross(tangent)
            rings.append([p + u * x + v * y for x, y in section])
        self.loft(rings)

    def finish(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.materials.append(self.material)
        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        if self.bevel:
            bevel = obj.modifiers.new("Worn edges", "BEVEL")
            bevel.width = self.bevel
            bevel.segments = 2
            bevel.harden_normals = True
            obj.modifiers.new("Face normals", "WEIGHTED_NORMAL")
        return obj


def _octagon(width, depth, chamfer):
    x, y, c = width / 2, depth / 2, chamfer
    return [(x-c,-y), (x,-y+c), (x,y-c), (x-c,y), (-x+c,y), (-x,y-c), (-x,-y+c), (-x+c,-y)]


def _deck(y):
    return .425 * (1 - (y / 3.3) ** 2)


def _lantern(x, y, z, iron, brass, glass):
    """Six amber panes with crossing leadwork, scalloped hood and carry ring."""
    iron.turned(x, y, z, [(-.025,.104), (.018,.124), (.038,.08), (.093,.146), (.115,.146)], 6)
    brass.turned(x, y, z, [(.078,.136), (.09,.145)], 6)
    glass.turned(x, y, z, [(.108,.118), (.397,.154)], 6)
    iron.turned(x, y, z, [(.38,.168), (.41,.177), (.425,.212), (.439,.21),
                          (.47,.149), (.548,.077), (.6,.048), (.605,.023)], 6)
    brass.turned(x, y, z, [(.393,.177), (.404,.18)], 6)
    brass.turned(x, y, z, [(.575,.049), (.59,.056), (.611,.043), (.626,.018)])
    for i in range(6):
        def point(radius, height, j=i):
            a = j * math.pi / 3
            return x + radius * math.cos(a), y + radius * math.sin(a), z + height

        iron.tube([point(.119,.1), point(.157,.395)], .012)
        for j in (i-1, i+1):
            iron.tube([point(.126,.12), point(.158,.365,j)], .004)
        brass.tube([point(.211,.436), point(.15,.471), point(.078,.549), point(.05,.592)], .005)
        # Pierced-looking tear drops under each eave.
        px, py, pz = point(.193, .425)
        brass.turned(px, py, pz, [(-.064,.002), (-.043,.011), (-.014,.005), (0,.011)], 6)
    iron.tube([(x + .056*math.sin(a*.19), y, z+.677-.056*math.cos(a*.19)) for a in range(34)], .009)


def build():
    rng = Random(917)
    batches = []

    def batch(name, mat, bevel=0):
        pieces = _Parts(name, mat, bevel)
        batches.append(pieces)
        return pieces

    deck = []
    for grade, hue in enumerate(((.39,.225,.11), (.32,.172,.07), (.43,.268,.146), (.34,.215,.132))):
        mat = _surface("Oak %d" % grade, (.058,.026,.012), hue, (2.2,89,76))
        deck.append(batch("Hewn boards %d" % grade, mat, .004))
    post_oak = _surface("Smoked oak", (.027,.011,.005), (.225,.112,.052), (70,76,2.8))
    beam_oak = _surface("Bog oak", (.014,.008,.005), (.18,.083,.046), (60,1.8,68))
    posts = batch("Stanchions", post_oak, .004)
    beams = batch("Bow stringers", beam_oak, .003)
    iron_mat = _surface("Hammered iron", (.009,.012,.013), (.115,.102,.073), (29,)*3, .42, .79)
    iron = batch("Forged straps and cages", iron_mat, .0014)
    nails = batch("Clenched nails and drift pins", iron_mat)
    gold = batch("Tarnished brass", _surface("Brass", (.088,.031,.009), (.56,.292,.078), (36,)*3, .35, .74))
    glass = batch("Lantern panes", _surface("Honey glass", (.47,.124,.009), (1,.37,.064), (26,)*3, .23, 0, 1.65))
    stone = batch("Waterworn abutments", _surface("Granite", (.039,.045,.045), (.31,.286,.221), (13,)*3), .014)
    rope = batch("Hemp handrails", _surface("Flax", (.072,.037,.016), (.35,.213,.081), (105,)*3))
    checks = batch("Drying checks", _surface("Crevices", (.016,.008,.005), (.046,.022,.011), (16,)*3))

    # Tilt each board to the arch. Its width, end splits and worn corners vary independently.
    count = 33
    seams = [-3.3] + [-3.3 + i*.2 + rng.uniform(-.027,.027) for i in range(1, count)] + [3.3]
    for i, (a, b) in enumerate(zip(seams, seams[1:])):
        a += .006 if i else 0
        b -= .006 if i < count-1 else 0
        y = (a + b) / 2
        slope = (_deck(b) - _deck(a)) / (b - a)
        top = (_deck(a) + _deck(b))/2 + (rng.uniform(-.003,.004) if 0 < i < count-1 else 0)
        section = _octagon(b-a, .081, rng.uniform(.005,.013))
        ends = [-.825 + rng.uniform(-.018,.012), .825 + rng.uniform(-.012,.018)]
        rng.choice(deck).loft([[(x + rng.uniform(-.005,.005), y+v, top-.0405+h+v*slope)
                                for v,h in section] for x in ends])
        for sign in (-1, 1):
            x = sign*.568 + rng.uniform(-.013,.013)
            offset = rng.uniform(-.02,.02)
            nails.turned(x, y+offset, top+offset*slope, [(-.007,.012), (.003,.012), (.006,.008)], 6)
            if rng.random() < .64:
                v = rng.uniform(-.057,.057)
                tip = top+v*slope+.0007
                checks.loft([[(x, y+v+dy, tip+dz) for dy,dz in ((-.002*r,0), (0,-.003), (.002*r,0))]
                             for x,r in sorted([(sign*.792,1), (sign*rng.uniform(.43,.71),.05)])])

    for x in (-.568, 0, .568):
        beams.loft([[(x+u, y, _deck(y)-.176-v) for u,v in _octagon(.163,.212,.014)]
                    for y in [i*.15 for i in range(-22,23)]])

    for side in (-1, 1):
        # Two courses of fieldstone, broadest at the waterline.
        for layer in range(3):
            widths = [rng.uniform(.36,.52) for _ in range(5-layer%2)]
            x = -sum(widths)/2
            for w in widths:
                y = side*(2.82 + rng.uniform(-.075,.075))
                z = -.95 + layer*.265
                shape = _octagon(w-.005, rng.uniform(.75,.94), rng.uniform(.065,.131))
                stone.loft([[(x+w/2+u*r+rng.uniform(-.029,.029), y+v*r+rng.uniform(-.035,.035),
                             z+h+rng.uniform(-.018,.018)) for u,v in shape]
                           for h,r in ((0,.89),(.102,1),(.238,.96),(.286,.84))])
                x += w

    stations = [-3,-1.5,0,1.5,3]
    for y in stations:
        h = _deck(y)
        deck[1].timber((-.928,y,h-.199), (.928,y,h-.199), .175,.187)
        for side in (-1,1):
            x = .747*side
            lamp = y*side == 3
            z = h + (1.39 if lamp else 1.015)
            posts.timber((x,y,h-.321), (x,y,z), .147,.147,.019)
            # A square iron washer locks the outer end of each cross tie.
            iron.timber((side*.924,y,h-.199), (side*.939,y,h-.199), .109,.109)
            gold.tube([(side*.934,y,h-.199), (side*.955,y,h-.199)], .026, 8)
            for level in (h-.195,h+.084,z-.079):
                iron.timber((x,y,level-.024), (x,y,level+.024), .161,.161,.021)
                for s in (-1,1):
                    gold.tube([(x+.079*s,y,level),(x+.087*s,y,level)], .012, 8)
            if lamp:
                _lantern(x,y,z,iron,gold,glass)
            else:
                iron.turned(x,y,z,[(-.026,.12),(-.006,.126),(.061,.032)],4,math.pi/4)
                gold.turned(x,y,z,[(.047,.034),(.069,.037),(.09,.014)])
            for level in (.435,.837):
                # A short seizing on both sides protects the splice.
                for sign in (-1,1):
                    for k in range(4):
                        dy = sign*(.08+.011*k)
                        pitch = -.085*y - sign*(.224 if level < .5 else .146)
                        p = h+level+pitch*dy
                        rope.tube([(x,y+dy-.006,p-.006*pitch),(x,y+dy+.006,p+.006*pitch)],
                                  .026 if level < .5 else .035, 12)
    for a,b in zip(stations,stations[1:]):
        for x in (-.747,.747):
            for level,r,sag in ((.435,.011,.087),(.837,.015,.052)):
                for strand in range(3):
                    path = []
                    for j in range(73):
                        t = j/72
                        angle = math.tau*(strand/3+10*t)
                        y = a+(b-a)*t
                        z = level + _deck(y) - 4*sag*t*(1-t)
                        path.append((x+r*math.cos(angle),y,z+r*math.sin(angle)))
                    rope.tube(path,r,5)
    return [part.finish() for part in batches]
