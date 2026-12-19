"""G121. Retarget in armature space, independent of the imported joint rolls."""
from math import sin, pi
from mathutils import Quaternion, Vector as V, Matrix

SIDES = ('l','r')
CHAINS = [('upperarm','lowerarm'),('lowerarm','hand'),('thigh','calf'),('calf','foot')]
CLIPS = [('Walk',67),('Run',17),('Strike',40),('Block',35),('Cast',48)]


def aliases(rig):
    if 'Hips' in rig.data.bones:
        names = dict(pelvis='Hips', spine_01='Spine', spine_02='Chest', spine_03='UpperChest',
                     neck_01='Neck', head='Head')
        for k,side in zip(SIDES,['Left','Right']):
            for src,dest in [('clavicle','Shoulder'),('upperarm','UpperArm'),('lowerarm','LowerArm'),
                             ('hand','Hand'),('thigh','UpperLeg'),('calf','LowerLeg'),('foot','Foot'),
                             ('ball','Toes'),('middle_01','MiddleProximal')]:
                names[src+'_'+k] = side+dest
        return names
    return {b.name:b.name for b in rig.data.bones}


def repair_pivots(edit):
    # The supplied rogue FBX has two joints on the opposite side. Move
    # just those pivots and their misplaced helper bones in our copy.
    for key in ('calf_l','calf_correctiveRoot_l','lowerarm_r','lowerarm_correctiveRoot_r',
                'lowerarm_in_r','lowerarm_out_r'):
        bone = edit[key]
        sign = 1 if key.endswith('_l') else -1
        if bone.head.x*sign < 0:
            mirror = edit[key[:-1]+('r' if sign>0 else 'l')].head.copy()
            mirror.x *= -1
            bone.translate(mirror-bone.head)


def bind(rig):
    return {k:rig.data.bones[n].matrix_local.copy() for k,n in aliases(rig).items()}


def alignment(ref, target):
    # Only swing a segment when the character's rest stance differs.
    # Preserve the target's own segment lengths and twist axes.
    fix = {}
    for side in SIDES:
        for a,b in CHAINS+[('hand','middle_01')]:
            x,y = a+'_'+side,b+'_'+side
            def ray(rest):
                return rest[y].translation-rest[x].translation
            fix[x] = ray(target).rotation_difference(ray(ref))
    return fix


def capture(clip, reference, frames):
    import bpy
    result = []
    src = clip.pose.bones
    for f in range(1,frames+1):
        bpy.context.scene.frame_set(f)
        motion = {k:src[k].matrix @ rest.inverted() for k,rest in reference.items() if k in src}
        result.append(motion)
    return result


def cast(ref, still):
    # One two-handed spell for all three characters. Aim in anatomical
    # directions, then carry the forearms and palms with the turn.
    poses = []
    for f in range(48):
        t = f/47
        draw = sin(pi*min(1,t/.57))**2
        fire = sin(pi*max(0,min(1,(t-.32)/.68)))**2
        move = {key:value.copy() for key,value in still.items()}
        for k,z in [('spine_01',.35),('spine_02',.65),('spine_03',1),('neck_01',.5),('head',.22)]:
            move[k] = Quaternion((1,0,0),(.19*fire-.115*draw)*z).to_matrix().to_4x4()
        for side,sign in zip(SIDES,[1,-1]):
            arm,elbow,hand = [k+'_'+side for k in ('upperarm','lowerarm','hand')]
            def aim(a,b,d):
                return (ref[b].translation-ref[a].translation).rotation_difference(V(d)).to_matrix().to_4x4()
            move[arm] = aim(arm,elbow,(sign*(.44+.42*draw-.23*fire),-.22+.36*draw-.71*fire,-.92+.94*fire))
            move[elbow] = aim(elbow,hand,(sign*(.19-.78*draw-.37*fire),-.65-.31*fire,-.72+1.44*draw+.95*fire))
            move[hand] = aim(hand,'middle_01_'+side,(sign*.18,-.63+.29*fire,-.63+1.08*draw+1.4*fire))
            for k in ref:
                if k.endswith('_'+side) and k.split('_')[0] in ['ring','thumb','middle','index','pinky']:
                    move[k] = move[hand]
        poses.append(move)
    return poses


def rebase(motion,ref,rig,rest,fix,original):
    names = aliases(rig)
    q = {k:m.to_quaternion() for k,m in motion.items()}
    target = {}
    for key,n in names.items():
        if key not in q:
            continue
        delta = q[key]
        if not original:
            if key.startswith(('thumb_','index_','pinky_','ring_','middle_')):
                side = key[-1]
                hand = 'hand_'+side
                delta = q[hand] @ fix[hand] @ q[hand].inverted() @ delta
            elif key in fix:
                delta = delta @ fix[key]
            elif 'twist' in key:
                continue
        target[n] = delta
    if 'spine_05' in rest:
        target.update(spine_02=q['spine_01'].slerp(q['spine_02'],.5),spine_03=q['spine_02'],
                      spine_04=q['spine_02'].slerp(q['spine_03'],.5),spine_05=q['spine_03'],
                      neck_02=q['neck_01'].slerp(q['head'],.5))
    if 'Hips' in target:
        for k,side in zip(SIDES,['Left','Right']):
            for panel in ['Front','Back']:
                target[side+'Skirt'+panel] = target[side+'UpperLeg']
                target[side+'Skirt'+panel+'Lower'] = target[side+'LowerLeg']
    result = {}
    for name,delta in target.items():
        bone = rig.data.bones[name]
        # Convert absolute deformation to the joint's rotation relative
        # to its closest mapped parent, traversing metacarpals and helpers.
        parent = bone.parent
        while parent and parent.name not in target:
            parent = parent.parent
        rel = target[parent.name].inverted() @ delta if parent else delta
        basis = bone.matrix_local.to_quaternion()
        rot = basis.inverted() @ rel @ basis
        offset = None
        if name==names['pelvis']:
            src = ref['pelvis'].translation
            shift = (motion['pelvis'] @ src)-src
            offset = basis.inverted() @ (shift * (rest['pelvis'].translation.z/src.z))
        elif original and name in ('axe_jnt','shield_jnt','sheath_jnt') and parent:
            point = motion[name] @ ref[name].translation
            offset = basis.inverted() @ (motion[parent.name].inverted() @ point - ref[name].translation)
        result[name] = (rot,offset)
    return result

