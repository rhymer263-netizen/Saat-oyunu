// Saatin kadranı: doku, dakika izi, indeksler, marka ve yazılar, komplikasyonlar, akrep-yelkovan. watch-head.js'ten sonra,
// watch-art.js'ten önce yüklenir. Yazıların yeri hesaplanır: marka 11 ile 1 arasındaki boşluğa sığacak kadar büyür, indekslere,
// alt kadranlara ve ibrelere değmez. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art, H = Art.head, { tone, mix, sheen, ring, disc, line, sector, glint, pol, rot, num, tick, screw, stone, pathOf, seeded, lum, isDark, f1, f2, ROMANS } = H;
  const { SANS, SERIF, ROMAN, DIN, BOOK, SOFT } = H.F, { GOLD, BLUE, RED, CREAM, LUME } = H.C;
  const CX = 200, CY = 280, D2R = Math.PI / 180;
  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  const upper = s => s.toLocaleUpperCase('tr-TR');
  const FONTS = { sans: SANS, din: DIN, book: BOOK, soft: SOFT, serif: SERIF };
  let MODE = '', INFO = {};
  const isFace = () => MODE === 'face';

  let ctx = null;
  /** Yazının genişliği (SVG birimi). */
  function textW(t, font, size, weight, spacing, italic) {
    if (!ctx) ctx = document.createElement('canvas').getContext('2d');
    ctx.font = `${italic ? 'italic ' : ''}${weight === 'bold' ? 'bold' : 'normal'} 100px ${font.match(/"([^"]*)"/)[1]}`;
    return ctx.measureText(t).width * size / 100 + (spacing || 0) * Math.max(0, t.length - 1);
  }

  /** Merkezden deg yönünde kadranın kenarına uzaklık (yuvarlak, kare, dikdörtgen, yumuşak sekizgen). */
  function reach(S, deg) {
    const s = Math.abs(Math.sin(deg * D2R)), c = Math.abs(Math.cos(deg * D2R)), e = (hx, hy, n) => Math.pow(Math.pow(s / hx, n) + Math.pow(c / hy, n), -1 / n);
    if (S.shape === 'square') return e(S.dr, S.dr, S.F.chrono2 ? 9 : 6);
    if (S.shape === 'tank') return e(68, 115, 24);
    if (S.shape === 'porthole') return e(S.dr, S.dr + 3, 3.4);
    return S.dr;
  }
  function dialPath(S) {
    const r = S.dr;
    if (S.shape === 'ventura') return Art.ventura.path(21);
    if (S.shape === 'square') return H.rectP(CX - r, CY - r, r * 2, r * 2, S.F.chrono2 ? 14 : 26);
    if (S.shape === 'tank') return H.rectP(CX - 68, CY - 115, 136, 230, 3);
    if (S.shape === 'porthole') return H.portP(r, r + 3, 47);
    if (S.shape === 'hyper') return H.rectP(116, 162, 168, 232, 34);
    if (S.shape === 'reverso') return H.rectP(118, 166, 164, 228, 5);
    return H.circleP(r);
  }

  // ------------------------------------------------------------------
  //  Zemin ve doku
  // ------------------------------------------------------------------
  function dialBase(S, m) {
    const F = S.F, d = dialPath(S), dr = S.dr, dial = S.dial, w = '#FFFFFF', k = '#000000', L = S.dark ? w : k;
    const far = S.shape === 'square' ? dr * 1.45 : S.shape === 'tank' ? 136 : S.shape === 'porthole' ? dr * 1.15 : ['ventura', 'hyper', 'reverso'].includes(S.shape) ? 142 : dr;
    let t = `<path d="${d}" fill="url(#dialG)"/>`, g = '';
    const sun = F.sunburst || (['facet', 'slim'].includes(S.idx) && !F.grid && !F.waffle && !F.stripes && !F.teak && !F.snow && !F.checker && !S.face && !F.skeleton && S.tier > 0 && lum(dial) < 0.93);
    if (sun) {
      // Güneş ışınlı kadran: merkezden açılan, dönen parlaklık
      const n = 72, v = i => { const a = i * 5 + 2.5, c = q => Math.max(0, Math.cos((a - q) * D2R)); return 0.3 * Math.pow(c(322), 5) + 0.22 * Math.pow(c(146), 6) - 0.2 * Math.pow(c(54), 3) - 0.2 * Math.pow(c(234), 3) + (i % 2 ? 0.02 : -0.02); };
      for (let i = 0; i < n; i++) { const q = v(i) * (isFace() ? 0.7 : 1); g += `<path d="M${CX} ${CY}L${pol(far + 4, i * 5 - 0.3).map(f1).join(' ')}L${pol(far + 4, i * 5 + 5.3).map(f1).join(' ')}Z" fill="${mix(dial, q > 0 ? w : k, Math.abs(q))}"/>`; }
    }
    if (F.stripes) for (let y = 160; y < 404; y += 12) g += `<rect x="60" y="${y}" width="280" height="6" fill="${k}" opacity="0.2"/><rect x="60" y="${y + 6}" width="280" height="1.6" fill="${w}" opacity="0.22"/><rect x="60" y="${y - 1.4}" width="280" height="1.4" fill="${k}" opacity="0.28"/>`;
    if (F.teak) for (let x = 74; x < 330; x += 13) g += `<rect x="${x}" y="150" width="2.4" height="262" fill="${k}" opacity="0.34"/><rect x="${x + 2.4}" y="150" width="1.3" height="262" fill="${w}" opacity="0.3"/>`;
    if (F.waves) for (let y = 158; y < 412; y += 15) {
      const p = o => `M60 ${y + o}` + Array.from({ length: 8 }, (_, i) => `q9 -8 18 0 t18 0`).join('');
      g += `<path d="${p(0)}" stroke="${k}" stroke-width="5.5" fill="none" opacity="0.28"/><path d="${p(3)}" stroke="${w}" stroke-width="1.6" fill="none" opacity="0.26"/>`;
    }
    const pat = (id, n, body, turn) => `<pattern id="${id}" width="${n}" height="${n}" patternUnits="userSpaceOnUse" patternTransform="translate(200 280) rotate(${turn || 0}) translate(${-n / 2} ${-n / 2})">${body}</pattern><rect x="50" y="130" width="300" height="300" fill="url(#${id})"/>`;
    if (F.grid || F.waffle) {
      // Kabartma kareler: her birinin üst-solu aydınlık, alt-sağı gölge
      const n = F.grid ? 13 : 12, a = mix(dial, k, 0.5), b = mix(dial, w, S.dark ? 0.1 : 0.2), hi = mix(dial, w, S.dark ? 0.42 : 0.75), lo = mix(dial, k, 0.24);
      g += pat('sq', n, `<rect width="${n}" height="${n}" fill="${a}"/><rect x="1.2" y="1.2" width="${n - 2.4}" height="${n - 2.4}" fill="${b}"/><path d="M1.2 ${n - 1.2} V1.2 H${n - 1.2} L${n - 3} 3 H3 V${n - 3} Z" fill="${hi}"/><path d="M${n - 1.2} 1.2 V${n - 1.2} H1.2 L3 ${n - 3} H${n - 3} V3 Z" fill="${lo}"/>`);
    }
    if (F.checker) g += pat('ck', 21, `<rect width="21" height="21" fill="${mix(dial, k, 0.35)}"/><rect x="1.6" y="1.6" width="17.8" height="17.8" rx="5" fill="${mix(dial, w, 0.13)}"/><path d="M4 15 V7 Q4 4 7 4 H15" stroke="${mix(dial, w, 0.34)}" stroke-width="1.5" fill="none"/>`);
    if (S.face === 'clous') g += pat('cl', 8, `<rect width="8" height="8" fill="${mix(dial, w, 0.3)}"/><path d="M0 8 L4 4 L8 8 Z" fill="${mix(dial, k, 0.16)}"/><path d="M8 0 L4 4 L8 8 Z" fill="${mix(dial, k, 0.08)}"/>`, 45) + disc(dr, dial, 'opacity="0.25"');
    if (S.face === 'rosette' || (F.guilloche && S.face !== 'clous')) {
      // Motif: dönen çemberlerin örgüsü (gilyoş), ortada
      const q = dr * 0.6;
      let s = '';
      for (let i = 0; i < 40; i++) { const [x, y] = pol(q / 2, i * 9); s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(q / 2)}" fill="none" stroke="${i % 2 ? mix(dial, k, 0.42) : mix(dial, w, 0.6)}" stroke-width="0.9" opacity="0.65"/>`; }
      g += disc(q + 1, mix(dial, k, 0.05)) + s + line(q + 2, mix(dial, k, 0.4), 1.4, 0.8) + line(q + 3.6, w, 1.2, 0.5);
    }
    if (S.face === 'cocktail' || S.face === 'silk') for (let i = 0; i < 180; i++) g += `<path d="M${CX} ${CY}L${pol(dr + 2, i * 2).map(f1).join(' ')}" stroke="${i % 2 ? w : mix(dial, k, 0.5)}" stroke-width="${i % 3 ? 0.8 : 1.3}" opacity="${S.face === 'silk' ? 0.16 : 0.24}"/>`;
    if (S.face === 'pearl') {
      const r = seeded(31);
      for (let i = 0; i < 34; i++) { const a = r() * 360, q = Math.sqrt(r()) * dr, [x, y] = pol(q, a); g += `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${f1(14 + r() * 24)}" ry="${f1(6 + r() * 10)}" fill="${['#F6D9E6', '#D6ECF3', '#FFFFFF', '#E6E2F5', '#FBEBD2'][i % 5]}" opacity="0.5" transform="rotate(${f1(r() * 180)} ${f1(x)} ${f1(y)})"/>`; }
    }
    if (S.face === 'fan') for (let i = 0; i < 6; i++) g += `<rect x="${CX - 93 + i * 31 + (i % 2 ? 0 : 0)}" y="150" width="15.5" height="262" fill="#16294F" opacity="0.94"/>`;
    if (S.face === 'wood') g += `<clipPath id="wdC"><path d="${H.circleP(dr * 0.985)}"/></clipPath>` + H.woodGrain(mix(dial, '#B98A52', 0.35), 'wdC');
    if (F.snow) {
      const r = seeded(7);
      for (let i = 0; i < 520; i++) {
        const [x, y] = pol(Math.sqrt(r()) * dr, r() * 360), a = 2 + r() * 5, b = 1 + r() * 2.2, up = r() < 0.55;
        g += `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${f1(a)}" ry="${f1(b)}" fill="${up ? '#FFFFFF' : '#AEBCC8'}" opacity="${f2(up ? 0.5 + r() * 0.4 : 0.22 + r() * 0.25)}" transform="rotate(${f1(20 + r() * 50)} ${f1(x)} ${f1(y)})"/>`;
      }
    }
    if (F.sparkle) g += Art.gem.sparkle(dr);
    if (F.skeleton && !F.opera) g += Art.skeletonMovement(m, F, dial, far);
    if (F.opera) g += Art.gem.opera(isFace());
    if (!F.skeleton || F.opera) g += `<rect x="${CX - far}" y="${CY - far}" width="${far * 2}" height="${far * 2}" fill="url(#vig)"/>`;
    return t + `<g clip-path="url(#dialClip)">${g}</g>`;
  }
  /** Çerçevenin kadrana düşen gölgesi (2D). */
  function rimShade(S) {
    if (isFace()) return '';
    const d = dialPath(S);
    return `<g clip-path="url(#dialClip)"><path d="${d}" fill="none" stroke="#000" stroke-width="13" opacity="0.15" transform="translate(2.5 3.5)"/><path d="${d}" fill="none" stroke="#000" stroke-width="6" opacity="0.28" transform="translate(1.2 1.8)"/></g>`;
  }

  // ------------------------------------------------------------------
  //  Dakika izi
  // ------------------------------------------------------------------
  /** İndekslerin başladığı uzaklık (kenardan içeri pay). */
  function rimPad(S) {
    const F = S.F;
    if (F.compass) return 27;
    if (F.pointerdate) return 22;
    if (F.tachyflange) return 21;
    if (S.track === 'rail' || S.idx === 'field') return 16;
    if (F.octagon || F.porthole) return 9;
    return S.tier === 0 && S.idx === 'slim' ? 12 : 11;
  }
  function track(S) {
    const F = S.F, dr = S.dr, ink = S.ink, pad = rimPad(S);
    let b = '';
    if (F.roulette) return Art.gem.roulette(dr, isFace());
    if (F.hypercar || F.reverso || F.opera) return '';
    const round = S.shape !== 'square' && S.shape !== 'tank' && S.shape !== 'porthole' && S.shape !== 'ventura';
    if (F.skeleton) {
      // İskelet saatte mekanizmanın üstünde ince dakika halkası
      const clear = F.sapphire, col = clear ? '#F4F7FA' : S.shape === 'octagon' ? '#202329' : mix(S.dial, '#000000', 0.45);
      b += ring(dr, dr - 15, col, `opacity="${clear ? 0.72 : 0.95}"`) + line(dr - 15.5, tone('#C6CDD5', clear ? -0.3 : 0.2), 1.6);
      for (let i = 0; i < 60; i++) b += tick(dr - 3, dr - (i % 5 ? 8 : 11), i * 6, i % 5 ? 1.2 : 2.2, clear ? '#2A2D33' : '#E9EAE4', 0.9);
      return b;
    }
    if (S.shape === 'ventura') {
      for (let i = 0; i < 60; i++) {
        if (i % 5 === 0) continue;
        const r = Art.ventura.R(i * Math.PI / 30, 21) - 3, red = i > 0 && i < 10;
        b += tick(r, r - (red ? 12 : 5), i * 6, red ? 2.8 : 1.4, red ? '#D2302A' : ink, red ? 0.95 : 0.55);
      }
      return b + `<text x="236" y="300" ${SANS} font-size="8" font-weight="bold" letter-spacing="2" fill="${ink}" opacity="0.9" text-anchor="middle">VENTURA</text><rect x="213" y="303.5" width="24" height="2" fill="#D2302A"/>`;
    }
    if (F.compass) {
      b += ring(dr, dr - 20, mix(S.dial, '#000000', 0.3)) + line(dr - 20.5, GOLD, 1.3, 0.8);
      ['K', 'D', 'G', 'B'].forEach((p, i) => { b += num(dr - 10.5, i * 90, p, 14, i ? '#EFE7CE' : '#F0604E', BOOK); });
      for (let i = 0; i < 36; i++) if (i % 9) b += tick(dr - 4, dr - (i % 3 ? 10 : 14), i * 10, 1.5, '#EFE7CE', 0.85);
      for (let i = 0; i < 60; i++) b += tick(dr - 22, dr - 26, i * 6, i % 5 ? 1 : 2, GOLD, 0.85);
      return b;
    }
    if (F.tachyflange) {
      b += ring(dr, dr - 13, mix(S.dial, '#000000', 0.35)) + line(dr - 13.4, '#C6CDD5', 1, 0.8);
      for (const v of [400, 300, 200, 150, 120, 100, 90, 80, 70, 60]) b += num(dr - 6.5, 3600 / v * 6, v, 9, ink, DIN);
      for (let i = 0; i < 60; i++) b += tick(dr - 14.5, dr - (i % 5 ? 18.5 : 20), i * 6, i % 5 ? 1.1 : 2, ink, 0.85);
      return b;
    }
    if (F.pointerdate) {
      for (let d = 1; d <= 31; d++) b += d % 2 ? num(dr - 8.5, (d - 1) * 360 / 31, d, 9.5, S.lume, SANS) : `<circle cx="${CX}" cy="${f1(CY - dr + 9)}" r="1.3" fill="${S.lume}" ${rot((d - 1) * 360 / 31)}/>`;
      for (let i = 0; i < 60; i++) b += tick(dr - 16, dr - 20, i * 6, i % 5 ? 1.1 : 2.2, S.lume, 0.9);
      return b;
    }
    if (S.track === 'rail' || S.idx === 'field') {
      b += line(dr - 5, ink, 1.3, 0.85) + line(dr - 12, ink, 1.3, 0.85);
      for (let i = 0; i < 60; i++) b += i % 5 ? tick(dr - 5, dr - 12, i * 6, 1.2, ink, 0.85) : `<rect x="${CX - 2.2}" y="${f1(CY - dr + 5)}" width="4.4" height="7" fill="${S.idx === 'field' ? S.lume : ink}" ${rot(i * 6)}/>`;
      return b;
    }
    if (S.shape === 'square' || S.shape === 'tank') {
      if (S.F.roman) {
        // Demiryolu iz rakamların içinde
        const hx = S.shape === 'tank' ? 35 : S.dr - 38, hy = S.shape === 'tank' ? 76 : S.dr - 38, n = S.shape === 'tank' ? 24 : 8;
        const at = (deg, k) => { const s = Math.sin(deg * D2R), c = Math.cos(deg * D2R), q = Math.pow(Math.pow(Math.abs(s) / (hx + k), n) + Math.pow(Math.abs(c) / (hy + k), n), -1 / n); return [CX + s * q, CY - c * q]; };
        for (const k of [0, 6]) b += `<path d="${pathOf(Array.from({ length: 180 }, (_, i) => at(i * 2, k)))}" fill="none" stroke="${ink}" stroke-width="1.2"/>`;
        for (let i = 0; i < 60; i++) { const p = at(i * 6, 0), q = at(i * 6, 6); b += `<path d="M${f1(p[0])} ${f1(p[1])}L${f1(q[0])} ${f1(q[1])}" stroke="${ink}" stroke-width="${i % 5 ? 1 : 2.4}"/>`; }
        return b;
      }
      for (let i = 0; i < 60; i++) { const r = reach(S, i * 6) - 3; b += tick(r, r - (i % 5 ? 5 : 7), i * 6, i % 5 ? 1.2 : 2, ink, 0.75); }
      return b;
    }
    if (F.roman) { // yuvarlak Roma kadran: iz rakamların içinde
      b += line(dr - 36, ink, 1.2) + line(dr - 42, ink, 1.2);
      for (let i = 0; i < 60; i++) b += tick(dr - 36, dr - 42, i * 6, i % 5 ? 1 : 2.4, ink);
      return b;
    }
    if (S.face === 'rosette' || S.tier === 0 && S.idx === 'slim' || S.idx === 'kid') {
      for (let i = 0; i < 60; i++) b += `<circle cx="${CX}" cy="${f1(CY - dr + 6.5)}" r="${i % 5 ? 0.9 : 1.8}" fill="${ink}" opacity="0.7" ${rot(i * 6)}/>`;
      return b;
    }
    const fine = S.tier >= 1 && !S.bez1 && S.bezel !== 'thin' && round && !F.octagon; // ince ara çizgiler: kronograf ve spor
    for (let i = 0; i < (fine && F.chrono ? 240 : 60); i++) {
      const a = fine && F.chrono ? i * 1.5 : i * 6, main = fine && F.chrono ? i % 4 === 0 : true, hour = a % 30 === 0;
      const r = reach(S, a) - 3.5;
      b += tick(r, r - (main ? 5.5 : 3), a, main ? hour ? 2 : 1.3 : 0.7, ink, main ? 0.8 : 0.5);
    }
    return b;
  }

  // ------------------------------------------------------------------
  //  İndeksler. Dönüş: { body, ri (11 ve 1'in iç ucu), r12 (12'nin iç ucu) }
  // ------------------------------------------------------------------
  const dateAt3 = F => (F.date || F.daydate || F.cyclops) && !F.date6 && !F.chrono && !F.pointerdate && !F.mrdaddy && !F.reverso;
  /** Tarih penceresinin ortası. */
  function dateBox(S) {
    const F = S.F, r = reach(S, 90) - rimPad(S);
    if (F.daydate) return { x: CX + r - 29, w: 56, h: 22 };
    if (F.cyclops) return { x: CX + r - 19, w: 34, h: 25 };
    return { x: CX + r - 15, w: 27, h: 21 };
  }

  function indices(S) {
    const F = S.F, dr = S.dr, pad = rimPad(S), mt = S.metal, luxe = S.tier >= 3;
    const dark = S.dark, ink = S.ink, lume = S.lume;
    let b = '', ri = dr - pad - 20, r12 = dr - pad - 22;
    const at = h => reach(S, h * 30) - pad;
    const o = tone(mt, -0.72), hi = tone(mt, 0.72), lo = tone(mt, -0.34);
    const put = (h, body) => { b += `<g transform="translate(${CX} ${CY}) rotate(${h * 30}) translate(0 ${f1(-at(h))})">${body}</g>`; };
    // Parlak kesme çubuk: iki yüzü iki tonda
    const facet = (w, l) => `<path d="M${-w / 2} 0 H${w / 2} L${w * 0.36} ${l} H${-w * 0.36} Z" fill="${hi}" stroke="${o}" stroke-width="1"/><path d="M0 0 H${w / 2} L${w * 0.36} ${l} H0 Z" fill="${lo}"/>`;
    const lit = (w, l, r, taper) => `<path d="M${-w / 2 + r} 0 H${w / 2 - r} Q${w / 2} 0 ${w / 2} ${r} L${w / 2 * taper} ${l - r} Q${w / 2 * taper} ${l} ${w / 2 * taper - r} ${l} H${-w / 2 * taper + r} Q${-w / 2 * taper} ${l} ${-w / 2 * taper} ${l - r} L${-w / 2} ${r} Q${-w / 2} 0 ${-w / 2 + r} 0 Z" fill="${lume}" stroke="${mt}" stroke-width="2.4"/>` +
      `<path d="M${-w / 2 - 1.2} ${r} L${-w / 2 * taper - 1.2} ${l - r}" stroke="${tone(mt, 0.7)}" stroke-width="0.9" fill="none"/>`;
    const upright = (h, t, size, col, font, extra, k) => {
      const r = at(h) - size * (String(t).length > 1 && h % 6 ? 0.56 : 0.46) - (k || 0), x = CX + r * Math.sin(h * 30 * D2R), y = CY - r * Math.cos(h * 30 * D2R);
      b += `<text x="${f1(x)}" y="${f1(y + size * 0.355)}" ${font} font-size="${f1(size)}" font-weight="bold" fill="${col}" text-anchor="middle" ${extra || ''}>${t}</text>`;
    };
    const font = FONTS[S.num] || SANS;
    if (F.opera || F.hypercar || F.reverso || S.idx === 'none') return { body: '', ri: dr - 12, r12: dr - 12 };
    if (F.roulette) {
      for (let h = 0; h < 12; h++) {
        const big = h % 3 === 0;
        b += `<path d="M200 ${CY - 76} L${big ? 206 : 204.5} ${CY - 76 + (big ? 8 : 6)} L200 ${CY - 76 + (big ? 22 : 16)} L${big ? 194 : 195.5} ${CY - 76 + (big ? 8 : 6)} Z" fill="${GOLD}" stroke="${tone(GOLD, -0.5)}" stroke-width="0.8" ${rot(h * 30)}/>`;
      }
      return { body: b, ri: 58, r12: 52 };
    }
    if (S.shape === 'ventura') {
      for (let h = 0; h < 12; h++) {
        const R = Art.ventura.R(h * Math.PI / 6, 21), y = f1(CY - R + 11);
        if (h === 3) { b += `<path d="M${f1(CX + R - 50)} ${CY - 7} L${f1(CX + R - 11)} ${CY} L${f1(CX + R - 50)} ${CY + 7} Z" fill="${lume}" stroke="${mt}" stroke-width="1.6"/>`; continue; }
        const bar = x => `<rect x="${x}" y="${y}" width="6" height="13" rx="1" fill="${lume}" stroke="${mt}" stroke-width="1.4" ${h ? rot(h * 30) : ''}/>`;
        b += h === 0 ? bar(CX - 9) + bar(CX + 3) : bar(CX - 3);
      }
      return { body: b, ri: 50, r12: 46 };
    }
    const skip3 = dateAt3(F), tourb = F.tourbillon && !F.doubletourbillon && !F.chrono2, low = F.date6 || F.smallsec || F.moon || tourb || F.sunmoon;
    const chrono3 = F.chrono && !F.chrono2 || F.mrdaddy;
    const emblem12 = S.brand === 'Roler' && !F.diver && !F.gmt && !F.dayarc;
    const size = Math.round(dr * (S.idx === 'field' ? 0.19 : S.num === 'book' ? 0.225 : 0.205));
    for (let h = 0; h < 12; h++) {
      const q = h % 3 === 0;
      if (h === 3 && skip3) continue;
      if (h === 6 && low && !['arabic', 'field'].includes(S.idx)) continue;
      if (h === 6 && (low && !F.date6) ) continue;
      if (F.doubletourbillon && h >= 4 && h <= 8) continue;
      if (F.chrono2 && (h === 3 || h === 9)) continue;
      if (F.mrdaddy && q) continue;
      if (F.mega && h === 0) continue;
      if (h === 0 && (F.dayarc || emblem12 || F.lion)) continue;
      if (F.rainbowidx || F.gemidx) {
        if (chrono3 && h && q) continue;
        const col = F.rainbowidx ? Art.gem.rainbow(h / 12) : '#EEF3F8';
        put(h, h ? Art.gem.baguette(0, 0, 9, q ? 22 : 18, col) : Art.gem.baguette(-6, 0, 9, 22, col) + Art.gem.baguette(6, 0, 9, 22, col));
        continue;
      }
      // Alt kadranların hizasında indeks kısa kalır
      const stub = chrono3 && h && q || F.subs2 && (h === 3 || h === 9);
      if (stub) { put(h, S.idx === 'slim' ? facet(4, 7) : `<rect x="-3.5" y="0" width="7" height="8" rx="1" fill="${dark ? lume : mt}" stroke="${o}" stroke-width="0.9"/>`); continue; }
      switch (S.idx) {
        case 'facet': {
          const L = dr * (q ? 0.215 : 0.185), w = dr * (luxe ? 0.062 : 0.068) * (q ? 1.15 : 1);
          put(h, h === 0 ? `<g transform="translate(-5.4 0)">${facet(w, L)}</g><g transform="translate(5.4 0)">${facet(w, L)}</g>` : facet(w, L) + (dark && F.baton ? `<rect x="-1.2" y="3" width="2.4" height="${f1(L - 7)}" fill="${lume}"/>` : ''));
          ri = dr - pad - dr * 0.185; r12 = dr - pad - dr * 0.215;
          break;
        }
        case 'slim':
          put(h, facet(q ? 4.6 : 3.2, dr * (q ? 0.19 : 0.15)));
          ri = dr - pad - dr * 0.15; r12 = dr - pad - dr * 0.19;
          break;
        case 'baton': {
          const L = dr * (chrono3 ? 0.15 : 0.19), w = q ? 9 : 7.4, one = dark || F.panda ? lit(w, L, 1.2, 1) : facet(w, L);
          put(h, h === 0 && !F.chrono ? `<g transform="translate(-6 0)">${one}</g><g transform="translate(6 0)">${one}</g>` : one);
          ri = r12 = dr - pad - L;
          break;
        }
        case 'stick': // boya çubuk (Hız Ustası): ince uzun, dışında nokta
          put(h, `<rect x="-2.6" y="0" width="5.2" height="${f1(dr * 0.17)}" rx="0.8" fill="${lume}"/>` + (h === 0 ? `<circle cx="-7.5" cy="2.4" r="2.2" fill="${lume}"/><circle cx="7.5" cy="2.4" r="2.2" fill="${lume}"/>` : ''));
          ri = r12 = dr - pad - dr * 0.17;
          break;
        case 'blocks':
          put(h, h === 0 && !F.chrono2 ? `<g transform="translate(-6.5 0)">${lit(9, 15, 1, 1)}</g><g transform="translate(6.5 0)">${lit(9, 15, 1, 1)}</g>` : lit(q ? 12 : 10, q ? 15 : 13, 1, 1));
          ri = r12 = dr - pad - 15;
          break;
        case 'bullet': // mermi: dışı geniş, içi yuvarlak
          put(h, h === 0 ? `<g transform="translate(-6.6 0)">${lit(9.5, 25, 2, 0.8)}</g><g transform="translate(6.6 0)">${lit(9.5, 25, 2, 0.8)}</g>` : lit(q ? 13 : 11, q ? 25 : 21, 3, 0.66));
          ri = dr - pad - 21; r12 = dr - pad - 25;
          break;
        case 'dagger': // içe bakan hançer
          put(h, `<path d="M-7.5 0 H7.5 L0 ${q ? 29 : 24} Z" fill="${lume}" stroke="${mt}" stroke-width="2.4" stroke-linejoin="round"/>`);
          ri = dr - pad - 24; r12 = dr - pad - 29;
          break;
        case 'wedge': {
          const L = q ? 27 : 23, w = h === 0 ? 11 : q ? 9 : 7.5;
          put(h, `<path d="M${-w} 0 H${w} L${w * 0.55} ${L} H${-w * 0.55} Z" fill="${S.face === 'fan' ? '#FFFFFF' : lume}" stroke="${S.face === 'fan' ? '#0E1C38' : mt}" stroke-width="2" stroke-linejoin="round"/>`);
          ri = dr - pad - 23; r12 = dr - pad - 27;
          break;
        }
        case 'dots': case 'bubble': {
          const B = S.idx === 'bubble', big = B ? 8.5 : 9;
          if (h === 0 && !B) put(h, `<path d="M-12 1 H12 L0 24 Z" fill="${lume}" stroke="${mt}" stroke-width="2.6" stroke-linejoin="round"/>`);
          else if (q && !B) put(h, lit(10.5, 23, 1.5, 1));
          else put(h, B ? `<circle cx="0" cy="${big + 1}" r="${q ? big + 1 : big - 2}" fill="${q ? '#F2682C' : S.c}"/><circle cx="-2.6" cy="${big - 2}" r="2" fill="#FFF" opacity="0.7"/>` : `<circle cx="0" cy="${big + 1}" r="${big}" fill="${lume}" stroke="${mt}" stroke-width="2.6"/>`);
          ri = dr - pad - 20; r12 = dr - pad - 25;
          break;
        }
        case 'gem':
          put(h, stone(0, 6, q ? 5.6 : 3.8, h * 20));
          ri = dr - pad - 11; r12 = dr - pad - 13;
          break;
        case 'roman': {
          const s = S.shape === 'tank' ? 20 : S.shape === 'square' ? 21 : Math.round(dr * 0.195), v = at(h) - (F.roman ? 2 : 0), col = F.roman ? ink : S.gold && !dark ? '#6E4E12' : ink;
          if (S.shape === 'tank') { // dikdörtgende rakamlar ayakta, yan yana iki sütun
            const x = h % 6 ? (h < 6 ? 51 : -51) : 0, y = [-98, -98, -49, 0, 49, 98, 98, 98, 49, 0, -49, -98][h];
            b += `<text transform="translate(${CX + x} ${f1(CY + y + 6.6)}) scale(${ROMANS[h].length > 3 ? 0.74 : 0.92} 1)" ${ROMAN} font-size="19" font-weight="bold" fill="${col}" text-anchor="middle">${ROMANS[h]}</text>`;
            ri = r12 = 88;
            break;
          }
          // Rakamlar merkeze dik durur; uzunlar yanlardan sıkıştırılır
          const k = ROMANS[h].length > 3 ? 0.78 : 0.94;
          b += `<text transform="translate(${CX} ${CY}) rotate(${h * 30}) translate(0 ${f1(-v + s * 0.72)}) scale(${k} 1)" x="0" y="0" ${ROMAN} font-size="${s}" font-weight="bold" fill="${col}" text-anchor="middle">${ROMANS[h]}</text>`;
          ri = r12 = dr - pad - s * 0.8 - (F.roman ? 14 : 0);
          break;
        }
        case 'arabic': {
          const col = S.numCol || (F.cream ? CREAM : S.id === 't1_svoc_gent' ? '#2A2D33' : ink);
          upright(h, h || 12, size * (S.num === 'din' ? 1.06 : 1), col, font);
          ri = dr - pad - size * 1.02; r12 = dr - pad - size * 0.86;
          break;
        }
        case 'kid':
          upright(h, h || 12, size * 1.16, ['#E5484D', '#F08A24', '#2FA35B', '#2C7BE5', '#8A4FD0', '#E0559A'][h % 6], DIN);
          ri = dr - pad - size * 1.16; r12 = dr - pad - size;
          break;
        case 'field': {
          upright(h, h || 12, size, S.dark ? lume : ink, font);
          const r = at(h) - size - 8.5, [x, y] = pol(r, h * 30);
          if (!(F.daydate && h === 2)) b += `<text x="${f1(x)}" y="${f1(y + 3.6)}" ${font} font-size="9.5" font-weight="bold" fill="${S.dark ? '#E0705F' : '#C23A2C'}" text-anchor="middle">${h ? h + 12 : 24}</text>`;
          ri = dr - pad - size - 15; r12 = dr - pad - size - 13;
          break;
        }
        case 'pilot': // 12'de üçgen, çeyreklerde rakam
          if (h === 0) put(h, `<path d="M-13 0 H13 L0 22 Z" fill="${lume}"/><circle cx="-16" cy="16" r="2.6" fill="${lume}"/><circle cx="16" cy="16" r="2.6" fill="${lume}"/>`);
          else if (q) upright(h, h, size * 1.2, lume, font);
          else put(h, `<rect x="-3.6" y="0" width="7.2" height="21" rx="1" fill="${lume}"/>`);
          ri = dr - pad - 21; r12 = dr - pad - 23;
          break;
        case 'marlin': // çiftlerde eski tarz rakam, teklerde ince kama
          if (h % 2 === 0) upright(h, h || 12, size * 1.02, '#2B2E35', font);
          else put(h, `<path d="M-3.4 0 H3.4 L0 22 Z" fill="${tone(mt, -0.15)}" stroke="${o}" stroke-width="1"/>`);
          ri = dr - pad - 22; r12 = dr - pad - size;
          break;
        case 'alpinist':
          if (h % 2 === 0) upright(h, h || 12, size * 1.02, '#E3C069', font);
          else put(h, `<path d="M-6 0 H6 L0 20 Z" fill="#E3C069" stroke="#6E5212" stroke-width="1"/>`);
          ri = dr - pad - 20; r12 = dr - pad - size;
          break;
        case 'conquest': // 12, 6, 9 rakam; arada uzun kamalar
          if (q) upright(h, h || 12, size * 1.25, lume, font);
          else put(h, `<path d="M-6.5 0 H6.5 L1.8 24 H-1.8 Z" fill="${lume}" stroke="${mt}" stroke-width="2"/>`);
          ri = dr - pad - 24; r12 = dr - pad - size * 1.1;
          break;
        case 'sixtyfive': // altmışlar dalgıcı: çeyreklerde iri rakam
          if (q) upright(h, h || 12, size * 1.36, CREAM, font);
          else put(h, `<path d="M-5.5 0 H5.5 L3 22 H-3 Z" fill="${CREAM}"/>`);
          ri = dr - pad - 22; r12 = dr - pad - size * 1.15;
          break;
      }
    }
    return { body: b, ri, r12, size };
  }

  // ------------------------------------------------------------------
  //  Marka, amblem, yazılar: 12'nin altındaki boşluğa sırayla dizilir
  // ------------------------------------------------------------------
  const BRANDS = {
    Kasi: { f: SANS, sp: 2.4 }, 'Svoç': { f: SANS, sp: 0.4, it: true }, Sekio: { f: SANS, sp: 2.2 }, People: { f: SANS, sp: 2 }, Lorien: { f: SERIF, sp: 1.4, k: 0.9 }, Timeks: { f: SANS, sp: 2.4, k: 0.95 },
    Dizel: { f: SANS, sp: 0, it: true, k: 1.25 }, Hamilten: { f: SANS, sp: 1.8, k: 0.92 }, Kissot: { f: SANS, sp: 2.2 }, Mango: { f: SERIF, sp: 1.6, k: 0.92 }, Versene: { f: ROMAN, sp: 2.2, k: 1 },
    Tagg: { f: SANS, sp: 0.8, k: 0.8 }, Shortines: { f: ROMAN, sp: 1.6, k: 0.98 }, Psi: { f: ROMAN, sp: 2.6, k: 1.02 }, Cartir: { f: BOOK, sp: 0.2, it: true, own: true, k: 1.2 }, Roler: { f: ROMAN, sp: 2.2, k: 1 },
    Ad: { f: ROMAN, sp: 2, k: 1 }, Petek: { f: ROMAN, sp: 1.8, k: 0.98, w: 'bold' }, 'Yakup&Ko': { f: ROMAN, sp: 0.6, own: true, text: 'Yakup & Ko' }, Hublo: { f: SANS, sp: 1.4, k: 0.85 },
    'Lui Viton': { f: SANS, sp: 2, k: 0.7 }, Purnel: { f: ROMAN, sp: 1.6, it: true, k: 0.9 }, Yeger: { f: ROMAN, sp: 1, k: 0.84, text: 'YEGER-LEKULTR' },
  };
  function emblem(S, y, col) {
    const g = GOLD, gd = tone(g, -0.5), at = `transform="translate(${CX} ${f1(y)})"`;
    switch (S.brand) {
      case 'Roler': return { h: 17, s: `<g ${at}><path d="M-15 17 L-17.5 3.5 L-10 10.5 L-8 0 L-3 9.5 L0 -3 L3 9.5 L8 0 L10 10.5 L17.5 3.5 L15 17 Z" fill="${tone(g, 0.18)}" stroke="${gd}" stroke-width="1.1" stroke-linejoin="round"/>` +
        [[-17.5, 3], [-8, -1], [0, -4], [8, -1], [17.5, 3]].map(p => `<circle cx="${p[0]}" cy="${p[1]}" r="2.3" fill="${tone(g, 0.35)}" stroke="${gd}" stroke-width="0.7"/>`).join('') + `<path d="M-12 14.5 H12" stroke="#FFF" stroke-width="1" opacity="0.6"/></g>` };
      case 'Psi': return { h: 16, s: `<text x="${CX}" y="${f1(y + 15)}" ${SERIF} font-size="21" font-weight="bold" fill="${col}" text-anchor="middle">Ψ</text>` };
      case 'Petek': return { h: 13, s: `<path ${at} d="M0 0 Q1.6 5 6.6 6.6 Q1.6 8 0 13.2 Q-1.6 8 -6.6 6.6 Q-1.6 5 0 0 Z" fill="${S.metal === '#C6CDD5' ? col : tone(g, 0.1)}"/>` };
      case 'Shortines': return { h: 10, s: `<g ${at} fill="${col}"><path d="M-3.5 4.5 L-25 0 L-18.5 4 L-23 4.2 L-15.5 7.4 L-19 8 L-3.5 9.4 Z M3.5 4.5 L25 0 L18.5 4 L23 4.2 L15.5 7.4 L19 8 L3.5 9.4 Z"/><rect x="-2.4" y="1.4" width="4.8" height="8.4" rx="0.8"/></g>` };
      case 'Mango': return { h: 12, s: `<g ${at}><path d="M-6.5 0 H6.5 V5.5 Q5.5 10 0 12 Q-5.5 10 -6.5 5.5 Z" fill="#C8372D" stroke="#FFF" stroke-width="0.8"/><path d="M-3.4 3 H3.4" stroke="#FFF" stroke-width="1.5"/></g>` };
      case 'Hublo': return S.F.skeleton ? null : { h: 0, s: '' };
    }
    return null;
  }
  /** Aslan başı madalyonu (Versene'nin imzası). */
  function lion(cx, cy, R) {
    let L = `<g transform="translate(${cx} ${f1(cy)}) scale(${f2(R / 30)})"><circle r="31" fill="none" stroke="#E2BE55" stroke-width="0" />`;
    for (let i = 0; i < 16; i++) L += `<path d="M-7 -19 Q-3 -40 1 -38 Q6 -34 7 -19 Z" fill="#9C6F1C" stroke="#6A4810" stroke-width="0.8" transform="rotate(${i * 22.5 + 11})"/>`;
    for (let i = 0; i < 16; i++) L += `<path d="M-6 -16 Q-2 -33 1 -31.5 Q5 -28 6 -16 Z" fill="#DDB64A" stroke="#8A6420" stroke-width="0.8" transform="rotate(${i * 22.5})"/>`;
    L += '<circle cx="-13" cy="-14" r="5" fill="#C9A24A" stroke="#7A5A18" stroke-width="1.4"/><circle cx="13" cy="-14" r="5" fill="#C9A24A" stroke="#7A5A18" stroke-width="1.4"/>';
    L += '<path d="M-15 -8 Q-16 -19 0 -19 Q16 -19 15 -8 Q16 5 10 12 Q6 19 0 19 Q-6 19 -10 12 Q-16 5 -15 -8 Z" fill="#EFD27A" stroke="#7A5A18" stroke-width="1.7"/><path d="M0 -18 Q-9 -16 -13 -8 Q-8 -11 -3 -7 L-3 1 H3 L3 -7 Q8 -11 13 -8 Q9 -16 0 -18 Z" fill="#D9AF45" opacity="0.7"/>';
    L += '<path d="M-11 -5.5 Q-7 -8 -3.6 -4 Q-7 -2 -11 -5.5 Z M11 -5.5 Q7 -8 3.6 -4 Q7 -2 11 -5.5 Z" fill="#3A2608"/><path d="M-4.6 2 H4.6 L2 7 H-2 Z" fill="#5A3E10"/><path d="M0 7 V10 M-7 10 Q-3 14 0 10 Q3 14 7 10" stroke="#5A3E10" stroke-width="1.7" fill="none" stroke-linecap="round"/></g>';
    return L;
  }

  function texts(S, m, ix) {
    const F = S.F, dr = S.dr, ink = S.ink;
    let b = '';
    if (!S.brand) {
      if (!['kid', 'gem'].includes(S.idx) && S.face !== 'fan') b += `<text x="${CX}" y="${f1(CY - (F.chrono ? 46 : 42))}" ${SANS} font-size="10.5" letter-spacing="2.4" fill="${S.face === 'rosette' ? '#5A4012' : ink}" opacity="0.62" text-anchor="middle">QUARTZ</text>`;
      if (S.idx === 'gem') b += `<path d="M${CX} ${CY - 54} q-5 -7 -9 -1 q-2 5 9 12 q11 -7 9 -12 q-4 -6 -9 1 Z" fill="${S.c}"/>`;
      return b;
    }
    const B = BRANDS[S.brand] || { f: SANS, sp: 2 }, brand = B.text || (B.own ? S.brand : S.brand === 'Dizel' ? 'DIZEL' : upper(S.brand));
    const skel = F.skeleton && !F.opera && !F.roulette && !F.hypercar;
    let col = S.brand === 'Yakup&Ko' ? GOLD : ink, x = CX, y = -Math.min(ix.ri * 0.866 - 2, ix.r12 - 7), weight = B.w || 'bold';
    const numerals = ['arabic', 'field', 'kid', 'roman'].includes(S.idx);
    if (numerals) y = -Math.min((ix.ri + ix.size * 0.35) * 0.866 - ix.size * 0.28, ix.r12 - 4);
    let limit = null;
    if (F.dayarc) y = -(dr - 42);
    if (F.mrdaddy) { y = 12; limit = 62; }
    if (F.ventura) { x = 186; y = -40; limit = 64; }
    if (F.roulette) { y = -46; limit = 74; }
    if (F.hypercar) y = -139;
    if (F.reverso) { y = -68; limit = 120; }
    if (F.opera) { y = 62; x = 254; limit = 62; col = '#F3DDA8'; }
    if (skel && !F.reverso) y = -Math.min(-y, 66);
    if (S.shape === 'tank') { y = -60; limit = 58; }
    if (S.shape === 'square' && F.roman) { y = -52; limit = 100; }
    if (S.shape === 'pebble') { y = -62; limit = 110; }
    // 12'nin yerinde ya da altında amblem
    if (F.lion) {
      const R = F.chrono ? 15 : 19;
      if (S.idx === 'none') { b += lion(CX, CY - 46, 32); y = 36; } else { const top = -(dr - rimPad(S) - 1); b += lion(CX, CY + top + R, R * 0.8); y = Math.max(top + R * 2 + 1, -(ix.ri * 0.866 + 3)); }
      col = S.dark ? '#E9CB77' : '#7A5A18';
    }
    let em = null;
    if (!skel && !F.opera && !F.roulette && !F.mrdaddy && !F.pointerdate && !(F.daymonth || F.moon && F.tourbillon)) {
      const on12 = S.brand === 'Roler' && !F.diver && !F.gmt && !F.dayarc;
      em = emblem(S, CY + (on12 ? -(dr - rimPad(S) - 1) : y), col);
      if (em) { b += em.s; y = on12 ? Math.max(-(dr - rimPad(S) - 22), -(ix.ri * 0.866 + 4)) : y + em.h + 3; }
    }
    // Markanın boyu: bulunduğu yükseklikteki boşluğa göre
    const want = (skel ? 15 : dr * 0.155) * (B.k || 1);
    const room = top => limit || Math.min(dr * 1.16, 2 * Math.sqrt(Math.max(200, ix.ri * ix.ri - top * top)) - 7);
    let size = want, sp = B.sp;
    if (S.brand === 'Tagg' && !skel) { // kalkanın içinde
      const w = 46, h = 21;
      b += `<path d="M${CX - w / 2} ${f1(CY + y)} H${CX + w / 2} V${f1(CY + y + h * 0.56)} Q${CX + w / 2 - 2} ${f1(CY + y + h * 0.84)} ${CX} ${f1(CY + y + h + 3)} Q${CX - w / 2 + 2} ${f1(CY + y + h * 0.84)} ${CX - w / 2} ${f1(CY + y + h * 0.56)} Z" fill="#14161A" stroke="#D8DDE3" stroke-width="2.6"/><path d="M${CX - w / 2 + 2} ${f1(CY + y + 2)} H${CX + w / 2 - 2} V${f1(CY + y + h * 0.5)} H${CX - w / 2 + 2} Z" fill="#1E6B3A" opacity="0"/>`;
      size = 13.5; sp = 1; col = '#F4F4EE';
      const base = y + 14;
      b += label(x, CY + base, size, brand); y += h + 8;
    } else if (S.brand === 'Ad') {
      const w = 34, h = 19;
      b += `<rect x="${CX - w / 2}" y="${f1(CY + y)}" width="${w}" height="${h}" rx="2.5" fill="${mix(S.dial, '#000000', 0.55)}" stroke="${tone(GOLD, 0.2)}" stroke-width="1.6"/>`;
      col = '#EBCB78'; size = 15; sp = 1.6;
      b += label(x, CY + y + 14.6, size, brand); y += h + 9;
    } else {
      const cap = 0.72, w1 = textW(brand, B.f, 1, weight, 0, B.it), n = brand.length - 1;
      for (let k = 0; k < 24; k++) { if (w1 * size + sp * n * size / want <= room(y)) break; size *= 0.97; }
      sp = B.sp * size / want;
      const base = y + size * cap;
      if (skel) {
        const pw = w1 * size + sp * n + 16, light = F.sapphire || !S.dark;
        b += `<rect x="${f1(x - pw / 2)}" y="${f1(CY + base - size * 0.72 - 5)}" width="${f1(pw)}" height="${f1(size * 0.72 + 10)}" rx="3" fill="${light ? '#F6F8FA' : '#101216'}" stroke="${light ? '#8E98A3' : '#8A929B'}" stroke-width="1.2" opacity="0.95"/>`;
        col = S.brand === 'Yakup&Ko' ? GOLD : light ? '#1E2126' : '#F1F1EC';
      }
      b += label(x, CY + base, size, brand);
      y = base + 4;
      if (S.brand === 'Svoç') b += `<circle cx="${f1(x + (w1 * size + sp * n) / 2 + 7)}" cy="${f1(CY + base - size * 0.36)}" r="4.2" fill="${RED}"/>`;
      if (S.brand === 'Dizel') { const lw = (w1 * size) * 0.98; b += `<path d="M${f1(x - lw / 2)} ${f1(CY + y + 0.5)} h${f1(lw)} l-1.4 3.4 h${f1(-lw)} Z" fill="#D2302A"/>`; y += 6; }
    }
    function label(tx, ty, s, t) {
      INFO.brand = { x: tx, y: Math.round(ty * 10) / 10, size: Math.round(s * 10) / 10, serif: B.f !== SANS, italic: !!B.it, bold: weight === 'bold', color: col, text: t };
      return isFace() ? '' : `<text x="${tx}" y="${f1(ty)}" ${B.f} font-size="${f1(s)}" font-weight="${weight}" letter-spacing="${f2(sp)}" dx="${f2(sp / 2)}" fill="${col}" text-anchor="middle" ${B.it ? 'font-style="italic"' : ''}>${esc(t)}</text>`;
    }
    const small = (t, yy, s, o) => `<text x="${(o && o.x) || x}" y="${f1(CY + yy)}" ${(o && o.f) || SANS} font-size="${s}" letter-spacing="${(o && o.sp) || 1.2}" fill="${(o && o.c) || ink}" opacity="${(o && o.op) || 0.82}" text-anchor="middle" ${o && o.it ? 'font-style="italic"' : ''} ${o && o.b ? 'font-weight="bold"' : ''}>${t}</text>`;
    if (F.mrdaddy || F.ventura || F.hypercar || F.reverso || F.opera || F.chrono2 && skel) return b;
    if (S.brand === 'Petek' || S.brand === 'Yakup&Ko') { if (!F.daymonth && !F.moon) b += small('CENEVRE', y + 6.5, 7.6, { sp: 2.6, f: ROMAN, c: col }); return b + bottom(); }
    // Alt satır: kadranın ne olduğu (üstte yer varsa)
    let sub = F.chrono2 ? '' : F.chrono ? 'KRONOGRAF' : F.gmt ? 'GMT · 24 SAAT' : S.idx === 'pilot' ? 'RADYO KONTROL' : S.tier >= 2 ? 'OTOMATİK' : S.brand === 'Kasi' ? 'QUARTZ' : '';
    if (S.brand === 'Roler') sub = 'İSTİRİDYE SÜREKLİ';
    if (S.brand === 'Sekio' && F.snow) sub = 'SPRING DRIVE';
    if (F.daydate && S.tier === 1) sub = '5 SPOR';
    if (F.lion || S.brand === 'Timeks' || S.brand === 'Dizel' || S.brand === 'Cartir' || S.brand === 'Svoç' && S.tier < 2 || S.tier >= 5 && S.brand !== 'Roler' || F.daymonth || F.dayarc || F.mega || skel || S.id === 't2_hamilten_haki') sub = '';
    if (sub && y < -16) b += small(sub, y + 7, S.brand === 'Roler' ? 7.2 : 8, { sp: S.brand === 'Roler' ? 0.7 : 1.3, f: S.brand === 'Roler' ? ROMAN : SANS, b: S.brand === 'Roler' });
    return b + bottom();
    /** 6'nın üstündeki satırlar. */
    function bottom() {
      const w = S.name.split(' '), nick = upper(w[0].length < 3 ? w[0] + ' ' + w[1] : w[0]);
      let s = '';
      if (F.date6 || F.smallsec || F.moon || F.tourbillon || F.sunmoon || F.chrono || F.chrono2 || F.powerres && false || F.skeleton || F.roulette || F.subs2 || F.pointerdate || S.shape === 'square' && F.roman || S.shape === 'tank' || S.shape === 'pebble' || F.lion) return s;
      if (F.diver) {
        const red = S.brand === 'Roler' || S.brand === 'Mango' || S.brand === 'Kasi';
        const word = S.tier >= 3 ? nick : '';
        if (word) s += small(word, 42, 9.4, { b: true, sp: 1.2, c: red ? '#E9DFC2' : ink });
        s += small(S.tier >= 3 ? '300 M' : '200 M', word ? 53 : 46, word ? 8 : 9.4, { b: !word, c: red ? '#E0574A' : ink, sp: 1 });
        if (S.fish) s += `<path d="M${CX - 11} ${CY + 27} q7 -7 15 -1 l6 -4 l-1.5 5 l1.5 5 l-6 -3.4 q-8 5.6 -15 -1.6 Z" fill="${ink}" opacity="0.85"/>`;
        return s;
      }
      if (F.star) { const w = CY + 46; return `<path d="M${CX} ${w - 11} L${CX + 3.2} ${w - 3.2} L${CX + 11} ${w} L${CX + 3.2} ${w + 3.2} L${CX} ${w + 11} L${CX - 3.2} ${w + 3.2} L${CX - 11} ${w} L${CX - 3.2} ${w - 3.2} Z" fill="${tone(GOLD, 0.15)}" stroke="${tone(GOLD, -0.5)}" stroke-width="1"/>`; }
      if (S.idx === 'field' && S.brand === 'Timeks') return small('IŞIKLI GECE', 38, 8, { sp: 1.6 });
      if (S.tier >= 3 && !F.octagon) s += small(nick, 47, 8.8, { sp: 1.6 });
      else if (S.tier >= 1 && F.date && S.tier < 3 && S.brand !== 'Kasi') s += small('100 M', 46, 8.4);
      return s;
    }
  }

  // ------------------------------------------------------------------
  //  Alt kadranlar ve komplikasyonlar
  // ------------------------------------------------------------------
  function sub(S, x, y, r, o) {
    o = o || {};
    const fill = o.fill || (S.dark ? mix(S.dial, '#FFFFFF', 0.1) : mix(S.dial, '#000000', 0.08)), dk = isDark(fill), col = dk ? '#EFEFE8' : '#22252B', edge = o.edge || S.metal;
    let s = '';
    const shape = (q, f, e) => o.square ? `<rect x="${f1(x - q)}" y="${f1(y - q)}" width="${f1(2 * q)}" height="${f1(2 * q)}" rx="${f1(q * 0.24)}" fill="${f}" ${e || ''}/>` : `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(q)}" fill="${f}" ${e || ''}/>`;
    s += shape(r + 1.6, isFace() ? tone(edge, -0.2) : 'url(#edge2)') + shape(r, fill);
    // Plak gibi ince halkalar
    if (!o.square) for (let q = r - 3; q > 4; q -= 2.6) s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(q)}" fill="none" stroke="${dk ? '#FFF' : '#000'}" stroke-width="0.7" opacity="${dk ? 0.1 : 0.09}"/>`;
    const t = (deg, a, b, w, op) => `<rect x="${f2(x - w / 2)}" y="${f1(y - a)}" width="${w}" height="${f1(a - b)}" fill="${col}" opacity="${op}" transform="rotate(${deg} ${f1(x)} ${f1(y)})"/>`;
    const n = o.marks || 12, big = o.big || 3;
    for (let i = 0; i < n; i++) s += t(i * 360 / n, r - 1.5, r - (i % big ? 4.5 : 7), i % big ? 1.1 : 1.9, i % big ? 0.75 : 0.95);
    if (o.nums) o.nums.forEach((v, i) => { const a = (i + 1) * 360 / o.nums.length * D2R, q = r - 12.5; s += `<text x="${f1(x + q * Math.sin(a))}" y="${f1(y - q * Math.cos(a) + 2.9)}" ${DIN} font-size="8.2" font-weight="bold" fill="${col}" text-anchor="middle">${v}</text>`; });
    if (o.label) s += `<text x="${f1(x)}" y="${f1(y + r * 0.56)}" ${DIN} font-size="${f1(Math.max(6.6, r * 0.28))}" font-weight="bold" fill="${col}" text-anchor="middle" opacity="0.9">${o.label}</text>`;
    const h = o.hand || (dk ? '#F1F1EA' : '#22252B');
    s += `<g transform="translate(${f1(x)} ${f1(y)}) rotate(${o.deg || 0})"><path d="M-1.5 7 L-1.1 ${f1(-r + 7)} L0 ${f1(-r + 4)} L1.1 ${f1(-r + 7)} L1.5 7 Z" fill="${h}"/><circle r="2.8" fill="${h}"/></g><circle cx="${f1(x)}" cy="${f1(y)}" r="1" fill="${dk ? '#222' : '#DDD'}"/>`;
    return s;
  }
  function windowBox(x, y, w, h, S, fill) {
    const e = tone(S.metal, -0.1);
    return `<rect x="${f1(x - w / 2 - 2)}" y="${f1(y - h / 2 - 2)}" width="${w + 4}" height="${h + 4}" rx="2.6" fill="${tone(e, 0.45)}" stroke="${tone(e, -0.7)}" stroke-width="0.9"/><rect x="${f1(x - w / 2)}" y="${f1(y - h / 2)}" width="${w}" height="${h}" rx="1.2" fill="${fill || '#FBFBF6'}"/>` +
      (isFace() ? '' : `<path d="M${f1(x - w / 2)} ${f1(y - h / 2 + 1.6)} H${f1(x + w / 2)}" stroke="#000" stroke-width="3" opacity="0.16"/>`);
  }
  function dateText(x, y, size, color) {
    INFO.date = { x, y, size, color, bold: true };
    return isFace() ? '' : `<text x="${f1(x)}" y="${f1(y)}" ${SANS} font-size="${size}" font-weight="bold" fill="${color}" text-anchor="middle">17</text>`;
  }

  function complications(S, m, ix) {
    const F = S.F, dr = S.dr, dark = S.dark, ink = S.ink;
    let b = '';
    const accent = F.redaccents || F.redsec ? '#D2302A' : null, a = Math.round(dr * 0.445), r = f => Math.round(dr * f * 10) / 10;
    const panda = F.panda ? dark ? '#F0F0EA' : '#17191D' : null;
    if (F.chrono2) {
      const y = F.tourbillon ? -18 : -2, rr = F.tourbillon ? 25 : S.shape === 'square' ? 30 : 29;
      for (const [s, d] of [[-1, 40], [1, 200]]) b += sub(S, CX + s * (F.tourbillon ? 50 : 54), CY + y, rr, { square: S.shape === 'square', deg: d, hand: accent || '#D2302A', fill: S.shape === 'square' ? '#E9ECEF' : null, nums: S.shape === 'square' ? s < 0 ? [10, 20, 30] : [20, 40, 60] : null });
    } else if (F.mega) {
      for (const [x, y, d, n] of [[-a - 6, 4, 30, [8, 4, 12]], [a + 6, 4, 150, [20, 40, 60]], [0, a + 8, 250, [10, 20, 30]]]) b += sub(S, CX + x, CY + y, r(0.262), { deg: d, hand: '#E0463C', nums: n, edge: '#D2302A' });
    } else if (F.chrono) {
      const oct = S.shape === 'octagon';
      for (const [x, y, d, n] of [[-a, 2, 300, [10, 20, 30]], [a, 2, 65, [20, 40, 60]], [0, a + 4, 212, [3, 6, 9, 12]]])
        b += F.meteorite ? Art.gem.meteorite(CX + x, CY + y, r(0.235), d) + `<circle cx="${CX + x}" cy="${CY + y}" r="${r(0.245)}" fill="none" stroke="${GOLD}" stroke-width="2.4"/>`
          : sub(S, CX + x, CY + y, r(0.238), { deg: d, nums: S.tier > 0 ? n : null, fill: panda || (oct ? '#26292F' : null), hand: accent && !F.panda ? '#E0463C' : S.gold && dark ? '#E3C069' : null, edge: S.sub === 'ring' ? '#4D86C6' : F.goldidx ? GOLD : null });
    }
    if (F.mrdaddy) for (const [lab, x, y, d, c] of [['İST', 0, -60, 20, '#E2B33C'], ['NY', 60, 0, 140, '#E0463C'], ['TOK', 0, 60, 250, '#57B0E3'], ['LON', -60, 0, 330, '#6CC48A']]) b += sub(S, CX + x, CY + y, 25, { deg: d, label: lab, hand: c, edge: c });
    if (dateAt3(F)) {
      const q = dateBox(S), dk = F.daydate && S.tier < 3 || (dark && ['Petek', 'Ad', 'People'].includes(S.brand) && !F.cyclops), fill = dk && !F.daydate ? '#14161A' : '#FBFBF6', tc = dk && !F.daydate ? '#F2F2EC' : '#1E2126';
      b += windowBox(q.x, CY, q.w, q.h, S, fill);
      if (F.daydate) b += `<text x="${f1(q.x - 11)}" y="${CY + 5}" ${SANS} font-size="13" font-weight="bold" fill="#1E2126" text-anchor="middle">PZT</text><path d="M${f1(q.x + 7)} ${CY - 11} V${CY + 11}" stroke="#8C9299" stroke-width="1.2"/>` + dateText(q.x + 17.5, CY + 5.6, 15.5, '#1E2126');
      else if (F.cyclops) b += dateText(q.x, CY + 8, 22, tc);
      else b += dateText(q.x, CY + 6, 16.5, tc);
    }
    if (F.date6) { const y = CY + dr - rimPad(S) - 13; b += windowBox(CX, y, 26, 20, S) + dateText(CX, y + 5.8, 16, '#1E2126'); }
    if (F.dayarc) {
      // 12'de gün yazan yay pencere
      const r0 = dr - 16, r1 = dr - 33, e = tone(S.metal, -0.1);
      b += `<path d="${sector(r0 + 2, r1 - 2, -26.4, 26.4)}" fill="${tone(e, 0.4)}" stroke="${tone(e, -0.7)}" stroke-width="1"/><path d="${sector(r0, r1, -25.2, 25.2)}" fill="#FBFBF6"/>`;
      b += [...'PAZARTESİ'].map((ch, i) => `<text x="${CX}" y="${f1(CY - r1 - 4.2)}" ${SANS} font-size="10.8" font-weight="bold" fill="#1E2126" text-anchor="middle" ${rot((i - 4) * 5.35)}>${ch}</text>`).join('');
    }
    if (F.daymonth && !F.reverso) {
      const y = CY - (S.idx === 'arabic' ? 33 : 36);
      for (const [x, t] of [[-23, 'PZT'], [23, 'OCA']]) b += windowBox(CX + x, y, 34, 17, S) + `<text x="${CX + x}" y="${y + 4.7}" ${SANS} font-size="12.5" font-weight="bold" fill="${x > 0 ? '#B3261E' : '#1E2126'}" text-anchor="middle">${t}</text>`;
    }
    if (F.subs2) b += sub(S, CX - 52, CY + 4, 24, { deg: 60, label: 'GÜN', marks: 7, big: 1 }) + sub(S, CX + 52, CY + 4, 24, { deg: 200, label: 'TARİH', marks: 31, big: 5 });
    if (F.smallsec) b += sub(S, CX, CY + dr * 0.52, r(0.2), { deg: 140, marks: 12 });
    if (F.powerres) {
      // Güç rezervi: 8 tarafında yay ölçek
      const px = CX - dr * 0.36, py = CY + dr * 0.2, q = dr * 0.27, p = (k, d) => [px + k * Math.cos(d * D2R), py + k * Math.sin(d * D2R)];
      b += `<path d="M${p(q, 170).map(f1).join(' ')}A${f1(q)} ${f1(q)} 0 0 1 ${p(q, 275).map(f1).join(' ')}" stroke="${ink}" stroke-width="1.3" fill="none" opacity="0.85"/><path d="M${p(q - 3, 170).map(f1).join(' ')}A${f1(q - 3)} ${f1(q - 3)} 0 0 1 ${p(q - 3, 196).map(f1).join(' ')}" stroke="#C8372D" stroke-width="3.4" fill="none"/>`;
      for (let i = 0; i <= 6; i++) { const d = 170 + i * 17.5; b += `<path d="M${p(q, d).map(f1).join(' ')}L${p(q + (i % 3 ? 4 : 7), d).map(f1).join(' ')}" stroke="${ink}" stroke-width="1.5"/>`; }
      const [hx, hy] = p(q - 2, 250);
      b += `<path d="M${f1(px)} ${f1(py)}L${f1(hx)} ${f1(hy)}" stroke="${F.bluesec ? '#2B5BD7' : ink}" stroke-width="2.4" stroke-linecap="round"/><circle cx="${f1(px)}" cy="${f1(py)}" r="3.4" fill="${F.bluesec ? '#2B5BD7' : ink}"/>`;
    }
    if (F.moon) {
      const big = !F.tourbillon, my = big ? CY + dr * 0.54 : CY - 34, q = big ? dr * 0.27 : 21;
      b += moon(S, CX, my, q);
    }
    if (F.sunmoon) {
      const y = CY + dr * 0.5, q = dr * 0.25;
      b += `<circle cx="${CX}" cy="${f1(y)}" r="${f1(q + 2)}" fill="${S.metal}" stroke="${tone(S.metal, -0.6)}" stroke-width="1"/><path d="M${f1(CX - q)} ${f1(y)}A${f1(q)} ${f1(q)} 0 0 1 ${f1(CX + q)} ${f1(y)}Z" fill="#8CC7EC"/><path d="M${f1(CX - q)} ${f1(y)}A${f1(q)} ${f1(q)} 0 0 0 ${f1(CX + q)} ${f1(y)}Z" fill="#17264E"/>`;
      for (let i = 0; i < 8; i++) b += `<rect x="${f1(CX - 10)}" y="${f1(y - 23)}" width="2" height="3.6" fill="#F7C744" transform="rotate(${i * 45} ${f1(CX - 9)} ${f1(y - 12)})"/>`;
      b += `<circle cx="${f1(CX - 9)}" cy="${f1(y - 12)}" r="6.4" fill="#F9CF52"/><circle cx="${f1(CX + 9)}" cy="${f1(y + 11)}" r="7" fill="#F5E5A9"/><circle cx="${f1(CX + 12.5)}" cy="${f1(y + 8.6)}" r="6" fill="#17264E"/>` + [[-12, 9], [-5, 17], [-16, 4], [1, 7]].map(p => `<circle cx="${f1(CX + p[0])}" cy="${f1(y + p[1])}" r="1.3" fill="#FFF"/>`).join('');
    }
    if (F.engine) b += Art.gem.engine();
    if (F.reverso) b += Art.gem.reversoDial();
    if (F.doubletourbillon) return b + tourbillon(S, CX - 47, CY + 50, 34, '#E0313B', true) + tourbillon(S, CX + 47, CY + 50, 34, '#E0313B', true);
    if (F.tourbillon) {
      if (F.hypercar) return b + tourbillon(S, 200, 210, 30);
      if (F.reverso) return b + tourbillon(S, 162, 340, 30);
      if (F.opera) return b + tourbillon(S, 156, 350, 28);
      if (F.constantforce && !isFace()) b += `<circle cx="${CX}" cy="${f1(CY + dr * 0.48)}" r="${f1(dr * 0.345)}" fill="none" stroke="${GOLD}" stroke-width="2.5" stroke-dasharray="4 3"/>`;
      b += tourbillon(S, CX, CY + dr * (F.chrono2 ? 0.52 : 0.48), dr * (F.chrono2 ? 0.25 : 0.285));
    }
    return b;
  }
  function moon(S, x, y, q) {
    const e = S.metal;
    let s = `<path d="M${f1(x - q - 2)} ${f1(y + 2)}A${f1(q + 2)} ${f1(q + 2)} 0 0 1 ${f1(x + q + 2)} ${f1(y + 2)}Z" fill="${tone(e, 0.25)}" stroke="${tone(e, -0.6)}" stroke-width="1"/><path d="M${f1(x - q)} ${f1(y)}A${f1(q)} ${f1(q)} 0 0 1 ${f1(x + q)} ${f1(y)}Z" fill="#14265A"/>`;
    s += `<circle cx="${f1(x - q * 0.24)}" cy="${f1(y - q * 0.47)}" r="${f1(q * 0.35)}" fill="#F7E7A9"/><circle cx="${f1(x - q * 0.34)}" cy="${f1(y - q * 0.54)}" r="${f1(q * 0.07)}" fill="#D8C27A"/><circle cx="${f1(x - q * 0.13)}" cy="${f1(y - q * 0.36)}" r="${f1(q * 0.09)}" fill="#D8C27A"/>`;
    for (const [a, b, c] of [[0.3, 0.68, 1.7], [0.55, 0.3, 1.3], [0.27, 0.25, 1.2], [-0.72, 0.2, 1.2], [0.72, 0.13, 1]]) s += `<circle cx="${f1(x + q * a)}" cy="${f1(y - q * b)}" r="${c}" fill="#FFF6CE"/>`;
    // Ayın altından geçtiği iki yarım daire
    return s + `<path d="M${f1(x - q)} ${f1(y)}A${f1(q * 0.5)} ${f1(q * 0.34)} 0 0 1 ${f1(x)} ${f1(y)}A${f1(q * 0.5)} ${f1(q * 0.34)} 0 0 1 ${f1(x + q)} ${f1(y)}Z" fill="${S.dark ? mix(S.dial, '#FFFFFF', 0.12) : mix(S.dial, '#000000', 0.06)}" stroke="${tone(e, -0.1)}" stroke-width="1.2"/>`;
  }
  /** Tourbillon penceresi: kafes, denge çarkı, köprü. 3D'de yalnız ilk kafes döner. */
  function tourbillon(S, x, y, r, cage, sphere) {
    const first = !INFO.tourbillon, c = cage || (S.gold ? '#E3BE5C' : '#D9DEE4');
    if (first) INFO.tourbillon = { x, y: Math.round(y * 10) / 10, r: Math.round(r * 8.2) / 10 };
    const e = S.metal;
    let s = `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r + 2)}" fill="${tone(e, 0.3)}" stroke="${tone(e, -0.7)}" stroke-width="1"/><circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r - 0.6)}" fill="#121419"/>`;
    for (let i = 0; i < 24; i++) s += `<rect x="${f1(x - 0.6)}" y="${f1(y - r + 2)}" width="1.2" height="${i % 6 ? 2.6 : 4.4}" fill="#AEB6BF" transform="rotate(${i * 15} ${f1(x)} ${f1(y)})"/>`;
    if (isFace() && first) return s;
    s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r * 0.52)}" fill="none" stroke="#C89B45" stroke-width="${f1(r * 0.11)}"/>` + [20, 110, 200, 290].map(a => `<circle cx="${f1(x + r * 0.52 * Math.cos(a * D2R))}" cy="${f1(y + r * 0.52 * Math.sin(a * D2R))}" r="1.9" fill="#F3DDA0"/>`).join('');
    s += `<path d="M${f1(x)} ${f1(y)} m0 ${f1(-r * 0.1)} a${f1(r * 0.1)} ${f1(r * 0.1)} 0 0 1 0 ${f1(r * 0.24)} a${f1(r * 0.18)} ${f1(r * 0.18)} 0 0 1 0 ${f1(-r * 0.4)} a${f1(r * 0.26)} ${f1(r * 0.26)} 0 0 1 0 ${f1(r * 0.54)}" fill="none" stroke="#7FA6D8" stroke-width="1"/>`;
    if (sphere) {
      for (const k of [0, 60, 120]) s += `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${f1(r - 5)}" ry="${f1((r - 5) * 0.42)}" fill="none" stroke="${c}" stroke-width="2.8" transform="rotate(${k} ${f1(x)} ${f1(y)})"/>`;
      s += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r - 5)}" fill="none" stroke="${c}" stroke-width="2.4"/>`;
    } else for (let i = 0; i < 3; i++) s += `<g transform="rotate(${i * 120 + 10} ${f1(x)} ${f1(y)})"><path d="M${f1(x - 2.4)} ${f1(y)} L${f1(x - 1.3)} ${f1(y - r * 0.8)} H${f1(x + 1.3)} L${f1(x + 2.4)} ${f1(y)} Z" fill="${c}" stroke="${tone(c, -0.7)}" stroke-width="0.8"/><circle cx="${f1(x)}" cy="${f1(y - r * 0.78)}" r="2.6" fill="${tone(c, 0.4)}" stroke="${tone(c, -0.7)}" stroke-width="0.8"/></g>`;
    return s + `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r * 0.15)}" fill="${c}" stroke="${tone(c, -0.7)}" stroke-width="0.9"/><circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r * 0.07)}" fill="#D0213A"/>`;
  }

  // ------------------------------------------------------------------
  //  Akrep ve yelkovan (yukarıyı gösterir; uç = -uzunluk). İki yüzü iki tonda, ışıklı olanlarda ortası dolgulu.
  // ------------------------------------------------------------------
  function handParts(S, o) {
    o = o || {};
    const F = S.F, dr = F.roulette ? 80 : S.shape === 'tank' ? 72 : o.dr || S.dr, onDark = o.dark === undefined ? S.dark : o.dark;
    const lume = F.hypercar ? '#3D8BFF' : S.lume, clear = F.sapphire && F.skeleton;
    // Koyu kadranda açık çelik, açık kadranda koyu mavi-siyah çelik; altın saatte altın
    let c = F.redhands ? '#E0313B' : F.colorhands ? tone(S.c, 0.15) : F.bluehands || F.roman ? BLUE : F.hypercar ? '#DDE3EA' : F.goldhands || F.goldidx || S.gold && (!onDark || S.tier >= 4 || F.lion) ? (S.gold ? tone(S.c, -0.1) : '#D9B452') : clear ? '#2E3A55' : onDark ? '#E2E6EA' : ['baton', 'sword', 'dauphine'].includes(S.hands) && S.tier >= 2 ? '#6C7580' : '#25282E';
    if (S.hands === 'leaf') c = BLUE;
    if (S.hands === 'kid') c = '#2C7BE5';
    const ol = isDark(c) ? '#0B0C0F' : tone(c, -0.82), A = tone(c, isDark(c) ? 0.28 : 0.55), B = tone(c, isDark(c) ? -0.3 : -0.3);
    const Hh = F.roulette ? 42 : Math.min(74, dr * (F.ventura ? 0.58 : 0.6)), M = F.roulette ? 62 : Math.min(108, dr * (F.ventura ? 0.88 : 0.9));
    const p = (d, f, e) => `<path d="${d}" fill="${f}" ${e || ''}/>`, st = `stroke="${ol}" stroke-width="1.5" stroke-linejoin="round"`;
    // Yarısı aydınlık yarısı gölge bıçak: half = sağ yarının noktaları (uçtan dibe)
    const blade = half => {
      const all = half.concat(half.slice().reverse().map(q => [-q[0], q[1]])), L = a => 'M' + a.map(q => f1(q[0]) + ' ' + f1(q[1])).join('L') + 'Z', ys = half.map(q => q[1]);
      return p(L(all), A, st) + p(L(half.concat([[0, Math.max(...ys)], [0, Math.min(...ys)]])), B);
    };
    const core = half => p('M' + half.concat(half.slice().reverse().map(q => [-q[0], q[1]])).map(q => f1(q[0]) + ' ' + f1(q[1])).join('L') + 'Z', lume, `stroke="${ol}" stroke-width="0.7"`);
    let hour, minute;
    switch (S.hands) {
      case 'mercedes':
        hour = blade([[0, -Hh - 7], [4.6, -Hh + 2], [4.2, -Hh + 4], [4.2, 12]]) + `<circle cx="0" cy="${f1(-Hh + 13)}" r="12.5" fill="${A}" stroke="${ol}" stroke-width="1.5"/><circle cx="0" cy="${f1(-Hh + 13)}" r="8.8" fill="${lume}"/><path d="M0 ${f1(-Hh + 13)} V${f1(-Hh + 3)} M0 ${f1(-Hh + 13)} L-8.4 ${f1(-Hh + 18)} M0 ${f1(-Hh + 13)} L8.4 ${f1(-Hh + 18)}" stroke="${tone(c, isDark(c) ? 0.1 : -0.42)}" stroke-width="2.8"/>`;
        minute = blade([[0, -M], [5.4, -M + 15], [5, 13]]) + core([[0, -M + 9], [2.7, -M + 18], [2.5, -M * 0.34]]);
        break;
      case 'sword': case 'samurai': {
        const s = S.hands === 'samurai';
        hour = s ? blade([[0, -Hh - 4], [9.5, -Hh + 9], [9.5, -Hh * 0.42], [3.6, -Hh * 0.3], [3.6, 12]]) + core([[0, -Hh + 3], [6, -Hh + 11], [6, -Hh * 0.46]]) : blade([[0, -Hh - 3], [7.4, -Hh + 13], [4, 12]]) + core([[0, -Hh + 6], [4.4, -Hh + 15], [2.4, -Hh * 0.22]]);
        minute = blade([[0, -M], [6.2, -M + 18], [3.6, 14]]) + core([[0, -M + 9], [3.5, -M + 20], [2, -M * 0.24]]);
        break;
      }
      case 'skelsword':
        hour = p(`M0 ${f1(-Hh - 3)} L8.5 ${f1(-Hh + 15)} L5 12 H-5 L-8.5 ${f1(-Hh + 15)} Z M0 ${f1(-Hh * 0.62)} L-4 ${f1(-Hh * 0.56)} L-2.6 -4 H2.6 L4 ${f1(-Hh * 0.56)} Z`, A, st + ' fill-rule="evenodd"') + core([[0, -Hh + 5], [4.8, -Hh + 15], [4.4, -Hh * 0.64], [0, -Hh * 0.7]]);
        minute = p(`M0 ${f1(-M)} L7 ${f1(-M + 20)} L4.4 14 H-4.4 L-7 ${f1(-M + 20)} Z M0 ${f1(-M * 0.66)} L-3.4 ${f1(-M * 0.62)} L-2.2 -4 H2.2 L3.4 ${f1(-M * 0.62)} Z`, A, st + ' fill-rule="evenodd"') + core([[0, -M + 9], [3.9, -M + 21], [3.5, -M * 0.68], [0, -M * 0.73]]);
        break;
      case 'dauphine':
        hour = blade([[0, -Hh - 1], [8, -4], [0, 15]]); minute = blade([[0, -M], [6.2, -4], [0, 17]]);
        break;
      case 'leaf':
        hour = p(`M0 ${f1(-Hh)} C4 ${f1(-Hh * 0.7)} 8.5 ${f1(-Hh * 0.45)} 2.6 0 V12 H-2.6 V0 C-8.5 ${f1(-Hh * 0.45)} -4 ${f1(-Hh * 0.7)} 0 ${f1(-Hh)} Z`, c, st) + p(`M-0.6 ${f1(-Hh * 0.9)} C-3 ${f1(-Hh * 0.6)} -5 ${f1(-Hh * 0.4)} -1.4 0 Z`, A);
        minute = p(`M0 ${f1(-M)} C3 ${f1(-M * 0.72)} 6.4 ${f1(-M * 0.4)} 2.2 0 V14 H-2.2 V0 C-6.4 ${f1(-M * 0.4)} -3 ${f1(-M * 0.72)} 0 ${f1(-M)} Z`, c, st) + p(`M-0.5 ${f1(-M * 0.92)} C-2.4 ${f1(-M * 0.6)} -4 ${f1(-M * 0.36)} -1.2 0 Z`, A);
        break;
      case 'cathedral': {
        const cat = (L, w) => p(`M0 ${f1(-L)} Q${w} ${f1(-L * 0.78)} ${f1(w * 0.84)} ${f1(-L * 0.52)} Q${f1(w * 0.5)} ${f1(-L * 0.4)} 2.6 ${f1(-L * 0.36)} L3.4 12 H-3.4 L-2.6 ${f1(-L * 0.36)} Q${f1(-w * 0.5)} ${f1(-L * 0.4)} ${f1(-w * 0.84)} ${f1(-L * 0.52)} Q${-w} ${f1(-L * 0.78)} 0 ${f1(-L)} Z`, c, st) +
          p(`M0 ${f1(-L * 0.88)} Q${f1(w * 0.6)} ${f1(-L * 0.74)} ${f1(w * 0.5)} ${f1(-L * 0.56)} L0 ${f1(-L * 0.48)} L${f1(-w * 0.5)} ${f1(-L * 0.56)} Q${f1(-w * 0.6)} ${f1(-L * 0.74)} 0 ${f1(-L * 0.88)} Z`, lume) + p(`M0 ${f1(-L * 0.9)} V${f1(-L * 0.46)} M${f1(-w * 0.55)} ${f1(-L * 0.66)} H${f1(w * 0.55)}`, 'none', `stroke="${c}" stroke-width="1.8"`);
        hour = cat(Hh + 2, 13); minute = cat(M, 10);
        break;
      }
      case 'breguet': {
        const br = (L, r, w) => p(`M${-w} 13 L${f1(-w * 0.7)} ${f1(-L * 0.6)} H${f1(w * 0.7)} L${w} 13 Z`, c, st) + `<circle cx="0" cy="${f1(-L * 0.6 - r)}" r="${r}" fill="none" stroke="${ol}" stroke-width="5"/><circle cx="0" cy="${f1(-L * 0.6 - r)}" r="${r}" fill="none" stroke="${c}" stroke-width="3"/>` + p(`M-2.4 ${f1(-L * 0.6 - 2 * r)} L0 ${f1(-L)} L2.4 ${f1(-L * 0.6 - 2 * r)} Z`, c, st);
        hour = br(Hh, 6.6, 2.8); minute = br(M, 5, 2.4);
        break;
      }
      case 'arrow': case 'arrowslim': {
        const s = S.hands === 'arrowslim', w = s ? 9 : 13;
        hour = blade([[0, -Hh - 4], [w, -Hh + 20], [3.8, -Hh + 20], [3.8, 12]]) + core([[0, -Hh + 4], [w - 4.6, -Hh + 16.8]]);
        minute = blade([[0, -M], [6, -M + (s ? 24 : 18)], [s ? 2.8 : 4.4, 14]]) + core([[0, -M + 8], [3.4, -M + (s ? 24 : 20)], [s ? 1.4 : 2.4, -M * 0.3]]);
        break;
      }
      case 'syringe':
        hour = p(`M-1.3 ${f1(-Hh - 5)} H1.3 L1.6 ${f1(-Hh + 8)} L6 ${f1(-Hh + 15)} L5 -10 L3.4 -6 V12 H-3.4 V-6 L-5 -10 L-6 ${f1(-Hh + 15)} L-1.6 ${f1(-Hh + 8)} Z`, c, st) + core([[0, -Hh + 12], [3.6, -Hh + 17], [2.9, -13]]);
        minute = p(`M-1.2 ${f1(-M)} H1.2 L1.5 ${f1(-M + 16)} L5 ${f1(-M + 23)} L4 -10 L3 -6 V14 H-3 V-6 L-4 -10 L-5 ${f1(-M + 23)} L-1.5 ${f1(-M + 16)} Z`, c, st) + core([[0, -M + 20], [2.9, -M + 25], [2.2, -13]]);
        break;
      case 'needle':
        hour = blade([[0.9, -Hh], [2.6, 12]]); minute = blade([[0.8, -M], [2.2, 14]]);
        break;
      case 'rounded': case 'kid': {
        const k = S.hands === 'kid', r = (L, w, f) => `<rect x="${-w / 2}" y="${f1(-L)}" width="${w}" height="${f1(L + 12)}" rx="${w / 2}" fill="${f}" stroke="${ol}" stroke-width="1.4"/><rect x="${f1(-w * 0.24)}" y="${f1(-L + 4)}" width="${f1(w * 0.2)}" height="${f1(L - 14)}" rx="1" fill="#FFF" opacity="0.5"/>`;
        hour = r(Hh, 11, k ? '#2C7BE5' : c); minute = r(M, 8, k ? '#E5484D' : c);
        if (k) { hour += `<path d="M-9 ${f1(-Hh + 9)} L0 ${f1(-Hh - 6)} L9 ${f1(-Hh + 9)} Z" fill="#2C7BE5" stroke="${ol}" stroke-width="1.4" stroke-linejoin="round"/>`; minute += `<path d="M-7.5 ${f1(-M + 9)} L0 ${f1(-M - 5)} L7.5 ${f1(-M + 9)} Z" fill="#E5484D" stroke="${ol}" stroke-width="1.4" stroke-linejoin="round"/>`; }
        break;
      }
      case 'pencil':
        hour = blade([[0, -Hh], [3.9, -Hh + 7], [3.9, 12]]) + (onDark ? core([[0, -Hh + 5], [1.9, -Hh + 9], [1.9, -8]]) : ''); minute = blade([[0, -M], [3.1, -M + 7], [3.1, 14]]) + (onDark ? core([[0, -M + 5], [1.5, -M + 9], [1.5, -8]]) : '');
        break;
      default: { // baton
        const w = F.oversize ? 6.4 : 5;
        hour = blade([[w, -Hh], [w, 12]]) + (S.tier < 3 || onDark ? core([[w * 0.48, -Hh + 3.5], [w * 0.48, -9]]) : ''); minute = blade([[w * 0.8, -M], [w * 0.8, 14]]) + (S.tier < 3 || onDark ? core([[w * 0.36, -M + 3.5], [w * 0.36, -9]]) : '');
      }
    }
    if (S.minute) { // turuncu yelkovan (Pro Dalgıç)
      c = S.minute;
      minute = p(`M0 ${f1(-M)} L6.4 ${f1(-M + 18)} L3.8 14 H-3.8 L-6.4 ${f1(-M + 18)} Z`, c, st) + core([[0, -M + 9], [3.3, -M + 20], [1.8, -M * 0.24]]);
    }
    const gmt = F.gmt ? `<rect x="-1.6" y="${f1(-M + 12)}" width="3.2" height="${f1(M - 12)}" fill="${RED}"/><path d="M-9.5 ${f1(-M + 15)} H9.5 L0 ${f1(-M - 3)} Z" fill="${RED}" stroke="#6E1610" stroke-width="1.3" stroke-linejoin="round"/><path d="M-4.6 ${f1(-M + 12.2)} H4.6 L0 ${f1(-M + 3.6)} Z" fill="${LUME}"/>` : '';
    const sc = S.sec || (F.bluesec ? '#2B5BD7' : F.redsec || F.redaccents ? '#DA3A2C' : S.gold && S.tier >= 1 ? (onDark ? '#E3C069' : tone(S.c, -0.25)) : F.chrono ? (onDark ? '#EDEFF0' : F.panda ? '#25282E' : RED) : S.idx === 'field' || S.idx === 'pilot' || S.tier < 2 ? '#DA3A2C' : onDark ? '#EDEFF0' : '#33383F');
    let second = '';
    if (!F.smallsec && !F.mrdaddy && !F.tourbillon && !F.roulette && !F.doubletourbillon && !F.roman) {
      const lolly = F.diver || S.idx === 'dots';
      second = `<path d="M-1.2 26 L-0.8 ${f1(-M - 3)} H0.8 L1.2 26 Z" fill="${sc}"/><path d="M-1 4 L-2.6 27 Q0 29.5 2.6 27 L1 4 Z" fill="${sc}"/>` + (lolly ? `<circle cx="0" cy="${f1(-M * 0.7)}" r="5" fill="${lume}" stroke="${sc}" stroke-width="2"/>` : '') + `<circle r="5" fill="${sc}"/>`;
    }
    return { hour, minute, gmt, second, cap: c };
  }
  function pointer(S) {
    // Tarihi gösteren uzun ibre
    const dr = S.dr;
    return S.F.pointerdate ? `<g transform="translate(${CX} ${CY}) rotate(${f1(16 * 360 / 31)})"><path d="M-1.3 0 L-0.9 ${f1(-dr + 23)} H0.9 L1.3 0 Z" fill="${RED}"/><path d="M-6.5 ${f1(-dr + 18)} A7.4 7.4 0 0 0 6.5 ${f1(-dr + 18)}" stroke="${RED}" stroke-width="3" fill="none" stroke-linecap="round"/></g>` : '';
  }
  function hands(S, o) {
    const h = handParts(S, o), g = (a, body, dy) => body ? `<g filter="url(#drop${dy})"><g transform="translate(${CX} ${CY}) rotate(${a})">${body}</g></g>` : '';
    const cap = tone(S.gold ? S.c : '#C6CDD5', 0);
    return (o && o.part ? '' : pointer(S)) + g(305, h.hour, 1) + g(60, h.minute, 2) + g(128, h.gmt, 2) + g(212, h.second, 2) +
      `<circle cx="${CX}" cy="${CY}" r="6.4" fill="${tone(cap, -0.75)}"/><circle cx="${CX}" cy="${CY}" r="5.3" fill="${cap}"/><path d="M${CX - 3.6} ${CY - 1.4} A4 4 0 0 1 ${CX + 1.4} ${CY - 3.6}" stroke="#FFF" stroke-width="1.6" fill="none" stroke-linecap="round" opacity="0.9"/>`;
  }

  /** Camın parıltısı: sol üstten inen yumuşak bant ve kenarda ince ay. */
  function glass(S) {
    const r = Math.max(S.dr, 60), dome = S.F.dome, far = ['tank', 'hyper', 'reverso'].includes(S.shape) ? 120 : S.shape === 'square' ? r * 1.35 : r;
    return `<g clip-path="url(#dialClip)"><path d="M${f1(CX - far)} ${f1(CY - far)} H${f1(CX + far * 0.3)} L${f1(CX - far)} ${f1(CY + far * 0.62)} Z" fill="url(#glare)" opacity="${dome ? 0.95 : 0.7}"/>` +
      (S.shape === 'round' || S.shape === 'pebble' || dome ? `<path d="${sector(r - 3, r - (dome ? 12 : 8), 288, 342)}" fill="#FFF" opacity="${dome ? 0.34 : 0.22}"/><path d="${sector(r - 3, r - 6.5, 112, 150)}" fill="#FFF" opacity="0.16"/>` : '') + '</g>';
  }
  const FILTERS = '<filter id="drop1" x="-30%" y="-30%" width="170%" height="170%"><feDropShadow dx="1.6" dy="2.4" stdDeviation="1.1" flood-color="#000" flood-opacity="0.4"/></filter><filter id="drop2" x="-30%" y="-30%" width="170%" height="170%"><feDropShadow dx="2.4" dy="3.6" stdDeviation="1.5" flood-color="#000" flood-opacity="0.36"/></filter><filter id="lift" x="-10%" y="-10%" width="120%" height="120%"><feDropShadow dx="0.9" dy="1.5" stdDeviation="0.7" flood-color="#000" flood-opacity="0.42"/></filter>';

  Art.dial = { dialPath, dialBase, rimShade, track, indices, texts, complications, handParts, hands, pointer, glass, dateAt3, dateBox, FILTERS,
    begin(mode, info) { const p = [MODE, INFO]; MODE = mode; INFO = info; return p; }, end(p) { [MODE, INFO] = p; } };
})(typeof window !== 'undefined' ? window : globalThis);
