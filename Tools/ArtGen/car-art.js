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
      case 'mono': { // monoblok: parlatılmış dolu çanak, kenara yakın beş damla biçimli yuva, ortada yıldızlı kapak
        s += circle(cx, cy, rr - 0.2, 'url(#monoG)', ` stroke="${shade(color, -0.45)}" stroke-width="0.4"`);
        s += circle(cx, cy, rr * 0.93, 'none', ` stroke="${shade(color, -0.3)}" stroke-width="0.35" stroke-opacity="0.6"`);
        for (let i = 0; i < 5; i++) {
          const a = -54 + i * 72, a0 = a - 19, a1 = a + 17;
          const o0 = pt(cx, cy, rr * 0.91, a0 + 3), o1 = pt(cx, cy, rr * 0.91, a1), i1 = pt(cx, cy, rr * 0.6, a1 - 7), i0 = pt(cx, cy, rr * 0.68, a0);
          const tip = pt(cx, cy, rr * 0.78, a1 + 7), back = pt(cx, cy, rr * 0.86, a0 - 5);
          const slot = `M${P(o0)} A${f(rr * 0.91)} ${f(rr * 0.91)} 0 0 1 ${P(o1)} Q${P(tip)} ${P(i1)} ` +
            `A${f(rr * 0.6)} ${f(rr * 0.6)} 0 0 0 ${P(i0)} Q${P(back)} ${P(o0)} Z`;
          s += path(slot, '#0C0D0F', ` stroke="${shade(color, -0.55)}" stroke-width="0.35" stroke-linejoin="round"`);
          // yuvanın içinden görünen fren diski ve yuvanın ışık alan kenarı
          s += stroke(`M${P(pt(cx, cy, rr * 0.74, a0 + 4))} A${f(rr * 0.74)} ${f(rr * 0.74)} 0 0 1 ${P(pt(cx, cy, rr * 0.74, a1 - 4))}`, '#3A3C40', 0.9, ' stroke-opacity="0.8"');
          s += stroke(`M${P(i0)} A${f(rr * 0.68)} ${f(rr * 0.68)} 0 0 1 ${P(i1)}`, '#fff', 0.35, ' stroke-opacity="0.6"');
        }
        s += circle(cx, cy, rr * 0.2, 'url(#lip)', ` stroke="${shade(color, -0.4)}" stroke-width="0.3"`);
        s += circle(cx, cy, rr * 0.15, '#E9EBEE', ' stroke="#8C9096" stroke-width="0.25"');
        // parodi amblem: dört köşeli pusula yıldızı
        const st = [];
        for (let i = 0; i < 8; i++) { const q = pt(cx, cy, i % 2 ? rr * 0.035 : rr * 0.12, -90 + i * 45); st.push(P(q)); }
        s += `<polygon points="${st.join(' ')}" fill="#5E636A"/>`;
        return s;
      }
      case 'rr': // yedi geniş, parlak kol
        for (let i = 0; i < 7; i++) spoke(-90 + i * 360 / 7, hub, 3.0, rr - 0.6, 6.4);
        break;
      case 'star5': // beş geniş kol, her kolun ortasında oluk (iki yüz), jant dudağına doğru açılır
        for (let i = 0; i < 5; i++) {
          const a = -90 + i * 72;
          spoke(a - 2.6, hub, 2.8, rr - 0.6, 5.4, a - 5.2); spoke(a + 2.6, hub, 2.8, rr - 0.6, 5.4, a + 5.2);
          s += stroke(`M${P(pt(cx, cy, hub * 1.05, a))} L${P(pt(cx, cy, rr - 1, a))}`, shade(color, -0.6), 0.45);
          s += stroke(`M${P(pt(cx, cy, hub * 1.1, a + 1.6))} L${P(pt(cx, cy, rr - 1.2, a + 2.4))}`, '#fff', 0.3, ' stroke-opacity="0.45"');
        }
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
    defs += rad('monoG', [[0, '#FBFBFC'], [0.45, '#DADDE1'], [0.8, '#A9AEB5'], [1, '#7C8188']], { fx: 0.4, fy: 0.62, cx: 0.5, cy: 0.5, r: 0.62 });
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

  // Reync Rovır Sport (2023, 3. kasa): 4,95 m lüks SUV, antrasit metalik, yüzen tavan (bütün direkler siyah), gömme kapı
  // kolları, çamurlukta yatay solungaç, 22" beş çift kollu iki renk jant. Ölçüler bir galeri ilanının hafif açılı yan
  // fotoğrafından (tekerlerden 4 noktayla perspektif düzeltildi): aks mesafesi 299,7 cm, lastik çapı 78,6 cm.
  CARS.reync_sport = () => {
    const m = rectMap({ rear: 82, wb: 299.7, fr: 1.0, ff: 1.05, h0: 200, hs: 1 }), d = m.d;
    return draw({
      L: m.X(357), top: m.Y(173), color: '#4A4846', shoulder: m.Y(128), sill: m.Y(33),
      rim: 'twin5', rimColor: '#C9CCD0', caliper: '#2A2C30', trim: 'black', gap: 4.4,
      wheels: [{ x: m.X(0), r: 40.5, rr: 29.6 }, { x: m.X(299.7), r: 40.5, rr: 29.6 }],
      body: d('M-62 40 L-76 47 L-80 60 L-80 82 L-82 100 Q-81 120 -77 130 L-72 138 Q-62 152 -50 160 Q-40 166 -26 168 L0 170 ' +
        'L148 174 Q158 173 166 168 L228 126 L248 121 Q300 117 326 111 Q342 105 350 96 L355 86 L357 72 L356 45 Q354 34 346 32 ' +
        'L250 33 L50 33 L-40 38 Z'),
      glass: [
        d('M-68 137 Q-58 152 -42 161 L-20 165 L28 167.5 L8 133 Z'),
        d('M16 133 L37 168.5 L102 170.5 L104 131 Z'),
        d('M112 130 L111 171 L148 171.5 Q157 170.5 164 166 L218 128 Z')],
      paint2:
        // antrasit metalik: üstte gökyüzü, kapılarda vitrinin sıcak yansıması, altta koyu
        path(d('M-80 126 Q120 134 350 100 L352 106 Q120 140 -80 132 Z'), '#E8EAEE', ' opacity="0.45" filter="url(#b2)"') +
        path(d('M-40 100 Q100 96 240 92 L240 104 Q100 108 -40 112 Z'), '#C8A888', ' opacity="0.22" filter="url(#b2)"') +
        path(d('M-82 40 L356 34 L356 60 L-82 64 Z'), '#1A1918', ' opacity="0.35" filter="url(#b2)"') +
        path(d('M228 122 Q290 116 340 104 L342 110 Q290 122 230 128 Z'), '#fff', ' opacity="0.35" filter="url(#b1)"'),
      lower:
        // kapı altında ince krom çıta ve siyah marşpiyel, arka tamponda gümüş koruma
        path(d('M44 33 L258 33.5 L258 40 L44 39.5 Z'), 'url(#trimBlack)') +
        chromeLine(d('M46 41 L256 41.5'), 0.9) +
        chromeLine(d('M-80 66 Q-76 58 -68 54'), 1.2),
      seams: [
        d('M8 132 Q12 110 6 88'),
        d('M108 130 L110 36'),
        d('M228 125 Q233 80 226 36'),
        d('M230 123 Q296 117 350 97'),
        d('M-54 158 Q-76 142 -80 118')],
      details:
        // yüzen tavan: C ve B direği siyah parlak, tavanın altında ince siyah bant
        blackPart(d('M8 133 L16 133 L37 168.5 L28 168 Z')) +
        blackPart(d('M104 131 L112 130 L111 171 L102 170.5 Z')) +
        blackPart(d('M-42 161 Q-30 166 -20 166.5 L148 172 L148 174 L0 170 L-26 168 Q-38 165 -44 162 Z')) +
        // arka rüzgârlık, stop (ince yatay LED)
        path(d('M-50 160 L-26 168 L-26 170 L-54 162 Z'), '#1A1B1E') +
        tail(d('M-80 124 L-60 121 Q-56 123 -57 127 L-79 131 Q-81 128 -80 124 Z')) +
        stroke(d('M-79 126 L-61 123.5'), '#FFB0A0', 0.7, ' stroke-opacity="0.85" filter="url(#b1)"') +
        tail(d('M-81 70 L-77 70 L-77 73 L-81 73 Z')) +
        // ince far, ön tampon köşe girişi, çamurluk solungacı
        path(d('M326 104 Q340 104 352 97 L354 91 Q340 98 328 100 Z'), '#0B0D12', ' stroke="#555" stroke-width="0.3"') +
        head(d('M332 102 Q342 101 351 96 L352 93 Q342 98 333 99.5 Z')) +
        drl(d('M334 101 L350 95')) +
        blackPart(d('M352 50 L357 50 L357 72 L353 71 Q351 60 352 50 Z')) +
        blackPart(d('M332 33 L352 34 Q352 40 346 42 L332 41 Z')) +
        blackPart(d('M236 98 L264 104 L267 101.5 L244 95.5 Z')) +
        blackPart(d('M-80 48 L-62 41 L-40 39 L-40 43 L-62 45 L-79 52 Z')) +
        // depo kapağı, siyah ayna, gömme kapı kolları
        stroke(d('M-37 103 Q-38 118 -32 119 L-12 119 Q-9 118 -9 110 L-10 103 Q-11 100 -16 100 L-32 100 Q-37 100 -37 103 Z'), '#000', 0.35, ' stroke-opacity="0.35"') +
        path(d('M184 126 L200 128 L200 132 L186 133 Z'), '#141518') +
        blackPart(d('M178 128 Q177 140 186 142 L200 140 Q205 133 201 125 L192 122 Q180 122 178 128 Z')) +
        handle(m.X(22), m.Y(115.5), 22, false) + handle(m.X(128), m.Y(111.5), 22, false),
      gleams: [d('M-30 169 L148 173'), d('M-78 128 Q120 134 348 99'), d('M230 122 L340 104')],
    });
  };

  // BMV Z4 (2025): 4,32 m iki kişilik üstü açık roadster, mor metalik, kumaş tavan katlı (koltuk başlıkları ve koruma
  // çemberleri görünür), kısa arka ördek kuyruğu, kapı önünde solungaç, 19" siyah çift kollu jant, mavi kaliper.
  // Ölçüler bir galeri ilanının yan fotoğrafından (1,3° eğik zemin düzeltildi, çıkıntılar fotoğraftaki gibi uzatılmadan): aks mesafesi 448 px = 247 cm.
  CARS.bmv_z4 = () => {
    const m = photoMap({ rw: 185, fw: 633, wb: 247, x0: 30, stretch: 1.0, gy: 396 }), d = m.d;
    return draw({
      L: m.X(760), top: m.Y(158), color: '#3E2052', shoulder: m.Y(250), sill: m.Y(358),
      rim: 'twin5', rimColor: '#26282C', caliper: '#2A62D8', trim: 'black', gap: 3.2,
      wheels: [{ x: m.X(185), r: 33.2, rr: 24.6 }, { x: m.X(633), r: 33.2, rr: 24.6 }],
      behind:
        // koltuk başlıkları ve arkalarındaki koruma çemberleri (kabinin içinden yükselir)
        [228, 266].map(x => path(d(`M${x} 214 L${x + 2} 186 Q${x + 4} 178 ${x + 14} 178 L${x + 22} 180 Q${x + 28} 184 ${x + 27} 194 L${x + 24} 214 Z`), '#16171A', ' stroke="#000" stroke-width="0.3"') +
          path(d(`M${x + 6} 186 Q${x + 14} 182 ${x + 22} 186 L${x + 21} 200 L${x + 7} 200 Z`), '#2A2C30')).join('') +
        path(d('M296 216 L300 200 Q304 194 314 196 L322 222 Z'), '#1A1B1E') +                                    // direksiyon simidi üstü
        path(d('M310 214 Q380 206 440 222 L440 236 L310 236 Z'), '#0E0F11'),                                       // kabin içi
      body: d('M62 354 L40 346 L31 326 L30 292 L33 270 L40 252 L44 238 L52 224 L46 216 Q50 210 64 208 L140 204 Q200 204 236 210 ' +
        'L300 226 Q380 230 440 230 L505 229 Q570 232 620 238 Q670 245 706 256 Q734 266 746 284 L758 304 L761 320 L757 346 Q750 361 730 364 ' +
        'L580 363 L255 366 L120 358 Z'),
      glass: [d('M362 166 L372 163 L505 226 L488 229 Z')],
      paint2:
        // derin mor metalik: üst yüzeyde stüdyo tavanının geniş beyaz yansıması, kapıda mor parlama, altta koyu
        path('M-20 -200 L600 -200 L600 10 L-20 10 Z', '#0A0412', ' opacity="0.18"') +
        path(d('M50 212 Q300 222 500 232 L704 258 L700 266 Q500 244 300 238 Q150 232 52 226 Z'), '#E8E0F4', ' opacity="0.55" filter="url(#b2)"') +
        path(d('M100 240 Q300 236 520 262 L520 272 Q300 250 100 252 Z'), '#B892E0', ' opacity="0.28" filter="url(#b2)"') +
        path(d('M290 270 Q400 262 500 276 L500 284 Q400 274 290 280 Z'), '#fff', ' opacity="0.18" filter="url(#b2)"') +
        path(d('M560 236 Q650 248 704 262 L700 270 Q640 254 560 246 Z'), '#fff', ' opacity="0.3" filter="url(#b1)"'),
      lower:
        path(d('M255 352 L572 348 L572 362 L255 365 Z'), 'url(#trimBlack)') +
        stroke(d('M262 330 Q420 322 560 318'), '#000', 0.6, ' stroke-opacity="0.3"'),
      seams: [
        d('M270 236 Q276 300 262 362'),
        d('M505 230 Q512 290 500 350'),
        d('M505 230 Q610 238 704 258'),
        d('M48 214 L140 212')],
      details:
        // ön cam çerçevesi (siyah), ayna
        blackPart(d('M356 160 L368 157 L512 226 L500 229 Z')) +
        path(d('M424 218 L446 220 L440 230 Z'), '#141518') +
        blackPart(d('M418 206 Q420 200 432 200 L446 204 Q450 210 446 218 L428 220 Q418 216 418 206 Z')) +
        // depo kapağı, kapı kolu
        stroke(d('M215 232 L248 232 L248 254 L215 254 Z'), '#000', 0.35, ' stroke-opacity="0.35"') +
        handle(m.X(292), m.Y(258), 20, false) + chromeLine(d('M294 256 L326 255'), 0.5) +
        // kapı önündeki solungaç (iki kanatlı, siyah) ve "M" rozeti
        blackPart(d('M514 268 L536 266 L526 296 L506 312 L502 306 L518 290 Z')) +
        stroke(d('M512 282 L530 280'), '#55585D', 0.7) +
        // ince stop, arka difüzör ve egzoz
        tail(d('M42 236 L110 234 Q116 238 112 244 L48 252 Q40 246 42 236 Z')) +
        stroke(d('M48 240 L106 238'), '#FFB0A0', 0.8, ' stroke-opacity="0.9" filter="url(#b1)"') +
        blackPart(d('M32 330 L120 342 L120 358 L62 354 L40 346 Z')) +
        // far ve ön tampon
        path(d('M700 262 Q732 270 756 290 L759 302 Q732 292 704 276 Z'), '#0B0D12', ' stroke="#000" stroke-width="0.3"') +
        head(d('M710 268 Q734 276 752 291 L754 296 Q732 286 712 274 Z')) +
        drl(d('M716 274 Q738 282 754 297')) +
        blackPart(d('M734 320 L759 318 L757 344 L738 346 Q730 334 734 320 Z')) +
        blackPart(d('M650 357 L755 349 Q750 361 730 364 L650 363 Z')),
      gleams: [d('M64 209 L230 208'), d('M505 230 Q610 236 700 256'), d('M300 234 L440 236')],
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

  // Ferari F12 Berlineta (2013): 4,62 m önden motorlu V12 kupe, kırmızı, uzun kaput, kısa arka çıkıntı, fastback tavan ve
  // arka camın iki yanından inen kanal, ön çamurlukta kaputtan yana akan hava köprüsü, 20" kalın beş çift kollu gümüş jant,
  // kırmızı kaliper. Çamurluktaki arma parodi: sarı kalkan üstünde siyah at nalı. Ölçüler bir galeri ilanının yan
  // fotoğrafından (aynalanmış, 0,55° eğik zemin düzeltildi): aks mesafesi 624 px = 272 cm.
  CARS.ferari_f12 = () => {
    const m = photoMap({ rw: 312, fw: 936, wb: 272, x0: 113, stretch: 1.175, gy: 753 }), d = m.d;
    return draw({
      L: m.X(1107), top: m.Y(460), color: '#C8141E', shoulder: m.Y(574), sill: m.Y(702),
      rim: 'star5', rimColor: '#CDD1D6', caliper: '#D81E28', trim: 'black', gap: 5,
      glassStops: [[0, '#B4BCC4'], [0.35, '#7E8892'], [0.7, '#424A53'], [1, '#22282F']],
      wheels: [{ x: m.X(312), r: 35, rr: 27.2 }, { x: m.X(936), r: 35, rr: 27.2 }],
      body: d('M127 535 L160 527 Q230 514 300 495 Q360 477 420 467 Q480 459 530 461 Q585 466 630 487 L700 520 Q718 530 735 540 ' +
        'Q800 542 890 550 Q990 566 1050 592 Q1092 612 1105 632 L1103 660 Q1101 685 1107 700 L1103 713 L1040 716 L735 715 L380 713 ' +
        'L238 708 L162 690 L115 656 L113 625 Q116 595 128 565 L133 548 Z'),
      glass: [
        d('M327 503 Q380 486 438 481 L438 540 Q385 524 327 503 Z'),
        d('M443 481 Q500 477 550 486 Q590 500 622 516 L620 546 L443 540 Z'),
        d('M636 503 L700 524 L727 539 L676 541 Q652 532 636 516 Z')],
      paint2:
        // parlak kırmızı: omuz üstü ve kaput gökyüzünü pembe yansıtır, kapı altı koyu iç bükey (yan oyuk)
        path('M-20 -200 L560 -200 L560 10 L-20 10 Z', '#3A0006', ' opacity="0.12"') +
        path(d('M140 544 Q420 546 740 566 L740 581 Q420 570 140 566 Z'), '#FF9C9C', ' opacity="0.3" filter="url(#b2)"') +
        path(d('M380 590 Q560 596 760 604 L760 690 Q560 684 380 680 Z'), '#2A0004', ' opacity="0.28" filter="url(#b2)"') +
        path(d('M738 542 Q900 548 1050 594 L1044 604 Q900 562 738 554 Z'), '#FFE4E4', ' opacity="0.42" filter="url(#b1)"') +
        path(d('M160 528 Q240 512 330 492 L336 500 Q250 520 166 538 Z'), '#FFD6D6', ' opacity="0.35" filter="url(#b1)"') +
        // arka çamurluk kası: üstte açık, altında keskin gölge
        path(d('M136 560 Q190 574 248 590 L248 604 Q190 586 136 574 Z'), '#2A0004', ' opacity="0.25" filter="url(#b2)"') +
        // ön çamurluktaki hava köprüsünün içi (koyu kanal)
        path(d('M752 606 Q792 590 832 584 L824 602 Q792 612 760 622 Z'), '#1A0003', ' opacity="0.55" filter="url(#b1)"'),
      lower:
        // marşpiyelin üstündeki ışık çizgisi ve altındaki siyah kenar
        stroke(d('M440 703 Q600 705 760 707'), '#FFB4B4', 0.9, ' stroke-opacity="0.55" filter="url(#b1)"') +
        path(d('M380 709 L735 711 L735 715 L380 713 Z'), 'url(#trimBlack)'),
      seams: [
        d('M443 540 Q426 552 421 576 Q418 640 424 709'),
        d('M716 552 Q721 620 713 709'),
        d('M166 536 Q240 529 312 521'),
        d('M748 610 Q800 585 860 563 Q900 551 940 549')],
      details:
        // ön camın yandan görünen ucu gökyüzünü yansıtır; B direği (camların arası) ve ayna: gövde renginde kapak, siyah alt
        path(d('M636 503 L700 524 L727 539 L676 541 Q652 532 636 516 Z'), '#E4E9EE', ' opacity="0.5"') +
        blackPart(d('M437 481 L444 481 L444 540 L437 540 Z')) +
        path(d('M612 552 Q640 548 672 552 L666 566 Q640 570 616 568 Z'), '#1A0003', ' opacity="0.35" filter="url(#b2)"') +
        path(d('M640 544 L658 544 L654 556 L644 556 Z'), '#0C0D0F') +
        paintPart(d('M621 524 Q624 514 640 513 L668 517 Q681 522 678 533 L672 542 Q650 547 626 543 Z')) +
        blackPart(d('M626 538 Q650 542 672 539 L670 545 Q650 548 628 545 Z')) +
        // gömme kapı kolu
        handle(m.X(426), m.Y(573), 13, false) +
        // arka stop (yandan görünen yuvarlak lamba), arka difüzör ve krom egzoz ucu
        tail(d('M128 553 Q139 548 146 556 L146 592 Q140 600 131 595 Q126 574 128 553 Z')) +
        stroke(d('M133 558 L133 590'), '#FFC0B0', 0.7, ' stroke-opacity="0.8" filter="url(#b1)"') +
        blackPart(d('M114 652 L162 688 L226 700 L228 711 L160 707 L122 690 Q112 676 114 652 Z')) +
        circle(m.X(118), m.Y(672), 3, 'url(#chrome)', ' stroke="#222" stroke-width="0.3"') + circle(m.X(118), m.Y(672), 1.8, '#111') +
        // far (kaputun ucunda geriye çekik), gündüz farı ve ön tamponun yan hava girişi
        path(d('M998 576 Q1042 586 1082 606 L1078 614 Q1038 597 996 586 Z'), '#0B0D12', ' stroke="#000" stroke-width="0.3"') +
        head(d('M1006 580 Q1042 589 1076 607 L1074 611 Q1040 595 1004 585 Z')) +
        drl(d('M1000 588 Q1040 598 1080 616')) +
        blackPart(d('M1062 672 Q1084 668 1104 670 L1105 698 L1068 701 Q1058 690 1062 672 Z')) +
        // çamurluk arması (parodi): sarı kalkan, siyah at nalı
        path(d('M735 557 L753 557 L753 570 Q753 578 744 581 Q735 578 735 570 Z'), '#F2C21A', ' stroke="#1A1200" stroke-width="0.35"') +
        stroke(d('M740 575 L740 567 Q740 562 744 562 Q748 562 748 567 L748 575'), '#111', 0.9, ' stroke-linecap="round"'),
      gleams: [d('M410 471 Q480 466 560 470'), d('M168 528 Q260 508 330 494'), d('M760 544 Q900 551 1040 590'), d('M150 546 Q420 548 730 566')],
    });
  };

  // Sansiker 75 (parodi marka): 23 m flybridge motoryat, beyaz tekne, gövdede uzun koyu cam bandı, salon ve flybridge,
  // sert tavanda iki radar kubbesi, kıçta Türk bayrağı, baş güvertede minderler. Adı "TİK TAK". Su üstünde, köpüklü iz
  // bırakarak gider (önü sağa). Çizim bir ilan fotoğrafından esinlenildi, birebir değil; koordinatlar fotoğraf pikseli.
  function yacht() {
    const sea = '#1F7F9A';
    let defs = lin('yHull', [[0, '#FFFFFF'], [0.5, '#F1F4F7'], [1, '#C3CDD6']], { user: true, y1: 268, y2: 372 }) +
      lin('yHouse', [[0, '#FFFFFF'], [0.6, '#F2F5F8'], [1, '#D5DCE2']], { user: true, y1: 140, y2: 284 }) +
      lin('yGlass', [[0, '#3C5566'], [0.35, '#1B2A35'], [1, '#0C141B']]) +
      lin('yTan', [[0, '#DDBB8C'], [1, '#B08454']]) +
      lin('yShade', [[0, '#5C6872'], [1, '#2C343B']]) +
      rad('ySea', [[0, sea, 0.95], [0.7, '#2A8FAA', 0.75], [1, '#3AA0B8', 0]]) +
      lin('yWater', [[0, '#2A8FAA', 0], [0.1, '#2A8FAA', 0.95], [0.85, '#23879F', 0.95], [1, '#2A8FAA', 0]], { user: true, x1: 0, x2: 830 }) +
      rad('yDome', [[0, '#FFFFFF'], [0.8, '#E4E8EC'], [1, '#B7C0C8']], { cx: 0.4, cy: 0.35, r: 0.7 });
    const fr = 'filterUnits="userSpaceOnUse" x="-100" y="0" width="1100" height="500"';
    defs += `<filter id="yb1" ${fr}><feGaussianBlur stdDeviation="0.8"/></filter><filter id="yb2" ${fr}><feGaussianBlur stdDeviation="2.4"/></filter>` +
      `<filter id="yb3" ${fr}><feGaussianBlur stdDeviation="6"/></filter>`;
    const glassD = ['M194 246 L214 235 Q300 238 330 244 L412 260 L394 274 L194 274 Z', 'M314 229 Q380 230 430 236 L484 260 L440 260 Q380 244 314 240 Z',
      'M446 220 Q474 221 494 230 L530 253 Q520 258 500 258 L486 262 Z', 'M254 318 L600 316 L588 338 L262 349 Z', 'M620 318 L684 316 L676 330 L626 334 Z',
      'M106 300 L172 300 L170 309 L108 309 Z'];
    glassD.forEach((g, i) => { defs += `<clipPath id="yg${i}"><path d="${g}"/></clipPath>`; });
    let s = '';
    // deniz lekesi ve gölge
    s += `<ellipse cx="410" cy="364" rx="440" ry="30" fill="url(#ySea)"/>`;
    s += `<ellipse cx="420" cy="370" rx="360" ry="10" fill="#0A3A4C" opacity="0.45" filter="url(#yb3)"/>`;
    // sert tavan, radar kubbeleri, antenler ve dikmeler (gövdenin arkasında kalan kısımlar önce)
    s += stroke('M250 141 L258 104', '#9AA3AB', 1.2) + stroke('M262 140 L272 112', '#9AA3AB', 1.2);
    s += path('M198 128 L208 128 L208 142 L198 142 Z', '#C9CED3');
    s += path('M174 142 Q174 120 188 119 Q202 120 202 142 Z', 'url(#yDome)', ' stroke="#9AA3AB" stroke-width="0.5"') +
      path('M206 142 Q206 121 220 120 Q234 121 234 142 Z', 'url(#yDome)', ' stroke="#9AA3AB" stroke-width="0.5"');
    s += stroke('M168 154 L178 204', '#7A848D', 4) + stroke('M168 154 L178 204', '#E8ECEF', 2.4) +
      stroke('M184 154 L192 204', '#7A848D', 4) + stroke('M184 154 L192 204', '#E8ECEF', 2.4) +
      stroke('M348 150 Q330 176 272 204', '#7A848D', 4.5) + stroke('M348 150 Q330 176 272 204', '#EEF1F4', 3);
    s += path('M142 148 Q146 143 160 143 L368 140 Q378 141 372 147 L156 154 Q142 154 142 148 Z', '#F6F8FA', ' stroke="#8A939C" stroke-width="0.6"') +
      path('M152 152 L370 146 L366 150 L158 156 Z', '#5A636C');
    // Türk bayrağı (kıçta)
    s += stroke('M64 290 L60 236', '#B9C0C7', 1.5);
    s += path('M60 236 Q72 233 84 237 L84 252 Q72 248 60 251 Z', '#E30A17');
    s += circle(68.5, 243.5, 4.2, '#fff') + circle(69.8, 243.4, 3.4, '#E30A17');
    s += `<polygon points="${[0, 1, 2, 3, 4].map(i => { const a = (i * 144 - 90) * Math.PI / 180; return f(75 + 1.9 * Math.cos(a)) + ',' + f(243.5 + 1.9 * Math.sin(a)); }).join(' ')}" fill="#fff"/>`;
    // flybridge: alçak duvar, arkadaki kıvrık kanat, minderler, rüzgârlık
    s += path('M150 213 L150 204 Q154 198 166 198 L360 200 L420 200 Q440 202 452 212 Z', 'url(#yHouse)', ' stroke="#9AA3AB" stroke-width="0.5"');
    s += path('M196 192 Q200 186 212 187 L252 192 L250 200 L198 199 Z', 'url(#yTan)') + path('M262 192 L330 194 Q338 196 336 202 L262 200 Z', 'url(#yTan)');
    s += path('M352 186 Q372 180 398 184 L426 198 L360 199 Z', '#59636C', ' opacity="0.8" stroke="#C9CED3" stroke-width="0.8"');
    s += path('M152 206 Q150 186 164 180 Q176 177 188 186 L234 204 Z', 'url(#yHouse)', ' stroke="#8A939C" stroke-width="0.6"');
    // ana güverte üstü (salon) ve flybridge güvertesinin kıça uzanan saçağı
    s += path('M108 219 Q112 213 130 213 L430 210 Q470 212 492 223 L534 247 Q548 258 562 270 L562 278 L193 284 L193 228 L116 227 Q106 226 108 219 Z',
      'url(#yHouse)', ' stroke="#9AA3AB" stroke-width="0.6"');
    s += stroke('M112 216 L430 211 Q470 213 492 224', '#fff', 1.4);
    // kıç kokpiti: saçağın altında gölge, salon kapısı, taba minder
    s += path('M108 227 L193 228 L193 284 L64 290 L70 262 Q80 236 108 227 Z', 'url(#yShade)', ' opacity="0.6"');
    s += path('M176 232 L192 232 L192 282 L176 282 Z', '#18232C') + path('M118 266 L172 266 L172 276 L116 278 Z', 'url(#yTan)');
    // tekne gövdesi
    s += path('M64 290 L300 284 Q560 280 740 274 L792 268 Q790 296 762 324 Q732 348 690 356 L520 371 Q380 368 250 358 L50 340 Z', 'url(#yHull)',
      ' stroke="#8A939C" stroke-width="0.6"');
    s += path('M54 326 Q400 320 772 292 Q760 320 736 340 L690 356 L520 371 L250 358 L50 340 Z', '#0F2A40', ' opacity="0.1"');
    s += stroke('M56 324 Q400 318 770 292', '#AAB4BD', 1, ' stroke-opacity="0.7"');
    s += stroke('M66 289 L300 283 Q560 279 790 268', '#fff', 1.5) + stroke('M64 294 L300 288 Q560 284 788 274', '#8A939C', 1.2);
    s += path('M52 336 L250 353 Q380 363 520 366 L690 351 L694 356 L520 371 Q380 368 250 358 L50 340 Z', '#2B3036');
    s += path('M30 338 L52 338 L52 345 L34 345 Z', '#A87A4E', ' stroke="#6A4A2A" stroke-width="0.4"');
    // camlar: salon, üst cam, ön cam, gövde cam bandı, kıç lomboz; içlerinde gök yansıması
    glassD.forEach((g, i) => {
      s += path(g, 'url(#yGlass)', ' stroke="#0B1117" stroke-width="0.8"');
      s += `<g clip-path="url(#yg${i})">` + path('M200 200 L260 200 L200 360 L140 360 Z', '#fff', ' opacity="0.12"') +
        path('M420 200 L470 200 L410 360 L360 360 Z', '#fff', ' opacity="0.1"') + path('M560 200 L600 200 L560 360 L520 360 Z', '#fff', ' opacity="0.08"') + '</g>';
    });
    s += circle(98, 322, 3.2, '#1B2A35', ' stroke="#9AA3AB" stroke-width="0.6"');
    s += `<text x="560" y="310" font-family="Liberation Sans, Arial" font-size="9" font-weight="bold" font-style="italic" letter-spacing="1" fill="#3A4048">TİK TAK</text>`;
    // korkuluklar ve dikmeleri, baş güverte minderleri, çapa
    s += stroke('M70 280 L193 278', '#C9D0D6', 1.1);
    s += stroke('M196 276 L560 272 L790 266', '#C9D0D6', 1.2);
    for (let x = 206; x <= 780; x += 24) {
      const yr = x <= 560 ? 276 - (x - 196) * 4 / 364 : 272 - (x - 560) * 6 / 230;
      s += stroke(`M${f(x)} ${f(yr)} L${f(x)} ${f(yr + 8)}`, '#B9C0C7', 0.9);
    }
    s += path('M548 262 Q560 258 572 262 L574 274 L548 276 Z', 'url(#yTan)') + path('M600 266 L670 264 L672 270 L600 272 Z', 'url(#yTan)');
    s += path('M780 279 L790 279 L788 288 L782 288 Z', '#4A5058');
    // su: teknenin altı suya gömülür; su çizgisinde köpük, kıçta iz, başta kabaran dalga
    const wl = 'M0 362 Q120 352 250 355 Q380 362 520 364 Q640 360 700 350 Q740 344 780 348 L830 356';
    s += path(wl + ' L830 362 Q410 410 0 370 Z', 'url(#yWater)');
    s += stroke(wl, '#fff', 4, ' stroke-opacity="0.9" filter="url(#yb1)"') + stroke(wl, '#fff', 10, ' stroke-opacity="0.35" filter="url(#yb2)"');
    s += path('M40 344 Q250 366 520 374 Q640 370 700 356 L700 366 Q600 384 500 384 Q250 378 40 354 Z', '#fff', ' opacity="0.85" filter="url(#yb2)"');
    s += path('M64 340 Q20 344 0 356 Q10 366 40 360 Q64 352 74 346 Z', '#fff', ' opacity="0.9" filter="url(#yb2)"');
    s += stroke('M50 354 Q20 362 0 372', '#fff', 3, ' stroke-opacity="0.6" filter="url(#yb1)"') + stroke('M90 360 Q40 372 6 384', '#fff', 2, ' stroke-opacity="0.45" filter="url(#yb1)"');
    s += path('M690 352 Q720 344 760 330 Q752 344 730 356 Q710 364 690 362 Z', '#fff', ' opacity="0.85" filter="url(#yb2)"');
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}"><defs>${defs}</defs>` +
      `<g transform="translate(40 50) scale(1.17) translate(-30 -100)">${s}</g></svg>`;
  }
  CARS.sansiker_75 = yacht;

  // Ağustos AV109 (parodi marka): çift motorlu hafif helikopter, kırmızı gövde, beyaz motor kaportası, gövdeden kuyruğa
  // uzanan iki beyaz şerit, dört kanatlı ana rotor, kırmızı-beyaz çizgili kuyruk rotoru, kuyrukta Türk bayrağı, tescil
  // "TC-SAT". Helipatta durur (önü sağa). Tuval pikseliyle elle çizildi; bir ilan fotoğrafından esinlenildi, birebir değil.
  function heli() {
    let defs = lin('hRed', [[0, '#F0505A'], [0.25, '#D61E2A'], [0.65, '#A80F1A'], [1, '#6E0710']], { user: true, y1: 170, y2: 346 }) +
      lin('hGlass', [[0, '#6E8496'], [0.4, '#2C3B48'], [1, '#121A22']]) +
      lin('hWhite', [[0, '#FFFFFF'], [1, '#C9CED3']], { user: true, y1: 168, y2: 204 }) +
      lin('hBlade', [[0, '#3A3D42'], [1, '#17181B']]) + rad('hTire', [[0, '#3A3B3E'], [0.7, '#1A1B1D'], [1, '#08090A']]);
    const fr = 'filterUnits="userSpaceOnUse" x="0" y="0" width="960" height="400"';
    defs += `<filter id="hb1" ${fr}><feGaussianBlur stdDeviation="0.8"/></filter><filter id="hb2" ${fr}><feGaussianBlur stdDeviation="2.5"/></filter>` +
      `<filter id="hb3" ${fr}><feGaussianBlur stdDeviation="7"/></filter>`;
    const body = 'M905 292 Q902 262 862 250 L840 242 L760 205 Q740 198 712 197 L600 196 L580 200 L470 204 Q430 208 400 220 L150 230 ' +
      'Q132 231 130 238 L130 246 Q140 250 160 250 L400 262 Q440 268 470 300 Q492 334 530 342 L770 345 Q860 341 892 318 Q906 306 905 292 Z';
    defs += `<clipPath id="hc"><path d="${body}"/></clipPath>`;
    let s = '';
    // helipat: koyu zemin, sarı çember, gölge
    s += `<ellipse cx="520" cy="388" rx="400" ry="12" fill="#4A5058" opacity="0.35"/>` +
      `<ellipse cx="520" cy="388" rx="330" ry="9" fill="none" stroke="#E8C040" stroke-width="2.5" opacity="0.8"/>`;
    s += `<ellipse cx="560" cy="386" rx="300" ry="8" fill="#000" opacity="0.45" filter="url(#hb3)"/>`;
    // kuyruk dikeyi (üstü beyaz, bayraklı), yatay dengeleyici ve uç plakası
    const fin = 'M146 228 L114 126 Q110 120 100 120 L88 122 Q84 126 86 134 L100 232 L104 246 L112 290 Q114 296 122 294 L132 290 L132 246 Z';
    s += path(fin, 'url(#hRed)', ' stroke="#4A0006" stroke-width="0.8"');
    s += path('M128 174 L114 126 Q110 120 100 120 L88 122 Q84 126 86 134 L92 174 Z', '#F6F7F8', ' stroke="#9AA3AB" stroke-width="0.5"');
    s += path('M94 136 L110 135 L111 147 L95 148 Z', '#E30A17') + circle(100.5, 141.5, 3.4, '#fff') + circle(101.5, 141.5, 2.8, '#E30A17') +
      `<polygon points="${[0, 1, 2, 3, 4].map(i => { const a = (i * 144 - 90) * Math.PI / 180; return f(106 + 1.5 * Math.cos(a)) + ',' + f(141.5 + 1.5 * Math.sin(a)); }).join(' ')}" fill="#fff"/>`;
    // gövde
    s += path(body, 'url(#hRed)', ' stroke="#4A0006" stroke-width="0.8"');
    s += `<g clip-path="url(#hc)">` +
      path('M420 210 Q620 200 860 252 L860 262 Q620 214 420 224 Z', '#fff', ' opacity="0.28" filter="url(#hb2)"') +
      path('M520 328 L780 332 L780 346 L520 346 Z', '#000', ' opacity="0.18" filter="url(#hb2)"') +
      // iki beyaz şerit: burnun altından kuyruğa
      stroke('M884 318 Q700 334 560 312 Q470 292 400 256 L140 240', '#fff', 3.2) +
      stroke('M866 328 Q700 342 560 324 Q470 304 408 266 L150 247', '#fff', 1.6) + '</g>';
    s += path('M150 240 L216 236 L218 244 L152 249 Z', '#8A0A14', ' stroke="#4A0006" stroke-width="0.6"') + path('M210 224 L222 224 L225 258 L213 258 Z', 'url(#hRed)', ' stroke="#4A0006" stroke-width="0.6"') +
      path('M211 224 L222 224 L223 236 L212 236 Z', '#fff');
    // motor kaportası (beyaz), hava girişi, egzoz
    s += path('M470 205 Q478 182 506 174 L592 172 Q614 174 622 198 Z', 'url(#hWhite)', ' stroke="#8A939C" stroke-width="0.6"');
    s += path('M592 180 Q606 178 612 194 L594 195 Z', '#1A1C20') + path('M474 198 Q478 188 490 186 L494 200 Z', '#2A2C30');
    // camlar: ön cam, pilot kapısı, iki yolcu camı; aradaki direkler
    const glass = ['M848 248 L764 208 Q748 202 730 202 L726 262 L790 262 Q830 258 848 248 Z', 'M716 204 L642 205 L642 262 L712 264 Z',
      'M626 206 L562 207 L558 262 L622 264 Z'];
    glass.forEach(g => { s += path(g, 'url(#hGlass)', ' stroke="#2A0004" stroke-width="1"'); });
    s += path('M838 244 L770 212 L758 222 L800 250 Z', '#fff', ' opacity="0.22"') + path('M700 208 L672 208 L656 260 L684 260 Z', '#fff', ' opacity="0.12"') +
      path('M612 210 L594 210 L578 260 L596 260 Z', '#fff', ' opacity="0.1"');
    // kapı çizgileri, tescil, burun kapağı, ışıklar
    s += stroke('M720 202 L718 340', '#4A0006', 1, ' stroke-opacity="0.6"') + stroke('M636 203 L634 342', '#4A0006', 1, ' stroke-opacity="0.6"') +
      stroke('M550 204 L548 342', '#4A0006', 1, ' stroke-opacity="0.6"') + stroke('M550 300 L634 302', '#4A0006', 0.8, ' stroke-opacity="0.4"');
    s += `<text x="404" y="250" font-family="Liberation Sans, Arial" font-size="12" font-weight="bold" fill="#fff">TC-SAT</text>`;
    s += path('M862 300 L884 298 L884 310 L864 312 Z', '#2A0004', ' opacity="0.7"') + circle(380, 224, 3, '#FF3030') + circle(96, 121, 2.5, '#fff');
    s += path('M640 345 L644 355 L648 345 Z', '#2A2C30') + path('M710 345 L712 353 L714 345 Z', '#2A2C30');
    // iniş takımı: ana teker yuvası (gövde renginde) ve burun tekeri
    s += path('M532 330 L594 330 L590 354 L538 354 Z', 'url(#hRed)', ' stroke="#4A0006" stroke-width="0.6"');
    s += path('M558 352 L570 352 L568 362 L560 362 Z', '#8A9098') + circle(564, 370, 16, 'url(#hTire)') + circle(564, 370, 7, '#C9CED3', ' stroke="#555" stroke-width="0.8"');
    s += path('M786 342 L796 342 L794 362 L788 362 Z', '#8A9098') + circle(791, 372, 13, 'url(#hTire)') + circle(791, 372, 5.5, '#C9CED3', ' stroke="#555" stroke-width="0.8"');
    // kuyruk rotoru: iki kanat (kırmızı-beyaz çizgili), göbek
    const tr = (a, len) => { const q = a * Math.PI / 180; return [f(100 + len * Math.cos(q)), f(234 + len * Math.sin(q))]; };
    for (const a of [-62, 118]) {
      const [x, y] = tr(a, 54);
      s += stroke(`M100 234 L${x} ${y}`, '#C8141E', 6, ' stroke-linecap="round"') + stroke(`M100 234 L${x} ${y}`, '#fff', 6, ' stroke-dasharray="7 7"');
    }
    s += circle(100, 234, 6, '#5A5E64', ' stroke="#222" stroke-width="0.8"');
    // ana rotor: direk, göbek, dört kanat (ikisi yandan uzun, ikisi açılı kısa)
    s += path('M540 152 L556 152 L558 174 L538 174 Z', '#6A7078');
    s += path('M548 149 L458 128 L452 133 L544 156 Z', 'url(#hBlade)') + path('M550 154 L644 174 L648 168 L552 148 Z', 'url(#hBlade)');
    s += path('M548 148 L162 156 L160 162 L548 157 Z', 'url(#hBlade)') + path('M548 148 L934 139 L936 145 L548 157 Z', 'url(#hBlade)');
    s += path('M162 156 L174 156 L173 162 L160 162 Z', '#F2C21A') + path('M922 139 L934 139 L936 145 L923 145 Z', '#F2C21A');
    s += `<ellipse cx="548" cy="152" rx="22" ry="7" fill="#3A3D42" stroke="#111" stroke-width="0.8"/>` +
      `<ellipse cx="548" cy="148" rx="10" ry="5" fill="#C9CED3" stroke="#555" stroke-width="0.6"/>`;
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}"><defs>${defs}</defs>${s}</svg>`;
  }
  CARS.agustos_av109 = heli;

  CARS.avdi_rs6 = () => {
    const m = rectMap({ rear: 108, wb: 292.6, fr: 1.0, ff: 1.0, h0: 200, hs: 1 }), d = m.d;
    return draw({
      L: m.X(378), top: m.Y(139.5), color: '#17181B', shoulder: m.Y(98), sill: m.Y(20),
      rim: 'twin5', rimColor: '#1C1D20', caliper: '#D81E28', trim: 'black', gap: 3.6,
      wheels: [{ x: m.X(0), r: 38.5, rr: 30 }, { x: m.X(292.6), r: 38.5, rr: 30 }],
      body: d('M-88 22 L-103 27 L-106 40 L-108 60 L-106 72 Q-104 82 -98 90 L-92 100 Q-80 116 -60 126 Q-45 134 -30 136 ' +
        'L50 139.5 L120 139 Q140 138 150 134 L240 92 L255 92 Q305 91 342 88 Q364 85 374 79 Q378 73 378 62 L378 38 Q375 26 369 20 Q362 15 350 14 ' +
        'L250 18 L40 19 L-60 20 Z'),
      glass: [
        d('M-88 103 Q-72 118 -50 128 Q-38 132 -30 132.5 L47 134 L22 100 Z'),
        d('M28 100 L53 134 L117 135 L118 99 Z'),
        d('M126 99 L125 135 L146 134.5 Q150 133 152 131 L222 98 Z')],
      paint2:
        // siyah boya: üstte gökyüzü, kapılarda galeri camının gri yansımaları, omuzda keskin ışık
        path(d('M-100 92 Q120 100 372 79 L373 83 Q120 106 -100 98 Z'), '#fff', ' opacity="0.35" filter="url(#b1)"') +
        path(d('M-80 74 Q120 78 300 68 L300 72 Q120 82 -80 78 Z'), '#8A9098', ' opacity="0.25" filter="url(#b1)"') +
        path(d('M-104 62 Q-80 50 -60 46 L-58 50 Q-80 56 -102 68 Z'), '#fff', ' opacity="0.3" filter="url(#b1)"'),
      lower:
        // kapı altında siyah parlak marşpiyel, arka difüzör
        path(d('M44 19 L250 18 L250 27 L44 28 Z'), 'url(#trimBlack)') +
        stroke(d('M48 29 L248 28'), '#fff', 0.5, ' stroke-opacity="0.35"'),
      seams: [
        d('M22 99 Q26 70 24 40'),
        d('M122 98 L122 22'),
        d('M238 92 Q242 60 238 22'),
        d('M240 92 Q310 91 372 79'),
        d('M-88 103 Q-104 86 -106 70')],
      details:
        // siyah tavan rayı ve rüzgârlık, C ve B direği
        blackPart(d('M-30 136 L120 139 L120 141.5 L-30 138.5 Z')) +
        path(d('M-48 133 L-24 137 L-24 139.5 L-52 135 Z'), '#0A0B0C') +
        blackPart(d('M22 100 L47 134 L53 134 L28 100 Z')) +
        blackPart(d('M118 99 L126 99 L125 135 L117 135 Z')) +
        // ok ucu gibi sivri stop
        tail(d('M-100 96 L-70 93 Q-66 91 -68 88 L-96 83 Q-102 86 -100 96 Z')) +
        stroke(d('M-98 92 L-71 91'), '#FFB0A0', 0.7, ' stroke-opacity="0.85" filter="url(#b1)"') +
        blackPart(d('M-106 40 L-90 30 L-70 26 L-70 32 L-90 36 L-105 46 Z')) +
        // far, ön tampon hava girişi
        path(d('M334 87 Q357 84 372 78 L375 69 Q355 76 335 79 Z'), '#0B0D12', ' stroke="#555" stroke-width="0.3"') +
        head(d('M338 85 Q357 82 371 77 L373 71 Q355 77 339 80 Z')) +
        drl(d('M340 83 Q357 80 370 76')) +
        blackPart(d('M361 21 L372 21 L377 48 L363 46 Q359 33 361 21 Z')) + blackPart(d('M352 55 L376 55 L377 62 L353 62 Z')) +
        // ayna ve kapı kolları
        blackPart(d('M198 96 Q196 106 204 108 L220 106 Q224 100 220 92 L208 90 Q199 90 198 96 Z')) +
        handle(m.X(32), m.Y(88), 22, false) + handle(m.X(140), m.Y(88), 22, false),
      gleams: [d('M-30 137.5 L120 140'), d('M-98 94 Q120 100 370 80'), d('M242 91 Q310 90 370 80')],
    });
  };

  CARS.mersedis_g63 = () => {
    const m = rectMap({ rear: 82, wb: 289, fr: 1.0, ff: 1.0, h0: 0, hs: 0.953 }), d = m.d;
    return draw({
      L: m.X(357), top: m.Y(207.5), color: '#0D0E10', shoulder: m.Y(126), sill: m.Y(50),
      rim: 'y', rimColor: '#0B0C0D', caliper: '#D81E28', trim: 'black', gap: 4,
      wheels: [{ x: m.X(0), r: 39.75, rr: 28 }, { x: m.X(289), r: 39.75, rr: 28 }],
      behind:
        // arka kapıda stepne kılıfı
        path(d('M-69 98 Q-80 102 -81.5 135 Q-80 168 -69 173 Z'), '#0C0D0F', ' stroke="#2A2C30" stroke-width="0.4"'),
      body: d('M-62 58 L-80 61 L-81 84 L-71 87 L-70 192 Q-69 200 -62 203 L-55 207.5 L190 207.5 Q196 207 197 201 ' +
        'L198 197 L224 137 L232 135 Q290 131.5 330 128.5 Q340 127 342 118 L343 76 L355 74 L357 62 Q356 47 350 43 L336 43 ' +
        'L330 50 L240 50 L60 50 L-40 52 Z'),
      glass: [
        d('M-52 190 Q-52 194 -48 194 L23 194 Q27 194 27 190 L27 142 Q27 138 23 138 L-48 138 Q-52 138 -52 142 Z'),
        d('M43 188 Q43 192 47 192 L106 192 Q110 192 110 188 L110 141 Q110 137 106 137 L47 137 Q43 137 43 141 Z'),
        d('M129 188 Q129 192 133 192 L186 192 Q192 192 195 186 L210 150 L208 138 L133 138 Q129 138 129 142 Z'),
        d('M-66 186 L-62 188 L-61 142 L-65 140 Z')],
      paint2:
        // siyah boya: üstte stüdyo ışığı, kapılarda beyaz duvarın yumuşak yansıması
        path(d('M-70 124 L342 122 L342 127 L-70 129 Z'), '#fff', ' opacity="0.28" filter="url(#b1)"') +
        path(d('M-60 96 L330 94 L330 104 L-60 106 Z'), '#B8BCC2', ' opacity="0.14" filter="url(#b2)"') +
        path(d('M232 133 Q290 130 336 127 L338 124 Q290 127 232 130 Z'), '#fff', ' opacity="0.4" filter="url(#b1)"'),
      lower:
        // marşpiyel (siyah basamak, krom çıta), basamak altından çıkan çift egzoz
        path(d('M55 41 L236 41 L238 50 L55 50 Z'), 'url(#trimBlack)') +
        chromeLine(d('M58 44.5 L234 44.5'), 1.1) +
        path(d('M66 36 L96 36 L96 41 L66 41 Z'), '#0A0A0B') +
        `<ellipse cx="${f(m.X(70))}" cy="${f(m.Y(38.5))}" rx="4" ry="2.4" fill="url(#chrome)"/>` +
        `<ellipse cx="${f(m.X(84))}" cy="${f(m.Y(38.5))}" rx="4" ry="2.4" fill="url(#chrome)"/>`,
      seams: [
        d('M30 196 L30 54'), d('M118 196 L118 52'), d('M122 196 L122 52'), d('M222 140 Q224 90 236 56'),
        d('M-70 126 L342 124'), d('M-70 87 L-40 87'), d('M58 87 L238 86'), d('M-70 192 L196 196')],
      details:
        // kapı camı çerçeveleri, darbe çıtaları, kapı kolları, menteşeler
        stroke(d('M-52 190 Q-52 194 -48 194 L23 194 Q27 194 27 190 L27 142 Q27 138 23 138 L-48 138 Q-52 138 -52 142 Z'), '#2E3034', 1.2) +
        stroke(d('M43 188 Q43 192 47 192 L106 192 Q110 192 110 188 L110 141 Q110 137 106 137 L47 137 Q43 137 43 141 Z'), '#2E3034', 1.2) +
        stroke(d('M129 188 Q129 192 133 192 L186 192 Q192 192 195 186 L210 150 L208 138 L133 138 Q129 138 129 142 Z'), '#2E3034', 1.2) +
        blackPart(d('M-40 108 L26 108 L26 111.5 L-40 111.5 Z')) + blackPart(d('M60 108 L116 108 L116 111.5 L60 111.5 Z')) +
        blackPart(d('M150 108 L218 108 L218 111.5 L150 111.5 Z')) + blackPart(d('M246 108 L334 107 L334 110.5 L246 111.5 Z')) +
        path(d('M36 107 L54 107 L54 111 L36 111 Z'), '#0E0F11', ' stroke="#3A3C40" stroke-width="0.4"') +
        path(d('M126 107 L144 107 L144 111 L126 111 Z'), '#0E0F11', ' stroke="#3A3C40" stroke-width="0.4"') +
        // çamurluk üstü sinyal ve ön yüzün kenarı (ızgara), arka stop
        path(d('M318 127.5 L336 126 Q339 128.5 336 131 L320 132 Z'), '#1E1F22', ' stroke="#888" stroke-width="0.4"') +
        path(d('M330 127.8 L336 127.3 L336 129.5 L330 130 Z'), 'url(#amber)') +
        blackPart(d('M342 80 L346 80 L346 117 L342 118 Z')) +
        blackPart(d('M343 50 L356 50 L356 60 L343 62 Z')) +
        tail(d('M-71.5 82 L-68.5 82 L-68.5 96 L-71.5 96 Z')) +
        // çamurluk kabartmaları (gövde renginde, üstte ışık)
        stroke(d('M-46 54 Q-42 100 0 102 Q44 100 56 54'), '#2C2E33', 3.2) +
        stroke(d('M236 54 Q244 102 289 103 Q330 102 342 64'), '#2C2E33', 3.2) +
        // siyah ayna
        blackPart(d('M190 136 Q189 152 196 155 L208 154 Q214 148 212 138 Z')) +
        handle(m.X(46), m.Y(117), 14, false) + handle(m.X(132), m.Y(117), 14, false),
      gleams: [d('M-55 207 L190 207'), d('M-70 126.5 L340 124.5'), d('M-44 101 Q0 104 50 96'), d('M238 100 Q289 105 336 96')],
    });
  };

  CARS.mersedis_s680 = () => {
    const m = photoMap({ rw: 454, fw: 1688, wb: 339.6, x0: 66, stretch: 1.18, gy: 1000 }), d = m.d;
    const split = 'L1830 712 L1800 705 L1700 695 L1600 682 L1500 668 L1450 660 L1400 651 L1300 648 L1100 645 L900 643 ' +
      'L600 641 L450 645 L350 648 L250 652 L150 657 L80 658';
    const splitLine = 'M80 658 L150 657 L250 652 L350 648 L450 645 L600 641 L900 643 L1100 645 L1300 648 L1400 651 ' +
      'L1450 660 L1500 668 L1600 682 L1700 695 L1800 705 L1826 711';
    const rearDoor = 'M607 513 Q700 501 800 497 L954 495 L961 624 L606 622 Z';
    const frontDoor = 'M993 496 L1060 497 Q1130 500 1182 513 Q1250 536 1298 570 Q1330 596 1347 623 L1031 628 Z';
    const quarter = 'M521 620 Q513 598 534 570 Q562 536 600 518 L600 620 Z';
    return draw({
      L: m.X(1934), top: m.Y(469), color: '#0D0E11', color2: '#B4A991', shoulder: m.Y(652), sill: m.Y(888),
      rim: 'mono', rimColor: '#D9DCE0', caliper: '#2A2C30', trim: 'chrome', gap: 3.6,
      wheels: [{ x: m.X(454), r: 34, rr: 27.4 }, { x: m.X(1688), r: 34, rr: 27.4 }],
      body: d('M96 626 Q100 619 112 617 L200 604 L262 592 L272 589 Q300 581 350 563 Q420 538 470 520 Q540 494 620 484 ' +
        'Q760 470 900 469 Q1040 470 1112 488 Q1180 506 1260 548 Q1330 588 1394 631 L1500 640 L1600 651 L1700 666 ' +
        'Q1800 686 1880 704 Q1910 712 1918 724 L1926 770 L1932 836 Q1934 870 1928 900 Q1920 910 1900 912 L1800 916 ' +
        'L1500 916 L1000 916 L600 914 L300 922 L200 908 Q120 896 90 882 Q74 870 70 850 L66 790 L72 760 L76 700 ' +
        'L80 664 Q84 640 96 626 Z'),
      glass: [d(quarter), d(rearDoor), d(frontDoor)],
      paint2:
        // üst renk (şampanya) iki renk sınırının üstünde, sınırda ince parlak kaplama çizgisi
        path(d('M30 420 L1980 420 L1980 700 L1860 712 ' + split + ' L30 660 Z'), 'url(#paint2)') +
        stroke(d(splitLine), '#E8DCC0', 0.55, ' stroke-opacity="0.9"') +
        stroke(d(splitLine), '#000', 0.3, ' stroke-opacity="0.5" transform="translate(0 0.45)"') +
        // siyah boyada caddenin ve binanın yumuşak yansıması, omuzda keskin ışık
        path(d('M120 668 Q700 655 1420 666 L1420 690 Q700 678 120 690 Z'), '#8FA0B4', ' opacity="0.16" filter="url(#b2)"') +
        path(d('M560 760 L1500 770 L1500 820 L560 812 Z'), '#7A8494', ' opacity="0.1" filter="url(#b2)"') +
        path(d('M84 720 Q200 740 330 790 L330 806 Q200 760 82 742 Z'), '#9AA6B4', ' opacity="0.12" filter="url(#b2)"') +
        // şampanya tavanda gök yansıması, bagajda ışık
        path(d('M620 474 Q900 462 1110 484 L1108 492 Q900 470 620 482 Z'), '#fff', ' opacity="0.35" filter="url(#b1)"') +
        path(d('M110 618 L270 593 L272 600 L112 624 Z'), '#fff', ' opacity="0.3" filter="url(#b1)"') +
        path(d('M1440 640 Q1700 662 1880 706 L1878 712 Q1700 670 1440 648 Z'), '#fff', ' opacity="0.3" filter="url(#b1)"'),
      lower:
        // kapı altında iki parça krom çıta, arka tamponda krom şerit
        chromeLine(d('M632 887 L1000 896'), 1.0) + chromeLine(d('M1008 897 L1504 905'), 1.0) +
        chromeLine(d('M116 850 Q170 862 238 872'), 1.0) +
        path(d('M600 905 L1500 909 L1500 916 L600 914 Z'), '#050506', ' opacity="0.6"'),
      seams: [
        d('M594 640 Q588 690 566 736'),
        d('M1003 640 L1012 896'),
        d('M1420 642 Q1433 700 1429 800 Q1426 860 1419 896'),
        d('M1394 632 L1500 640 L1600 651'),
        d('M94 628 Q180 640 270 600')],
      details:
        // C direği ile kapı camı arasında siyah bölme, gümüş B direği, krom cam çerçevesi ve bel çıtası
        path(d('M600 518 L607 513 L606 622 L600 620 Z'), '#0A0B0C') +
        chromePart(d('M954 496 L978 496 L1031 628 L961 627 Z')) +
        path(d('M968 497 L978 497 L1028 626 L1016 626 Z'), '#1A1C20', ' opacity="0.6"') +
        chromeLine(d('M491 624 Q496 596 520 566 Q556 524 612 506 Q700 495 800 492 L960 490 Q1060 490 1120 500 ' +
          'Q1200 518 1270 556 Q1320 586 1356 626'), 1.1) +
        chromeLine(d('M491 626 L1032 630 L1352 632'), 1.4) +
        // C direğinde amblem (parodi: krom kalkan içinde yıldız)
        path(d('M436 600 L468 600 L466 613 Q452 624 438 613 Z'), 'url(#chrome)', ' stroke="#555" stroke-width="0.25"') +
        path(d('M452 603 L454 609 L460 609 L455 613 L457 619 L452 615 L447 619 L449 613 L444 609 L450 609 Z'), '#3A3C40') +
        // depo kapağı (iki renk sınırına biner)
        stroke(d('M318 642 Q312 642 312 652 L312 678 Q312 688 322 688 L392 688 Q402 688 402 678 L402 652 Q402 642 392 642 Z'), '#000', 0.4, ' stroke-opacity="0.55"') +
        // ince stop (iki parça, bagajda devam eder)
        tail(d('M76 662 L130 660 Q182 662 212 674 L206 684 Q160 692 110 694 L78 692 Z')) +
        stroke(d('M84 671 L190 670'), '#FFB0A0', 0.7, ' stroke-opacity="0.85" filter="url(#b1)"') +
        stroke(d('M80 684 L150 686'), '#FF6A55', 0.5, ' stroke-opacity="0.7"') +
        // far: koyu yuva, iki krom halkalı mercek, altta ince gündüz farı
        path(d('M1806 712 Q1860 712 1912 726 L1920 762 Q1880 772 1830 760 Q1812 740 1806 712 Z'), '#0B0D12', ' stroke="#000" stroke-width="0.3"') +
        head(d('M1838 728 Q1858 726 1872 736 L1868 752 Q1850 754 1840 744 Z')) +
        head(d('M1876 734 Q1894 732 1908 740 L1906 756 Q1890 758 1878 750 Z')) +
        drl(d('M1816 722 Q1860 724 1914 738')) +
        // ön tamponda krom dikey çıta ve hava girişi, çamurlukta krom yazı
        chromeLine(d('M1912 836 Q1920 870 1914 904'), 1.1) +
        path(d('M1872 806 Q1900 790 1926 786 L1930 834 Q1906 840 1884 846 Q1872 830 1872 806 Z'), '#060708', ' stroke="#2A2C30" stroke-width="0.3"') +
        chromeLine(d('M1878 812 Q1902 800 1926 796'), 0.6) +
        chromePart(d('M1458 694 L1528 696 Q1532 700 1528 704 L1458 704 Q1454 699 1458 694 Z')) +
        path(d('M1466 697 L1520 698 L1520 702 L1466 702 Z'), '#1A1C20') +
        // şampanya ayna kapağı, siyah ayna gövdesi
        path(d('M1270 640 L1268 612 Q1272 594 1296 592 L1338 592 Q1362 596 1370 618 L1366 632 Q1330 644 1290 644 Z'), 'url(#paint2)', ' stroke="#000" stroke-opacity="0.4" stroke-width="0.3"') +
        blackPart(d('M1276 622 L1366 624 L1362 636 Q1330 646 1290 644 Q1276 640 1276 622 Z')) +
        // krom kapı kolları
        handle(m.X(620), m.Y(682), 23, true) + handle(m.X(1046), m.Y(690), 23, true),
      gleams: [d('M660 482 Q900 472 1090 490'), d('M120 664 Q700 650 1420 660'), d('M1450 645 Q1700 668 1870 706')],
    });
  };

  function car(id) { return CARS[id](); }
  Object.assign(Art, { car, CARS, carDraw: draw });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(Object.keys(CARS).map(id =>
    ({ file: 'Cars/' + id, fn: 'car', args: [id], w: W, h: H, scale: 1, trim: false })));
})(typeof window !== 'undefined' ? window : globalThis);
