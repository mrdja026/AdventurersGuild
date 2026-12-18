"""Baked secondary motion of the nested skirts, cloak and sewn trim."""
import bpy
from math import cos, pi, sin, tau
from mathutils import Matrix, Vector


SKIRT = {'Kirtle', 'Riding coat', 'Hem', 'Bound coat', 'Weighted braid',
         'Gilt facing', 'Laurel braid', 'Hem herringbone'}
CLOAK = {'Travelling cloak', 'Cloak border'}
PANELS = ('cloak.left', 'cloak.centre', 'cloak.right')


def owns(obj):
    return (obj.name.split('.')[0] in SKIRT | CLOAK and
            any(c.name == 'Robes | pleated wool and silk' for c in obj.users_collection))


def bones(add):
    def control(name, x, y, z):
        add(name, (x, y, z), (x, y+.115, z), 'hips')
    control('coat.knee', 0, 0, .57)
    control('coat.hem', .03, 0, .205)
    control('cloak.back', 0, .225, .91)
    for i, name in enumerate(PANELS):
        control(name, .11 + (i-1)*.36, .345 if i == 1 else .166, .32)


def smooth(low, high, x):
    t = max(0., min(1., (x-low)/(high-low)))
    return t*t*(3-2*t)


def weights(cloak, x, z):
    # Use identical spatial weights for the facing, braid and cloth beneath.
    if cloak:
        top = smooth(.87, 1.28, z)
        free = 1-smooth(.29, .93, z)
        l = 1-smooth(-.285, .119, x)
        r = smooth(.119, .53, x)
        return [('chest', top), ('cloak.back', 1-top-free),
                (PANELS[0], l*free), (PANELS[1], (1-l-r)*free),
                (PANELS[2], r*free)]
    waist = smooth(.58, .96, z)
    lower = 1-smooth(.207, .58, z)
    return [('hips', waist), ('coat.knee', 1-waist-lower), ('coat.hem', lower)]


def bind(rig):
    graph = bpy.context.evaluated_depsgraph_get()
    cloth = [o for o in bpy.context.scene.objects if owns(o)]
    # Convert the trim before skinning so its round section travels with the cloth.
    for obj in cloth:
        if obj.type == 'CURVE':
            name = obj.name
            mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(graph), depsgraph=graph)
            new = bpy.data.objects.new(name, mesh)
            for c in obj.users_collection:
                c.objects.link(new)
            new.matrix_world = obj.matrix_world
            bpy.data.objects.remove(obj, do_unlink=True)
            new.name = name
            obj = new
        cape = obj.name.split('.')[0] in CLOAK
        space = rig.matrix_world.inverted() @ obj.matrix_world
        groups = {n: obj.vertex_groups.new(name=n) for n, _ in weights(cape, 0, 0)}
        for vert in obj.data.vertices:
            p = space @ vert.co
            for name, w in weights(cape, p.x, p.z):
                if w > 0:
                    groups[name].add([vert.index], w, 'REPLACE')
        world = obj.matrix_world.copy()
        obj.parent = rig
        obj.matrix_world = world
        mod = obj.modifiers.new('Drape', 'ARMATURE')
        mod.object = rig
        obj.modifiers.move(len(obj.modifiers)-1, 0)
    return len(cloth)


def pulse(frame, centre, width):
    t = min(1., abs(frame-centre)/width)
    return .5+.5*cos(pi*t)


def pose(rig, f):
    frame = f
    f = 1+(f-1)%120
    phase = tau*(f-1)/120
    # Reconstruct the FK chain from keyed channels, even before a depsgraph update.
    hip = rig.pose.bones['hips']
    carried = Matrix.Identity(4)
    for parent in [*reversed(hip.parent_recursive), hip]:
        rest = parent.bone.matrix_local
        carried = carried @ rest @ parent.matrix_basis @ rest.inverted()
    origin = Vector((0, 0, 1.0))
    shift = carried @ origin - origin
    yaw = carried.to_euler('XYZ').z
    down = max(0., -shift.z)

    def set_control(name, delta, twist):
        bone = rig.pose.bones[name]
        rest = bone.bone.matrix_local
        # Fit the controller into its parent's space without inheriting full hip
        # compression or rotating a long hem into the floor.
        model = Matrix.Translation(delta) @ Matrix.Rotation(twist, 4, 'Z')
        basis = rest.inverted() @ carried.inverted() @ model @ rest
        bone.location = basis.translation
        bone.rotation_mode = 'QUATERNION'
        bone.rotation_quaternion = basis.to_quaternion()
        for key in ('location', 'rotation_quaternion'):
            bone.keyframe_insert(data_path=key, frame=frame, group=name)

    # Small wind harmonics and a recoil after the plant and the outward drive.
    gust = .48*sin(phase*2)+.36*sin(phase*3+.75)+.16*sin(phase*5+.3)
    drag = .52*pulse(f, 34, 9)+pulse(f, 64, 10)-.48*pulse(f, 78, 13)
    set_control('coat.knee', (.52*shift.x-.009*drag, .56*shift.y-.12*down,
                              .63*shift.z), .46*yaw)
    set_control('coat.hem', (.18*shift.x+.012*gust-.019*drag,
                             .18*shift.y+.015*drag, .29*shift.z+.005*gust),
                .16*yaw+.038*gust-.024*drag)
    set_control('cloak.back', (.93*shift.x-.017*drag, .78*shift.y+.18*down+.013*drag,
                               .93*shift.z), .70*yaw+.015*gust)
    for i, name in enumerate(PANELS):
        gust = .64*sin(phase*2-.8*i)+.36*sin(phase*4-.66*i)
        wave = (.45*pulse(f, 37+i, 11)+pulse(f, 69+i*2, 13)
                -.35*pulse(f, 86+i*2, 12))
        set_control(name, (.26*shift.x+.036*gust-.053*wave, .23*shift.y+.03+.022*gust+
                           .11*wave+.34*down, .44*shift.z+.018*gust+.052*wave),
                    .19*yaw+.032*gust)
