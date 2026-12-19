"""Run with Blender --background --disable-autoexec Art/Riverside/Riverside.blend.

Keep the lodge and crossing at their original metre scale. Store a small
ambient visibility bake in the unused U channel of RangerLook's mesh format.
"""
from pathlib import Path
from math import cos, sin, sqrt
import struct

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import numpy as np

here = Path(__file__).resolve().parent
assert bpy.app.background and Path(bpy.data.filepath).resolve() == here/'Riverside.blend'
out = here.parents[1]/'Unity/Logs/EnvironmentIntake/Yard/Riverside.bin'
out.parent.mkdir(exist_ok=True, parents=True)


def visibility(vertices, faces):
    tree = BVHTree.FromPolygons(vertices[:, :3].tolist(), faces.tolist(), all_triangles=True)
    rays = []
    for i in range(16):
        r = sqrt((i+.5)/16)
        rays.append((r*cos(i*2.4), r*sin(i*2.4), sqrt(1-r*r)))
    for p in vertices:
        normal = Vector(p[3:6])
        a = normal.orthogonal().normalized()
        b = normal.cross(a)
        origin = Vector(p[:3]) + normal*.003
        occlusion = 0.
        for x,y,z in rays:
            distance = tree.ray_cast(origin, a*x+b*y+normal*z, .64)[3]
            if distance is not None:
                occlusion += 1 - distance/.64
        p[6] = 1 - occlusion/16


def finish(material):
    nodes = material.node_tree.nodes
    ramp = next(n for n in nodes if n.type == 'VALTORGB').color_ramp.elements
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    grain = next(n for n in nodes if n.type == 'VECT_MATH' and n.operation == 'MULTIPLY')
    noise = bsdf.inputs['Base Color'].links[0].from_node.inputs[0].links[0].from_node
    frequency = Vector(grain.inputs[1].default_value) * noise.inputs['Scale'].default_value
    return (*ramp[0].color[:3], *ramp[1].color[:3], frequency.x, frequency.z, frequency.y,
            bsdf.inputs['Metallic'].default_value, bsdf.inputs['Emission Strength'].default_value)


def export(stream, collection, anchor):
    groups = {}
    parts = []
    graph = bpy.context.evaluated_depsgraph_get()
    for obj in bpy.data.collections[collection].objects:
        evaluated = obj.evaluated_get(graph)
        mesh = evaluated.data
        mesh.calc_loop_triangles()
        indices = np.empty(len(mesh.loops), 'i')
        mesh.loops.foreach_get('vertex_index', indices)
        coords = np.empty((len(mesh.vertices), 3), 'f')
        mesh.vertices.foreach_get('co', coords.ravel())
        normals = np.empty((len(indices), 3), 'f')
        mesh.corner_normals.foreach_get('vector', normals.ravel())
        # The two collections have translation only. Convert Z-up to Y-up.
        assert evaluated.matrix_world.to_3x3().is_identity
        coords += np.array(evaluated.matrix_world.translation) - anchor
        if collection.startswith('Guild crossing'):
            # Keep both walking lanes. Extend the centre of each plank without
            # stretching the stanchions, rope twists, lanterns or end fittings.
            coords[:, 0] += .39*np.clip(coords[:, 0]/.49, -1, 1)
        tri = np.empty((len(mesh.loop_triangles), 3), 'i')
        mesh.loop_triangles.foreach_get('loops', tri.ravel())
        assert len(mesh.materials) == 1
        groups.setdefault(mesh.materials[0], []).append(tri[:, ::-1]+sum(map(len, parts)))
        parts.append(np.column_stack((coords[indices][:, [0,2,1]], normals[:, [0,2,1]],
                                      np.zeros((len(indices), 2), 'f'))))
    vertices, reverse = np.unique(np.concatenate(parts).round(5), axis=0, return_inverse=True)
    triangles = [reverse.reshape(-1)[np.concatenate(chunk)] for chunk in groups.values()]
    assert len(vertices) <= 250000 and len(groups) <= 32
    print(collection, len(vertices), 'vertices,', len(groups), 'finishes,',
          sum(map(len, triangles)), 'triangles', flush=True)
    visibility(vertices, np.concatenate(triangles))
    assert np.isfinite(vertices).all()
    stream.write(struct.pack('<i', len(vertices)))
    stream.write(vertices.astype('<f4').tobytes())
    stream.write(struct.pack('<i', len(groups)))
    for material, faces in zip(groups, triangles):
        stream.write(struct.pack('<i', faces.size))
        stream.write(faces.astype('<i4').tobytes())
        stream.write(struct.pack('<3fii', *material.diffuse_color[:3], -1, 0))
    for material in groups:
        stream.write(struct.pack('<11f', *finish(material)))


with out.with_suffix('.part').open('wb') as stream:
    stream.write(b'HALL138!')
    export(stream, 'The Crossed Keys | guild lodge', (1.27,13.85,0))
    export(stream, 'Guild crossing | oak footbridge', (4.55,4.34,0))
    stream.write(b'END')
out.with_suffix('.part').replace(out)
print('Wrote', out)
