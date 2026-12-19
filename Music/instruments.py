"""Original instruments for Riverside. No samples, soundfonts or network needed."""
from functools import cache
import numpy as np
from scipy import signal

RATE = 48000
TAU = 2 * np.pi


def clock(sec):
    return np.arange(round(RATE * sec)) / RATE


def unit(x):
    return x / np.sqrt(np.mean(x*x) + 1e-12)


def band(x, lo, hi):
    return signal.sosfilt(signal.butter(2, (lo, hi), fs=RATE, btype="band", output="sos"), x)


def envelope(t, rise, fall):
    return np.sin(np.minimum(1, t/rise) * np.pi/2)**2 * np.sin(
        np.minimum(1, (t[-1]-t)/fall) * np.pi/2)**2


def pluck(rng, f, lute):
    t = clock(2.6 if lute else 5.2)
    rate = (2.4 if lute else .93) * (f/320)**.35
    pick = rng.uniform(.135, .21) if lute else rng.uniform(.21, .32)
    # A lightly mistuned second course, and a bridge that damps high partials first.
    x = np.zeros_like(t)
    for k in range(1, 15 if lute else 10):
        if k*f > 13700:
            break
        amp = np.sin(np.pi*k*pick) / k**1.26
        p = TAU*f*k*(1+.000024*k*k)*t
        x += amp * np.exp(-t*(rate+.16*k*k)) * (
            np.sin(p) + .53*np.sin(p*1.0018 + .25*k))
    x += .043 * band(rng.normal(size=len(t)), 680, 6300) * np.exp(-t*106)
    body = band(x, 145, 700)
    return (x + body*.41) * envelope(t, .0028 if lute else .006, .55)


def flute(rng, f, duration):
    t = clock(duration + .15)
    air = rng.normal(size=len(t))
    vib = np.sin(TAU*rng.uniform(4.6, 5.4)*t + rng.uniform(0, TAU)) * np.minimum(1, t*2)
    pitch = 1 - .026*np.exp(-t*32) + .0027*vib + .0016*np.sin(11*t)
    p = TAU*f/RATE * np.cumsum(pitch)
    y = np.sin(p) + .18*np.sin(p*2) + .096*np.sin(p*3) + .028*np.sin(p*4)
    breath = unit(band(air, f*1.3, f*5)) + .4*unit(band(air, 3300, 9200))
    y += breath * (.026+.14*np.exp(-t*28))
    return y * (.79+.06*vib+.13*np.sin(np.pi*t/t[-1])) * envelope(t, .075, .19)


def section(rng, f, duration, voice):
    # Multiple players with independent vibrato and breath. Filter a differentiated
    # glottal pulse through parallel vowel formants for the choir.
    short = voice == 'bow'
    choir = voice in ('ah', 'oh')
    horn = voice == 'horn'
    count = 3 if short else 7 if choir else 5
    t = clock(duration + (.06 if short else .39 if choir else .25))
    x = np.zeros_like(t)
    for _ in range(count):
        vib = np.sin(TAU*rng.uniform(4.3, 6.1)*t + rng.uniform(0, TAU))
        drift = np.sin(TAU*rng.uniform(.53, 1.45)*t + rng.uniform(0, TAU))
        pitch = rng.uniform(.994, 1.006) + .0041*vib + .0031*drift
        pitch -= (.035 if horn else .012) * np.exp(-t*31)
        p = (np.cumsum(pitch)*(f/RATE) + rng.random()) % 1
        if choir:
            src = np.where(p < .67, np.sin(TAU*p/.67), 0)
            formants = ((785, 155, 1), (1170, 170, .58), (2780, 260, .26)) if voice == 'ah' else (
                (480, 120, 1), (865, 135, .57), (2550, 220, .14))
            y = src*.18
            for center, width, weight in formants:
                hz = center * rng.uniform(.93, 1.08) * (1.14 if f>320 else 1)
                y += weight*signal.lfilter(*signal.iirpeak(hz, hz/width, fs=RATE), src)
        elif horn:
            p *= TAU
            lip = p + .85*np.sin(p)
            y = np.sin(lip + .56*np.sin(lip)) + .22*np.sin(2*p)
            y = band(y, 55, 2200) + .58*band(y, 390, 920)
        else:
            src = 2*p-1
            y = band(src, 76, 3600) + .77*band(src, 345, 860) + .32*band(src, 1700, 2800)
        x += unit(y) * (1 + drift*.13)
    x = unit(x) + .045*unit(band(rng.normal(size=len(t)), 1700, 7200))
    if short:
        return x * envelope(t, .025, .15) * np.exp(-2.4*t/t[-1])
    rise = .14 if horn else .37 if choir else .46
    arc = .67 + .31*np.sin(np.pi*t/t[-1]) + .12*np.cos(7*t)
    return x * arc * envelope(t, min(rise, t[-1]*.34), .47 if choir else .34)


def drum(rng, f, light):
    t = clock(.88 if light else 2.8)
    x = np.zeros_like(t)
    for ratio, decay, level in [(1, 3, 1), (1.51, 5, .48), (2.14, 8, .4),
                                (2.67, 12, .36), (4.32, 16, .16)]:
        x += level*np.sin(TAU*f*ratio*(t-.014*np.exp(-t*33))) * np.exp(-decay*t)
    hit = rng.normal(size=len(t))
    x += .56*unit(band(hit, 90, 830))*np.exp(-t*12)
    x += .26*unit(band(hit, 1500, 8100))*np.exp(-t*56)
    if light:
        x *= np.exp(-4.3*t)
    return x * envelope(t, .003, .22)


@cache
def note(voice, midi, ms, take):
    rng = np.random.default_rng([sum(map(ord, voice)), midi, ms, take])
    f = 440 * 2**((midi-69)/12) * rng.uniform(.999, 1.001)
    if voice in ('harp', 'lute'):
        x = pluck(rng, f, voice == 'lute')
    elif voice == 'flute':
        x = flute(rng, f, ms/1000)
    elif voice in ('skin', 'war'):
        x = drum(rng, f, voice == 'skin')
    else:
        x = section(rng, f, ms/1000, voice)
    return x.astype('f')


def hall(dry, send):
    """Circular overlap puts reflections of the last bar under the pickup."""
    rng = np.random.default_rng(178)
    t = clock(4.8)
    for ch in (0, 1):
        ir = band(rng.normal(size=len(t)), 110, 5350)*np.exp(-t*2.25)
        ir *= np.clip((t-.024)/.055, 0, 1)
        ir /= np.linalg.norm(ir)
        for ms in [28, 48, 54, 71, 93, 119]:
            ir[round((ms+rng.uniform(-3, 3))*RATE/1000)] += rng.uniform(-.31, .31)
        early = send[ch] + .32*send[1-ch]
        wet = signal.oaconvolve(early, ir.astype('f'))
        n = len(early)
        dry[ch] += wet[:n]
        dry[ch, :len(wet)-n] += wet[n:]
        y = dry[ch]
        y[:] = band(np.r_[y[-RATE:], y], 29, 15500)[RATE:]
    return dry.T
