"""Lanterns on the River · three variations of one 64-bar air in 6/8."""
from pathlib import Path
import re
import subprocess
import sys

import numpy as np
import soundfile as sf

sys.path.insert(0, str(Path(__file__).resolve().parent))
from instruments import RATE, note, hall

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parent / 'Unity/Assets/Guild/Resources/Music'
UNIT = .32  # eighth note
BAR = 6*UNIT
SIZE = round(RATE*64*BAR)
# Bass, then four open-voiced strings. B natural in G gives the air its Dorian lift.
CHORDS = dict(d=(38, 50, 57, 65, 69), b=(34, 53, 58, 62, 69),
              f=(41, 53, 60, 65, 69), c=(36, 48, 55, 64, 67),
              g=(31, 50, 55, 62, 70), G=(31, 50, 55, 62, 71),
              a=(33, 52, 57, 60, 67), s=(33, 52, 57, 62, 67),
              x=(36, 52, 57, 60, 65), e=(40, 52, 55, 62, 67))
CHANGES = ['dbfcGbds', 'dbxcgbcd', 'fcbdfGcs', 'dbfegbcs',
           'gbdfgcbs', 'dbfcGbdc', 'bfcdgbcs', 'dbxcgbds']
# Each pair gives the eighth-note offset and concert pitch. A dash is a breath.
AIR = [
    '0D 3F 5G|0A 4F|0c 3A 5G|0E 4D|0G 3B 5A|0F 3D|0E 2F 3D|-',
    '0D 2E 3F 5G|0A 3F 4A|0c 3d 5c|0G 4E|0D 3G 5A|0b 3A 5F|0G 2E 3C 5E|0D',
    '0A 3c 5d|0e 3d 5c|0d 3A|0F 4G|0A 2G 3F 5A|0B 3d|0c 2A 3G|0E',
    '0F 3A|0d 3c 4A|0c 2A 3F|0G 4E|0D 3G|0F 3D 5F|0E 3G|0A',
    '0b 3A 5G|0F 3D|0A 3F|0C 4F|0G 2A 3b 5d|0c 3G|0A 2G 3F|0E 5A',
    '0d 3A 5G|0F 3A|0c 2d 3f 5e|0c 3G|0B 3d 5B|0b 3A 5F|0D 3F 5A|0G 4E',
    '0F 3D|0C 3F 5G|0E 3G|0A 4F|0G 3D|0F 2G 3A|0G 3E|-',
    '0D 3F 5G|0A 4F|0c 3A 5G|0E 4C|0D 3G|0F 3D 5C|0D|-'
]
PITCH = dict(zip('CDEFGAbBcdef', [60,62,64,65,67,69,70,71,72,74,76,77]))
LEVEL = dict(Journal=-20, Training=-18.5, Combat=-16.5)


