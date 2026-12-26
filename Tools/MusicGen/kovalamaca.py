from stage import *
def make():
    """Hırsız kovalamacası: 9/8 roman havası (2+2+2+3), Re hicaz. Bir ölçü 4,5 vuruş."""
    s=Song('kovalamaca',152,seed=63,rv=.75,title='Yakalayın Şunu!')
    dk=Track(s,'darbuka',0,gain=-3,pan=.06,send=.12,drum=True,jit=.003,eq=[(110,3,.9)])
    dv=Track(s,'davul',48,gain=-6,send=.14,drum=True,jit=.003)
    tf=Track(s,'tef',0,gain=-11,pan=-.35,send=.14,drum=True,jit=.004,hp=1500)
    tb=Track(s,'tuba',58,gain=-2.5,send=.1,jit=.004,lp=2600)
    cb=Track(s,'cumbus',105,gain=-6,pan=.35,send=.14,jit=.004,hp=180)
    cl=Track(s,'klarnet',71,bank=17,gain=1,pan=-.05,send=.2,late=.004,jit=.005,expr=True)
    vn=Track(s,'keman',40,bank=17,gain=-1,pan=.16,send=.22,late=.005,jit=.005,expr=True,eq=[(3000,-2,1)])
    ak=Track(s,'akordeon',21,gain=-10,pan=-.3,send=.18,jit=.005)
    A=['D','D','Cm','D','D','Gm','Cm','D']; B=['Gm','F','Eb','D']*2; C=['D','Cm','D','Cm','Gm','Gm','Cm','D']
    bars=['D','D']+A+B+A+C+B; n=len(bars); total=n*4.5; chords=[(i*4.5,c) for i,c in enumerate(bars)]
    MA='''D5:.5 Eb5:.5 F#5:.5 G5:.5 A5:1> G5:.5 F#5:.5 Eb5:.5 | F#5:.5 G5:.5 A5:.5 Bb5:.5 A5:1> r:1.5 | C6:.5 Bb5:.5 A5:.5 G5:.5 Eb5:1> G5:.5 F#5:.5 Eb5:.5 | F#5:.5 Eb5:.5 D5:1 D5:1> r:1.5 |
    D5:.5 Eb5:.5 F#5:.5 G5:.5 A5:1> G5:.5 F#5:.5 Eb5:.5 | G5:.5 A5:.5 Bb5:.5 C6:.5 D6:1> r:1.5 | C6:.5 D6:.25 C6:.25 Bb5:.5 A5:.5 G5:1 F#5:.5 G5:.5 Eb5:.5 | D5:1 D5:1 D5:1> r:1.5'''
    MB='''Bb5:.5 A5:.5 G5:1 D5:1 G5:.5 A5:.5 Bb5:.5 | A5:.5 G5:.5 F5:1 C5:1 F5:.5 G5:.5 A5:.5 | G5:.5 F5:.5 Eb5:1 Bb4:1 Eb5:.5 F5:.5 G5:.5 | F#5:.5 G5:.5 A5:1 F#5:1> r:1.5 |
    Bb5:.5 A5:.5 G5:.5 A5:.5 Bb5:1 G5:.5 A5:.5 Bb5:.5 | A5:.5 G5:.5 F5:.5 G5:.5 A5:1 F5:.5 G5:.5 A5:.5 | G5:.5 F5:.5 Eb5:.5 F5:.5 G5:1 Eb5:.5 F5:.5 G5:.5 | F#5:.5 G5:.5 A5:.5 C6:.5 A5:1> r:1.5'''
    MC='''A5:.25 Bb5:.25 A5:.25 G5:.25 F#5:.5 A5:.5 D5:1 A5:.5 A5:.5 A5:.5 | G5:.25 A5:.25 G5:.25 F5:.25 Eb5:.5 G5:.5 C5:1 G5:.5 G5:.5 G5:.5 | A5:.25 Bb5:.25 A5:.25 G5:.25 F#5:.5 A5:.5 D6:1 C6:.5 Bb5:.5 A5:.5 | G5:.25 A5:.25 G5:.25 F5:.25 Eb5:.5 G5:.5 C5:1 r:1.5 |
    D5:.5 G5:.5 Bb5:.5 G5:.5 D6:1> C6:.5 Bb5:.5 A5:.5 | Bb5:.5 A5:.5 G5:.5 F#5:.5 G5:1 r:1.5 | C6:.25 D6:.25 C6:.25 Bb5:.25 A5:.25 Bb5:.25 A5:.25 G5:.25 Eb5:1 G5:.5 F#5:.5 Eb5:.5 | D5:1 A4:1 D5:1> r:1.5'''
    prev=None; R=random.Random(3)
    for i,c in enumerate(bars):
        t=i*4.5; full=i>=2; r,q=ch(c)
        for o,p,v in((0,64,.9),(1,60,.72),(2,64,.8),(3,60,.74),(3.5,62,.6),(4,60,.76)): dk.note(t+o,.2,p,v)
        for o in(.5,.75,1.5,1.75,2.5,2.75,3.75,4.25):
            if R.random()<(.75 if full else .4): dk.note(t+o,.1,61 if o%.5 else 62,.36)
        if full:
            dv.note(t,.4,36,.8); dv.note(t+2,.4,36,.6); dv.note(t+3,.2,38,.4)
            for e in range(9): tf.note(t+e*.5,.12,54,.55 if e in(2,6,8) else .3)
        if i in(1,9,17,25,33):
            for k in range(6): dv.note(t+3+k*.25,.1,38,.34+.08*k)
        a=min([p for p in range(31,46) if p%12==r],key=lambda p:abs(p-38)); f=a+7 if a+7<=46 else a-5
        for o,p,d in((0,a,.5),(1,f,.4),(2,a,.5),(3,f,.6)): tb.note(t+o,d,p,.74 if o==0 else .6)
        vo=voice(c,N('A3'),N('A4'),prev,n=3); prev=vo
        for o in(.5,1.5,2.5,3.5,4):
            for j,p in enumerate(vo): cb.note(t+o+j*.006,.2,p,.56); (ak.note(t+o,.16,p,.45) if full else None)
    P=lambda k:(2+8*k)*4.5
    cl.lead(MA,P(0),.76,vib=20,leg=.88,scoop=.35)
    vn.lead(MB,P(1),.72,vib=34,leg=.9); cl.lead(MB,P(1),.52,vib=0,leg=.86,oct=0)
    cl.lead(MA,P(2),.78,vib=20,leg=.88,scoop=.35); vn.lead(MA,P(2),.6,vib=30,leg=.88)
    vn.lead(MC,P(3),.76,vib=30,leg=.88)
    for t,x in((P(3)+3*4.5+3,'G4:.5 F#4:.5 Eb4:.5'),(P(3)+5*4.5+3,'Bb4:.5 A4:.5 G4:.5')): cl.lead(x,t,.66,vib=0,leg=.85)
    cl.lead(MB,P(4),.76,vib=20,leg=.88); vn.lead(MB,P(4),.62,vib=30,leg=.88)
    for t,d,p,a in line('D4:.5 A4:.5 D5:.5 Eb5:.5 D5:1 C5:.5 Bb4:.5 A4:.5 | D4:.5 A4:.5 D5:.5 Eb5:.5 F#5:1> r:1.5',0)[0]: cb.note(t,d,p,.8)
    print('uyumsuz',clash(s,cl,chords),clash(s,vn,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'kovalamaca',loop=True)
