"""The Oath at Dawn. Original one-minute orchestral trailer score.

Run python -I -B Trailer/Dawn/Score/score.py with NumPy and SciPy.
The instrument section reprises the synths of The Fourth Bell with a new
harp, vowel choir and field snare. No recorded samples are used.
"""

from pathlib import Path

import numpy as np
from numpy import exp, pi, sin
from scipy import signal
from scipy.io import wavfile


SR = 48000
TAU = 2 * pi
random = np.random.default_rng(144)
uniform = random.uniform
dry = np.zeros((2, 60 * SR))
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
        shape = .57 + .53 * breath * swell
        p = p + shape * sin(p)
        p = p + .89 * shape * sin(p)
        x = sin(p) + .28 * sin(p * 2) + .22 * sin(p * 3)
        x = unit(band(x, 65, 2100) + .9 * band(x, 370, 830))
        x += .14 * wind(t, 380, 1780) * (.28 + exp(-9 * t))
        env = gate(t, uniform(.052, .102), .31 * seconds)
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



def harp(start, key, amp, pan):
    t = time(2.4)
    f = hz(key)
    x = np.zeros_like(t)
    at = uniform(.123, .27)
    for k in range(1, 11):
        p = TAU * f * k * (1 + .000032 * k * k) * t
        edge = sin(k * at * pi) / k ** 1.2
        x += edge * (sin(p) + .39 * sin(p * .998)) * exp(-(1.6 + .15 * k ** 1.42) * t)
    x += .18 * wind(t, 1200, 4100) * exp(-140 * t)
    put(start, x * gate(t, .002, .3), amp, pan, 1.08)


def choir(start, key, seconds, amp, pan, open_vowel=True):
    # Independent breath, vibrato, onset and resonances for each singer.
    formants = (825, 1220, 2720) if open_vowel else (445, 872, 2500)
    t = time(seconds)
    for _ in range(6):
        vibrato = sin(TAU * uniform(4.5, 5.55) * t + uniform(0, TAU))
        drift = sin(TAU * uniform(.45, 1.38) * t + uniform(0, TAU))
        f = hz(key) * (uniform(.994, 1.006) + .0058 * vibrato + .0035 * drift - .022 * exp(-t * 14))
        phase = np.cumsum(f) / SR
        pulse = 2 * (phase % 1) - 1
        pulse += wind(t, 210, 6100) * .065
        voice = .14 * sin(TAU * phase)
        for center, width, gain in zip(formants, (112, 133, 270), (1.26, .75, .36)):
            c = center * uniform(.93, 1.09)
            voice += gain * band(pulse, c - width, c + width)
        env = gate(t, min(.36, .22 * seconds), min(.54, .32 * seconds))
        put(start + uniform(0, .06), unit(voice) * env * (.9 + .1 * drift),
            amp / np.sqrt(6), pan + uniform(-.4, .4), 1.35)


def snare(start, amp):
    t = time(.62)
    for pan in (-.56, .56):
        f = uniform(163, 200)
        p = TAU * f * (t - .0025 * exp(-230 * t))
        x = (sin(p) + .61 * sin(1.62 * p)) * exp(-t * 21)
        x += wind(t, 650, 8700) * exp(-t * 15) * .79
        x += wind(t, 340, 1400) * exp(-t * 44) * .7
        put(start + uniform(.003, .018), x * gate(t, .001, .1), amp, pan, .96)


def journal():
    pedal(.03, 26, 7.21, .052)
    strings(.22, 45, 6.95, .014, .34)
    strings(.5, 64, 3.72, .015, -.52)
    strings(3.72, 63, 3.33, .02, -.52)
    choir(2.2, 50, 4.74, .02, .05, False)
    for at, note, level in [(.52, 62, .054), (2.9, 69, .031), (4.05, 70, .03), (5.62, 63, .027)]:
        bell(at, note, level, uniform(-.33, .33))
    for i, note in enumerate([50, 57, 62, 65, 64, 57, 58, 62, 63, 58]):
        harp(1.5 + .5 * i, note, .063, .21)
    horn(4, 38, 3.04, .046, -.32)
    rise(7, 2.12, .026)