def compose(title):
    quiet = title == 'Journal'
    fight = title == 'Combat'
    rng = np.random.default_rng(724 + len(title))
    dry = np.zeros((2, SIZE), 'f')
    send = np.zeros_like(dry)

    def play(voice, offset, pitch, gain, pan=0, length=0, room=.23):
        start = round((bar*BAR + offset*UNIT + rng.uniform(-.012, .012))*RATE) % SIZE
        take = rng.integers(0, 3) if voice in ('war','skin','lute','bow') else 0
        mono = note(voice, pitch, round(length*UNIT*1000), int(take))
        volume = gain*strength*rng.uniform(.92, 1.08)
        for channel, balance in enumerate((1-pan, 1+pan)):
            y = mono * (volume*np.sqrt(balance))
            for bus, level in [(dry, 1), (send, room)]:
                k = min(SIZE-start, len(y))
                bus[channel, start:start+k] += y[:k]*level
                bus[channel, :len(y)-k] += y[k:]*level

    for section, changes in enumerate(CHANGES):
        melody = AIR[section].split('|')
        assert len(changes) == len(melody) == 8
        for i, harmony in enumerate(changes):
            bar = 8*section + i
            bass, low, mid, high, top = chord = CHORDS[harmony]
            strength = [1, .94, 1.05, .88, .87, 1.07, .94, .91][section]
            strength *= [1, .96, 1.03, .91, 1.04, 1.07, 1, .91][i]
            # Voice leading remains fixed while the desks and articulations change.
            for j, pitch in enumerate(chord):
                if quiet and (j == 4 or (j == 2 and section in (0, 3, 6))):
                    continue
                if fight and j == 0:
                    play('strings', -.35, pitch, .16, .04, 6.4)
                play('strings', -.47+j*.06, pitch,
                     [.084,.048,.042,.038,.031][j]*(1.72 if fight else .8 if quiet else 1),
                     [.05,.38,-.48,.55,-.63][j], 6.27, .29)

            # The opening call D–F–G–A returns an octave higher in the sixth phrase.
            line = [(int(a), PITCH[b]) for a,b in re.findall(r'(\d)(.)', melody[i])]
            for idx, (at, key) in enumerate(line):
                length = (line[idx+1][0] if idx+1<len(line) else 5.9) - at
                accent = 1 if at==0 else .87 if at==3 else .68
                if fight:
                    if length >= 1.8:
                        play('horn', at-.16, key-12, .186*accent, -.18, length, .29)
                    if section in (2, 5, 7) or i < 4:
                        play('strings', at-.31, key, .11*accent, .28, length+.27, .32)
                elif quiet:
                    if section in (1, 4, 7) and i not in (3, 7):
                        play('flute', at+.09, key, .134*accent, .17, length, .42)
                    else:
                        play('harp', at+.05, key+12, .224*accent, .28, room=.31)
                elif section in (3, 6) or i == 7:
                    play('lute', at+.06, key+12, .316*accent, .19, room=.27)
                else:
                    if at == 0 and i in (2, 5) and section in (1, 2, 5):
                        play('flute', -.31, key-2, .115, .21, .31, .28)
                    play('flute', at+.02, key, .215*accent, .2, length, .35)

            if quiet:
                pattern = [(0, low), (1, mid), (3, high)] if i%2==0 else [(0, low), (2, high), (4, mid)]
                if section in (2, 5):
                    pattern += [(5, top)]
                if i==7:
                    pattern = [(0, low), (.21, mid), (.46, high), (.68, top)]
                for at, key in pattern:
                    play('harp', at, key, .184 if at==0 else .123, -.34, room=.28)
            elif not fight:
                # Light 6/8 dance with a second lute answering the downbeat.
                for at, key, v in [(0,low,.33), (1,mid,.16), (2,high,.22),
                                   (3,mid,.28), (4,top,.16), (5,high,.19)]:
                    if (i==7 and at>3) or (section in (3, 6) and at in (1, 4)):
                        continue
                    play('lute', at, key, v, -.39, room=.17)
                play('harp', 0, bass+12, .26, .25)
                for at in ([2, 3.09, 5] if i%2 else [2, 3.09]):
                    play('harp', at, top if at!=5 else high, .10, .5)
                if section != 6 or i>=4:
                    play('skin', 0, 43, .17, -.07)
                    play('skin', 3, 51, .102, .13)
                    if i%2:
                        play('skin', 4.5, 54, .058, .25)
                if i in (3,7):
                    for at, key in enumerate([high, top, mid+12, high+12]):
                        play('harp', 3+.59*at, key, .105, .47, room=.36)
            else:
                # Half-time company drums against running lower strings.
                for at in range(6):
                    key = [low, mid, low, high, mid, low][at]
                    play('bow', at, key, .264 if at%3==0 else .155, -.42, .96, .15)
                    if section in (0, 2, 5, 7) and at in (1, 2, 4, 5):
                        play('bow', at+.5, mid+12, .102, .5, .63)
                play('war', 0, 30, .75, 0, room=.18)
                play('war', .056, 42, .4, .42)
                for at in ([2, 3, 5] if i%2 else [2.5, 3]):
                    play('war', at, 37 if at==3 else 45, .51 if at==3 else .28, -.29)
                if i in (3, 7):
                    for at in [4, 4.5, 5.5]:
                        play('war', at, 47, .16+.07*(at-4), .43)
                vowel = 'oh' if section in (1, 3, 6) or i==7 else 'ah'
                for j, key in enumerate([low, mid, high, top]):
                    play(vowel, -.36+j*.09, key, [.105,.127,.146,.118][j],
                         [-.51,.4,-.23,.59][j], 6.1, .38)
                if section in (0, 2, 4, 5, 7):
                    play('ah', .08, high+12, .087, -.3, 4.6, .41)
                elif i%2 == 0:
                    for at in (0, 3):
                        play('oh', at, mid, .152, .1, 1.31, .36)
                if section in (2, 5) or i in (0, 4):
                    play('horn', 0, low, .105, .37, 4.6)
    return hall(dry, send)


def loudness(path):
    result = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', str(path),
                             '-af', 'ebur128=peak=true', '-f', 'null', '-'],
                            capture_output=True, check=True)
    return float(re.findall(rb'I:\s+(-?[\d.]+) LUFS', result.stderr)[-1])


def render(title):
    master = HERE / (title+'.wav')
    audio = compose(title)
    audio = np.tanh(audio * (.46 if title=='Combat' else .84))
    sf.write(master, audio, RATE, subtype='PCM_24')
    audio *= 10 ** ((LEVEL[title]-loudness(master))/20)
    assert np.isfinite(audio).all() and np.max(abs(audio)) < .94
    sf.write(master, audio, RATE, subtype='PCM_24')
    ASSETS.mkdir(exist_ok=True)
    path = ASSETS / (title+'.ogg')
    subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', str(master),
                    '-c:a', 'libvorbis', '-q:a', '6', str(path)], check=True)
    decoded, sr = sf.read(path, dtype='float32')
    assert sr == RATE and decoded.shape == (SIZE, 2)
    seam = np.max(abs(decoded[0]-decoded[-1]))
    assert seam < .03 and np.max(abs(decoded)) < .98
    print(title, len(decoded)/sr, 'seconds', loudness(path), 'LUFS',
          'peak', np.max(abs(decoded)), 'seam', seam, flush=True)


def preview():
    # Four eight-bar phrases. Open and close on the book, like a trip to the board.
    n = SIZE//2
    mix = np.zeros((n, 2), 'f')
    for i, title in enumerate(['Journal', 'Training', 'Combat', 'Journal']):
        take, sr = sf.read(HERE / (title+'.wav'), frames=n, dtype='float32')
        assert sr == RATE
        t = np.arange(n)/sr - i*8*BAR
        fade = np.clip(np.minimum(t+.825, 8*BAR+.825-t)/1.65, 0, 1)
        mix += take * np.sqrt(fade*fade*(3-2*fade))[:, None]
    mix[:RATE] *= np.linspace(0, 1, RATE)[:, None]
    mix[-3*RATE:] *= np.linspace(1, 0, 3*RATE)[:, None]
    subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'f32le', '-ar', str(RATE),
                    '-ac', '2', '-i', '-', '-metadata', 'title=Lanterns on the River',
                    '-metadata', 'album=Adventurers’ Guild', '-b:a', '256k',
                    str(HERE/'Lanterns-on-the-River.mp3')], input=mix.tobytes(), check=True)


if __name__ == '__main__':
    for track in sys.argv[1:] or LEVEL:
        render(track)
    if len(sys.argv) == 1 or all((HERE/(t+'.wav')).exists() for t in LEVEL):
        preview()
