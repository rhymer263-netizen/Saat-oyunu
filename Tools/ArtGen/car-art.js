// Sarı Site "Vasıta" ilanlarındaki arabalar (Core/Cars.cs): gerçekçi yandan görünüş, 960 x 400, önü sağa bakar.
// Her araba gerçek ölçülerine yakın (uzunluk, aks mesafesi, yükseklik, jant çapı) santimetre cinsinden çizilir ve
// tuvale sığacak kadar büyütülür. Boya gökyüzünü (üstte açık, omuz çizgisinde keskin parlama, altta koyu) yansıtır;
// camlarda yansıma, jantlarda dudak / fren diski / kaliper, yerde yumuşak gölge vardır.
// Markalar parodi; çizimler bu proje için elle tasarlandı. art.js'ten sonra yüklenir.
(function (global) {
  'use strict';
  const Art = global.Art;
  const W = 960, H = 400, LEN = 880, X0 = 40, GY = 386;
  const shade = Art.shade;
  const f = n => String(Math.round(n * 100) / 100);
  const pt = (cx, cy, r, a) => [cx + r * Math.cos(a * Math.PI / 180), cy + r * Math.sin(a * Math.PI / 180)];
  const P = p => f(p[0]) + ' ' + f(p[1]);

  function stopsOf(list) {
    return list.map(s => `<stop offset="${Math.max(0, Math.min(1, s[0])).toFixed(4)}" stop-color="${s[1]}"` +
      (s[2] !== undefined ? ` stop-opacity="${s[2]}"` : '') + '/>').join('');
  }
  /** Doğrusal geçiş; o.user verilirse kullanıcı koordinatlarında (cm). */
  function lin(id, list, o) {
    o = o || {};
    const a = o.user
      ? `gradientUnits="userSpaceOnUse" x1="${f(o.x1 || 0)}" y1="${f(o.y1 || 0)}" x2="${f(o.x2 || 0)}" y2="${f(o.y2 || 0)}"`
      : `x1="${o.x1 || 0}" y1="${o.y1 || 0}" x2="${o.x2 === undefined ? 0 : o.x2}" y2="${o.y2 === undefined ? 1 : o.y2}"`;
    return `<linearGradient id="${id}" ${a}>${stopsOf(list)}</linearGradient>`;
  }
  function rad(id, list, o) {
    o = o || {};
    return `<radialGradient id="${id}" cx="${o.cx || 0.5}" cy="${o.cy || 0.5}" r="${o.r || 0.5}"` +
      (o.fx !== undefined ? ` fx="${o.fx}" fy="${o.fy}"` : '') + `>${stopsOf(list)}</radialGradient>`;
  }
  const circle = (cx, cy, r, fill, extra) => `<circle cx="${f(cx)}" cy="${f(cy)}" r="${f(r)}" fill="${fill}"${extra || ''}/>`;
  const path = (d, fill, extra) => `<path d="${d}" fill="${fill}"${extra || ''}/>`;
  const stroke = (d, color, w, extra) => `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}"${extra || ''}/>`;
  function rrect(x, y, w, h, r) {
    return `M${f(x + r)} ${f(y)} L${f(x + w - r)} ${f(y)} Q${f(x + w)} ${f(y)} ${f(x + w)} ${f(y + r)} L${f(x + w)} ${f(y + h - r)} ` +
      `Q${f(x + w)} ${f(y + h)} ${f(x + w - r)} ${f(y + h)} L${f(x + r)} ${f(y + h)} Q${f(x)} ${f(y + h)} ${f(x)} ${f(y + h - r)} ` +
      `L${f(x)} ${f(y + r)} Q${f(x)} ${f(y)} ${f(x + r)} ${f(y)} Z`;
  }
  /** Halka dilimi (açılar derece; 0 = ön/sağ, 90 = aşağı, 270 = yukarı). */
  function sector(cx, cy, r0, r1, a0, a1) {
    const large = a1 - a0 > 180 ? 1 : 0;
    return `M${P(pt(cx, cy, r1, a0))} A${f(r1)} ${f(r1)} 0 ${large} 1 ${P(pt(cx, cy, r1, a1))} ` +
      `L${P(pt(cx, cy, r0, a1))} A${f(r0)} ${f(r0)} 0 ${large} 0 ${P(pt(cx, cy, r0, a0))} Z`;
  }
  function arc(cx, cy, r, a0, a1) {
    const large = a1 - a0 > 180 ? 1 : 0;
    return `M${P(pt(cx, cy, r, a0))} A${f(r)} ${f(r)} 0 ${large} 1 ${P(pt(cx, cy, r, a1))}`;
  }
  /** İki nokta arasında uçları farklı genişlikte çubuk (jant kolu). */
  function bar(p0, p1, w0, w1) {
    const dx = p1[0] - p0[0], dy = p1[1] - p0[1], l = Math.hypot(dx, dy) || 1;
    const nx = -dy / l, ny = dx / l;
    return [[p0[0] + nx * w0 / 2, p0[1] + ny * w0 / 2], [p1[0] + nx * w1 / 2, p1[1] + ny * w1 / 2],
      [p1[0] - nx * w1 / 2, p1[1] - ny * w1 / 2], [p0[0] - nx * w0 / 2, p0[1] - ny * w0 / 2]].map(P).join(' ');
  }

  // ------------------------------------------------------------------
  //  Ortak parçalar (cm koordinatı: x arka tampondan öne, y yerden yukarı eksi)

  /** Kapı aralığı: koyu çizgi ve yanında ince ışık. */
  const seam = d => stroke(d, '#000', 0.5, ' stroke-opacity="0.55" stroke-linecap="round"') +
    stroke(d, '#fff', 0.3, ' stroke-opacity="0.16" transform="translate(0.5 0.2)" stroke-linecap="round"');
  /** Parlama çizgisi (boya kıvrımındaki ışık). */
  const gleam = (d, w, op) => stroke(d, '#fff', w || 0.7, ` stroke-opacity="${op || 0.7}" stroke-linecap="round" filter="url(#b1)"`);
  const softGleam = (d, w, op) => stroke(d, '#fff', w || 4, ` stroke-opacity="${op || 0.16}" stroke-linecap="round" filter="url(#b2)"`);
  const chromeLine = (d, w) => stroke(d, 'url(#chrome)', w || 1.2, ' stroke-linecap="round"');
  const blackPart = d => path(d, 'url(#trimBlack)', ' stroke="#000" stroke-width="0.3"');
  const chromePart = d => path(d, 'url(#chrome)', ' stroke="#555" stroke-width="0.25"');
  const head = d => path(d, 'url(#hl)', ' stroke="#3a3d42" stroke-width="0.35"');
  const tail = d => path(d, 'url(#tl)', ' stroke="#3a0606" stroke-width="0.35"');
  const amber = d => path(d, 'url(#amber)', ' stroke="#5a3200" stroke-width="0.3"');
  const drl = d => stroke(d, '#FFFFFF', 0.7, ' stroke-linecap="round"') +
    stroke(d, '#DDEBFF', 2.2, ' stroke-opacity="0.35" filter="url(#b1)" stroke-linecap="round"');
  const paintPart = d => path(d, 'url(#paint)', ' stroke="#000" stroke-opacity="0.45" stroke-width="0.3"');
  function handle(x, y, w, chrome) {
    return path(rrect(x, y + 0.6, w, 2.2, 1.1), '#000', ' opacity="0.35" filter="url(#b1)"') +
      path(rrect(x, y, w, 2, 1), chrome ? 'url(#chrome)' : 'url(#paint)', ' stroke="#000" stroke-opacity="0.5" stroke-width="0.25"');
  }

  function tire(spec, w) {
    const cx = w.x, cy = -w.r, r = w.r, rr = w.rr;
    let s = '';
    s += circle(cx, cy, r, 'url(#tire)');
    s += stroke(arc(cx, cy, r * 0.9, 195, 300), '#fff', f(r * 0.06), ' stroke-opacity="0.08" stroke-linecap="round"');
    s += circle(cx, cy, rr + 0.9, 'url(#lip)');
    s += circle(cx, cy, rr - 0.5, 'url(#barrel)');
    if (spec.drum) {
      s += circle(cx, cy, rr * 0.8, '#26272A');
      s += circle(cx, cy, rr * 0.5, '#3A3C40', ' stroke="#1a1a1c" stroke-width="0.4"');
    } else if (spec.rim !== 'cap') {
      s += circle(cx, cy, rr * 0.8, 'url(#disc)');
      for (let i = 0; i < 30; i++) {
        const p = pt(cx, cy, rr * (i % 2 ? 0.58 : 0.66), i * 12);
        s += circle(p[0], p[1], rr * 0.022, '#2a2c30', ' opacity="0.8"');
      }
      s += circle(cx, cy, rr * 0.38, '#2e3034');
      if (spec.caliper) {
        s += path(sector(cx, cy, rr * 0.47, rr * 0.86, 198, 252), spec.caliper, ` stroke="${shade(spec.caliper, -0.55)}" stroke-width="0.35"`);
        s += stroke(arc(cx, cy, rr * 0.82, 202, 248), shade(spec.caliper, 0.45), 0.5, ' stroke-opacity="0.8"');
      }
    }
    s += spokes(cx, cy, rr, spec.rim, spec.rimColor);
    s += circle(cx, cy, r + 0.6, 'url(#wellShade)');
    return s;
  }

  function spokes(cx, cy, rr, style, color) {
    const hub = rr * 0.24;
    const face = a => shade(color, -0.32 + 0.5 * (0.5 + 0.5 * Math.cos((a - 225) * Math.PI / 180)));
    let s = '';
    const spoke = (a, r0, w0, r1, w1, a1) => {
      const end = a1 === undefined ? a : a1;
      const p0 = pt(cx, cy, r0, a), p1 = pt(cx, cy, r1, end);
      const q0 = pt(cx, cy, r0, a + 3), q1 = pt(cx, cy, r1 * 0.97, end + 3);
      s += `<polygon points="${bar(q0, q1, w0, w1)}" fill="${shade(color, -0.68)}"/>`;
      s += `<polygon points="${bar(p0, p1, w0, w1)}" fill="${face(a)}" stroke="${shade(color, -0.5)}" stroke-width="0.15"/>`;
    };
    switch (style) {
      case 'cap': { // jant kapağı: düz plastik kapak, havalandırma delikleri, ortada amblem
        s += circle(cx, cy, rr + 0.2, 'url(#capG)', ` stroke="${shade(color, -0.45)}" stroke-width="0.5"`);
        s += circle(cx, cy, rr * 0.82, 'none', ` stroke="${shade(color, -0.35)}" stroke-width="0.6" stroke-opacity="0.7"`);
        for (let i = 0; i < 10; i++) {
          const a = i * 36 + 18;
          s += `<polygon points="${bar(pt(cx, cy, rr * 0.5, a), pt(cx, cy, rr * 0.76, a), rr * 0.13, rr * 0.18)}" fill="#26272A"/>`;
        }
        s += circle(cx, cy, rr * 0.36, 'url(#lip)', ` stroke="${shade(color, -0.4)}" stroke-width="0.4"`);
        s += circle(cx, cy, rr * 0.16, '#1D2A5A');
        return s;
      }
      case 'five': // beş çift kol
        for (let i = 0; i < 5; i++) { const a = -90 + i * 72; spoke(a - 7, hub, 2.2, rr - 0.6, 3.0, a - 9); spoke(a + 7, hub, 2.2, rr - 0.6, 3.0, a + 9); }
        break;
      case 'y': // Y kollu: gövde ortadan ikiye ayrılır
        for (let i = 0; i < 5; i++) {
          const a = -90 + i * 72;
          spoke(a, hub, 3.6, rr * 0.55, 3.0);
          const m = pt(cx, cy, rr * 0.52, a);
          for (const d of [-13, 13]) {
            const e = pt(cx, cy, rr - 0.6, a + d), m2 = pt(cx, cy, rr * 0.5, a + 3), e2 = pt(cx, cy, rr * 0.97, a + d + 3);
            s += `<polygon points="${bar(m2, e2, 2.2, 2.6)}" fill="${shade(color, -0.68)}"/>`;
            s += `<polygon points="${bar(m, e, 2.2, 2.6)}" fill="${face(a + d)}" stroke="${shade(color, -0.5)}" stroke-width="0.15"/>`;
          }
        }
        break;
      case 'ten': // on ince kol (beş çift), merkezden kilitli
        for (let i = 0; i < 5; i++) { const a = -90 + i * 72; spoke(a - 5, hub, 1.8, rr - 0.6, 2.6, a - 8); spoke(a + 5, hub, 1.8, rr - 0.6, 2.6, a + 8); }
        break;
      case 'multi': // on dört ince kol
        for (let i = 0; i < 14; i++) spoke(-90 + i * 360 / 14, hub, 1.3, rr - 0.6, 1.9);
        break;
      case 'tri5': // beş grup üçlü kol (ortadaki kalın, yanlar açılır), çift renk: parlatılmış yüz, siyah yanaklar
        for (let i = 0; i < 5; i++) {
          const a = -90 + i * 72;
          spoke(a - 12, hub * 1.1, 1.6, rr - 0.6, 2.4, a - 16); spoke(a + 12, hub * 1.1, 1.6, rr - 0.6, 2.4, a + 16);
          spoke(a, hub, 2.6, rr - 0.6, 3.4);
        }
        break;
      case 'twin5': // kalın beş çift kol
        for (let i = 0; i < 5; i++) { const a = -90 + i * 72; spoke(a - 8, hub, 3.0, rr - 0.6, 4.0, a - 10); spoke(a + 8, hub, 3.0, rr - 0.6, 4.0, a + 10); }
        break;
      case 'six': { // altı geniş kollu dolu gümüş yüz, kollar arasında küçük üçgen boşluklar (2000'ler başı 13" jant), dört bijon
        s += circle(cx, cy, rr - 0.2, 'url(#capG)', ` stroke="${shade(color, -0.45)}" stroke-width="0.4"`);
        s += circle(cx, cy, rr * 0.9, 'none', ` stroke="${shade(color, -0.3)}" stroke-width="0.35" stroke-opacity="0.7"`);
        for (let i = 0; i < 6; i++) {
          const a = -60 + i * 60;
          const p0 = pt(cx, cy, rr * 0.4, a), p1 = pt(cx, cy, rr * 0.84, a - 17), p2 = pt(cx, cy, rr * 0.84, a + 17);
          const win = `M${P(p0)} L${P(p1)} A${f(rr * 0.84)} ${f(rr * 0.84)} 0 0 1 ${P(p2)} Z`;
          s += path(win, '#17181B', ` stroke="${shade(color, -0.55)}" stroke-width="0.35" stroke-linejoin="round"`);
          // boşluğun içinden görünen kampana
          s += stroke(`M${P(pt(cx, cy, rr * 0.55, a - 8))} L${P(pt(cx, cy, rr * 0.78, a - 13))}`, '#3A3C40', 0.8);
          // kol kenarında ışık (sol üstten)
          const lit = Math.cos((a - 225) * Math.PI / 180) > 0;
          s += stroke(`M${P(p0)} L${P(lit ? p1 : p2)}`, '#fff', 0.35, ' stroke-opacity="0.55"');
        }
        s += circle(cx, cy, rr * 0.34, shade(color, 0.12), ` stroke="${shade(color, -0.4)}" stroke-width="0.3"`);
        for (let i = 0; i < 4; i++) { const q = pt(cx, cy, rr * 0.21, 45 + i * 90); s += circle(q[0], q[1], rr * 0.055, '#2A2C30'); }
        s += circle(cx, cy, rr * 0.09, '#1b1c20');
        return s;
      }
      case 'rr': // yedi geniş, parlak kol
        for (let i = 0; i < 7; i++) spoke(-90 + i * 360 / 7, hub, 3.0, rr - 0.6, 6.4);
        break;
    }
    s += circle(cx, cy, hub, 'url(#lip)', ` stroke="${shade(color, -0.5)}" stroke-width="0.3"`);
    if (style === 'ten') {
      s += `<polygon points="${[0, 60, 120, 180, 240, 300].map(k => P(pt(cx, cy, hub * 0.55, k))).join(' ')}" fill="#2a2c30"/>`;
    } else {
      for (let i = 0; i < 5; i++) { const p = pt(cx, cy, hub * 0.66, -90 + i * 72); s += circle(p[0], p[1], hub * 0.12, '#D8DBDF', ' stroke="#555" stroke-width="0.15"'); }
    }
    s += circle(cx, cy, hub * 0.38, '#1b1c20');
    return s;
  }

  // ------------------------------------------------------------------
  //  Araba çizici

  function draw(spec) {
    const L = spec.L, top = spec.top, k = LEN / L;
    const paint = spec.color, sh = spec.shoulder, sill = spec.sill;
    const off = y => (y - top) / (0 - top);
    const paintStops = c => [
      [0, shade(c, 0.34)], [off(sh - 9), shade(c, 0.16)], [off(sh - 1.2), shade(c, 0.42)], [off(sh), shade(c, 0.08)],
      [off(sh + 2.5), shade(c, -0.2)], [off((sh + sill) / 2), shade(c, -0.04)], [off(sill - 8), shade(c, -0.16)], [1, shade(c, -0.6)]];
    let defs = '';
    defs += lin('paint', paintStops(paint), { user: true, y1: top, y2: 0 });
    if (spec.color2) defs += lin('paint2', paintStops(spec.color2), { user: true, y1: top, y2: 0 });
    defs += lin('hshade', [[0, '#000', 0.45], [0.05, '#000', 0.1], [0.12, '#000', 0], [0.88, '#000', 0], [0.95, '#000', 0.12], [1, '#000', 0.45]],
      { user: true, x1: 0, x2: L, y1: 0, y2: 0 });
    defs += lin('glass', spec.glassStops || [[0, '#7C8A97'], [0.25, '#3A4652'], [0.6, '#151C24'], [1, '#090C10']], { user: true, y1: top, y2: sh });
    defs += lin('chrome', [[0, '#FFFFFF'], [0.42, '#C9CDD2'], [0.5, '#5E636A'], [0.62, '#9DA2A8'], [1, '#EEF0F2']]);
    defs += lin('trimBlack', [[0, '#3A3C40'], [0.45, '#101113'], [1, '#050506']]);
    defs += lin('lip', [[0, '#FFFFFF'], [0.45, '#B9BDC3'], [0.55, '#6A6F76'], [1, '#C9CDD2']], { x1: 0, y1: 0, x2: 1, y2: 1 });
    defs += rad('barrel', [[0, '#050506'], [0.75, '#16171A'], [1, '#3C3E43']]);
    defs += rad('disc', [[0, '#55585D'], [0.5, '#8C9096'], [0.85, '#6E7278'], [1, '#3F4247']]);
    defs += rad('tire', [[0, '#202023'], [0.66, '#1C1C1F'], [0.8, '#2C2C31'], [0.93, '#17171A'], [1, '#0A0A0B']]);
    defs += rad('capG', [[0, '#F4F5F6'], [0.7, '#C2C6CB'], [1, '#8C9096']], { fx: 0.35, fy: 0.3, cx: 0.5, cy: 0.5, r: 0.6 });
    defs += lin('wellShade', [[0, '#000', 0.75], [0.3, '#000', 0.3], [0.5, '#000', 0]]);
    defs += rad('well', [[0, '#000000'], [0.8, '#0B0B0C'], [1, '#1E1E21']]);
    defs += lin('hl', [[0, '#FFFFFF'], [0.4, '#DCE3EA'], [0.7, '#8E99A4'], [1, '#E8EEF4']]);
    defs += lin('tl', [[0, '#FF6A55'], [0.35, '#D8161B'], [0.75, '#7E0A0E'], [1, '#C21A1A']]);
    defs += lin('amber', [[0, '#FFD27A'], [0.5, '#F08A10'], [1, '#9A4E00']]);
    defs += lin('lightOverlay', [[0, '#fff', 0.25], [off(sh - 1), '#fff', 0.1], [off(sh + 2), '#000', 0.15], [1, '#000', 0.55]], { user: true, y1: top, y2: 0 });
    const fr = `filterUnits="userSpaceOnUse" x="-60" y="${f(top - 60)}" width="${f(L + 120)}" height="${f(-top + 90)}"`;
    defs += `<filter id="b1" ${fr}><feGaussianBlur stdDeviation="0.45"/></filter>`;
    defs += `<filter id="b2" ${fr}><feGaussianBlur stdDeviation="1.6"/></filter>`;
    defs += `<filter id="b3" ${fr}><feGaussianBlur stdDeviation="5"/></filter>`;
    defs += `<clipPath id="bc"><path d="${spec.body}"/></clipPath>`;
    (spec.glass || []).forEach((g, i) => { defs += `<clipPath id="gc${i}"><path d="${g}"/></clipPath>`; });
    if (spec.defs) defs += spec.defs;

    const gap = spec.gap || 3.5;
    let b = '';
    // yer gölgesi
    b += `<ellipse cx="${f(L / 2)}" cy="1" rx="${f(L * 0.5)}" ry="6" fill="#000" opacity="0.28" filter="url(#b3)"/>`;
    const wx0 = spec.wheels[0].x, wx1 = spec.wheels[spec.wheels.length - 1].x;
    b += path(`M${f(wx0)} 0 L${f(wx1)} 0 L${f(wx1)} ${f(sill * 0.7)} L${f(wx0)} ${f(sill * 0.7)} Z`, '#000', ' opacity="0.5" filter="url(#b2)"');
    b += `<ellipse cx="${f(L / 2)}" cy="0" rx="${f(L * 0.47)}" ry="2.5" fill="#000" opacity="0.45" filter="url(#b2)"/>`;
    for (const w of spec.wheels) b += `<ellipse cx="${f(w.x)}" cy="0.4" rx="${f(w.r * 0.85)}" ry="2.2" fill="#000" opacity="0.8" filter="url(#b1)"/>`;
    if (spec.behind) b += spec.behind;
    // gövde
    b += path(spec.body, 'url(#paint)');
    b += `<g clip-path="url(#bc)">`;
    if (spec.paint2) b += spec.paint2;
    b += path(spec.body, 'url(#hshade)');
    if (spec.lower) b += spec.lower;
    (spec.seams || []).forEach(d => { b += seam(d); });
    // teker yuvaları
    for (const w of spec.wheels) b += circle(w.x, -w.r, w.r + gap, 'url(#well)');
    for (const w of spec.wheels) b += stroke(arc(w.x, -w.r, w.r + gap + 0.6, 192, 348), shade(paint, 0.5), 0.7, ' stroke-opacity="0.55"');
    b += `</g>`;
    for (const w of spec.wheels) b += tire(spec, w);
    // camlar
    (spec.glass || []).forEach((g, i) => {
      b += path(g, 'url(#glass)');
      b += `<g clip-path="url(#gc${i})">`;
      for (const x of [L * 0.22, L * 0.5, L * 0.66]) {
        b += path(`M${f(x)} ${f(top)} L${f(x + 26)} ${f(top)} L${f(x - 4)} 0 L${f(x - 30)} 0 Z`, '#fff', ' opacity="0.09"');
        b += path(`M${f(x + 34)} ${f(top)} L${f(x + 40)} ${f(top)} L${f(x + 10)} 0 L${f(x + 4)} 0 Z`, '#fff', ' opacity="0.07"');
      }
      b += stroke(g, '#000', 1.2, ' stroke-opacity="0.5" filter="url(#b1)"');
      b += `</g>`;
      b += spec.trim === 'chrome' ? stroke(g, 'url(#chrome)', 0.9) : stroke(g, '#08090A', 1.2);
    });
    if (spec.details) b += spec.details;
    (spec.gleams || []).forEach(d => { b += softGleam(d) + gleam(d); });
    const tf = `translate(${X0} ${GY}) scale(${f(k)})`;
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}">` +
      `<defs>${defs}</defs><g transform="${tf}">${b}</g></svg>`;
  }

  // ------------------------------------------------------------------
  //  Arabalar

  const CARS = {};

  // Tofuş Şahin 1.6 (2001, son kasa): bordo, siyah plastik tamponlar, kapılarda siyah bant, 13" altı kollu jant.
  // Ölçüler gerçek bir ilan fotoğrafından (yandan, aynalanmış) piksel olarak alındı: aks mesafesi 405 px = 244,8 cm.
  // px() yolları fotoğraf pikselinden cm'ye çevirir (arka tampon x=64 px, yer y=380 px).
  const SAHIN_PX = 405 / 244.8;
  const px = d => d.replace(/(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)/g,
    (m, x, y) => f((parseFloat(x) - 64) / SAHIN_PX) + ' ' + f((parseFloat(y) - 380) / SAHIN_PX));
  CARS.tofus_sahin = () => {
    const red = '#7C1521';
    const hoodSky = path(px('M566 219 L728 250 Q742 253 746 258 L740 260 L566 227 Z'), '#C9D6E8', ' opacity="0.55" filter="url(#b1)"') +
      path(px('M90 220 L182 212 L188 211 L188 217 L88 226 Z'), '#B7C4D6', ' opacity="0.5" filter="url(#b1)"') +
      path(px('M268 151 Q272 148 280 148 L460 148 Q468 148 472 152 L470 156 L270 156 Z'), '#DDE6F0', ' opacity="0.55" filter="url(#b1)"');
    return draw({
      L: (758 - 64) / SAHIN_PX, top: (147 - 380) / SAHIN_PX, color: red, shoulder: (238 - 380) / SAHIN_PX, sill: (326 - 380) / SAHIN_PX,
      rim: 'six', rimColor: '#CDD1D6', drum: true, trim: 'black', gap: 4.2,
      glassStops: [[0, '#A9B4BC'], [0.3, '#66727B'], [0.62, '#363E45'], [1, '#22272C']],
      wheels: [{ x: (229 - 64) / SAHIN_PX, r: 28.4, rr: 18.4 }, { x: (634 - 64) / SAHIN_PX, r: 28.4, rr: 18.4 }],
      body: px('M70 290 L74 262 L77 232 Q79 222 90 220 L182 212 L188 211 L262 152 Q266 148 276 147 L462 147 Q472 147 476 153 L526 214 ' +
        'L566 219 L728 250 Q745 253 747 262 L750 296 L744 330 L200 336 L192 326 L76 326 Z'),
      glass: [
        px('M244 236 L279 170 Q283 165 292 165 L378 166 L378 237 Z'),
        px('M392 237 L392 166 L470 165 Q478 165 482 172 L540 236 Z')],
      paint2: hoodSky +
        path(px('M76 284 L750 286 L750 291 L76 290 Z'), '#fff', ' opacity="0.07" filter="url(#b2)"') +
        path(px('M76 240 L750 243 L750 250 L76 247 Z'), '#fff', ' opacity="0.05" filter="url(#b2)"'),
      lower:
        // kapı bandı ve marşpiyel (siyah plastik)
        path(px('M80 297 L752 297 L752 306 L80 306 Z'), 'url(#trimBlack)') + stroke(px('M80 297.6 L752 297.6'), '#fff', 0.35, ' stroke-opacity="0.35"') +
        path(px('M150 326 L700 326 L700 340 L150 340 Z'), 'url(#trimBlack)') + stroke(px('M150 326.6 L700 326.6'), '#fff', 0.3, ' stroke-opacity="0.25"'),
      seams: [
        px('M232 326 L232 238 L240 236 L276 168 Q280 160 292 159'),
        px('M384 326 L384 160'),
        px('M552 326 L552 238 L546 236 L484 166'),
        px('M188 214 L262 152'),
        px('M566 223 L736 254')],
      details:
        // tamponlar
        blackPart(px('M64 289 L192 289 Q194 289 194 292 L195 324 Q195 327 191 327 L72 327 Q65 326 64 316 Z')) +
        stroke(px('M66 300 L192 300'), '#000', 0.6, ' stroke-opacity="0.6"') + stroke(px('M66 290.5 L192 290.5'), '#fff', 0.35, ' stroke-opacity="0.3"') +
        blackPart(px('M682 290 L750 292 Q758 296 758 310 L755 330 Q754 335 748 335 L688 335 Q684 335 683 331 Z')) +
        stroke(px('M684 301 L757 302'), '#000', 0.6, ' stroke-opacity="0.6"') + stroke(px('M684 291.5 L752 293'), '#fff', 0.35, ' stroke-opacity="0.3"') +
        path(px('M90 326 L108 326 L108 332 L90 332 Z'), '#2A2B2E', ' stroke="#000" stroke-width="0.3"') +
        // arka stop yan kısmı ve far köşesi
        tail(px('M75 252 L86 251 L86 270 L75 271 Z')) + path(px('M75 271 L86 270 L86 282 L75 283 Z'), '#2B1012', ' stroke="#120303" stroke-width="0.3"') +
        head(px('M733 256 L748 259 L750 290 L733 289 Z')) + amber(px('M733 280 L749 281 L749 289 L733 289 Z')) +
        // ayna (gövde renginde, siyah taban)
        path(px('M520 237 L540 236 L536 226 Z'), '#0E0F11') +
        paintPart(px('M512 221 Q512 212 520 211 L532 212 Q538 214 537 224 L534 230 L514 229 Q511 226 512 221 Z')) +
        // camdan görünen iç mekân: koltuk başlıkları, direksiyon, dikiz aynası
        `<g opacity="0.55">` + path(px('M296 196 Q296 186 304 186 L316 187 Q322 188 322 196 L321 212 L297 212 Z'), '#2B2F34') +
        path(px('M436 194 Q436 184 444 184 L456 185 Q462 186 462 194 L461 214 L437 214 Z'), '#2B2F34') +
        path(px('M300 212 L322 212 L326 236 L296 236 Z'), '#24282C') + path(px('M440 214 L462 214 L466 236 L436 236 Z'), '#24282C') +
        stroke(px('M492 230 Q486 212 494 198 Q500 192 504 200 Q510 216 506 232'), '#15171A', 1.6) + `</g>` +
        // kapı kolları ve kilit
        handle((236 - 64) / SAHIN_PX, (244 - 380) / SAHIN_PX, 16, false).replace(/url\(#paint\)/g, '#141518') +
        handle((388 - 64) / SAHIN_PX, (247 - 380) / SAHIN_PX, 16, false).replace(/url\(#paint\)/g, '#141518') +
        circle((420 - 64) / SAHIN_PX, (251 - 380) / SAHIN_PX, 0.9, 'url(#chrome)', ' stroke="#333" stroke-width="0.2"') +
        // cam lastikleri, silecek, anten, yakıt değil (sol taraf), egzoz
        stroke(px('M378 166 L378 237'), '#0A0B0C', 2.2) + stroke(px('M392 166 L392 237'), '#0A0B0C', 2.2) +
        stroke(px('M244 237.5 L540 237.5'), '#0A0B0C', 1.4) +
        path(px('M96 328 L112 328 Q114 331 112 334 L96 334 Z'), '#3A3B3E', ' stroke="#111" stroke-width="0.3"'),
      gleams: [px('M278 148.5 L460 148.5'), px('M92 221.5 L182 213.5'), px('M568 220.5 L726 250.5'), px('M246 239.5 L540 239.5')],
    });
  };

  /**
   * Fotoğraftan ölçülmüş yolları cm'ye çevirir. Geniş açılı fotoğraflarda uçlar kısa görünür: aks arası birebir,
   * teker merkezlerinin dışında kalan çıkıntılar `stretch` kadar uzatılır (gerçek boy ve çıkıntılara göre).
   */
  function photoMap(o) {
    const S = (o.fw - o.rw) / o.wb, rear = (o.rw - o.x0) / S * o.stretch;
    const X = x => x < o.rw ? rear - (o.rw - x) / S * o.stretch
      : x <= o.fw ? rear + (x - o.rw) / S : rear + o.wb + (x - o.fw) / S * o.stretch;
    const Y = y => (y - o.gy) / S;
    const d = str => str.replace(/(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)/g, (m, x, y) => f(X(parseFloat(x))) + ' ' + f(Y(parseFloat(y))));
    return { X, Y, d, S };
  }

  // Renol Klio (2024, makyajlı 5. kasa): 4,05 m hatchback, parlak mavi, gizli arka kapı kolu, kapı altında krom şerit,
  // 17" beş çift kollu jant. Ölçüler bir galeri ilanının yan fotoğrafından: aks mesafesi 521 px = 258,3 cm.
  CARS.renol_klio = () => {
    const m = photoMap({ rw: 115, fw: 636, wb: 258.3, x0: 10, stretch: 1.2, gy: 432 }), d = m.d;
    return draw({
      L: m.X(774), top: m.Y(148), color: '#1838B8', shoulder: m.Y(246), sill: m.Y(382),
      rim: 'twin5', rimColor: '#D3D6DA', trim: 'black', gap: 3.6,
      wheels: [{ x: m.X(115), r: 32, rr: 22.4 }, { x: m.X(636), r: 32, rr: 22.4 }],
      body: d('M24 376 L12 344 L11 310 Q13 290 22 270 L34 242 L50 222 L72 204 L84 180 L88 170 Q96 165 112 162 L150 154 Q200 149 260 148 ' +
        'L340 148 Q382 149 412 157 Q470 174 562 222 L640 238 Q692 247 714 257 Q728 266 732 282 L746 302 Q768 316 773 332 L772 362 ' +
        'Q770 386 758 393 L190 393 L44 379 Z'),
      glass: [
        d('M131 192 Q150 172 172 166 L292 160 L294 229 L152 201 Z'),
        d('M322 160 L410 162 Q436 166 458 178 L530 236 L322 231 Z')],
      paint2:
        // derin, parlak metalik mavi: koyu kat ve üstte gök yansıması
        path('M-20 -200 L500 -200 L500 10 L-20 10 Z', '#050C33', ' opacity="0.24"') +
        path(d('M60 200 Q300 170 560 224 L560 232 Q300 186 60 214 Z'), '#8FB0FF', ' opacity="0.18" filter="url(#b2)"') +
        // kapı yüzeyindeki yatay ışık bantları (galeri tavan lambaları) ve arka çamurluktaki kıvrım
        path(d('M150 214 L560 246 L560 252 L150 222 Z'), '#fff', ' opacity="0.13" filter="url(#b2)"') +
        path(d('M60 262 Q170 250 290 262 L290 268 Q170 258 64 270 Z'), '#fff', ' opacity="0.12" filter="url(#b2)"') +
        path(d('M170 318 L700 330 L700 338 L170 326 Z'), '#fff', ' opacity="0.07" filter="url(#b2)"') +
        path(d('M560 226 L714 258 L712 264 L560 232 Z'), '#CFE0FF', ' opacity="0.35" filter="url(#b1)"') +
        // galeri tavan lambalarının keskin yansımaları (fotoğraftaki gibi)
        [['M168 214 Q230 206 300 217', 1.3], ['M334 223 Q400 213 470 226 L522 234', 1.3], ['M596 236 Q640 240 684 252', 1.1]]
          .map(([q, w]) => stroke(d(q), '#fff', w, ' stroke-opacity="0.35" stroke-linecap="round" filter="url(#b1)"') +
            stroke(d(q), '#BFD2FF', w * 4, ' stroke-opacity="0.12" stroke-linecap="round" filter="url(#b2)"')).join(''),
      lower:
        chromeLine(d('M210 363 L540 377'), 1.4) +
        path(d('M150 385 L720 393 L720 396 L150 396 Z'), 'url(#trimBlack)'),
      seams: [
        d('M128 202 Q140 240 154 280 Q164 322 160 380'),
        d('M320 160 L320 384'),
        d('M540 240 Q546 290 540 382'),
        d('M562 224 Q640 244 714 260'),
        d('M686 300 Q720 330 742 380')],
      details:
        // B direği ve kapı çerçevesi siyah
        path(d('M294 160 L322 160 L322 231 L294 229 Z'), '#0C0D0F') +
        // gizli arka kapı kolu (cam köşesinde)
        path(d('M136 196 L156 194 L158 206 L140 207 Z'), '#0E0F11', ' stroke="#333" stroke-width="0.2"') +
        // köpek balığı anten
        path(d('M150 155 Q158 146 176 147 L180 153 Z'), '#0E0F11') +
        // stop ve far
        tail(d('M20 236 L74 229 Q78 236 70 242 L28 254 Q20 248 20 236 Z')) +
        stroke(d('M26 240 L68 233'), '#FFD0C0', 0.8, ' stroke-opacity="0.9" filter="url(#b1)"') +
        path(d('M686 266 Q720 270 744 284 L764 300 L760 307 Q726 297 690 281 Z'), '#0B0D12', ' stroke="#000" stroke-width="0.3"') +
        head(d('M700 274 Q726 280 748 293 L756 300 Q728 291 704 279 Z')) +
        drl(d('M694 270 Q724 276 762 302')) +
        [322, 330, 338, 346, 354, 362].map(y => drl(d(`M${744 + (y - 322) * 0.15} ${y} L${758 + (y - 322) * 0.1} ${y + 1}`))).join('') +
        // tamponların altı siyah, arka difüzör
        blackPart(d('M12 342 L48 352 L46 379 L24 377 Z')) +
        blackPart(d('M700 386 L768 372 Q768 386 758 393 L700 393 Z')) +
        // ayna (siyah kapak) ve kol
        path(d('M500 252 L536 240 L534 260 Z'), '#0C0D0F') +
        blackPart(d('M491 236 Q490 222 504 220 L524 222 Q534 226 532 240 L528 252 Q510 256 494 250 Z')) +
        stroke(d('M496 226 Q510 222 526 225'), '#fff', 0.5, ' stroke-opacity="0.35"') +
        handle(m.X(345), m.Y(268), 15, false),
      gleams: [d('M160 151 L380 151'), d('M66 240 Q300 236 556 246'), d('M566 226 L710 257')],
    });
  };

  // BMV 520i (2024, yeni 5 serisi): 5,06 m sedan, koyu gri metalik, M paket tampon, ince stop, Hofmeister kıvrımlı arka cam,
  // gömme kapı kolları, 20" çift renkli çok kollu jant. Ölçüler bir galeri ilanının yan fotoğrafından: aks mesafesi 436 px = 299,5 cm.
  CARS.bmv_520i = () => {
    const m = photoMap({ rw: 193.5, fw: 629.5, wb: 299.5, x0: 52, stretch: 1.05, gy: 495 }), d = m.d;
    return draw({
      L: m.X(740), top: m.Y(279), color: '#3C4149', shoulder: m.Y(358), sill: m.Y(462),
      rim: 'tri5', rimColor: '#D6D9DD', caliper: '#2B2D31', trim: 'black', gap: 3.8,
      wheels: [{ x: m.X(193.5), r: 34.3, rr: 26.4 }, { x: m.X(629.5), r: 34.3, rr: 26.4 }],
      body: d('M60 454 L52 432 L52 400 Q55 378 61 360 L66 344 Q69 335 80 334 L118 331 L126 327 Q180 304 232 290 Q262 281 300 279 ' +
        'L360 279 Q410 281 440 291 Q478 310 520 337 L560 341 L640 349 Q700 361 722 371 Q732 376 734 388 L737 420 L740 440 L738 458 ' +
        'Q732 466 716 466 L688 466 L571 464 L254 468 L134 452 L100 456 Z'),
      glass: [
        d('M150 333 Q162 322 178 315 L204 306 L204 336 Z'),
        d('M210 305 Q250 294 300 291 L338 290 L338 339 L210 337 Z'),
        d('M354 290 L400 291 Q436 296 456 308 L488 336 L486 343 L354 340 Z')],
      paint2:
        // koyu gri metalik: omuz üstünde gök, altta koyu, kapılarda galeri ışığının yumuşak bandı
        path('M-20 -200 L540 -200 L540 10 L-20 10 Z', '#0A0D14', ' opacity="0.16"') +
        path(d('M70 340 Q300 330 720 372 L720 380 Q300 342 70 350 Z'), '#B7C6DA', ' opacity="0.22" filter="url(#b2)"') +
        path(d('M140 396 L720 410 L720 440 L140 428 Z'), '#C5CCD6', ' opacity="0.16" filter="url(#b2)"') +
        path(d('M60 372 Q140 366 230 376 L230 384 Q140 374 62 380 Z'), '#fff', ' opacity="0.1" filter="url(#b2)"') +
        path(d('M560 345 L720 370 L718 376 L560 351 Z'), '#D8E2F0', ' opacity="0.3" filter="url(#b1)"') +
        // arka çamurluğun omzu (C direğinin altındaki kas)
        path(d('M90 360 Q170 352 250 364 L250 372 Q170 362 92 370 Z'), '#fff', ' opacity="0.1" filter="url(#b2)"'),
      lower:
        // kapı altında hafif kıvrım ve siyah marşpiyel
        stroke(d('M262 448 L566 452'), '#fff', 0.5, ' stroke-opacity="0.22"') +
        path(d('M254 458 L571 456 L571 466 L254 468 Z'), 'url(#trimBlack)'),
      seams: [
        d('M206 300 Q212 400 256 466'),
        d('M356 290 L360 466'),
        d('M522 338 Q530 400 528 464'),
        d('M524 340 Q620 344 720 368')],
      details:
        // C direği (Hofmeister kıvrımı), B direği siyah, cam çıtası
        blackPart(d('M204 306 L210 305 L210 337 L204 336 Z')) +
        blackPart(d('M338 290 L354 290 L354 340 L338 339 Z')) +
        chromeLine(d('M148 334 Q320 338 488 343'), 0.7) +
        // köpek balığı anten
        path(d('M248 282 Q252 276 266 276 L270 281 Z'), '#1A1C20') +
        // ince stop ve arka tampondaki dikey reflektör
        tail(d('M61 353 L98 351 Q101 355 96 358 L64 362 Q59 358 61 353 Z')) +
        stroke(d('M64 356 L94 354'), '#FFB0A0', 0.7, ' stroke-opacity="0.85" filter="url(#b1)"') +
        tail(d('M54 412 L58 412 L58 432 L54 432 Z')) +
        // ince far, altında gündüz farı; ön tamponun yan hava girişi ve böbrek ızgaranın kenarı
        path(d('M676 371 Q706 376 730 386 L732 397 Q706 392 680 382 Z'), '#0B0D12', ' stroke="#000" stroke-width="0.3"') +
        head(d('M686 376 Q708 381 728 389 L728 393 Q706 388 688 381 Z')) +
        drl(d('M684 382 Q708 390 730 396')) +
        blackPart(d('M722 414 L737 410 L738 440 L726 444 Q720 428 722 414 Z')) +
        chromeLine(d('M738 392 L740 412'), 0.8) +
        // difüzör ve ön splitter
        blackPart(d('M54 440 L100 448 L100 456 L60 454 Z')) +
        blackPart(d('M690 460 L738 456 Q734 466 716 467 L690 467 Z')) +
        // ayna (siyah kapak) ve gömme kollar
        path(d('M470 338 L500 330 L498 346 Z'), '#0C0D0F') +
        blackPart(d('M470 328 Q470 318 482 317 L498 319 Q506 323 504 332 L500 342 Q486 345 472 340 Z')) +
        handle(m.X(240), m.Y(364), 22, false) + handle(m.X(383), m.Y(364), 22, false),
      gleams: [d('M300 280 L400 282'), d('M70 344 Q300 340 520 350'), d('M560 344 L716 369')],
    });
  };

  /** Açılı çekilmiş fotoğraf için: fotoğraf, tekerlerden alınan 4 noktayla düz yan görünüşe çevrilmiş (x arka teker
   *  merkezinden cm, h yerden cm). Çıkıntılar gerçek ölçüye uzatılır, kamera yüksekliğinin şişirdiği üst kısım (teker
   *  üstünden yukarısı) hs ile basılır. */
  function rectMap(o) {
    const X = x => (x < 0 ? x * o.fr : x > o.wb ? o.wb + (x - o.wb) * o.ff : x) + o.rear;
    const Y = h => -(h <= o.h0 ? h : o.h0 + (h - o.h0) * o.hs);
    const d = str => str.replace(/(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)/g, (m, x, y) => f(X(parseFloat(x))) + ' ' + f(Y(parseFloat(y))));
    return { X, Y, d };
  }

  // Porşe Kayen (2016, makyajlı 2. kasa): 4,86 m SUV, beyaz, tavan rayları, arka cam üstünde rüzgârlık, kapı altı siyah,
  // 21" on kollu jant. Ölçüler bir galeri ilanının açılı yan fotoğrafından (perspektif düzeltildi): aks mesafesi 289,5 cm.
  CARS.porse_kayen = () => {
    const m = rectMap({ rear: 101, wb: 289.5, fr: 101 / 85, ff: 95 / 70.5, h0: 74, hs: 0.9 }), d = m.d;
    return draw({
      L: 485.5, top: m.Y(178), color: '#ECEEF0', shoulder: m.Y(118), sill: m.Y(44),
      rim: 'ten', rimColor: '#D3D6DA', caliper: '#1E1F22', trim: 'black', gap: 4.2,
      wheels: [{ x: m.X(0), r: 37.1, rr: 26.7 }, { x: m.X(289.5), r: 37.1, rr: 26.7 }],
      body: d('M-80 42 L-84 55 L-85 75 L-85 112 Q-84 128 -78 134 L-66 145 L-54 156 Q-46 166 -30 172 L0 177.5 L150 178 ' +
        'Q168 178 176 174 L240 132 L250 128 Q300 122 330 112 Q348 104 354 96 L358 88 L360 70 L358 50 Q356 38 346 36 L250 37 L50 39 L-40 40 Z'),
      glass: [
        d('M-20 139 Q-22 152 -10 165 Q0 173 12 175 L36 176 L36 137 Z'),
        d('M41 176 L113 177 L113 132 L41 136 Z'),
        d('M122 177 L166 177 L212 138 L215 124 L122 130 Z')],
      paint2:
        // beyaz boya: üstte gök, kapılarda showroom ışığının yumuşak bantları, altta gri yansıma
        path(d('M-80 118 Q140 126 352 100 L354 104 Q140 132 -80 124 Z'), '#fff', ' opacity="0.7" filter="url(#b2)"') +
        path(d('M-60 70 L340 66 L340 74 L-60 78 Z'), '#B8C0C8', ' opacity="0.25" filter="url(#b2)"') +
        path(d('M-84 42 L356 38 L356 56 L-84 58 Z'), '#8C949C', ' opacity="0.35" filter="url(#b2)"') +
        path(d('M-80 100 Q-60 112 -10 116 L-10 120 Q-60 116 -82 106 Z'), '#fff', ' opacity="0.5" filter="url(#b1)"'),
      lower:
        // kapı altı siyah marşpiyel, tampon altları
        path(d('M40 34 L262 35 L262 44 L40 43 Z'), 'url(#trimBlack)') +
        stroke(d('M-50 55 Q120 52 330 50'), '#000', 0.5, ' stroke-opacity="0.18"'),
      seams: [
        d('M5 136 Q8 112 6 92'),
        d('M117.5 132 L118 40'),
        d('M232 126 Q236 80 228 42'),
        d('M240 131 Q300 124 352 99'),
        d('M-56 154 Q-78 132 -84 118')],
      details:
        // tavan rayları, C ve B direği siyah
        blackPart(d('M-34 173.5 Q40 178.6 150 178.6 L150 180.8 Q40 181 -34 176 Z')) +
        
        blackPart(d('M36 137 L41 136 L41 176 L36 176 Z')) +
        blackPart(d('M113 132 L122 130 L122 177 L113 177 Z')) +
        // arka cam rüzgârlığı ve üçüncü stop
        path(d('M-58 158 L-30 172 L-30 176 L-62 160 Z'), '#1A1B1E') +
        // stop (yandan sivri), arka tampon reflektörü
        tail(d('M-85 114 L-62 116 Q-54 120 -55 125 L-80 131 Q-86 126 -85 114 Z')) +
        stroke(d('M-82 118 L-62 119'), '#FFB0A0', 0.7, ' stroke-opacity="0.85" filter="url(#b1)"') +
        tail(d('M-85 68 L-78 69 L-78 73 L-85 73 Z')) +
        // far ve ön tampon hava girişleri
        path(d('M318 100 Q338 104 356 96 L357 86 Q338 90 320 92 Z'), '#0B0D12', ' stroke="#555" stroke-width="0.3"') +
        head(d('M326 99 Q340 100 354 94 L354 89 Q340 92 328 94 Z')) +
        blackPart(d('M355 54 L359.5 55 L360 74 L356 73 Q354 64 355 54 Z')) +
        drl(d('M348 84 L358 82')) +
        blackPart(d('M334 37 L352 37 Q350 41 344 42 L334 42 Z')) +
        blackPart(d('M-84 43 L-62 42 L-62 46 L-84 49 Z')) +
        // depo kapağı, ayna (gövde rengi) ve kollar
        stroke(d('M-28 112 L-3 112 L-3 126 L-28 126 Z'), '#000', 0.35, ' stroke-opacity="0.35"') +
        path(d('M198 116 L216 122 L216 130 L200 132 Z'), '#141518') +
        paintPart(d('M190 118 Q190 133 200 135 L216 134 L220 126 Q218 112 208 110 L196 110 Z')) +
        handle(m.X(12), m.Y(116), 19, false) + handle(m.X(124), m.Y(108), 18, false),
      gleams: [d('M0 177 L150 177.5'), d('M-60 118 Q140 124 340 104'), d('M250 127 L330 112')],
    });
  };

  // Folksvagen Pasat: 4,77 m aile sedanı, keskin omuz çizgisi, krom cam çerçevesi, 18" beş çift kollu jant
  CARS.folks_pasat = () => draw({
    L: 477, top: -147, color: '#A3AAB1', shoulder: -93, sill: -22, rim: 'five', rimColor: '#C8CCD2', caliper: '#3A3B3E', trim: 'chrome',
    wheels: [{ x: 101, r: 33.5, rr: 22.9 }, { x: 380, r: 33.5, rr: 22.9 }],
    body: 'M8 -34 L3 -48 Q0 -62 2 -76 L4 -94 Q6 -101 14 -103 L64 -105 Q84 -106 100 -112 C132 -132 166 -146 210 -147 L272 -147 ' +
      'Q300 -146 318 -138 C338 -126 358 -110 374 -103 L444 -96 Q466 -93 473 -86 Q478 -78 477 -66 L476 -44 Q475 -35 466 -33 L420 -28 L130 -21 L34 -27 Z',
    glass: [
      'M114 -107 C126 -117 140 -126 153 -131 L155 -106 Z',
      'M161 -133 C176 -139 192 -141 212 -141 L240 -141 L240 -105 L161 -106 Z',
      'M249 -141 L270 -141 Q296 -140 310 -134 L350 -108 L249 -105 Z'],
    lower: gleam('M150 -47 L345 -49', 0.5, 0.45) + stroke('M150 -45.5 L345 -47.5', '#000', 0.5, ' stroke-opacity="0.25"') +
      chromeLine('M112 -105.5 L352 -106.5', 0.9),
    seams: ['M244.5 -104 L246 -24', 'M352 -106 L340 -24', 'M156 -106 L151 -24'],
    details:
      blackPart('M240 -141 L249 -141 L249 -105 L240 -105 Z') + blackPart('M153 -131 L161 -133 L161 -106 L155 -106 Z') +
      head('M452 -92 Q470 -90 476 -82 L474 -78 Q462 -80 450 -83 Z') + drl('M455 -84 Q466 -83 473 -80') +
      tail('M3 -99 Q4 -101 14 -102 L36 -103 L34 -92 L4 -89 Z') + stroke('M6 -95 L34 -97', '#FF9A8A', 0.6, ' stroke-opacity="0.7"') +
      handle(262, -97, 11, false) + chromeLine('M262.5 -96.6 L272.5 -96.6', 0.4) + handle(172, -97, 11, false) + chromeLine('M172.5 -96.6 L182.5 -96.6', 0.4) +
      paintPart('M338 -107 Q333 -118 343 -120 L358 -119 Q364 -116 360 -109 Z') + blackPart('M340 -107 L352 -108 L350 -104 L340 -104 Z') +
      blackPart('M430 -36 L474 -40 L470 -32 L430 -30 Z') + blackPart('M4 -40 L30 -32 L30 -28 L6 -34 Z'),
    gleams: ['M14 -95.5 L470 -90.5', 'M204 -146 L278 -146', 'M380 -101 L444 -95.5'],
  });

  // BMV M5: 4,97 m spor sedan, uzun kaput, C direğinde kıvrım, çamurlukta solungaç, 20" koyu Y jant, mavi kaliper
  CARS.bmv_m5 = () => draw({
    L: 497, top: -147, color: '#1E3F86', shoulder: -95, sill: -21, rim: 'y', rimColor: '#4A4D53', caliper: '#2A62D8', trim: 'black',
    wheels: [{ x: 111, r: 34.5, rr: 25.4 }, { x: 409, r: 34.5, rr: 25.4 }],
    body: 'M8 -34 L2 -50 Q0 -66 3 -80 L6 -94 Q9 -101 18 -103 L62 -104 Q84 -105 104 -112 C138 -133 170 -146 214 -147 L272 -147 ' +
      'Q300 -146 318 -138 C340 -126 362 -110 384 -103 L452 -96 Q480 -93 490 -86 Q497 -79 497 -67 L495 -44 Q494 -34 484 -32 L436 -27 L146 -20 L34 -27 Z',
    glass: [
      'M136 -104 L121 -110 Q117 -113 122 -117 C148 -133 178 -141 216 -141 L246 -141 L246 -104 Z',
      'M256 -141 L272 -141 Q298 -140 312 -134 L356 -107 L350 -104 L256 -104 Z'],
    lower: gleam('M160 -41 L362 -47', 0.5, 0.5) + stroke('M160 -39.5 L362 -45.5', '#000', 0.6, ' stroke-opacity="0.3"'),
    seams: ['M251 -103 L252 -23', 'M358 -105 L352 -60 L350 -24', 'M140 -103 Q160 -80 158 -50 L158 -23'],
    details:
      blackPart('M246 -141 L256 -141 L256 -104 L246 -104 Z') +
      blackPart('M18 -103 L30 -106.5 L33 -104 L22 -102 Z') +
      blackPart('M367 -75 L386 -77 L384 -66 L365 -64 Z') + chromeLine('M367 -75 L386 -77', 0.5) +
      path('M372 -72 L374 -72 L373 -68 L371 -68 Z', '#2A62D8') + path('M375 -72.3 L377 -72.3 L376 -68.3 L374 -68.3 Z', '#1B2E6E') +
      path('M378 -72.6 L380 -72.6 L379 -68.6 L377 -68.6 Z', '#D81E28') +
      head('M464 -93 Q486 -91 494 -82 L492 -78 Q478 -80 460 -85 Z') + drl('M468 -86 Q482 -85 491 -81') +
      blackPart('M494 -80 L497.5 -80 L497.5 -63 L494 -63 Z') + chromeLine('M494 -80 L494 -63', 0.5) +
      tail('M4 -96 Q8 -102 18 -103 L46 -103 L44 -95 L22 -95 L20 -89 L5 -88 Z') + stroke('M8 -98 L42 -99', '#FF8A78', 0.5, ' stroke-opacity="0.8"') +
      chromePart(rrect(4, -33, 8, 4, 2)) + chromePart(rrect(13, -33, 8, 4, 2)) +
      handle(268, -98, 11, true) + handle(176, -98, 11, true) +
      paintPart('M352 -107 Q346 -118 356 -121 L373 -120 Q379 -116 374 -109 Z') + blackPart('M354 -107 L368 -108 L366 -104 L354 -104 Z') +
      blackPart('M430 -33 L490 -38 L486 -30 L430 -27 Z') + blackPart('M3 -42 L34 -30 L34 -26 L5 -36 Z'),
    gleams: ['M20 -97.5 L480 -91.5', 'M210 -146 L276 -146', 'M392 -101 L452 -95'],
  });

  // Mersedes G 63 Cip: 4,87 m kutu cip, dik camlar, çamurluk kabarıkları, basamak, yan egzoz, arkada stepne, 22" jant
  CARS.mersedes_g = () => draw({
    L: 487, top: -197, color: '#30353A', shoulder: -127, sill: -33, rim: 'twin5', rimColor: '#3A3D43', caliper: '#C2161F', trim: 'black', gap: 4,
    wheels: [{ x: 113, r: 41.5, rr: 27.9 }, { x: 402, r: 41.5, rr: 27.9 }],
    body: 'M24 -38 L22 -120 L25 -125 L27 -186 Q28 -193 36 -194 L330 -196 Q338 -196 340 -191 L354 -133 Q356 -129 364 -128 L470 -126 ' +
      'Q480 -126 482 -120 L486 -112 L487 -58 Q487 -48 480 -46 L470 -40 L400 -36 L150 -32 L60 -34 Z',
    glass: [
      rrect(48, -184, 66, 52, 3), rrect(128, -184, 96, 52, 3),
      'M238 -184 L333 -184 Q336 -184 337 -181 L347 -136 Q347 -132 343 -132 L238 -132 Z'],
    lower: stroke('M24 -81 L486 -81', 'url(#trimBlack)', 6) + stroke('M24 -84 L486 -84', '#fff', 0.4, ' stroke-opacity="0.2"') +
      gleam('M26 -128.5 L484 -127.5', 0.6, 0.6),
    seams: ['M122 -188 L122 -36', 'M231 -188 L231 -34', 'M350 -128 L350 -36', 'M342 -190 L355 -131'],
    behind:
      path(rrect(0, -160, 27, 98, 11), '#0E0F11') + path(rrect(2.5, -156, 22, 90, 9), 'url(#trimBlack)') +
      stroke(rrect(3.5, -150, 20, 78, 8), 'url(#chrome)', 1.1) + circle(13.5, -111, 4, 'url(#chrome)'),
    details:
      path('M163 -43 L353 -43 L353 -36 L163 -36 Z', 'url(#trimBlack)') + path('M163 -43.5 L353 -43.5 L353 -41.5 L163 -41.5 Z', 'url(#chrome)') +
      chromePart(rrect(160, -36, 12, 5, 2.5)) + chromePart(rrect(173, -36, 12, 5, 2.5)) +
      path(sector(113, -41.5, 45, 50.5, 182, 358), 'url(#paint)', ' stroke="#000" stroke-width="0.4"') +
      path(sector(402, -41.5, 45, 50.5, 182, 358), 'url(#paint)', ' stroke="#000" stroke-width="0.4"') +
      stroke(arc(113, -41.5, 50, 190, 350), '#fff', 0.5, ' stroke-opacity="0.35"') + stroke(arc(402, -41.5, 50, 190, 350), '#fff', 0.5, ' stroke-opacity="0.35"') +
      path('M446 -126 Q448 -132 455 -132 L466 -132 Q471 -132 471 -126 Z', 'url(#amber)', ' stroke="#333" stroke-width="0.4"') +
      chromePart('M481 -120 Q490 -114 488 -96 L483 -96 Q485 -110 479 -118 Z') + head('M483 -116 Q488 -110 486 -99 L484 -99 Q485 -108 481 -114 Z') +
      blackPart('M484 -60 L488 -60 L488 -44 L482 -42 Z') +
      blackPart(rrect(351, -120, 4, 8, 1)) + blackPart(rrect(351, -72, 4, 8, 1)) + blackPart(rrect(232, -120, 4, 8, 1)) + blackPart(rrect(232, -72, 4, 8, 1)) +
      handle(296, -122, 14, true) + handle(186, -122, 14, true) +
      paintPart('M342 -147 L340 -157 Q340 -162 346 -162 L357 -161 Q361 -160 360 -154 L358 -147 Z') + blackPart('M342 -147 L350 -147 L349 -138 L343 -138 Z') +
      tail(rrect(22, -124, 4.5, 30, 1.5)) +
      chromeLine('M30 -193.5 L336 -195.5', 0.6),
    gleams: ['M38 -195 L330 -196.5', 'M364 -127.5 L478 -125.5'],
  });

  // Porşe 911 Turbo S: 4,54 m, motor arkada, tavandan arkaya akan çizgi, arka çamurlukta hava girişi, açılmış rüzgârlık,
  // önde 20" arkada 21" jant, sarı seramik fren
  CARS.porse_911 = () => draw({
    L: 454, top: -131, color: '#B5141D', shoulder: -87, sill: -21, rim: 'ten', rimColor: '#BFC3C9', caliper: '#F2C200', trim: 'chrome',
    wheels: [{ x: 106, r: 35.5, rr: 26.7 }, { x: 351, r: 34, rr: 25.4 }],
    body: 'M10 -36 L3 -52 Q0 -66 3 -76 L6 -84 Q10 -92 20 -96 C40 -105 70 -118 110 -125 C150 -131 196 -132 234 -130 C262 -129 284 -122 300 -113 ' +
      'L336 -93 Q346 -89 362 -88 L424 -85 Q442 -83 448 -76 Q455 -68 454 -56 L452 -42 Q450 -35 440 -33 L400 -29 L130 -20 L34 -27 Z',
    glass: [
      'M137 -106 C150 -114 166 -120 186 -123 L195 -102 L148 -103 Q140 -103 137 -106 Z',
      'M202 -125 C216 -126 228 -126 238 -125 C262 -123 280 -117 292 -110 L314 -97 L205 -100 Z'],
    lower: blackPart('M140 -30 L318 -32 L318 -23 L140 -21 Z') + gleam('M146 -30.5 L316 -32.5', 0.4, 0.4),
    seams: ['M200 -100 L204 -27', 'M316 -96 L311 -70 Q308 -48 309 -27'],
    behind: path('M6 -104 L46 -112 L48 -109 L8 -101 Z', 'url(#trimBlack)') + stroke('M20 -105 L21 -100', '#111', 1.4) + stroke('M36 -109 L37 -104', '#111', 1.4),
    details:
      blackPart('M195 -123 L202 -125 L205 -100 L196 -101 Z') +
      path('M148 -85 Q168 -90 192 -88 L190 -76 Q170 -76 150 -77 Z', '#0B0B0C', ' stroke="#000" stroke-width="0.4"') +
      stroke('M156 -84 L156 -78 M164 -86 L164 -77 M172 -87 L172 -77 M180 -88 L180 -77', '#2a2b2e', 1) +
      gleam('M150 -86 Q168 -91 192 -89', 0.5, 0.6) +
      tail('M3 -89 L10 -92 L12 -86 L4 -83 Z') +
      head('M426 -86 Q444 -85 450 -76 L446 -72 Q436 -78 424 -80 Z') + drl('M430 -82 Q440 -81 446 -76') +
      blackPart('M444 -52 L453.5 -52 L452 -40 L442 -40 Z') + blackPart('M3 -46 L30 -30 L30 -27 L5 -36 Z') +
      stroke('M236 -95 L258 -95', '#000', 0.6, ' stroke-opacity="0.5"') + stroke('M236 -94.3 L258 -94.3', '#fff', 0.3, ' stroke-opacity="0.3"') +
      paintPart('M297 -100 Q291 -111 301 -113 L317 -111 Q322 -107 318 -101 Z') + blackPart('M299 -100 L312 -101 L310 -97 L300 -97 Z') +
      circle(380, -82, 2.6, 'none', ' stroke="#000" stroke-opacity="0.4" stroke-width="0.4"'),
    gleams: ['M24 -98 C44 -107 72 -119 110 -125 C150 -131 196 -132 234 -130 C262 -129 284 -122 298 -114', 'M362 -87 L440 -84', 'M20 -90 C70 -95 130 -96 196 -92'],
  });

  // Bentli Kontinental GT: 4,85 m büyük coupe, uzun kaput, güçlü omuz çizgisi, krom çamurluk menfezi, 22" çok kollu jant
  CARS.bentli_gt = () => draw({
    L: 485, top: -141, color: '#1C4632', shoulder: -97, sill: -22, rim: 'multi', rimColor: '#D2D5D9', caliper: '#8F1218', trim: 'chrome',
    wheels: [{ x: 112, r: 37, rr: 27.9 }, { x: 397, r: 37, rr: 27.9 }],
    body: 'M8 -36 L2 -54 Q0 -66 3 -78 L6 -92 Q10 -100 22 -103 C50 -106 80 -112 110 -121 C150 -134 192 -141 236 -141 C268 -140 292 -132 312 -122 ' +
      'L352 -104 Q362 -101 382 -100 L452 -96 Q478 -93 484 -84 Q487 -74 486 -62 L484 -44 Q482 -36 472 -34 L424 -29 L144 -21 L32 -28 Z',
    glass: [
      'M132 -113 C146 -122 162 -128 180 -132 L184 -108 L146 -109 Q136 -109 132 -113 Z',
      'M190 -134 C206 -135 220 -135 236 -135 C262 -134 284 -128 300 -120 L336 -106 L190 -107 Z'],
    lower: chromeLine('M160 -28 L352 -30', 1.2) + gleam('M150 -46 L350 -48', 0.4, 0.35),
    seams: ['M187 -107 L190 -26', 'M343 -105 L350 -60 L350 -26'],
    details:
      blackPart('M184 -132 L190 -134 L190 -107 L184 -108 Z') + chromeLine('M134 -110.5 L334 -107.5', 0.8) +
      chromePart('M361 -74 L384 -76 L382 -63 L359 -61 Z') + stroke('M362 -71 L383 -73 M362 -67.5 L382.5 -69.5 M361 -64 L382 -66', '#3A3D42', 0.6) +
      circle(371, -69, 2.4, '#1A1A1A', ' stroke="url(#chrome)" stroke-width="0.6"') +
      head('M462 -95 Q480 -93 485 -82 L482 -78 Q472 -86 458 -88 Z') + circle(476, -88, 2.6, '#F7FAFF', ' stroke="#8E99A4" stroke-width="0.4"') +
      drl('M464 -90 Q474 -89 481 -84') +
      chromePart('M483 -80 L486.5 -80 L486.5 -50 L483 -50 Z') +
      tail('M3 -96 Q6 -102 18 -103 L32 -103 Q32 -92 23 -88 L5 -87 Z') + circle(20, -95, 3, '#FF6A55', ' opacity="0.6"') +
      chromePart(rrect(6, -33, 18, 5, 2.5)) + blackPart('M424 -34 L482 -38 L478 -31 L424 -28 Z') +
      handle(258, -100, 13, true) +
      paintPart('M333 -108 Q327 -119 337 -122 L354 -121 Q360 -117 356 -110 Z') + chromePart('M335 -108 L349 -109 L347 -105 L335 -105 Z'),
    gleams: ['M30 -99 Q120 -106 200 -100 L470 -95', 'M180 -139 C210 -141 250 -141 280 -136', 'M388 -99 L452 -95'],
  });

  // Rols-Roys Hayalet: 5,55 m limuzin, iki renk (gümüş kaput ve tavan, lacivert gövde), dik ızgara, kaput heykelciği,
  // arkaya açılan arka kapı, altın süs çizgisi, 21" parlak yedi kollu jant
  CARS.rols_hayalet = () => draw({
    L: 555, top: -157, color: '#18213A', color2: '#B5BAC1', shoulder: -101, sill: -26, rim: 'rr', rimColor: '#E4E6E9', caliper: '#3A3B3E', trim: 'chrome',
    wheels: [{ x: 126, r: 38.5, rr: 26.7 }, { x: 455, r: 38.5, rr: 26.7 }],
    body: 'M10 -40 L3 -56 Q0 -70 3 -84 L6 -100 Q10 -108 22 -110 L92 -112 Q112 -114 126 -120 C162 -140 204 -154 262 -156 L342 -156 Q374 -155 394 -144 ' +
      'L430 -118 Q438 -114 454 -113 L540 -110 Q551 -110 553 -103 L555 -60 Q555 -46 546 -44 L500 -36 L164 -26 L32 -32 Z',
    paint2: path('M-10 -170 L570 -170 L570 -111.5 L-10 -111.5 Z', 'url(#paint2)'),
    glass: [
      'M140 -121 C152 -130 164 -137 176 -142 L180 -117 L150 -117 Q142 -117 140 -121 Z',
      'M186 -144 C210 -149 236 -151 262 -151 L282 -151 L282 -117 L186 -117 Z',
      'M292 -151 L340 -151 Q368 -150 386 -140 L418 -119 L292 -117 Z'],
    lower: stroke('M20 -99.5 L545 -96.5', '#C9A45C', 0.55) + chromeLine('M172 -30 L410 -32', 1.5) + chromeLine('M140 -116 L418 -118', 1),
    seams: ['M182 -117 L182 -30', 'M287 -117 L287 -28', 'M421 -117 L411 -60 L409 -30'],
    details:
      blackPart('M282 -151 L292 -151 L292 -117 L282 -117 Z') + blackPart('M176 -142 L186 -144 L186 -117 L180 -117 Z') +
      handle(262, -105, 12, true) + handle(296, -105, 12, true) +
      chromePart('M547 -108 L557.5 -108 L557.5 -56 L547 -56 Z') +
      stroke('M548 -100 L557 -100 M548 -92 L557 -92 M548 -84 L557 -84 M548 -76 L557 -76 M548 -68 L557 -68 M548 -60 L557 -60', '#6E737A', 0.4) +
      chromePart('M550 -110 L551 -116 Q551.5 -121 554 -123 Q553 -119 555 -115 L556.5 -110 Z') + chromePart('M552 -119 Q546 -122 542 -118 Q547 -119 552.5 -117 Z') +
      head('M528 -105 Q544 -103 549 -96 L547 -92 Q537 -95 526 -99 Z') + drl('M530 -99 Q540 -98 546 -95') +
      tail('M3 -102 L12 -104 L12 -80 L4 -78 Z') + chromePart(rrect(8, -36, 16, 4, 2)) +
      paintPart('M402 -124 Q396 -134 406 -137 L423 -136 Q429 -132 425 -125 Z') + chromePart('M404 -124 L418 -125 L416 -120 L404 -120 Z') +
      `<text x="126" y="-36.5" font-family="Liberation Serif, serif" font-size="4.6" font-weight="bold" fill="#1B2238" text-anchor="middle">RR</text>` +
      `<text x="455" y="-36.5" font-family="Liberation Serif, serif" font-size="4.6" font-weight="bold" fill="#1B2238" text-anchor="middle">RR</text>`,
    gleams: ['M200 -155 L342 -156', 'M20 -103 L548 -100', 'M440 -112.5 L540 -110.5'],
  });

  // Bugati Şiron Süper Spor: 4,54 m hiper araba, 1,21 m yükseklik, yanda parlak "C" kıvrımı (arkası karbon), C içinde hava girişi,
  // at nalı ızgara, ince arka ışık şeridi
  const C_LINE = 'M206 -115 C150 -104 128 -64 150 -40 C160 -30 190 -26 236 -24';
  const C_REAR = 'M-10 -200 L206 -200 L206 -115 C150 -104 128 -64 150 -40 C160 -30 190 -26 236 -24 L236 10 L-10 10 Z';
  CARS.bugati_siron = () => draw({
    L: 454, top: -122, color: '#1F52C8', shoulder: -77, sill: -20, rim: 'ten', rimColor: '#C3C7CD', caliper: '#1F52C8', trim: 'black',
    wheels: [{ x: 83, r: 35.5, rr: 26.7 }, { x: 354, r: 34, rr: 25.4 }],
    body: 'M6 -34 L1 -48 Q-1 -62 2 -72 L4 -84 Q8 -92 20 -94 C60 -100 100 -108 140 -115 C170 -120 200 -122 226 -121 C252 -119 272 -112 290 -102 ' +
      'L318 -86 Q330 -80 350 -78 L410 -74 Q440 -70 450 -62 Q455 -54 453 -46 L450 -38 Q446 -32 436 -32 L390 -28 L120 -20 L30 -27 Z',
    defs: `<pattern id="carbon" patternUnits="userSpaceOnUse" width="2.4" height="2.4" patternTransform="rotate(45)">` +
      `<rect width="2.4" height="2.4" fill="#141B30"/><rect width="1.2" height="1.2" fill="#1E2844"/><rect x="1.2" y="1.2" width="1.2" height="1.2" fill="#1E2844"/></pattern>`,
    paint2: path(C_REAR, 'url(#carbon)') + path(C_REAR, 'url(#lightOverlay)'),
    glass: ['M210 -112 C228 -116 250 -115 268 -108 L292 -96 L286 -92 L214 -94 Q206 -100 210 -112 Z'],
    lower: path('M205 -112 C152 -102 132 -66 151 -44 C150 -64 166 -94 205 -104 Z', '#07080A', ' stroke="#000" stroke-width="0.4"') +
      stroke('M200 -108 C160 -98 145 -72 150 -54', '#2B2E34', 0.5) + stroke('M196 -105 C162 -95 150 -74 152 -58', '#2B2E34', 0.5),
    seams: ['M300 -92 L306 -60 Q309 -42 312 -26'],
    details:
      stroke(C_LINE, 'url(#chrome)', 2.6, ' stroke-linecap="round"') +
      stroke('M206 -116.3 C149 -105.3 126.7 -64 149 -39', '#fff', 0.5, ' stroke-opacity="0.8"') +
      path('M413 -74 L446 -66 L446 -62 L413 -70 Z', 'url(#hl)', ' stroke="#3a3d42" stroke-width="0.35"') +
      [0, 1, 2, 3].map(i => path(rrect(416 + i * 7.5, -72.6 + i * 1.6, 5, 2.4, 0.8), '#F4F8FF', ' stroke="#9AA6B2" stroke-width="0.3"')).join('') +
      chromePart('M446 -58 Q454 -56 453 -46 L449 -39 L445.5 -44 Q449 -50 446 -58 Z') +
      tail('M2 -84 L8 -88.5 L10 -85 L3 -80 Z') + stroke('M3 -82 L9 -86.5', '#FF8A78', 0.4) +
      blackPart('M380 -30 L451 -37 L448 -32 L380 -26.5 Z') + blackPart('M1 -42 L40 -29 L40 -24 L4 -32 Z') +
      paintPart('M285 -98 L291 -104 Q299 -108 308 -106 L306 -100 Q298 -98 290 -96 Z') + blackPart('M286 -97.5 L296 -98 L294 -94 L288 -94 Z') +
      stroke('M260 -88 L278 -88', '#000', 0.5, ' stroke-opacity="0.5"') +
      gleam('M140 -116.5 C180 -122.5 214 -123 240 -120', 0.6, 0.55),
    gleams: ['M296 -99 L320 -85.5 Q334 -79 350 -77 L410 -73', 'M226 -120.5 C252 -118.5 272 -111.5 288 -103', 'M22 -93 C60 -98 100 -106 136 -113'],
  });

  function car(id) { return CARS[id](); }
  Object.assign(Art, { car, CARS, carDraw: draw });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(Object.keys(CARS).map(id =>
    ({ file: 'Cars/' + id, fn: 'car', args: [id], w: W, h: H, scale: 1, trim: false })));
})(typeof window !== 'undefined' ? window : globalThis);
