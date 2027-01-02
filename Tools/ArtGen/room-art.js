// Dükkânın içi (Art/Oda): her semt için 4 duvar (tavanıyla), 4 zemin, kapı, kapıdan görünen sokak (gündüz/akşam); 5 tezgâh ve
// dört renkli mobilyalar. Yerleşim ölçüleri Assets/Scripts/Core/Mini/RoomGoods.cs ile aynı olmalı: tuval 1080 geniş, zeminin
// duvarla birleştiği çizgi 1240, tavan çizgisi 340; duvar görseli 0..1302, zemin görseli 1240..1700.
(function (global) {
'use strict';
const Art = global.Art;
const {f,mix,sh,rnd,svg,lin,rad,R,P,L,C,E,G,poly} = (() => {
// Ortak SVG yardımcıları
const f=v=>(+v).toFixed(1).replace(/\.0$/,'');
const rgb=c=>[1,3,5].map(i=>parseInt(c.substr(i,2),16));
const hex=a=>'#'+a.map(v=>Math.max(0,Math.min(255,Math.round(v))).toString(16).padStart(2,'0')).join('');
const mix=(a,b,t)=>{a=rgb(a);b=rgb(b);return hex(a.map((v,i)=>v+(b[i]-v)*t))};
const sh=(c,t)=>t<0?mix(c,'#000000',-t):mix(c,'#ffffff',t);
const rnd=n=>{let x=n*7919+13;return()=>{x=(x*16807)%2147483647;return(x-1)/2147483646}};
const svg=(w,h,b,d)=>`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}"><defs>${d||''}</defs>${b}</svg>`;
const lin=(id,st,x2,y2,ex)=>`<linearGradient id="${id}" x1="0" y1="0" x2="${x2===undefined?0:x2}" y2="${y2===undefined?1:y2}" ${ex||''}>`+st.map((s,i)=>{const[c,o,p]=Array.isArray(s)?s:[s];return`<stop offset="${p!==undefined?p:f(i/(st.length-1)*100)/100}" stop-color="${c}"${o!==undefined&&o!==null?` stop-opacity="${o}"`:''}/>`}).join('')+'</linearGradient>';
const rad=(id,st,ex)=>`<radialGradient id="${id}" ${ex||''}>`+st.map((s,i)=>{const[c,o,p]=Array.isArray(s)?s:[s];return`<stop offset="${p!==undefined?p:f(i/(st.length-1)*100)/100}" stop-color="${c}"${o!==undefined&&o!==null?` stop-opacity="${o}"`:''}/>`}).join('')+'</radialGradient>';
const R=(x,y,w,h,c,rx,ex)=>`<rect x="${f(x)}" y="${f(y)}" width="${f(w)}" height="${f(h)}"${rx?` rx="${rx}"`:''} fill="${c}" ${ex||''}/>`;
const P=(d,c,ex)=>`<path d="${d}" fill="${c||'none'}" ${ex||''}/>`;
const L=(d,c,w,ex)=>`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" ${ex||''}/>`;
const C=(x,y,r,c,ex)=>`<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${c}" ${ex||''}/>`;
const E=(x,y,rx,ry,c,ex)=>`<ellipse cx="${f(x)}" cy="${f(y)}" rx="${f(rx)}" ry="${f(ry)}" fill="${c}" ${ex||''}/>`;
const G=(b,ex)=>`<g ${ex||''}>${b}</g>`;
const poly=(pts,c,ex)=>`<polygon points="${pts.map(p=>f(p[0])+','+f(p[1])).join(' ')}" fill="${c}" ${ex||''}/>`;
return {f,mix,sh,rnd,svg,lin,rad,R,P,L,C,E,G,poly};
})();

// ================================================================ oda
const ODA = (() => {
// Dükkânın içi: duvar (tavanla), zemin, sokak manzarası, kapı, tezgâh. Tuval 1080 x 1700; zeminin duvarla birleştiği çizgi 1240.
const FL=1240,CT=340,X0=56,X1=1024,VP=700,W=1080,H=1700,HW=(X1-X0)/2;
const KAPI={mahalle:[405,640,270],carsi:[370,560,340],kadikoy:[390,640,300],bagdat:[365,600,350],nisantasi:[395,600,290]}; // x, tepe, genişlik
const KB={mahalle:.87,carsi:.78,kadikoy:.85,bagdat:.82,nisantasi:.86}; // kapının odadaki boyu: yanında duvar eşyasına yer kalsın
const DOOR=Object.fromEntries(Object.entries(KAPI).map(([d,[,y,w]])=>[d,[540-w*KB[d]/2,1240-(1240-y)*KB[d],w*KB[d]]]));
const fs=y=>(y-VP)/(FL-VP),cs=y=>(VP-y)/(VP-CT);
// Zemin düzlemi: X (arkadaki birimle, ortadan), D derinlik (arkadan öne)
const F=1500,floorAt=(X,D)=>{const s=1/(1-D/F);return[540+X*s,VP+(FL-VP)*s]};
const quad=(x0,x1,d0,d1)=>[floorAt(x0,d0),floorAt(x1,d0),floorAt(x1,d1),floorAt(x0,d1)];
const DM=F*(1-1/1.86);

// ---------------------------------------------------------------- zeminler
const FLOORS={
 mahalle:[['Ceviz tahta','tahta',['#8A5631','#7B4A29','#96613A'],150],['Karo mozaik','karo',['#EFE3C8','#B5523B','#3F6C86','#E3B25A'],150],['Damalı','dama',['#F1E8D6','#5C4636'],120],['Açık meşe','tahta',['#C9995F','#BC8A52','#D4A66E'],130]],
 carsi:[['Eski taş','tas',['#B9A07E','#AB9170','#C4AD8B'],200],['Çini yıldız','yildiz',['#EADFC6','#2E6E93','#C9A24A'],170],['Tuğla döşeme','balik',['#A65A3A','#94492D','#B56A47'],90],['Mermer ve lacivert','dama',['#EFE8DA','#2B4A6E'],150]],
 kadikoy:[['Şap beton','beton',['#9A9791','#8C8983'],0],['Eski parke','balik',['#A9713F','#96602F','#BB834F'],110],['Siyah beyaz karo','dama',['#EDEBE6','#2B2C30'],110],['Renkli karo','karo',['#F2EADB','#D9694A','#2F7F86','#EDB84F'],140]],
 bagdat:[['Geniş meşe','tahta',['#D8B98C','#CEAD7E','#E1C59A'],220],['Beyaz mermer','mermer',['#F1EEE9','#E6E2DB','#A9A49B'],330],['Terrazzo','terrazzo',['#EFE8DE','#D98E73','#7F9AA8','#D8B25E'],0],['Balıksırtı','balik',['#C39A69','#B68B5A','#D1AA7B'],120]],
 nisantasi:[['Koyu balıksırtı','balik',['#4A3226','#3D281E','#583D2F'],120],['Siyah mermer','mermer',['#23252C','#1B1D23','#C9A24A'],330],['Satranç mermer','dama',['#E9E5DE','#22252E'],190],['Bej mermer altın çıta','cita',['#DCCDB6','#D2C1A7','#C9A24A'],260]],
};
function floor(d,o){
  const [,kind,c,sz]=FLOORS[d][o],r=rnd(o*17+d.length*31+3);let b='',defs='';
  const XM=640;
  if(kind==='tahta'){
    for(let x=-XM;x<XM;x+=sz){let D=-r()*400;while(D<DM){const len=520+r()*420,col=c[Math.floor(r()*c.length)],q=quad(x,x+sz,Math.max(0,D),Math.min(DM,D+len));
      if(D+len>0){b+=poly(q,mix(col,c[0],r()*.3),`stroke="${sh(c[1],-.45)}" stroke-width="2.4" stroke-linejoin="round"`);
        for(let k=0;k<3;k++){const gx=x+sz*(.18+.3*k+r()*.12),g0=Math.max(0,D)+20,g1=Math.min(DM,D+len)-20;if(g1>g0){const a=floorAt(gx,g0),z=floorAt(gx+r()*8-4,g1);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,sh(c[1],-.3),1.6,'opacity=".35"')}}
        const hi=[floorAt(x+4,Math.max(0,D)),floorAt(x+4,Math.min(DM,D+len))];b+=L(`M${f(hi[0][0])} ${f(hi[0][1])} L${f(hi[1][0])} ${f(hi[1][1])}`,sh(col,.35),1.6,'opacity=".5"');}
      D+=len}}
  } else if(kind==='balik'){
    // Balıksırtı: çapraz parkeler
    const w=sz*.62,l=w*3;b+=R(0,FL-2,W,H-FL+2,c[1]);
    const st=w*Math.SQRT2;
    for(let j=-2;j<DM/st+3;j++)for(let i=-14;i<15;i++){
      const s=l/Math.SQRT2*2,cx=i*s,cy=j*st;
      for(const m of[-1,1]){const col=mix(c[Math.floor(r()*c.length)],m<0?'#000000':'#ffffff',.05+r()*.04);
        const p=[[0,0],[m*l/Math.SQRT2,-l/Math.SQRT2],[m*l/Math.SQRT2,-l/Math.SQRT2+st],[0,st]].map(([x,y])=>floorAt(cx+x,Math.max(0,Math.min(DM,cy+y+l/Math.SQRT2))));
        if(Math.max(...p.map(q=>q[1]))-Math.min(...p.map(q=>q[1]))>1)b+=poly(p,col,`stroke="${sh(c[1],-.4)}" stroke-width="1.6"`)}}
  } else if(kind==='dama'||kind==='karo'||kind==='yildiz'){
    const n=Math.ceil(XM/sz);
    for(let j=0,D=0;D<DM;j++,D+=sz)for(let i=-n;i<n;i++){const D1=Math.min(DM,D+sz),x=i*sz,at=(u,v)=>floorAt(x+u*sz,Math.min(DM,D+v*sz));
      if(kind==='dama'){b+=poly(quad(x,x+sz,D,D1),mix(c[(i+j+99)%2],'#808080',r()*.07),`stroke="${sh(c[1],-.2)}" stroke-width="1.6"`);const a=at(.06,.08),z=at(.94,.08);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,'#fff',1.6,'opacity=".22"')}
      else{ b+=poly(quad(x,x+sz,D,D1),c[0],`stroke="${sh(c[0],-.28)}" stroke-width="1.6"`);
        const S=(pts,col,ex)=>{b+=poly(pts.map(([u,v])=>at(u,v)),col,ex)};
        if(kind==='karo'){S([[.5,.06],[.94,.5],[.5,.94],[.06,.5]],c[1]);S([[.5,.2],[.8,.5],[.5,.8],[.2,.5]],c[0]);S([[.5,.3],[.7,.5],[.5,.7],[.3,.5]],c[2]);
          for(const[u,v]of[[0,0],[1,0],[1,1],[0,1]]){const m=(p,q)=>[u?1-p:p,v?1-q:q];S([m(0,0),m(.26,0),m(.13,.13),m(0,.26)],c[3])}}
        else{const st=[];for(let k=0;k<16;k++){const a=k*Math.PI/8,q=k%2?.27:.44;st.push([.5+Math.cos(a)*q,.5+Math.sin(a)*q])}S(st,c[1]);const s2=[];for(let k=0;k<16;k++){const a=k*Math.PI/8,q=k%2?.13:.22;s2.push([.5+Math.cos(a)*q,.5+Math.sin(a)*q])}S(s2,c[2]);
          for(const[u,v]of[[0,0],[1,0],[1,1],[0,1]]){const m=(p,q)=>[u?1-p:p,v?1-q:q];S([m(0,0),m(.16,0),m(0,.16)],c[1])}}}}
  } else if(kind==='tas'){
    for(let j=0,D=0;D<DM;j++){const h=sz*(.7+r()*.3);let x=-XM-r()*150;while(x<XM){const w=sz*(.9+r()*.8),q=quad(x+3,x+w-3,D+3,Math.min(DM,D+h-3));b+=poly(q,mix(c[Math.floor(r()*3)],'#806040',r()*.12),`stroke="${sh(c[1],-.35)}" stroke-width="3" stroke-linejoin="round"`);
      for(let k=0;k<3;k++){const p=floorAt(x+w*(.2+r()*.6),Math.min(DM,D+h*(.2+r()*.6)));b+=E(p[0],p[1],6+r()*10,2+r()*2,sh(c[1],-.2),'opacity=".28"')}x+=w}D+=h}
    b=R(0,FL-2,W,H-FL+2,sh(c[1],-.35))+b;
  } else if(kind==='mermer'||kind==='cita'){
    const n=Math.ceil(XM/sz)+1;
    for(let j=0,D=0;D<DM;j++,D+=sz)for(let i=-n;i<n;i++){const x=i*sz-sz/2,D1=Math.min(DM,D+sz);b+=poly(quad(x,x+sz,D,D1),mix(c[0],c[1],r()),`stroke="${kind==='cita'?c[2]:sh(c[1],c[1]<'#7'?.12:-.14)}" stroke-width="${kind==='cita'?5:2}"`);
      for(let k=0;k<3;k++){let u=r(),v=r()*.3,pts=[];for(let q=0;q<6;q++){pts.push(floorAt(x+Math.min(1,Math.max(0,u))*sz,Math.min(DM,D+Math.min(1,v)*sz)));u+=r()*.3-.13;v+=.08+r()*.13}b+=L('M'+pts.map(p=>f(p[0])+' '+f(p[1])).join(' L'),kind==='cita'?sh(c[1],-.22):c[2],1.2+r()*1.4,`opacity="${f(.25+r()*.3)}" stroke-linejoin="round"`)}}
  } else if(kind==='terrazzo'){
    b+=R(0,FL-2,W,H-FL+2,c[0]);for(let i=0;i<900;i++){const D=r()*DM,p=floorAt((r()*2-1)*XM,D),s=(3+r()*7)*fs(p[1]);const a=r()*6.28;b+=poly([0,1,2,3,4].map(k=>[p[0]+Math.cos(a+k*1.25)*s*(.6+r()*.5),p[1]+Math.sin(a+k*1.25)*s*.5*(.6+r()*.5)]),r()<.4?sh(c[0],-.22):c[1+Math.floor(r()*3)],'opacity=".85"')}
    for(let x=-3;x<4;x++){const a=floorAt(x*320-160,0),z=floorAt(x*320-160,DM);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,'#C9A24A',3,'opacity=".8"')}
  } else {
    b+=R(0,FL-2,W,H-FL+2,c[0]);for(let i=0;i<130;i++){const p=floorAt((r()*2-1)*XM,r()*DM);b+=E(p[0],p[1],30+r()*120,6+r()*16,r()<.5?'#fff':'#5b5852',`opacity="${f(.03+r()*.05)}"`)}
    for(let x=-2;x<3;x++){const a=floorAt(x*420,0),z=floorAt(x*420,DM);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,sh(c[1],-.28),2.5)}
    for(const D of[260,560]){const a=floorAt(-XM,D),z=floorAt(XM,D);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,sh(c[1],-.28),2.5)}
    L('');for(let i=0;i<4;i++){let p=[(r()*2-1)*420,r()*300],pts=[];for(let k=0;k<8;k++){pts.push(floorAt(p[0],Math.min(DM,p[1])));p=[p[0]+r()*70-30,p[1]+18+r()*30]}b+=L('M'+pts.map(q=>f(q[0])+' '+f(q[1])).join(' L'),sh(c[1],-.35),1.6,'opacity=".55"')}
  }
  // Duvar dibinde gölge, öne doğru aydınlık
  defs+=lin('sg',[['#1a0f08',.42],['#1a0f08',.08,.2],['#1a0f08',0,.55]])+lin('sl',[['#120a06',.34],['#120a06',0,.16],['#120a06',0,.84],['#120a06',.34]],1,0);
  b+=R(0,FL-2,W,H-FL+2,'url(#sg)')+R(0,FL-2,W,H-FL+2,'url(#sl)');
  // yan duvarların altı zeminin üstünde kalan üçgenler
  const y=VP+(FL-VP)*(540/HW),clip=`<clipPath id="fc"><path d="M${X0} ${FL-2} L${X1} ${FL-2} L1080 ${f(y)} L1080 ${H} L0 ${H} L0 ${f(y)} Z"/></clipPath>`;
  return svg(W,460,G(G(b,'clip-path="url(#fc)"'),'transform="translate(0 -1240)"'),defs+clip);
}

