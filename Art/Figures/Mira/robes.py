group('Robes | pleated wool and silk')
plum=cloth('Damson | dyed wool','4A2246')
velvet=cloth('Aubergine | velvet','351B32')
indigo=cloth('Midnight blue | kirtle','272134')
lilac=cloth('Heather | cloak','503055')
scarf=cloth('Oxblood | scarf','732E42')
darkhide=paint('Cordovan','482724',.49,0,450,.00036,.46)
# Full skirt beneath the open travelling coat
def skirt(t,u,outer):
    a=t*tau if not outer else (.09+.63*(1-u)**1.41)+t*(tau-2*(.09+.63*(1-u)**1.41))
    z=.172+.865*u
    high=max(0,cos(a))
    rise=(.205*high**5+.03*cos(a*2.5+.7)+.012*sin(a*8))*((1-u)**2)
    z+=rise+(.036 if outer else 0)*(1-u)
    rad,depth=profile([(.0,.281,.22),(.25,.244,.2),(.61,.185,.158),(.82,.18,.131),(.91,.166,.129),(1,.139,.111)],u)
    f=a+.092*sin(3*u+a*2)+.075*cos(a+2*u)
    folds=(.02*sin(f*12)+.009*sin(f*19+1)+.004*cos(f*31)+.002*sin(f*42+u*4)+.007*sin(7*f))*(1-u)**.68
    d=folds+(.014+.009*(1-u) if outer else 0)
    x=(rad+d)*sin(a)+.055*(1-u)**3
    y=-(depth+d)*cos(a)+(.057-.063*max(0,cos(a-.48)))*(1-u)
    f=min(1,max(0,(z-.928)/.073))
    return V(mix((x,y,z),(.14*sin(a),-.109*cos(a),z),f))
for layer in (False,True):
    sk=lambda t,u:skirt(t,u,layer)
    grid('Riding coat' if layer else 'Kirtle',sk,200,58,plum if layer else indigo,not layer,1,.003)
    def sk(t,u):
        p=skirt(t,u,layer)
        return p+V((p.x,p.y,0)).normalized()*.0027
    line('Hem',[sk(t,0) for t in series(320)],.004,thread if layer else darkhide)
    if layer:
        for u in [.016,.046]:
            line('Weighted braid',[sk(t,u) for t in series(400)],.0024,thread)
        line('Hem herringbone',[sk(t,.03+.009*sin(44*tau*t)) for t in series(960)],.00155,gold)
        for side in (0,1):
            line('Bound coat',[sk(side,u) for u in series(120)],.006,darkhide)
            for dx in (.004,.018):
                line('Gilt facing',[sk(abs(side-dx),u) for u in series(110)],.0024,thread)
            line('Laurel braid',[sk(abs(side-.011-.004*sin(17*tau*u)),u) for u in series(500)],.0015,gold)
for side in [-1,1]:
    ball('Wool stocking',(.114*side,.059*side,.455),(.063,.067,.197),indigo)
# Fitted bodice and shoulder wrap
def torso(a,z,pad=0):
    w,h,dy=profile([(.97,.15,.116,0),(1.04,.137,.105,0),(1.073,.134,.105,0),(1.13,.144,.11,0),(1.18,.153,.116,-.001),(1.27,.177,.141,-.008),(1.325,.176,.13,-.008),(1.38,.184,.107,.002),(1.412,.172,.091,.005),(1.452,.075,.071,.017)],z)
    fold=(.0033*sin(16*a+32*z)+.002*sin(130*z+5*sin(a*3)+a*5)+.003*sin(70*z+3*sin(a*3)))*sin((z-.97)*pi/.482)
    return V(((w+pad+fold)*sin(a),dy-(h+pad+fold)*cos(a),z))
grid('Doublet',lambda t,u:torso(t*tau,.976+.474*u),112,68,velvet,True,1,.003)
for side in [-1,1]:
    def front(t,u,extra=0):
        return torso(side*(.047+u**1.56*.676+t*1.58),1.045+.362*u,.005+extra)
    grid('Surcoat',front,54,48,plum,False,1,.004)
    for t in [0,.05,.38,.63]:
        line('Darts',[front(t,u,.002) for u in series(100)],.0026,thread if t<.1 else velvet)
    line('Needlework',[front(.025+.016*sin(64*u),u,.003) for u in series(240)],.0012,gold)
for k in range(5):
    z=1.103+k*.036
    p=torso(0,z,.004)
    ball('Stud',p,(.006,.004,.006),gold)
    ball('Stud | inset',p+V((0,-.0038,0)),.0032,stone)
