"""Create a separate FFmpeg ASS strip for the video, leaving Blender footage unobstructed."""
import json
from pathlib import Path
folder=Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
data=json.loads((folder/'Replay/timing.json').read_text(encoding='utf8'))
events=data['actions']
units=data['units']
def stamp(frame):
    centis=round((frame-1)*100/24)
    return '0:00:%02d.%02d'%divmod(centis,100)
lines=[r"""[Script Info]
ScriptType: v4.00+
PlayResX: 1280
PlayResY: 896
WrapStyle: 2
ScaledBorderAndShadow: yes

[V4+ Styles]
Format: Name,Fontname,Fontsize,PrimaryColour,SecondaryColour,OutlineColour,BackColour,Bold,Italic,Underline,StrikeOut,ScaleX,ScaleY,Spacing,Angle,BorderStyle,Outline,Shadow,Alignment,MarginL,MarginR,MarginV,Encoding
Style: Info,Segoe UI Semibold,26,&H00FFFFFF,&H00000000,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,4,0,0,0,1

[Events]
Format: Layer,Start,End,Style,Name,MarginL,MarginR,MarginV,Effect,Text"""]
cream='F8EBCD';gold='DDB374';jade='84DEC5';red='FF967E';ash='B6BAB9'
def cue(a,b,x,y,txt,color=cream,style='',anchor=4):
    c=bytes.fromhex(color)[::-1].hex()
    tags=rf'{{\an{anchor}\pos({x},{y})\c&H{c}&{style}}}'
    lines.append(f'Dialogue: 0,{stamp(a)},{stamp(b)},Info,,0,0,0,,{tags}{txt}')
def rule(a,b,x,y,w,h,c):
    cue(a,b,x,y,f'm 0 0 l {w} 0 {w} {h} 0 {h}',c,r'\p1',7)
def small(a,b,x,msg,c=gold):
    cue(a,b,x,829,msg,c,r'\fs17\fsp2')
def big(a,b,x,msg,c=cream):
    cue(a,b,x,862,msg,c,r'\fnGeorgia\fs30')
end=915
rule(1,end,0,800,1280,2,'AA8956')
for x in [248,521,902]:rule(1,end,x,821,1,55,'64533D')
small(1,end,36,'CROSSFIRE')
for idx,e in enumerate(events):
    a=e['start']-7 if idx else 1
    b=events[idx+1]['start']-7 if idx+1<len(events) else end
    actor=e['actor'];u=units[actor];target=units[e['target']]['name']
    color=jade if actor<4 else red
    cue(a,b,36,858,'Round 1     /     %02d of 09'%(idx+1),cream,r'\fs22')
    small(a,b,280,('GUILD' if actor<4 else 'MERCENARY')+'   /   '+u['role'].upper(),color)
    big(a,b,280,u['name'])
    start=e['arrival']+1
    small(a,start,553,'MOVEMENT')
    n=len(data['turns'][idx]['path'])-1
    big(a,start,553,str(n)+(' hex' if n==1 else ' hexes'))
    small(start,b,553,'ACTION')
    big(start,b,553,e['action'].title())
    k=e['impact']
    if e['brace']:
        small(k,b,936,'GUARD',gold)
        big(k,b,936,'+2 armor class')
    else:
        small(start,k,936,'TARGET',ash)
        big(start,k,936,target)
        label='MISSED' if not e['hit'] else ('HEALED' if e['heal'] else 'CRITICAL HIT' if e['critical'] else 'HIT')
        small(k,b,936,label,ash if not e['hit'] else jade if e['heal'] else red)
        big(k,b,936,target+('    '+str(e['before'])+'  →  '+str(e['after'])+' HP' if e['hit'] else '    Unharmed'))
    for j in range(9):
        rule(a,b,936+j*33,886,28,3,color if j==idx else 'A48456' if j<idx else '413B37')
(folder/'Round.ass').write_text('\n'.join(lines)+'\n',encoding='utf-8-sig')
