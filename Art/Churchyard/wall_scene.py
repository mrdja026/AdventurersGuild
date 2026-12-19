"""Broken Wall, built in the background copy of the packed Churchyard study."""
from math import cos, sin, pi, hypot
from pathlib import Path
from random import Random

import bpy
from crossfire_scene import house
from layout import point


# HexField.Maps[0], in BattleHex.Ground coordinates.
cover = [point((-2, -1)), point((-3, 1))]
rocks = [point((0, -2)), point((0, 2))]
old_rocks = [point((-2, -2)), point((2, 2))]


def move_sedge(scene, rng):
    """build.py stores 16 five-vertex blades per tussock in world coordinates."""
    for obj in scene.objects:
        if not obj.name.startswith('Sedge'):
            continue
        vertices = obj.data.vertices
        assert len(vertices) % 80 == 0
        for base in range(0, len(vertices), 80):
            x, y, _ = vertices[base].co
            if abs(x) < 2.7 and abs(y) < .85:
                target = rng.choice(cover)
            elif min(hypot(x-a, y-b) for a, b in old_rocks) < 1.25:
                target = rng.choice(rocks)
            else:
                continue
            angle = rng.uniform(-pi, pi)
            dx = target[0] + .57*cos(angle) - x
            dy = target[1] + .54*sin(angle) - y
            for i in range(base, base + 80):
                vertices[i].co.x += dx
                vertices[i].co.y += dy
        obj.data.update()


