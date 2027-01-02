// 3D saatin kayış dokuları: tekrar eden (dikişsiz) deri, timsah, devekuşu, kauçuk, kumaş ve hasır desenleri.
// Kabartmalar (dikiş, dolgu, oluk, körük, bilezik baklaları) dokuda değil, Core/WatchShape.Straps.cs'te gerçek
// geometridir; burada yalnızca yüzeyin rengi ve ince dokusu var. caliber-art.js'ten sonra yüklenir.
(function (global) {
  'use strict';
  const Art = global.Art, shade = Art.shade, lum = Art.lum;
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
  function calf(c, w, h, cols, rows) {
    const r = seeded(733);
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.2)}"/>`;
    for (const cell of cells(grid(w, h, cols || 44, rows || 42, 0.95, r), h, cols ? 11 : 5)) {
      const k = (r() - 0.5) * 0.09;
      s += `<path d="${blob(cell, cols ? 0.3 : 0.17)}" fill="${shade(c, 0.05 + k)}"/><path d="${blob(cell, 0.62, -0.13, -0.16)}" fill="${shade(c, 0.13 + k)}"/>`;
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
  function nato(c, w, h, cols, rows) {
    const n = cols || 40, m = rows || 20, a = w / n, b = h / m;
    let s = `<rect width="${w}" height="${h}" fill="${shade(c, -0.42)}"/>`;
    for (let x = 0; x < n; x++) for (let y = -1; y <= m; y++) {
      const u = (x + 0.5) / n, stripe = (u > 0.24 && u < 0.36) || (u > 0.64 && u < 0.76), up = x % 2;
      const col = shade(c, (stripe ? 0.5 : 0.04) + ((x * 3 + y * 5) % 4) * 0.02);
      s += `<path d="M${f2(x * a + 0.15)} ${f2(y * b + (up ? 1.1 : 0))} l${f2(a - 0.3)} ${f2(up ? -1.1 : 1.1)} v${f2(b * 0.74)} l${f2(-a + 0.3)} ${f2(up ? 1.1 : -1.1)} Z" fill="${col}"/>`;
    }
    return svg(w, h, s);
  }
  /** Milano hasırı: iç içe geçen ince tel halkalar. */
  function milanese(c, w, h, cols, rows) {
    const n = cols || 26, m = rows || 30, a = w / n, b = h / m;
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

  // ------------------------------------------------------------------
  //  2D görünüş (vitrin, tezgâh, telefon, atölye): 3D'deki kayışın önden çizimi. Saat ekranda küçük durduğu için
  //  desenler daha iri ve sakindir. Bakla düzeni Core/WatchShape.Straps.cs'teki StyleOf ile aynı olmalı.
  // ------------------------------------------------------------------

  function braceletStyle(m, has) {
    if (has('jubilee')) return 'jubilee';
    if (has('president')) return 'president';
    if (has('halfmoon')) return 'halfmoon';
    if (has('integrated') || has('octagon')) return 'integrated';
    if (has('screws')) return 'screwed';
    if (has('vintage')) return 'fine';
    if (m.id === 't4_kartal_panter' || m.id === 't0_kadin') return 'brick';
    if (['Psi', 'Shortines', 'Versene'].includes(m.brand)) return 'five';
    if (['Tagg', 'Dizel'].includes(m.brand)) return 'ladder';
    return 'oyster';
  }

  function bracelet2d(m, has, x0, x1, y0, y1, top) {
    const c = m.style.caseColor, style = braceletStyle(m, has), w = x1 - x0;
    const pitch = { president: 25, fine: 18, brick: 20, integrated: 34 }[style] || 30;
    let s = `<rect x="${x0 + 1}" y="${y0}" width="${w - 2}" height="${y1 - y0}" fill="${shade(c, -0.72)}"/>`;
    // a, b: genişliğin oranı; y, h: baklanın yeri
    const piece = (shine, a, b, y, h, rx) => {
      const x = x0 + a * w + 0.7, ww = (b - a) * w - 1.4;
      s += `<rect x="${f2(x)}" y="${f2(y)}" width="${f2(ww)}" height="${f2(h)}" rx="${rx || 3}" fill="url(#${shine ? 's2shine' : 's2brush'})"/>`;
      if (!shine) s += `<rect x="${f2(x)}" y="${f2(y)}" width="${f2(ww)}" height="${f2(h)}" rx="${rx || 3}" fill="url(#s2lines)"/>`;
      s += `<path d="M${f2(x + 2)} ${f2(y + 1)} h${f2(ww - 4)}" stroke="${shade(c, 0.75)}" stroke-width="1.4" opacity="0.8"/><path d="M${f2(x + 2)} ${f2(y + h - 0.8)} h${f2(ww - 4)}" stroke="${shade(c, -0.55)}" stroke-width="1.4" opacity="0.6"/>`;
    };
    const n = Math.ceil((y1 - y0) / pitch) + 1;
    for (let i = 0; i < n; i++) {
      // Sıralar kasadan dışa doğru dizilir
      const y = top ? y1 - (i + 1) * pitch : y0 + i * pitch, h = pitch - 2;
      if (style === 'jubilee') {
        piece(0, 0, 0.26, y, h); piece(0, 0.74, 1, y, h);
        for (let k = 0; k < 2; k++) for (let j = 0; j < 3; j++) piece(1, 0.26 + j * 0.16, 0.42 + j * 0.16, y + k * pitch / 2, pitch / 2 - 1.6, 5);
      } else if (style === 'president') { piece(1, 0, 0.31, y, h, 9); piece(1, 0.31, 0.69, y, h, 9); piece(1, 0.69, 1, y, h, 9);
      } else if (style === 'halfmoon') { piece(0, 0, 1, y, h - 5, 4); piece(1, 0.06, 0.94, y + h - 4.5, 4.5, 2);
      } else if (style === 'five') { piece(0, 0, 0.23, y, h); piece(1, 0.23, 0.33, y, h, 4); piece(0, 0.33, 0.67, y, h); piece(1, 0.67, 0.77, y, h, 4); piece(0, 0.77, 1, y, h);
      } else if (style === 'ladder') { piece(0, 0, 0.3, y, h); piece(0, 0.7, 1, y, h); piece(1, 0.3, 0.7, y + pitch / 2, h);
      } else if (style === 'integrated') { const q = pitch * 0.72, z = top ? y + pitch - q : y, u = top ? y : y + q; piece(0, 0, 1, z, q - 1.4); piece(1, 0.14, 0.47, u, pitch - q - 1.4, 2); piece(1, 0.53, 0.86, u, pitch - q - 1.4, 2);
      } else if (style === 'screwed') {
        piece(0, 0, 1, y, h);
        for (const x of [0.16, 0.84]) s += `<circle cx="${f2(x0 + x * w)}" cy="${f2(y + h / 2)}" r="5" fill="url(#s2shine)" stroke="${shade(c, -0.6)}" stroke-width="1.3"/><path d="M-3.6 0 H3.6" transform="translate(${f2(x0 + x * w)} ${f2(y + h / 2)}) rotate(${(i * 37 + x * 90) % 180})" stroke="${shade(c, -0.65)}" stroke-width="1.5"/>`;
      } else if (style === 'brick') {
        for (let a = i % 2 ? -0.1 : 0; a < 0.99; a += 0.2) { const p = Math.max(0, a), q = Math.min(1, a + 0.2); if (q - p > 0.03) piece(1, p, q, y, h, 5); }
      } else if (style === 'fine') { piece(0, 0, 0.2, y, h, 2); piece(1, 0.2, 0.8, y, h, 4); piece(0, 0.8, 1, y, h, 2);
      } else { piece(0, 0, 0.27, y, h); piece(0, 0.73, 1, y, h); piece(1, 0.27, 0.73, y + 3, h, 4); }
    }
    return s;
  }

  /**
   * o: { x0, x1, top (üst kayışın kasaya giren alt ucu), bottom (alt kayışın başladığı yer), kind } — kasanın kapattığı yer görünmez.
   * Üst kayış 0'dan top'a, alt kayış bottom'dan 560'a çizilir.
   */
  let strapMode = null, strapOpts = null; // 'head': kayış çizilmez, yalnızca ölçüleri kaydedilir (bkz. strapSheet)
  Art.strap2d = function (m, o) {
    if (strapMode === 'head') { strapOpts = o; return ''; }
    const from = o.from || 0, to = o.to || 560;
    const c = m.style.strapColor, mc = m.style.caseColor, F = ',' + (m.style.features || '') + ',', has = k => F.includes(',' + k + ',');
    const { x0, x1, kind } = o, w = x1 - x0, metal = kind === 'bracelet', parts = [[from, o.top, true], [o.bottom, to, false]];
    const leather = kind === 'leather', rubber = kind === 'rubber', checked = has('checkerstrap');
    const ribbed = rubber && (has('diver') || has('gshock')), sport = rubber && !ribbed && !checked && !m.style.digital && (m.tier >= 2 || has('oversize'));
    let defs = `<linearGradient id="s2side" x1="0" x2="1"><stop offset="0" stop-color="#000" stop-opacity="0.42"/><stop offset="0.16" stop-color="#000" stop-opacity="0.1"/><stop offset="0.42" stop-color="#FFF" stop-opacity="${metal ? 0.1 : 0.15}"/><stop offset="0.8" stop-color="#000" stop-opacity="0.08"/><stop offset="1" stop-color="#000" stop-opacity="0.45"/></linearGradient>` +
      `<linearGradient id="s2t" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.22"/><stop offset="0.3" stop-color="#000" stop-opacity="0"/></linearGradient><linearGradient id="s2b" x1="0" x2="0" y1="1" y2="0"><stop offset="0" stop-color="#000" stop-opacity="0.22"/><stop offset="0.3" stop-color="#000" stop-opacity="0"/></linearGradient>`;
    let b = '';
    if (metal) {
      defs += `<linearGradient id="s2shine" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="${shade(mc, 0.35)}"/><stop offset="0.3" stop-color="${shade(mc, 0.7)}"/><stop offset="0.55" stop-color="${shade(mc, 0.1)}"/><stop offset="1" stop-color="${shade(mc, -0.32)}"/></linearGradient>` +
        `<linearGradient id="s2brush" x1="0" x2="1"><stop offset="0" stop-color="${shade(mc, -0.12)}"/><stop offset="0.4" stop-color="${shade(mc, 0.24)}"/><stop offset="1" stop-color="${shade(mc, -0.16)}"/></linearGradient>` +
        `<pattern id="s2lines" width="7" height="40" patternUnits="userSpaceOnUse"><path d="M1 0 V40 M4.3 0 V40" stroke="#FFF" stroke-width="0.7" opacity="0.28"/><path d="M2.6 0 V40 M6 0 V40" stroke="#000" stroke-width="0.7" opacity="0.13"/></pattern>`;
    } else {
      const H = kind === 'nato' ? 48 : 96, smooth = ['field', 'pilot', 'cream', 'cathedral'].some(has);
      const art = kind === 'nato' ? nato(c, w, H, 20, 9) : kind === 'mesh' ? milanese(c, w, H, 15, 18) : checked ? checker(c, w, H) : rubber ? '' : has('spotted') ? ostrich(c, w, H)
        : smooth ? pullup(c, w, H) : m.tier >= 3 && !has('chrono') ? alligator(c, w, H) : calf(c, w, H, 20, 19);
      if (art) defs += `<pattern id="s2p" x="${x0}" y="0" width="${w}" height="${H}" patternUnits="userSpaceOnUse">${art.replace(/^<svg[^>]*>/, '').replace(/<\/svg>$/, '')}</pattern>`;
    }
    const thread = lum(c) > 0.6 ? shade(c, -0.45) : ['redaccents', 'redsec', 'redhands'].some(has) ? '#D8483C' : shade(c, 0.75);
    for (const [y0, y1, top] of parts) {
      // Doku kumaşta ve metalde düz iner, yumuşak kayışta kasaya doğru daralır
      const k = metal || kind === 'nato' || kind === 'mesh' ? 0 : 4, id = top ? 's2ct' : 's2cb';
      const shape = top ? `M${x0 - k} ${y0} L${x1 + k} ${y0} L${x1} ${y1} L${x0} ${y1} Z` : `M${x0} ${y0} L${x1} ${y0} L${x1 + k} ${y1} L${x0 - k} ${y1} Z`;
      defs += `<clipPath id="${id}"><path d="${shape}"/></clipPath>`;
      let s = '';
      if (metal) s += bracelet2d(m, has, x0, x1, y0, y1, top);
      else {
        s += `<rect x="${x0 - 6}" y="${y0}" width="${w + 12}" height="${y1 - y0}" fill="${c}"/>`;
        if (!rubber || checked) s += `<path d="${shape}" fill="url(#s2p)"/>`;
      }
      s += `<path d="${shape}" fill="url(#s2side)"/>`;
      // Görünen dış bölüm: üstte 0..~118, altta ~442..560
      const near = top ? Math.min(y1, 112) : Math.max(y0, 448), dirY = top ? -1 : 1;
      if (ribbed) for (let i = 0; i < 5; i++) {
        const y = near + dirY * (6 + i * 13.5);
        s += `<rect x="${x0 + 9}" y="${f2(y - 4.2)}" width="${w - 18}" height="8.4" rx="4" fill="${shade(c, -0.6)}"/><rect x="${x0 + 9}" y="${f2(y + 2.6)}" width="${w - 18}" height="3" rx="1.5" fill="${shade(c, 0.42)}" opacity="0.75"/>`;
      }
      if (sport) for (const x of [x0 + w * 0.22, x0 + w * 0.78]) s += `<rect x="${f2(x - 4)}" y="${y0}" width="8" height="${y1 - y0}" fill="${shade(c, -0.55)}"/><rect x="${f2(x + 3.2)}" y="${y0}" width="1.8" height="${y1 - y0}" fill="${shade(c, 0.45)}" opacity="0.7"/>`;
      if (sport && has('redaccents')) s += `<rect x="${f2(x0 + w * 0.22 - 1.6)}" y="${y0}" width="3.2" height="${y1 - y0}" fill="#D2302A"/>`;
      if (leather) {
        // Dolgunun kenarı ve kabarık dikişler
        const xl = x0 + 9, xr = x1 - 9, cy = near + dirY * 14;
        s += `<path d="M${xl + 6} ${y0} V${y1} M${xr - 6} ${y0} V${y1}" stroke="#000" stroke-width="5" opacity="0.13"/><path d="M${xl + 10} ${y0} V${y1}" stroke="#FFF" stroke-width="2" opacity="0.12"/>`;
        for (const [dx, dy, col, sw, op] of [[0.9, 1.1, '#000', 3, 0.45], [0, 0, thread, 2.6, 1]])
          s += `<path d="M${xl + dx} ${y0 + dy} V${y1 + dy} M${xr + dx} ${y0 + dy} V${y1 + dy} M${xl + 5 + dx} ${cy + dy} H${xr - 4 + dx}" stroke="${col}" stroke-width="${sw}" stroke-dasharray="6.5 4" opacity="${op}"/>`;
      }
      if (!metal) s += `<path d="${shape}" fill="url(#${top ? 's2t' : 's2b'})"/>`;
      b += `<g clip-path="url(#${id})">${s}</g>`;
      if (metal || kind === 'mesh' || top) continue;
      for (let i = 0; i < 4; i++) {
        const y = (ribbed ? 524 : 484) + i * 27;
        if (y > to - 8 || (i === 3 && to < 570)) break;
        if (kind === 'nato') b += `<circle cx="200" cy="${y}" r="6.5" fill="none" stroke="url(#metal)" stroke-width="2.6"/>`;
        b += `<ellipse cx="200" cy="${y}" rx="${rubber ? 9 : 5.5}" ry="${rubber ? 5 : 5.5}" fill="${shade(c, -0.8)}"/><path d="M${rubber ? 194 : 197} ${y + (rubber ? 5.4 : 6)} h${rubber ? 12 : 6}" stroke="${shade(c, 0.4)}" stroke-width="1.2" opacity="0.6"/>`;
      }
    }
    if (kind === 'nato') for (const y of [30, 66]) b += `<rect x="${x0 - 5}" y="${y}" width="${w + 10}" height="11" rx="5.5" fill="url(#metalH)"/><rect x="${x0}" y="${y + 2}" width="${w}" height="2" rx="1" fill="#FFF" opacity="0.45"/><rect x="${x0}" y="${y + 11}" width="${w}" height="3" fill="#000" opacity="0.25"/>`;
    // Kasaya kaynaşan bilezikte kasadan çıkan ilk geniş halka
    if (o.link) for (const [ya, yb] of [[176, 104], [384, 456]]) {
      const k = yb < ya ? -1 : 1;
      b += `<path d="M${x0 - 22} ${ya} L${x1 + 22} ${ya} L${x1 + 3} ${yb} L${x0 - 3} ${yb} Z" fill="url(#metalH)"/>`;
      b += `<path d="M${x0 - 2} ${yb - k * 1.5} H${x1 + 2}" stroke="${shade(mc, 0.6)}" stroke-width="2" opacity="0.7"/>`;
    }
    return `<defs>${defs}</defs>` + b;
  };

  // ------------------------------------------------------------------
  //  Kayış değiştirme oyunu: kayışı sökülmüş saat + kayışın kendisi (yeni ve yıpranmış, üst ve alt parça)
  // ------------------------------------------------------------------

  /** Saatin kayışsız hali. */
  Art.strapHead = function (m) {
    const prev = strapMode;
    strapMode = 'head';
    try { return Art.watch(m); } finally { strapMode = prev; }
  };

  /** Yıpranma: deride çatlak ve soyulma, kauçukta yarık ve toz, metalde çizik ve kararma, kumaşta sökük iplik. */
  function wear(kind, x0, x1, y0, y1, n) {
    const r = seeded(n), w = x1 - x0, h = y1 - y0, metal = kind === 'bracelet' || kind === 'mesh';
    let s = `<rect x="${x0 - 8}" y="${y0}" width="${w + 16}" height="${h}" fill="${metal ? '#6B5836' : '#8C7A5C'}" opacity="${metal ? 0.3 : 0.26}"/>`;
    for (let i = 0; i < 11; i++)
      s += `<ellipse cx="${f2(x0 + r() * w)}" cy="${f2(y0 + r() * h)}" rx="${f2(8 + r() * 18)}" ry="${f2(5 + r() * 11)}" fill="${metal ? (r() < 0.6 ? '#3C2C14' : '#7A5A28') : r() < 0.55 ? '#2A1D10' : '#D8C6A4'}" opacity="${f2(0.14 + r() * 0.16)}" filter="url(#wb)"/>`;
    if (metal) {
      for (let i = 0; i < 70; i++) {
        const x = x0 + r() * w, y = y0 + r() * h, a = (r() - 0.5) * 34, b = (r() - 0.5) * 22;
        s += `<path d="M${f2(x)} ${f2(y)} l${f2(a)} ${f2(b)}" stroke="${r() < 0.55 ? '#FFF' : '#1E1608'}" stroke-width="${f2(0.5 + r() * 0.7)}" opacity="${f2(0.3 + r() * 0.4)}"/>`;
      }
      return s;
    }
    if (kind === 'nato') {
      for (let i = 0; i < 40; i++) {
        const left = r() < 0.5, x = left ? x0 : x1, y = y0 + r() * h;
        s += `<path d="M${f2(x + (left ? 7 : -7))} ${f2(y)} q${left ? -8 : 8} ${f2((r() - 0.5) * 8)} ${f2((left ? -1 : 1) * (5 + r() * 7))} ${f2((r() - 0.5) * 16)}" stroke="#CDBFA0" stroke-width="0.9" fill="none" opacity="0.75"/>`;
      }
      return s;
    }
    const cracks = Math.round(h / (kind === 'rubber' ? 28 : 21));
    // Bükülme çatlakları: ortası kalın, uçları incelen enine yarıklar ve ince dalları
    for (let i = 0; i < cracks; i++) {
      const y = y0 + (i + 0.5 + (r() - 0.5) * 0.8) * h / cracks, side = r(), a = side < 0.4 ? x0 - 2 : x0 + w * (0.08 + r() * 0.4), len = w * (0.25 + r() * 0.45), t = 0.7 + r() * 1.4;
      const b = Math.min(x1 + 2, a + len), m1 = a + (b - a) * 0.35, m2 = a + (b - a) * 0.7, j = () => (r() - 0.5) * 7;
      const p1 = y + j(), p2 = y + j(), p3 = y + j();
      s += `<path d="M${f2(a)} ${f2(y)} Q${f2(m1)} ${f2(p1 - t)} ${f2(m2)} ${f2(p2 - t)} T${f2(b)} ${f2(p3)} Q${f2(m2)} ${f2(p2 + t)} ${f2(m1)} ${f2(p1 + t)} T${f2(a)} ${f2(y)} Z" fill="#150D06" opacity="0.8"/>`;
      s += `<path d="M${f2(a)} ${f2(y + t + 1)} Q${f2(m1)} ${f2(p1 + t + 1.2)} ${f2(m2)} ${f2(p2 + t + 1)}" stroke="#E2CFAA" stroke-width="0.9" fill="none" opacity="0.45"/>`;
      if (r() < 0.6) s += `<path d="M${f2(m1)} ${f2(p1)} l${f2(j())} ${f2(5 + r() * 8)} l${f2(j())} ${f2(4 + r() * 5)}" stroke="#150D06" stroke-width="0.9" fill="none" opacity="0.7"/>`;
    }
    // Yüzeyi soyulmuş, astarı görünen yerler
    if (kind === 'leather') for (let i = 0; i < 4; i++) {
      const cx = x0 + w * (r() < 0.5 ? 0.12 : 0.86), cy = y0 + h * (0.15 + r() * 0.75), pts = [];
      for (let k = 0; k < 10; k++) { const an = k * Math.PI / 5, q = 6 + r() * 7; pts.push(f2(cx + Math.cos(an) * q * 0.9) + ' ' + f2(cy + Math.sin(an) * q * 1.5)); }
      s += `<path d="M${pts.join(' L')} Z" fill="#B99A6E" stroke="#3A2614" stroke-width="1.2" opacity="0.85"/><path d="M${pts.slice(5, 9).join(' L')}" stroke="#F0DDB6" stroke-width="1.4" fill="none" opacity="0.6"/>`;
    }
    return s;
  }

  /** Tokanın ya da kilidin çizimi (üst parçanın ucu) ve alt parçanın ucu. */
  function strapEnds(m, o, c, mc) {
    const { x0, x1, kind } = o, w = x1 - x0, metal = kind === 'bracelet' || kind === 'mesh';
    let top = '', tail = '';
    if (metal) {
      // Kapaklı kilit: geniş fırçalı plaka, ortasında kabartma çizgi, yanlarında ayar delikleri
      top += `<rect x="${x0 - 1}" y="-44" width="${w + 2}" height="62" rx="7" fill="url(#gBar)" stroke="${shade(mc, -0.6)}" stroke-width="1.4"/>`;
      for (let i = 0; i < 16; i++) top += `<path d="M${f2(x0 + 4 + i * (w - 8) / 15)} -42 V16" stroke="${i % 2 ? '#FFF' : '#000'}" stroke-width="0.8" opacity="0.13"/>`;
      top += `<rect x="${x0 + w * 0.3}" y="-44" width="${w * 0.4}" height="62" fill="url(#gShine)" opacity="0.75"/><path d="M${x0 + 3} -42 H${x1 - 3}" stroke="#FFF" stroke-width="1.8" opacity="0.75"/><path d="M${x0 + 3} 16.5 H${x1 - 3}" stroke="#000" stroke-width="2" opacity="0.35"/>`;
      for (let i = 0; i < 3; i++) for (const x of [x0 + 7, x1 - 7]) top += `<circle cx="${x}" cy="${-28 + i * 14}" r="2" fill="${shade(mc, -0.75)}"/>`;
      // Alt uç: kilidin içine giren dil
      tail += `<rect x="${x0 + w * 0.17}" y="570" width="${w * 0.66}" height="34" rx="6" fill="url(#gBar)" stroke="${shade(mc, -0.6)}" stroke-width="1.4"/><rect x="${x0 + w * 0.38}" y="582" width="${w * 0.24}" height="9" rx="4.5" fill="${shade(mc, -0.7)}"/><path d="M${x0 + w * 0.2} 572 H${x1 - w * 0.2}" stroke="#FFF" stroke-width="1.4" opacity="0.6"/>`;
      if (kind === 'mesh') tail = `<rect x="${x0 - 1}" y="560" width="${w + 2}" height="16" rx="3" fill="url(#gBar)" stroke="${shade(mc, -0.6)}" stroke-width="1.2"/>` + tail;
      return { top, tail };
    }
    // İğneli toka: kayış ucundaki mile bağlı çerçeve ve dil
    const bx = x0 - 9, bw = w + 18;
    top += `<path d="M${bx + 9} -40 H${bx + bw - 9} Q${bx + bw} -40 ${bx + bw} -31 V-2 Q${bx + bw} 4 ${bx + bw - 5} 4 H${bx + bw - 9} V-24 Q${bx + bw - 9} -30 ${bx + bw - 15} -30 H${bx + 15} Q${bx + 9} -30 ${bx + 9} -24 V4 H${bx + 5} Q${bx} 4 ${bx} -2 V-31 Q${bx} -40 ${bx + 9} -40 Z" fill="url(#gBar)" stroke="${shade(mc, -0.62)}" stroke-width="1.3"/>`;
    top += `<path d="M${bx + 9} -38.4 H${bx + bw - 9}" stroke="#FFF" stroke-width="1.7" opacity="0.8"/>`;
    top += `<path d="M195 4 L196.5 -34 Q200 -39 203.5 -34 L205 4 Z" fill="url(#gShine)" stroke="${shade(mc, -0.62)}" stroke-width="1.1"/>`;
    // Kayış köprüleri (ucu tutan iki halka)
    if (kind !== 'nato') for (const y of [24, 58])
      top += `<rect x="${x0 - 7}" y="${y + 3}" width="${w + 14}" height="15" rx="4" fill="#000" opacity="0.3"/><rect x="${x0 - 7}" y="${y}" width="${w + 14}" height="15" rx="4" fill="${shade(c, 0.05)}" stroke="${shade(c, -0.5)}" stroke-width="1.2"/><path d="M${x0 - 3} ${y + 2.6} H${x1 + 3}" stroke="${shade(c, 0.5)}" stroke-width="1.3" opacity="0.6"/>`;
    return { top, tail };
  }

  /** Dört parça yan yana (200x290'lık hücreler): yeni üst, yeni alt, eski üst, eski alt. */
  Art.strapSheet = function (m) {
    Art.strapHead(m);
    const c = m.style.strapColor, mc = m.style.caseColor, o = Object.assign({}, strapOpts, { from: -14, to: 594 });
    const { x0, x1, kind } = o, w = x1 - x0, metal = kind === 'bracelet' || kind === 'mesh', ends = strapEnds(m, o, c, mc);
    const g = (id, dir, stops) => `<linearGradient id="${id}" ${dir}>${stops.map(([a, k]) => `<stop offset="${a}" stop-color="${shade(mc, k)}"/>`).join('')}</linearGradient>`;
    const H = 'x1="0" x2="1"', V = 'x1="0" x2="0" y1="0" y2="1"';
    const y0 = kind === 'bracelet' ? 576 : kind === 'mesh' ? 570 : 594;
    // Alt parçanın ucu dil gibi yuvarlak; metalde düz
    const tail = metal ? `M0 300 H400 V${y0} H0 Z` : `M${x0 - 12} 300 H${x1 + 12} V558 C${x1 + 12} 580 ${x1 - w * 0.2} 594 200 594 C${x0 + w * 0.2} 594 ${x0 - 12} 580 ${x0 - 12} 558 Z`;
    const defs = g('metal', 'x1="0" y1="0" x2="1" y2="1"', [[0, 0.5], [0.45, 0], [1, -0.4]]) + g('metalH', H, [[0, -0.35], [0.5, 0.35], [1, -0.35]]) +
      g('gBar', V, [[0, 0.45], [0.35, 0.12], [0.7, -0.08], [1, -0.35]]) + g('gShine', H, [[0, -0.2], [0.35, 0.7], [0.6, 0.2], [1, -0.35]]) +
      `<filter id="wb" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4"/></filter><clipPath id="gTail"><path d="M0 -60 H400 V300 H0 Z"/><path d="${tail}"/></clipPath>`;
    const body = `<g clip-path="url(#gTail)">${Art.strap2d(m, o)}</g>`;
    // Eskide kenardan kopmuş parçalar (metalde yok)
    const bite = metal ? '' : `<path d="M${x1 + 8} 88 L${x1 - 9} 95 L${x1 - 5} 101 L${x1 - 17} 106 L${x1 - 4} 111 L${x1 + 8} 118 Z M${x0 - 8} 474 L${x0 + 7} 480 L${x0 + 3} 486 L${x0 + 21} 492 L${x0 + 8} 498 L${x0 - 8} 508 Z" fill="#000"/>`;
    const mask = `<mask id="gWorn" maskUnits="userSpaceOnUse" x="0" y="-60" width="400" height="680"><rect x="0" y="-60" width="400" height="680" fill="#FFF"/>${bite}</mask><clipPath id="gSides"><rect x="${x0 - 3}" y="-14" width="${w + 6}" height="${o.top + 14}"/><path d="M${x0 - 3} ${o.bottom} H${x1 + 3} V558 C${x1 + 3} 580 ${x1 - w * 0.2} ${metal ? y0 : 593} 200 ${metal ? y0 : 593} C${x0 + w * 0.2} ${metal ? y0 : 593} ${x0 - 3} 580 ${x0 - 3} 558 Z"/></clipPath>`;
    const worn = `<g mask="url(#gWorn)">${ends.tail && metal ? '<use href="#gE2"/>' : ''}<use href="#gB"/><g clip-path="url(#gSides)">${wear(kind, x0, x1, -14, o.top, 61)}${wear(kind, x0, x1, o.bottom, 594, 83)}</g></g><g><use href="#gE1"/></g><rect x="${x0 - 9}" y="-41" width="${w + 18}" height="46" rx="7" fill="#5A4322" opacity="0.28"/>`;
    const cell = (i, y, id) => `<svg x="${i * 200}" y="0" width="200" height="290" viewBox="100 ${y} 200 290"><use href="#${id}"/></svg>`;
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 290" width="800" height="290"><defs>${defs}${mask}<g id="gB">${body}</g><g id="gE1">${ends.top}</g><g id="gE2">${ends.tail}</g>` +
      `<g id="gNew"><use href="#gE2"/><use href="#gB"/><use href="#gE1"/></g><g id="gOld">${worn}</g></defs>${cell(0, -50, 'gNew')}${cell(1, 320, 'gNew')}${cell(2, -50, 'gOld')}${cell(3, 320, 'gOld')}</svg>`;
  };

  /** Vitrinde/tezgâhta eski kayışlı saatin üstüne binen katman (bütün saatler paylaşır): kayışın görünen iki ucu. */
  const baseOverlay = Art.defectOverlay;
  Art.defectOverlay = function (kind) {
    if (kind !== 'strap' && kind !== 'strap_metal') return baseOverlay(kind);
    const k = kind === 'strap' ? 'rubber' : 'bracelet'; // deri, kauçuk ve kumaşta da doğru dursun: soyulma lekesi yok
    return svg(400, 560, `<g clip-path="url(#c)" mask="url(#m)">${wear(k, 138, 262, 0, 116, 61)}${wear(k, 138, 262, 444, 560, 83)}</g>`,
      '<filter id="wb" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4"/></filter><clipPath id="c"><path d="M139 0 H261 V116 H139 Z M139 444 H261 V560 H139 Z"/></clipPath><linearGradient id="mg" x1="0" x2="0" y1="0" y2="1"><stop offset="0.14" stop-color="#FFF"/><stop offset="0.207" stop-color="#000"/><stop offset="0.793" stop-color="#000"/><stop offset="0.86" stop-color="#FFF"/></linearGradient><mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="400" height="560"><rect width="400" height="560" fill="url(#mg)"/></mask>');
  };

  /** Oyunun tezgâhı ve aletleri: kesim altlığı, parça tepsisi, pim aleti, dijital kumpas (gövde + sürgü). */
  Art.strapTool = function (kind) {
    const r = seeded(271);
    const steel = `<linearGradient id="st" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#F4F7FA"/><stop offset="0.4" stop-color="#C3CAD2"/><stop offset="1" stop-color="#747C86"/></linearGradient>`;
    if (kind === 'mat') {
      let s = '<rect x="2" y="2" width="996" height="896" rx="30" fill="url(#g)"/>';
      for (let i = 1; i < 25; i++) s += `<path d="M${i * 40} 26 V874" stroke="#CFE7DC" stroke-width="${i % 5 ? 1 : 2}" opacity="${i % 5 ? 0.09 : 0.2}"/>`;
      for (let i = 1; i < 23; i++) s += `<path d="M26 ${i * 40 - 10} H974" stroke="#CFE7DC" stroke-width="${i % 5 ? 1 : 2}" opacity="${i % 5 ? 0.09 : 0.2}"/>`;
      for (let i = 0; i < 26; i++) { const x = r() * 900 + 40, y = r() * 800 + 40, a = r() * 6.3, l = 20 + r() * 90; s += `<path d="M${f2(x)} ${f2(y)} l${f2(Math.cos(a) * l)} ${f2(Math.sin(a) * l)}" stroke="${r() < 0.5 ? '#0C1F1B' : '#A8CDBE'}" stroke-width="1.2" opacity="0.18"/>`; }
      s += '<rect x="14" y="14" width="972" height="872" rx="22" fill="none" stroke="#CFE7DC" stroke-width="2.5" opacity="0.28"/><rect x="2" y="2" width="996" height="896" rx="30" fill="url(#v)"/>';
      return svg(1000, 900, s, '<linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#2F5E53"/><stop offset="1" stop-color="#1D4139"/></linearGradient><radialGradient id="v" cx="0.5" cy="0.45" r="0.72"><stop offset="0" stop-color="#FFF" stop-opacity="0.1"/><stop offset="0.55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.42"/></radialGradient>');
    }
    if (kind === 'tray') {
      let s = '<rect x="4" y="8" width="992" height="270" rx="26" fill="#000" opacity="0.35"/><rect x="2" y="2" width="996" height="270" rx="26" fill="url(#w)"/>';
      for (let i = 0; i < 40; i++) { const y = 6 + r() * 262; s += `<path d="M14 ${f2(y)} C300 ${f2(y + (r() - 0.5) * 12)} 700 ${f2(y + (r() - 0.5) * 12)} 986 ${f2(y)}" stroke="${r() < 0.5 ? '#2A160A' : '#B27C4A'}" stroke-width="${f2(0.6 + r() * 1.4)}" fill="none" opacity="0.28"/>`; }
      s += '<path d="M24 5 H976" stroke="#E0B07C" stroke-width="2.5" opacity="0.6"/>';
      for (let i = 0; i < 4; i++) { const x = 22 + i * 241; s += `<rect x="${x}" y="20" width="233" height="234" rx="16" fill="#1B0E07"/><rect x="${x + 4}" y="25" width="225" height="227" rx="13" fill="url(#f)"/><path d="M${x + 14} 253 H${x + 219}" stroke="#E0B07C" stroke-width="1.6" opacity="0.4"/>`; }
      return svg(1000, 280, s, '<linearGradient id="w" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#8A5630"/><stop offset="1" stop-color="#54301A"/></linearGradient><linearGradient id="f" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#2A2622"/><stop offset="0.25" stop-color="#4A443C"/><stop offset="1" stop-color="#5A534A"/></linearGradient>');
    }
    if (kind === 'tool') {
      // Çatal uçlu pim aleti: ucu solda
      let s = '<path d="M4 27 L18 25 L18 31 L10 33 L10 37 L18 39 L18 45 L4 43 Q1 35 4 27 Z M18 25 H22 L120 29 V41 L22 45 H18 Z" fill="url(#st)" stroke="#4A5058" stroke-width="1.4"/><rect x="112" y="17" width="26" height="36" rx="5" fill="url(#br)" stroke="#5E4212" stroke-width="1.4"/><rect x="136" y="11" width="270" height="48" rx="20" fill="url(#h)" stroke="#1E0F08" stroke-width="1.6"/>';
      for (let i = 0; i < 17; i++) s += `<path d="M${166 + i * 12} 13 V57" stroke="#000" stroke-width="4" opacity="0.35"/><path d="M${169 + i * 12} 13 V57" stroke="#FFF" stroke-width="1.2" opacity="0.16"/>`;
      s += '<path d="M152 18 H392" stroke="#FFF" stroke-width="4" stroke-linecap="round" opacity="0.28"/><rect x="380" y="15" width="16" height="40" rx="6" fill="url(#br)"/>';
      return svg(420, 70, s, steel + '<linearGradient id="br" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#F6DC93"/><stop offset="0.5" stop-color="#C9993C"/><stop offset="1" stop-color="#7C5617"/></linearGradient><linearGradient id="h" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#7A2E22"/><stop offset="0.5" stop-color="#55190F"/><stop offset="1" stop-color="#2C0A05"/></linearGradient>');
    }
    if (kind === 'caliper') {
      // Cetvelli gövde ve solda sabit çene (ucu aşağıda)
      let s = '<path d="M8 40 H552 V84 H46 L34 184 Q28 190 24 184 L18 84 H8 Z" fill="url(#st)" stroke="#4A5058" stroke-width="2" stroke-linejoin="round"/><path d="M10 43 H550" stroke="#FFF" stroke-width="2.5" opacity="0.8"/>';
      for (let i = 0; i < 48; i++) s += `<path d="M${70 + i * 10} 84 V${i % 5 ? 75 : 66}" stroke="#2A2E34" stroke-width="1.8"/>`;
      return svg(560, 190, s, steel);
    }
    // Sürgü: hareketli çene + ekran (yazıyı oyun basar)
    return svg(230, 190, '<path d="M6 28 H214 Q222 28 222 36 V104 Q222 112 214 112 H40 L22 184 Q16 190 12 184 L6 100 Z" fill="url(#st)" stroke="#4A5058" stroke-width="2" stroke-linejoin="round"/><rect x="40" y="36" width="174" height="68" rx="10" fill="#22262C"/><rect x="48" y="43" width="158" height="54" rx="6" fill="#B9C9AE"/><rect x="48" y="43" width="158" height="10" rx="5" fill="#000" opacity="0.14"/><rect x="96" y="8" width="44" height="22" rx="7" fill="#3A4048"/>', steel);
  };

  const baseJobs = Art.jobs;
  Art.jobs = function (catalog) {
    const J = baseJobs(catalog).filter(j => !(j.file.startsWith('Watch3D/') && j.file.endsWith('_strap')));
    for (const m of catalog) {
      const t = Art.watchInfo(m).strap, w = t.x1 - t.x0, h = t.y1 - t.y0;
      if (t.kind === 'bracelet') continue; // baklalar gerçek geometri, dokusu ortak
      J.push({ file: 'Watch3D/' + m.id + '_strap', fn: 'strap3d', args: [m, t.kind, w, h], w, h, scale: 5, trim: false, format: 'jpg', bg: shade(m.style.strapColor, -0.4), tex3d: true, wrap: true });
    }
    J.push({ file: 'Watches/fx_strap_metal', fn: 'defectOverlay', args: ['strap_metal'], w: 400, h: 560, scale: 1, trim: false });
    for (const m of catalog) {
      J.push({ file: 'StrapGame/' + m.id + '_head', fn: 'strapHead', args: [m], w: 380, h: 380, scale: 1.3, crop: [10, 90, 380, 380], trim: false, quantize: true });
      J.push({ file: 'StrapGame/' + m.id + '_strap', fn: 'strapSheet', args: [m], w: 800, h: 290, scale: 1.3, trim: false, quantize: true });
      // Atölye parçası: kayışın tamamı (tokalı üst ve delikli alt yarı yan yana), tasarımda kocaman görünür
      if (Art.partDonor(m)) J.push({ file: 'WatchParts/' + m.id + '_belt', fn: 'strapSheet', args: [m], w: 400, h: 290, scale: 1.8, crop: [0, 0, 400, 290], trim: false, quantize: true });
    }
    for (const [k, w, h] of [['mat', 1000, 900], ['tray', 1000, 280], ['tool', 420, 70], ['caliper', 560, 190], ['jaw', 230, 190]])
      J.push({ file: 'Minigame/strap_' + k, fn: 'strapTool', args: [k], w, h, scale: 1, trim: false });
    J.push({ file: 'Watch3D/metal_brushed', fn: 'brushed', args: [], w: 100, h: 100, scale: 2.56, trim: false, format: 'jpg', bg: '#ECECEC', tex3d: true, wrap: true });
    return J;
  };
})(typeof window !== 'undefined' ? window : globalThis);
