// Saatlerin önden çizimi (400 x 560), modele özgü ayrıntılarla.
// Her model katalogdaki "features" kelimeleriyle tarif edilir: kasa biçimi, çerçeve, kadran dokusu, indeksler,
// akrep-yelkovan biçimi, komplikasyonlar ve kayış. Böylece her saat kendi karakterini taşır (ör. Denizaltı'da
// Mercedes akrep ve büyüteçli tarih, Su Toprak'ta dikey çizgili kadran, Deniz Kabuğu'nda lomboz kasa).
// Versene, Cartir ve Ad saatleri art.js'teki önceki çiziciyle çizilmeye devam eder.
// art.js'ten sonra yüklenir ve Art.watch'u değiştirir. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art;
  const legacyWatch = Art.watch;
  const shade = Art.shade, lum = Art.lum;
  const LEGACY_BRANDS = ['Versene', 'Cartir', 'Ad'];

  function rgb(h) { const v = parseInt(h.replace('#', ''), 16); return [(v >> 16) & 255, (v >> 8) & 255, v & 255]; }
  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const SERIF = "font-family=\"Georgia, 'DejaVu Serif', serif\"";
  const f1 = v => (+v).toFixed(1);
  const CX = 200, CY = 280;
  /** Saat yönünde açı (0 = 12) ve yarıçaptan nokta. */
  const pol = (r, deg) => { const a = deg * Math.PI / 180; return [CX + r * Math.sin(a), CY - r * Math.cos(a)]; };
  const rot = deg => `transform="rotate(${f1(deg)} ${CX} ${CY})"`;
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }

  const GOLD = '#C9A13B', BLUE = '#1E3C9A', RED = '#C8372D', CREAM = '#E9DCA8';
  const DAYS = 'PZT';

  // 3D için çizim kipleri: '' (normal önden görünüş), 'face' (üstten kasa + çerçeve + kadran; akrep-yelkovan,
  // kayış, kulplar, marka yazısı, tarih rakamı ve cam parlaması yok), 'hands' (akrep, yelkovan, saniye, GMT ayrı
  // hücrelerde). INFO her çizimde 3D modelin ölçülerini toplar (kasa/çerçeve/kadran hatları, kurma kolları, yazılar).
  let MODE = '', INFO = {}, PART = '';
  const isFace = () => MODE === 'face';
  const PATH = {
    circle: r => `M${f1(CX - r)} ${CY} A${r} ${r} 0 1 1 ${f1(CX + r)} ${CY} A${r} ${r} 0 1 1 ${f1(CX - r)} ${CY} Z`,
    rect: (x, y, w, h, rx) => `M${x + rx} ${y} H${x + w - rx} A${rx} ${rx} 0 0 1 ${x + w} ${y + rx} V${y + h - rx} A${rx} ${rx} 0 0 1 ${x + w - rx} ${y + h} ` +
      `H${x + rx} A${rx} ${rx} 0 0 1 ${x} ${y + h - rx} V${y + rx} A${rx} ${rx} 0 0 1 ${x + rx} ${y} Z`,
    poly: pts => 'M' + pts.map(p => p.map(f1).join(' ')).join(' L') + ' Z',
    of: el => (el.match(/ d="([^"]+)"/) || [])[1],
  };
  const pushTo = (key, v) => { (INFO[key] = INFO[key] || []).push(v); };

  // Kavisli yazı: her harf tek tek döndürülerek çember üstüne dizilir
  function arcText(text, r, centerDeg, stepDeg, size, color, extra) {
    let s = '';
    const n = text.length;
    for (let i = 0; i < n; i++) {
      const a = centerDeg + (i - (n - 1) / 2) * stepDeg;
      s += `<text x="${CX}" y="${f1(CY - r)}" ${FONT} font-size="${size}" fill="${color}" text-anchor="middle" ${extra || ''} ${rot(a)}>${text[i]}</text>`;
    }
    return s;
  }

  function watch(m, opt) {
    if (LEGACY_BRANDS.includes(m.brand)) return legacyWatch(m, opt);
    const prevMode = MODE, prevInfo = INFO, prevPart = PART;
    MODE = (opt && opt.mode) || ''; INFO = (opt && opt.info) || {}; PART = (opt && opt.part) || '';
    try { return watchBody(m); } finally { MODE = prevMode; INFO = prevInfo; PART = prevPart; }
  }

  // Saat atölyesi: oyuncunun kendi saati başka saatlerin parçalarından birleşir. Her parça 400x560 tuvalde, saatin
  // kendi ölçüsünde ayrı bir katman olarak çizilir: kayış, kasa (kulplar + kurma kolu + gövde), bezel, kadran (marka
  // yazısı olmadan; oyuncunun logosu oyunda basılır), akrep-yelkovan (açık ve koyu kadran için iki renk).
  // Oyun kadranı ve akrep-yelkovanı bezelin kadran açıklığına (PART_INFO.dr) göre ölçekler.
  const PARTS = ['strap', 'case', 'bezel', 'dial', 'handsLight', 'handsDark'];
  /** Her katmanın 400x560 tuvaldeki kırpma alanı [x, y, w, h] (oyundaki WatchParts.Crop ile aynı olmalı). */
  const PART_CROPS = {
    strap: [100, 0, 200, 560], case: [20, 100, 360, 360], bezel: [60, 140, 280, 280],
    dial: [76, 156, 248, 248], handsLight: [76, 156, 248, 248], handsDark: [76, 156, 248, 248],
  };
  /** Parça verebilen saatler: yuvarlak, ibreli, yeni çiziciyle çizilen. */
  function partDonor(m) {
    if (LEGACY_BRANDS.includes(m.brand) || m.style.digital || m.style.square || m.tier >= 5) return false;
    const feat = (m.style.features || '').split(',').map(x => x.trim());
    return !feat.includes('ventura') && !feat.includes('porthole');
  }
  function watchPart(m, part) { return watch(m, { mode: 'part', part }); }

  function watchBody(m) {
    const st = m.style, nm = m.name || '';
    const caseC = st.caseColor, dial = st.dialColor, strap = st.strapColor;
    const feat = (st.features || '').split(',').map(x => x.trim()).filter(Boolean);
    const has = k => feat.includes(k);
    const dark = lum(dial) < 0.5;
    const f = {
      chrono: has('chrono'), diver: has('diver'), gmt: has('gmt'), pilot: has('pilot'), moon: has('moon'),
      tourbillon: has('tourbillon'), square: !!st.square,
      date: has('date') || has('date6') || has('daydate') || has('cyclops'),
      bezel: st.bezel || '', bezel2: st.bezel2 || '',
      bracelet: has('bracelet') || has('jubilee') || has('president') || has('halfmoon'),
      leather: has('leather'),
      rubber: ['#222222', '#2E86DE'].includes(strap.toUpperCase()) || has('rubber') || m.id === 't0_silikon',
      mesh: m.id === 't0_hasir',
      gold: lum(caseC) > 0.45 && rgb(caseC)[0] > rgb(caseC)[2] + 40,
      luxury: m.tier >= 4,
    };
    for (const k of feat) if (!(k in f)) f[k] = true;
    if (f.mesh) f.bracelet = false;
    // Dikdörtgen ultra kasalar kendi kadran kutusunu kullanır (kare kasa çizicisi değil)
    if (f.hypercar || f.reverso) f.square = false;
    INFO.digital = !!st.digital;
    if (st.digital) {
      INFO.hands = { gmt: false, second: false, any: false };
      if (MODE === 'hands') return svg(160, 160, '', '');
      return svg(400, 560, digital(m, f), metalDefs(caseC, dial, strap, isFace()));
    }

    const big = f.oversize ? 1.08 : 1;
    // Kadran yarıçapı
    const ringBezel = f.bezel || f.diver || f.tachy || f.bezel24 || f.bezelnums || f.rainbow || f.baguettebezel;
    const box = dialBox(f);
    const dr = f.ventura ? 68 : f.hypercar ? 84 : f.reverso ? 82 : f.hscrews || f.bezelscrews ? 112 : f.opera ? 118 : f.porthole ? 102 : f.dodeca ? 104 : ringBezel ? 106 : f.claws ? 108 : f.fluted || f.coinedge || f.grip ? 112
      : f.thin ? 124 : f.square ? 100 : 116;
    const clearSk = f.sapphire && f.skeleton && !f.colorhands;
    const idxCol = f.colorhands ? shade(caseC, 0.35) : clearSk ? '#3A3F47' : f.hypercar ? '#3D8BFF' : f.cream ? CREAM : f.goldidx || (f.luxury && !dark) || (f.gold && !dark) ? GOLD : dark ? '#F1F1EC' : '#262626';
    const ink = dark ? '#EDEDE6' : '#1E1E1E';
    const handFill = f.redhands ? '#D8262C' : f.colorhands ? shade(caseC, 0.2) : clearSk ? '#2A2D33' : f.hypercar ? '#DDE3EA' : f.bluehands ? BLUE : f.goldhands || (f.gold && !dark) ? '#B8903A' : dark ? '#F4F4EE' : '#1E1E1E';
    const accent = f.redaccents ? '#D2302A' : null;

    // Rulette akrep-yelkovan çarkın içindeki küçük kadranda döner
    const hdr = f.roulette ? 80 : dr;
    let defs = metalDefs(caseC, dial, strap, isFace());
    if (f.opera) defs += `<linearGradient id="cyl" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F6DA88"/><stop offset="0.5" stop-color="#C99A3A"/><stop offset="1" stop-color="#7A5A1E"/></linearGradient>`;
    if (MODE === 'hands' && f.opera) { INFO.hands = { gmt: false, second: false, any: false }; return svg(160, 160, '', ''); }
    if (MODE === 'hands') return handsAtlas(f, dial, hdr, handFill, accent, defs);
    // Kabarık indeksler (3D): yalnız indeksler; alt kadranın ya da yay pencerenin kapattıkları hariç
    const marks = f.field ? '' : indices(f.dayarc || ['Roler', 'Psi', 'Tagg', 'Petek', 'Shortines'].includes(m.brand) ? Object.assign({}, f, { skip12: true }) : f, dial, dr, idxCol, ink);
    INFO.marks = marks.length > 0;
    if (MODE === 'marks') return svg(400, 560, marks, defs);
    if (MODE === 'part') return partLayer(m, f, PART, { caseC, dial, strap, big, dr, idxCol, ink, accent, defs, handFill });
    const dialShape = f.porthole ? portholePath(dr, 0) : f.ventura ? `<path d="${venturaPath(VENTURA_DIAL)}"/>`
      : box ? `<rect x="${box.x}" y="${box.y}" width="${box.w}" height="${box.h}" rx="${box.rx}"/>`
      : f.square ? `<rect x="104" y="184" width="192" height="192" rx="26"/>` : `<circle cx="${CX}" cy="${CY}" r="${dr}"/>`;
    defs += `<clipPath id="dialClip">${dialShape}</clipPath>`;
    INFO.dial = [f.porthole ? PATH.of(portholePath(dr, 0)) : f.ventura ? venturaPath(VENTURA_DIAL) : box ? PATH.rect(box.x, box.y, box.w, box.h, box.rx)
      : f.square ? PATH.rect(104, 184, 192, 192, 26) : PATH.circle(dr)];
    strapTile(f);

    let b = '';
    // ---- Kayış ve kulplar --------------------------------------------------------------------------
    if (!isFace()) {
      // Safir (şeffaf) saatte kayışın kasaya giren ucu kasanın içinden görünür
      b += straps(f, strap, caseC, big);
      if (f.spotted) b += spots(f);
      else if (f.leather && m.tier >= 5) b += croc(f, strap);
    }
    if (!f.integrated && !f.porthole && !f.ventura && !box) {
      const lw = f.oversize ? 30 : 24, lx = f.oversize ? [124, 246] : [134, 242];
      for (const x of lx) for (const y of [116, 386]) {
        pushTo('blocks', { kind: 'lug', x, y, w: lw, h: 58 });
        if (isFace()) continue;
        b += `<rect x="${x}" y="${y}" width="${lw}" height="58" rx="9" fill="url(#metal)" ${f.sapphire ? 'opacity="0.8"' : ''}/>`;
        if (f.gemlugs) for (let k = 0; k < 7; k++) b += pave(x + lw / 2 + (k % 2 ? 5 : -5), y + 7 + k * 7.4, 4.2);
        if (f.gemcase) for (let k = 0; k < 4; k++) b += baguette(x + lw / 2, y + 4 + k * 13, lw - 8, 11, '#EEF3F8');
      }
    }
    if (f.leftlever) {
      // Sol kenarda ruleti çeviren kol
      pushTo('blocks', { kind: 'ear', x: 40, y: 300, w: 30, h: 76 });
      if (!isFace()) b += `<path d="M72 296 L46 304 Q34 340 48 374 L74 382 Z" fill="url(#metalH)" stroke="${shade(caseC, -0.4)}" stroke-width="1.5"/>` +
        `<rect x="36" y="344" width="16" height="26" rx="5" fill="url(#metal)"/>`;
    }

    // ---- Kurma kolu, düğmeler, valf -------------------------------------------------------------
    const cr = f.hypercar ? '' : f.reverso ? reversoCrown(caseC) : crowns(f, caseC, big);
    if (!isFace()) b += cr;

    // ---- Kasa (safir kasa yarı saydam) ------------------------------------------------------------
    const clear = f.sapphire && !isFace();
    b += clear ? `<g opacity="0.8">${caseBody(f, caseC, big)}</g>` : caseBody(f, caseC, big);

    // ---- Çerçeve ----------------------------------------------------------------------------------
    b += clear ? `<g opacity="0.88">${bezelRing(f, m, caseC, dial, dr)}</g>` : bezelRing(f, m, caseC, dial, dr);
    if (f.sapphire) {
      const R = Math.round(142 * big);
      b += `<circle cx="${CX}" cy="${CY}" r="${R - 1}" fill="none" stroke="${shade(caseC, -0.45)}" stroke-width="2.5"/>`;
      b += `<path d="M${f1(pol(R - 7, 290)[0])} ${f1(pol(R - 7, 290)[1])} A${R - 7} ${R - 7} 0 0 1 ${f1(pol(R - 7, 345)[0])} ${f1(pol(R - 7, 345)[1])}" stroke="#FFFFFF" stroke-width="5" fill="none" opacity="0.45" stroke-linecap="round"/>`;
      b += `<path d="M${f1(pol(R - 7, 110)[0])} ${f1(pol(R - 7, 110)[1])} A${R - 7} ${R - 7} 0 0 1 ${f1(pol(R - 7, 150)[0])} ${f1(pol(R - 7, 150)[1])}" stroke="#FFFFFF" stroke-width="3" fill="none" opacity="0.3" stroke-linecap="round"/>`;
    }

    // ---- Kadran ve dokusu -------------------------------------------------------------------------
    if (box) {
      b += `<rect x="${box.x}" y="${box.y}" width="${box.w}" height="${box.h}" rx="${box.rx}" fill="url(#dialG)"/>`;
    } else if (f.square) {
      b += `<rect x="104" y="184" width="192" height="192" rx="26" fill="url(#dialG)"/>`;
      b += `<rect x="104" y="184" width="192" height="192" rx="26" fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`;
    } else {
      b += dialShape.replace('/>', ` fill="url(#dialG)"/>`);
      b += dialShape.replace('/>', ` fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`);
    }
    b += `<g clip-path="url(#dialClip)">${texture(f, dial, dr)}${f.skeleton ? skeletonMovement(m, f, dial, box ? 130 : dr) : ''}${f.sparkle ? sparkle(dr) : ''}</g>`;

    // ---- Dakika izi ve iç halkalar ---------------------------------------------------------------
    b += flange(f, dial, dr, idxCol, ink);

    // ---- İndeksler --------------------------------------------------------------------------------
    b += indices(f, dial, dr, idxCol, ink);

    // ---- Marka, amblem ve yazılar ----------------------------------------------------------------
    b += brandMarks(m, f, dial, dr, idxCol, ink, accent, box);

    // ---- Komplikasyonlar --------------------------------------------------------------------------
    b += complications(m, f, dial, caseC, dr, idxCol, ink, accent);

    // ---- Akrep, yelkovan, saniye ------------------------------------------------------------------
    if (!f.opera) b += hands(f, dial, hdr, handFill, accent);

    // ---- Büyüteç (tarih penceresinin üstünde, camın içinde) --------------------------------------
    if (f.cyclops) INFO.cyclops = { x: 244, y: 260, w: 48, h: 40 };
    if (isFace()) return svg(400, 560, b, defs);
    if (f.cyclops) {
      b += `<rect x="244" y="260" width="48" height="40" rx="9" fill="#FFFFFF" opacity="0.10" stroke="#FFFFFF" stroke-opacity="0.45" stroke-width="2"/>`;
      b += `<path d="M250 268 Q262 262 284 264" stroke="#FFFFFF" stroke-width="3" opacity="0.55" fill="none" stroke-linecap="round"/>`;
    }

    // ---- Cam parlaması ----------------------------------------------------------------------------
    let glare = `<path d="M112 230 A${dr} ${dr} 0 0 1 238 172" stroke="#FFFFFF" stroke-width="${f.dome ? 22 : 16}" fill="none" opacity="${f.dome ? 0.16 : 0.12}" stroke-linecap="round"/>`;
    glare += `<path d="M120 262 A${dr - 14} ${dr - 14} 0 0 1 150 206" stroke="#FFFFFF" stroke-width="6" fill="none" opacity="0.18" stroke-linecap="round"/>`;
    b += f.ventura || box ? `<g clip-path="url(#dialClip)">${glare}</g>` : glare;
    if (f.dome) b += `<circle cx="${CX}" cy="${CY}" r="${dr}" fill="none" stroke="#FFFFFF" stroke-width="3" opacity="0.25"/>`;
    return svg(400, 560, b, defs);
  }

  // ==================================================================
  //  Ultra lüks saatler: iskelet mekanizma, safir kasa, taşlı çerçeveler, rulet, motor, opera, ters yüz kasa.
  //  Hepsi bu proje için elle tasarlandı; özellik kelimeleriyle (Catalog.cs) açılır.
  // ==================================================================
  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  /** Gökkuşağı: 0..1 arası tonu (kırmızı → turuncu → sarı → yeşil → mavi → mor → pembe). */
  function rainbowAt(t) {
    const stops = ['#E0262F', '#F26B1D', '#F7C21A', '#5DBB3F', '#1F7FD6', '#3A3FB8', '#8E3FC4', '#D93D8F', '#E0262F'];
    const x = ((t % 1) + 1) % 1 * (stops.length - 1), i = Math.floor(x), k = x - i;
    const a = rgb(stops[i]), b = rgb(stops[Math.min(stops.length - 1, i + 1)]);
    const c = a.map((v, j) => Math.round(v + (b[j] - v) * k));
    return '#' + c.map(v => v.toString(16).padStart(2, '0')).join('');
  }
  /** Baget kesim taş: dikdörtgen, ortası açık, köşeleri pahlı (yukarıyı gösterir, rot ile döner). */
  function baguette(x, y, w, h, col, deg) {
    const tr = deg ? rot(deg) : '';
    return `<g ${tr}><rect x="${f1(x - w / 2)}" y="${f1(y)}" width="${f1(w)}" height="${f1(h)}" rx="1" fill="${shade(col, -0.25)}" stroke="${shade(col, -0.55)}" stroke-width="0.8"/>` +
      `<rect x="${f1(x - w / 2 + 2)}" y="${f1(y + 2)}" width="${f1(w - 4)}" height="${f1(h - 4)}" fill="${col}"/>` +
      `<rect x="${f1(x - w / 2 + 2)}" y="${f1(y + 2)}" width="${f1((w - 4) * 0.4)}" height="${f1(h - 4)}" fill="#FFFFFF" opacity="0.35"/></g>`;
  }
  /** Küçük yuvarlak pırlanta (pavé). */
  function pave(x, y, r) {
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r)}" fill="#E9F1F7" stroke="#9AA7B2" stroke-width="0.8"/>` +
      `<path d="M${f1(x - r * 0.5)} ${f1(y)} L${f1(x)} ${f1(y - r * 0.5)} L${f1(x + r * 0.5)} ${f1(y)}" stroke="#FFFFFF" stroke-width="0.8" fill="none" opacity="0.9"/>`;
  }
  /** Dişli: dişler kesik çizgiyle. */
  function gear(x, y, r, col, teeth) {
    const n = teeth || Math.max(10, Math.round(r * 1.2)), dash = (2 * Math.PI * r) / n / 2;
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r)}" fill="none" stroke="${col}" stroke-width="3.2" stroke-dasharray="${f1(dash)} ${f1(dash)}"/>` +
      `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r - 2)}" fill="${shade(col, -0.15)}" opacity="0.9"/>` +
      `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r * 0.62)}" fill="#141518" opacity="0.55"/>` +
      [0, 72, 144, 216, 288].map(a => `<rect x="${f1(x - 1.4)}" y="${f1(y - r + 2)}" width="2.8" height="${f1(r * 0.62)}" fill="${shade(col, 0.1)}" transform="rotate(${a + r * 7} ${f1(x)} ${f1(y)})"/>`).join('') +
      `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(Math.max(2, r * 0.16))}" fill="#C2283A" stroke="#7A1420" stroke-width="0.8"/>`;
  }
  function screw(x, y, r, col, deg) {
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r)}" fill="${col}" stroke="${shade(col, -0.45)}" stroke-width="1"/>` +
      `<rect x="${f1(x - r * 0.7)}" y="${f1(y - 0.8)}" width="${f1(r * 1.4)}" height="1.6" fill="${shade(col, -0.6)}" transform="rotate(${deg || 30} ${f1(x)} ${f1(y)})"/>`;
  }

  /** İskelet mekanizma: köprüler, dişliler, yakutlar, vidalar (kadranın içinde, kırpılmış). */
  function skeletonMovement(m, f, dial, dr) {
    const r = seeded(m.id.split('').reduce((a, c) => a * 31 + c.charCodeAt(0), 7) % 2147483646 + 1);
    const clear = f.sapphire;
    const bridge = f.goldbridges ? '#C9A13B' : clear ? '#B9C0C8' : '#8E959E';
    const brass = '#C8A45A', steel = '#AEB4BC';
    let s = '';
    // Arka plan: derin boşluk ve platin
    const tint = clear ? shade(m.style.caseColor, 0.55) : '#16181C';
    s += `<rect x="40" y="120" width="320" height="320" fill="${tint}" opacity="${clear ? 0.7 : 1}"/>`;
    s += `<circle cx="200" cy="280" r="${dr}" fill="${clear ? '#EEF2F5' : shade(dial, -0.35)}" opacity="${clear ? 0.35 : 0.85}"/>`;
    // Arkadaki dişliler
    for (let i = 0; i < 9; i++) {
      const a = r() * Math.PI * 2, d = 20 + r() * (dr - 40), x = 200 + d * Math.cos(a), y = 280 + d * Math.sin(a);
      s += gear(x, y, 10 + r() * 18, r() < 0.5 ? brass : steel);
    }
    // Köprüler: kenardan merkeze kıvrılan kalın kollar
    const arms = f.goldbridges ? 5 : 4;
    for (let i = 0; i < arms; i++) {
      const a0 = (i / arms) * 360 + r() * 30 + 20, a1 = a0 + 55 + r() * 30;
      const [x0, y0] = pol(dr + 10, a0), [x1, y1] = pol(dr * 0.35, a1), [xc, yc] = pol(dr * 0.85, (a0 + a1) / 2 + 25);
      const w = 14 + r() * 8;
      s += `<path d="M${f1(x0)} ${f1(y0)} Q${f1(xc)} ${f1(yc)} ${f1(x1)} ${f1(y1)}" stroke="${shade(bridge, -0.45)}" stroke-width="${f1(w + 3)}" fill="none" stroke-linecap="round"/>`;
      s += `<path d="M${f1(x0)} ${f1(y0)} Q${f1(xc)} ${f1(yc)} ${f1(x1)} ${f1(y1)}" stroke="${bridge}" stroke-width="${f1(w)}" fill="none" stroke-linecap="round"/>`;
      s += `<path d="M${f1(x0)} ${f1(y0)} Q${f1(xc)} ${f1(yc)} ${f1(x1)} ${f1(y1)}" stroke="#FFFFFF" stroke-width="2" fill="none" opacity="0.35" stroke-linecap="round" transform="translate(-2 -2)"/>`;
      s += screw(x1, y1, 4, steel, a1) + `<circle cx="${f1(xc * 0.5 + x0 * 0.5)}" cy="${f1(yc * 0.5 + y0 * 0.5)}" r="3" fill="#C2283A" stroke="#F3B3BC" stroke-width="0.8"/>`;
    }
    // Öndeki iki büyük dişli (kurma ve taç çarkı)
    s += gear(200, 222, 22, steel, 30) + gear(250, 258, 13, brass);
    // Merkez köprüsü
    s += `<circle cx="200" cy="280" r="16" fill="${bridge}" stroke="${shade(bridge, -0.45)}" stroke-width="2"/>`;
    return s;
  }

  /** Meteor taşı alt kadran: gri metal üstünde kesişen ince çizgiler. */
  function meteoriteSub(x, y, rr, handDeg) {
    const r = seeded(Math.round(x * 13 + y * 7));
    let s = `<clipPath id="met${x}${y}"><circle cx="${x}" cy="${y}" r="${rr}"/></clipPath><circle cx="${x}" cy="${y}" r="${rr}" fill="#C7CBD0" stroke="#8C9096" stroke-width="2"/>`;
    let lines = '';
    for (let i = 0; i < 26; i++) {
      const a = r() * Math.PI, x0 = x + (r() - 0.5) * rr * 2.2, y0 = y + (r() - 0.5) * rr * 2.2, L = rr * (0.6 + r());
      lines += `<path d="M${f1(x0 - L * Math.cos(a))} ${f1(y0 - L * Math.sin(a))} L${f1(x0 + L * Math.cos(a))} ${f1(y0 + L * Math.sin(a))}" stroke="${r() < 0.5 ? '#EEF1F4' : '#8F959C'}" stroke-width="${f1(1 + r() * 2)}" opacity="0.8"/>`;
    }
    s += `<g clip-path="url(#met${x}${y})">${lines}</g>`;
    for (let i = 0; i < 12; i++) s += `<rect x="${f1(x - 0.8)}" y="${f1(y - rr + 1)}" width="1.6" height="${i % 3 ? 3 : 5}" fill="#2A2A2A" transform="rotate(${i * 30} ${x} ${y})"/>`;
    s += `<rect x="${f1(x - 1.4)}" y="${f1(y - rr + 5)}" width="2.8" height="${f1(rr - 3)}" fill="#1E1E1E" transform="rotate(${handDeg} ${x} ${y})"/><circle cx="${x}" cy="${y}" r="3" fill="#1E1E1E"/>`;
    return s;
  }

  /** Rulet çarkı: dış halkada numaralar (Avrupa sırası), içte renkli cepler ve top. */
  const ROULETTE = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
  function rouletteRing(dr) {
    const n = ROULETTE.length, step = 360 / n, R0 = dr - 1, R1 = dr - 26, R2 = dr - 44;
    const seg = (ra, rb, a0, a1, col) => {
      const [x0, y0] = pol(ra, a0), [x1, y1] = pol(ra, a1), [x2, y2] = pol(rb, a1), [x3, y3] = pol(rb, a0);
      return `<path d="M${f1(x0)} ${f1(y0)} A${ra} ${ra} 0 0 1 ${f1(x1)} ${f1(y1)} L${f1(x2)} ${f1(y2)} A${rb} ${rb} 0 0 0 ${f1(x3)} ${f1(y3)} Z" fill="${col}"/>`;
    };
    let s = `<circle cx="200" cy="280" r="${R0}" fill="#0E0E0E"/>`;
    for (let i = 0; i < n; i++) {
      const v = ROULETTE[i], a0 = (i - 0.5) * step + 180, a1 = a0 + step;
      const col = v === 0 ? '#1E8A3A' : i % 2 ? '#C41E24' : '#161616';
      s += seg(R0 - 1, R1 + 1, a0 + 0.6, a1 - 0.6, col);
      s += seg(R1 - 2, R2, a0 + 0.8, a1 - 0.8, v === 0 ? '#1E8A3A' : i % 2 ? '#B0181E' : '#222222');
      s += `<text x="200" y="${f1(280 - R0 + 17)}" ${FONT} font-size="10.5" font-weight="bold" fill="#F4F0E6" text-anchor="middle" ${rot(i * step + 180)}>${v}</text>`;
    }
    s += `<circle cx="200" cy="280" r="${R1 - 1}" fill="none" stroke="#C9A13B" stroke-width="1.6"/><circle cx="200" cy="280" r="${R2}" fill="none" stroke="#C9A13B" stroke-width="2"/>`;
    // Top (saat 6'daki cepte)
    const [bx, by] = pol((R1 + R2) / 2 - 1, 180);
    s += `<circle cx="${f1(bx)}" cy="${f1(by)}" r="6" fill="#F7F7F2" stroke="#9A9A9A" stroke-width="1"/><circle cx="${f1(bx - 2)}" cy="${f1(by - 2)}" r="2" fill="#FFFFFF"/>`;
    return s;
  }

  // --- Dikdörtgen kasalar (motorlu süper araba ve ters yüz) ---
  const HYPER_CASE = 'M92 150 Q96 118 140 114 L260 114 Q304 118 308 150 L320 380 Q322 428 276 436 L124 436 Q78 428 80 380 Z';
  const HYPER_DIAL = { x: 116, y: 162, w: 168, h: 232, rx: 34 };
  const REV_CASE = { x: 100, y: 122, w: 200, h: 316, rx: 10 };
  const REV_DIAL = { x: 118, y: 166, w: 164, h: 228, rx: 5 };
  function dialBox(f) { return f.hypercar ? HYPER_DIAL : f.reverso ? REV_DIAL : null; }

  function hypercarCase(caseC) {
    let s = `<path d="${HYPER_CASE}" fill="url(#metal)"/>`;
    s += `<path d="${HYPER_CASE}" fill="none" stroke="${shade(caseC, 0.6)}" stroke-width="2.5" opacity="0.6"/>`;
    // Mat karbon dokusu
    let lines = '';
    for (let y = 120; y < 436; y += 6) lines += `<path d="M76 ${y} L324 ${y + 10}" stroke="#000" stroke-width="2" opacity="0.1"/>`;
    s += `<clipPath id="hyperClip"><path d="${HYPER_CASE}"/></clipPath><g clip-path="url(#hyperClip)">${lines}</g>`;
    // Pencerenin çevresi ve mavi vida başları
    const d = HYPER_DIAL;
    s += `<rect x="${d.x - 10}" y="${d.y - 10}" width="${d.w + 20}" height="${d.h + 20}" rx="${d.rx + 8}" fill="${shade(caseC, -0.35)}" stroke="${shade(caseC, 0.35)}" stroke-width="2"/>`;
    for (const [x, y] of [[104, 176], [296, 176], [104, 380], [296, 380]]) s += `<circle cx="${x}" cy="${y}" r="7" fill="#2A6FE0" stroke="#0E2F70" stroke-width="1.5"/><path d="M${x - 4} ${y} L${x + 4} ${y}" stroke="#0E2F70" stroke-width="2"/>`;
    // Üstte hava girişi
    s += `<rect x="176" y="118" width="48" height="16" rx="7" fill="#101114" stroke="${shade(caseC, 0.3)}" stroke-width="1.5"/>`;
    // Altta üç egzoz borusu
    for (const x of [134, 200, 266]) {
      s += `<rect x="${x - 26}" y="428" width="52" height="44" rx="20" fill="url(#metalH)" stroke="#555" stroke-width="1.5"/>`;
      s += `<ellipse cx="${x}" cy="470" rx="24" ry="9" fill="#1A1A1A"/>`;
      for (let k = -2; k <= 2; k++) s += `<rect x="${x + k * 9 - 2}" y="436" width="4" height="30" rx="2" fill="#1C1C1C" opacity="0.8"/>`;
    }
    return s;
  }

  function reversoCase(caseC) {
    const c = REV_CASE;
    let s = `<rect x="${c.x}" y="${c.y}" width="${c.w}" height="${c.h}" rx="${c.rx}" fill="url(#metal)"/>`;
    s += `<rect x="${c.x + 2}" y="${c.y + 2}" width="${c.w - 4}" height="${c.h - 4}" rx="${c.rx - 2}" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="2.5" opacity="0.7"/>`;
    // Üst ve alttaki üçer oluk (godron)
    for (const [y0, dir] of [[c.y + 10, 1], [c.y + c.h - 14, -1]])
      for (let k = 0; k < 3; k++) {
        const y = y0 + dir * k * 9;
        s += `<rect x="${c.x + 6}" y="${y}" width="${c.w - 12}" height="4" rx="2" fill="${shade(caseC, -0.35)}"/>`;
        s += `<rect x="${c.x + 6}" y="${y + 4}" width="${c.w - 12}" height="2" fill="${shade(caseC, 0.6)}" opacity="0.8"/>`;
      }
    const d = REV_DIAL;
    s += `<rect x="${d.x - 6}" y="${d.y - 6}" width="${d.w + 12}" height="${d.h + 12}" rx="${d.rx + 3}" fill="${shade(caseC, 0.2)}" stroke="${shade(caseC, -0.4)}" stroke-width="1.5"/>`;
    return s;
  }

  /** Motor: iki sıra şeffaf silindir, pistonlar, krank mili (V16'nın görünen kısmı). */
  function hyperEngine() {
    let s = '';
    s += `<rect x="150" y="296" width="100" height="94" rx="8" fill="#2B2E34" stroke="#5A6068" stroke-width="2"/>`;
    for (let row = 0; row < 2; row++) for (let i = 0; i < 4; i++) {
      const x = 160 + i * 21 + row * 4, y = 300 + row * 44, tilt = row ? 8 : -8;
      s += `<g transform="rotate(${tilt} ${x + 8} ${y + 20})"><rect x="${x}" y="${y}" width="16" height="40" rx="7" fill="#DCEBF5" opacity="0.55" stroke="#F4FAFF" stroke-width="1.5"/>`;
      s += `<rect x="${x + 3}" y="${y + 14 + (i % 2) * 8}" width="10" height="12" rx="3" fill="#B8C0C8" stroke="#6C747C" stroke-width="1"/></g>`;
    }
    s += `<rect x="146" y="340" width="108" height="6" rx="3" fill="#9AA2AA"/>`;
    for (const x of [150, 250]) s += gear(x, 343, 9, '#AEB4BC', 14);
    return s;
  }

  /** Opera: güneş ışınlı küçük saat kadranı, piyano, iki müzik silindiri, tarak, film plakası. */
  function operaDial(f) {
    let s = '';
    // Saat kadranı (üstte)
    s += `<circle cx="200" cy="206" r="44" fill="#C98F5E" stroke="#8E5A36" stroke-width="3"/>`;
    for (let i = 0; i < 48; i++) s += `<path d="M200 206 L200 164" stroke="${i % 2 ? '#F2C79A' : '#8E5A36'}" stroke-width="2" opacity="0.45" transform="rotate(${i * 7.5} 200 206)"/>`;
    for (let i = 0; i < 12; i++) s += `<rect x="199" y="165" width="2" height="${i % 3 ? 4 : 7}" fill="#3B2414" transform="rotate(${i * 30} 200 206)"/>`;
    // Piyano (solda)
    s += `<path d="M104 232 Q104 212 126 210 L150 212 Q160 222 152 236 Q150 252 132 254 L108 252 Z" fill="#0F0F10" stroke="#4A4A4A" stroke-width="1.5"/>`;
    s += `<rect x="108" y="250" width="40" height="7" fill="#F1F1EA"/>` + [0, 1, 2, 3, 4, 5].map(k => `<rect x="${111 + k * 6}" y="250" width="3" height="4" fill="#111"/>`).join('');
    // İki müzik silindiri ve tarak
    for (const x0 of [102, 222]) {
      s += `<rect x="${x0}" y="266" width="76" height="30" rx="14" fill="url(#cyl)" stroke="#7A5A1E" stroke-width="1.5"/>`;
      const r = seeded(x0);
      for (let i = 0; i < 26; i++) s += `<circle cx="${f1(x0 + 6 + r() * 64)}" cy="${f1(270 + r() * 22)}" r="1.4" fill="#5A3E10"/>`;
      s += `<rect x="${x0 - 4}" y="272" width="6" height="18" rx="2" fill="#B98F3A"/><rect x="${x0 + 74}" y="272" width="6" height="18" rx="2" fill="#B98F3A"/>`;
    }
    for (let i = 0; i < 16; i++) s += `<rect x="${130 + i * 9}" y="298" width="5" height="18" fill="#D9B860" stroke="#7A5A1E" stroke-width="0.6"/>`;
    // Film plakası
    s += `<rect x="244" y="324" width="58" height="30" rx="3" fill="#121212" stroke="#C9A13B" stroke-width="2"/>`;
    s += `<text x="273" y="345" ${SERIF} font-size="15" font-style="italic" font-weight="bold" fill="#E2C46A" text-anchor="middle">Baba</text>`;
    return s;
  }

  /** Ters yüz: gün-ay pencereleri, tarih, tourbillon (sol altta), guilloşlu iskelet. */
  function reversoDial() {
    let s = '';
    for (const [x, t] of [[180, 'SAL'], [220, 'NİS']])
      s += `<rect x="${x - 18}" y="184" width="36" height="18" rx="2" fill="#F4F4EF" stroke="#2A2A2A" stroke-width="1.5"/><text x="${x}" y="198" ${FONT} font-size="11" font-weight="bold" fill="#1A1A1A" text-anchor="middle">${t}</text>`;
    s += `<rect x="232" y="352" width="34" height="24" rx="2" fill="#F4F4EF" stroke="#2A2A2A" stroke-width="1.5"/>` + dateText(249, 370, 15, '#1A1A1A');
    return s;
  }

  /** Tourbillon kafesi (x, y, r); renk verilirse kafes o renkte (ör. kırmızı küresel kafes). */
  function tourbillonAt(x, y, r, idxCol, cage, sphere) {
    // 3D'de yalnız ilk kafes döner; ikincisi dokuda çizili kalır
    const first = !INFO.tourbillon;
    if (first) INFO.tourbillon = { x, y, r: r - 6 };
    let s = `<circle cx="${x}" cy="${y}" r="${r}" fill="#151515" stroke="${idxCol}" stroke-width="3"/>`;
    if (isFace() && first) return s;
    const c = cage || '#D9B44A';
    if (sphere) {
      for (const k of [0, 60, 120]) s += `<ellipse cx="${x}" cy="${y}" rx="${f1(r - 4)}" ry="${f1((r - 4) * 0.45)}" fill="none" stroke="${c}" stroke-width="3" transform="rotate(${k} ${x} ${y})"/>`;
      s += `<circle cx="${x}" cy="${y}" r="${f1(r - 4)}" fill="none" stroke="${c}" stroke-width="2.5"/>`;
    } else {
      s += `<circle cx="${x}" cy="${y}" r="${f1(r * 0.68)}" fill="none" stroke="${c}" stroke-width="3"/>`;
      s += `<path d="M${x} ${f1(y - r * 0.68)} L${x} ${f1(y + r * 0.68)} M${f1(x - r * 0.6)} ${f1(y - r * 0.34)} L${f1(x + r * 0.6)} ${f1(y + r * 0.34)} M${f1(x - r * 0.6)} ${f1(y + r * 0.34)} L${f1(x + r * 0.6)} ${f1(y - r * 0.34)}" stroke="${c}" stroke-width="2.5"/>`;
    }
    s += `<circle cx="${x}" cy="${y}" r="${f1(r * 0.28)}" fill="none" stroke="#E8D9A8" stroke-width="2"/><circle cx="${x}" cy="${y}" r="3" fill="#C2283A"/>`;
    return s;
  }


  /** Kayışın genişliği (kasaya göre). */
  function strapX(f) {
    if (f.reverso) return [124, 276];
    if (f.hypercar) return [134, 266];
    return f.ventura ? [132, 268] : f.oversize ? [140, 260] : [150, 250];
  }
  /** Devekuşu derisi: kabarık noktalar (krem kayışta). */
  function spots(f) {
    const [x0, x1] = strapX(f), r = seeded(41);
    let s = '';
    for (const [y0, y1] of [[0, 170], [390, 560]])
      for (let i = 0; i < 70; i++) {
        const x = x0 + 8 + r() * (x1 - x0 - 16), y = y0 + r() * (y1 - y0), rr = 2.5 + r() * 3;
        s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(rr)}" fill="#000" opacity="0.10"/><circle cx="${f1(x - 0.6)}" cy="${f1(y - 0.8)}" r="${f1(rr * 0.45)}" fill="#FFF" opacity="0.35"/>`;
      }
    return s;
  }
  /** Timsah derisi: ortada büyük, kenarlara doğru küçülen pullar. */
  function croc(f, strap) {
    const [x0, x1] = strapX(f), line = shade(strap, -0.55), hi = shade(strap, 0.3);
    let s = '';
    for (const [y0, y1] of [[0, 176], [384, 560]]) {
      let y = y0, row = 0;
      while (y < y1) {
        const h = 16 + (row % 3) * 3, cols = 4, w = (x1 - x0 - 12) / cols;
        for (let c = 0; c < cols; c++) {
          const x = x0 + 6 + c * w + (row % 2 ? w / 2 : 0);
          if (x + w > x1 - 4) continue;
          s += `<rect x="${f1(x + 1)}" y="${f1(y + 1)}" width="${f1(w - 2)}" height="${h - 2}" rx="5" fill="none" stroke="${line}" stroke-width="1.6" opacity="0.55"/>`;
          s += `<path d="M${f1(x + 4)} ${f1(y + 4)} L${f1(x + w - 6)} ${f1(y + 4)}" stroke="${hi}" stroke-width="1.4" opacity="0.4"/>`;
        }
        y += h; row++;
      }
    }
    return s;
  }
  /** Çok kristalli elmas kadran: küçük ışıltılı yüzeyler. */
  function sparkle(dr) {
    const r = seeded(97);
    let s = '';
    for (let i = 0; i < 260; i++) {
      const a = r() * Math.PI * 2, d = Math.sqrt(r()) * dr, x = 200 + d * Math.cos(a), y = 280 + d * Math.sin(a), k = 2 + r() * 5;
      const c = ['#FFFFFF', '#C9D0D8', '#7C838C', '#E9EEF3'][Math.floor(r() * 4)];
      s += `<path d="M${f1(x)} ${f1(y - k)} L${f1(x + k * 0.8)} ${f1(y)} L${f1(x)} ${f1(y + k * 0.6)} L${f1(x - k * 0.7)} ${f1(y)} Z" fill="${c}" opacity="${f1(0.25 + r() * 0.5)}"/>`;
    }
    return s;
  }
  /** Ters yüz kasanın sağ kenarındaki küçük kurma kolu. */
  function reversoCrown(caseC) {
    pushTo('crowns', { deg: 90, size: 0.85, kind: 'crown' });
    let s = `<rect x="298" y="266" width="24" height="28" rx="5" fill="url(#metalH)"/>`;
    for (let i = 0; i < 3; i++) s += `<path d="M${305 + i * 5} 268 L${305 + i * 5} 292" stroke="${shade(caseC, -0.45)}" stroke-width="2" opacity="0.6"/>`;
    return s;
  }
  /** H biçimli vida (çerçevede). */
  function hScrew(x, y, deg) {
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="7.5" fill="#BFC5CC" stroke="#5E646B" stroke-width="1.2"/>` +
      `<path d="M${f1(x - 3.5)} ${f1(y - 4)} L${f1(x - 3.5)} ${f1(y + 4)} M${f1(x + 3.5)} ${f1(y - 4)} L${f1(x + 3.5)} ${f1(y + 4)} M${f1(x - 3.5)} ${f1(y)} L${f1(x + 3.5)} ${f1(y)}" stroke="#4A5057" stroke-width="2" transform="rotate(${deg} ${f1(x)} ${f1(y)})"/>`;
  }

  /** Tek bir parçanın katmanı (bkz. PARTS). */
  function partLayer(m, f, part, p) {
    const { caseC, dial, strap, big, dr, idxCol, ink, accent } = p;
    let defs = p.defs, b = '';
    INFO.partDr = dr;
    if (part === 'strap') {
      strapTile(f);
      b += straps(f, strap, caseC, big);
    } else if (part === 'case') {
      if (!f.integrated) {
        const lw = f.oversize ? 30 : 24, lx = f.oversize ? [124, 246] : [134, 242];
        for (const x of lx) for (const y of [116, 386]) b += `<rect x="${x}" y="${y}" width="${lw}" height="58" rx="9" fill="url(#metal)"/>`;
      }
      b += crowns(f, caseC, big);
      b += caseBody(f, caseC, big);
    } else if (part === 'bezel') {
      b += bezelRing(f, m, caseC, dial, dr);
      // Bezelsiz (düz) kasalarda bile kadranın oturduğu ince bir halka kalsın
      if (!b) b += `<circle cx="${CX}" cy="${CY}" r="${dr + 6}" fill="${shade(caseC, 0.2)}"/>`;
    } else if (part === 'dial') {
      const dialShape = `<circle cx="${CX}" cy="${CY}" r="${dr}"/>`;
      defs += `<clipPath id="dialClip">${dialShape}</clipPath>`;
      b += dialShape.replace('/>', ` fill="url(#dialG)"/>`);
      b += dialShape.replace('/>', ` fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`);
      b += `<g clip-path="url(#dialClip)">${texture(f, dial, dr)}</g>`;
      b += flange(f, dial, dr, idxCol, ink);
      b += indices(f, dial, dr, idxCol, ink);
      b += complications(m, f, dial, caseC, dr, idxCol, ink, accent);
    } else if (part === 'handsLight' || part === 'handsDark') {
      // Akrep-yelkovanın rengi takıldığı kadrana göre: açık kadranda koyu, koyu kadranda açık ibre
      const onDark = part === 'handsDark';
      const d = onDark ? '#1A1A1A' : '#F2F2EC';
      const fill = f.bluehands ? BLUE : f.goldhands ? '#B8903A' : onDark ? '#F4F4EE' : '#1E1E1E';
      b += hands(f, d, dr, fill, accent);
    }
    return svg(400, 560, b, defs);
  }

  /** Parçaların oyundaki ölçüsü: kadran açıklığı (dr) ve kasa yarıçapı. */
  function partInfo(m) {
    const info = {}, face = {};
    watch(m, { mode: 'part', part: 'bezel', info });
    // Logonun yeri: kadranın kendi marka yazısının yeri (12'deki rakamların altında); markasızda uydurma bir adla
    watch(Object.assign({}, m, { brand: 'MARKA' }), { mode: 'face', info: face });
    const dr = info.partDr, br = face.brand || { y: CY - dr * 0.5, size: 18 };
    return { id: m.id, dr, logoY: Math.round((CY - br.y) / dr * 1000) / 1000, logoSize: Math.round(br.size / dr * 1000) / 1000 };
  }

  // ==================================================================
  //  Parçalar
  // ==================================================================

  // flat: 3D dokusu için metal geçişleri yumuşak (ışığı 3D motoru verir)
  function metalDefs(caseC, dial, strap, flat) {
    const k = flat ? 0.3 : 1;
    return `
      <linearGradient id="metal" x1="0" y1="0" x2="1" y2="1">
        <stop offset="0" stop-color="${shade(caseC, 0.5 * k)}"/><stop offset="0.45" stop-color="${caseC}"/><stop offset="1" stop-color="${shade(caseC, -0.4 * k)}"/></linearGradient>
      <linearGradient id="metalH" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stop-color="${shade(caseC, -0.35 * k)}"/><stop offset="0.5" stop-color="${shade(caseC, 0.35 * k)}"/><stop offset="1" stop-color="${shade(caseC, -0.35 * k)}"/></linearGradient>
      <radialGradient id="dialG" cx="0.42" cy="0.36" r="0.75">
        <stop offset="0" stop-color="${shade(dial, 0.2)}"/><stop offset="1" stop-color="${shade(dial, -0.25)}"/></radialGradient>
      <linearGradient id="strapG" x1="0" x2="1">
        <stop offset="0" stop-color="${shade(strap, -0.3)}"/><stop offset="0.5" stop-color="${shade(strap, 0.1)}"/><stop offset="1" stop-color="${shade(strap, -0.3)}"/></linearGradient>
      <pattern id="mesh" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
        <rect width="9" height="9" fill="${shade(strap, 0.1)}"/><path d="M0 0 L0 9" stroke="${shade(strap, -0.35)}" stroke-width="3"/></pattern>
      <pattern id="checkerP" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(45 200 280)">
        <rect width="14" height="14" fill="${shade(dial, -0.35)}"/><rect x="1.5" y="1.5" width="11" height="11" rx="3" fill="${shade(dial, 0.12)}"/></pattern>
      <pattern id="checkerS" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
        <rect width="14" height="14" fill="${shade(strap, -0.4)}"/><rect x="1.5" y="1.5" width="11" height="11" rx="3" fill="${shade(strap, 0.08)}"/></pattern>
      <pattern id="waffle" width="12" height="12" patternUnits="userSpaceOnUse">
        <rect width="12" height="12" fill="${shade(dial, -0.28)}"/><rect x="1.2" y="1.2" width="9.6" height="9.6" fill="${shade(dial, 0.1)}"/></pattern>
      <pattern id="clous" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45 200 280)">
        <rect width="8" height="8" fill="${shade(dial, -0.08)}"/><path d="M0 0 L8 8 M8 0 L0 8" stroke="${shade(dial, 0.3)}" stroke-width="1" opacity="0.7"/></pattern>`;
  }

  // Ventura: sivri ucu kurma koluna (saat 3) bakan, köşeleri yuvarlatılmış üçgen kasa; kenarlar hafif kavisli.
  // [x, y, köşe yuvarlaması]. İçteki katmanlar (oluklar, parlak iç çerçeve, kadran) kenarlar d birim içe
  // kaydırılarak bulunur, böylece çerçeve her kenarda aynı kalınlıkta kalır. Üçgenin iç merkezi akrep-yelkovanın
  // merkezindedir (her kenara ~82 birim).
  const VENTURA = [[128, 140, 34], [246.6, 204, 150], [358, 280, 26], [246.6, 356, 150], [128, 420, 34], [114, 280, 140]];
  const VENTURA_BEZEL = 13, VENTURA_DIAL = 21;
  function venturaPoly(d) {
    const n = VENTURA.length, L = [];
    for (let i = 0; i < n; i++) {
      const [ax, ay] = VENTURA[i], [bx, by] = VENTURA[(i + 1) % n], len = Math.hypot(bx - ax, by - ay);
      L.push([ax - (by - ay) / len * d, ay + (bx - ax) / len * d, bx - ax, by - ay]);
    }
    return VENTURA.map((v, i) => {
      const [px, py, pdx, pdy] = L[(i + n - 1) % n], [qx, qy, qdx, qdy] = L[i];
      const t = ((qx - px) * qdy - (qy - py) * qdx) / (pdx * qdy - pdy * qdx);
      return [px + pdx * t, py + pdy * t, Math.max(6, v[2] - d * 0.7)];
    });
  }
  function venturaOutline(d) {
    const P = venturaPoly(d), n = P.length, out = [];
    for (let i = 0; i < n; i++) {
      const [x, y, r] = P[i], [px, py] = P[(i + n - 1) % n], [nx, ny] = P[(i + 1) % n];
      const cut = (ax, ay) => { const L = Math.hypot(ax - x, ay - y), k = Math.min(r, L / 2) / L; return [x + (ax - x) * k, y + (ay - y) * k]; };
      const a = cut(px, py), c = cut(nx, ny);
      for (let j = 0; j <= 12; j++) {
        const t = j / 12, u = 1 - t;
        out.push([u * u * a[0] + 2 * u * t * x + t * t * c[0], u * u * a[1] + 2 * u * t * y + t * t * c[1]]);
      }
    }
    return out;
  }
  const venturaPath = d => PATH.poly(venturaOutline(d));
  /** Merkezden a açısında (radyan; 0 = saat 12, saat yönünde) d birim içe kaydırılmış hatta uzaklık. */
  function venturaR(a, d) {
    const P = venturaOutline(d), dx = Math.sin(a), dy = -Math.cos(a);
    let best = 0;
    for (let i = 0; i < P.length; i++) {
      const ax = P[i][0] - CX, ay = P[i][1] - CY, bx = P[(i + 1) % P.length][0] - CX, by = P[(i + 1) % P.length][1] - CY;
      const ex = bx - ax, ey = by - ay, den = dx * ey - dy * ex;
      if (Math.abs(den) < 1e-9) continue;
      const t = (ax * ey - ay * ex) / den, u = (ax * dy - ay * dx) / den;
      if (t > best && u >= -1e-6 && u <= 1 + 1e-6) best = t;
    }
    return best;
  }

  /** Nautilus/Aquanaut tarzı yuvarlatılmış sekizgen (enine biraz geniş). */
  function portholePath(r, grow) {
    const R = r + grow, w = R * 1.06, h = R, c = R * 0.42;
    return `<path d="M${f1(CX - w + c)} ${f1(CY - h)} L${f1(CX + w - c)} ${f1(CY - h)} Q${f1(CX + w)} ${f1(CY - h)} ${f1(CX + w)} ${f1(CY - h + c)} ` +
      `L${f1(CX + w)} ${f1(CY + h - c)} Q${f1(CX + w)} ${f1(CY + h)} ${f1(CX + w - c)} ${f1(CY + h)} L${f1(CX - w + c)} ${f1(CY + h)} ` +
      `Q${f1(CX - w)} ${f1(CY + h)} ${f1(CX - w)} ${f1(CY + h - c)} L${f1(CX - w)} ${f1(CY - h + c)} Q${f1(CX - w)} ${f1(CY - h)} ${f1(CX - w + c)} ${f1(CY - h)} Z"/>`;
  }

  function straps(f, strap, caseC, big) {
    let b = '';
    const [x0, x1] = strapX(f), w = x1 - x0;
    if (f.nato) {
      // Tek parça kumaş kayış: kasanın arkasından geçer, iki ince şerit
      b += `<rect x="${x0}" y="0" width="${w}" height="560" fill="url(#strapG)"/>`;
      for (const dx of [26, 64]) b += `<rect x="${x0 + dx}" y="0" width="10" height="560" fill="${shade(strap, 0.45)}" opacity="0.75"/>`;
      for (let y = 4; y < 560; y += 6) b += `<rect x="${x0}" y="${y}" width="${w}" height="1.5" fill="#000" opacity="0.06"/>`;
      for (const y of [470, 500]) b += `<rect x="${x0 - 3}" y="${y}" width="${w + 6}" height="16" rx="3" fill="url(#metalH)"/>`;
      for (let i = 0; i < 3; i++) b += `<ellipse cx="200" cy="${60 + i * 26}" rx="5" ry="6" fill="${shade(strap, -0.55)}"/>`;
      return b;
    }
    for (const top of [true, false]) {
      const y0 = top ? 0 : f.ventura ? 324 : 384, y1 = top ? (f.ventura ? 236 : 176) : 560;
      if (f.bracelet) {
        const step = f.president ? 26 : 30;
        for (let y = top ? y1 - step : y0; top ? y > y0 - step : y < y1; y += top ? -step : step) {
          if (f.integrated && ((top && y > y1 - 2 * step) || (!top && y < y0 + step))) {
            // Kasaya kaynaşan ilk geniş halka
            b += `<path d="M${x0 - 22} ${y + 2} L${x1 + 22} ${y + 2} L${x1 + 4} ${y + step - 2} L${x0 - 4} ${y + step - 2} Z" fill="url(#metalH)"/>`;
            continue;
          }
          if (f.jubilee) {
            b += `<rect x="${x0 - 2}" y="${y + 2}" width="28" height="26" rx="6" fill="url(#metal)"/><rect x="${x1 - 26}" y="${y + 2}" width="28" height="26" rx="6" fill="url(#metal)"/>`;
            b += `<rect x="${x0 + 28}" y="${y + 3}" width="20" height="11" rx="4" fill="url(#metalH)"/><rect x="${x0 + 52}" y="${y + 3}" width="20" height="11" rx="4" fill="url(#metalH)"/>`;
            b += `<rect x="${x0 + 28}" y="${y + 16}" width="20" height="11" rx="4" fill="url(#metalH)"/><rect x="${x0 + 52}" y="${y + 16}" width="20" height="11" rx="4" fill="url(#metalH)"/>`;
          } else if (f.president) {
            for (const [x, ww] of [[x0 - 2, 30], [x0 + 32, 36], [x1 - 28, 30]])
              b += `<rect x="${x}" y="${y + 2}" width="${ww}" height="${step - 4}" rx="${(step - 4) / 2}" fill="url(#metal)"/>`;
          } else if (f.halfmoon) {
            b += `<rect x="${x0 - 2}" y="${y + 2}" width="${w + 4}" height="26" rx="5" fill="url(#metalH)"/>`;
            b += `<path d="M${x0 + 24} ${y + 4} Q${x0 + 50} ${y + 15} ${x0 + 24} ${y + 26} M${x1 - 24} ${y + 4} Q${x1 - 50} ${y + 15} ${x1 - 24} ${y + 26}" stroke="${shade(caseC, -0.35)}" stroke-width="2.5" fill="none"/>`;
          } else {
            b += `<rect x="${x0 + 30}" y="${y + 2}" width="${w - 60}" height="26" rx="6" fill="url(#metalH)"/>`;
            b += `<rect x="${x0 - 2}" y="${y + 2}" width="30" height="26" rx="6" fill="url(#metal)"/>`;
            b += `<rect x="${x1 - 28}" y="${y + 2}" width="30" height="26" rx="6" fill="url(#metal)"/>`;
          }
        }
        continue;
      }
      const taper = top ? `M${x0 - 4} ${y0} L${x1 + 4} ${y0} L${x1} ${y1} L${x0} ${y1} Z` : `M${x0} ${y0} L${x1} ${y0} L${x1 + 4} ${y1} L${x0 - 4} ${y1} Z`;
      const fill = f.mesh ? 'url(#mesh)' : f.checkerstrap ? 'url(#checkerS)' : 'url(#strapG)';
      b += `<path d="${taper}" fill="${fill}"/>`;
      if (f.checkerstrap) b += `<path d="${taper}" fill="url(#strapG)" opacity="0.35"/>`;
      if (!f.mesh && !f.rubber && !f.checkerstrap)
        b += `<path d="M${x0 + 9} ${y0} L${x0 + 9} ${y1} M${x1 - 9} ${y0} L${x1 - 9} ${y1}" stroke="${f.redaccents ? '#D2302A' : shade(strap, 0.35)}" stroke-width="2.5" stroke-dasharray="9 7" opacity="0.8"/>`;
      if (!top && !f.mesh) for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${y0 + 60 + i * 30}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
      if (f.rubber && !f.checkerstrap) {
        b += `<path d="M${x0 + 20} ${y0} L${x0 + 20} ${y1} M${x1 - 20} ${y0} L${x1 - 20} ${y1}" stroke="${shade(strap, 0.15)}" stroke-width="3" opacity="0.5"/>`;
        if (f.redaccents) b += `<rect x="${x0 + 28}" y="${y0}" width="6" height="${y1 - y0}" fill="#D2302A" opacity="0.85"/>`;
      }
    }
    return b;
  }

  function crownAt(deg, size, caseC, ribs) {
    const w = 30 * size, h = 32 * size;
    let s = `<g ${rot(deg - 90)}><rect x="${f1(334 + (size - 1) * 6)}" y="${f1(CY - h / 2)}" width="${f1(w)}" height="${f1(h)}" rx="${f1(6 * size)}" fill="url(#metalH)"/>`;
    for (let i = 0; i < (ribs || 4); i++) s += `<path d="M${f1(341 + i * 6 * size)} ${f1(CY - h / 2 + 2)} L${f1(341 + i * 6 * size)} ${f1(CY + h / 2 - 2)}" stroke="${shade(caseC, -0.45)}" stroke-width="2" opacity="0.6"/>`;
    return s + '</g>';
  }

  function crowns(f, caseC) {
    let b = '';
    if (f.ventura) {
      pushTo('crowns', { deg: 90, size: 1.15, kind: 'crown' });
      b += `<path d="M338 261 L372 270 L372 290 L338 299 Z" fill="url(#metalH)"/>`;
      b += `<rect x="370" y="265" width="26" height="30" rx="8" fill="url(#metalH)"/>`;
      for (let i = 0; i < 4; i++) b += `<path d="M${376 + i * 5} 267 L${376 + i * 5} 293" stroke="${shade(caseC, -0.45)}" stroke-width="2" opacity="0.6"/>`;
      return b;
    }
    const main = f.leftcrown ? 270 : f.crown4 ? 120 : 90;
    const crown = (deg, size) => pushTo('crowns', { deg, size, kind: 'crown' });
    if (f.guards) { b += `<path d="M322 246 L352 254 L352 306 L322 314 Z" fill="url(#metal)" ${rot(main - 90)}/>`; pushTo('crowns', { deg: main, size: 1, kind: 'guard' }); }
    if (f.twocrown) { b += crownAt(60, 0.85, caseC) + crownAt(120, 0.85, caseC); crown(60, 0.85); crown(120, 0.85); }
    else { const sz = f.bigcrown ? 1.45 : f.oversize ? 1.15 : 1; b += crownAt(main, sz, caseC, f.bigcrown ? 6 : 4); crown(main, sz); }
    if (f.gemcrown) b += `<g ${rot(main - 90)}><path d="M364 268 L378 280 L364 292 L356 280 Z" fill="#EEF3F8" stroke="#8A96A2" stroke-width="1.2"/><path d="M364 268 L364 292 M356 280 L378 280" stroke="#FFFFFF" stroke-width="0.8" opacity="0.8"/></g>`;
    if (f.valve) { b += crownAt(300, 0.7, caseC, 3); crown(300, 0.7); }
    if (f.chrono || f.mrdaddy) {
      const pw = f.screwpush ? 34 : 30, ph = f.screwpush ? 26 : 22;
      for (const a of [-40, 40]) {
        pushTo('crowns', { deg: 90 + a, size: ph / 32, len: pw / 30, kind: f.screwpush ? 'screwpush' : 'pusher' });
        b += `<rect x="334" y="${CY - ph / 2}" width="${pw}" height="${ph}" rx="5" fill="url(#metalH)" ${rot(a)}/>`;
        if (f.screwpush) b += `<rect x="334" y="${CY - ph / 2}" width="12" height="${ph}" rx="3" fill="${shade(caseC, -0.25)}" ${rot(a)}/>`;
      }
    }
    return b;
  }

  function caseBody(f, caseC, big) {
    let b = '';
    if (f.hypercar) {
      INFO.case = [HYPER_CASE];
      // Egzoz boruları 3D'de kasanın altındaki çıkıntılar
      for (const x of [134, 200, 266]) pushTo('blocks', { kind: 'lug', x: x - 26, y: 428, w: 52, h: 44 });
      return hypercarCase(caseC);
    }
    if (f.reverso) {
      const c = REV_CASE;
      INFO.case = [PATH.rect(c.x, c.y, c.w, c.h, c.rx)];
      return reversoCase(caseC);
    }
    if (f.porthole) INFO.case = [PATH.of(portholePath(118, 22))];
    else if (f.ventura) INFO.case = [venturaPath(0)];
    else if (f.cushion) INFO.case = ['M90 186 Q100 140 200 138 Q300 140 310 186 Q338 280 310 374 Q300 420 200 422 Q100 420 90 374 Q62 280 90 186 Z'];
    else if (f.square) INFO.case = [PATH.rect(70, 150, 260, 260, 46)];
    else INFO.case = [PATH.circle(Math.round(142 * big))];
    if (f.porthole) {
      if (f.ears) for (const s of [-1, 1]) {
        b += `<rect x="${s < 0 ? 52 : 318}" y="246" width="30" height="68" rx="12" fill="url(#metalH)"/>`;
        pushTo('blocks', { kind: 'ear', x: s < 0 ? 52 : 318, y: 246, w: 30, h: 68 });
      }
      b += portholePath(118, 22).replace('/>', ` fill="url(#metal)"/>`);
      b += portholePath(118, 20).replace('/>', ` fill="none" stroke="${shade(caseC, 0.6)}" stroke-width="2.5" opacity="0.7"/>`);
    } else if (f.ventura) {
      // Üst üste binmiş çelik katmanlar: dış gövde ve kenarlara paralel iki oluk
      const d = venturaPath(0);
      b += `<path d="${d}" fill="url(#metal)"/>`;
      b += `<path d="${d}" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.6"/>`;
      for (const k of [5, 9]) b += `<path d="${venturaPath(k)}" fill="none" stroke="${shade(caseC, -0.5)}" stroke-width="1.4" opacity="0.5"/>`;
    } else if (f.cushion) {
      b += `<path d="M90 186 Q100 140 200 138 Q300 140 310 186 Q338 280 310 374 Q300 420 200 422 Q100 420 90 374 Q62 280 90 186 Z" fill="url(#metal)"/>`;
      b += `<path d="M90 186 Q100 140 200 138 Q300 140 310 186 Q338 280 310 374 Q300 420 200 422 Q100 420 90 374 Q62 280 90 186 Z" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.6"/>`;
    } else if (f.square) {
      b += `<rect x="70" y="150" width="260" height="260" rx="46" fill="url(#metal)"/>`;
      b += `<rect x="72" y="152" width="256" height="256" rx="44" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
      b += `<rect x="88" y="168" width="224" height="224" rx="34" fill="${shade(caseC, -0.12)}"/>`;
    } else {
      const R = Math.round(142 * big);
      b += `<circle cx="${CX}" cy="${CY}" r="${R}" fill="url(#metal)"/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${R - 2}" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
      if (f.oversize) for (let i = 0; i < 4; i++) {
        const [x, y] = pol(R - 9, 45 + i * 90);
        b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="6" fill="${shade(caseC, 0.35)}" stroke="${shade(caseC, -0.5)}" stroke-width="1.5"/><path d="M${f1(x - 3.5)} ${f1(y)} L${f1(x + 3.5)} ${f1(y)}" stroke="${shade(caseC, -0.55)}" stroke-width="2"/>`;
      }
    }
    return b;
  }

  function bezelRing(f, m, caseC, dial, dr) {
    // 3D: çerçevenin dış hattı ve kasanın üstünden yüksekliği
    const ringBezel = f.bezel || f.diver || f.tachy || f.bezel24 || f.bezelnums || f.sliderule || f.rainbow || f.baguettebezel;
    if (f.hypercar) { INFO.bezel = [PATH.rect(106, 152, 188, 252, 42)]; INFO.bezelH = 0.03; return ''; }
    if (f.reverso) { INFO.bezel = [PATH.rect(112, 160, 176, 240, 8)]; INFO.bezelH = 0.012; return ''; }
    if (f.porthole) { INFO.bezel = [PATH.of(portholePath(118, 6))]; INFO.bezelH = 0.04; }
    else if (f.ventura) { INFO.bezel = [venturaPath(VENTURA_BEZEL)]; INFO.bezelH = 0.025; }
    else if (f.square) { INFO.bezel = [PATH.rect(88, 168, 224, 224, 34)]; INFO.bezelH = 0.012; }
    else if (f.dodeca) { INFO.bezel = [PATH.poly(Array.from({ length: 12 }, (_, i) => pol(136, i * 30 + 15)))]; INFO.bezelH = 0.1; }
    else if (f.scallop) { INFO.bezel = [PATH.circle(137)]; INFO.bezelH = 0.09; }
    else if (f.grip) { INFO.bezel = [PATH.circle(136)]; INFO.bezelH = 0.11; }
    else if (ringBezel) { INFO.bezel = [PATH.circle(130)]; INFO.bezelH = 0.1; }
    else if (f.fluted || f.coinedge) { INFO.bezel = [PATH.circle(130)]; INFO.bezelH = 0.075; }
    else if (f.claws) { INFO.bezel = [PATH.circle(128)]; INFO.bezelH = 0.05; }
    else if (f.thin) { INFO.bezel = [PATH.circle(dr + 6)]; INFO.bezelH = 0.015; }
    else { INFO.bezel = [PATH.circle(128)]; INFO.bezelH = 0.05; }
    let b = '';
    const mark = '#EDEDED';
    if (f.porthole) {
      b += portholePath(118, 6).replace('/>', ` fill="${shade(caseC, 0.12)}"/>`);
      b += portholePath(118, 6).replace('/>', ` fill="none" stroke="${shade(caseC, -0.3)}" stroke-width="2"/>`);
      b += portholePath(dr, 4).replace('/>', ` fill="${shade(caseC, -0.25)}"/>`);
      return b;
    }
    if (f.square) return b;
    if (f.rainbow || f.baguettebezel) {
      // Baget kesim taşlı çerçeve: gökkuşağı renkleri ya da beyaz pırlanta
      const R0 = 130, n = 36, h = R0 - dr - 7;
      b += `<circle cx="${CX}" cy="${CY}" r="${R0}" fill="${f.rainbow ? shade(caseC, 0.15) : '#111214'}" stroke="${shade(caseC, -0.45)}" stroke-width="2"/>`;
      for (let i = 0; i < n; i++) b += baguette(CX, CY - R0 + 3, 18.5, h, f.rainbow ? rainbowAt(i / n) : '#EEF3F8', i * 360 / n);
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 2}" fill="none" stroke="${shade(caseC, 0.3)}" stroke-width="2.5"/>`;
      return b;
    }
    if (f.hscrews || f.bezelscrews) {
      // Vidalı çerçeve (H vidalar ya da yuvarlak vidalar)
      b += `<circle cx="${CX}" cy="${CY}" r="130" fill="${shade(caseC, -0.15)}"/><circle cx="${CX}" cy="${CY}" r="127" fill="url(#metal)"/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 3}" fill="${shade(caseC, -0.3)}"/>`;
      const n = f.hscrews ? 6 : 8;
      for (let i = 0; i < n; i++) {
        const a = f.hscrews ? 30 + i * 60 : 22.5 + i * 45, [x, y] = pol(121, a);
        b += f.hscrews ? hScrew(x, y, a) : screw(x, y, 5.5, '#C9CED4', a + 30);
      }
      return b;
    }
    if (f.ventura) {
      const d = venturaPath(VENTURA_BEZEL);
      b += `<path d="${d}" fill="${shade(caseC, 0.3)}"/><path d="${d}" fill="none" stroke="${shade(caseC, -0.35)}" stroke-width="2" opacity="0.8"/>`;
      return b;
    }
    if (f.dodeca) {
      const pts = Array.from({ length: 12 }, (_, i) => pol(136, i * 30 + 15).map(f1).join(',')).join(' ');
      b += `<polygon points="${pts}" fill="url(#metal)" stroke="${shade(caseC, -0.35)}" stroke-width="2"/>`;
      for (let i = 0; i < 12; i++) b += `<rect x="194" y="143" width="12" height="10" rx="2" fill="${shade(caseC, 0.35)}" stroke="${shade(caseC, -0.4)}" stroke-width="1" ${rot(i * 30)}/>`;
    }
    if (f.scallop) {
      let p = '';
      for (let i = 0; i <= 120; i++) {
        const a = i * 3, r = 134 + 3.5 * Math.cos(i * Math.PI / 2.5);
        const [x, y] = pol(r, a);
        p += (i ? 'L' : 'M') + f1(x) + ' ' + f1(y) + ' ';
      }
      b += `<path d="${p}Z" fill="url(#metal)" stroke="${shade(caseC, -0.35)}" stroke-width="1.5"/>`;
    }
    if (f.grip) {
      b += `<circle cx="${CX}" cy="${CY}" r="136" fill="${shade(caseC, -0.2)}"/>`;
      for (let i = 0; i < 36; i++) b += `<rect x="194" y="144" width="12" height="18" rx="2" fill="url(#metalH)" ${rot(i * 10)}/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 4}" fill="${shade(caseC, -0.3)}"/>`;
      return b;
    }
    const insert = f.bezel || ((f.diver || f.bezelnums || f.bezel24) ? shade(dial, -0.45) : f.tachy ? '#161616' : null);
    if (insert || f.tachy) {
      const c1 = insert || '#161616', c2 = f.bezel2 || c1;
      const R0 = f.dodeca ? 124 : 130;
      b += `<path d="M${CX - R0} ${CY} A${R0} ${R0} 0 0 1 ${CX + R0} ${CY} Z" fill="${c1}"/><path d="M${CX - R0} ${CY} A${R0} ${R0} 0 0 0 ${CX + R0} ${CY} Z" fill="${c2}"/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${R0}" fill="none" stroke="${shade(caseC, 0.3)}" stroke-width="2"/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 1}" fill="none" stroke="${shade(caseC, 0.2)}" stroke-width="2"/>`;
      const rm = (R0 + dr) / 2;
      if (f.tachy) {
        // Takimetre: 3600 / saniye
        for (const v of [500, 400, 300, 250, 200, 180, 160, 140, 120, 110, 100, 90, 80, 70, 65]) {
          const a = 3600 / v * 6;
          b += `<text x="${CX}" y="${f1(CY - rm + 5)}" ${FONT} font-size="12" font-weight="bold" fill="${mark}" text-anchor="middle" ${rot(a)}>${v}</text>`;
          b += `<rect x="199" y="${f1(CY - R0 + 1)}" width="2" height="5" fill="${mark}" ${rot(a)}/>`;
        }
        b += arcText('TAKİMETRE', rm - 5, 0, 5.2, 9, mark, 'font-weight="bold"');
      } else if (f.bezel24) {
        for (let h = 2; h < 24; h += 2) b += `<text x="${CX}" y="${f1(CY - rm + 6)}" ${FONT} font-size="15" font-weight="bold" fill="${mark}" text-anchor="middle" ${rot(h * 15)}>${h}</text>`;
        for (let h = 1; h < 24; h += 2) b += `<rect x="198.5" y="${f1(CY - rm - 4)}" width="3" height="8" fill="${mark}" ${rot(h * 15)}/>`;
        b += `<path d="M${CX - 9} ${CY - R0 + 4} L${CX + 9} ${CY - R0 + 4} L${CX} ${CY - R0 + 18} Z" fill="#F7E9A8"/>`;
      } else if (f.sliderule) {
        for (let i = 0; i < 60; i++) b += `<rect x="199.3" y="${CY - R0 + 2}" width="1.4" height="${i % 5 ? 4 : 7}" fill="${mark}" ${rot(i * 6)}/>`;
        for (let i = 1; i < 12; i++) b += `<text x="${CX}" y="${f1(CY - rm + 6)}" ${FONT} font-size="10" fill="${mark}" text-anchor="middle" ${rot(i * 30)}>${i * 5}</text>`;
      } else if (f.bezelnums) {
        for (let i = 0; i < 60; i++) {
          if (i % 10 === 0 && i) {
            b += `<text x="${CX}" y="${f1(CY - rm + 6)}" ${FONT} font-size="17" font-weight="bold" fill="${mark}" text-anchor="middle" ${rot(i * 6)}>${i}</text>`;
          } else if (i % 5 === 0 && i) {
            b += `<rect x="197.5" y="${f1(CY - rm - 6)}" width="5" height="12" rx="1" fill="${mark}" ${rot(i * 6)}/>`;
          } else if (i < 15 && i) {
            b += `<rect x="199" y="${f1(CY - R0 + 4)}" width="2" height="7" fill="${mark}" ${rot(i * 6)}/>`;
          }
        }
        b += `<path d="M${CX - 11} ${CY - R0 + 4} L${CX + 11} ${CY - R0 + 4} L${CX} ${CY - R0 + 21} Z" fill="${mark}"/><circle cx="${CX}" cy="${CY - R0 + 11}" r="3.2" fill="#9CE0A8"/>`;
      } else {
        for (let i = 0; i < 60; i++) {
          const bg = i % 5 === 0;
          if (f.gmt && !bg) continue;
          b += `<rect x="198.5" y="${CY - R0 + 2 + (bg ? 0 : 3)}" width="${bg ? 4 : 2}" height="${bg ? 14 : 8}" fill="${mark}" ${rot(i * 6)} opacity="${bg ? 0.95 : 0.6}"/>`;
        }
        b += `<path d="M190 ${CY - R0 + 1} L210 ${CY - R0 + 1} L200 ${CY - R0 + 16} Z" fill="#F7E9A8"/>`;
      }
      return b;
    }
    if (f.fluted || f.coinedge) {
      const n = f.coinedge ? 120 : 72, wd = f.coinedge ? 2.4 : 4;
      b += `<circle cx="${CX}" cy="${CY}" r="130" fill="${shade(caseC, 0.15)}"/>`;
      for (let i = 0; i < n; i++)
        b += `<rect x="${f1(CX - wd / 2)}" y="150" width="${wd}" height="${f.coinedge ? 12 : 16}" rx="${wd / 2}" fill="${i % 2 ? shade(caseC, 0.55) : shade(caseC, -0.25)}" ${rot(i * 360 / n)}/>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 3}" fill="${shade(caseC, -0.2)}"/>`;
      return b;
    }
    if (f.claws) {
      b += `<circle cx="${CX}" cy="${CY}" r="128" fill="${shade(caseC, -0.1)}"/><circle cx="${CX}" cy="${CY}" r="125" fill="${shade(caseC, 0.2)}"/>`;
      if (f.bezelroman) {
        const RN = ['XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];
        for (let h = 0; h < 12; h++) b += `<text x="${CX}" y="${CY - 112}" ${SERIF} font-size="12" fill="${shade(caseC, -0.5)}" text-anchor="middle" ${rot(h * 30)}>${RN[h]}</text>`;
      }
      for (const a of [90, 270]) b += `<path d="M190 146 Q200 136 210 146 L208 160 L192 160 Z" fill="url(#metalH)" stroke="${shade(caseC, -0.4)}" stroke-width="1.5" ${rot(a)}/>`;
      return b;
    }
    if (f.thin) {
      b += `<circle cx="${CX}" cy="${CY}" r="${dr + 6}" fill="${shade(caseC, 0.25)}"/>`;
      return b;
    }
    b += `<circle cx="${CX}" cy="${CY}" r="128" fill="${shade(caseC, -0.12)}"/>`;
    b += `<circle cx="${CX}" cy="${CY}" r="121" fill="${shade(caseC, 0.25)}"/>`;
    return b;
  }

  function texture(f, dial, dr) {
    const L = lum(dial) < 0.5 ? '#FFFFFF' : '#000000';
    let t = '';
    if (f.ventura) for (let k = -420; k < 420; k += 8)
      t += `<path d="M${200 + k - 240} 40 L${200 + k + 240} 520 M${200 + k + 240} 40 L${200 + k - 240} 520" stroke="${L}" stroke-width="1" opacity="0.09"/>`;
    if (f.sunburst) {
      for (let i = 0; i < 90; i++) t += `<path d="M200 280 L200 ${280 - dr - 10}" stroke="${i % 2 ? '#FFFFFF' : '#000000'}" stroke-width="5" opacity="0.05" ${rot(i * 4)}/>`;
      t += `<path d="M200 280 L120 160 L160 150 Z" fill="#FFFFFF" opacity="0.06"/><path d="M200 280 L280 400 L240 410 Z" fill="#FFFFFF" opacity="0.05"/>`;
    }
    if (f.stripes) for (let y = 160; y < 400; y += 9) t += `<rect x="60" y="${y}" width="280" height="3.5" fill="${L}" opacity="0.1"/>`;
    if (f.teak) for (let x = 80; x < 320; x += 8) t += `<rect x="${x}" y="150" width="3" height="270" fill="${L}" opacity="0.1"/>`;
    if (f.waves) for (let y = 156; y < 410; y += 12)
      t += `<path d="M70 ${y} Q90 ${y - 6} 110 ${y} T150 ${y} T190 ${y} T230 ${y} T270 ${y} T310 ${y} T350 ${y}" stroke="${L}" stroke-width="3" fill="none" opacity="0.12"/>`;
    if (f.checker) t += `<rect x="60" y="150" width="280" height="270" fill="url(#checkerP)" opacity="0.9"/>`;
    if (f.waffle) t += `<rect x="60" y="150" width="280" height="270" fill="url(#waffle)" opacity="0.8"/>`;
    if (f.guilloche) {
      t += `<rect x="60" y="150" width="280" height="270" fill="url(#clous)" opacity="0.7"/>`;
      t += `<circle cx="200" cy="280" r="${dr - 30}" fill="none" stroke="${shade(dial, -0.3)}" stroke-width="1.5" opacity="0.6"/>`;
    }
    if (f.snow) {
      const r = seeded(7);
      for (let i = 0; i < 420; i++) {
        const a = r() * Math.PI * 2, d = Math.sqrt(r()) * dr, x = 200 + d * Math.cos(a), y = 280 + d * Math.sin(a);
        t += `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${f1(2 + r() * 4)}" ry="${f1(1.5 + r() * 2.5)}" fill="${r() < 0.5 ? '#FFFFFF' : '#B9C3CC'}" opacity="${f1(0.35 + r() * 0.4)}" transform="rotate(${f1(r() * 180)} ${f1(x)} ${f1(y)})"/>`;
      }
    }
    return t;
  }

  function flange(f, dial, dr, idxCol, ink) {
    let b = '';
    if (f.roulette) return rouletteRing(dr);
    if (f.hypercar || f.reverso || f.opera) return '';
    if (f.skeleton) {
      // İskelet saatte mekanizmanın üstünde ince dakika halkası
      const clear = f.sapphire;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr - 8}" fill="none" stroke="${clear ? '#F2F5F8' : shade(dial, -0.35)}" stroke-width="16" opacity="${clear ? 0.55 : 0.92}"/>`;
      for (let i = 0; i < 60; i++) b += `<rect x="199.3" y="${f1(CY - dr + 2)}" width="1.4" height="${i % 5 ? 5 : 10}" fill="${clear ? '#2A2D33' : idxCol}" opacity="0.85" ${rot(i * 6)}/>`;
      return b;
    }
    if (f.ventura) {
      // Dakika çizgileri üçgenin kenarını izler; 12 ile 2 arasında kırmızı bölge
      for (let i = 0; i < 60; i++) {
        if (i % 5 === 0) continue;
        const r = venturaR(i * Math.PI / 30, VENTURA_DIAL) - 3, red = i > 0 && i < 10;
        b += `<rect x="${red ? 198.6 : 199.3}" y="${f1(CY - r)}" width="${red ? 2.8 : 1.4}" height="${red ? 12 : 5}" fill="${red ? '#D2302A' : idxCol}" opacity="${red ? 0.95 : 0.5}" ${rot(i * 6)}/>`;
      }
      // Model adı ve yanında kırmızı çizgi
      b += `<text x="236" y="298" ${FONT} font-size="8" font-weight="bold" letter-spacing="2" fill="${ink}" opacity="0.9" text-anchor="middle">VENTURA</text>`;
      b += `<rect x="212" y="301" width="24" height="2" fill="#D2302A"/>`;
      return b;
    }
    if (f.compass) {
      // İç döner pusula halkası (kadranın kenarında, ayrı tonda)
      b += `<circle cx="${CX}" cy="${CY}" r="${dr}" fill="none" stroke="${shade(dial, -0.25)}" stroke-width="22"/>`;
      const P = ['K', 'D', 'G', 'B'];
      for (let i = 0; i < 4; i++) b += `<text x="${CX}" y="${f1(CY - dr + 15)}" ${FONT} font-size="13" font-weight="bold" fill="${i === 0 ? '#E0483C' : ink}" text-anchor="middle" ${rot(i * 90)}>${P[i]}</text>`;
      for (let i = 0; i < 36; i++) if (i % 9) b += `<rect x="199.2" y="${f1(CY - dr + 3)}" width="1.6" height="7" fill="${ink}" opacity="0.8" ${rot(i * 10)}/>`;
      return b;
    }
    if (f.tachyflange) {
      b += `<circle cx="${CX}" cy="${CY}" r="${dr - 18}" fill="none" stroke="${ink}" stroke-width="1.2" opacity="0.7"/>`;
      for (const v of [500, 300, 200, 150, 120, 100, 90, 80, 70]) {
        const a = 3600 / v * 6;
        b += `<text x="${CX}" y="${f1(CY - dr + 11)}" ${FONT} font-size="8.5" fill="${ink}" text-anchor="middle" ${rot(a)}>${v}</text>`;
      }
      for (let i = 0; i < 60; i++) b += `<rect x="199.4" y="${f1(CY - dr + 13)}" width="1.2" height="4" fill="${ink}" opacity="0.7" ${rot(i * 6)}/>`;
      return b;
    }
    if (f.pointerdate) {
      for (let d = 2; d <= 30; d += 2) b += `<text x="${CX}" y="${f1(CY - dr + 12)}" ${FONT} font-size="9" font-weight="bold" fill="${ink}" text-anchor="middle" ${rot((d - 1) * 360 / 31)}>${d}</text>`;
      b += `<circle cx="${CX}" cy="${CY}" r="${dr - 16}" fill="none" stroke="${ink}" stroke-width="1" opacity="0.5"/>`;
      return b;
    }
    if (f.rail || f.field) {
      b += `<circle cx="${CX}" cy="${CY}" r="${dr - 4}" fill="none" stroke="${ink}" stroke-width="1.2" opacity="0.75"/><circle cx="${CX}" cy="${CY}" r="${dr - 11}" fill="none" stroke="${ink}" stroke-width="1.2" opacity="0.75"/>`;
      for (let i = 0; i < 60; i++) b += `<rect x="199.4" y="${f1(CY - dr + 4)}" width="1.2" height="7" fill="${ink}" opacity="0.75" ${rot(i * 6)}/>`;
      return b;
    }
    // Dakika çizgileri
    if (!f.square) for (let i = 0; i < 60; i++) {
      if (i % 5 === 0) continue;
      b += `<rect x="199.2" y="${f1(CY - dr + 4)}" width="1.6" height="6" fill="${idxCol}" opacity="0.55" ${rot(i * 6)}/>`;
    }
    return b;
  }

  function dateAt3(f) { return f.date && !f.date6 && !f.chrono && !f.pointerdate && !f.mrdaddy; }

  function indices(f, dial, dr, idxCol, ink) {
    let b = '';
    if (f.opera || f.hypercar || f.reverso) return b;
    if (f.roulette) {
      // Çarkın içindeki küçük kadranda uçurtma biçimli altın indeksler
      for (let h = 0; h < 12; h++) {
        const r0 = 76, big = h % 3 === 0;
        b += `<path d="M200 ${CY - r0} L${big ? 206 : 204.5} ${CY - r0 + (big ? 8 : 6)} L200 ${CY - r0 + (big ? 22 : 16)} L${big ? 194 : 195.5} ${CY - r0 + (big ? 8 : 6)} Z" fill="${GOLD}" stroke="${shade(GOLD, -0.4)}" stroke-width="0.8" ${rot(h * 30)}/>`;
      }
      return b;
    }
    const skip3 = dateAt3(f), skip6 = f.date6 || f.smallsec || f.moon || f.tourbillon || f.sunmoon;
    const lumeFill = f.cream ? CREAM : '#F4F2E8';
    const inner = f.compass ? dr - 24 : f.pointerdate || f.tachyflange ? dr - 20 : f.rail || f.field ? dr - 13 : dr - 8;
    const edge = (h, inset) => {
      const a = h * Math.PI / 6, dx = Math.sin(a), dy = -Math.cos(a);
      if (f.square) { const hx = 96 - inset; const t = Math.min(hx / Math.max(1e-6, Math.abs(dx)), hx / Math.max(1e-6, Math.abs(dy))); return [CX + dx * t, CY + dy * t]; }
      return [CX + dx * (inner - inset), CY + dy * (inner - inset)];
    };
    const numeral = (h, txt, size, col, font) => {
      const [x, y] = edge(h, size * 0.62);
      return `<text x="${f1(x)}" y="${f1(y + size * 0.36)}" ${font || FONT} font-size="${size}" font-weight="bold" fill="${col}" text-anchor="middle">${txt}</text>`;
    };
    const baton = (h, w, len, col, extra) => `<rect x="${f1(CX - w / 2)}" y="${f1(CY - inner + 2)}" width="${w}" height="${len}" rx="2" fill="${col}" ${extra || ''} ${rot(h * 30)}/>`;
    if (f.ventura) {
      // Çubuk indeksler üçgen kadranın kenarından merkeze bakar; 12'de çift çubuk, 3'te kurma koluna bakan ok
      for (let h = 0; h < 12; h++) {
        const R = venturaR(h * Math.PI / 6, VENTURA_DIAL), y = f1(CY - R + 11);
        if (h === 3) {
          b += `<path d="M${f1(CX + R - 50)} ${CY - 7} L${f1(CX + R - 11)} ${CY} L${f1(CX + R - 50)} ${CY + 7} Z" fill="${idxCol}" stroke="#8E8E8E" stroke-width="1.5"/>`;
          continue;
        }
        const len = h % 3 === 0 ? 13 : 12;
        if (h === 0) b += `<rect x="${CX - 8}" y="${y}" width="6" height="${len}" rx="1.5" fill="${idxCol}"/><rect x="${CX + 2}" y="${y}" width="6" height="${len}" rx="1.5" fill="${idxCol}"/>`;
        else b += `<rect x="${CX - 3}" y="${y}" width="6" height="${len}" rx="1.5" fill="${idxCol}" ${rot(h * 30)}/>`;
      }
      return b;
    }

    for (let h = 0; h < 12; h++) {
      if (h === 0 && f.skip12) continue;
      if (h === 3 && (skip3 || (f.chrono && !f.chrono2 && false))) continue;
      if (h === 6 && skip6 && !f.arabic && !f.field) continue;
      if (f.doubletourbillon && h >= 4 && h <= 8) continue;
      if (f.rainbowidx || f.gemidx) {
        // Baget kesim taş indeksler (alt kadranların hizasındakiler yok)
        if (f.chrono && !f.chrono2 && h && h % 3 === 0) continue;
        if (f.chrono2 && (h === 3 || h === 9)) continue;
        const col = f.rainbowidx ? rainbowAt(h / 12) : '#EEF3F8';
        if (h === 0) b += baguette(CX - 6, CY - inner + 2, 8, 24, col) + baguette(CX + 6, CY - inner + 2, 8, 24, col);
        else b += baguette(CX, CY - inner + 2, 9, h % 3 ? 20 : 24, col, h * 30);
        continue;
      }
      if (f.chrono && (h === 3 || h === 9 || h === 6) && !f.chrono2 && !f.mega) {
        // Alt kadranların hizasında kısa indeks
        b += baton(h, 6, 10, idxCol);
        continue;
      }
      if (f.chrono2 && (h === 3 || h === 9)) continue;
      if (f.mrdaddy) { if (h % 3) b += baton(h, 5, 12, idxCol); continue; }
      if (f.romans) {
        if (h === 0 && f.moon && f.tourbillon) continue;
        const RN = ['XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];
        b += numeral(h, RN[h], h % 3 ? 18 : 22, idxCol, SERIF);
        continue;
      }
      if (f.arabic || f.arabicblue) {
        const n = h === 0 ? 12 : h;
        b += numeral(h, n, f.arabicblue ? 22 : 24, f.arabicblue ? BLUE : idxCol, f.arabicblue ? SERIF : FONT);
        continue;
      }
      if (f.field) {
        b += numeral(h, h === 0 ? 12 : h, 24, ink);
        const [x, y] = edge(h, 42);
        b += `<text x="${f1(x)}" y="${f1(y + 4)}" ${FONT} font-size="10" font-weight="bold" fill="#D2302A" text-anchor="middle">${h === 0 ? 24 : h + 12}</text>`;
        continue;
      }
      if (f.alpinist) {
        if (h % 2 === 0) b += numeral(h, h === 0 ? 12 : h, 22, GOLD);
        else b += `<path d="M${CX - 6} ${CY - inner + 4} L${CX + 6} ${CY - inner + 4} L${CX} ${CY - inner + 20} Z" fill="${GOLD}" ${rot(h * 30)}/>`;
        continue;
      }
      if (f.pilot && h % 3 === 0) { b += numeral(h, h === 0 ? 12 : h, 28, idxCol); continue; }
      if (f.subdots || f.dots) {
        if (h === 0) {
          b += `<path d="M${CX - 13} ${CY - inner + 3} L${CX + 13} ${CY - inner + 3} L${CX} ${CY - inner + 26} Z" fill="${lumeFill}" stroke="${idxCol === GOLD ? GOLD : '#9A9A9A'}" stroke-width="2"/>`;
        } else if (f.subdots && (h === 6 || h === 9 || h === 3)) {
          b += baton(h, 11, 24, lumeFill, `stroke="#9A9A9A" stroke-width="2"`);
        } else {
          const [x, y] = edge(h, f.dots ? 14 : 12);
          b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f.dots ? 11 : 9}" fill="${lumeFill}" stroke="${idxCol === GOLD ? GOLD : '#9A9A9A'}" stroke-width="2.5"/>`;
        }
        continue;
      }
      if (f.bigidx) {
        b += `<path d="M${CX - 8} ${CY - inner + 2} L${CX + 8} ${CY - inner + 2} L${CX + 5} ${CY - inner + 30} L${CX - 5} ${CY - inner + 30} Z" fill="${lumeFill}" stroke="${idxCol}" stroke-width="2" ${rot(h * 30)}/>`;
        continue;
      }
      if (f.arrowidx) {
        b += `<path d="M${CX - 6} ${CY - inner + 2} L${CX + 6} ${CY - inner + 2} L${CX + 6} ${CY - inner + 16} L${CX} ${CY - inner + 26} L${CX - 6} ${CY - inner + 16} Z" fill="${idxCol}" stroke="${shade(dial, -0.5)}" stroke-width="1" ${rot(h * 30)}/>`;
        continue;
      }
      const quarter = h % 3 === 0;
      if (h === 0 && (f.double12 || f.luxury)) {
        b += `<rect x="${CX - 10}" y="${CY - inner + 2}" width="7" height="24" rx="2" fill="${idxCol}"/><rect x="${CX + 3}" y="${CY - inner + 2}" width="7" height="24" rx="2" fill="${idxCol}"/>`;
        continue;
      }
      const w = f.baton ? (quarter ? 9 : 7) : quarter ? 10 : 6, len = f.baton ? 22 : quarter ? 22 : 16;
      b += baton(h, w, len, idxCol);
      if (f.dauphine || f.goldidx || f.luxury) b += baton(h, 1.6, len - 4, '#FFFFFF', 'opacity="0.55"');
    }
    if (f.star) {
      const [x, y] = [CX, CY + 62];
      b += `<path d="M${x} ${y - 9} L${x + 2.6} ${y - 2.6} L${x + 9} ${y} L${x + 2.6} ${y + 2.6} L${x} ${y + 9} L${x - 2.6} ${y + 2.6} L${x - 9} ${y} L${x - 2.6} ${y - 2.6} Z" fill="${GOLD}"/>`;
    }
    return b;
  }

  function numeralsAt12(f) { return !!(f.arabic || f.arabicblue || f.field); }

  function brandMarks(m, f, dial, dr, idxCol, ink, accent, box) {
    let b = '';
    if (!m.brand) {
      if (m.tier === 0 && !f.romans) b += `<text x="200" y="238" ${FONT} font-size="11" letter-spacing="2" fill="${ink}" opacity="0.55" text-anchor="middle">QUARTZ</text>`;
      return b;
    }
    // Marka yazısı 12'deki rakamların/işaretlerin altına iner: rakamlı kadranda daha aşağıda ve küçük
    const nums = numeralsAt12(f);
    let top = f.chrono2 ? 222 : 220;
    if (f.arabic || f.arabicblue || f.field) top = f.field ? 246 : 244;
    else if (f.romans) top = 234;
    else if (f.pilot) top = 236;
    else if (f.dots) top = 238;
    if (f.daymonth) top = nums ? 250 : 236;
    if (f.dayarc) top = 256;
    if (f.moon && f.tourbillon) top = 256;
    if (f.mrdaddy) top = 262;
    if (f.ventura) top = 247;
    if (f.roulette) top = 244;
    if (f.hypercar) top = 149;
    if (f.reverso) top = 226;
    if (f.opera) top = 236;
    if (f.skeleton && !box && !f.opera && !f.roulette) top = 216;
    // Üçgen kadranda tepe sağa doğru alçalır: marka merkezin solunda durur
    const bx = f.ventura ? 184 : 200;
    const col = ink;
    let brand = m.brand.toLocaleUpperCase('tr-TR'), font = FONT, size = nums ? 16 : 19, spacing = nums ? 2 : 2.5, weight = 'bold', style = '';
    switch (m.brand) {
      case 'Roler': {
        // Taç amblemi
        const y = top - (f.dayarc ? 28 : 32);
        b += `<path d="M186 ${y + 14} L184 ${y + 2} L190 ${y + 8} L193 ${y} L197 ${y + 8} L200 ${y - 2} L203 ${y + 8} L207 ${y} L210 ${y + 8} L216 ${y + 2} L214 ${y + 14} Z" fill="${GOLD}" stroke="${shade(GOLD, -0.4)}" stroke-width="1"/>`;
        for (const x of [184, 193, 200, 207, 216]) b += `<circle cx="${x}" cy="${x === 200 ? y - 3 : x === 184 || x === 216 ? y + 1 : y - 1}" r="2" fill="${GOLD}"/>`;
        font = SERIF; size = f.dayarc ? 16 : 18; spacing = 2;
        break;
      }
      case 'Psi':
        b += `<text x="200" y="${top - 16}" ${SERIF} font-size="26" fill="${col}" text-anchor="middle">Ψ</text>`;
        font = SERIF; size = 17; spacing = 3;
        break;
      case 'Tagg':
        b += `<path d="M176 ${top - 22} L224 ${top - 22} L224 ${top - 4} Q224 ${top + 6} 200 ${top + 10} Q176 ${top + 6} 176 ${top - 4} Z" fill="${dark(dial) ? '#1C1C1C' : '#FFFFFF'}" stroke="${accent || '#C8372D'}" stroke-width="2.5"/>`;
        size = 14; spacing = 1;
        break;
      case 'Petek': {
        const y = top - 24;
        b += `<path d="M200 ${y - 9} Q203 ${y - 3} 209 ${y} Q203 ${y + 3} 200 ${y + 9} Q197 ${y + 3} 191 ${y} Q197 ${y - 3} 200 ${y - 9} Z" fill="${col}" opacity="0.9"/>`;
        font = SERIF; size = nums ? 15 : 17; spacing = 2; weight = 'normal';
        b += `<text x="200" y="${top + 13}" ${SERIF} font-size="9" letter-spacing="3" fill="${col}" opacity="0.8" text-anchor="middle">CENEVRE</text>`;
        break;
      }
      case 'Shortines':
        b += `<path d="M200 ${top - 24} l-18 -6 l6 8 l-10 -1 l8 6 Z M200 ${top - 24} l18 -6 l-6 8 l10 -1 l-8 6 Z" fill="${col}" opacity="0.85"/><rect x="197" y="${top - 30}" width="6" height="10" rx="1" fill="${col}"/>`;
        font = SERIF; size = nums ? 15 : 17; spacing = nums ? 1.5 : 2;
        break;
      case 'Mango':
        b += `<path d="M192 ${top - 30} L208 ${top - 30} L208 ${top - 20} Q200 ${top - 14} 192 ${top - 20} Z" fill="#C8372D"/>`;
        break;
      case 'Kissot':
        b += `<text x="200" y="${top + 12}" ${FONT} font-size="8" letter-spacing="2" fill="${col}" opacity="0.75" text-anchor="middle">1853</text>`;
        break;
      case 'Dizel':
        brand = 'DIZEL'; size = f.mrdaddy ? 20 : 26; spacing = 0; style = 'font-style="italic"';
        b += f.mrdaddy ? `<rect x="176" y="${top + 5}" width="48" height="3" fill="${accent || '#D2302A'}"/>` : `<rect x="168" y="${top + 6}" width="64" height="3" fill="${accent || '#D2302A'}"/>`;
        break;
      case 'Timeks':
        size = nums ? 16 : 18; spacing = nums ? 2.5 : 3;
        if (f.field) b += `<text x="200" y="${CY + 42}" ${FONT} font-size="9" letter-spacing="2" fill="${ink}" opacity="0.7" text-anchor="middle">IŞIKLI GECE</text>`;
        break;
      case 'People':
        brand = 'PEOPLE'; spacing = nums ? 2 : f.dots ? 1.5 : 3; if (f.dots) size = 17;
        break;
      case 'Hamilten':
        size = f.ventura ? 12 : nums ? 15 : 17; spacing = f.ventura ? 2 : 3;
        break;
      case 'Yakup&Ko':
        brand = 'Yakup & Ko'; font = SERIF; weight = 'normal'; spacing = 1;
        size = f.opera ? 9 : f.hypercar ? 10 : 15;
        if (!f.opera && !f.hypercar) b += `<text x="200" y="${top + 12}" ${SERIF} font-size="7.5" letter-spacing="2.5" fill="${GOLD}" opacity="0.9" text-anchor="middle">CENEVRE</text>`;
        break;
      case 'Yeger':
        brand = 'YEGER-LEKULTR'; font = SERIF; size = 11; spacing = 1; weight = 'normal';
        break;
      case 'Hublo':
        if (!f.skeleton) b += `<text x="200" y="${top - 18}" ${FONT} font-size="15" font-weight="bold" fill="${ink}" text-anchor="middle">H</text>`;
        size = 15; spacing = 1.5;
        break;
      case 'Lui Viton':
        size = 12; spacing = 2.5;
        break;
      case 'Purnel':
        font = SERIF; size = 14; spacing = 2; style = 'font-style="italic"';
        break;
      case 'Svoç':
        size = 20; spacing = 0.5; style = 'font-style="italic"';
        b += `<circle cx="236" cy="${top - 7}" r="5" fill="${RED}"/>`;
        break;
    }
    const brandFill = m.brand === 'Tagg' ? (dark(dial) ? '#F1F1EC' : '#1E1E1E') : f.opera ? '#3B2414' : m.brand === 'Yakup&Ko' ? GOLD : col;
    // İskelet kadranda yazı mekanizmanın üstündeki küçük plakada (açık plakada koyu, koyu plakada açık yazı)
    const lightPlate = f.sapphire || !dark(dial);
    if (f.skeleton && !f.opera && !f.roulette && !f.hypercar) {
      const pw = brand.length * size * 0.68 + 18;
      b += `<rect x="${f1(bx - pw / 2)}" y="${f1(top - size - 3)}" width="${f1(pw)}" height="${f1(size + 9)}" rx="4" fill="${lightPlate ? '#F4F6F8' : '#0E0F12'}" opacity="${lightPlate ? 0.85 : 0.85}"/>`;
    }
    const plateInk = f.skeleton && !f.opera && !f.roulette && !f.hypercar && m.brand !== 'Yakup&Ko' ? (lightPlate ? '#1E2126' : '#F1F1EC') : brandFill;
    INFO.brand = { x: bx, y: top, size, serif: font === SERIF, italic: !!style, bold: weight === 'bold', color: plateInk, text: brand };
    if (!isFace()) b += `<text x="${bx}" y="${top}" ${font} font-size="${size}" font-weight="${weight}" letter-spacing="${spacing}" fill="${plateInk}" text-anchor="middle" ${style}>${esc(brand)}</text>`;

    // Alt yazı (tier 2+): modelin karakteri
    if (m.tier >= 1 && !f.mrdaddy) {
      let sub = f.diver ? (m.tier >= 3 ? '300 M · DALGIÇ' : '200 M') : f.chrono ? 'KRONOGRAF' : f.gmt ? 'GMT · 24 SAAT' : f.pilot ? 'PİLOT' : m.tier >= 2 ? 'OTOMATİK' : '';
      if (m.brand === 'Roler') sub = 'İSTİRİDYE SÜREKLİ';
      if (m.brand === 'Sekio' && f.snow) sub = 'SPRING DRIVE';
      if (m.brand === 'Timeks') sub = '';
      if (f.ventura) sub = '';
      if (m.brand === 'Petek' || m.brand === 'Dizel') sub = '';
      if (m.tier >= 5 && m.brand !== 'Roler') sub = '';
      const y = top + (m.brand === 'Kissot' ? 24 : m.brand === 'Tagg' ? 26 : 17);
      if (f.dayarc || (f.daymonth && nums) || (f.moon && f.tourbillon)) sub = '';
      if (sub && !f.chrono2) b += `<text x="${bx}" y="${y}" ${FONT} font-size="${m.brand === 'Roler' ? 8.5 : 9.5}" letter-spacing="1.6" fill="${m.brand === 'Roler' && dark(dial) ? '#E9DFC2' : col}" opacity="0.75" text-anchor="middle">${sub}</text>`;
    }
    // 6'nın üstünde model adı (premium ve lüks; altta komplikasyon yoksa)
    const free6 = !f.date6 && !f.smallsec && !f.moon && !f.tourbillon && !f.sunmoon && !f.chrono && !f.chrono2 && !f.mrdaddy && !f.star && !f.powerres && !f.field && !f.subs2;
    if (m.tier >= 3 && free6 && !f.skeleton && !box && !f.doubletourbillon) {
      const word = (m.name.split(' ')[0] || '').toLocaleUpperCase('tr-TR');
      const red = m.brand === 'Roler' && f.diver;
      b += f.roulette
        ? `<text x="200" y="${CY + 50}" ${SERIF} font-size="10" letter-spacing="2" fill="${GOLD}" text-anchor="middle">${word}</text>`
        : `<text x="200" y="${CY + 64}" ${FONT} font-size="10" letter-spacing="1.8" fill="${red ? '#D9C27A' : ink}" opacity="0.8" text-anchor="middle">${word}</text>`;
    }
    return b;
  }

  function dark(c) { return lum(c) < 0.5; }

  /** Tarih rakamı: 3D'de gerçek günü göstermek için dokuda çizilmez, yeri kaydedilir. */
  function dateText(x, y, size, color) {
    INFO.date = { x, y, size, color, bold: true };
    return isFace() ? '' : `<text x="${x}" y="${y}" ${FONT} font-size="${size}" font-weight="bold" fill="${color}" text-anchor="middle">17</text>`;
  }

  /** Kayışın tekrar eden bir parçası (üst kayış, kasaya bitişik olmayan temiz bölge): 3D kayış bu desenle kaplanır. */
  function strapTile(f) {
    const [x0, x1] = strapX(f);
    let y0 = 0, y1 = 96, kind = f.rubber ? 'rubber' : 'leather';
    if (f.nato) { y1 = 48; kind = 'nato'; }
    else if (f.bracelet) { kind = 'bracelet'; if (f.president) { y0 = 20; y1 = 98; } else { y0 = 26; y1 = 116; } }
    else if (f.mesh) { y1 = 101.8; kind = 'mesh'; }
    else if (f.checkerstrap) y1 = 99;
    INFO.strap = { kind, x0, x1, y0, y1 };
  }

  function subdial(x, y, r, fill, line, handDeg, opts) {
    let s = `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${line}" stroke-width="2"/>`;
    if (opts && opts.square) s = `<rect x="${x - r}" y="${y - r}" width="${2 * r}" height="${2 * r}" rx="6" fill="${fill}" stroke="${line}" stroke-width="2"/>`;
    for (let i = 0; i < 12; i++) s += `<rect x="${f1(x - 0.8)}" y="${f1(y - r + 1)}" width="1.6" height="${i % 3 ? 3 : 5}" fill="${line}" transform="rotate(${i * 30} ${x} ${y})"/>`;
    if (opts && opts.label) s += `<text x="${x}" y="${f1(y + r * 0.55)}" ${FONT} font-size="${f1(Math.max(6, r * 0.28))}" fill="${line}" text-anchor="middle" opacity="0.85">${opts.label}</text>`;
    s += `<rect x="${f1(x - 1.4)}" y="${f1(y - r + 5)}" width="2.8" height="${f1(r - 3)}" fill="${(opts && opts.hand) || line}" transform="rotate(${handDeg} ${x} ${y})"/>`;
    s += `<circle cx="${x}" cy="${y}" r="3" fill="${(opts && opts.hand) || line}"/>`;
    return s;
  }

  function complications(m, f, dial, caseC, dr, idxCol, ink, accent) {
    let b = '';
    const sub = dark(dial) ? shade(dial, 0.16) : shade(dial, -0.1);
    const panda = f.panda ? (dark(dial) ? '#DADAD4' : '#1A1A1A') : sub;
    const pline = f.panda ? (dark(dial) ? '#222222' : '#E8E8E2') : idxCol;
    if (f.chrono2) {
      for (const [x, d] of [[150, 40], [250, 200]]) b += subdial(x, f.tourbillon ? 262 : 280, 28, panda, pline, d, { square: f.square, hand: accent || '#D2302A' });
    } else if (f.mega) {
      for (const [x, y, d] of [[150, 284, 30], [250, 284, 150], [200, 336, 250]]) b += subdial(x, y, 29, sub, idxCol, d, { hand: accent });
      b += `<circle cx="200" cy="236" r="14" fill="${sub}" stroke="${accent || idxCol}" stroke-width="2"/>` + dateText(200, 241, 12, ink);
    } else if (f.chrono) {
      const pos = [[154, 284], [246, 284], [200, 334]];
      pos.forEach(([x, y], i) => { b += f.meteorite ? meteoriteSub(x, y, 25, (x * 7 + y) % 360) + `<circle cx="${x}" cy="${y}" r="26" fill="none" stroke="${GOLD}" stroke-width="2"/>` : subdial(x, y, 25, panda, pline, (x * 7 + y) % 360, {}); });
      if (f.tachyflange || f.redsec) b += '';
    }
    if (f.mrdaddy) {
      const zones = [['İST', 200, 204, 20], ['NY', 274, 280, 140], ['TOK', 200, 356, 250], ['LON', 126, 280, 330]];
      for (const [lab, x, y, d] of zones) b += subdial(x, y, 30, sub, idxCol, d, { label: lab, hand: '#E2B33C' });
    }
    if (dateAt3(f)) {
      if (f.daydate) {
        b += `<rect x="226" y="268" width="62" height="24" rx="3" fill="#FAFAF6" stroke="${shade(caseC, -0.3)}" stroke-width="2"/>`;
        b += `<text x="245" y="286" ${FONT} font-size="13" font-weight="bold" fill="#222" text-anchor="middle">${DAYS}</text><line x1="263" y1="270" x2="263" y2="290" stroke="#999" stroke-width="1"/>` + dateText(276, 286, 15, '#222');
      } else if (f.cyclops) {
        b += `<rect x="250" y="266" width="36" height="28" rx="3" fill="#FAFAF6" stroke="${idxCol}" stroke-width="2"/>` + dateText(268, 288, 22, '#222');
      } else {
        b += `<rect x="252" y="268" width="30" height="24" rx="3" fill="#FAFAF6" stroke="${shade(caseC, -0.3)}" stroke-width="2"/>` + dateText(267, 286, 16, '#222');
      }
    }
    if (f.date6) b += `<rect x="186" y="334" width="28" height="24" rx="3" fill="#FAFAF6" stroke="${shade(caseC, -0.3)}" stroke-width="2"/>` + dateText(200, 352, 16, '#222');
    if (f.dayarc) {
      b += `<path d="M156 206 A62 62 0 0 1 244 206 L234 222 A46 46 0 0 0 166 222 Z" fill="#FAFAF6" stroke="${idxCol}" stroke-width="2"/>`;
      b += `<text x="200" y="218" ${FONT} font-size="11" font-weight="bold" letter-spacing="0.5" fill="#222" text-anchor="middle">PAZARTESİ</text>`;
    }
    if (f.daymonth && !f.reverso) {
      const wy = numeralsAt12(f) ? 206 : 196;
      for (const [x, t] of [[172, 'PZT'], [228, 'OCA']])
        b += `<rect x="${x - 19}" y="${wy}" width="38" height="20" rx="3" fill="#FAFAF6" stroke="${idxCol}" stroke-width="1.5"/><text x="${x}" y="${wy + 15}" ${FONT} font-size="12" font-weight="bold" fill="#222" text-anchor="middle">${t}</text>`;
    }
    if (f.subs2) {
      b += subdial(150, 284, 22, sub, idxCol, 60, { label: 'GÜN' }) + subdial(250, 284, 22, sub, idxCol, 200, { label: 'TARİH' });
    }
    if (f.smallsec) b += subdial(200, 340, 24, dark(dial) ? shade(dial, 0.1) : shade(dial, -0.05), idxCol, 140, {});
    if (f.powerres) {
      b += `<path d="M114 300 A40 40 0 0 1 132 250" stroke="${ink}" stroke-width="1.5" fill="none" opacity="0.8"/>`;
      for (let i = 0; i <= 6; i++) {
        const a = (200 + i * 10) * Math.PI / 180, x0 = 150 + 36 * Math.cos(a), y0 = 300 + 36 * Math.sin(a), x1 = 150 + 42 * Math.cos(a), y1 = 300 + 42 * Math.sin(a);
        b += `<path d="M${f1(x0)} ${f1(y0)} L${f1(x1)} ${f1(y1)}" stroke="${ink}" stroke-width="1.5"/>`;
      }
      b += `<path d="M150 300 L118 272" stroke="${BLUE}" stroke-width="2.5"/><circle cx="150" cy="300" r="3" fill="${BLUE}"/>`;
    }
    const moonY = f.tourbillon ? 222 : 340;
    if (f.moon) {
      b += `<path d="M168 ${moonY} A32 32 0 0 1 232 ${moonY} Z" fill="#14244A" stroke="${idxCol}" stroke-width="2"/>` +
        `<circle cx="190" cy="${moonY - 14}" r="11" fill="#F3E2A0"/><circle cx="214" cy="${moonY - 18}" r="1.8" fill="#FFF"/><circle cx="222" cy="${moonY - 7}" r="1.4" fill="#FFF"/><circle cx="178" cy="${moonY - 6}" r="1.2" fill="#FFF"/>`;
      if (!f.tourbillon) b += `<path d="M164 ${moonY} L236 ${moonY}" stroke="${idxCol}" stroke-width="2"/>`;
    }
    if (f.sunmoon) {
      b += `<circle cx="200" cy="338" r="28" fill="${idxCol}" opacity="0.9"/><path d="M174 338 A26 26 0 0 1 226 338 Z" fill="#7FB8E6"/><path d="M174 338 A26 26 0 0 0 226 338 Z" fill="#14244A"/>`;
      b += `<circle cx="188" cy="328" r="8" fill="#F7C744"/><circle cx="212" cy="348" r="6" fill="#F3E2A0"/><circle cx="216" cy="346" r="5" fill="#14244A"/>`;
      b += `<path d="M172 338 L228 338" stroke="${idxCol}" stroke-width="2"/>`;
    }
    if (f.engine) b += hyperEngine();
    if (f.opera) {
      b += operaDial(f);
      // Küçük saat kadranındaki mavi akrep-yelkovan (3D'de de dokuda sabit)
      b += `<g transform="translate(200 206) rotate(305)"><rect x="-2.5" y="-24" width="5" height="28" rx="2" fill="${BLUE}"/></g>` +
        `<g transform="translate(200 206) rotate(60)"><rect x="-1.8" y="-37" width="3.6" height="41" rx="1.5" fill="${BLUE}"/></g><circle cx="200" cy="206" r="4" fill="${GOLD}"/>`;
    }
    if (f.reverso) b += reversoDial();
    if (f.doubletourbillon) {
      b += tourbillonAt(152, 338, 36, idxCol, '#D6252F', true) + tourbillonAt(248, 338, 36, idxCol, '#D6252F', true);
      return b;
    }
    if (f.tourbillon && (f.hypercar || f.reverso || f.opera)) {
      const [x, y, r] = f.hypercar ? [200, 210, 30] : f.reverso ? [162, 340, 30] : [160, 348, 26];
      b += tourbillonAt(x, y, r, idxCol);
      return b;
    }
    if (f.tourbillon && f.constantforce && !isFace()) {
      // Sabit güç mekanizması: tourbillonun çevresinde kalp biçimli kam ve altın kollar
      b += `<circle cx="200" cy="336" r="40" fill="none" stroke="${GOLD}" stroke-width="2.5" stroke-dasharray="4 3"/>`;
      b += `<path d="M164 318 Q150 336 166 354 M236 318 Q250 336 234 354" stroke="${GOLD}" stroke-width="5" fill="none" stroke-linecap="round"/>`;
    }
    if (f.tourbillon) INFO.tourbillon = { x: 200, y: 336, r: 26 };
    if (f.tourbillon && isFace()) b += `<circle cx="200" cy="336" r="32" fill="#151515" stroke="${idxCol}" stroke-width="3"/>`;
    else if (f.tourbillon)
      b += `<circle cx="200" cy="336" r="32" fill="#151515" stroke="${idxCol}" stroke-width="3"/>` +
        `<circle cx="200" cy="336" r="22" fill="none" stroke="#D9B44A" stroke-width="3"/>` +
        `<path d="M200 314 L200 358 M181 325 L219 347 M181 347 L219 325" stroke="#D9B44A" stroke-width="2.5"/>` +
        `<circle cx="200" cy="336" r="9" fill="none" stroke="#E8D9A8" stroke-width="2"/><circle cx="200" cy="336" r="3" fill="#C2283A"/>`;
    return b;
  }

  // ------------------------------------------------------------------
  //  Akrep ve yelkovan biçimleri (yukarıyı gösterir; uç = -uzunluk)
  // ------------------------------------------------------------------
  function hands(f, dial, dr, fill, accent) {
    const stroke = dark(dial) ? shade(dial, -0.5) : '#000000';
    const lume = f.hypercar ? '#3D8BFF' : f.cream ? CREAM : '#F6F4EA';
    const g = (a, body) => `<g transform="translate(200 280) rotate(${a})">${body}</g>`;
    const poly = (pts, c, extra) => `<polygon points="${pts}" fill="${c}" ${extra || `stroke="${stroke}" stroke-width="1.6"`}/>`;
    const H = Math.min(64, dr * 0.56), M = Math.min(100, dr * 0.88);
    let hour, minute;
    if (f.mercedes) {
      hour = `<rect x="-4" y="${-H + 20}" width="8" height="${H - 8}" fill="${fill}" stroke="${stroke}" stroke-width="1.5"/>` +
        `<circle cx="0" cy="${-H + 12}" r="11" fill="${lume}" stroke="${fill}" stroke-width="4"/>` +
        `<path d="M0 ${-H + 12} L0 ${-H + 1} M0 ${-H + 12} L-9.5 ${-H + 17.5} M0 ${-H + 12} L9.5 ${-H + 17.5}" stroke="${fill}" stroke-width="3"/>` +
        poly(`-4,${-H + 2} 0,${-H - 6} 4,${-H + 2}`, fill);
      minute = poly(`-5,14 -7,${-M + 30} 0,${-M} 7,${-M + 30} 5,14`, fill) + `<polygon points="-3,0 -4,${-M + 30} 0,${-M + 8} 4,${-M + 30} 3,0" fill="${lume}"/>`;
    } else if (f.sword || f.skelsword || f.colorhands || f.hypercar) {
      const sk = f.skelsword || f.colorhands || f.hypercar;
      const inner = sk ? 'none' : lume;
      hour = poly(`-6,12 -8,${-H + 22} 0,${-H} 8,${-H + 22} 6,12`, sk ? 'none' : fill, sk ? `stroke="${fill}" stroke-width="3"` : '') +
        (sk ? `<polygon points="-4,${-H + 22} 0,${-H + 6} 4,${-H + 22}" fill="${lume}"/>` : `<polygon points="-3,0 -4,${-H + 22} 0,${-H + 8} 4,${-H + 22} 3,0" fill="${inner}"/>`);
      minute = poly(`-5,14 -6,${-M + 30} 0,${-M} 6,${-M + 30} 5,14`, sk ? 'none' : fill, sk ? `stroke="${fill}" stroke-width="3"` : '') +
        (sk ? `<polygon points="-3,${-M + 30} 0,${-M + 8} 3,${-M + 30}" fill="${lume}"/>` : `<polygon points="-2.5,0 -3.5,${-M + 30} 0,${-M + 8} 3.5,${-M + 30} 2.5,0" fill="${inner}"/>`);
    } else if (f.dauphine) {
      hour = `<polygon points="0,14 -8,0 0,${-H}" fill="${shade(fill, dark(dial) ? 0 : 0.25)}"/><polygon points="0,14 8,0 0,${-H}" fill="${shade(fill, -0.3)}"/>`;
      minute = `<polygon points="0,16 -6,0 0,${-M}" fill="${shade(fill, dark(dial) ? 0 : 0.25)}"/><polygon points="0,16 6,0 0,${-M}" fill="${shade(fill, -0.3)}"/>`;
    } else if (f.cathedral) {
      const cat = (L, w) => `<rect x="-2.5" y="${-L * 0.4}" width="5" height="${L * 0.4 + 12}" fill="${fill}"/>` +
        `<path d="M0 ${-L} Q${w} ${-L * 0.75} ${w * 0.8} ${-L * 0.5} Q${w * 0.4} ${-L * 0.38} 0 ${-L * 0.4} Q${-w * 0.4} ${-L * 0.38} ${-w * 0.8} ${-L * 0.5} Q${-w} ${-L * 0.75} 0 ${-L} Z" fill="${fill}" stroke="${stroke}" stroke-width="1.2"/>` +
        `<path d="M0 ${-L * 0.88} L${w * 0.35} ${-L * 0.6} L0 ${-L * 0.48} L${-w * 0.35} ${-L * 0.6} Z" fill="${lume}"/>`;
      hour = cat(H, 13); minute = cat(M, 10);
    } else if (f.breguet) {
      const br = (L, r) => `<path d="M0 12 L0 ${-L * 0.62}" stroke="${fill}" stroke-width="3"/>` +
        `<circle cx="0" cy="${-L * 0.62 - r}" r="${r}" fill="none" stroke="${fill}" stroke-width="2.5"/>` +
        `<polygon points="-2.5,${-L * 0.62 - 2 * r} 0,${-L} 2.5,${-L * 0.62 - 2 * r}" fill="${fill}"/>`;
      hour = br(H, 7); minute = br(M, 5);
    } else if (f.arrow) {
      hour = `<rect x="-4" y="${-H + 24}" width="8" height="${H - 12}" fill="${fill}" stroke="${stroke}" stroke-width="1.5"/>` + poly(`-13,${-H + 26} 0,${-H - 2} 13,${-H + 26}`, lume) ;
      minute = poly(`-5,14 -6,${-M + 26} 0,${-M} 6,${-M + 26} 5,14`, fill) + `<polygon points="-2.5,0 -3.5,${-M + 26} 0,${-M + 8} 3.5,${-M + 26} 2.5,0" fill="${lume}"/>`;
    } else if (f.pencil) {
      hour = `<rect x="-4" y="${-H}" width="8" height="${H + 12}" rx="4" fill="${fill}" stroke="${stroke}" stroke-width="1"/>`;
      minute = `<rect x="-3" y="${-M}" width="6" height="${M + 14}" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1"/>`;
    } else if (f.baton) {
      hour = `<rect x="-5" y="${-H}" width="10" height="${H + 12}" rx="1.5" fill="${fill}" stroke="${stroke}" stroke-width="1.2"/><rect x="-2" y="${-H + 4}" width="4" height="${H - 14}" fill="${lume}" opacity="0.9"/>`;
      minute = `<rect x="-4" y="${-M}" width="8" height="${M + 14}" rx="1.5" fill="${fill}" stroke="${stroke}" stroke-width="1.2"/><rect x="-1.5" y="${-M + 4}" width="3" height="${M - 16}" fill="${lume}" opacity="0.9"/>`;
    } else {
      hour = poly(`-7,12 -6,${-H + 12} 0,${-H} 6,${-H + 12} 7,12`, fill);
      minute = poly(`-5,14 -4,${-M + 12} 0,${-M} 4,${-M + 12} 5,14`, fill);
    }
    const gmt = f.gmt ? `<rect x="-1.5" y="${-M + 12}" width="3" height="${M - 12}" fill="${RED}"/><path d="M-10 ${-M + 16} L10 ${-M + 16} L0 ${-M - 4} Z" fill="${RED}" stroke="#7A1A14" stroke-width="1"/>` : '';
    const pointer = f.pointerdate ? g(17 * 360 / 31 - 360 / 31, `<rect x="-1.2" y="${-dr + 18}" width="2.4" height="${dr - 18}" fill="${RED}"/><path d="M-6 ${-dr + 22} A7 7 0 1 1 6 ${-dr + 22}" stroke="${RED}" stroke-width="3" fill="none"/>`) : '';
    // Saniye
    const sc = f.bluesec ? '#2B5BD7' : f.redsec || f.chrono || f.pilot || f.field || accent ? (accent || RED) : f.goldhands || f.gold ? '#B8903A' : dark(dial) ? '#F4F4EE' : '#B02A22';
    let second = '';
    if (!f.smallsec && !f.mrdaddy && !f.tourbillon && !f.roulette && !f.doubletourbillon) {
      const lolly = f.mercedes || f.dots || f.subdots;
      second = `<rect x="-1.2" y="${-M - 4}" width="2.4" height="${M + 28}" fill="${sc}"/>` +
        (lolly ? `<circle cx="0" cy="${-M + 22}" r="5.5" fill="${lume}" stroke="${sc}" stroke-width="2"/>` : '') +
        `<circle cx="0" cy="18" r="${f.pilot || f.field ? 6 : 4.5}" fill="${sc}"/>`;
    }
    if (MODE === 'hands') return { hour, minute, gmt, second };
    // 3D dokusunda yalnız sabit tarih ibresi kalır; akrep-yelkovan ayrı çizilip döner.
    if (isFace()) return pointer;
    let b = g(305, hour) + g(60, minute);
    if (gmt) b += g(128, gmt);
    b += pointer;
    if (second) b += g(212, second);
    b += `<circle cx="200" cy="280" r="8" fill="url(#metal)"/><circle cx="200" cy="280" r="3" fill="#333"/>`;
    return b;
  }

  /** 3D akrep-yelkovan dokusu: 4 hücre (akrep, yelkovan, saniye, GMT), her biri 40x160, mil (20, 130)'da, yukarıyı gösterir. */
  function handsAtlas(f, dial, dr, fill, accent, defs) {
    const p = hands(f, dial, dr, fill, accent);
    INFO.hands = { gmt: !!p.gmt, second: !!p.second, any: true };
    const cell = (i, body) => body ? `<g transform="translate(${20 + 40 * i} 130)">${body}</g>` : '';
    return svg(160, 160, cell(0, p.hour) + cell(1, p.minute) + cell(2, p.second) + cell(3, p.gmt), defs);
  }

  // ------------------------------------------------------------------
  //  Dijital saatler: klasik, eski tip altın (vintage), darbeye dayanıklı (gshock)
  // ------------------------------------------------------------------
  function digital(m, f) {
    const caseC = m.style.caseColor, strap = m.style.strapColor;
    let b = '';
    const face = isFace();
    const button = (x, y, w, h, body) => { pushTo('blocks', { kind: 'button', x, y, w, h }); return face ? '' : body; };
    const brandAt = (x, y, size, color, bold, body) => { INFO.brand = { x, y, size, serif: false, italic: false, bold, color, text: (m.brand || '').toLocaleUpperCase('tr-TR') }; return face ? '' : body; };
    const lcd = (x, y, size, body) => { INFO.lcd = { x, y, size, color: '#1E2A1E', bold: true }; return face ? '' : body; };
    if (f.vintage) {
      // Köşeli kasa, düz halkalı bilezik
      INFO.strap = { kind: 'bracelet', x0: 144, x1: 256, y0: 0, y1: 132 };
      if (!face) for (const [y0, y1] of [[0, 176], [384, 560]])
        for (let y = y0; y < y1; y += 22) b += `<rect x="144" y="${y + 1}" width="112" height="20" rx="3" fill="url(#metalH)"/><rect x="198" y="${y + 1}" width="4" height="20" fill="${shade(caseC, -0.35)}"/>`;
      INFO.case = ['M98 168 L302 168 L318 200 L318 360 L302 392 L98 392 L82 360 L82 200 Z'];
      INFO.bezel = [PATH.rect(108, 196, 184, 168, 8)]; INFO.bezelH = 0.01;
      INFO.dial = [PATH.rect(124, 240, 152, 90, 4)];
      b += `<path d="M98 168 L302 168 L318 200 L318 360 L302 392 L98 392 L82 360 L82 200 Z" fill="url(#metal)"/>`;
      b += `<path d="M98 168 L302 168 L318 200 L318 360 L302 392 L98 392 L82 360 L82 200 Z" fill="none" stroke="${shade(caseC, 0.5)}" stroke-width="3" opacity="0.6"/>`;
      for (const [x, y] of [[70, 210], [70, 330], [318, 210], [318, 330]]) b += button(x, y, 12, 22, `<rect x="${x}" y="${y}" width="12" height="22" rx="3" fill="url(#metalH)"/>`);
      b += `<rect x="108" y="196" width="184" height="168" rx="8" fill="#121212"/>`;
      b += brandAt(200, 216, 11, '#E9D27A', false, `<text x="200" y="216" ${FONT} font-size="11" letter-spacing="1.5" fill="#E9D27A" text-anchor="middle">KASI</text>`);
      b += `<text x="140" y="232" ${FONT} font-size="7.5" fill="#BDBDBD">IŞIKLI</text><text x="262" y="232" ${FONT} font-size="7.5" fill="#BDBDBD" text-anchor="middle">ALARM KRONO</text>`;
      b += `<rect x="124" y="240" width="152" height="90" rx="4" fill="${m.style.dialColor}"/>`;
      b += `<text x="200" y="306" font-family="DejaVu Sans Mono, monospace" font-size="44" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
      b += lcd(200, 306, 44, `<text x="200" y="306" font-family="DejaVu Sans Mono, monospace" font-size="44" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`);
      b += `<text x="150" y="262" ${FONT} font-size="12" font-weight="bold" fill="#1E2A1E">PZT</text><text x="252" y="262" ${FONT} font-size="12" font-weight="bold" fill="#1E2A1E" text-anchor="middle">17</text>`;
      b += `<text x="200" y="352" ${FONT} font-size="8" letter-spacing="2" fill="#BDBDBD" text-anchor="middle">SUYA DAYANIKLI</text>`;
      return b;
    }
    if (f.f91) {
      // Reçine kasa, metal ön plaka, küçük ekran; plakada renkli yazılar
      INFO.strap = { kind: 'rubber', x0: 150, x1: 250, y0: 0, y1: 112 };
      const casePath = 'M112 150 L288 150 L302 178 L302 382 L288 410 L112 410 L98 382 L98 178 Z';
      INFO.case = [casePath];
      INFO.bezel = [PATH.rect(116, 168, 168, 224, 10)]; INFO.bezelH = 0.01;
      INFO.dial = [PATH.rect(136, 230, 128, 88, 4)];
      if (!face) {
        b += `<path d="M146 0 L254 0 L250 170 L150 170 Z" fill="url(#strapG)"/><path d="M150 390 L250 390 L254 560 L146 560 Z" fill="url(#strapG)"/>`;
        for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${450 + i * 28}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
        for (let y = 12; y < 160; y += 20) b += `<rect x="154" y="${y}" width="92" height="5" rx="2.5" fill="${shade(strap, 0.18)}" opacity="0.35"/>`;
        b += `<rect x="144" y="486" width="112" height="16" rx="3" fill="${shade(strap, 0.12)}"/>`;
      }
      for (const [x, y] of [[86, 206], [86, 330], [302, 206]]) b += button(x, y, 12, 26, `<rect x="${x}" y="${y}" width="12" height="26" rx="3" fill="url(#metalH)"/>`);
      b += `<path d="${casePath}" fill="#1B1B1B"/><path d="${casePath}" fill="none" stroke="#3C3C3C" stroke-width="3"/>`;
      b += `<rect x="116" y="168" width="168" height="224" rx="10" fill="#2C2F33"/>`;
      b += `<rect x="116" y="168" width="168" height="60" rx="10" fill="#FFFFFF" opacity="0.05"/>`;
      b += brandAt(150, 196, 15, '#FFFFFF', true, `<text x="150" y="196" ${FONT} font-size="15" font-weight="bold" letter-spacing="1" fill="#FFFFFF" text-anchor="middle">KASI</text>`);
      b += `<text x="134" y="214" ${FONT} font-size="7.5" fill="#C9CED6">IŞIK</text>`;
      b += `<text x="266" y="192" ${FONT} font-size="7" fill="#E0B13A" text-anchor="end">ALARM</text><text x="266" y="203" ${FONT} font-size="7" fill="#7FB0E0" text-anchor="end">KRONOGRAF</text>`;
      b += `<rect x="128" y="222" width="144" height="104" rx="6" fill="#121212"/>`;
      b += `<rect x="136" y="230" width="128" height="88" rx="4" fill="${m.style.dialColor}"/>`;
      b += `<text x="200" y="300" font-family="DejaVu Sans Mono, monospace" font-size="40" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
      b += lcd(200, 300, 40, `<text x="200" y="300" font-family="DejaVu Sans Mono, monospace" font-size="40" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`);
      b += `<text x="160" y="252" ${FONT} font-size="12" font-weight="bold" fill="#1E2A1E" text-anchor="middle">PZT</text><text x="244" y="252" ${FONT} font-size="12" font-weight="bold" fill="#1E2A1E" text-anchor="middle">17</text>`;
      b += `<rect x="128" y="334" width="144" height="4" fill="#3A78C9"/>`;
      b += `<text x="200" y="356" ${FONT} font-size="7.5" letter-spacing="1.5" fill="#C9CED6" text-anchor="middle">SUYA DAYANIKLI</text>`;
      b += `<text x="134" y="378" ${FONT} font-size="7.5" fill="#C9CED6">MOD</text><text x="266" y="378" ${FONT} font-size="12" font-weight="bold" fill="#E0B13A" text-anchor="end">F-91</text>`;
      return b;
    }
    if (f.band) {
      // Akıllı bileklik: dar silikon kayış, hap biçimli gövde, siyah ekran (saat, nabız, adım)
      INFO.strap = { kind: 'rubber', x0: 166, x1: 234, y0: 0, y1: 110 };
      INFO.case = [PATH.rect(148, 158, 104, 244, 52)];
      INFO.bezel = [PATH.rect(160, 182, 80, 196, 40)]; INFO.bezelH = 0.005;
      INFO.dial = [PATH.rect(160, 182, 80, 196, 40)];
      if (!face) {
        b += `<rect x="166" y="0" width="68" height="190" fill="url(#strapG)"/><rect x="166" y="370" width="68" height="190" fill="url(#strapG)"/>`;
        for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${440 + i * 26}" rx="5" ry="6" fill="${shade(strap, -0.55)}"/>`;
        b += `<rect x="162" y="500" width="76" height="14" rx="4" fill="${shade(strap, 0.15)}"/>`;
      }
      b += `<rect x="148" y="158" width="104" height="244" rx="52" fill="#141414"/>`;
      b += `<rect x="148" y="158" width="104" height="244" rx="52" fill="none" stroke="#3A3A3A" stroke-width="3"/>`;
      b += `<rect x="160" y="182" width="80" height="196" rx="40" fill="#050608"/>`;
      b += `<path d="M168 214 Q200 186 232 214" fill="none" stroke="#FFFFFF" stroke-width="5" opacity="0.06"/>`;
      b += `<text x="200" y="226" ${FONT} font-size="11" fill="#9AA3AD" text-anchor="middle">PZT 17</text>`;
      INFO.lcd = { x: 200, y: 264, size: 24, color: '#F2F7FF', bold: true };
      if (!face) b += `<text x="200" y="264" font-family="DejaVu Sans Mono, monospace" font-size="24" font-weight="bold" fill="#F2F7FF" text-anchor="middle">10:10</text>`;
      b += `<path d="M180 296 q-6 -8 0 -12 q4 -3 6 2 q2 -5 6 -2 q6 4 0 12 l-6 6 Z" fill="#E5484D"/><text x="214" y="300" ${FONT} font-size="13" font-weight="bold" fill="#F2F7FF" text-anchor="middle">72</text>`;
      b += `<text x="200" y="330" ${FONT} font-size="13" font-weight="bold" fill="#35D0C0" text-anchor="middle">8.432</text><text x="200" y="342" ${FONT} font-size="8" fill="#9AA3AD" text-anchor="middle">adım</text>`;
      b += `<rect x="174" y="352" width="52" height="5" rx="2.5" fill="#2A2F36"/><rect x="174" y="352" width="38" height="5" rx="2.5" fill="#35D0C0"/>`;
      b += `<circle cx="200" cy="390" r="4" fill="#2E2E2E"/>`;
      return b;
    }
    if (f.calc) {
      // Hesap makineli saat: reçine kasa, üstte ekran, altta 16 tuşlu tuş takımı
      INFO.strap = { kind: 'rubber', x0: 150, x1: 250, y0: 0, y1: 112 };
      const casePath = 'M104 140 L296 140 L314 166 L314 394 L296 420 L104 420 L86 394 L86 166 Z';
      INFO.case = [casePath];
      INFO.bezel = [PATH.rect(104, 156, 192, 248, 10)]; INFO.bezelH = 0.01;
      INFO.dial = [PATH.rect(126, 196, 148, 60, 4)];
      if (!face) {
        b += `<path d="M146 0 L254 0 L250 160 L150 160 Z" fill="url(#strapG)"/><path d="M150 400 L250 400 L254 560 L146 560 Z" fill="url(#strapG)"/>`;
        for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${456 + i * 26}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
        for (let y = 12; y < 136; y += 20) b += `<rect x="154" y="${y}" width="92" height="5" rx="2.5" fill="${shade(strap, 0.18)}" opacity="0.35"/>`;
      }
      for (const [x, y] of [[74, 184], [74, 330], [314, 184], [314, 330]]) b += button(x, y, 12, 26, `<rect x="${x}" y="${y}" width="12" height="26" rx="3" fill="url(#metalH)"/>`);
      b += `<path d="${casePath}" fill="#1B1B1B"/><path d="${casePath}" fill="none" stroke="#3C3C3C" stroke-width="3"/>`;
      b += `<rect x="104" y="156" width="192" height="248" rx="10" fill="#2A2D31"/>`;
      b += brandAt(138, 178, 13, '#FFFFFF', true, `<text x="138" y="178" ${FONT} font-size="13" font-weight="bold" letter-spacing="1" fill="#FFFFFF" text-anchor="middle">KASI</text>`);
      b += `<text x="284" y="177" ${FONT} font-size="7.5" font-weight="bold" fill="#E8843E" text-anchor="end">VERİ BANKASI</text>`;
      b += `<rect x="118" y="186" width="164" height="78" rx="6" fill="#121212"/>`;
      b += `<rect x="126" y="196" width="148" height="60" rx="4" fill="${m.style.dialColor}"/>`;
      b += `<text x="200" y="210" ${FONT} font-size="10" font-weight="bold" fill="#1E2A1E" text-anchor="middle" opacity="0.85">PZT 17</text>`;
      b += `<text x="200" y="248" font-family="DejaVu Sans Mono, monospace" font-size="34" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
      b += lcd(200, 248, 34, `<text x="200" y="248" font-family="DejaVu Sans Mono, monospace" font-size="34" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`);
      b += `<text x="200" y="277" ${FONT} font-size="7" letter-spacing="1.5" fill="#C9CED6" text-anchor="middle">HESAP MAKİNESİ · ALARM</text>`;
      const keys = ['7', '8', '9', '÷', '4', '5', '6', '×', '1', '2', '3', '−', '0', '.', '=', '+'];
      for (let i = 0; i < 16; i++) {
        const c = i % 4, x = 122 + c * 40, y = 286 + Math.floor(i / 4) * 27, op = c === 3;
        b += `<rect x="${x}" y="${y}" width="34" height="22" rx="5" fill="${op ? '#5E646C' : '#9AA1A9'}" stroke="#151515" stroke-width="1.5"/>`;
        b += `<rect x="${x + 3}" y="${y + 2}" width="28" height="6" rx="3" fill="#FFFFFF" opacity="0.18"/>`;
        b += `<text x="${x + 17}" y="${y + 16}" ${FONT} font-size="13" font-weight="bold" fill="${op ? '#F09A4A' : '#1B1B1B'}" text-anchor="middle">${keys[i]}</text>`;
      }
      return b;
    }
    if (f.gshock) {
      const acc = shade(strap, 0.1);
      INFO.strap = { kind: 'rubber', x0: 144, x1: 256, y0: 10, y1: 120 };
      INFO.case = ['M110 132 L290 132 Q340 140 340 200 L340 360 Q340 420 290 428 L110 428 Q60 420 60 360 L60 200 Q60 140 110 132 Z'];
      INFO.bezel = ['M96 160 L304 160 L320 200 L320 360 L304 400 L96 400 L80 360 L80 200 Z']; INFO.bezelH = 0.03;
      INFO.dial = [PATH.rect(124, 216, 152, 112, 6)];
      if (!face) {
        b += `<path d="M140 0 L260 0 L256 170 L144 170 Z" fill="url(#strapG)"/><path d="M144 390 L256 390 L260 560 L140 560 Z" fill="url(#strapG)"/>`;
        for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${450 + i * 28}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
        for (let y = 10; y < 160; y += 22) b += `<rect x="150" y="${y}" width="100" height="8" rx="4" fill="${shade(strap, -0.25)}"/>`;
      }
      // Butonlar
      for (const [x, y] of [[56, 200], [56, 330], [322, 200], [322, 330]]) b += button(x, y, 22, 34, `<rect x="${x}" y="${y}" width="22" height="34" rx="6" fill="#9A9A9A" stroke="#444" stroke-width="2"/>`);
      // Kalın reçine kasa
      b += `<path d="M110 132 L290 132 Q340 140 340 200 L340 360 Q340 420 290 428 L110 428 Q60 420 60 360 L60 200 Q60 140 110 132 Z" fill="#1A1A1A"/>`;
      b += `<path d="M110 132 L290 132 Q340 140 340 200 L340 360 Q340 420 290 428 L110 428 Q60 420 60 360 L60 200 Q60 140 110 132 Z" fill="none" stroke="#3A3A3A" stroke-width="4"/>`;
      b += `<path d="M96 160 L304 160 L320 200 L320 360 L304 400 L96 400 L80 360 L80 200 Z" fill="#232323" stroke="#0E0E0E" stroke-width="3"/>`;
      for (const [x, y] of [[100, 178], [300, 178], [100, 382], [300, 382]]) b += `<circle cx="${x}" cy="${y}" r="7" fill="#8A8A8A" stroke="#333" stroke-width="2"/><path d="M${x - 4} ${y} L${x + 4} ${y}" stroke="#333" stroke-width="2"/>`;
      b += brandAt(200, 184, 13, '#E5E5E5', true, `<text x="200" y="184" ${FONT} font-size="13" font-weight="bold" letter-spacing="2" fill="#E5E5E5" text-anchor="middle">KASI</text>`);
      b += `<text x="122" y="196" ${FONT} font-size="8" fill="${acc}" font-weight="bold">ŞOK</text><text x="278" y="196" ${FONT} font-size="8" fill="${acc}" font-weight="bold" text-anchor="middle">DİRENÇ</text>`;
      b += `<rect x="112" y="204" width="176" height="140" rx="10" fill="#0B0B0B"/>`;
      b += `<rect x="124" y="216" width="152" height="112" rx="6" fill="${m.style.dialColor}"/>`;
      b += `<text x="200" y="300" font-family="DejaVu Sans Mono, monospace" font-size="46" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
      b += lcd(200, 300, 46, `<text x="200" y="300" font-family="DejaVu Sans Mono, monospace" font-size="46" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`);
      b += `<text x="200" y="244" ${FONT} font-size="14" font-weight="bold" fill="#1E2A1E" text-anchor="middle" opacity="0.85">PZT 17</text>`;
      b += `<rect x="124" y="318" width="152" height="10" fill="#1E2A1E" opacity="0.15"/>`;
      b += `<text x="200" y="372" ${FONT} font-size="20" font-weight="bold" font-style="italic" letter-spacing="1" fill="${acc}" text-anchor="middle">G-DARBE</text>`;
      b += `<text x="200" y="390" ${FONT} font-size="7.5" letter-spacing="2" fill="#AAAAAA" text-anchor="middle">KORUMA · 200M</text>`;
      return b;
    }
    // Klasik (markasız)
    INFO.strap = { kind: 'rubber', x0: 150, x1: 250, y0: 0, y1: 112 };
    INFO.case = [PATH.rect(88, 140, 224, 280, 54)];
    INFO.bezel = [PATH.rect(110, 176, 180, 208, 30)]; INFO.bezelH = 0.01;
    INFO.dial = [PATH.rect(126, 214, 148, 128, 14)];
    if (!face) {
      b += `<path d="M146 0 L254 0 L250 170 L150 170 Z" fill="url(#strapG)"/><path d="M150 390 L250 390 L254 560 L146 560 Z" fill="url(#strapG)"/>`;
      for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${450 + i * 28}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
      b += `<path d="M168 0 L168 170 M232 0 L232 170 M168 390 L168 560 M232 390 L232 560" stroke="${shade(strap, 0.2)}" stroke-width="3" opacity="0.4"/>`;
    }
    for (const [x, y] of [[80, 196], [80, 330], [306, 196], [306, 330]]) b += button(x, y, 14, 34, `<rect x="${x}" y="${y}" width="14" height="34" rx="5" fill="url(#metalH)"/>`);
    b += `<rect x="88" y="140" width="224" height="280" rx="54" fill="url(#metal)"/>`;
    b += `<rect x="88" y="140" width="224" height="280" rx="54" fill="none" stroke="${shade(caseC, 0.5)}" stroke-width="3" opacity="0.5"/>`;
    b += `<rect x="110" y="176" width="180" height="208" rx="30" fill="#151515"/>`;
    b += `<rect x="126" y="214" width="148" height="128" rx="14" fill="${m.style.dialColor}"/>`;
    b += `<rect x="126" y="214" width="148" height="44" rx="14" fill="#FFFFFF" opacity="0.08"/>`;
    b += `<text x="200" y="314" font-family="DejaVu Sans Mono, monospace" font-size="52" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
    b += lcd(200, 314, 52, `<text x="200" y="314" font-family="DejaVu Sans Mono, monospace" font-size="52" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`);
    b += `<text x="200" y="244" ${FONT} font-size="17" font-weight="bold" fill="#1E2A1E" text-anchor="middle" opacity="0.85">PZT 17</text>`;
    b += m.brand
      ? brandAt(200, 372, 15, '#BDBDBD', true, `<text x="200" y="372" ${FONT} font-size="15" font-weight="bold" letter-spacing="2" fill="#BDBDBD" text-anchor="middle">${m.brand.toLocaleUpperCase('tr-TR')}</text>`)
      : `<text x="200" y="372" ${FONT} font-size="13" letter-spacing="2" fill="#8A8A8A" text-anchor="middle">DIGITAL</text>`;
    return b;
  }

  // 3D modelin ölçüleri: hatlar kutupsal yarıçap tablosuna çevrilir (0 = saat 12, saat yönünde; SVG birimi)
  const N_POLAR = 120;
  function polarOf(paths) {
    const out = new Array(N_POLAR).fill(0);
    const host = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    document.body.appendChild(host);
    for (const d of paths) {
      const el = document.createElementNS('http://www.w3.org/2000/svg', 'path');
      el.setAttribute('d', d);
      host.appendChild(el);
      const L = el.getTotalLength(), n = 720, pts = [];
      for (let i = 0; i < n; i++) { const p = el.getPointAtLength(L * i / n); pts.push([p.x - CX, p.y - CY]); }
      for (let k = 0; k < N_POLAR; k++) {
        const a = k * 2 * Math.PI / N_POLAR, dx = Math.sin(a), dy = -Math.cos(a);
        let best = 0;
        for (let i = 0; i < n; i++) {
          const [ax, ay] = pts[i], [bx, by] = pts[(i + 1) % n];
          const ex = bx - ax, ey = by - ay, den = dx * ey - dy * ex;
          if (Math.abs(den) < 1e-9) continue;
          const t = (ax * ey - ay * ex) / den, u = (ax * dy - ay * dx) / den;
          if (t > best && u >= -1e-6 && u <= 1 + 1e-6) best = t;
        }
        out[k] = Math.max(out[k], best);
      }
    }
    host.remove();
    return out.map(v => Math.round(v * 10) / 10);
  }

  function watchInfo(m) {
    const info = {}, hi = {};
    watch(m, { mode: 'face', info });
    watch(m, { mode: 'hands', info: hi });
    return {
      id: m.id, digital: !!info.digital,
      caseR: polarOf(info.case), bezelR: polarOf(info.bezel || info.case), dialR: polarOf(info.dial), bezelH: info.bezelH || 0,
      blocks: info.blocks || [], crowns: info.crowns || [], strap: info.strap,
      marks: !!info.marks && !info.digital, brand: info.brand || null, date: info.date || null, lcd: info.lcd || null,
      tourbillon: info.tourbillon || null, cyclops: info.cyclops || null,
      hands: hi.hands || { gmt: false, second: false, any: false },
    };
  }

  Art.watch = watch;
  Art.watchFace = m => watch(m, { mode: 'face' });
  Art.watchHands = m => watch(m, { mode: 'hands' });
  Art.watchMarks = m => watch(m, { mode: 'marks' });
  Art.watchInfo = watchInfo;
  Art.watchPart = watchPart;
  Art.partDonor = partDonor;
  Art.partInfo = partInfo;
  Art.PARTS = PARTS;
  Art.PART_CROPS = PART_CROPS;
  const baseJobs = Art.jobs;
  Art.jobs = function (catalog) {
    const J = baseJobs(catalog);
    const add = (file, fn, args, w, h, opt) => J.push(Object.assign({ file, fn, args, w, h, scale: 1, trim: false }, opt || {}));
    // Atölye parçaları (bkz. PARTS): 400x560 tuvalden kırpılmış katmanlar; oyun hepsini aynı tuvale geri koyar.
    for (const m of catalog) {
      if (!partDonor(m)) continue;
      for (const part of PARTS) {
        const crop = PART_CROPS[part];
        add('WatchParts/' + m.id + '_' + part, 'watchPart', [m, part], crop[2], crop[3], { crop, quantize: true });
      }
    }
    for (const m of catalog) {
      const info = {};
      watch(m, { mode: 'face', info });
      // Üstten görünüş: SVG'de (40,120)-(360,440) karesi; 3D'de kasanın merkezine oturur.
      add('Watch3D/' + m.id + '_face', 'watchFace', [m], 320, 320, { scale: 3.2, crop: [40, 120, 320, 320], format: 'jpg', bg: '#1A1A1A', tex3d: true });
      if (!m.style.digital) add('Watch3D/' + m.id + '_hands', 'watchHands', [m], 160, 160, { scale: 3.2, tex3d: true });
      if (info.marks && !m.style.digital) add('Watch3D/' + m.id + '_marks', 'watchMarks', [m], 320, 320, { scale: 2.4, crop: [40, 120, 320, 320], tex3d: true });
      const t = info.strap;
      add('Watch3D/' + m.id + '_strap', 'watch', [m], t.x1 - t.x0, t.y1 - t.y0,
        { scale: 3, crop: [t.x0, t.y0, t.x1 - t.x0, t.y1 - t.y0], format: 'jpg', bg: shade(m.style.strapColor, -0.5), tex3d: true, wrap: true });
    }
    return J;
  };
})(typeof window !== 'undefined' ? window : globalThis);