# Articulated folds in the elbow and tapered sleeve.
for side in [-1,1]:
    shoulder=V((.161*side,.011,1.354))
    elbow=V((-.247,-.015,.995) if side<0 else (.25,-.015,1.01))
    wrist=V((-.343,-.213,1.087) if side<0 else (.323,-.265,1.135))
    axis=(wrist-elbow).normalized()
    path=smooth([shoulder+V((0,0,.048)),shoulder,shoulder.lerp(elbow,.58),elbow,elbow.lerp(wrist,.38),wrist-axis*.029],16)
    def sleeve(t,u,pad=0):
        v=u*(len(path)-1);i=min(int(v),len(path)-2)
        center=path[i].lerp(path[i+1],v-i)
        vec=(path[min(i+3,len(path)-1)]-path[max(0,i-2)]).normalized()
        a=vec.cross(V((1,0,0))).normalized();b=vec.cross(a)
        ang=t*tau
        r,=profile([(0,.046),(.14,.077),(.35,.064),(.49,.068),(.56,.083),(.61,.071),(.69,.066),(.77,.057),(.92,.046),(1,.038)],u)
        pleat=((.006*sin(107*u+3*sin(ang*2+12*u))+.003*sin(161*u+2*sin(ang*4+22*u))+.004*sin(7*ang+5*u))*min(1,max(0,(.81-u)*17)))*(.4+.6*gaussian((u-.61)/.22))
        return center+(a*cos(ang)+b*sin(ang))*(r+pad+pleat)
    grid('Gathered sleeve',sleeve,52,101,plum,True,1,.002)
    grid('Vanbrace',lambda t,u:sleeve(t,.781+.185*u,.006),56,24,darkhide,True,1,.003)
    for u in [.776,.794,.921,.956]:
        line('Cuff trim',[sleeve(t,u,.008) for t in series(115)],.0024,gold)
    for d in (0,pi):
        line('Interlaced cuff',[sleeve(t,.857+.044*cos(d+tau*t*5),.009) for t in series(250)],.0016,thread)
# Cutaway bell cloak flares in the breeze
def cloak(t,u):
    a=(t-.5)*2
    waves=.029*sin(a*6*pi+.55*sin(6*u))+.017*cos(a*13*pi+3*u)
    width,off=profile([(0,.46,.356),(.23,.381,.294),(.6,.269,.229),(.91,.208,.155),(1,.149,.076)],u)
    x=width*sin(1.38*a)+.145*(1-u)**2+.014*sin(3*a+7*u)
    y=off*(1-.72*abs(a)**2)+waves*(1-u*.75)+.032+.075*sin(3*a)*(1-u)
    z=.195+1.229*u+(.067*sin(a*4)+.09*a*a+.028*cos(6*pi*a))*(1-u)**3
    return V((x,y,z))
cape=grid('Travelling cloak',cloak,146,62,lilac,False,1,.004)
for d in (0,.015,.037):
    line('Cloak border',[cloak(t,d) for t in series(280)],.0028,thread if d else darkhide)
    for side in (0,1):
        line('Cloak border',[cloak(abs(side-d*.77),u) for u in series(105)],.0028,thread if d else darkhide)
def mantle(t,u):
    a=t*tau
    w,h=profile([(0,.291,.212),(.41,.273,.177),(.71,.244,.154),(.84,.19,.128),(1,.078,.079)],u)
    pleat=.007*sin(13*a+.8*u)+.003*cos(23*a-u)+.001*sin(44*a-3*u)+.002*sin(28*u+sin(4*a))
    z=1.235+.224*u+(.06*cos(a)+.029*cos(2*a)+.008*sin(7*a))*(1-u)+.018*sin(pi*u)
    return V(((w+pleat)*sin(a),.014-(h+pleat)*cos(a),z))
grid('Shoulder mantle',mantle,180,48,lilac,True,1,.005)
mantle_mesh=mantle
def mantle(t,u):
    v=mantle_mesh(t,u)
    return v+V((sin(t*tau),-cos(t*tau),.85))*.0031
for u in (0,.082,.243):
    line('Mantle braid',[mantle(t,u) for t in series(410)],.004 if not u else .0016,thread)
line('Mantle brocade',[mantle(t,.164+.06*cos(tau*t*42)) for t in series(900)],.00145,gold)
for i in range(42):
    ball('Pearl stitch',mantle(i/42,.16),.0024,thread,12)
def collar(t,u):
    a=t*tau
    h=.017*cos(a)+.011*sin(3*a+4*u)
    r=.123-.034*u+.007*cos(5*a+10*u)+.008*sin(24*u+2*sin(a*3))
    return V((sin(a)*r, .009-cos(a)*(r+.018),1.395+.092*u-h))
grid('Linen cowl',collar,124,48,scarf,True,1,.005)
line('Selvedge',[collar(t,1) for t in series(220)],.0024,thread)
# Guild insignia
p=V((0,-.204,1.349))
ball('Cloak clasp',p,(.044,.012,.044),bronze)
for radius in [.019,.036,.043]:
    line('Clasp rim',[p+V((radius*sin(a*tau),-.011,radius*cos(a*tau))) for a in series(84)],.0022,gold)
ball('Cabochon',p+V((0,-.013,0)),(.015,.009,.019),stone)
for k in range(8):
    a=tau*k/8
    line('Compass rose',[p+V((r*sin(a+da),-.013,r*cos(a+da))) for r,da in [(.02,-.28),(.035,0),(.02,.28)]],.0017,thread)
for sg in [-1,1]:
    for i in range(2):
        line('Chain',[V((sg*.131*t,-.199+.079*t*t,1.347+.037*t-(.04+.018*i)*sin(pi*t))) for t in series(50)],.0019,thread)
