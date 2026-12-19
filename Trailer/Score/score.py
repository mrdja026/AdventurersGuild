"""The Fourth Bell. Original 30-second cue for the guild teaser.

Run python Trailer/Score/score.py with numpy and scipy installed.
All instruments and the stereo hall response are synthesized here.
"""
from pathlib import Path

import numpy as np
from numpy import exp, pi, sin
from scipy import signal
from scipy.io import wavfile


SR = 48000
TAU = 2 * pi
random = np.random.default_rng(4016)
uniform = random.uniform
dry = np.zeros((2, 30 * SR))
send = np.zeros_like(dry)


def time(seconds):
    return np.arange(round(SR * seconds)) / SR


def hz(key):
    return 440 * 2 ** ((key - 69) / 12)


def band(x, low, high):
    return signal.sosfilt(signal.butter(2, (low, high), 'bandpass', fs=SR, output='sos'), x)


def unit(x):
    return x / np.sqrt(np.mean(x * x))


def wind(t, low, high):
    return unit(band(random.normal(size=len(t)), low, high))


def gate(t, attack, release):
    return np.sin(.5 * pi * np.minimum(1, t / attack)) ** 2 * np.minimum(1, (t[-1] - t) / release) ** 1.6


def put(start, x, amp, pan=0, wet=.6):
    start = round(SR * start)
    sl = slice(start, start + len(x))
    stereo = x * amp * np.sqrt([[1 - pan], [1 + pan]])
    dry[:, sl] += stereo
    send[:, sl] += stereo * wet


def bell(start, key, amp, pan):
    # Bronze partials. The tuned strike fades into a lower, beating hum tone.
    t = time(4.4)
    x = np.zeros_like(t)
    for partial, gain, decay in [(.5, .32, .6), (1, 1, .95), (1.197, .16, 1.8),
                                 (1.499, .26, 1.4), (2.006, .52, 1.35), (2.68, .13, 2.9),
                                 (3.15, .21, 4), (4.08, .19, 5), (6.25, .22, 11)]:
        f = partial * hz(key)
        x += gain * exp(-t * decay) * (sin(TAU * t * f) + .52 * sin(TAU * t * f * 1.0022))
    x += wind(t, 2300, 7600) * exp(-t * 148) * .33
    put(start, x * gate(t, .006, .8), amp, pan, 1.2)


def strings(start, key, seconds, amp, pan, short=False):
    # Small desks of independently bowed strings, each breathing at its own rate.
    players = 3 if short else 5
    for _ in range(players):
        t = time(seconds)
        v = sin(TAU * uniform(4.3, 6.2) * t + uniform(0, TAU))
        drift = sin(TAU * uniform(.21, 1.8) * t + uniform(0, TAU))
        f = hz(key) * (uniform(.995, 1.005) + .0033 * v + .003 * drift - .013 * exp(-t * 49))
        phase = (np.cumsum(f) / SR + uniform()) % 1
        wave = 2 * phase - 1
        wave += .22 * sin(phase * 2 * TAU)
        x = band(wave, 100, 4200) + .42 * band(wave, 450, 880) + .75 * band(wave, 1800, 3000)
        x = unit(x) + wind(t, 2200, 6000) * (.032 + .41 * exp(-t * 56))
        if short:
            env = gate(t, uniform(.013, .024), seconds * .58) * exp(-2.25 * t / seconds)
        else:
            env = gate(t, min(.55, seconds * .24), seconds * .24) * (.67 + .34 * t / seconds)
        put(start + uniform(0, .014 if short else .055), x * env * (1 + .13 * drift),
            amp / np.sqrt(players), pan + uniform(-.24, .24), .5 if short else .94)


