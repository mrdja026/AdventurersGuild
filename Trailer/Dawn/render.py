"""24 fps Seal for Dawn edit. Camera moves over the real printed spreads."""
from pathlib import Path
import sys,subprocess,math
import numpy as np
from PIL import Image, ImageDraw
here=Path(__file__).resolve().parent
unity=here.parents[1]/'Unity'
work=unity/'Logs/DawnTrailer'
sys.path.insert(0,str(here.parent))
from cut import text,diamond,endcard,caption,smooth,gold,cream,W,H

def is_full(p):
    return (p/'Render.log').exists() and 'DAWN COMPLETE' in (p/'Render.log').read_text(errors='ignore') and \
        all((p/'frames'/f'f{i:04}.jpg').is_file() for i in range(1248)) and \
        all((p/'frames'/f'm{i:04}.jpg').is_file() for i in range(636,792))
shoot=next(p for p in sorted(work.iterdir(),reverse=True) if p.is_dir() and is_full(p))
frames=shoot/'frames'
print('Source',frames,flush=True)
# In each interval interpolate the actual frame corners. Use a small keystone
# correction on page turns to travel over the binding and wax seals.
moves=[]
def move(a,b,start,finish):
    t=f'clip((in-{a})/{b-a},0,1)'
    k=f'(.5-.5*cos(PI*{t}))'
    def corners(c):
        x,y,w,r=c
        h=w*9/16
        return [x-w/2-r,y-h/2+r,x+w/2+r,y-h/2-r,x-w/2+r,y+h/2+r,x+w/2-r,y+h/2-r]
    options=[]
    for j,(x,y) in enumerate(zip(corners(start),corners(finish))):
        name='xy'[j%2]+str(j//2)
        options.append(f"{name}='{x:.4f}+({y-x:.4f})*{k}'")
    moves.append('perspective='+':'.join(options)+f":eval=frame:interpolation=cubic:enable='between(n,{a},{b-1})'")

wide=(960,540,1832,0)
move(84,132,(533,504,1054,-5),wide)
move(132,170,wide,(543,506,1062,4))
move(170,196,(543,506,1062,4),wide)
move(209,236,wide,(946,560,1688,0))
move(236,276,(946,560,1688,0),(505,726,981,-3))
move(384,414,(1370,519,1046,6),wide)
move(414,439,wide,(955,559,1700,0))
move(439,480,(955,559,1700,0),(497,726,976,2))
move(576,599,(546,500,1030,-3),(536,495,1012,0))
move(599,636,(558,627,1030,0),(565,658,876,-3))
move(792,833,(539,514,1046,2),wide)
move(833,858,(1374,514,1054,2),(1386,482,1012,0))
move(858,912,(1386,582,1034,0),(1362,642,1104,-3))
move(912,948,(531,619,1018,0),(530,696,931,3))

cards=[caption(.51,3.45,'THE GUILDHALL','Riverside'),caption(11.55,15.9,'TRAINING','Warding & Shields'),
       caption(20,23.95,'PAID WORK','Timber & Appraisal'),caption(39.52,42,'THE SILENT WATCH','Crossfire')]
def identity(name):
    panel=Image.new('RGBA',(950,420))
    d=ImageDraw.Draw(panel)
    text(d,(462,91),'TRANSMOG','calibrib',41,9,gold)
    text(d,(462,238),name,'pala',140,4,cream)
    text(d,(462,352),'F2   /   PLAYTEST PREVIEW','calibrib',28,5,gold)
    for side in [-1,1]:
        diamond(d,462+side*205,78,7,gold)
        d.line((462+side*220,78,462+side*301,78),fill=gold,width=2)
    return panel
forms=[identity('Ranger'),identity('Kaede')]
dark=np.zeros((H,1064,4),np.uint8)
dark[:,:,:3]=(6,14,23)
dark[:,:,3]=(np.linspace(1,0,1064)**.78*225).astype('uint8')
scrim=Image.fromarray(dark)
# Flight from the glyph at the moment the form changes. No character warping.
rng=np.random.default_rng(144)
embers=[(rng.uniform(0,math.tau),rng.uniform(170,840),rng.uniform(0,1),rng.uniform(1,4)) for j in range(184)]
yy,xx=np.ogrid[:H,:W]
def burst(layer,age,x,y,ice):
    duration=31 if ice else 12
    if age< -6 or age>duration: return
    p=max(0,age/duration)
    k=(1-p)**2
    core=np.exp(-((xx-x)**2/(2*290**2)+(yy-y)**2/(2*445**2)))*math.exp(-(age/(3.3 if ice else 2))**2)
    mist=Image.new('RGBA',(W,H),(187,244,255) if ice else (255,226,160))
    mist.putalpha(Image.fromarray(np.uint8(core*(242 if ice else 113))))
    layer.alpha_composite(mist)
    if age<0:return
    d=ImageDraw.Draw(layer)
    for a,r,j,w in embers:
        size=(.18+1.1*p**.75)*r
        u=x+math.cos(a)*size
        v=y+math.sin(a)*size-(p*195 if ice else -95*p)
        tone=((118,225,255) if j<.62 else cream) if ice else gold
        d.line((u,v,u+math.cos(a)*k*18,v+math.sin(a)*k*18),fill=tone+(int(248*k),),width=round(w))
def overlay(i):
    if i>=1248:return endcard((i-1248)/24)
    im=Image.new('RGBA',(W,H))
    t=i/24
    for start,stop,card in cards:
        if start<=t<stop:
            k=smooth((t-start)/.36)*smooth((stop-t)/.32)
            layer=card.copy()
            layer.putalpha(layer.getchannel('A').point(lambda a:round(a*k)))
            im.alpha_composite(layer,(0,round(730+20*(1-k))))
    if 636<=i<792:
        im.alpha_composite(scrim)
        k=smooth((i-636)/9)*smooth((792-i)/11)*smooth(abs(i-696)/7)
        form=forms[int(i>=696)].copy()
        form.putalpha(form.getchannel('A').point(lambda a:round(a*k)))
        im.alpha_composite(form,(0,round(318+18*(1-k))))
        burst(im,i-696,1255,521,True)
    if 1229<=i<1248: burst(im,i-1235,1090,470,False)
    return im

def render():
    # The parallel isolated-subject pass gives a clean depth boundary on the
    # bridge. Hold the deck in focus near the boots, soften the far riverbank.
    filters=("[0:v]format=yuv444p,"+','.join(moves)+",split=3[pre][mid][post];"
      "[pre]trim=end_frame=636,setpts=PTS-STARTPTS[a];"
      "[mid]trim=start_frame=636:end_frame=792,setpts=PTS-STARTPTS,format=gbrp,split[sharp][raw];"
      "[raw]gblur=sigma=11:steps=3,eq=brightness=-0.06,format=gbrp[soft];"
      "[1:v]format=rgba,colorkey=0xcc00cc:0.21:0.08,alphaextract,dilation,gblur=sigma=1.65,format=gbrp[mask];"
      "[soft][sharp][mask]maskedmerge,format=yuv444p[b];"
      "[post]trim=start_frame=792:end_frame=1248,setpts=PTS-STARTPTS[c];"
      "[a][b][c]concat=n=3:v=1:a=0,settb=1/24,setpts=N,"
      "eq=saturation=1.11:gamma=1.085:contrast=1.052,vignette=PI/6.7,eq=gamma=1.105:enable='lt(n,84)+between(n,276,383)+between(n,480,575)+between(n,948,1247)',"
      "tpad=stop_mode=clone:stop=195,fps=24[base];"
      "[base][2:v]overlay=shortest=1:format=yuv444,fade=in:st=0:d=0.83,"
      "fade=out:st=51.72:d=0.23:enable='lt(t,52)',fade=in:st=52:d=0.126:enable='gte(t,52)',"
      "fade=out:st=59.44:d=0.49,format=yuv420p[v]")
    graph=work/'edit.ffgraph'
    graph.write_text(filters)
    credits=(unity/'Assets/Guild/Resources/Courtyard/Credits.txt').read_text(encoding='utf8')
    note='Private Prototype 0.2 preview. Score: The Oath at Dawn. Stock voice: Kokoro-82M. Game credits follow.\n'
    # Preserve the original game attribution alongside every local export.
    args=['ffmpeg','-loglevel','error','-y','-framerate','24','-i',str(frames/'f%04d.jpg'),
        '-framerate','24','-start_number','636','-i',str(frames/'m%04d.jpg'),
        '-f','rawvideo','-pix_fmt','rgba','-s','1920x1080','-r','24','-i','pipe:0',
        '-i',str(work/'master.wav'),'-i',str(work/'Seal-for-Dawn.en.srt'),'-/filter_complex',str(graph),
        '-map','[v]','-map','3:a','-map','4:s','-c:v','libx264','-preset','medium','-crf','17',
        '-c:a','aac','-b:a','256k','-c:s','mov_text','-metadata:s:s:0','language=eng',
        '-disposition:s:0','0','-movflags','+faststart','-metadata','title=Adventurers’ Guild | Seal for Dawn',
        '-metadata','comment='+note+credits,str(work/'Seal-for-Dawn.mp4')]
    proc=subprocess.Popen(args,stdin=subprocess.PIPE)
    for i in range(1440):
        if i%240==0: print('frame',i,flush=True)
        proc.stdin.write(overlay(i).tobytes())
    proc.stdin.close()
    if proc.wait():raise RuntimeError('FFmpeg failed')
if __name__=='__main__':render()
