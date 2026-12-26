from stage import *
def make():
    """Ana menü: 3/4 vals. Müzik kutusu gibi başlar, keman ve akordeon alır; tahta sesi saniyeyi sayar."""
    s=Song('menu',100,seed=17,rv=1.35,title='Dede Yadigârı')
    tk=Track(s,'tiktak',0,gain=-13,pan=.35,send=.25,drum=True,jit=.002)
    mk=Track(s,'muzikkutusu',10,gain=-5,pan=.25,send=.34,jit=.004)
    pn=Track(s,'piyano',0,gain=-4,pan=-.2,send=.26,jit=.007,width=.8,eq=[(300,-2,.8)])
    bs=Track(s,'kontrbas',45,gain=-4,send=.16,jit=.006,lp=2500)
    vn=Track(s,'keman',40,bank=17,gain=0,pan=-.06,send=.36,late=.01,jit=.008,expr=True,eq=[(3000,-3,1)])
    ce=Track(s,'cello',42,bank=17,gain=-4,pan=-.25,send=.34,late=.012,jit=.008,expr=True)
    ac=Track(s,'akordeon',21,bank=17,gain=-1.5,pan=.12,send=.28,late=.01,jit=.007,expr=True,eq=[(2500,-2,1)])
    A=['Gm','Gm','Cm','Cm','D7','D7','Gm','G7','Cm','F7','Bb','Eb','Am7b5','D7','Gm','D7']
    B=['Bb','Bb','F7','F7','F7','F7','Bb','D7','Gm','Cm','F7','Bb','Eb','A7','D7','D7']
    bars=['Gm','D7','Gm','D7']+A+B+A; total=len(bars)*3; chords=[(i*3,c) for i,c in enumerate(bars)]
    MA='''D5:1.5 C5:.5 Bb4:1 | G4:2 A4:.5 Bb4:.5 | C5:1.5 D5:.5 Eb5:1 | G5:3 | F#5:1.5 G5:.5 A5:1 | C5:2 Bb4:.5 A4:.5 | Bb4:1 D5:1 G5:1 | F5:2 r:1 |
    Eb5:1.5 F5:.5 G5:1 | A5:1 G5:.5 F5:.5 Eb5:1 | D5:1.5 Eb5:.5 F5:1 | G5:1 F5:.5 Eb5:.5 Bb4:1 | C5:1.5 D5:.5 Eb5:1 | D5:1 C5:.5 A4:.5 F#4:1 | G4:3 | r:1 A4:.5 Bb4:.5 C5:1'''
    MB='''F5:2 D5:1 | Bb4:1 C5:1 D5:1 | Eb5:2 C5:1 | A4:3 | Eb5:1 F5:1 G5:1 | A5:1.5 G5:.5 Eb5:1 | D5:3 | r:1 F#5:1 A5:1 | Bb5:2 A5:.5 G5:.5 | G5:1.5 F5:.5 Eb5:1 | F5:1 Eb5:1 C5:1 | D5:2 F5:1 | G5:1.5 F5:.5 Eb5:1 | E5:1.5 G5:.5 C#5:1 | D5:2 A4:1 | C5:1 Bb4:.5 A4:.5 F#4:1'''
    prev=None
    for i,c in enumerate(bars):
        t=i*3; r,q=ch(c); a=min([p for p in range(31,46) if p%12==r],key=lambda p:abs(p-38))
        soft=i<4
        for k in range(3): tk.note(t+k,.2,76 if (t+k)%2==0 else 77,.5)
        if not soft: bs.note(t,1.6,a if i%2==0 or bars[i-1]!=c else (a+7 if a<40 else a-5),.66)
        vo=voice(c,N('A3'),N('A4')+1,prev,n=3 if len(q)<4 else 4); prev=vo
        for k in(1,2):
            for j,p in enumerate(vo): pn.note(t+k+j*.008,.7,p,.4 if k==1 else .34)
        if not soft: pn.note(t,2.4,a+12,.42)
    for t,d,p,a in line('G5:.5 D6:.5 Bb5:.5 D6:.5 G5:1 | F#5:.5 D6:.5 A5:.5 D6:.5 F#5:1 | G5:.5 D6:.5 Bb5:.5 D6:.5 G6:1 | F#6:.5 D6:.5 C6:.5 A5:.5 F#5:1',0)[0]: mk.note(t,d*1.2,p,.6)
    a1,b0,a2=12,60,108
    vn.lead(MA,a1,.64,vib=60,scoop=.4,leg=1.0)
    for t,d,p,a in line(MA,a1)[0]:
        if d>=2: mk.note(t+1,.5,p+12,.4); mk.note(t+1.5,.5,p+12,.3)
    ac.lead(MB,b0,.68,vib=14,leg=1.0)
    ce.lead('Bb3:3 | F3:3 | A3:3 | C4:3 | F3:3 | Eb4:3 | D4:3 | C4:3 | Bb3:3 | G3:3 | A3:3 | Bb3:3 | G3:3 | A3:3 | F#3:3 | A3:2 r:1',b0,.5,vib=44,leg=1.0)
    vn.lead(MA,a2,.7,vib=60,scoop=.4,leg=1.0)
    ce.lead('G3:3 | D4:3 | Eb4:3 | C4:3 | A3:3 | F#3:3 | G3:3 | B3:3 | C4:3 | A3:3 | Bb3:3 | G3:3 | Eb4:3 | C4:3 | Bb3:3 | A3:2 r:1',a2,.52,vib=44,leg=1.0)
    for t,d,p,a in line(MA,a2)[0]: mk.note(t,d,p+12,.34*a)
    s.temizle(['piyano'],['keman', 'akordeon', 'cello'])
    print('uyumsuz',clash(s,vn,chords),clash(s,ac,chords),clash(s,ce,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'menu',loop=True)
