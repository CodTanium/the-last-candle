"""The music of The Last Candle: downloads it (public domain / CC BY 4.0), makes one loudness, writes ogg into Resources/Audio/music_*.
python tools/get-music.py      needs ffmpeg. What is already there is left alone. The downloads stay in TEMP/last-candle-music."""
import json,os,subprocess,tempfile,urllib.request,urllib.parse
from concurrent.futures import ThreadPoolExecutor
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../src/game/Assets/Game/Resources/Audio/').replace('\\','/')
os.makedirs(os.path.join(tempfile.gettempdir(),'last-candle-music/raw'),exist_ok=True); os.chdir(os.path.join(tempfile.gettempdir(),'last-candle-music'))
def lst(url,f):
    if not os.path.exists(f): open(f,'wb').write(urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'Mozilla/5.0 (music download)'}),timeout=120).read())
    return json.load(open(f,encoding='utf-8-sig'))
IA='https://archive.org/download/MusopenCollectionAsFlac/'
P={x['title']:x for x in lst('https://incompetech.com/music/royalty-free/pieces.json','pieces.json')}
M={ # musopen: folder, file part, name, seconds from, seconds to
 'menu':[('EdvardGrieg-PeerGyntSuiteNo.1Op.46-01-Morning','Grieg - Morning Mood (Peer Gynt)',0,0),('BedichSmetana-MVlast-Vltava','Smetana - Vltava',0,385)],
 'village':[('SymphonyNo.3InFMajorOp.90-03-PocoAllegretto','Brahms - Symphony No. 3, Poco allegretto',0,0),('SymphonyNo.2InDMajorOp.73-03-AllegrettoGraziosotake1','Brahms - Symphony No. 2, Allegretto grazioso',0,0),('op.90italian-03-ConMotoModerato','Mendelssohn - Italian Symphony, Con moto moderato',0,0),('Op.46-03-AnitrasDream',"Grieg - Anitra's Dream (Peer Gynt)",0,0)],
 'night':[('JosefSuk-Meditation','Suk - Meditation',0,0),('InTheSteppesOfCentralAsia','Borodin - In the Steppes of Central Asia',0,0)],
 'crypt':[('Op.46-02-AasesDeath',"Grieg - The Death of Aase (Peer Gynt)",0,0)],
 'fortress':[('04-InTheHallOfTheMountainKing','Grieg - In the Hall of the Mountain King',0,0),('CoriolanOverture','Beethoven - Coriolan Overture',0,0)],
 'wreck':[('HebridesOvertureFingalsCave',"Mendelssohn - The Hebrides (Fingal's Cave)",0,400)]}
K={'menu':['Skye Cuillin','Long Road Ahead'],'village':['Enchanted Valley','Court of the Queen','The Parting'],'night':['Eternal Hope','Frozen Star'],'refuge':['Virtutes Instrumenti'],
 'crypt':['Oppressive Gloom','Myst','The Path of the Goblin King'],'ember':['Majestic Hills','Tempting Secrets','Hero Down'],'root':['Magic Forest','The Other Side of the Door','Mysterioso March'],'frost':['The Snow Queen','Ascending the Vale','End of the Era'],'void':['Darkest Child','The Chamber','Dark Times'],
 'jungle':['Jalandhar','River Fire','River of Io','Ascending the Vale'],'wreck':['Aquarium','Water Prelude','Ossuary 2 - Turn'],'fortress':['Crusade'],'arena':['Angevin','Temple of the Manes'],'battle':['Five Armies','Exotic Battle','Clash Defiant'],'boss':['Volatile Reaction','Final Count']}
files=[x['name'] for x in lst('https://archive.org/metadata/MusopenCollectionAsFlac','flac.json')['files'] if x['name'].lower().endswith('.mp3')]
jobs=[]; cred=[]
def safe(s): return ''.join(c if c.isalnum() else '_' for c in s).strip('_').replace('__','_').replace('__','_')
for f,l in M.items():
    for part,name,a,b in l:
        n=[x for x in files if part.lower() in x.lower()]; assert len(n)==1,(part,n); jobs.append((IA+urllib.parse.quote(n[0]),f,name,a,b)); cred.append(f'{f}|{name}|Musopen Collection, archive.org|Public Domain Mark 1.0')
for f,l in K.items():
    for t in l:
        x=P[t]; assert x['license'].endswith('by/4.0/'); jobs.append((x['url'],f,'MacLeod - '+t,0,0)); cred.append(f'{f}|{t}|Kevin MacLeod (incompetech.com)|CC BY 4.0')
open('credits.txt','w',encoding='utf-8').write('\n'.join(cred))
def one(j):
    u,f,name,a,b=j; raw='raw/'+safe(name)+'.mp3'; d=OUT+'music_'+f; os.makedirs(d,exist_ok=True); o=f'{d}/{safe(name)}.ogg'
    if os.path.exists(o): return name+' have'
    if not os.path.exists(raw):
        r=urllib.request.Request(u,headers={'User-Agent':'Mozilla/5.0 (music download)'}); open(raw+'.p','wb').write(urllib.request.urlopen(r,timeout=120).read()); os.replace(raw+'.p',raw)
    dur=float(subprocess.run(['ffprobe','-v','0','-show_entries','format=duration','-of','csv=p=0',raw],capture_output=True,text=True).stdout); end=min(dur,b or 1e9); fl=f'silenceremove=start_periods=1:start_threshold=-55dB,loudnorm=I=-20:TP=-2:LRA=9,afade=t=in:d=0.8'+(f',afade=t=out:st={end-7}:d=7' if b else '')
    q=subprocess.run(['ffmpeg','-v','error','-y','-i',raw,'-t',str(end),'-vn','-map_metadata','-1','-af',fl,'-ar','44100','-ac','2','-c:a','libvorbis','-q:a','2',o],capture_output=True,text=True)
    return f'{name} {end:.0f}s {os.path.getsize(o)//1000}kB {q.stderr[:200]}'
with ThreadPoolExecutor(5) as e:
    for r in e.map(lambda j: (lambda: one(j))() if 1 else 0, jobs): print(r,flush=True)
