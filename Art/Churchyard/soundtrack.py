"""Small original procedural effects track. All cues use the baked presentation timing."""
from pathlib import Path
import json, wave
import numpy as np
from scipy.signal import butter, sosfilt

folder=Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
record=json.loads((folder/'Replay/timing.json').read_text(encoding='utf8'))
rate=48000
rng=np.random.default_rng(79)
audio=np.zeros((914*rate//24,2))

def sound(frame,length,amp,band,decay,pan=0,pitch=0,slide=0,attack=.004):
    offset=round((frame-1)*rate/24)
    t=np.arange(round(rate*length))/rate
    if pitch:
        phase=2*np.pi*(pitch*t+slide*(1-np.exp(-23*t))/23)
        x=np.sin(phase)
    else:
        noise=rng.normal(size=len(t))
        x=sosfilt(butter(2,band,btype='bandpass',fs=rate,output='sos'),noise)
        x/=max(.00001,np.std(x)*1.45)
    x*=amp*np.minimum(1,t/attack)*np.exp(-t*decay)*np.minimum(1,(length-t)*15)
    for j,mix in enumerate([1-pan,1+pan]):
        size=min(len(t),len(audio)-offset)
        if size>0:audio[offset:offset+size,j]+=x[:size]*np.sqrt(mix*.5)

for channel in (-1,1):
    for band,gain in [((56,230),.018),((470,1390),.005)]:
        sound(1,38.1,gain,band,0,channel,attack=.6)
    for _ in range(18):
        sound(rng.uniform(1,903),1.85,.012,(80,450),1.6,channel,attack=.31)
def metal(f,a,pan):
    for n,freq in enumerate([460,701,1713,2459,3910]):
        sound(f,.52,a/(n+1),None,10+n*2,pan,freq*rng.uniform(.97,1.03),25)

def step(f,weight,pan):
    sound(f,.16,.105*weight,None,33,pan,rng.uniform(57,76),107)
    sound(f,.19,.12*weight,(92,478),32,pan)
    sound(f+.1,.16,.048*weight,(1400,4900),26,pan)
    sound(f-1,.14,.021*weight,(220,2900),15,pan,attack=.04)

for e in record['actions']:
    i=e['actor']
    f=e['start']
    r=e['release']
    k=e['impact']
    action=e['action']
    p=min(.68,max(-.68,e['at'][0]/10))
    for n in range(f+6,e['arrival']+1,6):
        step(n,rng.uniform(.59,1.04)*(1.32 if i in (0,4,6) else .84),p)
        if i in (0,4) and (n-f)%12==0:metal(n,.038,p)
    if e['brace']:
        sound(k-8,.41,.08,(230,1230),3,p,attack=.18)
        step(k,1.15,p)
        metal(k,.054,p)
    if action=='Ice lance':
        sound(r-10,.61,.13,(930,4450),1.5,.32,attack=.36)
        for n in range(8):
            sound(r-11+n,.52,.037,None,5,.4,810+n*119,38)
        sound(r,.63,.21,(146,1300),4,0,attack=.055)
        sound(r,.47,.19,None,7,0,64,185)
        for _ in range(41):
            sound(k+rng.uniform(0,7),.27,rng.uniform(.015,.047),None,16,rng.uniform(-.7,.05),rng.uniform(1550,5400),381)
        sound(k,.62,.17,(1200,7500),9,-.41)
    if action=='Marked shot':
        sound(r-9,.43,.052,(460,1140),1.9,.52,attack=.21)
        sound(r,.28,.23,None,16,.4,142,235)
        sound(r,.17,.15,(870,6300),27,.44)
        sound(k-7,.33,.087,(1350,3150),4,-.2,attack=.12)
        step(k,1.74,-.5)
        sound(k,.14,.16,(710,2700),36,-.45)
    if e['heal']:
        for j,freq in enumerate([392,587.33,783.99,987.77,1174.66]):
            for detune in [-1.2,1.2]:
                sound(r-7+5*j,1.78,.051,None,2.7,p+.096*j,freq+detune,0,.086)
        sound(k-7,.8,.068,(900,3800),3,.24,attack=.27)
    if action=='Shield bash':
        sound(k-6,.4,.27,(150,850),3,p,attack=.22)
        if e['hit']:
            sound(k,.48,.43,None,10,p,49,156)
            sound(k,.24,.33,(190,1780),24,p)
            sound(k,.31,.18,(2000,6500),25,p)
            metal(k,.23,p)
            step(k+6,1.33,p)
        else:
            step(k+2,1.06,p)
            metal(k+4,.043,p)
# Short, diffuse reflections across the yard.
dry=audio.copy()
for shift in (1620,2483,4137,5721,7270,9811):
    audio[shift:]+=.115*dry[:-shift,::-1]*np.exp(-shift/8300)
audio[-rate:]*=np.linspace(1,0,rate)[:,None]
audio=np.tanh(2.1*audio)
audio*=.85/np.max(np.abs(audio))
with wave.open(str(folder/'First-Round.wav'),'wb') as w:
    w.setparams((2,2,rate,0,'NONE','not compressed'))
    w.writeframes(np.asarray(audio*32767,dtype='<i2').tobytes())