// ---------------------------------------------------------------- duvarlar
const WALLS={
 mahalle:[['Şeftali çizgili',{w:'#F0D3A8',s:'#E6BE8B',d:'#8A5631',m:'#6B4226',p:'cizgi',t:'#F4E8D0',b:'#7B4A29'}],['Mavi badana',{w:'#8FB3C9',s:'#84A8BF',d:'#F1EBDF',m:'#CBBFA9',p:'badana',t:'#F6F0E4',b:'#8A5631'}],['Hardal çiçekli',{w:'#DDA845',s:'#C98A2B',d:'#6E3F22',m:'#51301A',p:'cicek',t:'#F4E4C2',b:'#5E3820'}],['Vişne kâğıt',{w:'#8E3A3F',s:'#7C2F35',d:'#5C3520',m:'#43260F',p:'damask',t:'#F1E3CC',b:'#5C3520'}]],
 carsi:[['Küfeki taşı',{w:'#D9BE92',s:'#CBAE80',d:'#2F6E90',m:'#1E4C68',p:'tas',a:'#A98556',q:'#EADFC6',t:'#E8D3AC'}],['Beyaz sıva, turkuaz çini',{w:'#F0E6D3',s:'#E5D8BF',d:'#1F8A8C',m:'#125E60',p:'siva',a:'#D8C6A2',q:'#F6F0E0',t:'#F3EAD8'}],['Kırmızı beyaz kemer',{w:'#D8B48A',s:'#C99F73',d:'#8E3B2C',m:'#642719',p:'tas',a:'#9C7348',q:'#F1E4CB',t:'#E6CDA6',al:1}],['Lacivert ve altın',{w:'#24406B',s:'#2B4A79',d:'#14294A',m:'#C9A24A',p:'siva',a:'#182F53',q:'#E9CF8B',t:'#EBD9B4'}]],
 kadikoy:[['Kırmızı tuğla',{w:'#A9553C',s:'#97462F',d:null,p:'tugla',g:'#6E3424',t:'#B8B4AC'}],['Beyaz tuğla',{w:'#EAE5DB',s:'#DDD7CA',d:null,p:'tugla',g:'#C2BAAA',t:'#C9C5BD'}],['Beton ve sprey',{w:'#A7A39B',s:'#9B978F',d:null,p:'beton',g:'#7F7B74',t:'#BDB9B1'}],['Petrol mavisi, tuğla',{w:'#1F5C66',s:'#266A75',d:null,p:'yari',g:'#6E3424',k:'#B0604A',t:'#B8B4AC'}]],
 bagdat:[['Krem lambri',{w:'#EDE3D1',s:'#DCCFB8',d:'#F6F0E4',m:'#D8C9AD',p:'lambri',t:'#FBF8F1'}],['Mermer plaka',{w:'#F1EFEB',s:'#DEDAD3',d:null,m:'#C9A24A',p:'mermer',t:'#FBFAF7'}],['Pudra',{w:'#E7C3B4',s:'#DBB1A1',d:'#F3E4DB',m:'#CFA392',p:'lambri',t:'#FCF6F1'}],['Meşe lata',{w:'#C79B66',s:'#A97E4B',d:null,m:'#8A6338',p:'lata',t:'#F7F1E6'}]],
 nisantasi:[['Gece mavisi, altın çıta',{w:'#22305A',s:'#1A2546',d:'#1A2546',m:'#D4AF37',p:'boiserie',t:'#E9E2D4'}],['Bordo kadife',{w:'#6E1F33',s:'#571627',d:'#2B1218',m:'#D4AF37',p:'boiserie',t:'#EFE3D3',k:1}],['Siyah mermer',{w:'#22242B',s:'#1A1C22',d:'#15161B',m:'#D4AF37',p:'mermer',t:'#DAD5CB'}],['Fildişi boiserie',{w:'#F0E8DA',s:'#E2D6C2',d:'#F6F0E5',m:'#C9A24A',p:'boiserie',t:'#FBF8F2'}]],
};
function wallFill(t,seed){
  const r=rnd(seed),w=X1-X0,h=FL-CT;let b=R(X0,CT,w,h,t.w);
  if(t.p==='cizgi')for(let x=X0;x<X1;x+=44){b+=R(x,CT,20,h,t.s,0,'opacity=".75"');b+=R(x+30,CT,3,h,sh(t.w,.5),0,'opacity=".7"')}
  if(t.p==='badana')for(let i=0;i<70;i++)b+=E(X0+r()*w,CT+r()*h,50+r()*110,8+r()*22,r()<.5?t.s:sh(t.w,.25),`opacity="${f(.12+r()*.16)}" transform="rotate(${f(r()*20-10)} ${f(X0+w/2)} ${f(CT+h/2)})"`);
  if(t.p==='cicek')for(let j=0,y=CT+30;y<FL;y+=78,j++)for(let x=X0+(j%2?66:20);x<X1;x+=92){let k='';for(let a=0;a<5;a++)k+=E(0,-13,7.5,12,t.t,`transform="rotate(${a*72})"`);b+=G(k+C(0,0,6.5,'#B5482F')+L('M0 16 q4 14 -2 26',sh(t.s,-.25),3)+E(10,30,9,4,sh(t.s,-.2),'transform="rotate(-28 10 30)"'),`transform="translate(${x} ${y}) scale(.92)"`)}
  if(t.p==='damask')for(let j=0,y=CT+50;y<FL+60;y+=104,j++)for(let x=X0+(j%2?82:28);x<X1+40;x+=108)b+=G(P('M0 -44 C16 -26 26 -12 10 4 C28 0 30 20 14 24 C10 34 4 40 0 46 C-4 40 -10 34 -14 24 C-30 20 -28 0 -10 4 C-26 -12 -16 -26 0 -44Z',t.s)+E(0,6,5,13,t.w)+C(0,-22,4,t.w),`transform="translate(${x} ${y})"`);
  if(t.p==='tas')for(let j=0,y=CT;y<FL;y+=62,j++){let x=X0-(j%2?70:0)-r()*20;while(x<X1){const ww=110+r()*70;b+=R(Math.max(X0,x)+2,y+2,Math.min(X1,x+ww)-Math.max(X0,x)-4,58,r()<.3?t.s:r()<.5?sh(t.w,.1):t.w,5)+R(Math.max(X0,x)+5,y+4,Math.max(1,Math.min(X1,x+ww)-Math.max(X0,x)-10),3,'#fff',1,'opacity=".28"');x+=ww}}
  if(t.p==='siva')for(let i=0;i<50;i++)b+=E(X0+r()*w,CT+r()*h,40+r()*110,10+r()*26,r()<.5?t.s:sh(t.w,.3),`opacity="${f(.12+r()*.16)}"`);
  const brick=(y0,y1,c,c2,g)=>{let k=R(X0,y0,w,y1-y0,g);for(let j=0,y=y0;y<y1;y+=31,j++)for(let x=X0-(j%2?39:0);x<X1;x+=78){const a=Math.max(X0,x+2),z=Math.min(X1,x+76);if(z>a+4){const m=mix(r()<.5?c:c2,r()<.5?'#000000':'#ffffff',r()*.09);k+=R(a,y+2,z-a,Math.min(27,y1-y-2),m,3)+R(a+3,y+3,z-a-6,2.4,'#fff',1,'opacity=".18"')}}return k};
  if(t.p==='tugla')b+=brick(CT,FL,t.w,t.s,t.g);
  if(t.p==='yari')b=brick(CT,820,t.k,sh(t.k,-.1),t.g)+R(X0,820,w,FL-820,t.w)+R(X0,812,w,12,'#E3DCCB')+[...Array(26)].map(()=>E(X0+r()*w,840+r()*380,40+r()*100,6+r()*16,t.s,`opacity="${f(.2+r()*.3)}"`)).join('');
  if(t.p==='beton'){for(let i=0;i<60;i++)b+=E(X0+r()*w,CT+r()*h,40+r()*130,10+r()*40,r()<.5?'#fff':'#5b5852',`opacity="${f(.03+r()*.06)}"`);
    for(const y of[640,940])b+=R(X0,y,w,3,t.g,0,'opacity=".6"');for(const x of[300,780])b+=R(x,CT,3,h,t.g,0,'opacity=".6"');for(const x of[150,440,640,930])for(const y of[490,790,1090])b+=C(x,y,7,t.g)+C(x-1,y-1.5,5.5,sh(t.g,-.25));
    // sprey: soyut dalga
    b+=G(L('M40 760 C150 640 210 880 330 740 S470 700 520 770','#E2574C',34)+L('M40 800 C150 690 220 930 340 790 S470 750 540 830','#F0B53F',24)+L('M700 700 C780 620 860 820 960 700 S1040 660 1060 690','#2D8C9E',36)+L('M690 745 C790 670 860 860 970 745 S1040 720 1070 740','#F3EAD8',18)+C(900,560,34,'#F0B53F')+C(150,600,24,'#2D8C9E')+[...Array(40)].map(()=>C(60+r()*960,560+r()*330,1.5+r()*4,['#E2574C','#F0B53F','#2D8C9E'][Math.floor(r()*3)])).join(''),'opacity=".88" stroke-linecap="round"')}
  if(t.p==='lambri'||t.p==='boiserie'){const n=3,zw=[X0,400],zones=[[X0,400],[680,X1]];
    b+=R(X0,CT,w,h,t.w);if(t.k)for(let x=X0;x<X1;x+=14)b+=R(x,CT,6,h,t.s,0,'opacity=".25"');
    for(const[a,z]of[[X0,405],[405,675],[675,X1]]){const yy=a===405?[[CT+44,560]]:[[CT+44,956]];for(const[y0,y1]of yy){const p=26,ax=a+p,aw=z-a-2*p,line=t.p==='boiserie'?t.m:t.s;
      b+=R(ax,y0,aw,y1-y0,t.p==='boiserie'?sh(t.w,t.w<'#8'?.05:.12):sh(t.w,.18),6)+`<rect x="${ax}" y="${y0}" width="${aw}" height="${y1-y0}" rx="6" fill="none" stroke="${line}" stroke-width="5"/><rect x="${ax+16}" y="${y0+16}" width="${aw-32}" height="${y1-y0-32}" rx="4" fill="none" stroke="${line}" stroke-width="2.4" opacity=".65"/>`;
      if(t.p==='boiserie')for(const[sx,sy]of[[1,1],[-1,1],[1,-1],[-1,-1]]){const cx=sx>0?ax+16:ax+aw-16,cy=sy>0?y0+16:y1-16;b+=G(L('M6 34 C6 14 14 6 34 6',line,3.4)+L('M12 30 C20 28 28 20 30 12',line,2.6)+C(17,17,4,line),`transform="translate(${cx} ${cy}) scale(${sx} ${sy})"`)}
      if(t.p==='boiserie'&&a!==405){const cx=(ax+ax+aw)/2;b+=G(L('M-40 0 C-24 -18 -10 -6 0 -20 C10 -6 24 -18 40 0',line,3.4)+C(0,-24,5,line)+L('M-24 -2 C-14 10 14 10 24 -2',line,2.4),`transform="translate(${cx} ${y0+48})"`)}}}}
  if(t.p==='mermer'){const dark=t.w<'#8';for(let i=0;i<4;i++)for(let j=0;j<3;j++){const x=X0+i*w/4,y=CT+j*h/3;b+=R(x,y,w/4,h/3,mix(t.w,t.s,r()*.7));for(let k=0;k<4;k++){let px=x+r()*w/4,py=y,pts=[];for(let q=0;q<7;q++){pts.push(f(Math.max(x,Math.min(x+w/4,px)))+' '+f(Math.min(y+h/3,py)));px+=r()*70-30;py+=h/3/6}b+=L('M'+pts.join(' L'),dark?(r()<.4?t.m:'#8d919c'):(r()<.25?t.m:'#a8a298'),1+r()*2.2,`opacity="${f(.18+r()*.3)}" stroke-linejoin="round"`)}}
    for(let i=1;i<4;i++)b+=R(X0+i*w/4-2,CT,4,h,t.m,0,'opacity=".85"');for(let j=1;j<3;j++)b+=R(X0,CT+j*h/3-2,w,4,t.m,0,'opacity=".85"')}
  if(t.p==='lata')for(let x=X0;x<X1;x+=22)b+=R(x,CT,15,h,mix(t.w,sh(t.w,.16),r()))+R(x+15,CT,7,h,sh(t.s,-.35))+R(x+1,CT,2.4,h,'#fff',0,'opacity=".25"');
  return b;
}
function ceiling(d,t){
  const at=(X,s)=>[540+X*s,VP-(VP-CT)*s],q=(a,b,s0,s1)=>[at(a,s0),at(b,s0),at(b,s1),at(a,s1)],SM=VP/(VP-CT);let b=R(0,0,W,CT,t.t);
  if(d==='mahalle'){for(let x=-520;x<520;x+=74)b+=poly(q(x,x+74,1,SM),mix(t.t,'#C9AE84',((x/74)&1)?.16:.06),'stroke="#C2A67C" stroke-width="1.6"');for(let i=0;i<4;i++){const s=1.05+i*.25;b+=poly(q(-700,700,s,s+.075),t.b)+poly(q(-700,700,s+.075,s+.095),sh(t.b,-.4))}}
  if(d==='carsi'){ // tonoz: ortası yüksek, kalem işi
    b=R(0,0,W,CT,t.t);const al=t.al?['#A8483A','#F0E2C6']:[t.d,mix(t.t,'#ffffff',.2)];for(let i=0;i<5;i++){const s=1+i*.2;const a=at(-HW,s),z=at(HW,s),e=at(-HW,s+.1),k=at(HW,s+.1);b+=P(`M${f(a[0])} ${f(a[1])} Q540 ${f(a[1]-190*s)} ${f(z[0])} ${f(z[1])} L${f(k[0])} ${f(k[1])} Q540 ${f(e[1]-190*(s+.1))} ${f(e[0])} ${f(e[1])}Z`,al[i%2],'opacity=".9"')}
    b=R(0,0,W,CT,sh(t.t,-.12))+b.replace(R(0,0,W,CT,t.t),'')}
  if(d==='kadikoy'){for(let i=0;i<4;i++){const s=1.08+i*.26;b+=poly(q(-700,700,s,s+.1),sh(t.t,-.22))+poly(q(-700,700,s+.1,s+.13),sh(t.t,-.42))}
    const pipe=(X,c,w)=>{const a=at(X,1),z=at(X,SM);b+=L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,sh(c,-.35),w+6)+L(`M${f(a[0])} ${f(a[1])} L${f(z[0])} ${f(z[1])}`,c,w)+L(`M${f(a[0]-w*.2)} ${f(a[1])} L${f(z[0]-w*.2)} ${f(z[1])}`,sh(c,.4),w*.2)};pipe(-300,'#C9672F',16);pipe(-250,'#8C9497',10);pipe(310,'#AEB6B8',34)}
  if(d==='bagdat'){b=R(0,0,W,CT,t.t);b+=poly(q(-370,370,1.16,SM),sh(t.t,-.05))+poly(q(-350,350,1.2,SM),'#FFF3D2')+poly(q(-310,310,1.27,SM),sh(t.t,.4))}
  if(d==='nisantasi'){for(let i=-3;i<3;i++)for(let j=0;j<4;j++){const s0=1+j*.24,s1=s0+.24,x=i*162;b+=poly(q(x,x+162,s0,s1),sh(t.t,-.1),`stroke="${t.m}" stroke-width="3.4"`)+poly(q(x+22,x+140,s0+.045,s1-.045),sh(t.t,.05),`stroke="${sh(t.m,.1)}" stroke-width="2"`)}}
  return b;
}
function wall(d,o){
  const t=WALLS[d][o][1],[dx,dy,dw]=DOOR[d];let b='',defs='';
  // yan duvarlar
  const yF=VP+(FL-VP)*(540/HW),yC=VP-(VP-CT)*(540/HW),side=t.p==='yari'?t.w:t.w;
  b+=ceiling(d,t);
  for(const m of[0,1]){const X=v=>m?1080-v:v;b+=poly([[X(0),yC],[X(X0),CT],[X(X0),FL],[X(0),yF]],sh(side,m?-.3:-.2));if(t.d)b+=poly([[X(0),VP+(980-VP)*540/HW],[X(X0),980],[X(X0),FL],[X(0),yF]],sh(t.d,m?-.32:-.22))}
  let w=wallFill(t,o*7+d.length*5+1);
  // dado / lambri altı
  if(d==='mahalle'){w+=R(X0,980,X1-X0,FL-980,t.d);for(let x=X0+4;x<X1;x+=40)w+=R(x,996,2.6,FL-996-30,t.m,0,'opacity=".7"')+R(x+2.6,996,2,FL-1026,'#fff',0,'opacity=".14"');w+=R(X0-2,968,X1-X0+4,20,sh(t.d,.14),3)+R(X0-2,986,X1-X0+4,6,t.m)+R(X0,FL-34,X1-X0,34,sh(t.d,-.12))+R(X0,FL-36,X1-X0,5,sh(t.d,.25))}
  if(d==='carsi'){ // çini kuşak ve iki niş
    for(const cx of[228,852]){const a=`M${cx-104} ${FL} L${cx-104} 700 Q${cx-104} 590 ${cx} 520 Q${cx+104} 590 ${cx+104} 700 L${cx+104} ${FL} Z`;w+=P(a,t.a)+P(a,'url(#ni)');
      if(t.al){const n=13;for(let i=0;i<=n;i++){const k=i/n,ang=Math.PI*(1-k),x=cx+Math.cos(ang)*116,y=700-Math.sin(ang)*150;w+=G(R(-17,-15,34,32,i%2?'#F0E2C6':'#A8483A',2),`transform="translate(${f(x)} ${f(y)}) rotate(${f(90-ang*180/Math.PI)})"`)}}
      else w+=L(a.replace(' Z',''),t.d,16)+L(a.replace(' Z',''),t.q,4.5,'stroke-dasharray="13 9"')}
    const tile=(x,y,s)=>R(x+1,y+1,s-2,s-2,t.q,2)+G(P('M0 -20 C8 -12 9 -4 0 4 C-9 -4 -8 -12 0 -20Z','#B9402F')+L('M0 4 L0 20 M0 14 C10 14 14 6 14 -4 M0 14 C-10 14 -14 6 -14 -4',t.d,3)+C(-15,-12,4,t.d)+C(15,-12,4,t.d),`transform="translate(${x+s/2} ${y+s/2}) scale(${f(s/52)})"`);
    const s=44;w+=R(X0,1002,X1-X0,FL-1002,t.d);for(let j=0;j<4;j++)for(let i=0;i<22;i++)w+=(i+j)%2?R(X0+i*s+1,1026+j*s+1,s-2,s-2,sh(t.d,.08),2)+C(X0+i*s+22,1026+j*s+22,7,t.q,'opacity=".85"')+L(`M${X0+i*s+22} ${1026+j*s+6} v32 M${X0+i*s+6} ${1026+j*s+22} h32`,t.q,2.4,'opacity=".55"'):tile(X0+i*s,1026+j*s,s);
    w+=R(X0,1000,X1-X0,14,t.m)+R(X0,1012,X1-X0,6,t.q)+R(X0,FL-34,X1-X0,34,t.m)}
  if(d==='kadikoy'){w+=R(X0,FL-26,X1-X0,26,'#3A3D3F')+R(X0,FL-26,X1-X0,4,'#7F8689');
    // boru ve elektrik kutusu
    const pp=(p,c,k)=>L(p,sh(c,-.4),k+5)+L(p,c,k)+L(p,sh(c,.4),k*.22,'transform="translate(0 -2)"');w+=pp(`M${X0} 400 L${X1} 400`,'#C9672F',13);for(const x of[190,520,880])w+=R(x-9,386,18,28,'#6d3a1c',3);
    w+=pp(`M992 400 L992 900`,'#8C9497',9)+R(966,900,52,70,'#7E868A',6)+R(972,906,40,58,'#959DA1',4)+C(992,935,8,'#C0392B')}
  if(d==='bagdat'&&t.d){w+=R(X0,980,X1-X0,FL-980,t.d);for(const[a,z]of[[X0,dx],[dx+dw,X1]]){const n=2,ww=(z-a)/n;for(let i=0;i<n;i++)w+=`<rect x="${f(a+i*ww+14)}" y="1010" width="${f(ww-28)}" height="176" rx="4" fill="${sh(t.d,.25)}" stroke="${t.m}" stroke-width="4"/>`}w+=R(X0,972,X1-X0,16,sh(t.d,.35))+R(X0,987,X1-X0,5,t.m)+R(X0,FL-34,X1-X0,34,sh(t.d,.2))+R(X0,FL-36,X1-X0,4,t.m)}
  if(d==='bagdat'&&!t.d)w+=R(X0,FL-26,X1-X0,26,t.p==='lata'?'#5E4124':'#D6D1C8')+R(X0,FL-28,X1-X0,4,'#C9A24A');
  if(d==='nisantasi'){w+=R(X0,980,X1-X0,FL-980,t.d);for(const[a,z]of[[X0,dx],[dx+dw,X1]]){const n=2,ww=(z-a)/n;for(let i=0;i<n;i++)w+=`<rect x="${f(a+i*ww+14)}" y="1012" width="${f(ww-28)}" height="172" rx="4" fill="${sh(t.d,t.d<'#8'?.06:.2)}" stroke="${t.m}" stroke-width="3.4"/><rect x="${f(a+i*ww+26)}" y="1024" width="${f(ww-52)}" height="148" rx="3" fill="none" stroke="${t.m}" stroke-width="1.6" opacity=".6"/>`}w+=R(X0,970,X1-X0,12,t.m)+R(X0,973,X1-X0,3,'#fff',0,'opacity=".5"')+R(X0,FL-38,X1-X0,38,sh(t.d,-.2))+R(X0,FL-40,X1-X0,5,t.m)}
  // tavan silmesi
  const tr={mahalle:[t.b,20],carsi:[t.d,30],kadikoy:['#6B7072',26],bagdat:[sh(t.t,.4),34],nisantasi:[sh(t.t,-.03),40]}[d];
  w+=R(X0,CT,X1-X0,tr[1],tr[0])+R(X0,CT+tr[1],X1-X0,d==='nisantasi'||d==='bagdat'?6:5,d==='nisantasi'||d==='bagdat'?'#D4AF37':sh(tr[0],-.35));
  if(d==='carsi')for(let x=X0+16;x<X1;x+=32)w+=P(`M${x} ${CT+4} l11 11 l-11 11 l-11 -11z`,t.q,'opacity=".9"')+C(x,CT+15,4,'#B9402F');
  // ışık ve gölge
  defs+=rad('ni',[['#000',0],['#000',.05,.6],['#000',.32]],'cx=".5" cy=".6" r=".75"')+lin('ust',[['#140b06',.5],['#140b06',.1,.16],['#140b06',0,.34],['#140b06',0,.8],['#140b06',.16]])+lin('yan',[['#140b06',.38],['#140b06',0,.14],['#140b06',0,.86],['#140b06',.38]],1,0)+rad('lamba',[['#FFE9B4',.34],['#FFE9B4',.12,.5],['#FFE9B4',0]])+lin('tavg',[['#140b06',.55],['#140b06',.12]]);
  w+=E(228,640,300,330,'url(#lamba)')+E(852,640,300,330,'url(#lamba)')+R(X0,CT,X1-X0,FL-CT,'url(#ust)')+R(X0,CT,X1-X0,FL-CT,'url(#yan)');
  b+=R(0,0,W,CT,'url(#tavg)');
  // kapı boşluğu + söve
  const [arch,frame]=doorHole(d,t),kt=`translate(540 1240) scale(${KB[d]}) translate(-540 -1240)`;
  defs+=`<clipPath id="arka"><rect x="${X0}" y="${CT}" width="${X1-X0}" height="${FL-CT}"/></clipPath><mask id="hole" maskUnits="userSpaceOnUse" x="0" y="0" width="1080" height="1320"><rect width="1080" height="1320" fill="#fff"/><path d="${arch}" fill="#000" transform="${kt}"/></mask>`;
  return svg(W,FL+62,G(b+G(w,'clip-path="url(#arka)"'),'mask="url(#hole)"')+G(frame,`transform="${kt}"`),defs);
}
function doorHole(d,t){
  const [x,y,w]=KAPI[d],z=x+w,c=540;let a,fr='';
  if(d==='carsi'){a=`M${x} 1240 L${x} 800 Q${x} 640 ${c} ${y} Q${z} 640 ${z} 800 L${z} 1240 Z`;const o=a.replace(' Z','');
    if(t.al){const pts=[];const Q=(p0,p1,p2,k)=>[0,1].map(i=>(1-k)**2*p0[i]+2*k*(1-k)*p1[i]+k*k*p2[i]);for(let i=0;i<9;i++)pts.push([x-14,1220-i*50,0]);for(const[s,p0,p1,p2]of[[1,[x-14,800],[x-14,630],[c,y-22]],[-1,[c,y-22],[z+14,630],[z+14,800]]])for(let i=0;i<8;i++){const q=Q(p0,p1,p2,(i+.5)/8),q2=Q(p0,p1,p2,(i+.6)/8);pts.push([q[0],q[1],Math.atan2(q2[1]-q[1],q2[0]-q[0])*180/Math.PI+90])}for(let i=0;i<9;i++)pts.push([z+14,820+i*50,0]);
      fr+=pts.map((p,i)=>G(R(-22,-26,44,51,i%2?'#F0E2C6':'#A8483A',3,'stroke="#6d2c20" stroke-width="1.6"'),`transform="translate(${f(p[0])} ${f(p[1])}) rotate(${f(p[2])})"`)).join('')}
    else fr=L(o,sh(t.a,-.25),52)+L(o,t.s,44)+L(o,t.d,24)+L(o,t.q,6,'stroke-dasharray="16 12"');
    return[a,fr]}
  if(d==='nisantasi'){a=`M${x} 1240 L${x} 740 A${w/2} 128 0 0 1 ${z} 740 L${z} 1240 Z`;const o=a.replace(' Z','');fr=L(o,'#0d0f16',54)+L(o,sh(t.w,t.w<'#8'?.1:-.1),44)+L(o,t.m,8)+L(`M${x-20} 1240 L${x-20} 740 A${w/2+20} 148 0 0 1 ${z+20} 740 L${z+20} 1240`,t.m,3.4);
    fr+=G(P('M-34 10 C-40 -20 -20 -34 0 -40 C20 -34 40 -20 34 10 Z',t.m)+P('M-20 4 C-22 -12 -10 -20 0 -24 C10 -20 22 -12 20 4 Z',sh(t.m,-.35))+C(0,-6,7,sh(t.m,.4)),`transform="translate(${c} 604)"`);return[a,fr]}
  a=`M${x} 1240 L${x} ${y} L${z} ${y} L${z} 1240 Z`;const o=a.replace(' Z','');
  if(d==='mahalle')fr=L(o,sh(t.d,-.5),46)+L(o,mix(t.d,'#8A5631',.5),38)+L(o,sh(t.d,.3),4)+R(x-34,y-46,w+68,26,sh(mix(t.d,'#8A5631',.5),.1),5)+R(x-34,y-22,w+68,6,sh(t.d,-.4));
  if(d==='kadikoy')fr=L(o,'#17191b',38)+L(o,'#2E3336',30)+L(o,'#596064',3)+[...Array(9)].map((_,i)=>C(x-15,700+i*62,3.4,'#7b8387')+C(z+15,700+i*62,3.4,'#7b8387')).join('')+[...Array(5)].map((_,i)=>C(x+20+i*65,y-15,3.4,'#7b8387')).join('');
  if(d==='bagdat')fr=L(o,'#C9A24A',30)+L(o,'#F3DFA0',5)+L(o,'#8F6D24',2,`transform="translate(0 0)"`);
  return[a,fr];
}

