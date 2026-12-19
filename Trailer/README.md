# Adventurers’ Guild · Monday

Play [the 30-second teaser](Adventurers-Guild.mp4). The MP4 contains optional English captions. [A separate SRT](Adventurers-Guild.en.srt) is also available.

The film uses the working title and the playable Skills courtyard. The camera follows one Monday from Vuk’s weekly plan through paid work, Next block, practice and accelerated time. Watch for the treasury changing from 8 silver to 1 gold, 4 silver and 6 copper when the shift settles. The choice of shots, moving sunlight, camera positions, editorial pointer, highlights, sound design and closing crest belong to the trailer. They do not change the player.

## Credits

- Game footage from the project’s Unity Windows player. [Courtyard credits](../Unity/Assets/Guild/Resources/Courtyard/Credits.txt) are also embedded in the MP4 comment. Retain attribution with copies or in a hosting description if a platform strips metadata.
- [Medieval Training Grounds – Game Environment](https://sketchfab.com/3d-models/fb33049c7eb948a8ba5ce7a33603b902) by heathermichno and [Medieval Training Grounds Asset Collection](https://sketchfab.com/3d-models/b8b805f4b11f4c20b6c9aae00a0b33ca) by Scott VanArsdale (vanart), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Separated, converted, rescaled and re-shaded for the courtyard.
- Original synthesized score [The Fourth Bell](Score/score.wav). Music and effects were rendered from code. No film audio or music samples were used.
- Synthetic English narration with [Kokoro-82M v1.0](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX) by hexgrad, ONNX conversion by onnx-community. Stock voices bm_george and bm_fable. The model stays outside the tracked files.

## Rebuild locally

Use Windows, Git revision f99153e, .NET SDK, Python 3.12 with NumPy, SciPy, soundfile, OpenCV and Pillow, the standard Windows fonts used in cut.py, and FFmpeg with libx264. The existing camera copy under `Trailer/work/camera` is reusable. If it is missing, first build the matching Skills revision f99153e into `Unity/Builds/Testing`. Keep Latest and Stable unchanged. Run these commands in PowerShell from the repository root.

~~~powershell
python -I -B Trailer/prepare.py
./Trailer/shoot.ps1 -Film
python -I -B Trailer/mix.py
python -I -B Trailer/cut.py
ffprobe -v error -show_entries stream=codec_name,duration,nb_frames Trailer/Adventurers-Guild.mp4
ffmpeg -v error -xerror -i Trailer/Adventurers-Guild.mp4 -map 0:v -map 0:a -f null -
~~~

The first step compiles the camera into a disposable copy of the matching Windows player under Trailer/work. The shoot uses a separate desktop and the game's isolated test mode. Running without -Film captures sample frames only. Use a full shoot before exporting. The copied player, camera log, frames, model cache and mix intermediate stay ignored.

The supplied audio stems are sufficient for the edit. To regenerate them, run `python -I -B Trailer/Score/score.py` and `python -X utf8 Trailer/Voice/narrate.py` before mixing. Narration regeneration also requires onnxruntime and downloads the model and stock voice data on first use.
