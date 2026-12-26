from stage import *
def make():
    """Nişantaşı: büyük salon. Kuyruklu piyano ezgiyi blok akorla çalar, sonra geniş yaylı orkestrası alır; arp
    geçişleri, çelesta pırıltısı, kornonun karşı ezgisi, ortada viyolonsel ve keman solosu. Mi bemol majör; orta bölüm
    Sol bemole açılır. Çelesta girişte saat gibi iki notayla sayar."""
    s=Song('nisantasi',92,swing=.07,seed=27,rv=1.75,bright=6500,title='Kristal Avize')
    dr=Track(s,'davul',40,gain=-10,send=.14,drum=True,jit=.004)
    zl=Track(s,'zil',32,gain=-13,pan=.3,send=.25,drum=True,jit=.004)
    tm=Track(s,'timpani',47,gain=-13,send=.35,jit=.004)
    bs=Track(s,'kontrbas',32,gain=-3.5,pan=-.04,send=.09,late=.006,jit=.005,hp=36,eq=[(85,2,.9),(900,-2,1)])
    pn=Track(s,'piyano',0,gain=0,pan=-.12,send=.24,late=.006,jit=.006,width=.85,eq=[(300,-2,.8),(5000,3,.7)])
    kp=Track(s,'piyanoeslik',0,bank=8,gain=-9,pan=-.12,send=.24,jit=.007,width=.8,eq=[(300,-3,.8)])
    ar=Track(s,'arp',46,gain=-3.5,pan=.38,send=.38,jit=.003)
    ce=Track(s,'celesta',8,gain=-8,pan=.28,send=.42,jit=.004)
    v1=Track(s,'keman1',48,bank=21,gain=0,pan=-.3,send=.36,late=.012,jit=.008,expr=True,eq=[(3200,-1,1),(8000,3,.7)])
    v2=Track(s,'keman2',48,bank=26,gain=-3,pan=-.05,send=.36,late=.014,jit=.008,expr=True,eq=[(3000,-2,1)])
    yl=Track(s,'yayli',49,gain=-6,pan=.12,send=.42,jit=.01,eq=[(350,-1.5,.8)])
    kr=Track(s,'korno',60,bank=17,gain=-6,pan=.22,send=.42,late=.012,jit=.008,expr=True)
    vc=Track(s,'viyolonsel',42,bank=17,gain=0,pan=.08,send=.34,late=.01,jit=.007,expr=True)
    vs=Track(s,'kemansolo',40,bank=17,gain=0,pan=-.1,send=.36,late=.01,jit=.007,expr=True,eq=[(3000,-3,1)])
    G=['Ebmaj9','Gbmaj9','Bmaj9','Bb13']
    A=['Ebmaj9','Cm9','Abmaj9','Abm6','Gm7','C7b9','Fm9','Bb13']
    A2=['Ebmaj9','Cm9','Abmaj9','Db9','Gm7|C7b9','Fm9|Bb13','Eb69','Db13']
    B=['Gbmaj9','Ebm9','Abm9','Db13','Gbmaj9','Bmaj9','Fm7b5','Bb7b9']
    A3=A2[:7]+['Fm9|Bb13']
    bars=G+A+A2+B+A3; total=len(bars)*4; chords=[]
    for i,b in enumerate(bars):
        x=b.split('|'); chords.append((i*4,x[0]))
        if len(x)>1: chords.append((i*4+2,x[1]))
    def at(t): return [c for b,c in chords if b<=t+1e-6][-1]
    a1,a2,b0,a3=16,48,80,112
    H1='''G5:2.5 F5:.5 D5:1 | Eb5:1.5 D5:.5 Bb4:2 | C5:1 Eb5:1 G5:1 Bb5:1 | B5:1.5 Bb5:.5 F5:2 | F5:2.5 D5:.5 Bb4:1 | Db5:1.5 E5:.5 G5:1 Bb5:1 | Ab5:1.5 G5:.5 Eb5:1 C5:1 | D5:1.5 C5:.5 G4:1 r:1'''
    H2='''G5:2.5 F5:.5 D5:1 | Eb5:1.5 D5:.5 Bb4:2 | C5:1 Eb5:1 G5:1 Bb5:1 | Ab5:1.5 F5:.5 Eb5:2 | Bb5:1 F5:1 E5:1 Db5:1 | C5:1 Ab5:1 G5:1 D5:1 | Eb5:3 r:1 | r:4'''
    HB='''Bb4:1.5 Db5:.5 F5:2 | Gb5:1.5 F5:.5 Db5:2 | Eb5:1.5 Gb5:.5 Bb5:2 | B5:1 Bb5:1 F5:1 Eb5:1'''
    HB2='''Db5:1.5 F5:.5 Ab5:2 | Bb5:2 F#5:1 D#5:1 | B5:1.5 Ab5:.5 F5:1 Eb5:1 | D5:1 F5:1 Ab5:1 B5:1'''
    # ---- piyano: ezgi üstte, altında akor ve alt oktav (blok akor)
    def blok(txt,st,v,ust=0):
        for t,d,p,a in line(txt,st)[0]:
            r,q=ch(at(t)); w=v*a*(1.05 if d>=1.5 else .95)
            pn.note(t,d*.98,p,w)
            if ust: pn.note(t,d*.98,p+12,w*.7)
            pn.note(t+.008,d*.96,p-12,w*.72)
            if d>=1:
                ic=[x for x in range(p-11,p-2) if (x-r)%12 in{y%12 for y in q} and x%12!=p%12 and x-(p-12)>2]
                sec=ic[-1:] if len(ic)<2 else [ic[-1],ic[len(ic)//2-1]]
                for k,x in enumerate(dict.fromkeys(sec)): pn.note(t+.004*k,d*.95,x,w*.58)
    blok(H1,a1,.66)
    blok(H2,a3,.62,ust=1)
    # ---- giriş: çelesta saniyeyi sayar, arp akoru serer, piyano üç notalık çağrı
    for i,(x,y) in enumerate([('Bb6','G6'),('Bb6','F6'),('Bb6','F#6'),('C7','G6')]):
        for k in range(4): ce.note(i*4+k,.6,x if k%2==0 else y,.5 if k%2==0 else .4)
    def ser(t,sym,lo,adet,adim,v,tut=2.5):
        r,q=ch(sym); ust={x%12 for x in q}-({0} if 11 in q else {10} if 21 in q else set()) # üstte maj7 yanında kök çalınmaz
        ns=[p for p in range(lo,100) if (p-r)%12 in({x%12 for x in q} if p<lo+8 else ust)][:adet]
        for k,p in enumerate(ns): ar.note(t+k*adim,tut,p,v*(.85+.02*k))
    for i,c in enumerate(G): ser(i*4,c,N('Eb3')+(i%2),11,.125,.6,3)
    for t,x in((2.5,'D5:.5 F5:.5 G5:.5'),(6.5,'Db5:.5 F5:.5 Ab5:.5'),(10.5,'C#5:.5 F#5:.5 A#5:.5'),(13.5,'G5:.5 F5:.5 D5:.5 C5:.5')):
        for a in line(x.replace('A#5','Bb5'),t)[0]: pn.note(a[0],a[1]*1.4,a[2],.5); pn.note(a[0],a[1]*1.4,a[2]-12,.36)
    # ---- arp kayışları: bölüm başlarına
    def kay(son,sure,scale,lo,hi,v):
        ns=[p for p in range(lo,hi+1) if p%12 in scale]
        for k,p in enumerate(ns): ar.note(son-sure+sure*k/len(ns),1.2,p,v*(.55+.45*k/len(ns)))
    MI=[3,5,7,8,10,0,2]; SOL=[6,8,10,11,1,3,5]
    kay(a1,1.5,MI,N('Bb3'),N('D6'),.5); kay(a2,2,MI,N('Bb2'),N('F6'),.66); kay(b0,1.5,SOL,N('Db3'),N('Eb6'),.5); kay(a3,2,[10,11,2,3,5,7,8],N('Bb2'),N('F6'),.72)
    # ---- yaylı zemini
    prev=None
    for i,b in enumerate(bars):
        syms=b.split('|'); L=4/len(syms); t0=i*4
        for j,c in enumerate(syms):
            t=t0+j*L; lead_=a2<=t<b0 or t>=a3
            vo=voice(c,N('F3') if lead_ else N('G3'),N('D4')+(2 if lead_ else 7),prev,rootless=not lead_,n=4,acik=True); prev=vo
            for p in vo: yl.note(t,L*1.01,p,.5 if lead_ else .4)
        for k in range(16):
            x=k/15; top=96 if a2<=t0<b0 or t0>=a3 else 78
            if t0<a1: top=52+28*(t0+x*4)/16
            yl.cc(t0+x*3.9,11,top*(.84+.16*np.sin(np.pi*x)))
    # ---- yaylıların ezgisi
    v1.lead(H2,a2,.7,vib=46,leg=1.0,scoop=.15); v2.lead(H2,a2,.62,vib=40,leg=1.0,oct=-1)
    v1.lead(H2,a3,.8,vib=50,leg=1.0,scoop=.15); v2.lead(H2,a3,.72,vib=42,leg=1.0,oct=-1)
    kr.lead('Bb3:2 D4:2 | G3:2 Bb3:2 | Eb4:3 C4:1 | B3:2 F4:2 | D4:2 E4:2 | Eb4:2 D4:2 | Bb3:4 | Bb3:2 F4:2',a2,.6,vib=0,leg=1.0)
    kr.lead('Bb3:2 D4:2 | G4:2 D4:2 | Eb4:3 C4:1 | B3:2 F4:2 | D4:2 E4:2 | Eb4:2 D4:2 | Bb3:4 | C4:2 D4:2',a3,.66,vib=0,leg=1.0)
    # ---- orta bölüm: viyolonsel, sonra keman
    vc.lead(HB,b0,.7,vib=52,leg=1.0,scoop=.35,oct=-1)
    vs.lead(HB2,b0+16,.7,vib=56,leg=1.0,scoop=.3); vc.lead('Bb3:2 Ab3:2 | F#3:2 Bb3:2 | Ab3:2 B3:2 | Ab3:2 F3:2',b0+16,.5,vib=44,leg=1.0)
    for i in range(8):
        t=b0+i*4; r,q=ch(at(t)); ns=[p for p in range(N('Db3'),N('Eb5')) if (p-r)%12 in{x%12 for x in q}]
        ns=[p for j,p in enumerate(ns) if j==0 or p-ns[j-1]>1]; yol=ns[:7]; yol=yol+[yol[5]] if len(yol)==7 else (yol*2)[:8]
        for k,p in enumerate(yol): kp.note(t+k*.5,1.4,p,.5+.05*(k in(0,4)))
    for t,x in((b0+2.5,'Db6:.5 Ab6:.5 F6:.5'),(b0+10.5,'Bb5:.5 Gb6:.5 Eb6:.5'),(b0+18.5,'Bb5:.5 F6:.5 Db6:.5'),(b0+26.5,'F6:.5 Eb6:.5 B5:.5')):
        for a in line(x,t)[0]: ce.note(a[0],1,a[2],.46)
    # ---- piyano cevapları: yaylı ezgisinin nefes yerlerinde
    for t,x in((a2+2.5,'Bb5:.25 D6:.25 G6:.5 F6:.5'),(a2+6,'G5:.25 Bb5:.25 D6:.5 Eb6:.5 D6:.5'),(a2+14,'B5:.25 Eb6:.25 F6:.5 Ab6:1'),(a2+25,'G5:.25 Bb5:.25 C6:.25 Eb6:.25 F6:.5 G6:1.5'),(a2+28.5,'F6:.5 Eb6:.5 B5:.5 Bb5:.5 Ab5:.5 F5:.5 Eb5:.5'),(a3+25,'G5:.25 Bb5:.25 C6:.25 Eb6:.25 G6:.5 Bb6:1.5'),(a3+28.5,'Ab6:.5 G6:.5 Eb6:.5 D6:.5 C6:.5 G5:.5 F5:.5')):
        for a in line(x,t)[0]: pn.note(a[0],a[1]*1.2,a[2],.52)
    for t in(a1+15,a1+31,a2+24,a3+24): ser(t,at(t),N('Bb3'),8,.125,.5,2)
    # sol el ve eşlik
    for i in range(4,len(bars)):
        t=i*4
        if b0<=t<a3: continue
        for h in(1,3):
            vo=voice(at(t+h),N('G3'),N('F4'),None,rootless=True,n=3,acik=True)
            for j,p in enumerate(vo): kp.note(t+h+j*.006,.8,p,.4)
    # ---- kontrbas: önce iki vuruşlu, son bölümde yürür
    R=random.Random(4)
    def near(pc,ref): return min([p for p in range(28,47) if p%12==pc%12],key=lambda p:(abs(p-ref),p))
    last=39
    for i in range(len(bars)):
        t=i*4
        for h in(0,2):
            c=at(t+h); r,q=ch(c); yeni=h==0 or at(t)!=c; nx=ch(at((t+h+2)%total))[0]
            p=near(r if yeni else r+(6 if 6 in q else 7),last); last=p
            if t>=a3 and i<len(bars)-1:
                bs.note(t+h,.95,p,.72); g_=near(nx,p); y=g_+(1 if p>=g_ else -1); bs.note(t+h+1,.9,y if 28<=y<=47 and (h==2 or at(t)!=at(t+2)) else near(r+q[1],p),.6)
            else:
                bs.note(t+h,1.85,p,.68 if h==0 else .58)
                if h==2 and i>=4 and R.random()<.5: g_=near(nx,p); bs.note(t+3.5,.45,g_-1 if g_>28 else g_+1,.42)
    # ---- fırça, zil, timpani
    for b in range(a1,total):
        sakin=b0<=b<b0+16; k=b%4
        if not sakin:
            dr.note(b,.9,40,.34 if k%2 else .26)
            if k%2: dr.note(b,.2,44,.42)
            if k==3 and R.random()<.4: dr.note(b+.5,.2,38,.24)
        if b>=a3: zl.note(b,.5,51,.42 if k%2 else .34); (zl.note(b+.5,.4,51,.26) if k%2 else None)
    for t,v in((a2,.34),(b0+16,.24),(a3,.46)): zl.note(t,3,49,v)
    for son,v in((a2,.42),(a3,.6)):
        for k in range(12): tm.note(son-1.5+k*.125,.14,'Bb2',v*(.35+.6*k/12))
        tm.note(son,1.5,'Eb3',v)
    s.temizle(['yayli','piyanoeslik','arp','korno'],['piyano','keman1','viyolonsel','kemansolo'])
    print('uyumsuz',clash(s,v1,chords),clash(s,vc,chords),clash(s,vs,chords),clash(s,kr,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'nisantasi',loop=True)
