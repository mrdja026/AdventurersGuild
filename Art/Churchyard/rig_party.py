"""G115. Run in background Blender on the private G114 Company.blend."""
from pathlib import Path
from math import radians
from mathutils import Euler, Matrix, Vector
import bpy
import numpy as np
import sys

here = Path(__file__).resolve().parent
root = here.parents[1]
out = root/'Unity/Logs/Churchyard/Cast'
assert bpy.app.background and Path(bpy.data.filepath).resolve() == out/'Company.blend'
sys.dont_write_bytecode = True
sys.path.insert(0, str(here))
scene = bpy.context.scene
assert scene.name == 'Guild | Realistic cast'
args = sys.argv[sys.argv.index('--')+1:]
target = out/('Party.blend' if 'final' in args else 'Fit.blend')
if target.exists() and 'final' in args:
    raise FileExistsError(target)


def configure(rig):
    rig.show_in_front = True
    rig.data.display_type = 'OCTAHEDRAL'
    groups = {}
    for b in rig.data.bones:
        if b.name.startswith(('upper.', 'fore.', 'hand.', 'clavicle', 'shoulder')):
            group, color = 'Arms', 'THEME04'
        elif b.name.startswith(('thigh.', 'shin.', 'boot.')):
            group, color = 'Legs', 'THEME03'
        elif b.name in ('root', 'hips', 'chest', 'head', 'spine', 'neck'):
            group, color = 'Body', 'THEME09'
        elif b.name.startswith(('index.', 'middle.', 'ring.', 'pinky.', 'thumb.')):
            group, color = 'Fingers', 'THEME04'
        else:
            group, color = 'Equipment and cloth', 'THEME02'
        if group not in groups:
            groups[group] = rig.data.collections.new(group)
        groups[group].assign(b)
        b.color.palette = color
    rig.data.show_names = False


class Skin:
    def __init__(self, obj, action):
        self.obj = obj
        self.action = action
        self.p = np.empty((len(obj.data.vertices), 3), dtype=np.float32)
        self.e = np.empty((len(obj.data.edges), 2), dtype=np.int32)
        obj.data.vertices.foreach_get('co', self.p.ravel())
        obj.data.edges.foreach_get('vertices', self.e.ravel())
        self.joints = {}
        self.previous = {}

    def bone(self, name, head, tail, parent=None):
        assert name not in self.joints and (not parent or parent in self.joints)
        self.joints[name] = (head, tail, parent)

    def bind(self, weights):
        obj = self.obj
        data = bpy.data.armatures.new(obj.name+' | skeleton')
        rig = bpy.data.objects.new(obj.name+' | controls', data)
        self.rig = rig
        company = bpy.data.collections.new(obj.name+' | '+self.action)
        scene.collection.children.link(company)
        company.objects.link(rig)
        for c in list(obj.users_collection):
            c.objects.unlink(obj)
        company.objects.link(obj)
        rig.matrix_world = obj.matrix_world.copy()
        obj.parent = rig
        obj.matrix_parent_inverse = Matrix.Identity(4)
        obj.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.objects.active = rig
        rig.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        for name, (a, b, parent) in self.joints.items():
            bone = data.edit_bones.new(name)
            bone.head, bone.tail = a, b
            if parent:
                bone.parent = data.edit_bones[parent]
            bone.use_deform = name in weights
        bpy.ops.object.mode_set(mode='OBJECT')
        assert set(data.bones.keys()) == self.joints.keys()
        assert weights.keys() <= self.joints.keys()
        self.basis = {b.name:b.matrix_local.to_quaternion() for b in data.bones}
        configure(rig)
        # Store four influences at most. Quantize to exact fractions, allocating
        # any rounding remainder to the strongest influence on that vertex.
        names = list(weights)
        raw = np.stack([np.broadcast_to(weights[n], len(self.p)) for n in names], axis=1).astype('f')
        assert np.isfinite(raw).all() and raw.min() > -1e-5
        np.maximum(raw, 0, out=raw)
        ids = np.argpartition(raw, -4, axis=1)[:, -4:].copy()
        w = np.take_along_axis(raw, ids, axis=1)
        del raw
        assert np.all(w.sum(1)>0), (obj.name, 'unweighted', (w.sum(1)==0).sum())
        q = np.rint(w * (1024/w.sum(1, keepdims=True))).astype('i')
        q[np.arange(len(q)), w.argmax(1)] += 1024-q.sum(1)
        for i, name in enumerate(names):
            rows, cols = np.nonzero((ids == i) & (q > 0))
            if not len(rows):
                print('Unused', obj.name, name)
                continue
            group = obj.vertex_groups.new(name=name)
            values = q[rows, cols]
            order = np.argsort(values)
            bins, starts = np.unique(values[order], return_index=True)
            for value, indices in zip(bins, np.split(rows[order], starts[1:])):
                group.add(indices.tolist(), float(value)/1024, 'REPLACE')
        mod = obj.modifiers.new('Skin | preserve volume', 'ARMATURE')
        mod.object = rig
        mod.use_deform_preserve_volume = True
        print('Bound', obj.name, len(self.p), len(data.bones), flush=True)

    def pose(self, f, rotations, shift=(0,0,0)):
        assert rotations.keys() <= self.joints.keys(), rotations.keys()-self.joints.keys()
        for name, angles in rotations.items():
            rest = self.basis[name]
            local = rest.inverted() @ Euler(tuple(map(radians, angles))).to_quaternion() @ rest
            if name in self.previous and local.dot(self.previous[name]) < 0:
                local.negate()
            self.previous[name] = local
            bone = self.rig.pose.bones[name]
            bone.rotation_quaternion = local
            bone.keyframe_insert(data_path='rotation_quaternion', frame=f, group=name)
        control = self.rig.pose.bones['root']
        control.location = self.basis['root'].inverted() @ Vector(shift)
        control.keyframe_insert(data_path='location', frame=f, group='root')
        if f == 1:
            self.rig.animation_data.action.name = self.obj.name+' | '+self.action


