"""Crossfire contact effects. Positions are in metres, time in frames at 24 fps."""
from math import cos, sin, tau
from random import Random

import bpy
import bmesh
from mathutils import Vector as V


UP = V((0, 0, 1))
GRAVITY = 9.81 * UP


def _paint(name, color, glow=0, metal=0, alpha=1):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, alpha)
    mat.use_nodes = True
    pins = mat.node_tree.nodes['Principled BSDF'].inputs
    pins['Base Color'].default_value = (*color, 1)
    pins['Metallic'].default_value = metal
    pins['Roughness'].default_value = .32 if metal else .68
    pins['Emission Color'].default_value = (*color, 1)
    pins['Emission Strength'].default_value = glow
    pins['Alpha'].default_value = alpha
    return mat


def _object(name, data):
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.rotation_mode = 'QUATERNION'
    return obj


def _pose(obj, frame, scale, location=None, tangent=None):
    obj.scale = scale
    obj.keyframe_insert('scale', frame=frame)
    if location is not None:
        obj.location = location
        obj.keyframe_insert('location', frame=frame)
    if tangent is not None:
        q = tangent.to_track_quat('Z', 'Y')
        q.make_compatible(obj.rotation_quaternion)
        obj.rotation_quaternion = q
        obj.keyframe_insert('rotation_quaternion', frame=frame)


def _arrow():
    # Local +Z points downrange. Each pair of sections defines a material band.
    mesh = bpy.data.meshes.new('Arrow | Broadhead')
    for mat in (
        _paint('Arrow | Ash', (.67, .36, .115)),
        _paint('Arrow | Gilt binding', (.93, .48, .095), metal=.52),
        _paint('Arrow | Quill', (.98, .88, .61)),
        _paint('Arrow | Crimson', (.63, .038, .012)),
        _paint('Arrow | Steel', (.36, .47, .59), metal=.75),
    ):
        mesh.materials.append(mat)
    verts, faces, slots = [], [], []

    def loft(sections, bands):
        n = len(sections[0])
        base = len(verts)
        faces.append(tuple(reversed(range(base, base+n))))
        slots.append(bands[0])
        for ring in sections:
            verts.extend(ring)
        for i, band in enumerate(bands):
            for j in range(n):
                a = base + i*n + j
                b = base + i*n + (j+1) % n
                faces.append((a, b, b+n, a+n))
                slots.append(band)
        faces.append(tuple(range(len(verts)-n, len(verts))))
        slots.append(bands[-1])

    loft([[(r*cos(j*tau/10), r*sin(j*tau/10), z) for j in range(10)]
          for z, r in [(-.77,.014), (-.74,.017), (-.73,.013), (-.55,.013),
                       (-.53,.016), (-.52,.013), (-.11,.013), (-.09,.019), (-.07,.019)]],
         [3, 1, 0, 3, 1, 0, 1, 4])
    loft([[(x,0,z), (0,y,z), (-x,0,z), (0,-y,z)]
          for z, x, y in [(-.084,.05,.009), (-.064,.046,.018), (0,.001,.001)]],
         [4, 4])
    for i in range(3):
        a = i*tau/3
        radial = V((cos(a), sin(a), 0))
        side = UP.cross(radial)
        loft([[z*UP + r*radial + t*side for r,t in
               [(.009,-.004), (h,-.001), (h,.001), (.009,.004)]]
              for z,h in [(-.735,.016), (-.724,.063), (-.695,.061),
                          (-.674,.057), (-.621,.044), (-.55,.016)]],
             [3, 2, 3, 2, 3 if i == 0 else 2])
    mesh.from_pydata(verts, [], faces)
    mesh.polygons.foreach_set('material_index', slots)
    mesh.update()
    return _object(mesh.name, mesh)


