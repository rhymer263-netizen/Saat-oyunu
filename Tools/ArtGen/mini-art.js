// Mini oyunların çizimleri (Art/Mini): saat temizliği, pasta-polisaj, tamir, dükkân temizliği, çatı kovalamacası.
// Yerleşimleri ve oynanışları: Assets/Scripts/Core/Mini. Önizleme: Tests/MiniPreview/README.md
(function (global) {
  'use strict';
  const Art = global.Art, shade = Art.shade;
  const svg = (w, h, body, defs) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}"><defs>${defs || ''}</defs>${body}</svg>`;
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const rnd = n => { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; };
  const f = v => (+v).toFixed(1);
  const lg = (id, a, b, v) => `<linearGradient id="${id}" x1="0" y1="0" x2="${v ? 0 : 1}" y2="${v ? 1 : 0}"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`;
  const lg3 = (id, a, b, c, v) => `<linearGradient id="${id}" x1="0" y1="0" x2="${v ? 0 : 1}" y2="${v ? 1 : 0}"><stop offset="0" stop-color="${a}"/><stop offset="0.5" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`;
  const rg = (id, a, b, cx, cy, r) => `<radialGradient id="${id}" cx="${cx || 0.4}" cy="${cy || 0.35}" r="${r || 0.75}"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></radialGradient>`;
  const rect = (x, y, w, h, fill, r, extra) => `<rect x="${f(x)}" y="${f(y)}" width="${f(w)}" height="${f(h)}" rx="${r || 0}" fill="${fill}" ${extra || ''}/>`;
  const circ = (x, y, r, fill, extra) => `<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${fill}" ${extra || ''}/>`;
  const ell = (x, y, rx, ry, fill, extra) => `<ellipse cx="${f(x)}" cy="${f(y)}" rx="${f(rx)}" ry="${f(ry)}" fill="${fill}" ${extra || ''}/>`;
  const path = (d, fill, extra) => `<path d="${d}" fill="${fill}" ${extra || ''}/>`;
  const line = (d, c, w, extra) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${extra || ''}/>`;
  const pol = (cx, cy, r, a) => [cx + Math.cos(a) * r, cy + Math.sin(a) * r];

  // ================= SAAT TEMİZLİĞİ =================
  function drop() {
    let b = path('M50 12 Q88 16 88 52 Q88 90 50 90 Q12 90 12 52 Q12 16 50 12 Z', '#0A3350', 'opacity="0.28" transform="translate(3 5)"');
    b += path('M50 12 Q88 16 88 52 Q88 90 50 90 Q12 90 12 52 Q12 16 50 12 Z', 'url(#d)', 'stroke="#FFFFFF" stroke-opacity="0.75" stroke-width="3"');
    b += ell(34, 34, 12, 8, '#FFFFFF', 'transform="rotate(-35 34 34)"') + path('M26 66 Q50 88 76 62 Q64 82 48 82 Q34 80 26 66 Z', '#FFFFFF', 'opacity="0.55"');
    return svg(100, 100, b, rg('d', '#BFE9FF70', '#4FB2E6B0', 0.4, 0.35, 0.8));
  }

  // ================= CİLA ÇARKI =================
  function polBench() {
    let b = rect(0, 0, 1000, 1500, 'url(#w)', 36);
    // Delikli alet panosu
    b += rect(30, 30, 940, 900, '#6B4A2E', 24) + rect(38, 38, 924, 884, 'url(#p)', 20);
    for (let y = 0; y < 15; y++) for (let x = 0; x < 16; x++) b += circ(72 + x * 57, 74 + y * 58, 5, '#3B2716', 'opacity="0.55"');
    const sh = (g, x, y, rot) => `<g transform="translate(${x + 7} ${y + 10}) rotate(${rot})" opacity="0.3">${g.replace(/#[0-9A-F]{6}/g, '#1A0E06')}</g><g transform="translate(${x} ${y}) rotate(${rot})">${g}</g>`;
    const plier = line('M0 0 L-14 130', '#C8423A', 20) + line('M0 0 L16 130', '#A8332C', 20) + path('M-16 6 L-6 -70 L0 -72 L0 10 Z', '#9AA3AB') + path('M16 6 L6 -70 L0 -72 L0 10 Z', '#7C858D') + circ(0, 4, 13, '#5A636B') + circ(0, 4, 5, '#D6DCE0');
    const file = rect(-9, -110, 18, 170, '#A7B0B7', 3) + [...Array(16)].map((_, i) => line(`M-7 ${-104 + i * 10} L7 ${-98 + i * 10}`, '#7C858D', 2)).join('') + rect(-14, 56, 28, 92, '#D08A3A', 12) + rect(-8, 62, 6, 78, '#F0B566', 3);
    const loupe = circ(0, 0, 52, '#1F242A') + circ(0, 0, 40, '#7FB4C9') + path('M-28 -14 Q-10 -34 16 -30 Q-10 -20 -20 4 Z', '#FFFFFF', 'opacity="0.7"') + rect(-10, 50, 20, 90, '#1F242A', 8);
    const ham = rect(-8, -20, 16, 170, '#C08A4E', 7) + rect(-52, -56, 104, 42, '#8C959D', 8) + rect(-52, -56, 104, 12, '#C4CBD1', 6);
    b += sh(plier, 118, 190, -8) + sh(file, 868, 190, 4) + sh(loupe, 890, 520, 12) + sh(ham, 116, 520, -6);
    // Tezgâh
    b += rect(0, 930, 1000, 570, 'url(#t)') + rect(0, 930, 1000, 16, '#C98F58') + rect(0, 946, 1000, 26, '#00000040');
    const r = rnd(3);
    for (let i = 0; i < 18; i++) { const y = 975 + r() * 500; b += line(`M0 ${f(y)} Q500 ${f(y + (r() - 0.5) * 26)} 1000 ${f(y + (r() - 0.5) * 20)}`, '#3E2412', 2, 'opacity="0.25"'); }
    b += ell(500, 330, 420, 420, 'url(#l)');
    return svg(1000, 1500, b, lg('w', '#3B2A1E', '#2A1C13', 1) + lg('p', '#A9794C', '#8A5F38', 1) + lg('t', '#8A5530', '#4E2D17', 1) + rg('l', '#FFE7B04D', '#FFE7B000', 0.5, 0.5, 0.5));
  }
  function polWheel() {
    let b = circ(320, 320, 316, '#BFA778') + circ(320, 320, 310, 'url(#f)');
    const r = rnd(5);
    // Kumaş katları: kenar tüyleri ve ışınsal çizgiler
    for (let i = 0; i < 90; i++) { const a = i / 90 * 6.283 + r() * 0.04, p = pol(320, 320, 300 - r() * 6, a), q = pol(320, 320, 150 + r() * 110, a + 0.05); b += line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, i % 3 ? '#CDB88A' : '#FFFAEA', 2.5, 'opacity="0.7"'); }
    for (const R of [280, 236, 192, 148]) b += circ(320, 320, R, 'none', `stroke="#A98F5E" stroke-width="4" stroke-dasharray="16 12"`);
    // Pasta sürülmüş iz (dönüş belli olsun)
    b += line(`M${pol(320, 320, 296, -0.5).map(f).join(' ')} A296 296 0 0 1 ${pol(320, 320, 296, 0.7).map(f).join(' ')}`, '#8E3B2A', 20, 'opacity="0.55"');
    b += line(`M${pol(320, 320, 296, 2.4).map(f).join(' ')} A296 296 0 0 1 ${pol(320, 320, 296, 3.3).map(f).join(' ')}`, '#8E3B2A', 20, 'opacity="0.55"');
    b += circ(320, 320, 100, '#6E1F1A') + circ(320, 320, 92, '#A8332C') + circ(320, 320, 56, '#5E666E') + circ(320, 320, 50, 'url(#m)');
    b += path([0, 1, 2, 3, 4, 5].map(i => (i ? 'L' : 'M') + pol(320, 320, 30, i * Math.PI / 3).map(f).join(' ')).join(' ') + 'Z', '#8A949D') + circ(320, 320, 13, '#3B4148');
    for (let i = 0; i < 4; i++) { const p = pol(320, 320, 74, i * Math.PI / 2 + 0.4); b += circ(p[0], p[1], 7, '#6E1F1A'); }
    return svg(640, 640, b, rg('f', '#FBF3DC', '#E0CFA2', 0.5, 0.5, 0.5) + rg('m', '#EEF2F5', '#97A1AA', 0.35, 0.3, 0.8));
  }
  /** Motorun gövdesi: çarkın önünde durur; mil (500,40). 1000x460 */
  function polMotor() {
    let b = path('M330 40 Q330 0 370 0 L630 0 Q670 0 670 40 L700 300 L300 300 Z', '#00000000');
    b += path('M392 60 Q500 -30 608 60 L664 320 L336 320 Z', 'url(#g)') + path('M392 60 Q500 -30 608 60 L614 90 Q500 8 386 90 Z', '#5FA98C');
    b += circ(500, 66, 44, '#20483B') + circ(500, 66, 34, '#3B4148') + circ(500, 66, 24, '#9AA3AB') + circ(494, 60, 9, '#FFFFFF', 'opacity="0.7"');
    b += rect(170, 300, 660, 160, '#1C3E33', 34) + rect(170, 300, 660, 146, 'url(#g2)', 34) + rect(190, 310, 620, 10, '#8FD0B4', 5, 'opacity="0.6"');
    b += rect(228, 352, 96, 60, '#14251F', 12) + rect(234, 358, 40, 48, '#D9503F', 8) + rect(278, 358, 40, 48, '#5F1F18', 8) + `<text x="254" y="390" ${FONT} font-size="26" font-weight="bold" fill="#FFF" text-anchor="middle">I</text><text x="298" y="390" ${FONT} font-size="26" font-weight="bold" fill="#FFF" text-anchor="middle" opacity="0.6">O</text>`;
    b += rect(380, 346, 240, 72, '#D9B25A', 8) + rect(384, 350, 232, 64, 'none', 6, 'stroke="#7A5A1C" stroke-width="3"') + `<text x="500" y="380" ${FONT} font-size="24" font-weight="bold" fill="#4A3208" text-anchor="middle">CİLACI 2000</text><text x="500" y="404" ${FONT} font-size="16" fill="#4A3208" text-anchor="middle">220 V · 2800 DEVİR</text>`;
    b += circ(720, 382, 34, '#14251F') + circ(720, 382, 27, '#E8E3D2') + line('M720 382 L734 364', '#C8423A', 5);
    return svg(1000, 460, b, lg('g', '#3F8F73', '#28604D', 1) + lg('g2', '#3F8F73', '#255A48', 1));
  }
  /** Tutucu kol: yukarıdan iner, ucunda bilezik. Ucu (150,760). 300x800 */
  function polArm() {
    let b = rect(128, 0, 44, 700, 'url(#s)', 8) + rect(136, 0, 8, 700, '#FFFFFF', 4, 'opacity="0.5"');
    for (let i = 0; i < 6; i++) b += rect(124, 60 + i * 110, 52, 22, '#8A6A22', 6) + rect(124, 60 + i * 110, 52, 7, '#F5CD4E', 4);
    b += path('M96 690 L204 690 L226 800 L74 800 Z', '#6B4226') + path('M96 690 L204 690 L208 710 L92 710 Z', '#A06A3C');
    return svg(300, 800, b, lg3('s', '#DCE2E7', '#A2ABB3', '#6B747C'));
  }
  function scratch(deep) {
    let b = '';
    if (deep) {
      b += line('M20 62 Q120 22 220 44', '#2B2F34', 15) + line('M20 65 Q120 25 220 47', '#F4F7FA', 5) + line('M58 76 Q130 48 196 60', '#3A3F45', 8) + line('M58 78 Q130 50 196 62', '#F4F7FA', 3);
    } else {
      b += line('M26 54 Q120 26 214 42', '#5B636B', 6) + line('M26 56 Q120 28 214 44', '#FFFFFF', 3) + line('M60 68 Q130 48 200 58', '#5B636B', 4) + line('M60 70 Q130 50 200 60', '#FFFFFF', 2);
    }
    return svg(240, 100, b);
  }
  function burn() {
    let b = ell(120, 60, 100, 40, 'url(#b)') + ell(110, 56, 56, 18, '#2A1408', 'opacity="0.55"');
    return svg(240, 120, b, rg('b', '#5A2A10D0', '#B0602000', 0.5, 0.5, 0.5));
  }

  // ================= MAKİNE TAMİRİ =================
  const MOD = 8; // diş modülü: yarıçap = MOD*z/2
  function gearPath(cx, cy, z, skip) {
    const r = MOD * z / 2, ro = r + MOD * 0.85, ri = r - MOD * 1.05, st = Math.PI * 2 / z;
    let d = '';
    for (let i = 0; i < z; i++) {
      const a = i * st, miss = skip && skip.includes(i);
      const P = (R, t) => pol(cx, cy, R, a + t * st).map(f).join(' ');
      d += (i ? 'L' : 'M') + P(ri, -0.34) + ' L' + (miss ? P(ri + 3, -0.1) + ' L' + P(ri - 5, 0.05) + ' L' + P(ri + 2, 0.2) : P(ro, -0.16) + ' L' + P(ro, 0.16)) + ' L' + P(ri, 0.34) + ' ';
    }
    return d + 'Z';
  }
  function gear(z, kind) {
    const r = MOD * z / 2, S = Math.ceil((r + MOD) * 2 + 16), c = S / 2;
    const broken = kind === 'broken', steel = kind === 'steel';
    const hi = broken ? '#C79A6E' : steel ? '#E8EDF1' : '#FFE29A', mid = broken ? '#9A6A42' : steel ? '#A9B3BB' : '#D9A93A', dk = broken ? '#5E3A20' : steel ? '#626C74' : '#8E6414';
    const gp = gearPath(c, c, z, broken ? [2, 3, 4, 11] : null);
    let b = path(gp, '#000', 'opacity="0.35" transform="translate(3 6)"') + path(gp, dk) + path(gp, 'url(#m)', `transform="translate(0 -2)"`);
    const inner = r - MOD * 2.3;
    b += circ(c, c, inner, 'none', `stroke="${dk}" stroke-width="2.5" opacity="0.7"`);
    // Kollar arası boşluklar
    const n = z <= 14 ? 3 : z <= 20 ? 4 : 5, hub = r * 0.3, gap = 0.19;
    if (z > 12) for (let i = 0; i < n; i++) {
      const a0 = i / n * 6.283 + gap, a1 = (i + 1) / n * 6.283 - gap, ro = inner - 4, ri = hub + 6;
      const p = [pol(c, c, ro, a0), pol(c, c, ro, a1), pol(c, c, ri, a1 - 0.12), pol(c, c, ri, a0 + 0.12)].map(q => q.map(f).join(' '));
      b += path(`M${p[0]} A${f(ro)} ${f(ro)} 0 0 1 ${p[1]} L${p[2]} A${f(ri)} ${f(ri)} 0 0 0 ${p[3]} Z`, '#2B2119', `opacity="0.82" stroke="${dk}" stroke-width="3"`);
    }
    if (broken) b += line(`M${c - r * 0.1} ${c - r * 0.35} L${c + r * 0.12} ${c - r * 0.6} L${c - r * 0.02} ${c - r * 0.95}`, '#2B1608', 6) + circ(c + r * 0.5, c + r * 0.55, 10, '#8C4A22', 'opacity="0.7"') + circ(c - r * 0.6, c + r * 0.3, 8, '#8C4A22', 'opacity="0.7"');
    b += circ(c, c, hub, dk) + circ(c, c - 1, hub - 3, 'url(#m)') + circ(c, c, Math.min(13, hub * 0.6), '#4E0A18') + circ(c, c, Math.min(10, hub * 0.48), '#D32F4B') + circ(c - 3, c - 3, 3, '#FFC2CD');
    return svg(S, S, b, rg('m', hi, mid, 0.3, 0.25, 0.9));
  }
  function barrel() {
    const z = 34, r = MOD * z / 2, S = 304, c = 152, gp = gearPath(c, c, z);
    let b = path(gp, '#000', 'opacity="0.35" transform="translate(3 6)"') + path(gp, '#5F6870') + path(gp, 'url(#m)', 'transform="translate(0 -2)"');
    b += circ(c, c, r - 14, '#59626A') + circ(c, c, r - 18, '#23282D');
    // İçinde sarmal zemberek
    let d = '';
    for (let i = 0; i <= 260; i++) { const a = i / 260 * Math.PI * 2 * 6, R = 26 + i / 260 * (r - 50), p = pol(c, c, R, a); d += (i ? 'L' : 'M') + f(p[0]) + ' ' + f(p[1]); }
    b += line(d, '#3E6FC4', 6) + line(d, '#8FB4F0', 2);
    b += circ(c, c, 24, '#8E6414') + circ(c, c, 20, '#F0C24E') + rect(c - 9, c - 9, 18, 18, '#4A3208', 3);
    return svg(S, S, b, rg('m', '#EEF2F5', '#9AA4AC', 0.3, 0.25, 0.9));
  }
  /** Ayar cihazı: ekran (60,56)-(940,276), altta kol yolu y=356. 1000x430 */
  function tgBox() {
    let b = rect(6, 12, 988, 416, '#000', 40, 'opacity="0.35"') + rect(0, 0, 1000, 416, '#5B2C1C', 40) + rect(0, 0, 1000, 408, 'url(#w)', 40) + rect(14, 12, 972, 8, '#E0A56C', 4, 'opacity="0.6"');
    b += rect(36, 34, 928, 256, '#D9B25A', 22) + rect(44, 42, 912, 240, '#6A4C16', 18) + rect(52, 50, 896, 226, '#08140F', 14) + rect(56, 54, 888, 218, 'url(#s)', 12);
    for (let i = 1; i < 16; i++) b += rect(56 + i * 55.5, 54, 1.5, 218, '#2E6B4C', 0, 'opacity="0.55"');
    for (let i = 1; i < 6; i++) b += rect(56, 54 + i * 36.3, 888, 1.5, '#2E6B4C', 0, 'opacity="0.55"');
    b += rect(110, 336, 780, 40, '#2A130A', 20) + rect(116, 342, 768, 28, '#120803', 14);
    for (let i = 0; i <= 20; i++) b += rect(128 + i * 37.2 - 1.5, 300, 3, i % 10 === 0 ? 28 : i % 5 === 0 ? 22 : 13, '#F0CE86', 1);
    b += `<text x="70" y="366" ${FONT} font-size="44" font-weight="bold" fill="#F0CE86" text-anchor="middle">−</text><text x="930" y="368" ${FONT} font-size="44" font-weight="bold" fill="#F0CE86" text-anchor="middle">+</text>`;
    return svg(1000, 430, b, lg('w', '#A5673A', '#6B3A1E', 1) + rg('s', '#12382A', '#071711', 0.5, 0.4, 0.8));
  }
  function tgKnob() {
    let b = ell(60, 74, 50, 46, '#000', 'opacity="0.4"') + circ(60, 60, 50, '#6A4C16') + circ(60, 60, 47, 'url(#k)') + circ(60, 60, 32, '#B98A2C') + circ(60, 58, 30, '#F5CD4E');
    for (let i = 0; i < 3; i++) b += rect(46 + i * 11, 44, 5, 30, '#8E6414', 2);
    return svg(120, 124, b, rg('k', '#FFE9A8', '#C08E2A', 0.35, 0.3, 0.8));
  }

  // ================= DÜKKÂN TEMİZLİĞİ =================
  /** Dükkânın vitrini (dışarıdan). Cam alanı: (70,250)-(930,1310). 1000x1500 */
  function winBack() {
    let b = rect(0, 0, 1000, 1500, '#16382E', 30) + rect(6, 6, 988, 1488, 'url(#g)', 28);
    for (const x of [18, 946]) b += rect(x, 220, 36, 1140, '#1B4A3C', 8) + rect(x + 6, 230, 8, 1120, '#5BAA8B', 4, 'opacity="0.6"');
    // Tabela
    b += rect(24, 24, 952, 180, '#0E2A22', 18) + rect(32, 30, 936, 166, 'url(#s)', 14) + rect(44, 42, 912, 142, 'none', 10, 'stroke="#D9B25A" stroke-width="4"');
    b += `<text x="500" y="138" ${FONT} font-size="74" font-weight="bold" letter-spacing="6" fill="#7A5A1C" text-anchor="middle">SAAT DÜKKÂNI</text><text x="500" y="133" ${FONT} font-size="74" font-weight="bold" letter-spacing="6" fill="#F5CD4E" text-anchor="middle">SAAT DÜKKÂNI</text>`;
    // İçerisi
    b += rect(58, 238, 884, 1084, '#0E2A22', 10) + rect(70, 250, 860, 1060, 'url(#i)', 6);
    for (let i = 0; i < 9; i++) b += rect(70 + i * 100, 250, 46, 1060, '#7A2F38', 0, 'opacity="0.35"');
    b += ell(500, 330, 460, 260, 'url(#l)');
    for (const y of [640, 985]) {
      b += rect(70, y, 860, 12, '#F0C98E') + rect(70, y + 12, 860, 26, '#7C4A26') + rect(70, y + 38, 860, 44, '#000', 0, 'opacity="0.25"');
      for (let i = 0; i < 3; i++) b += path(`M${128 + i * 286} ${y} L${152 + i * 286} ${y - 46} L${276 + i * 286} ${y - 46} L${300 + i * 286} ${y} Z`, '#3A1420') + path(`M${152 + i * 286} ${y - 46} L${276 + i * 286} ${y - 46} L${282 + i * 286} ${y - 34} L${146 + i * 286} ${y - 34} Z`, '#8C3A50');
    }
    b += rect(70, 1230, 860, 80, '#5A3119') + rect(70, 1230, 860, 10, '#C98F58');
    b += rect(20, 1330, 960, 30, '#0E2A22') + rect(20, 1326, 960, 16, '#7FD0B0', 0, 'opacity="0.6"');
    for (let i = 0; i < 3; i++) b += rect(44 + i * 310, 1376, 292, 96, '#1B4A3C', 8) + rect(54 + i * 310, 1386, 272, 76, '#2C7A60', 6);
    return svg(1000, 1500, b, lg('g', '#3B8C70', '#245E4B', 1) + lg('s', '#1F5445', '#153D31', 1) + lg('i', '#8E3B45', '#4A1B26', 1) + rg('l', '#FFE3A080', '#FFE3A000', 0.5, 0.5, 0.5));
  }
  function winGlass() {
    let b = rect(0, 0, 860, 1060, '#DDF3FF', 6, 'opacity="0.08"');
    for (const [x, w] of [[300, 120], [470, 40], [860, 170]]) b += path(`M${x} 0 L${x + w} 0 L${x + w - 560} 1060 L${x - 560} 1060 Z`, '#FFFFFF', 'opacity="0.13"');
    b += rect(2, 2, 856, 1056, 'none', 6, 'stroke="#FFFFFF" stroke-width="4" opacity="0.35"');
    return svg(860, 1060, `<clipPath id="q"><rect width="860" height="1060" rx="6"/></clipPath><g clip-path="url(#q)">${b}</g>`);
  }
  /** Köpük dokusu 860x1060 */
  function foam() {
    let b = rect(0, 0, 860, 1060, '#D5ECF3');
    const r = rnd(21);
    for (let i = 0; i < 1500; i++) {
      const s = 8 + Math.pow(r(), 2.4) * 40, x = r() * 860, y = r() * 1060, c = r();
      b += circ(x, y, s, c < 0.5 ? '#F6FCFE' : c < 0.8 ? '#E3F3F8' : '#C3E1EB', 'opacity="0.85"') + (s > 16 ? circ(x - s * 0.32, y - s * 0.32, s * 0.24, '#FFFFFF') + circ(x, y, s, 'none', 'stroke="#A9D0DD" stroke-width="1.5" opacity="0.7"') : '');
    }
    return svg(860, 1060, b);
  }
  /** Çekçek: lastik (0..320, 20), sap aşağı. 320x360 */
  function squeegee() {
    let b = rect(6, 34, 308, 26, '#000', 8, 'opacity="0.25"');
    b += path('M130 60 L190 60 L176 130 L144 130 Z', '#8A949D') + rect(134, 120, 52, 230, 'url(#h)', 24) + rect(142, 130, 10, 206, '#FFFFFF', 5, 'opacity="0.35"');
    for (let i = 0; i < 5; i++) b += rect(136, 190 + i * 26, 48, 8, '#1B4A8A', 4, 'opacity="0.55"');
    b += rect(4, 26, 312, 36, '#626C74', 10) + rect(4, 26, 312, 28, 'url(#m)', 10) + rect(14, 30, 292, 6, '#FFFFFF', 3, 'opacity="0.8"') + rect(0, 10, 320, 18, '#1D2126', 5) + rect(0, 10, 320, 5, '#5B6570', 3);
    return svg(320, 360, b, lg3('h', '#6FA8F0', '#2F6FC4', '#1F4F94') + lg('m', '#EEF2F5', '#9AA4AC', 1));
  }
  /** Yer: karosiman. Üstte tezgâhın dibi, altta kapı. 1000x1500 */
  function floor() {
    let b = rect(0, 0, 1000, 1500, '#C9BCA4', 30);
    const T = 125;
    const tile = `<g id="t"><rect width="${T}" height="${T}" fill="#EFE6D2"/><path d="M0 0 H${T} V${T} H0 Z" fill="none" stroke="#B9AB90" stroke-width="2.5"/>` +
      path(`M${T / 2} 10 L${T - 10} ${T / 2} L${T / 2} ${T - 10} L10 ${T / 2} Z`, '#3E7C8C') + path(`M${T / 2} 26 L${T - 26} ${T / 2} L${T / 2} ${T - 26} L26 ${T / 2} Z`, '#F7F1E2') + circ(T / 2, T / 2, 16, '#C8623A') + circ(T / 2, T / 2, 7, '#F7F1E2') +
      [[0, 0], [T, 0], [0, T], [T, T]].map(p => circ(p[0], p[1], 20, '#D79A3C')).join('') + '</g>';
    b += '<clipPath id="fr"><rect width="1000" height="1500" rx="30"/></clipPath><g clip-path="url(#fr)">';
    for (let y = 0; y < 12; y++) for (let x = 0; x < 8; x++) b += `<use href="#t" x="${x * T}" y="${y * T + 60}"/>`;
    b += rect(0, 0, 1000, 1500, '#EFE6D2', 0, 'opacity="0.42"') + rect(0, 0, 1000, 1500, 'url(#v)');
    // Tezgâhın dibi
    b += rect(0, 0, 1000, 92, '#5A3119') + rect(0, 0, 1000, 74, 'url(#w)') + rect(0, 66, 1000, 10, '#D9B25A') + rect(0, 92, 1000, 40, '#000', 0, 'opacity="0.22"');
    // Kapı önü kilimi
    b += rect(286, 1322, 436, 178, '#000', 8, 'opacity="0.25"') + rect(280, 1310, 440, 190, '#8E2F2A', 8) + rect(294, 1324, 412, 176, 'none', 4, 'stroke="#F0C98E" stroke-width="5"');
    for (let i = 0; i < 6; i++) b += path(`M${334 + i * 66} 1366 l24 34 l-24 34 l-24 -34 Z`, i % 2 ? '#F0C98E' : '#2C5F78') + path(`M${334 + i * 66} 1384 l11 16 l-11 16 l-11 -16 Z`, '#8E2F2A');
    b += '</g>';
    return svg(1000, 1500, b, tile + lg('w', '#8A5530', '#6A3E22', 1) + rg('v', '#FFF3D000', '#5A3A1A66', 0.5, 0.45, 0.8));
  }
  /** Süpürge başlığı: ağzı üstte. 260x150, boru (130,150) */
  function vacHead() {
    let b = path('M20 24 Q22 10 40 10 L220 10 Q238 10 240 24 L252 84 Q250 104 226 104 L34 104 Q10 104 8 84 Z', '#000', 'opacity="0.3" transform="translate(3 6)"');
    b += path('M20 24 Q22 10 40 10 L220 10 Q238 10 240 24 L252 84 Q250 104 226 104 L34 104 Q10 104 8 84 Z', 'url(#h)') + rect(26, 14, 208, 16, '#14171B', 8) + rect(30, 38, 200, 8, '#FF9A8A', 4, 'opacity="0.7"');
    b += path('M100 70 L160 70 L152 150 L108 150 Z', '#3A4149') + path('M108 76 L122 76 L120 146 L112 146 Z', '#7C858D');
    b += circ(34, 92, 12, '#1D2126') + circ(226, 92, 12, '#1D2126');
    return svg(260, 156, b, lg('h', '#E45A4A', '#A32A22', 1));
  }
  /** Süpürgenin gövdesi (üstten), hortum yuvası üstte (120,16). 240x320 */
  function vacBody() {
    let b = ell(124, 176, 112, 140, '#000', 'opacity="0.3"') + rect(4, 200, 40, 90, '#1D2126', 18) + rect(196, 200, 40, 90, '#1D2126', 18);
    b += path('M120 14 Q206 20 218 130 Q228 250 200 290 Q170 312 120 312 Q70 312 40 290 Q12 250 22 130 Q34 20 120 14 Z', 'url(#h)');
    b += path('M52 110 Q56 52 100 38 Q74 70 72 120 Q68 200 78 260 Q50 210 52 110 Z', '#FFFFFF', 'opacity="0.35"');
    b += ell(120, 206, 62, 74, '#2A2E34') + ell(120, 200, 56, 66, 'url(#d)') + path('M88 170 Q100 146 130 142 Q104 160 98 200 Z', '#FFFFFF', 'opacity="0.55"');
    b += circ(120, 44, 24, '#1D2126') + circ(120, 44, 15, '#3A4149') + rect(96, 92, 48, 18, '#FBCF52', 9);
    return svg(240, 320, b, rg('h', '#F0675A', '#A32A22', 0.35, 0.3, 0.85) + rg('d', '#9FC6D680', '#4A7284C0', 0.4, 0.35, 0.8));
  }
  function paw() { return svg(60, 60, ell(30, 40, 13, 11, '#6E4C30') + ell(12, 24, 6, 8, '#6E4C30') + ell(24, 14, 6, 8, '#6E4C30') + ell(38, 14, 6, 8, '#6E4C30') + ell(49, 25, 6, 8, '#6E4C30')); }
  /** Dükkân kedisi (üstten). uyku 240x220; yürüme 200x330 (yukarı bakar) */
  function cat(pose) {
    const O = '#E8963C', D = '#B9661E', L = '#FBE3BE';
    if (pose === 'sleep') {
      let b = ell(122, 122, 104, 88, '#000', 'opacity="0.25"') + ell(120, 112, 102, 86, 'url(#o)');
      for (let i = 0; i < 5; i++) b += line(`M${60 + i * 26} ${40 - Math.sin(i / 4 * 3.14) * 12} Q${72 + i * 26} ${62} ${66 + i * 25} ${84}`, D, 9);
      b += line('M206 142 Q182 206 104 190 Q70 182 62 160', O, 30) + line('M206 142 Q182 206 104 190 Q70 182 62 160', D, 30, 'stroke-dasharray="12 26"');
      b += `<g transform="rotate(-18 92 140)">` + path('M52 122 L50 82 L82 104 Z', O) + path('M132 122 L136 82 L102 104 Z', O) + path('M58 114 L57 94 L74 106 Z', '#F4B0A0') + path('M126 114 L129 94 L111 106 Z', '#F4B0A0') + ell(92, 136, 48, 40, 'url(#o)') + ell(92, 152, 24, 17, L) + line('M64 134 Q72 142 80 134', '#4A2A10', 4) + line('M104 134 Q112 142 120 134', '#4A2A10', 4) + path('M86 146 L98 146 L92 153 Z', '#D9707A') + line('M92 100 L92 116 M80 104 L82 116 M104 104 L102 116', D, 6) + '</g>';
      return svg(240, 220, b, rg('o', '#F4AE58', '#D97F28', 0.4, 0.35, 0.8));
    }
    const s = pose === 'walk1' ? 1 : -1;
    let b = ell(104, 180, 56, 110, '#000', 'opacity="0.2"');
    b += line(`M100 262 Q${100 - s * 34} 292 ${100 - s * 14} 322`, O, 20);
    for (const [x, y, k] of [[58, 130, s], [142, 130, -s], [56, 236, -s], [144, 236, s]]) b += ell(x, y - k * 22, 18, 24, L) + ell(x, y - k * 22 + 8, 18, 22, O);
    b += ell(100, 184, 56, 96, 'url(#o)');
    for (let i = 0; i < 5; i++) b += line(`M58 ${138 + i * 26} Q78 ${128 + i * 26} 84 ${132 + i * 26} M142 ${138 + i * 26} Q122 ${128 + i * 26} 116 ${132 + i * 26}`, D, 8);
    b += line('M100 110 L100 250', D, 7, 'opacity="0.7"');
    b += path('M54 58 L50 14 L88 34 Z', O) + path('M146 58 L150 14 L112 34 Z', O) + path('M60 46 L58 26 L78 36 Z', '#F4B0A0') + path('M140 46 L142 26 L122 36 Z', '#F4B0A0') + ell(100, 66, 52, 44, 'url(#o)') + line('M100 30 L100 56 M84 34 L87 54 M116 34 L113 54', D, 7) + ell(100, 32, 14, 8, L);
    return svg(200, 330, b, rg('o', '#F4AE58', '#D97F28', 0.4, 0.35, 0.8));
  }

  // ================= ÇATI KOVALAMACASI =================
  function sky() {
    let b = rect(0, 0, 1080, 1600, 'url(#s)') + circ(790, 900, 330, 'url(#h)') + circ(790, 900, 92, '#FFF1C4');
    const cloud = (x, y, k, o) => `<g transform="translate(${x} ${y}) scale(${k})" opacity="${o}">` + ell(0, 0, 130, 26, '#FFF') + ell(-40, -22, 54, 34, '#FFF') + ell(28, -34, 66, 46, '#FFF') + ell(82, -10, 44, 24, '#FFF') + '</g>';
    b += cloud(220, 420, 1.1, 0.55) + cloud(830, 300, 0.8, 0.5) + cloud(560, 640, 0.7, 0.4) + cloud(120, 820, 0.6, 0.35) + cloud(960, 640, 0.6, 0.35);
    return svg(1080, 1600, b, `<linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#4A8FC9"/><stop offset="0.35" stop-color="#8CC3DE"/><stop offset="0.58" stop-color="#FBE0B0"/><stop offset="0.72" stop-color="#F7B77E"/><stop offset="1" stop-color="#E08C6A"/></linearGradient>` + rg('h', '#FFF0B8C0', '#FFE09000', 0.5, 0.5, 0.5));
  }
  /** Uzak siluet, yatayda döşenir. 1620x420 */
  function skyline() {
    const C = '#C98A7E', D = '#BD7C74';
    let b = '';
    const r = rnd(9);
    for (let x = 0; x < 1620; x += 54) { const h = 70 + r() * 70; b += rect(x, 420 - h, 56, h, D); }
    const mosque = (x, k) => {
      let m = path('M-120 0 L-120 -70 L-90 -70 Q-86 -118 -44 -122 Q-40 -176 0 -182 Q40 -176 44 -122 Q86 -118 90 -70 L120 -70 L120 0 Z', C) + rect(-2, -206, 4, 26, C);
      for (const s of [-1, 1]) m += rect(s * 150 - 8, -210, 16, 210, C) + path(`M${s * 150 - 10} -210 L${s * 150} -258 L${s * 150 + 10} -210 Z`, C) + rect(s * 150 - 13, -160, 26, 8, C);
      return `<g transform="translate(${x} 390) scale(${k})">${m}</g>`;
    };
    b += mosque(330, 1.1) + mosque(1210, 0.85);
    b += `<g transform="translate(780 400)">` + rect(-34, -190, 68, 190, C) + rect(-42, -206, 84, 20, C) + rect(-30, -230, 60, 26, C) + path('M-38 -230 L0 -316 L38 -230 Z', C) + '</g>';
    b += rect(0, 380, 1620, 40, '#C07F76');
    return svg(1620, 420, b);
  }
  /** Orta uzaklık: evler, yatayda döşenir. 1620x620 */
  function midtown() {
    const cols = ['#C9836A', '#B8786E', '#D29A74', '#A86E6C', '#C08A78', '#B5826A'];
    const r = rnd(31);
    let b = '', x = 0, i = 0;
    while (x < 1620) {
      let w = 150 + Math.floor(r() * 4) * 30; if (1620 - x - w < 120) w = 1620 - x;
      const h = 330 + r() * 200, c = cols[i++ % cols.length], y = 620 - h;
      b += rect(x, y, w, h, c) + path(`M${x - 8} ${f(y)} L${x + 16} ${f(y - 40)} L${x + w - 16} ${f(y - 40)} L${x + w + 8} ${f(y)} Z`, '#8E4A3C');
      for (let yy = y + 34; yy < 560; yy += 88) for (let xx = x + 24; xx < x + w - 40; xx += 56) b += rect(xx, yy, 30, 48, r() < 0.3 ? '#FFE3A0' : '#7A4E52', 3);
      if (r() < 0.6) b += rect(x + w * 0.6, y - 74, 22, 40, '#8E4A3C');
      x += w;
    }
    b += rect(0, 0, 1620, 620, 'url(#h)');
    return svg(1620, 620, b, lg('h', '#F7B77E30', '#F7B77E99', 1));
  }
  const FACADE = { sari: ['#EBC27A', '#C99A4E', '#7C4A26'], mavi: ['#8FB7C9', '#6A94A8', '#EFE6D2'], pembe: ['#E0A08E', '#BE7A68', '#F4E6D0'], krem: ['#EADBBE', '#C8B48E', '#2C6E58'] };
  /** Bina modülü: üst kenarı koşulan dam. 340x1100, yatayda tekrarlanır */
  function facade(kind) {
    const [c, d, t] = FACADE[kind];
    let b = rect(0, 60, 340, 1040, c) + rect(0, 60, 340, 36, '#000', 0, 'opacity="0.18"');
    // Dam: beton üst + kiremit saçak
    b += rect(0, 0, 340, 22, '#D8CBB4') + rect(0, 0, 340, 7, '#F6EEDC') + rect(0, 20, 340, 6, '#8C7F68');
    for (let i = 0; i < 10; i++) b += path(`M${i * 34} 26 L${i * 34 + 34} 26 L${i * 34 + 34} 56 Q${i * 34 + 17} 80 ${i * 34} 56 Z`, i % 2 ? '#C0563A' : '#B04A30') + line(`M${i * 34 + 6} 32 L${i * 34 + 6} 54`, '#E58A66', 4, 'opacity="0.7"');
    for (let k = 0; k < 3; k++) {
      const y = 140 + k * 320;
      if (kind === 'sari' || kind === 'krem') {
        b += rect(86, y - 12, 168, 14, d) + rect(98, y, 144, 184, shade(c, -0.35)) + rect(108, y + 10, 124, 164, k === 0 ? '#FFDF94' : '#5B7E90') + rect(166, y + 10, 8, 164, t) + rect(108, y + 82, 124, 8, t);
        b += rect(56, y, 42, 184, t, 3) + rect(242, y, 42, 184, t, 3);
        for (let i = 0; i < 9; i++) b += rect(61, y + 12 + i * 19, 32, 8, '#000', 2, 'opacity="0.2"') + rect(247, y + 12 + i * 19, 32, 8, '#000', 2, 'opacity="0.2"');
        b += rect(86, y + 184, 168, 14, d);
        if (k === 1) b += rect(96, y + 160, 148, 30, '#8E4A2A', 5) + [0, 1, 2, 3, 4].map(i => circ(112 + i * 29, y + 156, 15, i % 2 ? '#3E8C4E' : '#57A864') + circ(112 + i * 29, y + 148, 6, '#E8504A')).join('');
      } else {
        // Cumbalı kat
        b += path(`M46 ${y} L294 ${y} L294 ${y + 200} L268 ${y + 232} L72 ${y + 232} L46 ${y + 200} Z`, shade(c, 0.12)) + rect(40, y - 12, 260, 16, t);
        for (let i = 0; i < 3; i++) b += rect(64 + i * 74, y + 24, 60, 136, t, 4) + rect(70 + i * 74, y + 30, 48, 124, (k + i) % 3 === 0 ? '#FFDF94' : '#5B7E90', 2) + rect(70 + i * 74, y + 88, 48, 6, t);
        b += rect(58, y + 172, 224, 10, d);
      }
    }
    b += rect(0, 60, 340, 1040, 'url(#v)');
    return svg(340, 1100, b, lg('v', '#3A1A2000', '#3A1A2090', 1));
  }
  /** Damın iki ucundaki saçak. 40x90 (sol); sağ için aynalanır */
  function eave() { return svg(40, 90, rect(0, 0, 40, 24, '#D8CBB4', 6) + rect(0, 0, 40, 7, '#F6EEDC', 3) + path('M4 24 L40 24 L40 60 Q20 84 10 60 Z', '#A8442C') + line('M16 32 L18 56', '#E58A66', 4, 'opacity="0.6"')); }
  function chimney() {
    let b = rect(20, 30, 90, 130, 'url(#b)');
    for (let y = 0; y < 6; y++) for (let x = 0; x < 3; x++) b += rect(22 + x * 30 + (y % 2 ? -8 : 0), 34 + y * 21, 27, 17, (x + y) % 3 ? '#B9583E' : '#CC6C4E', 2, 'opacity="0.9"');
    b += rect(8, 14, 114, 22, '#8C7F68', 4) + rect(8, 14, 114, 8, '#D8CBB4', 3) + path('M36 14 L36 0 L52 0 L52 14 Z M78 14 L78 0 L94 0 L94 14 Z', '#59626A') + rect(20, 36, 14, 124, '#FFFFFF', 0, 'opacity="0.16"');
    return svg(130, 160, b, lg('b', '#B04A30', '#7E301E'));
  }
  function dish() {
    let b = line('M70 150 L70 84', '#59626A', 10) + rect(40, 144, 62, 12, '#3B4148', 4);
    b += `<g transform="rotate(-28 66 70)">` + ell(66, 70, 62, 40, '#8A949D') + ell(66, 64, 60, 36, '#EEF2F5') + ell(66, 66, 46, 25, '#C4CBD1') + line('M66 66 L66 14', '#59626A', 6) + rect(56, 4, 20, 16, '#2A2E34', 4) + '</g>';
    return svg(140, 158, b);
  }
  function tank() {
    let b = line('M24 210 L44 120 M196 210 L176 120', '#59626A', 9) + path('M18 208 L96 104 L206 104 L140 208 Z', '#1F3F66') + path('M26 204 L98 110 L196 110 L134 204 Z', '#2F62A0');
    for (let i = 1; i < 5; i++) b += line(`M${26 + i * 21.6} 204 L${98 + i * 19.6} 110`, '#9CC0E8', 2, 'opacity="0.6"');
    b += rect(30, 30, 170, 76, 'url(#t)', 34) + rect(48, 38, 130, 10, '#FFFFFF', 5, 'opacity="0.8"') + rect(74, 30, 8, 76, '#8A949D') + rect(148, 30, 8, 76, '#8A949D');
    return svg(224, 214, b, lg3('t', '#F6F9FB', '#C4CBD1', '#7C858D', 1));
  }
  /** Çamaşır ipi: altından kayılır. 460x360 */
  function laundry() {
    let b = rect(14, 20, 12, 340, '#6B4226', 5) + rect(434, 20, 12, 340, '#6B4226', 5) + line('M20 40 Q230 70 440 40', '#EFE6D2', 5);
    const cl = (x, y, w, h, c, stripe) => path(`M${x} ${y} L${x + w} ${y + 3} Q${x + w + 8} ${y + h * 0.6} ${x + w - 4} ${y + h} Q${x + w / 2} ${y + h - 14} ${x + 2} ${y + h + 4} Q${x - 6} ${y + h * 0.5} ${x} ${y} Z`, c) + (stripe ? [0.25, 0.5, 0.75].map(k => line(`M${x + 2} ${y + h * k} Q${x + w / 2} ${y + h * k - 6} ${x + w - 2} ${y + h * k}`, stripe, 9)).join('') : '') + line(`M${x + w * 0.6} ${y + 14} Q${x + w * 0.66} ${y + h * 0.5} ${x + w * 0.58} ${y + h - 20}`, '#000', 5, 'opacity="0.1"') + rect(x + 6, y - 10, 9, 22, '#E8B04A', 3) + rect(x + w - 16, y - 8, 9, 22, '#E8B04A', 3);
    b += cl(44, 50, 118, 178, '#F7F1E2', '#C8423A') + cl(178, 57, 92, 150, '#5FA0C8') + cl(286, 54, 126, 180, '#F2B84B', '#A8442C');
    return svg(460, 360, b);
  }
  function awning() {
    let b = line('M10 0 L10 130 M330 0 L330 130', '#3B4148', 8);
    for (let i = 0; i < 8; i++) b += path(`M${12 + i * 40} 10 L${52 + i * 40} 10 L${52 + i * 40} 76 Q${32 + i * 40} 110 ${12 + i * 40} 76 Z`, i % 2 ? '#F7F1E2' : '#C8423A');
    b += rect(8, 4, 326, 14, '#8E2F2A', 6) + rect(8, 4, 326, 5, '#F0887A', 3);
    return svg(342, 134, b);
  }
  function crate() {
    let b = rect(4, 4, 112, 112, '#6B4226', 8) + rect(12, 12, 96, 96, '#A5703F', 4);
    for (const y of [16, 48, 80]) b += rect(12, y, 96, 26, '#C08A4E', 3) + rect(12, y, 96, 6, '#E0B077', 3);
    b += line('M20 20 L100 100', '#7C4A26', 13) + [[14, 14], [106, 14], [14, 106], [106, 106]].map(p => circ(p[0], p[1], 5, '#3B2A1E')).join('');
    return svg(120, 120, b);
  }
  function pigeon(p) {
    let b = ell(56, 60, 34, 18, '#8C97A6') + circ(86, 46, 13, '#6B7788') + path('M97 44 L110 48 L97 51 Z', '#E0A050') + circ(89, 43, 2.5, '#1D2126') + path('M26 58 L2 50 L6 68 Z', '#6B7788') + path('M76 52 Q88 60 80 66 Z', '#5FA08C');
    b += p === 0 ? path('M40 58 Q36 14 66 4 Q74 30 70 58 Z', '#B4BECB') : path('M40 60 Q34 92 58 100 Q74 84 70 60 Z', '#B4BECB');
    return svg(112, 104, b);
  }

  // Koşucular: eklemli parçalar (sağa bakar). Eklem yerleri demo/oyun kodunda.
  const RUN = {
    player: { skin: '#E3AE86', hair: '#2B1D14', top: '#F2F0EA', body: '#7A4C2C', pants: '#2E3440', shoe: '#3B2A1E', sole: '#1D140C' },
    guard: { skin: '#D59A72', hair: '#1E1A16', top: '#3A62A6', body: '#2F4F86', pants: '#1C2233', shoe: '#111111', sole: '#000000' },
    thief: { skin: '#C98E68', hair: '#3B3F48', top: '#4A505B', body: '#3B3F48', pants: '#2A3550', shoe: '#F2F2F2', sole: '#C0392B' },
  };
  function part(kind, p) {
    const c = RUN[kind], dk = shade(c.body, -0.25);
    if (p === 'head') {
      let b = rect(38, 84, 30, 34, shade(c.skin, -0.12), 10);
      if (kind === 'thief') {
        b += path('M16 96 Q2 60 20 32 Q40 6 76 12 Q100 18 98 40 L92 92 Q60 116 16 96 Z', c.body) + path('M58 32 Q92 28 98 44 L98 74 Q92 92 70 92 Q52 84 54 56 Z', c.skin) + path('M56 62 L99 60 L97 82 Q90 96 70 94 Q56 88 56 62 Z', '#23262C') + circ(84, 48, 5, '#1D140C') + line('M74 38 L92 40', '#1D140C', 5) + path('M58 32 Q92 28 98 44 L90 42 Q74 34 58 40 Z', dk);
      } else {
        b += path('M22 60 Q18 18 60 16 Q96 16 96 52 L104 66 L95 70 L95 82 Q92 100 72 100 L46 100 Q24 96 22 60 Z', c.skin) + ell(46, 66, 9, 12, shade(c.skin, -0.1)) + circ(82, 52, 5, '#1D140C') + line('M73 40 L90 40', c.hair, 6) + line('M80 84 Q88 86 93 82', shade(c.skin, -0.45), 4);
        if (kind === 'player') b += path('M18 74 Q6 20 50 8 Q92 2 100 32 Q90 40 66 34 Q56 40 54 56 L40 58 L38 80 Q24 86 18 74 Z', c.hair) + line('M70 76 Q82 70 94 76', c.hair, 8);
        else b += path('M20 70 L20 40 L48 40 L44 62 L36 80 Q24 82 20 70 Z', c.hair) + path('M16 40 Q14 6 58 4 Q96 6 98 34 L98 40 Z', '#1F3354') + rect(14, 32, 90, 12, '#142238', 5) + path('M88 34 L122 42 Q122 50 90 46 Z', '#0C1626') + circ(82, 20, 7, '#F2C14E');
      }
      return svg(126, 120, b);
    }
    if (p === 'torso') {
      let b = path('M28 26 Q40 8 74 10 Q96 14 98 40 L96 128 Q92 152 60 152 Q28 152 24 130 L20 60 Q18 38 28 26 Z', kind === 'player' ? c.top : c.body);
      if (kind === 'player') b += path('M24 40 Q30 14 60 12 Q82 14 86 30 L88 130 Q60 146 26 132 Z', c.body) + path('M86 30 L98 40 L96 128 L88 130 Z', c.top) + rect(26, 128, 70, 12, '#1D140C', 4) + line('M70 60 L84 60 M72 86 L86 86', dk, 4);
      if (kind === 'guard') b += rect(24, 128, 73, 14, '#111', 4) + rect(76, 126, 16, 18, '#F2C14E', 3) + rect(66, 46, 22, 26, '#24406E', 3) + circ(56, 44, 8, '#F2C14E');
      if (kind === 'thief') b += path('M24 122 L96 122 L94 142 Q60 156 26 142 Z', dk) + line('M84 24 L86 120', dk, 5) + line('M30 30 Q60 70 92 96', '#C9A24A', 9);
      b += path('M28 26 Q18 38 20 60 L24 130 Q28 144 36 148 L34 40 Z', '#000', 'opacity="0.14"');
      return svg(118, 160, b);
    }
    if (p === 'armU') return svg(48, 96, line('M24 20 L24 74', shade(c.top, -0.08), 32) + line('M20 20 L20 72', c.top, 18));
    if (p === 'armL') return svg(56, 108, (kind === 'thief' ? line('M26 18 L26 66', c.top, 28) : line('M26 18 L26 34', c.top, 30) + line('M26 34 L26 70', c.skin, 23)) + circ(27, 82, 15, c.skin) + path('M34 76 Q48 78 42 90 L30 90 Z', c.skin));
    if (p === 'legU') return svg(60, 120, line('M30 24 L30 96', shade(c.pants, -0.12), 44) + line('M26 24 L26 94', c.pants, 28));
    // legL
    let b = line('M30 20 L30 88', shade(c.pants, -0.12), 34) + line('M27 20 L27 86', c.pants, 20) + path('M14 90 L46 90 Q52 100 74 104 Q88 108 88 122 L12 122 Q10 104 14 90 Z', c.shoe) + rect(12, 116, 77, 9, c.sole, 4);
    if (kind === 'thief') b += line('M30 104 L52 106', '#C0392B', 5);
    return svg(94, 130, b);
  }

  // ================= SAAT TEMİZLİĞİ: fırça, sprey, bez =================
  /** Kapitone bordo kadife ped, ceviz masa üstünde. 1000x1500 */
  function cleanMat() {
    let b = rect(0, 0, 1000, 1500, 'url(#w)', 30); const r = rnd(5);
    for (let i = 0; i < 46; i++) { const y = r() * 1500; b += line(`M0 ${f(y)} Q${f(250 + r() * 300)} ${f(y + (r() - 0.5) * 50)} 1000 ${f(y + (r() - 0.5) * 26)}`, i % 3 ? '#3A1C0D' : '#B4754A', 1.5 + r() * 3, `opacity="${f(0.12 + r() * 0.2)}"`); }
    b += rect(34, 44, 932, 1432, '#000', 70, 'opacity="0.4"') + rect(30, 30, 940, 1430, '#4A1420', 66) + rect(38, 36, 924, 1410, 'url(#v)', 60);
    b += `<clipPath id="k"><rect x="38" y="36" width="924" height="1410" rx="60"/></clipPath><g clip-path="url(#k)">`;
    for (let y = -1; y < 13; y++) for (let x = -1; x < 9; x++) { const cx = 38 + x * 124 + (y % 2 ? 62 : 0), cy = 36 + y * 122; b += path(`M${cx} ${cy + 61} L${cx + 62} ${cy} L${cx + 124} ${cy + 61} L${cx + 62} ${cy + 122} Z`, 'url(#q)'); }
    for (let y = -1; y < 27; y++) { const cy = 36 + y * 61; for (let x = -1; x < 9; x++) { const cx = 38 + x * 124 + (y % 2 ? 0 : 62); b += line(`M${cx} ${cy} L${cx + 62} ${cy + 61}`, '#4A0F1E', 4, 'opacity="0.75"') + line(`M${cx} ${cy} L${cx - 62} ${cy + 61}`, '#4A0F1E', 4, 'opacity="0.75"') + circ(cx, cy, 7, '#3A0A16') + circ(cx - 1, cy - 2, 4, '#D9B25A'); } }
    b += '</g>';
    b += rect(52, 50, 896, 1382, 'none', 48, 'stroke="#D9B25A" stroke-width="7"') + rect(52, 47, 896, 1382, 'none', 48, 'stroke="#FFE9A8" stroke-width="2" opacity="0.7"') + rect(72, 70, 856, 1342, 'none', 34, 'stroke="#E7A9B4" stroke-width="3" stroke-dasharray="14 10" opacity="0.55"');
    return svg(1000, 1500, b, lg3('w', '#7A4526', '#7A4526', '#7A4526', 1) + lg('v', '#8E2A40', '#8E2A40', 1) + `<radialGradient id="q" cx="0.5" cy="0.38" r="0.62"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.17"/><stop offset="1" stop-color="#2A0410" stop-opacity="0.28"/></radialGradient>`);
  }
  /** Üç gözlü keçeli tepsi. 1000x280, göz ortaları x = 176, 500, 824 */
  function tray3() {
    let b = rect(4, 10, 992, 268, '#000', 34, 'opacity="0.4"') + rect(0, 0, 1000, 268, '#4A2412', 34) + rect(0, 0, 1000, 260, 'url(#w)', 34) + rect(14, 7, 972, 6, '#F0B981', 3, 'opacity="0.6"');
    for (let i = 0; i < 3; i++) { const x = 22 + i * 324; b += rect(x, 24, 308, 220, '#2A130A', 24) + rect(x + 6, 30, 296, 208, 'url(#k)', 20) + rect(x + 6, 30, 296, 34, 'url(#s)', 18) + rect(x + 2, 238, 304, 5, '#E0A56C', 3, 'opacity="0.45"'); }
    return svg(1000, 280, b, lg('w', '#A5673A', '#6B3A1E', 1) + rg('k', '#5D5148', '#332A24', 0.5, 0.45, 0.8) + lg('s', '#000000A0', '#00000000', 1));
  }
  /** Toz fırçası: kılların ucu altta (120,400). 240x410 */
  function brushArt() {
    let b = path('M104 14 Q120 0 136 14 Q150 40 146 90 Q142 130 152 170 L152 190 L88 190 L88 170 Q98 130 94 90 Q90 40 104 14 Z', 'url(#h)') + path('M106 24 Q100 60 106 110 Q104 140 98 172 L108 172 Q114 130 114 90 Q112 50 116 18 Z', '#FFFFFF', 'opacity="0.42"') + circ(120, 26, 7, '#3A1408') + circ(120, 26, 4, '#120502');
    b += rect(78, 184, 84, 58, '#7A5A1C', 6) + rect(80, 184, 80, 56, 'url(#f)', 5) + rect(80, 196, 80, 5, '#7A5A1C', 0, 'opacity="0.7"') + rect(80, 224, 80, 5, '#7A5A1C', 0, 'opacity="0.7"');
    b += path('M80 240 L160 240 Q178 300 192 372 Q176 398 160 384 Q148 404 132 390 Q120 408 106 390 Q92 404 80 384 Q64 398 48 372 Q62 300 80 240 Z', 'url(#b)'); const r = rnd(9);
    for (let i = 0; i < 58; i++) { const t = i / 57, x0 = 84 + t * 72, x1 = 52 + t * 136 + (r() - 0.5) * 8; b += line(`M${f(x0)} 243 Q${f(x0 + (x1 - x0) * 0.35)} ${f(300 + r() * 20)} ${f(x1)} ${f(366 + r() * 26)}`, i % 3 === 0 ? '#A98754' : i % 3 === 1 ? '#FFFBEA' : '#D9BE8C', 1.6, 'opacity="0.75"'); }
    b += path('M80 240 L160 240 L166 262 L74 262 Z', '#5A3A14', 'opacity="0.35"');
    return svg(240, 410, b, lg3('h', '#7E2A18', '#C8553A', '#6A1E10') + lg3('f', '#B98A2C', '#FFE9A8', '#A5761E') + lg('b', '#D9BE8C', '#FFF6DC', 1));
  }
  /** Temizlik spreyi: ağzı solda (14,66). 260x400 */
  function sprayArt() {
    let b = path('M96 150 L176 150 Q184 190 214 214 Q232 230 232 262 L232 360 Q232 388 204 388 L68 388 Q40 388 40 360 L40 262 Q40 230 58 214 Q88 190 96 150 Z', 'url(#g)', 'stroke="#1B5F86" stroke-width="4"');
    b += path('M44 268 Q90 254 136 268 Q184 282 228 266 L228 360 Q228 384 204 384 L68 384 Q44 384 44 360 Z', 'url(#l)') + ell(136, 268, 92, 9, '#D5F4FF', 'opacity="0.6"');
    for (const [x, y, s] of [[70, 330, 7], [90, 300, 5], [206, 316, 6], [200, 350, 4], [80, 358, 4]]) b += circ(x, y, s, '#FFFFFF', 'opacity="0.55"');
    b += rect(66, 286, 140, 74, '#FFF7E2', 12) + rect(66, 286, 140, 74, 'none', 12, 'stroke="#D9A93A" stroke-width="4"') + `<text x="136" y="322" ${FONT} font-size="28" font-weight="bold" fill="#C8423A" text-anchor="middle">PIRIL</text><text x="136" y="346" ${FONT} font-size="16" font-weight="bold" fill="#1B5F86" text-anchor="middle">CAM · ÇELİK</text>`;
    b += path('M58 232 Q48 246 50 270 L50 350 Q50 366 58 372 L64 372 L64 246 Q66 232 76 222 Z', '#FFFFFF', 'opacity="0.5"');
    b += rect(92, 124, 88, 34, '#B9C4CC', 8) + rect(92, 124, 88, 14, '#F4F8FA', 7); for (let i = 0; i < 8; i++) b += rect(98 + i * 10.4, 140, 4, 16, '#7D8A94', 1);
    b += path('M108 128 L108 92 L64 88 L36 84 L36 48 L150 28 Q214 30 226 74 Q206 78 190 96 L172 128 Z', 'url(#r)') + path('M44 54 L150 36 Q196 38 212 62 Q150 48 44 66 Z', '#FFFFFF', 'opacity="0.55"') + rect(14, 50, 28, 32, '#8E1F1A', 6) + rect(12, 58, 10, 16, '#F5CD4E', 3);
    b += path('M88 90 Q74 128 48 158 Q42 168 54 172 Q88 150 108 104 Z', '#F4F8FA', 'stroke="#8A97A1" stroke-width="4"');
    return svg(260, 400, b, lg3('g', '#D9F4FF', '#9ED8F0', '#7CC0DE') + lg('l', '#5CC3EE', '#2184BC', 1) + lg('r', '#EF5B4B', '#A92A20', 1));
  }
  /** Mikrofiber bez: buruşuk, zikzak kenarlı. 340x280 */
  function clothArt() {
    const pts = [[34, 96], [66, 44], [122, 34], [170, 22], [226, 36], [282, 40], [310, 92], [304, 142], [318, 196], [274, 242], [222, 236], [172, 256], [116, 240], [62, 246], [26, 200], [38, 148]];
    let d = ''; const n = pts.length; // kenar: tırtıklı
    for (let i = 0; i < n; i++) { const a = pts[i], q = pts[(i + 1) % n]; for (let k = 0; k < 6; k++) { const t = k / 6, x = a[0] + (q[0] - a[0]) * t, y = a[1] + (q[1] - a[1]) * t, m = Math.sin(Math.PI * t) * 7, L = Math.hypot(x - 170, y - 138), o = (k % 2 ? 5 : -2) + m; d += (d ? 'L' : 'M') + f(x + (x - 170) / L * o) + ' ' + f(y + (y - 138) / L * o); } }
    d += 'Z'; let b = path(d, '#000', 'opacity="0.35" transform="translate(6 12)"') + path(d, '#B97F10') + path(d, 'url(#c)', 'transform="translate(0 -4)"');
    b += `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">`;
    for (let y = 0; y < 34; y++) for (let x = 0; x < 42; x++) if ((x + y) % 2) b += rect(x * 8.2, y * 8.2, 3, 3, '#8A5A08', 1, 'opacity="0.18"');
    const fold = (p, w) => line(p, '#A46A08', w, 'opacity="0.5"') + line(p, '#FFF3B8', w * 0.45, `opacity="0.85" transform="translate(-4 -${w * 0.55})"`);
    b += fold('M40 190 Q110 150 150 176 T300 150', 15) + fold('M70 60 Q120 108 186 92 T306 96', 13) + fold('M120 240 Q140 200 200 206 T290 232', 11) + fold('M96 90 Q84 130 104 168', 10) + fold('M236 44 Q222 84 240 128', 9);
    b += path('M34 96 L66 44 L122 34 Q90 74 80 112 Q60 118 34 96 Z', '#FFE27A', 'opacity="0.85"') + line('M122 34 Q90 74 80 112 Q60 118 34 96', '#A46A08', 5, 'opacity="0.55"') + '</g>';
    b += rect(236, 196, 46, 26, '#FFFFFF', 4, 'transform="rotate(-14 259 209)"') + rect(242, 202, 34, 4, '#C8423A', 2, 'transform="rotate(-14 259 209)"') + rect(242, 211, 24, 4, '#8A949D', 2, 'transform="rotate(-14 259 209)"');
    return svg(340, 280, b, rg('c', '#FFE06A', '#EFA81E', 0.35, 0.3, 0.85));
  }
  /** Parmak izi: yağlı film + çift renkli çizgiler (açık ve koyu kadranda görünsün). 200x240 */
  function print(seed) {
    const r = rnd(seed), tl = (r() - 0.5) * 0.5; let b = ell(100, 120, 88, 110, 'url(#o)') + `<clipPath id="k"><ellipse cx="100" cy="120" rx="82" ry="104"/></clipPath><g clip-path="url(#k)">`;
    for (let i = 0; i < 16; i++) {
      const R = 5 + i * 7.4; let d = '', on = false; const cut = r() * 6.28;
      for (let k = 0; k <= 90; k++) {
        const a = k / 90 * 6.283, w = Math.sin(a * 2 + seed) * 3 + Math.sin(a * 3 + i * 0.4) * 2.4, x = 100 + Math.cos(a) * (R * 0.86 + w), y = 112 + Math.sin(a) * (R * 1.12 + w) + (a < 3.14 ? i * 1.7 : 0), gap = Math.abs(((a - cut + 9.42) % 6.283) - 3.1416) < 0.16 || (i % 4 === 1 && Math.abs(a - 1.57 - tl) < 0.12);
        if (gap) { on = false; continue; } d += (on ? 'L' : 'M') + f(x) + ' ' + f(y); on = true;
      }
      b += line(d, '#FFF4D2', 3.6, 'opacity="0.75" transform="translate(1.2 1.6)"') + line(d, '#6B4B22', 3.4, 'opacity="0.78"');
    }
    b += '</g>' + ell(76, 70, 34, 20, '#FFFFFF', 'opacity="0.16" transform="rotate(-30 76 70)"');
    return svg(200, 240, b, `<radialGradient id="o" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#C9A050" stop-opacity="0.62"/><stop offset="0.72" stop-color="#B08638" stop-opacity="0.5"/><stop offset="1" stop-color="#8A6424" stop-opacity="0"/></radialGradient>`);
  }
  /** Toz yumağı: tüy tüy gri küme. 200x170 */
  function lint(seed) {
    const r = rnd(seed); let b = ell(100, 96, 80, 56, 'url(#d)');
    for (let i = 0; i < 26; i++) { const p = pol(100, 88, 12 + r() * 50, r() * 6.283), s = 10 + r() * 17; b += circ(p[0], 88 + (p[1] - 88) * 0.75, s, ['#A79F94', '#C4BCB0', '#8E867B', '#B5ACA0'][i % 4], 'opacity="0.5"'); }
    for (let i = 0; i < 46; i++) { const p = pol(100, 88, r() * 52, r() * 6.283), a = r() * 6.283, L = 14 + r() * 34, c = [p[0] + Math.cos(a + 0.9) * L * 0.6, p[1] + Math.sin(a + 0.9) * L * 0.6], e = [p[0] + Math.cos(a) * L, p[1] + Math.sin(a) * L]; b += line(`M${p.map(f).join(' ')} Q${c.map(f).join(' ')} ${e.map(f).join(' ')}`, ['#F0EAE0', '#6E665C', '#D8D0C4', '#857C70'][i % 4], 1.6 + r() * 1.2, 'opacity="0.8"'); }
    for (let i = 0; i < 9; i++) { const p = pol(100, 88, 20 + r() * 55, r() * 6.283); b += circ(p[0], p[1], 2 + r() * 3, i % 2 ? '#5A4636' : '#EDE4D4'); }
    return svg(200, 170, b, `<radialGradient id="d"><stop offset="0" stop-color="#3A3029" stop-opacity="0.55"/><stop offset="1" stop-color="#3A3029" stop-opacity="0"/></radialGradient>`);
  }
  /** Köpük öbeği: gökkuşağı parıltılı baloncuklar. 220x220 */
  function suds(seed) {
    const r = rnd(seed), q = []; for (let i = 0; i < 96; i++) { const p = pol(110, 110, Math.sqrt(r()) * 80, r() * 6.283); q.push([p[0], p[1], 10 + r() * 20]); } q.sort((a, c) => c[2] - a[2]);
    let b = ell(114, 122, 92, 86, '#0A3350', 'opacity="0.18"') + circ(110, 110, 66, '#F4FBFF', 'opacity="0.9"');
    for (const [x, y, s] of q) b += circ(x, y, s, 'url(#b)', 'stroke="#A9D3E6" stroke-width="1.6" stroke-opacity="0.8"') + ell(x - s * 0.35, y - s * 0.4, s * 0.28, s * 0.18, '#FFFFFF', `transform="rotate(-35 ${f(x - s * 0.35)} ${f(y - s * 0.4)})"`);
    return svg(220, 220, b, `<radialGradient id="b" cx="0.4" cy="0.35" r="0.7"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.95"/><stop offset="0.7" stop-color="#E2F4FC" stop-opacity="0.9"/><stop offset="0.88" stop-color="#F6DCF4" stop-opacity="0.9"/><stop offset="1" stop-color="#BFE3F2" stop-opacity="0.95"/></radialGradient>`);
  }

  // ================= TAMİR 2: renkli çarklar, gölge yuvalar, kurma kolu =================
  const GCOL = { gold: ['#FFE9A6', '#E3B03C', '#8A5E10', '#F5CD4E'], steel: ['#FFFFFF', '#BFCAD3', '#5C6872', '#E3ECF3'], copper: ['#FFC9A6', '#DA7A4C', '#7E3216', '#FF9A68'], rust: ['#9C7A62', '#66432C', '#2C180C', '#FF6A5A'], blue: ['#DCEEFF', '#7FAAD6', '#2C4E74', '#9CCBF5'], bronze: ['#E9CFA4', '#A9824E', '#55391A', '#D9AE74'] };
  function gearC(z, col, broken) {
    const r = MOD * z / 2, S = Math.ceil((r + MOD) * 2 + 16), c = S / 2, [hi, mid, dk] = GCOL[col], gp = gearPath(c, c, z, broken ? [1, 2, 3, 4, Math.floor(z * 0.6), Math.floor(z * 0.6) + 1] : null);
    let b = path(gp, '#000', 'opacity="0.45" transform="translate(4 8)"') + path(gp, dk) + path(gp, 'url(#m)', 'transform="translate(0 -2.5)"'); const inner = r - MOD * 2.1, n = z <= 16 ? 3 : z <= 22 ? 4 : 5, hub = Math.max(18, r * 0.28), gap = 0.17;
    b += circ(c, c, inner + 5, 'none', `stroke="${hi}" stroke-width="2" opacity="0.8"`);
    for (let i = 0; i < n; i++) { const a0 = i / n * 6.283 + gap, a1 = (i + 1) / n * 6.283 - gap, ro = inner - 3, ri = hub + 7, p = [pol(c, c, ro, a0), pol(c, c, ro, a1), pol(c, c, ri, a1 - 0.14), pol(c, c, ri, a0 + 0.14)].map(q => q.map(f).join(' ')); b += path(`M${p[0]} A${f(ro)} ${f(ro)} 0 0 1 ${p[1]} L${p[2]} A${f(ri)} ${f(ri)} 0 0 0 ${p[3]} Z`, '#12161B', `opacity="0.9" stroke="${dk}" stroke-width="3"`); }
    if (broken) b += line(`M${c - r * 0.95} ${c - r * 0.2} L${c - r * 0.5} ${c + r * 0.02} L${c - r * 0.3} ${c - r * 0.22} L${c} ${c}`, '#160A04', 7) + line(`M${c + r * 0.1} ${c + r * 0.15} L${c + r * 0.42} ${c + r * 0.4} L${c + r * 0.4} ${c + r * 0.85}`, '#160A04', 6) + circ(c + r * 0.55, c - r * 0.6, 9, '#C0602A', 'opacity="0.8"') + circ(c - r * 0.5, c + r * 0.66, 11, '#C0602A', 'opacity="0.7"');
    b += circ(c, c, hub, dk) + circ(c, c - 1.5, hub - 3, 'url(#m)') + circ(c, c, hub * 0.58, '#4E0A18') + circ(c, c, hub * 0.46, broken ? '#7A3A34' : '#E23350') + circ(c - hub * 0.14, c - hub * 0.16, hub * 0.14, '#FFD3DB');
    return svg(S, S, b, rg('m', hi, mid, 0.3, 0.22, 0.95));
  }
  /** Çarkın plakadaki yuvası: oyuk + çarkın renginde kenar. */
  function gearSlot(z, col) {
    const r = MOD * z / 2, S = Math.ceil((r + MOD) * 2 + 16), c = S / 2, gp = gearPath(c, c, z), hi = GCOL[col][3];
    let b = path(gp, '#07090C', 'opacity="0.88"') + `<clipPath id="k"><path d="${gp}"/></clipPath><g clip-path="url(#k)">` + path(gp, 'none', 'stroke="#000" stroke-width="26" opacity="0.55" transform="translate(5 9)"') + circ(c, c, r * 0.72, hi, 'opacity="0.10"') + '</g>';
    b += path(gp, 'none', `stroke="${hi}" stroke-width="5" stroke-linejoin="round"`) + circ(c, c, 20, '#4C555D') + circ(c, c - 1, 17, '#E3E9EE') + circ(c, c, 10, '#8E1026') + circ(c, c, 7.5, '#E23350') + circ(c - 2.5, c - 2.5, 2.5, '#FFD3DB');
    return svg(S, S, b);
  }
  /** Koyu plaka: Cenevre şeritleri, altın yazı; çarklar üstünde parlasın. 960x970 */
  function mvPlateDark() {
    let b = ell(480, 502, 470, 462, '#000', 'opacity="0.45"') + circ(480, 480, 470, 'url(#c)') + circ(480, 480, 470, 'none', 'stroke="#FFFFFF" stroke-width="4" opacity="0.6"') + circ(480, 480, 424, '#0E1216') + circ(480, 480, 418, 'url(#p)') + `<clipPath id="k"><circle cx="480" cy="480" r="417"/></clipPath><g clip-path="url(#k)"><g transform="rotate(-38 480 480)">`;
    for (let i = 0; i < 12; i++) b += rect(-20 + i * 86, -60, 84, 1080, 'url(#g)', 0, 'opacity="0.5"');
    b += '</g></g>';
    for (let i = 0; i < 4; i++) { const p = pol(480, 480, 447, i * 1.5708 + 0.785); b += circ(p[0], p[1], 17, '#59626A') + circ(p[0], p[1], 14, '#2F6BE0') + rect(p[0] - 12, p[1] - 2.5, 24, 5, '#0E2050', 2, `transform="rotate(${30 + i * 50} ${f(p[0])} ${f(p[1])})"`); }
    b += `<path id="a1" d="M40 480 A440 440 0 0 1 920 480" fill="none"/><path id="a2" d="M27 480 A453 453 0 0 0 933 480" fill="none"/><text ${FONT} font-size="21" letter-spacing="7" fill="#3A434B" font-weight="bold"><textPath href="#a1" startOffset="50%" text-anchor="middle">SAAT DÜKKÂNI ATÖLYESİ</textPath></text><text ${FONT} font-size="21" letter-spacing="7" fill="#3A434B" font-weight="bold"><textPath href="#a2" startOffset="50%" text-anchor="middle">17 TAŞ · DARBEYE DAYANIKLI</textPath></text>`;
    b = rect(930, 440, 30, 80, '#59626A') + b;
    return svg(960, 970, b, lg3('c', '#F0F3F6', '#AEB7BE', '#69727A') + rg('p', '#4A5661', '#232B33', 0.4, 0.32, 0.85) + lg3('g', '#FFFFFF05', '#FFFFFF2E', '#00000040'));
  }
  /** Kurma paneli: solda güç göstergesi (170,150), sağda kasanın kenarı ve kolun yuvası (640). 1000x292 */
  function windBox() {
    let b = rect(4, 12, 992, 278, '#000', 34, 'opacity="0.4"') + rect(0, 0, 1000, 280, '#4A2412', 34) + rect(0, 0, 1000, 272, 'url(#w)', 34) + rect(14, 7, 972, 6, '#F0B981', 3, 'opacity="0.6"');
    b += rect(312, 20, 666, 236, '#2A130A', 26) + rect(318, 26, 654, 224, 'url(#k)', 22) + rect(318, 26, 654, 40, 'url(#c)', 14) + rect(318, 62, 654, 6, '#59626A') + rect(566, 62, 160, 26, 'url(#t)', 4);
    b += circ(162, 142, 118, '#7A5A1C') + circ(162, 139, 116, 'url(#o)') + circ(162, 139, 102, '#0E1216') + circ(162, 139, 99, '#F6EFDD');
    const arc = (a0, a1, col) => { const p = pol(162, 150, 72, a0), q = pol(162, 150, 72, a1); return `<path d="M${p.map(f).join(' ')} A72 72 0 0 1 ${q.map(f).join(' ')}" fill="none" stroke="${col}" stroke-width="20"/>`; };
    const A = -3.5, B = 0.36, s = (B - A) / 3; b += arc(A, A + s, '#D8483E') + arc(A + s, A + 2 * s, '#F0B63A') + arc(A + 2 * s, B, '#3FA563');
    b += `<text x="162" y="214" ${FONT} font-size="21" font-weight="bold" fill="#3A2413" text-anchor="middle" letter-spacing="2">GÜÇ</text>`;
    return svg(1000, 292, b, lg('w', '#A5673A', '#6B3A1E', 1) + rg('k', '#4E443C', '#241C17', 0.5, 0.5, 0.8) + lg3('c', '#F4F7F9', '#AEB7BE', '#7D8891', 1) + lg3('t', '#59626A', '#E3E9EE', '#59626A') + rg('o', '#FFE9A8', '#C08E2A', 0.35, 0.3, 0.9));
  }
  /** Kurma kolunun gövdesi (tırtıklar oyunda çizilir) ve üstündeki ışık. 560x170 */
  function crownBody() { return svg(560, 170, rect(6, 14, 548, 150, '#000', 26, 'opacity="0.4"') + rect(0, 0, 560, 158, '#7A5410', 26) + rect(0, 0, 560, 154, 'url(#g)', 24), `<linearGradient id="g"><stop offset="0" stop-color="#7A5410"/><stop offset="0.3" stop-color="#E3B03C"/><stop offset="0.5" stop-color="#FFE9A6"/><stop offset="0.7" stop-color="#E3B03C"/><stop offset="1" stop-color="#7A5410"/></linearGradient>`); }
  function crownShade() { return svg(560, 170, rect(0, 0, 560, 154, 'url(#s)', 24) + rect(0, 0, 560, 24, 'url(#u)', 22) + rect(0, 126, 560, 28, 'url(#d)', 20) + rect(14, 5, 532, 5, '#FFF6D8', 3, 'opacity="0.8"'), `<linearGradient id="s"><stop offset="0" stop-color="#2A1804" stop-opacity="0.85"/><stop offset="0.24" stop-color="#2A1804" stop-opacity="0"/><stop offset="0.42" stop-color="#FFFFFF" stop-opacity="0.35"/><stop offset="0.58" stop-color="#FFFFFF" stop-opacity="0"/><stop offset="0.76" stop-color="#2A1804" stop-opacity="0"/><stop offset="1" stop-color="#2A1804" stop-opacity="0.85"/></linearGradient>` + lg('u', '#E3B03C', '#B98A2C', 1) + lg('d', '#C9982E', '#7A5410', 1)); }

  Object.assign(Art, { cleanMat, tray3, brushArt, sprayArt, clothArt, print, lint, suds, gearC, gearSlot, mvPlateDark, windBox, crownBody, crownShade });


  // ================= TAMİR 3: pilli makine, devre kartı, zemberek; kendi saatin; söküm makinesi =================
  const ringPlate = (id, extra) => ell(480, 502, 470, 462, '#000', 'opacity="0.45"') + circ(480, 480, 470, 'url(#c)') + circ(480, 480, 470, 'none', 'stroke="#FFFFFF" stroke-width="4" opacity="0.6"') + circ(480, 480, 424, '#0E1216') + circ(480, 480, 418, id) + (extra || '');
  const RING = () => lg3('c', '#F0F3F6', '#AEB7BE', '#69727A');
  const screw = (x, y, r, a) => circ(x + 1, y + 3, r + 2, '#000', 'opacity="0.4"') + circ(x, y, r, '#59626A') + circ(x, y - 1, r - 2, '#DDE4E9') + rect(x - r + 3, y - 3, r * 2 - 6, 5, '#454D55', 2, `transform="rotate(${a} ${x} ${y})"`);
  /** Pilli makine: pil yuvası ortası (640,560) r 170, bobin solda, çip üstte. 960x970 */
  function qzPlate() {
    let b = ringPlate('url(#p)');
    b += `<clipPath id="k"><circle cx="480" cy="480" r="417"/></clipPath><g clip-path="url(#k)">` + [...Array(16)].map((_, i) => line(`M${60 + i * 56} 40 L${60 + i * 56} 920`, '#FFFFFF', 2, 'opacity="0.10"')).join('') + path('M60 60 L620 60 Q560 250 420 330 Q300 400 90 420 Z', '#2B6A4C') + path('M60 60 L608 60 Q548 240 412 320 Q296 388 90 408 Z', 'url(#b)');
    for (const d of ['M190 200 L300 200 L350 250', 'M190 250 L280 250 L330 300', 'M470 160 L520 160 L520 110', 'M470 200 L545 200', 'M150 330 L250 330 L300 350']) b += line(d, '#E7C368', 7) + line(d, '#FFF2C0', 2, 'opacity="0.6"');
    b += '</g>' + circ(430, 200, 56, '#07090C', 'opacity="0.5"') + circ(426, 194, 54, '#15181C') + ell(412, 176, 26, 14, '#FFFFFF', 'opacity="0.18"');
    b += rect(196, 176, 44, 100, '#7D8891', 20) + rect(198, 174, 40, 98, 'url(#x)', 19);
    // Bobin
    b += rect(150, 452, 92, 300, '#000', 14, 'opacity="0.35"') + rect(142, 440, 92, 304, '#6A3414', 14) + rect(134, 434, 108, 26, '#D5DCE2', 6) + rect(134, 726, 108, 26, '#D5DCE2', 6);
    for (let i = 0; i < 33; i++) b += rect(140, 462 + i * 8, 96, 7, i % 2 ? '#E08A4A' : '#B9622A', 3) + rect(158, 462 + i * 8, 22, 7, '#FFC79A', 3, 'opacity="0.5"');
    // Pil yuvası
    b += circ(640, 566, 190, '#000', 'opacity="0.35"') + circ(640, 560, 188, 'url(#x)') + circ(640, 560, 172, '#15191D') + circ(640, 560, 168, 'url(#h)') + circ(640, 560, 60, '#B98A2C') + circ(640, 558, 56, 'url(#o)') + line('M600 560 L680 560 M640 520 L640 600', '#7A5410', 6, 'opacity="0.6"');
    b += path('M318 470 Q440 380 470 520 Q440 700 330 690 Q270 600 318 470 Z', 'url(#x)', 'stroke="#69727A" stroke-width="4"') + circ(370, 540, 20, '#4E0A18') + circ(370, 540, 15, '#E23350') + circ(364, 534, 5, '#FFD3DB') + circ(360, 640, 14, '#4E0A18') + circ(360, 640, 10, '#E23350');
    b += screw(300, 800, 22, 30) + screw(700, 240, 22, -20) + screw(440, 790, 18, 70);
    b += `<text x="600" y="330" ${FONT} font-size="30" font-weight="bold" fill="#4A535B" letter-spacing="6">QUARTZ</text><text x="380" y="860" ${FONT} font-size="22" font-weight="bold" fill="#4A535B" letter-spacing="4">3 TAŞ · İSTANBUL</text>`;
    return svg(960, 970, b, RING() + rg('p', '#D3DADF', '#8C979F', 0.4, 0.32, 0.85) + lg3('x', '#F6F9FB', '#B7C1C9', '#7D8891') + rg('h', '#3A424A', '#171B20', 0.5, 0.45, 0.6) + rg('o', '#FFE9A6', '#C08E2A') + lg('b', '#3C8F68', '#22593F', 1));
  }
  /** Düğme pil. old: akmış. 360x360 */
  function battery(old) {
    let b = circ(184, 190, 168, '#000', 'opacity="0.4"') + circ(180, 180, 170, '#59626A') + circ(180, 177, 168, 'url(#m)') + circ(180, 177, 146, '#7D8891', 'opacity="0.55"') + circ(180, 176, 142, 'url(#t)');
    for (let i = 0; i < 60; i++) { const p = pol(180, 177, 150, i / 60 * 6.283), q = pol(180, 177, 164, i / 60 * 6.283); b += line(`M${p.map(f).join(' ')} L${q.map(f).join(' ')}`, '#69727A', 2, 'opacity="0.5"'); }
    b += rect(162, 62, 36, 10, '#4A535B', 3) + rect(175, 49, 10, 36, '#4A535B', 3) + path('M70 120 Q120 50 200 46 Q110 86 88 170 Z', '#FFFFFF', 'opacity="0.55"');
    if (old) { const r = rnd(11); b += path('M40 230 Q70 200 110 240 Q150 290 210 270 Q260 260 300 290 Q240 350 170 346 Q80 330 40 230 Z', '#6FB59A', 'opacity="0.9"'); for (let i = 0; i < 46; i++) { const p = pol(180, 180, 90 + r() * 74, 0.35 + r() * 2.5); b += circ(p[0], p[1], 5 + r() * 13, ['#8FD6BC', '#E4F6EE', '#4E9A7E', '#B9E8D6'][i % 4], 'opacity="0.85"'); } b += line('M96 90 L150 130 L130 170', '#3B4148', 5, 'opacity="0.6"'); }
    return svg(360, 360, b, rg('m', '#FFFFFF', '#8E99A2', 0.3, 0.22, 0.95) + rg('t', old ? '#CDBFA6' : '#F2F6F9', old ? '#877A66' : '#B2BCC4', 0.35, 0.3, 0.9));
  }
  /** Pil yuvasındaki oksit lekesi. 180x180 */
  function oxide() { const r = rnd(23); let b = ''; for (let i = 0; i < 40; i++) { const p = pol(90, 90, Math.sqrt(r()) * 62, r() * 6.283); b += circ(p[0], p[1], 8 + r() * 16, ['#5FAF92', '#8FD6BC', '#DDF3EA', '#3F8A6E'][i % 4], 'opacity="0.8"'); } return svg(180, 180, b); }
  /** Pamuklu çubuk: ucu (30,30). 420x420 */
  function swab() { return svg(420, 420, line('M44 50 L400 408', '#000', 18, 'opacity="0.3"') + line('M40 40 L396 396', '#C08A4E', 16) + line('M38 36 L394 392', '#F0D0A0', 6) + `<g transform="rotate(45 40 40)">` + ell(44, 40, 48, 25, '#CFC8BA') + ell(42, 37, 46, 23, '#FFFFFF') + line('M10 34 Q40 22 74 34', '#E4DED0', 4) + '</g>'); }
  /** Devre kartı: yollar ve parçalar oyunda çizilir. 960x970 */
  function pcb() {
    let b = ringPlate('url(#p)') + `<clipPath id="k"><circle cx="480" cy="480" r="417"/></clipPath><g clip-path="url(#k)">`; const r = rnd(31);
    for (let i = 0; i < 30; i++) { const x = 80 + r() * 800, y = 80 + r() * 800, L = 60 + r() * 160, s = r() < 0.5 ? 1 : -1; b += line(`M${f(x)} ${f(y)} L${f(x + L)} ${f(y)} L${f(x + L + 50)} ${f(y + 50 * s)} L${f(x + L + 50)} ${f(y + 160 * s)}`, '#4FA982', 6, 'opacity="0.35"') + circ(x, y, 9, '#4FA982', 'opacity="0.5"'); }
    b += '</g>'; for (let i = 0; i < 4; i++) { const p = pol(480, 480, 372, i * 1.5708 + 0.785); b += circ(p[0], p[1], 27, '#E7C368') + screw(+f(p[0]), +f(p[1]), 18, i * 40); }
    b += `<text x="480" y="880" ${FONT} font-size="24" font-weight="bold" fill="#CFEFDF" opacity="0.7" text-anchor="middle" letter-spacing="4">SD-34 DEVRE</text>`;
    return svg(960, 970, b, RING() + rg('p', '#2F8A63', '#134632', 0.4, 0.32, 0.9));
  }
  /** Kart parçaları: kristal, çip, sığaç; yanık halleri. 220x220 */
  function comp(kind, burnt) {
    const pin = (x, y, w, h) => rect(x, y, w, h, '#8A949D', 3) + rect(x, y, w, h * 0.45, '#E9EEF2', 3); let b = '';
    if (kind === 'cip') { for (let i = 0; i < 4; i++) b += pin(8, 48 + i * 34, 40, 18) + pin(172, 48 + i * 34, 40, 18); b += rect(42, 32, 140, 164, '#000', 14, 'opacity="0.4"') + rect(38, 26, 144, 164, '#0C0F12', 14) + rect(38, 24, 144, 160, 'url(#i)', 14) + circ(62, 48, 8, '#4A535B') + `<text x="110" y="118" ${FONT} font-size="30" font-weight="bold" fill="#C9D2D9" text-anchor="middle">SD34</text>`; }
    if (kind === 'kristal') { b += pin(76, 176, 12, 40) + pin(132, 176, 12, 40) + rect(54, 16, 118, 176, '#000', 54, 'opacity="0.35"') + rect(50, 10, 120, 176, '#69727A', 56) + rect(52, 8, 116, 174, 'url(#k)', 54) + rect(70, 30, 18, 120, '#FFFFFF', 9, 'opacity="0.7"') + `<text x="116" y="112" ${FONT} font-size="24" font-weight="bold" fill="#4A535B" text-anchor="middle">32K</text>`; }
    if (kind === 'sigac') { b += pin(10, 88, 40, 44) + pin(170, 88, 40, 44) + rect(40, 46, 146, 134, '#000', 16, 'opacity="0.35"') + rect(36, 40, 148, 136, '#8A4A0E', 16) + rect(36, 38, 148, 132, 'url(#y)', 16) + rect(36, 38, 30, 132, '#FFF3D0', 12, 'opacity="0.85"') + `<text x="124" y="118" ${FONT} font-size="34" font-weight="bold" fill="#5A2C06" text-anchor="middle">22</text>`; }
    if (burnt) { const r = rnd(7); for (let i = 0; i < 22; i++) { const p = pol(110, 106, Math.sqrt(r()) * 66, r() * 6.283); b += circ(p[0], p[1], 10 + r() * 22, i % 3 ? '#0A0604' : '#3A1C0A', 'opacity="0.55"'); } b += line('M70 60 L104 96 L92 124 L130 160', '#FF9A3C', 6) + line('M70 60 L104 96 L92 124 L130 160', '#FFF0B0', 2) + line('M104 96 L146 82', '#FF9A3C', 4); }
    return svg(220, 220, b, lg('i', '#3A424A', '#14181C', 1) + lg3('k', '#FFFFFF', '#B7C1C9', '#7D8891') + lg('y', '#FFB54A', '#D9781A', 1));
  }
  /** Havya: ucu (20,20). 430x430 */
  function iron() { return svg(430, 430, `<g transform="rotate(45 20 20)">` + rect(150, 6, 330, 44, '#000', 20, 'opacity="0.3"') + path('M18 20 L74 8 L74 32 Z', '#D9773A') + rect(72, 5, 100, 30, 'url(#m)', 4) + rect(168, -4, 26, 48, '#D9B25A', 6) + rect(190, -12, 330, 64, '#8E1F1A', 26) + rect(190, -14, 330, 58, 'url(#h)', 26) + rect(214, -6, 260, 12, '#FFC9BC', 6, 'opacity="0.6"') + [0, 1, 2, 3, 4].map(i => rect(230 + i * 22, -14, 8, 58, '#6E1510', 3, 'opacity="0.6"')).join('') + '</g>', lg3('m', '#F6F9FB', '#AEB7BE', '#69727A', 1) + lg3('h', '#F0705C', '#C8423A', '#8E1F1A', 1)); }
  /** Boş zemberek kutusu: dişli kenar, koyu iç, ortada mil. 760x770 */
  function drum(lid) {
    const c = 380; let t = ''; const n = 60; for (let i = 0; i < n; i++) { const a = i / n * 6.283, w = 6.283 / n; for (const [k, R] of [[0, 344], [0.22, 370], [0.5, 370], [0.72, 344]]) { const p = pol(c, c, R, a + k * w); t += (t ? 'L' : 'M') + p.map(f).join(' '); } } t += 'Z';
    if (lid) { let b = circ(c + 4, c + 10, 300, '#000', 'opacity="0.4"') + circ(c, c, 300, '#59626A') + circ(c, c - 3, 298, 'url(#m)'); for (let i = 0; i < 22; i++) b += circ(c, c, 286 - i * 12, 'none', `stroke="${i % 2 ? '#FFFFFF' : '#69727A'}" stroke-width="2" opacity="0.35"`); b += path('M150 220 Q240 100 390 96 Q250 150 196 300 Z', '#FFFFFF', 'opacity="0.35"') + circ(c, c, 62, '#59626A') + circ(c, c, 56, '#23282D') + `<path id="q" d="M180 380 A200 200 0 0 1 580 380" fill="none"/><text ${FONT} font-size="30" font-weight="bold" letter-spacing="8" fill="#4A535B"><textPath href="#q" startOffset="50%" text-anchor="middle">ZEMBEREK KAPAĞI</textPath></text>`; return svg(760, 770, b, rg('m', '#F4F7F9', '#9AA4AC', 0.3, 0.25, 0.95)); }
    let b = path(t, '#000', 'opacity="0.4" transform="translate(5 12)"') + path(t, '#7A5410') + path(t, 'url(#g)', 'transform="translate(0 -4)"') + circ(c, c, 322, '#7A5410') + circ(c, c, 316, '#FFE9A6') + circ(c, c, 308, '#1A1E23') + circ(c, c, 304, 'url(#d)');
    return svg(760, 770, b, rg('g', '#FFE9A6', '#C99A30', 0.3, 0.22, 0.95) + rg('d', '#39424B', '#14181C', 0.45, 0.4, 0.7));
  }
  /** Zemberek mili (altın, kare delikli). 160x160 */
  function arbor() { return svg(160, 160, circ(82, 88, 66, '#000', 'opacity="0.45"') + circ(80, 80, 66, '#7A5410') + circ(80, 77, 64, 'url(#g)') + circ(80, 80, 36, '#8E6414') + rect(58, 58, 44, 44, '#3A2806', 6) + path('M118 40 L146 54 L128 72 Z', '#E3B03C', 'stroke="#7A5410" stroke-width="3"'), rg('g', '#FFF3C4', '#D29F34', 0.3, 0.25, 0.9)); }
  /** Saat tutucu: yuvarlak ahşap yastık, metal çeneler. 900x900 */
  function holder() { let b = circ(456, 468, 420, '#000', 'opacity="0.4"') + circ(450, 450, 420, '#4A2412') + circ(450, 446, 416, 'url(#w)') + circ(450, 450, 360, '#2A130A') + circ(450, 452, 352, 'url(#k)'); for (let i = 0; i < 4; i++) b += `<g transform="rotate(${45 + i * 90} 450 450)">` + rect(812, 410, 62, 80, '#59626A', 10) + rect(812, 406, 58, 76, 'url(#m)', 10) + circ(842, 444, 13, '#454D55') + '</g>'; return svg(900, 900, b, rg('w', '#B8784A', '#6B3A1E', 0.35, 0.3, 0.9) + rg('k', '#7A2438', '#3E0E1C', 0.5, 0.45, 0.6) + lg('m', '#F4F7F9', '#8E99A2', 1)); }
  /** Parça kutusu: beş gözlü kadifeli çekmece. 1000x330, göz ortaları 108+196i */
  function box5() { let b = rect(4, 12, 992, 316, '#000', 34, 'opacity="0.4"') + rect(0, 0, 1000, 316, '#4A2412', 34) + rect(0, 0, 1000, 308, 'url(#w)', 34) + rect(14, 7, 972, 6, '#F0B981', 3, 'opacity="0.6"'); for (let i = 0; i < 5; i++) { const x = 16 + i * 196; b += rect(x, 22, 184, 236, '#2A130A', 20) + rect(x + 5, 27, 174, 226, 'url(#k)', 17) + rect(x + 5, 27, 174, 36, 'url(#s)', 15) + rect(x + 14, 264, 156, 34, '#D9B25A', 8) + rect(x + 16, 266, 152, 30, '#F6EFDD', 7); } return svg(1000, 330, b, lg('w', '#A5673A', '#6B3A1E', 1) + rg('k', '#5D5148', '#332A24', 0.5, 0.45, 0.8) + lg('s', '#000000A0', '#00000000', 1)); }
  /** Söküm makinesi: üstte huni (500,120), ortada cam pencere (250-750, 330-690), altta beş çıkış. 1000x1100 */
  function takeMachine() {
    let b = rect(24, 160, 860, 1300, '#000', 70, 'opacity="0.38"') + rect(90, 1400, 150, 74, '#20252B', 14) + rect(660, 1400, 150, 74, '#20252B', 14);
    // Gövde: kırmızı emaye, kenarları krom
    b += rect(30, 130, 840, 1300, '#6E1A10', 74) + rect(30, 124, 840, 1292, 'url(#r)', 74) + rect(44, 138, 812, 1262, 'none', 62, 'stroke="#FFB9A8" stroke-width="4" opacity="0.4"') + rect(52, 170, 16, 1180, '#FFD9CF', 8, 'opacity="0.35"');
    for (const y of [952, 1122]) b += rect(30, y, 840, 18, '#6E1A10') + rect(30, y, 840, 13, 'url(#cv)') + rect(30, y, 840, 3, '#FFFFFF', 0, 'opacity="0.7"');
    // Kolun yatağı
    b += rect(858, 596, 92, 220, '#20252B', 26) + rect(858, 590, 92, 216, 'url(#ch)', 26) + rect(872, 612, 60, 172, '#14181C', 22);
    // Cam oda
    b += rect(66, 244, 768, 700, '#5A1209', 66) + rect(70, 244, 760, 692, 'url(#cv)', 64) + rect(78, 252, 744, 676, 'none', 58, 'stroke="#FFFFFF" stroke-width="3" opacity="0.6"') + rect(92, 268, 716, 646, '#07121A', 48) + rect(97, 274, 706, 636, 'url(#w)', 44);
    b += `<clipPath id="k">${rect(97, 274, 706, 636, '#fff', 44)}</clipPath><g clip-path="url(#k)">`;
    for (let i = 0; i < 9; i++) b += rect(97 + i * 80, 274, 3, 500, '#5FB3C4', 0, 'opacity="0.1"');
    for (let i = 0; i < 6; i++) b += rect(97, 330 + i * 80, 706, 3, '#5FB3C4', 0, 'opacity="0.1"');
    b += path('M330 274 L570 274 L720 860 L180 860 Z', 'url(#l)') + rect(97, 800, 706, 120, '#0A1A22') + rect(97, 796, 706, 6, '#4C8A98', 0, 'opacity="0.6"') + rect(330, 274, 240, 22, '#20303A', 8) + rect(344, 280, 212, 12, '#DFF7FF', 6) + '</g>';
    b += ell(450, 862, 252, 40, '#04090D') + ell(450, 852, 250, 40, 'url(#ch)') + ell(450, 846, 238, 34, '#14242D') + ell(450, 844, 200, 26, '#1D3440');
    for (const [x, y] of [[88, 262], [812, 262], [88, 918], [812, 918]]) b += circ(x, y, 9, '#8E99A2') + circ(x - 1, y - 1, 7, '#EEF2F5') + rect(x - 6, y - 1.5, 12, 3, '#59626A');
    // Ekran
    b += rect(66, 984, 768, 124, '#5A1209', 26) + rect(70, 984, 760, 118, '#20252B', 24) + rect(84, 996, 732, 94, '#04120E', 16) + rect(84, 996, 732, 94, 'url(#e)', 16);
    // Beş çekmece
    b += rect(60, 1156, 780, 232, '#5A1209', 26) + rect(64, 1156, 772, 226, '#20252B', 24);
    for (let i = 0; i < 5; i++) { const x = 76 + i * 151; b += rect(x, 1168, 144, 202, 'url(#ch)', 16) + rect(x + 6, 1174, 132, 144, '#0C1014', 12) + rect(x + 9, 1178, 126, 137, 'url(#q)', 10) + rect(x + 14, 1326, 116, 36, '#8E6414', 8) + rect(x + 15, 1326, 114, 33, '#F7EBCB', 7); }
    // Tabela
    b += rect(140, 40, 620, 172, '#000', 44, 'opacity="0.35"') + rect(136, 26, 628, 172, '#7A5410', 44) + rect(136, 22, 628, 170, 'url(#g)', 42) + rect(166, 52, 568, 110, '#7E1E12', 26) + rect(170, 56, 560, 102, '#F7EBCB', 23);
    b += `<text x="450" y="129" ${FONT} font-size="62" font-weight="bold" fill="#A32A1C" text-anchor="middle" letter-spacing="3" textLength="516" lengthAdjust="spacingAndGlyphs">SÖKMATİK 3000</text>`;
    return svg(1000, 1480, b, lg3('r', '#D94A36', '#C23A28', '#8E2214') + lg3('g', '#FFE9A6', '#D9A93A', '#8E6414', 1) + lg3('ch', '#8E99A2', '#F4F7F9', '#7D8891') + lg3('cv', '#F4F7F9', '#A9B3BB', '#6A747C', 1) + rg('w', '#2F6B7C', '#0C2029', 0.5, 0.35, 0.75) +
      '<linearGradient id="l" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#DFF7FF" stop-opacity="0.42"/><stop offset="1" stop-color="#DFF7FF" stop-opacity="0.02"/></linearGradient>' + lg('q', '#15191D', '#434C54', 1) + lg('e', '#0A3324', '#04120E', 1));
  }
  /** Kavrayıcı el: sağa bakar, ucu (200,65). 200x130 */
  function takeClaw() {
    let b = '';
    for (const k of [1, -1]) b += `<g transform="translate(0 65) scale(1 ${k})">` + path('M58 -8 L96 -58 L166 -58 L200 -34 L200 -14 L186 -14 L160 -34 L110 -34 L86 0 Z', '#3E1A08') + path('M62 -10 L98 -54 L164 -54 L196 -32 L196 -18 L188 -18 L162 -40 L106 -40 L84 -8 Z', 'url(#o)') + rect(184, -34, 16, 26, '#14181C', 5) + '</g>';
    b += rect(0, 38, 34, 54, 'url(#c)', 6) + circ(62, 65, 38, '#20252B') + circ(62, 63, 33, 'url(#c)') + circ(62, 63, 13, '#39424B') + circ(59, 60, 5, '#DCE3E8');
    return svg(200, 130, b, lg('o', '#FFC24A', '#D9781E', 1) + lg3('c', '#F4F7F9', '#A9B3BB', '#59626A', 1));
  }
  /** Taklidi dışarı atan boks eldiveni: sağa bakar. 230x200 */
  function takeGlove() {
    const d = 'M56 44 C86 8 170 4 206 44 C234 78 226 146 188 172 C150 194 92 186 58 160 Z';
    let b = path(d, '#5A0F08', 'transform="translate(0 6)"') + path(d, 'url(#v)') + path('M92 34 C120 16 162 18 184 40 C160 36 120 38 96 54 Z', '#FFFFFF', 'opacity="0.45"');
    b += path('M84 150 C76 116 100 98 132 104 C160 110 166 132 150 146 C132 160 104 160 84 150 Z', '#8E1D12') + path('M86 144 C80 114 102 100 130 105 C156 110 160 128 146 140 C130 152 104 154 86 144 Z', '#E0503C');
    b += rect(14, 40, 52, 124, '#B9A98F', 14) + rect(14, 36, 52, 122, '#F7EBCB', 14) + rect(14, 80, 52, 12, '#C23A28') + rect(14, 104, 52, 12, '#C23A28') + rect(0, 76, 18, 44, '#59626A', 5);
    return svg(230, 200, b, rg('v', '#F0705A', '#B3281A', 0.45, 0.3, 0.8));
  }
  /** Kolun topuzu. 140x140 */
  function takeKnob() {
    return svg(140, 140, circ(72, 78, 60, '#000', 'opacity="0.35"') + circ(70, 70, 62, '#4A0C06') + circ(70, 70, 59, 'url(#v)') + ell(52, 42, 22, 13, '#FFFFFF', 'opacity="0.75" transform="rotate(-28 52 42)"') + line('M34 104 Q70 128 108 100', '#FF9A86', 5, 'opacity="0.5"'), rg('v', '#FF6A52', '#A31D10', 0.4, 0.32, 0.8));
  }

  // ================= DEVRE TAMİRİ 2: kapağı açık saat; TASARIM STÜDYOSU: duvar, tezgâh, kol =================
  /** Ceviz tezgâh, ışığı oyunda çizilir. 1020x1700 */
  function ctDesk() {
    const r = rnd(77); let b = rect(0, 0, 1020, 1700, '#4A2C1A');
    for (let i = 0; i < 7; i++) {
      const y = i * 243; b += rect(0, y, 1020, 240, ['#5A3520', '#523020', '#5E3922'][i % 3]) + rect(0, y, 1020, 4, '#7A4C30') + rect(0, y + 236, 1020, 6, '#2C180D');
      for (let k = 0; k < 7; k++) { const q = y + 18 + r() * 200, a = r() * 14 - 7; b += line(`M0 ${f(q)} C300 ${f(q + a)} 640 ${f(q - a)} 1020 ${f(q + a * 0.6)}`, '#3A2114', 2 + r() * 3, 'opacity="0.35"'); }
    }
    return svg(1020, 1700, b);
  }
  /** Kapağı açık büyük saat: üstte cam pencere (90,120 820x250), altta devre kartı (90,420 820x770), pil yuvası (500,1168). 1000x1300 */
  function ctWatch() {
    let b = '';
    for (const [x, y, h] of [[0, 300, 110], [0, 880, 110], [956, 300, 110], [956, 880, 110]]) b += rect(x, y + 6, 44, h, '#000', 12, 'opacity="0.35"') + rect(x, y, 44, h, '#59626A', 12) + rect(x + 3, y + 3, 38, h - 12, 'url(#s)', 10) + [1, 2, 3, 4].map(i => rect(x + 6, y + i * 20, 32, 5, '#69727A', 2)).join('');
    b += rect(30, 66, 940, 1200, '#000', 130, 'opacity="0.42"') + rect(24, 50, 952, 1200, '#4F5860', 128) + rect(24, 46, 952, 1192, 'url(#s)', 126) + rect(32, 52, 936, 1176, 'none', 118, 'stroke="#FFFFFF" stroke-width="4" opacity="0.65"');
    b += rect(56, 78, 888, 1128, '#6E7880', 100) + rect(60, 84, 880, 1118, '#20262C', 96) + rect(60, 90, 880, 1112, 'url(#b)', 94);
    for (const [x, y, a] of [[104, 128, 30], [896, 128, -40], [104, 1160, 70], [896, 1160, 15]]) b += screw(x, y, 21, a);
    // Üst pencere
    b += rect(132, 116, 736, 262, '#0A0D10', 44) + rect(136, 122, 728, 250, 'url(#g)', 40) + rect(136, 122, 728, 250, 'none', 40, 'stroke="#59626A" stroke-width="4"') + path('M170 126 L470 126 L330 368 L140 368 L140 160 Q144 130 170 126 Z', '#FFFFFF', 'opacity="0.045"');
    // Devre kartı
    b += rect(132, 414, 736, 744, '#0A0D10', 40) + rect(138, 422, 724, 732, 'url(#p)', 34) + `<clipPath id="k">${rect(138, 422, 724, 732, '#fff', 34)}</clipPath><g clip-path="url(#k)">`; const r = rnd(19);
    for (let i = 0; i < 26; i++) { const x = 120 + r() * 720, y = 430 + r() * 700, L = 40 + r() * 130, q = r() < 0.5 ? 1 : -1; b += line(`M${f(x)} ${f(y)} L${f(x + L)} ${f(y)} L${f(x + L + 36)} ${f(y + 36 * q)} L${f(x + L + 36)} ${f(y + 120 * q)}`, '#5B93C9', 4, 'opacity="0.22"') + circ(x, y, 6, '#5B93C9', 'opacity="0.35"'); }
    b += '</g>' + rect(138, 422, 724, 732, 'none', 34, 'stroke="#7FB0E0" stroke-width="3" opacity="0.4"');
    return svg(1000, 1300, b, lg3('s', '#F4F7F9', '#A9B3BB', '#6A747C') + lg('b', '#2B3239', '#15191D', 1) + lg('g', '#141B22', '#0B0F13', 1) + rg('p', '#24507E', '#142F50', 0.45, 0.4, 0.8));
  }
  /** Cımbız: ucu (20,20). 430x430 */
  function tweezer() {
    const arm = (d, c) => path(d, c);
    return svg(430, 430, `<g transform="rotate(45 20 20)">` + arm('M26 40 Q240 -6 520 26 L520 44 Q250 40 26 44 Z', '#000') .replace('/>', ' opacity="0.25"/>') + arm('M20 16 Q230 -40 540 4 L540 18 Q240 -8 20 20 Z', '#8E99A2') + arm('M20 16 Q230 -40 540 4 L540 10 Q240 -24 20 18 Z', '#F4F7F9') + arm('M20 24 Q230 78 540 34 L540 20 Q240 48 20 20 Z', '#69727A') + arm('M20 24 Q230 78 540 34 L540 28 Q240 62 20 22 Z', '#C9D1D8') + rect(400, -2, 150, 42, '#59626A', 12) + rect(400, -4, 150, 38, 'url(#m)', 12) + '</g>', lg3('m', '#F4F7F9', '#A9B3BB', '#69727A', 1));
  }
  /** Butik duvarı: lacivert çıtalar. 1020x1500, altı tezgâha oturur */
  function dsWall() {
    let b = rect(0, 0, 1020, 1500, '#1C2A40');
    for (let i = 0; i < 17; i++) { const x = i * 60; b += rect(x, 0, 60, 1500, 'url(#s)') + rect(x, 0, 3, 1500, '#0E1726') + rect(x + 7, 0, 3, 1500, '#4A648A', 0, 'opacity="0.5"'); }
    return svg(1020, 1500, b, lg3('s', '#2A3E5C', '#22344F', '#172438'));
  }
  /** Ceviz tezgâhın önü: üstte ışıklı kenar. 1020x240 */
  function dsCounter() {
    const r = rnd(5); let b = rect(0, 18, 1020, 222, '#3A2010') + rect(0, 34, 1020, 206, 'url(#w)');
    for (let i = 0; i < 9; i++) { const y = 52 + i * 20; b += line(`M0 ${y} C320 ${f(y + r() * 12 - 6)} 700 ${f(y + r() * 12 - 6)} 1020 ${f(y + r() * 8 - 4)}`, '#2C180D', 2 + r() * 2, 'opacity="0.3"'); }
    b += rect(0, 0, 1020, 38, '#2C180D') + rect(0, 0, 1020, 30, 'url(#t)') + rect(0, 0, 1020, 4, '#F0C490', 0, 'opacity="0.8"') + rect(0, 38, 1020, 14, '#000', 0, 'opacity="0.28"');
    return svg(1020, 240, b, lg('w', '#6B3E22', '#40230F', 1) + lg('t', '#B0713F', '#8A5230', 1));
  }
  /** Kol: solda lacivert ceket ve beyaz manşet, sağda elin üstü. 1240x640, saatin ortası (620,320) */
  function dsArm() {
    const skin = 'M250 122 C420 118 560 122 680 124 C800 120 900 92 1010 78 C1110 66 1190 74 1240 86 L1240 560 C1180 572 1090 566 1000 548 C900 528 800 516 680 516 C540 518 420 524 250 520 Z';
    let b = path(skin, '#000', 'opacity="0.35" transform="translate(0 22)"') + path('M900 520 C980 540 1040 590 1130 612 C1190 626 1230 620 1240 616 L1240 500 L900 480 Z', '#C98B60') + path(skin, 'url(#s)') + path(skin, 'url(#e)');
    b += path('M1010 78 C1110 66 1190 74 1240 86 L1240 120 C1160 104 1080 110 1000 130 Z', '#FFFFFF', 'opacity="0.12"');
    for (const [x, y, w] of [[1090, 190, 150], [1110, 310, 130], [1096, 430, 144]]) b += line(`M${x} ${y} Q${x + w * 0.6} ${y - 14} ${x + w} ${y - 4}`, '#B9794F', 6, 'opacity="0.4"');
    b += line('M820 220 Q900 214 960 190 M830 330 Q930 330 1000 316', '#B9794F', 5, 'opacity="0.3"');
    // Manşet ve ceket kolu
    b += rect(238, 92, 104, 458, '#000', 26, 'opacity="0.3"') + rect(230, 84, 104, 458, '#D9DEE6', 26) + rect(230, 84, 92, 454, 'url(#m)', 24) + circ(300, 470, 13, '#C9A24A') + circ(300, 467, 11, '#FFE9A6');
    b += path('M0 40 L236 62 Q262 66 262 92 L262 536 Q262 562 236 566 L0 596 Z', '#0E1828') + path('M0 40 L230 62 Q254 66 254 92 L254 532 Q254 556 230 560 L0 588 Z', 'url(#j)') + path('M0 40 L230 62 L250 84 L0 66 Z', '#5B7BA8', 'opacity="0.5"');
    for (let i = 0; i < 3; i++) b += circ(206, 430 + i * 44, 14, '#0E1828') + circ(204, 427 + i * 44, 11, '#C9A24A');
    return svg(1240, 640, b, lg('s', '#F3C49A', '#D79A6C', 1) + '<linearGradient id="e" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8A4E2A" stop-opacity="0.45"/><stop offset="0.16" stop-color="#8A4E2A" stop-opacity="0"/><stop offset="0.8" stop-color="#8A4E2A" stop-opacity="0"/><stop offset="1" stop-color="#6A3818" stop-opacity="0.55"/></linearGradient>' + lg3('m', '#FFFFFF', '#F2F5FA', '#C3CBD8') + lg3('j', '#33507C', '#263D61', '#16253D', 1));
  }

  const FN = {
    drop, polBench, polWheel, polMotor, polArm, scratch, burn, gear, barrel, tgBox, tgKnob, winBack, winGlass, foam, squeegee, floor, vacHead, vacBody,
    paw, cat, sky, skyline, midtown, facade, eave, chimney, dish, tank, laundry, awning, crate, pigeon, part, cleanMat, tray3, brushArt, sprayArt,
    clothArt, print, lint, suds, gearC, gearSlot, mvPlateDark, windBox, crownBody, crownShade,
    qzPlate, battery, oxide, swab, pcb, comp, iron, drum, arbor, holder, box5, takeMachine, takeClaw, takeGlove, takeKnob,
    ctDesk, ctWatch, tweezer, dsWall, dsCounter, dsArm,
  };
  for (const k of Object.keys(FN)) Art['mini_' + k] = FN[k]; // başka çizimlerin adlarıyla karışmasın

  function miniJobs() {
    const J = [];
    const add = (file, fn, args, scale) => {
      const m = /viewBox="0 0 ([\d.]+) ([\d.]+)"/.exec(FN[fn].apply(null, args));
      J.push({ file: 'Mini/' + file, fn: 'mini_' + fn, args, w: +m[1], h: +m[2], scale: scale || 1, trim: false, quantize: +m[1] >= 560 && !/sky|foam|glass|ds_arm|sm_/.test(file) });
    };
    // Saat temizliği
    add('clean_mat', 'cleanMat', []);
    add('tray3', 'tray3', []);
    add('t_brush', 'brushArt', [], 1.2);
    add('t_spray', 'sprayArt', [], 1.2);
    add('t_cloth', 'clothArt', [], 1.1);
    [3, 17, 41].forEach((s, i) => { add('print' + (i + 1), 'print', [s], 1.2); add('lint' + (i + 1), 'lint', [s + 5]); });
    [8, 29].forEach((s, i) => add('suds' + (i + 1), 'suds', [s]));
    add('drop', 'drop', []);
    // Pasta-polisaj
    add('pol_bench', 'polBench', []);
    add('pol_wheel', 'polWheel', []);
    add('pol_motor', 'polMotor', []);
    add('pol_arm', 'polArm', []);
    add('scratch_deep', 'scratch', [true]);
    add('scratch_fine', 'scratch', [false]);
    add('burn', 'burn', []);
    // Tamir: g sağlam çark, gb kırık çark, gs çarkın yuvası (16 gümüş, 22 bakır, 28 altın)
    for (const [z, c] of [[16, 'steel'], [22, 'copper'], [28, 'gold']]) {
      add('g' + z, 'gearC', [z, c], 1.3);
      add('gb' + z, 'gearC', [z, 'rust', true], 1.3);
      add('gs' + z, 'gearSlot', [z, c], 1.3);
    }
    add('g12', 'gearC', [12, 'blue'], 1.3); add('g19', 'gearC', [19, 'bronze'], 1.3); // kule makinesinin öteki çarkları
    add('gear_pinion', 'gear', [10, 'steel'], 1.3);
    add('mv_barrel', 'barrel', []);
    add('mv_dark', 'mvPlateDark', []);
    add('wind_box', 'windBox', []);
    add('crown_body', 'crownBody', []);
    add('crown_shade', 'crownShade', []);
    add('tg_box', 'tgBox', []);
    add('tg_knob', 'tgKnob', []);
    // Tamir çeşitleri: pil, devre, zemberek
    add('qz_plate', 'qzPlate', []);
    add('bat_new', 'battery', [false]);
    add('bat_old', 'battery', [true]);
    add('oxide', 'oxide', []);
    add('t_swab', 'swab', []);
    add('pcb', 'pcb', []);
    for (const k of ['cip', 'kristal', 'sigac']) { add('c_' + k, 'comp', [k]); add('cb_' + k, 'comp', [k, true]); }
    add('t_iron', 'iron', []);
    add('sp_drum', 'drum', [false]);
    add('sp_lid', 'drum', [true]);
    add('sp_arbor', 'arbor', [], 1.3);
    // Kendi saatin: toplama, söküm, söküm makinesi
    add('as_holder', 'holder', []);
    add('as_box', 'box5', []);
    add('sokmatik', 'takeMachine', []);
    add('sm_claw', 'takeClaw', [], 1.2);
    add('sm_glove', 'takeGlove', [], 1.2);
    add('sm_knob', 'takeKnob', [], 1.2);
    // Devre tamiri ve tasarım stüdyosu
    add('ct_desk', 'ctDesk', []);
    add('ct_watch', 'ctWatch', []);
    add('t_tweezer', 'tweezer', []);
    add('ds_wall', 'dsWall', []);
    add('ds_counter', 'dsCounter', []);
    add('ds_arm', 'dsArm', [], 1.4);
    // Dükkân temizliği
    add('win_back', 'winBack', []);
    add('win_glass', 'winGlass', []);
    add('foam', 'foam', []);
    add('squeegee', 'squeegee', []);
    add('floor', 'floor', []);
    add('vac_head', 'vacHead', []);
    add('vac_body', 'vacBody', []);
    add('paw', 'paw', []);
    for (const p of ['sleep', 'walk1', 'walk2']) add('cat_' + p, 'cat', [p]);
    // Kapkaç
    add('sky', 'sky', []);
    add('skyline', 'skyline', []);
    add('midtown', 'midtown', []);
    for (const k of Object.keys(FACADE)) add('facade_' + k, 'facade', [k]);
    add('eave', 'eave', []);
    add('ob_chimney', 'chimney', []);
    add('ob_dish', 'dish', []);
    add('ob_tank', 'tank', []);
    add('ob_laundry', 'laundry', []);
    add('ob_box', 'crate', []);
    add('awning', 'awning', []);
    add('pigeon1', 'pigeon', [0]);
    add('pigeon2', 'pigeon', [1]);
    // Eklemli koşucular: baş, gövde, üst/alt kol, üst/alt bacak
    for (const k of Object.keys(RUN)) for (const p of ['head', 'torso', 'armU', 'armL', 'legU', 'legL']) add('r_' + k + '_' + p, 'part', [k, p]);
    return J;
  }
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(miniJobs());
})(typeof window !== 'undefined' ? window : globalThis);
