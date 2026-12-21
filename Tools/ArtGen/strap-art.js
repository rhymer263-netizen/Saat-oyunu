// 3D saatin kayış dokuları: tekrar eden (dikişsiz) deri, timsah, devekuşu, kauçuk, kumaş ve hasır desenleri.
// Kabartmalar (dikiş, dolgu, oluk, körük, bilezik baklaları) dokuda değil, Core/WatchShape.Straps.cs'te gerçek
// geometridir; burada yalnızca yüzeyin rengi ve ince dokusu var. caliber-art.js'ten sonra yüklenir.
(function (global) {
  'use strict';
  const Art = global.Art, shade = Art.shade;
  const f2 = v => (+v).toFixed(2);
  const seeded = n => { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; };
  const svg = (w, h, body, defs) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}"><defs>${defs || ''}</defs>${body}</svg>`;

  /** Yarı düzlemle kırpma: p noktasına q'dan daha yakın olan taraf kalır. */
  function clip(poly, p, q) {
    const mx = (p[0] + q[0]) / 2, my = (p[1] + q[1]) / 2, nx = q[0] - p[0], ny = q[1] - p[1];
    const side = v => (v[0] - mx) * nx + (v[1] - my) * ny, out = [];
    for (let i = 0; i < poly.length; i++) {
      const a = poly[i], b = poly[(i + 1) % poly.length], sa = side(a), sb = side(b);
      if (sa <= 0) out.push(a);
      if ((sa < 0 && sb > 0) || (sa > 0 && sb < 0)) { const t = sa / (sa - sb); out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]); }
    }
    return out;
  }
  /** Hücre deseni: noktalar dikeyde sarılır, böylece doku üst üste dikişsiz tekrar eder. */
  function cells(pts, h, reach) {
    const all = [];
    for (const [x, y] of pts) for (const k of [-1, 0, 1]) all.push([x, y + k * h]);
    return all.filter(p => p[1] > -reach && p[1] < h + reach).map(p => {
      let poly = [[p[0] - reach, p[1] - reach], [p[0] + reach, p[1] - reach], [p[0] + reach, p[1] + reach], [p[0] - reach, p[1] + reach]];
      for (const q of all) if (q !== p && Math.abs(q[0] - p[0]) < 2 * reach && Math.abs(q[1] - p[1]) < 2 * reach) poly = clip(poly, p, q);
      return { p, poly };
    });
  }
  /** Köşeleri yumuşatılmış, içe çekilmiş hücre. */
  function blob(c, inset, dx, dy) {
    const v = c.poly.map(q => { const l = Math.hypot(q[0] - c.p[0], q[1] - c.p[1]) || 1, k = Math.max(0.1, 1 - inset / l); return [c.p[0] + (q[0] - c.p[0]) * k + (dx || 0), c.p[1] + (q[1] - c.p[1]) * k + (dy || 0)]; });
    if (v.length < 3) return '';
    const mid = i => { const a = v[i % v.length], b = v[(i + 1) % v.length]; return [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; };
    let d = 'M' + mid(0).map(f2).join(' ');
    for (let i = 1; i <= v.length; i++) d += 'Q' + v[i % v.length].map(f2).join(' ') + ' ' + mid(i).map(f2).join(' ');
    return d + 'Z';
  }
  function grid(w, h, cols, rows, jitter, r) {
    const pts = [];
    for (let y = 0; y < rows; y++) for (let x = -1; x <= cols; x++)
      pts.push([(x + 0.5 + (y % 2 ? 0.25 : -0.25) + (r() - 0.5) * jitter) * w / cols, (y + 0.5 + (r() - 0.5) * jitter) * h / rows]);
    return pts;
  }

  /** Dana derisi: ince gözenekli, yer yer hafif koyulaşan yüzey. */
  function calf(c, w, h) {
    const r = seeded(733);
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.2)}"/>`;
    for (const cell of cells(grid(w, h, 44, 42, 0.95, r), h, 5)) {
      const k = (r() - 0.5) * 0.09;
      s += `<path d="${blob(cell, 0.17)}" fill="${shade(c, 0.05 + k)}"/><path d="${blob(cell, 0.62, -0.13, -0.16)}" fill="${shade(c, 0.13 + k)}"/>`;
    }
    return svg(w, h, s);
  }
  /** Eskitilmiş düz deri (pilot, arazi ve antika saatler): uzun ince çizgiler ve açılmış lekeler. */
  function pullup(c, w, h) {
    const r = seeded(97);
    let s = `<rect width="${w}" height="${h}" fill="${c}"/>`;
    const put = f => { for (const k of [-h, 0, h]) s += f(k); };
    for (let i = 0; i < 26; i++) { const x = r() * w, y = r() * h, a = 7 + r() * 16, b = 5 + r() * 12, l = r() < 0.5; put(k => `<ellipse cx="${f2(x)}" cy="${f2(y + k)}" rx="${f2(a)}" ry="${f2(b)}" fill="${shade(c, l ? 0.22 : -0.28)}" opacity="0.16" filter="url(#b)"/>`); }
    for (let i = 0; i < 900; i++) { const x = r() * w, y = r() * h, l = r() < 0.4; s += `<circle cx="${f2(x)}" cy="${f2(y)}" r="${f2(0.16 + r() * 0.2)}" fill="${shade(c, l ? 0.25 : -0.4)}" opacity="0.5"/>`; }
    for (let i = 0; i < 46; i++) { const x = r() * w, y = r() * h, a = (r() - 0.5) * 18, b = (r() - 0.5) * 10, l = r() < 0.6; put(k => `<path d="M${f2(x)} ${f2(y + k)} q${f2(a / 2)} ${f2(b)} ${f2(a)} ${f2(b * 0.6)}" stroke="${shade(c, l ? 0.35 : -0.35)}" stroke-width="${f2(0.2 + r() * 0.3)}" fill="none" opacity="0.4"/>`); }
    return svg(w, h, s, '<filter id="b" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="3"/></filter>');
  }
  /** Timsah: ortada iri kare pullar, kenarlarda küçük yuvarlak pullar. */
  function alligator(c, w, h) {
    const r = seeded(411), pts = [], rows = 5;
    for (let i = 0; i < rows; i++) {
      const y = (i + 0.5) * h / rows;
      for (const x of [0.385, 0.615]) pts.push([w * (x + (r() - 0.5) * 0.03), y + (r() - 0.5) * 2.4 + (x > 0.5 ? 3 : 0)]);
      for (const x of [0.2, 0.8]) for (const k of [-0.25, 0.25]) pts.push([w * (x + (r() - 0.5) * 0.03), y + k * h / rows + (r() - 0.5) * 2]);
    }
    for (let i = 0; i < rows * 3; i++) for (const x of [-0.04, 0.045, 0.115, 0.885, 0.955, 1.04]) pts.push([w * (x + (r() - 0.5) * 0.02), (i + 0.5 + (r() - 0.5) * 0.5) * h / rows / 3]);
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.52)}"/>`;
    for (const cell of cells(pts, h, 26)) {
      const k = (r() - 0.5) * 0.08;
      s += `<path d="${blob(cell, 0.9)}" fill="${shade(c, -0.22 + k)}"/><path d="${blob(cell, 1.7, -0.25, -0.35)}" fill="${shade(c, 0.02 + k)}"/><path d="${blob(cell, 3.6, -0.6, -0.9)}" fill="${shade(c, 0.12 + k)}" opacity="0.7"/>`;
    }
    for (let i = 0; i < 90; i++) { const x = w * (0.28 + r() * 0.44), y = r() * h; s += `<path d="M${f2(x)} ${f2(y)} l${f2((r() - 0.5) * 6)} ${f2((r() - 0.5) * 3)}" stroke="${shade(c, -0.4)}" stroke-width="0.3" opacity="0.45"/>`; }
    return svg(w, h, s);
  }
  /** Devekuşu: ince gözenek üstünde kabarık tüy kökleri. */
  function ostrich(c, w, h) {
    const r = seeded(59);
    let s = calf(c, w, h).replace(/^<svg[^>]*><defs><\/defs>/, '').replace('</svg>', '');
    for (const [x, y] of grid(w, h, 9, 9, 0.55, r)) for (const k of [-h, 0, h]) {
      const q = 1.7 + (x * 7 % 1) * 0.7;
      s += `<circle cx="${f2(x + 0.5)}" cy="${f2(y + k + 0.7)}" r="${f2(q + 0.7)}" fill="${shade(c, -0.4)}" opacity="0.55"/><circle cx="${f2(x)}" cy="${f2(y + k)}" r="${f2(q)}" fill="${shade(c, 0.12)}"/><circle cx="${f2(x - 0.4)}" cy="${f2(y + k - 0.5)}" r="${f2(q * 0.45)}" fill="${shade(c, 0.45)}"/><circle cx="${f2(x + 0.3)}" cy="${f2(y + k + 0.3)}" r="0.35" fill="${shade(c, -0.55)}"/>`;
    }
    return svg(w, h, s);
  }
  /** Mat kauçuk: çok ince kum dokusu. */
  function rubber(c, w, h) {
    const r = seeded(7);
    let s = `<rect width="${w}" height="${h}" fill="${c}"/>`;
    for (let i = 0; i < 3800; i++) s += `<circle cx="${f2(r() * w)}" cy="${f2(r() * h)}" r="0.28" fill="${shade(c, r() < 0.5 ? 0.16 : -0.22)}" opacity="0.5"/>`;
    return svg(w, h, s);
  }
  /** Damalı kabartmalı kauçuk. */
  function checker(c, w, h) {
    const n = 7, a = w / n, m = Math.round(h / a), b = h / m;
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.5)}"/>`;
    for (let y = 0; y < m; y++) for (let x = 0; x < n; x++)
      s += `<rect x="${f2(x * a + 0.8)}" y="${f2(y * b + 0.8)}" width="${f2(a - 1.6)}" height="${f2(b - 1.6)}" rx="2" fill="${shade(c, 0.02)}"/><path d="M${f2(x * a + 2)} ${f2(y * b + 1.5)} h${f2(a - 4)}" stroke="${shade(c, 0.4)}" stroke-width="0.8" opacity="0.7"/>`;
    return svg(w, h, s);
  }
  /** NATO kumaşı: balıksırtı dokuma ve iki şerit. */
  function nato(c, w, h) {
    const n = 40, m = 20, a = w / n, b = h / m;
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.42)}"/>`;
    for (let x = 0; x < n; x++) for (let y = -1; y <= m; y++) {
      const u = (x + 0.5) / n, stripe = (u > 0.24 && u < 0.36) || (u > 0.64 && u < 0.76), up = x % 2;
      const col = shade(c, (stripe ? 0.5 : 0.04) + ((x * 3 + y * 5) % 4) * 0.02);
      s += `<path d="M${f2(x * a + 0.15)} ${f2(y * b + (up ? 1.1 : 0))} l${f2(a - 0.3)} ${f2(up ? -1.1 : 1.1)} v${f2(b * 0.74)} l${f2(-a + 0.3)} ${f2(up ? 1.1 : -1.1)} Z" fill="${col}"/>`;
    }
    return svg(w, h, s);
  }
  /** Milano hasırı: iç içe geçen ince tel halkalar. */
  function milanese(c, w, h) {
    const n = 26, m = 30, a = w / n, b = h / m;
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.62)}"/>`;
    for (let y = -1; y <= m; y++) for (let x = -1; x <= n; x++) {
      const ox = (x + (y & 1 ? 0.5 : 0)) * a, oy = y * b;
      s += `<path d="M${f2(ox + 0.4)} ${f2(oy + b * 1.15)} Q${f2(ox + a * 0.5)} ${f2(oy - b * 0.55)} ${f2(ox + a - 0.4)} ${f2(oy + b * 1.15)}" fill="none" stroke="${shade(c, -0.1)}" stroke-width="1.5" stroke-linecap="round"/><path d="M${f2(ox + a * 0.3)} ${f2(oy + b * 0.35)} Q${f2(ox + a * 0.5)} ${f2(oy - b * 0.1)} ${f2(ox + a * 0.7)} ${f2(oy + b * 0.35)}" fill="none" stroke="${shade(c, 0.6)}" stroke-width="0.7" stroke-linecap="round"/>`;
    }
    return svg(w, h, s);
  }

  /** Fırçalı metal (bütün bilezikler paylaşır, rengi malzemeden gelir): boyuna ince çizgiler. */
  Art.brushed = function () {
    const r = seeded(1301);
    let s = '<rect width="100" height="100" fill="#ECECEC"/>';
    for (let i = 0; i < 1100; i++) {
      const x = r() * 100, y = r() * 100, l = 25 + r() * 75, c = r() < 0.5 ? '#FFFFFF' : '#C2C2C2', o = f2(0.2 + r() * 0.4), q = f2(0.1 + r() * 0.16);
      for (const k of [-100, 0]) s += `<path d="M${f2(x)} ${f2(y + k)} v${f2(l)}" stroke="${c}" stroke-width="${q}" opacity="${o}"/>`;
    }
    return svg(100, 100, s);
  };

  Art.strap3d = function (m, kind, w, h) {
    const c = m.style.strapColor, f = ',' + (m.style.features || '') + ',', has = k => f.includes(',' + k + ',');
    if (kind === 'nato') return nato(c, w, h);
    if (kind === 'mesh') return milanese(c, w, h);
    if (kind === 'rubber') return has('checkerstrap') ? checker(c, w, h) : rubber(c, w, h);
    if (has('checkerstrap')) return checker(c, w, h);
    if (has('spotted')) return ostrich(c, w, h);
    if (['field', 'pilot', 'cream', 'cathedral'].some(has)) return pullup(c, w, h);
    if (m.tier >= 3 && !has('chrono')) return alligator(c, w, h);
    return calf(c, w, h);
  };

  const baseJobs = Art.jobs;
  Art.jobs = function (catalog) {
    const J = baseJobs(catalog).filter(j => !(j.file.startsWith('Watch3D/') && j.file.endsWith('_strap')));
    for (const m of catalog) {
      const t = Art.watchInfo(m).strap, w = t.x1 - t.x0, h = t.y1 - t.y0;
      if (t.kind === 'bracelet') continue; // baklalar gerçek geometri, dokusu ortak
      J.push({ file: 'Watch3D/' + m.id + '_strap', fn: 'strap3d', args: [m, t.kind, w, h], w, h, scale: 5, trim: false, format: 'jpg', bg: shade(m.style.strapColor, -0.4), tex3d: true, wrap: true });
    }
    J.push({ file: 'Watch3D/metal_brushed', fn: 'brushed', args: [], w: 100, h: 100, scale: 2.56, trim: false, format: 'jpg', bg: '#ECECEC', tex3d: true, wrap: true });
    return J;
  };
})(typeof window !== 'undefined' ? window : globalThis);
