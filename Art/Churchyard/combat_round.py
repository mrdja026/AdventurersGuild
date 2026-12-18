"""Actor beats, contact positions and shot choices for the seed 79 opening."""
from math import pi,sin,cos,sqrt
from mathutils import Vector as V
from stride import UP, FRONT, angle, heading, rot, zturn, ease, leg, pose
import bpy

def schedule(scene,e,m,target,name):
    action=e['action']
    travel={'Ice lance':15,'Marked shot':13,'Heal':12,'Shield bash':0,'Brace':0}[action]
    release=m.end+({'Brace':12,'Shield bash':21}.get(action,25))
    impact=release+travel
    end=impact+(17 if e['brace'] else 32 if e['critical'] or e['heal'] else 26)
    e.update(start=m.start,arrival=m.end,release=release,impact=impact,end=end,
             at=list(m.points[-1]),aim=list(target))
    scene.timeline_markers.new(name+' · '+action,frame=m.end+2)
    return end+10

def window(t,a,b,c,d):
    return ease((t-a)/(b-a))*ease((d-t)/(d-c))

def arm_to(shoulder,wrist,pole,b,side):
    # Two-link arm, keeping both segment lengths of the imported figure.
    a=b['Forearm'+side]-b['Arm'+side]
    c=b['Hand'+side]-b['Forearm'+side]
    ray=wrist-shoulder
    dist=max(abs(a.length-c.length)+.002,min(ray.length,a.length+c.length-.001))
    ray.normalize()
    h=(a.length_squared-c.length_squared+dist*dist)/(2*dist)
    elbow=shoulder+h*ray+sqrt(max(0,a.length_squared-h*h))*(pole-ray*ray.dot(pole)).normalized()
    wrist=shoulder+ray*dist
    return elbow,wrist,a.rotation_difference(elbow-shoulder),c.rotation_difference(wrist-elbow)

