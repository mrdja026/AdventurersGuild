"""Regenerate the three original guild buildings with Blender --background --factory-startup --python build.py."""
from pathlib import Path
from math import sin, cos, pi, sqrt
from random import Random
import json
import bpy
from mathutils import Vector as V

base = Path(__file__).resolve().parent
out = base.parents[1] / 'Unity/Assets/Guild/Resources/Courtyard'
assert bpy.app.background and not bpy.data.filepath and (base.parents[1]/'Game_Decisions.json').exists()
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
rng = Random(71)
palette = dict(
    Oak='69412f', Endgrain='d29b60', Walnut='49312b', Pine='956039', Cedar='79513b',
    Iron='302933', Gold='e5ac4d', Light='ffcf75', Linen='e5c89c', Sea='15646c',
    Stone='847a70', Flint='736b66', Chalk='aa9a84', Sand='918375', Lime='d8be94',
    Tile1='973e26', Tile2='b5512c', Tile3='ac4729', Tile4='ce6836',
    Leaf1='285d59', Leaf2='417775', Leaf3='356862', Leaf4='51887a',
    Shake1='654435', Shake2='84583e', Shake3='74503c', Shake4='a37249')
colors = {'Yard'+k:list(bytes.fromhex(v)) for k,v in palette.items()}
(base/'palette.json').write_text(json.dumps(colors, indent=2)+'\n')
materials = {}
for key,rgb in colors.items():
    mat = bpy.data.materials.new(key)
    mat.use_nodes = True
    mat.diffuse_color = [((v/255+.055)/1.055)**2.4 for v in rgb]+[1]
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = mat.diffuse_color
    shader.inputs['Roughness'].default_value = .8
    materials[key[4:]] = mat

verts, faces, slots = [], [], []

def loft(bottom, top, color):
    """Two convex rings, wound counterclockwise as seen from the second end."""
    start = len(verts)
    n = len(bottom)
    verts.extend(bottom)
    verts.extend(top)
    faces.extend([tuple(reversed(range(start,start+n))), tuple(range(start+n,start+2*n))])
    for i in range(n):
        a,b = start+i,start+(i+1)%n
        faces.append((a,b,b+n,a+n))
    slots.extend([color]*(n+2))

