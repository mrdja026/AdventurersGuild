"""Cut in on the acting guild member, keeping the tactical view available."""
from mathutils import Vector as V
import bpy


def follow(scene):
    camera = scene.camera
    assert camera.name=='Round camera'
    shots = [
        # Anticipation before the projectile crosses the board.
        (225,249,(.55,-1,.45),(-2.34,1.16,1.01),4.48,(-2.21,1.05,1.17),3.48),
        (378,408,(1,-.31,.44),(-2.1,1.31,1.12),3.56,(-2.36,1.31,.91),4.29),
        # Keep both heal partners in frame across the golden arc.
        (461,529,(1,.19,.82),(-2.28,-.16,1.02),5.45,(-2.24,.22,1.03),5.34),
        (579,628,(-1,-.42,.69),(-2.94,-3.22,.87),4.98,(-2.65,-3.3,.9),4.51),
        (695,727,(1,-.86,.56),(-5.24,-4.08,.89),4.35,(-5.21,-4.11,.79),3.72),
        (759,814,(-.42,-1,.77),(-1.94,-2,.95),5.25,(-1.99,-1.83,.95),4.86),
    ]
    # Retain the original approach and return when cutting inside an existing shot.
    keys = {}
    for a,b,offset,p,w,q,x in shots:
        for f in (a-1,b+1):
            scene.frame_set(f)
            keys[f]=(camera.location.copy(),camera.rotation_euler.copy(),camera.data.ortho_scale)
        d=V(offset).normalized()
        for f,at,span in [(a,p,w),(b,q,x)]:
            keys[f]=V(at)+d*23,(-d).to_track_quat('-Z','Y').to_euler(),span
    for f,(point,rot,width) in keys.items():
        camera.location,camera.rotation_euler,camera.data.ortho_scale = point,rot,width
        camera.keyframe_insert('location',frame=f)
        camera.keyframe_insert('rotation_euler',frame=f)
        camera.data.keyframe_insert('ortho_scale',frame=f)
    for obj in (camera,camera.data):
        for layer in obj.animation_data.action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for fc in bag.fcurves:
                        points=fc.keyframe_points
                        for j,key in enumerate(points[:-1]):
                            key.interpolation='CONSTANT' if points[j+1].co.x-key.co.x<1.5 else 'LINEAR'

    # Cool skylight picks out the edges of dark cloth against the shaded ground.
    data=bpy.data.lights.new('High sky','SUN')
    sky=bpy.data.objects.new('High sky',data)
    camera.users_collection[0].objects.link(sky)
    data.energy=1.42
    data.color=(.58,.76,1)
    data.angle=.48
    sky.rotation_euler=V((-.91,.27,-.54)).to_track_quat('-Z','Y').to_euler()
