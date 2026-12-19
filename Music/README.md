# Lanterns on the River

[Listen to the one-minute suite](Lanterns-on-the-River.mp3). The harp opens with D–F–G–A. At 0:15 a wooden flute takes up the call in the yard. At 0:31 the horns take it down an octave against a wordless choir. The book opens again at 0:46.

| Arrangement | Where it plays | Integrated level |
| --- | --- | --- |
| [Journal](../Unity/Assets/Guild/Resources/Music/Journal.ogg) | Title, reading, planning and the road | −20 LUFS |
| [Training](../Unity/Assets/Guild/Resources/Music/Training.ogg) | The whole courtyard and the Training chapter | −18.5 LUFS |
| [Combat](../Unity/Assets/Guild/Resources/Music/Combat.ogg) | Watching a fight in the clearing | −16.5 LUFS |

The three 48 kHz stereo loops share 64 bars in 6/8, each 122.88 seconds long. Each wraps the instrument releases and the room reflections into the opening. Unity starts the three recordings together, keeps them compressed in memory and crossfades over 1.65 seconds. At 100% the game uses 36% linear gain to leave space for the book and dice.

Use **Settings → Music** to preview a level and **Apply** to save it. **Page sounds → Off** silences the binding and paper. **Book & dice** still controls the remaining effects.

## Down, Down, Down, Down the Mitten

**Official game song, approved in G91.** Keep the MittenSong recording and its vocal credit. [SHA-256 checksums](Down-the-Mitten.sha256) identify the approved listening files, Unity loop and nine stems. The local recovery archive `Music/Approved/Down-the-Mitten-G91.zip` also includes the 24-bit master.

[Final chorus, 26 seconds](Mitten-Chorus.mp3) · [Full pause anthem](Down-the-Mitten.mp3) · [Unity loop](../Unity/Assets/Guild/Resources/Music/Pause.ogg)

The lead hums over fingerpicked harp, then sings “Down, down, down, down the Mitten” at 0:07. The choir joins her an octave below and grows stronger at 0:13. Listen for two little collar bells after the name. Brass, drums and rising strings carry the full choir into the last chorus at 1:41. The lead returns quietly at 2:08 to close the 2:14.40 loop.

Open the pause menu, press Space in the courtyard or pause a fight. The anthem starts from the wave swell and continues through pause settings. A quick reversal during a fade keeps the phrase intact. The three arrangements underneath keep their place on the shared timeline. Reading the journal brings back the quiet score, even with the clock stopped. Automatic stops such as **Next block** leave the normal music playing.

## Reproduce the audio

Run from the project root with Python, NumPy, SciPy, SoundFile and FFmpeg with libvorbis and MP3 encoding available. All instruments, voices and reflections are synthesized in this directory.

```powershell
python -I -B Music/riverside.py
python -I -B Music/pause.py
python -I -B tools/folio_paper.py
```

The first command regenerates the suite and its three loops. The second writes an anthem preview to `Music/cache/preview` so the approved files stay intact. The third recreates five paper and binding cues. The four 24-bit masters are local and ignored by Git. The player needs only the imported Unity resources.

### Vocal production

Vocals by [CHiAKi (DiffSinger)](https://chiaki.ch/en/character/chiaki), voicebank v1.8.1. The soloist has a wordless pickup and four readings of the refrain. Sixteen more synthesized performances form four backing sections. Each singer varies the note lengths, pitch slides, vibrato and dynamics. The backing parts ease off on “Mitten” so the name comes through. The nine FLAC stems let you rebuild the mix offline. The reference track informed the arrangement and phrasing. No audio from it was used.

To regenerate the stems, use Python 3.11+ with ONNX Runtime (tested with 1.23.2). Save the original [Chiaki.zip](https://huggingface.co/chiakic/chiaki-diffsinger) v1.8.1 in `Music/cache`. Run `python -X utf8 -B Music/choir_source.py` followed by `python -I -B Music/river_choir.py` before rendering the anthem. The first script checks the archive hash. Keep the voicebank in the local cache and retain the vocal credit when sharing the song. Only the finished loop and the credits go into the player.

For a Windows player test run GuildWeek.exe with `-guildSmoke -guildMusic` in a writable build folder. Add `-guildAnthem` to capture an entire extra pass of the anthem and check the loop while the game clock stays frozen. The test exercises the courtyard, book, a real expedition, rapid navigation and the two mute settings. It saves Music.f32 and MusicSettings.png under GuildWeek_Data. The log reports the capture sample rate. The existing `-guildSmoke -guildScreens -guildAudio` test isolates the book effects for cue counting.
