"""Render the guild book's original quill sounds with NumPy and SciPy.

Run python -I -B tools/folio_quill.py from the project root.
"""

from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile

MS = 48  # samples per millisecond
RATE = MS * 1000
OUTPUT = Path(__file__).resolve().parents[1] / "Unity/Assets/Guild/Resources/BookSounds"

# Onset and duration in ms, pressure, relative speed. A gap lets the nib
# leave the page. Overlapping strokes are two sides of a continuous loop.
MARKS = {
    "Quill1": [(0, 77, 1, .85), (71, 44, .54, 1.04), (111, 53, .8, .8),
               (193, 63, .92, .95), (248, 39, .6, .7), (294, 81, .75, 1.36)],
    "Quill2": [(0, 41, .72, 1.1), (39, 82, 1, .84), (143, 47, .79, .92),
               (182, 59, .62, 1.12), (236, 66, .84, .79), (335, 37, .72, 1.3)],
    "Quill3": [(0, 89, .9, .91), (84, 51, .65, 1.12), (132, 42, .78, .87),
               (169, 57, .63, 1.04), (256, 51, .99, .76), (301, 101, .67, 1.19)],
    "Strike": [(0, 97, .89, 1.7), (122, 104, 1, 1.96)],
}


def resonate(force, modes):
    """Mix damped resonances of the page, shaft and cut tip."""
    return sum(gain * signal.lfilter(*signal.iirpeak(hz, q, RATE), force)
               for hz, q, gain in modes)


def stroke(rng, duration, pressure, speed, landing):
    t = np.arange(duration * MS) / (duration * MS)
    # A little drag on the first pull, a quicker flick at the end.
    motion = np.sin(np.pi * t ** rng.uniform(.68, 1.34))
    velocity = speed * motion ** (.35 if speed > 1.5 else .72)
    velocity *= np.interp(t, np.linspace(0, 1, 9), rng.uniform(.8, 1.2, 9))
    distance = np.cumsum(velocity) / RATE

    # Track the point across uneven parchment. The same flecks excite
    # higher frequencies as the hand speeds up, then fall away at turns.
    def grain(density):
        x = distance * density
        surface = rng.standard_normal(int(x[-1]) + 2)
        return np.interp(x, np.arange(surface.size), surface)

    load = pressure * motion ** .92 * (1.18 - .41 * t)
    load *= np.clip(1 + .36 * grain(210), .25, 1.8)
    rasp = (.4 * grain(3100) + grain(12500) + .42 * grain(23400)) * load

    # The tines chatter in little bursts. Faster strokes give a closer
    # succession of slips. Pressure changes the amount of audible chatter.
    frequency = rng.uniform(880, 1660) * (.46 + velocity ** .78)
    phase = np.cumsum(frequency * (1 + .18 * grain(4300))) / RATE
    chatter = (np.sin(2 * np.pi * phase) + .53 * np.sin(4 * np.pi * phase))
    rasp += chatter * load * np.clip(grain(90) + .44, 0, 1.4)

    # The split nib catches, bends and releases over individual ridges.
    # Each catch is a brief impulse followed by a smaller recoil.
    catches = np.zeros_like(t)
    ridges = np.cumsum(rng.lognormal(-6.2, .55, duration * 2))
    indices = np.searchsorted(distance, ridges[ridges < distance[-1]])
    catches[indices] = load[indices] * rng.uniform(1, 8, indices.size)
    if landing:
        catches[27] += pressure * 17
        catches[181] += pressure * 7
    catches[9:] -= catches[:-9] * .48

    # Leave the resonances free to decay beyond the end of each stroke.
    force = np.pad(rasp + catches, (0, MS * 32))
    body = resonate(force, [(308, 6, .81), (618, 7, .74), (1185, 5, .52)])
    edge = resonate(force, [(1920, 5, .45), (2920, 8, .47), (4510, 4, .49),
                             (7260, 2, .31)])

    # Firm first contact passes through the leaves into the board.
    if landing:
        tap = np.zeros_like(force)
        tap[27:51] = np.hanning(24) * pressure * 3.4
        body += resonate(tap, [(238, 4, 1.3), (396, 5, 1), (786, 8, .74)])
    return body + edge * (2.4 - 1.35 * pressure)


def render(strokes, seed):
    rng = np.random.default_rng(seed)
    end = 0
    take = np.zeros(MS * (strokes[-1][0] + strokes[-1][1] + 32))
    for start, duration, pressure, speed in strokes:
        sound = stroke(rng, duration, pressure, speed, start >= end)
        take[start * MS:start * MS + sound.size] += sound
        end = start + duration

    take = signal.sosfilt(signal.butter(2, [140, 8600], 'band', fs=RATE, output='sos'), take)
    take[-10 * MS:] *= np.linspace(1, 0, 10 * MS)
    # Keep transients under control and match other book assets at -4 dBFS.
    take = np.tanh(.108 * take / np.sqrt(np.mean(take ** 2)))
    return np.rint(take * (20675 / np.max(np.abs(take)))).astype(np.int16)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name, strokes in MARKS.items():
        wavfile.write(OUTPUT / f"{name}.wav", RATE, render(strokes, sum(name.encode())))
