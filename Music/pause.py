"""Down the Mitten. An original 40-bar pause ballad in D minor."""
from functools import cache
from pathlib import Path
import subprocess
import sys
import numpy as np
import soundfile as sf
from scipy import signal

sys.path.insert(0, str(Path(__file__).resolve().parent))
from instruments import RATE, TAU, note, hall, clock, band, envelope, unit
from river_choir import BEAT, choir
from riverside import HERE, loudness

SIZE = round(160*BEAT*RATE)
# Each symbol rings for two beats. Lower strings mostly hold open fifths.
CHORDS = dict(d=(38,45,53,57,62), c=(36,43,52,55,60), b=(34,41,50,53,58),
              a=(33,40,50,53,57), g=(31,43,50,55,58), f=(41,48,53,57,60),
              s=(33,40,50,55,57), h=(33,40,49,52,57), x=(36,45,53,57,60))
CHANGES = [
    'dxbg','dxbd','dcba','bgsh',
    'dfcg','bgss','dxbd','dcba',
    'bfcs','gbsh','dfcb','dxbd',
    'bgfc','gbsh','dcba','dxbd',
    'dxbd','bfcs','gbad','dxbd'
]
# A lone humming pickup, then a lead supported by the low choir.
REFRAINS = {1:'solo',2:'reply',6:'rise',7:'low',11:'air',
            14:'low',15:'full',16:'crest',19:'close'}
# Original rising countertheme. Phrase ends leave room for the next intake.
CALLS = {
    3: [(0,62,1.39),(1.5,65,.44),(2,67,1.86),(4,64,1.35),(5.5,62,.4),(6,61,1.61)],
    4: [(0,62,1.85),(2,69,1.32),(3.5,72,.41),(4,67,2.2),(6.5,65,1.2)],
    5: [(0,65,1.53),(2,62,1.48),(4,64,2.36)],
    8: [(0,65,1.31),(1.5,69,.44),(2,72,1.74),(4,76,1.84),(6,74,1.4)],
    9: [(0,70,1.89),(2,69,1.37),(3.5,65,.39),(4,64,1.3),(5.5,62,.35),(6,61,1.4)],
    10:[(0,62,1.7),(2,60,1.45),(4,55,1.34),(6,53,1.6)],
    12:[(0,62,1.38),(1.5,65,.4),(2,67,1.45),(4,69,1.84),(6,72,1.42)],
    13:[(0,70,1.9),(2,69,1.73),(4,64,1.32),(5.5,62,.37),(6,61,.62)],
    17:[(0,65,1.37),(1.5,69,.4),(2,72,1.76),(4,76,1.91),(6,74,1.4)],
    18:[(0,70,1.67),(2,69,1.27),(3.5,65,.39),(4,64,1.38),(6,62,1.74)]
}
ENERGY = [.28,.35,.48,.53,.68,.73,.79,.88,1,.96,.32,.33,.65,.92,.84,1.03,1.14,1.1,.73,.29]


@cache
def trumpet(midi, beats):
    rng = np.random.default_rng(670+midi)
    t = clock(beats*BEAT+.19)
    arc = .68+.27*np.exp(-t*5)+.32*np.sin(np.pi*t/t[-1])
    x = np.zeros_like(t)
    for _ in range(3):
        vib = np.sin(TAU*t*rng.uniform(4.75,5.4)+rng.uniform(0,TAU))
        hz = 440*2**((midi-69)/12)*(rng.uniform(.996,1.004)-.036*np.exp(-34*t)+.003*vib)
        p = np.cumsum(hz)*TAU/RATE
        # Brass brightens with the breath and relaxes at the end of each call.
        bite = (.56+.30*arc)*np.minimum(1,t*19)
        q = p + bite*np.sin(p)
        q += bite*np.sin(q)
        tone = np.sin(q)+.18*np.sin(2*q)+.1*np.sin(3*q)
        x += tone + .71*band(tone,660,2200)+.39*band(tone,1600,3700)
    return unit(x)*arc*envelope(t,.069,.24)


def river(rng, seconds):
    # Separate low rolling water, the breaking crest and a long, moving wash.
    t = clock(seconds)
    u = t/seconds
    swell = np.sin(np.pi*u)**1.6
    stereo = []
    for side in (-1,1):
        noise = rng.normal(size=len(t))
        knots = np.arange(0,seconds+.09,.09)
        texture = np.interp(t,knots,rng.uniform(.54,1.16,len(knots)))
        crash = np.exp(-((u-.46-side*.034)/.132)**2)
        wash = unit(band(noise,65,360))*.66 + unit(band(noise,530,3400))*.41*texture
        foam = unit(band(noise,1800,7300))*.24 + unit(band(noise,210,890))*.52
        stereo.append(swell*(wash*(1+side*.52*np.sin(u*5))+crash*foam*texture))
    return np.array(stereo)


