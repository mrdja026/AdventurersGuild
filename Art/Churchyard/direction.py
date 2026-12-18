"""Compose the first round with a separate fixed tactical camera."""
from mathutils import Vector as V
from stride import UP
import bpy

def camera(stage,s,events,motions):
    cam=bpy.data.objects.new('Round camera',bpy.data.cameras.new('Round camera'))
    stage.objects.link(cam)
    cam.data.type='ORTHO'
    cam.data.passepartout_alpha=1.
    # Each shot starts on movement and settles on the exchange. Eye lines lead into frame.
    shots=[
        (1,93,(0,-1,1.46),(0,.3,.78),20.9,(.58,-.13,.78),19.65),
        (94,174,(.36,-1,.82),(5.8,.38,.88),10.7,(4.6,.24,.9),8.55),
        (175,224,(-.24,-1,1.08),(-4.54,.88,.8),8.6,(-2.95,1.04,.87),7.35),
        (225,292,(.94,-.35,.86),(-2.3,-1.10,.98),9.3,(-2.1,-1.94,.83),8.68),
        (293,343,(.31,-1,1.04),(6.55,2.24,.75),8.35,(5,1.52,.91),7.25),
        (344,408,(.12,-1,.64),(1.86,1.38,1.13),11.12,(1.05,1.35,.94),10.92),
        (409,460,(.14,-1,1.05),(-4.26,-1.05,.86),9.1,(-3.03,-.52,.91),8.12),
        (461,529,(1,.32,1.05),(-2.34,-.21,.92),6.75,(-2.32,.29,1.04),6.15),
        (530,578,(-.24,-1,1.17),(-3.24,-1,.86),9.4,(-2.36,-2.42,.88),8.2),
        (579,628,(-.97,-.56,.67),(-1.98,-3.29,.84),6.05,(-1.83,-3.35,.88),5.45),
        (629,727,(.08,-1,1.17),(-4.2,-1.29,.85),10.4,(-4.42,-3.26,.88),8.66),
        (728,758,(0,-1,1.24),(-1.81,-2.94,.92),8.46,(-1.71,-2.28,.86),7.6),
        (759,814,(-.53,-1,.84),(-1.85,-2,.98),6.16,(-1.92,-1.84,.94),5.66),
        (815,872,(-.25,-1,.91),(6.11,3.43,.87),9.42,(4.14,3.46,.82),8.12),
        (873,s.frame_end,(0,-1,1.46),(-.25,0,.68),18.85,(0,.35,.8),20.95)]
    assert all(a[1]+1==b[0] for a,b in zip(shots,shots[1:]))
    for start,end,offset,p,w,q,x in shots:
        d=V(offset).normalized()
        for f,at,span in [(start,p,w),(end,q,x)]:
            cam.location=V(at)+d*23
            cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
            cam.data.ortho_scale=span
            cam.keyframe_insert('location',frame=f)
            cam.keyframe_insert('rotation_euler',frame=f)
            cam.data.keyframe_insert('ortho_scale',frame=f)
    for obj in (cam,cam.data):
        for layer in obj.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for j,k in enumerate(curve.keyframe_points):
                            k.interpolation='CONSTANT' if j%2 else 'LINEAR'
    return cam

def effects(s,events):
    import spells, impacts
    col=bpy.data.collections.new('08 | Casts, projectiles and impacts')
    s.collection.children.link(col)
    view=bpy.context.view_layer
    view.active_layer_collection=view.layer_collection.children[col.name]
    people={o['Unit']:o for o in s.objects if 'Unit' in o}
    def anchor(i,key,f,delta=(0,0,0)):
        s.frame_set(f)
        obj=s.objects[people[i].name+' | '+key]
        return obj.matrix_world@V(delta)
    for e in events:
        i,j=e['actor'],e['target']
        a,b=V(e['at']),V(e['aim'])
        release,hit=e['release'],e['impact']
        if e['action']=='Ice lance':
            origin=anchor(i,'GearR',release,(0,0,.189))
            strike=b+V((1.17,.29,.022))
            spells.ice(release,hit,origin,strike)
        elif e['action']=='Heal':
            origin=anchor(i,'GearR',release,(0,0,.81))
            strike=b
            spells.heal(release,hit,origin,b)
        elif e['action']=='Marked shot':
            origin=anchor(i,'GearR',release)
            strike=anchor(j,'Chest',hit,(.14,-.12,.33))
            impacts.shot(release,hit,origin,strike)
            bowstring(s,s.objects[people[i].name+' | GearR'],release,col)
        elif e['action']=='Shield bash' and e['hit']:
            origin=anchor(i,'GearR',hit,(0,-.19,0))
            strike=origin+UP*.025
            impacts.bash(hit,strike,(b-a).normalized())
        else:continue
        e['origin']=list(origin)
        e['strike']=list(strike)
    view.active_layer_collection=view.layer_collection.children[col.name]

def bowstring(s,bow,release,col):
    # Replace the rigid string in the copy with a drawn string following the nock.
    import bmesh
    bow.data=bow.data.copy()
    bm=bmesh.new()
    bm.from_mesh(bow.data)
    linen=bow.data.materials.find('FigLinen')
    remove={v for face in bm.faces if face.material_index==linen for v in face.verts}
    assert remove
    bmesh.ops.delete(bm,geom=list(remove),context='VERTS')
    bm.to_mesh(bow.data)
    bm.free()
    line=bpy.data.curves.new('String','CURVE')
    line.dimensions='3D'
    line.bevel_depth=.007
    line.bevel_resolution=1
    line.materials.append(bpy.data.materials['FigLinen'])
    string=bpy.data.objects.new('Drawstring',line)
    col.objects.link(string)
    string.parent=bow
    sp=line.splines.new('POLY')
    sp.points.add(2)
    sp.points[0].co=(-.21,.44,-.745,1)
    sp.points[2].co=(.21,.44,.745,1)
    arrow=s.objects['Arrow | Broadhead']
    s.frame_set(release)
    nock=bow.matrix_world.inverted()@(arrow.matrix_world@V((0,0,-.77)))
    rest=V((0,.44,0))
    for frame,draw in [(-21,0),(-6,1),(0,1),(1,-.15),(2,.08),(4,0)]:
        sp.points[1].co=(*rest.lerp(nock,draw),1)
        sp.points[1].keyframe_insert('co',frame=frame+release)
