"""Render the animated titles and HUD accents onto a 24 fps FFmpeg timeline."""
import math
from pathlib import Path
import subprocess
import sys
import cv2 as cv
import numpy as np
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parent
WORK=ROOT/'work'
FRAMES=WORK/'camera/GuildWeek_Data/Walkthrough'
W,H=1920,1080
FPS=24
rng=np.random.default_rng(38)
gold=(246,195,108)
cream=(255,242,204)
def smooth(p):
    p=np.clip(p,0.,1.)
    return p*p*(3.-2.*p)
def text(draw,xy,s,font,size,space,fill):
    face=ImageFont.truetype('C:/Windows/Fonts/'+font+'.ttf',size)
    w=[face.getlength(c)+space for c in s]
    x=xy[0]-(sum(w)-space)/2
    for c,a in zip(s,w):
        draw.text((x,xy[1]),c,font=face,fill=fill,anchor='ls')
        x+=a
def diamond(d,x,y,s,c):
    d.polygon([(x-s,y),(x,y-s),(x+s,y),(x,y+s)],fill=c)

def crest():
    # A pair of bright crossing swords on a guild pennant, like the hall doors.
    im=Image.new('RGBA',(800,800))
    d=ImageDraw.Draw(im)
    def poly(points,c):
        d.polygon([(400+3*x,400+3*y) for x,y in points],fill=c)
    for r,col in [(1,gold),(.95,(66,33,18)),(.9,(207,139,64)),(.865,(14,65,70))]:
        poly([(x*r,y*r) for x,y in [(-76,-69),(0,-85),(76,-69),(70,32),(48,66),(0,96),(-48,66),(-70,32)]],col)
    poly([(0,-73),(65,-59),(60,26),(40,56),(0,82)],(10,45,55))
    for sign in [-1,1]:
        def blade(pts,c):
            poly([((a+b)*.707*sign,(b-a)*.707) for a,b in pts],c)
        blade([(-57,-9),(83,-9),(110,0),(83,9),(-57,9)],(86,51,25))
        blade([(-47,-6),(83,-6),(106,0),(-47,2)],cream)
        blade([(-47,2),(106,0),(83,6),(-47,6)],(213,145,66))
        blade([(-89,-5),(-49,-5),(-49,5),(-89,5)],gold)
        for i in range(4):
            j=-85+8*i
            blade([(j,-5),(j+3,-5),(j+6,5),(j+3,5)],(129,66,28))
        blade([(-61,-25),(-48,-22),(-45,0),(-48,22),(-61,25),(-54,18),(-53,0),(-54,-18)],gold)
        blade([(-101,0),(-92,-9),(-83,0),(-92,9)],gold)
    for w,col in [(14,(72,32,11)),(12,gold),(8,(199,52,25))]:
        diamond(d,400,400,3*w,col)
    return im.resize((300,300),Image.Resampling.LANCZOS)

def logo():
    mask=Image.new('L',(W,650))
    d=ImageDraw.Draw(mask)
    text(d,(960,361),'ADVENTURERS’','palab',122,9,255)
    text(d,(960,565),'GUILD','palab',215,18,255)
    for side in (-1,1):
        for a,b,h in [(475,706,483),(506,653,493),(155,366,147)]:
            d.polygon([(960+side*a,h-2),(960+side*b,h),(960+side*a,h+2)],255)
        diamond(d,960+side*458,483,10,255)
        diamond(d,960+side*143,147,6,255)
    m=np.array(mask)
    # Foil lettering with an embossed edge, grain and a traveling reflection.
    y,x=np.mgrid[:650,:W]
    v=np.clip(np.interp(y,[0,264,326,358,400,469,493,544,574,649],
                          [1,.99,.7,.41,1,.86,.51,.39,.83,1])
              +.12*np.cos(x/95+y/82)+rng.normal(0,.048,m.shape),0,1)
    inside=cv.distanceTransform(m,cv.DIST_L2,5)
    lit=-cv.Sobel(inside,cv.CV_32F,0,1)-.6*cv.Sobel(inside,cv.CV_32F,1,0)
    v=np.clip(v+lit*.076*(inside<=3),0,1)
    ink=np.stack([np.interp(v,[0,.55,1],c) for c in [[128,245,255],[62,177,244],[19,79,198]]],axis=2).astype('uint8')
    face=Image.fromarray(np.dstack([ink,m]))
    shadow=Image.new('RGBA',mask.size,(54,25,10,0))
    shadow.putalpha(Image.fromarray(cv.dilate(m,np.ones((5,5),np.uint8))))
    flat=Image.new('RGBA',mask.size)
    flat.alpha_composite(shadow,(0,5))
    flat.alpha_composite(face)
    flat.alpha_composite(crest(),(810,-8))
    return np.array(flat),m

