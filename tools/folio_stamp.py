"""Render the signet and brass page marker with python -I -B tools/folio_stamp.py.

Offline synthesis with NumPy and SciPy. No samples or runtime dependencies.
"""

from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 48000
OUTPUT = Path(__file__).resolve().parents[1] / "Unity/Assets/Guild/Resources/BookSounds"


def time(ms):
    return np.arange(round(ms * RATE / 1000)) * (1000 / RATE)


def add(track, start_ms, sound):
    start = round(start_ms * RATE / 1000)
    length = min(len(sound), len(track) - start)
    track[start:start + length] += sound[:length]


def grain(rng, low, high, attack, decay):
    """A short patch of friction, with times in milliseconds and band edges in Hz."""
    t = time(7 * decay)
    band = signal.butter(2, (low, high), 'bandpass', fs=RATE, output='sos')
    noise = signal.sosfilt(band, rng.standard_normal(len(t)))
    return noise / noise.std() * (1 - np.exp(-t / attack)) * np.exp(-t / decay)


def ring(modes, attack, scale=1):
    """Damped resonances of one object. Each mode gives Hz, strength and decay ms."""
    t = time(7 * max(decay for _, _, decay in modes))
    waves = sum(gain * np.sin(2 * np.pi * hz * scale * t / 1000) * np.exp(-t / decay)
                for hz, gain, decay in modes)
    return waves * (1 - np.exp(-t / attack))


# Cover, spine and writing table. Only the lowest modes persist under the book.
WOOD = [(93, .65, 36), (141, .7, 28), (198, -.46, 22), (264, .49, 16),
        (367, .41, 18), (518, -.35, 11), (682, .33, 9), (904, .18, 7)]
SIGNET = [(1529, .08, 26), (2446, .065, 46), (2481, .042, 31),
          (3838, -.055, 22), (5350, .035, 13), (7954, .022, 9)]


def stamp(take):
    rng = np.random.default_rng(291 + take)
    track = np.zeros_like(time(370))
    # The rim touches first, then the full weight travels through the binding.
    add(track, 0, .34 * grain(rng, 530, 6200, .18, 3.7))
    add(track, .8, .45 * grain(rng, 180, 1510, .42, 14))
    add(track, 1.1 + .3 * take, ring(WOOD, 1.3, 1.015 - .026 * take))
    add(track, 4, .39 * grain(rng, 67, 345, 2, 28))
    add(track, 7 + 2 * take, ring(SIGNET, .13))
    add(track, 8 + 2 * take, .18 * grain(rng, 1180, 7900, .1, 2.7))

    # Wax compresses in little catches, then clings as the seal lifts.
    release = 187 + take * 13
    for center, width, count in [(28, 13, 30), (release - 15, 10, 24)]:
        for start in rng.normal(center, width, count):
            high = rng.uniform(1200, 5500)
            add(track, max(1, start), rng.uniform(.013, .07) *
                grain(rng, high * .43, high, .18, rng.uniform(.5, 3)))
    add(track, release - 42, .09 * grain(rng, 435, 1970, 24, 33))
    # The little pockets at the edge let go in a ragged, accelerating sequence.
    for start in (-28, -19, -11, -7, -4, -1, 0, 3, 9):
        add(track, release + start, .11 * grain(rng, 960, 5310, .07, 1.3))
    add(track, release, -.11 * ring(WOOD[2:], .6, 1.08))
    add(track, release + 2, .135 * grain(rng, 170, 978, .24, 9))
    add(track, release + 7, .11 * ring(SIGNET, .38))
    # As the binding flexes, the edges of the pages rub against the leather.
    add(track, 11, .14 * grain(rng, 550, 3870, 9, 24))
    for start in [41, 53, 68, 84, 108]:
        add(track, start, .046 * grain(rng, 310, 1530, .9, 7))
    return track


def tap():
    rng = np.random.default_rng(614)
    track = np.zeros_like(time(125))
    # A pen tip strikes the sheet, slips a fraction, and comes to rest.
    nib = [(1861, .18, 10), (3297, .12, 16), (4762, -.1, 8), (7089, .07, 6)]
    add(track, 0, .37 * grain(rng, 820, 7520, .12, 2.9))
    add(track, .2, ring(nib, .13))
    add(track, .45, .42 * ring(WOOD[3:], .47, 1.12))
    add(track, 1, .33 * grain(rng, 330, 1820, .24, 8))
    add(track, 5, .18 * grain(rng, 1080, 5980, 7, 14))
    add(track, 14, .15 * ring(nib, .22))
    return track


def render(name, dry):
    # A few close, muffled reflections in the same small room.
    sound = dry.copy()
    bounce = signal.sosfilt(signal.butter(2, 3400, fs=RATE, output='sos'), dry)
    for delay, gain in [(3.9, .15), (8.2, -.11), (13.6, .09), (19.5, .065), (33.8, -.04)]:
        add(sound, delay, gain * bounce)
    sound = np.tanh(sound * .62)
    sound = signal.sosfilt(signal.butter(2, 52, 'highpass', fs=RATE, output='sos'), sound)
    sound[-720:] *= np.linspace(1, 0, 720)
    sound *= 10 ** (-4 / 20) / np.max(np.abs(sound))
    wavfile.write(OUTPUT / f"{name}.wav", RATE, np.rint(sound * 32767).astype(np.int16))


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    render("Stamp1", stamp(0))
    render("Stamp2", stamp(1))
    render("Tap", tap())
