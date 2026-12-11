// Sarı Site "Vasıta" ilanlarındaki arabalar (Core/Cars.cs): yandan görünüş, 640 x 300, önü sağa bakar.
// Babadan kalma sedan, aile sedanı, spor sedan, kutu cip, arkadan motorlu spor araba, uzun yol coupe'si,
// limuzin ve hiper araba. Markalar parodi; çizimler bu proje için elle tasarlandı.
// art.js'ten sonra yüklenir.
(function (global) {
  'use strict';
  const Art = global.Art;
  const W = 640, H = 300, GROUND = 262;
  function svg(body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const shade = Art.shade;
  const lin = (id, stops, x2, y2) => `<linearGradient id="${id}" x1="0" y1="0" x2="${x2 === undefined ? 0 : x2}" y2="${y2 === undefined ? 1 : y2}">` +
    stops.map((c, i) => `<stop offset="${(i / (stops.length - 1)).toFixed(2)}" stop-color="${c}"/>`).join('') + '</linearGradient>';

  /** Gövde boyası (üstte parlak, altta koyu), cam ve krom geçişleri. */
  function paintDefs(color, body) {
    return `<clipPath id="bc"><path d="${body}"/></clipPath>` + lin('paint', [shade(color, 0.35), color, shade(color, -0.15), shade(color, -0.45)]) +
      lin('glass', ['#9FB8CC', '#3E5568', '#1C2A36']) +
      lin('chrome', ['#FFFFFF', '#B8BEC6', '#6E747C', '#D8DCE0']) +
      `<radialGradient id="tire" cx="0.5" cy="0.5" r="0.5"><stop offset="0.7" stop-color="#2A2A2C"/><stop offset="1" stop-color="#0E0E10"/></radialGradient>`;
  }
  const shadow = (x0, x1) => `<ellipse cx="${(x0 + x1) / 2}" cy="${GROUND + 4}" rx="${(x1 - x0) / 2 + 20}" ry="12" fill="#000" opacity="0.32"/>`;

  /** Teker: lastik, jant (kapak / beş kollu / çok kollu / dolu), göbek. */
  function wheel(x, r, rim, kind) {
    const y = GROUND - r;
    let s = `<circle cx="${x}" cy="${y}" r="${r}" fill="url(#tire)"/>`;
    const rr = r * 0.66;
    s += `<circle cx="${x}" cy="${y}" r="${rr}" fill="${shade(rim, -0.35)}"/>`;
    if (kind === 'cap') {
      s += `<circle cx="${x}" cy="${y}" r="${rr - 2}" fill="${rim}"/>`;
      for (let i = 0; i < 4; i++) s += `<circle cx="${(x + Math.cos(i * Math.PI / 2 + 0.6) * rr * 0.6).toFixed(1)}" cy="${(y + Math.sin(i * Math.PI / 2 + 0.6) * rr * 0.6).toFixed(1)}" r="3" fill="${shade(rim, -0.4)}"/>`;
    } else if (kind === 'disc') {
      s += `<circle cx="${x}" cy="${y}" r="${rr - 2}" fill="${rim}"/><circle cx="${x}" cy="${y}" r="${rr * 0.55}" fill="none" stroke="${shade(rim, -0.3)}" stroke-width="2"/>`;
    } else {
      const n = kind === 'multi' ? 10 : kind === 'y' ? 6 : 5, w = kind === 'multi' ? 4 : 9;
      for (let i = 0; i < n; i++)
        s += `<rect x="${x - w / 2}" y="${(y - rr + 3).toFixed(1)}" width="${w}" height="${(rr - 3).toFixed(1)}" rx="2" fill="${rim}" transform="rotate(${i * 360 / n + 18} ${x} ${y})"/>`;
      s += `<circle cx="${x}" cy="${y}" r="${rr}" fill="none" stroke="${rim}" stroke-width="3"/>`;
    }
    s += `<circle cx="${x}" cy="${y}" r="${(r * 0.15).toFixed(1)}" fill="${shade(rim, 0.3)}" stroke="${shade(rim, -0.5)}" stroke-width="1.5"/>`;
    return s;
  }
  /** Teker yuvası: gövdeden kesilmiş yarım daire (koyu). */
  const arch = (x, r) => `<path clip-path="url(#bc)" d="M${x - r - 8} ${GROUND - 4} A${r + 8} ${r + 8} 0 0 1 ${x + r + 8} ${GROUND - 4} Z" fill="#141416"/>`;
  /** Gövdenin üst kenarındaki parlama çizgisi. */
  const shine = d => `<path d="${d}" stroke="#FFFFFF" stroke-width="3" fill="none" opacity="0.45" stroke-linecap="round"/>`;
  const plate = (x, y, txt) => `<rect x="${x}" y="${y}" width="44" height="14" rx="2" fill="#F4F4F0" stroke="#1E3C9A" stroke-width="1.5"/>` +
    `<rect x="${x}" y="${y}" width="7" height="14" fill="#1E3C9A"/><text x="${x + 26}" y="${y + 11}" ${FONT} font-size="8" font-weight="bold" fill="#111" text-anchor="middle">${txt}</text>`;

  const CARS = {};

  // Tofuş Şahin: köşeli üç kutu sedan, krom tamponlar, jant kapakları, çamurluk lastiği
  CARS.tofus_sahin = function () {
    const c = '#ECEAE2';
    let b = shadow(60, 596);
    const body = 'M60 232 L60 196 Q62 184 80 182 L190 178 L236 128 Q242 122 254 122 L410 122 Q422 122 430 130 L478 176 L572 182 Q590 184 592 198 L594 232 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="${shade(c, -0.5)}" stroke-width="2"/>`;
    b += `<path d="M252 132 L322 132 L322 172 L208 174 Z" fill="url(#glass)"/><path d="M334 132 L408 132 Q416 132 422 138 L458 170 L334 170 Z" fill="url(#glass)"/>`;
    b += `<path d="M328 176 L328 226 M204 178 L204 226 M466 176 L466 226" stroke="${shade(c, -0.4)}" stroke-width="2"/>`;
    b += `<rect x="300" y="186" width="18" height="5" rx="2" fill="#8A8A8A"/><rect x="440" y="186" width="18" height="5" rx="2" fill="#8A8A8A"/>`;
    b += `<path d="M64 206 L592 206" stroke="#6A6A6A" stroke-width="3"/>`; // yan şerit
    b += `<rect x="580" y="186" width="16" height="13" rx="2" fill="#F6F2C8" stroke="#888" stroke-width="1"/><rect x="580" y="201" width="16" height="5" fill="#F0A030"/>`;
    b += `<rect x="56" y="186" width="12" height="16" rx="2" fill="#C8281E"/>`;
    b += `<rect x="584" y="214" width="16" height="12" rx="3" fill="url(#chrome)"/><rect x="50" y="214" width="16" height="12" rx="3" fill="url(#chrome)"/>`;
    b += plate(546, 214, '34 ŞHN 94');
    b += arch(160, 34) + arch(500, 34);
    b += `<rect x="118" y="226" width="12" height="30" fill="#111" opacity="0.9"/>`; // çamurluk lastiği
    b += wheel(160, 34, '#C9CDD2', 'cap') + wheel(500, 34, '#C9CDD2', 'cap');
    b += shine('M256 124 L408 124');
    return svg(b, paintDefs(c, body));
  };

  // Folksvagen Pasat: yuvarlak hatlı aile sedanı, beş kollu jant
  CARS.folks_pasat = function () {
    const c = '#9CA3AB';
    let b = shadow(58, 602);
    const body = 'M58 222 Q56 198 82 190 L176 180 Q226 132 276 122 L402 120 Q450 124 490 170 L572 180 Q600 188 602 212 L602 226 Q602 236 590 236 L70 236 Q58 236 58 222 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="${shade(c, -0.5)}" stroke-width="2"/>`;
    b += `<path d="M196 178 Q236 138 282 130 L330 128 L330 172 Z" fill="url(#glass)"/><path d="M342 128 L400 128 Q440 132 470 168 L342 172 Z" fill="url(#glass)"/>`;
    b += `<path d="M336 176 L336 228 M200 180 L206 228" stroke="${shade(c, -0.4)}" stroke-width="2"/>`;
    b += `<path d="M70 200 L596 196" stroke="${shade(c, 0.4)}" stroke-width="2" opacity="0.8"/>`;
    b += `<path d="M566 186 L600 192 L600 202 L572 200 Z" fill="#E8EEF2" stroke="#888" stroke-width="1"/>`;
    b += `<path d="M58 192 L80 188 L82 204 L58 206 Z" fill="#B8201C"/>`;
    b += arch(162, 38) + arch(498, 38);
    b += wheel(162, 38, '#D4D8DC', 'five') + wheel(498, 38, '#D4D8DC', 'five');
    b += shine('M280 124 L398 122');
    return svg(b, paintDefs(c, body));
  };

  // BMV M5: alçak spor sedan, böbrek ızgara, büyük koyu jantlar, çift egzoz
  CARS.bmv_m5 = function () {
    const c = '#1E4FA0';
    let b = shadow(56, 604);
    const body = 'M56 224 Q54 196 84 188 L180 178 Q232 132 284 126 L404 124 Q452 128 494 172 L578 182 Q604 190 604 214 L602 230 Q600 238 590 238 L68 238 Q56 238 56 224 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="${shade(c, -0.5)}" stroke-width="2"/>`;
    b += `<path d="M198 176 Q240 138 288 134 L334 132 L334 172 Z" fill="url(#glass)"/><path d="M346 132 L402 132 Q444 136 474 170 L346 172 Z" fill="url(#glass)"/>`;
    b += `<path d="M340 176 L340 230" stroke="${shade(c, -0.45)}" stroke-width="2"/>`;
    b += `<path d="M66 214 L598 212" stroke="${shade(c, -0.5)}" stroke-width="3"/>`;
    b += `<path d="M582 190 L604 196 L602 206 L584 204 Z" fill="#F2F6FA"/><path d="M586 194 L600 198" stroke="#7FB4FF" stroke-width="2"/>`;
    b += `<rect x="592" y="206" width="10" height="16" rx="3" fill="#141414" stroke="url(#chrome)" stroke-width="2"/>`; // böbrek ızgara
    b += `<path d="M56 190 L86 186 L86 200 L56 202 Z" fill="#C0201C"/>`;
    for (const x of [62, 78]) b += `<ellipse cx="${x}" cy="236" rx="6" ry="4" fill="#2A2A2A" stroke="url(#chrome)" stroke-width="2"/>`;
    b += arch(164, 40) + arch(496, 40);
    b += wheel(164, 40, '#3A3D42', 'y') + wheel(496, 40, '#3A3D42', 'y');
    for (const x of [164, 496]) b += `<rect x="${x - 20}" y="${GROUND - 50}" width="14" height="10" rx="2" fill="#1E4FA0"/>`; // fren kaliperi
    b += `<text x="560" y="230" ${FONT} font-size="11" font-weight="bold" fill="#E8EEF4" font-style="italic">M5</text>`;
    b += shine('M290 128 L400 126');
    return svg(b, paintDefs(c, body));
  };

  // Mersedes G 63: kutu cip, dik cam, arkada stepne, basamak, yuvarlak far
  CARS.mersedes_g = function () {
    const c = '#1F2124';
    let b = shadow(56, 600);
    const body = 'M70 236 L68 124 Q70 108 86 106 L250 102 L264 64 Q266 56 276 56 L522 56 Q532 56 534 66 L544 104 L584 108 Q598 110 598 124 L598 236 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="#000" stroke-width="2"/>`;
    b += `<path d="M280 66 L384 66 L384 104 L268 104 Z" fill="url(#glass)"/><path d="M396 66 L520 66 L528 104 L396 104 Z" fill="url(#glass)"/>`;
    b += `<path d="M390 108 L390 226 M262 106 L262 226" stroke="#000" stroke-width="2.5"/>`;
    b += `<path d="M74 140 L594 140" stroke="#3A3D42" stroke-width="3"/>`;
    b += `<rect x="300" y="150" width="20" height="6" rx="2" fill="url(#chrome)"/><rect x="430" y="150" width="20" height="6" rx="2" fill="url(#chrome)"/>`;
    b += `<rect x="236" y="226" width="300" height="10" rx="3" fill="#2E3034" stroke="url(#chrome)" stroke-width="1.5"/>`; // basamak
    b += `<circle cx="590" cy="130" r="11" fill="#F2F6FA" stroke="url(#chrome)" stroke-width="3"/><rect x="586" y="148" width="14" height="6" fill="#F0A030"/>`;
    b += `<rect x="594" y="160" width="10" height="40" rx="2" fill="#141414" stroke="url(#chrome)" stroke-width="2"/>`;
    b += `<rect x="62" y="118" width="10" height="20" rx="2" fill="#C0201C"/>`;
    // arkada stepne ve kılıfı
    b += `<rect x="34" y="128" width="36" height="96" rx="16" fill="#141416"/><rect x="40" y="136" width="26" height="80" rx="12" fill="#2A2C30" stroke="url(#chrome)" stroke-width="2"/>`;
    b += `<rect x="560" y="70" width="8" height="34" rx="2" fill="url(#chrome)"/>`; // yan ayna
    b += arch(170, 42) + arch(500, 42);
    b += wheel(170, 42, '#2C2E32', 'five') + wheel(500, 42, '#2C2E32', 'five');
    b += `<path d="M540 230 L574 230 M540 236 L574 236" stroke="url(#chrome)" stroke-width="3"/>`; // yan egzoz
    b += shine('M282 58 L520 58');
    return svg(b, paintDefs(c, body));
  };

  // Porşe 911 Turbo: arkaya kavisle inen tavan, yuvarlak far, arka kanat, motor kapağı ızgarası
  CARS.porse_911 = function () {
    const c = '#C0272D';
    let b = shadow(60, 596);
    const body = 'M62 222 Q60 190 92 176 Q160 140 240 126 Q300 116 352 124 Q400 132 452 172 L560 184 Q596 192 596 214 L594 230 Q592 238 580 238 L74 238 Q62 238 62 222 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="${shade(c, -0.5)}" stroke-width="2"/>`;
    b += `<path d="M214 168 Q260 136 310 132 L320 132 L320 170 Z" fill="url(#glass)"/><path d="M332 132 Q376 136 428 170 L332 172 Z" fill="url(#glass)"/>`;
    b += `<path d="M326 174 L326 230" stroke="${shade(c, -0.45)}" stroke-width="2"/>`;
    // arka kanat
    b += `<path d="M66 172 L128 162 L130 170 L70 182 Z" fill="${shade(c, -0.2)}" stroke="#000" stroke-width="1.5"/>`;
    for (let i = 0; i < 5; i++) b += `<path d="M${100 + i * 12} 178 L${106 + i * 12} 168" stroke="#1A1A1A" stroke-width="2"/>`;
    b += `<path d="M556 188 Q586 186 594 200" stroke="#F2F6FA" stroke-width="10" fill="none" stroke-linecap="round"/>`; // yuvarlak far
    b += `<path d="M62 196 L96 190 L96 202 L62 206 Z" fill="#C0201C"/>`;
    b += `<path d="M184 196 L204 196" stroke="#111" stroke-width="5" stroke-linecap="round"/>`; // hava girişi
    b += arch(168, 38) + arch(492, 36);
    b += wheel(168, 38, '#C9CDD2', 'five') + wheel(492, 36, '#C9CDD2', 'five');
    b += shine('M244 128 Q300 118 350 126');
    return svg(b, paintDefs(c, body));
  };

  // Bentli Kontinental GT: uzun kaput, hızlı inen tavan, kafes ızgara, çok kollu jant
  CARS.bentli_gt = function () {
    const c = '#1F4A35';
    let b = shadow(54, 606);
    const body = 'M56 222 Q54 192 86 182 L170 172 Q236 128 300 122 L370 122 Q410 126 446 170 L574 180 Q606 188 606 212 L604 230 Q602 238 590 238 L68 238 Q56 238 56 222 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="${shade(c, -0.5)}" stroke-width="2"/>`;
    b += `<path d="M196 170 Q246 134 300 130 L330 130 L330 170 Z" fill="url(#glass)"/><path d="M342 130 L368 130 Q402 134 428 168 L342 170 Z" fill="url(#glass)"/>`;
    b += `<path d="M200 172 Q250 132 304 128 L368 128 Q404 132 432 170" stroke="url(#chrome)" stroke-width="2.5" fill="none"/>`;
    b += `<path d="M336 174 L336 230" stroke="${shade(c, -0.45)}" stroke-width="2"/>`;
    b += `<path d="M70 200 Q330 186 596 196" stroke="${shade(c, 0.45)}" stroke-width="2" fill="none" opacity="0.8"/>`;
    b += `<circle cx="590" cy="192" r="9" fill="#F2F6FA" stroke="url(#chrome)" stroke-width="2"/><circle cx="574" cy="194" r="6" fill="#F2F6FA" stroke="url(#chrome)" stroke-width="2"/>`;
    b += `<rect x="594" y="204" width="12" height="22" rx="3" fill="#1A1A1A" stroke="url(#chrome)" stroke-width="2"/>`;
    b += `<path d="M56 192 L88 186 Q92 194 88 202 L56 206 Z" fill="#B8201C"/>`;
    b += arch(168, 40) + arch(500, 40);
    b += wheel(168, 40, '#D8DCE0', 'multi') + wheel(500, 40, '#D8DCE0', 'multi');
    b += `<text x="252" y="214" ${FONT} font-size="10" font-weight="bold" fill="url(#chrome)" letter-spacing="1">B</text>`;
    b += shine('M304 124 L368 124');
    return svg(b, paintDefs(c, body));
  };

  // Rols-Roys Hayalet: uzun, yüksek limuzin; iki renk, dik büyük ızgara, kaput süsü, ters açılan kapı
  CARS.rols_hayalet = function () {
    const c = '#1B2238', top = '#B8BEC6';
    let b = shadow(48, 612);
    const body = 'M50 232 L50 194 Q52 178 76 176 L178 168 Q226 116 284 108 L430 106 Q470 110 498 160 L586 166 Q608 170 610 188 L610 232 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="#000" stroke-width="2"/>`;
    // gümüş üst ve kaput
    b += `<path d="M186 166 Q230 118 286 112 L428 110 Q464 114 490 160 Z" fill="${top}"/>`;
    b += `<path d="M498 160 L586 166 Q608 170 610 188 L520 184 Q506 172 498 160 Z" fill="${top}"/>`;
    b += `<path d="M206 162 Q244 124 290 120 L350 120 L350 160 Z" fill="url(#glass)"/><path d="M362 120 L424 120 Q456 124 474 158 L362 160 Z" fill="url(#glass)"/>`;
    b += `<path d="M356 164 L356 228 M218 166 L218 228" stroke="#000" stroke-width="2"/>`;
    b += `<rect x="340" y="180" width="12" height="4" rx="2" fill="url(#chrome)"/><rect x="226" y="180" width="12" height="4" rx="2" fill="url(#chrome)"/>`; // karşılıklı kapı kolları
    b += `<path d="M56 208 L604 206" stroke="url(#chrome)" stroke-width="2.5"/>`;
    b += `<rect x="598" y="170" width="14" height="52" rx="2" fill="url(#chrome)"/>`; // dik ızgara
    for (let y = 174; y < 220; y += 6) b += `<path d="M600 ${y} L610 ${y}" stroke="#6E747C" stroke-width="1"/>`;
    b += `<path d="M604 168 L604 156 Q600 150 594 152 Q602 146 608 150 L606 168 Z" fill="url(#chrome)"/>`; // kaput süsü (uçan figür)
    b += `<rect x="580" y="174" width="16" height="10" rx="2" fill="#F2F6FA"/>`;
    b += `<rect x="48" y="184" width="10" height="22" rx="2" fill="#B8201C"/>`;
    b += arch(160, 40) + arch(512, 40);
    b += wheel(160, 40, '#D8DCE0', 'disc') + wheel(512, 40, '#D8DCE0', 'disc');
    b += `<text x="160" y="${GROUND - 36}" ${FONT} font-size="10" font-weight="bold" fill="#1B2238" text-anchor="middle">RR</text><text x="512" y="${GROUND - 36}" ${FONT} font-size="10" font-weight="bold" fill="#1B2238" text-anchor="middle">RR</text>`;
    b += shine('M290 110 L428 108');
    return svg(b, paintDefs(c, body));
  };

  // Bugati Şiron: çok alçak hiper araba, yan "C" kıvrımı, at nalı ızgara, iki renk
  CARS.bugati_siron = function () {
    const c = '#1C3FAA';
    let b = shadow(52, 610);
    const body = 'M54 222 Q52 190 84 178 Q150 152 230 140 Q300 128 356 132 Q414 138 470 172 L580 184 Q610 192 610 214 L608 230 Q606 238 594 238 L66 238 Q54 238 54 222 Z';
    b += `<path d="${body}" fill="url(#paint)" stroke="#0A1430" stroke-width="2"/>`;
    // arka yarı karbon siyahı
    b += `<path d="M54 222 Q52 190 84 178 Q150 152 230 140 L250 138 Q236 190 250 238 L66 238 Q54 238 54 222 Z" fill="#141518" opacity="0.92"/>`;
    b += '<g clip-path="url(#bc)">';
    for (let y = 150; y < 246; y += 6) b += `<path d="M50 ${y} L246 ${y - 8}" stroke="#2E3036" stroke-width="2" opacity="0.6"/>`;
    b += '</g>';
    // C kıvrımı (krom)
    b += `<path d="M300 140 Q236 150 232 190 Q236 228 300 236" stroke="url(#chrome)" stroke-width="7" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M264 150 Q310 136 346 140 Q392 146 428 172 L292 176 Z" fill="url(#glass)"/>`;
    b += `<path d="M568 190 L606 200 L604 206 L570 200 Z" fill="#F2F6FA"/>`;
    for (let i = 0; i < 4; i++) b += `<rect x="${574 + i * 7}" y="192" width="4" height="4" fill="#BFE0FF"/>`;
    b += `<path d="M596 210 Q604 210 606 220 Q604 230 596 230 Q590 220 596 210 Z" fill="#141414" stroke="url(#chrome)" stroke-width="2.5"/>`; // at nalı
    b += `<path d="M54 196 L120 186" stroke="#E0262F" stroke-width="5" stroke-linecap="round"/>`; // ince stop lambası
    b += arch(168, 42) + arch(500, 42);
    b += wheel(168, 42, '#2A2C30', 'multi') + wheel(500, 42, '#2A2C30', 'multi');
    for (const x of [168, 500]) b += `<rect x="${x + 10}" y="${GROUND - 60}" width="18" height="12" rx="3" fill="#1C3FAA"/>`;
    b += shine('M300 132 Q360 132 420 156');
    return svg(b, paintDefs(c, body));
  };

  function car(id) { return CARS[id](); }
  Object.assign(Art, { car, CARS });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(Object.keys(CARS).map(id =>
    ({ file: 'Cars/' + id, fn: 'car', args: [id], w: W, h: H, scale: 1, trim: false })));
})(typeof window !== 'undefined' ? window : globalThis);
