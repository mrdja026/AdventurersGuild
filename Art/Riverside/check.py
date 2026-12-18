"""Check both saved variants independently of the live Blender session."""
from pathlib import Path
from hashlib import sha256
import bpy
import numpy as np

root=Path(__file__).resolve().parents[2]
source=Path(bpy.data.filepath).resolve()
bellac=source==root/'Unity/Logs/Riverside/Riverside-Bellac.blend'
assert bpy.app.background and (bellac or source==root/'Art/Riverside/Riverside.blend')
for name,expected in [
    ('Miniatures.blend','321857420D92D9455D158C1AD53D6977F8F50F788EB75411ACF47ACF7465D468'),
    ('Mira/Mira.blend','936875A0824C1F61CB8C3E59AE51C3945B684613560CB83004590737064623B6'),
    ('Mira/Mira-Ward.blend','9329EBDD92C4919D3C9957902A4F33FD70B9864BB23293A13D1E0C5844476A18')]:
    assert sha256((root/'Art/Figures'/name).read_bytes()).hexdigest().upper()==expected
s=bpy.context.scene
assert not bpy.data.libraries and not bpy.utils.blend_paths(absolute=True)
assert (s.frame_start,s.frame_end,s.render.fps)==(1,120,24)
assert len(s.objects['Mira | controls'].pose.bones)==55
assert {o.name for o in s.objects if o.type=='CAMERA'}=={'Riverbank','Crossing','Practice','Overlook'}
assert 'Studio | cameras and lights' not in bpy.data.collections
assert s.camera.name==('Crossing' if bellac else 'Riverbank')
packed=[im.name for im in bpy.data.images if im.packed_file]
assert len(packed)==2+int(bellac),packed
assert any(o.name.startswith('Bellac') for o in s.objects)==bellac
if bellac:assert 'Archéomatique' in s['Credits']
for mesh in bpy.data.meshes:
    coords=np.empty(len(mesh.vertices)*3,np.float32)
    mesh.vertices.foreach_get('co',coords)
    assert np.isfinite(coords).all(),mesh.name

def sample(frame):
    s.frame_set(frame)
    surf=s.objects['River | silver current']
    keys=surf.data.shape_keys.key_blocks
    flow=surf.active_material.node_tree.nodes
    ripple=[v for node in flow if node.type=='VECT_MATH' and node.operation=='ADD' for v in node.inputs[1].default_value]
    assert len(ripple)==6
    return np.array([keys[1].value,keys[2].value]+ripple),np.array([b.matrix for b in s.objects['Mira | controls'].pose.bones])
water,pose=sample(1)
other,brace=sample(47)
end,last=sample(121)
assert np.max(abs(water-other))>.5 and np.max(abs(brace-pose))>.1
assert np.allclose(water,end,atol=1e-5) and np.allclose(pose,last,atol=1e-4)
print('PASS',s.name,len(s.objects),'objects',packed,'original hashes, packed assets, geometry and animation')
