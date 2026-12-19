"""Dress only the north edge of the in-memory Churchyard study."""
from pathlib import Path
from random import Random
import struct

import bpy
from mathutils import Matrix, Vector
import numpy as np


ROOT = Path(__file__).resolve().parents[2]
LOGS = ROOT / 'Unity/Logs'


def _verify(scene):
    if (not bpy.app.background or scene != bpy.context.scene or
            Path(bpy.data.filepath).resolve() != LOGS / 'Churchyard/Churchyard.blend'):
        raise RuntimeError('Expected a background copy of the Churchyard study')


def _albedo(index, png):
    # Decode the embedded PNG without writing the private texture to disk.
    name = 'DoniTodorov • Medieval house %d' % index
    image = bpy.data.images.new(name, 1, 1)
    image.pack(data=png, data_len=len(png))
    image.source = 'FILE'
    assert tuple(image.size) == (1024, 1024)
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    tree = material.node_tree
    texture = tree.nodes.new('ShaderNodeTexImage')
    texture.image = image
    texture.location = (-540, 220)
    shader = tree.nodes['Principled BSDF']
    tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
    shader.inputs['Roughness'].default_value = .85
    bump = tree.nodes.new('ShaderNodeBump')
    bump.location = (-260, -100)
    bump.inputs['Distance'].default_value = .012
    bump.inputs['Strength'].default_value = .34
    tree.links.new(texture.outputs['Color'], bump.inputs['Height'])
    tree.links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return material


def _house_mesh():
    # The first record in export_yard_additions.py is the owner's house.
    with (LOGS / 'EnvironmentIntake/Yard/YardAdditions.bin').open('rb') as stream:
        assert stream.read(8) == b'YARD134!'

        def count():
            return struct.unpack('<i', stream.read(4))[0]

        vertices = np.fromfile(stream, '<f4', count() * 8).reshape(-1, 8)
        materials, groups = [], []
        for index in range(count()):
            # Y-up to Z-up swaps two axes, so restore the source winding.
            faces = np.fromfile(stream, '<i4', count()).reshape(-1, 3)
            # Some stones have a second, coincident copy in the source.
            _, first = np.unique(np.sort(faces, axis=1), axis=0, return_index=True)
            groups.append(faces[np.sort(first), ::-1])
            _, _, _, slot, size = struct.unpack('<3fii', stream.read(20))
            assert slot == index and size > 0
            materials.append(_albedo(index, stream.read(size)))

    points = vertices[:, [0, 2, 1]]
    points[:, 2] -= points[:, 2].min()
    faces = np.concatenate(groups)
    mesh = bpy.data.meshes.new('Churchyard • Medieval house')
    mesh.from_pydata(points.tolist(), [], faces.tolist())
    for material in materials:
        mesh.materials.append(material)
    ids = np.repeat(np.arange(len(groups), dtype='i'), [len(g) for g in groups])
    mesh.polygons.foreach_set('material_index', ids)
    uv = mesh.uv_layers.new(name='UVMap')
    uv.data.foreach_set('uv', vertices[faces.ravel(), 6:8].ravel())
    mesh.update()
    mesh.polygons.foreach_set('use_smooth', np.ones(len(faces), dtype=bool))
    mesh.normals_split_custom_set_from_vertices(vertices[:, [3, 5, 4]].tolist())
    return mesh


def house(scene, x, y, yaw, scale):
    """Centered at (x,y), yaw in radians about Z, scale in metres across."""
    _verify(scene)
    mesh = bpy.data.meshes.get('Churchyard • Medieval house') or _house_mesh()
    obj = bpy.data.objects.new('Village • timber house', mesh)
    scene.collection.objects.link(obj)
    obj.location = (x, y, -.024 * scale)
    obj.rotation_euler.z = yaw
    obj.scale = (scale,) * 3
    return obj


def _lodge(scene):
    # Load only the lodge. Keep the masonry, ivy, heraldry, projecting sign,
    # individual shingles and their original procedural shader graphs together.
    path = ROOT / 'Art/Riverside/Riverside.blend'
    with bpy.data.libraries.load(str(path), link=False) as (_, target):
        target.collections = ['The Crossed Keys | guild lodge']
    lodge = target.collections[0]
    scene.collection.children.link(lodge)
    bpy.context.view_layer.update()
    placement = (Matrix.Translation((6.14, 8.86, 0)) @ Matrix.Rotation(-.195, 4, 'Z')
                 @ Matrix.Scale(.786, 4) @ Matrix.Translation((-1.27, -13.85, 0)))
    for obj in lodge.objects:
        assert obj.type == 'MESH'
        obj.matrix_world = placement @ obj.matrix_world
    return {o.data.materials[0].name.split(' • ')[1]: o.data.materials[0]
            for o in lodge.objects}