def training():
    # Triple meter. The last pair draws the tune back to the dominant.
    for i, (root, top) in enumerate([(26, 62), (22, 65), (29, 64), (24, 60), (31, 58), (21, 57)]):
        at = 7 + i * 1.5
        pedal(at, root, 1.73, .065)
        strings(at, top, 1.83, .026, -.42)
        horn(at, top - 12, 1.64, .044, .29)
        drum(at, .155 if i % 2 == 0 else .1, i in (0, 4))
        drum(at + 1, .066)
        for j, shift in enumerate([12, 19, 24, 19, 12, 19]):
            beat = at + j * .25
            strings(beat, root + shift, .317, .085 if j % 2 == 0 else .049, -.12, True)
            if i > 1:
                harp(beat, root + shift + 12, .059, .45)
            if j % 2 == 0:
                tick(beat, .054, j == 0)
        if i > 2:
            snare(at + 1, .051)
            snare(at + 1.37, .027)
    rise(16, 2.35, .026)


def work():
    # Eight-beat cycle with the low strings pushing across the drum accents.
    for i, (root, upper, top) in enumerate([(26, 53, 69), (29, 57, 72), (24, 52, 67), (31, 58, 65)]):
        at = 16 + 2 * i
        pedal(at, root, 2.21, .068)
        strings(at, upper, 2.39, .025, .53)
        strings(at, top, 2.3, .02, -.53)
        horn(at, root + 12, 1.79, .049, -.24)
        for j in range(8):
            beat = at + j * .25
            tick(beat, .057 if j % 2 == 0 else .032, j % 2 == 0)
            strings(beat, [root + 12, root + 19, upper, root + 19][j % 4], .29,
                    .104 if j in (0, 3, 6) else .057, -.32, True)
            if j in (0, 3, 6):
                drum(beat, .154 if j == 0 else .1, i % 2 == 0 and j == 0)
            if j in (2, 6):
                snare(beat, .045)
        if i > 1:
            bell(at, top, .027, .4)
    rise(23.81, 2.48, .032)


def transformation():
    # The pulse falls away. A rolling harp and voices open onto B-flat.
    pedal(24, 26, 5.2, .049)
    choir(24, 57, 5.35, .022, -.48, False)
    strings(24, 62, 5.32, .02, .49)
    bell(24, 74, .034, -.29)
    for i, key in enumerate([50, 57, 65, 69, 64, 62, 69, 74, 77, 76]):
        harp(24 + i * .5, key, .105, -.34 + .055 * i)
    for i, key in enumerate([50, 57, 62, 65, 69, 74, 77, 81]):
        harp(28.22 + i * .09, key, .07, -.49 + .13 * i)
    rise(29, 2.84, .033)
    drum(29, .218, True)
    bell(29, 70, .05, -.26)
    bell(29.035, 77, .028, .43)
    pedal(29, 22, 4.22, .083)
    for note, pan in [(46, -.36), (53, .41), (62, .12)]:
        horn(29, note, 3.38, .048, pan)
    choir(29, 65, 4.08, .035, -.2)
    strings(29, 76, 2.33, .022, -.42)
    strings(30.8, 74, 2.31, .026, -.42)
    strings(29, 50, 4.07, .029, .36)
    for i, note in enumerate([58, 62, 65, 70, 74, 77, 76, 74]):
        harp(29 + .5 * i, note, .103, .27)


def departure():
    pedal(33, 21, 7.08, .074)
    strings(33, 40, 6.86, .026, -.44)
    choir(33, 58, 5.12, .024, .37, False)
    horn(33, 45, 2.55, .051, -.16)
    horn(35.5, 46, 2.48, .054, -.16)
    drum(33, .138, True)
    for i in range(10):
        beat = 33 + .5 * i
        tick(beat, .066, i % 2 == 0)
        if i in (3, 4, 6, 7, 8):
            drum(beat, .096)
        if 3 <= i < 9:
            snare(beat, .042)
            snare(beat + .125, .028)
    rise(37.74, 2, .021)
    # Keep the seal clear, let its echo lead into the first brass call.
    drum(38, .168, True)
    horn(38.05, 45, 1.99, .06, -.3)
    horn(38.05, 61, 1.98, .046, .3)
    for i in range(10):
        snare(38.68 + .125 * i, .018 + .005 * i)
    rise(40, 1.85, .045)


