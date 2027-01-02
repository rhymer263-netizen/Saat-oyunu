// Ultra lüks saat gösterisinin önizlemesi (Unity olmadan): hareketler Core/WatchShow'dan, çizim three.js ile.
//   node preview3d/show.js t5_yakup_opera --at 0,1,3,8 --out kareler.png [--cols 4] [--cell 360] [--yaw 0] [--pitch 0] [--dist 6] [--piece 1]
//   --bare 1: arka plansız, saydam tek kare (ScreenPreview bu resmi pencerenin içine koyar)
//   node preview3d/show.js t5_yakup_opera --video opera.mp4 [--from 0] [--to 12] [--fps 30] [--cell 720]   (sesiyle; ffmpeg gerekir)
const http = require('http'), fs = require('fs'), path = require('path'), os = require('os');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');
const REPO = path.resolve(__dirname, '../../..'), ART = path.join(REPO, 'Assets/Resources/Art'), THREE = path.join(__dirname, '../node_modules/three/build');
const args = process.argv.slice(2);
const opt = (n, d) => { const i = args.indexOf('--' + n); if (i < 0) return d; const v = args[i + 1]; args.splice(i, 2); return v; };
const video = opt('video', ''), out = opt('out', 'gosteri.png'), cols = +opt('cols', '4'), cell = +opt('cell', video ? '720' : '360'), piece = opt('piece', '0'), bare = opt('bare', '') === '1';
const view = { yaw: +opt('yaw', '0'), pitch: +opt('pitch', '0'), dist: +opt('dist', '0') };
const fps = +opt('fps', '30'), from = +opt('from', '0'), to = +opt('to', '0'), at = opt('at', '0');
const workers = +opt('workers', '3');
const shape = (id, poses) => JSON.parse(execFileSync('dotnet', ['run', '--project', path.join(REPO, 'Tests/CoreTests'), '-c', 'Release', ...(process.env.NO_BUILD ? ['--no-build'] : []), '--', 'shape3d', id, '--poses', poses.map(t => t.toFixed(4)).join(','), '--piece', piece], { maxBuffer: 1 << 30, encoding: 'utf8' }))[0];
const srv = http.createServer((req, res) => {
  const u = decodeURIComponent(req.url.split('?')[0]);
  const f = u === '/' ? path.join(__dirname, 'index.html') : u.endsWith('.js') ? path.join(THREE, path.basename(u)) : u.startsWith('/art/') ? path.join(ART, u.slice(5)) : '';
  if (!f || !f.startsWith(__dirname) && !f.startsWith(THREE) && !f.startsWith(ART) || !fs.existsSync(f)) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'content-type': { '.js': 'text/javascript', '.html': 'text/html', '.png': 'image/png' }[path.extname(f)] || 'image/jpeg' });
  fs.createReadStream(f).pipe(res);
});
srv.listen(0, async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const open = async s => {
    const page = await browser.newPage();
    page.on('pageerror', e => console.log('[sayfa hatası]', e.message));
    page.on('console', m => { if (m.type() === 'error') console.log('[sayfa]', m.text()); });
    await page.goto(`http://localhost:${srv.address().port}/`);
    await page.waitForFunction(() => window.ready === true);
    await page.evaluate(([a, b, c]) => window.stage(a, b, c), [s, cell, view]);
    return page;
  };
  try {
    if (video) {
      const id = args[0], head = shape(id, [0]), end = to > 0 ? to : head.length, n = Math.round((end - from) * fps);
      const s = shape(id, Array.from({ length: n }, (_, i) => from + i / fps));
      const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'gosteri-'));
      let next = 0;
      await Promise.all(Array.from({ length: workers }, async () => {
        const page = await open(s);
        for (let i = next++; i < n; i = next++) fs.writeFileSync(path.join(dir, String(i).padStart(5, '0') + '.jpg'), Buffer.from((await page.evaluate(k => window.frame(k, true), i)).split(',')[1], 'base64'));
        await page.close();
      }));
      execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(fps), '-i', path.join(dir, '%05d.jpg'), '-ss', String(from), '-t', String(n / fps), '-i', path.join(REPO, 'Assets/Resources', s.sound + '.ogg'), '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2', '-c:v', 'libx264', '-crf', '20', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', video]);
      fs.rmSync(dir, { recursive: true });
      console.log('yazıldı:', video, n, 'kare');
    } else {
      const times = at.split(',').map(Number), shots = [];
      for (const id of args) {
        const page = await open(shape(id, times));
        for (let i = 0; i < times.length; i++) shots.push(await page.evaluate(k => window.frame(k[0], false, k[1]), [i, bare]));
        await page.close();
      }
      const page = await browser.newPage(), h = bare ? cell : Math.round(cell * 1.12);
      const png = await page.evaluate(async ([shots, cols, w, h]) => {
        const c = document.createElement('canvas'); c.width = w * Math.min(cols, shots.length); c.height = h * Math.ceil(shots.length / cols);
        const x = c.getContext('2d');
        for (let i = 0; i < shots.length; i++) { const im = new Image(); im.src = shots[i]; await im.decode(); x.drawImage(im, i % cols * w, Math.floor(i / cols) * h); }
        return c.toDataURL('image/png');
      }, [shots, cols, cell, h]);
      fs.writeFileSync(out, Buffer.from(png.split(',')[1], 'base64'));
      console.log('yazıldı:', out);
    }
  } finally { await browser.close(); srv.close(); }
});
