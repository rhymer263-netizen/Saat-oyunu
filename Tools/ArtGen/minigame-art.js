// Mini oyun çizimleri: dükkân temizliği (tezgâh yakın planı, bez, süpürge, faraş, çöpler) ve
// kapkaççı kovalamacası (çarşı sokağı, arkadan koşan karakterler, engeller).
// art.js'ten sonra yüklenir ve window.Art'a eklenir. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art;
  const shade = Art.shade;

  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }
  const f1 = v => v.toFixed(1);
  const poly = (pts, fill, extra) => `<polygon points="${pts.map(p => f1(p[0]) + ',' + f1(p[1])).join(' ')}" fill="${fill}" ${extra || ''}/>`;

  // ==================================================================
  //  TEMİZLİK
  // ==================================================================

  /** Tezgâhın yukarıdan yakın görünüşü: cilalı ahşap çerçeve, içi kadife. 1000 x 720 */
  function cleanCounter() {
    const defs = `
      <linearGradient id="wood" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#B07A48"/><stop offset="0.5" stop-color="#8A5530"/><stop offset="1" stop-color="#6A3E22"/></linearGradient>
      <radialGradient id="vel" cx="0.5" cy="0.45" r="0.75"><stop offset="0" stop-color="#6A2638"/><stop offset="1" stop-color="#2E0E18"/></radialGradient>`;
    let b = `<rect x="0" y="0" width="1000" height="720" rx="34" fill="url(#wood)"/>`;
    const r = seeded(11);
    for (let i = 0; i < 26; i++) {
      const y = 8 + r() * 704;
      b += `<path d="M0 ${f1(y)} Q500 ${f1(y + (r() - 0.5) * 30)} 1000 ${f1(y + (r() - 0.5) * 20)}" stroke="#4A2A14" stroke-width="${f1(1 + r() * 2)}" fill="none" opacity="0.18"/>`;
    }
    b += `<rect x="6" y="6" width="988" height="708" rx="30" fill="none" stroke="#D9A46C" stroke-width="5" opacity="0.6"/>`;
    b += `<rect x="54" y="54" width="892" height="612" rx="14" fill="#3A1F10"/>`;
    b += `<rect x="62" y="62" width="876" height="596" rx="10" fill="url(#vel)"/>`;
    b += `<rect x="62" y="62" width="876" height="40" rx="10" fill="#000" opacity="0.28"/>`;
    // Kadifede küçük yastık yuvaları (saatler bunların üstüne konur)
    for (let row = 0; row < 2; row++)
      for (let col = 0; col < 4; col++) {
        const cx = 170 + col * 220, cy = 220 + row * 290;
        b += `<ellipse cx="${cx}" cy="${cy + 92}" rx="78" ry="16" fill="#000" opacity="0.25"/>`;
      }
    return svg(1000, 720, b, defs);
  }

  /** Tezgâh camı: yansımalar ve kenar parlaması (saatlerin üstüne biner). 1000 x 720 */
  function cleanGlass() {
    let b = `<rect x="62" y="62" width="876" height="596" rx="10" fill="#E8F4FF" opacity="0.06"/>`;
    for (const [x, w] of [[140, 90], [300, 40], [560, 120], [760, 50]])
      b += `<path d="M${x} 62 L${x + w} 62 L${x + w - 260} 658 L${x - 260} 658 Z" fill="#FFFFFF" opacity="0.07"/>`;
    b += `<rect x="62" y="62" width="876" height="596" rx="10" fill="none" stroke="#FFFFFF" stroke-width="4" opacity="0.25"/>`;
    b += `<path d="M80 80 L300 80" stroke="#FFFFFF" stroke-width="6" stroke-linecap="round" opacity="0.35"/>`;
    return svg(1000, 720, b);
  }

  /** Parmak izi lekesi (yağlı iz). 150 x 170 */
  function smudgeFinger() {
    let b = '';
    for (let i = 0; i < 9; i++) {
      const rx = 14 + i * 7, ry = 18 + i * 8.5;
      b += `<ellipse cx="75" cy="88" rx="${rx}" ry="${ry}" fill="none" stroke="#C8C2B4" stroke-width="4" stroke-dasharray="${18 + i * 3} 7" opacity="${f1(0.85 - i * 0.05)}"/>`;
    }
    b += `<ellipse cx="75" cy="88" rx="70" ry="80" fill="#D8D2C2" opacity="0.18"/>`;
    return svg(150, 170, b);
  }

  /** Çay bardağının bıraktığı halka lekesi. 200 x 200 */
  function smudgeRing() {
    const r = seeded(5);
    let b = `<circle cx="100" cy="100" r="74" fill="none" stroke="#8A5A2A" stroke-width="12" opacity="0.55"/>`;
    b += `<circle cx="100" cy="100" r="80" fill="none" stroke="#6A4020" stroke-width="3" opacity="0.4"/>`;
    for (let i = 0; i < 7; i++) {
      const a = r() * Math.PI * 2, d = 74 + (r() - 0.5) * 10;
      b += `<circle cx="${f1(100 + Math.cos(a) * d)}" cy="${f1(100 + Math.sin(a) * d)}" r="${f1(5 + r() * 9)}" fill="#7A4A22" opacity="0.45"/>`;
    }
    b += `<circle cx="100" cy="100" r="64" fill="#B07840" opacity="0.12"/>`;
    return svg(200, 200, b);
  }

  /** Sarı mikrofiber bez (buruşuk). 240 x 220 */
  function cloth() {
    const defs = `<linearGradient id="cl" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFE066"/><stop offset="1" stop-color="#F2A81D"/></linearGradient>`;
    let b = `<path d="M30 70 Q20 30 70 26 Q120 6 170 24 Q222 30 214 84 Q232 130 206 170 Q190 210 130 200 Q70 214 40 182 Q8 140 30 70 Z" fill="#000" opacity="0.25" transform="translate(6 8)"/>`;
    b += `<path d="M30 70 Q20 30 70 26 Q120 6 170 24 Q222 30 214 84 Q232 130 206 170 Q190 210 130 200 Q70 214 40 182 Q8 140 30 70 Z" fill="url(#cl)"/>`;
    for (const d of ['M60 60 Q110 90 170 60', 'M50 120 Q110 150 190 110', 'M80 170 Q130 150 180 170', 'M120 40 Q100 110 130 190'])
      b += `<path d="${d}" stroke="#C98010" stroke-width="7" fill="none" stroke-linecap="round" opacity="0.55"/>`;
    for (const d of ['M64 52 Q110 80 166 52', 'M52 112 Q110 140 186 102'])
      b += `<path d="${d}" stroke="#FFF6C8" stroke-width="4" fill="none" stroke-linecap="round" opacity="0.7"/>`;
    // dikiş kenarı
    b += `<path d="M30 70 Q20 30 70 26 Q120 6 170 24 Q222 30 214 84" stroke="#E0901A" stroke-width="3" fill="none" stroke-dasharray="6 5"/>`;
    return svg(240, 220, b, defs);
  }

  /** Dükkânın zemini, yukarıdan: mermer dama karolar; üstte tezgâhın ayağı. 1000 x 1100 */
  function cleanFloor() {
    const defs = `<linearGradient id="kick" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8A5530"/><stop offset="1" stop-color="#4A2A14"/></linearGradient>
      <radialGradient id="vig" cx="0.5" cy="0.5" r="0.75"><stop offset="0.6" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.35"/></radialGradient>`;
    const r = seeded(21);
    let b = '';
    const T = 125;
    for (let y = 0; y < 1100; y += T)
      for (let x = 0; x < 1000; x += T) {
        const light = ((x + y) / T) % 2 === 0;
        b += `<rect x="${x}" y="${y}" width="${T}" height="${T}" fill="${light ? '#EDE4D2' : '#B9AD98'}"/>`;
        for (let k = 0; k < 2; k++) {
          const sx = x + r() * T, sy = y + r() * T;
          b += `<path d="M${f1(sx)} ${f1(sy)} q${f1((r() - 0.5) * 60)} ${f1((r() - 0.5) * 30)} ${f1((r() - 0.5) * 80)} ${f1((r() - 0.5) * 60)}" stroke="${light ? '#C9BEA8' : '#8E8370'}" stroke-width="2" fill="none" opacity="0.7"/>`;
        }
      }
    for (let x = 0; x <= 1000; x += T) b += `<rect x="${x - 1.5}" y="0" width="3" height="1100" fill="#7A705E" opacity="0.5"/>`;
    for (let y = 0; y <= 1100; y += T) b += `<rect x="0" y="${y - 1.5}" width="1000" height="3" fill="#7A705E" opacity="0.5"/>`;
    // Tezgâhın ayak tahtası ve gölgesi
    b += `<rect x="0" y="0" width="1000" height="96" fill="url(#kick)"/><rect x="0" y="96" width="1000" height="26" fill="#000" opacity="0.22"/>`;
    b += `<rect x="0" y="86" width="1000" height="10" fill="#C08A55"/>`;
    // Kapı paspası (sağ alt)
    b += `<rect x="700" y="930" width="270" height="150" rx="14" fill="#6E2E2A"/><rect x="714" y="944" width="242" height="122" rx="8" fill="none" stroke="#C8A060" stroke-width="5"/>`;
    b += `<text x="835" y="1016" ${FONT} font-size="30" font-weight="bold" fill="#E8C98A" text-anchor="middle">HOŞ GELDİNİZ</text>`;
    b += `<rect x="0" y="0" width="1000" height="1100" fill="url(#vig)"/>`;
    return svg(1000, 1100, b, defs);
  }

  /** Çalı süpürgesi: sap yukarıda, süpürge ucu aşağıda. 300 x 640 */
  function broom() {
    const defs = `<linearGradient id="stick" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#C98E52"/><stop offset="0.5" stop-color="#E8B57A"/><stop offset="1" stop-color="#9A6232"/></linearGradient>
      <linearGradient id="straw" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#E7C66A"/><stop offset="1" stop-color="#B8892E"/></linearGradient>`;
    let b = `<rect x="138" y="0" width="24" height="420" rx="12" fill="url(#stick)"/>`;
    b += `<circle cx="150" cy="14" r="16" fill="#C0392B"/>`;
    b += `<path d="M118 396 L182 396 L262 620 Q150 648 38 620 Z" fill="url(#straw)"/>`;
    const r = seeded(9);
    for (let i = 0; i < 42; i++) {
      const t = i / 41, x0 = 122 + t * 56, x1 = 44 + t * 212 + (r() - 0.5) * 10;
      b += `<path d="M${f1(x0)} 400 L${f1(x1)} ${f1(616 + r() * 14)}" stroke="${r() < 0.5 ? '#A8782A' : '#F4DA88'}" stroke-width="${f1(2 + r() * 2)}" opacity="0.8"/>`;
    }
    for (const y of [410, 440]) b += `<path d="M${f1(118 - (y - 396) * 0.36)} ${y} L${f1(182 + (y - 396) * 0.36)} ${y}" stroke="#C0392B" stroke-width="9" stroke-linecap="round"/>`;
    return svg(300, 640, b, defs);
  }

  /** Faraş (yukarıdan): ağzı yukarıda, sapı aşağıda. 320 x 260 */
  function dustpan() {
    const defs = `<linearGradient id="pan" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2E7DD1"/><stop offset="1" stop-color="#1B4F8A"/></linearGradient>`;
    let b = `<path d="M20 30 L300 30 L276 176 Q160 196 44 176 Z" fill="#000" opacity="0.25" transform="translate(5 8)"/>`;
    b += `<path d="M20 30 L300 30 L276 176 Q160 196 44 176 Z" fill="url(#pan)"/>`;
    b += `<path d="M20 30 L300 30 L298 44 L22 44 Z" fill="#9CC8F2"/>`;
    b += `<path d="M56 60 L264 60 L248 160 Q160 174 72 160 Z" fill="#163E6C" opacity="0.55"/>`;
    for (let i = 0; i < 5; i++) b += `<path d="M${80 + i * 40} 70 L${86 + i * 37} 150" stroke="#5FA0E0" stroke-width="5" opacity="0.4" stroke-linecap="round"/>`;
    b += `<rect x="146" y="176" width="28" height="80" rx="12" fill="#1B4F8A"/><circle cx="160" cy="240" r="7" fill="#9CC8F2"/>`;
    return svg(320, 260, b, defs);
  }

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

  // ==================================================================
  //  KOVALAMACA
  // ==================================================================
  // Sokak perspektifi (Unity'deki ChaseMinigame ile aynı formül):
  //   s(z) = D / (D + z), yer çizgisi y = HY + GH * s, x = 540 + X * s, yükseklik H -> y - H * s
  const D = 6, HY = 620, GH = 720;
  const S = z => D / (D + z);
  const P = (X, H, z) => { const s = S(z); return [540 + X * s, HY + GH * s - H * s]; };
  const quad = (X0, H0, X1, H1, z0, z1, fill, extra) =>
    poly([P(X0, H0, z0), P(X1, H1, z0), P(X1, H1, z1), P(X0, H0, z1)], fill, extra);
  // Duvar düzlemindeki dikdörtgen (sabit X, z0..z1, H0..H1)
  const wallRect = (X, z0, z1, H0, H1, fill, extra) => poly([P(X, H0, z0), P(X, H1, z0), P(X, H1, z1), P(X, H0, z1)], fill, extra);

  const AWNINGS = [['#C0392B', '#F4EBD8'], ['#1E7A5A', '#F4EBD8'], ['#2E5C9A', '#F4EBD8'], ['#E0A43A', '#6A3E1E'], ['#7A3E8A', '#F4EBD8'], ['#D35400', '#FFF1D6']];
  const WALLS = ['#E8D2B0', '#D9B99A', '#EADBC0', '#CDA98A', '#E2C7A4'];

  function chaseStreet() {
    const W = 1080, H = 1600;
    const defs = `<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6FB3E6"/><stop offset="0.75" stop-color="#CFE6F2"/><stop offset="1" stop-color="#F6E2B8"/></linearGradient>
      <linearGradient id="road" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9A9188"/><stop offset="1" stop-color="#5E5852"/></linearGradient>
      <linearGradient id="walk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#D8CCB4"/><stop offset="1" stop-color="#B8A88A"/></linearGradient>`;
    const r = seeded(31);
    let b = `<rect width="${W}" height="${H}" fill="url(#sky)"/>`;
    // Uzakta silüet: kubbeler, minareler
    const sil = '#B49A8E';
    b += `<rect x="300" y="560" width="480" height="70" fill="${sil}"/>`;
    for (const [x, rr] of [[420, 46], [540, 70], [660, 40]]) b += `<path d="M${x - rr} 570 A${rr} ${rr * 0.9} 0 0 1 ${x + rr} 570 Z" fill="${sil}"/><rect x="${x - 2}" y="${570 - rr * 0.9 - 18}" width="4" height="20" fill="${sil}"/>`;
    for (const x of [360, 470, 610, 720]) b += `<rect x="${x - 5}" y="470" width="10" height="100" fill="${sil}"/><path d="M${x - 7} 472 L${x} 440 L${x + 7} 472 Z" fill="${sil}"/>`;
    // Yol, kaldırımlar
    const Z0 = -3, Z1 = 48;
    b += quad(-470, 0, 470, 0, Z0, Z1, 'url(#road)');
    for (const side of [-1, 1]) {
      b += quad(side * 470, 0, side * 660, 0, Z0, Z1, 'url(#walk)');
      b += quad(side * 460, 0, side * 478, 0, Z0, Z1, '#8A7E6E');
      // kaldırım taşları
      for (let z = 0; z < Z1; z += 3) b += `<path d="M${f1(P(side * 470, 0, z)[0])} ${f1(P(0, 0, z)[1])} L${f1(P(side * 660, 0, z)[0])} ${f1(P(0, 0, z)[1])}" stroke="#9A8C74" stroke-width="${f1(3 * S(z))}"/>`;
    }
    // Yolda arnavut kaldırımı izleri (soluk)
    for (let i = 0; i < 220; i++) {
      const z = r() * 40, X = (r() - 0.5) * 880, p = P(X, 0, z), s = S(z);
      b += `<ellipse cx="${f1(p[0])}" cy="${f1(p[1])}" rx="${f1(26 * s)}" ry="${f1(9 * s)}" fill="#3E3A36" opacity="0.18"/>`;
    }
    // Duvarlar ve dükkânlar
    for (const side of [-1, 1]) {
      const X = side * 660;
      b += wallRect(X, Z0, Z1, 0, 1500, WALLS[side < 0 ? 0 : 2]);
      let i = side < 0 ? 0 : 3;
      for (let z = Z0; z < 44; z += 6, i++) {
        const wall = WALLS[i % WALLS.length];
        const aw = AWNINGS[i % AWNINGS.length];
        const za = z + 0.4, zb = z + 5.6;
        b += wallRect(X, z, z + 6, 0, 1500, wall);
        b += wallRect(X, z, z + 0.5, 0, 1500, shade(wall, -0.12)); // ayırıcı sütun
        // vitrin ve kapı
        b += wallRect(X, za + 0.3, zb - 1.6, 40, 520, '#3A4A58');
        b += wallRect(X, za + 0.5, zb - 1.8, 60, 500, '#FFE9A8', 'opacity="0.85"');
        b += wallRect(X, zb - 1.4, zb - 0.2, 0, 560, '#5A3A22');
        // vitrindeki rafların çizgileri
        for (const h of [180, 320]) b += wallRect(X, za + 0.5, zb - 1.8, h, h + 10, '#C8A060');
        // tente (çizgili, duvardan sokağa doğru eğik)
        const n = 6;
        for (let k = 0; k < n; k++) {
          const z0 = za + (zb - za) * k / n, z1 = za + (zb - za) * (k + 1) / n;
          b += poly([P(X, 720, z0), P(X - side * 150, 590, z0), P(X - side * 150, 590, z1), P(X, 720, z1)], aw[k % 2]);
        }
        b += poly([P(X - side * 150, 590, za), P(X - side * 150, 560, za), P(X - side * 150, 560, zb), P(X - side * 150, 590, zb)], aw[0]);
        // tabela
        b += wallRect(X, za, zb, 760, 900, shade(aw[0], -0.2));
        b += wallRect(X, za + 0.6, zb - 0.6, 800, 860, '#FFF4DC', 'opacity="0.85"');
        // üst kat pencereleri
        for (const zz of [za + 0.5, za + 3]) b += wallRect(X, zz, zz + 1.8, 1000, 1260, '#5E7488');
      }
    }
    // Sokağın sonunda çarşı kapısı
    const zg = 46;
    b += quad(-900, 0, 900, 0, zg, zg, '#000');
    b += poly([P(-900, 0, zg), P(-900, 1400, zg), P(900, 1400, zg), P(900, 0, zg)], '#C9A27A');
    const ga = P(-420, 0, zg), gb = P(420, 0, zg), gt = P(0, 900, zg);
    b += `<path d="M${f1(ga[0])} ${f1(ga[1])} L${f1(ga[0])} ${f1(P(0, 560, zg)[1])} Q${f1(gt[0])} ${f1(gt[1] - 30)} ${f1(gb[0])} ${f1(P(0, 560, zg)[1])} L${f1(gb[0])} ${f1(gb[1])} Z" fill="#FFF1CC"/>`;
    b += poly([P(-900, 1250, zg), P(900, 1250, zg), P(900, 1400, zg), P(-900, 1400, zg)], '#8A5A3A');
    // Sokak boyunca bayrak ipleri
    for (const zf of [14, 30]) {
      const a = P(-660, 1150, zf), c = P(660, 1150, zf);
      const sag = 120 * S(zf);
      b += `<path d="M${f1(a[0])} ${f1(a[1])} Q540 ${f1(a[1] + sag * 2)} ${f1(c[0])} ${f1(c[1])}" stroke="#4A3A2A" stroke-width="${f1(5 * S(zf))}" fill="none"/>`;
      const cols = ['#E74C3C', '#F1C40F', '#2ECC71', '#3498DB', '#FFFFFF'];
      for (let k = 1; k < 16; k++) {
        const t = k / 16, x = a[0] + (c[0] - a[0]) * t, y = a[1] + 4 * sag * t * (1 - t) * 1.0;
        const fw = 18 * S(zf) * 3, fh = 34 * S(zf) * 3;
        b += `<path d="M${f1(x - fw / 2)} ${f1(y)} L${f1(x + fw / 2)} ${f1(y)} L${f1(x)} ${f1(y + fh)} Z" fill="${cols[k % cols.length]}"/>`;
      }
    }
    return svg(W, H, b, defs);
  }

  // ---------------- Arkadan koşan karakterler (300 x 440, ayaklar altta) ----------------
  const RUNNERS = {
    player: { skin: '#E3AE86', hair: '#2B1D14', top: '#F2F0EA', vest: '#6B4226', pants: '#2E3440', shoe: '#3B2A1E', sleeve: '#F2F0EA' },
    guard: { skin: '#D59A72', hair: '#1E1A16', top: '#2F4F86', pants: '#1C2233', shoe: '#111111', sleeve: '#2F4F86', cap: '#1F3354' },
    thief: { skin: '#C98E68', hair: '#3B3F48', top: '#3B3F48', pants: '#2A3550', shoe: '#EEEEEE', sleeve: '#3B3F48', hood: true },
  };

  function limb(pts, color, w) {
    return `<path d="M${pts.map(p => p.join(' ')).join(' L')}" stroke="${color}" stroke-width="${w}" fill="none" stroke-linecap="round" stroke-linejoin="round"/>`;
  }

  function runner(kind, pose) {
    const c = RUNNERS[kind];
    const mirror = pose === 'run2';
    let b = '', label = '';
    if (pose === 'slide') return svg(300, 440, slideBody(kind, c));
    // Bacaklar: biri yerde (öne uzanmış), diğeri arkaya savrulmuş (tabanı görünür)
    const plant = [[128, 262], [122, 345], [118, 410]];
    const kick = [[172, 262], [184, 336], [188, 312]];
    b += limb(plant, shade(c.pants, -0.1), 46);
    b += `<ellipse cx="118" cy="420" rx="27" ry="14" fill="${c.shoe}"/>`;
    if (kind === 'thief') b += `<path d="M98 418 L136 414" stroke="#C0392B" stroke-width="4"/>`;
    b += limb(kick, c.pants, 46);
    b += `<ellipse cx="189" cy="314" rx="23" ry="27" fill="${shade(c.shoe, kind === 'thief' ? -0.15 : 0.25)}"/>`;
    for (let i = 0; i < 4; i++) b += `<path d="M175 ${300 + i * 9} L203 ${300 + i * 9}" stroke="${shade(c.shoe, -0.35)}" stroke-width="3" opacity="0.7"/>`;
    // Kollar: arkaya sallanan aşağıda, öne giden yukarıda bükülü
    const backArm = [[96, 142], [76, 212], [64, 262]];
    const fwdArm = [[204, 142], [232, 200], [218, 148]];
    b += limb(backArm.slice(0, 2), c.sleeve, 34) + limb(backArm.slice(1), kind === 'thief' ? c.sleeve : c.skin, 28);
    b += `<circle cx="64" cy="266" r="15" fill="${c.skin}"/>`;
    // Gövde
    b += `<path d="M98 122 Q150 108 202 122 Q216 128 212 160 L196 268 Q150 280 104 268 L88 160 Q84 128 98 122 Z" fill="${c.top}"/>`;
    if (c.vest) b += `<path d="M106 128 Q150 118 194 128 L190 266 Q150 276 110 266 Z" fill="${c.vest}"/><path d="M150 124 L150 270" stroke="${shade(c.vest, -0.3)}" stroke-width="3"/>`;
    if (kind === 'guard') {
      b += `<rect x="102" y="250" width="96" height="16" fill="#111"/><rect x="140" y="250" width="20" height="16" fill="#C9A227"/>`;
      label = `<text x="150" y="190" ${FONT} font-size="21" font-weight="bold" fill="#F2C14E" text-anchor="middle">GÜVENLİK</text>`;
    }
    if (kind === 'thief') b += `<path d="M100 248 Q150 262 200 248 L198 272 Q150 284 102 272 Z" fill="${shade(c.top, -0.25)}"/>`;
    // gövdede kıvrım
    b += `<path d="M120 150 Q150 170 182 150" stroke="#000" stroke-width="3" fill="none" opacity="0.15"/>`;
    // Öndeki kol (gövdenin üstünde)
    b += limb(fwdArm.slice(0, 2), c.sleeve, 34) + limb(fwdArm.slice(1), kind === 'thief' ? c.sleeve : c.skin, 28);
    b += `<circle cx="218" cy="144" r="15" fill="${c.skin}"/>`;
    if (kind === 'thief') {
      // çaldığı altın saat elinde parlıyor
      b += `<circle cx="222" cy="132" r="15" fill="#D4AF37" stroke="#8E6B1F" stroke-width="3"/><circle cx="222" cy="132" r="9" fill="#FFF6D6"/>`;
      b += `<path d="M236 116 l10 -10 M240 132 l14 0 M234 146 l10 8" stroke="#FFF3A8" stroke-width="4" stroke-linecap="round"/>`;
    }
    // Baş (arkadan)
    b += `<rect x="136" y="96" width="28" height="30" fill="${shade(c.skin, -0.1)}"/>`;
    if (c.hood) {
      b += `<path d="M104 100 Q100 34 150 30 Q200 34 196 100 Q190 128 150 130 Q110 128 104 100 Z" fill="${c.top}"/>`;
      b += `<path d="M150 34 L150 126" stroke="${shade(c.top, -0.3)}" stroke-width="3"/>`;
    } else {
      b += `<circle cx="112" cy="82" r="9" fill="${c.skin}"/><circle cx="188" cy="82" r="9" fill="${c.skin}"/>`;
      b += `<ellipse cx="150" cy="76" rx="40" ry="44" fill="${c.skin}"/>`;
      b += `<path d="M110 80 Q106 34 150 32 Q194 34 190 80 Q186 106 150 104 Q114 106 110 80 Z" fill="${c.hair}"/>`;
      if (c.cap) {
        b += `<path d="M106 68 Q106 26 150 24 Q194 26 194 68 Z" fill="${c.cap}"/><rect x="106" y="60" width="88" height="10" fill="#C9A227"/>`;
      }
    }
    if (mirror) b = `<g transform="translate(300 0) scale(-1 1)">${b}</g>`;
    return svg(300, 440, b + label);
  }

  /** Kayarken: geriye yaslanmış, bacaklar önde (arkadan görünüş, alçak). */
  function slideBody(kind, c) {
    let b = '';
    // öne uzanan bacaklar (uzaklaştıkları için kısa görünür), ayakkabı tabanları yukarıda
    b += limb([[126, 380], [112, 330]], c.pants, 44) + limb([[174, 380], [190, 330]], c.pants, 44);
    b += `<ellipse cx="110" cy="320" rx="20" ry="16" fill="${c.shoe}"/><ellipse cx="192" cy="320" rx="20" ry="16" fill="${c.shoe}"/>`;
    // kollar yanlara açık
    b += limb([[96, 300], [52, 330], [30, 376]], c.sleeve, 32) + limb([[204, 300], [248, 330], [270, 376]], c.sleeve, 32);
    b += `<circle cx="30" cy="382" r="14" fill="${c.skin}"/><circle cx="270" cy="382" r="14" fill="${c.skin}"/>`;
    // gövde (alçak, geriye yaslanmış)
    b += `<path d="M96 290 Q150 278 204 290 L198 410 Q150 422 102 410 Z" fill="${c.top}"/>`;
    if (c.vest) b += `<path d="M106 292 Q150 284 194 292 L190 408 Q150 418 110 408 Z" fill="${c.vest}"/>`;
    if (kind === 'guard') b += `<text x="150" y="352" ${FONT} font-size="20" font-weight="bold" fill="#F2C14E" text-anchor="middle">GÜVENLİK</text>`;
    // baş
    if (c.hood) b += `<path d="M106 286 Q100 224 150 220 Q200 224 194 286 Q188 306 150 306 Q112 306 106 286 Z" fill="${c.top}"/>`;
    else {
      b += `<ellipse cx="150" cy="262" rx="38" ry="40" fill="${c.skin}"/>`;
      b += `<path d="M112 266 Q108 222 150 220 Q192 222 188 266 Q184 288 150 288 Q116 288 112 266 Z" fill="${c.hair}"/>`;
      if (c.cap) b += `<path d="M108 254 Q108 214 150 212 Q192 214 192 254 Z" fill="${c.cap}"/><rect x="108" y="246" width="84" height="9" fill="#C9A227"/>`;
    }
    // kayma tozu
    for (let i = 0; i < 6; i++) b += `<circle cx="${60 + i * 36}" cy="${428 - (i % 2) * 6}" r="${10 + (i % 3) * 4}" fill="#D8CCB4" opacity="0.7"/>`;
    return b;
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

  // ---------------- Engeller ----------------
  /** Simit arabası (önden): zıplanmaz, şerit değiştir. 360 x 420 */
  function obCart() {
    const defs = `<linearGradient id="red" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#E04A3A"/><stop offset="1" stop-color="#9A2418"/></linearGradient>`;
    let b = `<ellipse cx="180" cy="408" rx="170" ry="12" fill="#000" opacity="0.3"/>`;
    for (const x of [60, 300]) b += `<circle cx="${x}" cy="370" r="38" fill="#222"/><circle cx="${x}" cy="370" r="16" fill="#888"/>`;
    b += `<rect x="20" y="230" width="320" height="120" rx="10" fill="url(#red)"/>`;
    b += `<rect x="40" y="262" width="280" height="56" rx="8" fill="#FFF4DC"/><text x="180" y="304" ${FONT} font-size="40" font-weight="bold" fill="#C0392B" text-anchor="middle">SİMİT</text>`;
    b += `<rect x="30" y="70" width="300" height="160" fill="#E8F4FF" opacity="0.5"/>`;
    b += `<rect x="30" y="70" width="300" height="160" fill="none" stroke="#7A4A28" stroke-width="10"/>`;
    for (let row = 0; row < 3; row++)
      for (let k = 0; k < 4; k++) {
        const x = 76 + k * 70 + (row % 2) * 18, y = 112 + row * 44;
        b += `<ellipse cx="${x}" cy="${y}" rx="30" ry="18" fill="#C8873A"/><ellipse cx="${x}" cy="${y}" rx="12" ry="6" fill="#7A4A28"/>`;
        for (let d = 0; d < 6; d++) b += `<circle cx="${x - 20 + d * 8}" cy="${y - 8 + (d % 2) * 4}" r="2" fill="#FFF1D0"/>`;
      }
    b += `<path d="M10 70 Q180 0 350 70 Z" fill="#C0392B"/><path d="M10 70 Q180 20 350 70" stroke="#FFF4DC" stroke-width="6" fill="none"/>`;
    return svg(360, 420, b, defs);
  }

  /** Meyve küfesi: üstünden zıpla. 300 x 220 */
  function obCrate() {
    let b = `<ellipse cx="150" cy="210" rx="140" ry="10" fill="#000" opacity="0.3"/>`;
    const r = seeded(4);
    for (let i = 0; i < 12; i++) {
      const x = 40 + r() * 220, y = 58 + r() * 22;
      b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="26" fill="${r() < 0.6 ? '#F28C1A' : '#E0442E'}"/><circle cx="${f1(x - 8)}" cy="${f1(y - 8)}" r="7" fill="#FFF" opacity="0.35"/>`;
    }
    b += `<rect x="20" y="80" width="260" height="124" rx="6" fill="#B8894E"/>`;
    for (const y of [92, 130, 168]) b += `<rect x="20" y="${y}" width="260" height="26" fill="#D4A866"/><rect x="20" y="${y + 24}" width="260" height="4" fill="#7A5A30"/>`;
    for (const x of [20, 270]) b += `<rect x="${x}" y="80" width="12" height="124" fill="#7A5A30"/>`;
    return svg(300, 220, b);
  }

  /** Sokağı boydan boya kesen indirim pankartı: altından kay. 1000 x 440 */
  function obBanner() {
    let b = '';
    for (const x of [20, 960]) b += `<rect x="${x}" y="20" width="20" height="420" fill="#3E5A4A"/><circle cx="${x + 10}" cy="20" r="14" fill="#C9A227"/>`;
    b += `<path d="M30 34 Q500 60 970 34" stroke="#3A2A1A" stroke-width="6" fill="none"/>`;
    b += `<path d="M70 44 L930 44 L920 176 Q500 196 80 176 Z" fill="#000" opacity="0.25" transform="translate(6 8)"/>`;
    b += `<path d="M70 44 L930 44 L920 176 Q500 196 80 176 Z" fill="#C0392B"/>`;
    b += `<path d="M86 58 L914 58 L906 164 Q500 182 94 164 Z" fill="none" stroke="#F4D35E" stroke-width="5"/>`;
    b += `<text x="500" y="138" ${FONT} font-size="74" font-weight="bold" fill="#FFF4DC" text-anchor="middle">BÜYÜK İNDİRİM</text>`;
    for (let k = 0; k < 6; k++) b += `<path d="M${120 + k * 150} 180 l0 22" stroke="#3A2A1A" stroke-width="3"/>`;
    return svg(1000, 440, b);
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

  /** Eski sokak lambası. 90 x 560 */
  function lamp() {
    let b = `<rect x="38" y="120" width="14" height="440" fill="#2A2A2A"/><rect x="28" y="520" width="34" height="40" fill="#1E1E1E"/>`;
    b += `<path d="M20 120 L70 120 L62 70 L28 70 Z" fill="#2A2A2A"/><path d="M28 70 L62 70 L66 30 L24 30 Z" fill="#FFE7A0"/>`;
    b += `<path d="M24 30 L66 30 L45 6 Z" fill="#2A2A2A"/><circle cx="45" cy="50" r="30" fill="#FFE7A0" opacity="0.25"/>`;
    return svg(90, 560, b);
  }

  function minigameJobs() {
    const J = [];
    const add = (file, fn, args, w, h) => J.push({ file: 'Minigame/' + file, fn, args, w, h, scale: 1, trim: false });
    add('clean_counter', 'cleanCounter', [], 1000, 720);
    add('clean_glass', 'cleanGlass', [], 1000, 720);
    add('smudge_finger', 'smudgeFinger', [], 150, 170);
    add('smudge_ring', 'smudgeRing', [], 200, 200);
    add('cloth', 'cloth', [], 240, 220);
    add('clean_floor', 'cleanFloor', [], 1000, 1100);
    add('broom', 'broom', [], 300, 640);
    add('dustpan', 'dustpan', [], 320, 260);
    for (const [k, w, h] of [['paper', 110, 100], ['receipt', 104, 124], ['leaf', 124, 96], ['wrapper', 128, 84], ['crumbs', 124, 80]])
      add('trash_' + k, 'trash', [k], w, h);
    add('dust', 'dustPile', [], 170, 120);
    add('chase_street', 'chaseStreet', [], 1080, 1600);
    for (const k of Object.keys(RUNNERS))
      for (const p of ['run1', 'run2', 'slide']) add('runner_' + k + '_' + p, 'runner', [k, p], 300, 440);
    for (const p of ['walk1', 'walk2', 'grab', 'look']) add('burglar_' + p, 'burglar', [p], 300, 440);
    add('ob_cart', 'obCart', [], 360, 420);
    add('ob_crate', 'obCrate', [], 300, 220);
    add('ob_banner', 'obBanner', [], 1000, 440);
    add('pickup_tea', 'pickupTea', [], 110, 150);
    add('lamp', 'lamp', [], 90, 560);
    return J;
  }

  Object.assign(Art, {
    cleanCounter, cleanGlass, smudgeFinger, smudgeRing, cloth, cleanFloor, broom, dustpan, trash, dustPile,
    chaseStreet, runner, burglar, obCart, obCrate, obBanner, pickupTea, lamp,
  });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(minigameJobs());
})(typeof window !== 'undefined' ? window : globalThis);
