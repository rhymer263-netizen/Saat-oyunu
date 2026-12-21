// 3D saat önizlemesi (Unity olmadan): Core/WatchShape'in kurduğu şekli three.js ile, 3D inceleme penceresindeki
// ışıklarla çizer ve tek bir PNG'ye dizer. Geliştirici aracıdır; oyuna dahil değildir.
//   cd Tools/ArtGen && npm install
//   node preview3d/run.js [modelId ...] [--defects 15] [--out onizleme.png] [--cols 4] [--cell 300]
// Model verilmezse bütün saatler çizilir (12'li sayfalar: onizleme-0.png, onizleme-1.png, ...).
const http = require('http'), fs = require('fs'), path = require('path'), os = require('os');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');

const REPO = path.resolve(__dirname, '../../..');
const ART = path.join(REPO, 'Assets/Resources/Art');
const THREE = path.join(__dirname, '../node_modules/three/build');

const args = process.argv.slice(2);
const opt = (name, def) => { const i = args.indexOf(name); if (i < 0) return def; const v = args[i + 1]; args.splice(i, 2); return v; };
const defects = +opt('--defects', '0');
const out = opt('--out', 'onizleme.png');
const cols = +opt('--cols', '4');
const cell = +opt('--cell', '300');
const views = JSON.parse(opt('--views', '[{"yaw":0,"pitch":0,"dist":7.2},{"yaw":-35,"pitch":28,"dist":7.6}]'));

function shapes(ids) {
  const a = ['run', '--project', path.join(REPO, 'Tests/CoreTests'), '-c', 'Release', ...(process.env.NO_BUILD ? ['--no-build'] : []), '--', 'shape3d', ...ids, '--defects', String(defects)];
  return JSON.parse(execFileSync('dotnet', a, { maxBuffer: 1 << 30, encoding: 'utf8' }));
}

const srv = http.createServer((req, res) => {
  const u = decodeURIComponent(req.url.split('?')[0]);
  let f;
  if (u === '/' || u === '/index.html') f = path.join(__dirname, 'index.html');
  else if (u.endsWith('.js')) f = path.join(THREE, path.basename(u));
  else if (u.startsWith('/art/')) f = path.join(ART, u.slice(5));
  if (!f || !f.startsWith(__dirname) && !f.startsWith(THREE) && !f.startsWith(ART) || !fs.existsSync(f)) { res.writeHead(404); res.end(); return; }
  const ext = path.extname(f);
  const type = { '.js': 'text/javascript', '.html': 'text/html', '.png': 'image/png' }[ext] || 'image/jpeg';
  res.writeHead(200, { 'content-type': type });
  fs.createReadStream(f).pipe(res);
});

srv.listen(0, async () => {
  let ids = args;
  if (ids.length === 0) ids = JSON.parse(fs.readFileSync(path.join(__dirname, '../catalog.json'), 'utf8')).map(m => m.id);
  const pages = [];
  for (let i = 0; i < ids.length; i += 12) pages.push(ids.slice(i, i + 12));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  try {
    for (let p = 0; p < pages.length; p++) {
      const page = await browser.newPage();
      page.on('pageerror', e => console.log('[sayfa hatası]', e.message));
      await page.goto(`http://localhost:${srv.address().port}/`);
      await page.waitForFunction(() => window.ready === true);
      const data = await page.evaluate(o => window.render(o), { shapes: shapes(pages[p]), views, cell, cols });
      const file = pages.length > 1 ? out.replace(/\.png$/, `-${p}.png`) : out;
      fs.writeFileSync(file, Buffer.from(data.split(',')[1], 'base64'));
      console.log('yazıldı:', file);
      await page.close();
    }
  } finally {
    await browser.close();
    srv.close();
  }
});
