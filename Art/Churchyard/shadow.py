"""Vuk, G115. A sideways slip with a planted, low guard."""
from math import degrees, sqrt

import numpy as np
from mathutils import Vector


def fade(value, start, end):
    t = np.clip((value-start)/(end-start), 0., 1.)
    return t*t*(3.-2.*t)


def legs(hip, knee, ankle, shift, sign, bend):
    # Solve the knee circle in the plane perpendicular to the new hip-ankle line.
    a, b = knee-hip, ankle-knee
    span = ankle-hip-shift
    along = (a.length_squared-b.length_squared+span.length_squared)/(2*span.length)
    axis = span.normalized()
    initial = a-a.project(ankle-hip)
    pole = initial.normalized().lerp(Vector((.48*sign, -1., 0.)), bend)
    radial = (pole-pole.project(axis)).normalized()
    target = axis*along+radial*sqrt(max(0., a.length_squared-along**2))
    thigh = a.rotation_difference(target)
    shin = b.rotation_difference(span-target)
    return (thigh, thigh.inverted() @ shin, shin.inverted())


def build(r):
    x, y, z = r.p.T
    width = abs(x)
    r.bone('root', (0, 0, 0), (0, .16, 0))
    r.bone('hips', (0, 0, .89), (0, 0, 1.05), 'root')
    r.bone('chest', (0, 0, 1.05), (0, .01, 1.47), 'hips')
    r.bone('head', (0, .01, 1.47), (0, 0, 1.73), 'chest')
    r.bone('cloak', (0, .141, 1.08), (0, .15, .65), 'hips')
    r.bone('hem', (0, .15, .65), (0, .15, .24), 'cloak')

    # The forearms overlap the cloak in projection. Trace from both gloves
    # through mesh edges up to a cut just below the armpits.
    i, j = np.concatenate([r.e, r.e[:, ::-1]]).T
    arm = (width > .30) & (y < -.16) & (z < .95)
    while True:
        prev = arm.sum()
        arm[j[arm[i] & (z[j] < 1.19)]] = True
        if prev == arm.sum():
            break
    sleeve = fade(width, .144, .225)*fade(z, 1.52, 1.38)*fade(y, .138, .07)
    arms = np.where(z < 1.19, arm, sleeve)
    torso = 1.-arms
    # The lower cloak is welded to the calves on this scan. Blend the
    # joined section into the shins and keep the soles wholly independent.
    cape = np.maximum(fade(y, .094, .158), fade(width, .227, .31)*fade(y, -.02, .06))
    bridge = np.maximum(fade(z, .25, .59), fade(width, .16, .045)*fade(z, .12, .18))
    cloak = torso*fade(z, 1.21, .97)*cape*bridge
    body = torso-cloak
    lower = body*fade(z, 1., .78)
    collar = body*fade(z, 1., 1.2)
    hood = collar*fade(z, 1.41, 1.54)
    hem = cloak*fade(z, .79, .5)
    weights = {'head': hood, 'chest': collar-hood, 'hips': body-lower-collar,
               'cloak': cloak-hem, 'hem': hem}
    joints = {}
    for side, sign in (('.L', 1), ('.R', -1)):
        shoulder = (.208*sign, .05, 1.384)
        elbow = (.249*sign, .033, 1.145)
        wrist = (.328*sign, -.142 if sign < 0 else -.085, .963)
        r.bone('upper'+side, shoulder, elbow, 'chest')
        r.bone('fore'+side, elbow, wrist, 'upper'+side)
        r.bone('hand'+side, wrist, (.326*sign, wrist[1]-.135, .817), 'fore'+side)
        hip = Vector((.10*sign, 0, .89))
        knee = Vector((.152*sign, -.015, .469))
        ankle = Vector((.18*sign, .057, .09))
        joints[side] = (hip, knee, ankle)
        r.bone('thigh'+side, hip, knee, 'hips')
        r.bone('shin'+side, knee, ankle, 'thigh'+side)
        r.bone('boot'+side, ankle, (.21*sign, -.13, .04), 'shin'+side)
        arm_side = arms*(x*sign > 0)
        fore = arm_side*fade(z+.48*(y-elbow[1]), 1.227, 1.065)
        hand = arm_side*fade(z+.66*(y-wrist[1]), 1.025, .906)
        leg = lower*fade(sign*x, -.055, .055)
        shin = leg*fade(z, .56, .376)
        boot = shin*fade(z, .17, .078)
        weights.update({'upper'+side: arm_side-fore, 'fore'+side: fore-hand,
                        'hand'+side: hand, 'thigh'+side: leg-shin,
                        'shin'+side: shin-boot, 'boot'+side: boot})
    # Diffuse over edges to soften transitions at the shoulders and mantle.
    degree = np.maximum(np.bincount(i, minlength=len(x)), 1)
    for name, w in weights.items():
        for _ in range(6):
            avg = np.bincount(i, weights=w[j], minlength=len(x))/degree
            w = np.where(z < .09, w, .36*w+.64*avg)
        weights[name] = np.maximum(0., w)
    r.bind(weights)

    def slip(t):
        return fade(t, 26, 46)*(1.-fade(t, 56, 91))

    for f in range(1, 122):
        evade = slip(f)
        load = fade(f, 7, 25)*(1.-fade(f, 25, 38))
        guard = fade(f, 12, 41)*(1.-fade(f, 66, 108))
        settle = fade(f, 77, 90)*(1.-fade(f, 90, 116))
        drop = .029*load+.148*evade+.014*guard+.01*settle
        shift = Vector((.153*evade-.036*load, .049*evade, -drop))
        trail = slip(f-6)-evade
        rot = {
            'chest': (19*evade+4*guard, 10*evade-4*load, 13*guard),
            'head': (-14*evade, -6*evade, -27*guard+8*settle),
            'cloak': (-2*evade, 5*evade-5*trail, -3*guard),
            'hem': (5*slip(f-6), -7*trail, 5*trail),
            'upper.R': (-36*guard, 11*guard, 4*guard),
            'fore.R': (-49*guard, 8*guard, 42*guard),
            'hand.R': (-7*guard, -8*guard, 5*guard),
            'upper.L': (15*evade, -32*guard, -8*guard),
            'fore.L': (-17*guard, 4*guard, 4*guard),
        }
        for side, sign in (('.L', 1), ('.R', -1)):
            chain = legs(*joints[side], shift, sign, min(1., guard+load))
            for name, q in zip(('thigh', 'shin', 'boot'), chain):
                rot[name+side] = tuple(map(degrees, q.to_euler('XYZ')))
        r.pose(f, rot, shift=tuple(shift))