class Performance:
    def __init__(self,i,events):
        self.i=i
        self.cues=[e for e in events if i in (e['actor'],e['target'])]
    def event(self,f):
        for e in self.cues:
            if e['arrival']<=f<=e['end']:return e
        return None

    def perform(self,e,f,world,T,b):
        act=e['action']
        t=f-e['impact']
        r=f-e['release']
        own=e['actor']==self.i
        actor=V(e['at']);target=V(e['aim'])
        axis=target-actor if own else actor-target
        yaw=angle(0,heading(world.inverted()@axis),1) if axis.length else 0
        on=window(f,e['arrival'],e['arrival']+10,e['end']-11,e['end'])
        drive=window(r,-7,0,4,16)
        prep=window(r,-22,-9,-7,0)
        recoil=window(t,0,5,8,22)
        # The moving feet are already planted by arrival. Work from those pivots.
        slide=V();tilt=roll=twist=nod=sweep=0
        body=on*yaw
        hand={}
        def reach(suffix,xyz,q,w=1):
            hand[suffix]=(V(xyz),q,w)
        if own and e['brace']:
            w=window(t,-12,0,7,17)
            slide=V((.04,-.065,-.154))*w
            tilt=.22*w;twist=-.18*w;nod=-.13*w
            if self.i==6:
                reach('L',(-.33,-.53,.05),rot(.22,-.69,-.12),w)
                reach('R',(.29,-.48,-.13),rot(-.4),w)
            elif self.i==2:
                reach('L',(-.52,-.48,-.19),rot(-.9,.11,.3),w)
                reach('R',(.25,-.55,.09),rot(-.7,-.1,-.45),w)
            else:
                sign=1 if self.i==7 else -1
                reach('R' if sign==1 else 'L',(.49*sign,-.49,.08),rot(.22,.08*sign),w)
                reach('L' if sign==1 else 'R',(-.22*sign,-.48,.04),rot(-.24),w)
        elif own and act=='Shield bash':
            # Load the back hip, step out with the shield side, then snap back into guard.
            slide=V((-.085,-.19 if e["hit"] else -.065,-.124))*drive+V((.06,.095,-.095))*prep
            tilt=(.40 if e['hit'] else .22)*drive-.16*prep;twist=.44*prep-.64*drive;nod=-.29*drive
            sweep=.48*drive
            reach('R',(.32-.25*drive,-.47+.24*prep-(.53 if e['hit'] else .235)*drive,-.06+.09*drive),rot(.06,-.04,-.34+.39*prep),on)
            reach('L',(-.55,-.18+.35*drive,-.25),rot(-2.05,.08,.13),on)
        elif own and act=='Marked shot':
            # Bow at full draw, string hand comes back alongside the cheek.
            draw=window(r,-24,-7,0,9)
            twist=.68*draw;tilt=-.06*draw
            reach('R',(.085,-.91,.102),rot(-.05,-.12,0),draw)
            reach('L',(.08,-.20+.26*max(0,r/9),-.047),rot(-.43),draw)
        elif own and act in ('Ice lance','Heal'):
            sign=-1 if act=='Ice lance' else 1
            slide=V((.012,-.083*drive+.05*prep,-.08*prep-.043*drive))
            tilt=-.19*prep+.24*drive;twist=sign*(.43*prep-.38*drive);nod=-.12*prep
            reach('L' if sign<0 else 'R',(.414*sign,-.38+.16*prep-.35*drive,.04+.44*prep+.12*drive),
                  rot(-.24*prep+.76*drive,.14*sign,0),on)
            reach('R' if sign<0 else 'L',(-.25*sign,-.41-.42*drive,.04+.17*prep+.10*drive),
                  rot(-.45+.33*drive,0,-.16*sign),on)
        elif not own:
            if act=='Heal':
                w=window(t,-13,2,9,30)
                tilt=-.19*w;nod=-.18*w
                reach('R',(.5,-.38,.02),rot(.08),w)
            elif not e['hit']:
                dodge=window(t,-9,-1,5,20)
                slide=V((-.125,.14,-.107))*dodge
                tilt=-.34*dodge;twist=.43*dodge;nod=.24*dodge
                reach('R',(.39,-.49,.07),rot(.03,.09,-.48),dodge)
                reach('L',(-.41,-.18,-.19),rot(-2.25),dodge)
            else:
                # On impact, recoil away from the incoming blow then fold forward.
                fall=window(t,4,12,16,e['end']-e['impact'])
                slide=V((-.06,.19,-.13))*recoil+V((0,0,-.134))*fall
                tilt=-.52*recoil+.37*fall;roll=.21*recoil
                nod=-.21*recoil+.27*fall;twist=-.24*recoil
                sign=1 if self.i==1 else -1
                reach('R' if sign>0 else 'L',(.68*sign,.02,.18),rot(.11,-.05*sign,0),on)
                reach('L' if sign>0 else 'R',(-.61*sign,-.14,.09),rot(-.52),on)
        else:return
        # Turn toward the incoming threat. Staggered foot plants avoid spinning on the spot.
        base=zturn(body)
        hips=T['Pelvis'][0]+base@slide
        feet={}
        for suffix,phase in [('L',0),('R',1)]:
            loc,ori=T['Foot'+suffix]
            a=e['arrival']+phase*5
            d=e['end']-(1-phase)*5
            w=window(f,a,a+5,d-5,d)
            lift=sin(w*pi)*min(.103,abs(yaw)*.1)
            shift=0
            if act=='Shield bash' and own and phase:
                step=window(r,-10,-3,5,13)
                shift=.215*step
                lift+=sin(pi*step)*.077
            foot=zturn(yaw*w)@loc+base@V((0,-shift,lift))
            feet[suffix]=foot,zturn(yaw*w)@ori
            offset=foot-hips-base@V((loc.x,0,0))
            hips.z=min(hips.z,foot.z+sqrt(max(.001,.743**2-offset.x**2-offset.y**2)))
        for suffix,(foot,ori) in feet.items():
            hip=hips+base@V((b['Thigh'+suffix].x,0,0))
            knee,thigh,shin=leg(V(),base.inverted()@(foot-hip))
            T['Thigh'+suffix]=(hip,base@thigh)
            T['Shin'+suffix]=(hip+base@knee,base@shin)
            T['Foot'+suffix]=(foot,ori)
        T['Pelvis']=(hips,base@rot(0,0,twist*.39))
        spine=base@rot(tilt,roll,twist)@T['Chest'][1]
        chest=hips+V((0,0,.08))
        def torso(key):
            return chest+spine@(b[key]-b['Chest'])
        T['Chest']=(chest,spine)
        T['Head']=(torso('Head'),base@rot(nod+.27*tilt,roll,.18*twist)@T['Head'][1])
        if 'Cape' in T:T['Cape']=(torso('Cape'),base@rot(sweep+.19*abs(tilt)+max(0,-slide.z-.02)*2.04,roll,twist*.44)@T['Cape'][1])
        for suffix,side in [('L',-1),('R',1)]:
            arm,lower,handkey,gear=[k+suffix for k in ('Arm','Forearm','Hand','Gear')]
            shoulder=torso(arm)
            q=base@T[arm][1];fore=base@T[lower][1];grip=base@T[handkey][1]
            if suffix in hand:
                rel,orient,w=hand[suffix]
                center=chest+spine@V((0,0,.413))
                _,_,qa,qb=arm_to(shoulder,center+base@rel,base@V((side*.58,.55,-1)),b,suffix)
                q=q.slerp(qa,w);fore=fore.slerp(qb,w);grip=grip.slerp(base@orient,w)
            elbow=shoulder+q@(b[lower]-b[arm])
            wrist=elbow+fore@(b[handkey]-b[lower])
            # Pull the staff ahead when crouching to keep the lower cap clear.
            if (self.i,suffix) in [(1,'R'),(7,'R'),(3,'L'),(5,'L')]:
                axis=grip@UP
                limit=(wrist.z-.02)/(b[handkey].z-.024)
                if axis.z>limit:
                    direction=(base@FRONT)*sqrt(max(0,1-limit*limit))+UP*limit
                    grip=axis.rotation_difference(direction)@grip
            T[arm]=(shoulder,q)
            T[lower]=(elbow,fore)
            T[handkey]=(wrist,grip)
            if gear in T:T[gear]=(wrist,grip)

def finish(s,events,motions,stage,wide,cam,mode,full):
    import direction
    direction.effects(s,events)
    s.camera=direction.camera(stage,s,events,motions)
    for e in events:print(e['actor'],e['arrival'],e['release'],e['impact'],e['end'])
    s.frame_set(1)
