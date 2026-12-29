"""All tripod sounds: trims, pitch, levels and layers of CC0 recordings from Freesound (source/sounds). Nothing is synthesised."""
import miniaudio,numpy as np,json,wave
P=__import__('os').path.dirname(__import__('os').path.dirname(__import__('os').path.abspath(__file__))).replace('\\','/')+'/'; SR=44100; cache={}; used={}
def load(i):
    if i not in cache: d=miniaudio.decode_file(P+f'source/sounds/{i}.mp3',nchannels=1,sample_rate=SR); x=np.frombuffer(d.samples,np.int16)/32768.; cache[i]=x/np.abs(x).max()
    return cache[i]
def filt(x,lo,hi):
    if not lo and not hi: return x
    F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); g=np.ones_like(f)
    if lo: g*=1/np.sqrt(1+(lo/np.maximum(f,1))**4)
    if hi: g*=1/np.sqrt(1+(f/hi)**4)
    return np.fft.irfft(F*g,len(x))
def seg(i,a,b,rate=1,db=0,fi=.005,fo=.15,lo=0,hi=0):
    x=load(i)[int(a*SR):int(b*SR)]; n=int(len(x)/rate); x=np.interp(np.arange(n)*rate,np.arange(len(x)),x); x=filt(x,lo,hi); x=x/max(1e-6,np.abs(x).max())*10**(db/20)
    k=min(n,int(fi*SR)); x[:k]*=np.linspace(0,1,k)**1.5; k=min(n,int(fo*SR)); x[n-k:]*=np.linspace(1,0,k)**1.5; return x
