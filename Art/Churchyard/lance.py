"""G117. Mira carries her staff, throws ice, recoils and receives Iva's heal."""
from math import pi, radians, sin, sqrt
from mathutils import Euler, Quaternion, Vector


def _pulse(f, a, b, c, d):
    def smooth(t):
        t = min(1., max(0., t))
        return t*t*(3-2*t)
    return smooth((f-a)/(b-a))*smooth((d-f)/(d-c))


def _beats(f):
    return (_pulse(f, 223, 239, 240, 249),    # draw the focus to the heart
            _pulse(f, 239, 249, 255, 280),    # extend and release
            _pulse(f, 380, 385, 387, 397),    # take the arrow
            _pulse(f, 386, 400, 492, 509),    # guard the wound
            _pulse(f, 492, 505, 507, 526))    # straighten on healing


def shift(f):
    draw, throw, hit, hurt, heal = _beats(f)
    return Vector((-.044*draw+.041*throw-.033*hit,
                   .038*draw-.077*throw+.115*hit+.026*hurt,
                   -.064*draw-.049*throw-.09*hit-.105*hurt-.022*heal))


def _q(x=0., y=0., z=0.):
    return Euler(tuple(map(radians, (x,y,z)))).to_quaternion()


def _arm(bones, side, shoulder, wrist, pole, chest, grip, put):
    # Two links of fixed length. The wrist target is in character space.
    shoulder_bone, elbow_bone = bones['upper.'+side],bones['fore.'+side]
    a = shoulder_bone.tail_local-shoulder_bone.head_local
    b = elbow_bone.tail_local-elbow_bone.head_local
    ray = wrist-shoulder
    length = min(ray.length, a.length+b.length-.001)
    ray.normalize()
    along = (length**2+a.length_squared-b.length_squared)/(2*length)
    mid = ray*along + (pole-ray*ray.dot(pole)).normalized()*sqrt(max(0.,a.length_squared-along**2))
    upper = a.rotation_difference(mid)
    fore = b.rotation_difference(ray*length-mid)
    put('upper.'+side, chest.inverted() @ upper)
    put('fore.'+side, upper.inverted() @ fore)
    put('hand.'+side, fore.inverted() @ grip)


def sample(rig, f, strength, swing, breath, shift):
    bones = rig.data.bones
    out = {}
    def put(name, delta):
        basis = bones[name].matrix_local.to_quaternion()
        out[name] = basis.inverted() @ delta @ basis

    draw, throw, hit, hurt, heal = _beats(f)
    anticipate = _pulse(f, 360, 379, 380, 386)
    snap = _pulse(f, 245, 250, 251, 255)
    chest = _q(.95*breath+7*strength-6*draw+13*throw+2*snap-20*hit+18*hurt-9*heal,
               2*swing-6*draw+3*throw-8*hit+7*hurt,
               -6*swing+14*draw-20*throw+12*hit-6*hurt)
    gaze = _q(.75*breath-3*throw+2*draw-6*hit+20*hurt-8*heal,
              -2*draw+5*hurt, 3*sin(.09*f)-6*throw+8*hit)
    put('chest', chest)
    put('head', chest.inverted() @ gaze)
    put('locks', _q(1.7*breath+6*strength-8*snap+10*hit, 3*swing))
    spine = bones['chest'].head_local
    def shoulder(side):
        return shift+spine+chest @ (bones['upper.'+side].head_local-spine)

    # The right glove and pole share a grip transform. Swing and lift the
    # ferrule when travelling, then lock it down as the weight goes forward.
    base = bones['staff'].head_local
    grip = _q(9*strength+4*swing, -5*strength+2*swing)
    tip = base + Vector((-.023*strength, .063*strength-.021*swing,
                         .009+.088*strength+.025*swing))
    wrist = tip+grip @ (bones['hand.R'].head_local-base)
    _arm(bones,'R',shoulder('R'),wrist,Vector((-.76,.55,-1)),chest,grip,put)
    put('staff', Quaternion())

    # Let the focus ride above the open palm, then face the palm downrange.
    wrist = bones['hand.L'].head_local + shift
    wrist += Vector((.015*strength,.088*swing,.011*breath+.046*strength))
    wrist = wrist.lerp(Vector((.173,-.328,1.203)),draw)
    wrist = wrist.lerp(Vector((.208,-.742,1.292+.027*snap)),throw)
    wrist = wrist.lerp(Vector((.393,-.272,1.297)),anticipate)
    wrist = wrist.lerp(Vector((.503,-.081,1.073)),hit)
    wrist = wrist.lerp(Vector((.058,-.371,.964)),hurt)
    wrist = wrist.lerp(Vector((.417,-.362,1.229)),heal)
    palm = _q(6*draw+55*throw+18*hurt, -11*draw+12*throw, -16*draw-19*hurt)
    _arm(bones,'L',shoulder('L'),wrist,Vector((.86,.35,-1)),chest,palm,put)
    put('focus', palm.inverted() @ _q(0,0,3*f+70*throw))

    for digit, spread in zip(('index','middle','ring','pinky','thumb'), (7,2,-3,-10,0)):
        for i in range(3):
            t = f-.64*i
            close = _pulse(t,224,238,241,249)+.65*hurt
            fan = _pulse(t,240,249,255,280)+.44*hit+.63*heal
            if digit=='thumb':
                q = _q(0,(11,5,3)[i]*(fan-.44*close),(6,5,4)[i]*fan)
            else:
                q = _q((4,18,20)[i]*fan-(9,12,8)[i]*close,0,spread*fan if i==0 else 0)
            put(f'{digit}.{i+1:02d}.L', q)

    put('coat.knee', _q(0,0,4*swing-4*throw))
    put('coat.hem', _q(0,0,7*swing+1.5*breath))
    put('cloak.back', _q(0,0,4*strength-5*throw))
    for i,name in enumerate(('cloak.left','cloak.centre','cloak.right')):
        put(name, _q(0,0,4*sin(.095*f-i)+4*swing))
    return out


def cloth(rig, f, strength, swing, breath, shift):
    """Counter the body drop at the hem and let the three cloak panels trail."""
    out = {}
    def place(name, x, y, z):
        basis = rig.data.bones[name].matrix_local.to_quaternion()
        out[name] = basis.inverted() @ Vector((x,y,z))
    down = max(0.,-shift.z)
    drag = _pulse(f,245,254,257,276)+_pulse(f,383,391,394,412)
    place('coat.knee', -.4*shift.x,-.05*strength-.36*shift.y,.42*down)
    place('coat.hem', -.66*shift.x+.014*swing,.031*strength-.67*shift.y,.91*down+.052*strength)
    place('cloak.back', -.018*drag,.063*strength+.024*drag,.17*down)
    for i,name in enumerate(('cloak.left','cloak.centre','cloak.right')):
        wave = sin(.124*f-.85*i)
        place(name, -.52*shift.x+.028*wave-.037*drag,
              .034+.21*strength+.039*swing+.079*drag+.018*wave,
              .88*down+.086*strength+.018*wave+.064*drag)
    return out