def wizard():
    # Replace only the static duplicate, in this background copy.
    scene.collection.children.unlink(bpy.data.collections['Mira'])
    bpy.data.orphans_purge(do_recursive=True)
    with bpy.data.libraries.load(str(root/'Art/Figures/Mira/Mira-Ward.blend')) as (src,dst):
        dst.collections = [n for n in src.collections if not n.startswith('Studio')]
    company = bpy.data.collections.new('Mira | Brace and project')
    scene.collection.children.link(company)
    mark = bpy.data.objects.new('Mira | stage', None)
    company.objects.link(mark)
    mark.empty_display_size = .08
    for c in dst.collections:
        company.children.link(c)
        for ob in c.objects:
            if not ob.parent:
                ob.parent = mark
    mark.location = (1.78, .02, -.004)
    mark.rotation_euler.z = radians(-15)
    configure(next(o for o in company.all_objects if o.type == 'ARMATURE'))


wizard()
scene.name = 'Guild | Four in motion'
scene.frame_start, scene.frame_end, scene.render.fps = 1,120,24
scene.render.fps_base = 1
scene.sync_mode = 'FRAME_DROP'
bpy.ops.object.select_all(action='DESELECT')
for name, module, action, x, y, yaw in [
    ('Milos','blade','Sword cut',-2.16,.02,11),
    ('Iva','vigil','Blessing',-.75,-.06,7),
    ('Vuk','shadow','Evade',.36,.06,-9),
]:
    obj = scene.objects[name]
    obj.location.xy = (x,y)
    obj.rotation_euler.z = radians(yaw)
    bpy.context.view_layer.update()
    __import__(module).build(Skin(obj,action))

for f, label in [(1,'Ready'),(30,'Staff plant'),(42,'Cut'),(49,'Evade'),(56,'Blessing'),(66,'Ward'),(95,'Recover')]:
    scene.timeline_markers.new(label, frame=f)

cam = scene.camera
cam.name = 'The company'
cam.location = (.09,-10.6,1.29)
cam.rotation_euler = (Vector((.09,0,1.03))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens = 56.5
scene.render.resolution_x, scene.render.resolution_y = 1920,800
scene.render.filepath = '//Motion/cast-'
scene.cycles.samples = 24
scene.render.use_persistent_data = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.compression = 20
scene.frame_set(65)
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active = None
for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        view = area.spaces.active
        view.region_3d.view_perspective = 'CAMERA'
        view.region_3d.view_camera_zoom = 12
        view.shading.color_type = 'TEXTURE'
        view.overlay.show_overlays = False
        view.overlay.show_extras = False
        view.overlay.show_floor = False
        view.overlay.show_axis_x = view.overlay.show_axis_y = False
        view.overlay.show_relationship_lines = False
        view.overlay.show_text = False

scene['Preview'] = 'Space plays 1–120. Shift Alt Z toggles overlays. Select a controls object for Pose Mode.'
guide = bpy.data.texts.new('Four in motion | Guide')
guide.write("""Four in motion   /   Guild rehearsal

Space plays the five-second loop. Frame 121 repeats frame 1.
Shift Alt Z shows the rigs in front of the models. Pick a controls
object, switch to Pose Mode and select any joint. In Armature Data
Properties you can hide groups of bones by body region.

Milos    32   High guard. The blade follows hand.R.
Iva      56   Both hands lifted. Cape and hem have their own controls.
Vuk      49   Dodge. The planted knee and ankle motion is baked.
Mira     65   Ward. Includes the G108 hand, cloth and staff controls.

The three scans use body rigs with whole hands. Mira also has
finger controls. The ward effects use their own timing in stage space.
Duplicate an action before editing to retain the original take.
See Cast and sources for the static portrait credits.
""")
assert len(bpy.data.images) == 6 and all(i.packed_file for i in bpy.data.images)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(target), compress=True)
