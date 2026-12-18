"""Render a pair of hand-sized dice rolls on the oak table. Requires NumPy."""
from pathlib import Path
import wave
import numpy as np

RATE = 48000
OUT = Path(__file__).resolve().parents[1] / "Unity/Assets/Guild/Resources/BookSounds"


def roll(take, impacts):
    rng = np.random.default_rng(take)
    samples = np.zeros(round(RATE * .34))
    for i, ms in enumerate(impacts):
        j = round(ms * RATE / 1000)
        t = np.arange(len(samples)-j) / RATE
        # Each facet contacts the table more briefly as the die comes to rest.
        pitch = rng.uniform(.87, 1.16)
        click = rng.standard_normal(len(t))*np.exp(-t/.0018)*.4
        for hz, decay, gain in [(170, .021, .36), (371, .014, .36), (820, .009, .39),
                                (1612, .006, .29), (3340, .005, .24), (5175, .003, .14)]:
            f = hz if hz < 400 else hz*pitch
            click += gain*np.sin(2*np.pi*f*t)*np.exp(-t/decay)
        samples[j:] += click * np.minimum(1,t*13000) * (.83**i) * rng.uniform(.8,1.1)
    with wave.open(str(OUT / f"Die{take}.wav"), "wb") as w:
        w.setparams((1, 2, RATE, 0, "NONE", ""))
        w.writeframes(np.rint(samples * 21000 / np.max(np.abs(samples))).astype("<i2").tobytes())


if __name__ == "__main__":
    roll(1, [0, 81, 136, 182, 219, 239, 257, 269])
    roll(2, [0, 66, 127, 168, 205, 236, 253, 264, 272])
