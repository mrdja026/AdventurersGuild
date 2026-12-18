"""Finger controls for the two gloves in the Mira character study."""
from math import radians

import bpy
from mathutils import Quaternion, Vector


_DIGITS = ('index', 'middle', 'ring', 'pinky', 'thumb')


def _gloves():
    # relics.digit creates one sweep and one matching strip of stitching.
    def parts(label):
        pieces = [o for o in bpy.context.scene.objects if o.name.startswith('Glove • ' + label)]
        return sorted(pieces, key=lambda obj: obj.name)

    fingers, seams = parts('finger'), parts('seam')
    if len(fingers) != 10 or len(seams) != 10:
        raise ValueError("Expected the ten fingers and seams of the Mira study")
    for i, (finger, seam) in enumerate(zip(fingers, seams)):
        side = 'R' if i < 5 else 'L'
        yield side, _DIGITS[i % 5], finger, seam


def _names(side, digit):
    return [f'{digit}.{joint:02d}.{side}' for joint in (1, 2, 3)]


def bones(add):
    """Recover the existing joints from the centres of the glove's knuckle rings."""
    for side, digit, finger, _ in _gloves():
        verts = finger.data.vertices
        if len(verts) != 13 * 12:
            raise ValueError(f'Unexpected sweep in {finger.name}')
        centers = []
        for ring in (2, 5, 8, 11):
            center = sum((verts[ring*12 + j].co for j in range(12)), Vector()) / 12
            centers.append(finger.matrix_world @ center)
        parent = 'hand.' + side
        for name, start, end in zip(_names(side, digit), centers, centers[1:]):
            add(name, start, end, parent)
            parent = name


def bind(rig):
    """Give the leather and its raised seam identical weights along each joint."""
    # Knuckles have three rings each. Weight the middle ring equally and
    # ease either side into the attached phalanx. The root stays in the palm.
    weights = (0, .08, .50, .92, 1.08, 1.50, 1.92, 2.08, 2.50, 2.92, 3, 3, 3)
    for side, digit, finger, seam in _gloves():
        names = ['hand.' + side, *_names(side, digit)]
        for obj, stride, blend in ((finger, 12, weights), (seam, 6, weights[1:-2])):
            if len(obj.data.vertices) != len(blend)*stride:
                raise ValueError(f'Unexpected ring count in {obj.name}')
            groups = [obj.vertex_groups.new(name=name) for name in names]
            for i, value in enumerate(blend):
                lower = int(value)
                mix = value - lower
                indices = list(range(i*stride, (i+1)*stride))
                groups[lower].add(indices, 1-mix, 'REPLACE')
                if mix:
                    groups[lower+1].add(indices, mix, 'REPLACE')
            world = obj.matrix_world.copy()
            obj.parent = rig
            obj.matrix_world = world
            mod = obj.modifiers.new('Finger articulation', 'ARMATURE')
            mod.object = rig
            mod.use_deform_preserve_volume = True
            obj.modifiers.move(len(obj.modifiers)-1, 0)


def _ease(start, end, frame):
    t = max(0., min(1., (frame-start)/(end-start)))
    return t*t*(3-2*t)


def pose(rig, f):
    """Close slightly around the focus and fan open on release."""
    for side in ('L', 'R'):
        for digit, spread in zip(_DIGITS, (7, 2, -3, -10, 0)):
            for i, name in enumerate(_names(side, digit)):
                bone = rig.pose.bones[name]
                # A short delay at each joint lets the fingertips trail the palm.
                t = f - .7*i
                brace = _ease(30, 46, t) * (1-_ease(49, 56, t))
                thrust = _ease(51, 60, t) * (1-_ease(83, 112, t))
                if side == 'R':
                    # The hand wraps the staff continuously, including impact.
                    q = Quaternion()
                elif digit == 'thumb':
                    angle = thrust - .44*brace
                    q = Quaternion((0, 1, 0), radians((11, 5, 3)[i]*angle))
                    q @= Quaternion((0, 0, 1), radians((6, 5, 4)[i]*angle))
                else:
                    curl = (4, 18, 20)[i]*thrust - (9, 12, 8)[i]*brace
                    q = Quaternion((1, 0, 0), radians(curl))
                    if i == 0:
                        q @= Quaternion((0, 0, 1), radians(spread*thrust))
                # Express each rotation in the local basis of its posed rest bone.
                basis = bone.bone.matrix_local.to_quaternion()
                bone.rotation_mode = 'QUATERNION'
                bone.rotation_quaternion = basis.inverted() @ q @ basis if q.angle else q
                bone.keyframe_insert(data_path='rotation_quaternion', frame=f, group=name)
