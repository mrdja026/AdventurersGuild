"""Dress the packed churchyard study as Split Patrol, in memory only."""
from math import cos, sin, pi, sqrt
from pathlib import Path
from random import Random
import struct

import bpy
import numpy as np


# HexField.Maps[Posting.SplitPatrol], using BattleHex.Ground in the XY plane.
cover = ((-1, -2), (0, 2))
rocks = ((1, -1), (-1, 1))


def point(q, r):
    return 1.56 * (q + r / 2), 1.56 * r * sqrt(3) / 2


def material(name, color, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = (*color, 1)
    shader = mat.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value = mat.diffuse_color
    shader.inputs['Roughness'].default_value = .76
    shader.inputs['Metallic'].default_value = metallic
    return mat


def training_props(path):
    """Reverse export_yard.py's basis and winding. Keep UV seams and packed albedo."""
    result = []
    with path.open('rb') as f:
        def read_int():
            return struct.unpack('<i', f.read(4))[0]

        if f.read(8) != b'YARD132!':
            raise ValueError('Expected the local G132 yard export')
        for name in ('Dummy', 'Target', 'Palisade', 'Barrel'):
            data = np.frombuffer(f.read(read_int() * 32), '<f4').reshape(-1, 8)
            if read_int() != 1:
                raise ValueError(f'Unexpected material count for {name}')
            tris = np.frombuffer(f.read(read_int() * 4), '<i4').reshape(-1, 3)[:, ::-1]
            f.seek(16, 1)  # RGB tint, texture slot
            png = f.read(read_int())
            if name in ('Dummy', 'Target'):
                continue
            img = bpy.data.images.new('Patrol ' + name + '.png', width=1, height=1)
            img.source = 'FILE'
            img.filepath_raw = '//' + img.name
            img.pack(data=png, data_len=len(png))
            if min(img.size) < 1:
                raise ValueError(f'Missing packed {name} texture')
            mat = material('Patrol ' + name, (.18, .095, .043))
            tree = mat.node_tree
            tex = tree.nodes.new('ShaderNodeTexImage')
            tex.image = img
            tex.location = (-540, 220)
            shader = tree.nodes['Principled BSDF']
            tree.links.new(tex.outputs['Color'], shader.inputs['Base Color'])
            bump = tree.nodes.new('ShaderNodeBump')
            bump.location = (-260, -100)
            bump.inputs['Distance'].default_value = .009
            bump.inputs['Strength'].default_value = .32
            tree.links.new(tex.outputs['Color'], bump.inputs['Height'])
            tree.links.new(bump.outputs['Normal'], shader.inputs['Normal'])

            mesh = bpy.data.meshes.new(name)
            xyz = data[:, [0, 2, 1]] * (-1, -1, 1)
            xyz[:, 2] += .5  # ground pivot
            mesh.from_pydata(xyz.tolist(), [], tris.tolist())
            mesh.materials.append(mat)
            layer = mesh.uv_layers.new()
            layer.data.foreach_set('uv', data[tris.ravel(), 6:8].flatten())
            mesh.update()
            mesh.polygons.foreach_set('use_smooth', np.ones(len(tris), dtype=bool))
            mesh.normals_split_custom_set_from_vertices((data[:, [3, 5, 4]] * (-1, -1, 1)).tolist())
            result.append(mesh)
    return result


def pennant(wool, braid):
    """Double-tailed watch colours with two woven chevrons, facing south."""
    verts, faces, slots = [], [], []
    for i in range(25):
        u = i / 24
        for j in range(41):
            v = j / 40
            dip = abs(2*u - 1)
            wave = sin(17*u + 2*v) + .4*sin(33*u - 3*v)
            verts.append(((u - .5)*.64 + .055*v*v,
                          .027*wave*min(1, v*6) - .08*sin(pi*v) - .03*v, -v + .215*(1-dip)*v**5))
            if i and j:
                k = len(verts) - 1
                faces.append((k-41, k, k-1, k-42))
                trim = i in (2, 23) or j in (2, 39)
                chevron = 3 < i < 22 and j + abs(i - 12.5) in (17.5, 18.5, 23.5, 24.5)
                slots.append(int(trim or chevron))
    # A brass rail and two pins carry the cloth just ahead of the stakes.
    for x, length in ((0, .774), (-.29, .28), (.29, .28)):
        k = len(verts)
        for end in (0, 1):
            for i in range(10):
                a = i*pi/5
                if x == 0:
                    verts.append(((end-.5)*length, .022*cos(a), .022*sin(a)))
                else:
                    verts.append((x + .027*sin(a), end*length - .04, .027*cos(a)))
        for i in range(10):
            j = (i+1)%10
            faces.append((k+i, k+j, k+j+10, k+i+10))
        faces.extend((tuple(reversed(range(k, k+10))), tuple(range(k+10, k+20))))
        slots.extend([1]*12)
    mesh = bpy.data.meshes.new('Forked watch colours')
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(wool)
    mesh.materials.append(braid)
    mesh.polygons.foreach_set('material_index', slots)
    mesh.update()
    return mesh


def footing():
    """Dressed and chamfered octagonal limestone, with a flat lantern seat."""
    profile = [(-.035, .316), (.13, .316), (.164, .274), (.184, .237),
               (.205, .243), (.23, .236), (.248, .20), (.615, .195),
               (.64, .242), (.69, .242), (.72, .268), (.738, .3), (.824, .3), (.85, .278)]
    verts, faces = [], []
    for z, radius in profile:
        start = len(verts)
        for i in range(8):
            a = (i + .5)*pi/4
            verts.append((radius*cos(a), radius*sin(a), z))
            if start:
                p, q = start+i, start+(i+1)%8
                faces.append((p-8, q-8, q, p))
    faces.append(tuple(range(start, start+8)))
    mesh = bpy.data.meshes.new('Watch light plinth')
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(bpy.data.materials['Split limestone'])
    mesh.update()
    return mesh


def move_sedge(scene, rng):
    # build.py stores each tuft as 16 blades with five vertices per blade.
    # Move only tall interior clumps, preserving the short grass and border.
    centres = [point(*h) for h in cover + rocks]
    for obj in scene.objects:
        if not obj.name.startswith('Sedge'):
            continue
        tufts = np.empty((len(obj.data.vertices)//80, 80, 3), np.float32)
        obj.data.vertices.foreach_get('co', tufts.ravel())
        for tuft in tufts:
            x, y, _ = tuft.mean(axis=0)
            if abs(x) > 8 or abs(y) > 4.2 or tuft[:, 2].max() <= .117:
                continue
            cx, cy = rng.choice(centres)
            a, radius = rng.uniform(0, 2*pi), rng.uniform(.39, .64)
            tuft[:, :2] -= (x, y)
            tuft *= .74
            tuft[:, :2] += (cx + radius*cos(a), cy + radius*sin(a))
        obj.data.vertices.foreach_set('co', tufts.ravel())
        obj.data.update()


def dress(scene):
    root = Path(__file__).resolve().parents[2]
    logs = root/'Unity/Logs'
    assert bpy.app.background and Path(bpy.data.filepath).resolve() == logs/'Churchyard/Churchyard.blend'
    from crossfire_scene import house

    rng = Random(139)
    group = scene.collection.children['03   |   Crossfire obstacles']
    # Retain the study's sculpted flint meshes for the two sight blockers.
    flints = [o.data for o in group.objects if o.name.startswith('Flint')]
    for obj in list(group.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    group.name = '03   |   Split Patrol'
    move_sedge(scene, rng)
    wood, cask = training_props(logs/'EnvironmentIntake/Yard/Yard.bin')
    gold = material('Ochre braid', (.77, .467, .105))
    banners = [pennant(material('Madder wool', (.32, .021, .013)), gold),
               pennant(material('Woad wool', (.014, .105, .128)), gold)]

    def place(name, data, x, y, yaw, scale, z=-.015):
        obj = bpy.data.objects.new(name, data)
        group.objects.link(obj)
        obj.location = x, y, z
        obj.rotation_euler.z = yaw
        obj.scale = scale if isinstance(scale, tuple) else (scale,)*3
        return obj

    for i, h in enumerate(rocks):
        x, y = point(*h)
        place('Patrol crag', flints[2*i], x, y, .35 - i*1.16, (1., 1., 1.19), 0)
        for j, (dx, dy, scale) in enumerate(((.36, -.33, 1), (-.41, -.24, .88),
                                             (-.11, -.55, .51), (.49, .25, .54))):
            place('Shale', flints[1+2*(j%2)], x+dx, y+dy, rng.uniform(-pi, pi), scale)

    for i, h in enumerate(cover):
        x, y = point(*h)
        side = 2*i-1
        a = side*.26

        def local(dx, dy):
            return x+dx*cos(a)-dy*sin(a), y+dx*sin(a)+dy*cos(a)

        place('Patrol cover', wood, *local(0, .13), a, (1.48, 1.64, 1.19))
        place('Water butt', cask, *local(side*.285, -.226), a+.3, .708)
        place('Patrol colours', banners[i], *local(-side*.267, .015), a, .62, .867)
        place('Shale', flints[1], *local(-side*.4, -.28), a, .68)

    # Stockade wings frame a gap towards the timber guardhouse. The tallest
    # original monuments remain just forward of the outer lengths of fencing.
    for i, side in enumerate((-1, 1)):
        for j in range(4):
            place('North stockade', wood, side*(2.43 + j*2.41), 6.25 + j*.09,
                  side*.037, (2.78, 2.7, (2.81, 2.48, 2.58, 2.37)[j]))
        place('Watch colours', banners[i], side*1.97, 6.03, side*.037, 1.47, 2.025)
    place('Watch light plinth', footing(), -1.58, 5.30, 0, 1, 0)
    for x, y, scale in ((2.72, 5.61, .97), (3.38, 5.76, .76), (-4.21, 5.69, .91)):
        place('Supply cask', cask, x, y, rng.uniform(-pi, pi), scale)
    house(scene, .36, 10.07, -.068, 7.2)
    bpy.context.view_layer.update()
