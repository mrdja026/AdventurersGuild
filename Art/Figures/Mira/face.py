group('Portrait | Mira')
skin=paint('Sienna | skin','B67859',.5,0,1300,.00031)
bs=matbs(skin)
bs.inputs['Subsurface Weight'].default_value=.135
bs.inputs['Subsurface Scale'].default_value=.004
bs.inputs['Specular IOR Level'].default_value=.29
skinNode=skin.node_tree.nodes.new('ShaderNodeVertexColor');skinNode.layer_name='Pigment'
skinNode.location=(-360,460)
n=skin.node_tree.nodes;link=skin.node_tree.links.new
noise=next(o for o in n if o.type=='TEX_NOISE' and o.inputs['Scale'].default_value>500)
noise.inputs['Scale'].default_value=790
tint=n.new('ShaderNodeMixRGB');tint.location=(-205,330);tint.blend_type='MULTIPLY';tint.inputs[0].default_value=.38
link(skinNode.outputs[0],tint.inputs[1]);link(noise.outputs[0],tint.inputs[2])
link(tint.outputs[0],bs.inputs[0])
verts,faces=json.loads((here/'portrait.json').read_text())
def gaussian(t):return exp(-t*t)
for v in verts:
    x,y,z=v
    if y<-.045:
        v[2]-=.00115*gaussian((z-1.6)/.0036)*gaussian((abs(x)-.03)/.014)
        v[2]+=.00195*gaussian((abs(x)-.022)/.009)*gaussian((z-1.533)/.013)
        v[1]-=.002*gaussian((abs(x)-.042)/.018)*gaussian((z-1.574)/.019)
face=mesh('Mira | face and throat',verts,faces,skin,2)
col=face.data.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
for i,(x,y,z) in enumerate(verts):
    a=abs(x)
    tone=color('B77F60')
    if y<-.03:
        def glaze(h,t):
            global tone
            tone=mix(tone,color(h),min(1,t))
        glaze('BF6757',gaussian((a-.041)/.026)*gaussian((z-1.567)/.017))
        glaze('784335',gaussian((a-.032)/.019)*gaussian((z-1.599)/.012))
        glaze('84483B',gaussian((a-.03)/.02)*gaussian((z-1.585)/.007)*.4)
        glaze('B5634C',gaussian(a/.014)*gaussian((z-1.564)/.01)*.87)
        glaze('5E2B24',gaussian((a-.008)/.004)*gaussian((z-1.553)/.003))
        if a<.027:
            t=(z-1.533-.0015*gaussian((a-.006)/.005))/(.0115 if z>1.533 else .012)
            glaze('8F3634' if z>1.533 else 'A4443C',max(0,min(1,(1.05-(a/.024)**2-t*t)*4)))
            glaze('41181B',gaussian((z-1.533)/.0019)*gaussian(a/.021))
    col.data[i].color=(*tone,1)
tree=BVHTree.FromPolygons(verts,faces)
def surface(x,z,offset=.0003):
    hit=tree.ray_cast(V((x,-.24,z)),V((0,1,0)))[0]
    return (x,hit.y-offset if hit else -.074,z)
white=paint('Sclera','988F8C',.23)
iris=paint('Iris | moss agate','3C635C',.19,.05,950,.00003,.85)
dark=paint('Limbal ring','17191B',.22)
pupil=paint('Pupil','090506',.12)
brow=paint('Sable','352322',.52)
lash=paint('Kohl','211418',.59)
spark=paint('Catchlight','FFEDDB')
matbs(spark).inputs['Emission Color'].default_value=(1,.84,.66,1)
matbs(spark).inputs['Emission Strength'].default_value=2
for sign in [-1,1]:
    cx=sign*.02955
    ball('Eye',(cx,-.0599,1.5957),(.0164,.0151,.0157),white,56)
    for radius,front,m in [(.00618,-.07435,dark),(.00574,-.07452,iris),(.00318,-.07524,pupil)]:
        def cornea(t,u):
            x=.0038-sign*.00025+radius*u*sin(t*tau)
            z=-.00325+radius*u*cos(t*tau)
            y=-.0599-.0151*sqrt(1-(x/.0164)**2-(z/.0157)**2)-(.00008 if m==dark else .00017 if m==iris else .00026)
            return (cx+x,y,1.5957+z)
        grid('Iris',cornea,52,14,m,True,1)
    ball('Window reflection',(cx+.0022,-.07518,1.5941),.00038,spark)
    def browpt(t,b):
        x=sign*(.012+t*.041)
        z=1.61+.0055*sin(t*2.97)-.0023*t+.0022*sign*sin(pi*t)+b*.003*sqrt(1-t)
        return surface(x,z,.00025)
    hairs=[]
    for j in range(325):
        t=R(0,.935);b=R(-1,1)
        hairs.append([(*browpt(min(1,t+.115*k),b+k*.52),(.9-k*.87)*sqrt(1-t)) for k in series(6)])
    curves('Brows',hairs,.00034,brow,1)
    rim=smooth([(sign*x,y,z) for x,y,z in [(.015,-.077,1.594),(.022,-.077,1.59815),(.03,-.07665,1.5993),(.037,-.0746,1.59915),(.044,-.07,1.596),(.047,-.068,1.5955)]],10)
    line('Lid', [(*v,sin(pi*j/(len(rim)-1))**.6) for j,v in enumerate(rim)],.00066,lash)
    curves('Lashes',[[(*(p+V((sign*.0027*t,-.003*sin(t*1.6),.003*t*t))*1),1-t) for t in series(4)] for p in rim[8:-4]],.00021,lash,1)
