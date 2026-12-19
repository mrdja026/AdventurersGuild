"""Cut the voice, music and original foley to the 24 fps camera log."""
from pathlib import Path
import numpy as np
from scipy import signal,ndimage
import soundfile as sf

root=Path(__file__).resolve().parent
unity=root.parents[1]/'Unity'
work=unity/'Logs/DawnTrailer'
work.mkdir(exist_ok=True)
sr=48000
rng=np.random.default_rng(38)
def timeline(length):
    return np.arange(round(length*sr))/sr
t=timeline(60)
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
cues=[.64,3.93,7.62,11.94,16.48,24.22,29.62,33.21,36.36,39.51,43.05,45.07,52.27,55.23,57.98]
lines=['Before the first sword is drawn…','Someone has to fill out the paperwork.',
       'Choose what they learn.', 'Give them time to master it.', 'Even heroes have bills to pay.',
       'And when the time comes…', 'Let them look the part.', 'Four names. One lantern.',
       'Seal the orders.', 'At dawn, they march.', 'From here on…', 'the choices are theirs.',
       'Adventurers’ Guild.','Coming soon.','(prolly never)']
def stamp(x):
    s,ms=divmod(round(1000*x),1000)
    return f'00:00:{s:02},{ms:03}'
caps=[]
for num,at in enumerate(cues,1):
    v=read(f'Voice/{num:02}.wav' if num<=12 else f'../Voice/{num-7:02}.wav')
    # Keep the narration close, with only the tail spreading into the hall.
    v+=.18*band(v,1750,5000)+.13*band(v,76,140)
    v=np.tanh(1.6*v)
    v*=db(-17 if num<15 else -20)/np.sqrt(np.mean(v*v))
    end=at+len(v)/sr
    caps.append(f'{num}\n{stamp(at)} --> {stamp(end)}\n{lines[num-1]}\n')
    for ch in range(2):
        add(voice[:,ch],at,v)
        if num==15: continue
        rt=timeline(1.55)
        ir=noise(rt,135,5200)*np.exp(-rt*(3.8 if num==13 else 5.8))*np.clip((rt-.038)*40,0,1)
        ir/=np.linalg.norm(ir)
        echo=signal.oaconvolve(v,ir)
        add(voice[:,ch],at,echo*(.22 if num==13 else .13))
    duck=np.minimum(duck,np.interp(t,[at-.21,at+.025,end-.015,end+.29],[1,.42,.42,1]))
(work/'Seal-for-Dawn.en.srt').write_text('\n'.join(caps),encoding='utf8')
voice*=np.clip((57.46-t)*10,0,1)[:,None]+(t>57.85)[:,None]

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
def paper(f,name,gain,pan):
    a,hz=sf.read(unity/'Assets/Guild/Resources/BookSounds'/(name+'.wav'))
    if hz!=sr: a=signal.resample_poly(a,sr,hz)
    fx(f/24,a,gain,pan)
swoop(3.15,.56,-23)
for j,i in enumerate([113,145,171,209,414]):
    paper(i,'Turn'+str(j%3+1),-9,(-1)**j*.19)
for i in [84,384,576,599,792]:
    paper(i,'Open',-14,0)
for i in [276,480,636,948]:
    paper(i-2,'Close',-15,.14)
for i in [228,433,624,809,833,857]:
    paper(i,'Quill'+str(1+i%3),-15,-.08)
for i in [253,458,916]:
    paper(i,'Stamp'+str(1+i%2),-9,-.12)
    hit(i/24,94,-15)
glow(11.72,2.25,440,-22,-.15)
swoop(12.3,1.18,-20)
for i in [350,378]:
    swoop((i-5)/24,.32,-21)
    hit(i/24,238,-14,.09,True)
swoop(20.52,.43,-18)
hit(499/24,110,-10,-.22)
glow(22.1,1.73,587,-22,.12)
swoop(26.14,.58,-20)
swoop(28.22,1.39,-13,.34)
glow(28.66,1.63,440,-17,.32)
glow(29.01,2.26,659,-25,.48)
hit(29,272,-12,.24,True)
swoop(32.5,.79,-18)
for i in range(11):
    hit(39.58+.22*i,133+int(rng.integers(24)),-21,.41-.09*i)
swoop(41.69,.66,-16)
for i in [1068,1112,1156,1200]:
    paper(i,'Die'+str(1+(i//4)%2),-20,-.13)
    swoop((i-5)/24,.41,-20)
glow(44.76,1.01,586,-20)
hit(1093/24,93,-10,.15)
hit(1131/24,261,-14,-.3,True)
swoop(47.12,.29,-15)
hit(1137/24,185,-13,.21)
glow(48.43,1.04,391,-19)
hit(1181/24,132,-12,-.3)
swoop(50.73,1.08,-9)
hit(51.48,213,-8,.1,True)
glow(51.99,1.87,587,-22)
# The score cuts out. Leave room for the aside.
mix=voice+foley+music*(duck*.75)[:,None]
peak=ndimage.maximum_filter1d(np.max(abs(mix),axis=1),size=2200)
limit=ndimage.uniform_filter1d(np.minimum(1,.83/np.maximum(.01,peak)),size=1700)
master=mix*limit[:,None]
assert len(master)==60*sr and np.isfinite(master).all()
sf.write(work/'master.wav',master,sr,subtype='PCM_24')
