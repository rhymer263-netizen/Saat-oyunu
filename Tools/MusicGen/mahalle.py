from stage import *
def make():
    s=Song('mahalle',116,swing=.04,seed=21,rv=.95,title='Dalgın Rıza')
    tk=Track(s,'tiktak',0,gain=-7,pan=.3,send=.2,drum=True,jit=.002)
    dr=Track(s,'davul',40,gain=-6.5,pan=-.05,send=.18,drum=True,jit=.004)
    tb=Track(s,'tuba',58,gain=-3.5,send=.14,late=.004,jit=.005,lp=2500)
    pz=Track(s,'pizz',45,gain=-3,pan=-.25,send=.26,jit=.006)
    ak=Track(s,'akordeon',21,gain=-8,pan=-.35,send=.2,jit=.006)
    cl=Track(s,'klarnet',71,bank=17,gain=.5,pan=.1,send=.26,late=.008,jit=.006,expr=True)
    bn=Track(s,'fagot',70,bank=17,gain=-2,pan=-.15,send=.24,late=.006,expr=True)
    xy=Track(s,'ksilofon',13,gain=-8,pan=.35,send=.25,jit=.004)
    st=Track(s,'keman',40,bank=17,gain=-1,pan=.05,send=.34,late=.01,jit=.008,expr=True,eq=[(3000,-3,1)])
    vl=Track(s,'yayli',49,bank=20,gain=-8,pan=.25,send=.4,jit=.01)
    A=[('Dm','Dm'),('Dm','Dm'),('A7','A7'),('Dm','Dm'),('Gm','Gm'),('Dm','Dm'),('A7','A7'),('Dm','A7')]
    A2=A[:7]+[('Dm','C7')]
    B=[('F','F'),('C7','C7'),('Dm','Dm'),('A7','A7'),('Bb','Bb'),('F','F'),('Gm','A7'),('Dm','A7')]
    C=[('D7','D7'),('D7','D7'),('Gm','Gm'),('Gm','Gm'),('D7','D7'),('D7','D7'),('Gm','Gm'),('A7','A7')]
    bars=[('Dm','Dm')]*2+A2+B+A[:7]+[('Dm','Dm')]+C+A2+[('Dm','Dm'),('Dm','A7')]
    chords=[(i*4+h*2,c) for i,b in enumerate(bars) for h,c in enumerate(b)]; total=len(bars)*4
    Q['m']=[0,3,7]
    def at(t): return [c for b,c in chords if b<=t+1e-6][-1]
    # tik tak: tahta blok
    for b in range(total):
        tk.note(b,.2,76 if b%2==0 else 77,.55 if b%2==0 else .45)
        if b>=8 and (b//4)%2 and b%4==3: tk.note(b+.5,.2,76,.35)
    # um-pa: tuba/pizz bas + akordeon ve pizzicato akor
    prev=None
    for b in range(total):
        i=b//4; c=at(b); r,q=ch(c); 
        lo=min([p for p in range(33,47) if p%12==r],key=lambda p:abs(p-39)); fi=lo+7 if lo+7<=46 else lo-5
        if b%2==0:
            p=lo if b%4==0 or at(i*4)!=c else fi
            pz.note(b,.4,p,.72); 
            if i>=2: tb.note(b,.42,p,.6)
        elif i>=1:
            vo=voice(c,N('A3'),N('G4'),prev,n=3); prev=vo
            for k,p in enumerate(vo):
                pz.note(b+k*.004,.3,p,.42); ak.note(b+k*.004,.26,p,.5)
        if i>=2 and i<10 and b%4==3 : pz.note(b+.5,.3,fi-1 if at(b+1)!=c else lo+3,.4)
    # davul: fırça trampet
    for b in range(8,total):
        i=b//4
        if b%2==0: dr.note(b,.2,36,.5)
        else: dr.note(b,.2,38,.45)
        if i>=10: dr.note(b+.5,.2,42,.32)
        if b%2: dr.note(b,.2,54,.34 if i>=10 else .22)
        if b%8==0: dr.note(b,1,81,.4)
        if 18<=i<26 or 34<=i<42: dr.note(b+.5,.2,38,.28); 
        if i in(9,17,25,33,41) and b%4>=2:
            for o in(0,.25,.5,.75): dr.note(b+o,.12,38,.3+.12*(b%4-2)+.1*o)
    dr.note(40,2,49,.45); dr.note(72,2,49,.5); dr.note(136,2,49,.52)
    T='''A4:.5 r:.5 A4:.5 G#4:.5 A4:.5 D5:.5 F5:.5> r:.5 | E5:.5 r:.5 E5:.5 D#5:.5 E5:.5 F5:.5 D5:.5> r:.5 | C#5:.5 r:.5 C#5:.5 D5:.5 E5:.5 G5:.5 Bb5:.5> r:.5 | A5:1> r:.5 F5:.5 D5:1 r:1 |
    Bb4:.5 r:.5 Bb4:.5 A4:.5 Bb4:.5 D5:.5 G5:.5> r:.5 | F5:.5 r:.5 F5:.5 E5:.5 F5:.5 A5:.5 D5:.5> r:.5 | C#5:.5 D5:.5 E5:.5 F5:.5 G5:.5 F5:.5 E5:.5 C#5:.5 | '''
    e1='D5:1> r:.5 A4:.5 D4:1 r:1'; e2='D5:.5 F5:.5 A5:.5 F5:.5 D5:1> r:1'
    cl.lead(T+e1,8,.66,short=.62,leg=.9,vib=22)
    # fagot cevap: boş ölçü sonları
    for t,x in((20,'r:2.5 A3:.5 C#4:.5 D4:.5'),(36,'r:2 E3:.5 F3:.5 G3:.5 Bb3:.5')): bn.lead(x,t,.62,short=.6,vib=0)
    bn.lead('D3:.5 r:.5 A2:.5 r:.5 D3:.5 E3:.5 F3:.5 G3:.5 | A3:.5 r:.5 A3:.5 G#3:.5 A3:.5 r:1.5',0,.64,short=.6,vib=0)
    MB='''C5:1.5 D5:.5 C5:1 A4:1 | Bb4:1.5 C5:.5 Bb4:1 G4:1 | A4:1.5 Bb4:.5 A4:1 F4:1 | E5:1.5 F5:.5 E5:1 C#5:1 | D5:1.5 F5:.5 Bb5:1.5> A5:.5 | A5:1.5 G5:.5 F5:1 C5:1 | Bb4:1 D5:.5 G5:.5 F5:.5 E5:.5 C#5:1 | D5:2 r:2'''
    st.lead(MB,40,.68,vib=62,scoop=.5,leg=1.0)
    prev=None
    for i in range(10,18):
        for h in(0,2):
            c=at(i*4+h)
            if h and at(i*4)==c: continue
            vo=voice(c,N('F4'),N('F5'),prev,n=3);prev=vo
            for p in vo: vl.note(i*4+h,2 if at(i*4)!=at(i*4+2) else 3.9,p,.42)
    # klarnet süsleri köprüde
    for t,x in((46,'r:0 C5:.25 E5:.25 G5:.25 E5:.25 C5:.5 r:.5'),(54,'r:0 E5:.25 G5:.25 A5:.25 G5:.25 E5:.5 r:.5'),(70,'A4:.25 C#5:.25 E5:.25 G5:.25 A5:.5 r:.5')): cl.lead(x.replace('r:0 ',''),t,.46,vib=0,leg=.95)
    cl.lead(T+e2,72,.72,short=.62,leg=.9,vib=22)
    ev,_=line(T+e2,72)
    for t,d,p,a in ev: xy.note(t,.3,p+12 if p<78 else p,.55*a)
    st.lead('r:2 A5:.5 G5:.5 F5:1 | r:4 | r:2 G5:1 E5:1 | F5:2 r:2 | r:2 G5:.5 F5:.5 D5:1 | r:4 | A5:2 G5:1 E5:1 | D5:2 r:2',72,.4,vib=50) 
    # C: fagotun dedektif yürüyüşü (Re hicaz), ksilofon ve pizzicato cevap verir
    MC='''D3:.5 r:.5 F#3:.5 G3:.5 A3:.5 r:.5 D3:.5 r:.5 | C4:.5 Bb3:.5 A3:.5 G3:.5 F#3:1> r:1 | G3:.5 r:.5 A3:.5 Bb3:.5 D4:.5 r:.5 G3:.5 r:.5 | C4:.5 Bb3:.5 A3:.5 Bb3:.5 G3:1> r:1 |
    D4:.5 r:.5 C4:.5 Bb3:.5 A3:.5 r:.5 F#3:.5 r:.5 | Eb4:.5 D4:.5 C4:.5 Bb3:.5 A3:1> r:1 | Bb3:.5 D4:.5 G4:.5 F4:.5 Eb4:.5 D4:.5 C4:.5 Bb3:.5 | A3:.5 C#4:.5 E4:.5 G4:.5 F4:.5 E4:.5 C#4:.5 A3:.5'''
    bn.lead(MC,104,.78,short=.62,leg=.9,vib=16)
    for t,x in((111,'F#5:.25 G5:.25 A5:.5'),(119,'Bb5:.25 A5:.25 G5:.5'),(127,'C6:.25 Bb5:.25 A5:.5')):
        for a in line(x,t)[0]: xy.note(a[0],.3,a[2],.62); pz.note(a[0],.3,a[2]-12,.5)
    cl.lead('Bb4:.5 D5:.5 G5:.5 F5:.5 Eb5:.5 D5:.5 C5:.5 Bb4:.5 | A4:.5 C#5:.5 E5:.5 G5:.5 F5:.5 E5:.5 C#5:.5 A4:.5',128,.5,short=.62,leg=.9,vib=0)
    # Son tur: keman ezgiyi alır, klarnet altından üçlü/altılı gider
    st.lead(T+e1,136,.7,short=.7,leg=.95,vib=40)
    for t,d,p,a in line(T+e1,136)[0]:
        r_,q_=ch(at(t)); lo=next(x for x in range(p-3,p-10,-1) if (x-r_)%12 in [y%12 for y in q_]); cl.note(t,d*.62,lo,.5*a)
    for b in range(136,168,2): cl.cc(b,2,72)
    for t,d,p,a in line(T+e1,136)[0]:
        if t%1==0: xy.note(t,.3,p+12 if p<74 else p,.42*a)
    # Kapanış: tik tak ve fagot, başa döner
    bn.lead('D3:.5 r:.5 A2:.5 r:.5 D3:.5 E3:.5 F3:.5 G3:.5 | A3:.5 r:.5 A3:.5 G#3:.5 A3:1 r:1',168,.6,short=.6,vib=0)
    s.temizle(['yayli', 'akordeon', 'pizz'],['klarnet', 'keman', 'fagot'])
    print('uyumsuz',clash(s,cl,chords),clash(s,st,chords),clash(s,bn,chords))
    return s,total
if __name__=='__main__':
    s,L=make(); s.render(L,'mahalle',loop=True)
