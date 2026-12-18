"""Draw the ledger's original frontispiece and register pages."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont
import numpy as np

out = Path(__file__).resolve().parents[2]/'Unity/Logs/Ledger'
out.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(49)
w, h = 960, 1440
ink, red, brass = '#40281a', '#802615', '#986220'
names = ['Milos', 'Iva', 'Vuk', 'Mira']
for n, title in enumerate(['The Charter','Company Roll','Riverside','Postings','Inventory','The Watch']):
    paper = np.zeros((h,w), dtype='f')
    for scale, weight in [(8,8), (24,5), (72,4), (160,3), (500,4), (960,6)]:
        layer = Image.fromarray(rng.normal(0,weight,(scale*3//2,scale)).astype('f'))
        paper += np.asarray(layer.resize((w,h), Image.Resampling.BICUBIC))
    edge = np.minimum(np.minimum(np.arange(h),np.arange(h)[::-1])[:,None],
                      np.minimum(np.arange(w),np.arange(w)[::-1]))
    paper -= 56*np.exp(-edge/32)
    page = Image.fromarray(np.clip(paper[:,:,None]+[235,204,148],0,255).astype('uint8'))
    d = ImageDraw.Draw(page)

    def label(x,y,s,size,style='',color=ink,anchor='mm'):
        font = ImageFont.truetype('C:/Windows/Fonts/georgia'+style+'.ttf', size)
        d.text((x,y),s,fill=color,font=font,anchor=anchor)

    def line(x,y,u,v,width=2,color=brass):
        d.line((x,y,u,v),color,width)

    for i in (50,58):
        d.rectangle((i,i,w-i,h-i),outline=brass,width=2)
    for x in (54,906):
        for y in (54,1386):
            d.polygon([(x-17,y),(x,y-17),(x+17,y),(x,y+17)],red)
    label(480,132,'A D V E N T U R E R S’   G U I L D',27,'b',red)
    label(480,252,title,90)
    line(130,348,830,348,3,red)
    label(480,1315,'—   '+['I','II','III','IV','V','VI'][n]+'   —',31,'i',red)
    if n in (0,2):
        # Pen-drawn fort above the river
        for x,y,r in [(350,690,47),(610,670,47),(480,585,67)]:
            d.rectangle((x-r,y,x+r,843),fill='#d8b47d',outline=ink,width=4)
            d.polygon([(x-r-10,y),(x,y-133),(x+r+10,y)],red)
            line(x,y-119,x,y-175,4,ink)
            d.polygon([(x,y-175),(x+70,y-160),(x,y-146)],red)
            for t in [-20,20]:
                line(x+t,y+30,x+t,y+57,9,ink)
        for k in range(5):
            d.line([(i,859+k*16+14*np.sin(i*.03+k*.35)) for i in range(240,721)],ink,3)
        for j,t in enumerate(['By river, road and wildwood,','we stand together.','Riverside']):
            label(480,1020+j*75,t,40,'i',ink if j!=2 else red)
    else:
        lists = [
            (names,['Fighter','Cleric','Rogue','Wizard']),
            (['Broken Wall','Crossfire','Split Patrol','Riverside'],['Scout','Patrol','Guard','Return']),
            (['Steel blade','Travel cloak','Staff','Field kit'],['Milos','Vuk','Mira','Iva']),
            (['Dawn','Noon','Dusk','Night'],names)]
        a,b = lists[{1:0,3:1,4:2,5:3}[n]]
        for row in range(4):
            y=465+row*162
            label(150,y,str(row+1),53,'b',red)
            label(218,y,a[row],47,'',ink,'lm')
            label(820,y,b[row],40,'i',ink,'rm')
            line(125,y+68,835,y+68)
        for r in [78,72,58]:
            d.ellipse((660-r,1150-r,660+r,1150+r),fill=red if r==78 else None,outline=brass,width=3)
        label(660,1150,'AG',48,'b','#edbb70')
        label(136,1150,'By guild seal',37,'i',red,'lm')
    page.save(out/f'leaf-{n}.png')
