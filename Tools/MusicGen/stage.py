"""Küçük stüdyo: nota -> gerçek çalgı kayıtları (MuseScore_General ses bankası, MIT) -> karışım.

Kurulum (Ubuntu): apt install fluidsynth musescore-general-soundfont-lossless ffmpeg; pip install mido numpy scipy
Bütün parçalar: python3 uret.py çıktı_klasörü
"""
import numpy as np, mido, subprocess, os, re, random, wave
from concurrent.futures import ThreadPoolExecutor
from scipy.signal import butter, sosfilt, fftconvolve, lfilter
SF='/usr/share/sounds/sf2/MuseScore_General_Full.sf2'
SR=44100; PPQ=960
NN={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def N(s):
    if isinstance(s,int): return s
    m=re.match(r'([A-G])([#b]*)(-?\d)$',s); return NN[m[1]]+m[2].count('#')-m[2].count('b')+12*(int(m[3])+1)
def line(txt,start=0.0):
    """'C5:.5 r:1 D5:.5>' -> (vuruş, süre, nota, vurgu)"""
    out=[];t=start
    for tok in txt.split():
        if tok=='|': continue
        n,d=tok.split(':'); acc=1.0
        while d[-1] in '><~':
            acc*= {'>':1.18,'<':.78,'~':1.0}[d[-1]]; d=d[:-1]
        d=float(d)
        if n!='r': out.append([t,d,N(n),acc])
        t+=d
    return out,t
class Track:
    def __init__(s,song,name,prog,bank=0,gain=0,pan=0,send=.2,drum=False,hp=None,lp=None,late=0.0,jit=.006,expr=False,sat=0,width=1.0,eq=None):
        s.song=song;s.name=name;s.prog=prog;s.bank=bank;s.gain=gain;s.pan=pan;s.send=send;s.drum=drum;s.hp=hp;s.lp=lp;s.late=late;s.jit=jit;s.expr=expr;s.sat=sat;s.width=width;s.eq=eq or []
        s.ev=[];s.notes=[];s.bag=[];s.rnd=random.Random(sum(map(ord,name))*31+song.seed)
        song.tracks.append(s)
    def note(s,t,d,p,v,exact=False):
        """t,d vuruş; v 0..1"""
        p=N(p); tt=s.song.time(t); te=s.song.time(t+d)
        if not exact:
            tt+=s.late+s.rnd.gauss(0,s.jit); v*=1+s.rnd.gauss(0,.06)
        tt=max(0,tt); te=max(tt+.03,te)
        a=(tt,1,'on',p,int(max(1,min(127,v*127)))); b=(te,0,'off',p,0); s.ev+=[a,b]; s.notes.append((t,d,p,v)); s.bag.append((a,b))
    def cc(s,t,c,v,sec=False):
        s.ev.append(((t if sec else s.song.time(t)),.5,'cc',c,int(max(0,min(127,v)))))
    def bend(s,sec,semi):
        s.ev.append((sec,.4,'pb',int(max(-8192,min(8191,semi/2*8192))),0))
    def lead(s,txt,start,v=.7,leg=.97,vib=40,swell=True,scoop=0.0,oct=0,vibafter=.28,short=.0):
        """Üflemeli/yaylı ezgi: bağlı notalar, gecikmeli vibrato, nefes şişmesi"""
        ev,end=line(txt,start)
        for i,(t,d,p,a) in enumerate(ev):
            p+=12*oct; nxt=ev[i+1][0] if i+1<len(ev) else end
            L=d*leg if d>.3 or not short else d*short
            conn = i+1<len(ev) and abs(nxt-(t+d))<1e-6
            if conn and leg>=1: L=d+.04
            contour=1+.012*((p-70)/1.0)*.5
            ph=1+.08*np.sin((t-start)/8*2*np.pi)
            s.note(t,L,p,v*a*contour*ph)
            a0=s.song.time(t); a1=s.song.time(t+L); D=a1-a0
            if swell and s.expr:
                base=v*a*contour*ph*110+12
                k=max(2,int(D/.03))
                for j in range(k):
                    x=j/(k-1); env=(.80+.20*min(1,x*D/.09)) * (1+.10*np.sin(np.pi*min(1,x)) if D>.5 else 1) * (1-.22*max(0,(x-.72)/.28) if D>.35 else 1)
                    s.cc(a0+x*D,2,base*env,True)
            if vib:
                s.cc(a0,1,0,True)
                if D>.38:
                    st=a0+min(vibafter,D*.45)
                    for j in range(8): s.cc(st+j*.035,1,vib*(j+1)/8,True)
            if scoop and D>.3 and s.rnd.random()<.6:
                for j in range(6): s.bend(a0-.005+j*.013,-scoop*(1-j/5))
                s.bend(a0+.08,0)
        return end
    def midi(s,path):
        m=mido.MidiFile(ticks_per_beat=PPQ); tr=mido.MidiTrack(); m.tracks.append(tr)
        tr.append(mido.MetaMessage('set_tempo',tempo=500000)); ch=9 if s.drum else 0
        if not s.drum: tr.append(mido.Message('control_change',channel=ch,control=0,value=s.bank)); tr.append(mido.Message('control_change',channel=ch,control=32,value=0))
        tr.append(mido.Message('program_change',channel=ch,program=s.prog))
        last=0
        for e in sorted(s.ev,key=lambda e:(e[0],e[1])):
            tk=int(round(e[0]*2*PPQ)); dt=max(0,tk-last); last=max(last,tk)
            if e[2]=='on': msg=mido.Message('note_on',channel=ch,note=e[3],velocity=e[4],time=dt)
            elif e[2]=='off': msg=mido.Message('note_off',channel=ch,note=e[3],velocity=40,time=dt)
            elif e[2]=='cc': msg=mido.Message('control_change',channel=ch,control=e[3],value=e[4],time=dt)
            else: msg=mido.Message('pitchwheel',channel=ch,pitch=e[3],time=dt)
            tr.append(msg)
        m.save(path)
def filt(x,kind,f,order=2):
    return sosfilt(butter(order,f,kind,fs=SR,output='sos'),x,axis=0)
def peakq(x,f,db,q=1.0):
    A=10**(db/40);w=2*np.pi*f/SR;al=np.sin(w)/(2*q);c=np.cos(w)
    b=np.array([1+al*A,-2*c,1-al*A]);a=np.array([1+al/A,-2*c,1-al/A]);return lfilter(b/a[0],a/a[0],x,axis=0)
def shelf(x,f,db,hi=True):
    A=10**(db/40);w=2*np.pi*f/SR;c=np.cos(w);al=np.sin(w)/2*np.sqrt(2);r=2*np.sqrt(A)*al;s=1 if hi else -1
    b=np.array([A*((A+1)+s*(A-1)*c+r),-2*s*A*((A-1)+s*(A+1)*c),A*((A+1)+s*(A-1)*c-r)])
    a=np.array([(A+1)-s*(A-1)*c+r,2*s*((A-1)-s*(A+1)*c),(A+1)-s*(A-1)*c-r]);return lfilter(b/a[0],a/a[0],x,axis=0)
def room(sec=1.1,pre=.012,bright=5200,seed=3):
    r=np.random.default_rng(seed);n=int(sec*1.4*SR);t=np.arange(n)/SR
    ir=r.normal(size=(n,2))*np.exp(-6.9*t/sec)[:,None]
    hi=filt(r.normal(size=(n,2)),'low',bright)*np.exp(-6.9*t/sec)[:,None]
    lo=filt(hi,'low',1800)*np.exp(-t*1.2)[:,None]
    ir=hi*np.exp(-6*t)[:,None]+lo*1.6
    ir[:int(.006*SR)]*=np.linspace(0,1,int(.006*SR))[:,None]
    er=np.zeros((n,2))
    for k in range(9):
        d=int((.007+.0062*k+r.random()*.004)*SR); er[d,k%2]+=.9*(.78**k)*np.sign(r.random()-.3)
    ir=filt(ir,'high',220); ir/=np.sqrt((ir**2).sum(0)); er/=np.sqrt((er**2).sum(0)+1e-9)
    ir=ir*.85+er*.5
    return np.vstack([np.zeros((int(pre*SR),2)),ir])
class Song:
    def __init__(s,name,bpm,swing=0.0,seed=1,rv=1.1,bright=5200,title=''):
        s.name=name;s.bpm=bpm;s.swing=swing;s.seed=seed;s.tracks=[];s.rv=rv;s.bright=bright;s.title=title
    def time(s,b):
        """vuruş -> saniye; swing: sekizliğin ikinci yarısı gecikir"""
        fl=np.floor(b+1e-9);f=b-fl
        if s.swing:
            m=.5+s.swing
            f= f/.5*m if f<=.5 else m+(f-.5)/.5*(1-m)
        return (fl+f)*60/s.bpm
    def temizle(s,arka,ezgi,uzun=.9):
        """Ezgide uzun tınlayan notaya yarım ses komşu olan eşlik notalarını çıkarır (sürtünme olmasın)"""
        E=[(b,b+d,p) for t in s.tracks if t.name in ezgi for b,d,p,v in t.notes if d>=uzun]
        for t in s.tracks:
            if t.name not in arka: continue
            kal=[i for i,(b,d,p,v) in enumerate(t.notes) if not any((p-q)%12 in(1,11) and min(b+d,y)-max(b,x)>=.35 for x,y,q in E)]
            at={id(e) for i,g in enumerate(t.bag) if i not in set(kal) for e in g}
            t.ev=[e for e in t.ev if id(e) not in at]; t.notes=[t.notes[i] for i in kal]; t.bag=[t.bag[i] for i in kal]
    def render(s,length,out,tail=2.6,loop=False,lufs=-17):
        d=os.path.join(os.path.dirname(os.path.abspath(out)),f'tmp_{s.name}');os.makedirs(d,exist_ok=True)
        def one(t):
            p=f'{d}/{t.name}';t.midi(p+'.mid')
            subprocess.run(['fluidsynth','-ni','-q','-R','0','-C','0','-g','0.7','-r',str(SR),'-O','s16','-T','wav','-F',p+'.wav',SF,p+'.mid'],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
            w=wave.open(p+'.wav');return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2).astype(np.float64)/32768
        with ThreadPoolExecutor(4) as ex: raw=list(ex.map(one,s.tracks))
        n=int((s.time(length)+tail)*SR);mix=np.zeros((n,2));send=np.zeros((n,2));rep=[]
        for t,x in zip(s.tracks,raw):
            y=np.zeros((n,2));k=min(n,len(x));y[:k]=x[:k]
            fr=y[:len(y)//4410*4410].reshape(-1,4410,2); e=(fr**2).mean((1,2)); r0=np.sqrt(e[e>e.max()*10**-2.6].mean())+1e-9
            y=y/r0*.05
            if t.hp:y=filt(y,'high',t.hp)
            if t.lp:y=filt(y,'low',t.lp)
            for f,db,q in t.eq:y=peakq(y,f,db,q)
            if t.sat:y=np.tanh(y*t.sat*6)/(t.sat*6)*1.0
            if t.width!=1: m=y.mean(1,keepdims=True); y=m+(y-m)*t.width
            y*=10**(t.gain/20)
            th=(t.pan+1)*np.pi/4; y=y*np.array([np.cos(th),np.sin(th)])*np.sqrt(2)
            mix+=y;send+=y*t.send; rep.append((t.name,20*np.log10(np.sqrt((y**2).mean())+1e-9),np.abs(y).max()))
        ir=room(s.rv,bright=s.bright)
        wet=np.stack([fftconvolve(send[:,c],ir[:,c])[:n] for c in (0,1)],1)
        mix=mix+wet
        mix=filt(mix,'high',32); mix=shelf(mix,9000,1.5); mix=peakq(mix,320,-1.2,.8)
        # hafif sıkıştırma; yalnız tepeler yumuşar, müzik nefes alır
        lv=np.sqrt(filt((mix**2).mean(1),'low',4,1).clip(1e-9)); th=np.median(lv)
        g=np.where(lv>th,(lv/th)**(-.22),1.0); mix*=g[:,None]
        mix*=.105/np.sqrt((mix**2).mean())
        k=.55; ax=np.abs(mix); mix=np.where(ax<k,mix,np.sign(mix)*(k+(.92-k)*np.tanh((ax-k)/(.92-k))))
        if loop:
            L=int(s.time(length)*SR); tl=mix[L:]; mix=mix[:L].copy(); mix[:len(tl)]+=tl[:L]
        else:
            f=int(1.2*SR); mix[-f:]*=np.linspace(1,0,f)[:,None]
        pcm=(np.clip(mix,-1,1)*32767).astype('<i2'); w=wave.open(out+'.wav','wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR);w.writeframes(pcm.tobytes());w.close()
        r=subprocess.run(['ffmpeg','-hide_banner','-i',out+'.wav','-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr
        I=float(re.findall(r'I:\s+(-?[\d.]+) LUFS',r)[-1]); 
        g=min(10**((lufs-I)/20),.95/np.abs(mix).max()); pcm=(np.clip(mix*g,-1,1)*32767).astype('<i2')
        w=wave.open(out+'.wav','wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR);w.writeframes(pcm.tobytes());w.close()
        for ext,opt in(('.ogg',['-codec:a','libvorbis','-q:a','5']),('.mp3',['-codec:a','libmp3lame','-q:a','2'])):
            subprocess.run(['ffmpeg','-y','-loglevel','error','-i',out+'.wav',*opt,'-metadata',f'title={s.title}','-metadata','artist=Saat Dükkânı',out+ext],check=True)
        print(f'{s.name}: {len(mix)/SR:.1f} sn  {I+20*np.log10(g):.1f} LUFS  '+'  '.join(f'{a} {b:.0f}/{c:.2f}' for a,b,c in rep))
        return mix
# ---- akorlar
Q={'maj7':[0,4,7,11],'maj9':[0,4,7,11,14],'6':[0,4,7,9],'69':[0,4,7,9,14],'7':[0,4,7,10],'9':[0,4,7,10,14],'13':[0,4,10,14,21],'7b9':[0,4,7,10,13],'m':[0,3,7],'':[0,4,7],'m7':[0,3,7,10],'m9':[0,3,7,10,14],'m6':[0,3,7,9],'dim7':[0,3,6,9],'m7b5':[0,3,6,10],'7b13':[0,4,10,20],'sus':[0,5,7,10]}
def ch(sym):
    m=re.match(r'([A-G][#b]?)(.*)$',sym); r=NN[m[1][0]]+(1 if '#' in m[1] else -1 if 'b' in m[1][1:] else 0); return r%12,Q[m[2]]
def voice(sym,lo,hi,prev=None,rootless=False,n=4,acik=False):
    """Akoru [lo,hi] aralığında, öncekine en yakın dizilişle seslendir"""
    import itertools
    r,q=ch(sym); pcs=[(r+x)%12 for x in q]
    if rootless and len(pcs)>3: pcs=[(r+x)%12 for x in q if x%12 not in((0,7) if len(q)>4 else (0,))]
    pcs=list(dict.fromkeys(pcs))[:n]; best=None
    for base in itertools.product(*[[p for p in range(lo,hi+1) if p%12==pc] for pc in pcs]):
        b=sorted(base)
        if any(b[i+1]-b[i]<1 for i in range(len(b)-1)) or b[-1]-b[0]>16: continue
        if any(b[i+1]-b[i]<3 for i in range(1)) : pen=2
        else: pen=0
        c=pen+(sum(abs(x-y) for x,y in zip(b,prev)) if prev and len(prev)==len(b) else abs(np.mean(b)-(lo+hi)/2)*2)+.15*(b[-1]-b[0])
        if acik: c+=8*sum(b[i+1]-b[i]==1 for i in range(len(b)-1)) # yarım ses yan yana gelmesin
        if best is None or c<best[0]: best=(c,b)
    return best[1]
def clash(song,melo,chords):
    """Kontrol: ezginin uzun notaları akora uyuyor mu"""
    bad=[]
    for t,d,p,v in melo.notes:
        sym=[c for b,c in chords if b<=t+1e-6][-1]; r,q=ch(sym); iv=(p-r)%12
        if d>=.95:
            ok={x%12 for x in q}|{2,9} 
            if any(x in(4,) for x in q) and 10 not in q: ok|={11}
            if 3 in q: ok|={5}
            if iv not in ok: bad.append((round(t,2),p,sym,iv))
    return bad
