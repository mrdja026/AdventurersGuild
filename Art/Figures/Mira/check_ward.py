"""Check the reopened ward scene without writing a scene or changing a player."""
from pathlib import Path
from hashlib import sha256
from math import isfinite
from mathutils import Vector
import bpy

base = Path(__file__).resolve().parent
assert bpy.app.background and Path(bpy.data.filepath).resolve() == base/'Mira-Ward.blend'
for path, original in [
    (base.parent/'Miniatures.blend', '321857420D92D9455D158C1AD53D6977F8F50F788EB75411ACF47ACF7465D468'),
    (base/'Mira.blend', '936875A0824C1F61CB8C3E59AE51C3945B684613560CB83004590737064623B6'),
]:
    assert sha256(path.read_bytes()).hexdigest().upper() == original, path

scene = bpy.context.scene
assert (scene.frame_start, scene.frame_end, scene.render.fps) == (1,120,24)
assert not bpy.data.libraries and not bpy.utils.blend_paths(absolute=True)
rig = scene.objects['Mira | controls']
bones = rig.pose.bones
assert len(bones)==55
assert all(len([o for o in scene.objects if o.name.startswith(prefix)])==1 for prefix in ('05 |', '06 |'))

def drift(a,b):
    return max(abs(x-y) for p,q in zip(a,b) for x,y in zip(p,q))

def snapshot():
    return {**{o.name:o.matrix_world.copy() for o in scene.objects},
            **{'joint '+b.name:b.matrix.copy() for b in bones}}

def lowest(obj):
    deform = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    return min((deform.matrix_world @ Vector(p)).z for p in deform.bound_box)

for o in scene.objects:
    if o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers):
        assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in o.data.vertices),o.name

peak = {'grip':0, 'staff':0, 'feet':0, 'loop':0}
hem = 10
heights = []
for f in range(1,122):
    scene.frame_set(f)
    assert all(isfinite(v) for b in bones for row in b.matrix for v in row)
    anchor = bones['staff'].head
    heights.append(anchor.z)
    closed = scene.objects['Glove • closed palm']
    handle = scene.objects['Staff • heartwood']
    grip = closed.matrix_world.inverted() @ handle.matrix_world
    if f==1:
        first = snapshot()
        grip0 = grip.copy()
    peak['grip'] = max(peak['grip'], drift(grip,grip0))
    peak['feet'] = max(peak['feet'],drift(first['Road boot'],scene.objects['Road boot'].matrix_world))
    if f==30:
        braced = snapshot()
    if 30<=f<=93:
        peak['staff'] = max(peak['staff'],(anchor-Vector((-.428,-.308,0))).length)
        peak['feet'] = max(peak['feet'],drift(braced['Road boot.001'],scene.objects['Road boot.001'].matrix_world))
    if f==121:
        last = snapshot()
        peak['loop'] = max(drift(first[key],last[key]) for key in first)
    hem = min(hem,*(lowest(scene.objects[name]) for name in ['Kirtle','Riding coat','Travelling cloak']))

print('Maximum transform errors',peak,'minimum hem',hem,'staff lift',max(heights))
assert max(peak.values())<.0001 and hem>0
assert min(heights)>-.0001 and max(heights)>.17
print('Pass: originals, libraries, weights, poses, staff contact, boots, hems and loop.')