def mix(name,length,layers,drive=1.6,loop=0,shelf=1.6,env=None):
    y=np.zeros(int((length+loop)*SR)); used[name]=sorted({l[1] for l in layers})
    for at,i,*r in layers:
        kw=r[2] if len(r)>2 else {}; x=seg(i,r[0],r[1],**kw); s=int(at*SR); e=min(len(y),s+len(x)); y[s:e]+=x[:e-s]
    if loop: k=int(loop*SR); w=np.sqrt(np.linspace(0,1,k)); y[:k]=y[:k]*w+y[-k:]*w[::-1]; y=y[:-k]
    else: k=int(min(.4,length*.2)*SR); y[-k:]*=np.linspace(1,0,k)
    Y=np.fft.rfft(y); f=np.fft.rfftfreq(len(y),1/SR); y=np.fft.irfft(Y*(1+shelf*np.clip(np.log2(np.maximum(f,1)/500)/2,0,1)),len(y)); y=np.tanh(y/np.abs(y).max()*drive)/np.tanh(drive)*.94
    if env: y=y*10**(np.interp(np.arange(len(y))/SR,*zip(*env))/20)   # loudness shape after the drive (time, dB)
    with wave.open(P+f'export/audio/{name}.wav','wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y*32767).astype('<i2').tobytes())
    w=2205; n=len(y)//w; r=20*np.log10(np.sqrt((y[:n*w].reshape(n,w)**2).mean(1))+1e-6); st=max(1,n//30); S=np.abs(np.fft.rfft(y))**2; f=np.fft.rfftfreq(len(y),1/SR); c=lambda a,b:S[(f>=a)&(f<b)].sum()/S.sum()*100
    print(f"{name:13}{len(y)/SR:5.1f}s rms{20*np.log10(np.sqrt((y**2).mean())):5.0f} low{c(0,150):3.0f} mid{c(150,1500):3.0f} high{c(1500,2e4):3.0f} "+''.join('.:-=+*#%@'[int(np.clip((q+45)/42*8.9,0,8))] for q in r[::st])+("  seam %.3f"%abs(y[0]-y[-1]) if loop else ''))
D=dict

# Horn.wav is the user's own file now: tools/horn_user.py (the old mix is in source/horn_old)
mix('HeatRay',2.4,[(0,152322,0,4,D(rate=1.15,db=0,fo=.8)),(0,449013,2,5,D(rate=.9,db=-6,fi=.02,fo=.6)),(.02,814049,0,2.4,D(rate=1.2,db=-6,fo=1))])
mix('RayHit',2.6,[(0,189779,0,3.5,D(rate=1.2,db=-1,fo=1.5)),(0,449013,8,10.5,D(rate=1.1,db=-3,fo=1.2)),(.02,110818,.05,2.5,D(rate=1.3,db=-5,fo=1.2))])
mix('Ash',1.8,[(0,449013,14,15.4,D(rate=1.3,db=-2,fo=.6)),(.03,449013,8,9.4,D(rate=1.1,db=-8,fo=.9))])
# no machine noises in the walk or the tentacles: the user does not want anything hydraulic
mix('Step',2.6,[(0,721601,.6,1.5,D(rate=.5,db=0)),(.02,770586,1,3,D(rate=.8,db=-4)),(0,189779,0,2.4,D(rate=.8,db=-7,fo=1.6,hi=220))])
ST=14   # the storm comes first; strike times as in TripodStorm.cs
TH=[(t+5,*r) for t,*r in [(2.6,394959,.5,5.5,-8),(3.9,252692,25.45,30,-7),(4.9,522025,28.45,33,-6),(5.7,248121,2.9,7,-6),(6.35,243614,10.25,14,-5),(6.95,522025,96.4,100,-5),(7.5,434359,5.1,9,-4),(8,248121,38.25,42,-4),(8.4,394959,.5,5,-3),(8.8,243614,7.45,11,-3),(10.3,243614,7.45,14,1),(10.3,248121,38.25,45,-1)]]
mix('Rise',25,[(0,256862,3,22,D(rate=.85,db=-13,fi=5,fo=6)),(4,256862,3,22,D(rate=.7,db=-13,fi=5,fo=6)),(1.6,248121,20,26,D(rate=.6,db=-16,fi=.4,fo=2,hi=250)),(4.2,243614,10.25,14,D(rate=.6,db=-14,fi=.3,fo=2,hi=300)),(6,248121,20,26,D(rate=.7,db=-13,fi=.3,fo=2,hi=300))]+[(t,i,a,b,D(db=d,fi=.002,fo=2)) for t,i,a,b,d in TH]+[(l[0]+ST,*l[1:]) for l in [(0,483287,0,14,D(rate=.8,db=-3,fi=1.2,fo=2)),(1.0,322365,0,8,D(rate=.7,db=-6,fi=.5,fo=2)),(2.4,653294,0,4,D(rate=.6,db=0)),(3.6,587443,3.25,4.3,D(rate=.5,db=-7)),(4.9,721601,.6,1.5,D(rate=0.45,db=-2)),(5.8,721601,.6,1.5,D(rate=0.41,db=-2)),(6.7,721601,.6,1.5,D(rate=0.45,db=-2)),(7.0,653294,0,4,D(rate=.45,db=-4,fo=2)),(0.2,434359,1,9,D(rate=.8,db=-6,fi=.1,fo=2))]],3.2)
# the fall: blow, two steps, metal giving way, the crash at 5.2 s (IMPACT in rig.py), a slide and settling parts
CR=5.15
mix('Collapse',11,[(0,189779,0,3,D(rate=1.1,db=-9,fo=2)),(.15,653294,0,4,D(rate=.6,db=-9,fo=1.5)),(1.3,721601,.6,1.5,D(rate=0.45,db=-8)),(2.1,721601,.6,1.5,D(rate=0.41,db=-7)),(1.7,653294,0,4,D(rate=.42,db=-7,fi=.3,fo=2)),(2.9,653294,.3,4,D(rate=.5,db=-4,fi=.4,fo=1.5)),(CR,653294,0,4,D(rate=.5,db=-2)),(CR,721601,.6,1.5,D(rate=0.30,db=2)),(CR,237375,.3,3.4,D(rate=.45,db=0)),(CR,189779,0,5,D(rate=.7,db=-1,fo=2)),(CR+.3,483287,0,3.5,D(rate=.9,db=-6,fo=1.5)),(CR+.9,587443,3.25,4.3,D(rate=.5,db=-6)),(CR+2,322365,0,3,D(rate=.8,db=-12,fo=2))])
mix('Shield',1.1,[(0,449013,20,21.2,D(rate=1.7,db=-1,fi=.005,fo=.7)),(0,329516,.15,.9,D(rate=1.6,db=-8))])
mix('Tentacle',1.8,[(0,234547,0,1.6,D(rate=.7,db=0)),(.25,234547,.1,1.4,D(rate=.55,db=-6)),(.9,329516,.15,1,D(rate=1.2,db=-8))])
mix('Engine',8,[(0,883844,0,10,D(rate=.75,db=0,fi=.01,fo=.01)),(0,449013,24,34,D(rate=.5,db=-16,fi=.2,fo=.2))],1.2,1.5)
mix('Silent',.2,[(0,329516,.9,1.2,D(db=-60))]) if False else None
import re,urllib.request,os
ids=sorted({i for v in used.values() for i in v}); meta=P+'source/sounds/titles.json'; T=json.load(open(meta)) if os.path.exists(meta) else {}
for i in ids:
    if str(i) not in T:
        q=urllib.request.Request(f'https://freesound.org/s/{i}/',headers={'User-Agent':'Mozilla/5.0'}); r=urllib.request.urlopen(q,timeout=30); t=r.read().decode('utf8','ignore'); T[str(i)]=dict(title=re.search(r'property="og:title" content="([^"]*)"',t).group(1),url=f'https://freesound.org/s/{i}/',cc0='publicdomain/zero' in t)
json.dump(T,open(meta,'w'),indent=1); assert all(T[str(i)]['cc0'] for i in ids),[i for i in ids if not T[str(i)]['cc0']]
open(P+'source/sounds/credits.txt','w',encoding='utf8').write('\n'.join(f"{T[str(i)]['title']} - {T[str(i)]['url']} (used in {', '.join(k for k,v in used.items() if i in v)})" for i in ids)); print(len(ids),'recordings, all CC0')
