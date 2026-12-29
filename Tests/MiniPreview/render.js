'use strict';
/**
 * Mini oyunların gerçek C# çizim listesini Chromium'da çizer (Unity gerekmez).
 *   node Tests/MiniPreview/render.js çıktı.png oyun:yükseklik:1,3,5[:seçenekler] ...
 * Örnek: node Tests/MiniPreview/render.js /tmp/tamir.png "repair:1771:1,4,8:--seed 3 --model t4_roler_gunluk"
 * Kareler yan yana konur; --ham ile pencere çerçevesi çizilmez.
 */
const { execFileSync } = require('child_process'), fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const ROOT = path.resolve(__dirname, '../..'), ART = path.join(ROOT, 'Assets/Resources/Art');
const bin = path.join(ROOT, 'Tests/CoreTests/bin/Release'), dll = fs.readdirSync(bin).map(d => path.join(bin, d, 'CoreTests.dll')).find(f => fs.existsSync(f));

const imageOf = n => { const f = path.join(ART, n), jpg = fs.existsSync(f + '.jpg'); return 'data:image/' + (jpg ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f + (jpg ? '.jpg' : '.png')).toString('base64'); };

const args = process.argv.slice(2), raw = args.includes('--ham'), out = args[0], jobs = args.slice(1).filter(a => a !== '--ham');
const TITLES = { clean: 'Temizlik', polish: 'Pasta-Polisaj', repair: 'Tamir', battery: 'Pil Değişimi', circuit: 'Devre Tamiri', spring: 'Zemberek Tamiri', assemble: 'Saatini Topla', takeapart: 'Parçalarına Ayır', shop: 'Dükkân Temizliği', chase: '', design: 'Yeni Saat Tasarla', machine: 'SÖKMATİK 3000', cast: 'Çan Dökümü', dial: 'Kulenin Kadranı', crane: 'Kuleyi Diz', gears: 'Kulenin Makinesi', towerdesign: 'Kule Tasarımı' };