mark,letters=logo()
y,x=np.mgrid[:H,:W].astype('float32')
rad=((x-960)/1200)**2+((y-384)/785)**2
mist=rng.normal(0,1,(H,W)).astype('float32')*.82
for n in (9,24,73,210):
    mist+=cv.resize(rng.normal(0,1,(n,n*2)).astype('float32'),(W,H),interpolation=cv.INTER_CUBIC)
halo=np.exp(-rad*2.7)
bg=np.stack([base+halo*k+mist for base,k in [(5,17),(10,35),(16,40)]],axis=2)
bg=np.clip(bg,0,255).astype('uint8')
particles=[(rng.uniform(-10,W+30),rng.uniform(0,H+300),rng.uniform(18,89),
            rng.uniform(.55,2.5),rng.uniform(0,6.28)) for i in range(280)]
def endcard(t):
    # Leave a clear beat between the promise and the handwritten addendum.
    dust=np.zeros((H,W,3),dtype='uint8')
    for u,v,s,r,phase in particles:
        px=u+s*.55*math.sin(t*.65+phase)
        py=(v-s*t)%(H+160)-70
        k=(.58+.38*math.sin(3*t+phase))*(.5+.5*min(1,abs(px-960)/650))
        cv.circle(dust,(round(px),round(py)),round(r),tuple(int(a*k) for a in gold),-1,cv.LINE_AA)
    blur=cv.resize(cv.GaussianBlur(cv.resize(dust,(480,270),interpolation=cv.INTER_AREA),(13,13),2),(W,H))
    canvas=Image.fromarray(cv.add(cv.add(bg,dust),cv.convertScaleAbs(blur,alpha=2.4))).convert('RGBA')
    land=smooth(t/.45)
    sc=.997+.13*(1-land)+.018*t/8
    top=round(44-59*smooth((t-2.3)/.83))
    art=mark
    if .15<t<2.66:
        art=mark.copy()
        band=np.maximum(0,1-np.abs(x[:650]+y[:650]*.44-((t-.15)*1120))/185)**2
        glint=(band*(letters/255)*138).astype('uint8')
        art[:,:,:3]=cv.add(art[:,:,:3],cv.merge((glint,glint,glint)))
    layer=Image.fromarray(art).resize((round(W*sc),round(650*sc)),Image.Resampling.BICUBIC)
    canvas.alpha_composite(layer,((W-layer.width)//2,top+(650-layer.height)//2))
    if t>=2.92:
        reveal=smooth((t-2.92)/.48)
        promise=Image.new('RGBA',canvas.size)
        d=ImageDraw.Draw(promise)
        text(d,(960,748+16*(1-reveal)),'Coming soon','pala',100,4,cream+(round(255*reveal),))
        for sign in (-1,1):
            diamond(d,960+sign*386,717,round(8*reveal),gold)
        canvas.alpha_composite(promise)
    if t>=5.79:
        p=smooth((t-5.79)/.17)
        aside=Image.new('RGBA',(900,240))
        d=ImageDraw.Draw(aside)
        d.text((450,114),'(prolly never)',font=ImageFont.truetype('C:/Windows/Fonts/segoescb.ttf',72),anchor='mm',fill=gold)
        d.line([(307+i,175-5*math.sin(i/250*math.pi)) for i in range(2+int(276*smooth((t-6.1)/.31)))],fill=gold,width=4)
        aside=aside.rotate(-4,resample=Image.Resampling.BICUBIC)
        aside.putalpha(aside.getchannel('A').point(lambda a:round(a*p)))
        canvas.alpha_composite(aside,(540,round(753+18*(1-p))))
    return canvas.convert('RGB').convert('RGBA')

def caption(start,stop,top,name):
    card=Image.new('RGBA',(W,350))
    a=np.zeros((350,W,4),dtype='uint8')
    a[:,:,:3]=(14,12,14)
    a[:,:,3]=(np.linspace(0,1,350)[:,None]**1.55*230).astype('uint8')
    card=Image.fromarray(a)
    d=ImageDraw.Draw(card)
    text(d,(960,169),top,'calibrib',31,6,gold)
    text(d,(960,266),name,'pala',84,2,cream)
    for side in [-1,1]:
        diamond(d,960+side*255,157,6,gold)
        d.line((960+side*268,157,960+side*375,157),fill=gold,width=2)
    return start,stop,card
titles=[caption(.6,4.35,'THE GUILDHALL','Riverside'),
        caption(6.75,11.42,'MONDAY   /   MORNING','Paid work'),
        caption(15,19.18,'MONDAY   /   AFTERNOON','Training')]
def overlay(i):
    if i>=528: return endcard((i-528)/FPS)
    t=i/FPS
    frame=Image.new('RGBA',(W,H))
    if 108<=i<162:
        # Keep the whole planner readable while drawing the eye to Monday.
        d=ImageDraw.Draw(frame)
        k=smooth((i-110)/13)
        d.rectangle((0,0,W,H),fill=(10,7,10,round(161*k)))
        for box in [(86,276,487,321),(534,157,1020,220),(539,269,870,613)]:
            d.rectangle(box,fill=(0,0,0,0))
        right=round(555+313*smooth((i-116)/14))
        d.line((555,265,right,265),fill=gold+(round(k*255),),width=4)
        for corner in [555,right]:
            diamond(d,corner,265,round(k*8),gold)
    if 462<=i<513:
        start,label=(462,'2×') if i<482 else (482,'5×') if i<504 else (504,'10×')
        # Match the live rate indicators, including the pause at night.
        bump=1-smooth((i-start)/6)
        layer=Image.new('RGBA',(700,250))
        d=ImageDraw.Draw(layer)
        for offset in [5,0]:
            text(d,(350,160+offset),label,'palab',round(101+16*bump),2,
                 (20,12,10,225) if offset else cream)
        for cx in [179,204,484,509]:
            d.line([(cx,101),(cx+15,126),(cx,151)],fill=gold,width=7)
        frame.alpha_composite(layer,(610,749))
    for start,stop,card in titles:
        if start<=t<stop:
            k=smooth((t-start)/.39)*smooth((stop-t)/.33)
            layer=card.copy()
            layer.putalpha(layer.getchannel('A').point(lambda a:round(a*k)))
            frame.alpha_composite(layer,(0,round(730+20*(1-k))))
    if 276<=i<327 or 462<=i<516:
        # Trace real controls. A small pulse marks the instant the command runs.
        d=ImageDraw.Draw(frame)
        for f,c,w in [(296,1477,67),(312,1810,144),(462,1551,67),(482,1625,67),(504,1699,67)]:
            dt=i-f
            if -7<=dt<=10:
                k=smooth((dt+8)/8)*smooth((11-dt)/11)
                b=round(3+max(dt,0)*.96)
                d.rectangle((c-w/2-b,38-b,c+w/2+b,91+b),outline=cream+(round(k*255),),width=4)
                if f==312:
                    d.rectangle((c-w/2,38,c+w/2,91),fill=gold+(round(128*k),))
        if i<327:
            p=smooth((i-281)/14)
            u=smooth((i-296)/14)
            cx=round(1300+188*p+340*u)
            cy=round(253-173*p+27*math.sin(math.pi*u))
            alpha=round(255*smooth((i-280)/7)*smooth((326-i)/9))
            points=[(cx+a,cy+b) for a,b in [(0,0),(6,43),(15,32),(25,49),(33,45),(23,28),(38,27)]]
            d.polygon(points,fill=cream+(alpha,),outline=(34,18,11,alpha),width=3)
    return frame

def export():
    for i in range(528):
        if not (FRAMES/f'f{i:04}.jpg').is_file():
            raise FileNotFoundError(f'Missing frame {i}. Run shoot.ps1 -Film first.')
    filters=("[0:v]trim=end_frame=528,eq=saturation=1.06:contrast=1.045,"
        "vignette=PI/6,tpad=stop_mode=clone:stop=192[game];"
        "[game][1:v]overlay=shortest=1:format=yuv444,fade=in:st=0:d=1.05,"
        "fade=out:st=21.60:d=0.38:enable='lt(t,22)',fade=in:st=22:d=0.17:enable='gte(t,22)',"
        "fade=out:st=29.49:d=0.46,format=yuv420p[v]")
    credits=(ROOT.parent/'Unity/Assets/Guild/Resources/Courtyard/Credits.txt').read_text(encoding='utf8')
    args=['ffmpeg','-loglevel','error','-y','-framerate','24','-i',str(FRAMES/'f%04d.jpg'),
          '-f','rawvideo','-pix_fmt','rgba','-s','1920x1080','-r','24','-i','pipe:0',
          '-i',str(WORK/'master.wav'),'-i',str(ROOT/'Adventurers-Guild.en.srt'),'-filter_complex',filters,
          '-map','[v]','-map','2:a','-map','3:s','-c:v','libx264','-preset','medium','-crf','18',
          '-c:a','aac','-b:a','256k','-c:s','mov_text','-metadata:s:s:0','language=eng',
          '-disposition:s:0','0','-movflags','+faststart','-metadata','title=Adventurers’ Guild | Monday',
          '-metadata','comment=Original score: The Fourth Bell. Synthetic voice: Kokoro-82M.\n'+credits,
          str(ROOT/'Adventurers-Guild.mp4')]
    proc=subprocess.Popen(args,stdin=subprocess.PIPE)
    for i in range(720):
        proc.stdin.write(overlay(i).tobytes())
    proc.stdin.close()
    if proc.wait(): raise RuntimeError('FFmpeg render failed')

if __name__=='__main__':
    if '--proof' in sys.argv:
        for frame in [550,626,690]:
            overlay(frame).convert('RGB').resize((960,540)).save(WORK/f'proof{frame}.png')
    else: export()