def plank(p, u, v, h, color):
    u,v,h = V(u)*.5,V(v)*.5,V(h)*.5
    if u.cross(v).dot(h)<0: h = -h
    ring = [V(p)+x*u+y*v for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    loft([a-h for a in ring],[a+h for a in ring],color)

def box(x,y,z,w,d,h,m):
    plank((x,y,z),(w,0,0),(0,d,0),(0,0,h),m)

def beam(a,b,w,m):
    delta = V(b)-V(a)
    u = delta.cross(V((0,1,0)) if abs(delta.normalized().y)<.98 else V((1,0,0))).normalized()
    plank((V(a)+V(b))*.5, u*w, delta.cross(u).normalized()*w,delta,m)

def pole(a,b,r,m,r2=None,n=10):
    axis = (V(b)-V(a)).normalized()
    u = axis.orthogonal().normalized()
    v = axis.cross(u)
    rim = [u*cos(2*pi*i/n)+v*sin(2*pi*i/n) for i in range(n)]
    loft([V(a)+p*r for p in rim],[V(b)+p*(r if r2 is None else r2) for p in rim],m)

def stone(x,y,z,w,d,h):
    c = min(.045,w*.2,d*.2)
    ring = [(x+a,y+b) for a,b in [(-w/2+c,-d/2),(w/2-c,-d/2),(w/2,-d/2+c),
            (w/2,d/2-c),(w/2-c,d/2),(-w/2+c,d/2),(-w/2,d/2-c),(-w/2,-d/2+c)]]
    loft([(a,b,z-h/2) for a,b in ring],[(a,b,z+h/2) for a,b in ring],
         rng.choice(['Stone','Flint','Chalk','Sand','Sand']))

def roof(cx,cy,width,depth,eave,rise,style):
    # Each course overlaps the next, with a narrow shadow line under each butt.
    span = sqrt((depth/2)**2+rise**2)
    courses = round(span/.34)
    dz = span/courses
    tile = width/round(width/.31)
    for sign in (-1,1):
        u = V((1,0,0))
        down = V((0,sign*depth/2,-rise)).normalized()
        normal = V((0,sign*rise,depth/2)).normalized()
        p = V((cx,cy,eave+rise))
        plank(p+down*(span/2)-normal*.07,u*width,down*span,normal*.16,'Walnut')
        for i in range(courses):
            left = -width/2
            while left < width/2-.001:
                right = min(width/2,left+(tile/2 if i%2 and left==-width/2 else tile))
                at = p+u*((left+right)/2)+down*((i+.5)*dz)+normal*.055
                length = dz+rng.uniform(.025,.08)
                plank(at, u*(right-left-.009), down*length+normal*.044,
                      normal*.063, style+rng.choice('112223334'))
                left=right
        for s in (-1,1):
            tip = p+u*(s*width/2)
            beam(tip-down*.08,tip+down*(span+.10),.19,'Oak')
            beam(tip+normal*.10,tip+down*(span+.14)+normal*.10,.07,'Pine')
        box(cx,cy+sign*depth/2,eave-.08,width+.14,.16,.19,'Oak')
        for j in range(int(width/.56)):
            a = p+u*((j+.5)*width/int(width/.56)-width/2)-normal*.19
            beam(a+down*(span-.68),a+down*(span+.12),.116,'Pine')
    pole((cx-width/2-.16,cy,eave+rise+.06),(cx+width/2+.16,cy,eave+rise+.06),.145,style+'2')
    for s in (-1,1):
        x=cx+s*(width/2+.07)
        pole((x,cy,eave+rise-.1),(x,cy,eave+rise+.36),.11,'Oak',.052)
        pole((x,cy,eave+rise+.32),(x,cy,eave+rise+.43),.073,'Gold',.014)

def window(x,y,z,side=False):
    # Amber leaded panes, shutters, deep sill.
    def panel(a,b,c,w,d,h,m):
        if side: box(x-b,y+a,z+c,d,w,h,m)
        else: box(x+a,y+b,z+c,w,d,h,m)
    panel(0,0,0,.88,.17,1.18,'Walnut')
    panel(0,-.094,0,.68,.04,.99,'Light')
    panel(0,-.13,0,.063,.04,1.06,'Oak')
    for s in (-1,1):
        panel(0,-.13,.17*s,.74,.04,.055,'Oak')
        panel(s*.56,-.036,0,.245,.093,1.05,'Sea')
        for k in (-1,1):
            panel(s*.56,-.093,k*.39,.25,.04,.055,'Oak')
    panel(0,-.118,-.59,1.08,.23,.094,'Pine')

def door(x,y,width):
    w = width/2
    box(x,y,1.12,width+.32,.23,2.12,'Walnut')
    pole((x,y,1.96),(x,y-.13,1.96),w+.16,'Walnut',n=20)
    for j in range(10):
        dx=(j-4.5)*width/10
        z=1.96+sqrt(w*w-dx*dx)
        box(x+dx,y-.115,(z+.16)/2,width/10-.012,.092,z-.16,rng.choice(['Oak','Cedar','Pine']))
    for s in (-1,1):
        box(x+s*.48*w,y-.181,1.79,.94*w,.05,.085,'Iron')
        box(x+s*.48*w,y-.181,.57,.94*w,.05,.085,'Iron')
        pole((x+s*.115,y-.18,1.19),(x+s*.115,y-.26,1.19),.068,'Gold')
        for j in range(6):
            stone(x+s*(w+.12),y-.069,.18+j*.324,.28,.32,.31)
        pole((x+s*(w+.31),y-.29,1.52),(x+s*(w+.31),y-.29,1.84),.1,'Light',.125,6)
        pole((x+s*(w+.31),y-.29,1.84),(x+s*(w+.31),y-.29,2.01),.174,'Iron',.03,6)
        beam((x+s*(w+.31),y-.32,1.55),(x+s*(w+.31),y,1.4),.093,'Iron')
    for j in range(11):
        a=(j+.5)*pi/11
        mid=V((x,y-.11,1.96))+V((cos(a),0,sin(a)))*(w+.115)
        plank(mid,V((-sin(a),0,cos(a)))*(w+.10)*.275,(0,.33,0),
              V((cos(a),0,sin(a)))*.26,'Chalk' if j%2 else 'Sand')
    box(x,y-.32,.08,width+.6,.81,.16,'Stone')
    box(x,y-.19,.192,width+.36,.52,.11,'Chalk')

def banner(x,y,top):
    box(x,y,top,1.02,.098,.086,'Gold')
    points=[(-.376,0),(-.376,-1.26),(0,-1.58),(.376,-1.26),(.376,0)]
    loft([(x+a,y+.02,top+b) for a,b in points],[(x+a,y-.05,top+b) for a,b in points],'Sea')
    for s in (-1,1):
        box(x+s*.315,y-.065,top-.63,.038,.025,1.24,'Gold')
        beam((x+s*.315,y-.065,top-1.24),(x,y-.065,top-1.49),.04,'Gold')
        beam((x+s*.20,y-.078,top-.44),(x-s*.20,y-.078,top-.96),.064,'Light')
    pole((x,y-.084,top-.71),(x,y-.129,top-.71),.137,'Gold',n=6)

def house(w,d,e,r,clinic=False):
    half=w/2
    front=-d/2
    style='Leaf' if clinic else 'Tile'
    box(0,0,e/2+.09,w,d,e+.18,'Linen')
    box(0,0,.385,w+.13,d+.13,.76,'Flint')
    for j in range(3):
        for s in (-1,1):
            for i in range(round(w/.52)):
                size=w/round(w/.52)
                stone(-half+size*(i+.5),s*front,.132+j*.25,size-.008,.31+rng.uniform(0,.07),.24)
            for i in range(round(d/.52)):
                size=d/round(d/.52)
                stone(s*half,-d/2+size*(i+.5),.132+j*.25,.30+rng.uniform(0,.06),size-.008,.24)
    for z in (.83,e-.26,e+.11):
        box(0,0,z,w+.24,d+.24,.165,'Oak')
    for s in (-1,1):
        for pos in [-half,-half*.5,0,half*.5,half]:
            box(pos,front*s,e/2+.32,.16,.21,e-.42,'Oak')
        for pos in (front*.49,0,-front*.49):
            box(half*s,pos,e/2+.32,.21,.16,e-.42,'Oak')
        # Infill, king post and wind braces in the exposed gable.
        tri=[(front,e-.1),(-front,e-.1),(0,e+r)]
        loft([(-half,a,b) for a,b in tri],[(half,a,b) for a,b in tri],'Lime')
        x=s*half
        box(x,0,e+r/2,.19,.19,r,'Oak')
        for k in (-1,1):
            beam((x,k*d*.35,e+.08),(x,0,e+r*.63),.134,'Oak')
            box(x,k*.25*d,e+r*.225,.14,.14,.45*r,'Oak')
            window(x,k*d*.25,1.71,True)
        box(x,0,e+r*.43,.16,d*.59,.13,'Oak')
        for edge in (-half,half):
            beam((edge,s*front,e-.91),(edge*.81,s*front,e-.26),.137,'Cedar')
    roof(0,0,w+.76,d+.93,e,r,style)
    # Dressed chimney and flue.
    x=half*.69
    box(x,.64,e+r-.3,.65,.65,2.25,'Flint')
    for j in range(6):
        stone(x,.64,e+r-.62+j*.26,.72,.7,.25)
    box(x,.64,e+r+.88,.84,.84,.14,'Chalk')
    box(x,.64,e+r+.96,.5,.5,.045,'Iron')
    for k in (-1,1):
        window(k*half*.60, -front, 1.72)
    if clinic:
        door(-.56,front,1.10)
        window(1.25,front,1.73)
        # Apothécary's suspended gold-rimmed roundel with a glass flask.
        beam((1.3,front,2.76),(1.3,front-.96,2.76),.09,'Oak')
        pole((1.3,front-.815,2.25),(1.3,front-.94,2.25),.43,'Gold',n=12)
        pole((1.3,front-.941,2.25),(1.3,front-.96,2.25),.368,'Sea',n=12)
        pole((1.3,front-.963,2.184),(1.3,front-.98,2.184),.184,'Light',n=10)
        box(1.3,front-.974,2.39,.13,.028,.176,'Light')
        box(1.3,front-.974,2.49,.19,.032,.048,'Gold')
    else:
        for x in (1,3):
            window(x,front,1.78)
        for x in (0,2):
            banner(x,front-.22,2.93)
        tower(-1.62,front)

def tower(x,f):
    # Square projecting gatehouse, flared slate spire and gilded weather vane.
    y=f+.48
    box(x,y,2.23,2.58,2.18,4.46,'Lime')
    for a in (-1,1):
        for b in (-1,1):
            box(x+a*1.23,y+b*1.05,2.26,.194,.18,4.48,'Walnut')
    for z in (3.08,4.24,4.5):
        box(x,y,z,2.81,2.42,.147,'Oak')
    door(x,y-1.09,1.61)
    banner(x,y-1.31,4.34)
    for s in (-1,1):
        box(x+s*.805,y-1.104,3.66,.436,.13,.90,'Walnut')
        box(x+s*.805,y-1.173,3.66,.27,.045,.69,'Light')
        box(x+s*.805,y-1.204,3.66,.30,.031,.06,'Oak')
    for i in range(7):
        def level(j,gap):
            w = 1.664*(1-j/7)**1.16+.078+gap
            return [(x+a*w,y+b*w*.91,4.5+j*.259) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
        loft(level(i,.036),level(i+1,-.034),'Leaf'+str(1+i%3))
    for a in (-1,1):
        for b in (-1,1):
            beam((x+a*1.68,y+b*1.53,4.51),(x+a*.65,y+b*.59,5.53),.083,'Oak')
            beam((x+a*.65,y+b*.59,5.53),(x,y,6.34),.072,'Oak')
    pole((x,y,6.21),(x,y,6.97),.055,'Gold',.027)
    pole((x,y,6.28),(x,y,6.49),.154,'Gold',.024,8)
    pennant=[(0,6.56),(1,6.63),(.4,6.85),(0,6.91)]
    loft([(x+a,y,b) for a,b in pennant],[(x+a,y-.035,b) for a,b in pennant],'Sea')

def shed():
    roof(0,0,5.63,3.65,2.42,1.20,'Shake')
    for s in (-1,1):
        for x in (-2.36,0,2.36):
            stone(x,s*1.34,.18,.45,.43,.36)
            box(x,s*1.34,1.43,.218,.22,2.36,'Oak')
            for k in (-1,1):
                if abs(x+k*.62)<2.48:
                    beam((x,s*1.34,1.78),(x+k*.62,s*1.34,2.41),.14,'Pine')
        box(0,s*1.34,2.46,5.34,.19,.23,'Oak')
        box(s*2.36,0,2.46,.20,3.25,.2,'Oak')
        box(s*2.36,0,2.91,.18,.17,1.03,'Oak')
    for i in range(13):
        box(0,1.35,.12+.167*i,4.87,.1,.148,rng.choice(['Oak','Cedar','Pine']))
    for j in range(5):
        for i in range(6-j):
            x=-1.983+(i+j/2)*.342
            z=.174+j*.302
            y=-1.31+rng.uniform(-.15,.11)
            pole((x,y,z),(x,1.18,z),.17,rng.choice(['Oak','Cedar','Walnut']))
            pole((x,y,z),(x,y-.022,z),.148,'Endgrain')
            pole((x,y-.023,z),(x,y-.029,z),.056,'Pine')
    for j in range(7):
        for i in range(2):
            box(1.17,i*.57+.17,.084+.149*j,2.063,.525,.134,rng.choice(['Oak','Cedar','Pine']))
    pole((1.25,-.94,0),(1.25,-.94,.70),.40,'Oak',.33,12)
    pole((1.25,-.94,.699),(1.25,-.94,.721),.30,'Endgrain',n=12)

def export(name,offset):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate()
    keys=sorted(set(slots))
    for k in keys:
        mesh.materials.append(materials[k])
    for face,m in zip(mesh.polygons,slots):
        face.material_index=keys.index(m)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.context.view_layer.update()
    print(name,tuple(obj.dimensions),len(mesh.loop_triangles),keys)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True,bake_anim=False, use_metadata=False)
    obj.select_set(False)
    obj.location.x=offset
    verts.clear()
    faces.clear()
    slots.clear()

house(8,4.68,3.13,2.34)
export('Hall',0)
house(5,3.74,2.89,1.77,True)
export('Clinic',8)
shed()
export('Timber',-8)
bpy.ops.wm.save_as_mainfile(filepath=str(base/'RiverBuildings.blend'),compress=True)
