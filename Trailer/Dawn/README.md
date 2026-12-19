# Seal for Dawn

[Watch the trailer on YouTube](https://www.youtube.com/watch?v=9v-fAchqYy4) or open `docs/prototype-0.2/index.html` locally and expand **Watch Seal for Dawn**. The 60-second master `Unity/Logs/DawnTrailer/Seal-for-Dawn.mp4` has selectable English captions. A sidecar `Seal-for-Dawn.en.srt` sits beside it. The 30-second original `Trailer/Adventurers-Guild.mp4` is unchanged.

| Time | Sequence |
| --- | --- |
| 0–7 s | Fly over Riverside and turn from the map to Monday’s roster and Mira’s character sheet. |
| 7–16 s | Plan and seal a Warding session. Watch Mira cast and Milos practise with his shield. |
| 16–24 s | Check paid work, seal a Timber order and see the axe and appraisal animations. |
| 24–33 s | Show Tara’s F2 playtest controls and turn the Ranger through the Kaede change. |
| 33–42 s | Pick Crossfire, swap Tara for Vuk, seal the orders for dawn and cross the bridge. |
| 42–52 s | Enter the battlefield. Watch four selected actions from the same autonomous fight. |
| 52–60 s | Return to the G38 crest, release gag and original closing voice takes. |

## What the film shows

The footage uses the G139 Windows player, approved as Latest in G140. The shoot instruments the verified matching Testing copy. Close-ups, lighting, the spinning pose, the four-person bridge walk, depth of field, editorial time cuts, highlights and impact effects are specific to the film. The appearance change is a temporary F2 feature. Journal orders, the seal and the battle use real game code. Training and work are separate examples of a Monday plan. Combat advances through the same fight to turns 2, 5, 10 and 14, numbered from zero.

This is a local prototype preview. Check asset permissions before publishing. The game’s [asset credits](../../Unity/Assets/Guild/Resources/Courtyard/Credits.txt) are embedded in the MP4 comment. See the [environment notes](../../docs/planning/ENVIRONMENT-ASSETS.md) for the private kits. The bridge and Crossfire use their approved game versions. The original score is [The Oath at Dawn](Score/score.wav). The narrator uses the original [Kokoro-82M stock blend](../Voice/narrate.py). Foley includes the game’s BookSounds recordings and original synthesized effects.

## Reproducing the edit

Use the matching December 19 G139 source, including the presentation and local art changes present at filming. Git revision 84b9e87 alone lacks those working files. The shoot requires the approved 206-file manifest and identical Latest and Testing players. If either player has since changed, use the existing footage for editing. Keep the newer builds intact.

Use the Windows dependencies from the [first cut](../README.md), recent FFmpeg with filter script support, and the supplied audio stems. From the project root, the first two commands check the players and record fresh footage on an isolated desktop. The last two rebuild the edit using the latest complete shoot under Unity/Logs/DawnTrailer.

~~~powershell
python -I -B Trailer/Dawn/prepare.py --check
./Trailer/Dawn/shoot.ps1 -Film
python -I -B Trailer/Dawn/mix.py
python -I -B Trailer/Dawn/render.py
~~~

Without -Film the shoot produces samples. It backs up the Testing presentation DLL in the timestamped log, runs the camera on a temporary campaign, restores the DLL and rechecks the complete manifest. Latest and Stable receive no writes. The footage includes an extra pass of the rotating model for selective focus. The camera and the script are specific to this capture. Do not promote a camera run to Latest.

To regenerate the music or narration separately, run `python -I -B Trailer/Dawn/Score/score.py` or `python -B -X utf8 Trailer/Dawn/Voice/dawn.py`. The voice generator uses the existing local G38 model cache.