// ---------------------------------------------------------------- kapı kanadı (kapının içi kadar; soldan menteşeli)
function door(d,t){
  const [,y,w]=KAPI[d],h=FL-y;let b='',defs=lin('cam',[['#ffffff',.34],['#ffffff',.05,.45],['#ffffff',.2]],1,1);
  const glass=(x,y,ww,hh,r)=>R(x,y,ww,hh,'url(#cam)',r||0)+P(`M${x+ww*.16} ${y} h${ww*.16} l${-ww*.3} ${Math.min(hh,ww)} v${-Math.min(hh,ww)*.6} z`,'#fff','opacity=".16"');
  if(d==='mahalle'){const c='#A4552E',k=sh(c,-.35);const hole=(X,Y,A,B)=>`M${X} ${Y} h${A} v${B} h${-A} z`;const F1=hole(34,34,96,150)+hole(140,34,96,150)+hole(34,194,96,150)+hole(140,194,96,150);
    b+=`<path fill-rule="evenodd" d="M0 0 H270 V600 H0 Z ${F1}" fill="${c}"/>`+L('M4 4 H266 V596 H4 Z',k,6)+`<path d="${F1}" fill="none" stroke="${k}" stroke-width="5"/>`;for(const[X,Y]of[[34,34],[140,34],[34,194],[140,194]])b+=glass(X,Y,96,150);
    for(const X of[34,140])b+=R(X,372,96,186,sh(c,-.1),4,`stroke="${k}" stroke-width="4"`)+R(X+14,388,68,154,sh(c,.1),4,`stroke="${k}" stroke-width="2.4"`);b+=R(236,356,14,60,'#C9A24A',6)+C(243,366,9,'#F0D27A');
    // tül perde
    b+=G([...Array(4)].map((_,i)=>P(`M${34+i*53} 34 q26 34 ${i%2?43:43} 0 z`,'#fff','opacity=".72"')).join(''))}
  if(d==='carsi'){ // kapı yok: ferforje kanat iki yana açık durur, üstte bakır fener
    const I='#3A2C20';for(const m of[0,1]){let k='';k+=R(0,250,9,430,I);k+=R(48,290,7,390,I);for(let y0=330;y0<660;y0+=82)k+=L(`M9 ${y0} C40 ${y0-8} 44 ${y0+34} 28 ${y0+38} C14 ${y0+40} 14 ${y0+20} 26 ${y0+20}`,I,5.5)+R(6,y0+58,44,5,I);k+=R(0,674,56,8,I);b+=G(k,m?`transform="translate(${w} 0) scale(-1 1)"`:'')}
    b+=L(`M170 22 V96`,'#6b4a22',4)+P('M150 96 h40 l14 22 h-68 z','#B9722F')+P('M138 120 h64 l-10 62 h-44 z','#FFD680','opacity=".92"')+L('M138 120 h64 l-10 62 h-44 z M170 120 v62','#B9722F',5)+R(150,182,40,9,'#B9722F',3)+C(170,198,6,'#B9722F')}
  if(d==='kadikoy'){const I='#24282B';const gl=[];for(let j=0;j<4;j++)for(let i=0;i<3;i++)gl.push([18+i*90,18+j*(j<3?128:128),84,120]);
    for(const g of gl)b+=glass(...g);const ho=gl.map(([X,Y,A,B])=>`M${X} ${Y} h${A} v${B} h${-A} z`).join(' ');b+=`<path fill-rule="evenodd" d="M0 0 H300 V600 H0 Z ${ho}" fill="${I}"/>`+R(0,0,300,5,'#4c5256')+R(0,0,5,600,'#4c5256')+R(18,532,264,52,'#D9A02E',3)+[...Array(9)].map((_,i)=>P(`M${18+i*33} 584 l26 -52 h14 l-26 52z`,'#24282B',`clip-path="inset(0)"`)).join('')+R(262,280,16,130,'#AEB6B8',8)}
  if(d==='bagdat'){b+=glass(0,0,w,640);const G1='#C9A24A';b+=R(w/2-5,0,10,640,G1)+R(0,58,w,6,G1)+R(0,0,8,640,G1)+R(w-8,0,8,640,G1)+R(0,628,w,12,G1)+R(w/2-30,250,10,190,'#EBD08A',5)+R(w/2+20,250,10,190,'#EBD08A',5)+`<text x="${w/2}" y="42" font-family="Georgia, DejaVu Serif, serif" font-size="29" letter-spacing="8" text-anchor="middle" fill="#8F6D24">S A A T</text>`+C(w/4,170,0,'#fff')}
  if(d==='nisantasi'){const c='#151922',g='#D4AF37';const hh=640;
    // yelpaze pencere
    const top=`M0 140 A${w/2} 128 0 0 1 ${w} 140 Z`;b+=P(top,'url(#cam)')+L(top,g,7);for(let i=1;i<6;i++){const a=Math.PI*i/6;b+=L(`M${w/2} 140 L${f(w/2+Math.cos(a)*w/2)} ${f(140-Math.sin(a)*126)}`,g,4)}b+=C(w/2,140,26,g)+C(w/2,140,16,sh(g,-.3));
    for(const m of[0,1]){let k='';const W2=w/2;k+=`<path fill-rule="evenodd" d="M0 140 H${W2} V${hh} H0 Z M24 172 h${W2-44} v270 h${-(W2-44)} z" fill="${c}"/>`+glass(24,172,W2-44,270)+`<rect x="24" y="172" width="${W2-44}" height="270" fill="none" stroke="${g}" stroke-width="5"/><rect x="24" y="470" width="${W2-44}" height="136" fill="${sh(c,.06)}" stroke="${g}" stroke-width="3.4"/>`+L(`M${24+(W2-44)/2} 172 v270`,g,3)+G(L('M-22 0 C-22 -26 0 -26 0 -46 C0 -26 22 -26 22 0 C22 26 0 26 0 46 C0 26 -22 26 -22 0Z',g,3.4)+C(0,0,7,g),`transform="translate(${24+(W2-44)/2} 307)"`)+R(W2-15,330,9,130,g,4.5)+C(W2-10,326,8,sh(g,.3));b+=G(k,m?`transform="translate(${w} 0) scale(-1 1)"`:'')}b+=R(0,h-14,w,14,g)}
  return svg(w,h,b,defs);
}
// Kapıda asılı tabela (170 x 104): 0 AÇIK, 1 KAPALI
function tabela(i){const bg=i?'#B8322A':'#2E8F55';return svg(170,104,L('M34 42 L85 10 L136 42','#3a2a1c',3.4)+C(85,9,6,'#C9A24A')+R(5,42,160,60,'#000',11,'opacity=".28"')+R(3,38,160,60,'#2a1a10',11)+R(7,42,152,52,bg,8)+R(7,42,152,18,'#fff',8,'opacity=".13"')+`<text x="83" y="81" font-family="Liberation Sans, Arial" font-weight="700" font-size="${i?33:36}" letter-spacing="1" text-anchor="middle" fill="#fff">${i?'KAPALI':'AÇIK'}</text>`,'')}
return {FLOORS,WALLS,DOOR,floor,wall,door,tabela,FL,CT,floorAt};
})();