def battle():
    # The tune returns an octave higher above sixteenth-note strings.
    parts = [(26, 53, 62), (22, 53, 65), (29, 57, 64), (24, 52, 60), (31, 58, 70), (21, 52, 69)]
    for i, (root, mid, top) in enumerate(parts):
        at = 40 + 2 * i
        count = 6 if i == 5 else 8
        span = count * .25
        pedal(at, root, span + .16, .083)
        horn(at, root + 12, span + .1, .072, -.27)
        horn(at, top, span + .12, .058, .34)
        strings(at, top + 12, span + .25, .026, -.53)
        choir(at, mid, span + .29, .037, -.22)
        if i >= 2:
            choir(at, top, span + .24, .031, .34)
        if i in (0, 2, 4):
            bell(at, top + 12, .036, .37)
        for j in range(count):
            beat = at + .25 * j
            accent = j in (0, 3, 6)
            strings(beat, root + (12 if accent else 19), .275, .117 if accent else .064, -.4, True)
            strings(beat, mid, .22, .067, .45, True)
            strings(beat + .125, root + 31, .177, .056, .25, True)
            if j == 0:
                drum(beat, .218, True)
            elif accent or j == 4:
                drum(beat, .119)
            if j in (2, 6) or i == 5:
                snare(beat, .072)
            if j == 7 or i == 5:
                snare(beat + .125, .04)
    rise(44, 1.55, .025)
    rise(48, 2.11, .03)
    rise(51.48, 3.49, .047)
    drum(51.5, .335, True)
    snare(51.5, .113)
    horn(51.5, 38, .31, .111, -.1)


def title():
    drum(52, .301, True)
    bell(52, 62, .071, -.18)
    bell(52.024, 81, .036, .29)
    pedal(52, 26, 5.45, .096)
    for note, level, pan in [(38, .082, 0), (45, .068, -.41), (50, .053, .32), (57, .051, .24)]:
        horn(52, note, 3.7, level, pan)
    for note, pan in [(38, .14), (62, -.55), (69, .48), (76, -.27)]:
        strings(52, note, 3.45, .032, pan)
    choir(52, 62, 3.68, .046, .14)
    choir(52, 57, 3.46, .031, -.22)
    drum(55, .147, True)
    bell(55, 74, .052, .19)
    strings(55, 66, 2.77, .033, -.34)
    strings(55, 57, 2.71, .03, .39)
    choir(55, 62, 2.71, .027, -.2, False)
    horn(55, 50, 2.66, .041, .1)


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
    t = time(60)
    # Leave a breath before the title and cut the hall for the final aside.
    curve = [(0, 0), (.51, 1.47), (7, 1.2), (16, 1.13), (23.8, 1.08),
             (24, 1.31), (28.96, 1.06), (33, 1.18), (39.8, 1),
             (40, .97), (51.49, .91), (51.5, 1.14), (51.645, 1.08),
             (51.73, .002), (51.975, .002), (52, 1), (55, 1.08),
             (57.38, 1.08), (57.44, 0)]
    mix *= np.interp(t, *zip(*curve))
    mix = np.tanh(mix * 1.61)
    mix *= .835 / np.max(np.abs(mix))
    assert np.isfinite(mix).all() and not mix[:, int(SR * 57.45):].any()
    wavfile.write(Path(__file__).with_name("score.wav"), SR, np.rint(mix.T * 32767).astype(np.int16))


if __name__ == "__main__":
    journal()
    training()
    work()
    transformation()
    departure()
    battle()
    title()
    master()
