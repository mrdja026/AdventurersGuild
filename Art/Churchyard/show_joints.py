"""Draw a camera-aligned joint pass from the saved armatures for the rig reel."""
import bpy
from bpy_extras.object_utils import world_to_camera_view
from pathlib import Path
from math import cos, sin, tau

out = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Cast'
assert bpy.app.background and Path(bpy.data.filepath).resolve() == out/'Party.blend'
s = bpy.context.scene
width, height = s.render.resolution_x, s.render.resolution_y
lines = [f"""[Script Info]
ScriptType: v4.00+
PlayResX: {width}
PlayResY: {height}
ScaledBorderAndShadow: yes
[V4+ Styles]
Format: Name,Fontname,Fontsize,PrimaryColour,SecondaryColour,OutlineColour,BackColour,Bold,Italic,Underline,StrikeOut,ScaleX,ScaleY,Spacing,Angle,BorderStyle,Outline,Shadow,Alignment,MarginL,MarginR,MarginV,Encoding
Style: Joint,Arial,20,&H00FFFFFF,&H00FFFFFF,&H00160F08,&H00000000,0,0,0,0,100,100,0,0,1,1.5,0,7,0,0,0,1
[Events]
Format: Layer,Start,End,Style,Name,MarginL,MarginR,MarginV,Effect,Text"""]


def time(f):
    # Floor the boundaries so a subtitle appears on its own frame at 24 fps.
    return f'0:00:0{f//24}.{f%24*100//24:02d}'


def polygon(points, bgr, layer):
    path = 'm %d %d l ' % points[0] + ' '.join('%d %d'%p for p in points[1:])
    lines.append(rf'Dialogue: {layer},{time(f-1)},{time(f)},Joint,,0,0,0,,'
                 rf'{{\an7\pos(0,0)\1c&H{bgr}&\p1}}{path}')


def segment(a, b, size, color):
    x,y = a
    dx,dy = b[0]-x,b[1]-y
    length = (dx*dx+dy*dy)**.5
    if length<3:
        return
    u,v = -dy*size/length,dx*size/length
    polygon([a,(x+.28*dx+u,y+.28*dy+v),b,(x+.28*dx-u,y+.28*dy-v)],color,1)


def project(p):
    q = world_to_camera_view(s,s.camera,rig.matrix_world @ p)
    return round(q.x*width),round((1-q.y)*height)


for f in range(1,121):
    s.frame_set(f)
    for rig in (o for o in s.objects if o.type=='ARMATURE'):
        bones = rig.pose.bones
        dots = set()
        for b in bones:
            part = b.name.split('.')[0]
            if part not in ('hips','chest','head','upper','fore','hand','thigh','shin','boot'):
                continue
            a,c = project(b.head),project(b.tail)
            color = 'DAF39A' if b.name.endswith('.L') else '79BCFF' if b.name.endswith('.R') else 'E1F4FF'
            segment(a,c,6,color)
            dots.update([a,c])
            if part in ('upper','thigh'):
                base = bones['hips'].head if part=='thigh' else bones['chest'].head.lerp(bones['chest'].tail,.8)
                segment(project(base),a,3,'C8D3E1')
        for x,y in sorted(dots):
            polygon([(x+5*cos(tau*k/12),y+5*sin(tau*k/12)) for k in range(12)],'F4FBFF',2)

(out/'Joints.ass').write_text('\n'.join(lines)+'\n',encoding='utf8')