// ================================================================ sokak
const SOKAK = (() => {
// Kapının arkasındaki sokak (480 x 800), her semt için gündüz (0) ve akşam (1)
function sokak(d,n){
  const r=rnd(d.length*13+5),T=c=>n?mix(c,'#1B2350',.55):c,lit='#FFD98A',win=(x,y,w,h,c)=>R(x-3,y-3,w+6,h+6,T(sh(c||'#ffffff',-.05)),2)+R(x,y,w,h,n?(r()<.72?lit:'#2a3358'):'#7FA9BF',1)+(n?'':P(`M${x} ${y+h*.7} L${x+w} ${y+h*.2} V${y} H${x} Z`,'#fff','opacity=".28"'))+R(x+w/2-1,y,2,h,T('#f4efe4'))+R(x,y+h/2-1,w,2,T('#f4efe4'));
  let b='',defs='';const sky=n?(d==='nisantasi'?['#1C2452','#6B4E86','#E8926A']:['#141C44','#33407E','#8A6A9C']):d==='nisantasi'?['#8FC4E6','#CFE7F2','#F6EBD2']:['#7FC1E4','#C5E6F2','#F4EFD9'];
  defs+=lin('gk',sky);b+=R(0,0,480,800,'url(#gk)');
  const tree=(x,y,s,c,tk)=>R(x-7*s,y-110*s,14*s,112*s,T(tk||'#7A5638'),4)+[[0,-160,58],[-38,-128,42],[38,-130,44],[-14,-196,40],[24,-188,36]].map(([a,q,k])=>C(x+a*s,y+q*s,k*s,T(c))).join('')+[[-22,-176,22],[14,-158,24],[-44,-140,16]].map(([a,q,k])=>C(x+a*s,y+q*s,k*s,T(sh(c,.22)),'opacity=".8"')).join('');
  const lamp=(x,y,h)=>R(x-4,y-h,8,h,T('#2A2E33'),3)+R(x-10,y-10,20,10,T('#2A2E33'),3)+P(`M${x-13} ${y-h-34} h26 l-5 34 h-16 z`,n?'#FFE7A6':'#F4F0DC',`stroke="${T('#2A2E33')}" stroke-width="4"`)+P(`M${x-17} ${y-h-34} h34 l-17 -16 z`,T('#2A2E33'))+(n?C(x,y-h-18,52,'url(#hl)'):'');
  defs+=rad('hl',[['#FFE39A',.75],['#FFE39A',.18,.5],['#FFE39A',0]]);
  const cloud=(x,y,s)=>n?'':G(C(0,0,20,'#fff')+C(22,-9,25,'#fff')+C(48,0,19,'#fff')+R(-8,2,64,17,'#fff',9),`transform="translate(${x} ${y}) scale(${s})" opacity=".85"`);
  if(n)b+=[...Array(26)].map(()=>C(r()*480,r()*260,1+r()*1.4,'#fff',`opacity="${f(.4+r()*.5)}"`)).join('')+(d==='bagdat'?'':C(d==='kadikoy'?330:150,150,24,'#FFF3CC')+C(d==='kadikoy'?341:161,142,20,mix(sky[0],sky[1],.5)));
  else b+=cloud(70,120,1)+cloud(280,190,.8)+cloud(190,60,.6);
  if(d==='mahalle'){
    b+=P('M0 470 Q120 420 240 452 T480 430 V800 H0 Z',T('#A9C59A'));
    // uzaktaki cami ve evler
    b+=G(P('M-46 0 a46 42 0 0 1 92 0 z',T('#93A7B2'))+R(-52,0,104,40,T('#D6CDB9'))+R(-2,-58,4,18,T('#C9A24A'))+R(62,-110,11,150,T('#D6CDB9'))+P('M60 -110 l7.5 -34 l7.5 34 z',T('#93A7B2'))+R(58,-72,19,6,T('#BFB49C')),'transform="translate(236 440)"');
    const ev=(x,y,w,h,c,k,flip)=>{let e=R(x,y,w,h,T(c))+P(`M${x-10} ${y} h${w+20} l-14 -30 h${-(w-8)} z`,T('#B5533A'))+R(x-10,y-3,w+20,7,T('#7d3826'));
      const cx=x+w*.18,cw=w*.64;e+=R(cx,y+h*.22,cw,h*.26,T(sh(c,-.1)),2)+P(`M${cx} ${y+h*.48} h${cw} l-10 14 h${-(cw-20)} z`,T('#6b4a30'))+R(cx-4,y+h*.2,cw+8,6,T('#6b4a30'));for(let i=0;i<2;i++)e+=win(cx+10+i*(cw/2-3),y+h*.26,cw/2-20,h*.16);
      for(let i=0;i<2;i++)e+=win(x+w*.16+i*w*.42,y+h*.06,w*.24,h*.1);e+=R(x+w*.1,y+h*.66,w*.8,h*.34,T(sh(c,-.16)));e+=k?R(x+w*.16,y+h*.7,w*.68,h*.2,n?lit:'#A9CBD6')+P(`M${x+w*.08} ${y+h*.66} h${w*.84} l10 26 h${-(w*.84+20)} z`,T(k))+[0,1,2,3].map(i=>P(`M${x+w*.08+w*.21*i} ${y+h*.66} h${w*.105} l2 26 h${-w*.105-2} z`,T('#ffffff'),'opacity=".75"')).join(''):R(x+w*.36,y+h*.72,w*.3,h*.28,T('#6b4a30'),2);return e};
    b+=ev(-14,300,140,400,'#E7A15F','#C8503B')+ev(354,284,150,420,'#7FB0B8',null)+ev(114,392,82,270,'#E8D08C',null)+ev(290,380,74,276,'#D9857A',null);
    // yol
    b+=P('M196 640 L290 640 L480 800 L0 800 Z',T('#B7A992'));const s=rnd(8);for(let y=650;y<800;y+=13){const k=(y-640)/160,x0=196-196*k,x1=290+190*k;for(let x=x0+(s()*18);x<x1-8;x+=20+k*16)b+=E(x+8,y+5,(9+k*8),4+k*2,T(s()<.5?'#A59779':'#C6B99F'))}
    b+=P('M126 690 L196 640 L200 640 L30 800 L0 800 L0 762 Z',T('#D8CDB6'))+P('M354 690 L290 640 L286 640 L452 800 L480 800 L480 776 Z',T('#D8CDB6'));
    // çamaşır ipi
    b+=L('M118 356 Q240 410 360 350',T('#6b5a48'),2.5);[[150,372,'#ffffff',26,34],[184,384,'#D9534A',24,30],[216,390,'#F0C35A',28,36],[252,389,'#4E86B8',22,44],[284,382,'#ffffff',30,30],[322,368,'#7FB38A',24,32]].forEach(([x,y,c,w,h])=>{b+=P(`M${x} ${y} h${w} v${h} q${-w/4} 5 ${-w/2} 0 q${-w/4} -5 ${-w/2} 0 z`,T(c))});
    b+=tree(318,680,.72,'#7FA04E')+lamp(160,704,170);
    b+=G(E(0,0,17,11,T('#8c8379'))+C(-15,-9,8,T('#8c8379'))+P('M-21 -14 l2 -8 l6 6z M-13 -17 l5 -6 l3 8z',T('#8c8379'))+L('M15 -2 q14 -2 10 -16',T('#8c8379'),5,'stroke-linecap="round"'),'transform="translate(226 742)"')+E(228,754,24,4,'#000','opacity=".18"');
  }
  if(d==='carsi'){
    b='';defs+=lin('tn',n?['#3A2A2C','#6E4A34']:['#F0DDB4','#E4C48E']);b+=R(0,0,480,800,'url(#tn)');
    // içeri doğru kemerler
    const VPy=560,A=[1,.8,.63,.49,.375,.28];A.forEach((s,i)=>{const w=236*s,cx=240,top=VPy-440*s,sp=VPy-210*s,g=VPy+230*s;const path=`M${cx-w} ${g} V${sp} Q${cx-w} ${top+30*s} ${cx} ${top} Q${cx+w} ${top+30*s} ${cx+w} ${sp} V${g} Z`;const col=n?mix('#7A5238','#2a1c20',i*.06):mix('#F0DDB4','#D9B47A',i*.11);b+=P(path,col);
      b+=L(path.replace(' Z',''),n?'#5A3340':(i%2?'#2F6E90':'#B5482F'),20*s)+L(path.replace(' Z',''),n?'#C9A24A':'#F6ECD6',4*s,`stroke-dasharray="${f(12*s)} ${f(8*s)}"`);
      if(i<5){for(const m of[-1,1]){const x=cx+m*w*.99,x2=cx+m*236*A[i+1],g2=VPy+230*A[i+1];const sp2=VPy-150*A[i+1],spp=VPy-150*s;
        b+=poly([[x,spp],[x2,sp2],[x2,g2],[x,g]],n?'#4A2F28':['#C98F56','#A5643E','#D0A062','#9C6A48','#B98250'][i]);
        const goods=(k,c)=>{const a=k,z=k+.2,ax=x+(x2-x)*a,zx=x+(x2-x)*z,ay=spp+(sp2-spp)*a,zy=spp+(sp2-spp)*z,ag=g+(g2-g)*a,zg=g+(g2-g)*z;return poly([[ax,ay+(ag-ay)*.16],[zx,zy+(zg-zy)*.16],[zx,zy+(zg-zy)*.7],[ax,ay+(ag-ay)*.7]],n?mix(c,'#2a1824',.25):c)+poly([[ax+(zx-ax)*.25,ay+(ag-ay)*.26],[ax+(zx-ax)*.75,zy+(zg-zy)*.26],[ax+(zx-ax)*.75,zy+(zg-zy)*.6],[ax+(zx-ax)*.25,ay+(ag-ay)*.6]],'#F2DDB0','opacity=".6"')};
        const cs=[['#A8323A','#24557A','#D59A33'],['#2F7F86','#B5482F','#6E3F7A'],['#C98A2B','#8E2F3C','#2F6E90'],['#24557A','#D59A33','#A8323A'],['#7A3E2C','#2F7F86','#C98A2B']][i];b+=goods(.08,cs[0])+goods(.4,cs[1])+goods(.72,cs[2]);
        b+=poly([[x,spp],[x2,sp2],[x2,sp2-16*A[i+1]],[x,spp-26*s]],T(['#B5482F','#2F6E90','#C98A2B','#7A3E2C','#2F7F86'][i]))}}});
    const g0=VPy+230*A[5];b+=C(240,VPy-20,42,n?'#FFCF7A':'#FFF6DA',`opacity="${n?.55:.9}"`);
    b+=poly([[240-236*A[5],g0],[240+236*A[5],g0],[480,VPy+236],[480,800],[0,800],[0,VPy+236]],n?'#6b4c3a':'#C9AE86');
    for(let i=0;i<8;i++){const y=g0+Math.pow(i/8,1.7)*(800-g0);b+=L(`M0 ${f(y)} H480`,n?'#4d342a':'#A88C64',2,'opacity=".6"')}for(let i=-4;i<5;i++)b+=L(`M${240+i*14} ${f(g0)} L${240+i*86} 800`,n?'#4d342a':'#A88C64',2,'opacity=".6"');
    // asılı fenerler
    [[240,250,1,'#D9523F'],[186,300,.72,'#2F8F9A'],[294,300,.72,'#E0A53A'],[240,352,.52,'#7A4E9A']].forEach(([x,y,s,c])=>{b+=L(`M${x} ${y-130*s} V${y-34*s}`,'#5a4326',2.5)+(n?C(x,y,70*s,'url(#hl)'):'')+E(x,y,26*s,32*s,c)+E(x-8*s,y-8*s,8*s,12*s,sh(c,.45),'opacity=".7"')+R(x-10*s,y-37*s,20*s,8*s,'#C9A24A',2)+R(x-8*s,y+29*s,16*s,6*s,'#C9A24A',2);for(let k=0;k<5;k++)b+=C(x+(k-2)*10*s,y+4*s,2.6*s,'#FFF1C4','opacity=".85"')});
    b+=n?R(0,0,480,800,'#2A1530',0,'opacity=".18"'):'';
  }
  if(d==='kadikoy'){
    // deniz, karşı kıyı, vapur
    b+=P('M0 452 q40 -20 70 -8 q30 -34 64 -10 q26 -10 50 4 q50 -26 96 0 q40 -16 80 -2 q60 -22 120 6 V480 H0Z',T('#8FA8A2'));for(const x of[118,262,300])b+=R(x,400,5,46,T('#8FA8A2'))+P(`M${x-1} 400 l3.5 -14 l3.5 14z`,T('#8FA8A2'));b+=P('M176 440 a24 22 0 0 1 48 0z',T('#8FA8A2'));
    b+=R(0,462,480,150,n?'#26336A':'#4F9DB8')+[...Array(22)].map(()=>{const x=r()*480,y=474+r()*120;return L(`M${f(x)} ${f(y)} q9 -4 18 0`,n?'#7E8CC8':'#BFE3EA',2.4,'opacity=".7" stroke-linecap="round"')}).join('');
    b+=G(P('M-88 0 h176 l-14 26 h-146 z',T('#1E2A3A'))+R(-74,-22,146,22,T('#F6F1E4'),3)+R(-56,-42,104,20,T('#F6F1E4'),3)+[...Array(9)].map((_,i)=>R(-66+i*15,-16,9,9,n?lit:'#5E8FA6',2)).join('')+[...Array(6)].map((_,i)=>R(-48+i*16,-37,9,9,n?lit:'#5E8FA6',2)).join('')+R(-10,-80,22,38,T('#E8B830'),2)+R(-10,-72,22,8,T('#1E2A3A'))+C(18,-98,11,T('#D9DDDD'),'opacity=".6"')+C(36,-112,15,T('#D9DDDD'),'opacity=".45"')+R(-88,4,170,4,T('#C0392B')),'transform="translate(250 502)"');
    b+=n?'':[[150,300],[300,260],[210,350]].map(([x,y])=>L(`M${x-14} ${y-4} q8 -9 14 2 q6 -11 14 -2`,'#fff',4,'stroke-linecap="round"')).join('');
    // binalar
    const bina=(x,w,c,y)=>{let e=R(x,y,w,640-y,T(c))+R(x-5,y-10,w+10,12,T(sh(c,-.25)));for(let yy=y+20;yy<560;yy+=66)for(let i=0;i<2;i++)e+=win(x+w*.14+i*w*.43,yy,w*.27,40)+R(x+w*.1+i*w*.43,yy+44,w*.35,3,T('#333333'));return e};
    b+=bina(-10,112,'#D98E5F',240)+bina(384,120,'#C6B9A0',220);
    b+=R(-10,574,112,80,n?'#FFCF7A':'#3b4a50')+P('M-10 566 h120 l10 26 h-140 z',T('#2F7F86'))+R(384,574,110,80,n?'#FFCF7A':'#3b4a50')+P('M376 566 h120 v26 h-130 z',T('#E2574C'));
    b+=G(R(-40,-13,80,26,n?'#1a1030':'#22282b',5)+`<text x="0" y="8" font-family="Liberation Sans, Arial" font-weight="700" font-size="20" text-anchor="middle" fill="${n?'#FF6FB0':'#F6C35A'}">PLAK</text>`,'transform="translate(48 548)"');
    // yol, ray, tramvay
    b+=P('M96 610 H384 L480 700 V800 H0 V700 Z',T('#8C8780'))+P('M0 640 L102 610 V640 L0 716 Z M480 640 L384 610 V640 L480 716 Z',T('#B9B2A6'));b+=L('M206 610 L120 800 M262 610 L330 800',T('#5a564f'),5)+L('M206 610 L120 800 M262 610 L330 800',T('#c9c4ba'),1.8);
    b+=G(R(-52,-118,104,116,T('#B5271F'),12)+R(-52,-60,104,14,T('#F6EBD2'))+R(-42,-104,84,38,n?lit:'#A9CBD6',5)+R(-3,-104,6,38,T('#B5271F'))+R(-34,-130,68,14,T('#8E1D17'),5)+C(0,-32,10,n?'#FFF6CF':'#F6EBD2')+C(0,-32,10,'none',`stroke="${T('#C9A24A')}" stroke-width="3"`)+R(-44,-8,88,10,T('#2b2b2b'),4)+L('M0 -130 L16 -168',T('#333333'),3.5)+(n?C(0,-32,46,'url(#hl)'):''),'transform="translate(226 716)"');
    // ampul ipi
    b+=L('M96 330 Q240 400 388 320',T('#333333'),2.5);for(let i=1;i<10;i++){const t=i/10,x=(1-t)**2*96+2*t*(1-t)*240+t*t*388,y=(1-t)**2*330+2*t*(1-t)*400+t*t*320;b+=(n?C(x,y+8,18,'url(#hl)'):'')+C(x,y+7,5.5,n?'#FFE9A8':'#F6E3A8')}
  }
  if(d==='bagdat'){
    const mag=(x,w,c,name,aw,y)=>{let e=R(x,y,w,660-y,T(c));for(let yy=y+18;yy<500;yy+=58)e+=R(x+10,yy,w-20,36,n?(r()<.6?lit:'#2a3358'):'#8FB9CC',2)+P(`M${x+10} ${yy+30} L${x+w-10} ${yy+4} V${yy} H${x+10} Z`,'#fff',`opacity="${n?.1:.3}"`)+R(x+6,yy+38,w-12,5,T(sh(c,-.14)));e+=R(x+6,556,w-12,104,n?'#FFE0A0':'#D8E8EC')+R(x+6,524,w-12,30,T('#23272b'))+`<text x="${x+w/2}" y="546" font-family="Georgia, DejaVu Serif, serif" font-size="17" letter-spacing="3" text-anchor="middle" fill="${n?'#FFE9B4':'#F2E8D2'}">${name}</text>`+P(`M${x+2} 552 h${w-4} l8 24 h${-(w+12)} z`,T(aw));
      for(const k of[.3,.7]){const q=x+w*k;e+=C(q,604,7,'#7a5a44')+P(`M${q-11} 658 l4 -44 h14 l4 44z`,T(k<.5?'#B5482F':'#2F6E90'))}return e};
    b+=mag(-20,150,'#EFE8DC','MODA','#B5482F',200)+mag(350,150,'#D9D2C6','ÇANTA','#24557A',170)+mag(132,88,'#E8D8C6','KAFE','#C98A2B',330)+mag(262,90,'#C9D3D6','ÇİÇEK','#C2607C',300);
    b+=P('M170 650 H310 L480 800 H0 Z',T('#7E828A'))+P('M0 700 L132 646 H176 L0 800 Z',T('#D9D3C8'))+P('M480 700 L350 646 H304 L480 800 Z',T('#D9D3C8'));for(let i=0;i<5;i++){const y=664+i*i*7+i*10;b+=poly([[240-2-i*1.3,y],[240+2+i*1.3,y],[240+3+i*1.8,y+10+i*4],[240-3-i*1.8,y+10+i*4]],T('#F4F1EA'))}
    b+=tree(64,730,1.05,'#5F9A56')+tree(420,738,1.1,'#6BA35B')+tree(178,672,.5,'#6BA35B')+tree(304,672,.5,'#5F9A56');
    b+=G(P('M-62 0 q2 -22 24 -24 q14 -24 38 -24 h12 q22 2 32 24 q22 2 22 24 z',T('#D9443A'))+P('M-24 -24 q10 -17 26 -17 v17z M8 -41 q16 1 24 17 h-24z',n?lit:'#CFE6EE')+C(-36,2,12,T('#23272b'))+C(38,2,12,T('#23272b'))+C(-36,2,5,'#c9ced2')+C(38,2,5,'#c9ced2')+C(63,-12,4,'#FFF1C0'),'transform="translate(252 716)"');
    b+=lamp(128,752,240)+lamp(362,752,240);
  }
  if(d==='nisantasi'){
    const ap=(x,w,c,y,m)=>{let e=R(x,y,w,680-y,T(c))+R(x-8,y-14,w+16,16,T(sh(c,.25)),3)+P(`M${x} ${y-14} q${w/2} ${-44} ${w} 0 z`,T('#5C6A74'));for(let j=0,yy=y+24;yy<540;yy+=92,j++){for(let i=0;i<2;i++){const wx=x+w*.13+i*w*.44,ww=w*.3;e+=P(`M${wx-4} ${yy+66} V${yy+14} a${ww/2+4} 20 0 0 1 ${ww+8} 0 V${yy+66} Z`,T(sh(c,.35)))+P(`M${wx} ${yy+64} V${yy+15} a${ww/2} 16 0 0 1 ${ww} 0 V${yy+64} Z`,n?(r()<.8?lit:'#2a3358'):'#86AABD')+R(wx+ww/2-1,yy,2,64,T('#f4efe4'))}
      e+=L(`M${x+w*.08} ${yy+68} h${w*.84}`,T('#22262c'),4);for(let k=0;k<10;k++)e+=L(`M${f(x+w*.1+k*w*.088)} ${yy+68} v-18`,T('#22262c'),2.2);e+=L(`M${x+w*.08} ${yy+50} h${w*.84}`,T('#22262c'),2.6)}
      e+=R(x+6,582,w-12,98,n?'#FFE3A8':'#E8E2D4')+P(`M${x-4} 574 h${w+8} l10 30 h${-(w+28)} z`,'#15181f')+L(`M${x-14} 604 h${w+28}`,'#D4AF37',4)+`<text x="${x+w/2}" y="596" font-family="Georgia, DejaVu Serif, serif" font-size="15" letter-spacing="4" text-anchor="middle" fill="#E8C46A">${m}</text>`;return e};
    b+=ap(-24,158,'#E6D6BE',210,'BUTİK')+ap(346,160,'#D8C2B4',190,'MÜCEVHER')+ap(140,96,'#CFC6BC',330,'TERZİ')+ap(246,98,'#E9DFCB',310,'KÜRK').replace('KÜRK','ŞAPKA');
    b+=P('M150 672 H330 L480 800 H0 Z',T('#6E6A70'))+P('M0 704 L140 664 H168 L0 800Z M480 704 L346 664 H318 L480 800Z',T('#CFC6BA'));
    const topiary=(x,y,s)=>P(`M${x-16*s} ${y-26*s} h${32*s} l${-5*s} ${26*s} h${-22*s} z`,T('#2A2E33'))+R(x-3*s,y-66*s,6*s,42*s,T('#6b4a30'))+C(x,y-84*s,25*s,T('#4F7F4A'))+C(x-8*s,y-92*s,9*s,T('#74A366'))+C(x,y-124*s,16*s,T('#4F7F4A'));
    b+=lamp(158,740,250)+lamp(326,740,250)+topiary(100,768,1.05)+topiary(384,768,1.05);
    b+=G(P('M-70 0 q-2 -20 20 -23 l22 -3 q14 -20 40 -20 q26 0 38 22 q22 2 20 24 z',n?'#0c0f18':'#15181f')+P('M-24 -26 q12 -14 30 -14 v14z M12 -40 q18 0 28 14 h-28z',n?lit:'#C9DCE4')+R(-68,-10,136,3,'#C9A24A')+C(-40,2,12,'#0b0c10')+C(42,2,12,'#0b0c10')+C(-40,2,6,'#D9DDE0')+C(42,2,6,'#D9DDE0'),'transform="translate(238 726)"');
  }
  return svg(480,800,b,defs);
}
return {sokak};
})();