def compose():
    rng = np.random.default_rng(421)
    dry = np.zeros((2,SIZE),'f')
    send = np.zeros_like(dry)

    def put(beat, x, level, pan=0, wet=.27):
        start = round(beat*BEAT*RATE) % SIZE
        y = x*level*np.sqrt([[1-pan],[1+pan]])
        n = min(SIZE-start, y.shape[1])
        for bus, gain in [(dry,1),(send,wet)]:
            bus[:,start:start+n] += y[:,:n]*gain
            bus[:,:y.shape[1]-n] += y[:,n:]*gain

    def voice(at, kind, pitch, beats, level, pan=0, wet=.27):
        sound = note(kind,pitch,round(beats*BEAT*1000),0)
        put(at+rng.uniform(-.016,.016), sound, level, pan, wet)

    for crest in [0, 16, 31, 47, 64, 78, 85, 100, 110, 123, 135, 151, 158]:
        put(crest-4.4,river(rng,rng.uniform(6.2,8.1)),.038 if crest in (0,78,85,110,151) else .023)

    put(.43,choir('intro'),.103,wet=.31)
    for verse, changes in enumerate(CHANGES):
        start = verse*8
        strength = ENERGY[verse]
        if verse in REFRAINS:
            style = REFRAINS[verse]
            singers = choir(style)
            # Room behind the lead with a longer, softer stereo return.
            t = clock(5.1)
            reflections = []
            for channel in singers:
                ir = band(rng.normal(size=len(t)),150,4600)*np.exp(-1.52*t)
                ir *= np.clip((t-.063)/.115,0,1)
                reflections.append(signal.oaconvolve(channel,ir/np.linalg.norm(ir)))
            level = {1:.164,2:.202,6:.257,7:.291,11:.184,14:.304,15:.37,16:.388,19:.15}[verse]
            put(start-.4,singers,level,wet=.135)
            put(start-.4,np.array(reflections),level*.162,wet=.06)
            # A single high harmonic answers the vowel at the phrase end.
            voice(start+6.12,'harp',74 if verse!=7 else 69,0,.095,.48,.48)
            voice(start+6.91,'harp',69,0,.084,-.35,.41)
            if verse in (2,11,16,19):
                # A tiny pair of collar bells follows the name.
                for offset,pitch,volume in [(5.73,86,.021),(5.90,93,.012)]:
                    chime=clock(.87)
                    phase=TAU*440*2**((pitch-69)/12)*chime
                    bell=np.sin(phase)+.27*np.sin(2.73*phase)+.11*np.sin(4.12*phase)
                    put(start+offset,unit(bell*np.exp(-7*chime)*envelope(chime,.006,.2)),volume,.25,.49)
        for j,harmony in enumerate(changes):
            at = start+2*j
            root, fifth, third, middle, top = CHORDS[harmony]
            if verse==14 and j==0:
                continue
            energy = strength*(.74 if verse in REFRAINS and j==0 else 1)
            # Give Mitten space before the low drum answers on the tail.
            if verse in REFRAINS and j==2:
                energy *= .73
            if verse==19:
                energy *= .41
            if verse==0 and j==0:
                energy *= .46
            if verse==13 and j==3:
                energy *= .39
            voice(at-.22,'strings',root,2.24,.146*energy,.09)
            voice(at-.24,'strings',fifth,2.14,.084*energy,-.42)
            voice(at-.29,'strings',third+12,2.25,.048*energy,.58)
            voice(at-.21,'strings',middle,2.1,.058*energy,-.18,.37)
            if verse not in (0,1,10,11,19):
                voice(at-.29,'strings',top+12,2.13,.047*energy,-.55,.32)

            # Fingerpicked ostinato, two hands trading the high notes. The
            # change of accents persists under the accelerating string section.
            if verse not in (13,14,16,17):
                level = .225 if verse in (0,10,19) else .132
                for k,p in enumerate([(root+12),middle,third+12,top]):
                    beat = at + k*.5 + [.0,.018,-.018,.008][k]
                    voice(beat,'harp',p,0,level*[1.21,.82,1,.62][k],-.36,.29)
                if (j+verse)%2==0:
                    voice(at+.79,'lute',middle+12,0,level*.75,.43,.3)
                    voice(at+1.52,'lute',top+12,0,level*.56,.38,.37)
            if verse in (0,1,2,10,11,19):
                continue
            # A sub-octave breath under the cellos, with wide brass replies.
            t = clock(BEAT*2.27)
            phase = TAU*t*440*2**((root-81)/12)
            put(at-.1,(np.sin(phase)+.4*np.sin(2*phase))*envelope(t,.23,.36),.198*energy)
            if j%2==0 or verse in (14,15,16,17):
                voice(at-.05,'horn',root+12,1.75,.149*energy,-.27,.37)
            if verse in (4,5,6,7,8,9,12,13,14,15,16,17):
                for k, key in enumerate([root+12,fifth,third,fifth]):
                    voice(at+.5*k,'bow',key,.37,(.24 if k==0 else .138)*energy,-.41,.19)
                    if verse in (7,8,9,13,15,16,17):
                        voice(at+.5*k+.25,'bow',middle+12,.236,.105*energy,.45,.22)
            if verse in REFRAINS and j==2:
                voice(at+1.48,'war',31,0,.69*energy,0,.34)
            elif j%2==0 or verse in (8,9,14,15,16,17):
                voice(at,'war',29,0,.97*energy,0,.24)
                voice(at+.037,'war',40,0,.47*energy,-.44,.26)
            if verse in (5,7,8,9,13,14,15,16,17):
                for offset in ([.75,1.5] if j%2==0 else [.5,1,1.75]):
                    voice(at+offset,'war',45 if offset!=1 else 36,0,.262*energy,.38)
            if j==3 and verse in (5,7,12,15,16):
                for k in range(6):
                    voice(at+1.25+k*.125,'skin',47+(k%2)*4,0,(.08+k*.061)*energy,.21)
            if verse in (15,16,17):
                voice(at-.09,'horn',root,1.62,.13*energy,-.05,.4)
                if j!=2:
                    voice(at+.06,'war',34,0,.65*energy,.41,.38)

        for beat,pitch,span in CALLS.get(verse,[]):
            at = start+beat
            power = strength*(.78 if span<1 else 1)
            if verse in (3,10):
                voice(at,'flute',pitch,span,.182*power,.21,.39)
            else:
                put(at-.05,trumpet(pitch,span),.148*power,.27,.37)
                voice(at-.09,'horn',pitch-12,span,.15*power,-.27,.42)
                if verse in (8,9,17) and span>1:
                    put(at+.02,trumpet(pitch-12,span),.083*power,-.38,.34)
        if verse in (3,5,7,9,12,13,15,16):
            # Rise through four overlapping octaves and cut before the downbeat.
            t = clock(3.82*BEAT)
            u = t/t[-1]
            v = unit(band(rng.normal(size=len(t)),180,3550))
            for octave in range(4):
                v += np.sin(TAU*55*2**octave*t[-1]*(2**u-1)/np.log(2))
            put(start+4,v*u**3*envelope(t,.37,.19),.051*strength,.1,.4)
    return hall(dry,send)


