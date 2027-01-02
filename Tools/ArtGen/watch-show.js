// Ultra lüks saatlerin 3D incelemede ÇALIŞAN parçaları (rulet çarkı, perde, piyano, müzik silindiri, motor bloğu, ters yüzün ikinci
// kadranı, ışıklar). Her saatin parçaları tek bir dokuda (Watch3D/<id>_show) toplanır, ışıklar hepsinde ortaktır
// (Watch3D/show_glow). Parçanın saatteki yeri (SVG birimi) ve dokudaki yeri Core/WatchShowArt.Generated.cs'e yazılır;
// şekli Core/WatchShape.Show.cs kurar, hareketi Core/WatchShow.cs verir.
(function (root) {
  const Art = root.Art;
  const T = (c, k) => Art.head.tone(c, k);
  const f1 = v => (+v).toFixed(1), f2 = v => (+v).toFixed(2);
  const D2R = Math.PI / 180;
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }

  // ------------------------------------------------------------------
  //  Ortak ışıklar: beyaz, saydam; rengi oyunda verilir
  // ------------------------------------------------------------------
  const radial = (id, stops) => `<radialGradient id="${id}">${stops.map(s => `<stop offset="${s[0]}" stop-color="#FFF" stop-opacity="${s[1]}"/>`).join('')}</radialGradient>`;
  /** Dallı şimşek: (0,0)'dan yukarı, boyu h. */
  function bolt(seed, h) {
    const r = seeded(seed), pts = [[0, 0]], n = 9;
    for (let i = 1; i <= n; i++) pts.push([(r() - 0.5) * 17 * Math.sin(i / n * Math.PI), -h * i / n]);
    const d = a => 'M' + a.map(p => f1(p[0]) + ' ' + f1(p[1])).join('L');
    let side = '';
    for (const k of [3, 5, 7]) {
      const p = pts[k], s = r() < 0.5 ? -1 : 1, a = [p];
      for (let j = 1; j <= 3; j++) a.push([p[0] + s * j * (3 + r() * 3), p[1] - j * (5 + r() * 4)]);
      side += `<path d="${d(a)}" stroke-width="1.1" opacity="0.8"/>`;
    }
    return `<g fill="none" stroke="#FFF" stroke-linejoin="round" stroke-linecap="round"><path d="${d(pts)}" stroke-width="9" opacity="0.12"/><path d="${d(pts)}" stroke-width="5" opacity="0.28"/><path d="${d(pts)}" stroke-width="2"/>${side}</g>`;
  }
  /** Kalp ritmi çizgisi (elektro): x 0..240, orta çizgi 0. */
  function ekg() {
    const b = x => `L${x + 18} 0 q5 -9 10 0 L${x + 38} 0 L${x + 42} 7 L${x + 49} -44 L${x + 57} 24 L${x + 62} 0 L${x + 74} 0 q7 -13 14 0 `;
    const d = 'M0 0 ' + b(4) + b(122) + 'L240 0';
    return `<g fill="none" stroke="#FFF" stroke-linejoin="round" stroke-linecap="round"><path d="${d}" stroke-width="9" opacity="0.16"/><path d="${d}" stroke-width="5" opacity="0.35"/><path d="${d}" stroke-width="2.4"/></g>`;
  }
  const GLOW = [
    { n: 'nokta', x: -32, y: -32, w: 64, h: 64, s: 2, svg: () => `<defs>${radial('gN', [[0, 1], [0.18, 0.75], [0.5, 0.22], [1, 0]])}</defs><circle r="32" fill="url(#gN)"/>` },
    { n: 'halka', x: -64, y: -64, w: 128, h: 128, s: 3, svg: () => `<defs>${radial('gH', [[0, 0], [0.7, 0], [0.86, 0.35], [0.91, 1], [0.95, 0.35], [1, 0]])}</defs><circle r="64" fill="url(#gH)"/>` },
    { n: 'yildiz', x: -32, y: -32, w: 64, h: 64, s: 3, svg: () => `<defs>${radial('gY', [[0, 0.9], [0.3, 0.3], [1, 0]])}</defs><circle r="15" fill="url(#gY)"/><path d="M0 -31 Q1.6 -1.6 31 0 Q1.6 1.6 0 31 Q-1.6 1.6 -31 0 Q-1.6 -1.6 0 -31Z" fill="#FFF"/>` },
    { n: 'kivilcim', x: -10, y: -40, w: 20, h: 80, s: 3, svg: () => `<defs><linearGradient id="gK" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF"/><stop offset="0.25" stop-color="#FFF" stop-opacity="0.7"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></linearGradient>${radial('gK2', [[0, 1], [1, 0]])}</defs><path d="M0 -33 Q3.4 -24 0 39 Q-3.4 -24 0 -33Z" fill="url(#gK)"/><circle cy="-29" r="9" fill="url(#gK2)" opacity="0.8"/>` },
    { n: 'simsek0', x: -20, y: -104, w: 40, h: 108, s: 3, svg: () => bolt(1771, 100) },
    { n: 'simsek1', x: -20, y: -104, w: 40, h: 108, s: 3, svg: () => bolt(90211, 100) },
    { n: 'simsek2', x: -20, y: -104, w: 40, h: 108, s: 3, svg: () => bolt(7013, 100) },
    { n: 'simsek3', x: -20, y: -104, w: 40, h: 108, s: 3, svg: () => bolt(445, 100) },
    { n: 'alev', x: -16, y: 0, w: 32, h: 72, s: 3, svg: () => `<defs><linearGradient id="gA" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF"/><stop offset="0.35" stop-color="#FFF" stop-opacity="0.75"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></linearGradient></defs><path d="M-8 0 Q-15 16 -9 34 Q-5 50 0 71 Q5 50 9 34 Q15 16 8 0Z" fill="url(#gA)" opacity="0.55"/><path d="M-4.5 0 Q-8 14 -4 30 Q-2 40 0 52 Q2 40 4 30 Q8 14 4.5 0Z" fill="url(#gA)"/>` },
    { n: 'ekg', x: 0, y: -50, w: 240, h: 84, s: 3, svg: ekg },
    { n: 'nota1', x: -16, y: -28, w: 32, h: 40, s: 3, svg: () => `<g fill="#FFF"><ellipse cx="-4" cy="5" rx="7" ry="5.2" transform="rotate(-22 -4 5)"/><path d="M0.6 4 V-25 H2.9 Q3.5 -17 9.5 -12.5 Q13.5 -8.5 10.5 -1.5 Q11.6 -8.4 2.9 -12.4 V4Z"/></g>` },
    { n: 'nota2', x: -20, y: -26, w: 40, h: 40, s: 3, svg: () => `<g fill="#FFF"><ellipse cx="-10" cy="7" rx="6.4" ry="4.8" transform="rotate(-22 -10 7)"/><ellipse cx="9" cy="3" rx="6.4" ry="4.8" transform="rotate(-22 9 3)"/><path d="M-6 6 V-19 L15 -24 V2 H12.8 V-15.6 L-3.8 -11.6 V6Z"/></g>` },
    { n: 'isin', x: -60, y: -120, w: 120, h: 120, s: 2, svg: () => `<defs><linearGradient id="gI" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#FFF" stop-opacity="0.75"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></linearGradient></defs><path d="M-5 0 L-50 -118 Q0 -128 50 -118 L5 0Z" fill="url(#gI)" opacity="0.35"/><path d="M-3 0 L-28 -118 Q0 -124 28 -118 L3 0Z" fill="url(#gI)" opacity="0.5"/>` },
  ];

  // ------------------------------------------------------------------
  //  Saatlerin kendi parçaları
  // ------------------------------------------------------------------
  /** Tourbillon kafesi: denge çarkı, yay ve üç kollu köprü; yarıçapı 30 birim. */
  function kafes(c) {
    let s = `<circle r="28.6" fill="none" stroke="${T(c, -0.6)}" stroke-width="3.4"/><circle r="28.6" fill="none" stroke="${c}" stroke-width="2"/>`;
    s += `<circle r="17" fill="none" stroke="#6E4A12" stroke-width="4.6"/><circle r="17" fill="none" stroke="#D2A54C" stroke-width="3.2"/>` + [20, 65, 110, 155, 200, 245, 290, 335].map(a => `<circle cx="${f1(17 * Math.cos(a * D2R))}" cy="${f1(17 * Math.sin(a * D2R))}" r="${a % 90 === 20 ? 2.3 : 1.5}" fill="#F3DDA0" stroke="#6E4A12" stroke-width="0.6"/>`).join('');
    s += `<path d="M0 -3 a3 3 0 0 1 0 7 a5.5 5.5 0 0 1 0 -11.6 a8 8 0 0 1 0 16 a10.5 10.5 0 0 1 0 -20.6" fill="none" stroke="#5C8FD6" stroke-width="1.4"/>`;
    for (let i = 0; i < 3; i++) s += `<g transform="rotate(${i * 120 + 10})"><path d="M-3.6 0 L-1.8 -24 Q-6 -27 -5 -29.6 H5 Q6 -27 1.8 -24 L3.6 0 Z" fill="${c}" stroke="${T(c, -0.72)}" stroke-width="1"/><path d="M-0.4 -2 L-0.2 -24 H1 L2.4 -2Z" fill="${T(c, 0.5)}"/><circle cy="-26.4" r="2.3" fill="#3A62B8" stroke="${T(c, -0.7)}" stroke-width="0.7"/></g>`;
    return s + `<circle r="5.6" fill="${c}" stroke="${T(c, -0.72)}" stroke-width="1.1"/><circle r="2.7" fill="#D0213A"/><circle cx="-0.8" cy="-0.8" r="0.9" fill="#FFB9C2"/>`;
  }
  /** Kadife perdenin tek pilesi: perde yan yana pilelerden kurulur, açılınca pileler kenarda toplanır. */
  function pile() {
    let s = `<defs><linearGradient id="pl" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#4A0A12"/><stop offset="0.3" stop-color="#8E1B26"/><stop offset="0.55" stop-color="#C43A45"/><stop offset="0.72" stop-color="#A12430"/><stop offset="1" stop-color="#4A0A12"/></linearGradient></defs><rect x="-9" y="-125" width="18" height="250" fill="url(#pl)"/>`;
    s += `<rect x="-9" y="101" width="18" height="24" fill="#B98A2C"/><path d="M-9 101 H9" stroke="#FFE3A0" stroke-width="3"/><path d="M-9 106 H9" stroke="#8A5A16" stroke-width="1.4"/>`;
    for (let i = 0; i < 6; i++) s += `<path d="M${-7.5 + i * 3} 108 V125" stroke="${i % 2 ? '#F0CB6E' : '#8A5A16'}" stroke-width="1.5"/>`;
    return s;
  }
  /** Kuyruklu piyano (üstten, tuşsuz): operaDial'dekinin aynısı, biraz büyük. */
  function piyano() {
    const g = '#D9A441';
    return `<path d="M118 262 V240 Q118 228 131 227 Q141 227 145 235 Q149 244 160 245 Q166 246 166 253 V262 Z" fill="#0C0D10" stroke="${g}" stroke-width="1.6"/><path d="M123 256 V241 Q124 233 131 233 Q138 233 141 240 Q146 249 158 250 V256 Z" fill="#8A5A24"/>` +
      [126, 130, 134, 138, 142, 147, 152].map((x, i) => `<path d="M${x} 256 V${[240, 236, 236, 239, 245, 249, 251][i]}" stroke="#F3DDA0" stroke-width="0.8"/>`).join('') + `<rect x="116.4" y="259" width="51.2" height="10" rx="1.4" fill="#F4F4EE" stroke="${g}" stroke-width="1"/>` +
      Array.from({ length: 11 }, (_, i) => `<path d="M${120.6 + i * 4.3} 259.5 V268.5" stroke="#8A8A84" stroke-width="0.5"/>`).join('') + [0, 1, 3, 4, 5, 7, 8, 10].map(i => `<rect x="${119.3 + i * 4.3}" y="259.5" width="2.6" height="5.4" fill="#0C0D10"/>`).join('');
  }
  /** Müzik silindirinin açılmış yüzü: pirinç üstünde sıra sıra iğneler. Boy x, çevre y. */
  function silindir() {
    const r = seeded(5309);
    let s = `<rect width="74" height="94" fill="#D8A93F"/>`;
    for (let i = 0; i < 37; i++) s += `<path d="M${i * 2 + 1} 0 V94" stroke="#B98A2C" stroke-width="0.5"/>`;
    for (let i = 0; i < 190; i++) {
      const x = 2 + Math.floor(r() * 36) * 2, y = 2 + r() * 90;
      s += `<circle cx="${x}" cy="${f1(y)}" r="0.95" fill="#4A320C"/><circle cx="${f1(x - 0.35)}" cy="${f1(y - 0.4)}" r="0.45" fill="#FFF3C8"/>`;
    }
    return s;
  }
  /** Motor bloğu: içi görünen iki sıra silindir, pistonsuz (pistonlar ayrı döner). */
  const CYL = [];
  for (let row = 0; row < 2; row++) for (let i = 0; i < 4; i++) CYL.push({ x: 160 + i * 21 + row * 4 + 8, y: 300 + row * 44 + 20, tilt: row ? 8 : -8 });
  function blok() {
    let s = `<rect x="144" y="292" width="112" height="102" rx="9" fill="#23262B" stroke="#7A828C" stroke-width="2.4"/><rect x="149" y="297" width="102" height="92" rx="6" fill="none" stroke="#3B4048" stroke-width="1.4"/>`;
    for (const [x, y] of [[151, 299], [249, 299], [151, 387], [249, 387]]) s += `<circle cx="${x}" cy="${y}" r="2.6" fill="#AEB6C0" stroke="#4A5058" stroke-width="0.8"/>`;
    for (const c of CYL) s += `<g transform="translate(${c.x} ${c.y}) rotate(${c.tilt})"><rect x="-8.6" y="-20.6" width="17.2" height="41.2" rx="7.6" fill="#0C0E12" stroke="#C6CFD8" stroke-width="1.8"/><path d="M-5.6 -15 V15" stroke="#5B6B7A" stroke-width="1.6" opacity="0.7"/></g>`;
    return s + `<rect x="146" y="339.4" width="108" height="7.2" rx="3.6" fill="#8D959E" stroke="#4A5058" stroke-width="0.9"/>`;
  }
  const piston = () => `<rect x="-1.8" y="2" width="3.6" height="17" rx="1.6" fill="#8D959E" stroke="#3C424A" stroke-width="0.7"/><rect x="-6.3" y="-7" width="12.6" height="13" rx="2.6" fill="#DDE3E9" stroke="#5A626B" stroke-width="1"/><path d="M-5.8 -3.4 H5.8 M-5.8 -0.8 H5.8" stroke="#6C747C" stroke-width="1.1"/><path d="M-4.4 -5.6 V4.4" stroke="#FFF" stroke-width="1.6" opacity="0.7"/>`;
  function disli(c, n, R) {
    let s = '';
    for (let i = 0; i < n; i++) s += `<rect x="-1.6" y="${-R}" width="3.2" height="5" rx="0.8" fill="${c}" stroke="${T(c, -0.6)}" stroke-width="0.6" transform="rotate(${f1(i * 360 / n)})"/>`;
    s += `<circle r="${R - 3.4}" fill="${c}" stroke="${T(c, -0.65)}" stroke-width="1"/>` + [0, 72, 144, 216, 288].map(a => `<circle cx="${f1((R * 0.47) * Math.cos(a * D2R))}" cy="${f1((R * 0.47) * Math.sin(a * D2R))}" r="${f1(R * 0.15)}" fill="#14161A"/>`).join('');
    return s + `<circle r="${f1(R * 0.2)}" fill="#D0213A" stroke="#6E0E1C" stroke-width="0.8"/>`;
  }
  /** Çift tourbillonun boş yuvası (kafesler üç boyutlu döner). */
  function yuva(c) {
    let s = `<circle r="35.5" fill="${T(c, 0.35)}" stroke="${T(c, -0.7)}" stroke-width="1"/><circle r="33" fill="#0E0F13"/>`;
    for (let i = 0; i < 48; i++) s += `<rect x="-0.5" y="-32" width="1" height="${i % 4 ? 2.2 : 4.4}" fill="#C9CFD6" transform="rotate(${i * 7.5})"/>`;
    return s;
  }
  /** Ters yüzün ikinci kadranı: gece göğü ve İstanbul. Ortası makinenin camı için deliktir (yarıçap 85). */
  function arka() {
    const r = seeded(1453), x0 = 114, y0 = 144, w = 172, h = 272, g = '#E3BE6A';
    let s = `<defs><linearGradient id="gok" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0B1440"/><stop offset="0.6" stop-color="#1D2F72"/><stop offset="0.85" stop-color="#45508F"/><stop offset="1" stop-color="#7A6A9A"/></linearGradient><clipPath id="ak"><path clip-rule="evenodd" d="M${x0 + 6} ${y0} H${x0 + w - 6} Q${x0 + w} ${y0} ${x0 + w} ${y0 + 6} V${y0 + h - 6} Q${x0 + w} ${y0 + h} ${x0 + w - 6} ${y0 + h} H${x0 + 6} Q${x0} ${y0 + h} ${x0} ${y0 + h - 6} V${y0 + 6} Q${x0} ${y0} ${x0 + 6} ${y0}Z M200 195 A85 85 0 1 0 200 365 A85 85 0 1 0 200 195Z"/></clipPath></defs><g clip-path="url(#ak)"><rect x="${x0}" y="${y0}" width="${w}" height="${h}" fill="url(#gok)"/>`;
    for (let i = 0; i < 120; i++) s += `<circle cx="${f1(x0 + r() * w)}" cy="${f1(y0 + r() * h * 0.75)}" r="${f2(0.4 + r() * 1.1)}" fill="#FFF" opacity="${f2(0.45 + r() * 0.55)}"/>`;
    // Hilal
    s += `<path d="M262 160 a15 15 0 1 0 9 24 a12.5 12.5 0 1 1 -9 -24Z" fill="#F7E3A6"/>`;
    s += `<circle cx="146" cy="172" r="17" fill="none" stroke="${g}" stroke-width="1.4" opacity="0.9"/>` + Array.from({ length: 12 }, (_, i) => `<path d="M146 157 V${i % 3 ? 159.4 : 161.4}" stroke="${g}" stroke-width="${i % 3 ? 0.9 : 1.6}" transform="rotate(${i * 30} 146 172)"/>`).join('') + `<path d="M146 172 L139 165 M146 172 L157 168" stroke="#FFF2CC" stroke-width="1.7" stroke-linecap="round"/><circle cx="146" cy="172" r="1.7" fill="#FFF2CC"/>`;
    // Siluet: Galata Kulesi, camiler, kız kulesi; altında Boğaz
    const S = '#0A0F2B';
    const minare = (x, b, t) => `<path d="M${x - 1.3} ${b} V${t} L${x} ${t - 8} L${x + 1.3} ${t} V${b}Z"/><rect x="${x - 2.2}" y="${t + 5}" width="4.4" height="1.5"/>`;
    const cami = (x, b, R) => `<path d="M${x - R} ${b} A${R} ${R * 0.9} 0 0 1 ${x + R} ${b}Z"/><path d="M${x - R * 1.7} ${b + 1} A${R * 0.7} ${R * 0.55} 0 0 1 ${x - R * 0.4} ${b + 1}Z M${x + R * 0.4} ${b + 1} A${R * 0.7} ${R * 0.55} 0 0 1 ${x + R * 1.7} ${b + 1}Z"/><rect x="${x - R * 1.7}" y="${b}" width="${R * 3.4}" height="12"/><path d="M${x} ${b - R * 0.9 - 4} V${b - R * 0.9}" stroke="${S}" stroke-width="1"/>`;
    s += `<g fill="${S}"><path d="M114 398 Q150 388 200 393 Q252 388 286 397 V416 H114Z"/>${cami(212, 386, 13)}${minare(188, 394, 360)}${minare(236, 394, 360)}${minare(194, 394, 368)}${minare(230, 394, 368)}<path d="M139 394 V366 H151 V394Z M137.4 367 H152.6 L150 362 H140Z M140 362 L145 344 L150 362Z"/><path d="M262 400 V384 H274 V400Z M264 384 V377 H272 V384Z M264 377 L268 370 L272 377Z"/></g>`;
    s += [[143, 372], [147, 380], [203, 389], [212, 391], [221, 389], [267, 388], [160, 399], [176, 398], [250, 398]].map(p => `<rect x="${p[0]}" y="${p[1]}" width="1.8" height="2.6" fill="#FFD36B"/>`).join('');
    s += `<rect x="114" y="404" width="172" height="12" fill="#101B4A"/>` + Array.from({ length: 14 }, () => `<path d="M${f1(118 + r() * 156)} ${f1(405.5 + r() * 9)} h${f1(4 + r() * 9)}" stroke="#8FA2E0" stroke-width="0.9" opacity="0.7"/>`).join('');
    return s + `</g><circle cx="200" cy="280" r="86" fill="none" stroke="${g}" stroke-width="1.6"/><rect x="${x0 + 1}" y="${y0 + 1}" width="${w - 2}" height="${h - 2}" rx="5" fill="none" stroke="${g}" stroke-width="1.8"/>`;
  }

  const cage = c => ({ n: 'kafes', x: -31, y: -31, w: 62, h: 62, s: 4, svg: () => kafes(c) });
  const SHOW = {
    t5_yakup_kumarhane: [{ n: 'cark', x: 72, y: 152, w: 256, h: 256, s: 4, svg: () => Art.gem.roulette(126, true, true) }],
    t5_hublo_morsafir: [cage('#D9DEE4')],
    t5_sekio_kodo: [cage('#D9DEE4')],
    t5_tagg_plazma: [cage('#D9DEE4')],
    t5_yakup_supermotor: [cage('#D9DEE4'), { n: 'blok', x: 140, y: 288, w: 120, h: 110, s: 5, svg: blok }, { n: 'piston', x: -8, y: -9, w: 16, h: 30, s: 7, svg: piston }, { n: 'disli', x: -13, y: -13, w: 26, h: 26, s: 7, svg: () => disli('#B7BEC6', 14, 12) }],
    t5_luiviton_tambur: [cage('#E3BE5C')],
    t5_yakup_opera: [cage('#E3BE5C'), { n: 'pile', x: -9, y: -125, w: 18, h: 250, s: 3, svg: pile }, { n: 'piyano', x: 114, y: 224, w: 56, h: 48, s: 8, svg: piyano }, { n: 'silindir', x: 0, y: 0, w: 74, h: 94, s: 5, svg: silindir }],
    t5_purnel_kacis: [{ n: 'yuva', x: -37, y: -37, w: 74, h: 74, s: 4, svg: () => yuva('#C8323C') }],
    t5_yeger_tersyuz: [cage('#D9DEE4'), { n: 'arka', x: 112, y: 142, w: 176, h: 276, s: 4, svg: arka }],
  };

  /** Parçaları rafa dizer gibi tek dokuya yerleştirir (en yüksekten alçağa). */
  function pack(list, max) {
    const pad = 6, items = list.map(p => ({ p, w: Math.ceil(p.w * p.s), h: Math.ceil(p.h * p.s) })).sort((a, b) => b.h - a.h);
    const W = Math.min(max, Math.max(...items.map(i => i.w + 2 * pad), Math.ceil(Math.sqrt(items.reduce((a, i) => a + (i.w + pad) * (i.h + pad), 0)) * 1.1)));
    let x = pad, y = pad, row = 0;
    for (const i of items) {
      if (x + i.w + pad > W) { x = pad; y += row + pad; row = 0; }
      i.x = x; i.y = y; x += i.w + pad; row = Math.max(row, i.h);
    }
    return { W, H: y + row + pad, items };
  }
  function atlas(list) {
    const a = pack(list, 2048);
    const b = a.items.map(i => `<svg x="${i.x}" y="${i.y}" width="${i.w}" height="${i.h}" viewBox="${i.p.x} ${i.p.y} ${i.p.w} ${i.p.h}">${i.p.svg()}</svg>`).join('');
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${a.W} ${a.H}" width="${a.W}" height="${a.H}">${b}</svg>`;
  }
  Art.showGlow = () => atlas(GLOW);
  Art.showParts = id => atlas(SHOW[id]);
  /** Core/WatchShowArt.Generated.cs için: her parçanın saatteki kutusu ve dokudaki yeri (v aşağıdan yukarı). */
  Art.showInfo = () => {
    const out = [];
    const add = (key, list) => {
      const a = pack(list, 2048);
      for (const i of a.items) out.push({ key, n: i.p.n, x: i.p.x, y: i.p.y, w: i.p.w, h: i.p.h, u0: i.x / a.W, v0: 1 - (i.y + i.h) / a.H, u1: (i.x + i.w) / a.W, v1: 1 - i.y / a.H });
    };
    add('', GLOW);
    for (const id of Object.keys(SHOW)) add(id, SHOW[id]);
    return out;
  };
  const base = Art.jobs;
  Art.jobs = function (catalog) {
    const J = base(catalog);
    const add = (file, fn, args, list) => { const a = pack(list, 2048); J.push({ file, fn, args, w: a.W, h: a.H, scale: 1, trim: false, tex3d: true, max3d: 2048 }); };
    add('Watch3D/show_glow', 'showGlow', [], GLOW);
    for (const id of Object.keys(SHOW)) add('Watch3D/' + id + '_show', 'showParts', [id], SHOW[id]);
    return J;
  };
})(typeof window !== 'undefined' ? window : globalThis);