// ================================================================ eşyalar
const ESYA = (() => {
// Yeni mobilyalar: her biri dört renk. [ad, tür, genişlik, yükseklik, renk adları, çizen]
const KUMAS=['#93303F','#D69B35','#2C5379','#D99A88'],AHSAP=['#7C4A2B','#C08D54','#2E2A2C','#E9E1D3'],MADEN=['#CFA23C','#B9713A','#AEB6BC','#2B2E33'];
const KN=['Bordo','Hardal','Lacivert','Pudra'],AN=['Ceviz','Meşe','Siyah','Beyaz'],MN=['Pirinç','Bakır','Çelik','Siyah'];
const wood=(id,c)=>lin(id,[sh(c,-.18),sh(c,.14),sh(c,-.12)],1,0),metal=(id,c)=>lin(id,[sh(c,-.35),sh(c,.45),c,sh(c,-.35)],1,0),golge=(x,y,rx,ry)=>E(x,y,rx,ry,'#000','opacity=".24"');
const watchFace=(x,y,r,rim,face,h,m,num)=>C(x,y,r,rim)+C(x,y,r*.86,face)+[...Array(12)].map((_,i)=>{const a=i*Math.PI/6;return L(`M${f(x+Math.sin(a)*r*.74)} ${f(y-Math.cos(a)*r*.74)} L${f(x+Math.sin(a)*r*(i%3?.66:.58))} ${f(y-Math.cos(a)*r*(i%3?.66:.58))}`,'#2A1D15',i%3?r*.04:r*.075)}).join('')+(h===undefined?'':L(`M${x} ${y} L${f(x+Math.sin(h)*r*.42)} ${f(y-Math.cos(h)*r*.42)}`,'#2A1D15',r*.1,'stroke-linecap="round"')+L(`M${x} ${y} L${f(x+Math.sin(m)*r*.62)} ${f(y-Math.cos(m)*r*.62)}`,'#2A1D15',r*.07,'stroke-linecap="round"')+C(x,y,r*.08,'#B5271F'));
const kolSaat=(x,y,r,s,rim,face)=>R(x-r*.42,y-r*2.1,r*.84,r*4.2,s,r*.3)+C(x,y,r,rim)+C(x,y,r*.78,face)+L(`M${x} ${y} v${-r*.5} M${x} ${y} l${r*.36} ${r*.2}`,'#22262c',r*.13);
const A={};
A.berjer=['Kanatlı Berjer','yer',260,330,KN,i=>{const c=KUMAS[i],d=sh(c,-.28),l=sh(c,.16);let b=golge(130,318,112,12);
  for(const[x,k]of[[46,-6],[206,6],[70,-3],[184,3]])b+=P(`M${x} 270 h14 l${k-3} 48 h-8 z`,'#4A2E1C');
  b+=P('M42 60 Q40 10 86 10 Q130 0 174 10 Q220 10 218 60 L212 230 H48 Z',c)+P('M42 62 Q24 66 26 110 L34 190 L58 188 L58 60 Q56 40 42 62Z M218 62 Q236 66 234 110 L226 190 L202 188 L202 60 Q204 40 218 62Z',d);
  for(let j=0;j<4;j++)for(let k=0;k<(j%2?3:4);k++){const x=(j%2?95:78)+k*35,y=48+j*32;b+=L(`M${x-17} ${y-16} Q${x} ${y-6} ${x} ${y} Q${x} ${y-6} ${x+17} ${y-16}`,d,2.2)+C(x,y,4.6,sh(c,-.42))+C(x-1.2,y-1.4,2,l)}
  b+=P('M54 196 H206 Q214 214 206 232 H54 Q46 214 54 196Z',l)+L('M54 230 H206',d,3)+R(44,228,172,44,c,8)+R(44,262,172,10,d,4);
  for(const m of[0,1])b+=G(P('M10 172 Q8 150 32 150 Q56 150 56 172 V268 Q56 276 46 276 H20 Q12 276 12 268Z',c)+P('M10 172 Q8 150 32 150 Q56 150 56 172 Q54 188 33 188 Q12 188 10 172Z',l)+C(33,170,8,d)+C(33,170,4,l)+L('M14 190 V266',d,2.4),m?'transform="translate(260 0) scale(-1 1)"':'');
  return b+L('M60 24 Q130 10 200 24',l,3,'opacity=".7"')}];
A.kanepe=['İkili Kanepe','yer',430,250,KN,i=>{const c=KUMAS[i],d=sh(c,-.28),l=sh(c,.16);let b=golge(215,240,196,11);for(const x of[44,374])b+=P(`M${x} 206 h14 l-3 34 h-8 z`,'#4A2E1C');
  b+=P('M48 62 Q48 14 100 14 Q160 2 215 14 Q270 2 330 14 Q382 14 382 62 V170 H48Z',c);for(const x of[128,215,302])b+=L(`M${x} 20 V146`,d,2.6);for(const[x,y]of[[88,66],[170,66],[258,66],[342,66],[88,108],[170,108],[258,108],[342,108]])b+=C(x,y,4.6,sh(c,-.42))+C(x-1.2,y-1.4,2,l);
  b+=R(50,134,164,46,l,12)+R(216,134,164,46,l,12)+L('M60 176 H204 M226 176 H370',d,3)+R(46,176,338,36,c,8)+R(46,204,338,8,d,4);
  for(const m of[0,1])b+=G(P('M8 122 Q6 98 32 98 Q58 98 58 122 V206 Q58 214 48 214 H18 Q8 214 8 206Z',c)+P('M8 122 Q6 98 32 98 Q58 98 58 122 Q56 138 33 138 Q10 138 8 122Z',l)+C(33,120,8,d)+C(33,120,4,l),m?'transform="translate(430 0) scale(-1 1)"':'');
  const y1=['#E9D6B0','#2C5379','#E9D6B0','#6E8FA6'][i],y2=['#D69B35','#93303F','#D69B35','#93303F'][i];
  return b+G(R(-30,-30,60,60,y1,9)+L('M-30 -10 H30 M-30 10 H30',sh(y1,-.2),3),'transform="translate(94 112) rotate(-14)"')+G(R(-28,-28,56,56,y2,9)+C(0,0,8,sh(y2,.3)),'transform="translate(338 114) rotate(12)"')}];
A.sandalye=['Kahve Sandalyesi','yer',150,270,AN,i=>{const c=AHSAP[i],d=sh(c,-.35);return golge(75,260,58,8)+L('M36 170 L28 258 M114 170 L122 258',d,9,'stroke-linecap="round"')+L('M46 172 L44 244 M104 172 L106 244',d,7)+L('M34 170 V66 Q34 10 75 10 Q116 10 116 66 V170',c,10,'stroke-linecap="round"')+L('M52 168 V76 Q52 34 75 34 Q98 34 98 76 V168',c,6.5)+L('M37 66 Q37 13 75 13',sh(c,.4),2.4)+E(75,170,56,14,d)+E(75,164,56,14,c)+E(75,162,44,10,['#D9B98A','#F0DDB4','#93303F','#C9A36A'][i])+[...Array(7)].map((_,k)=>L(`M${39+k*12} 160 l6 5`,d,1.4,'opacity=".5"')).join('')+L('M34 214 Q75 228 116 214',d,5)}];
A.sehpa=['Yuvarlak Sehpa','yer',210,170,AN,i=>{const c=AHSAP[i],d=sh(c,-.32);return golge(105,160,72,9)+R(97,62,16,74,d,4)+P('M105 118 Q60 126 44 158 h16 Q76 138 105 136 Q134 138 150 158 h16 Q150 126 105 118Z',c)+E(105,56,96,17,d)+E(105,49,96,17,c)+E(105,47,84,13,sh(c,.12))+E(62,38,17,5,'#F6F1E6')+P('M50 22 q0 16 12 16 q12 0 12 -16z','#FFFFFF')+E(62,22,12,3.6,'#7A3E1E')+L('M75 25 q9 0 6 8 q-3 4 -8 2','#fff',2.6)+R(112,30,54,8,'#93303F',2)+R(116,22,48,8,'#2C5379',2)+R(114,14,46,8,'#D69B35',2)}];
A.dolap=['Camlı Dolap','yer',250,540,AN,i=>{const c=AHSAP[i],d=sh(c,-.35);let b=golge(125,532,108,9)+R(20,508,24,26,d,3)+R(206,508,24,26,d,3)+R(8,18,234,496,'url(#w)',8)+R(0,4,250,24,sh(c,.1),6)+R(0,24,250,6,d)+R(28,48,194,330,'#3A1620',4)+R(28,48,194,330,'url(#ic)',4);
  const w=[['#7A3E1E','#D9B24A','#FFF6E0'],['#22262c','#C9CED6','#1D2B45'],['#93303F','#C9CED6','#fff'],['#C9CED6','#C9CED6','#111'],['#D9B24A','#D9B24A','#0f3b2e'],['#22262c','#E2A98A','#fff'],['#2C5379','#C9CED6','#EFE7D2'],['#7A3E1E','#E2A98A','#5a2430'],['#C9CED6','#D9B24A','#F7F1E2']];
  for(let r=0;r<3;r++){for(let k=0;k<4;k++){const x=[52,97,153,198][k];b+=R(x-20,138+r*108,40,10,'#B0485C',5)+kolSaat(x,102+r*108,14.5,...w[(r*4+k)%9])}b+=R(28,150+r*108,194,7,sh(c,.05))+R(28,156+r*108,194,3,'#000',0,'opacity=".35"')}
  b+=P('M28 48 h54 l-54 150z','#fff','opacity=".13"')+P('M222 190 v90 l-70 98 h-44z','#fff','opacity=".09"')+`<rect x="28" y="48" width="194" height="330" rx="4" fill="none" stroke="${d}" stroke-width="6"/>`+R(122,48,6,330,c)+C(116,220,5,'#D9B24A')+C(134,220,5,'#D9B24A');
  for(const x of[24,130])b+=R(x,394,96,104,sh(c,.06),4,`stroke="${d}" stroke-width="3.4"`)+R(x+14,408,68,76,sh(c,-.08),3)+C(x+(x<100?84:12),446,5,'#D9B24A');return b},i=>wood('w',AHSAP[i])+rad('ic',[['#FFE2A8',.5],['#FFE2A8',.12,.6],['#000',.25]],'cx=".5" cy=".1" r="1"')];
A.ayakli=['Ayaklı Saat','yer',170,600,AN,i=>{const c=AHSAP[i],d=sh(c,-.35),g='#D4AF37';return golge(85,592,76,8)+P('M10 594 h150 v-22 h-8 v-110 h-134 v110 h-8z','url(#w)')+R(26,474,118,84,sh(c,.07),4,`stroke="${d}" stroke-width="3"`)+R(30,190,110,276,'url(#w)')+R(12,456,146,12,sh(c,.12),3)+R(44,206,82,240,'#24130C',6)+R(44,206,82,240,'none',6,`stroke="${g}" stroke-width="4"`)+L('M66 206 V330 M104 206 V300',g,2)+R(59,330,14,56,'url(#g)',5)+R(97,300,14,56,'url(#g)',5)+P('M44 206 h34 l-34 110z','#fff','opacity=".14"')+P('M14 192 V76 Q14 60 30 52 Q56 40 62 18 Q85 -4 108 18 Q114 40 140 52 Q156 60 156 76 V192Z','url(#w)')+C(85,24,9,g)+R(6,184,158,14,sh(c,.12),4)+C(85,120,56,d)+watchFace(85,120,52,g,'#FFF8E6')+L('M24 66 Q62 52 70 28 M146 66 Q108 52 100 28',sh(c,.35),2.6)},i=>wood('w',AHSAP[i])+metal('g','#D4AF37')];
A.lambader=['Ayaklı Lamba','yer',170,480,KN,i=>{const c=['#93303F','#E0B052','#2C5379','#EADBC8'][i];return golge(85,470,46,8)+E(85,464,44,10,'#6b4a1c')+E(85,460,44,10,'url(#g)')+R(80,150,10,310,'url(#g)',4)+C(85,300,9,'url(#g)')+L('M118 150 V206','#C9A24A',2)+C(118,210,4.6,'#C9A24A')+P('M46 16 H124 L160 152 H10 Z',c)+P('M46 16 H70 L52 152 H10 Z','#fff','opacity=".16"')+P('M108 16 H124 L160 152 H126 Z','#000','opacity=".14"')+[...Array(6)].map((_,k)=>L(`M${56+k*11.6} 16 L${30+k*22} 152`,sh(c,-.22),1.6,'opacity=".6"')).join('')+R(42,10,86,9,'#C9A24A',4)+R(8,147,154,9,'#C9A24A',4)},()=>metal('g','#C9A24A')];
A.cekmece=['Usta Çekmecesi','yer',330,270,AN,i=>{const c=AHSAP[i],d=sh(c,-.35);let b=golge(165,262,150,9)+R(22,238,20,26,d,3)+R(288,238,20,26,d,3)+R(12,66,306,178,'url(#w)',5)+R(2,54,326,18,sh(c,.14),5)+R(2,69,326,5,d);for(let r=0;r<3;r++)for(let k=0;k<4;k++)b+=R(22+k*73,82+r*52,67,44,sh(c,.05),3,`stroke="${d}" stroke-width="2.6"`)+R(37+k*73,90+r*52,37,13,'#F6EBD2',2)+L(`M${48+k*73} ${113+r*52} q7 8 15 0`,'#D4AF37',4);
  return b+R(26,42,70,12,'#3b4a50',3)+C(50,24,17,'#C9A24A')+C(50,24,12.5,'#DDF0F6')+R(47,38,6,10,'#C9A24A')+P('M206 54 q-6 -36 22 -40 h26 q28 4 22 40z','#93303F')+watchFace(241,32,17,'#D4AF37','#FFF8E6',1,2.6)+R(120,40,52,14,'#7A3E1E',3)+L('M126 40 v-20 M136 40 v-26 M146 40 v-17 M157 40 v-24','#8f989f',4.4)+R(123,16,6,10,'#B5271F',2)+R(133,10,6,10,'#2F7F86',2)+R(143,19,6,10,'#D69B35',2)+R(154,12,6,10,'#2C5379',2)},i=>wood('w',AHSAP[i])];
A.portmanto=['Portmanto','yer',170,480,AN,i=>{const c=AHSAP[i],d=sh(c,-.35);return golge(85,470,58,8)+L('M85 420 Q48 430 34 468 M85 420 Q122 430 136 468 M85 420 V468',c,11,'stroke-linecap="round"')+R(79,24,12,410,'url(#w)',5)+C(85,20,13,c)+L('M85 60 Q40 60 34 26 M85 60 Q130 60 136 26 M85 92 Q50 92 46 70 M85 92 Q120 92 124 70',c,8,'stroke-linecap="round"')+C(34,24,8,sh(c,.2))+C(136,24,8,sh(c,.2))+P('M110 66 Q128 56 146 70 L164 214 Q138 228 104 216 Z',['#2C5379','#93303F','#C58A4A','#2C5379'][i])+P('M122 64 l8 40 l10 -40z','#F0E2C6')+L('M130 104 V218','#000',2,'opacity=".3"')+E(34,30,42,9,['#4A2E1C','#5C4636','#93303F','#4A2E1C'][i])+P('M12 28 Q12 0 34 2 Q56 0 56 28Z',['#5C3A24','#6E5644','#A83A4A','#5C3A24'][i])+R(12,20,44,7,'#D69B35')+P('M52 92 q-14 40 -8 96 l14 0 q-2 -50 8 -90z',['#D69B35','#2C5379','#D69B35','#93303F'][i])},i=>wood('w',AHSAP[i])];
A.zeytin=['Saksıda Zeytin','yer',230,430,['Kiremit','Beyaz','Lacivert','Hasır'],i=>{const c=['#C0633A','#F1ECE2','#2C5379','#CFA468'][i],r=rnd(4);let b=golge(115,420,64,9)+L('M115 330 Q108 270 120 220 Q128 180 112 140 M118 236 Q140 210 158 190 M114 200 Q92 176 78 160','#7A5C44',12,'stroke-linecap="round"');
  for(let k=0;k<120;k++){const a=r()*6.28,q=Math.sqrt(r()),x=115+Math.cos(a)*q*100,y=116+Math.sin(a)*q*98;b+=E(x,y,17,6.4,['#6E8F62','#89A878','#567A50','#A5BE92'][Math.floor(r()*4)],`transform="rotate(${f(r()*180)} ${f(x)} ${f(y)})"`)}for(let k=0;k<11;k++)b+=C(40+r()*150,50+r()*130,5,'#3E3A54');
  b+=P('M62 322 H168 L154 420 H76Z',c)+R(54,312,122,22,sh(c,.12),6)+P('M62 334 H88 L94 420 H76Z','#fff','opacity=".16"');if(i===3)for(let y=344;y<416;y+=12)b+=L(`M${66+(y-334)*.14} ${y} q26 7 49 0 t48 0`,sh(c,-.28),2.6);if(i===2)b+=L('M66 356 H164 M72 400 H158','#EAD9A8',5)+[0,1,2,3].map(k=>P(`M${80+k*23} 378 l8 -9 l8 9 l-8 9z`,'#EAD9A8')).join('');return b}];
A.halim=['Yer Halısı','hali',560,150,KN,i=>{const c=['#93303F','#C98A2B','#2C5379','#C98A78'][i],k='#F0E2C6',a=['#2C5379','#93303F','#D69B35','#2F7F86'][i];const at=(u,v)=>{const s=1+v*.3,w=205*s/1;return[280+(u-.5)*2*w*1.02,8+v*132]};const q=(u0,v0,u1,v1,c2,ex)=>poly([at(u0,v0),at(u1,v0),at(u1,v1),at(u0,v1)],c2,ex);
  let b='';for(let n=0;n<=36;n++){const p=at(n/36,1),t=at(n/36,0);b+=L(`M${f(p[0])} ${f(p[1])} l${f((n/36-.5)*8)} 9`,k,2.6)+L(`M${f(t[0])} ${f(t[1])} v-6`,k,2)}
  b+=q(0,0,1,1,sh(c,-.25))+q(.012,.03,.988,.97,c)+q(.05,.1,.95,.9,k)+q(.062,.125,.938,.875,a)+q(.1,.2,.9,.8,k)+q(.108,.215,.892,.785,c);
  for(let n=0;n<16;n++){const u=.085+n*.0553;for(const v of[.16,.84]){const p=at(u,v);b+=P(`M${f(p[0]-9)} ${f(p[1])} l9 -5 l9 5 l-9 5z`,k)}}
  const D=(u,v,w,h,c2)=>poly([at(u,v-h),at(u+w,v),at(u,v+h),at(u-w,v)],c2);for(const u of[.27,.5,.73])b+=D(u,.5,.1,.25,k)+D(u,.5,.082,.2,a)+D(u,.5,.05,.12,k)+D(u,.5,.028,.07,c);for(const u of[.155,.385,.615,.845])for(const v of[.33,.67])b+=D(u,v,.022,.055,k);return b}];
A.ayna=['Yaldızlı Ayna','duvar',190,260,MN,i=>{const c=MADEN[i];return E(100,136,86,116,'#000','opacity=".22"')+E(95,130,88,118,'url(#g)')+E(95,130,72,102,sh(c,-.4))+E(95,130,68,98,'url(#a)')+P('M52 70 L96 36 L58 190 Q34 150 52 70Z','#fff','opacity=".4"')+P('M116 40 L132 52 L88 224 L74 218Z','#fff','opacity=".26"')+P('M64 24 Q72 0 95 4 Q118 0 126 24 Q95 10 64 24Z',c)+C(95,12,8,sh(c,.4))+[...Array(20)].map((_,k)=>{const a=k*Math.PI/10;return C(95+Math.cos(a)*80,130+Math.sin(a)*110,3.6,sh(c,.35))}).join('')},i=>metal('g',MADEN[i])+lin('a',['#DDEBF0','#A9C4CF','#D3E2E6'],1,1)];
A.aplik=['Duvar Apliği','duvar',110,170,MN,i=>{const c=MADEN[i];return E(55,130,20,30,sh(c,-.2))+E(55,128,17,27,'url(#g)')+L('M55 128 Q55 100 55 92',c,9)+P('M22 14 H88 L100 92 H10Z','#FFF2CC')+P('M22 14 H40 L32 92 H10Z','#fff','opacity=".5"')+P('M74 14 H88 L100 92 H80Z','#D8BE88','opacity=".5"')+R(19,9,72,8,c,3)+R(8,88,94,8,c,3)+C(55,156,6,c)},i=>metal('g',MADEN[i])];
A.raf=['Saat Rafı','duvar',300,180,AN,i=>{const c=AHSAP[i],d=sh(c,-.35);return R(8,146,284,18,'url(#w)',4)+R(8,160,284,5,d,2)+P('M40 164 h22 q0 -2 -20 16z M238 164 h22 l-2 16 q-18 -14 -20 -16z',d)+
  // çalar saat, küp saat, kum saati, kitaplar
  L('M34 146 l8 -12 M88 146 l-8 -12','#8E1D17',6)+C(61,100,36,'#B5271F')+watchFace(61,100,32,'#E7C9A0','#FFF8E6',5.2,.4)+P('M30 70 a17 17 0 0 1 24 -14z M92 70 a17 17 0 0 0 -24 -14z','#D4AF37')+R(58,50,6,14,'#8E1D17')+
  R(112,84,62,62,'#2C5379',9)+watchFace(143,115,25,'#D4AF37','#FFF8E6',1.6,4.4)+
  R(190,76,34,6,'#8a6a2c',2)+R(190,140,34,6,'#8a6a2c',2)+P('M195 82 h24 q0 22 -9 29 q9 7 9 29 h-24 q0 -22 9 -29 q-9 -7 -9 -29z','#DDF0F6','opacity=".9"')+P('M199 98 h16 q-3 8 -8 12 q-5 -4 -8 -12z M197 140 q3 -14 10 -16 q7 2 10 16z','#E0A53A')+
  R(236,86,14,60,'#93303F',2)+R(251,78,13,68,'#D69B35',2)+G(R(0,0,13,62,'#2F7F86',2),'transform="translate(268 87) rotate(7)"')},i=>wood('w',AHSAP[i])];
A.afis=['Eski Afiş','duvar',180,250,['Kırmızı','Lacivert','Turkuaz','Siyah'],i=>{const c=['#B5372B','#1F3A5F','#2F7F86','#22242B'][i],k='#F3E4C2',g='#E3A93A';let b=R(8,10,170,238,'#000',3,'opacity=".25"')+R(2,2,174,240,'#4A2E1C',4)+R(10,10,158,224,k,1)+R(16,16,146,212,c);for(let n=0;n<14;n++){const a=Math.PI+n*Math.PI/13,a2=a+.11;b+=poly([[89,136],[89+Math.cos(a)*150,136+Math.sin(a)*150],[89+Math.cos(a2)*150,136+Math.sin(a2)*150]],g,'opacity=".55" clip-path="url(#k)"')}
  return `<clipPath id="k"><rect x="16" y="16" width="146" height="212"/></clipPath>`+b+R(73,60,32,150,sh(c,.3),8,'clip-path="url(#k)"')+watchFace(89,128,46,g,k,5.24,1.05)+R(16,24,146,30,c)+`<text x="89" y="47" font-family="Georgia, DejaVu Serif, serif" font-weight="700" font-size="25" letter-spacing="5" text-anchor="middle" fill="${k}">SAAT</text>`+R(16,194,146,34,c)+`<text x="89" y="216" font-family="Liberation Sans, Arial" font-weight="700" font-size="14" letter-spacing="2" text-anchor="middle" fill="${k}">VAKİT NAKİTTİR</text>`+`<rect x="16" y="16" width="146" height="212" fill="none" stroke="${k}" stroke-width="2"/>`}];
A.istasyon=['İstasyon Saati','duvar',200,200,MN,i=>{const c=MADEN[i];return C(106,108,92,'#000','opacity=".24"')+C(100,100,94,'url(#g)')+C(100,100,82,sh(c,-.45))+C(100,100,78,'#FFFBF0')+[...Array(60)].map((_,k)=>{const a=k*Math.PI/30,q=k%5?70:62;return L(`M${f(100+Math.sin(a)*74)} ${f(100-Math.cos(a)*74)} L${f(100+Math.sin(a)*q)} ${f(100-Math.cos(a)*q)}`,'#22262c',k%5?1.8:k%15?5.4:7.5)}).join('')},i=>metal('g',MADEN[i])];
A.sarkit=['Sarkıt Lamba','tavan',150,350,MN,i=>{const c=MADEN[i];return R(55,0,40,12,c,4)+R(73.5,10,3,224,'#2a2623')+R(66,226,18,18,c,4)+P('M75 238 Q28 244 14 306 H136 Q122 244 75 238Z','url(#g)')+P('M58 246 Q32 262 26 306 H40 Q44 266 66 246Z','#fff','opacity=".3"')+E(75,306,61,10,sh(c,-.4))+E(75,308,50,8,'#FFF1C2')+C(75,314,15,'#FFF6DA')},i=>metal('g',MADEN[i])];
A.pervane=['Tavan Pervanesi','tavan',150,190,AN,i=>{const c=AHSAP[i];return R(50,0,50,14,'#C9A24A',5)+R(70,12,10,100,'url(#g)')+P('M44 112 H106 L98 146 H52Z','url(#g)')+E(75,146,24,8,'#8E6B1F')+C(75,162,19,'#FFF3CF')+C(69,155,6,'#fff')},()=>metal('g','#C9A24A')];
A.sarmasik=['Sarkan Sarmaşık','tavan',190,330,['Pirinç','Bakır','Beyaz','Siyah'],i=>{const c=['#CFA23C','#B9713A','#EFE8DB','#2B2E33'][i],r=rnd(9);let b=L('M95 0 L54 120 M95 0 L136 120 M95 0 V116','#8a7a5a',2.4);const leaf=(x,y,a,s,k)=>G(P('M0 0 Q12 -10 24 0 Q12 14 0 0Z',k),`transform="translate(${f(x)} ${f(y)}) rotate(${f(a)}) scale(${f(s)})"`);for(let n=0;n<9;n++){let x=52+n*11,y=128,p=`M${x} ${y}`;const len=6+Math.floor(r()*7),dr=(n-4)*2.4;let lv='';for(let k=0;k<len;k++){x+=dr*.5+r()*8-4;y+=15;p+=` L${f(x)} ${f(y)}`;lv+=leaf(x,y,r()*60-20,.85+r()*.4,['#4F8A52','#6FA65C','#3E7346','#8CBC6E'][Math.floor(r()*4)])+leaf(x,y,160+r()*50,.85+r()*.4,['#4F8A52','#6FA65C','#3E7346','#8CBC6E'][Math.floor(r()*4)])}b+=L(p,'#3E7346',2.4)+lv}
  b+=P('M46 112 H144 Q140 166 95 168 Q50 166 46 112Z',c)+P('M54 114 H70 Q70 150 86 164 Q56 156 54 114Z','#fff','opacity=".25"')+R(42,106,106,12,sh(c,.15),5);for(let n=0;n<16;n++)b+=leaf(46+r()*92,106+r()*8,-30-r()*120,.9+r()*.4,['#4F8A52','#6FA65C','#8CBC6E'][Math.floor(r()*3)]);return b}];
A.yazarkasa=['Eski Yazarkasa','tezgah',210,200,MN,i=>{const c=MADEN[i],d=sh(c,-.4);let b=golge(105,192,96,7)+R(8,150,194,40,'#5C3A24',5)+R(18,158,174,22,'#7C4A2B',3)+C(105,169,5,'#D4AF37')+P('M22 150 Q22 70 60 60 H150 Q188 70 188 150Z','url(#g)')+R(52,10,106,46,d,8)+R(60,17,90,32,'#FFF3CF',3)+`<text x="105" y="42" font-family="Liberation Sans, Arial" font-weight="700" font-size="25" text-anchor="middle" fill="#B5271F">12,50</text>`+R(66,56,78,8,d,3);for(let r=0;r<4;r++)for(let k=0;k<6;k++)b+=C(56+k*20,84+r*17,6.6,'#22262c')+C(56+k*20,82.6+r*17,5.4,k===5?'#B5271F':'#F6EFDD');return b+L('M190 120 q18 -8 12 -36','#8b8f94',6,'stroke-linecap="round"')+C(202,80,8,'#22262c')},i=>metal('g',MADEN[i])];
A.banker=['Masa Lambası','tezgah',180,190,['Yeşil Cam','Amber','Lacivert','Beyaz'],i=>{const c=['#1F7A55','#E0962F','#24508A','#F3EEE2'][i];return golge(90,182,48,6)+E(90,176,44,10,'#7a5a1c')+E(90,172,44,10,'url(#g)')+R(85,82,10,90,'url(#g)',4)+C(90,120,9,'url(#g)')+L('M36 72 Q36 92 90 92 Q144 92 144 72','#C9A24A',5)+P('M14 66 Q18 20 60 18 H120 Q162 20 166 66 Z',c)+P('M30 58 Q34 28 64 26 H88 Q52 34 46 58Z','#fff','opacity=".4"')+R(12,62,156,9,sh(c,-.3),4)+R(80,10,20,10,'#C9A24A',4)+L('M130 74 v26','#C9A24A',2)+C(130,103,4,'#C9A24A')},()=>metal('g','#C9A24A')];
A.vazo=['Çiçekli Vazo','tezgah',130,220,['Lale','Gelincik','Lavanta','Papatya'],i=>{const fl=['#D9434A','#E2622F','#8F74C9','#FFFFFF'][i],v=['#2F6E90','#F1E8D6','#E8C46A','#C0633A'][i];let b=golge(65,212,36,6);const st=[[65,150,65,36],[60,150,34,58],[70,150,98,56],[58,150,16,92],[72,150,114,92]];for(const[a,q,x,y]of st)b+=L(`M${a} ${q} Q${(a+x)/2} ${(q+y)/2+8} ${x} ${y}`,'#4F8A52',4);for(const[, ,x,y]of st)b+=G(i===0?P('M-13 -6 Q-15 -26 -8 -30 L0 -20 L8 -30 Q15 -26 13 -6 Q8 6 0 6 Q-8 6 -13 -6Z',fl)+P('M-5 4 Q-7 -18 0 -22 Q7 -18 5 4Z',sh(fl,.2)):i===1?C(-9,-6,12,fl)+C(9,-6,12,fl)+C(0,-15,12,sh(fl,.12))+C(0,-2,11,sh(fl,-.1))+C(0,-7,5.5,'#22262c'):i===2?[...Array(7)].map((_,k)=>C((k%2?4:-4),-26+k*6,5.2,k%3?fl:sh(fl,.25))).join(''):[...Array(9)].map((_,k)=>E(0,-12,4.2,9.5,fl,`transform="rotate(${k*40}) "`)).join('')+C(0,0,6.6,'#F0B53F'),`transform="translate(${x} ${y})"`);
  return b+P('M50 146 Q34 158 32 178 Q32 206 52 212 H78 Q98 206 98 178 Q96 158 80 146 L84 134 H46Z',v)+P('M46 160 Q38 176 44 200 Q50 206 52 200 Q46 180 54 160Z','#fff','opacity=".35"')+R(44,130,42,8,sh(v,.15),4)+L('M36 176 H94',sh(v,-.25),4)}];
A.terazi=['Pirinç Terazi','tezgah',210,180,MN,i=>{const c=MADEN[i];return golge(105,172,58,6)+P('M58 170 H152 L140 152 H70Z','#5C3A24')+R(100,34,10,120,'url(#g)',4)+C(105,28,10,sh(c,.2))+L('M28 50 Q105 26 182 50',c,7,'stroke-linecap="round"')+L('M28 50 L8 104 M28 50 L48 104 M182 50 L162 104 M182 50 L202 104','#8a7a5a',2)+P('M2 104 H54 Q48 124 28 124 Q8 124 2 104Z','url(#g)')+P('M156 104 H208 Q202 124 182 124 Q162 124 156 104Z','url(#g)')+C(28,96,11,'#D4AF37')+C(28,96,7.6,'#FFF8E6')+R(168,88,12,16,'#8E6B1F',2)+R(183,92,12,12,'#8E6B1F',2)},i=>metal('g',MADEN[i])];
A.fanus=['Fanuslu Saat','tezgah',140,210,MN,i=>{const c=MADEN[i];return golge(70,202,50,6)+E(70,194,54,11,'#3b2416')+E(70,188,54,11,'#6B4226')+E(70,184,42,8,'url(#g)')+R(38,86,7,98,'url(#g)',3)+R(95,86,7,98,'url(#g)',3)+E(70,86,38,7,'url(#g)')+watchFace(70,62,28,c,'#FFF8E6',5.1,1.2)+L('M70 90 V132','#8a7a5a',2)+[0,1,2,3].map(k=>C(70+(k-1.5)*13,138+(k%3?6:0),7.6,sh(c,.25))).join('')+R(48,128,44,5,c,2)+P('M20 186 V78 Q20 14 70 12 Q120 14 120 78 V186 Z','#CFE6EE','opacity=".2"')+L('M20 186 V78 Q20 14 70 12 Q120 14 120 78 V186','#E8F6FA',3,'opacity=".85"')+L('M32 170 V82 Q34 40 54 28','#fff',5,'opacity=".6" stroke-linecap="round"')},i=>metal('g',MADEN[i])];
const draw=(k,i)=>{const[,,w,h,,fn,df]=A[k];return svg(w,h,fn(i),df?df(i):'')};

// ---------------------------------------------------------------- tezgâhlar (oyundaki tezgâhla aynı ölçü: cam bölme x 36..1044, y 74..224)
const TEZGAH=[['Ceviz','#A76B3C','#7A4A28','#4A1C2A'],['Çinili','#E9DEC6','#2F6E90','#F1E6CE'],['Çelik ve ağaç','#B98552','#3A3F43','#1E2326'],['Mermer ve meşe','#F1EEE9','#C79B66','#2C3A4A'],['Siyah lake, altın','#2B2D35','#15171D','#22305A']];
function counter(i){const[n,top,body,kad]=TEZGAH[i],d=sh(body,-.4),r=rnd(i+3);let defs=lin('t',[sh(top,.18),top])+lin('k',[sh(kad,-.3),kad]),b=R(0,56,1080,204,body);
  if(i===0||i===3)for(let k=0;k<26;k++)b+=L(`M0 ${60+k*8} q${200+r()*200} ${r()*6-3} 540 0 t540 0`,sh(body,-.15),1.4,'opacity=".35"');
  if(i===1)for(let k=0;k<45;k++)b+=R(k*24+1,226,22,22,k%2?'#F0E6CE':'#24587A',2)+(k%2?P(`M${k*24+12} 229 l8 8 l-8 8 l-8 -8z`,'#B9402F'):C(k*24+12,237,5,'#F0E6CE'));
  if(i===2)for(let k=0;k<12;k++)b+=C(18+k*95,66,4,'#8b9398')+C(18+k*95,232,4,'#8b9398');
  b+=R(36,74,1008,150,'url(#k)',8);if(i!==1)b+=R(36,74,1008,26,'#000',8,'opacity=".28"');else b+=R(36,74,1008,20,'#000',8,'opacity=".12"');
  b+=R(0,0,1080,54,'url(#t)')+R(0,0,1080,6,sh(top,.4));if(i===3||i===4)for(let k=0;k<16;k++){let x=r()*1080,y=8,p=`M${f(x)} 8`;for(let q=0;q<4;q++){x+=r()*60-24;y+=11;p+=` L${f(x)} ${f(y)}`}b+=L(p,i===3?'#A9A49B':'#C9A24A',1.6,'opacity=".5"')}
  b+=R(0,48,1080,8,i>2?'#C9A24A':d)+`<rect x="36" y="74" width="1008" height="150" rx="8" fill="none" stroke="${i===4?'#C9A24A':i===1?'#C9A24A':d}" stroke-width="6"/>`+(i===1?'':R(0,236,1080,24,i===4?'#0c0d11':d));if(i===4)b+=R(0,234,1080,4,'#C9A24A');return svg(1080,260,b,defs)}
return {A,draw,TEZGAH,counter};
})();

