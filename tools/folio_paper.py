"""Render the guild ledger's paper and binding foley. Requires NumPy and SciPy.

Run python -I -B tools/folio_paper.py from the project root. Times below are
milliseconds. Each cue uses an independent seed and no recorded samples.
"""
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile


RATE = 48000
OUT = Path(__file__).resolve().parents[1] / "Unity/Assets/Guild/Resources/BookSounds"


def time(ms):
    return np.arange(round(ms * RATE / 1000)) * (1000 / RATE)


def band(x, lo, hi):
    sos = signal.butter(2, [lo, hi], fs=RATE, btype="bandpass", output="sos")
    return signal.sosfilt(sos, x)


def unit(x):
    return x / np.sqrt(np.mean(x * x))


class Cue:
    def __init__(self, duration, seed):
        self.rng = np.random.default_rng(seed)
        self.mix = np.zeros_like(time(duration))

    def add(self, at, samples):
        start = round(at * RATE / 1000)
        target = self.mix[start:start + len(samples)]
        target += samples[:len(target)]

    def brush(self, at, ms, level, lo, hi, grain=2):
        # Sparse fibre contacts under continuous friction. The moving hand
        # makes uneven pressure ridges at two different spatial scales.
        t = time(ms)
        x = self.rng.normal(size=len(t))
        x *= .8 + .2 * self.rng.exponential(size=len(t))
        pressure = np.sin(np.pi * t / ms) ** 1.4
        for step in (grain, 11):
            knots = np.arange(0, ms + step, step)
            pressure *= np.interp(t, knots, self.rng.uniform(.42, 1.4, len(knots)))
        self.add(at, level * pressure * unit(band(x, lo, hi)))

    def flex(self, at, level, hz, release):
        # A local buckle excites a cluster of damped, inharmonic modes.
        # The moving crease releases tension and the modes drop in pitch.
        t = time(6 * release)
        x = np.zeros_like(t)
        for ratio in (1, 1.37, 1.84, 2.09, 2.73, 3.4, 4.6, 6.7, 8.3):
            f = hz * ratio * self.rng.uniform(.9, 1.1)
            phase = (t + .18 * release * (1 - np.exp(-t / release))) * f * .002 * np.pi
            x += np.sin(phase + self.rng.uniform(0, 6.28)) * np.exp(-t * ratio**.48 / release) / ratio**.3
        self.add(at, level * x * (1 - np.exp(-t * 5)))

    def sheet(self, at, length, level, pitch):
        # Fingertip, slipping edges, then the broad curved face of the leaf.
        slip = self.rng.uniform(.16, .31)
        self.brush(at, length * slip, .13 * level, 1080, 3400)
        self.brush(at, length * slip * 1.4, .55 * level, 360, 1680)
        self.brush(at + .15 * length, length * .79, .57 * level, 130, 540, 6)
        self.brush(at + slip * length, length * (.94 - slip), .44 * level, 500, 2600)
        # Lower, broad resonances migrate as the arch tightens, then relax
        # as the leaf flattens. The second edge follows slightly behind.
        for corner in (.04, .11):
            t = time(.82 * length)
            bend = np.sin(np.pi * t / (.82 * length))
            speed = pitch * (.68 + self.rng.uniform(.48, 1.05) * bend ** 3)
            x = unit(band(self.rng.normal(size=2 * len(t)), 342, 766))
            self.add(at + length * corner, .24 * level * bend * np.interp(np.cumsum(speed), np.arange(len(x)), x))
        # A continuous rustle replaces the clusters of brittle snaps.
        self.brush(at + .12 * length, .73 * length, .26 * level, 860, 2900, 8)
        # The lower corner touches down first. The trapped air cushions
        # the broad slap and the outer edge flutters once more.
        self.brush(at + length - 72, 128, .23 * level, 460, 2600)
        self.brush(at + length - 42, 84, .46 * level, 145, 860)
        self.flex(at + length, .14 * level, 199 * pitch, 17)

    def hinge(self, at, ms, level):
        # Stick-slip under changing pressure, with gaps between catches.
        t = time(ms)
        strain = np.sin(np.pi * t / ms)
        x = np.zeros_like(t)
        i = 0
        while i < len(t):
            x[i] = self.rng.uniform(.28, 1.1)
            i += round(RATE * self.rng.uniform(.74, 1.32) / (54 + 87 * strain[i]))
        rub = unit(band(x, 210, 620)) + .52 * unit(band(x, 830, 1840))
        self.add(at, level * strain * rub)
        self.brush(at, ms, 1.12 * level, 150, 900)

    def cover(self, at, level):
        self.brush(at - 26, 68, .71 * level, 280, 3900)
        self.brush(at - 10, 55, .9 * level, 82, 391)
        self.flex(at, 1.4 * level, 81, 37)
        self.flex(at + 8, .67 * level, 144, 24)
        self.flex(at + 37, .45 * level, 122, 24)

    def save(self, name):
        # Short, dark reflections from the desk and room.
        t = time(145)
        ir = band(self.rng.normal(size=len(t)), 120, 4600) * np.exp(-t / 28) * (t > 8)
        x = self.mix + .204 * signal.fftconvolve(self.mix, ir / np.linalg.norm(ir))[:len(self.mix)]
        x = np.tanh(.19 * unit(band(x, 78, 2650)))
        x *= min(.14 / np.max(np.abs(x)), .026 / np.std(x))
        x[:960] *= np.linspace(0, 1, 960)
        x[-480:] *= np.linspace(1, 0, 480)
        wavfile.write(OUT / (name + ".wav"), RATE, np.rint(x * 32767).astype("<i2"))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for i, (duration, pitch) in enumerate(((448, 1), (465, .9), (435, 1.11)), 1):
        turn = Cue(540, 450 + i)
        turn.sheet(0, duration, 1, pitch)
        turn.save(f"Turn{i}")

    opening = Cue(640, 454)
    opening.flex(4, .75, 192, 16)
    opening.hinge(0, 201, .42)
    opening.hinge(172, 122, .26)
    opening.sheet(150, 301, .68, .83)
    opening.cover(496, .64)
    opening.save("Open")

    closing = Cue(520, 455)
    closing.hinge(0, 161, .35)
    closing.sheet(0, 263, .62, .87)
    closing.brush(133, 173, .76, 91, 482)
    closing.cover(282, 1.15)
    closing.save("Close")
