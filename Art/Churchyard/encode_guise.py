"""Encode the private Kaede preview with an original stereo spell cue."""
from pathlib import Path
import subprocess
import wave

import numpy as np
from scipy.signal import butter, sosfilt

folder = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Forms'
assert all((folder/f'Frames/kaede-{f:04d}.png').exists() for f in range(858,973))
rate = 48000
t = np.arange(115*rate//24)/rate
noise = np.random.default_rng(125).standard_normal(len(t))
track = np.zeros((len(t),2))
for channel,side in enumerate((-1,1)):
    audio = track[:,channel]
    for f,note,amp in [(865,293.66,.06),(876,440,.09),(887,146.83,.16),
                       (897,587.33,.072),(905,659.25,.062),(914,880,.075),
                       (929,440,.05),(941,220,.13),(950,293.66,.076)]:
        dt = np.maximum(0,t-(f-858)/24-.003*side)
        for n,k in [(1,1),(2.009,.22),(3.97,.07)]:
            phase = 2*np.pi*(note+side*.36)*n*dt
            audio += amp*k*np.sin(phase)*np.exp(-dt*1.95*n)*(1-np.exp(-dt*48))
    wind = sosfilt(butter(2,(104,1480),btype='bandpass',fs=rate,output='sos'),np.roll(noise,side*227))
    for f in (887,941):
        dt = t-(f-858)/24
        audio += (.234*wind+.063*np.sin(2*np.pi*(85*dt-46*dt**2)))*np.exp(-16*dt**2)
track *= np.clip((t[-1]-t)*2.9,0,1)[:,None]
with wave.open(str(folder/'Bell.wav'),'wb') as wav:
    wav.setparams((2,2,rate,0,'NONE','NONE'))
    wav.writeframes((track*21000/np.abs(track).max()).astype('<i2').tobytes())
subprocess.run(['ffmpeg','-v','error','-y','-framerate','24','-start_number','858',
                '-i','Frames/kaede-%04d.png','-i','Bell.wav','-frames:v','115',
                '-c:v','libx264','-crf','15','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k',
                '-movflags','+faststart','Kaede.mp4'],cwd=folder,check=True)