def horn(start, key, seconds, amp, pan=0):
    for n in range(4):
        t = time(seconds)
        breath = .88 + .12 * sin(t * 4 + uniform(0, TAU))
        swell = .4 + .58 * exp(-t * 1.55) + .34 * t / seconds
        f = hz(key) * (uniform(.996, 1.004) - uniform(.02, .065) * exp(-t * 22)
                       + .0023 * sin(30 * t + n) + .002 * sin(9 * t + n))
        p = np.cumsum(f) * TAU / SR
        # Bend a lip oscillation towards a narrow, brassy pressure pulse.
        shape = .5 + .48 * breath * swell
        p = p + shape * sin(p)
        p = p + .89 * shape * sin(p)
        x = sin(p) + .28 * sin(p * 2) + .22 * sin(p * 3)
        x = unit(band(x, 65, 2100) + .9 * band(x, 370, 830))
        x += .14 * wind(t, 380, 1780) * (.28 + exp(-9 * t))
        env = gate(t, uniform(.065, .118), .31 * seconds)
        put(start + uniform(0, .033), x * env * breath * swell, amp / 2, pan + uniform(-.38, .38), .68)


def pedal(start, key, seconds, amp):
    t = time(seconds)
    p = TAU * hz(key) * t
    x = sin(p) + .53 * sin(2 * p) + .21 * sin(3 * p) + .19 * sin(4.003 * p)
    x += .17 * sin(6.01 * p) + .093 * sin(8.008 * p) + .044 * sin(12 * p)
    put(start, x * gate(t, .115, .32), amp, 0, .17)


def tick(start, strength, high):
    t = time(.21)
    f = (1325 if high else 928) * uniform(.991, 1.009)
    x = exp(-90 * t) * (sin(TAU * f * t) + .39 * sin(TAU * f * 2.74 * t))
    x += wind(t, 3600, 11500) * (exp(-t * 187) + .085 * exp(-t * 28))
    put(start, x * gate(t, .0006, .03), strength, -.35 if high else .39, .66)


def drum(start, amp, big=False):
    # Low head, shell thump and the attacks of four slightly staggered sticks.
    for n, pitch in enumerate((55, 85, 132, 195)):
        t = time(1.5 if big else .84)
        f = pitch * uniform(.94, 1.08)
        p = TAU * f * (t - .013 * exp(-t * 27) - .006 * exp(-t * 191))
        x = sin(p) + .42 * sin(p * 1.595) * exp(-t * 6) + .29 * sin(p * 2.11) * exp(-t * 14)
        x += .53 * wind(t, 185, 920) * exp(-t * 24) + .57 * wind(t, 1050, 7100) * exp(-t * 83)
        x *= exp(-t * ((3 if big else 6) + n * 3))
        put(start + n * uniform(.004, .014), x * gate(t, .002, .16),
            amp * .7 ** n, (0, -.4, .46, -.2)[n], .63)
    if big:
        t = time(2.4)
        p = TAU * (36 * t - 9.2 * exp(-t * 3.5))
        x = sin(p) + .25 * sin(2 * p) + .32 * wind(t, 135, 1400) + .18 * wind(t, 4300, 12000)
        put(start, x * gate(t, .014, .5) * exp(-2.65 * t), .72 * amp, 0, .78)


def rise(end, length, amp):
    t = time(length)
    u = t / length
    for pan in (-.76, .76):
        x = wind(t, 125, 1120) + .53 * wind(t, 1880, 9300)
        for octave in range(4):
            p = TAU * hz(38 + octave * 12) * length * (2 ** (u * 2) - 1) / (2 * np.log(2))
            x += .42 * sin(p * uniform(.997, 1.003))
        put(end - length, x * u ** 3 * gate(t, .1, .057), amp, pan, .32)