def _lychgate(scene, finishes):
    # The covered passage frames the tall memorial, with a clear lane from
    # the lantern through to the north path. Leave both ends open to the sun.
    rng = Random(139)
    oak = finishes['Adze marks']
    post = finishes['Rain-darkened oak']
    iron = finishes['Forged straps']
    tiles = [finishes['Kiln %d' % i] for i in range(5)] + [
        finishes['Riverstone 2'], finishes['Riverstone 3']]
    parts = {}

    def timber(material, start, end, width, depth, up=(0, 0, 1)):
        a, b = Vector(start), Vector(end)
        axis = (b - a).normalized()
        across = Vector(up).cross(axis).normalized()
        normal = axis.cross(across)
        u, v = width / 2, depth / 2
        cut = min(u * .26, v * .26, .014)
        section = [(-u+cut, -v), (u-cut, -v), (u, -v+cut), (u, v-cut),
                   (u-cut, v), (-u+cut, v), (-u, v-cut), (-u, -v+cut)]
        verts, faces = parts.setdefault(material, ([], []))
        n = len(verts)
        verts.extend(p + x * across + y * normal for p in (a, b) for x, y in section)
        faces.append(tuple(range(n+7, n-1, -1)))
        faces.append(tuple(range(n+8, n+16)))
        for i in range(8):
            j = (i + 1) % 8
            faces.append((n+i, n+j, n+j+8, n+i+8))

    pitch, crest = .46, 4.18
    for y in (.85, 2.16):
        timber(oak, (-2.22, y, 2.84), (2.22, y, 2.84), .21, .22)
        timber(post, (0, y, 2.9), (0, y, 4.06), .16, .16, (0, 1, 0))
        for sign in (-1, 1):
            x = sign * 2.09
            timber(post, (x, y, -.08), (x, y, 3.03), .24, .23, (0, 1, 0))
            timber(oak, (x, y, 2.01), (sign * 1.36, y, 2.8), .149, .15)
            timber(oak, (x, y, 2.89), (0, y, 3.94), .19, .19)
            for z in (.31, 2.61):
                timber(iron, (x, y, z), (x, y, z + .071), .256, .254, (0, 1, 0))

    for sign in (-1, 1):
        x = sign * 2.09
        timber(oak, (x, -.04, 3), (x, 2.58, 3), .21, .23)
        for y in (.01, .74, 1.49, 2.45):
            timber(oak, (0, y, 4.07), (sign * 2.46, y, 2.94), .17, .19)
        # Overlap the feet of each staggered course. Offset individual tiles
        # along the slope for a ragged silhouette and narrow cast shadows.
        for row in range(9):
            x = sign * row * .275
            z = crest - abs(x) * pitch
            timber(oak, (x, -.05, z-.07), (x+sign*.282, -.05, z-.20), .13, .14)
            timber(oak, (x, 1.23, z-.055), (x+sign*.282, 1.23, z-.185), 2.54, .107)
            for i in range(10 + row % 2):
                left = max(0, i - .5*(row % 2)) * .26 - .11
                right = min(10, i + 1 - .5*(row % 2)) * .26 - .11
                y = (left + right) * .5
                reach = rng.uniform(.325, .354)
                lift = rng.uniform(.012, .024)
                timber(rng.choice(tiles), (x, y, z+lift),
                       (x+sign*reach, y, z+lift-pitch*reach+.06),
                       right-left-.005, .052)
    timber(oak, (0, -.17, crest+.048), (0, 2.58, crest+.048), .19, .18)
    for mat, (verts, faces) in parts.items():
        mesh = bpy.data.meshes.new('Lychgate • ' + mat.name)
        mesh.from_pydata(verts, [], faces)
        mesh.materials.append(mat)
        mesh.update()
        obj = bpy.data.objects.new(mesh.name, mesh)
        scene.collection.objects.link(obj)
        obj.location = (-6.09, 5.41, 0)
        obj.rotation_euler.z = -.124


def dress(scene):
    _verify(scene)
    assert not any(o.name.startswith('North row') for o in scene.objects)
    house(scene, -.49, 8.05, -.145, 5.34)
    finishes = _lodge(scene)
    _lychgate(scene, finishes)
    bpy.context.view_layer.update()
