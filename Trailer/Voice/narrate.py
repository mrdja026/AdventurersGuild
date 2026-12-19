"""Local Adventurers' Guild trailer narration, cut G38.

Run with Python 3.12, numpy, scipy, soundfile and onnxruntime. Downloads only
the model, vocabulary and stock voice parameters into ./cache on first run.
Kokoro-82M by hexgrad, v1.0 ONNX conversion by onnx-community (Apache-2.0)
https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX
"""
from hashlib import sha256
from pathlib import Path
from urllib.request import urlretrieve
import json
import numpy as np
import onnxruntime as ort
from scipy import signal
import soundfile as sf

ROOT = Path(__file__).resolve().parent
CACHE = ROOT / "cache"
REMOTE = "https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/resolve/main/"
RATE = 48000
SHA256 = {
    "model_quantized.onnx": "fbae9257e1e05ffc727e951ef9b9c98418e6d79f1c9b6b13bd59f5c9028a1478",
    "tokenizer.json": "77a02c8e164413299b4b4c403b14f8e0e1c1b727db4d46a09d6327b861060a34",
    "bm_george.bin": "c4b235a4c1f2cd3b939fed08b899ce9385638b763f7b73a59616c4fc9bd6c9bc",
    "bm_fable.bin": "f889083196807b4adb15e9204252165f503b8d33d3982e681c52443c49d798f1",
}

# Hand-scored phonemes, pauses, stresses and pace per take. Last one is an aside.
LINES = [
    ("Every legend starts somewhere.", "ˈɛvɹi lˈɛʤənd... stˈɑːts sˈʌmwɛə.", .90, 3.6),
    ("Yours starts on Monday.", "jˈɔːz... stˈɑːts ɒn mˈʌndA.", .90, 2.9),
    ("Six adventurers.", "sˈɪks ɐdvˈɛnʧəɹəz.", .88, 2.2),
    ("One shift to earn their keep.", "wˈʌn ʃˈɪft, tʊ ˈɜːn ðɛə kˈiːp.", .91, 3.0),
    ("One more to sharpen their skills.", "wˈʌn mˈɔː, tə ʃˈɑːpən ðɛə skˈɪlz.", .90, 3.4),
    ("Adventurers’ Guild.", "ɐdvˈɛnʧəɹəz ɡˈɪld.", .83, 2.6),
    ("Coming soon.", "kˈʌmɪŋ... sˈuːn.", .83, 2.2),
    ("Prolly never.", "pɹˈɒli nˈɛvə.", 1.07, 1.65),
]


def fetch(asset):
    CACHE.mkdir(exist_ok=True)
    path = CACHE / Path(asset).name
    if not path.exists():
        temp = path.with_suffix(".part")
        urlretrieve(REMOTE + asset, temp)
        temp.replace(path)
    if sha256(path.read_bytes()).hexdigest() != SHA256[path.name]:
        raise ValueError(f"Unexpected {path.name} version in {CACHE}")
    return path


def voice(name):
    return np.fromfile(fetch("voices/" + name + ".bin"), np.float32).reshape(-1, 256)


def synthesise(model, vocab, style, phones, speed):
    inputs = {
        "input_ids": np.array([[vocab[c] for c in "$" + phones + "$"]], np.int64),
        "style": style[[len(phones)-1]],
        "speed": np.array([speed], np.float32),
    }
    return model.run(None, inputs)[0].flatten()


def edit(raw, pitch, maximum):
    # A modest tape slowdown. Preserve the sibilants of "Six" and "shift".
    active = np.flatnonzero(abs(raw) > np.max(abs(raw)) * .005)
    cut = raw[max(0, active[0]-1200):active[-1]+2200]
    y = signal.resample_poly(cut.astype(float), 200, pitch)
    if len(y) / RATE > maximum:
        raise ValueError("Take exceeds time slot. Raise the pace.")
    y = signal.sosfilt(signal.butter(2, 53, "high", fs=RATE, output="sos"), y)
    y[:540] *= np.linspace(0, 1, 540)
    y[-960:] *= np.linspace(1, 0, 960)
    return y / np.max(abs(y)) * .75


def main():
    options = ort.SessionOptions()
    options.intra_op_num_threads = 4
    model = ort.InferenceSession(str(fetch("onnx/model_quantized.onnx")), options, providers=["CPUExecutionProvider"])
    vocab = json.loads(fetch("tokenizer.json").read_text(encoding="utf-8"))["model"]["vocab"]
    style = .90 * voice("bm_george") + .10 * voice("bm_fable")
    for n, (line, phones, pace, limit) in enumerate(LINES, start=1):
        take = synthesise(model, vocab, style, phones, pace)
        result = edit(take, 86 if n != 8 else 97, limit)
        print(f"{n:02}  {len(result)/RATE:.3f}s  {line}")
        sf.write(ROOT / f"{n:02}.wav", result, RATE, subtype="PCM_24")


if __name__ == "__main__":
    main()
