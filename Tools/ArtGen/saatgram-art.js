// Saatgram fotoğraflarının sahneleri (1000 x 750, JPEG). Saatin kendisi çizimde yoktur: Unity'de saatin resmi
// SPOTS'taki yere konur (Assets/Scripts/Views/PostPhoto.cs aynı değerleri kullanır; birini değiştirirsen ötekini de değiştir).
// Gerçek saat fotoğrafçılığındaki türlerden: bilek çekimi, takım elbise manşeti, direksiyon, zirve, dalış, Boğaz'da gün
// batımı, kumsal, çay-simit, kahve-gazete, düz serim (flat lay), makro, gece fosforu (lume), kutu açılışı, koleksiyon
// tepsisi, yağmurlu pencere, saatçi tezgâhı ve dükkân vitrini. Hepsi bu proje için elle tasarlandı.
// art.js'ten sonra yüklenir ve window.Art'a eklenir.
(function (global) {
  'use strict';
  const Art = global.Art;
  const shade = Art.shade;
  const W = 1000, H = 750;

  // x, y: saatin (kasanın) merkezi; w: saat resminin genişliği (yüksekliği 1.4 katı); rot: derece (saat yönünün tersi +);
  // arm: bilekteyse kolun kalınlığı (kayış bu bandın dışına taşmaz).
  const SPOTS = {
    vitrin: { x: 500, y: 405, w: 220 },
    bilek: { x: 600, y: 400, w: 200, arm: 210 },
    takim: { x: 600, y: 400, w: 200, arm: 210 },
    direksiyon: { x: 560, y: 470, w: 190, arm: 200 },
    zirve: { x: 600, y: 470, w: 190, arm: 200 },
    dalis: { x: 560, y: 420, w: 200, arm: 210 },
    bogaz: { x: 560, y: 590, w: 180, rot: -14 },
    kumsal: { x: 470, y: 470, w: 210, rot: 18 },
    cay: { x: 700, y: 460, w: 200, rot: -10 },
    kahve: { x: 420, y: 440, w: 210, rot: 12 },
    serim: { x: 500, y: 385, w: 210 },
    makro: { x: 500, y: 375, w: 640, rot: -8 },
    fosfor: { x: 500, y: 380, w: 240 },
    kutu: { x: 400, y: 475, w: 160 },
    tepsi: { x: 500, y: 215, w: 150 },
    yagmur: { x: 560, y: 600, w: 180, rot: -8 },
    tezgah: { x: 520, y: 400, w: 220, rot: 6 },
  };
  // Tepsinin bölmeleri (ilki asıl saat)
  const TRAY = [[500, 215], [230, 215], [770, 215], [230, 535], [500, 535], [770, 535]];

  function rnd(seed) {
    let a = seed >>> 0;
    return () => {
      a = (a + 0x6D2B79F5) | 0;
      let t = Math.imul(a ^ (a >>> 15), 1 | a);
      t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }
  const f = n => n.toFixed(1);
  function doc(body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const blur = (id, s) => `<filter id="${id}" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="${s}"/></filter>`;
  const vgrad = (id, stops) => `<linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1">` +
    stops.map(s => `<stop offset="${s[0]}" stop-color="${s[1]}"${s[2] != null ? ` stop-opacity="${s[2]}"` : ''}/>`).join('') + '</linearGradient>';
  const hgrad = (id, stops) => `<linearGradient id="${id}" x1="0" y1="0" x2="1" y2="0">` +
    stops.map(s => `<stop offset="${s[0]}" stop-color="${s[1]}"${s[2] != null ? ` stop-opacity="${s[2]}"` : ''}/>`).join('') + '</linearGradient>';
  const rgrad = (id, stops, cx, cy, r) => `<radialGradient id="${id}" cx="${cx || 0.5}" cy="${cy || 0.5}" r="${r || 0.5}">` +
    stops.map(s => `<stop offset="${s[0]}" stop-color="${s[1]}"${s[2] != null ? ` stop-opacity="${s[2]}"` : ''}/>`).join('') + '</radialGradient>';
  // Köşeleri karartan vinyet (fotoğraf havası)
  const VIGNETTE_DEF = rgrad('vig', [[0.55, '#000', 0], [1, '#000', 0.55]], 0.5, 0.5, 0.75);
  const vignette = (op) => `<rect width="${W}" height="${H}" fill="url(#vig)" opacity="${op == null ? 1 : op}"/>`;

  /** Bulanık ışık lekeleri (arka plan bokeh). */
  function bokeh(r, n, colors, x0, y0, x1, y1, rMin, rMax, op) {
    let b = '';
    for (let i = 0; i < n; i++) {
      const c = colors[Math.floor(r() * colors.length)];
      b += `<circle cx="${f(x0 + r() * (x1 - x0))}" cy="${f(y0 + r() * (y1 - y0))}" r="${f(rMin + r() * (rMax - rMin))}" fill="${c}" opacity="${f(op * (0.4 + r() * 0.6))}"/>`;
    }
    return b;
  }

  /** Ahşap masa (yatay tahtalar). */
  function wood(r, base, y0, y1, plank) {
    let b = `<rect x="0" y="${y0}" width="${W}" height="${y1 - y0}" fill="${base}"/>`;
    for (let y = y0, i = 0; y < y1; y += plank, i++) {
      const c = shade(base, (r() - 0.5) * 0.18);
      b += `<rect x="0" y="${y}" width="${W}" height="${plank}" fill="${c}"/>`;
      for (let k = 0; k < 5; k++) {
        const yy = y + 6 + r() * (plank - 12);
        b += `<path d="M0 ${f(yy)} Q${f(250 + r() * 200)} ${f(yy + (r() - 0.5) * 14)} ${f(500 + r() * 100)} ${f(yy)} T${W} ${f(yy + (r() - 0.5) * 10)}" ` +
          `stroke="${shade(base, -0.25)}" stroke-width="${f(1 + r() * 2)}" fill="none" opacity="0.35"/>`;
      }
      b += `<rect x="0" y="${y + plank - 3}" width="${W}" height="3" fill="${shade(base, -0.45)}" opacity="0.6"/>`;
    }
    return b;
  }

  /**
   * Yatay ön kol ve el (soldan gelir, el sağda yumruk). cy: kolun ortası, h: bilek kalınlığı (saatin durduğu yer).
   * Kol, saatin olduğu bölgede tam h kalınlığındadır; sola doğru hafifçe kalınlaşır.
   */
  function arm(id, cy, h, skin, handX, opt) {
    opt = opt || {};
    const dark = shade(skin, -0.28), light = shade(skin, 0.12);
    const defs = vgrad(id + 'g', [[0, dark], [0.22, skin], [0.5, light], [0.78, skin], [1, dark]]) +
      vgrad(id + 'h', [[0, shade(skin, -0.22)], [0.4, shade(skin, 0.08)], [1, shade(skin, -0.3)]]);
    const t = cy - h / 2, b = cy + h / 2;
    const wrist = handX - 40;
    let s = '';
    // Ön kol: x=0'dan bileğe
    s += `<path d="M-20 ${f(t - h * 0.08)} C 200 ${f(t - h * 0.06)} 380 ${f(t)} ${wrist} ${f(t + 2)} L ${wrist} ${f(b - 2)} C 380 ${f(b)} 200 ${f(b + h * 0.08)} -20 ${f(b + h * 0.1)} Z" fill="url(#${id}g)"/>`;
    // El: avucun sırtı, parmak boğumları ve kıvrık parmaklar (yumruk)
    const hx = handX, ht = t - h * 0.06, hb = b + h * 0.12;
    s += `<path d="M ${wrist - 10} ${f(t + 4)} C ${hx - 10} ${f(ht - 6)} ${hx + 110} ${f(ht - 14)} ${hx + 150} ${f(ht + 30)} ` +
      `C ${hx + 178} ${f(ht + 70)} ${hx + 176} ${f(hb - 60)} ${hx + 150} ${f(hb - 20)} C ${hx + 120} ${f(hb + 8)} ${hx + 20} ${f(hb + 4)} ${wrist - 10} ${f(b - 4)} Z" fill="url(#${id}h)"/>`;
    // Parmaklar (yumruk: dört boğum sağ kenarda)
    for (let i = 0; i < 4; i++) {
      const fy = ht + 34 + i * (hb - ht - 60) / 3.2;
      s += `<ellipse cx="${hx + 152}" cy="${f(fy)}" rx="30" ry="${f(h * 0.13)}" fill="${shade(skin, -0.08 - i * 0.03)}"/>` +
        `<ellipse cx="${hx + 162}" cy="${f(fy - 6)}" rx="12" ry="${f(h * 0.05)}" fill="${light}" opacity="0.55"/>` +
        `<path d="M ${hx + 126} ${f(fy - h * 0.1)} Q ${hx + 140} ${f(fy)} ${hx + 126} ${f(fy + h * 0.1)}" stroke="${dark}" stroke-width="3" fill="none" opacity="0.5"/>`;
    }
    // Başparmak (üst kenarda ileri uzanır)
    s += `<path d="M ${hx + 10} ${f(ht + 6)} C ${hx + 60} ${f(ht - 34)} ${hx + 150} ${f(ht - 28)} ${hx + 188} ${f(ht - 6)} C ${hx + 196} ${f(ht + 6)} ${hx + 186} ${f(ht + 18)} ${hx + 170} ${f(ht + 16)} ` +
      `C ${hx + 120} ${f(ht + 6)} ${hx + 70} ${f(ht + 20)} ${hx + 30} ${f(ht + 30)} Z" fill="${shade(skin, 0.04)}"/>` +
      `<ellipse cx="${hx + 182}" cy="${f(ht - 2)}" rx="10" ry="7" fill="${shade(skin, 0.25)}" opacity="0.7"/>`;
    // Bilek kemiği ışığı, el sırtı damarı
    s += `<ellipse cx="${wrist - 4}" cy="${f(t + h * 0.22)}" rx="16" ry="9" fill="${light}" opacity="0.5"/>` +
      `<path d="M ${wrist + 20} ${f(cy - 8)} Q ${hx + 60} ${f(cy - 30)} ${hx + 110} ${f(cy - 18)}" stroke="${dark}" stroke-width="3" fill="none" opacity="0.25"/>`;
    // Kol kılları / doku
    if (opt.hair) {
      const r = rnd(opt.hair);
      for (let i = 0; i < 70; i++) {
        const x = 330 + r() * (wrist - 380), y = t + 10 + r() * (h - 20);
        s += `<path d="M ${f(x)} ${f(y)} l ${f(8 + r() * 6)} ${f(-2 + r() * 4)}" stroke="${shade(skin, -0.5)}" stroke-width="1.2" opacity="0.35"/>`;
      }
    }
    return { defs, svg: s };
  }

  /** Kol yeni: soldan x1'e kadar örter. kind: knit (örgü kazak), suit (takım + manşet), jacket (mont), denim, neoprene. */
  function sleeve(id, cy, h, x1, color, kind) {
    const t = cy - h * 0.66, b = cy + h * 0.66;
    let defs = vgrad(id, [[0, shade(color, -0.35)], [0.3, color], [0.55, shade(color, 0.12)], [0.8, color], [1, shade(color, -0.4)]]);
    let s = `<path d="M-30 ${f(t - 20)} L ${x1 - 30} ${f(t)} Q ${x1 + 8} ${f(t + 4)} ${x1} ${f(cy)} Q ${x1 + 8} ${f(b - 4)} ${x1 - 30} ${f(b)} L -30 ${f(b + 20)} Z" fill="url(#${id})"/>`;
    if (kind === 'knit') {
      // örgü dokusu ve lastikli ağız
      for (let x = 10; x < x1 - 70; x += 26)
        s += `<path d="M ${x} ${f(t + 6)} Q ${x + 8} ${f(cy)} ${x} ${f(b - 6)}" stroke="${shade(color, -0.2)}" stroke-width="6" fill="none" opacity="0.35"/>`;
      for (let x = x1 - 70; x < x1 - 4; x += 11)
        s += `<rect x="${x}" y="${f(t + 4)}" width="5" height="${f(b - t - 8)}" rx="2" fill="${shade(color, -0.22)}" opacity="0.55"/>`;
    } else if (kind === 'suit') {
      // takım elbise kolu, altta beyaz gömlek manşeti ve kol düğmesi
      s += `<path d="M ${x1 - 120} ${f(t + 10)} Q ${x1 - 100} ${f(cy)} ${x1 - 120} ${f(b - 10)}" stroke="${shade(color, -0.3)}" stroke-width="3" fill="none" opacity="0.5"/>`;
      for (let i = 0; i < 3; i++) s += `<circle cx="${x1 - 50 - i * 26}" cy="${f(b - 22)}" r="8" fill="${shade(color, -0.5)}"/>`;
    } else if (kind === 'jacket') {
      // teknik mont: dikiş çizgisi, cırt cırtlı kol ağzı
      s += `<path d="M -30 ${f(cy - 10)} L ${x1 - 60} ${f(cy - 6)}" stroke="${shade(color, -0.3)}" stroke-width="3" stroke-dasharray="10 7" opacity="0.6"/>` +
        `<rect x="${x1 - 64}" y="${f(t + 2)}" width="52" height="${f(b - t - 4)}" rx="10" fill="${shade(color, -0.25)}"/>` +
        `<rect x="${x1 - 56}" y="${f(t + 14)}" width="36" height="${f(h * 0.4)}" rx="6" fill="#2A2A2A" opacity="0.8"/>`;
      for (let x = 20; x < x1 - 90; x += 90) s += `<path d="M ${x} ${f(t + 4)} Q ${x + 30} ${f(cy)} ${x + 10} ${f(b - 4)}" stroke="${shade(color, -0.25)}" stroke-width="5" fill="none" opacity="0.4"/>`;
    } else if (kind === 'denim') {
      s += `<rect x="${x1 - 60}" y="${f(t + 2)}" width="44" height="${f(b - t - 4)}" rx="8" fill="${shade(color, -0.15)}"/>` +
        `<path d="M ${x1 - 60} ${f(t + 10)} L ${x1 - 60} ${f(b - 10)} M ${x1 - 16} ${f(t + 10)} L ${x1 - 16} ${f(b - 10)}" stroke="#D9A441" stroke-width="2" stroke-dasharray="6 5" opacity="0.8"/>` +
        `<circle cx="${x1 - 38}" cy="${f(b - 26)}" r="9" fill="#B8863A"/>`;
    } else if (kind === 'neoprene') {
      s += `<rect x="${x1 - 54}" y="${f(t + 2)}" width="40" height="${f(b - t - 4)}" rx="8" fill="${shade(color, 0.1)}"/>` +
        `<path d="M -30 ${f(cy + h * 0.2)} L ${x1 - 54} ${f(cy + h * 0.24)}" stroke="#2AA7D8" stroke-width="10" opacity="0.9"/>`;
    }
    return { defs, svg: s };
  }

  /** Gömlek manşeti (takım elbise kolunun ucunda). */
  function cuff(cy, h, x0, x1) {
    const t = cy - h * 0.6, b = cy + h * 0.6;
    return `<path d="M ${x0} ${f(t)} L ${x1 - 14} ${f(t + 6)} Q ${x1 + 6} ${f(cy)} ${x1 - 14} ${f(b - 6)} L ${x0} ${f(b)} Z" fill="#F4F4F2"/>` +
      `<path d="M ${x0} ${f(t)} L ${x1 - 14} ${f(t + 6)} Q ${x1 + 6} ${f(cy)} ${x1 - 14} ${f(b - 6)} L ${x0} ${f(b)}" stroke="#C9CCD2" stroke-width="3" fill="none"/>` +
      `<rect x="${x0 + 20}" y="${f(cy + h * 0.2)}" width="26" height="22" rx="4" fill="#C9CED6" stroke="#8C939E" stroke-width="2"/>` +
      `<rect x="${x0 + 26}" y="${f(cy + h * 0.2 + 6)}" width="14" height="10" rx="2" fill="#2B4A7A"/>`;
  }

  /** Bilek çekimi sahnesinin ortak parçası: arka plan + kol + kol yeni. */
  function wristScene(bg, bgDefs, spot, skin, sleeveColor, kind, extraFront, hair) {
    const a = arm('arm', spot.y, spot.arm, skin, spot.x + 120, { hair });
    const sl = sleeve('slv', spot.y, spot.arm, spot.x - 130, sleeveColor, kind);
    let body = bg + a.svg + sl.svg;
    if (kind === 'suit') body += cuff(spot.y, spot.arm, spot.x - 190, spot.x - 110);
    body += extraFront || '';
    return doc(body + vignette(0.8), bgDefs + a.defs + sl.defs + VIGNETTE_DEF);
  }

  // ------------------------------------------------------------------
  //  Sahneler
  // ------------------------------------------------------------------

  function sceneVitrin() {
    const r = rnd(11);
    const defs = rgrad('vel', [[0, '#7A2338'], [1, '#2E0A14']], 0.5, 0.35, 0.8) + blur('b8', 8) +
      vgrad('glass', [[0, '#FFFFFF', 0.5], [1, '#FFFFFF', 0.08]]) + rgrad('spot', [[0, '#FFE9B8', 0.55], [1, '#FFE9B8', 0]]);
    let b = `<rect width="${W}" height="${H}" fill="url(#vel)"/>`;
    b += `<g filter="url(#b8)">${bokeh(r, 14, ['#FFD27A', '#FFFFFF', '#F4A261'], 0, 0, W, 260, 10, 40, 0.35)}</g>`;
    b += `<ellipse cx="500" cy="300" rx="380" ry="360" fill="url(#spot)"/>`;
    // cam raf ve akrilik stand
    b += `<rect x="60" y="600" width="880" height="20" rx="4" fill="url(#glass)"/><rect x="60" y="618" width="880" height="6" fill="#000" opacity="0.25"/>`;
    b += `<path d="M 420 600 L 440 470 Q 500 455 560 470 L 580 600 Z" fill="#FFFFFF" opacity="0.18"/>` +
      `<path d="M 440 470 Q 500 455 560 470" stroke="#FFFFFF" stroke-width="3" fill="none" opacity="0.5"/>`;
    // fiyat kartı
    b += `<g transform="rotate(-6 790 540)"><rect x="720" y="500" width="150" height="90" rx="8" fill="#F6EFDF"/>` +
      `<rect x="730" y="512" width="90" height="10" rx="4" fill="#8C7A5A" opacity="0.6"/><rect x="730" y="532" width="120" height="14" rx="4" fill="#3A2A1A" opacity="0.8"/>` +
      `<rect x="730" y="556" width="70" height="10" rx="4" fill="#8C7A5A" opacity="0.5"/></g>`;
    // camdaki yansımalar
    b += `<path d="M 80 0 L 220 0 L 40 750 L -100 750 Z" fill="#FFFFFF" opacity="0.06"/><path d="M 760 0 L 820 0 L 640 750 L 580 750 Z" fill="#FFFFFF" opacity="0.05"/>`;
    return doc(b + vignette(0.7), defs + VIGNETTE_DEF);
  }

  function sceneBilek() {
    const r = rnd(21);
    const s = SPOTS.bilek;
    const defs = blur('b6', 6) + blur('b14', 14) + vgrad('wall', [[0, '#E8DCC8'], [1, '#CDBB9E']]);
    let bg = `<rect width="${W}" height="${H}" fill="url(#wall)"/>`;
    bg += `<g filter="url(#b6)">${wood(r, '#8A5A36', 180, H, 95)}</g>`;
    // bulanık kahve fincanı ve bitki
    bg += `<g filter="url(#b14)"><ellipse cx="860" cy="150" rx="110" ry="60" fill="#F2EEE6"/><ellipse cx="860" cy="140" rx="80" ry="38" fill="#5A3A22"/>` +
      `<ellipse cx="120" cy="90" rx="160" ry="90" fill="#3E7A42" opacity="0.8"/><ellipse cx="60" cy="160" rx="90" ry="60" fill="#56914F" opacity="0.7"/></g>`;
    return wristScene(bg, defs, s, '#D9A27A', '#C9962E', 'knit', '', 31);
  }

  function sceneTakim() {
    const r = rnd(22);
    const s = SPOTS.takim;
    const defs = blur('b5', 5) + blur('b12', 12) + vgrad('desk', [[0, '#3B2418'], [1, '#22140D']]);
    let bg = `<rect width="${W}" height="${H}" fill="url(#desk)"/>`;
    bg += `<g filter="url(#b5)">${wood(r, '#3E2619', 0, H, 120)}</g>`;
    // deri sümen, kâğıtlar, dolma kalem (bulanık)
    bg += `<g filter="url(#b12)"><rect x="560" y="40" width="460" height="200" rx="10" fill="#1E3A2E"/>` +
      `<rect x="640" y="70" width="300" height="150" fill="#EFEBE2" transform="rotate(-5 790 145)"/>` +
      `<rect x="40" y="560" width="300" height="230" fill="#F1EDE4" transform="rotate(8 190 670)"/></g>` +
      `<g transform="rotate(-20 220 640)"><rect x="80" y="630" width="280" height="22" rx="11" fill="#141414"/><rect x="300" y="628" width="70" height="26" rx="8" fill="#C9A24A"/>` +
      `<path d="M 360 632 L 410 641 L 360 650 Z" fill="#C9A24A"/></g>`;
    return wristScene(bg, defs, s, '#E6B894', '#1F2B44', 'suit', '', 0);
  }

  function sceneDireksiyon() {
    const r = rnd(23);
    const s = SPOTS.direksiyon;
    const defs = blur('b10', 10) + blur('b4', 4) + vgrad('sky', [[0, '#7FB6E6'], [1, '#CDE5F2']]) +
      rgrad('rim', [[0.86, '#2A2A2C'], [0.93, '#3C3C40'], [1, '#1A1A1C']], 0.5, 0.5, 0.5);
    let bg = `<rect width="${W}" height="${H}" fill="url(#sky)"/>`;
    // ön camdan görünen sahil yolu ve deniz (bulanık)
    bg += `<g filter="url(#b10)"><rect x="0" y="150" width="${W}" height="120" fill="#2F7FB0"/><path d="M 0 270 L 1000 230 L 1000 330 L 0 330 Z" fill="#6E6E70"/>` +
      `<path d="M 600 160 L 760 110 L 900 150 L 1000 120 L 1000 170 L 600 170 Z" fill="#5C7F5A"/></g>`;
    // gösterge paneli
    bg += `<path d="M 0 300 Q 500 250 1000 300 L 1000 750 L 0 750 Z" fill="#1C1C1E"/>` +
      `<path d="M 0 300 Q 500 250 1000 300" stroke="#3A3A3E" stroke-width="6" fill="none"/>`;
    bg += `<g filter="url(#b4)"><circle cx="230" cy="380" r="70" fill="#0E0E10" stroke="#5A5A60" stroke-width="5"/><circle cx="380" cy="370" r="60" fill="#0E0E10" stroke="#5A5A60" stroke-width="5"/>` +
      `<path d="M 230 380 L 270 340" stroke="#FF6A3D" stroke-width="5"/><path d="M 380 370 L 350 330" stroke="#FF6A3D" stroke-width="5"/></g>`;
    // direksiyon: merkez (300, 640), yarıçap 500 halka; sağ kenarı x≈790'da dikey
    bg += `<circle cx="300" cy="640" r="500" fill="none" stroke="url(#rim)" stroke-width="70"/>` +
      `<circle cx="300" cy="640" r="500" fill="none" stroke="#4A4A50" stroke-width="3" opacity="0.6" stroke-dasharray="4 10"/>` +
      `<path d="M 300 640 L 760 560 L 770 620 L 300 700 Z" fill="#232326"/><circle cx="300" cy="660" r="120" fill="#28282B"/>`;
    const handFront = '';
    return wristScene(bg, defs, s, '#C98E66', '#3D5A80', 'denim', handFront, 0);
  }

  function sceneZirve() {
    const r = rnd(24);
    const s = SPOTS.zirve;
    const defs = blur('b3', 3) + vgrad('sky', [[0, '#3C7BC6'], [0.7, '#A9D2F0'], [1, '#E3F1F9']]);
    let bg = `<rect width="${W}" height="${H}" fill="url(#sky)"/>`;
    bg += `<ellipse cx="820" cy="90" rx="60" ry="60" fill="#FFF7D6" opacity="0.9"/>`;
    bg += `<g filter="url(#b3)">`;
    // uzak dağlar (karlı)
    bg += `<path d="M 0 360 L 140 210 L 230 280 L 380 140 L 520 300 L 640 190 L 800 320 L 900 230 L 1000 300 L 1000 750 L 0 750 Z" fill="#7C8FA8"/>` +
      `<path d="M 380 140 L 430 200 L 400 196 L 380 220 L 350 190 L 330 200 Z M 140 210 L 180 252 L 150 248 L 120 236 Z M 640 190 L 690 240 L 660 236 L 625 215 Z" fill="#F4F7FB"/>`;
    bg += `<path d="M 0 470 L 180 380 L 330 440 L 520 360 L 700 450 L 860 390 L 1000 440 L 1000 750 L 0 750 Z" fill="#4E6A58"/>`;
    for (let i = 0; i < 26; i++) {
      const x = r() * W, y = 470 + r() * 120, h = 50 + r() * 60;
      bg += `<path d="M ${f(x)} ${f(y - h)} L ${f(x + h * 0.3)} ${f(y)} L ${f(x - h * 0.3)} ${f(y)} Z" fill="#2D4A36"/>`;
    }
    bg += `<path d="M 0 600 L 300 560 L 600 620 L 1000 570 L 1000 750 L 0 750 Z" fill="#6B6255"/></g>`;
    return wristScene(bg, defs, s, '#B9825C', '#E2672B', 'jacket', '', 0);
  }

  function sceneDalis() {
    const r = rnd(25);
    const s = SPOTS.dalis;
    const defs = vgrad('sea', [[0, '#3BB3C9'], [0.5, '#1B6C9A'], [1, '#0C2F55']]) + blur('b6', 6) +
      vgrad('ray', [[0, '#FFFFFF', 0.35], [1, '#FFFFFF', 0]]);
    let bg = `<rect width="${W}" height="${H}" fill="url(#sea)"/>`;
    for (let i = 0; i < 6; i++) {
      const x = 80 + i * 170 + r() * 40;
      bg += `<path d="M ${f(x)} 0 L ${f(x + 60)} 0 L ${f(x - 80)} 750 L ${f(x - 160)} 750 Z" fill="url(#ray)" opacity="0.5"/>`;
    }
    bg += `<g filter="url(#b6)"><path d="M 0 640 Q 250 600 500 650 T 1000 630 L 1000 750 L 0 750 Z" fill="#D8C79A"/>` +
      `<path d="M 760 640 q 20 -90 40 -10 q 20 -110 40 0 q 30 -80 30 10 Z" fill="#E0705A"/><path d="M 120 650 q 10 -70 30 0 q 20 -60 30 0 Z" fill="#B65CC2"/>`;
    // balıklar
    for (let i = 0; i < 7; i++) {
      const x = 80 + r() * 840, y = 60 + r() * 220, k = 0.6 + r() * 0.8;
      bg += `<g transform="translate(${f(x)} ${f(y)}) scale(${f(k)})"><ellipse cx="0" cy="0" rx="34" ry="14" fill="#F2C14E"/><path d="M 30 0 L 52 -14 L 52 14 Z" fill="#F2C14E"/>` +
        `<circle cx="-20" cy="-3" r="3" fill="#1A1A1A"/><path d="M -6 -13 L -6 13" stroke="#FFFFFF" stroke-width="5" opacity="0.8"/></g>`;
    }
    bg += `</g>`;
    // kabarcıklar
    let front = '';
    for (let i = 0; i < 26; i++) {
      const x = 640 + r() * 300, y = 40 + r() * 640, rr = 4 + r() * 14;
      front += `<circle cx="${f(x)}" cy="${f(y)}" r="${f(rr)}" fill="#FFFFFF" fill-opacity="0.12" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2"/>`;
    }
    const svgText = wristScene(bg, defs, s, '#C79A82', '#16181C', 'neoprene', front, 0);
    // su altında her şey biraz mavi
    return svgText.replace('</svg>', `<rect width="${W}" height="${H}" fill="#1B6C9A" opacity="0.14"/></svg>`);
  }

  function sceneBogaz() {
    const r = rnd(26);
    const defs = vgrad('sky', [[0, '#2B2A5A'], [0.45, '#C45C6A'], [0.8, '#F49A5D'], [1, '#FFD38A']]) +
      vgrad('sea', [[0, '#E0895E'], [0.5, '#5A3D5E'], [1, '#2A2342']]) + blur('b2', 2) + blur('b4', 4) +
      vgrad('stone', [[0, '#C9A27A'], [1, '#7E5F45']]);
    let b = `<rect width="${W}" height="330" fill="url(#sky)"/><rect y="330" width="${W}" height="160" fill="url(#sea)"/>`;
    b += `<circle cx="640" cy="330" r="54" fill="#FFE2A0"/>`;
    for (let i = 0; i < 9; i++) b += `<rect x="${f(600 + (r() - 0.5) * 40)}" y="${f(340 + i * 14)}" width="${f(80 - i * 6)}" height="4" rx="2" fill="#FFD38A" opacity="${f(0.7 - i * 0.06)}"/>`;
    b += `<g filter="url(#b2)">`;
    // karşı kıyı: kubbeler ve minareler
    b += `<path d="M 0 330 L 0 296 L 60 290 L 70 300 L 120 296 Q 150 262 180 296 L 220 300 L 260 292 L 300 304 L 420 306 L 420 330 Z" fill="#2B1E33"/>` +
      `<rect x="96" y="240" width="7" height="60" fill="#2B1E33"/><path d="M 96 240 L 99.5 226 L 103 240 Z" fill="#2B1E33"/>` +
      `<rect x="200" y="250" width="7" height="52" fill="#2B1E33"/><path d="M 200 250 L 203.5 236 L 207 250 Z" fill="#2B1E33"/>` +
      `<path d="M 700 330 L 700 310 L 800 306 L 880 298 L 1000 302 L 1000 330 Z" fill="#2B1E33"/>`;
    // asma köprü
    b += `<rect x="300" y="170" width="14" height="150" fill="#2B1E33"/><rect x="820" y="170" width="14" height="150" fill="#2B1E33"/>` +
      `<path d="M 160 290 Q 230 260 307 172 Q 570 300 827 172 Q 900 250 1000 280" stroke="#2B1E33" stroke-width="5" fill="none"/>` +
      `<rect x="150" y="282" width="860" height="9" fill="#2B1E33"/>`;
    for (let x = 330; x < 810; x += 22) {
      const y = 172 + 128 * (1 - Math.pow((x - 567) / 260, 2));
      b += `<path d="M ${x} ${f(y)} L ${x} 284" stroke="#2B1E33" stroke-width="1.5"/>`;
    }
    b += `</g>`;
    // martılar
    for (let i = 0; i < 4; i++) {
      const x = 120 + r() * 700, y = 60 + r() * 120;
      b += `<path d="M ${f(x)} ${f(y)} q 12 -10 24 0 q 12 -10 24 0" stroke="#2B1E33" stroke-width="3" fill="none"/>`;
    }
    // vapur
    b += `<g filter="url(#b2)"><path d="M 420 380 L 560 380 L 545 398 L 434 398 Z" fill="#1E1626"/><rect x="450" y="364" width="80" height="16" fill="#1E1626"/><rect x="484" y="350" width="10" height="16" fill="#1E1626"/></g>`;
    // taş korkuluk (ön planda, yukarıdan)
    b += `<rect y="470" width="${W}" height="280" fill="url(#stone)"/>`;
    for (let x = -60, i = 0; x < W; x += 230, i++) {
      b += `<rect x="${x + (i % 2) * 60}" y="470" width="228" height="140" fill="${shade('#B08A64', (r() - 0.5) * 0.2)}" stroke="#6E5038" stroke-width="3"/>`;
      b += `<rect x="${x + 110}" y="610" width="228" height="140" fill="${shade('#9C7756', (r() - 0.5) * 0.2)}" stroke="#6E5038" stroke-width="3"/>`;
    }
    for (let i = 0; i < 160; i++) b += `<circle cx="${f(r() * W)}" cy="${f(475 + r() * 270)}" r="${f(1 + r() * 2.5)}" fill="#5A4030" opacity="0.35"/>`;
    b += `<rect y="470" width="${W}" height="14" fill="#FFD38A" opacity="0.35"/>`;
    // çay bardağı (korkulukta)
    b += `<g transform="translate(860 560)"><ellipse cx="0" cy="70" rx="56" ry="16" fill="#8E2A22"/><path d="M -24 -40 Q -34 10 -18 56 L 18 56 Q 34 10 24 -40 Z" fill="#A8361E" opacity="0.85"/>` +
      `<path d="M -24 -40 Q -34 10 -18 56 L 18 56 Q 34 10 24 -40 Z" fill="none" stroke="#FFFFFF" stroke-width="3" opacity="0.6"/><ellipse cx="0" cy="-40" rx="24" ry="6" fill="#FFFFFF" opacity="0.5"/></g>`;
    return doc(b + vignette(0.6), defs + VIGNETTE_DEF);
  }

  function sceneKumsal() {
    const r = rnd(27);
    const defs = vgrad('sea', [[0, '#1B8DB0'], [1, '#5CD0D6']]) + vgrad('sand', [[0, '#F2DDB0'], [1, '#E3C48E']]) + blur('b3', 3);
    let b = `<rect width="${W}" height="230" fill="url(#sea)"/><rect y="200" width="${W}" height="550" fill="url(#sand)"/>`;
    b += `<path d="M 0 210 Q 120 180 250 214 T 500 206 T 760 216 T 1000 204 L 1000 240 Q 860 260 700 236 T 400 246 T 0 236 Z" fill="#FFFFFF" opacity="0.85"/>`;
    b += `<path d="M 0 236 Q 200 262 420 244 T 1000 250 L 1000 268 Q 700 290 400 270 T 0 264 Z" fill="#E8D2A0" opacity="0.7"/>`;
    for (let i = 0; i < 400; i++) b += `<circle cx="${f(r() * W)}" cy="${f(260 + r() * 490)}" r="${f(0.8 + r() * 1.6)}" fill="${r() < 0.5 ? '#C9A56A' : '#FFF6DC'}" opacity="0.6"/>`;
    // çizgili havlu
    let towel = '';
    const cols = ['#E8574A', '#F4F1EA', '#2E7DBF', '#F4F1EA'];
    for (let i = 0; i < 12; i++) towel += `<rect x="${200 + i * 50}" y="0" width="50" height="560" fill="${cols[i % 4]}"/>`;
    b += `<g transform="rotate(-8 500 500) translate(0 250)">${towel}<rect x="200" y="0" width="600" height="560" fill="none" stroke="#000" stroke-opacity="0.12" stroke-width="4"/>` +
      `<path d="M 200 560 l 10 20 l 10 -20 l 10 20 l 10 -20 l 10 20" stroke="#F4F1EA" stroke-width="3" fill="none"/></g>`;
    // güneş gözlüğü, deniz kabuğu
    b += `<g transform="rotate(-20 790 330)"><circle cx="760" cy="330" r="44" fill="#1E1E22"/><circle cx="860" cy="330" r="44" fill="#1E1E22"/>` +
      `<path d="M 804 326 Q 810 314 816 326" stroke="#C9A24A" stroke-width="6" fill="none"/><path d="M 716 320 L 660 300 M 904 320 L 960 300" stroke="#C9A24A" stroke-width="6"/>` +
      `<ellipse cx="748" cy="316" rx="14" ry="8" fill="#FFFFFF" opacity="0.35"/><ellipse cx="848" cy="316" rx="14" ry="8" fill="#FFFFFF" opacity="0.35"/></g>`;
    b += `<g transform="translate(150 640)"><path d="M 0 0 Q 30 -50 60 0 Z" fill="#F7D8C4"/><path d="M 10 0 L 30 -36 M 30 0 L 30 -40 M 50 0 L 30 -36" stroke="#D9A58A" stroke-width="3"/></g>`;
    // su damlaları (havluda)
    for (let i = 0; i < 10; i++) b += `<circle cx="${f(330 + r() * 340)}" cy="${f(380 + r() * 220)}" r="${f(3 + r() * 5)}" fill="#FFFFFF" opacity="0.5"/>`;
    return doc(b + vignette(0.5), defs + VIGNETTE_DEF);
  }

  /** Yukarıdan çay bardağı (ince belli), tabağı ve çay. */
  function teaGlass(cx, cy) {
    return `<circle cx="${cx}" cy="${cy}" r="96" fill="#B3261E"/><circle cx="${cx}" cy="${cy}" r="96" fill="none" stroke="#FFFFFF" stroke-width="8" stroke-dasharray="14 10"/>` +
      `<circle cx="${cx}" cy="${cy}" r="70" fill="#C93A2A"/><circle cx="${cx}" cy="${cy}" r="58" fill="#EADBC8" opacity="0.45"/>` +
      `<circle cx="${cx}" cy="${cy}" r="52" fill="#9A2A12"/><circle cx="${cx}" cy="${cy}" r="44" fill="#B8401C"/>` +
      `<ellipse cx="${cx - 16}" cy="${cy - 18}" rx="18" ry="10" fill="#FFFFFF" opacity="0.35"/>` +
      `<path d="M ${cx + 30} ${cy + 40} L ${cx + 120} ${cy + 110}" stroke="#D9D9DD" stroke-width="7" stroke-linecap="round"/><ellipse cx="${cx + 124}" cy="${cy + 114}" rx="12" ry="8" fill="#D9D9DD"/>`;
  }

  function simit(cx, cy, rr, r) {
    let s = `<circle cx="${cx}" cy="${cy}" r="${rr}" fill="none" stroke="#B8682E" stroke-width="${rr * 0.55}"/>` +
      `<circle cx="${cx}" cy="${cy}" r="${rr}" fill="none" stroke="#D08A42" stroke-width="${rr * 0.3}" opacity="0.7"/>`;
    for (let i = 0; i < 90; i++) {
      const a = r() * Math.PI * 2, d = rr + (r() - 0.5) * rr * 0.5;
      s += `<ellipse cx="${f(cx + Math.cos(a) * d)}" cy="${f(cy + Math.sin(a) * d)}" rx="3" ry="1.6" fill="#F4E2B8" transform="rotate(${f(r() * 180)} ${f(cx + Math.cos(a) * d)} ${f(cy + Math.sin(a) * d)})"/>`;
    }
    return s;
  }

  function sceneCay() {
    const r = rnd(28);
    const defs = blur('b2', 2);
    let b = wood(r, '#A26A3E', 0, H, 125);
    // tabak üstünde simit
    b += `<circle cx="300" cy="420" r="210" fill="#F4F1EA"/><circle cx="300" cy="420" r="190" fill="none" stroke="#2E5E9E" stroke-width="6"/>`;
    b += simit(300, 420, 120, r);
    b += teaGlass(690, 170);
    // kesme şeker
    b += `<rect x="520" y="300" width="40" height="40" rx="5" fill="#FFFFFF" transform="rotate(12 540 320)"/><rect x="560" y="330" width="40" height="40" rx="5" fill="#F7F7F7" transform="rotate(-8 580 350)"/>`;
    // peçete
    b += `<rect x="760" y="560" width="260" height="200" fill="#F2EAD8" transform="rotate(-14 890 660)"/>`;
    return doc(b + vignette(0.55), defs + VIGNETTE_DEF);
  }

  function sceneKahve() {
    const r = rnd(29);
    const defs = blur('b1', 1);
    let b = wood(r, '#4A2E1E', 0, H, 110);
    // gazete
    let paper = `<rect x="0" y="0" width="560" height="640" fill="#ECE8DE"/>` +
      `<text x="24" y="66" font-family="Liberation Serif, serif" font-weight="bold" font-size="54" fill="#1E1E1E">GÜNDEM</text>` +
      `<rect x="24" y="82" width="512" height="4" fill="#1E1E1E"/>`;
    for (let c = 0; c < 3; c++)
      for (let i = 0; i < 26; i++) paper += `<rect x="${24 + c * 176}" y="${110 + i * 20}" width="${f(150 - (i % 5 === 4 ? 60 : r() * 20))}" height="7" fill="#8E8A82" opacity="0.7"/>`;
    paper += `<rect x="200" y="110" width="160" height="120" fill="#B8B2A6"/>`;
    b += `<g transform="translate(160 90) rotate(-6)">${paper}</g>`;
    // Türk kahvesi fincanı (yukarıdan), tabağı, lokum
    b += `<circle cx="820" cy="220" r="110" fill="#F4F1EA"/><circle cx="820" cy="220" r="104" fill="none" stroke="#B8962E" stroke-width="6"/>` +
      `<circle cx="820" cy="220" r="66" fill="#FFFFFF"/><circle cx="820" cy="220" r="60" fill="none" stroke="#B8962E" stroke-width="4"/>` +
      `<circle cx="820" cy="220" r="52" fill="#3A2416"/><circle cx="820" cy="220" r="50" fill="#8A6A4A" opacity="0.55"/>`;
    for (let i = 0; i < 30; i++) b += `<circle cx="${f(820 + (r() - 0.5) * 80)}" cy="${f(220 + (r() - 0.5) * 80)}" r="${f(1 + r() * 3)}" fill="#C8A57E" opacity="0.6"/>`;
    b += `<path d="M 886 220 Q 916 220 916 238 Q 916 256 886 252" stroke="#FFFFFF" stroke-width="12" fill="none"/>`;
    for (let i = 0; i < 4; i++) {
      const x = 760 + (i % 2) * 70, y = 520 + Math.floor(i / 2) * 70;
      b += `<rect x="${x}" y="${y}" width="56" height="56" rx="8" fill="#E89AB0" transform="rotate(${f((r() - 0.5) * 30)} ${x + 28} ${y + 28})"/>` +
        `<rect x="${x}" y="${y}" width="56" height="56" rx="8" fill="#FFFFFF" opacity="0.45" transform="rotate(${f((r() - 0.5) * 30)} ${x + 28} ${y + 28})"/>`;
    }
    return doc(b + vignette(0.6), defs + VIGNETTE_DEF);
  }

  function sceneSerim() {
    const r = rnd(30);
    const defs = vgrad('lin', [[0, '#E9E1D3'], [1, '#DCD2C0']]);
    let b = `<rect width="${W}" height="${H}" fill="url(#lin)"/>`;
    for (let i = 0; i < 260; i++) b += `<rect x="${f(r() * W)}" y="${f(r() * H)}" width="${f(20 + r() * 60)}" height="1.4" fill="#BFB29C" opacity="0.4"/>`;
    // cüzdan (sol üst)
    b += `<g transform="rotate(-12 180 150)"><rect x="70" y="80" width="230" height="160" rx="14" fill="#7A4A2A"/><rect x="70" y="80" width="230" height="160" rx="14" fill="none" stroke="#C9965E" stroke-width="3" stroke-dasharray="8 6"/>` +
      `<rect x="110" y="70" width="150" height="40" rx="6" fill="#2E6E9E"/></g>`;
    // güneş gözlüğü (sağ üst)
    b += `<g transform="rotate(14 820 140)"><circle cx="760" cy="140" r="56" fill="#2A2420"/><circle cx="890" cy="140" r="56" fill="#2A2420"/>` +
      `<path d="M 814 132 Q 825 116 836 132" stroke="#8C6A3E" stroke-width="8" fill="none"/><ellipse cx="744" cy="122" rx="18" ry="10" fill="#FFFFFF" opacity="0.3"/><ellipse cx="874" cy="122" rx="18" ry="10" fill="#FFFFFF" opacity="0.3"/></g>`;
    // dolma kalem (sol alt), defter (sağ alt), anahtar, parfüm
    b += `<g transform="rotate(32 200 600)"><rect x="60" y="590" width="300" height="24" rx="12" fill="#1A1A1A"/><rect x="290" y="588" width="16" height="28" fill="#C9A24A"/><path d="M 360 594 L 410 602 L 360 610 Z" fill="#C9A24A"/></g>`;
    b += `<g transform="rotate(-8 820 600)"><rect x="700" y="500" width="250" height="200" rx="8" fill="#24453A"/><rect x="900" y="500" width="14" height="200" fill="#B8862E"/></g>`;
    b += `<g transform="rotate(20 470 690)"><circle cx="420" cy="690" r="26" fill="none" stroke="#B8B8BE" stroke-width="8"/><rect x="440" y="684" width="90" height="12" rx="4" fill="#C9C9CF"/>` +
      `<path d="M 510 696 l 0 12 l 8 0 l 0 -6 l 8 0 l 0 6" stroke="#C9C9CF" stroke-width="6" fill="none"/></g>`;
    b += `<g transform="translate(100 330)"><rect x="0" y="30" width="90" height="110" rx="14" fill="#E9C46A" opacity="0.85"/><rect x="25" y="0" width="40" height="34" rx="6" fill="#2A2A2A"/></g>`;
    // yumuşak gölgeler
    return doc(b + vignette(0.35), defs + VIGNETTE_DEF);
  }

  function sceneMakro() {
    const r = rnd(31);
    const defs = rgrad('dk', [[0, '#2A2228'], [1, '#0A080A']], 0.5, 0.5, 0.75) + blur('b20', 20);
    let b = `<rect width="${W}" height="${H}" fill="url(#dk)"/>`;
    b += `<g filter="url(#b20)">${bokeh(r, 16, ['#FFB45A', '#FFE3A8', '#8AB6FF'], 0, 0, W, H, 20, 70, 0.35)}</g>`;
    return doc(b + vignette(0.9), defs + VIGNETTE_DEF);
  }

  function sceneFosfor() {
    const r = rnd(32);
    const defs = rgrad('nt', [[0, '#1A2338'], [1, '#05070D']], 0.7, 0.2, 0.9) + blur('b10', 10);
    let b = `<rect width="${W}" height="${H}" fill="url(#nt)"/>`;
    // pencereden ay ışığı
    b += `<g filter="url(#b10)"><rect x="700" y="-20" width="260" height="300" fill="#3A5480" opacity="0.55"/><rect x="826" y="-20" width="10" height="300" fill="#05070D"/>` +
      `<rect x="700" y="130" width="260" height="10" fill="#05070D"/></g>`;
    b += `<path d="M 700 280 L 960 280 L 640 750 L 260 750 Z" fill="#3A5480" opacity="0.12"/>`;
    b += `<g filter="url(#b10)">${bokeh(r, 6, ['#8AF5C0', '#6AA8FF'], 0, 400, 400, 750, 10, 30, 0.15)}</g>`;
    return doc(b + vignette(1), defs + VIGNETTE_DEF);
  }

  function sceneKutu() {
    const r = rnd(33);
    const defs = vgrad('mar', [[0, '#EEECE8'], [1, '#D8D4CC']]) + vgrad('sat', [[0, '#F6EEDB'], [1, '#E2D3B0']]) +
      rgrad('cush', [[0, '#F7EFDC'], [1, '#CDB98E']], 0.5, 0.4, 0.6);
    let b = `<rect width="${W}" height="${H}" fill="url(#mar)"/>`;
    for (let i = 0; i < 9; i++) b += `<path d="M ${f(r() * W)} 0 Q ${f(r() * W)} ${f(r() * H)} ${f(r() * W)} ${H}" stroke="#B9B3A8" stroke-width="${f(1 + r() * 2)}" fill="none" opacity="0.4"/>`;
    // kutu: kapak (üstte, açık) ve gövde
    b += `<rect x="190" y="40" width="420" height="250" rx="16" fill="#1F3D30"/><rect x="214" y="62" width="372" height="206" rx="10" fill="url(#sat)"/>` +
      `<circle cx="400" cy="165" r="36" fill="none" stroke="#B8962E" stroke-width="4"/><path d="M 400 140 L 400 165 L 418 176" stroke="#B8962E" stroke-width="4" fill="none" stroke-linecap="round"/>`;
    b += `<rect x="180" y="300" width="440" height="390" rx="18" fill="#1F3D30"/><rect x="180" y="300" width="440" height="390" rx="18" fill="none" stroke="#B8962E" stroke-width="3"/>` +
      `<rect x="206" y="326" width="388" height="338" rx="10" fill="#E8DCC0"/><ellipse cx="400" cy="485" rx="150" ry="120" fill="url(#cush)"/>` +
      `<path d="M 260 485 Q 400 450 540 485" stroke="#B8A27A" stroke-width="3" fill="none" opacity="0.6"/>`;
    // garanti belgesi ve kitapçık
    b += `<g transform="rotate(8 810 430)"><rect x="690" y="270" width="250" height="330" rx="8" fill="#FBF8F0"/><rect x="690" y="270" width="250" height="60" fill="#1F3D30"/>` +
      `<text x="815" y="310" text-anchor="middle" font-family="Liberation Sans, sans-serif" font-weight="bold" font-size="28" fill="#E2C77A">GARANTİ</text>`;
    for (let i = 0; i < 9; i++) b += `<rect x="712" y="${352 + i * 24}" width="${f(150 + r() * 50)}" height="8" fill="#B8B2A6"/>`;
    b += `<rect x="712" y="560" width="110" height="20" fill="#C9A24A" opacity="0.7"/></g>`;
    b += `<g transform="rotate(-10 820 650)"><rect x="700" y="610" width="240" height="120" rx="6" fill="#E6DCC6"/><path d="M 700 610 L 820 680 L 940 610" stroke="#C9BBA0" stroke-width="3" fill="none"/></g>`;
    return doc(b + vignette(0.35), defs + VIGNETTE_DEF);
  }

  function sceneTepsi() {
    const defs = vgrad('fr', [[0, '#6B4226'], [1, '#3E2414']]) + rgrad('cell', [[0, '#3B1E3A'], [1, '#1E0E1E']], 0.5, 0.4, 0.7);
    let b = `<rect width="${W}" height="${H}" fill="#2A1A10"/><rect x="40" y="40" width="920" height="670" rx="30" fill="url(#fr)"/>`;
    for (const [cx, cy] of TRAY) {
      b += `<rect x="${cx - 125}" y="${cy - 145}" width="250" height="290" rx="22" fill="url(#cell)"/>` +
        `<rect x="${cx - 125}" y="${cy - 145}" width="250" height="290" rx="22" fill="none" stroke="#120812" stroke-width="6" opacity="0.6"/>` +
        `<ellipse cx="${cx}" cy="${cy + 6}" rx="70" ry="90" fill="#4A2A48" opacity="0.6"/>`;
    }
    b += `<rect x="40" y="40" width="920" height="670" rx="30" fill="none" stroke="#8A5A36" stroke-width="6"/>`;
    return doc(b + vignette(0.5), defs + VIGNETTE_DEF);
  }

  function sceneYagmur() {
    const r = rnd(34);
    const defs = vgrad('city', [[0, '#2C3E5A'], [1, '#4A5A70']]) + blur('b16', 16) + vgrad('sill', [[0, '#F2F0EA'], [1, '#C9C6BD']]);
    let b = `<rect width="${W}" height="${H}" fill="url(#city)"/>`;
    b += `<g filter="url(#b16)">${bokeh(r, 30, ['#FFB347', '#FFE08A', '#7FB2FF', '#FF6F61'], 0, 80, W, 480, 14, 46, 0.6)}` +
      `<rect x="80" y="180" width="140" height="320" fill="#1E2A3E"/><rect x="300" y="120" width="180" height="380" fill="#1A2436"/><rect x="620" y="200" width="160" height="300" fill="#1E2A3E"/></g>`;
    // camda damlalar ve süzülen izler
    for (let i = 0; i < 24; i++) {
      const x = r() * W, y = r() * 480, l = 40 + r() * 140;
      b += `<path d="M ${f(x)} ${f(y)} q ${f((r() - 0.5) * 10)} ${f(l / 2)} 0 ${f(l)}" stroke="#DDE8F5" stroke-width="${f(2 + r() * 3)}" fill="none" opacity="0.35"/>`;
    }
    for (let i = 0; i < 70; i++) {
      const x = r() * W, y = r() * 500, rr = 3 + r() * 9;
      b += `<circle cx="${f(x)}" cy="${f(y)}" r="${f(rr)}" fill="#A9C4E2" opacity="0.35"/><circle cx="${f(x - rr * 0.3)}" cy="${f(y - rr * 0.3)}" r="${f(rr * 0.35)}" fill="#FFFFFF" opacity="0.7"/>`;
    }
    // pencere çerçevesi ve denizlik
    b += `<rect x="0" y="0" width="${W}" height="18" fill="#E8E6E0"/><rect x="490" y="0" width="20" height="510" fill="#E8E6E0"/>`;
    b += `<rect x="0" y="500" width="${W}" height="250" fill="url(#sill)"/><rect x="0" y="500" width="${W}" height="10" fill="#FFFFFF"/>`;
    // kitap ve saksı
    b += `<g transform="rotate(-6 200 640)"><rect x="70" y="560" width="270" height="170" rx="6" fill="#7A2E2E"/><rect x="80" y="570" width="250" height="150" rx="4" fill="#F1E9D6"/>` +
      `<rect x="200" y="570" width="6" height="150" fill="#C9BBA0"/></g>`;
    b += `<path d="M 840 540 L 940 540 L 925 640 L 855 640 Z" fill="#C2703D"/><ellipse cx="890" cy="540" rx="52" ry="12" fill="#8A4A26"/>` +
      `<path d="M 890 540 Q 850 470 870 430 M 890 540 Q 900 460 930 440 M 890 540 Q 880 480 900 420" stroke="#3E7A42" stroke-width="10" fill="none" stroke-linecap="round"/>`;
    return doc(b + vignette(0.6), defs + VIGNETTE_DEF);
  }

  function sceneTezgah() {
    const r = rnd(35);
    const defs = vgrad('mat', [[0, '#2F6B4F'], [1, '#24573F']]);
    let b = `<rect width="${W}" height="${H}" fill="url(#mat)"/>`;
    for (let x = 0; x < W; x += 50) b += `<rect x="${x}" y="0" width="1.5" height="${H}" fill="#FFFFFF" opacity="0.07"/>`;
    for (let y = 0; y < H; y += 50) b += `<rect x="0" y="${y}" width="${W}" height="1.5" fill="#FFFFFF" opacity="0.07"/>`;
    // lup
    b += `<g transform="rotate(-24 150 140)"><rect x="90" y="80" width="120" height="120" rx="30" fill="#141414"/><circle cx="150" cy="140" r="40" fill="#3A5A6A"/><circle cx="138" cy="128" r="14" fill="#FFFFFF" opacity="0.4"/></g>`;
    // cımbız ve tornavidalar
    b += `<g transform="rotate(18 180 560)"><path d="M 60 560 L 330 548 L 330 552 L 60 566 Z M 60 566 L 330 562 L 330 566 L 60 572 Z" fill="#C9CDD4"/></g>`;
    const cols = ['#C0392B', '#2E86C1', '#F1C40F', '#27AE60'];
    for (let i = 0; i < 4; i++) b += `<g transform="rotate(${-70 + i * 4} ${830 + i * 34} 560)"><rect x="${790 + i * 34}" y="556" width="90" height="18" rx="6" fill="${cols[i]}"/><rect x="${880 + i * 34}" y="562" width="90" height="6" fill="#C9CDD4"/></g>`;
    // mekanizma ve vida kabı
    b += `<circle cx="840" cy="160" r="90" fill="#B8963E"/><circle cx="840" cy="160" r="90" fill="none" stroke="#7A6022" stroke-width="5"/>`;
    for (let i = 0; i < 5; i++) {
      const x = 800 + r() * 80, y = 120 + r() * 80, rr = 12 + r() * 16;
      b += `<circle cx="${f(x)}" cy="${f(y)}" r="${f(rr)}" fill="#D9B85A" stroke="#7A6022" stroke-width="2" stroke-dasharray="3 2"/>`;
    }
    b += `<circle cx="866" cy="150" r="5" fill="#C0392B"/><circle cx="820" cy="180" r="5" fill="#C0392B"/>`;
    b += `<circle cx="160" cy="400" r="70" fill="#D7DBE0"/><circle cx="160" cy="400" r="58" fill="#EEF1F4"/>`;
    for (let i = 0; i < 14; i++) b += `<circle cx="${f(160 + (r() - 0.5) * 80)}" cy="${f(400 + (r() - 0.5) * 80)}" r="3" fill="#6E747C"/>`;
    b += `<g transform="translate(320 650)"><rect x="0" y="0" width="60" height="70" rx="10" fill="#E6C46A"/><rect x="14" y="-16" width="32" height="20" rx="4" fill="#5A4A2A"/></g>`;
    return doc(b + vignette(0.5), defs + VIGNETTE_DEF);
  }

  const SCENES = {
    vitrin: sceneVitrin, bilek: sceneBilek, takim: sceneTakim, direksiyon: sceneDireksiyon, zirve: sceneZirve,
    dalis: sceneDalis, bogaz: sceneBogaz, kumsal: sceneKumsal, cay: sceneCay, kahve: sceneKahve, serim: sceneSerim,
    makro: sceneMakro, fosfor: sceneFosfor, kutu: sceneKutu, tepsi: sceneTepsi, yagmur: sceneYagmur, tezgah: sceneTezgah,
  };

  function saatgramScene(id) { return SCENES[id](); }

  Object.assign(Art, { saatgramScene, SAATGRAM_SPOTS: SPOTS, SAATGRAM_TRAY: TRAY });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(Object.keys(SCENES).map(id =>
    ({ file: 'Saatgram/' + id, fn: 'saatgramScene', args: [id], w: W, h: H, scale: 1, trim: false, format: 'jpg', bg: '#000000' })));
})(typeof window !== 'undefined' ? window : globalThis);
