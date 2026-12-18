"""Milos, right-handed cut and return to guard. Rest axes are those of Iron Vagabond."""
import numpy as np


def fade(value, start, end):
    t = np.clip((value - start) / (end - start), 0., 1.)
    return t*t*(3.-2.*t)


def build(r):
    x, y, z = r.p.T
    # The guard is already twisted. Use a transverse plane through the armpits
    # rather than world X to separate the sleeves from the flared tunic.
    across = .89*(x-.135) - .456*(y-.125)
    pelvis = (.135, .13, .96)
    belt = (.135, .13, 1.08)
    neck = (.113, .084, 1.594)
    r.bone('root', (.135,.13,0), (.135,.33,0))
    r.bone('hips', pelvis, belt, 'root')
    r.bone('chest', belt, neck, 'hips')
    r.bone('head', neck, (.102,.039,1.89), 'chest')
    arms = {
        'R': [(-.065,.245,1.465), (-.17,.305,1.216), (-.246,.265,1.045), (-.325,.24,.98)],
        'L': [(.368,.025,1.455), (.483,-.044,1.213), (.508,-.188,1.05), (.501,-.34,.952)],
    }
    legs = {
        'R': [(.015,.163,.91), (-.16,.10,.503), (-.253,.231,.146), (-.398,.062,.065)],
        'L': [(.27,.098,.91), (.43,.045,.505), (.55,.145,.146), (.616,-.111,.062)],
    }
    weights = {}
    torso = np.ones_like(z)
    for side, sign in [('R', -1), ('L', 1)]:
        for parent, names, chain in [('chest', ('upper','fore','hand'), arms[side]),
                                     ('hips', ('thigh','shin','boot'), legs[side])]:
            for name, a, b in zip(names, chain, chain[1:]):
                joint = name+'.'+side
                r.bone(joint, a, b, parent)
                parent = joint

        # Interpolate measured air gaps up to the underarm, then broaden
        # the influence over the deltoid and the shoulder trim.
        margin = np.interp(z, [.86,.96,1.06,1.16,1.26,1.42,1.62],
                           [.38,.36,.29,.255,.22,.215,.26])
        width = .013 + .082*fade(z, 1.18, 1.35) + .018*fade(z, 1.35, 1.45)
        sleeve = fade(sign*across-margin, -width, width)*fade(z,.83,.875)
        elbow = fade(z,1.30,1.135)
        if side == 'R':
            # Guard and blade run back up to elbow height in this pose.
            cuff = z+.53*(x+.246)+.24*(y-.265)
            wrist = fade(cuff,1.114,.984)
        else:
            wrist = fade(y+.65*z,.564,.445)
        weights['hand.'+side] = sleeve*wrist
        weights['fore.'+side] = sleeve*(1-wrist)*elbow
        weights['upper.'+side] = sleeve*(1-wrist)*(1-elbow)
        torso -= sleeve

    skirt = fade(z, .997, .696)
    knee = fade(z, .61,.415)
    ankle = fade(z,.22,.116)
    for side, sign in [('R',-1),('L',1)]:
        leg = torso * skirt * fade(sign*(x-.135),-.105,.105)
        weights['thigh.'+side] = leg*(1-knee)
        weights['shin.'+side] = leg*knee*(1-ankle)
        weights['boot.'+side] = leg*knee*ankle
    torso *= 1-skirt
    helm = fade(z-.25*y,1.481,1.591)*fade(abs(across),.235,.108)
    tunic = fade(z,.945,1.225)
    weights['head'] = torso*helm
    weights['chest'] = torso*(1-helm)*tunic
    weights['hips'] = torso*(1-helm)*(1-tunic)
    r.bind(weights)
    animate(r)


def animate(r):
    # The chest leads. Shoulder, elbow and wrist follow in succession.
    # The unarmed side withdraws to make room for the descending cut.
    poses = [
        (1, (0,0,0), (0,0,0), (0,0,0), (0,0,0), (0,0,0), (0,0,0)),
        (13, (4,0,8), (-12,1,4), (-12,0,3), (8,0,0), (-7,-5,0), (-9,0,-6)),
        (32, (-5,-5,-12), (-56,23,0), (-32,4,0), (35,-8,8), (-16,-5,0), (-24,0,-16)),
        (38, (2,0,12), (-63,16,5), (-35,2,7), (32,-8,7), (15,-16,8), (-9,0,-8)),
        (46, (12,2,45), (-48,-16,3), (-10,-6,7), (56,-7,2), (38,-20,12), (-11,0,0)),
        (52, (13,4,47), (-43,-19,2), (-11,-5,7), (68,-18,-7), (41,-21,9), (-12,0,0)),
        (68, (8,3,39), (-41,0,8), (-32,0,14), (44,-10,2), (25,-15,0), (-19,0,-9)),
        (87, (2,0,13), (-22,0,8), (-23,0,6), (20,-3,3), (0,-8,0), (-15,0,-13)),
        (106, (4,0,5), (-8,1,3), (-9,0,4), (7,0,2), (-5,-2,0), (-5,0,-5)),
    ]
    poses.append((121,*poses[0][1:]))
    names = ['chest','upper.R','fore.R','hand.R','upper.L','fore.L']
    # Carry angular velocity through passing poses. Only brake at reversals.
    frames = np.array([p[0] for p in poses])
    keys = np.array([p[1:] for p in poses], dtype=float)
    speed = np.diff(keys, axis=0) / np.diff(frames)[:, None, None]
    tangent = np.zeros_like(keys)
    before, after = speed[:-1], speed[1:]
    np.divide(2*before*after, before+after, out=tangent[1:-1], where=before*after>0)
    for f in range(1,122):
        i = max(0, int(frames.searchsorted(f))-1)
        span = frames[i+1]-frames[i]
        u = (f-frames[i])/span
        t = u*u*(3-2*u)
        angles = keys[i]*(1-t) + keys[i+1]*t
        angles += span*u*(1-u)*((1-u)*tangent[i]-u*tangent[i+1])
        pose = dict(zip(names, angles))
        pose['head'] = angles[0]*(-.55,-.5,-.67)
        pose['hand.L'] = -.36*angles[-1]
        r.pose(f,pose)
