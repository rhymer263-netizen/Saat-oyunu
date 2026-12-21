// Cam arka kapaktan görünen makineler (320 x 320, merkez 160,160; arkadan bakış, 12 yukarıda).
//   celik: sade rodyumlu otomatik · altin: Cenevre çizgili, altın rotorlu · siyah: karartılmış, altın pahlı · pilli: devre + pil
// Katmanlar: plate (zemin, jpg), bridge (köprüler), balance (denge çarkı, kendi 100x100 hücresinde), rotor.
// Core/WatchShape.cs bunları üst üste, kalınlıklı plakalar olarak dizer. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art, shade = Art.shade;
  const f1 = v => (+v).toFixed(2);
  const C = 160;
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const at = (r, deg, x, y) => { const a = deg * Math.PI / 180; return [(x === undefined ? C : x) + r * Math.sin(a), (y === undefined ? C : y) - r * Math.cos(a)]; };
  const svg = (w, body, defs) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${w}" width="${w}" height="${w}"><defs>${defs || ''}</defs>${body}</svg>`;
  const BAL = { x: 92, y: 222, r: 50 };

  const KINDS = {
    celik: { plate: '#A9AFB6', bridge: '#C3C8CE', edge: '#F2F4F6', rotor: '#B4BAC1', rim: '#9AA1A9', screw: '#D9DDE2', gear: '#C9A85C', text: '#4A4F56', stripes: 0.25, taps: '21 TAŞ' },
    altin: { plate: '#B9BEC4', bridge: '#D3D7DB', edge: '#FFFFFF', rotor: '#D8A93C', rim: '#C08F2A', screw: '#2C50B8', gear: '#D9AE4E', text: '#9A6F16', stripes: 0.6, taps: '27 TAŞ' },
    siyah: { plate: '#2B2D31', bridge: '#3B3E44', edge: '#E2B650', rotor: '#DDAE42', rim: '#B98722', screw: '#2C50B8', gear: '#DDB455', text: '#EBC566', stripes: 0.8, taps: '32 TAŞ' },
  };

  function gear(x, y, r, teeth, col, spokes) {
    let d = '';
    for (let i = 0; i < teeth; i++) {
      const a = 360 / teeth;
      const p = [at(r * 0.90, i * a, x, y), at(r, (i + 0.22) * a, x, y), at(r, (i + 0.5) * a, x, y), at(r * 0.90, (i + 0.72) * a, x, y)];
      d += p.map((q, k) => (i || k ? 'L' : 'M') + f1(q[0]) + ' ' + f1(q[1])).join(' ');
    }
    let s = `<path d="${d} Z" fill="${col}" stroke="${shade(col, -0.45)}" stroke-width="0.8"/>`;
    s += `<circle cx="${x}" cy="${y}" r="${f1(r * 0.78)}" fill="none" stroke="${shade(col, -0.3)}" stroke-width="1"/>`;
    if (spokes) {
      // Kolların arası boş
      for (let i = 0; i < spokes; i++) {
        const a0 = i * 360 / spokes + 11, a1 = (i + 1) * 360 / spokes - 11, r0 = r * 0.3, r1 = r * 0.7;
        const [ax, ay] = at(r0, a0 + 8, x, y), [bx, by] = at(r1, a0, x, y), [cx, cy] = at(r1, a1, x, y), [dx, dy] = at(r0, a1 - 8, x, y);
        s += `<path d="M${f1(ax)} ${f1(ay)} L${f1(bx)} ${f1(by)} A${f1(r1)} ${f1(r1)} 0 0 1 ${f1(cx)} ${f1(cy)} L${f1(dx)} ${f1(dy)} A${f1(r0)} ${f1(r0)} 0 0 0 ${f1(ax)} ${f1(ay)} Z" fill="#17181B" opacity="0.85"/>`;
      }
    } else {
      // Güneş ışını taraması (kurma çarkları)
      for (let i = 0; i < 36; i++) {
        const [ax, ay] = at(r * 0.2, i * 10, x, y), [bx, by] = at(r * 0.76, i * 10, x, y);
        s += `<path d="M${f1(ax)} ${f1(ay)} L${f1(bx)} ${f1(by)}" stroke="#FFF" stroke-width="1" opacity="${i % 3 ? 0.12 : 0.35}"/>`;
      }
    }
    return s;
  }
  const jewel = (x, y, r) => `<circle cx="${x}" cy="${y}" r="${r + 2.6}" fill="#D9AE4E" stroke="#7A5A1E" stroke-width="0.7"/><circle cx="${x}" cy="${y}" r="${r}" fill="#B3123A"/>` +
    `<circle cx="${x}" cy="${y}" r="${f1(r * 0.34)}" fill="#3A0410"/><path d="M${f1(x - r * 0.65)} ${f1(y - r * 0.2)} A${r * 0.7} ${r * 0.7} 0 0 1 ${f1(x + r * 0.1)} ${f1(y - r * 0.68)}" stroke="#FFC4D2" stroke-width="1.5" fill="none" stroke-linecap="round"/>`;
  const screw = (x, y, r, col, deg) => `<circle cx="${x}" cy="${y}" r="${r + 1.4}" fill="#000" opacity="0.45"/><circle cx="${x}" cy="${y}" r="${r}" fill="${col}" stroke="${shade(col, -0.5)}" stroke-width="0.7"/>` +
    `<circle cx="${f1(x - r * 0.25)}" cy="${f1(y - r * 0.25)}" r="${f1(r * 0.5)}" fill="#FFF" opacity="0.28"/><rect x="${f1(x - r)}" y="${f1(y - 0.9)}" width="${2 * r}" height="1.8" fill="#0B0C10" transform="rotate(${deg} ${x} ${y})"/>`;

  /** Cenevre çizgileri: yan yana yumuşak geçişli şeritler. */
  function geneva(id, col, k, w, deg) {
    return `<linearGradient id="${id}g" x1="0" x2="1" y1="0" y2="0"><stop offset="0" stop-color="${shade(col, -0.32 * k)}"/><stop offset="0.5" stop-color="${shade(col, 0.1 * k)}"/><stop offset="0.93" stop-color="${shade(col, 0.55 * k)}"/><stop offset="1" stop-color="${shade(col, -0.35 * k)}"/></linearGradient>` +
      `<pattern id="${id}" width="${w}" height="${w}" patternUnits="userSpaceOnUse" patternTransform="rotate(${deg})"><rect width="${w + 0.5}" height="${w + 0.5}" fill="url(#${id}g)"/></pattern>`;
  }

  function plate(k) {
    const c = KINDS[k];
    let s = `<rect width="320" height="320" fill="${shade(c.plate, -0.35)}"/>`;
    // İnci taneleme (perlage): üst üste binen küçük daireler
    for (let y = -4; y < 330; y += 11) for (let x = (Math.round(y / 11) % 2) * 6 - 4; x < 330; x += 12) {
      s += `<circle cx="${x}" cy="${y}" r="8" fill="${shade(c.plate, -0.12)}" stroke="${shade(c.plate, 0.35)}" stroke-width="0.9" opacity="0.8"/><circle cx="${x}" cy="${y}" r="4.4" fill="none" stroke="${shade(c.plate, -0.4)}" stroke-width="0.8" opacity="0.55"/>`;
    }
    // Denge çarkının kuyusu ve dişli takımı
    s += `<circle cx="${BAL.x}" cy="${BAL.y}" r="58" fill="#121317" stroke="${shade(c.plate, 0.4)}" stroke-width="2"/>`;
    s += `<circle cx="${BAL.x}" cy="${BAL.y}" r="45" fill="#1C1E23"/>`;
    s += gear(178, 236, 38, 54, c.gear, 5) + gear(226, 200, 34, 48, shade(c.gear, -0.12), 5) + gear(136, 192, 22, 30, '#AEB4BC', 4) + jewel(178, 236, 5);
    return svg(320, s);
  }

  function bridge(k) {
    const c = KINDS[k];
    const defs = geneva('gen', c.bridge, 0.35 + c.stripes * 0.4, 17, -38) + `<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="2" stdDeviation="2" flood-color="#000" flood-opacity="0.6"/></filter>`;
    // Üst (kurma) köprüsü, dişli köprüsü ve denge köprüsü; aralarındaki boşluktan zemin ve dişliler görünür
    const P1 = 'M6 154 A154 154 0 0 1 300 96 Q262 112 236 134 Q216 152 190 150 Q170 128 146 138 Q126 146 120 166 Q104 160 84 160 Q44 158 6 154 Z';
    const P2 = 'M306 108 A154 154 0 0 1 206 307 Q210 280 226 262 Q250 238 236 214 Q222 194 204 184 Q202 166 214 160 Q238 150 256 130 Q276 114 306 108 Z';
    const P3 = 'M20 226 Q12 196 28 180 Q34 204 58 212 Q80 214 98 208 A15 15 0 1 1 96 236 Q74 240 56 238 Q36 240 28 262 Q22 246 20 226 Z';
    const part = d => `<path d="${d}" fill="url(#gen)" stroke="${c.edge}" stroke-width="3.2" stroke-linejoin="round"/><path d="${d}" fill="none" stroke="${shade(c.bridge, -0.55)}" stroke-width="0.8" stroke-linejoin="round"/>`;
    let s = part(P1) + part(P2) + part(P3);
    // Kurma ve taç çarkı (köprünün üstünde)
    s += `<circle cx="118" cy="82" r="41" fill="#000" opacity="0.35"/>` + gear(118, 82, 39, 56, shade(c.plate, k === 'siyah' ? 0.35 : 0.1)) + screw(118, 82, 9, c.screw, 25);
    s += `<circle cx="184" cy="62" r="26" fill="#000" opacity="0.35"/>` + gear(184, 62, 24.5, 34, k === 'celik' ? '#B9BEC5' : c.gear) + screw(184, 62, 6.5, c.screw, 80);
    s += jewel(228, 112, 5.5) + jewel(256, 176, 6) + jewel(250, 244, 5) + jewel(40, 138, 4.5) + jewel(98, 222, 6.5);
    for (const [x, y, d] of [[28, 116, 30], [262, 92, 100], [160, 24, 10], [286, 150, 60], [226, 288, 140], [276, 214, 20], [30, 208, 75]]) s += screw(x, y, 6, c.screw, d);
    const t = (x, y, str, size, deg) => `<text x="${x}" y="${y}" ${FONT} font-size="${size}" font-weight="bold" letter-spacing="1.2" fill="${c.text}" text-anchor="middle" transform="rotate(${deg} ${x} ${y})">${str}</text>`;
    s += t(252, 266, c.taps, 11, -52) + t(228, 86, 'AYARLI', 8, 40);
    return svg(320, s, defs);
  }

  function balance(k) {
    // 100x100: altın çember, ayar vidaları, üç kol ve sarmal yay
    const g = k === 'celik' ? '#D8C08A' : '#E2B650';
    let s = `<circle cx="50" cy="50" r="39" fill="none" stroke="${shade(g, -0.45)}" stroke-width="9"/><circle cx="50" cy="50" r="39" fill="none" stroke="${g}" stroke-width="7"/><circle cx="50" cy="50" r="41" fill="none" stroke="${shade(g, 0.55)}" stroke-width="1.4"/>`;
    for (let i = 0; i < 12; i++) { const [x, y] = at(44, i * 30, 50, 50); s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="3.4" fill="${shade(g, 0.25)}" stroke="${shade(g, -0.5)}" stroke-width="0.8"/>`; }
    for (let i = 0; i < 3; i++) s += `<rect x="47" y="12" width="6" height="38" fill="${g}" stroke="${shade(g, -0.4)}" stroke-width="0.7" transform="rotate(${i * 120} 50 50)"/>`;
    let d = '';
    for (let i = 0; i <= 260; i++) { const a = i * 9, r = 5 + i * 0.082, [x, y] = at(r, a, 50, 50); d += (i ? 'L' : 'M') + f1(x) + ' ' + f1(y); }
    s += `<path d="${d}" fill="none" stroke="#3D63C9" stroke-width="1.5"/>`;
    s += `<circle cx="50" cy="50" r="6" fill="#B3123A" stroke="#E9C66C" stroke-width="2"/>`;
    return svg(100, s);
  }

  function rotor(k) {
    const c = KINDS[k];
    const defs = geneva('rot', c.rotor, 0.3 + c.stripes * 0.4, 14, 20) + `<linearGradient id="rim" x1="0" x2="1"><stop offset="0" stop-color="${shade(c.rim, -0.25)}"/><stop offset="0.3" stop-color="${shade(c.rim, 0.55)}"/><stop offset="0.55" stop-color="${c.rim}"/><stop offset="0.8" stop-color="${shade(c.rim, 0.4)}"/><stop offset="1" stop-color="${shade(c.rim, -0.3)}"/></linearGradient>`;
    const R = 154, r1 = 122;
    const [ax, ay] = at(R, 94), [bx, by] = at(R, 266), [cx, cy] = at(r1, 264), [dx, dy] = at(r1, 96);
    // Ağır kenar + gövde (iki yay biçimli pencereyle hafifletilmiş) + göbek
    let s = `<path d="M${f1(dx)} ${f1(dy)} L186 150 A28 28 0 0 0 134 150 L${f1(cx)} ${f1(cy)} A${r1} ${r1} 0 0 0 ${f1(dx)} ${f1(dy)} Z M66 196 Q100 176 140 186 Q148 200 142 262 Q92 246 66 196 Z M254 196 Q220 176 180 186 Q172 200 178 262 Q228 246 254 196 Z" fill="url(#rot)" fill-rule="evenodd" stroke="${shade(c.rotor, 0.6)}" stroke-width="2.4"/>`;
    s += `<path d="M${f1(ax)} ${f1(ay)} A${R} ${R} 0 0 1 ${f1(bx)} ${f1(by)} L${f1(cx)} ${f1(cy)} A${r1} ${r1} 0 0 0 ${f1(dx)} ${f1(dy)} Z" fill="url(#rim)" stroke="${shade(c.rim, -0.5)}" stroke-width="1.6"/>`;
    s += `<path d="M${f1(at(149, 97)[0])} ${f1(at(149, 97)[1])} A149 149 0 0 1 ${f1(at(149, 263)[0])} ${f1(at(149, 263)[1])}" fill="none" stroke="#FFF" stroke-width="1.6" opacity="0.6"/>`;
    // Kenara kazınmış yazı (alttan düz okunur)
    const txt = 'OTOMATİK · ' + c.taps;
    for (let i = 0; i < txt.length; i++) {
      const deg = 180 - (i - (txt.length - 1) / 2) * 6.1, [x, y] = at(142, deg);
      s += `<text x="${f1(x)}" y="${f1(y)}" ${FONT} font-size="14" font-weight="bold" fill="${shade(c.rim, -0.72)}" text-anchor="middle" transform="rotate(${f1(deg - 180)} ${f1(x)} ${f1(y)})">${txt[i]}</text>`;
    }
    s += `<circle cx="160" cy="160" r="27" fill="${shade(c.rotor, 0.12)}" stroke="${shade(c.rotor, -0.5)}" stroke-width="1.5"/><circle cx="160" cy="160" r="21" fill="none" stroke="${shade(c.rotor, -0.35)}" stroke-width="2"/>`;
    for (let i = 0; i < 9; i++) { const [x, y] = at(21, i * 40); s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="3" fill="#E9EDF2" stroke="#555" stroke-width="0.6"/>`; }
    s += screw(160, 160, 11, c.screw, 35);
    return svg(320, s, defs);
  }

  // Pilli makine: yeşil devre, bakır bobin, düğme pil, plastik köprü
  function quartzPlate() {
    let s = `<rect width="320" height="320" fill="#9BA1A8"/><circle cx="160" cy="160" r="158" fill="#A9AFB6"/>`;
    for (let i = 0; i < 60; i++) s += `<rect x="0" y="${i * 5.4}" width="320" height="1" fill="#FFF" opacity="0.08"/>`;
    s += `<path d="M14 170 A148 148 0 0 0 240 284 L232 214 L150 200 L128 160 Z" fill="#14603E" stroke="#0B3B26" stroke-width="2"/>`;
    for (const d of ['M40 196 L96 196 L112 212 L112 262', 'M54 226 L88 226 L98 238 L98 270', 'M130 214 L150 232 L150 286', 'M168 222 L168 292', 'M186 226 L204 244 L204 288', 'M44 180 L118 180'])
      s += `<path d="${d}" stroke="#D9B45A" stroke-width="2.6" fill="none"/>`;
    for (const [x, y] of [[40, 196], [54, 226], [112, 262], [150, 286], [204, 288], [118, 180], [98, 270]]) s += `<circle cx="${x}" cy="${y}" r="4.4" fill="#E6C873"/><circle cx="${x}" cy="${y}" r="1.8" fill="#333"/>`;
    s += gear(206, 176, 25, 36, '#E8E6DC') + gear(252, 196, 19, 28, '#C9A85C');
    return svg(320, s);
  }
  function quartzBridge() {
    const defs = `<radialGradient id="bat" cx="0.38" cy="0.32" r="0.8"><stop offset="0" stop-color="#FBFCFD"/><stop offset="0.55" stop-color="#C4C9CF"/><stop offset="1" stop-color="#8B9199"/></radialGradient>`;
    let s = `<circle cx="112" cy="104" r="66" fill="#6F757D"/><circle cx="112" cy="104" r="63" fill="url(#bat)" stroke="#7B8189" stroke-width="1.5"/><circle cx="112" cy="104" r="53" fill="none" stroke="#9AA0A8" stroke-width="1.6"/>`;
    s += `<text x="112" y="88" ${FONT} font-size="26" font-weight="bold" fill="#4B5058" text-anchor="middle">+</text><text x="112" y="110" ${FONT} font-size="15" font-weight="bold" fill="#4B5058" text-anchor="middle">SR626</text><text x="112" y="127" ${FONT} font-size="11" fill="#4B5058" text-anchor="middle">1.55 V PİL</text>`;
    // Pil tutucu yay
    s += `<path d="M168 66 L214 50 L222 66 L180 92 Z" fill="#C7A24A" stroke="#7A5A1E" stroke-width="1.5"/>` + screw(206, 62, 6, '#D9DDE2', 30);
    // Bakır bobin
    s += `<g transform="rotate(-24 224 250)"><rect x="176" y="236" width="96" height="28" rx="4" fill="#2A2C30"/>`;
    for (let i = 0; i < 26; i++) s += `<rect x="${186 + i * 2.95}" y="238" width="2.3" height="24" rx="1" fill="${i % 2 ? '#C46A2E' : '#E08A4A'}"/>`;
    s += `</g>`;
    // Çip ve kuvars kristali
    s += `<rect x="122" y="222" width="36" height="28" rx="2" fill="#17181B"/><circle cx="129" cy="229" r="2" fill="#777"/><text x="141" y="242" ${FONT} font-size="8" fill="#BBB" text-anchor="middle">32768</text>`;
    s += `<rect x="60" y="238" width="44" height="13" rx="6.5" fill="#D5D9DE" stroke="#7B8189" stroke-width="1.2" transform="rotate(28 82 244)"/>`;
    // Metal köprü
    s += `<path d="M196 118 L290 104 Q312 150 300 196 L262 170 L232 158 L200 150 Z" fill="#B9BEC5" stroke="#F1F3F5" stroke-width="2.4"/>` + screw(278, 128, 7, '#D9DDE2', 70) + screw(214, 134, 6, '#D9DDE2', 15);
    s += `<text x="248" y="140" ${FONT} font-size="10" font-weight="bold" fill="#4B5058" text-anchor="middle" transform="rotate(-8 248 140)">QUARTZ</text>`;
    return svg(320, s, defs);
  }

  Art.caliber = (kind, layer) => kind === 'pilli' ? (layer === 'plate' ? quartzPlate() : quartzBridge()) : { plate, bridge, balance, rotor }[layer](kind);
  const baseJobs = Art.jobs;
  Art.jobs = function (catalog) {
    const J = baseJobs(catalog);
    for (const k of ['celik', 'altin', 'siyah', 'pilli'])
      for (const l of k === 'pilli' ? ['plate', 'bridge'] : ['plate', 'bridge', 'balance', 'rotor']) {
        const w = l === 'balance' ? 100 : 320;
        const o = { file: `Watch3D/cal_${k}_${l}`, fn: 'caliber', args: [k, l], w, h: w, scale: l === 'balance' ? 3.2 : 2.4, trim: false, tex3d: true };
        if (l === 'plate') { o.format = 'jpg'; o.bg = '#777777'; }
        J.push(o);
      }
    return J;
  };
})(typeof window !== 'undefined' ? window : globalThis);
