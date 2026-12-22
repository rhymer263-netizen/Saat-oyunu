// Mini oyunlarda ve güvenlik kamerası görüntüsünde kullanılan çizimler: çöpler, toz, çay, maskeli hırsız.
// Mini oyunların asıl çizimleri mini-art.js'tedir.
// art.js'ten sonra yüklenir ve window.Art'a eklenir. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art;
  const shade = Art.shade;

  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }
  const f1 = v => v.toFixed(1);
  const poly = (pts, fill, extra) => `<polygon points="${pts.map(p => f1(p[0]) + ',' + f1(p[1])).join(' ')}" fill="${fill}" ${extra || ''}/>`;

  // ==================================================================
  //  TEMİZLİK
  // ==================================================================

  function crumpled(w, h, base, dark, seed) {
    const r = seeded(seed);
    const cx = w / 2, cy = h / 2;
    let pts = [];
    for (let i = 0; i < 11; i++) {
      const a = i / 11 * Math.PI * 2, d = 0.72 + r() * 0.28;
      pts.push([cx + Math.cos(a) * cx * 0.86 * d, cy + Math.sin(a) * cy * 0.86 * d]);
    }
    let b = poly(pts.map(p => [p[0] + 4, p[1] + 5]), '#000', 'opacity="0.25"') + poly(pts, base);
    for (let i = 0; i < 7; i++) {
      const a = pts[Math.floor(r() * pts.length)];
      b += `<path d="M${f1(cx + (r() - 0.5) * 20)} ${f1(cy + (r() - 0.5) * 20)} L${f1(a[0])} ${f1(a[1])}" stroke="${dark}" stroke-width="3" opacity="0.6"/>`;
    }
    b += poly([[cx - 10, cy - 18], pts[1], pts[2]], shade(base, 0.25), 'opacity="0.7"');
    return b;
  }

  function trash(kind) {
    switch (kind) {
      case 'paper': return svg(110, 100, crumpled(110, 100, '#F2F0EA', '#A8A296', 3));
      case 'receipt': {
        let b = `<path d="M18 10 L92 18 L84 112 L10 104 Z" fill="#000" opacity="0.2" transform="translate(4 5)"/><path d="M18 10 L92 18 L84 112 L10 104 Z" fill="#FBFAF4"/>`;
        for (let i = 0; i < 6; i++) b += `<path d="M${24 - i * 0.8} ${28 + i * 13} L${78 - i * 0.8} ${34 + i * 13}" stroke="#9A968C" stroke-width="3"/>`;
        return svg(104, 124, b);
      }
      case 'leaf': {
        let b = `<path d="M10 70 Q30 10 110 14 Q100 80 30 84 Z" fill="#000" opacity="0.2" transform="translate(4 5)"/>`;
        b += `<path d="M10 70 Q30 10 110 14 Q100 80 30 84 Z" fill="#E07A24"/><path d="M14 74 Q60 50 106 18" stroke="#9A4A10" stroke-width="4" fill="none"/>`;
        for (const [x, y] of [[40, 58], [60, 44], [80, 32]]) b += `<path d="M${x} ${y} l-8 -18 M${x} ${y} l12 10" stroke="#9A4A10" stroke-width="2.5"/>`;
        return svg(124, 96, b);
      }
      case 'wrapper': {
        let b = `<path d="M8 30 L30 40 L96 34 L120 22 L114 60 L96 58 L30 64 L10 72 Z" fill="#000" opacity="0.2" transform="translate(4 5)"/>`;
        b += `<path d="M8 30 L30 40 L96 34 L120 22 L114 60 L96 58 L30 64 L10 72 Z" fill="#D7263D"/>`;
        b += `<rect x="34" y="40" width="58" height="20" fill="#FFD23F"/><path d="M30 40 L30 64 M96 34 L96 58" stroke="#8A1020" stroke-width="3"/>`;
        return svg(128, 84, b);
      }
      default: { // simit kırıntıları
        const r = seeded(8);
        let b = '';
        for (let i = 0; i < 14; i++) {
          const x = 14 + r() * 96, y = 12 + r() * 56, s = 4 + r() * 9;
          b += `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${f1(s)}" ry="${f1(s * 0.7)}" fill="${r() < 0.5 ? '#B8742E' : '#D99A4E'}" transform="rotate(${f1(r() * 180)} ${f1(x)} ${f1(y)})"/>`;
          if (r() < 0.6) b += `<ellipse cx="${f1(x + 2)}" cy="${f1(y - 1)}" rx="2" ry="1.2" fill="#F6E8C8"/>`;
        }
        return svg(124, 80, b);
      }
    }
  }

  /** Toz yığını. 170 x 120 */
  function dustPile() {
    const r = seeded(17);
    let b = `<ellipse cx="85" cy="78" rx="78" ry="34" fill="#5A4E40" opacity="0.25"/>`;
    for (let i = 0; i < 34; i++) {
      const x = 20 + r() * 130, y = 40 + r() * 50, s = 6 + r() * 16;
      b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(s)}" fill="${['#8C8070', '#A89C8A', '#766A5A', '#BDB2A0'][Math.floor(r() * 4)]}" opacity="${f1(0.55 + r() * 0.35)}"/>`;
    }
    for (let i = 0; i < 5; i++) b += `<path d="M${f1(30 + r() * 110)} ${f1(50 + r() * 30)} q10 -6 22 2" stroke="#4A4036" stroke-width="2" fill="none" opacity="0.6"/>`;
    return svg(170, 120, b);
  }

  // ---------------- Saatle kaçan hırsız, arkadan (300 x 440, ayaklar altta) ----------------
  const THIEF = { skin: '#C98E68', top: '#3B3F48', pants: '#2A3550', shoe: '#EEEEEE', sleeve: '#3B3F48' };

  function limb(pts, color, w) {
    return `<path d="M${pts.map(p => p.join(' ')).join(' L')}" stroke="${color}" stroke-width="${w}" fill="none" stroke-linecap="round" stroke-linejoin="round"/>`;
  }

  function thiefRun(pose) {
    const c = THIEF, mirror = pose === 'run2';
    let b = '';
    // Bacaklar: biri yerde (öne uzanmış), diğeri arkaya savrulmuş (tabanı görünür)
    const plant = [[128, 262], [122, 345], [118, 410]];
    const kick = [[172, 262], [184, 336], [188, 312]];
    b += limb(plant, shade(c.pants, -0.1), 46);
    b += `<ellipse cx="118" cy="420" rx="27" ry="14" fill="${c.shoe}"/>`;
    b += `<path d="M98 418 L136 414" stroke="#C0392B" stroke-width="4"/>`;
    b += limb(kick, c.pants, 46);
    b += `<ellipse cx="189" cy="314" rx="23" ry="27" fill="${shade(c.shoe, -0.15)}"/>`;
    for (let i = 0; i < 4; i++) b += `<path d="M175 ${300 + i * 9} L203 ${300 + i * 9}" stroke="${shade(c.shoe, -0.35)}" stroke-width="3" opacity="0.7"/>`;
    // Kollar: arkaya sallanan aşağıda, öne giden yukarıda bükülü
    const backArm = [[96, 142], [76, 212], [64, 262]];
    const fwdArm = [[204, 142], [232, 200], [218, 148]];
    b += limb(backArm.slice(0, 2), c.sleeve, 34) + limb(backArm.slice(1), c.sleeve, 28);
    b += `<circle cx="64" cy="266" r="15" fill="${c.skin}"/>`;
    // Gövde
    b += `<path d="M98 122 Q150 108 202 122 Q216 128 212 160 L196 268 Q150 280 104 268 L88 160 Q84 128 98 122 Z" fill="${c.top}"/>`;
    b += `<path d="M100 248 Q150 262 200 248 L198 272 Q150 284 102 272 Z" fill="${shade(c.top, -0.25)}"/>`;
    // gövdede kıvrım
    b += `<path d="M120 150 Q150 170 182 150" stroke="#000" stroke-width="3" fill="none" opacity="0.15"/>`;
    // Öndeki kol (gövdenin üstünde)
    b += limb(fwdArm.slice(0, 2), c.sleeve, 34) + limb(fwdArm.slice(1), c.sleeve, 28);
    b += `<circle cx="218" cy="144" r="15" fill="${c.skin}"/>`;
    // çaldığı altın saat elinde parlıyor
    b += `<circle cx="222" cy="132" r="15" fill="#D4AF37" stroke="#8E6B1F" stroke-width="3"/><circle cx="222" cy="132" r="9" fill="#FFF6D6"/>`;
    b += `<path d="M236 116 l10 -10 M240 132 l14 0 M234 146 l10 8" stroke="#FFF3A8" stroke-width="4" stroke-linecap="round"/>`;
    // Baş (arkadan)
    b += `<rect x="136" y="96" width="28" height="30" fill="${shade(c.skin, -0.1)}"/>`;
    b += `<path d="M104 100 Q100 34 150 30 Q200 34 196 100 Q190 128 150 130 Q110 128 104 100 Z" fill="${c.top}"/>`;
    b += `<path d="M150 34 L150 126" stroke="${shade(c.top, -0.3)}" stroke-width="3"/>`;
    if (mirror) b = `<g transform="translate(300 0) scale(-1 1)">${b}</g>`;
    return svg(300, 440, b);
  }

  // ---------------- Güvenlik kamerası: önden görünen maskeli hırsız (300 x 440, ayaklar altta) ----------------
  /** pose: walk1 / walk2 (kameraya yürür), grab (tezgâha uzanır), look (kasaya bakar, eli boş). */
  function burglar(pose) {
    const top = '#2E3138', dark = '#1C1E23', pants = '#262C3A', skin = '#C98E68';
    let b = `<ellipse cx="150" cy="430" rx="92" ry="10" fill="#000" opacity="0.35"/>`;
    // Bacaklar
    const step = pose === 'walk1' ? 1 : pose === 'walk2' ? -1 : 0;
    b += limb([[124, 262], [120 - step * 6, 344], [118 - step * 4, 412 - Math.max(0, step) * 12]], pants, 44);
    b += limb([[176, 262], [180 - step * 6, 344], [182 - step * 4, 412 - Math.max(0, -step) * 12]], shade(pants, -0.12), 44);
    b += `<ellipse cx="${118 - step * 4}" cy="${420 - Math.max(0, step) * 12}" rx="28" ry="13" fill="#E9E9E9"/>`;
    b += `<ellipse cx="${182 - step * 4}" cy="${420 - Math.max(0, -step) * 12}" rx="28" ry="13" fill="#DADADA"/>`;
    // Sırtta çuval (omzun arkasından görünür)
    b += `<path d="M196 70 Q262 64 266 150 Q270 236 214 246 L200 150 Z" fill="#5A4A36"/>`;
    b += `<path d="M206 80 Q250 84 252 140" stroke="#3E3224" stroke-width="5" fill="none"/>`;
    // Kollar
    let armL, armR, handL, handR;
    if (pose === 'grab') {
      armL = [[98, 136], [70, 204], [96, 262]]; handL = [100, 270];
      armR = [[202, 136], [232, 204], [206, 262]]; handR = [202, 270];
    } else if (pose === 'look') {
      armL = [[98, 136], [74, 208], [82, 266]]; handL = [82, 274];
      armR = [[202, 136], [236, 170], [212, 108]]; handR = [208, 102];
    } else {
      armL = [[98, 136], [80 + step * 6, 206], [78 + step * 8, 262]]; handL = [78 + step * 8, 270];
      armR = [[202, 136], [220 - step * 6, 206], [222 - step * 8, 262]]; handR = [222 - step * 8, 270];
    }
    // Gövde (kapüşonlu)
    b += `<path d="M96 118 Q150 102 204 118 Q220 126 214 162 L200 270 Q150 284 100 270 L86 162 Q80 126 96 118 Z" fill="${top}"/>`;
    b += `<path d="M112 210 L188 210 L184 250 L116 250 Z" fill="${shade(top, -0.2)}"/>`; // kanguru cebi
    b += `<path d="M150 118 L150 206" stroke="${dark}" stroke-width="4"/>`;              // fermuar
    b += `<path d="M140 124 L136 168 M160 124 L164 168" stroke="#BBB" stroke-width="3"/>`; // kapüşon ipleri
    b += limb(armL, top, 34) + limb(armR, top, 34);
    b += `<circle cx="${handL[0]}" cy="${handL[1]}" r="16" fill="${dark}"/><circle cx="${handR[0]}" cy="${handR[1]}" r="16" fill="${dark}"/>`; // eldiven
    // El feneri (sağ elde; bakarken yukarıda)
    const fx = handR[0], fy = handR[1];
    b += `<rect x="${fx - 9}" y="${fy - 30}" width="18" height="34" rx="5" fill="#555B66"/><ellipse cx="${fx}" cy="${fy - 30}" rx="12" ry="6" fill="#FFF3B0"/>`;
    // Baş: kar maskesi, göz yarığı
    b += `<path d="M104 96 Q98 28 150 24 Q202 28 196 96 Q192 126 150 128 Q108 126 104 96 Z" fill="${top}"/>`; // kapüşon
    b += `<ellipse cx="150" cy="80" rx="38" ry="44" fill="${dark}"/>`;                                       // maske
    b += `<rect x="120" y="64" width="60" height="20" rx="10" fill="${skin}"/>`;                                // göz yarığı
    const look = pose === 'look' ? 6 : 0;
    b += `<circle cx="${136 + look}" cy="74" r="5" fill="#111"/><circle cx="${164 + look}" cy="74" r="5" fill="#111"/>`;
    b += `<circle cx="${137 + look}" cy="72" r="1.6" fill="#FFF"/><circle cx="${165 + look}" cy="72" r="1.6" fill="#FFF"/>`;
    b += `<path d="M126 62 L144 66 M174 62 L156 66" stroke="${dark}" stroke-width="5" stroke-linecap="round"/>`; // kaşlar
    b += `<rect x="138" y="100" width="24" height="6" rx="3" fill="#3A3D44"/>`;                                    // ağız yarığı (örgü)
    return svg(300, 440, b);
  }

  /** İnce belli çay bardağı: alınca hızlanırsın. 110 x 150 */
  function pickupTea() {
    let b = `<ellipse cx="55" cy="132" rx="46" ry="12" fill="#D9D9D9"/><ellipse cx="55" cy="128" rx="44" ry="10" fill="#F4F4F4"/>`;
    b += `<path d="M28 20 Q20 60 40 74 Q24 96 34 126 L76 126 Q86 96 70 74 Q90 60 82 20 Z" fill="#FFFFFF" opacity="0.55" stroke="#C9A227" stroke-width="3"/>`;
    b += `<path d="M32 40 Q28 62 44 76 Q30 96 38 122 L72 122 Q80 96 66 76 Q82 62 78 40 Z" fill="#B3261E"/>`;
    b += `<path d="M28 20 L82 20" stroke="#C9A227" stroke-width="5"/><path d="M40 46 L44 70" stroke="#FFF" stroke-width="4" opacity="0.6"/>`;
    for (const [x, y] of [[10, 18], [98, 30], [100, 90]]) b += `<path d="M${x} ${y - 9} L${x} ${y + 9} M${x - 9} ${y} L${x + 9} ${y}" stroke="#FFF3A8" stroke-width="3" stroke-linecap="round"/>`;
    return svg(110, 150, b);
  }

  function minigameJobs() {
    const J = [];
    const add = (file, fn, args, w, h) => J.push({ file: 'Minigame/' + file, fn, args, w, h, scale: 1, trim: false });
    for (const [k, w, h] of [['paper', 110, 100], ['receipt', 104, 124], ['leaf', 124, 96], ['wrapper', 128, 84], ['crumbs', 124, 80]])
      add('trash_' + k, 'trash', [k], w, h);
    add('dust', 'dustPile', [], 170, 120);
    for (const p of ['run1', 'run2']) add('runner_thief_' + p, 'thiefRun', [p], 300, 440);
    for (const p of ['walk1', 'walk2', 'grab', 'look']) add('burglar_' + p, 'burglar', [p], 300, 440);
    add('pickup_tea', 'pickupTea', [], 110, 150);
    return J;
  }

  Object.assign(Art, { trash, dustPile, thiefRun, burglar, pickupTea });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(minigameJobs());
})(typeof window !== 'undefined' ? window : globalThis);