Art.roomWall = (d, i) => ODA.wall(d, i);
Art.roomFloor = (d, i) => ODA.floor(d, i);
Art.roomSign = i => ODA.tabela(i);
Art.roomDoor = d => ODA.door(d, ODA.WALLS[d][0][1]);
Art.roomStreet = (d, n) => SOKAK.sokak(d, n);
Art.roomCounter = i => ESYA.counter(i);
Art.roomItem = (k, i) => ESYA.draw(k, i);

function roomJobs() {
  const J = [];
  const add = (file, fn, args, scale, more) => {
    const m = /viewBox="0 0 ([\d.]+) ([\d.]+)"/.exec(Art[fn].apply(null, args));
    J.push(Object.assign({ file: 'Oda/' + file, fn, args, w: +m[1], h: +m[2], scale, trim: false }, more));
  };
  for (const d in ODA.WALLS) {
    for (let i = 0; i < 4; i++) {
      add(d + '_d' + i, 'roomWall', [d, i], 1, { quantize: true });
      add(d + '_z' + i, 'roomFloor', [d, i], 1, { format: 'jpg', bg: '#3A271A' });
      // Seçim kartlarındaki örnekler
      add(d + '_dk' + i, 'roomWall', [d, i], 0.585, { crop: [60, 840, 400, 374], w: 400, h: 374, format: 'jpg', bg: '#3A271A' });
      add(d + '_zk' + i, 'roomFloor', [d, i], 0.521, { crop: [300, 40, 449, 420], w: 449, h: 420, format: 'jpg', bg: '#3A271A' });
    }
    add(d + '_k', 'roomDoor', [d], 1.15, { quantize: true });
    for (const n of [0, 1]) add(d + '_s' + n, 'roomStreet', [d, n], 1.15, { format: 'jpg', bg: '#8FB9CC' });
  }
  for (const i of [0, 1]) add('tabela' + i, 'roomSign', [i], 1.3, { quantize: true });
  for (let i = 0; i < 5; i++) add('tezgah' + i, 'roomCounter', [i], 1, { quantize: true });
  for (const k in ESYA.A) for (let i = 0; i < 4; i++) add(k + i, 'roomItem', [k, i], 1.3, { quantize: true });
  return J;
}
const baseJobs = Art.jobs;
Art.jobs = catalog => baseJobs(catalog).concat(roomJobs());
})(typeof window !== 'undefined' ? window : globalThis);
