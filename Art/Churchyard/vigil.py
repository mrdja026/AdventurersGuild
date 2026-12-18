"""G115. Iva's hood, plated sleeves and cape share a single continuous mesh."""
from math import cos, pi, sin

import numpy as np


def _regions(z, edges):
    # Below the armpits there are four main islands. Follow edges so the
    # fingers and cuffs stay independent of the skirt and the hanging cape.
    limit = 1.205
    a, b = edges[np.max(z[edges], axis=1) < limit].T
    labels = np.arange(len(z), dtype=np.int32)
    while len(a):
        lo = np.minimum(labels[a], labels[b])
        hi = np.maximum(labels[a], labels[b])
        np.minimum.at(labels, hi, lo)
        while not np.array_equal(labels[labels], labels):
            labels = labels[labels]
        different = labels[a] != labels[b]
        a, b = a[different], b[different]
    body, cape, left, right = np.argsort(np.bincount(labels))[-4:][::-1]
    return labels == cape, (labels == left) | (labels == right), limit


def _ease(t):
    t = np.clip(t, 0, 1)
    return t*t*(3-2*t)


def _skin(r):
    x, y, z = r.p.T
    cape, sleeves, limit = _regions(z, r.e)
    # Measure distance along the armour from two sets of anchors just below
    # the armpit. A spatial blend would drag the cape along with the elbow.
    band = (z > 1.07) & (z < 1.5) & (abs(x) > .08)
    links = r.e[band[r.e].all(axis=1)]
    i, j = np.searchsorted(np.flatnonzero(band), links).T
    pos = r.p[band]
    length = np.linalg.norm(pos[i]-pos[j], axis=1)

    def distance(source):
        d = np.where(source[band], 0, .35).astype('f')
        for _ in range(115):
            cost = d[j]+length
            np.minimum.at(d, j, d[i]+length)
            np.minimum.at(d, i, cost)
        return d

    lower = z < 1.163
    sleeve_d = distance(lower & sleeves)
    body_d = distance(lower & ~sleeves)
    arm = sleeves.astype('f')
    arm[band] = (_ease(.50+(body_d-sleeve_d)/.22)*_ease((1.50-z[band])/.166)
                 * _ease((abs(x[band])-.08)/.099))
    # Relax the transition across unevenly tessellated shoulder plates.
    u, v = np.r_[i, j], np.r_[j, i]
    a = arm[band]
    degree = 1 + np.bincount(u, minlength=len(a))
    for _ in range(110):
        a = (a + np.bincount(u, weights=a[v], minlength=len(a)))/degree
    arm[band] = a*_ease((1.5-z[band])/.085)*_ease((abs(x[band])-.08)/.067)
    cloak = cape*_ease((limit-z)/.205)
    hem = _ease((.905-z)/.414)
    torso = 1-arm-cloak
    hood = _ease((z-1.462)/.136)
    upper = _ease((z-.982)/.209)
    lower = _ease((.99-z)/.245)
    weights = {
        'head': torso*hood,
        'chest': torso*(upper-hood),
        'hips': torso*(1-upper)*(1-lower),
        'cape': cloak*(1-hem),
        'hem': cloak*hem,
    }
    hand = _ease((.963-z)/.087)
    elbow = _ease((1.197-z)/.147)
    knee = _ease((.587-z)/.173)
    boot = _ease((.187-z)/.102)
    split = _ease((x+.08)/.16)
    for suffix, side, leg in [('.L', x>0, split), ('.R', x<0, 1-split)]:
        limb = arm*side
        base = torso*leg*lower
        weights['upper'+suffix] = limb*(1-elbow)
        weights['fore'+suffix] = limb*(elbow-hand)
        weights['hand'+suffix] = limb*hand
        weights['thigh'+suffix] = base*(1-knee)
        weights['shin'+suffix] = base*(knee-boot)
        weights['boot'+suffix] = base*boot
    return weights


def build(r):
    r.bone('root', (0, 0, 0), (0, .19, 0))
    r.bone('hips', (0, -.02, .94), (0, -.02, 1.065), 'root')
    r.bone('chest', (0, -.02, 1.065), (0, -.022, 1.498), 'hips')
    r.bone('head', (0, -.022, 1.498), (0, -.049, 1.752), 'chest')
    r.bone('cape', (0, .104, 1.22), (0, .14, .716), 'chest')
    r.bone('hem', (0, .14, .716), (0, .19, .23), 'cape')
    for s, sign in [('.L', 1), ('.R', -1)]:
        shoulder = (.193*sign, -.007+.009*sign, 1.406)
        elbow = (.252*sign, -.009+.009*sign, 1.128)
        wrist = (.295*sign, -.068+.009*sign, .916)
        hip = (.104*sign, -.028, .94)
        knee = (.133*sign, -.064-.014*sign, .504)
        ankle = (.178*sign, -.022-.014*sign, .118)
        r.bone('upper'+s, shoulder, elbow, 'chest')
        r.bone('fore'+s, elbow, wrist, 'upper'+s)
        r.bone('hand'+s, wrist, (.296*sign, -.085+.009*sign, .772), 'fore'+s)
        r.bone('thigh'+s, hip, knee, 'hips')
        r.bone('shin'+s, knee, ankle, 'thigh'+s)
        r.bone('boot'+s, ankle, (.179*sign, -.189-.014*sign, .042), 'shin'+s)
    r.bind(_skin(r))

    # Gather, open the hands, bow under the hood and let the cloth settle.
    def pulse(t, start, rise, hold, finish):
        def step(x):
            return .5-.5*cos(pi*min(1, max(0, x)))
        return step((t-start)/(rise-start))*step((finish-t)/(finish-hold))

    for f in range(1, 122):
        lift = pulse(f, 10, 47, 64, 104)
        bow = pulse(f, 35, 56, 65, 90)
        breath = sin((f-1)*pi/30)
        pose = {
            'chest': (3.5*lift-6*bow+.65*breath, 0, -4*lift),
            'head': (4*lift-18*bow-.4*breath, 0, 7*lift),
            'cape': (4*bow-1.3*lift-.5*breath, -2*lift, 3*lift),
            'hem': (3*pulse(f, 44, 67, 73, 103), 2*lift, 0),
        }
        for s, sign in [('.L', 1), ('.R', -1)]:
            t = f-2*sign
            reach = pulse(t, 9, 48, 65, 102)
            gather = pulse(t, 5, 29, 32, 52)
            spread = pulse(t, 27, 51, 66, 93)
            turn = pulse(t, 18, 48, 70, 106)
            pose['upper'+s] = (-21*reach-4*gather, -sign*16*spread, sign*4*spread)
            pose['fore'+s] = (-76*reach-27*gather, sign*8*gather, -sign*18*gather)
            pose['hand'+s] = (7*turn, sign*6*turn, -sign*27*turn)
        r.pose(f, pose)