def _sparks(prefix, impact, point, direction, count, rng):
    # White-hot leading facets and long amber tails, scattered across the contact plane.
    light = bpy.data.lights.new(prefix+'Flash', 'POINT')
    light.color = (1, .56, .17)
    light.shadow_soft_size = .23
    flash = _object(light.name, light)
    flash.location = point - .16*direction + .12*UP
    for offset, intensity in [(-1,0), (0,1), (1,.55), (3,.07), (5,0)]:
        light.energy = intensity * count * 1.7
        light.keyframe_insert('energy', frame=impact+offset)
    mesh = bpy.data.meshes.new(prefix+'Spark')
    mesh.from_pydata([(0,0,-.8), (0,0,.2), (1,0,0), (0,1,0), (-1,0,0), (0,-1,0)], [],
                     [(pole, j+2, (j+step)%4+2) for pole,step in [(0,-1),(1,1)] for j in range(4)])
    mesh.materials.append(_paint(prefix+'Amber', (1,.285,.028), 4))
    mesh.materials.append(_paint(prefix+'Gold', (1,.79,.29), 8))
    mesh.polygons.foreach_set('material_index', [0]*4+[1]*4)
    side = UP.cross(direction).normalized()
    vertical = direction.cross(side)
    for i in range(count):
        spark = _object(mesh.name, mesh)
        spark.visible_shadow = False
        a = tau*(i+rng.random())/count
        spread = cos(a)*side + sin(a)*vertical + rng.uniform(-.8,.38)*direction
        speed = rng.uniform(2, 5.8)
        v = speed * spread.normalized() + .72*UP
        start = impact + rng.choice([0, 0, 0, 1, 2])
        life = rng.randint(4, 9)
        width = rng.uniform(.009, .023)
        _pose(spark, start-1, (0,)*3, point)
        for j in range(life+1):
            t = (j+.62)/24
            pos = point + t*v - .5*t*t*GRAVITY
            k = 1-j/life
            if pos.z < .045:
                k = 0
            _pose(spark, start+j, (width*k, width*k, speed*.041*k), pos, v-t*GRAVITY)
            if not k:
                break


def shot(release, impact, origin, target):
    """Hold at full draw for six frames, then follow the trajectory tip first."""
    duration = (impact-release)/24
    delta = target-origin
    # Offset the tip from the bow grip along the actual launch tangent.
    aim = (delta + .5*duration**2*GRAVITY).normalized()
    tip = origin + .12*aim
    velocity = (target-tip)/duration + .5*duration*GRAVITY
    arrow = _arrow()
    _pose(arrow, release-7, (0,)*3)
    _pose(arrow, release-6, (1,)*3, tip, velocity)
    for frame in range(release, impact+1):
        t = (frame-release)/24
        _pose(arrow, frame, (1,)*3, tip+t*velocity-.5*t*t*GRAVITY, velocity-t*GRAVITY)
    _pose(arrow, impact+2, (0,)*3)
    _sparks('Arrow | ', impact, target-.12*delta.normalized(), delta.normalized(), 21, Random(79))


def bash(impact, position, direction):
    """A sharp flash at the shield rim, followed by two fans of kicked-up dirt."""
    rng = Random(174)
    _sparks('Bash | ', impact, position, direction, 41, rng)
    side = UP.cross(direction)
    ground = V((position.x, position.y, .035)) + .20*direction
    for dusty, count in [(False, 20), (True, 12)]:
        mesh = bpy.data.meshes.new('Bash | Dust' if dusty else 'Bash | Grit')
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2 if dusty else 1, radius=1)
        bm.to_mesh(mesh)
        bm.free()
        if dusty:
            mesh.materials.append(_paint('Bash | Loam', (.48,.32,.18), alpha=.17))
            for face in mesh.polygons:
                face.use_smooth = True
        else:
            mesh.materials.append(_paint('Bash | Gravel', (.19,.13,.072)))
        for i in range(count):
            obj = _object(mesh.name, mesh)
            obj.visible_shadow = not dusty
            lateral = side if i%2 else -side
            seed = ground + lateral*.11 + direction*rng.uniform(-.13,.13)
            velocity = rng.uniform(.6,1.85)*lateral + rng.uniform(-.5,1.0)*direction
            start = impact+rng.randint(0,3)
            life = rng.randint(7,12)
            radius = rng.uniform(.07,.14) if dusty else rng.uniform(.012,.033)
            _pose(obj, start-1, (0,)*3, seed)
            for j in range(life+1):
                u = j/life
                t = j/24
                if dusty:
                    pos = seed + velocity*t*(1-.42*u) + .11*u*UP
                    r = radius*sin((.05+.95*u)*tau/2) if j < life else 0
                else:
                    pos = seed + velocity*t + .5*t*(life/24-t)*GRAVITY
                    r = radius*min(1, (life-j)/2)
                _pose(obj, start+j, (r, r*.8, r*.63), pos)