def compose():
    # Morning. A D pedal and four distant bells in the courtyard.
    pedal(.02, 26, 6.29, .049)
    strings(.03, 57, 6.3, .017, -.25)
    strings(.26, 64, 3.03, .014, .39)
    strings(2.8, 65, 3.49, .019, .26)
    for i, note in enumerate([74, 69, 77, 76]):
        bell(.63 + i * 1.5, note, .037 - .003 * i, (-1) ** i * .34)
    drum(3, .093, True)
    horn(3, 38, 2.8, .052)
    rise(6, 2, .027)

    # Work and planning. A 3+3+2 figure against a steady clock.
    for i in range(20):
        tick(3 + .5 * i, .055 + .001 * i, i % 2 == 0)
    for i, note in enumerate([26, 22, 29, 24]):
        start = 6 + 2 * i
        span = 1 if i == 3 else 2
        pedal(start, note, span + .16, .064)
        strings(start, note + 19, span + .23, .024, .36)
        strings(start, [65, 65, 69, 67][i], span + .24, .019, -.58)
        for j in range(4 * span):
            accent = j in (0, 3, 6)
            at = start + j * .25 + uniform(-.007, .007)
            strings(at, note + [12, 19, 24, 12, 19, 24, 12, 19][j], .255, .093 if accent else .05, -.26, True)
            if accent:
                drum(at, .123 if j == 0 else .067)
    horn(6, 50, 1.92, .039, .21)
    horn(8, 53, 1.88, .048, -.27)
    horn(10, 57, 2.8, .053, .18)
    rise(13, 3.2, .041)

    # Next block. Low brass answers the bells, then the clock takes over.
    for i, (bass, top) in enumerate([(26, 62), (22, 57), (29, 65), (24, 64), (22, 62), (21, 61)]):
        start = 13 + i * 1.5
        span = .97 if i == 5 else 1.65
        pedal(start, bass, span, .078)
        horn(start, bass + 12, span, .068, -.28)
        horn(start, top, span, .044, .23)
        strings(start, top + 12, span, .026, -.51)
        strings(start, bass + 19, span, .03, .52)
        if i < 4:
            bell(start, top + 12, .039, .22)
        drum(start, .21 if i in (0, 2) else .168, i in (0, 2))
        for beat in [.75, 1.25] if i < 2 else [.5, .75, 1.125, 1.25]:
            if beat < span:
                drum(start + beat, .099 if beat == .75 else .065)
        for j in range(6 if i != 5 else 4):
            at = start + .25 * j
            strings(at, bass + (12 if j % 3 == 0 else 19), .29, .097, -.42, True)
            if i >= 2:
                strings(at, top, .21, .044, .54, True)
                strings(at + .125, 69 if i != 3 else 67, .18, .04, .12, True)
    for i in range(34):
        tick(13 + i * .25, .059, i % 2 == 0)
    rise(21.62, 5.4, .041)
    rise(22, .42, .037)

    # Title, then a major third at the promise of a release.
    drum(22, .276, True)
    bell(22, 62, .064, -.15)
    bell(22.015, 81, .043, .28)
    pedal(22, 26, 5.44, .089)
    for note, amp, pan in [(38, .085, 0), (45, .061, -.44), (50, .058, .35), (57, .049, .17)]:
        horn(22, note, 3.52, amp, pan)
    for note, pan in [(62, -.52), (69, .49), (76, -.33)]:
        strings(22, note, 3.37, .031, pan)
    drum(25, .12, True)
    bell(25, 74, .049, .2)
    strings(25, 66, 2.72, .032, -.32)
    strings(25, 57, 2.68, .029, .4)
    horn(25, 50, 2.59, .037, .1)
    strings(22, 38, 3.54, .046, .37)
    strings(22, 45, 3.16, .035, -.31)


def master():
    mix = dry.copy()
    t = time(3.75)
    for ch in (0, 1):
        # Early stone reflections and a diffuse, frequency-dependent decay.
        ir = wind(t, 145, 5300) * exp(-t * 2.5) + wind(t, 3500, 10000) * exp(-t * 5.1) * .28
        ir *= np.minimum(1, np.maximum(0, (t - .029) / .055))
        ir /= np.linalg.norm(ir)
        for at in (.031, .046, .063, .077, .104):
            ir[round(SR * (at + uniform(-.005, .005)))] += uniform(-.26, .26)
        early = send[ch] + .36 * send[1 - ch]
        mix[ch] += .31 * signal.oaconvolve(early, ir)[:mix.shape[1]]
    mix = band(mix, 28, 17400)
    t = time(30)
    # Leave a breath just before the title. Cut the entire hall for the aside.
    mix *= np.interp(t, [0, .58, 6, 13, 21.54, 21.69, 21.94, 22, 25, 27.43, 27.48],
                     [0, 1.08, 1.13, 1, 1, .14, .12, 1.08, 1, 1, 0])
    mix = np.tanh(mix * 1.8)
    mix *= .835 / np.max(np.abs(mix))
    assert np.isfinite(mix).all() and not mix[:, int(SR * 27.5):].any()
    wavfile.write(Path(__file__).with_name("score.wav"), SR, np.rint(mix.T * 32767).astype(np.int16))


if __name__ == "__main__":
    compose()
    master()
