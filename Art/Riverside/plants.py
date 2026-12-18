"""Deterministic riverside vegetation. All meshes are in metres."""
from math import sin, cos, tau, hypot, sqrt
from random import Random
from mathutils import Vector as V
from banks import h, shore, land, track, clamp, make, shader

def build():
    rng=Random(127)
    u=rng.uniform
    mats=[]
    for i,c in enumerate(('444C23','697632','7A872F','A5A049','C0A353','36512A','556D25',
                          'ABBE54','F8EFD6','F6AF25','8861BC','BB98ED','7D4926','AE7341')):
        m,b=shader('Meadow | '+c,c,.61)
        b.inputs['Subsurface Weight'].default_value=.018
        b.inputs['Specular IOR Level'].default_value=.27
        mats.append(m)
    v=[];f=[];ids=[]
    def batch(name):
        make(name,v,f,mats,ids)
        v.clear();f.clear();ids.clear()
    def poly(i,*points):
        n=len(v);v.extend(points);f.append(tuple(range(n,len(v))));ids.append(i)
    up=V((0,0,1))
    def axis(a):return V((cos(a),sin(a),0))
    def blade(base,side,bow,top,i):
        k=len(v)
        v.extend((base-side,base+side,bow+side*.69,bow-side*.69,top))
        f.extend(((k,k+1,k+2,k+3),(k+3,k+2,k+4)));ids.extend((i,i))
    def tuft(p,size,count,reed=False):
        tint=rng.choice((0,1,2,5,6))
        for j in range(count):
            a=u(0,tau)
            d=axis(a)
            side=axis(a+u(.54,2.65))*u(.003,.009)*(1.48 if reed else 1)
            o=p+d*u(.005,.075)
            H=size*u(.6,1.35)
            lean=d*H*u(.08,.57 if reed else .89)
            i=tint if j%3 else rng.choice((0,1,2,3,4,6))
            blade(o,side,o+up*H*.61+lean*.27,o+up*H+lean,i)
    def stem(p,t,w,i):
        for a in (0,1.57):
            side=axis(a)*w
            poly(i,p-side,p+side,t+side*.8,t-side*.8)
    # Dense patches end in individual short blades along compacted soil.
    for far in (False,True):
        for j in range(16000):
            x=u(-6,14 if far else 9);y=u(6.4,13.28) if far else u(-5.15,2.56)
            if far and -2.6<x<5.3 and y>10.35:continue
            d=land(x,y)
            tr=track(x,y)+.093*cos(9*x+11*y)+.078*sin(x*21-y*13)
            if d<.01 or tr<-.15 or hypot(x,y)<1.19:continue
            strength=clamp(.27+tr*1.74)
            if rng.random()>strength:continue
            patch=.58+.24*sin(3*x+sin(9*y))+.16*cos(5*y-2*x)
            size=(.062+patch*.215)*u(.62,1.44)*(.42+.58*strength)
            tuft(V((x,y,h(x,y)-.034)),size,10 if far else 14)
        batch('Far meadow' if far else 'Near meadow')
    for far in (False,True):
        for j in range(116):
            x=u(-8,15)
            if abs(x-4.55)<1.34 or (not far and -1.8<x<1.65):continue
            y=shore(x,far)+u(-.34,.25)
            if track(x,y)<.1 or y<2 and x<3.4:continue
            p=V((x,y,h(x,y)-.065))
            size=u(.32,.81)
            for k in range(6):
                q=p+axis(k)*u(.06,.18)
                q.z=h(q.x,q.y)-.09
                tuft(q,size*u(.69,1.21),16,True)
                if k%2:continue
                t=q+up*size*1.42+axis(k)*.085
                stem(q,t,.006,2)
                stem(t-up*.156,t,.017,12)
                stem(t,t+up*.05,.004,4)
    batch('Cattails | reed beds')
    for j in range(135):
        x=u(-5,13);y=rng.choice((u(-2.7,1.6),u(7.4,10)))
        if track(x,y)<.25 or land(x,y)<.14:continue
        p=V((x,y,h(x,y)-.036))
        for k in range(8):
            a=k*.785+u(-.3,.3)
            d=axis(a)
            side=axis(a+1.57)
            length=u(.23,.56)
            def pt(t):return p+(d*t+up*(1.86*t-1.44*t*t))*length
            for step in range(10):
                t=step/10
                stem(pt(t),pt(t+.1),.002,6)
                if not step:continue
                for sign in (-1,1):
                    o=pt(t)
                    tip=o+(side*sign+d*.46+up*(.64-t))*length*(1-t*.84)*.31
                    blade(o,d*(.014-.009*t),(o+tip)*.5+up*.012,tip,6 if step<7 else 7)
    batch('Brake | unfurling ferns')
    for j in range(134):
        cx=u(-5,12);cy=rng.choice((u(-4.5,1.8),u(7.3,10)))
        purple=j%4==0
        for k in range(rng.randint(4,15)):
            x=cx+u(-.38,.38);y=cy+u(-.33,.33)
            if track(x,y)<.065 or land(x,y)<.16 or hypot(x,y)<1.28:continue
            p=V((x,y,h(x,y)-.032))
            t=p+up*u(.18,.4)+axis(k)*.09
            stem(p,t,.003,5)
            if purple:
                stem(t,t+up*.17,.003,5)
                for l in range(18):
                    q=t+up*(l*.009)
                    d=axis(2.4*l);side=up.cross(d)
                    a=.024-.0007*l
                    poly(10+l%2,q,q+(d-side*.6)*a,q+d*a*1.32+up*.017,q+(d+side*.6)*a)
            else:
                for l in range(9):
                    d=axis(l*tau/9);side=up.cross(d)
                    q=t+d*u(.018,.031)+up*u(.002,.014)
                    poly(8 if j%3 else 9,t,q-side*.008,q+d*.007,q+side*.008)
                poly(9,*(t+axis(l*tau/7)*.009+up*.004 for l in range(7)))
    batch('Yarrow, buttercups and purple loosestrife')
