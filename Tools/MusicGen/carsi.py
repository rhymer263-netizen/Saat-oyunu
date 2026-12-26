from stage import *
def make():
    """Kapalıçarşı: longa. Keman ve klarnet aynı ezgiyi süsleyerek çalar (heterofoni), kanun yerine santur, ud yerine
    naylon telli gitar, altta darbuka ve tef. Teslim (nakarat) her haneden sonra döner."""
    s=Song('carsi',132,seed=41,rv=.85,title='Çarşı Longası')
    dk=Track(s,'darbuka',0,gain=-3.5,pan=.08,send=.14,drum=True,jit=.003,eq=[(110,3,.9)])
    tf=Track(s,'tef',0,gain=-13,pan=-.35,send=.16,drum=True,jit=.004,hp=1500)
    bs=Track(s,'kontrbas',32,gain=-3,send=.06,late=.004,jit=.004,hp=38,eq=[(95,2,.9)])
    ud=Track(s,'ud',24,gain=-4,pan=-.28,send=.18,jit=.005,eq=[(220,2,.8),(3000,2,1)])
    kn=Track(s,'kanun',15,gain=-5,pan=.34,send=.24,jit=.005,eq=[(400,-2,.8)])
    vn=Track(s,'keman',40,bank=17,gain=0,pan=-.08,send=.26,late=.006,jit=.006,expr=True,eq=[(3000,-2.5,1)])
    cl=Track(s,'klarnet',71,bank=17,gain=0,pan=.14,send=.26,late=.008,jit=.006,expr=True)
    tk=Track(s,'tiktak',0,gain=-14,pan=.4,send=.2,drum=True,jit=.002)
    TC=['Am|Am','Dm|Am','Dm|G7','C|E7','Am|Am','Dm|Am','Dm|E7','Am|Am']
    H1=['Am','Am','Dm','E7','Am','F','Dm|E7','Am']; H2=['C','G7','C','Dm|G7','C','F','Dm|E7','Am']; H3=['E','E','Am|E','Dm|E','E','E','Dm|E','E7']
    bars=['Am','Am']+H1+TC+H2+TC+H3+TC; total=len(bars)*4; chords=[]
    for i,b in enumerate(bars):
        x=b.split('|'); chords.append((i*4,x[0]))
        if len(x)>1: chords.append((i*4+2,x[1]))
    def at(t): return [c for b,c in chords if b<=t+1e-6][-1]
    R=random.Random(8)
    sec=lambda i:'giris' if i<2 else ['H1','T1','H2','T2','H3','T3'][(i-2)//8]
    for i in range(len(bars)):
        t=i*4; k=sec(i); full=k[0]=='T'
        for h in(0,2):
            # nim sofyan: düm te-ke tek (te-ke)
            dk.note(t+h,.4,64,.86); dk.note(t+h+1,.2,60,.7)
            dk.note(t+h+.5,.1,62,.42)
            if full or k=='H3' or i%2: dk.note(t+h+.75,.1,61,.36)
            if full or R.random()<.5: dk.note(t+h+1.5,.1,60,.4); dk.note(t+h+1.75,.1,61,.34)
        if i%8==1 and i>1:
            for o in(2,2.25,2.5,2.75,3,3.25,3.5,3.75): dk.note(t+o,.1,60 if o%.5 else 63,.42+.1*(o-2))
        for e in range(8):
            if i>=2: tf.note(t+e*.5,.15,54,.5 if e%4==2 else .28)
            if k in('giris','H3') and e%2==0: tk.note(t+e*.5,.2,76 if e%4==0 else 77,.5)
        for h in(0,2):
            c=at(t+h); r,q=ch(c); a=min([p for p in range(31,46) if p%12==r],key=lambda p:abs(p-38)); f=a+7 if a+7<=46 else a-5
            if k!='H3': bs.note(t+h,.85,a if h==0 or at(t)!=c else f,.74); bs.note(t+h+1,.45,f if h==0 else a,.6); 
            else: bs.note(t+h,1.8,a,.62)
            vo=voice(c,N('A3'),N('A4')+1,None,n=3)
            for j,p in enumerate(vo):
                ud.note(t+h+.5+j*.012,.3,p,.5); ud.note(t+h+1.5+j*.012,.3,p,.46)
            ud.note(t+h,.5,a+12,.6)
    TT='''E5:.25 A5:.25 G#5:.25 A5:.25 B5:.25 A5:.25 G#5:.25 A5:.25 C6:.5> A5:.5 E5:.5 r:.5 | D5:.25 F5:.25 E5:.25 D5:.25 C5:.25 D5:.25 E5:.25 F5:.25 E5:.5> C5:.5 A4:.5 r:.5 |
    D5:.25 E5:.25 F5:.25 G5:.25 A5:.5> F5:.5 B5:.25 A5:.25 G5:.25 F5:.25 D5:.5 B4:.5 | C5:.25 D5:.25 E5:.25 F5:.25 G5:.5> E5:.5 G#5:.25 F5:.25 E5:.25 D5:.25 B4:.5 E5:.5 |
    E5:.25 A5:.25 G#5:.25 A5:.25 B5:.25 A5:.25 G#5:.25 A5:.25 C6:.5> A5:.5 E5:.5 r:.5 | D5:.25 F5:.25 E5:.25 D5:.25 C5:.25 D5:.25 E5:.25 F5:.25 E5:.5> C5:.5 A4:.5 r:.5 |
    F5:.25 E5:.25 D5:.25 F5:.25 A5:.5> F5:.5 E5:.25 D5:.25 C5:.25 B4:.25 G#4:.5 B4:.5 | A4:.25 C5:.25 E5:.25 A5:.25 C6:.25 B5:.25 A5:.25 G#5:.25 A5:1> r:1'''
    HH1='''A4:1.5 B4:.25 C5:.25 B4:.5 A4:.5 E4:1 | C5:1.5 D5:.25 E5:.25 D5:.5 C5:.5 A4:1 | F5:1.5 E5:.25 D5:.25 E5:.5 F5:.5 D5:1 | E5:.5 F5:.25 E5:.25 D5:.5 C5:.5 B4:2 |
    A4:1.5 B4:.25 C5:.25 B4:.5 A4:.5 E5:1 | F5:1.5 G5:.25 A5:.25 G5:.5 F5:.5 C5:1 | D5:.5 F5:.5 A5:.5 F5:.5 E5:.5 D5:.25 C5:.25 B4:.5 G#4:.5 | A4:2 r:1 E5:.5 E5:.5'''
    HH2='''G5:1 E5:.5 G5:.5 C6:1 G5:1 | F5:1 D5:.5 F5:.5 B5:1 G5:1 | E5:.5 F5:.25 E5:.25 D#5:.5 E5:.5 G5:.5 C6:.5 G5:1 | A5:.5 F5:.5 D5:.5 F5:.5 G5:.5 F5:.5 D5:.5 B4:.5 |
    G5:1 E5:.5 G5:.5 C6:1 G5:1 | A5:1 F5:.5 A5:.5 C6:1 A5:1 | D5:.5 F5:.5 A5:.5 F5:.5 G#5:.5 F5:.5 E5:.5 D5:.5 | C5:.5 B4:.25 C5:.25 A4:1 r:1 E5:.5 E5:.5'''
    HH3='''E5:.5 F5:.25 E5:.25 G#5:.5 F5:.5 E5:1 B4:1 | G#5:.5 A5:.25 G#5:.25 B5:.5 A5:.5 G#5:1 E5:1 | C6:.5 B5:.25 A5:.25 B5:.5 A5:.5 G#5:.5 F5:.5 E5:1 | F5:.5 G#5:.25 F5:.25 E5:.5 D5:.5 E5:2 |
    E5:.25 F5:.25 E5:.25 F5:.25 G#5:.5 F5:.5 E5:1 B4:1 | G#5:.25 A5:.25 G#5:.25 A5:.25 B5:.5 A5:.5 G#5:1 E5:1 | A5:.25 G#5:.25 F5:.25 E5:.25 F5:.25 E5:.25 D5:.25 C5:.25 B4:.25 C5:.25 D5:.25 E5:.25 F5:.25 G#5:.25 A5:.25 B5:.25 | E5:1> r:2 E5:.5 E5:.5'''
    def carpma(tr,ev,v):
        """Çarpma: uzun notalardan önce üst komşudan kısa süs"""
        for t,d,p,a in ev:
            if d>=.5 and R.random()<.4: tr.note(t-.06,.06,p+(1 if (p%12) in(4,8,11) else 2),v*.55)
    def kanun(ev,v,oct=0):
        for t,d,p,a in ev:
            p+=12*oct
            if d>=1:
                k=int(d/.25)
                for j in range(k): kn.note(t+j*.25,.24,p,v*a*(.95 if j==0 else .55+.05*(j%2)))
            else: kn.note(t,d*.95,p,v*a)
    P={k:(2+8*j)*4 for j,k in enumerate(['H1','T1','H2','T2','H3','T3'])}
    vn.lead(HH1,P['H1'],.68,vib=46,scoop=.35,leg=.98); carpma(vn,line(HH1,P['H1'])[0],.6)
    vn.lead(TT,P['T1'],.72,vib=34,leg=.9); kanun(line(TT,P['T1'])[0],.5)
    cl.lead(HH2,P['H2'],.7,vib=26,scoop=.45,leg=.97); carpma(cl,line(HH2,P['H2'])[0],.55)
    vn.lead('r:4 | r:4 | r:4 | r:4 | E5:2 E5:2 | F5:2 F5:2 | A5:2 G#5:2 | A5:1 r:3',P['H2'],.38,vib=44)
    cl.lead(TT,P['T2'],.7,vib=20,leg=.88); vn.lead(TT,P['T2'],.6,vib=34,leg=.9); kanun(line(TT,P['T2'])[0],.44)
    kanun(line(HH3,P['H3'])[0],.72)
    vn.lead('E4:4 | E4:4 | E4:2 E4:2 | F4:2 E4:2 | B4:4 | B4:4 | A4:2 G#4:2 | E4:2 r:2',P['H3'],.34,vib=36,leg=1.0)
    vn.lead(TT,P['T3'],.76,vib=34,leg=.9); cl.lead(TT,P['T3'],.62,vib=20,leg=.88); kanun(line(TT,P['T3'])[0],.46,1)
    for t,d,p,a in line('A3:.5 E4:.5 A4:.5 C5:.5 B4:.5 A4:.5 G#4:.5 B4:.5 | A4:.5 E4:.5 C4:.5 E4:.5 A3:1 r:1',0)[0]: ud.note(t,d,p,.78)
    s.temizle(['kanun', 'ud'],['keman', 'klarnet'])
    print('uyumsuz',clash(s,vn,chords),clash(s,cl,chords),clash(s,kn,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'carsi',loop=True)
