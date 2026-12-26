from stage import *
def make():
    s=Song('nisantasi',126,swing=.13,seed=5,rv=.9,title='Kahve Molası')
    dr=Track(s,'davul',40,gain=-5,send=.16,drum=True,jit=.004)
    ride=Track(s,'zil',32,gain=-10,pan=.25,send=.15,drum=True,jit=.004)
    bs=Track(s,'kontrbas',32,gain=-1,pan=-.05,send=.06,late=.006,jit=.005,hp=38,eq=[(90,2,.9),(800,-2,1)])
    pn=Track(s,'piyano',0,gain=-3.5,pan=-.28,send=.2,late=.004,jit=.007,width=.7,eq=[(300,-2.5,.8)])
    tp=Track(s,'trompet',59,bank=17,gain=0,pan=.12,send=.28,late=.016,jit=.008,expr=True,eq=[(2800,-2,1)])
    vb=Track(s,'vibrafon',11,gain=-6,pan=.34,send=.3,late=.01,jit=.006)
    ps=Track(s,'piyanosolo',0,gain=0,pan=-.1,send=.2,late=.012,jit=.009,width=.7,eq=[(300,-2,.8),(3000,1.5,1)])
    gt=Track(s,'gitar',26,gain=-1.5,pan=-.2,send=.2,late=.014,jit=.008,eq=[(2500,1.5,1)])
    A=['F6','D7b9','Gm7','C9','Am7','D7b9','Gm7','C9','F9','F9','Bb6','Bdim7']
    A1=A+['F6','D7b9','Gm7','C9']; A2=A+['Gm7','C9','F6','F6']
    B=['A7','A7','A7','A7','D9','D9','D9','D9','G13','G13','G13','G13','C9','C9','C9','C7b9']
    form=['F6','D7b9','Gm7','C9']+A1+A2+B+A2+A1+A1
    chords=[(i*2,c) for i,c in enumerate(form)]; R=random.Random(11); total=len(form)*2
    # yürüyen bas
    last=N('F2'); cs=form
    def near(pc,ref,lo=28,hi=50):
        return min([p for p in range(lo,hi) if p%12==pc%12],key=lambda p:(abs(p-ref),p))
    for i,c in enumerate(cs):
        r,q=ch(c); nr,_=ch(cs[(i+1)%len(cs)]); t=i*2
        same=i+1<len(cs) and cs[i+1]==c; first=i==0 or cs[i-1]!=c
        a=near(r,last if abs(last-40)<9 else 40) if first else near(r+7,last)
        if same: b=near(r+(q[1]),a) if first else near(r+q[1],a)
        else:
            tgt=near(nr,a); opts=[tgt-1,tgt+1,tgt-1,near(r+7,a)]; b=R.choice([o for o in opts if 28<=o<=52] or [a])
        for j,p in enumerate((a,b)):
            v=.74 if j==0 else .68
            bs.note(t+j,.92,p,v)
        if R.random()<.22: bs.note(t+1.5,.35,b,.42)
        last=b
    M1='''C5:.5 A4:.5 C5:.5> D5:1 r:.5 C5:.5 A4:.5 | Bb4:.5 G4:.5 Bb4:.5> C5:1 r:.5 Bb4:.5 G4:.5 | A4:.5 C5:.5 E5:.5> F#5:1 r:.5 E5:.5 D5:.5 | F5:1 D5:.5 Bb4:.5 A4:.5 G4:.5 E4:.5 r:.5 |
    C5:.5 A4:.5 C5:.5> Eb5:1 r:.5 C5:.5 A4:.5 | D5:.5 Bb4:.5 D5:.5> F5:1 r:.5 D5:.5 B4:.5 | '''
    e1='C5:1 A4:.5 F4:.5 F#4:.5 A4:.5 C5:.5 A4:.5 | Bb4:.5 D5:.5 C5:1> r:2'
    e2='Bb4:.5 D5:.5 C5:.5 Bb4:.5 A4:.5 G4:.5 E4:.5 G4:.5 | F4:1.5> r:2.5'
    MB='''C#5:3 r:.5 E5:.5 | G5:1.5 E5:.5 C#5:1 A4:1 | C5:3 r:.5 D5:.5 | F#5:1.5 D5:.5 C5:1 A4:1 | B4:3 r:.5 D5:.5 | F5:1.5 D5:.5 B4:1 G4:1 | Bb4:1.5 C5:.5 D5:1 E5:1 | G5:1 E5:.5 D5:.5 C5:.5 Bb4:.5 G4:.5 E4:.5'''
    # piyano: köksüz akorlar, caz ritmi
    prev=None; pats=[[(0,.35),(1.5,.4)],[(1.5,.5)],[(.5,.3),(1.5,.35)],[(1,.3)],[(0,1.1)],[(.5,1.0)]]
    for i,c in enumerate(cs):
        vo=voice(c,N('Bb3'),N('A4')+2,prev,rootless=True); prev=vo; t=i*2
        if t<8: pat=[(0,.4),(1.5,.4)] if i%2==0 else [(.5,.35),(1.5,.3)]
        else: pat=R.choice(pats)
        for o,d in pat:
            for k,p in enumerate(vo): pn.note(t+o+k*.006,d,p,(.44 if o%1 else .5)+.03*k)
    # davul: fırça ve zil
    for b in range(total):
        bar=b%4
        ride.note(b,.4,51,.5 if bar%2 else .42)
        if bar%2: ride.note(b+.5,.3,51,.33); dr.note(b,.2,44,.55)
        dr.note(b,.8,40,.42 if bar%2 else .34)
        if b%2==0: dr.note(b,.3,36,.26)
        if R.random()<.16: dr.note(b+.5,.2,38,.34)
        if bar==3 and (b//4)%4==3:
            for o,v in((0,.5),(.5,.42),(.75,.5)): dr.note(b+o,.2,38,v)
    ride.note(8,2,49,.4); ride.note(72,2,49,.35); ride.note(104,2,49,.38); ride.note(136,2,49,.3); ride.note(168,2,49,.4)
    # giriş: piyano "tik tak" sesi
    for b in range(0,8):
        vb.note(b,.5,'C6' if b%2==0 else 'A5',.42)
    tp.lead(M1+e1,8,.66,vib=30,scoop=.6); 
    tp.lead(M1+e2,40,.72,vib=30,scoop=.6)
    ev,_=line(M1+e2,40)
    for t,d,p,a in ev: vb.note(t,d,p+12 if p<72 else p,.4*a)
    # köprü: gitar
    ev,_=line(MB,72)
    for t,d,p,a in ev:
        gt.note(t,d*.95,p,.68*a)
        if d>=1.5:
            sym=[x for b,x in chords if b<=t+1e-6][-1]; r_,q_=ch(sym); lowp=next(x for x in range(p-3,p-10,-1) if (x-r_)%12 in [y%12 for y in q_])
            gt.note(t+.02,d*.9,lowp,.42)
    # köprüde piyano cevapları
    for t,x in((74,'E5:.5 G5:.5 A5:1'),(82,'D5:.5 F#5:.5 A5:1'),(90,'D5:.5 F5:.5 G5:1')):
        ev,_=line(x,t+.0)
        for a in ev: pn.note(a[0],a[1]*.8,a[2]+12,.42)
    tp.lead(M1+e2,104,.78,vib=34,scoop=.6)
    ev,_=line(M1+e2,104)
    for t,d,p,a in ev: gt.note(t,d*.9,p-12 if p>76 else p,.45*a)
    # piyano solosu: 16 ölçülük ezgi yürüyüşünün yarısı kadar, sonra trompet son kez
    PS='''A4:.5 C5:.5 D5:.5 F5:.5 F#5:.5> Eb5:.5 C5:.5 A4:.5 | Bb4:.5 D5:.5 F5:.5 A5:.5> G5:.5 E5:.5 D5:.5 Bb4:.5 | C5:.5 E5:.5 G5:1> r:.5 F#5:.5 Eb5:.5 C5:.5 | D5:.5 Bb4:.5 G4:1 r:.5 E4:.5 G4:.5 Bb4:.5 |
    A4:.5 C5:.5 Eb5:.5 G5:.5> F5:1 Eb5:.5 C5:.5 | D5:.5 F5:.5 G5:.5 Bb5:.5> Ab5:.5 F5:.5 D5:.5 B4:.5 | C5:1 A4:.5 C5:.5 F#5:.5 A5:.5 C6:.5> A5:.5 | Bb5:.5 A5:.5 G5:.5 F5:.5 E5:1 r:1'''
    for t,d,p,a in line(PS,136)[0]:
        ps.note(t,d*.96,p,(.7 if t%1 else .6)*a)
        if d>=1: ps.note(t+.01,d*.9,p-12,.4)
    tp.lead(M1+e1,168,.74,vib=32,scoop=.6)
    for t,d,p,a in line(M1+e1,168)[0]: vb.note(t,d,p+12 if p<72 else p,.42*a)
    # bitişte piyano süsü
    ev,_=line('A5:.5 C6:.5 A5:.5 G5:.5 F5:1',68)   # A2 sonu 70..
    for a in ev: pn.note(a[0],a[1]*.8,a[2],.4)
    s.temizle(['piyano'],['trompet','gitar','vibrafon'])
    bad=clash(s,tp,chords)+clash(s,gt,chords)+clash(s,ps,chords); print('uyumsuz',bad)
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'nisantasi',loop=True)