def main():
    # G91 preserves the exact approved recordings, including the Unity loop.
    preview = HERE/'cache'/'preview'
    preview.mkdir(parents=True,exist_ok=True)
    master = preview/'Pause.wav'
    # Varispeed the entire performance together, including the room. Periodic
    # padding keeps the fractional-rate filtering continuous across the loop.
    audio = signal.resample_poly(compose(),21,20,axis=0,padtype='wrap')
    audio = np.tanh(audio*.49)
    sf.write(master,audio,RATE,subtype='PCM_24')
    audio *= 10**((-16.5-loudness(master))/20)
    assert np.max(abs(audio))<.94
    sf.write(master,audio,RATE,subtype='PCM_24')
    path = preview/'Pause.ogg'
    ffmpeg = ['ffmpeg','-loglevel','error','-y']
    credit = ['-metadata','comment=Vocals by CHiAKi (DiffSinger)']
    command = ffmpeg+['-i',str(master)]+credit
    subprocess.run(command+['-c:a','libvorbis','-q:a','6',str(path)],check=True)
    subprocess.run(command+['-metadata','title=Down, Down, Down, Down the Mitten',
                             '-af',f'afade=in:d=0.65,afade=out:st={len(audio)/RATE-3}:d=3',
                             '-b:a','256k',str(preview/'Down-the-Mitten.mp3')],check=True)
    subprocess.run(ffmpeg+['-ss','92.4','-i',str(master)]+credit+['-t','26','-af','afade=in:d=0.6,afade=out:st=24.5:d=1.5',
                             '-b:a','256k','-metadata','title=Down the Mitten - Final chorus',
                             str(preview/'Mitten-Chorus.mp3')],check=True)
    y, sr = sf.read(path,dtype='float32')
    seam = np.max(abs(y[0]-y[-1]))
    print(y.shape,sr,loudness(path),'LUFS',np.max(abs(y)),'peak',seam,'seam')
    assert sr==RATE and y.shape==audio.shape and np.max(abs(y))<.98 and seam<.03


if __name__ == '__main__':
    main()