def dress(scene):
    assert bpy.app.background and scene == bpy.context.scene
    source = Path(__file__).resolve().parents[2] / 'Unity/Logs/Churchyard/Churchyard.blend'
    assert Path(bpy.data.filepath).resolve() == source
    obstacles = scene.collection.children['03   |   Crossfire obstacles']
    rng = Random(139)
    u = rng.uniform
    move_sedge(scene, rng)
    for obj in list(obstacles.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    obstacles.name = '03   |   Broken Wall'
    house(scene, -5.45, 9.18, .17, 5.72)
    house(scene, 6.54, 8.96, -.24, 4.96)

    # Use the study's object-space stone shader, varying the mineral colours
    # between blocks without losing its noise, roughness and bump detail.
    batches = {}
    def stone(name, tint):
        mat = bpy.data.materials['Split limestone'].copy()
        mat.name = name
        ramp = next(n for n in mat.node_tree.nodes if n.type == 'VALTORGB')
        for stop in ramp.color_ramp.elements:
            stop.color = (*(v*k for v, k in zip(stop.color, tint)), 1)
        mat.diffuse_color = ramp.color_ramp.elements[1].color
        return mat

    field = stone('Fieldstone', (.87, .85, .79))
    chalk = stone('Cut chalk', (1.67, 1.49, 1.33))
    ochre = stone('Ironstone', (1.24, .9, .71))
    moss = stone('Mossy courses', (.58, .66, .33))
    limestone = bpy.data.materials['Split limestone']
    stones = [field, field, limestone, limestone, ochre, chalk]
    greens = [bpy.data.materials[name] for name in ('Sedge', 'Sedge.002', 'Sedge.001')]

    def add(name, material, vertices, faces):
        coords, polygons = batches.setdefault((name, material), ([], []))
        base = len(coords)
        coords.extend(vertices)
        polygons.extend(tuple(i+base for i in f) for f in faces)

    # Local courses can rotate as a group. For voussoirs, wrap a straight
    # course around the intrados, including the bevels and projecting key.
    def frame(x, y, angle):
        c, s = cos(angle), sin(angle)
        return lambda a, b, z: (x + c*a - s*b, y + s*a + c*b, z)

    def arch(a, b, z):
        return (z*sin(a), 6.42 + b, 1.58 + z*cos(a))

    def block(place, x, y, foot, width, depth, height, mat, wear=.032):
        # Four uneven octagonal rings. Clip the corners independently so
        # broken ends catch the low sun and form irregular mortar seams.
        bevel = min(wear, min(width, depth, height)*.14)
        w, d = width/2, depth/2
        a, b, c, e = [u(.74, 2.6)*bevel for _ in range(4)]
        edge = [(-w+a,-d), (w-b,-d), (w,-d+b), (w,d-c),
                (w-c,d), (-w+e,d), (-w,d-e), (-w,-d+a)]
        verts, faces = [], [tuple(reversed(range(8)))]
        for ring, (h, inset) in enumerate(((0, bevel), (bevel, 0),
                                           (height-bevel, 0), (height, bevel))):
            for i, (px, py) in enumerate(edge):
                dx, dy, dz = [u(-.27, .27)*bevel for _ in range(3)]
                verts.append(place(x+px*(1-inset/w)+dx, y+py*(1-inset/d)+dy, foot+h+dz))
                if ring:
                    p, q = 8*ring + i, 8*ring + (i+1)%8
                    faces.append((p-8, q-8, q, p))
        add('Masonry', mat, verts, faces + [tuple(range(24, 32))])

    def course(place, left, right, z, depth=.56, h=.247):
        while right-left > .1:
            length = u(.37, .8)
            if right-left < length + .28:
                length = right-left
            mat = rng.choice(stones + ([moss, moss] if z < .36 else []))
            block(place, left+length/2, u(-.025, .025), z, length-.009,
                  depth+u(-.048, .048), h, mat)
            left += length

    def debris(x, y, count, radius):
        for _ in range(count):
            angle = u(-pi, pi)
            r = u(.3, radius)
            pos = frame(x+r*cos(angle), y+r*sin(angle), u(-pi, pi))
            size = u(.052, .2)
            block(pos, 0, 0, -.018, size, size*u(.53, .93), size*u(.46, .87), rng.choice(stones))

    # Ivy follows the stones, with folded leaves protruding from the joints.
    def ivy(place, x, y, high, length):
        side = rng.choice([-1, 1])
        for i in range(int(length/.033)):
            t = i*.033
            bend = .044*sin(t*13) + .08*t*side
            size = u(.042, .099)*(1-.44*t/length)
            a, b, h = x+bend, y+u(-.025, .018), high-t
            d = size*(-1 if i%2 else 1)
            leaf = [place(a, b, h), place(a+d*.72, b-.015, h+size*.18),
                    place(a+d, b-.06, h-size*.77), place(a+.06*d, b-.03, h-size*.81),
                    place(a+.48*d, b-.069, h-size*.36)]
            faces = [(0,1,4), (1,2,4), (2,3,4), (3,0,4)]
            add('Ivy', rng.choice(greens), leaf, [f[::-1] if d>0 else f for f in faces])

    for i, (x, y) in enumerate(cover):
        wall = frame(x, y, (.41, -.41)[i])
        for j, (left, right) in enumerate([(-.66,.66), (-.64,.62), (-.59,.64),
                                            (-.58,.33), (-.54,-.03)]):
            if i:
                left, right = -right, -left
            course(wall, left, right, -.04+.235*j, .58-.025*j, .232)
        block(wall, .32 if i else -.32, 0, 1.135, .59, .56, .117, chalk)
        for k in range(3):
            ivy(wall, (.26 if i else -.26) + .1*(k-1), -.268, 1.18, u(.47, 1.03))
        debris(x, y, 21, .65)

    # The sight-blocking stones use the study's actual fractured limestone
    # profile. Assemble clusters from its perimeter flints, rooted at z=0.
    samples = [o for o in scene.objects if o.name.startswith('Flint')]
    for x, y in rocks:
        for dx, dy, w, d, h in [(0,0,1.14,1.02,1.15), (.36,-.29,.56,.42,.43),
                               (-.45,.11,.39,.49,.59), (-.28,-.41,.44,.32,.29)]:
            mesh = rng.choice(samples).data
            verts = [v.co for v in mesh.vertices]
            bounds = [(min(v[k] for v in verts), max(v[k] for v in verts)) for k in range(3)]
            sx, sy = [size/(hi-lo) for size, (lo, hi) in zip((w,d), bounds)]
            sz = h/bounds[2][1]
            place = frame(x+dx, y+dy, u(-pi, pi))
            add('Outcrops', limestone, [place(v.x*sx,v.y*sy,v.z*sz) for v in verts],
                [p.vertices[:] for p in mesh.polygons])
        debris(x, y, 17, .66)

    # North gate and ruined wings. The centre lane stays open all the way
    # to BattleClearing.Shrine at (0, 1.06, 5.49) in Unity.
    for side in (-1, 1):
        jamb = frame(side*1.26, 6.42, 0)
        block(jamb, 0, 0, -.035, .88, 1, .28, moss)
        for j in range(5):
            block(jamb, 0, 0, .245+j*.23, .7, .82, .227, rng.choice(stones))
        block(jamb, 0, 0, 1.395, .85, 1, .185, chalk)
        wing = frame(side*1.59, 6.42, -side*.146)
        for j, length in enumerate([4.24,4.31,4.12,3.59,2.94,2.41,1.8,1.61,.97,.54]):
            length *= 1 if side > 0 else .82
            course(wing, min(0, side*length), max(0, side*length), -.05+.25*j, .68)
        for k in range(8):
            ivy(wing, side*u(.35,1.67), -.37, u(1, 1.69), u(.56, 1.24))
        debris(side*4.42, 5.94, 55, .93)
        flank = frame(side*9.22, 5.68, -side*.18)
        for j in range(7):
            course(flank, -1.03+.10*j, 1.05-.024*j, -.06+.25*j, .71)
        for k in range(4):
            ivy(flank, u(-.17, .48), -.39, 1.62, u(.55, 1.51))
    step = pi/15
    for i in range(-7, 8):
        key = i == 0
        block(arch, step*i, 0, .86 if key else .92, step-.003,
              1.03 if key else .84, .71 if key else .51, chalk if key or i%3 else field)
        if not key:
            block(arch, step*i, 0, 1.43, step-.004, .93, .097, limestone)

    pedestal = frame(0, 5.49, 0)
    for z, w, h, mat in [(-.02, 1, .17, field), (.15, .86, .12, chalk),
                         (.27, .68, .53, limestone), (.8, .8, .08, field),
                         (.88, .94, .18, chalk)]:
        block(pedestal, 0, 0, z, w, w, h, mat, .017)

    for (name, mat), (vertices, faces) in batches.items():
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(vertices, [], faces)
        mesh.materials.append(mat)
        mesh.update()
        obstacles.objects.link(bpy.data.objects.new('Broken Wall | ' + name, mesh))
    bpy.context.view_layer.update()
