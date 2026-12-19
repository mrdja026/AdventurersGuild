"""Stage the CHiAKi lead near the listener with four sections spread behind her."""
from functools import cache
from pathlib import Path
import sys
import numpy as np
import soundfile as sf
from scipy import signal

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from instruments import RATE, unit

BEAT = .8
SR = 44100
SOLOS = ['Pickup','Solo','Lift','Crown','Hush']
SECTIONS = {'Low':5,'Alto':4,'Middle':4,'High':3}


def take(name):
    x,sr = sf.read(HERE/'cache'/(name+'.flac'))
    assert sr==SR
    t=np.arange(len(x))/sr
    x=signal.sosfilt(signal.butter(2,92,'high',fs=sr,output='sos'),x)
    if name=='Pickup':
        # Let a hint of the breath reach the close microphone.
        x*=np.interp(t,[0,.2,.435,.55,4.67,5.29,5.6],[0,.07,.07,.91,1,.3,0])
    else:
        x*=np.interp(t,[0,.22,.31,.77,1.61,2.38,3.12,3.28,3.45,3.68,3.92,4.05,4.47,5.19,5.47],
                       [0,0,.86,.88,.96,1,.94,1.17,1.13,1.04,1.37,1.05,.79,.21,0])
    return unit(x)


def stems():
    for name in SOLOS:
        y=take(name)
        sf.write(HERE/(name+'.flac'),.87*y/np.max(abs(y)),SR,subtype='PCM_24')
    rng=np.random.default_rng(713)
    for name,count in SECTIONS.items():
        mix=np.zeros((2,6*SR))
        for i,pan in enumerate(np.linspace(-.83,.83,count)):
            x=take(name+str(i))
            start=round(SR*rng.uniform(.021,.077))
            mix[:,start:start+len(x)]+=x*np.sqrt([[1-pan],[1+pan]])
        sf.write(HERE/(name+'.flac'),mix.T*.87/np.max(abs(mix)),SR,subtype='PCM_24')


@cache
def section(name):
    x,sr=sf.read(HERE/(name+'.flac'),always_2d=True)
    assert sr==SR
    return signal.resample_poly(unit(x.T),160,147,axis=1).astype('f')


def choir(style):
    lead,*levels = {
        'intro': ['Pickup',0,0,0,0],
        'solo':  ['Solo',.32,.12,0,0],
        'reply': ['Lift',.81,.38,.22,0],
        'rise':  ['Solo',.66,.34,.26,0],
        'low':   ['Lift',.96,.46,.34,0],
        'air':   ['Hush',.17,.09,0,0],
        'full':  ['Lift',1.08,.54,.43,.23],
        'crest': ['Crown',1.15,.59,.56,.24],
        'close': ['Hush',.22,.09,0,0],
    }[style]
    mix=np.zeros((2,6*RATE),'f')
    t=np.arange(mix.shape[1])/RATE
    # The choir shares all four attacks, then steps back for the name.
    contour=np.interp(t,[0,.35,1.14,2.26,3.17,3.43,3.6,4.15,4.61,5.2],
                        [.77,.81,.97,1,.97,.60,.38,.43,.63,.48])
    for name,level in zip(SECTIONS,levels):
        if level:
            mix+=section(name)*level*contour
    solo=section(lead)
    mix[:,:solo.shape[1]]+=solo
    return unit(mix)


if __name__=='__main__':
    stems()
