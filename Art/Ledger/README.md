# Riverside guild ledger · G116

The private Blender study opens the guild ledger and turns two pages over five seconds. Frame 1 shows the brass crest. Inspect the company at 54, the postings at 78 and the final spread at 116. The chapter entries and the heraldry are illustrative. The ledger reads no save data.

The owner's local `gravity-falls-mystery-journal-low-poly/source/GF_Book1.zip` supplies `GF_Book1/BooksNo1.fbx`. The study reuses both boards, the spine and twelve leaves from the closed book. Each carries its source mesh ID. The animated hinges, leaf curls, lettering, printed spreads, oxblood leather and crest are new. The crest depicts sunrise over the river gate. The original archive stays unchanged. Author and redistribution permissions remain unverified. Keep derived assets local.

## Rebuild

Run from the project root on Windows with Python, NumPy, Pillow, Georgia, Blender 5.3, OptiX and FFmpeg. Output stays in the ignored `Unity/Logs/Ledger` folder. The final pass replaces the generated Blender file and cover still. The movie pass renders frames there. The preview has no audio.

```powershell
python -I -B Art/Ledger/leaves.py
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Ledger/ledger.py -- final
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 Unity/Logs/Ledger/Guild-Ledger.blend --python Art/Ledger/check.py
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Ledger/ledger.py -- movie
ffmpeg.exe -v error -framerate 24 -i Unity/Logs/Ledger/Frames/leaf-%04d.png -c:v libx264 -pix_fmt yuv420p -crf 15 -movflags +faststart Unity/Logs/Ledger/Guild-Ledger.mp4
```

The saved-file check covers embedded page art, frame count, final board and leaf angles, and framing of adapted geometry throughout playback. Page turns use keyframes and shape keys. They have no physical paper simulation.