freckle=paint('Freckles','8D4735',.59)
marks=[]
for k in range(185):
    x=R(-.055,.055);z=1.572+R(-.007,.007)+.003*sin(x*125)
    p=V(surface(x,z,.0002))
    marks.append([(*p,R(.35,1)),(*(p+V((.00025,.0001,.0002))),R(.25,.9))])
curves('Freckles',marks,.00044,freckle,1)
# Silvered, loosely waved locks with individually tapered fibres
group('Hair | silver and ash')
hair=[paint('Ash '+str(i),h,.43,.14) for i,h in enumerate(['514847','70645F','897C71','B6A699','D5C7B5','EFE3CE'])]
for m in hair:matbs(m).inputs['Sheen Weight'].default_value=.23
wisps=[[] for m in hair]
def lock(nodes,width,amount=46,shade=1):
    path=smooth(nodes,6)
    def tuft(t):
        return width*(.86+.23*sin(pi*t))*min(1,(1-t)**.78*3.6)
    normal=[];cross=[]
    for j,p in enumerate(path):
        tangent=(path[min(j+1,len(path)-1)]-path[max(0,j-1)]).normalized()
        side=tangent.cross(V((0,-1,.2))).normalized() if not normal else (normal[-1]-tangent*normal[-1].dot(tangent)).normalized()
        normal.append(side);cross.append(tangent.cross(side))
    line('Lock',[(*p,tuft(k/(len(path)-1))/width) for k,p in enumerate(path)],width*.89,hair[shade],4)
    for j in range(amount):
        a=R(0,tau);offset=R(.87,1.13) if j%8 else R(1.2,1.68)
        length=R(.81,1);strand=[]
        for i,p in enumerate(path):
            t=i/(len(path)-1)
            if t>length:break
            theta=a+.53*sin(6*t+a*.17)+.052*sin(19*t+2*a)
            q=p+(normal[i]*sin(theta)+cross[i]*cos(theta))*tuft(t)*offset
            strand.append((*q,min(1,(length-t)*9)*(.92 if j%8 else .42)))
        wisps[min(5,shade+random.choice([-1,0,0,1,1,2,2,3]))].append(strand)
for k in range(25):
    a=(k/24-.5)*3.4
    x=.078*sin(a);y=.012+.09*cos(a)
    lock([(x*.62,y*.56,1.673),(x,y,1.598),(x*1.05,y+.018,1.514),(x*1.31+.031,y+.096,1.42),(x*1.42+.082,y+.166,1.328),(x*1.36+.092,y+.175,R(1.181,1.31))],.024,92,random.choice([0,1,1,2]))
for sg in [-1,1]:
    def wave(points,w,shade=2):
        lock([(sg*x,y,z) for x,y,z in points],w,155,shade)
    wave([(.007,-.068,1.687),(.044,-.081,1.643),(.075,-.047,1.61),(.08,-.017,1.545),(.096,-.024,1.47),(.126,-.097,1.456),(.108,-.146,1.431),(.092,-.164,1.419+sg*.008)],.019,1)
    wave([(.024,-.058,1.676),(.047,-.066,1.642),(.071,-.039,1.601),(.084,-.059,1.531),(.068,-.067,1.479),(.09,-.148,1.455),(.105,-.184,1.407+sg*.023)],.012,2)
    wave([(.028,-.077,1.669),(.043,-.08,1.629),(.058,-.057,1.596),(.062,-.059,1.56),(.076,-.079,1.511),(.058,-.097,1.48+sg*.016)],.0036,2)
    wave([(.014,-.072,1.684),(.035,-.087,1.655),(.055,-.061,1.625),(.078,-.042,1.603),(.085,-.016,1.522),(.105,-.106,1.467),(.099,-.158,1.416)],.008,3)
wave([(-.035,-.062,1.678),(-.015,-.085,1.654),(.03,-.091,1.638),(.06,-.064,1.619),(.084,-.034,1.589),(.081,-.052,1.555)],.009,2)
for m,paths in zip(hair,wisps):
    if paths:curves('Loose strands',paths,.0002,m,1)
