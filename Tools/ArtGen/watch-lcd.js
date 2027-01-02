// Dijital saatler (400 x 560, ortası 200,280): reçine ya da metal gövde, renkli plaka, yedi parçalı sıvı kristal ekran.
// watch-head.js'ten sonra, watch-art.js'ten önce yüklenir. 3D için ölçüler INFO'ya yazılır ('face' kipinde saat rakamı ve marka
// yazısı çizilmez; oyun onları canlı yazar). Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art, H = Art.head, { tone, mix, f1, pathOf, rectP } = H, { SANS, DIN } = H.F;
  const INK = '#18231B';

  /** Yedi parçalı rakamlar: (x, y) sol üst köşe, h yükseklik; sağa hafif yatık. ghost: sönük parçalar. */
  const SEG = { 0: 'abcdef', 1: 'bc', 2: 'abged', 3: 'abgcd', 4: 'fgbc', 5: 'afgcd', 6: 'afgedc', 7: 'abc', 8: 'abcdefg', 9: 'abcdfg' };
  function digits(txt, x, y, h, col, gap) {
    const w = h * 0.54, t = h * 0.15, g = t * 0.14, adv = w + (gap || h * 0.15);
    const seg = {
      a: [[g, 0], [w - g, 0], [w - t - g, t], [t + g, t]], d: [[t + g, h - t], [w - t - g, h - t], [w - g, h], [g, h]],
      f: [[0, g], [t, t + g], [t, h / 2 - t / 2 - g], [0, h / 2 - g]], b: [[w, g], [w, h / 2 - g], [w - t, h / 2 - t / 2 - g], [w - t, t + g]],
      e: [[0, h / 2 + g], [t, h / 2 + t / 2 + g], [t, h - t - g], [0, h - g]], c: [[w, h / 2 + g], [w, h - g], [w - t, h - t - g], [w - t, h / 2 + t / 2 + g]],
      g: [[t * 0.55, h / 2], [t + g, h / 2 - t / 2], [w - t - g, h / 2 - t / 2], [w - t * 0.55, h / 2], [w - t - g, h / 2 + t / 2], [t + g, h / 2 + t / 2]],
    };
    let on = '', off = '', cx = 0;
    for (const ch of txt) {
      if (ch === ':') { on += [0.3, 0.7].map(k => `<rect x="${f1(cx)}" y="${f1(h * k - t / 2)}" width="${f1(t)}" height="${f1(t)}"/>`).join(''); cx += t + (gap || h * 0.15); continue; }
      for (const k in seg) { const p = `<path d="${pathOf(seg[k].map(q => [q[0] + cx, q[1]]))}"/>`; if (SEG[ch].includes(k)) on += p; else off += p; }
      cx += adv;
    }
    return `<g transform="translate(${f1(x + h * 0.06)} ${f1(y)}) skewX(-5)"><g fill="${col}" opacity="0.07">${off}</g><g fill="#000" opacity="0.14" transform="translate(1.1 1.5)">${on}</g><g fill="${col}">${on}</g></g>`;
  }
  const digitsW = (txt, h) => [...txt].reduce((a, c) => a + (c === ':' ? h * 0.3 : h * 0.69), 0) - h * 0.15;

  Art.digital = function (m, f, face, INFO) {
    const c = m.style.caseColor, strapC = m.style.strapColor, lcdC = m.style.dialColor, acc = tone(strapC, 0.15), dark = tone(c, -0.3);
    let b = '';
    const text = (x, y, s, t, col, o) => `<text x="${x}" y="${y}" ${(o && o.f) || SANS} font-size="${s}" ${o && o.b === false ? '' : 'font-weight="bold"'} letter-spacing="${(o && o.sp) || 0}" ${o && o.it ? 'font-style="italic"' : ''} fill="${col}" text-anchor="${(o && o.a) || 'middle'}">${t}</text>`;
    const brand = (x, y, size, color, sp) => { INFO.brand = { x, y, size, serif: false, italic: false, bold: true, color, text: m.brand.toLocaleUpperCase('tr-TR') }; return face ? '' : text(x, y, size, INFO.brand.text, color, { sp: sp || 1.5 }); };
    const buttons = (list, w, h, metal) => list.map(([x, y]) => {
      (INFO.blocks = INFO.blocks || []).push({ kind: 'button', x, y, w, h });
      if (face) return '';
      const q = metal || '#8E959D', s = x < 200 ? 1 : -1, ix = x < 200 ? x : x + w;
      return `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="3.5" fill="${q}" stroke="${tone(q, -0.85)}" stroke-width="1.8"/><path d="M${ix + s * 3} ${y + 4} V${y + h - 4}" stroke="${tone(q, 0.75)}" stroke-width="2"/><path d="M${ix + s * 6.5} ${y + 3} V${y + h - 3}" stroke="${tone(q, -0.5)}" stroke-width="1.6"/>`;
    }).join('');
    const strap = (x0, x1, top, bottom, kind, y0, y1) => { INFO.strap = { kind, x0, x1, y0, y1 }; if (!face) b += Art.strap2d(m, { x0, x1, top, bottom, kind }); };
    /** Kalıptan çıkma reçine gövde: yumuşak ışıklı pah, koyu dip. */
    const resin = (pts, col) => {
      const d = typeof pts === 'string' ? pts : pathOf(pts);
      return `${face ? '' : `<path d="${d}" fill="none" stroke="#050607" stroke-width="3.4" stroke-linejoin="round"/>`}<clipPath id="bodyC"><path d="${d}"/></clipPath><path d="${d}" fill="url(#resinG)"/>` +
        `<g clip-path="url(#bodyC)" fill="none" stroke-linejoin="round"><path d="${d}" stroke="#FFF" stroke-width="9" opacity="${face ? 0.07 : 0.2}" transform="translate(2.5 3)"/><path d="${d}" stroke="#000" stroke-width="11" opacity="${face ? 0.16 : 0.42}" transform="translate(-3 -3.4)"/><path d="${d}" stroke="${tone(col || c, 0.3)}" stroke-width="2.6" opacity="0.7"/></g>`;
    };
    /** Aynalı çokgen: sağ üst çeyreğin noktaları (merkeze göre, y yukarı). */
    const mir = q => { const P = []; for (const [sx, sy, r] of [[1, -1, 0], [1, 1, 1], [-1, 1, 0], [-1, -1, 1]]) P.push(...(r ? q.slice().reverse() : q).map(([x, y]) => [200 + sx * x, 280 + sy * y])); return P; };
    /** Ekran: koyu çukur, yeşile çalan cam, gün ve ay günü, saat, saniye, küçük işaretler. */
    const lcd = (x, y, w, h, o) => {
      INFO.dial = [rectP(x, y, w, h, 4)];
      let s = `<rect x="${x - 7}" y="${y - 7}" width="${w + 14}" height="${h + 14}" rx="8" fill="#08090B"/><rect x="${x - 7}" y="${y - 7}" width="${w + 14}" height="${h + 14}" rx="8" fill="none" stroke="#FFF" stroke-width="1.2" opacity="0.16"/>` +
        `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="4" fill="url(#lcdG)"/>`;
      const H1 = o.h, tw = digitsW('10:10', H1), sec = H1 * 0.62, sw = o.sec ? digitsW('36', sec) + H1 * 0.2 : 0, x0 = x + (w - tw - sw) / 2, ty = o.y;
      // Oyunun canlı yazısı saniyesiz: ekranın ortasına, biraz daha iri
      INFO.lcd = { x: x + w / 2, y: ty + H1 + 1, size: Math.round(H1 * 1.4), color: INK, bold: true };
      if (!face) s += digits('10:10', x0, ty, H1, INK);
      if (o.sec && !face) s += digits('36', x0 + tw + H1 * 0.2, ty + H1 - sec, sec, INK);
      const ds = o.ds || 13, dy = o.dy || y + ds + 5;
      s += text(x + 9, dy, ds, 'PZT', INK, { a: 'start', sp: 1, f: DIN }) + digits('17', x + w - 10 - digitsW('17', ds * 0.9), dy - ds * 0.84, ds * 0.9, INK);
      if (o.icons) s += `<path d="M${x + w / 2 - 12} ${dy - ds * 0.55} a5 5 0 0 1 10 0 l1.6 3.6 h-13.2 Z M${x + w / 2 - 8.6} ${dy - ds * 0.55 + 4.6} h3.2 v1.8 h-3.2 Z" fill="${INK}" opacity="0.85"/><path d="M${x + w / 2 + 6} ${dy - ds * 0.72} v7 M${x + w / 2 + 9.5} ${dy - ds * 0.58} v4.4 M${x + w / 2 + 13} ${dy - ds * 0.72} v7" stroke="${INK}" stroke-width="1.7" opacity="0.85"/>`;
      if (o.line) s += `<path d="M${x + 6} ${dy + 5} H${x + w - 6}" stroke="${INK}" stroke-width="1" opacity="0.5"/>`;
      if (!face) s += `<path d="M${x} ${y + 4} V${y + h} M${x + 1} ${y + 2} H${x + w}" stroke="#000" stroke-width="5" opacity="0.2"/>`;
      return s;
    };
    /** Ekranın ve plakanın üstünden geçen cam parıltısı. */
    const shine = (x, y, w, h, r) => face ? '' : `<clipPath id="shC"><rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}"/></clipPath><path clip-path="url(#shC)" d="M${x} ${y} H${f1(x + w * 0.62)} L${x} ${f1(y + h * 0.66)} Z" fill="url(#glare)" opacity="0.55"/>`;
    const plate = (d, fill) => `<path d="${d}" fill="#060709"/><path d="${d}" fill="${fill}" transform="translate(200 280) scale(0.985) translate(-200 -280)"/>`;

    if (f.vintage) {
      // Metal kasa: kademeli köşeler, tuğla desenli plaka, altın çizgiler
      const P = mir([[90, 122], [112, 112], [124, 88]]), d = pathOf(P), S = { c, finish: 'metal' };
      strap(140, 260, 176, 384, 'bracelet', 0, 132);
      INFO.case = [d];
      INFO.bezel = [pathOf(mir([[92, 100], [104, 88]]))]; INFO.bezelH = 0.012;
      b += buttons([[65, 214], [65, 320], [321, 214], [321, 320]], 14, 26, c);
      b += H.bodyShape(S, d) + `<path d="${pathOf(mir([[97, 106], [110, 94]]))}" fill="${tone(c, -0.66)}"/><path d="${pathOf(mir([[96, 104], [108, 92]]))}" fill="url(#edge)"/>`;
      b += plate(pathOf(mir([[91, 99], [103, 87]])), '#15171B');
      for (let r = 0; r < 3; r++) for (const [y0, s] of [[186, 1], [374, -1]]) for (let i = 0; i < 12; i++) b += `<rect x="${f1(104 + i * 16.3 - (r % 2) * 8)}" y="${y0 + s * r * 5.6 - 2}" width="14.6" height="4" fill="#FFF" opacity="0.035"/>`;
      b += brand(200, 203, 15, tone(c, 0.35), 3);
      b += text(112, 221, 7.6, 'IŞIKLI', '#D9DDE2', { a: 'start', sp: 0.8 }) + text(288, 221, 7.6, 'ALARM · KRONO', '#D9DDE2', { a: 'end', sp: 0.8 });
      b += `<path d="M106 226.5 H294 M106 345 H294" stroke="${tone(c, 0.2)}" stroke-width="1.6"/>`;
      b += lcd(122, 240, 156, 92, { h: 36, y: 281, sec: true, icons: true, line: true });
      b += text(200, 361, 8.4, 'SUYA DAYANIKLI', '#D9DDE2', { sp: 2.4 });
      return b + shine(98, 182, 204, 196, 6);
    }
    if (f.f91 || f.calc) {
      // Sekizgen reçine kasa; renkli yazılı koyu plaka
      const k = f.calc, P = mir(k ? [[60, 160], [72, 146], [96, 140], [116, 112]] : [[60, 158], [70, 142], [90, 132], [108, 104]]);
      strap(142, 258, 172, 388, 'rubber', 0, 112);
      INFO.case = [pathOf(P)];
      const inner = mir(k ? [[92, 126], [104, 112]] : [[80, 120], [94, 100]]);
      INFO.bezel = [pathOf(inner)]; INFO.bezelH = 0.012;
      b += k ? buttons([[72, 184], [72, 340], [315, 184], [315, 340]], 13, 28) : buttons([[80, 200], [80, 334], [307, 200]], 13, 28);
      b += resin(P) + plate(pathOf(inner), '#24282E');
      if (k) {
        b += brand(133, 176, 15, '#F4F6F8', 1.4) + text(290, 175, 8.4, 'VERİ BANKASI', '#F08A3C', { a: 'end', sp: 0.5 });
        b += lcd(116, 194, 168, 62, { h: 33, y: 218, sec: true, ds: 11, dy: 209, icons: true });
        b += text(200, 277, 7.6, 'HESAP MAKİNESİ · ALARM', '#AEB6C0', { sp: 1.6 });
        const keys = ['7', '8', '9', '÷', '4', '5', '6', '×', '1', '2', '3', '−', '0', '.', '=', '+'];
        for (let i = 0; i < 16; i++) {
          const q = i % 4, x = 109 + q * 47, y = 284 + Math.floor(i / 4) * 28, op = q === 3, kc = op ? '#E07A2E' : '#C9CFD6';
          b += `<rect x="${x}" y="${y + 2}" width="41" height="22" rx="6" fill="#0A0B0D"/><rect x="${x + 0.8}" y="${y}" width="39.4" height="21" rx="5.5" fill="${kc}"/><rect x="${x + 0.8}" y="${y + 15}" width="39.4" height="6" rx="3" fill="#000" opacity="0.16"/><rect x="${x + 4}" y="${y + 1.8}" width="33" height="6" rx="3" fill="#FFF" opacity="0.4"/>` +
            text(x + 20.5, y + 16, 14.5, keys[i], op ? '#FFF7EE' : '#23272D', { f: DIN });
        }
        return b + shine(98, 156, 204, 110, 8);
      }
      b += `<path d="${pathOf(mir([[74, 113], [87, 95]]))}" fill="none" stroke="#3F7FD0" stroke-width="2"/>`;
      b += brand(150, 194, 18, '#F7F9FB', 1.6) + text(268, 187, 7.6, 'ALARM', '#E9B93F', { a: 'end', sp: 0.6 }) + text(268, 198, 7.6, 'KRONOGRAF', '#7DB4EC', { a: 'end', sp: 0.6 });
      b += text(124, 212, 7.4, 'IŞIK', '#C9CED6', { a: 'start', sp: 0.8 });
      b += lcd(127, 226, 146, 90, { h: 34, y: 268, sec: true, icons: true });
      b += `<rect x="120" y="333" width="160" height="5" rx="2.5" fill="#3F7FD0"/>` + text(200, 354, 8, 'SUYA DAYANIKLI', '#C9CED6', { sp: 1.8 });
      b += text(126, 376, 7.4, 'MOD', '#C9CED6', { a: 'start', sp: 0.8 }) + text(272, 377, 13, 'F-91', '#E9B93F', { a: 'end', f: DIN });
      return b + shine(108, 162, 184, 236, 10);
    }
    if (f.band) {
      // Akıllı bileklik: hap biçimli gövde, kenardan kenara ekran (saat, nabız, adım halkası)
      strap(158, 242, 190, 370, 'rubber', 0, 110);
      INFO.case = [rectP(144, 150, 112, 260, 56)];
      INFO.bezel = [rectP(153, 166, 94, 228, 47)]; INFO.bezelH = 0.006;
      INFO.dial = INFO.bezel;
      b += resin(INFO.case[0]) + `<rect x="151" y="164" width="98" height="232" rx="49" fill="#2E3238"/><rect x="153" y="166" width="94" height="228" rx="47" fill="#050608"/>`;
      b += text(200, 205, 11.5, 'PZT 17', '#9FA9B5', { sp: 1 });
      INFO.lcd = { x: 200, y: 242, size: 31, color: '#F5F9FF', bold: true };
      if (!face) b += text(200, 242, 31, '10:10', '#F5F9FF', { f: DIN, sp: 0.4 });
      // Adım halkası ve nabız çizgisi
      b += `<circle cx="200" cy="287" r="27" fill="none" stroke="#12312F" stroke-width="7"/><path d="M200 260 A27 27 0 1 1 176.6 300.5" fill="none" stroke="#35D0C0" stroke-width="7" stroke-linecap="round"/>`;
      b += text(200, 289, 12, '8.432', '#F5F9FF', { f: DIN }) + text(200, 299.5, 8, 'adım', '#9FA9B5');
      b += `<path d="M182 341 q-7 -8 0 -12.5 q4.6 -3 7 2.2 q2.4 -5.2 7 -2.2 q7 4.5 0 12.5 l-7 6.6 Z" fill="#F04B55"/>` + text(213, 343, 17, '72', '#F5F9FF', { f: DIN });
      b += `<path d="M168 362 H185 L189 353 L195 371 L200 358 L203 362 H232" stroke="#F04B55" stroke-width="2.2" fill="none" stroke-linejoin="round" stroke-linecap="round"/><circle cx="200" cy="384" r="3.6" fill="none" stroke="#5B636E" stroke-width="1.4"/>`;
      return b + shine(153, 166, 94, 228, 47);
    }
    if (f.gshock) {
      // Darbeye dayanıklı: iri tamponlar, girintili yanlar, kabartma yazılar
      const P = mir([[66, 160], [76, 150], [108, 144], [134, 128], [143, 104], [143, 52], [134, 42], [134, 0]]);
      strap(138, 262, 172, 388, 'rubber', 10, 120);
      INFO.case = [pathOf(P)];
      const face8 = mir([[88, 100], [112, 80]]);
      INFO.bezel = [pathOf(mir([[104, 122], [126, 102]]))]; INFO.bezelH = 0.045;
      b += buttons([[50, 244], [50, 288], [334, 244], [334, 288]], 16, 28, '#A7AEB6');
      b += resin(P);
      b += `<path d="${INFO.bezel[0]}" fill="#0A0B0D"/><path d="${pathOf(mir([[103, 120], [124, 100]]))}" fill="url(#resinG)"/><path d="${pathOf(mir([[103, 120], [124, 100]]))}" fill="none" stroke="${tone(c, 0.35)}" stroke-width="1.8" opacity="0.8"/>`;
      for (const q of [-1, 1]) for (const s of [-1, 1]) b += `<path d="M${200 + s * 30} ${280 + q * 156} h${s * 26} l${s * 6} ${-q * 9} h${-s * 32} Z" fill="#0A0B0D" opacity="0.75"/>`;
      b += text(200, 177.5, 12, 'KORUMA', '#E9ECEF', { sp: 5, f: DIN }) + text(200, 393, 15, 'G-DARBE', acc, { sp: 3, f: DIN });
      b += plate(pathOf(face8), '#17191D') + `<path d="${pathOf(mir([[83, 95], [107, 75]]))}" fill="none" stroke="${acc}" stroke-width="2.4"/>`;
      b += brand(200, 206, 14, '#F4F6F8', 2.6) + text(119, 217, 7, 'ŞOK', acc, { a: 'start', sp: 0.6 }) + text(281, 217, 7, 'DİRENÇ', acc, { a: 'end', sp: 0.6 });
      b += lcd(119, 228, 162, 104, { h: 38, y: 278, sec: true, icons: true, ds: 15, line: true });
      b += text(200, 353, 8, 'SU GEÇİRMEZ · 200 M', '#D9DDE2', { sp: 1.4 });
      for (const [x, y] of [[84, 178], [316, 178], [84, 382], [316, 382]]) b += H.screw(x, y, 6, '#8E959D', x + y);
      return b + shine(92, 184, 216, 192, 14);
    }
    // Klasik spor dijital (markasız)
    const P = `M140 122 H260 Q270 124 276 136 Q312 150 318 192 V368 Q312 410 276 424 Q270 436 260 438 H140 Q130 436 124 424 Q88 410 82 368 V192 Q88 150 124 136 Q130 124 140 122 Z`;
    strap(142, 258, 172, 388, 'rubber', 0, 112);
    INFO.case = [P];
    INFO.bezel = [rectP(104, 168, 192, 224, 34)]; INFO.bezelH = 0.03;
    b += buttons([[72, 200], [72, 332], [315, 200], [315, 332]], 13, 30);
    b += resin(P) + `<rect x="103" y="167" width="194" height="226" rx="35" fill="#08090B"/><rect x="105" y="169" width="190" height="222" rx="33" fill="url(#ringG)"/><rect x="111" y="175" width="178" height="210" rx="28" fill="#0B0C0E"/><rect x="113" y="177" width="174" height="206" rx="26" fill="#1D2126"/>`;
    b += text(200, 199, 9, 'KRONO · ALARM · IŞIK', '#AEB6C0', { sp: 1 }) + `<path d="M124 206 H276" stroke="#F0812E" stroke-width="2"/>`;
    b += lcd(123, 222, 154, 104, { h: 36, y: 273, sec: true, icons: true, ds: 15, line: true });
    b += m.brand ? brand(200, 352, 15, '#E9ECEF', 2) : text(200, 352, 14, 'DİJİTAL', '#E9ECEF', { sp: 3, f: DIN });
    b += text(200, 368, 8, '50 M', '#F0812E', { sp: 1.4 });
    return b + shine(113, 177, 174, 206, 26);
  };

  /** Dijital saatin geçişleri. */
  Art.digitalDefs = function (m, face) {
    const c = m.style.caseColor, l = m.style.dialColor, g = (id, x2, y2, s) => `<linearGradient id="${id}" x1="0" y1="0" x2="${x2}" y2="${y2}">${s.map(([o, v]) => `<stop offset="${o}" stop-color="${v}"/>`).join('')}</linearGradient>`, k = face ? 0.35 : 1;
    return H.defsOf({ c, dial: l, finish: 'metal', metal: '#C6CDD5', dark: false }) + g('resinG', 1, 1, [[0, mix(c, '#FFFFFF', 0.2 * k)], [0.45, c], [1, mix(c, '#000000', 0.42 * k)]]) +
      g('lcdG', 0.3, 1, [[0, mix(l, '#000000', 0.06)], [0.35, mix(l, '#FFFFFF', 0.14)], [1, mix(l, '#000000', 0.08)]]) + g('ringG', 1, 1, [[0, '#E8ECF0'], [0.35, '#8E959D'], [0.65, '#5A6068'], [1, '#B9C0C8']]);
  };
})(typeof window !== 'undefined' ? window : globalThis);
