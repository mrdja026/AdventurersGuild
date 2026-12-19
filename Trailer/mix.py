"""Cut the voice, music and original foley to the 24 fps camera log."""
from pathlib import Path
import numpy as np
from scipy import signal,ndimage
import soundfile as sf

root=Path(__file__).resolve().parent
work=root/'work'
work.mkdir(exist_ok=True)
sr=48000
rng=np.random.default_rng(38)
def timeline(length):
    return np.arange(round(length*sr))/sr
t=timeline(30)
def read(file):
    x,hz=sf.read(root/file)
    assert hz==sr
    return x
def band(y,a,b):
    return signal.sosfilt(signal.butter(2,[a,b],fs=sr,btype='bandpass',output='sos'),y)
def noise(x,a,b):
    y=band(rng.normal(size=len(x)),a,b)
    return y/y.std()
def wave(x,f):
    return np.sin(2*np.pi*f*x)
def db(d):
    return 10**(d/20)
def add(track,at,data):
    i=round(at*sr)
    track[i:i+len(data)]+=data

music=read('Score/score.wav')
voice=np.zeros_like(music)
foley=np.zeros_like(music)
duck=np.ones(len(t))
cues=[.89,4.12,6.94,9.45,13.74,22.27,25.23,27.98]
lines=['Every legend starts somewhere.','Yours starts on Monday.','Six adventurers.',
       'One shift to earn their keep.','One more to sharpen their skills.',
       'Adventurers’ Guild.','Coming soon.','(prolly never)']
def stamp(x):
    s,ms=divmod(round(1000*x),1000)
    return f'00:00:{s:02},{ms:03}'
caps=[]
for num,at in enumerate(cues,1):
    v=read(f'Voice/{num:02}.wav')
    # Keep the narration close, with only the tail spreading into the hall.
    v+=.18*band(v,1750,5000)+.13*band(v,76,140)
    v=np.tanh(1.6*v)
    v*=db(-17 if num<8 else -20)/np.sqrt(np.mean(v*v))
    end=at+len(v)/sr
    caps.append(f'{num}\n{stamp(at)} --> {stamp(end)}\n{lines[num-1]}\n')
    for ch in range(2):
        add(voice[:,ch],at,v)
        if num==8: continue
        rt=timeline(1.55)
        ir=noise(rt,135,5200)*np.exp(-rt*(3.8 if num==6 else 5.8))*np.clip((rt-.038)*40,0,1)
        ir/=np.linalg.norm(ir)
        echo=signal.oaconvolve(v,ir)
        add(voice[:,ch],at,echo*(.22 if num==6 else .13))
    duck=np.minimum(duck,np.interp(t,[at-.21,at+.025,end-.015,end+.29],[1,.42,.42,1]))
(root/'Adventurers-Guild.en.srt').write_text('\n'.join(caps),encoding='utf8')
voice*=np.clip((27.47-t)*10,0,1)[:,None]+(t>27.85)[:,None]

# Wood, bronze, bowstring, clock and the breath of magic.
def fx(at,y,peak,pan=0):
    y=y/np.max(abs(y))*db(peak)
    add(foley,at,y[:,None]*np.sqrt([1-pan,1+pan]))
def hit(at,f,level,pan=0,metal=False):
    x=timeline(.63)
    y=noise(x,900,7600)*np.exp(-x*103)+noise(x,100,450)*np.exp(-x*40)*.61
    for j,k in enumerate([1,1.84,2.45,4.37]):
        y+=wave(x,f*k)*np.exp(-x*(9 if metal else 20)*(1+.38*j))*.84/(1+j*.3)
    fx(at,y,level,pan)
def swoop(at,dur,lvl,pan=0):
    x=timeline(dur)
    y=(noise(x,125,1040)+.22*noise(x,2100,5100)+.6*noise(x,62,112))
    fx(at,y*np.sin(np.pi*x/dur)**3,lvl,pan)
def glow(at,dur,f,lvl,pan=0):
    x=timeline(dur)
    v=x/dur
    y=sum(wave(x,k*f+1.5*np.sin(3*v)/k)/k for k in [1,1.5,2.01,3.01,4])
    fx(at,(y+.23*noise(x,2500,6700))*np.sin(np.pi*v)**2,lvl,pan)
x=timeline(5)
fx(.0,(noise(x,300,2700)+noise(x,105,352))*np.sin(np.pi*x/5)**.75,-34)
for start,f in [(.38,2140),(.56,2570),(2.98,1850),(3.22,2700)]:
    x=timeline(.162)
    fx(start,wave(x,f+218*np.sin(30*x))*np.sin(np.pi*x/.162)**2,-35,-.64)
swoop(4.22,.45,-21)
hit(4.5,169,-19)
for a in [7.06,7.51,8.0]:
    hit(a,1770,-25,-.1,True)
swoop(8.69,.4,-22)
hit(215/24,119,-9,-.22)
glow(10.14,1.48,587,-22,.3)
for i in [296,312,462,482,504]:
    hit(i/24,1050,-19,.42,True)
swoop(12.46,.83,-15)
for j in range(3):
    hit(13.03+.085*j,1480+180*j,-19,-.55,True)
for j in range(10):
    hit(13.46+.136*j,98+12*(j%2),-24,-.56+.1*j)
for i in [359,387]:
    swoop((i-5)/24,.35,-22)
    hit(i/24,275,-13,.08,True)
hit(427/24,196,-16,-.5,True)
swoop(427/24,.39,-15)
hit(435.5/24,149,-11,.65)
glow(18.23,1.2,440,-19)
swoop(18.55,1.03,-17)
swoop(20.63,1.26,-14)
glow(21.97,1.87,587,-23)
# The score cuts out. Leave room for the aside.
mix=voice+foley+music*(duck*.75)[:,None]
peak=ndimage.maximum_filter1d(np.max(abs(mix),axis=1),size=2200)
limit=ndimage.uniform_filter1d(np.minimum(1,.83/np.maximum(.01,peak)),size=1700)
master=mix*limit[:,None]
assert len(master)==30*sr and np.isfinite(master).all()
sf.write(work/'master.wav',master,sr,subtype='PCM_24')
