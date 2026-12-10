// Semtlere özel mobilyalar: her semtin mobilyacısı kendi tarzında eşya satar (Core/Furniture.cs).
// Mahallede guguklu saat ve kedi sepeti, çarşıda çini pano ve renkli fenerler, Kadıköy'de sokak sanatı ve boğa,
// Bağdat'ta akvaryum ve makaron, Nişantaşı'nda mermer büst ve kuyruklu piyano...
// art.js'ten sonra yüklenir; sahnedeki yerleri art.js'teki FURNITURE_SLOTS'ta. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art;
  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const SERIF = "font-family=\"Georgia, 'DejaVu Serif', serif\"";
  const f1 = v => (+v).toFixed(1);
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }
  const goldDefs = '<linearGradient id="gold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#F3D77A"/>' +
    '<stop offset="0.5" stop-color="#D4AF37"/><stop offset="1" stop-color="#8E6B1F"/></linearGradient>';
  const lin = (id, stops, x2, y2) => `<linearGradient id="${id}" x1="0" y1="0" x2="${x2 === undefined ? 1 : x2}" y2="${y2 === undefined ? 0 : y2}">` +
    stops.map((c, i) => `<stop offset="${f1(i / (stops.length - 1))}" stop-color="${c}"/>`).join('') + '</linearGradient>';
  const shadow = (cx, cy, rx, ry) => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="#000" opacity="0.28"/>`;
  /** Dikey zincir (avize, fener, kafes askısı). */
  function chain(x, y0, y1, color) {
    let b = `<line x1="${x}" y1="${y0}" x2="${x}" y2="${y1}" stroke="${color}" stroke-width="1.5"/>`;
    for (let y = y0 + 4; y < y1 - 2; y += 9) b += `<ellipse cx="${x}" cy="${y}" rx="2.6" ry="4" fill="none" stroke="${color}" stroke-width="1.8"/>`;
    return b;
  }
  /** Çay bardağı (ince belli). */
  function teaGlass(x, y) {
    return `<path d="M${x - 7} ${y} Q${x - 2} ${y + 11} ${x - 5} ${y + 22} L${x + 5} ${y + 22} Q${x + 2} ${y + 11} ${x + 7} ${y} Z" fill="#B3261E" opacity="0.88"/>` +
      `<path d="M${x - 7} ${y} L${x + 7} ${y}" stroke="#FFF" stroke-width="1.5" opacity="0.7"/>` +
      `<ellipse cx="${x}" cy="${y + 24}" rx="11" ry="3" fill="#F2EBDD"/>`;
  }

  const A = {};

  // ==================================================================
  //  Mahalle: sıcak, samimi, mahalle kahvesi havası
  // ==================================================================

  /** Guguklu saat: kulübe çatılı, kapısından kuş çıkan, çam kozalağı ağırlıklı duvar saati (190 x 420). */
  A.guguklu = function () {
    const D = '#3E2412';
    const defs = goldDefs + lin('wd', ['#6E4425', '#A06E40', '#5A361C']) + lin('cone', ['#4A2A12', '#9A6234', '#4A2A12']) +
      lin('roof', ['#2E1A0C', '#5A3418'], 0, 1);
    let b = '';
    // kozalak ağırlıklar ve zincirler (arkada)
    const cone = (x, y) => {
      let c = `<path d="M${x - 13} ${y + 8} Q${x - 15} ${y + 46} ${x} ${y + 64} Q${x + 15} ${y + 46} ${x + 13} ${y + 8} Q${x} ${y} ${x - 13} ${y + 8} Z" fill="url(#cone)" stroke="${D}" stroke-width="1.5"/>`;
      for (let r = 0; r < 5; r++) for (let i = -1; i <= 1; i++) {
        const cx = x + i * 8 + (r % 2 ? 4 : 0), cy = y + 14 + r * 10;
        if (Math.abs(cx - x) > 11 - r * 1.2) continue;
        c += `<path d="M${cx - 4} ${cy} Q${cx} ${cy + 7} ${cx + 4} ${cy}" fill="none" stroke="${D}" stroke-width="1.5" opacity="0.7"/>`;
      }
      return c + `<rect x="${x - 5}" y="${y - 4}" width="10" height="8" rx="2" fill="url(#gold)"/>`;
    };
    b += chain(64, 224, 328, '#B8963A') + chain(126, 224, 296, '#B8963A');
    b += cone(64, 330) + cone(126, 298);
    // sarkaç
    b += `<rect x="93" y="222" width="4" height="120" fill="url(#gold)"/>`;
    b += `<path d="M95 330 Q120 354 95 386 Q70 354 95 330 Z" fill="url(#wd)" stroke="${D}" stroke-width="2"/>`;
    b += `<path d="M95 338 L95 378 M95 352 l-9 -8 M95 352 l9 -8 M95 364 l-9 -8 M95 364 l9 -8" stroke="${D}" stroke-width="1.5" opacity="0.6"/>`;
    // oyma yapraklar (gövdenin iki yanında)
    for (const [x, y, a] of [[30, 120, -30], [26, 160, -60], [34, 198, -110], [160, 120, 30], [164, 160, 60], [156, 198, 110]]) {
      b += `<g transform="rotate(${a} ${x} ${y})"><ellipse cx="${x}" cy="${y}" rx="9" ry="20" fill="#7A4C2A" stroke="${D}" stroke-width="1.5"/>` +
        `<path d="M${x} ${y - 16} L${x} ${y + 16}" stroke="${D}" stroke-width="1.2" opacity="0.6"/></g>`;
    }
    // gövde
    b += `<rect x="36" y="84" width="118" height="134" rx="4" fill="url(#wd)" stroke="${D}" stroke-width="3"/>`;
    b += `<path d="M36 86 L95 34 L154 86 Z" fill="url(#wd)" stroke="${D}" stroke-width="2"/>`;
    // çatı (iki eğik tahta, kiremit çizgileri)
    b += `<path d="M4 100 L95 18 L95 40 L18 110 Z" fill="url(#roof)"/><path d="M186 100 L95 18 L95 40 L172 110 Z" fill="url(#roof)"/>`;
    for (let i = 1; i < 5; i++) {
      const t = i / 5;
      b += `<path d="M${f1(4 + 91 * t)} ${f1(100 - 82 * t)} l${f1(14 - 2 * t)} ${f1(10 - 2 * t)} M${f1(186 - 91 * t)} ${f1(100 - 82 * t)} l${f1(-14 + 2 * t)} ${f1(10 - 2 * t)}" stroke="#7A4C2A" stroke-width="2"/>`;
    }
    // tepede oyma kuş
    b += `<path d="M84 18 Q88 4 100 6 Q106 2 110 6 L104 10 Q106 18 98 20 Z" fill="${D}"/><circle cx="102" cy="9" r="1.4" fill="#E8C45A"/>`;
    // kapı ve guguk kuşu
    b += `<path d="M82 80 L82 62 Q95 46 108 62 L108 80 Z" fill="#1E120A"/>`;
    b += `<path d="M108 80 L108 62 L120 58 L120 84 Z" fill="#A06E40" stroke="${D}" stroke-width="1.5"/>`;
    b += `<ellipse cx="98" cy="72" rx="12" ry="7" fill="#C8892E"/><circle cx="92" cy="66" r="7" fill="#E0A640"/>`;
    b += `<path d="M86 65 L78 67 L86 69 Z" fill="#E0611E"/><circle cx="90" cy="64.5" r="1.5" fill="#1A1A1A"/>`;
    b += `<path d="M98 70 Q106 68 110 74" stroke="#8A5A1E" stroke-width="2" fill="none"/>`;
    // kadran
    b += `<circle cx="95" cy="152" r="42" fill="${D}"/><circle cx="95" cy="152" r="37" fill="#F4ECD8"/>`;
    for (let i = 0; i < 12; i++) {
      const a = i * Math.PI / 6, q = i % 3 === 0;
      const x1 = 95 + Math.sin(a) * (q ? 25 : 29), y1 = 152 - Math.cos(a) * (q ? 25 : 29);
      const x2 = 95 + Math.sin(a) * 34, y2 = 152 - Math.cos(a) * 34;
      b += `<line x1="${f1(x1)}" y1="${f1(y1)}" x2="${f1(x2)}" y2="${f1(y2)}" stroke="#2B1A0E" stroke-width="${q ? 4 : 2}"/>`;
    }
    b += `<path d="M95 152 L82 136" stroke="#2B1A0E" stroke-width="5" stroke-linecap="round"/>`;
    b += `<path d="M95 152 L112 128" stroke="#2B1A0E" stroke-width="3" stroke-linecap="round"/>`;
    b += `<circle cx="95" cy="152" r="4" fill="url(#gold)"/>`;
    // alt pervaz: oymalı fistolar
    b += `<rect x="40" y="214" width="110" height="10" fill="${D}"/>`;
    for (let x = 44; x < 150; x += 14) b += `<path d="M${x} 224 Q${x + 7} 236 ${x + 14} 224 Z" fill="#7A4C2A" stroke="${D}" stroke-width="1"/>`;
    b += `<path d="M44 92 L44 210" stroke="#FFF" stroke-width="3" opacity="0.12"/>`;
    return svg(190, 420, b, defs);
  };

  /** Mahallenin tekir kedisi: hasır sepette kıvrılmış uyuyor, yanında mama kabı (210 x 160). */
  A.kedi = function () {
    const fur = '#A68A6C', stripe = '#5E4A38', light = '#E9DCC6';
    const defs = lin('wick', ['#C8975A', '#E3B97A', '#9A6C38'], 0, 1) +
      '<clipPath id="bf"><path d="M8 100 Q8 154 92 156 Q176 154 176 100 Q92 124 8 100 Z"/></clipPath>';
    let b = shadow(100, 154, 98, 6);
    // sepetin arka kenarı ve minder
    b += `<ellipse cx="92" cy="100" rx="84" ry="20" fill="#8A5E2E"/>`;
    b += `<ellipse cx="92" cy="98" rx="74" ry="15" fill="#B8463C"/>`;
    // kuyruk (arkada başlar)
    b += `<path d="M150 86 Q178 92 168 108 Q150 122 96 114" stroke="${fur}" stroke-width="15" fill="none" stroke-linecap="round"/>`;
    for (const [x, y] of [[164, 96], [150, 114], [128, 117]]) b += `<path d="M${x - 2} ${y - 7} q4 7 0 14" stroke="${stripe}" stroke-width="3" fill="none"/>`;
    // gövde
    b += `<ellipse cx="110" cy="80" rx="62" ry="30" fill="${fur}"/>`;
    b += `<ellipse cx="104" cy="96" rx="46" ry="12" fill="${light}" opacity="0.8"/>`;
    for (const x of [92, 110, 128, 146]) b += `<path d="M${x} 52 q8 14 2 30" stroke="${stripe}" stroke-width="4" fill="none" stroke-linecap="round"/>`;
    // ön patiler
    b += `<ellipse cx="44" cy="100" rx="13" ry="7" fill="${light}"/><ellipse cx="66" cy="104" rx="13" ry="7" fill="${light}"/>`;
    // baş
    b += `<path d="M36 58 L40 30 L56 48 Z" fill="${fur}"/><path d="M62 46 L78 30 L82 58 Z" fill="${fur}"/>`;
    b += `<path d="M41 52 L43 37 L51 47 Z M68 46 L76 38 L77 52 Z" fill="#E8A3A3"/>`;
    b += `<circle cx="58" cy="72" r="27" fill="${fur}"/>`;
    b += `<ellipse cx="58" cy="84" rx="15" ry="10" fill="${light}"/>`;
    b += `<path d="M52 48 l1 10 M58 46 l0 11 M64 48 l-1 10" stroke="${stripe}" stroke-width="3" stroke-linecap="round"/>`;
    b += `<path d="M36 70 l8 2 M34 78 l9 0 M80 70 l-8 2 M82 78 l-9 0" stroke="${stripe}" stroke-width="3" stroke-linecap="round"/>`;
    // uyuyan gözler, burun, bıyık
    b += `<path d="M44 72 q6 5 12 0 M61 72 q6 5 12 0" stroke="#2B1E16" stroke-width="2.5" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M55 80 L61 80 L58 84 Z" fill="#D9777A"/><path d="M58 84 q-3 4 -7 3 M58 84 q3 4 7 3" stroke="#2B1E16" stroke-width="1.5" fill="none"/>`;
    b += `<path d="M44 84 l-16 -3 M44 88 l-16 2 M72 84 l16 -3 M72 88 l16 2" stroke="#F2EBDD" stroke-width="1.2" opacity="0.8"/>`;
    // sepetin ön yüzü: hasır örgü
    b += `<path d="M8 100 Q8 154 92 156 Q176 154 176 100 Q92 124 8 100 Z" fill="url(#wick)" stroke="#7A4E22" stroke-width="2"/>`;
    let w = '';
    for (let y = 112; y < 160; y += 9) w += `<path d="M0 ${y} Q92 ${y + 18} 184 ${y}" stroke="#8A5E2E" stroke-width="2" fill="none" opacity="0.7"/>`;
    for (let x = 14; x < 176; x += 12) w += `<path d="M${x} 104 L${x + 2} 160" stroke="#8A5E2E" stroke-width="1.5" opacity="0.45"/>`;
    b += `<g clip-path="url(#bf)">${w}</g>`;
    b += `<path d="M8 100 Q92 124 176 100" stroke="#D8AC6C" stroke-width="5" fill="none"/>`;
    // mama kabı
    b += `<path d="M178 130 L206 130 L201 148 L183 148 Z" fill="#2E6B9A"/><ellipse cx="192" cy="130" rx="14" ry="4" fill="#C98A4A"/>`;
    b += `<path d="M186 140 q3 -3 6 0 q-3 3 -6 0 M193 140 l4 -3 l0 6 Z" fill="#F2EBDD"/>`;
    // zzz
    b += `<text x="26" y="34" ${FONT} font-size="20" font-weight="bold" fill="#F2EBDD" opacity="0.9">z</text>`;
    b += `<text x="12" y="18" ${FONT} font-size="14" font-weight="bold" fill="#F2EBDD" opacity="0.7">z</text>`;
    return svg(210, 160, b, defs);
  };

  /** Tavla köşesi: açık tavla tahtası, zarlar, çay; iki yanında hasır tabure (300 x 260). */
  A.tavla = function () {
    const defs = lin('tbl', ['#9A6436', '#B87C48', '#8A5630'], 0, 1) + lin('brd', ['#5A361E', '#7A4A26']);
    let b = shadow(150, 254, 146, 6);
    // hasır tabureler (masanın iki yanında)
    for (const x of [26, 274]) {
      b += `<rect x="${x - 20}" y="176" width="6" height="80" fill="#5A361E"/><rect x="${x + 14}" y="176" width="6" height="80" fill="#5A361E"/>`;
      b += `<rect x="${x - 18}" y="216" width="36" height="5" fill="#4A2C18"/>`;
      b += `<rect x="${x - 24}" y="164" width="48" height="14" rx="4" fill="#C9A464"/>`;
      for (let i = 0; i < 5; i++) b += `<path d="M${x - 22 + i * 9} 166 l5 10 M${x - 17 + i * 9} 166 l-5 10" stroke="#8A6A34" stroke-width="1.3"/>`;
    }
    // masa
    b += `<rect x="64" y="146" width="12" height="112" fill="#5A361E"/><rect x="224" y="146" width="12" height="112" fill="#5A361E"/>`;
    b += `<rect x="76" y="148" width="148" height="20" fill="#6B4226"/>`;
    b += `<path d="M66 108 L234 108 L252 134 L48 134 Z" fill="url(#tbl)"/><rect x="46" y="134" width="208" height="14" fill="#5A361E"/>`;
    // tavla tahtası (masada, hafif üstten)
    b += `<path d="M86 92 L214 92 L224 128 L76 128 Z" fill="url(#brd)" stroke="#3B2414" stroke-width="2"/>`;
    b += `<path d="M92 96 L146 96 L146 124 L84 124 Z" fill="#E9D7AE"/><path d="M154 96 L208 96 L216 124 L154 124 Z" fill="#E9D7AE"/>`;
    b += `<rect x="146" y="94" width="8" height="32" fill="#4A2C18"/>`;
    const cols = ['#B23A2E', '#2E5E4A'];
    for (let half = 0; half < 2; half++) {
      for (let i = 0; i < 6; i++) {
        const xt = half ? 155 + i * 8.8 : 93 + i * 8.8, xb = half ? 155 + i * 10 : 86 + i * 10, c = cols[i % 2];
        b += `<path d="M${f1(xt)} 96 L${f1(xt + 8.8)} 96 L${f1(xt + 4.4)} 108 Z" fill="${c}"/>`;
        b += `<path d="M${f1(xb)} 124 L${f1(xb + 10)} 124 L${f1(xb + 5)} 111 Z" fill="${cols[(i + 1) % 2]}"/>`;
      }
    }
    // pullar
    for (const [x, y, c] of [[98, 100, '#F7F3EA'], [98, 104, '#F7F3EA'], [124, 120, '#1E1E1E'], [124, 116, '#1E1E1E'], [175, 100, '#1E1E1E'], [196, 120, '#F7F3EA'], [205, 119, '#F7F3EA']]) {
      b += `<ellipse cx="${x}" cy="${y}" rx="5" ry="3" fill="${c}" stroke="#555" stroke-width="0.8"/>`;
    }
    // zarlar
    for (const [x, y, n] of [[228, 112, 6], [222, 124, 5]]) {
      b += `<rect x="${x}" y="${y}" width="11" height="11" rx="2" fill="#FBF8F0" stroke="#9A8F78" stroke-width="1"/>`;
      const pips = n === 6 ? [[3, 3], [3, 5.5], [3, 8], [8, 3], [8, 5.5], [8, 8]] : [[3, 3], [8, 3], [5.5, 5.5], [3, 8], [8, 8]];
      for (const [px, py] of pips) b += `<circle cx="${x + px}" cy="${y + py}" r="1.1" fill="#2B2B2B"/>`;
    }
    b += teaGlass(68, 100);
    b += `<path d="M66 92 q5 -7 0 -13 M72 90 q5 -7 0 -13" stroke="#FFF" stroke-width="2" fill="none" opacity="0.45"/>`;
    return svg(300, 260, b, defs);
  };

  /** Kanarya kafesi: tavandan sarkan pirinç kafes, salıncakta öten sarı kanarya (180 x 340). */
  A.kanarya = function () {
    const defs = goldDefs + '<radialGradient id="cg" cx="0.5" cy="0.45" r="0.6"><stop offset="0" stop-color="#FFF4C8" stop-opacity="0.35"/><stop offset="1" stop-color="#FFF4C8" stop-opacity="0"/></radialGradient>';
    let b = chain(90, 0, 50, '#B8963A');
    b += `<circle cx="90" cy="54" r="6" fill="none" stroke="url(#gold)" stroke-width="3"/>`;
    b += `<ellipse cx="90" cy="190" rx="70" ry="110" fill="url(#cg)"/>`;
    // arka çubuklar (ince, soluk)
    for (let i = -3; i <= 3; i++) b += `<path d="M90 64 Q${90 + i * 22} 76 ${90 + i * 18} 140 L${90 + i * 18} 282" stroke="#9A7A2A" stroke-width="1.6" fill="none" opacity="0.5"/>`;
    // tohum kabı, salıncak ve kanarya
    b += `<path d="M38 246 L56 246 L54 262 L40 262 Z" fill="#E8DCC8" stroke="#9A7A2A" stroke-width="1.5"/><path d="M40 248 l14 0" stroke="#C9A24A" stroke-width="3"/>`;
    b += `<path d="M66 132 L66 220 M114 132 L114 220" stroke="url(#gold)" stroke-width="1.6"/><path d="M62 220 L118 220" stroke="#7A4E22" stroke-width="5" stroke-linecap="round"/>`;
    b += `<path d="M76 212 L56 226 L64 214 Z" fill="#D9A81E"/>`;
    b += `<ellipse cx="88" cy="206" rx="18" ry="13" fill="#F5CE2E"/>`;
    b += `<path d="M76 204 Q86 196 98 206 Q88 214 76 204 Z" fill="#D9A81E"/>`;
    b += `<circle cx="102" cy="192" r="10" fill="#F7D84A"/><path d="M111 190 L120 193 L111 196 Z" fill="#E8812A"/>`;
    b += `<circle cx="105" cy="189" r="1.8" fill="#1A1A1A"/><path d="M86 219 l-2 5 M94 219 l2 5" stroke="#E8812A" stroke-width="1.5"/>`;
    // ön çubuklar ve halkalar
    for (let i = -4; i <= 4; i++) b += `<path d="M90 62 Q${90 + i * 22} 74 ${90 + i * 15} 140 L${90 + i * 15} 282" stroke="url(#gold)" stroke-width="2.4" fill="none"/>`;
    b += `<path d="M30 140 Q90 154 150 140" stroke="url(#gold)" stroke-width="4" fill="none"/>`;
    b += `<path d="M30 200 Q90 214 150 200" stroke="url(#gold)" stroke-width="2.5" fill="none" opacity="0.9"/>`;
    b += `<circle cx="90" cy="60" r="7" fill="url(#gold)"/>`;
    // taban
    b += `<ellipse cx="90" cy="282" rx="64" ry="10" fill="#8E6B1F"/><rect x="24" y="282" width="132" height="16" rx="4" fill="url(#gold)"/>`;
    b += `<path d="M28 290 L152 290" stroke="#8E6B1F" stroke-width="2"/>`;
    b += `<path d="M84 298 L96 298 L92 312 L88 312 Z" fill="url(#gold)"/><circle cx="90" cy="316" r="5" fill="url(#gold)"/>`;
    // notalar
    b += `<path d="M146 112 l0 -20 l12 -3 l0 18" stroke="#F2EBDD" stroke-width="3" fill="none"/><circle cx="143" cy="112" r="4.5" fill="#F2EBDD"/><circle cx="155" cy="107" r="4.5" fill="#F2EBDD"/>`;
    b += `<path d="M24 100 l0 -16" stroke="#F2EBDD" stroke-width="3"/><circle cx="21" cy="100" r="4.5" fill="#F2EBDD"/><path d="M24 84 q8 2 8 10" stroke="#F2EBDD" stroke-width="3" fill="none"/>`;
    return svg(180, 340, b, defs);
  };

  // ==================================================================
  //  Kapalıçarşı: çini, bakır, sedef, tarihi çarşı işi
  // ==================================================================

  /** İznik çini pano: 4 x 5 karo, lale motifli, firuze çerçeveli (250 x 300). */
  A.cini = function () {
    const cob = '#1F3F8F', tur = '#2BA3A8', red = '#C0392B', grn = '#2E7D4F';
    const defs = '<clipPath id="tiles"><rect x="25" y="25" width="200" height="250"/></clipPath>' +
      '<linearGradient id="gl" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.22"/><stop offset="0.5" stop-color="#FFF" stop-opacity="0"/><stop offset="1" stop-color="#FFF" stop-opacity="0.08"/></linearGradient>';
    let b = `<rect x="6" y="8" width="244" height="292" rx="6" fill="#000" opacity="0.3"/>`;
    b += `<rect x="0" y="0" width="250" height="300" rx="6" fill="#3B2414"/>`;
    b += `<rect x="9" y="9" width="232" height="282" fill="${tur}"/>`;
    for (let x = 16; x < 236; x += 12) b += `<path d="M${x} 13 l6 6 l6 -6 M${x} 287 l6 -6 l6 6" stroke="#F7F3EA" stroke-width="2" fill="none"/>`;
    for (let y = 22; y < 282; y += 12) b += `<path d="M13 ${y} l6 6 l-6 6 M237 ${y} l-6 6 l6 6" stroke="#F7F3EA" stroke-width="2" fill="none"/>`;
    let t = `<rect x="25" y="25" width="200" height="250" fill="#F7F3EA"/>`;
    // karo köşelerinde birleşen kobalt madalyonlar
    for (let i = 0; i <= 4; i++) for (let j = 0; j <= 5; j++) {
      const x = 25 + i * 50, y = 25 + j * 50;
      t += `<circle cx="${x}" cy="${y}" r="17" fill="${cob}"/><circle cx="${x}" cy="${y}" r="10" fill="${tur}"/><circle cx="${x}" cy="${y}" r="4" fill="#F7F3EA"/>`;
      for (let k = 0; k < 4; k++) t += `<ellipse cx="${x}" cy="${y - 13.5}" rx="2.2" ry="3.4" fill="#F7F3EA" transform="rotate(${45 + k * 90} ${x} ${y})"/>`;
    }
    // her karonun ortasında lale (sırayla kırmızı / kobalt)
    for (let i = 0; i < 4; i++) for (let j = 0; j < 5; j++) {
      const cx = 50 + i * 50, cy = 50 + j * 50, c = (i + j) % 2 ? cob : red;
      t += `<path d="M${cx} ${cy + 18} L${cx} ${cy + 2}" stroke="${grn}" stroke-width="2.5"/>`;
      t += `<path d="M${cx} ${cy + 14} Q${cx - 14} ${cy + 8} ${cx - 15} ${cy - 4} Q${cx - 6} ${cy + 2} ${cx} ${cy + 12} Z" fill="${grn}"/>`;
      t += `<path d="M${cx} ${cy + 14} Q${cx + 14} ${cy + 8} ${cx + 15} ${cy - 4} Q${cx + 6} ${cy + 2} ${cx} ${cy + 12} Z" fill="${grn}"/>`;
      t += `<path d="M${cx - 8} ${cy + 3} Q${cx - 11} ${cy - 9} ${cx - 6} ${cy - 15} L${cx - 2} ${cy - 7} L${cx} ${cy - 17} L${cx + 2} ${cy - 7} L${cx + 6} ${cy - 15} Q${cx + 11} ${cy - 9} ${cx + 8} ${cy + 3} Q${cx} ${cy + 8} ${cx - 8} ${cy + 3} Z" fill="${c}"/>`;
    }
    for (let i = 1; i < 4; i++) t += `<path d="M${25 + i * 50} 25 L${25 + i * 50} 275" stroke="#D8CFBF" stroke-width="1.5"/>`;
    for (let j = 1; j < 5; j++) t += `<path d="M25 ${25 + j * 50} L225 ${25 + j * 50}" stroke="#D8CFBF" stroke-width="1.5"/>`;
    b += `<g clip-path="url(#tiles)">${t}</g>`;
    b += `<rect x="25" y="25" width="200" height="250" fill="url(#gl)"/>`;
    b += `<rect x="25" y="25" width="200" height="250" fill="none" stroke="#1E5E62" stroke-width="3"/>`;
    return svg(250, 300, b, defs);
  };

  /** Osmanlı fenerleri: tavandan farklı boylarda sarkan üç renkli mozaik cam fener (260 x 340). */
  A.fener = function () {
    const lamps = [[62, 196, 40], [142, 250, 50], [216, 168, 36]];
    const pal = ['#C0392B', '#E67E22', '#F1C40F', '#27AE60', '#2980B9', '#8E44AD', '#16A085', '#D35400', '#E84393'];
    let defs = goldDefs + '<radialGradient id="halo" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFD27A" stop-opacity="0.5"/><stop offset="1" stop-color="#FFD27A" stop-opacity="0"/></radialGradient>' +
      '<radialGradient id="lit" cx="0.45" cy="0.45" r="0.55"><stop offset="0" stop-color="#FFF8DC" stop-opacity="0.75"/><stop offset="0.6" stop-color="#FFE7A0" stop-opacity="0.18"/><stop offset="1" stop-color="#000" stop-opacity="0.25"/></radialGradient>';
    lamps.forEach(([cx, cy, r], k) => { defs += `<clipPath id="cl${k}"><circle cx="${cx}" cy="${cy}" r="${r}"/></clipPath>`; });
    let b = '';
    for (const [cx, cy, r] of lamps) b += `<circle cx="${cx}" cy="${cy}" r="${r * 1.9}" fill="url(#halo)"/>`;
    const rnd = seeded(7);
    lamps.forEach(([cx, cy, r], k) => {
      b += chain(cx, 0, cy - r - 14, '#B8963A');
      let m = '';
      for (let y = cy - r - 8; y < cy + r + 8; y += 11) {
        const off = Math.round((y - cy) / 11) % 2 ? 6.5 : 0;
        for (let x = cx - r - 8 + off; x < cx + r + 8; x += 13) {
          const c = pal[Math.floor(rnd() * pal.length)];
          m += `<path d="M${f1(x)} ${f1(y - 6)} L${f1(x + 6.5)} ${f1(y)} L${f1(x)} ${f1(y + 6)} L${f1(x - 6.5)} ${f1(y)} Z" fill="${c}" stroke="#4A3414" stroke-width="1.2"/>`;
        }
      }
      b += `<g clip-path="url(#cl${k})">${m}<circle cx="${cx}" cy="${cy}" r="${r}" fill="url(#lit)"/></g>`;
      b += `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="#6E5418" stroke-width="2.5"/>`;
      // pirinç kapak ve uç
      b += `<path d="M${f1(cx - r * 0.55)} ${f1(cy - r * 0.84)} Q${cx} ${cy - r - 18} ${f1(cx + r * 0.55)} ${f1(cy - r * 0.84)} Z" fill="url(#gold)"/>`;
      b += `<rect x="${cx - 4}" y="${cy - r - 16}" width="8" height="6" rx="2" fill="url(#gold)"/>`;
      b += `<path d="M${f1(cx - r * 0.4)} ${f1(cy + r * 0.92)} Q${cx} ${cy + r + 10} ${f1(cx + r * 0.4)} ${f1(cy + r * 0.92)} Z" fill="url(#gold)"/>`;
      b += `<path d="M${cx} ${cy + r + 6} L${cx + 5} ${cy + r + 16} L${cx} ${cy + r + 26} L${cx - 5} ${cy + r + 16} Z" fill="url(#gold)"/>`;
      b += `<circle cx="${cx}" cy="${cy + r + 30}" r="3.5" fill="#C0392B"/>`;
    });
    return svg(260, 340, b, defs);
  };

  /** Sedef kakmalı sehpa: bakır tepside Türk kahvesi ve lokum (300 x 230). */
  A.sedef_sehpa = function () {
    const nacre = '#EEF3F1';
    const defs = goldDefs + lin('wal', ['#3A2010', '#5E3A1E', '#3A2010']) +
      lin('cop', ['#8E4A26', '#E7A06A', '#7A3A1C']) +
      '<linearGradient id="sed" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#E3F0F4"/><stop offset="1" stop-color="#F4E6EE"/></linearGradient>';
    let b = shadow(150, 226, 140, 6);
    // ayaklar: üç kemerli pano
    for (let i = 0; i < 3; i++) {
      const x = 34 + i * 80;
      b += `<rect x="${x}" y="130" width="72" height="98" fill="url(#wal)" stroke="#2A1608" stroke-width="2"/>`;
      b += `<path d="M${x + 14} 228 L${x + 14} 178 Q${x + 36} 146 ${x + 58} 178 L${x + 58} 228 Z" fill="#1E1008"/>`;
      b += `<path d="M${x + 14} 178 Q${x + 36} 146 ${x + 58} 178" stroke="url(#sed)" stroke-width="3" fill="none"/>`;
      // sedef yıldızlar ve noktalar
      for (const [dx, dy] of [[9, 146], [63, 146]]) {
        const sx = x + dx, sy = dy;
        b += `<path d="M${sx} ${sy - 7} L${sx + 2} ${sy - 2} L${sx + 7} ${sy} L${sx + 2} ${sy + 2} L${sx} ${sy + 7} L${sx - 2} ${sy + 2} L${sx - 7} ${sy} L${sx - 2} ${sy - 2} Z" fill="url(#sed)"/>`;
      }
      b += `<circle cx="${x + 36}" cy="142" r="4" fill="url(#sed)"/>`;
      for (let k = 0; k < 6; k++) b += `<circle cx="${x + 8}" cy="${168 + k * 10}" r="1.8" fill="${nacre}"/><circle cx="${x + 64}" cy="${168 + k * 10}" r="1.8" fill="${nacre}"/>`;
    }
    // tabla
    b += `<path d="M36 104 L264 104 L278 118 L22 118 Z" fill="#6B4226"/>`;
    b += `<rect x="20" y="118" width="260" height="14" fill="url(#wal)"/>`;
    for (let x = 28; x < 276; x += 12) b += `<path d="M${x} 125 l4 -4 l4 4 l-4 4 Z" fill="url(#sed)"/>`;
    // bakır tepsi
    b += `<ellipse cx="150" cy="104" rx="104" ry="14" fill="#6E3418"/><ellipse cx="150" cy="101" rx="100" ry="12" fill="url(#cop)"/>`;
    b += `<ellipse cx="150" cy="101" rx="84" ry="8" fill="none" stroke="#6E3418" stroke-width="1.5" opacity="0.6"/>`;
    // kahve fincanları (zarflı) ve su bardağı
    for (const x of [96, 142]) {
      b += `<path d="M${x - 11} 98 L${x + 11} 98 L${x + 8} 84 L${x - 8} 84 Z" fill="url(#gold)"/>`;
      b += `<path d="M${x - 10} 84 Q${x - 10} 70 ${x} 70 Q${x + 10} 70 ${x + 10} 84 Z" fill="#F7F3EA" stroke="#C9A24A" stroke-width="1"/>`;
      b += `<ellipse cx="${x}" cy="71" rx="10" ry="2.5" fill="#3B2010"/>`;
      b += `<path d="M${x - 6} 78 q6 -4 12 0" stroke="#B23A2E" stroke-width="2" fill="none"/>`;
      b += `<path d="M${x - 3} 62 q5 -6 0 -12 M${x + 4} 64 q5 -6 0 -12" stroke="#FFF" stroke-width="2" fill="none" opacity="0.45"/>`;
    }
    b += `<path d="M115 98 L113 76 L125 76 L123 98 Z" fill="#CFE6F0" opacity="0.75" stroke="#9CC7DD" stroke-width="1"/><rect x="114" y="84" width="10" height="13" fill="#BFE3F5" opacity="0.6"/>`;
    // lokum tabağı
    b += `<ellipse cx="204" cy="96" rx="34" ry="7" fill="#F7F3EA" stroke="#C9A24A" stroke-width="2"/>`;
    for (const [x, y, c] of [[184, 82, '#F4A6C0'], [198, 84, '#FFFFFF'], [212, 82, '#F4A6C0'], [226, 85, '#FFFFFF'], [191, 72, '#FFFFFF'], [206, 72, '#F4A6C0'], [219, 74, '#B5E3B0']]) {
      b += `<rect x="${x - 6}" y="${y}" width="13" height="11" rx="2" fill="${c}" stroke="#E8DCC8" stroke-width="1"/>`;
      b += `<circle cx="${x - 2}" cy="${y + 3}" r="1" fill="#FFF"/><circle cx="${x + 3}" cy="${y + 6}" r="1" fill="#FFF"/>`;
    }
    return svg(300, 230, b, defs);
  };

  /** Bakır asma tabela: ferforje kolda sallanan cep saati biçiminde tabela (170 x 320). */
  A.bakir_tabela = function () {
    const defs = lin('cu', ['#7A3A1C', '#E7A06A', '#B8643A', '#6E3418'], 1, 1) +
      '<radialGradient id="pat" cx="0.5" cy="0.45" r="0.6"><stop offset="0" stop-color="#F6E7C8"/><stop offset="1" stop-color="#D9C39A"/></radialGradient>';
    let b = '';
    // duvar plakası ve ferforje kol
    b += `<rect x="148" y="8" width="18" height="70" rx="3" fill="#2B2B2B"/><circle cx="157" cy="18" r="3" fill="#777"/><circle cx="157" cy="68" r="3" fill="#777"/>`;
    b += `<path d="M156 30 L24 30" stroke="#2B2B2B" stroke-width="7" stroke-linecap="round"/>`;
    b += `<path d="M152 66 C120 66 110 40 80 34" stroke="#2B2B2B" stroke-width="5" fill="none"/>`;
    b += `<path d="M80 34 C64 36 66 54 78 52 C86 50 84 42 78 44" stroke="#2B2B2B" stroke-width="4" fill="none"/>`;
    b += `<circle cx="24" cy="30" r="6" fill="#2B2B2B"/>`;
    // zincirler
    b += chain(56, 34, 104, '#3A3A3A') + chain(124, 34, 104, '#3A3A3A');
    b += `<path d="M56 104 L84 112 M124 104 L96 112" stroke="#3A3A3A" stroke-width="2"/>`;
    // cep saati: halka, kurma tacı, kasa
    b += `<ellipse cx="90" cy="112" rx="13" ry="10" fill="none" stroke="url(#cu)" stroke-width="6"/>`;
    b += `<rect x="82" y="120" width="16" height="10" fill="url(#cu)"/>`;
    b += `<rect x="77" y="124" width="26" height="12" rx="3" fill="url(#cu)"/>`;
    for (let x = 80; x < 102; x += 4) b += `<line x1="${x}" y1="125" x2="${x}" y2="135" stroke="#6E3418" stroke-width="1.2"/>`;
    b += `<circle cx="90" cy="210" r="74" fill="#6E3418"/><circle cx="90" cy="208" r="72" fill="url(#cu)"/>`;
    b += `<circle cx="90" cy="208" r="58" fill="url(#pat)" stroke="#8E4A26" stroke-width="3"/>`;
    for (let i = 0; i < 12; i++) {
      const a = i * Math.PI / 6, q = i % 3 === 0;
      b += `<line x1="${f1(90 + Math.sin(a) * (q ? 46 : 50))}" y1="${f1(208 - Math.cos(a) * (q ? 46 : 50))}" x2="${f1(90 + Math.sin(a) * 54)}" y2="${f1(208 - Math.cos(a) * 54)}" stroke="#6E3418" stroke-width="${q ? 3.5 : 2}"/>`;
    }
    b += `<text x="90" y="192" text-anchor="middle" ${SERIF} font-size="24" font-weight="bold" fill="#6E3418" letter-spacing="2">SAAT</text>`;
    b += `<text x="90" y="242" text-anchor="middle" ${SERIF} font-size="14" font-weight="bold" fill="#6E3418" letter-spacing="1">USTASI</text>`;
    b += `<path d="M90 210 L74 200 M90 210 L108 196" stroke="#3A1E0E" stroke-width="3" stroke-linecap="round"/><circle cx="90" cy="210" r="3.5" fill="#3A1E0E"/>`;
    b += `<path d="M40 170 Q60 144 96 140" stroke="#FFF" stroke-width="4" fill="none" opacity="0.25" stroke-linecap="round"/>`;
    return svg(170, 320, b, defs);
  };

  /** Demir kuşaklı sandık: kubbe kapaklı ahşap sandık, perçinli demir bantlar, asma kilit (230 x 180). */
  A.sandik = function () {
    const iron = '#2E3136';
    const defs = goldDefs + lin('oak', ['#6B3E1E', '#946038', '#6B3E1E']) +
      '<clipPath id="ch"><path d="M14 74 L14 50 Q115 8 216 50 L216 176 L14 176 Z"/></clipPath>';
    let b = shadow(115, 176, 110, 6);
    b += `<path d="M14 74 L14 50 Q115 8 216 50 L216 74 Z" fill="url(#oak)" stroke="#3B2010" stroke-width="2"/>`;
    b += `<rect x="14" y="74" width="202" height="104" fill="url(#oak)" stroke="#3B2010" stroke-width="2"/>`;
    let g = '';
    for (let y = 92; y < 176; y += 18) g += `<path d="M14 ${y} L216 ${y}" stroke="#4A2810" stroke-width="1.5" opacity="0.6"/>`;
    for (const y of [36, 54]) g += `<path d="M14 ${y + 20} Q115 ${y - 22} 216 ${y + 20}" stroke="#4A2810" stroke-width="1.5" opacity="0.5" fill="none"/>`;
    // dikey demir bantlar
    for (const x of [40, 176]) {
      g += `<rect x="${x}" y="0" width="14" height="180" fill="${iron}"/>`;
      for (let y = 40; y < 176; y += 18) g += `<circle cx="${x + 7}" cy="${y}" r="2.6" fill="#A9AEB4"/>`;
    }
    b += `<g clip-path="url(#ch)">${g}</g>`;
    // yatay bantlar
    b += `<rect x="12" y="70" width="206" height="9" fill="${iron}"/><rect x="12" y="164" width="206" height="10" fill="${iron}"/>`;
    for (let x = 22; x < 216; x += 20) b += `<circle cx="${x}" cy="74.5" r="2.2" fill="#A9AEB4"/><circle cx="${x}" cy="169" r="2.2" fill="#A9AEB4"/>`;
    // köşe sacları
    b += `<path d="M14 150 L14 178 L40 178 L40 170 L22 170 L22 150 Z M216 150 L216 178 L190 178 L190 170 L208 170 L208 150 Z" fill="${iron}"/>`;
    // kilit plakası ve asma kilit
    b += `<path d="M96 66 L134 66 L134 100 Q115 114 96 100 Z" fill="${iron}" stroke="#16181B" stroke-width="2"/>`;
    b += `<path d="M106 96 Q106 76 115 76 Q124 76 124 96" stroke="#8A9096" stroke-width="5" fill="none"/>`;
    b += `<rect x="100" y="94" width="30" height="28" rx="5" fill="url(#gold)" stroke="#6E5418" stroke-width="1.5"/>`;
    b += `<circle cx="115" cy="104" r="3.5" fill="#3B2A0A"/><path d="M115 106 L115 114" stroke="#3B2A0A" stroke-width="3"/>`;
    // yan tutamak
    b += `<path d="M14 104 Q2 112 14 122" stroke="${iron}" stroke-width="4" fill="none"/>`;
    b += `<path d="M30 40 Q80 18 130 22" stroke="#FFF" stroke-width="4" opacity="0.15" fill="none" stroke-linecap="round"/>`;
    return svg(230, 180, b, defs);
  };

  // ==================================================================
  //  Kadıköy: bohem, sokak sanatı, vapur, kahve
  // ==================================================================

  /** Sokak sanatı tuvali: eriyen saat, güneş gözlüklü martı ve sprey "KADIKÖY" yazısı (320 x 240). */
  A.tuval = function () {
    const defs = '<linearGradient id="bg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#2EC4B6"/><stop offset="0.55" stop-color="#3D5A80"/><stop offset="1" stop-color="#9B5DE5"/></linearGradient>' +
      '<clipPath id="cv"><rect x="10" y="10" width="300" height="220"/></clipPath>';
    let b = `<rect x="5" y="8" width="315" height="232" fill="#000" opacity="0.3"/>`;
    b += `<rect x="0" y="0" width="320" height="240" fill="#141414"/>`;
    let c = `<rect x="10" y="10" width="300" height="220" fill="url(#bg)"/>`;
    const rnd = seeded(31);
    const spray = ['#FFD166', '#EF476F', '#06D6A0', '#F8F9FA', '#FF9F1C'];
    for (let i = 0; i < 70; i++) c += `<circle cx="${f1(10 + rnd() * 300)}" cy="${f1(10 + rnd() * 220)}" r="${f1(0.8 + rnd() * 2.6)}" fill="${spray[i % spray.length]}" opacity="0.7"/>`;
    // eriyen saat
    c += `<path d="M58 106 A52 52 0 1 1 162 106 L160 132 Q156 150 150 132 L146 122 Q140 168 132 128 Q124 120 116 150 Q108 178 102 136 Q96 126 88 140 Q80 150 76 128 Q64 136 58 106 Z" fill="#EF476F" stroke="#141414" stroke-width="4"/>`;
    c += `<path d="M70 106 A40 40 0 1 1 150 106 Q146 124 132 120 Q120 140 110 126 Q96 140 86 124 Q72 126 70 106 Z" fill="#FFF8E7" stroke="#141414" stroke-width="3"/>`;
    for (let i = 0; i < 12; i++) {
      const a = i * Math.PI / 6;
      c += `<circle cx="${f1(110 + Math.sin(a) * 32)}" cy="${f1(98 - Math.cos(a) * 32)}" r="2.6" fill="#141414"/>`;
    }
    c += `<path d="M110 98 L110 74 M110 98 L128 110" stroke="#141414" stroke-width="5" stroke-linecap="round"/>`;
    c += `<path d="M132 128 L132 160 M116 150 L116 176" stroke="#EF476F" stroke-width="5" stroke-linecap="round"/><circle cx="132" cy="163" r="4" fill="#EF476F"/><circle cx="116" cy="179" r="4" fill="#EF476F"/>`;
    // güneş gözlüklü martı
    c += `<path d="M196 138 Q206 104 238 108 Q270 112 282 128 Q262 150 226 150 Q204 150 196 138 Z" fill="#F8F9FA" stroke="#141414" stroke-width="3"/>`;
    c += `<path d="M206 124 Q230 92 262 118 Q240 118 222 132 Z" fill="#B7C0C7" stroke="#141414" stroke-width="2.5"/>`;
    c += `<path d="M196 138 L178 148 L194 128 Z" fill="#B7C0C7" stroke="#141414" stroke-width="2"/>`;
    c += `<circle cx="266" cy="92" r="20" fill="#F8F9FA" stroke="#141414" stroke-width="3"/>`;
    c += `<path d="M282 94 L304 100 L282 106 Z" fill="#FFD166" stroke="#141414" stroke-width="2"/><circle cx="291" cy="102" r="2" fill="#EF476F"/>`;
    c += `<path d="M252 86 L284 86 L282 96 Q276 100 270 96 L268 90 L264 90 L262 96 Q256 100 252 96 Z" fill="#141414"/>`;
    c += `<path d="M256 89 l5 0" stroke="#06D6A0" stroke-width="2"/>`;
    c += `<path d="M232 150 L230 164 M244 150 L246 164" stroke="#FF9F1C" stroke-width="4" stroke-linecap="round"/>`;
    // taç karalaması
    c += `<path d="M248 62 L254 46 L262 58 L268 42 L274 58 L282 46 L286 62 Z" fill="none" stroke="#FFD166" stroke-width="3" stroke-linejoin="round"/>`;
    // sprey yazı
    c += `<text x="160" y="214" text-anchor="middle" ${FONT} font-size="38" font-weight="bold" fill="#FFD166" stroke="#141414" stroke-width="6" paint-order="stroke" letter-spacing="2" transform="rotate(-3 160 200)">KADIKÖY</text>`;
    c += `<path d="M84 210 L84 226 M150 214 L150 228 M222 206 L222 222" stroke="#FFD166" stroke-width="3" stroke-linecap="round"/>`;
    b += `<g clip-path="url(#cv)">${c}</g>`;
    return svg(320, 240, b, defs);
  };

  /** Vapur maketi: duvar rafında cam kutuda klasik İstanbul vapuru (300 x 190). */
  A.vapur = function () {
    const defs = goldDefs + lin('sea', ['#2E6E9A', '#4C93BF'], 0, 1) + lin('shelf', ['#5A361E', '#7A4A26'], 0, 1) +
      '<linearGradient id="gl" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.22"/><stop offset="0.5" stop-color="#FFF" stop-opacity="0.03"/><stop offset="1" stop-color="#FFF" stop-opacity="0.12"/></linearGradient>';
    let b = '';
    // raf ve konsollar
    b += `<path d="M50 162 L50 188 L74 162 Z M250 162 L250 188 L226 162 Z" fill="#4A2C18"/>`;
    b += `<rect x="6" y="150" width="288" height="14" rx="2" fill="url(#shelf)"/>`;
    // kaide
    b += `<rect x="20" y="126" width="260" height="24" fill="#3B2414"/>`;
    b += `<rect x="104" y="131" width="92" height="14" rx="2" fill="url(#gold)"/>`;
    b += `<text x="150" y="142" text-anchor="middle" ${FONT} font-size="10" font-weight="bold" fill="#4A3410" letter-spacing="1.5">KADIKÖY</text>`;
    // deniz
    b += `<rect x="28" y="108" width="244" height="18" fill="url(#sea)"/>`;
    for (let x = 36; x < 268; x += 22) b += `<path d="M${x} 116 q6 -4 12 0" stroke="#D9ECF5" stroke-width="2" fill="none" opacity="0.8"/>`;
    // vapur
    b += `<path d="M42 100 L258 100 L246 120 L60 120 Z" fill="#F4F4F0" stroke="#2B2B2B" stroke-width="1.5"/>`;
    b += `<path d="M50 112 L252 112 L246 120 L60 120 Z" fill="#1E1E1E"/><path d="M48 110 L254 110" stroke="#B23A2E" stroke-width="2"/>`;
    b += `<rect x="66" y="78" width="168" height="22" fill="#F4F4F0" stroke="#2B2B2B" stroke-width="1.5"/>`;
    for (let x = 74; x < 228; x += 12) b += `<rect x="${x}" y="84" width="7" height="8" rx="1.5" fill="#2E4F7A"/>`;
    b += `<rect x="94" y="62" width="112" height="16" fill="#F4F4F0" stroke="#2B2B2B" stroke-width="1.5"/>`;
    for (let x = 100; x < 202; x += 11) b += `<rect x="${x}" y="66" width="6" height="7" rx="1.5" fill="#2E4F7A"/>`;
    b += `<rect x="196" y="50" width="30" height="14" fill="#F4F4F0" stroke="#2B2B2B" stroke-width="1.5"/><rect x="200" y="53" width="22" height="6" fill="#2E4F7A"/>`;
    b += `<path d="M62 78 L238 78 M88 62 L212 62" stroke="#2B2B2B" stroke-width="1.5"/>`;
    for (let x = 70; x < 234; x += 8) b += `<line x1="${x}" y1="73" x2="${x}" y2="78" stroke="#2B2B2B" stroke-width="1"/>`;
    // baca ve duman
    b += `<rect x="140" y="30" width="20" height="32" fill="#EFE6D0" stroke="#2B2B2B" stroke-width="1.5"/>`;
    b += `<rect x="140" y="30" width="20" height="8" fill="#1E1E1E"/><rect x="140" y="44" width="20" height="4" fill="#B23A2E"/>`;
    b += `<circle cx="146" cy="22" r="6" fill="#DDE3E8" opacity="0.8"/><circle cx="136" cy="16" r="5" fill="#DDE3E8" opacity="0.6"/>`;
    // direkler ve bayrak
    b += `<path d="M236 40 L236 100 M64 52 L64 100" stroke="#2B2B2B" stroke-width="2"/>`;
    b += `<path d="M236 40 L250 44 L236 48 Z" fill="#C0392B"/>`;
    // cam kutu
    b += `<rect x="24" y="12" width="252" height="114" fill="url(#gl)" stroke="#C9D6DD" stroke-width="3"/>`;
    b += `<rect x="20" y="6" width="260" height="8" fill="#3B2414"/>`;
    b += `<path d="M44 16 L74 16 L36 122 L28 122 L28 50 Z" fill="#FFF" opacity="0.14"/>`;
    return svg(300, 190, b, defs);
  };

  /** Espresso makinesi: krom, basınç göstergeli, iki gruplu; boyalı küçük dolabın üstünde (200 x 290). */
  A.espresso = function () {
    const defs = goldDefs + lin('chr', ['#8E979E', '#F2F5F7', '#B9C1C7', '#7D868D']) + lin('cab', ['#2F6F6A', '#3E8A84', '#2A625E']);
    let b = shadow(100, 286, 96, 5);
    // dolap
    b += `<rect x="14" y="172" width="172" height="118" fill="url(#cab)" stroke="#1E4A46" stroke-width="2"/>`;
    b += `<rect x="24" y="184" width="72" height="96" rx="3" fill="none" stroke="#1E4A46" stroke-width="3"/><rect x="104" y="184" width="72" height="96" rx="3" fill="none" stroke="#1E4A46" stroke-width="3"/>`;
    b += `<circle cx="88" cy="232" r="4" fill="url(#gold)"/><circle cx="112" cy="232" r="4" fill="url(#gold)"/>`;
    b += `<rect x="6" y="160" width="188" height="14" rx="2" fill="#8C5A33"/>`;
    // makine gövdesi
    b += `<rect x="28" y="60" width="144" height="100" rx="10" fill="url(#chr)" stroke="#5E666C" stroke-width="2"/>`;
    b += `<rect x="28" y="60" width="144" height="14" rx="6" fill="#B23A2E"/>`;
    b += `<rect x="40" y="148" width="120" height="10" rx="2" fill="#4A5056"/>`;
    for (let x = 46; x < 156; x += 8) b += `<line x1="${x}" y1="149" x2="${x}" y2="157" stroke="#22262B" stroke-width="2"/>`;
    // üstte fincanlar
    for (const x of [56, 86, 116, 146]) {
      b += `<path d="M${x - 9} 58 L${x + 9} 58 L${x + 7} 44 L${x - 7} 44 Z" fill="#F7F3EA" stroke="#C9C1B0" stroke-width="1"/>`;
    }
    // basınç göstergesi ve marka
    b += `<circle cx="100" cy="96" r="16" fill="#5E666C"/><circle cx="100" cy="96" r="12" fill="#FBF8F0"/>`;
    b += `<path d="M90 101 A11 11 0 0 1 110 101" stroke="#B23A2E" stroke-width="2.5" fill="none"/><path d="M100 96 L107 89" stroke="#1E1E1E" stroke-width="2"/>`;
    // gruplar, portafiltreler, fincan ve akan kahve
    for (const [x, dir] of [[62, -1], [138, 1]]) {
      b += `<path d="M${x - 12} 112 L${x + 12} 112 L${x + 8} 126 L${x - 8} 126 Z" fill="#5E666C"/>`;
      b += `<rect x="${x - 10}" y="126" width="20" height="6" rx="2" fill="#22262B"/>`;
      b += `<path d="M${x + dir * 8} 129 L${x + dir * 30} 133" stroke="#1E1E1E" stroke-width="6" stroke-linecap="round"/>`;
      b += `<line x1="${x}" y1="132" x2="${x}" y2="140" stroke="#5A3418" stroke-width="2"/>`;
      b += `<path d="M${x - 8} 140 L${x + 8} 140 L${x + 6} 148 L${x - 6} 148 Z" fill="#F7F3EA"/>`;
    }
    // buhar çubuğu
    b += `<path d="M172 92 L182 92 L184 140" stroke="url(#chr)" stroke-width="5" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M178 140 q8 -10 0 -20" stroke="#FFF" stroke-width="2" fill="none" opacity="0.4"/>`;
    // fincanlardan buhar
    b += `<path d="M84 38 q6 -8 0 -16 q-6 -8 0 -16 M116 38 q6 -8 0 -16" stroke="#FFF" stroke-width="2.5" fill="none" opacity="0.45"/>`;
    b += `<path d="M38 72 L160 72" stroke="#FFF" stroke-width="3" opacity="0.35"/>`;
    return svg(200, 290, b, defs);
  };

  /** Bronz boğa heykelciği: başını eğmiş hamle eden boğa, mermer kaide üstünde (195 x 300). */
  A.boga = function () {
    const defs = goldDefs + lin('brz', ['#4A2F18', '#B98A4E', '#6B4A2A', '#3A2412'], 1, 1) + lin('mar', ['#3E4A48', '#5E6B68', '#3A4442']);
    let b = shadow(98, 296, 84, 5);
    // kaide
    b += `<rect x="20" y="280" width="155" height="20" rx="3" fill="#2E3836"/>`;
    b += `<rect x="34" y="172" width="127" height="110" fill="url(#mar)"/>`;
    b += `<path d="M44 190 Q70 210 60 240 M130 186 Q118 220 140 262" stroke="#8A9896" stroke-width="1.5" fill="none" opacity="0.6"/>`;
    b += `<rect x="22" y="158" width="151" height="16" rx="3" fill="#4A5654"/>`;
    b += `<rect x="58" y="214" width="80" height="22" rx="2" fill="url(#gold)"/>`;
    b += `<text x="98" y="229" text-anchor="middle" ${FONT} font-size="10" font-weight="bold" fill="#4A3410" letter-spacing="1">KADIKÖY</text>`;
    // boğa (sola doğru hamle eder: baş eğik, boynuzlar ileride, kuyruk havada)
    b += `<path d="M172 86 Q192 74 188 52" stroke="#6B4A2A" stroke-width="5" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M188 52 Q196 44 190 36 Q182 44 188 52 Z" fill="#4A2F18"/>`;
    // arkadaki bacaklar (koyu)
    b += `<path d="M138 124 L142 158 L154 158 L152 126 Z" fill="#3A2412"/>`;
    b += `<path d="M84 124 L78 158 L90 158 L98 128 Z" fill="#3A2412"/>`;
    // gövde: omuzda kambur, kalın göğüs
    b += `<path d="M54 92 C56 66 74 48 100 50 C126 52 154 60 170 72 C182 82 184 102 178 118 C174 128 164 134 150 134 C132 138 110 138 92 134 C76 130 62 120 56 108 Z" fill="url(#brz)"/>`;
    // ön ve arka bacaklar (önde)
    b += `<path d="M70 112 L40 144 L38 158 L52 158 L54 148 L88 122 Z" fill="url(#brz)"/>`;
    b += `<path d="M156 110 C170 118 172 134 168 158 L156 158 L154 138 C150 132 146 126 146 120 Z" fill="url(#brz)"/>`;
    b += `<path d="M36 156 L54 156 L54 160 L36 160 Z M154 156 L170 156 L170 160 L154 160 Z" fill="#2A1A0C"/>`;
    // baş: alçakta, geniş alın
    b += `<path d="M66 80 C52 78 36 86 28 100 C22 112 20 126 26 134 C32 142 46 140 54 132 C64 122 72 108 74 94 Z" fill="url(#brz)"/>`;
    b += `<ellipse cx="30" cy="130" rx="10" ry="8" fill="#5A3A1E"/><ellipse cx="26" cy="130" rx="2.2" ry="1.6" fill="#1E1208"/><ellipse cx="34" cy="132" rx="2.2" ry="1.6" fill="#1E1208"/>`;
    b += `<path d="M44 104 Q50 100 54 106" stroke="#1E1208" stroke-width="2.5" fill="none" stroke-linecap="round"/>`;
    // kulak ve boynuzlar
    b += `<path d="M62 86 Q74 80 78 88 Q70 92 62 90 Z" fill="#6B4A2A"/>`;
    b += `<path d="M44 90 C32 84 24 72 28 56 C34 70 44 78 56 84 Z" fill="#E2C48A" stroke="#8A6A3A" stroke-width="1"/>`;
    b += `<path d="M58 84 C54 70 60 58 72 52 C68 64 68 74 68 84 Z" fill="#D4B47A" stroke="#8A6A3A" stroke-width="1"/>`;
    // kas parlaklıkları
    b += `<path d="M74 62 C94 50 124 54 148 64" stroke="#F0C88A" stroke-width="3.5" fill="none" opacity="0.55" stroke-linecap="round"/>`;
    b += `<path d="M150 82 C164 92 166 108 160 118 M96 98 C104 110 104 120 98 128" stroke="#F0C88A" stroke-width="2.5" fill="none" opacity="0.4" stroke-linecap="round"/>`;
    return svg(195, 300, b, defs);
  };

  /** Şifreli duvar kasası: duvara gömülü, tuş takımlı ve yeşil ekranlı çelik kapı (180 x 220). */
  A.sifreli_kasa = function () {
    const defs = lin('brs', ['#8A9299', '#D3D8DC', '#A3ABB2', '#7E868D'], 1, 1);
    let b = `<rect x="2" y="2" width="176" height="216" rx="8" fill="#000" opacity="0.35"/>`;
    b += `<rect x="4" y="4" width="172" height="212" rx="8" fill="#3A3F45" stroke="#1E2226" stroke-width="3"/>`;
    b += `<rect x="14" y="14" width="152" height="192" rx="6" fill="#16191C"/>`;
    b += `<rect x="18" y="18" width="144" height="184" rx="6" fill="url(#brs)" stroke="#5E666C" stroke-width="2"/>`;
    for (let y = 26; y < 198; y += 6) b += `<line x1="22" y1="${y}" x2="158" y2="${y}" stroke="#FFF" stroke-width="0.8" opacity="0.12"/>`;
    // menteşeler
    b += `<rect x="12" y="44" width="8" height="26" rx="2" fill="#5E666C"/><rect x="12" y="150" width="8" height="26" rx="2" fill="#5E666C"/>`;
    // tuş takımı ve ekran
    b += `<rect x="36" y="44" width="66" height="104" rx="7" fill="#1A1D21" stroke="#0E1012" stroke-width="2"/>`;
    b += `<rect x="42" y="50" width="54" height="18" rx="3" fill="#0F2A1A"/>`;
    b += `<text x="69" y="64" text-anchor="middle" ${FONT} font-size="14" font-weight="bold" fill="#4CFF8A" letter-spacing="3">****</text>`;
    const keys = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '*', '0', '#'];
    keys.forEach((k, i) => {
      const x = 44 + (i % 3) * 17, y = 74 + Math.floor(i / 3) * 18;
      b += `<rect x="${x}" y="${y}" width="14" height="14" rx="3" fill="#4A5056"/>`;
      b += `<text x="${x + 7}" y="${y + 10.5}" text-anchor="middle" ${FONT} font-size="9" font-weight="bold" fill="#E8ECEF">${k}</text>`;
    });
    // ışık ve kol
    b += `<circle cx="128" cy="56" r="6" fill="#4CFF8A" opacity="0.35"/><circle cx="128" cy="56" r="3.5" fill="#4CFF8A"/>`;
    b += `<circle cx="128" cy="110" r="16" fill="#5E666C"/><circle cx="128" cy="110" r="12" fill="url(#brs)"/>`;
    b += `<rect x="122" y="110" width="12" height="54" rx="6" fill="url(#brs)" stroke="#5E666C" stroke-width="1.5"/>`;
    b += `<path d="M28 26 L90 24" stroke="#FFF" stroke-width="4" opacity="0.25" stroke-linecap="round"/>`;
    return svg(180, 220, b, defs);
  };

  // ==================================================================
  //  Bağdat Caddesi: modern şıklık
  // ==================================================================

  /** Makaron ikramlığı: mermer bistro masada cam fanus altında katlı makaronlar ve çikolata kutusu (180 x 250). */
  A.makaron = function () {
    const defs = goldDefs + lin('mrb', ['#F7F4EF', '#E6E1D8', '#F7F4EF'], 0, 1) +
      '<linearGradient id="dome" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#FFF" stop-opacity="0.35"/><stop offset="0.3" stop-color="#FFF" stop-opacity="0.05"/><stop offset="0.8" stop-color="#FFF" stop-opacity="0.08"/><stop offset="1" stop-color="#FFF" stop-opacity="0.3"/></linearGradient>';
    let b = shadow(90, 246, 50, 4);
    // ayak
    b += `<rect x="86" y="150" width="8" height="86" fill="url(#gold)"/>`;
    b += `<path d="M90 230 L56 246 M90 230 L124 246 M90 230 L90 248" stroke="url(#gold)" stroke-width="5" stroke-linecap="round"/>`;
    // mermer tabla
    b += `<ellipse cx="90" cy="146" rx="84" ry="10" fill="#CFC8BC"/><ellipse cx="90" cy="140" rx="84" ry="12" fill="url(#mrb)" stroke="#D8D2C8" stroke-width="1.5"/>`;
    b += `<path d="M30 140 Q60 134 80 142 M110 136 Q130 144 150 138" stroke="#B9B2A6" stroke-width="1" fill="none"/>`;
    // pasta standı
    b += `<rect x="87" y="118" width="6" height="18" fill="url(#gold)"/><ellipse cx="90" cy="136" rx="16" ry="3" fill="url(#gold)"/>`;
    b += `<ellipse cx="90" cy="118" rx="50" ry="6" fill="#FBF8F2" stroke="#C9A24A" stroke-width="1.5"/>`;
    const mac = (x, y, c) => `<ellipse cx="${x}" cy="${y + 4}" rx="8" ry="3.4" fill="${c}"/><rect x="${x - 7.5}" y="${y}" width="15" height="2.6" fill="#FFF6E8"/>` +
      `<ellipse cx="${x}" cy="${y - 1}" rx="8" ry="3.4" fill="${c}"/><ellipse cx="${x - 2}" cy="${y - 2}" rx="3" ry="1" fill="#FFF" opacity="0.5"/>`;
    const cols = ['#F7A1C4', '#A8E6CF', '#C3B1E1', '#FFE08A', '#8B5A3C'];
    for (let i = 0; i < 5; i++) b += mac(56 + i * 17, 109, cols[i]);
    for (let i = 0; i < 4; i++) b += mac(64 + i * 17, 99, cols[(i + 2) % 5]);
    for (let i = 0; i < 3; i++) b += mac(73 + i * 17, 89, cols[(i + 4) % 5]);
    b += mac(90, 79, cols[0]);
    // cam fanus
    b += `<path d="M38 120 Q38 46 90 40 Q142 46 142 120 Z" fill="url(#dome)" stroke="#DDE8EE" stroke-width="2"/>`;
    b += `<circle cx="90" cy="36" r="6" fill="url(#gold)"/>`;
    b += `<path d="M50 104 Q50 64 76 52" stroke="#FFF" stroke-width="4" fill="none" opacity="0.5" stroke-linecap="round"/>`;
    // çikolata kutusu
    b += `<rect x="144" y="122" width="30" height="16" rx="2" fill="#5A2A1A"/><rect x="144" y="118" width="30" height="6" rx="2" fill="#6E3424"/>`;
    b += `<rect x="156" y="118" width="6" height="20" fill="url(#gold)"/><path d="M159 118 q-8 -8 -10 0 M159 118 q8 -8 10 0" stroke="url(#gold)" stroke-width="2.5" fill="none"/>`;
    return svg(180, 250, b, defs);
  };

  /** Akvaryum: ışıklı kapaklı büyük tank, renkli balıklar, mercan ve yosun; altta ceviz dolap (240 x 660). */
  A.akvaryum = function () {
    const defs = goldDefs + lin('water', ['#8EE0F0', '#3FA4C8', '#1C5F8A'], 0, 1) + lin('wal', ['#4A2C18', '#6B4226', '#4A2C18']) +
      '<linearGradient id="beam" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.25"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></linearGradient>' +
      '<clipPath id="tank"><rect x="18" y="48" width="204" height="276"/></clipPath>';
    let b = '';
    // dolap
    b += `<rect x="8" y="330" width="224" height="330" fill="url(#wal)" stroke="#2A1608" stroke-width="2"/>`;
    b += `<rect x="20" y="346" width="96" height="300" rx="3" fill="none" stroke="#2A1608" stroke-width="3"/><rect x="124" y="346" width="96" height="300" rx="3" fill="none" stroke="#2A1608" stroke-width="3"/>`;
    b += `<rect x="104" y="470" width="6" height="40" rx="3" fill="url(#gold)"/><rect x="130" y="470" width="6" height="40" rx="3" fill="url(#gold)"/>`;
    b += `<rect x="4" y="322" width="232" height="12" rx="2" fill="#2A1608"/>`;
    // tank
    let t = `<rect x="18" y="48" width="204" height="276" fill="url(#water)"/>`;
    for (const x of [40, 110, 180]) t += `<path d="M${x - 16} 48 L${x + 16} 48 L${x + 40} 324 L${x - 40} 324 Z" fill="url(#beam)"/>`;
    // kum ve taşlar
    t += `<path d="M18 300 Q60 288 110 298 Q160 308 222 292 L222 324 L18 324 Z" fill="#E8D3A0"/>`;
    t += `<ellipse cx="60" cy="300" rx="22" ry="12" fill="#7A8088"/><ellipse cx="176" cy="296" rx="16" ry="9" fill="#8A9096"/>`;
    // yosunlar ve mercan
    for (const [x, h, c] of [[32, 120, '#2E8B57'], [44, 160, '#3CB371'], [196, 140, '#2E8B57'], [208, 100, '#3CB371'], [130, 80, '#3A9D5D']]) {
      t += `<path d="M${x} 304 Q${x - 12} ${304 - h * 0.35} ${x} ${304 - h * 0.6} Q${x + 12} ${304 - h * 0.8} ${x} ${304 - h}" stroke="${c}" stroke-width="7" fill="none" stroke-linecap="round"/>`;
    }
    t += `<path d="M100 300 L98 268 M98 284 L86 266 M98 276 L112 258 M112 258 L118 248 M86 266 L80 256" stroke="#F46A7E" stroke-width="6" fill="none" stroke-linecap="round"/>`;
    // balıklar
    const fish = (x, y, s, body, fin, dir, stripes) => {
      let f = `<g transform="translate(${x} ${y}) scale(${dir * s} ${s})">`;
      f += `<path d="M-14 0 L-24 -9 L-24 9 Z" fill="${fin}"/>`;
      f += `<ellipse cx="0" cy="0" rx="16" ry="9" fill="${body}"/>`;
      if (stripes) f += `<path d="M-4 -8 Q-1 0 -4 8 M6 -7 Q9 0 6 7" stroke="#FFF" stroke-width="3" fill="none"/>`;
      f += `<circle cx="9" cy="-2" r="2" fill="#1A1A1A"/><path d="M-2 -8 Q4 -15 8 -8" fill="${fin}"/>`;
      return f + '</g>';
    };
    t += fish(70, 120, 1.3, '#FF7A1A', '#E05A0A', 1, true);
    t += fish(160, 170, 1.4, '#1F5FD6', '#F5D33C', -1, false);
    t += fish(90, 220, 1.1, '#F5D33C', '#E8B820', -1, false);
    t += fish(176, 96, 0.8, '#FF7A1A', '#E05A0A', -1, true);
    t += fish(140, 250, 0.7, '#5FD3F5', '#E84393', 1, false);
    // kabarcıklar
    for (const [x, y, r] of [[190, 260, 4], [186, 230, 3], [194, 200, 5], [188, 160, 3], [196, 120, 4], [190, 84, 3]]) t += `<circle cx="${x}" cy="${y}" r="${r}" fill="none" stroke="#FFF" stroke-width="1.5" opacity="0.7"/>`;
    b += `<g clip-path="url(#tank)">${t}</g>`;
    b += `<path d="M30 60 L70 60 L30 200 Z" fill="#FFF" opacity="0.12"/>`;
    b += `<rect x="18" y="48" width="204" height="276" fill="none" stroke="#1A1A1A" stroke-width="6"/>`;
    // ışıklı kapak
    b += `<rect x="12" y="26" width="216" height="24" rx="4" fill="#1E1E22"/><rect x="24" y="44" width="192" height="4" fill="#FFF4C8"/>`;
    return svg(240, 660, b, defs);
  };

  /** Parmak izli kasa: grafit gövdeli modern kasa, mavi parlayan parmak izi okuyucu (150 x 168). */
  A.parmak_kasa = function () {
    const defs = lin('gra', ['#565C64', '#2C3036'], 1, 1) +
      '<filter id="glow" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="3" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>';
    let b = shadow(75, 164, 68, 5);
    b += `<rect x="20" y="154" width="18" height="12" rx="2" fill="#1A1A1A"/><rect x="112" y="154" width="18" height="12" rx="2" fill="#1A1A1A"/>`;
    b += `<rect x="8" y="8" width="134" height="150" rx="12" fill="url(#gra)" stroke="#16181B" stroke-width="3"/>`;
    b += `<rect x="18" y="18" width="114" height="130" rx="8" fill="#3A3F46" stroke="#C9CED3" stroke-width="2"/>`;
    // parmak izi okuyucu
    b += `<rect x="42" y="42" width="56" height="58" rx="10" fill="#0E1620" stroke="#2C3E50" stroke-width="2"/>`;
    let fp = '';
    for (let i = 0; i < 5; i++) {
      const r = 5 + i * 4.2;
      fp += `<path d="M${f1(70 - r)} ${f1(74 + r * 0.3)} A${f1(r)} ${f1(r * 1.15)} 0 0 1 ${f1(70 + r)} ${f1(74 + r * 0.3)}" stroke="#4FC3F7" stroke-width="2" fill="none" stroke-linecap="round"/>`;
    }
    fp += `<path d="M64 80 Q70 70 76 80 L76 90" stroke="#4FC3F7" stroke-width="2" fill="none" stroke-linecap="round"/>`;
    b += `<g filter="url(#glow)">${fp}</g>`;
    b += `<rect x="48" y="110" width="44" height="4" rx="2" fill="#4FC3F7" filter="url(#glow)"/>`;
    // kol
    b += `<rect x="112" y="48" width="8" height="64" rx="4" fill="#C9CED3"/><rect x="108" y="56" width="6" height="6" fill="#8A9299"/><rect x="108" y="98" width="6" height="6" fill="#8A9299"/>`;
    b += `<path d="M24 24 L90 22" stroke="#FFF" stroke-width="3" opacity="0.2" stroke-linecap="round"/>`;
    return svg(150, 168, b, defs);
  };

  // ==================================================================
  //  Nişantaşı: lüks butik
  // ==================================================================

  /** Usta saatçi büstü: göz lupalı, sakallı mermer büst; yivli mermer sütun üstünde (190 x 660). */
  A.bust = function () {
    const m = '#F1EEE8', ms = '#CFC8BC', md = '#B5AD9F';
    const defs = goldDefs + lin('col', ['#C9C4BA', '#F4F1EC', '#D8D3CA', '#B9B3A8']) + lin('head', ['#D9D3C8', '#F6F3EE', '#D2CBBF']);
    let b = '';
    // sütun
    b += `<rect x="20" y="630" width="150" height="30" fill="#B9B3A8"/><rect x="30" y="604" width="130" height="28" fill="url(#col)"/>`;
    b += `<rect x="42" y="232" width="106" height="374" fill="url(#col)"/>`;
    for (let x = 52; x < 146; x += 12) b += `<line x1="${x}" y1="238" x2="${x}" y2="600" stroke="${md}" stroke-width="2.5" opacity="0.55"/>`;
    b += `<path d="M60 300 Q80 340 66 380 Q58 420 80 470 M120 260 Q110 320 128 360" stroke="#A8A196" stroke-width="1.2" fill="none" opacity="0.6"/>`;
    b += `<rect x="24" y="212" width="142" height="22" rx="3" fill="url(#col)" stroke="${md}" stroke-width="1.5"/>`;
    b += `<circle cx="30" cy="224" r="12" fill="url(#col)" stroke="${md}" stroke-width="1.5"/><circle cx="30" cy="224" r="5" fill="none" stroke="${md}" stroke-width="1.5"/>`;
    b += `<circle cx="160" cy="224" r="12" fill="url(#col)" stroke="${md}" stroke-width="1.5"/><circle cx="160" cy="224" r="5" fill="none" stroke="${md}" stroke-width="1.5"/>`;
    b += `<rect x="62" y="300" width="66" height="24" rx="2" fill="url(#gold)"/>`;
    b += `<text x="95" y="317" text-anchor="middle" ${SERIF} font-size="13" font-weight="bold" fill="#4A3410" letter-spacing="2">USTA</text>`;
    // büst kaidesi
    b += `<rect x="58" y="196" width="74" height="18" rx="2" fill="url(#col)" stroke="${md}" stroke-width="1"/>`;
    // omuzlar ve göğüs
    b += `<path d="M18 198 Q22 150 66 138 L124 138 Q168 150 172 198 Z" fill="url(#head)"/>`;
    b += `<path d="M66 140 Q95 176 124 140" stroke="${ms}" stroke-width="3" fill="none"/>`;
    b += `<path d="M40 160 Q44 180 40 196 M150 160 Q146 180 150 196" stroke="${ms}" stroke-width="2" fill="none"/>`;
    // boyun ve baş
    b += `<rect x="78" y="112" width="34" height="32" fill="${ms}"/>`;
    b += `<ellipse cx="95" cy="80" rx="38" ry="46" fill="url(#head)"/>`;
    b += `<ellipse cx="57" cy="84" rx="6" ry="11" fill="${ms}"/><ellipse cx="133" cy="84" rx="6" ry="11" fill="${ms}"/>`;
    // saç
    b += `<path d="M57 70 Q56 32 95 30 Q134 32 133 70 Q126 48 110 46 Q95 54 80 46 Q64 48 57 70 Z" fill="${ms}"/>`;
    for (const [x, y] of [[70, 40], [86, 34], [104, 34], [120, 40]]) b += `<path d="M${x - 6} ${y + 4} q6 -8 12 0" stroke="${md}" stroke-width="1.5" fill="none"/>`;
    // kaşlar, gözler, burun
    b += `<path d="M72 70 Q80 64 88 70 M102 70 Q110 64 118 70" stroke="${md}" stroke-width="3" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M74 80 Q80 76 86 80 M104 80 Q110 76 116 80" stroke="${md}" stroke-width="2" fill="none"/>`;
    b += `<path d="M95 78 L90 100 Q95 104 100 100" stroke="${md}" stroke-width="2" fill="none"/>`;
    // bıyık ve sakal
    b += `<path d="M78 112 Q86 102 95 108 Q104 102 112 112 Q104 108 95 112 Q86 108 78 112 Z" fill="${ms}"/>`;
    b += `<path d="M64 98 Q66 140 95 146 Q124 140 126 98 Q120 120 112 114 Q104 124 95 122 Q86 124 78 114 Q70 120 64 98 Z" fill="${ms}"/>`;
    for (const x of [78, 88, 100, 110]) b += `<path d="M${x} 122 q2 8 0 16" stroke="${md}" stroke-width="1.2" fill="none"/>`;
    // göz lupası (altın) ve zinciri
    b += `<circle cx="110" cy="80" r="11" fill="#E8F2F6" opacity="0.5" stroke="url(#gold)" stroke-width="4"/>`;
    b += `<path d="M120 86 Q140 120 128 160 Q122 178 108 184" stroke="url(#gold)" stroke-width="2" fill="none" stroke-dasharray="3 2"/>`;
    b += `<path d="M70 50 Q80 40 96 40" stroke="#FFF" stroke-width="4" fill="none" opacity="0.5" stroke-linecap="round"/>`;
    return svg(190, 660, b, defs);
  };

  /** Saat kurma dolabı: siyah lake, altın pervazlı, camlı; içinde dönen yastıklarda sekiz saat (320 x 250). */
  A.kurma_dolabi = function () {
    const defs = goldDefs + lin('lac', ['#14141A', '#2E2E38', '#14141A']) +
      '<radialGradient id="vel" cx="0.5" cy="0.4" r="0.7"><stop offset="0" stop-color="#7A2236"/><stop offset="1" stop-color="#3E0F1C"/></radialGradient>' +
      '<linearGradient id="gl" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.2"/><stop offset="0.5" stop-color="#FFF" stop-opacity="0.02"/><stop offset="1" stop-color="#FFF" stop-opacity="0.1"/></linearGradient>';
    let b = `<rect x="14" y="18" width="304" height="232" rx="8" fill="#000" opacity="0.35"/>`;
    b += `<rect x="8" y="12" width="304" height="230" rx="8" fill="url(#lac)" stroke="url(#gold)" stroke-width="4"/>`;
    b += `<rect x="4" y="2" width="312" height="14" rx="3" fill="url(#gold)"/>`;
    const watchCols = [['#D4AF37', '#F5F0E1'], ['#C0C6CC', '#1E2A44'], ['#C0C6CC', '#F5F5F5'], ['#B76E79', '#F5F0E1'],
      ['#D4AF37', '#14141A'], ['#C0C6CC', '#2E5E4A'], ['#D4AF37', '#1E3C9A'], ['#C0C6CC', '#14141A']];
    let k = 0;
    for (const dx of [22, 162]) {
      b += `<rect x="${dx}" y="28" width="136" height="196" rx="4" fill="url(#vel)"/>`;
      for (const cy of [76, 172]) for (const cx of [dx + 36, dx + 100]) {
        const [cc, dc] = watchCols[k++];
        b += `<rect x="${cx - 28}" y="${cy - 34}" width="56" height="68" rx="6" fill="#2A0A14" stroke="url(#gold)" stroke-width="1.5"/>`;
        b += `<rect x="${cx - 24}" y="${cy - 30}" width="48" height="3" fill="#6FC3FF" opacity="0.8"/>`;
        b += `<ellipse cx="${cx}" cy="${cy + 4}" rx="19" ry="22" fill="#EFE4CF"/>`;
        b += `<rect x="${cx - 9}" y="${cy - 18}" width="18" height="44" rx="4" fill="#3B2A22"/>`;
        b += `<circle cx="${cx}" cy="${cy + 4}" r="11" fill="${cc}"/><circle cx="${cx}" cy="${cy + 4}" r="8" fill="${dc}"/>`;
        b += `<path d="M${cx} ${cy + 4} L${cx} ${cy - 1} M${cx} ${cy + 4} L${cx + 4} ${cy + 6}" stroke="${dc === '#F5F0E1' || dc === '#F5F5F5' ? '#1A1A1A' : '#F5F0E1'}" stroke-width="1.4"/>`;
        // dönüş okları
        b += `<path d="M${cx - 22} ${cy - 6} A24 26 0 0 1 ${cx - 6} ${cy - 22}" stroke="url(#gold)" stroke-width="2" fill="none" opacity="0.85"/>`;
        b += `<path d="M${cx - 6} ${cy - 22} l-6 -2 l2 6 Z" fill="#D4AF37"/>`;
      }
      b += `<rect x="${dx}" y="28" width="136" height="196" rx="4" fill="url(#gl)" stroke="url(#gold)" stroke-width="3"/>`;
      b += `<path d="M${dx + 12} 34 L${dx + 40} 34 L${dx + 8} 140 L${dx + 4} 140 L${dx + 4} 60 Z" fill="#FFF" opacity="0.1"/>`;
    }
    // kulplar
    b += `<rect x="150" y="104" width="5" height="44" rx="2.5" fill="url(#gold)"/><rect x="165" y="104" width="5" height="44" rx="2.5" fill="url(#gold)"/>`;
    b += `<rect x="8" y="230" width="304" height="12" fill="url(#gold)"/>`;
    return svg(320, 250, b, defs);
  };

  /** Kuyruklu piyano: kapağı açık, notalığında nota kâğıdı, altın teller görünür (430 x 340). */
  A.piyano = function () {
    const defs = goldDefs + lin('blk', ['#3A3A44', '#0E0E12'], 0, 1) +
      '<linearGradient id="lid" x1="0" y1="1" x2="1" y2="0"><stop offset="0" stop-color="#0E0E12"/><stop offset="0.6" stop-color="#2E2E38"/><stop offset="1" stop-color="#5A5A66"/></linearGradient>';
    let b = shadow(220, 330, 200, 8);
    // bacaklar
    for (const x of [64, 250, 384]) {
      b += `<path d="M${x - 9} 206 L${x + 9} 206 L${x + 5} 318 L${x - 5} 318 Z" fill="url(#blk)"/>`;
      b += `<rect x="${x - 7}" y="316" width="14" height="8" rx="3" fill="url(#gold)"/>`;
    }
    // pedal lirı
    b += `<path d="M140 210 L136 296 L176 296 L172 210" stroke="#1A1A20" stroke-width="7" fill="none"/>`;
    b += `<rect x="130" y="294" width="52" height="8" rx="2" fill="#1A1A20"/>`;
    for (const x of [140, 152, 164]) b += `<rect x="${x}" y="302" width="8" height="10" rx="2" fill="url(#gold)"/>`;
    // gövde
    b += `<path d="M20 158 L300 158 Q420 158 420 192 Q420 214 388 214 L20 214 Z" fill="url(#blk)"/>`;
    b += `<path d="M22 162 L300 162 Q414 162 416 190" stroke="#6A6A78" stroke-width="2" fill="none" opacity="0.7"/>`;
    // açık kapak ve görünen altın teller
    b += `<path d="M130 156 L398 166 L360 146 L150 140 Z" fill="#C9A24A"/>`;
    for (let i = 0; i < 14; i++) b += `<line x1="${150 + i * 16}" y1="${141 + i * 0.4}" x2="${136 + i * 19}" y2="${156 + i * 0.7}" stroke="#8E6B1F" stroke-width="1.2"/>`;
    b += `<path d="M116 156 L404 166 L176 24 Q140 30 116 156 Z" fill="url(#lid)" stroke="#0A0A0E" stroke-width="2"/>`;
    b += `<path d="M330 164 L262 76" stroke="#1A1A20" stroke-width="5" stroke-linecap="round"/>`;
    b += `<path d="M180 40 Q150 80 134 150" stroke="#FFF" stroke-width="3" opacity="0.18" fill="none"/>`;
    // klavye
    b += `<rect x="4" y="150" width="120" height="30" rx="2" fill="#0E0E12"/>`;
    b += `<rect x="12" y="156" width="104" height="20" fill="#F7F5EF"/>`;
    for (let x = 12; x <= 116; x += 6.5) b += `<line x1="${f1(x)}" y1="156" x2="${f1(x)}" y2="176" stroke="#B9B4A8" stroke-width="1"/>`;
    const blackKeys = [1, 2, 4, 5, 6, 8, 9, 11, 12, 13, 15];
    for (const k of blackKeys) b += `<rect x="${f1(12 + k * 6.5 - 2)}" y="156" width="4" height="12" fill="#14141A"/>`;
    // notalık ve nota kâğıdı
    b += `<path d="M30 150 L104 150 L112 106 L40 106 Z" fill="#14141A"/>`;
    b += `<path d="M44 146 L98 146 L104 112 L50 112 Z" fill="#F7F3EA"/>`;
    for (const y of [120, 130, 140]) b += `<path d="M${50 - (y - 112) * 0.18} ${y} L${103 - (y - 112) * 0.18} ${y}" stroke="#9A8F78" stroke-width="1"/>`;
    for (const [x, y] of [[60, 120], [72, 130], [86, 120], [94, 140]]) b += `<circle cx="${x}" cy="${y}" r="2.4" fill="#2B2B2B"/>`;
    // süzülen notalar
    b += `<path d="M330 54 l0 -22 l16 -4 l0 20" stroke="url(#gold)" stroke-width="4" fill="none"/><circle cx="326" cy="54" r="6" fill="#D4AF37"/><circle cx="342" cy="48" r="6" fill="#D4AF37"/>`;
    b += `<path d="M380 96 l0 -18" stroke="#D4AF37" stroke-width="3.5"/><circle cx="376" cy="96" r="5.5" fill="#D4AF37"/><path d="M380 78 q9 3 9 12" stroke="#D4AF37" stroke-width="3" fill="none"/>`;
    return svg(430, 340, b, defs);
  };

  /** Kırmızı halı ve kadife kordon: iki pirinç direk, arasında sarkan bordo kordon ve "ÖZEL" levhası (200 x 190). */
  A.kordon = function () {
    const defs = goldDefs + lin('brass', ['#8E6B1F', '#F3D77A', '#B8902E', '#7A5A18']) +
      lin('carpet', ['#8E1426', '#B81E36'], 0, 1);
    let b = `<path d="M0 190 L18 160 L182 160 L200 190 Z" fill="url(#carpet)"/>`;
    b += `<path d="M10 176 L190 176" stroke="#D4AF37" stroke-width="2" opacity="0.7"/>`;
    for (const x of [30, 170]) {
      b += `<ellipse cx="${x}" cy="176" rx="22" ry="6" fill="#000" opacity="0.3"/>`;
      b += `<path d="M${x - 20} 176 Q${x - 20} 160 ${x} 158 Q${x + 20} 160 ${x + 20} 176 Z" fill="url(#brass)"/>`;
      b += `<rect x="${x - 5}" y="62" width="10" height="100" fill="url(#brass)"/>`;
      b += `<rect x="${x - 8}" y="66" width="16" height="8" rx="3" fill="url(#brass)"/>`;
      b += `<circle cx="${x}" cy="54" r="11" fill="url(#brass)"/><circle cx="${x - 3}" cy="50" r="3.5" fill="#FFF6D0" opacity="0.7"/>`;
    }
    // kadife kordon
    b += `<path d="M34 72 Q100 146 166 72" stroke="#6E0F1E" stroke-width="13" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M34 72 Q100 146 166 72" stroke="#A8182E" stroke-width="9" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M40 74 Q100 140 160 74" stroke="#E0506A" stroke-width="2.5" fill="none" opacity="0.6"/>`;
    for (const x of [36, 164]) b += `<rect x="${x - 6}" y="66" width="12" height="12" rx="3" fill="url(#gold)"/>`;
    // levha
    b += `<path d="M86 108 L92 118 M114 108 L108 118" stroke="#B8902E" stroke-width="2"/>`;
    b += `<rect x="72" y="116" width="56" height="22" rx="4" fill="url(#gold)" stroke="#7A5A18" stroke-width="1.5"/>`;
    b += `<text x="100" y="132" text-anchor="middle" ${SERIF} font-size="12" font-weight="bold" fill="#5A1626" letter-spacing="1.5">ÖZEL</text>`;
    return svg(200, 190, b, defs);
  };

  Object.assign(Art.FURNITURE_ART, A);
})(typeof window !== 'undefined' ? window : globalThis);
