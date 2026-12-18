"""Verify the packed scene independently of the generator."""
from pathlib import Path
import sys, bpy, math
sys.dont_write_bytecode=True
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
import layout as field
assert bpy.app.background and Path(bpy.data.filepath).resolve()==here.parents[1]/'Unity/Logs/Churchyard/Churchyard.blend'
field.verify()
s=bpy.context.scene
assert s.camera.name=='Crossfire'
packed=[i for i in bpy.data.images if i.source=='FILE']
assert len(packed)>3 and all(i.packed_file for i in packed)
cells=set()
clearance=10
for o in s.objects:
    if o.type!='MESH' or o.name.startswith(('Sedge','Heather','Church path')):continue
    blocker=o.users_collection[0].name.startswith('03')
    if blocker:
        choices=field.cover if o.name.startswith('Gravestone') else field.rocks
        cell=min(choices,key=lambda a:math.dist(field.point(a),o.location.xy))
        assert math.dist(field.point(cell),o.location.xy)<.51
        cells.add(cell)
    for v in o.data.vertices:
        p=o.matrix_world@v.co
        if p.z<.09: continue
        if blocker:
            cx,cy=field.point(cell)
            x,y=abs(p.x-cx),abs(p.y-cy)
            assert max(x,x*.5+y*.8660254)<.78,(o.name,x,y)
        if abs(p.x)<9.3 and abs(p.y)<5.45:
            clearance=min(clearance,min(math.dist(p.xy,field.point(a)) for a in field.free))
assert cells==field.rocks|field.cover and clearance>.64,clearance
actor=s.objects['Rogue • sample move']
for i,a in enumerate(field.route):
    s.frame_set(i*24+1)
    assert math.dist(actor.location.xy,field.point(a))<.001
for f in range(1,97):
    s.frame_set(f)
    assert all(math.dist(actor.location.xy,field.point(a))>1.28 for a in cells)
print('Saved scene OK:',len(packed),'packed textures, five obstacle cells, 96 frames, nearest clearance',clearance)
