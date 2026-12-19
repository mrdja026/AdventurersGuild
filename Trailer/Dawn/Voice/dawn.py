"""Render the twelve G144 lines using the G38 narrator. Run python -B dawn.py.

Uses the existing Trailer/Voice/cache read-only. Requires the G38 model,
voice profiles, vocabulary and Python dependencies listed in Voice/narrate.py.
Model: hexgrad Kokoro-82M v1.0, ONNX by onnx-community (Apache-2.0).
"""
import json
import sys
from hashlib import sha256
from pathlib import Path

import numpy as np
import onnxruntime as ort
import soundfile as sf

ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT.parents[1] / "Voice"))
import narrate

# Spoken text, manually marked stress and pauses, voice pace, maximum seconds.
LINES = [
    ("Before the first sword is drawn…", "bɪfˈɔː ðə fˈɜːst sˈɔːd ɪz dɹˈɔːn...", .86, 3.6),
    ("Someone has to fill out the paperwork.", "sˈʌmwʌn hæz tə fˈɪl ˈWt ðə pˈApəwˌɜːk.", .98, 3.9),
    ("Choose what they learn.", "ʧˈuːz wɒt ðA lˈɜːn.", .87, 2.9),
    ("Give them time to master it.", "ɡˈɪv ðəm tˈIm, tə mˈɑːstəɹ ɪt.", .90, 3.4),
    ("Even heroes have bills to pay.", "ˈiːvən hˈɪəɹQz hæv bˈɪlz tə pˈA.", .92, 3.8),
    ("And when the time comes…", "ænd wɛn ðə tˈIm kˈʌmz...", .87, 3.1),
    ("Let them look the part.", "lˈɛt ðəm lˈʊk ðə pˈɑːt.", .88, 2.9),
    ("Four names. One lantern.", "fˈɔː nˈAmz. wˈʌn lˈæntən.", .87, 3.5),
    ("Seal the orders.", "sˈiːl ði ˈɔːdəz.", .86, 2.45),
    ("At dawn, they march.", "æt dˈɔːn, ðA mˈɑːʧ.", .86, 2.8),
    ("From here on…", "fɹəm hˈɪəɹ ˈɒn,", .91, 2.0),
    ("the choices are theirs.", "ðə ʧˈYsɪz ə ðˈɛəz.", .95, 2.55),
]


def main():
    cache = narrate.CACHE
    for name, digest in narrate.SHA256.items():
        if sha256((cache / name).read_bytes()).hexdigest() != digest:
            raise ValueError(f"Unexpected narrator asset {name}")
    options = ort.SessionOptions()
    options.intra_op_num_threads = 4
    model = ort.InferenceSession(str(cache / "model_quantized.onnx"), options, providers=["CPUExecutionProvider"])
    vocab = json.loads((cache / "tokenizer.json").read_text(encoding="utf-8"))["model"]["vocab"]
    george = np.fromfile(cache / "bm_george.bin", np.float32).reshape(-1, 256)
    fable = np.fromfile(cache / "bm_fable.bin", np.float32).reshape(-1, 256)
    style = .90 * george + .10 * fable
    for n, (line, phones, pace, limit) in enumerate(LINES, 1):
        if sys.argv[1:] and f"{n:02}" not in sys.argv[1:]:
            continue
        take = narrate.synthesise(model, vocab, style, phones, pace)
        result = narrate.edit(take, 86, limit)
        if n == 11:
            # End on the nasal of "on" before a spurious sibilant.
            result = result[:int(1.30 * narrate.RATE)]
            fade = int(.08 * narrate.RATE)
            result[-fade:] *= np.linspace(1, 0, fade)
        print(f"{n:02}  {len(result)/narrate.RATE:.3f}s  {line}", flush=True)
        sf.write(ROOT / f"{n:02}.wav", result, narrate.RATE, subtype="PCM_24")


if __name__ == "__main__":
    main()