const page_ = `<!doctype html><meta charset=utf-8><style>body{margin:0;background:#222;display:flex;gap:16px;padding:16px;width:max-content;align-items:flex-start}canvas{display:block}</style><script>
const VS='attribute vec2 p;attribute vec2 u;attribute vec4 c;uniform vec2 s;varying vec2 q;varying vec4 k;void main(){q=u;k=c;gl_Position=vec4(p.x/s.x*2.,-p.y/s.y*2.,0.,1.);}';
const FS='precision mediump float;uniform sampler2D t;varying vec2 q;varying vec4 k;void main(){gl_FragColor=texture2D(t,q)*k;}';
async function draw(data, f, W, H, S, images) {
  const cv=document.createElement('canvas');cv.width=W*S;cv.height=H*S;const g=cv.getContext('webgl',{premultipliedAlpha:false,preserveDrawingBuffer:true,antialias:false,alpha:false});
  const sh=(t,s)=>{const o=g.createShader(t);g.shaderSource(o,s);g.compileShader(o);if(!g.getShaderParameter(o,g.COMPILE_STATUS))throw g.getShaderInfoLog(o);return o};
  const pr=g.createProgram();g.attachShader(pr,sh(g.VERTEX_SHADER,VS));g.attachShader(pr,sh(g.FRAGMENT_SHADER,FS));g.linkProgram(pr);g.useProgram(pr);
  g.viewport(0,0,W*S,H*S);g.clearColor(.2,.14,.1,1);g.clear(g.COLOR_BUFFER_BIT);g.enable(g.BLEND);g.blendFunc(g.SRC_ALPHA,g.ONE_MINUS_SRC_ALPHA);g.uniform2f(g.getUniformLocation(pr,'s'),W,H);
  g.getExtension('OES_element_index_uint');const tex={};
  const load=(k,im,mip)=>{const t=g.createTexture();g.bindTexture(g.TEXTURE_2D,t);g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL,false);g.texImage2D(g.TEXTURE_2D,0,g.RGBA,g.RGBA,g.UNSIGNED_BYTE,im);for(const a of [g.TEXTURE_WRAP_S,g.TEXTURE_WRAP_T])g.texParameteri(g.TEXTURE_2D,a,g.CLAMP_TO_EDGE);g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MIN_FILTER,g.LINEAR);g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MAG_FILTER,g.LINEAR);if(k)tex[k]=t;return t};
  const white=document.createElement('canvas');white.width=white.height=1;const wx=white.getContext('2d');wx.fillStyle='#fff';wx.fillRect(0,0,1,1);load('~',white);
  for(const it of f.items)if(it.art&&!tex[it.art])load(it.art,images[it.art]);
  const vb=g.createBuffer(),ib=g.createBuffer(),mesh=(t,vf,ix)=>{const n=vf.length/8,a=new Float32Array(vf);g.bindTexture(g.TEXTURE_2D,t);g.bindBuffer(g.ARRAY_BUFFER,vb);g.bufferData(g.ARRAY_BUFFER,a,g.STREAM_DRAW);g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,ib);g.bufferData(g.ELEMENT_ARRAY_BUFFER,new Uint32Array(ix),g.STREAM_DRAW);
    [['p',2,0],['u',2,8],['c',4,16]].forEach(([m,c,o])=>{const l=g.getAttribLocation(pr,m);g.enableVertexAttribArray(l);g.vertexAttribPointer(l,c,g.FLOAT,false,32,o)});g.drawElements(g.TRIANGLES,ix.length,g.UNSIGNED_INT,0)};
  for(const it of f.items){
    if(it.text!=null){const c=document.createElement('canvas'),x=c.getContext('2d'),q=2;let size=it.size;const font=()=>'700 '+size*q+'px "Liberation Sans",Arial,sans-serif';x.font=font();let w=x.measureText(it.text).width/q;if(it.max&&w>it.max){size=Math.floor(size*it.max/w);x.font=font();w=x.measureText(it.text).width/q}
      const pw=Math.ceil(w+12),ph=Math.ceil(size*1.6);c.width=pw*q;c.height=ph*q;x.font=font();x.textBaseline='middle';x.textAlign='left';const al=(it.c&255)/255,col='rgba('+(it.c>>>24)+','+(it.c>>>16&255)+','+(it.c>>>8&255)+',';if(it.shadow){x.fillStyle='rgba(0,0,0,'+.55*al+')';x.fillText(it.text,6*q,(ph/2+Math.max(2,size*.06))*q)}x.fillStyle=col+al+')';x.fillText(it.text,6*q,ph/2*q);
      const t=load(null,c),co=Math.cos(it.rot)*it.scale,si=Math.sin(it.rot)*it.scale,x0=it.align<0?-6:it.align>0?6-pw:-pw/2,v=[];for(const [a,b,u,w2] of [[x0,-ph/2,0,0],[x0+pw,-ph/2,1,0],[x0+pw,ph/2,1,1],[x0,ph/2,0,1]])v.push(it.x+a*co-b*si,it.y+a*si+b*co,u,w2,1,1,1,1);mesh(t,v,[0,1,2,0,2,3]);continue}
    const v=[];for(let i=0;i<it.v.length;i+=5){const c=it.v[i+4];v.push(it.v[i],it.v[i+1],it.v[i+2],it.v[i+3],(c>>>24)/255,(c>>>16&255)/255,(c>>>8&255)/255,(c&255)/255)}mesh(tex[it.art||'~'],v,it.i)}
  return cv}
/** Pencerenin yaklaşık görünüşü (başlık, süre, durum satırı). */
function frame(f,title,inner,H,S){const c=document.createElement('canvas');c.width=1080*S;c.height=H*S;const g=c.getContext('2d');g.scale(S,S);g.fillStyle='#120D0A';g.fillRect(0,0,1080,H);const box=(x,y,w,h,r,k)=>{g.fillStyle=k;g.beginPath();g.roundRect(x,y,Math.max(0,w),h,r);g.fill()},txt=(s,x,y,z,k,w)=>{g.font=(w||700)+' '+z+'px "Liberation Sans",Arial';g.textAlign='center';g.textBaseline='middle';g.fillStyle=k;g.fillText(s,x,y,960)};
  box(24,90,1032,H-180,44,'#C9A24A');box(30,96,1020,H-192,38,'#33241A');txt(title,540,158,54,'#E8B830');txt(f.hint,540,226,27,'#E9DFC8',400);const l=1-f.time/f.limit;box(116,276,880,28,14,'#120C08');box(116,276,880*l,28,14,'#E8B830');box(90,H-268,900,22,11,'#120C08');box(90,H-268,900*f.progress,22,11,'#3FA563');txt(f.status,540,H-218,31,'#F3E6C4');box(380,H-192,320,80,26,'#5A4636');txt('Vazgeç',540,H-152,32,'#FFF');g.drawImage(inner,30,346,1020,H-632);return c}
async function show(d,title,images,raw,full){for(const f of d.frames){const W=full?1080:1020,S=.5,c=await draw(d,f,W,d.height,S,images);document.body.append(raw||full?c:frame(f,title,c,d.height+632,S))}}
</script><body></body>`;

(async () => {
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 1200, height: 900 } });
  p.on('pageerror', e => console.log('HATA', e.message));
  await p.setContent(page_);
  for (const j of jobs) {
    const [game, height, at, extra] = j.split(':'), d = JSON.parse(execFileSync('dotnet', [dll, 'mini', game, height, '--at', at || '1', ...(extra ? extra.trim().split(/\s+/) : [])], { maxBuffer: 1 << 28 }).toString());
    const need = [...new Set(d.frames.flatMap(f => f.items.map(i => i.art).filter(Boolean)))], uris = Object.fromEntries(need.map(n => [n, imageOf(n)]));
    await p.evaluate(async ([d, t, u, raw, full]) => { const im = {}; await Promise.all(Object.entries(u).map(([k, s]) => new Promise(r => { const i = new Image(); i.onload = r; i.src = s; im[k] = i; }))); await show(d, t, im, raw, full); }, [d, TITLES[game], uris, raw, game === 'chase']);
  }
  const box = await p.evaluate(() => [document.documentElement.scrollWidth, document.documentElement.scrollHeight]);
  await p.setViewportSize({ width: Math.min(9000, box[0]), height: box[1] }); await p.screenshot({ path: out }); await b.close();
})();
