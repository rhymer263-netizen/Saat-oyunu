from stage import *
def make():
    s=Song('kadikoy',101,seed=33,rv=.8,title='Moda Funk')
    s16=.03
    dr=Track(s,'davul',9,gain=-2.5,send=.1,drum=True,jit=.003,sat=.8,eq=[(80,2,1),(400,-3,.8)])
    pc=Track(s,'perku',0,gain=-12,pan=.35,send=.15,drum=True,jit=.004)
    bs=Track(s,'bas',33,gain=-1.5,send=.02,late=.004,jit=.004,hp=36,sat=1.0,eq=[(100,2,.9),(900,2,1)])
    cv=Track(s,'klavinet',7,gain=-8,pan=-.4,send=.1,jit=.004,eq=[(1500,2,1)])
    wg=Track(s,'funkgitar',28,bank=8,gain=-9,pan=.42,send=.12,jit=.004,hp=250)
    og=Track(s,'org',18,gain=-9,pan=-.15,send=.2,hp=180)
    sz=Track(s,'saz',25,gain=-1.5,pan=.1,send=.18,late=.004,jit=.005,eq=[(2600,3,.9),(250,-3,.8)])
    sh=Track(s,'tel',105,gain=-9,pan=.16,send=.18,late=.006,jit=.005,hp=300)
    os_=Track(s,'orgsolo',16,gain=-2,pan=.05,send=.22,late=.006,jit=.005,hp=200,sat=.9,eq=[(1200,2,.8)])
    eg=Track(s,'elektro',29,gain=-3.5,pan=-.05,send=.24,late=.01,jit=.006,lp=4200,eq=[(900,2,.8)])
    V=['Em','D','C','Em']; W=['Em','G','Am','Em']; X=['Em','Em','B7','B7']
    Q['m']=[0,3,7]
    bars=['Em']*2+V+W+X+V+W+V+W+V+W; total=len(bars)*4
    chords=[(i*4,c) for i,c in enumerate(bars)]
    def at(t): return [c for b,c in chords if b<=t+1e-6][-1]
    R=random.Random(2)
    def g(t):  # hafif 16'lık salınım
        f=round((t%0.5)/.25); return t+(s16 if f==1 else 0)
    for i in range(len(bars)):
        t=i*4; brk=10<=i<14; last=False
        if last: dr.note(t,.3,36,.9); dr.note(t,3,49,.7); continue
        fill=i in(1,5,9,13,17,21,25,29,33,37)
        for o in ([0,.75,2.5] if i%2==0 else [0,1.75,2.5,2.75]):
            if i>=1 or o==0: dr.note(g(t+o),.2,36,.86 if o in(0,2.5) else .62)
        for o in(1,3):
            if not(fill and o==3): dr.note(t+o,.2,38,.84)
        for o in(1.75,2.25): dr.note(g(t+o),.1,38,.2+.06*R.random())
        for k in range(8):
            o=k*.5; op=(k==7 and i%4==3) or (k==3 and i%4==1)
            dr.note(t+o,.3,46 if op else 42,(.52 if k%2==0 else .36))
        for k in range(16):
            if k%2 and R.random()<.35: dr.note(g(t+k*.25),.1,42,.2)
        if fill:
            for o,p,v in((3,38,.7),(3.25,38,.5),(3.5,47,.7),(3.75,43,.75)): dr.note(g(t+o),.2,p,v)
        if i in(2,10,14,22,30): dr.note(t,2,49,.6)
        for k in range(16): pc.note(g(t+k*.25),.1,54 if k%4==2 else 70,.5 if k%4==2 else .3)
        if i>=6:
            for o,p in((.5,63),(.75,63),(1.5,64),(2.75,63),(3.5,64)): pc.note(g(t+o),.2,p,.5)
    BL={'Em':[(0,.55,28,.9),(.75,.2,40,.62),(1,.2,38,.6),(1.5,.4,35,.72),(2.25,.2,38,.6),(2.5,.4,40,.8),(3,.3,31,.7),(3.5,.2,33,.66),(3.75,.2,35,.66)]}
    def bass(c,i):
        r,q=ch(c); d=(r-4)%12; d=d-12 if d>7 else d
        if c=='B7': return [(0,.55,35,.9),(.75,.2,47,.6),(1.5,.4,42,.7),(2.25,.2,45,.6),(2.5,.4,47,.8),(3,.3,39,.7),(3.5,.4,42,.7)]
        b=[(o,l,p+d,v) for o,l,p,v in BL['Em']]
        if q[1]==4: b=[(o,l,p,v) for o,l,p,v in b if (p-r)%12!=3]
        return b
    for i,c in enumerate(bars):
        for o,l,p,v in bass(c,i): bs.note(g(i*4+o),l,p,v)
    prev=pv=None
    for i,c in enumerate(bars):
        t=i*4; vo=voice(c,N('G3'),N('G4'),prev,n=3);prev=vo; v2=voice(c,N('B3'),N('B4')+2,pv,n=3);pv=v2
        for o,l,v in((.5,.15,.6),(.75,.12,.45),(1.75,.2,.62),(2.75,.12,.5),(3.25,.12,.5),(3.5,.2,.6)):
            for p in (vo[0]-0,vo[1]): cv.note(g(t+o),l,p,v)
        if i>=2:
            for o,v in((1,.62),(1.25,.35),(2,.4),(2.25,.35),(3,.62),(3.25,.35),(3.75,.4)):
                for k,p in enumerate(v2): wg.note(g(t+o)+k*.006,.12,p+0,v)
        if 10<=i<22 or i>=30:
            for p in vo: og.note(t,3.9,p+12 if p<58 else p,.45)
    MV='''B4:.5> B4:.25 C5:.25 B4:.5 A4:.5 G4:.5 A4:.5 B4:1 | A4:.5> A4:.25 B4:.25 A4:.5 G4:.5 F#4:.5 G4:.5 A4:1 | G4:.5> G4:.25 A4:.25 G4:.5 F#4:.5 E4:.5 F#4:.5 G4:1 | F#4:.5 G4:.25 F#4:.25 E4:.5 D4:.5 E4:2 |'''
    MW='''E5:.75> D5:.25 E5:.5 D5:.5 B4:.5 D5:.5 E5:1 | D5:.75> C5:.25 D5:.5 B4:.5 G4:.5 B4:.5 D5:1 | C5:.5 B4:.25 A4:.25 G4:.5 A4:.5 B4:.5 C5:.25 B4:.25 A4:1 | B4:.5 A4:.25 G4:.25 F#4:.5 D4:.5 E4:2'''
    def saz(txt,start,v,harm=None):
        ev,_=line(txt,start)
        for t,d,p,a in ev:
            # tezene: uzun notada iki vuruş, başta çarpma
            hits=[(0,1.0)] if d<=.3 else [(0,1.0),(.25,.62)] if d<=.55 else [(0,1.0),(.5,.7),(.75,.55)] if d<=1.1 else [(0,1.0),(.5,.7),(1.0,.75),(1.25,.5),(1.5,.6)]
            if d>=.5 and R.random()<.5: sz.note(g(t)-.045,.05,p+(2 if (p%12) in(9,2,4,7) else 1),v*.55)
            for o,w in hits:
                if o<d:
                    sz.note(g(t+o),min(.5,d-o)*.98,p,v*w*a); sh.note(g(t+o),.2,p,v*w*.8)
                    if o==0: sz.note(g(t),.4,p-12,v*.45)
    saz(MV+' '+MW,8,.78)
    # kırılma: B7 üstünde hicaz org/elektro cümlesi
    BR='''E5:1.5> F5:.25 E5:.25 D#5:.5 E5:.5 B4:1 | G4:.5 A4:.5 B4:1> r:.5 B4:.25 C5:.25 B4:.5 A4:.5 | B4:.5 C5:.25 D#5:.25 E5:.5 F#5:1> E5:.5 D#5:1 | F#5:.5 E5:.25 D#5:.25 C5:.5 D#5:.5 B4:1.5> r:.5'''.replace('F5:.25 E5:.25','F#5:.25 E5:.25')
    eg.vib=0
    eg.lead(BR,40,.72,vib=26,leg=1.0,scoop=.8)
    saz(MV+' '+MW,56,.8)
    eg.lead(MV+' '+MW,56,.6,vib=22,leg=.98,scoop=.5)
    # org solosu
    OS='''E5:.5 G5:.25 A5:.25 B5:1> r:.25 A5:.25 B5:.25 D6:.25 B5:1 | A5:.5 F#5:.25 A5:.25 D6:1> r:.25 B5:.25 A5:.25 F#5:.25 A5:1 | G5:.5 E5:.25 G5:.25 C6:1> r:.25 B5:.25 A5:.25 G5:.25 E5:1 | E5:.25 F#5:.25 G5:.25 A5:.25 B5:.5 A5:.25 G5:.25 F#5:.5 D5:.5 E5:1 |
    B5:.25 B5:.25 r:.25 B5:.25 D6:.5 B5:.5 A5:.25 B5:.25 A5:.25 G5:.25 E5:1 | D6:.25 D6:.25 r:.25 D6:.25 E6:.5 D6:.5 B5:.25 D6:.25 B5:.25 A5:.25 G5:1 | C6:.5 A5:.25 C6:.25 E6:1> r:.25 D6:.25 C6:.25 B5:.25 A5:1 | B5:.25 A5:.25 G5:.25 F#5:.25 G5:.5 F#5:.5 E5:2'''
    for t,d,p,a in line(OS,88)[0]:
        os_.note(g(t),d*.93,p,.74*a)
        if d>=1: os_.note(g(t),d*.93,next(x for x in range(p-3,p-10,-1) if (x-ch(at(t))[0])%12 in [y%12 for y in ch(at(t))[1]]),.6)
    # son tur: saz ve elektro soru-cevap, org arkada
    saz(MV,120,.82); saz(MW,136,.82)
    eg.lead(MW,136,.62,vib=22,leg=.98,scoop=.5)
    for t,x in((123,'G5:.25 A5:.25 B5:.5'),(127,'F#5:.25 G5:.25 A5:.5'),(131,'E5:.25 F#5:.25 G5:.5')): eg.lead(x,t,.5,vib=0)
    s.temizle(['org', 'klavinet', 'funkgitar'],['saz', 'elektro', 'orgsolo'])
    print('uyumsuz',clash(s,eg,chords),clash(s,os_,chords),clash(s,sz,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'kadikoy',loop=True)
