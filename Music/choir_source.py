"""Render optional solo and harmony takes with the CHiAKi DiffSinger voicebank."""
from functools import cache
from hashlib import file_digest
from pathlib import Path
import json
import zipfile
import numpy as np
import onnxruntime as ort
import soundfile as sf

CACHE = Path(__file__).resolve().parent/'cache'
RATE = 44100
FPS = RATE/512
ort.set_seed(809)
archive = CACHE/'Chiaki.zip'
with archive.open('rb') as source:
    if file_digest(source,'sha256').hexdigest() != '3fed3be7766f8f5c87be031fa808f74b7fdfa87a5db5fc3577839dcb84668ef8':
        raise ValueError('Expected CHiAKi 1.8.1. See Music/README.md.')
bank = zipfile.ZipFile(archive)

def data(path):
    return bank.read('Chiaki/'+path)

phones = json.loads(data('files/phonemes.json'))
languages = json.loads(data('files/languages.json'))


@cache
def model(name):
    opts = ort.SessionOptions()
    opts.intra_op_num_threads = 5
    opts.log_severity_level = 3
    path = 'dsvocoder/chiaki_vocoder_2026.12.1' if name=='voice' else 'files/'+name
    return ort.InferenceSession(data(path+'.onnx'),opts,providers=['CPUExecutionProvider'])

def run(name,**kwargs):
    return model(name).run(None,kwargs)

def render(groups,gen,breath,tension,rng):
    ids,lang,ends,keys,durs = [],[],[],[],[]
    for note, items in groups:
        last = ends[-1] if ends else 0
        for phone,end in items:
            symbol = phone if phone in phones else 'en/'+phone
            ids.append(phones[symbol])
            lang.append(languages[symbol.split('/')[0]] if '/' in symbol else 0)
            ends.append(round(end*FPS))
        keys.append(note)
        durs.append(ends[-1]-last)
    dur=np.diff([0]+ends)[None,:].astype('int64')
    assert dur.min()>0
    tokens=dict(tokens=np.array([ids],'int64'),languages=np.array([lang],'int64'))
    n=ends[-1]
    def fill(v):
        return np.full((1,n),v,'f')
    def predict(name,steps,retake,**kwargs):
        encoded=run('linguistic-'+name,ph_dur=dur,**tokens)[0]
        return run(name,encoder_out=encoded,ph_dur=dur,retake=np.ones(retake,bool),
                   spk_embed=embed(name),steps=np.array(steps,'int64'),**kwargs)
    def embed(name=''):
        vec=np.frombuffer(data(('ds'+name+'/' if name else '')+'embeds/chiaki.emb'),'<f4')
        return np.tile(vec,(1,n,1))
    pitch=predict('pitch',10,(1,n),pitch=fill(0),expr=fill(.92),
                  note_midi=np.array([keys],'f'),note_dur=np.array([durs],'int64'))[0]
    # Keep the singer's own transitions. Let vibrato grow on sustained notes.
    time=np.arange(n)/FPS
    age=np.concatenate([np.arange(length)/FPS for length in durs])
    wave=np.sin(2*np.pi*rng.uniform(4.8,5.5)*time+.43*np.sin(7*time))
    pitch+=rng.normal(0,.046)+wave*np.clip((age-.19)*2.9,0,1)*rng.uniform(.13,.24)
    br,tn=predict('variance',40,(1,n,2),pitch=pitch,breathiness=fill(0),tension=fill(0))
    f0=440*2**((pitch-69)/12)
    def acoustic():
        return run('acoustic',**tokens,durations=dur,f0=f0,tension=tn+tension,breathiness=br+breath,
            gender=fill(gen),velocity=fill(1),spk_embed=embed(),depth=np.array(.3,'f'),
            steps=np.array(20,'int64'))[0]
    mel=acoustic()
    # Split the difference between the very bright and very open sung short I.
    if phones['de/ih'] in ids:
        tokens['tokens'][tokens['tokens']==phones['de/ih']]=phones['en/ih']
        alternate=acoustic()
        blend=np.interp(time,[3.48,3.60,3.88,3.98],[0,.61,.66,0]).astype('f')
        mel+=(alternate-mel)*blend[None,:,None]
    return run('voice',mel=mel,f0=f0)[0].ravel()

# Harmony stays under the melody. Each singer takes the whole line in one breath.
MELODY = (62,65,69,67,64,65,62)
LOW = (50,53,57,55,52,53,50)
ALTO = (57,57,60,60,55,58,57)
HIGH = (69,69,72,72,67,70,69)
# Four distinct readings from the lead. The closing call to Mitten curls back down.
LEADS = [('Solo',MELODY,-.35,2.3,-1.3),
         ('Lift',MELODY,-.48,1.,-.3),
         ('Crown',(65,69,72,72,67,70,69),-.68,-.2,.8),
         ('Hush',MELODY,.05,3.,-1.8)]
CHOIR = [('Low',LOW,[-3.6,-2.7,-2.3,-1.5,-1.1]),
         ('Alto',ALTO,[-2.5,-1.6,-1.,-.3]),
         ('Middle',MELODY,[-1.6,-1.,-.4,.15]),
         ('High',HIGH,[-1.,-.35,.25])]


def lyric(notes,style,rng):
    def drift():
        return rng.uniform(-.022,.022)
    start=.30+drift()
    groups=[(notes[0],[('SP',start)])]
    for i,beat in enumerate([1.08,1.89,2.68,3.24]):
        end=beat+drift()
        # Leave the closing part of /aʊ/ late so "down" resolves into a round N.
        groups.append((notes[i],[('ja/d' if i==0 else 'd',start+.041+drift()/2),('aw',end-.21+drift()),
                                 ('uh',end-.092+drift()),('n',end)]))
        start=end
    groups.append((notes[4],[('dh',end+.053),('ax',3.48+drift())]))
    stop=3.90+drift()
    if style in ('Lift','Hush'):
        groups.extend([(70,[('m',3.56),('de/ih',3.755)]),
                       (69,[('de/ih',stop)])])
    else:
        groups.append((notes[5],[('m',3.572+drift()),('de/ih',stop)]))
    end=rng.uniform(4.69,4.94)
    groups.extend([(notes[6],[('t',stop+.09),('ax',4.21+drift()),('n',end)]),
                   (notes[-1],[('SP',5.68)])])
    return groups


def pickup():
    # Wordless solo over Dm, F/C and Bb ahead of the first "down".
    return [(57,[('SP',.18),('AP',.50)]),(57,[('m',.77),('uw',1.48)]),
            (62,[('uw',2.18)]),(65,[('uw',2.68)]),
            (64,[('uw',3.17)]),(62,[('uw',4.18)]),
            (58,[('uw',4.83),('m',5.26)]),(58,[('SP',5.7)])]


def save(name,y):
    assert np.isfinite(y).all() and np.max(abs(y))>.015
    sf.write(CACHE/(name+'.flac'),.86*y/np.max(abs(y)),RATE,subtype='PCM_24')
    print(name,flush=True)


if __name__=='__main__':
    rng=np.random.default_rng(901)
    for name,notes,gen,breath,tension in LEADS:
        save(name,render(lyric(notes,name,rng),gen,breath,tension,rng))
    save('Pickup',render(pickup(),-.28,2.6,-1.35,rng))
    for name,notes,colors in CHOIR:
        for i,color in enumerate(colors):
            save(name+str(i),render(lyric(notes,name,rng),color,rng.uniform(-1,2),
                                     rng.uniform(-.9,.6),rng))
