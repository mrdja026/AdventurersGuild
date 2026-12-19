"""Export the G121 shared Blender clips as private, deterministic Unity samples."""
from pathlib import Path
import math
import struct

import bpy
from mathutils import Matrix

yard = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
assert bpy.app.background and Path(bpy.data.filepath).resolve()==yard/'Retarget/Motion.blend'
dest = yard/'Runtime/Actions.bin'
axes = Matrix(((-1,0,0),(0,0,1),(0,-1,0)))
clips = [('Walk',1,67),('Run',68,101),('Strike',102,141),
         ('Block',142,176),('Cast',177,224)]
common = ['pelvis','chest','head']+[part+'_'+side for side in 'lr'
          for part in ('upperarm','lowerarm','hand','thigh','calf','foot')]
assert len(common)==15

def mapping(name):
    if name=='Wizard':
        result = {'pelvis':'Hips','chest':'UpperChest','head':'Head'}
        for side,prefix in [('l','Left'),('r','Right')]:
            for key,part in [('upperarm','UpperArm'),('lowerarm','LowerArm'),('hand','Hand'),
                             ('thigh','UpperLeg'),('calf','LowerLeg'),('foot','Foot')]:
                result[key+'_'+side] = prefix+part
        return result
    return {name:('spine_04' if rig_name=='Rogue' else 'spine_03') if name=='chest' else name
            for name in common}

def write(stream,values):
    assert all(math.isfinite(v) for v in values)
    stream.write(struct.pack('<'+'f'*len(values),*values))

scene = bpy.context.scene
with dest.open('wb') as stream:
    stream.write(b'GMOTION1')
    for rig_name in ('Viking','Rogue','Wizard'):
        rig = scene.objects[rig_name+' | motion']
        names = mapping(rig_name)
        assert list(names)==common
        assert len(set(names.values()))==15 and all(n in rig.data.bones for n in names.values())
        for label,start,end in clips:
            track, = [t for t in rig.animation_data.nla_tracks if t.name=='Shared movements']
            strip = track.strips[label]
            assert (strip.frame_start,strip.frame_end)==(start,end)
            stream.write(struct.pack('<I',end-start+1))
            last = [None]*15
            for f in range(start,end+1):
                scene.frame_set(f)
                quats = []
                for i,key in enumerate(common):
                    pose = rig.pose.bones[names[key]]
                    deformation = pose.matrix.to_3x3() @ pose.bone.matrix_local.to_3x3().inverted()
                    q = (axes @ deformation @ axes.transposed()).to_quaternion().normalized()
                    if last[i] is not None and q.dot(last[i])<0:
                        q.negate()
                    last[i] = q
                    assert abs(q.magnitude-1)<1e-5
                    quats.extend((q.x,q.y,q.z,q.w))
                pelvis = rig.pose.bones[names['pelvis']]
                offset = axes @ ((pelvis.head-pelvis.bone.head_local)*rig.scale.x)
                # Routes already move the actor in Unity. Preserve only the
                # vertical ground adjustment from the Blender study.
                write(stream,(0,offset.y,0))
                write(stream,quats)
            print(rig_name,label,end-start+1,flush=True)
    stream.write(b'END')
print('Saved',dest,flush=True)
