"""Combat beats for the three scan rigs in the seed 79 replay."""
from math import pi, sin, cos, radians
from mathutils import Vector as V, Euler, Matrix
from stride import Stride, angle, ease, heading, zturn
from combat_round import window
import gait, lance

SIZE = .92


def movement(i, points, start):
    # The cleric initially faces Mira, then steps around to face the shield.
    first = angle(pi/2,heading(points[1]-points[0]),.5)
    last = (pi/6+.12, -pi, pi/2, 0.)[i]
    return Stride(start,points,first,last)


class Pivot:
    """Turn on two successive footfalls without leaving the destination hex."""
    steps = 1
    beat = 9
    def __init__(self, travel, start, heading):
        self.start = start
        self.face = travel.finish
        self.finish = heading
        self.points = [travel.points[-1]]*2

    def route(self,t):
        return self.points[0],angle(self.face,self.finish,ease(t/2))


def gesture(i,f,run,swing,b):
    # Return pelvis travel in metres and joint angles relative to each parent.
    w = lambda *args: window(f,*args)
    shift = V()
    pose = {'chest':(1.1*b+9*run,2*swing,6*swing),
            'head':(-5*run-1.2*b,-2*swing,5*sin(.07*f)-5*swing)}
    if i==0:
        wind = w(579,591,592,600)
        push = w(591,600,603,620)
        brace = w(577,588,605,624)
        # Bring the buckler up as Fizzle runs across Milos's left side.
        lift = w(730,739,748,762)
        shift = V((-.07*push,.071*wind-.204*push,-.081*wind-.13*push))
        pose.update({
            'chest': (1.3*b+9*run-11*wind+22*push,-6*wind+7*push,6*swing+15*wind-27*push),
            'head': (-1*b-7*run+7*wind-21*push, -4*push, -6*swing-11*wind+22*push),
            'upper.R':(-18+9*swing-17*wind+22*push,9+12*brace,0),
            'fore.R':(-19-7*b-16*run-19*wind,4,4),
            'hand.R':(12+6*swing+15*wind,-9,2),
            'upper.L':(-11-8*swing+8*wind-28*push-28*lift, -3-5*run, -13*push),
            'fore.L':(-32+6*b+5*swing-25*wind+29*push, -9, -23-6*wind),
            'hand.L':(1,0,7),
        })
    elif i==1:
        gather = w(456,471,474,483)
        cast = w(469,483,494,514)
        hit = w(779,785,787,800)
        fold = w(786,796,806,839)
        guard = w(754,775,781,804)
        hurt = ease((f-790)/17)
        shift = V((-.035*hit,.042*gather-.095*cast+.176*hit-.07*guard,
                   -.057*gather-.032*cast-.062*guard-.114*hit-.115*fold-.035*hurt))
        pose.update({
            'chest': (b+9*run-5*gather+10*cast-24*hit+26*fold+6*hurt,
                      2*swing-9*hit+7*fold, 5*swing+10*cast-14*hit),
            'head': (-b-5*run-6*gather-8*cast+12*hit-9*fold,0,-5*swing-10*cast),
            'cape': (12*run+4*cast+31*hit-17*fold+2*b,-6*swing,-5*swing),
            'hem': (6*run+5*fold+4*hit-b,3*swing,0),
        })
        for side,sg in [('L',1),('R',-1)]:
            pose['upper.'+side]=(-7+sg*22*swing-21*gather-35*cast-9*guard+26*hit-12*fold,
                                 -sg*(4+8*run+17*cast+27*hit),sg*3*cast)
            pose['fore.'+side]=(-11-25*run-56*gather-35*cast-25*guard-37*fold,
                                0,-sg*(7+26*gather+19*cast+33*fold))
            pose['hand.'+side]=(8*cast,sg*4*cast,-sg*11*cast)
    elif i==2:
        duck = w(693,708,719,741)
        guard = w(686,701,727,756)
        shift = V((.092*duck,.042*duck,-.148*duck-.018*guard))
        pose.update({
            'chest': (b+15*run+21*duck, 7*duck, 13*guard+7*swing),
            'head': (-9*run-13*duck,-5*duck,-24*guard-6*swing+6*sin(.13*f)),
            'cloak': (16*run+9*duck,4*swing,0),
            'hem': (8*run+11*duck,5*swing,0),
            'upper.R': (-6-25*swing-28*guard, 9*guard+5*run, 5*guard),
            'fore.R': (-8-29*run-40*guard,7*guard,38*guard),
            'hand.R': (-7*guard,-8*guard,0),
            'upper.L': (-4+25*swing+16*duck,-22*guard-4*run,-8*guard),
            'fore.L': (-8-29*run-11*guard,3*guard,3*guard),
        })
    return shift,pose


def bake(i, path, rig, travel):
    center = V((.135,.13,0)) if i==0 else V()
    rig.animation_data_clear()
    rig.parent = path
    rig.matrix_parent_inverse = Matrix.Identity(4)
    rig.matrix_basis = Matrix.Translation(-center)
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
        bone.rotation_mode = 'QUATERNION'
    path.rotation_mode = 'QUATERNION'
    path.scale = (SIZE,)*3
    basis = {b.name:b.matrix_local.to_quaternion() for b in rig.data.bones}
    pivot = {1:Pivot(travel,518,.55),3:Pivot(travel,352,1.39)}.get(i)
    last = {}
    for f in range(1,915):
        movement = pivot if pivot and f>=pivot.start else travel
        t = (f-movement.start)/movement.beat
        p,yaw = movement.route(t)
        q = zturn(yaw)
        if path.rotation_quaternion.dot(q)<0:
            q.negate()
        path.location, path.rotation_quaternion = p,q
        path.keyframe_insert('location',frame=f)
        path.keyframe_insert('rotation_quaternion',frame=f)
        run = ease(t)*ease(movement.steps+1-t)
        if movement is pivot:
            run *= .38
        swing = cos(pi*t)*run*(-1 if i==1 else 1)
        breath = sin(f*.105+i*1.6)
        shift,pose = gesture(i,f,run,swing,breath)
        if i==3:
            shift = lance.shift(f)
        root,rot = gait.solve(rig,movement,f,SIZE,center,shift)
        locations = {'root':root}
        if i==1:
            # Gather the trailing hem when the shield knocks Iva back.
            lift = .12*window(f,779,783,789,797)
            locations['hem'] = basis['hem'].inverted() @ V((0,.035*run,lift))
        if i==3:
            args = rig,f,run,swing,breath,basis['root']@root
            rot.update(lance.sample(*args))
            locations.update(lance.cloth(*args))
        else:
            for name,angles in pose.items():
                quat = Euler(tuple(map(radians,angles))).to_quaternion()
                rot[name] = basis[name].inverted() @ quat @ basis[name]
        for name,value in locations.items():
            b = rig.pose.bones[name]
            b.location = value
            b.keyframe_insert('location',frame=f,group=name)
        for name,value in rot.items():
            if name in last and last[name].dot(value)<0:
                value.negate()
            last[name] = value
            b = rig.pose.bones[name]
            b.rotation_quaternion = value
            b.keyframe_insert('rotation_quaternion',frame=f,group=name)
    rig.animation_data.action.name = path.name.partition(' |')[0]+' | Crossfire'
