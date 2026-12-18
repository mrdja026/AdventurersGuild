"""Baked two-link legs for the four G115 rigs on the G113 stride clock."""
from math import cos, pi, sin, sqrt
from mathutils import Vector as V
from stride import angle, ease, rot, zturn


def _lead(motion):
    # Finish a turn on the inside foot. Face about in three shorter steps
    # rather than swinging one boot straight through the other.
    if motion.steps == 1:
        return 1 if angle(motion.face,motion.finish,1) > motion.face else -1
    last = motion.direction[-1]
    return -1 if (angle(last,motion.finish,1)-last)*(-1)**motion.steps > .5 else 1


def _plant(motion, t, side, ankle, center, scale, position, yaw):
    # Mark each touchdown in field coordinates. An anchor must be independent
    # of the current heading, even when the pelvis turns over a planted boot.
    lead = 0 if side == _lead(motion) else 1
    if motion.steps == 1:
        start = 1.5*t
        # One foot plants at half-heading, the other completes the turn,
        # then the first catches up. Arc each foot around the hip.
        phase = ease(start-lead)
        if not lead:
            phase = .5*(phase+ease(start-2))
        heading = angle(motion.face,motion.finish,phase)-yaw
        turn = zturn(heading)
        point = center + turn @ (ankle-center)
        point.z += .078*sin(pi*phase*(1 if lead else 2))**2
        return point, turn
    k = int((t-lead)//2)*2 + lead
    u = max(0., min(1., t-k))

    def anchor(step):
        if step <= 0:
            p, a = motion.points[0], motion.face
        elif step >= motion.steps:
            p, a = motion.points[-1], motion.finish
        else:
            p, a = motion.route(step+.5)
            # Run in two narrow tracks, returning to the individual stance
            # (including the fighter's wide guard) on the last pair of steps.
            offset = V((side*.147, .012, ankle.z))
            return p + zturn(a) @ (offset*scale), a
        return p + zturn(a) @ ((ankle-center)*scale), a

    p, a = anchor(k-1)
    q, b = anchor(k+1)
    w = ease(u)
    lift = sin(pi*u)**2
    point = center + zturn(-yaw) @ ((p.lerp(q, w)-position)/scale)
    # On a sharp turn the direct chord can sweep across the planted ankle.
    # Bow the airborne boot outward, leaving both contacts unchanged.
    point.x += .115*side*lift*ease(abs(angle(a,b,1)-a))
    point.z += .105*lift
    turn = zturn(angle(a,b,w)-yaw) @ rot(.31*lift*sin(2*pi*u))
    return point, turn


def solve(rig, motion, f, scale, center, shift):
    """Return a root location and six rotations in pose-bone basis space."""
    bones = rig.data.bones
    t = max(0., min(motion.steps+1., (f-motion.start)/motion.beat))
    position, yaw = motion.route(t)
    run = ease(t)*ease(motion.steps+1-t)
    body = V(shift)
    beat = 1.5*t if motion.steps == 1 else t
    body.x -= _lead(motion)*.027*run*sin(pi*beat)
    body.z -= run*(.046+.023*cos(2*pi*beat))
    pairs = []
    for side, suffix in ((1,'.L'),(-1,'.R')):
        names = ['thigh'+suffix, 'shin'+suffix, 'boot'+suffix]
        hip, knee, ankle = [bones[n].head_local for n in names]
        target, turn = _plant(motion, t, side, ankle, center, scale, position, yaw)
        # Lower both hips together if either stride would lock the knee.
        offset = target-hip-body
        span = min((ankle-hip).length, (knee-hip).length+(ankle-knee).length-.011*run)
        rise = sqrt(max(0., span*span-offset.x**2-offset.y**2))
        body.z = min(body.z, target.z-hip.z+rise)
        pairs.append((names, side, hip, knee, ankle, target, turn))

    rotations = {}
    for names, side, hip, knee, ankle, target, turn in pairs:
        upper, lower = knee-hip, ankle-knee
        line = target-hip-body
        axis = line.normalized()
        along = (upper.length_squared-lower.length_squared+line.length_squared)/(2*line.length)
        across = sqrt(max(0., upper.length_squared-along*along))
        # Start at the actual rest bend rather than snapping all knees to
        # the same pole. Carry that bend through the change of shin angle.
        rest = ankle-hip
        pole = rest.rotation_difference(line) @ (upper-upper.project(rest)).normalized()
        pole = pole.lerp(V((.24*side,-1,0)), max(run,ease(-body.z/.12)))
        thigh = along*axis + across*(pole-pole.project(axis)).normalized()
        a = upper.rotation_difference(thigh)
        b = lower.rotation_difference(line-thigh)
        for name, delta in zip(names,(a, a.inverted() @ b, b.inverted() @ turn)):
            basis = bones[name].matrix_local.to_quaternion()
            rotations[name] = basis.inverted() @ delta @ basis

    return bones['root'].matrix_local.to_quaternion().inverted() @ body, rotations
