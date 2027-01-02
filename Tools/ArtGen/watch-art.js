// Saatlerin önden çizimi (400 x 560): kayış, kasa, çerçeve, kadran ve ibrelerin birleştiği yer, çizim kipleri (2D, 3D
// dokuları, atölye parçaları), dijital saatler ve ultra lüks saatlerin özel parçaları.
// İbreli saatlerin gövdesi watch-head.js'te, kadranı ve ibreleri watch-dial.js'te çizilir: katalogdaki "features" kelimeleri
// saatin ne olduğunu, watch-head.js'teki DESIGN tablosu o modelin nasıl göründüğünü söyler.
// watch-head.js ve watch-dial.js'ten sonra yüklenir, Art.watch'u değiştirir. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art;
  const shade = Art.shade, lum = Art.lum;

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

  const GOLD = '#C9A13B';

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


  function watch(m, opt) {
    const prevMode = MODE, prevInfo = INFO, prevPart = PART;
    MODE = (opt && opt.mode) || ''; INFO = (opt && opt.info) || {}; PART = (opt && opt.part) || '';
    try { return m.style.digital ? digitalWatch(m) : analog(m); } finally { MODE = prevMode; INFO = prevInfo; PART = prevPart; }
  }

  // Saat atölyesi: oyuncunun kendi saati başka saatlerin parçalarından birleşir. Her parça 400x560 tuvalde, saatin
  // kendi ölçüsünde ayrı bir katman olarak çizilir: kayış, kasa (kulplar + kurma kolu + gövde), bezel, kadran (marka
  // yazısı olmadan; oyuncunun logosu oyunda basılır), akrep-yelkovan (açık ve koyu kadran için iki renk).
  // Oyun kadranı ve akrep-yelkovanı bezelin kadran açıklığına (PART_INFO.dr) göre ölçekler.
  const PARTS = ['strap', 'case', 'bezel', 'dial', 'handsLight', 'handsDark'];
  /** Her katmanın 400x560 tuvaldeki kırpma alanı [x, y, w, h] (oyundaki WatchParts.Crop ile aynı olmalı). */
  const PART_CROPS = {
    strap: [100, 0, 200, 560], case: [20, 100, 360, 360], bezel: [50, 130, 300, 300],
    dial: [70, 150, 260, 260], handsLight: [70, 150, 260, 260], handsDark: [70, 150, 260, 260],
  };
  /** Parça verebilen saatler: yuvarlak, ibreli, yeni çiziciyle çizilen. */
  function partDonor(m) {
    if (m.style.digital || m.style.square || m.tier >= 5) return false;
    const feat = (m.style.features || '').split(',').map(x => x.trim());
    return !feat.includes('ventura') && !feat.includes('porthole');
  }
  function watchPart(m, part) { return watch(m, { mode: 'part', part }); }

  function digitalWatch(m) {
    const f = {};
    for (const k of (m.style.features || '').split(',').map(x => x.trim()).filter(Boolean)) f[k] = true;
    INFO.digital = true; INFO.finish = f.vintage ? 'metal' : 'plastic';
    INFO.hands = { gmt: false, second: false, any: false };
    if (MODE === 'hands') return svg(160, 160, '', '');
    return svg(400, 560, Art.digital(m, f, isFace(), INFO), Art.digitalDefs(m, isFace()));
  }

  /** İbreli saat: gövde watch-head.js, kadran ve ibreler watch-dial.js. */
  function analog(m) {
    const H = Art.head, D = Art.dial, S = H.specOf(m), h0 = H.begin(MODE, INFO), d0 = D.begin(MODE, INFO);
    try { return MODE === 'part' ? analogPart(m, S, H, D) : analogBody(m, S, H, D); } finally { H.end(h0); D.end(d0); }
  }
  function analogDefs(S, H, D) {
    let d = H.defsOf(S) + D.FILTERS + `<clipPath id="dialClip"><path d="${D.dialPath(S)}"/></clipPath>`;
    if (S.F.opera) d += `<linearGradient id="cyl" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F6DA88"/><stop offset="0.5" stop-color="#C99A3A"/><stop offset="1" stop-color="#7A5A1E"/></linearGradient>`;
    return d;
  }
  /** Kayış: türü, genişliği ve 3D kayışı kaplayan tekrar eden parçası. */
  function strapTile(S, m) {
    const f = S.F, bracelet = f.bracelet || f.jubilee || f.president || f.halfmoon;
    const rubber = f.rubber || m.id === 't0_silikon' || ['#222222', '#2E86DE'].includes(S.strap.toUpperCase());
    let y0 = 0, y1 = 96, kind = rubber ? 'rubber' : 'leather';
    if (f.nato) { y1 = 48; kind = 'nato'; }
    else if (m.id === 't0_hasir') { y1 = 101.8; kind = 'mesh'; }
    else if (bracelet) { kind = 'bracelet'; if (f.president) { y0 = 20; y1 = 98; } else { y0 = 26; y1 = 116; } }
    else if (f.checkerstrap) y1 = 99;
    INFO.strap = { kind, x0: S.x0, x1: S.x1, y0, y1 };
    return { kind, link: kind === 'bracelet' && (!S.lug && !['square', 'tank', 'round', 'pebble'].includes(S.shape) || S.link) };
  }
  function strapOf(m, S) {
    const t = strapTile(S, m), v = S.shape === 'ventura';
    let b = Art.strap2d(m, { x0: S.x0, x1: S.x1, top: v ? 236 : 176, bottom: v ? 324 : 384, kind: t.kind, link: t.link });
    // Kasanın kayışa düşen gölgesi
    const sh = S.shape === 'round' || S.shape === 'pebble' ? S.R + 3 : 0, w = (S.x1 - S.x0) / 2;
    if (b && sh) for (const q of [1, -1]) {
      const y = CY - q * Math.sqrt(sh * sh - w * w);
      b += `<path d="M${S.x0} ${f1(y)} A${sh} ${sh} 0 0 ${q > 0 ? 1 : 0} ${S.x1} ${f1(y)}" stroke="#000" stroke-width="7" fill="none" opacity="0.3"/>`;
    }
    return b;
  }
  /** Dikdörtgen ultra kasalar kendi çizicisini kullanır. */
  function boxCase(S) {
    if (S.shape === 'hyper') {
      INFO.case = [HYPER_CASE];
      // Egzoz boruları 3D'de kasanın altındaki çıkıntılar
      for (const x of [134, 200, 266]) pushTo('blocks', { kind: 'lug', x: x - 26, y: 428, w: 52, h: 44 });
      return hypercarCase(S.c);
    }
    if (S.shape !== 'reverso') return '';
    INFO.case = [PATH.rect(REV_CASE.x, REV_CASE.y, REV_CASE.w, REV_CASE.h, REV_CASE.rx)];
    return reversoCase(S.c);
  }
  /** Taşlı kulplar: her kulpta uçtan kasaya inen sıra. */
  function lugStones(S, H) {
    const L = S.lug, f = S.F;
    if (!L || !(f.gemlugs || f.gemcase)) return '';
    let b = '';
    for (const sx of [-1, 1]) for (const q of [-1, 1]) for (let k = 0; k < (f.gemcase ? 4 : 5); k++) {
      const x = CX + sx * (L.xi + (L.xo - L.xi) * 0.48 + k * 1.3), y = CY + q * (L.yt - 11 - k * 10.5);
      b += f.gemcase ? baguette(x, y - 4.5, 17, 9, '#EEF3F8') : H.stone(x - 4.6 * (k % 2 ? 1 : -1), y, 4.8, k * 31) + H.stone(x + 4.6 * (k % 2 ? 1 : -1), y + 4, 4, k * 17);
    }
    return b;
  }
  function crownPart(S, H) { return S.shape === 'reverso' ? reversoCrown(S.c) : H.crowns(S); }

  function analogBody(m, S, H, D) {
    const f = S.F, face = isFace();
    let defs = analogDefs(S, H, D);
    INFO.digital = false; INFO.finish = S.finish;
    if (MODE === 'hands') {
      if (f.opera) { INFO.hands = { gmt: false, second: false, any: false }; return svg(160, 160, '', ''); }
      // 3D akrep-yelkovan dokusu: 4 hücre (akrep, yelkovan, saniye, GMT), her biri 40x160, mil (20, 130)'da, yukarıyı gösterir
      const p = D.handParts(S);
      INFO.hands = { gmt: !!p.gmt, second: !!p.second, any: true };
      const cell = (i, body) => body ? `<g transform="translate(${20 + 40 * i} 130)">${body}</g>` : '';
      return svg(160, 160, cell(0, p.hour) + cell(1, p.minute) + cell(2, p.second) + cell(3, p.gmt), defs);
    }
    const ix = D.indices(S);
    INFO.marks = ix.body.length > 0;
    // Kabarık indeksler (3D): yalnız indeksler
    if (MODE === 'marks') return svg(400, 560, ix.body, defs);
    INFO.dial = [D.dialPath(S)];
    let b = '';
    if (!face) b += strapOf(m, S); else strapTile(S, m);
    if (f.leftlever) {
      // Sol kenarda ruleti çeviren kol
      pushTo('blocks', { kind: 'ear', x: 54, y: 310, w: 20, h: 52 });
      if (!face) b += `<path d="M78 296 L50 304 Q38 340 52 374 L80 384 Z" fill="url(#metalH)" stroke="${H.tone(S.c, -0.8)}" stroke-width="2"/><rect x="39" y="342" width="17" height="28" rx="6" fill="url(#metal)" stroke="${H.tone(S.c, -0.8)}" stroke-width="1.6"/>`;
    }
    const cr = crownPart(S, H), body = H.caseBody(S, boxCase(S)), bez = H.bezelRing(S, m);
    if (!face) b += cr;
    // Safir kasa yarı saydam: kayışın ucu içinden görünür
    const clear = f.sapphire && !face;
    b += clear ? `<g opacity="0.82">${body}</g><g opacity="0.9">${bez}</g>` : body + lugStones(S, H) + bez;
    if (clear) b += `<path d="${H.sector(S.R - 5, S.R - 11, 292, 344)}" fill="#FFF" opacity="0.55"/><path d="${H.sector(S.R - 5, S.R - 9, 112, 150)}" fill="#FFF" opacity="0.4"/>`;
    b += D.dialBase(S, m) + D.rimShade(S);
    const marks = D.track(S), flat = f.roulette || f.opera || f.hypercar;
    b += marks + (ix.body ? face || flat ? ix.body : `<g filter="url(#lift)">${ix.body}</g>` : '') + D.texts(S, m, ix) + D.complications(S, m, ix);
    // Büyüteç (tarih penceresinin üstünde, camın içinde)
    const q = f.cyclops ? D.dateBox(S) : null;
    if (q) INFO.cyclops = { x: Math.round(q.x - 24), y: 260, w: 48, h: 40 };
    if (face) return svg(400, 560, b + D.pointer(S), defs);
    if (!f.opera) b += D.hands(S);
    if (q) b += `<rect x="${f1(q.x - 24)}" y="260" width="48" height="40" rx="10" fill="#FFF" opacity="0.1"/><rect x="${f1(q.x - 24)}" y="260" width="48" height="40" rx="10" fill="none" stroke="#FFF" stroke-width="1.8" opacity="0.6"/><path d="M${f1(q.x - 19)} 272 Q${f1(q.x - 17)} 264 ${f1(q.x - 6)} 263.5" stroke="#FFF" stroke-width="3" fill="none" stroke-linecap="round" opacity="0.75"/>`;
    return svg(400, 560, b + D.glass(S), defs);
  }

  /** Atölye: tek bir parçanın katmanı (bkz. PARTS). */
  function analogPart(m, S, H, D) {
    let defs = analogDefs(S, H, D), b = '';
    INFO.partDr = S.dr;
    if (PART === 'strap') b = strapOf(m, S);
    else if (PART === 'case') b = H.crowns(S) + H.caseBody(S, '');
    else if (PART === 'bezel') b = H.bezelRing(S, m);
    else if (PART === 'dial') b = D.dialBase(S, m) + D.rimShade(S) + D.track(S) + `<g filter="url(#lift)">${D.indices(S).body}</g>` + D.complications(S, m);
    // Akrep-yelkovanın rengi takıldığı kadrana göre: açık kadranda koyu, koyu kadranda açık ibre
    else b = D.hands(S, { part: true, dark: PART === 'handsDark' });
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
  /** noBall: 3D'de çark ve top ayrı döner; hollow: yalnız halka (ortası boş). */
  function rouletteRing(dr, noBall, hollow) {
    const n = ROULETTE.length, step = 360 / n, R0 = dr - 1, R1 = dr - 26, R2 = dr - 44;
    const seg = (ra, rb, a0, a1, col) => {
      const [x0, y0] = pol(ra, a0), [x1, y1] = pol(ra, a1), [x2, y2] = pol(rb, a1), [x3, y3] = pol(rb, a0);
      return `<path d="M${f1(x0)} ${f1(y0)} A${ra} ${ra} 0 0 1 ${f1(x1)} ${f1(y1)} L${f1(x2)} ${f1(y2)} A${rb} ${rb} 0 0 0 ${f1(x3)} ${f1(y3)} Z" fill="${col}"/>`;
    };
    let s = hollow ? `<circle cx="200" cy="280" r="${(R0 + R2) / 2}" fill="none" stroke="#0E0E0E" stroke-width="${R0 - R2}"/>` : `<circle cx="200" cy="280" r="${R0}" fill="#0E0E0E"/>`;
    for (let i = 0; i < n; i++) {
      const v = ROULETTE[i], a0 = (i - 0.5) * step + 180, a1 = a0 + step;
      const col = v === 0 ? '#1E8A3A' : i % 2 ? '#C41E24' : '#161616';
      s += seg(R0 - 1, R1 + 1, a0 + 0.6, a1 - 0.6, col);
      s += seg(R1 - 2, R2, a0 + 0.8, a1 - 0.8, v === 0 ? '#1E8A3A' : i % 2 ? '#B0181E' : '#222222');
      s += `<text x="200" y="${f1(280 - R0 + 17)}" ${FONT} font-size="10.5" font-weight="bold" fill="#F4F0E6" text-anchor="middle" ${rot(i * step + 180)}>${v}</text>`;
    }
    s += `<circle cx="200" cy="280" r="${R1 - 1}" fill="none" stroke="#C9A13B" stroke-width="1.6"/><circle cx="200" cy="280" r="${R2}" fill="none" stroke="#C9A13B" stroke-width="2"/>`;
    if (noBall) return s;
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
    let s = `<path d="${HYPER_CASE}" fill="url(#metal)" stroke="${Art.head.tone(caseC, -0.85)}" stroke-width="3"/>`;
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
    let s = `<rect x="${c.x}" y="${c.y}" width="${c.w}" height="${c.h}" rx="${c.rx}" fill="url(#metal)" stroke="${Art.head.tone(caseC, -0.8)}" stroke-width="3"/>`;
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

  /** Opera: perdeli sahne; üstte güneş ışınlı küçük saat, yanında kuyruklu piyano, altta iki müzik silindiri ve tarak. */
  function operaDial(noHands) {
    const T = Art.head.tone, g = '#D9A441', rose = '#D79A6C';
    let s = `<circle cx="200" cy="280" r="122" fill="#1B2036"/>`;
    // Sahnenin arkası: aşağıdan açılan altın ışınlar
    for (let i = 0; i < 41; i++) s += `<path d="M200 420 L${f1(200 + 290 * Math.sin((i - 20) * 0.072))} ${f1(420 - 290 * Math.cos((i - 20) * 0.072))}" stroke="${g}" stroke-width="${i % 2 ? 0.8 : 1.6}" opacity="${i % 2 ? 0.22 : 0.34}"/>`;
    // Kırmızı kadife perdeler
    for (const q of [-1, 1]) {
      const X = v => f1(200 + q * v);
      s += `<path d="M${X(126)} 190 L${X(66)} 168 Q${X(72)} 236 ${X(98)} 268 Q${X(104)} 276 ${X(100)} 292 Q${X(94)} 330 ${X(104)} 360 L${X(126)} 360 Z" fill="#8E1B26"/>`;
      for (const [a0, a1, c, o] of [[76, 101, '#C43A45', 0.9], [90, 107, '#5A0E16', 0.9], [102, 112, '#C43A45', 0.7], [112, 118, '#5A0E16', 0.8]]) s += `<path d="M${X(a0)} 172 Q${X(a0 + 4)} 236 ${X(a1)} 272 Q${X(a1 + 1)} 316 ${X(a1 + 3)} 360" stroke="${c}" stroke-width="4.5" fill="none" opacity="${o}"/>`;
      s += `<path d="M${X(92)} 268 Q${X(106)} 276 ${X(122)} 270" stroke="${g}" stroke-width="5" fill="none"/><circle cx="${X(94)}" cy="273" r="4.5" fill="${T(g, 0.3)}" stroke="${T(g, -0.6)}" stroke-width="1"/>`;
    }
    // Saat kadranı
    s += `<circle cx="200" cy="207" r="46" fill="${T(rose, -0.55)}"/><circle cx="200" cy="207" r="44.5" fill="${T(rose, 0.45)}"/><circle cx="200" cy="207" r="41" fill="${rose}"/>`;
    for (let i = 0; i < 48; i++) s += `<path d="M200 207 L198.4 167 H201.6 Z" fill="${i % 2 ? T(rose, 0.55) : T(rose, -0.2)}" opacity="0.5" transform="rotate(${i * 7.5} 200 207)"/>`;
    for (let i = 0; i < 12; i++) s += `<rect x="${i % 3 ? 199.1 : 198.5}" y="168.5" width="${i % 3 ? 1.8 : 3}" height="${i % 3 ? 5 : 8}" fill="#3B2010" transform="rotate(${i * 30} 200 207)"/>`;
    if (!noHands) s += `<g stroke="#2A1509" stroke-linecap="round"><path d="M200 207 L180 193" stroke-width="3.4"/><path d="M200 207 L229 190" stroke-width="2.4"/></g><circle cx="200" cy="207" r="3.6" fill="#2A1509"/><circle cx="200" cy="207" r="1.5" fill="${g}"/>`;
    // Kuyruklu piyano (üstten)
    s += `<path d="M118 262 V240 Q118 228 131 227 Q141 227 145 235 Q149 244 160 245 Q166 246 166 253 V262 Z" fill="#0C0D10" stroke="${g}" stroke-width="1.6"/><path d="M123 256 V241 Q124 233 131 233 Q138 233 141 240 Q146 249 158 250 V256 Z" fill="#8A5A24"/>` +
      [126, 130, 134, 138, 142, 147, 152].map((x, i) => `<path d="M${x} 256 V${[240, 236, 236, 239, 245, 249, 251][i]}" stroke="#F3DDA0" stroke-width="0.8"/>`).join('');
    s += `<rect x="117" y="260" width="50" height="8" rx="1" fill="#F4F4EE" stroke="#0C0D10" stroke-width="1"/>` + [0, 1, 2, 3, 4, 5, 6, 7].map(k => `<rect x="${120.5 + k * 5.8}" y="260" width="3" height="4.6" fill="#0C0D10"/>`).join('');
    // Nota kâğıdı
    s += `<g transform="rotate(8 258 246)"><rect x="236" y="234" width="44" height="28" rx="2" fill="#F6EBCF" stroke="#8A6A34" stroke-width="1"/>${[240, 244, 248, 252].map(y => `<path d="M240 ${y} H276" stroke="#8A6A34" stroke-width="0.7"/>`).join('')}<path d="M248 250 V240 L258 238 V248 M266 251 V241" stroke="#2A1A0A" stroke-width="1.4" fill="none"/><ellipse cx="246" cy="250.5" rx="2.6" ry="2" fill="#2A1A0A"/><ellipse cx="256" cy="248.5" rx="2.6" ry="2" fill="#2A1A0A"/><ellipse cx="264" cy="251.5" rx="2.6" ry="2" fill="#2A1A0A"/></g>`;
    // İki müzik silindiri ve tarak
    for (const x0 of [106, 210]) {
      s += `<rect x="${x0}" y="277" width="84" height="30" rx="5" fill="url(#cyl)" stroke="#5A3E10" stroke-width="1.6"/>`;
      const r = seeded(x0);
      for (let i = 0; i < 44; i++) { const px = x0 + 7 + r() * 70, py = 280 + r() * 23; s += `<circle cx="${f1(px)}" cy="${f1(py)}" r="1.2" fill="#4A320C"/><circle cx="${f1(px - 0.5)}" cy="${f1(py - 0.6)}" r="0.5" fill="#FFF3C8"/>`; }
      for (const x of [x0 - 5, x0 + 79]) s += `<rect x="${x}" y="274" width="10" height="36" rx="3" fill="#B98A35" stroke="#5A3E10" stroke-width="1.3"/><rect x="${x + 2}" y="276" width="2.4" height="32" rx="1.2" fill="#F6DFA0" opacity="0.8"/>`;
    }
    for (let i = 0; i < 22; i++) { const h = 17 - Math.abs(i - 10.5) * 0.7; s += `<path d="M${112 + i * 8} 310 h5 l-1 ${f1(h)} h-3 Z" fill="${T(g, 0.35)}" stroke="#5A3E10" stroke-width="0.7"/>`; }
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
    const T = Art.head.tone;
    let s = `<rect x="296" y="271" width="10" height="18" fill="url(#metalV)"/><rect x="303" y="266" width="17" height="28" rx="4" fill="url(#metalV)" stroke="${T(caseC, -0.82)}" stroke-width="1.7"/>`;
    for (let i = 0; i < 7; i++) s += `<path d="M305 ${f1(280 + 12 * Math.sin((i - 3) * 0.44))} H318" stroke="${T(caseC, -0.7)}" stroke-width="1.4" opacity="0.8"/>`;
    return s;
  }

  // ==================================================================
  //  Parçalar
  // ==================================================================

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













  function dark(c) { return lum(c) < 0.5; }

  /** Tarih rakamı: 3D'de gerçek günü göstermek için dokuda çizilmez, yeri kaydedilir. */
  function dateText(x, y, size, color) {
    INFO.date = { x, y, size, color, bold: true };
    return isFace() ? '' : `<text x="${x}" y="${y}" ${FONT} font-size="${size}" font-weight="bold" fill="${color}" text-anchor="middle">17</text>`;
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
      blocks: info.blocks || [], crowns: info.crowns || [], lug: info.lug || null, finish: info.finish || 'metal', strap: info.strap,
      marks: !!info.marks && !info.digital, brand: info.brand || null, date: info.date || null, lcd: info.lcd || null,
      tourbillon: info.tourbillon || null, cyclops: info.cyclops || null,
      hands: hi.hands || { gmt: false, second: false, any: false },
    };
  }

  Art.ventura = { path: venturaPath, R: venturaR };
  Art.gem = { baguette, rainbow: rainbowAt, sparkle, roulette: rouletteRing, opera: operaDial, reversoDial, engine: hyperEngine, meteorite: meteoriteSub };
  Art.skeletonMovement = skeletonMovement;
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
    // Tasarım stüdyosunda saat kocaman durduğundan iki kat çözünürlükte çizilir.
    for (const m of catalog) {
      if (!partDonor(m)) continue;
      for (const part of PARTS) {
        const crop = PART_CROPS[part];
        add('WatchParts/' + m.id + '_' + part, 'watchPart', [m, part], crop[2], crop[3], { crop, scale: part === 'strap' ? 1.6 : 2, quantize: true });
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
