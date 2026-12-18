"""Collect the Blender export palettes for the Unity player."""
import json
from pathlib import Path

art = Path(__file__).resolve().parent
out = art.parent/'Unity/Assets/Guild/Resources/Courtyard/Paints.txt'
colors = {}
for path in sorted(art.glob('*/palette.json')):
    for name, rgb in json.loads(path.read_text()).items():
        assert name not in colors
        colors[name] = bytes(rgb).hex()
out.write_text(''.join(f'{key} #{value}\n' for key,value in colors.items()))
