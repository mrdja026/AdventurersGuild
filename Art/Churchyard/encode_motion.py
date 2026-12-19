"""Label the three performers and current motion on the comparison film."""
import subprocess
from pathlib import Path

folder = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard/Retarget'
frames = folder/'Frames'
assert all((frames/f'motion-{f:04d}.png').is_file() for f in range(1,225))
filters = ['pad=1600:900:0:55:color=0x101722']
font = "drawtext=fontfile='C\\:/Windows/Fonts/georgia.ttf'"
for start,end,text in [(1,67,'Walk'),(68,101,'Run'),(102,141,'Strike'),(142,176,'Block'),(177,224,'Cast')]:
    filters.append(font+f":text='{text}':x=(w-tw)/2:y=20:fontsize=36:fontcolor=0xffda97:enable='between(n,{start-1},{end-1})'")
for x,name in [(298,'Viking'),(800,'Rogue'),(1302,'Wizard')]:
    filters.append(font+f":text='{name}':x={x}-tw/2:y=834:fontsize=32:fontcolor=0xf7f0e4")
filters.append('drawbox=x=0:y=805:w=1600:h=2:color=0xbf975b@0.8:t=fill')
subprocess.run(['ffmpeg','-v','error','-y','-framerate','24','-start_number','1',
                '-i',str(frames/'motion-%04d.png'),'-frames:v','224','-vf',','.join(filters),
                '-c:v','libx264','-crf','15','-pix_fmt','yuv420p','-movflags','+faststart',
                str(folder/'Motion.mp4')],check=True)

