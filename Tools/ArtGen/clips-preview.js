// "Nasıl oynanır" filmlerinin önizlemesi: Core/Clips.cs sahnelerini telefon karesi olarak PNG dizisine çizer.
//   dotnet run --project Tests/CoreTests -c Release -- clips > clips.json
//   node Tools/ArtGen/clips-preview.js clips.json <çıktı klasörü> [film kimliği...] [--fps 20] [--sheet]
// Oyundaki oynatıcı Views/ClipCard.cs'tir; bu araç yalnız kontrol içindir.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const ART = path.join(__dirname, '..', '..', 'Assets', 'Resources', 'Art');
const args = process.argv.slice(2);
const flag = n => { const i = args.indexOf(n); return i < 0 ? null : args.splice(i, n === '--sheet' ? 1 : 2)[1] || true; };
const fps = +(flag('--fps') || 20), sheet = flag('--sheet');
const [json, out, ...ids] = args;
const clips = JSON.parse(fs.readFileSync(json, 'utf8')).filter(c => !ids.length || ids.includes(c.id));
const cache = {};
const uri = p => cache[p] || (cache[p] = (() => {
  for (const e of ['.png', '.jpg']) if (fs.existsSync(path.join(ART, p + e)))
    return `data:image/${e === '.png' ? 'png' : 'jpeg'};base64,` + fs.readFileSync(path.join(ART, p + e)).toString('base64');
  throw new Error(p);
})());

(async () => {
  const b = await chromium.launch();
  const page = await b.newPage({ viewport: { width: 960, height: 960 } });
  for (const c of clips) {
    const srcs = {};
    for (const a of c.actors) for (const s of [a.src, a.alt]) if (s && a.kind < 2) srcs[(a.kind === 1 ? 'Icons/' : '') + s] = uri((a.kind === 1 ? 'Icons/' : '') + s);
    await page.setContent(`<style>*{margin:0;box-sizing:border-box}body{background:#120d0a;font-family:Arial,sans-serif;font-weight:bold}
      #card{width:960px;height:960px;background:#2b1f17;border:6px solid #a5803f;border-radius:44px;position:relative;overflow:hidden}
      #title{position:absolute;top:30px;width:100%;text-align:center;font-size:50px;color:#e2b04a}
      #view{position:absolute;left:34px;top:112px;width:880px;height:560px;border-radius:28px;overflow:hidden}
      #note{position:absolute;top:692px;width:100%;text-align:center;font-size:46px;color:#fff4dc}
      #bar{position:absolute;left:34px;top:772px;height:8px;border-radius:4px;background:#e2b04a}
      #btn{position:absolute;left:230px;top:806px;width:488px;height:112px;border-radius:34px;background:#3fa65e;color:#fff4dc;font-size:46px;text-align:center;line-height:112px}
      </style><div id=card><div id=title></div><div id=view><canvas id=cv width=880 height=560></canvas></div><div id=note></div><div id=bar></div><div id=btn>HADİ BAŞLA</div></div>`);
    await page.evaluate(async ({ c, srcs }) => {
      const imgs = {};
      for (const k in srcs) { const i = new Image(); i.src = srcs[k]; await i.decode(); imgs[k] = i; }
      const x = cv.getContext('2d'), hex = n => '#' + n.toString(16).padStart(6, '0');
      const colored = new Set(['coin', 'star', 'calendar', 'mood0', 'mood1', 'mood2', 'mood3']), tints = {};
      const tint = (n, col) => tints[n + col] || (tints[n + col] = (() => {
        const i = imgs['Icons/' + n], t = document.createElement('canvas'); t.width = i.width; t.height = i.height; const g = t.getContext('2d');
        g.drawImage(i, 0, 0); g.globalCompositeOperation = 'multiply'; g.fillStyle = hex(col); g.fillRect(0, 0, t.width, t.height);
        g.globalCompositeOperation = 'destination-in'; g.drawImage(i, 0, 0); return t; })());
      const at = (k, t, lin) => { if (t <= k[0][0]) return k[0]; for (let i = 1; i < k.length; i++) if (t <= k[i][0]) { const a = k[i - 1], b = k[i], s = b[0] - a[0];
        let u = s <= 1e-4 ? 1 : (t - a[0]) / s; if (!lin) u = u * u * (3 - 2 * u); return a.map((v, j) => v + (b[j] - v) * u); } return k[k.length - 1]; };
      title.textContent = c.title;
      window.draw = t => {
        x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.fillStyle = hex(c.back); x.fillRect(0, 0, 880, 560);
        for (const a of c.actors) {
          const p = at(a.keys, t, a.lin); if (p[5] <= 0.01) continue;
          x.setTransform(1, 0, 0, 1, 440 + p[1], 280 - p[2]); x.rotate(-p[4] * Math.PI / 180); x.scale(p[3], p[3]); x.globalAlpha = p[5];
          const L = -a.w * a.px, T = -a.h * (1 - a.py);
          if (a.kind === 0) { const i = imgs[a.alt && Math.floor(t * a.fps) % 2 ? a.alt : a.src], cw = i.width / a.cells;
            // Unity'deki preserveAspect gibi: oranı koru
            const k = Math.min(a.w / cw, a.h / i.height), w = cw * k, h = i.height * k;
            x.drawImage(i, Math.max(0, a.cell) * cw, 0, cw, i.height, L + (a.w - w) / 2, T + (a.h - h) / 2, w, h); }
          else if (a.kind === 1) { const i = colored.has(a.src) ? imgs['Icons/' + a.src] : tint(a.src, a.color); x.drawImage(i, L, T, a.w, a.h); }
          else if (a.kind === 2) { x.fillStyle = hex(a.color); x.beginPath(); x.roundRect(L, T, a.w, a.h, Math.min(a.r, a.h / 2)); x.fill(); }
          else if (a.kind === 3) { x.fillStyle = hex(a.color); x.beginPath(); x.arc(0, 0, a.w / 2, 0, 7); x.fill(); }
          else if (a.kind === 4) { x.strokeStyle = hex(a.color); x.lineWidth = a.w * .09; x.beginPath(); x.arc(0, 0, a.w * .45, 0, 7); x.stroke(); }
          else { x.fillStyle = hex(a.color); x.font = `bold ${a.size}px Arial`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(a.src, 0, 2); }
        }
        let n = ''; for (const [s, v] of c.notes) if (t >= s) n = v; note.textContent = n; bar.style.width = 880 * t / c.length + 'px';
      };
    }, { c, srcs });
    const dir = path.join(out, c.id); fs.rmSync(dir, { recursive: true, force: true }); fs.mkdirSync(dir, { recursive: true });
    const n = sheet ? 8 : Math.round(c.length * fps);
    for (let i = 0; i < n; i++) {
      await page.evaluate(t => window.draw(t), c.length * (sheet ? i + 0.6 : i) / n);
      await page.screenshot({ path: path.join(dir, String(i).padStart(4, '0') + '.png'), clip: sheet ? { x: 0, y: 90, width: 960, height: 690 } : { x: 0, y: 0, width: 960, height: 960 } });
    }
  }
  await b.close();
})();
