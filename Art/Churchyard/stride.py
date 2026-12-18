"""Bake articulated motion on the game's joint pivots. Local forward is -Y."""
from math import atan2, sin, cos, pi, sqrt
from mathutils import Vector as V, Quaternion, Euler

UP=V((0,0,1))
DOWN=-UP
FRONT=V((0,-1,0))
def zturn(a):
    return Quaternion(UP,a)

def heading(v):
    return atan2(v.x,-v.y)

def angle(a,b,t):
    return a+atan2(sin(b-a),cos(b-a))*t

def ease(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)

def rot(x=0,y=0,z=0):
    return Euler((x,y,z)).to_quaternion()

def pose(ob,p,q,f):
    ob.rotation_mode='QUATERNION'
    if ob.rotation_quaternion.dot(q)<0:q=-q
    ob.rotation_quaternion=q
    ob.location=p
    ob.keyframe_insert('rotation_quaternion',frame=f)
    ob.keyframe_insert('location',frame=f)

class Stride:
    # Three alternating plants for each 1.56 m advance, plus a closing step.
    beat=6
    def __init__(self,start,points,face,finish):
        self.start,self.points,self.face,self.finish=start,points,face,finish
        self.steps=3*(len(points)-1)
        self.end=start+self.beat*(self.steps+1)
        self.direction=[heading(b-a) for a,b in zip(points,points[1:])]

    def route(self,t):
        if t<=0:return self.points[0],self.face
        if t>=self.steps+1:return self.points[-1],self.finish
        a=self.face
        for i,b in enumerate(self.direction):
            a=angle(a,b,ease((t-3*i+(.48 if i else 0))/(1.96 if i else 1.12)))
        a=angle(a,self.finish,ease((t-self.steps+.11)/1.11))
        # Ease out of standing and round the inside of turns slightly.
        d=t-.5
        if t<1:d=t*t*.5
        if t>self.steps:d=self.steps-.5*(self.steps+1-t)**2
        def along(x):
            x=max(0,min(self.steps,x))/3
            i=min(int(x),len(self.points)-2)
            return self.points[i].lerp(self.points[i+1],x-i)
        p=along(d)
        if .65<d<self.steps-.65:
            p=p*.5+(along(d-.54)+along(d+.54))*.25
        return p,a

    def foot(self,t,side,width,scale):
        t=max(0,min(self.steps+1,t))
        # The other foot is planted at a fixed world point throughout the swing.
        lead=0 if side==1 else 1
        k=int((t-lead)//2)*2+lead
        u=max(0,min(1,t-k))
        def anchor(step):
            if step<=0:p,yaw=self.points[0],self.face
            elif step>=self.steps:p,yaw=self.points[-1],self.finish
            else:p,yaw=self.route(step+.5)
            return p+zturn(yaw)@V((side*width*scale,0,0)),yaw
        p,a=anchor(k-1)
        q,b=anchor(k+1)
        w=ease(u)
        lift=sin(pi*u)**2
        pos=p.lerp(q,w)
        pos.z=scale*(.135+.147*lift)
        return pos,zturn(angle(a,b,w))@rot(.29*sin(2*pi*u)*lift)

def leg(hip,ankle):
    # Analytic two-link IK, knee poles in the direction of travel.
    axis=ankle-hip
    length=axis.length
    assert .08<length<.7451,length
    axis.normalize()
    a=(.395**2-.350**2+length**2)/(2*length)
    bend=(FRONT-axis*axis.dot(FRONT)).normalized()
    knee=hip+axis*a+bend*sqrt(max(0,.395**2-a*a))
    return knee,DOWN.rotation_difference(knee-hip),DOWN.rotation_difference(ankle-knee)

def animate(i,model,root,parts,bind,motion,scale,last,performance=None):
    width=bind['ThighR'].x
    first=motion.start
    last_move=motion.end
    for f in range(1,last+1):
        action=performance.event(f) if performance else None
        # Breathing at rest requires fewer keys than a weight transfer.
        if not action and not first-6<=f<=last_move+9 and f%5!=1 and f!=last:continue
        t=(f-first)/motion.beat
        p,yaw=motion.route(t)
        world=zturn(yaw)
        pose(root,p,world,f)
        strength=ease(t+.23)*ease(motion.steps+1.18-t)
        swing=sin(pi*t)*strength
        breath=sin(f*.109+i*1.48)
        feet={}
        hips=V((-.031*swing,0,.857+.007*breath-.03*strength+.021*strength*cos(2*pi*t)))
        for suffix,side in [('L',-1),('R',1)]:
            pt,orient=motion.foot(t,side,width,scale)
            foot=world.inverted()@(pt-p)/scale
            feet[suffix]=(foot,world.inverted()@orient)
            off=foot-hips-V((width*side,0,0))
            hips.z=min(hips.z,foot.z+sqrt(max(.001,.743**2-off.x**2-off.y**2)))
        assert hips.z>.52,(model,f,hips.z)
        transforms={}
        def put(name,loc,orientation):
            if name in parts:transforms[name]=(loc,orientation)
        for suffix,side in [('L',-1),('R',1)]:
            foot,orient=feet[suffix]
            hip=hips+V((side*width,0,0))
            knee,upper,lower=leg(hip,foot)
            put('Thigh'+suffix,hip,upper)
            put('Shin'+suffix,knee,lower)
            put('Foot'+suffix,foot,orient)
        twist=.094*strength*cos(pi*t)
        put('Pelvis',hips,rot(0,0,twist*.44))
        spine=rot(.038+.145*strength+.013*breath,.031*swing,-twist)
        chest=hips+V((0,0,.08))
        def torso(key):return chest+spine@(bind[key]-bind['Chest'])
        put('Chest',chest,spine)
        future=motion.route(t+.64)[1]
        look=angle(yaw,future,.6)-yaw
        put('Head',torso('Head'),rot(-.018+.034*breath,.02*swing,look+.09*sin(f*.072+i)))
        if 'Cape' in parts:
            trailing=strength*(.31+.084*sin(pi*(t-.32)))+.023*(1+breath)
            put('Cape',torso('Cape'),rot(trailing,-.049*swing,-twist*.6))
        for suffix,side in [('L',-1),('R',1)]:
            arm='Arm'+suffix
            lower='Forearm'+suffix
            hand='Hand'+suffix
            staff=(model,suffix) in [('mira','L'),('iva','R')]
            swing_arm=-side*cos(pi*t)*strength
            shoulder=torso(arm)
            reach=-.08-.18*strength+(.10 if staff else .39)*swing_arm
            if model=='milos' and side>0:reach=.24-.11*strength+.09*swing_arm
            q=spine@rot(reach,-side*.044,0)
            elbow=shoulder+q@(bind[lower]-bind[arm])
            fore=q@rot(-.074-.16*strength+.027*breath)
            wrist=elbow+fore@(bind[hand]-bind[lower])
            grip=fore
            if staff:
                grip=rot(.07+.32*strength+.054*swing_arm,side*.06,0)
                # Keep the staff ferrule above the ground while the hips dip.
                shaft=bind[hand].z-.024
                if wrist.z<shaft+.01:
                    fore=rot(-.22)@fore
                    wrist=elbow+fore@(bind[hand]-bind[lower])
            elif model=='milos':
                grip=rot(-2.05+.18*strength+.07*swing_arm,.17,.07)
                if side>0:grip=rot(.06+.095*strength,.07,-.13)
            elif model=='vuk':
                grip=rot(-.38-.27*strength+.19*swing_arm,side*.06,-.19*side)
            put(arm,shoulder,q)
            put(lower,elbow,fore)
            put(hand,wrist,grip)
            put('Gear'+suffix,wrist,grip)
        if action:
            performance.perform(action,f,world,transforms,bind)
        for key,(loc,orientation) in transforms.items():
            pose(parts[key],loc,orientation,f)
