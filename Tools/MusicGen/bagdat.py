from stage import *
def make():
    s=Song('bagdat',134,seed=9,rv=1.2,title='Sahil Yolu')
    pc=Track(s,'vurmali',0,gain=-7,pan=.15,send=.18,drum=True,jit=.004)
    dr=Track(s,'davul',40,gain=-7,send=.12,drum=True,jit=.004)
    bs=Track(s,'bas',32,gain=-2,send=.05,late=.004,hp=38,eq=[(95,2,.9)])
    gt=Track(s,'gitar',24,gain=-1,pan=-.3,send=.2,late=.002,jit=.006,eq=[(250,-2.5,.8),(3500,1.5,1)])
    ep=Track(s,'rhodes',4,gain=-8,pan=.3,send=.28,jit=.008,lp=5200)
    fl=Track(s,'flut',73,bank=17,gain=0,pan=.08,send=.34,late=.014,jit=.008,expr=True)
    ac=Track(s,'akordeon',21,bank=17,gain=-1.5,pan=.14,send=.28,late=.012,jit=.007,expr=True,eq=[(2500,-2,1)])
    js=Track(s,'cazgitar',26,gain=-1,pan=-.05,send=.26,late=.014,jit=.009,eq=[(2200,1.5,1)])
    vb=Track(s,'vibrafon',11,gain=-9,pan=.4,send=.35,late=.008)
    prog=['Dmaj9','B7b9','Em9','A13','Dmaj9','Am9|D13','Gmaj9','Gm6','F#m7','B7b9','Em9','A13','D69','Bm7','Em9','A13']
    prog2=prog[:12]+['D69','Bm7','Em9','A13']; kopru=['Gmaj9','C9','F#m7','B7b9','Em9','Gm6','D69','A13']
    bars=['D69','A13']+prog+prog2+kopru+prog[:14]+['Em9','A13']; total=len(bars)*4; R=random.Random(4)
    chords=[]
    for i,b in enumerate(bars):
        x=b.split('|'); chords.append((i*4,x[0])); 
        if len(x)>1: chords.append((i*4+2,x[1]))
    def at(t): return [c for b,c in chords if b<=t+1e-6][-1]
    # gitar: baş parmak bas + akor ritmi (iki ölçülük kalıp)
    P=[[0,1.5,3],[1,2.5]]; P2=[[.5,1.5,3],[1,2.5,3.5]]; prev=None
    for i in range(len(bars)):
        pat=(P if (i//2)%2==0 else P2)[i%2]
        for o in pat:
            c=at(i*4+o+.5 if o==3.5 and i+1<len(bars) else i*4+o); vo=voice(c,N('F#3'),N('F#4')+1,prev,rootless=True); prev=vo
            d=.42 if o in(1.5,2.5) else .8
            for k,p in enumerate(vo): gt.note(i*4+o+k*.012,d,p,(.5 if o%1 else .56)+.03*k)
    last=N('D2')
    for i in range(len(bars)):
        for h in(0,2):
            c=at(i*4+h); r,q=ch(c); a=min([p for p in range(29,46) if p%12==r],key=lambda p:abs(p-37)); f=a+7 if a+7<46 else a-5
            if 6 in q and 7 not in q: f=a+6
            if h==0: bs.note(i*4,1.45,a,.74); bs.note(i*4+1.5,.45,f if at(i*4+2)==c else a+12 if a<34 else a,.55)
            else:
                split=at(i*4)!=c
                bs.note(i*4+2,1.45,a if split else f,.7); bs.note(i*4+3.5,.45,f if split else a,.52)
    for i in range(len(bars)):
        for e in range(8):
            pc.note(i*4+e*.5,.2,82,.5 if e%2 else .36)
            if i>=2: dr.note(i*4+e*.5,.2,42,.34 if e%2==0 else .24)
        for o in ([0,1.5,3] if i%2==0 else [1,2.5]): pc.note(i*4+o,.2,37,.62)
        if i>=2:
            for o in(0,1.5,2,3.5): dr.note(i*4+o,.3,36,.42 if o in(0,2) else .28)
        if i%8==1: 
            for o,p in((2.5,63),(3,63),(3.25,64),(3.5,64)): pc.note(i*4+o,.2,p,.5)
        if i>=18:
            for o,p in((1.5,63),(3,64),(3.5,64)): pc.note(i*4+o,.2,p,.38)
    M='''r:.5 F#5:.5 E5:.5 F#5:1> A5:1.5 | A5:.5 G5:.5 F#5:.5 D#5:2 r:.5 | r:.5 G5:.5 F#5:.5 G5:1> B5:1.5 | B5:.5 A5:.5 G5:.5 C#5:2 r:.5 |
    r:.5 C#5:.5 D5:.5 E5:1 F#5:1.5 | E5:1 C5:.5 B4:1 C5:.5 D5:1 | B4:.5 D5:.5 F#5:.5 A5:1.5 r:1 | Bb5:1 A5:.5 G5:.5 E5:2 |
    A5:1.5 E5:.5 F#5:2 | A5:.5 C6:.5 B5:.5 A5:.5 F#5:.5 D#5:1.5 | G5:1.5 F#5:.5 E5:.5 B4:1.5 | C#5:.5 E5:.5 G5:.5 F#5:1 E5:.5 C#5:1 |'''
    end1='D5:3 r:1 | r:.5 D5:.5 F#5:.5 A5:1 F#5:1.5 | G5:1 F#5:.5 E5:1 D5:.5 B4:1 | C#5:1.5 B4:.5 A4:1 r:1'
    end2='D5:3 r:1 | r:.5 D5:.5 F#5:.5 A5:1 B5:1.5 | G5:1 F#5:.5 E5:1 D5:.5 B4:1 | C#5:1.5 E5:.5 B4:.5 C#5:.5 E5:1'
    fl.lead(M+' '+end1,8,.66,vib=46,scoop=.35)
    ac.lead(M,72,.62,vib=14,oct=0); ac.lead(end2,120,.66,vib=14)
    # ikinci tur: flüt karşı ezgi, rhodes yastık
    fl.lead('r:2 D6:1 C#6:1 | B5:2 r:2 | r:2 E6:1 D6:1 | C#6:2 r:2 | r:4 | r:4 | r:2 D6:1 E6:.5 D6:.5 | D6:1 Bb5:1 r:2 | r:4 | r:4 | r:2 G5:1 B5:1 | C#6:1.5 B5:.5 A5:2',72,.42,vib=40)
    # köprü: vibrafon ve flüt birlikte, geniş nefesli
    BR='''B5:2.5 A5:.5 F#5:1 | E5:1.5 G5:.5 Bb5:1.5 A5:.5 | A5:2.5 F#5:.5 C#5:1 | D#5:1.5 F#5:.5 A5:1.5 C6:.5 | B5:2.5 G5:.5 F#5:1 | G5:1.5 Bb5:.5 E5:2 | F#5:1 A5:.5 B5:1 A5:1.5 | F#5:1 E5:.5 C#5:1 r:1.5'''
    fl.lead(BR,136,.62,vib=48,scoop=.35)
    for t_,d,p,a_ in line(BR,136)[0]: vb.note(t_,d,p-12 if p>76 else p,.5*a_)
    # gitar solosu (8 ölçü), sonra ezginin sonu flütte
    JS='''r:.5 F#4:.5 A4:.5 C#5:.5 E5:1 D5:.5 C#5:.5 | D#5:.5 C5:.5 A4:.5 F#4:.5 D#4:1 r:1 | r:.5 G4:.5 B4:.5 D5:.5 F#5:1 E5:.5 D5:.5 | C#5:.5 B4:.5 G4:.5 F#4:.5 E4:1 r:1 |
    F#4:.5 A4:.5 D5:.5 F#5:.5 A5:1 F#5:.5 E5:.5 | C5:.5 B4:.5 G4:.5 E4:.5 F#4:.5 C5:.5 B4:1 | D5:1 B4:.5 F#5:.5 A5:1 F#5:1 | E5:.5 D5:.5 Bb4:.5 G4:.5 E4:1 r:1'''
    for t_,d,p,a_ in line(JS,168)[0]: js.note(t_,d*.95,p,.66*a_)
    fl.lead(M.split('|',8)[8]+' '+end1,200,.66,vib=46,scoop=.35)
    ac.lead('F#4:2 A4:2 | A4:2 F#4:2 | G4:2 B4:2 | G4:2 E4:1 r:1 | F#4:3 r:1 | D5:2 A4:2 | B4:2 G4:2 | G4:2 E4:1 r:1',200,.34,vib=8)
    prev=None
    for i in range(18,len(bars)):
        for h in(0,2):
            c=at(i*4+h)
            if h and at(i*4)==c: continue
            vo=voice(c,N('D4'),N('F5'),prev,rootless=True);prev=vo
            for k,p in enumerate(vo): ep.note(i*4+h+k*.02,(2 if at(i*4)!=at(i*4+2) else 3.8),p,.42)
    for i in(2,6,10,14,17,20,24,28,33,43,47,51,55):
        vo=voice(at(i*4+2.5),N('A4'),N('C6'),None)
        for k,p in enumerate(vo): vb.note(i*4+2.5+k*.25,1.2,p,.45)
    # giriş: gitar + zil
    s.temizle(['gitar', 'rhodes'],['flut', 'akordeon', 'cazgitar'])
    print('uyumsuz',clash(s,fl,chords),clash(s,ac,chords),clash(s,js,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'bagdat',loop=True)
