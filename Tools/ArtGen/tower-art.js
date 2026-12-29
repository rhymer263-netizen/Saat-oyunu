// Saat kulesi (Art/Kule): kulenin parçaları (4 gövde x 5 renk, 5 çatı, 4 kadran, süsleme ve cephe katmanları), meydan ve süsleri,
// dökümhane, atölye, kulenin içi ve makinesi. Yerleşim ölçüleri: Assets/Scripts/Core/Mini/TowerArt.cs ile aynı olmalı.
// Süsleme katmanları (t_*) gridir, oyunda seçilen rengin tonuyla çarpılır.
(function (global) {
  'use strict';
  const Art = global.Art;
  const svg = (w, h, body, defs) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}"><defs>${defs || ''}</defs>${body}</svg>`;
  const SANS = 'font-family="Liberation Sans, Arial, sans-serif"', SERIF = 'font-family="Liberation Serif, Georgia, serif"';
  const rnd = n => { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; };
  const f = v => (+v).toFixed(1);
  const lg = (id, stops, v) => `<linearGradient id="${id}" x1="0" y1="0" x2="${v ? 0 : 1}" y2="${v ? 1 : 0}">${stops.map(s => `<stop offset="${s[0]}" stop-color="${s[1]}"${s[2] !== undefined ? ` stop-opacity="${s[2]}"` : ''}/>`).join('')}</linearGradient>`;
  const rg = (id, stops, cx, cy, r) => `<radialGradient id="${id}" cx="${cx}" cy="${cy}" r="${r}">${stops.map(s => `<stop offset="${s[0]}" stop-color="${s[1]}"${s[2] !== undefined ? ` stop-opacity="${s[2]}"` : ''}/>`).join('')}</radialGradient>`;
  const rect = (x, y, w, h, fill, r, extra) => `<rect x="${f(x)}" y="${f(y)}" width="${f(w)}" height="${f(h)}" rx="${r || 0}" fill="${fill}" ${extra || ''}/>`;
  const circ = (x, y, r, fill, extra) => `<circle cx="${f(x)}" cy="${f(y)}" r="${f(r)}" fill="${fill}" ${extra || ''}/>`;
  const ell = (x, y, rx, ry, fill, extra) => `<ellipse cx="${f(x)}" cy="${f(y)}" rx="${f(rx)}" ry="${f(ry)}" fill="${fill}" ${extra || ''}/>`;
  const path = (d, fill, extra) => `<path d="${d}" fill="${fill}" ${extra || ''}/>`;
  const line = (d, c, w, extra) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${extra || ''}/>`;
  const pol = (cx, cy, r, a) => [cx + Math.cos(a) * r, cy + Math.sin(a) * r];
  const range = n => [...Array(n)].map((_, i) => i);

  // ------------------------------------------------------------------
  //  Kule
  // Malzemeler: sıra = gövde + 4 x renk. Her gövdenin (kesme taş, tuğla, mermer, çelik-cam) kendi beş rengi vardır; ilki kendi rengi.
  const stone = (main, tones, line, dark, light, frame, frameDk, glass) => ({ main, tones, line, dark, light, frame, frameDk, glass: glass || '#2C4356' });
  const marble = (o, vein, col, flute) => Object.assign(o, { vein, col, flute });
  const steel = (glass, hi, gl) => Object.assign(glass, { hi, gl });
  const MAT = [
    stone('#D8C196', ['#E2CDA4', '#CDB383', '#DDC59A', '#D2B98C', '#E7D5B0'], '#A98E60', '#8C7044', '#FFF8E4', '#EAD9B4', '#B79C6B'),
    stone('#B4553B', ['#BE5E43', '#A94C34', '#C76A4C', '#B05037', '#9E4530'], '#8A3B28', '#5E2417', '#E08A68', '#F1E4CB', '#BFA982'),
    marble(stone('#F1EDE4', ['#F5F2EA', '#EAE5DA', '#F1EDE4', '#EFEAE0', '#F8F6F0'], '#D3CCBD', '#A39B89', '#FFFFFF', '#FFFFFF', '#C3BBAA', '#35506A'), '#C9C2B4', '#FBF9F4', '#CFC8B9'),
    steel(stone('#8FC3DA', ['#BFE6F3', '#86BAD2', '#9BCDE1', '#7BAFC8', '#B8E0EE'], '#3E5868', '#22333E', '#E4F6FC', '#50697A', '#2C404D', '#1E3340'), '#86A0B0', ['#C9EAF5', '#8FC3DA', '#6AA2BE']),
    // 1. renk: Ahlat taşı, gül kurusu, vişne mermer, bakır cam
    stone('#A8694F', ['#B57458', '#9A5D45', '#AE6D52', '#C08366', '#A16349'], '#75402E', '#54291C', '#DCA588', '#EBCDB0', '#B08B6E'),
    stone('#DE9C92', ['#E6A89E', '#D58F85', '#E2A096', '#EBB3A9', '#D98D86'], '#B4736A', '#7E4640', '#F6CFC8', '#FFF4EA', '#D3B7A8'),
    marble(stone('#8E3340', ['#9C3E4B', '#7F2B38', '#8E3340', '#882F3C', '#A84A57'], '#64202B', '#431219', '#D98A94', '#FFF6EE', '#CDB3A6', '#2A2A3E'), '#E7C3BF', '#9E4452', '#6E2430'),
    steel(stone('#D08A56', ['#F0B98A', '#C67F4C', '#DB9763', '#BC7543', '#E9AC7C'], '#6B3D22', '#3A2114', '#FFE6CC', '#5A3A2A', '#38231A', '#33201A'), '#A87A58', ['#F8D3A6', '#DE975C', '#A9602F']),
    // 2. renk: bazalt, Boğaz mavisi, siyah mermer, füme cam
    stone('#5F6870', ['#69737B', '#555E66', '#626C74', '#727C84', '#59626A'], '#3E464D', '#2A3036', '#98A4AC', '#D9D4C6', '#9A9486', '#24323E'),
    stone('#85B0CF', ['#92BBD8', '#78A4C4', '#89B4D2', '#9DC4DE', '#7DA9C9'], '#5681A2', '#31526C', '#CDE4F2', '#FFFDF5', '#C0C4BE'),
    marble(stone('#30333B', ['#3A3E47', '#292C33', '#30333B', '#2D3037', '#40444E'], '#1C1E23', '#121317', '#6A707C', '#F2E7CB', '#B79A5C', '#1E2A3A'), '#D9B45E', '#3A3E48', '#1E2026'),
    steel(stone('#5B6672', ['#94A2AF', '#525D69', '#66717D', '#4A545F', '#84919E'], '#23282E', '#15181C', '#D3DCE4', '#C8A048', '#7E5F1E', '#15181C'), '#F2D488', ['#A9B6C2', '#66727F', '#3B444E']),
    // 3. renk: yosun taşı, safran, bal oniksi, şafak camı
    stone('#98A47C', ['#A3AF87', '#8B986F', '#9BA77F', '#AEB993', '#909C74'], '#6A764F', '#475033', '#D0D9B4', '#E9E4C8', '#AFAB88'),
    stone('#EBBE62', ['#F0C971', '#E2B256', '#EDC167', '#F4D384', '#DFAC50'], '#B78A35', '#7C5A1C', '#FBE6AE', '#FFF8E8', '#D2BF94'),
    marble(stone('#C98A45', ['#D89C57', '#BC7C39', '#C98A45', '#C28440', '#DFAA6A'], '#97602A', '#5E3514', '#FBDDB0', '#FFF6E2', '#CBAF82', '#4A3420'), '#FBE6C2', '#D69A56', '#A56C32'),
    steel(stone('#F08FB0', ['#FFD9BE', '#C98AC8', '#F08FB0', '#A886CC', '#FFC2C8'], '#6B4666', '#3A2440', '#FFF1EA', '#E3E6EE', '#8B91A6', '#2C2040'), '#FFFFFF', ['#8C7AD2', '#EE8FB4', '#FFCB92']),
    // 4. renk: ay taşı, lavanta, yeşim mermer, vitray
    stone('#B4C2CE', ['#C0CDD8', '#A6B5C2', '#B8C6D1', '#CBD7E0', '#ACBBC8'], '#8293A2', '#566775', '#E9F1F7', '#F2F3F1', '#A9B3BA', '#2C4356'),
    stone('#B29FD6', ['#BDABDE', '#A691CC', '#B5A2D8', '#C8B8E5', '#AB97D1'], '#7D67A8', '#4D3C72', '#E2D8F4', '#FFFBF4', '#C6BCCB'),
    marble(stone('#4F8F78', ['#5D9D86', '#45836C', '#4F8F78', '#4A8972', '#6CAA94'], '#336853', '#1F4537', '#B5DCCB', '#F7F3E4', '#B9B596', '#1F3A3A'), '#A9D6C2', '#64A38D', '#38705B'),
    Object.assign(steel(stone('#8FC3DA', ['#F4DC8E', '#86BAD2', '#9BCDE1', '#7BAFC8', '#B8E0EE'], '#3E3428', '#1E1812', '#FFF3CF', '#3B3A40', '#1F1E24', '#1E1812'), '#8A8894', ['#F7E2A0', '#E0A860', '#B8683A']),
      { panes: ['#D8483E', '#F2B93C', '#3F86C6', '#4FA36A', '#E8804A', '#8A5CB8', '#F4DC8E', '#46B0B8'] }),
  ];
  const brick = q => q % 4 === 1;
  const SHADE = lg('sh', [[0, '#FFFFFF', 0.3], [0.16, '#FFFFFF', 0.16], [0.42, '#FFFFFF', 0], [0.6, '#2A1408', 0], [0.84, '#2A1408', 0.26], [1, '#2A1408', 0.42]]);
  let clipN = 0;
  /** Duvar: malzemenin dokusu + yuvarlak gölge. */
  function wall(q, x, y, w, h, seed) {
    const m = q % 4, M = MAT[q], r = rnd(seed * 97 + 13), id = 'w' + (++clipN);
    let b = `<clipPath id="${id}">${rect(x, y, w, h, '#fff')}</clipPath><g clip-path="url(#${id})">` + rect(x, y, w, h, M.main);
    if (m < 2) {
      const rh = m ? 13 : 30, bw = m ? 34 : 64;
      for (let j = 0; j * rh < h; j++) {
        const yy = y + h - (j + 1) * rh, off = (j % 2) * bw / 2;
        for (let i = -1; i * bw < w + bw; i++) {
          const xx = x + i * bw + off;
          b += rect(xx + 1, yy + 1, bw - 2, rh - 2, M.tones[Math.floor(r() * 5)], m ? 1.5 : 3);
          if (!m) b += rect(xx + 3, yy + 2, bw - 6, 2.5, M.light, 1, 'opacity="0.5"') + rect(xx + 3, yy + rh - 5, bw - 6, 2.5, M.line, 1, 'opacity="0.45"');
          if (!m && r() < 0.25) b += line(`M${f(xx + 12 + r() * 24)} ${f(yy + 10)} l${f(6 + r() * 8)} ${f(4 + r() * 6)}`, M.line, 1.6, 'opacity="0.6"');
        }
      }
      if (!m) b += ''; else for (let j = 0; j * 26 < h; j++) for (const s of [0, 1]) { const cw = j % 2 ? 20 : 30; b += rect(s ? x + w - cw : x, y + h - (j + 1) * 26 + 1, cw, 24, M.frame, 2) + rect(s ? x + w - cw : x, y + h - (j + 1) * 26 + 21, cw, 4, M.frameDk, 1, 'opacity="0.7"'); }
    } else if (m === 2) {
      for (let i = 0; i < 9; i++) { const xx = x + r() * w, yy = y + r() * h; b += line(`M${f(xx)} ${f(yy)} q${f(18 + r() * 20)} ${f(14 + r() * 22)} ${f(12 + r() * 30)} ${f(44 + r() * 40)}`, M.vein, 1.6 + r() * 1.6, 'opacity="0.55"'); }
      for (let j = 1; j * 60 < h; j++) b += rect(x, y + h - j * 60, w, 2, M.line) + rect(x, y + h - j * 60 + 2, w, 2, M.light, 0, q > 3 ? 'opacity="0.5"' : '');
      for (const s of [0, 1]) { const px = s ? x + w - 34 : x; b += rect(px, y, 34, h, M.col) + [7, 15, 23].map(k => rect(px + k, y + 6, 4, h - 12, M.flute, 2)).join(''); }
    } else {
      b += rect(x, y, w, h, 'url(#gl)');
      if (M.panes) { // vitray: kurşun çıtalar arasında renkli camlar
        const cols = 8, rows = Math.max(4, Math.round(h / 30)), cw = w / cols, ch = h / rows;
        for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { const px = x + i * cw, py = y + j * ch, a = M.panes[Math.floor(r() * 8)], c = M.panes[Math.floor(r() * 8)]; b += (i + j) % 2 ? path(`M${f(px)} ${f(py)} h${f(cw)} v${f(ch)} Z`, a) + path(`M${f(px)} ${f(py)} v${f(ch)} h${f(cw)} Z`, c) : path(`M${f(px + cw)} ${f(py)} h${f(-cw)} v${f(ch)} Z`, a) + path(`M${f(px + cw)} ${f(py)} v${f(ch)} h${f(-cw)} Z`, c); }
        for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { const px = x + i * cw, py = y + j * ch; b += line((i + j) % 2 ? `M${f(px)} ${f(py)} L${f(px + cw)} ${f(py + ch)}` : `M${f(px + cw)} ${f(py)} L${f(px)} ${f(py + ch)}`, M.dark, 1.8) + rect(px, py, cw, ch, 'none', 0, `stroke="${M.dark}" stroke-width="1.8"`); }
      }      const g = (cx, cy, R, z, c, d) => { let q = ''; for (let i = 0; i < z; i++) { const a = i / z * 6.283; const p = pol(cx, cy, R, a), n = pol(cx, cy, R + 9, a); q += line(`M${f(p[0])} ${f(p[1])} L${f(n[0])} ${f(n[1])}`, c, R * 0.24); } return q + circ(cx, cy, R, c) + circ(cx, cy, R * 0.76, d) + circ(cx, cy, R * 0.66, c) + range(4).map(i => { const p = pol(cx, cy, R * 0.4, i * 1.571 + 0.4); return circ(p[0], p[1], R * 0.15, d); }).join('') + circ(cx, cy, R * 0.13, d); };
      if (!M.panes) b += g(x + w * 0.37, y + h * 0.56, Math.min(46, h * 0.24), 14, '#C99C46', '#7A5520') + g(x + w * 0.64, y + h * 0.36, Math.min(28, h * 0.15), 10, '#B9784A', '#6A3D20');
      b += path(`M${x + w * 0.1} ${y} L${x + w * 0.3} ${y} L${x + w * 0.12} ${y + h} L${x - w * 0.08} ${y + h} Z`, '#FFFFFF', 'opacity="0.3"') + path(`M${x + w * 0.5} ${y} L${x + w * 0.56} ${y} L${x + w * 0.38} ${y + h} L${x + w * 0.32} ${y + h} Z`, '#FFFFFF', 'opacity="0.22"');
      const n = 4; for (let i = 0; i <= n; i++) b += rect(x + (w - 9) * i / n, y, 9, h, M.frame) + rect(x + (w - 9) * i / n, y, 3, h, M.hi);
      const k = Math.max(1, Math.round(h / 90)); for (let j = 0; j <= k; j++) b += rect(x, y + (h - 9) * j / k, w, 9, M.frame) + rect(x, y + (h - 9) * j / k, w, 3, M.hi);
      if (!M.panes) for (let j = 0; j < k; j++) for (const s of [0, 1]) { const x0 = s ? x + w * 0.75 : x + 4, x1 = s ? x + w - 4 : x + w * 0.25, y0 = y + h * j / k, y1 = y + h * (j + 1) / k; b += line(`M${f(x0)} ${f(y0)} L${f(x1)} ${f(y1)} M${f(x1)} ${f(y0)} L${f(x0)} ${f(y1)}`, M.frameDk, 4); }
    }
    return b + '</g>' + rect(x, y, w, h, 'url(#sh)');
  }
  const GLASS = q => q % 4 === 3 ? lg('gl', MAT[q].gl.map((c, i) => [i / 2, c]), 1) : '';
  /** Silme: üstü ışıklı, altı gölgeli kat. */
  const mold = (m, x, y, w, h, shadow) => rect(x, y, w, h, MAT[m].frame, 3) + rect(x + 2, y + 1, w - 4, Math.min(4, h * 0.3), '#FFFFFF', 2, 'opacity="0.7"') + rect(x, y + h * 0.66, w, h * 0.34, MAT[m].frameDk, 2, 'opacity="0.75"') + rect(x + w * 0.7, y, w * 0.3, h, '#2A1408', 3, 'opacity="0.14"') + (shadow === false ? '' : rect(x + 12, y + h, w - 24, 8, '#1C0E06', 0, 'opacity="0.28"'));
  /** Kemer yolu: dibi (cx,by); k: sivri kemer. */
  function archD(cx, by, w, h, k) {
    const r = w / 2, t = by - h;
    return k ? `M${f(cx - r)} ${f(by)} V${f(t + r * 0.9)} Q${f(cx - r)} ${f(t + r * 0.25)} ${f(cx)} ${f(t)} Q${f(cx + r)} ${f(t + r * 0.25)} ${f(cx + r)} ${f(t + r * 0.9)} V${f(by)} Z`
      : `M${f(cx - r)} ${f(by)} V${f(t + r)} A${f(r)} ${f(r)} 0 0 1 ${f(cx + r)} ${f(t + r)} V${f(by)} Z`;
  }
  const pane = (cx, by, w, h, k) => path(archD(cx, by, w, h, k), 'url(#pn)') + path(`M${cx - w * 0.42} ${by - 4} L${cx - w * 0.42} ${by - h * 0.55} L${cx + w * 0.2} ${by - h * 0.86} Z`, '#FFFFFF', 'opacity="0.16"');
  const PANE = lg('pn', [[0, '#1C2E3E'], [1, '#4F7A94']], 1);
  const WOOD = lg('wd', [[0, '#8A5530'], [0.5, '#6E4022'], [1, '#4C2A14']]);
  const DEFS = q => SHADE + GLASS(q) + PANE + WOOD;

  function window_(q, cx, by) {
    const m = q % 4, M = MAT[q];
    if (m === 0) return path(archD(cx, by + 8, 84, 118, 1), M.frameDk) + path(archD(cx, by + 6, 80, 114, 1), M.frame) + path(archD(cx, by, 58, 96, 1), M.dark) + pane(cx, by, 52, 92, 1) + range(5).map(i => { const a = -2.6 + i * 0.52, p = pol(cx, by - 62, 38, a); return circ(p[0], p[1], 4, M.frameDk); }).join('') + rect(cx - 50, by + 2, 100, 13, M.frame, 3) + rect(cx - 46, by + 13, 92, 5, M.frameDk, 2);
    if (m === 1) return [-24, 24].map(o => path(archD(cx + o, by + 6, 46, 104), M.frameDk) + path(archD(cx + o, by + 4, 44, 102), M.frame) + pane(cx + o, by, 30, 88)).join('') + rect(cx - 56, by + 2, 112, 12, M.frame, 3) + rect(cx - 52, by + 13, 104, 5, M.frameDk, 2) + path(`M${cx - 9} ${by - 96} h18 l-4 26 h-10 Z`, M.frame);
    if (m === 2) return rect(cx - 42, by - 88, 84, 96, M.frameDk, 4) + rect(cx - 42, by - 90, 84, 96, M.frame, 4) + path(`M${cx - 52} ${by - 88} Q${cx} ${by - 134} ${cx + 52} ${by - 88} Z`, M.frame, `stroke="${M.frameDk}" stroke-width="3"`) + circ(cx, by - 100, 8, M.frameDk) + circ(cx, by - 101, 6, M.tones[4]) + pane(cx, by, 50, 80) + rect(cx - 50, by, 100, 12, M.frame, 3) + rect(cx - 46, by + 11, 92, 5, M.frameDk, 2) + range(6).map(i => rect(cx - 36 + i * 13, by - 20, 6, 20, M.frame, 3, `stroke="${M.frameDk}" stroke-width="1"`)).join('') + rect(cx - 40, by - 25, 80, 6, M.frame, 2, `stroke="${M.frameDk}" stroke-width="1"`);
    return '';
  }

  /** Kaide: 460x280, ortası 230, dibi 280, üstü 16. */
  function towBase(q) {
    const m = q % 4, M = MAT[q]; let b = '';
    for (const [x, y, w] of [[15, 254, 430], [40, 230, 380]]) b += rect(x, y, w, 26, M.frame, 3) + rect(x + 2, y + 1, w - 4, 5, '#FFFFFF', 2, 'opacity="0.65"') + rect(x, y + 17, w, 9, M.frameDk, 2, 'opacity="0.8"') + rect(x + w * 0.72, y, w * 0.28, 26, '#2A1408', 3, 'opacity="0.16"');
    b += wall(q, 62, 48, 336, 184, m + 1);
    if (m === 0) {
      // Taç kapı: basamaklı kemer ve rozet
      b += path(archD(230, 232, 156, 178, 1), M.frameDk) + path(archD(230, 232, 150, 174, 1), M.frame) + path(archD(230, 232, 126, 156, 1), M.dark, 'opacity="0.55"') + path(archD(230, 232, 118, 150, 1), M.frame) + path(archD(230, 232, 96, 132, 1), M.dark);
      b += [104, 356].map(x => circ(x, 116, 25, M.frameDk) + circ(x, 114, 23, M.frame) + range(8).map(i => { const p = pol(x, 114, 13, i * 0.785); return circ(p[0], p[1], 6, i % 2 ? M.line : M.dark, 'opacity="0.75"'); }).join('') + circ(x, 114, 5, M.dark)).join('');
    } else if (m === 1) {
      b += path(archD(230, 232, 132, 170), M.frameDk) + path(archD(230, 232, 128, 167), M.frame) + range(9).map(i => { const a = Math.PI + i * Math.PI / 8, p = pol(230, 129, 47, a), q = pol(230, 129, 64, a); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, M.frameDk, 2); }).join('') + path(archD(230, 232, 96, 134), M.dark);
      b += [100, 360].map(x => path(archD(x, 200, 44, 84), M.frame) + pane(x, 194, 30, 70) + rect(x - 28, 196, 56, 9, M.frame, 2)).join('');
    } else if (m === 2) {
      b += path('M118 74 L230 26 L342 74 Z', M.frameDk) + path('M124 72 L230 28 L336 72 Z', M.frame) + path('M156 66 L230 40 L304 66 Z', M.tones[1]) + rect(116, 72, 228, 14, M.frame, 2) + rect(116, 82, 228, 5, M.frameDk);
      for (const x of [130, 166, 276, 312]) b += rect(x - 3, 86, 24, 8, M.frame, 3) + rect(x, 92, 18, 136, M.frame) + [3, 8, 13].map(k => rect(x + k, 96, 2.5, 128, M.frameDk)).join('') + rect(x + 13, 92, 5, 136, M.dark, 0, 'opacity="0.35"') + rect(x - 3, 222, 24, 10, M.frame, 3);
      b += path(archD(230, 232, 88, 126), M.dark);
    } else {
      b += path('M136 104 L324 104 L306 88 L154 88 Z', M.light) + rect(136, 102, 188, 8, M.frame, 3) + rect(172, 110, 116, 122, M.frameDk, 4);
    }
    // Kapı
    if (m === 3) b += rect(180, 116, 100, 116, M.tones[0]) + path('M186 232 L226 116 L250 116 L210 232 Z', '#FFFFFF', 'opacity="0.55"') + rect(227, 116, 6, 116, M.frame) + rect(218, 168, 5, 26, '#F4F7F9', 2) + rect(237, 168, 5, 26, '#F4F7F9', 2);
    else {
      const k = m === 0 ? 1 : 0, id = 'dr' + m;
      b += `<clipPath id="${id}">${path(archD(230, 232, m === 2 ? 78 : 86, m === 2 ? 118 : 124, k), '#fff')}</clipPath><g clip-path="url(#${id})">` + rect(180, 90, 100, 142, 'url(#wd)') + range(8).map(i => rect(184 + i * 12, 90, 2, 142, '#3A1E0C', 0, 'opacity="0.5"')).join('') + rect(227, 90, 6, 142, '#2A1408') + [[192, 178], [240, 178], [192, 130], [240, 130]].map(p => rect(p[0], p[1], 28, 38, 'none', 4, 'stroke="#A8703C" stroke-width="3" opacity="0.8"')).join('') + '</g>';
    }
    b += mold(q, 44, 30, 372, 22) + mold(q, 66, 16, 328, 15, false);
    return svg(460, 280, b, DEFS(q));
  }
  /** Kat: 300x180, gövde 34-266. */
  function towFloor(q) {
    const m = q % 4; let b = wall(q, 34, 0, 232, 180, m * 3 + 5) + window_(q, 150, 148);
    b += mold(q, 26, 0, 248, 16);
    if (m === 2) b += [44, 256].map(x => circ(x, 8, 5, MAT[q].frameDk)).join('');
    return svg(300, 180, b, DEFS(q));
  }
  /** Saat katı: 420x430. Kadran ortası (210,170), yarıçap 98; balkon kapıları 114 ve 306, dibi 382. */
  function towHouse(q) {
    const m = q % 4, M = MAT[q]; let b = path('M94 430 L326 430 L372 400 L48 400 Z', M.frameDk) + path('M94 430 L240 430 L240 400 L48 400 Z', M.frame);
    for (let i = 0; i < 9; i++) b += path(`M${62 + i * 35} 398 h20 l-3 20 q-7 8 -14 0 Z`, M.frame, `stroke="${M.frameDk}" stroke-width="2"`);
    b += wall(q, 72, 44, 276, 340, m * 5 + 9);
    // Köşe payeleri
    for (const x of [66, 324]) b += rect(x, 44, 30, 340, M.frame, 2) + rect(x, 44, 7, 340, '#FFFFFF', 0, 'opacity="0.5"') + rect(x + 22, 44, 8, 340, M.frameDk, 0, 'opacity="0.6"') + (m === 3 ? range(7).map(i => circ(x + 15, 64 + i * 48, 4, M.hi)).join('') : rect(x + 9, 70, 12, 280, M.frameDk, 5, 'opacity="0.35"'));
    // Kadranın yuvası
    b += circ(210, 174, 126, '#1C0E06', 'opacity="0.25"') + circ(210, 170, 124, M.frameDk) + circ(210, 168, 122, M.frame) + range(24).map(i => { const p = pol(210, 169, 117, i * 0.2618); return circ(p[0], p[1], 3.2, M.frameDk); }).join('') + circ(210, 170, 110, M.dark);
    // Balkon kapıları
    for (const x of [114, 306]) b += path(archD(x, 382, 62, 96, m === 0 ? 1 : 0), M.frame, `stroke="${M.frameDk}" stroke-width="3"`) + pane(x, 382, 46, 82, m === 0 ? 1 : 0) + rect(x - 1.5, 302, 3, 80, '#4A3A28') + rect(x - 22, 330, 44, 3, '#4A3A28');
    b += rect(140, 312, 140, 34, M.frame, 6, `stroke="${M.frameDk}" stroke-width="3"`);
    b += mold(q, 40, 382, 340, 18, false);
    b += mold(q, 50, 24, 320, 24) + range(17).map(i => rect(60 + i * 18, 46, 10, 9, M.frame, 1) + rect(60 + i * 18, 53, 10, 3, M.frameDk)).join('') + mold(q, 62, 10, 296, 15, false);
    return svg(420, 430, b, DEFS(q));
  }

  // ---- süsleme katmanları (gri)
  const G = { hi: '#FFFFFF', lt: '#E9E9E9', md: '#BDBDBD', dk: '#7E7E7E', dd: '#4C4C4C' };
  const TG = lg('tg', [[0, G.dk], [0.2, G.hi], [0.55, G.md], [1, G.dk]]) + lg('tv', [[0, G.hi], [0.5, G.md], [1, G.dk]], 1);
  const band = (x, y, w, h) => rect(x, y - 1, w, h + 2, G.dd, 2, 'opacity="0.55"') + rect(x, y, w, h, 'url(#tg)', 2) + rect(x, y, w, Math.max(1.5, h * 0.25), '#FFFFFF', 1, 'opacity="0.6"');
  const ball = (x, y, r) => circ(x, y, r + 1.5, G.dd) + circ(x, y, r, G.md) + circ(x - r * 0.3, y - r * 0.3, r * 0.5, G.hi);
  function trimBase() {
    let b = band(46, 40, 368, 6);
    for (const x of [148, 312]) b += rect(x - 3, 116, 6, 18, G.dk) + path(`M${x - 13} 134 h26 l-5 -12 h-16 Z`, G.md, `stroke="${G.dd}" stroke-width="1.5"`) + rect(x - 11, 134, 22, 32, G.dk, 3) + rect(x - 7, 138, 14, 24, '#FFFFFF', 2) + rect(x - 13, 165, 26, 6, G.md, 2);
    b += ball(222, 190, 4) + ball(238, 190, 4);
    return svg(460, 280, b, TG);
  }
  function trimFloor() {
    let b = band(28, 5, 244, 5);
    return svg(300, 180, b, TG);
  }
  function trimHouse() {
    let b = '';
    // Kadran çemberi
    b += circ(210, 170, 107, 'none', `stroke="${G.dd}" stroke-width="17"`) + circ(210, 170, 107, 'none', 'stroke="url(#tv)" stroke-width="13"') + circ(210, 170, 101, 'none', `stroke="${G.dk}" stroke-width="2.5"`) + line('M137 116 A91 91 0 0 1 190 64', G.hi, 4, 'opacity="0.9"');
    for (let i = 0; i < 4; i++) { const p = pol(210, 170, 107, 0.785 + i * 1.571); b += ball(p[0], p[1], 6); }
    b += band(52, 34, 316, 6) + rect(63, 44, 36, 12, 'url(#tv)', 3) + rect(321, 44, 36, 12, 'url(#tv)', 3);
    for (const x of [114, 306]) b += path(`M${x - 36} 300 Q${x} 262 ${x + 36} 300`, 'none', `stroke="${G.dd}" stroke-width="7"`) + path(`M${x - 36} 300 Q${x} 262 ${x + 36} 300`, 'none', `stroke="${G.lt}" stroke-width="4"`);
    // Levha ve korkuluk
    b += rect(146, 318, 128, 22, 'url(#tg)', 4, `stroke="${G.dd}" stroke-width="2"`);
    for (let i = 0; i <= 20; i++) { const x = 48 + i * 16.2; b += line(`M${f(x)} 380 Q${f(x + 6)} 371 ${f(x)} 362 Q${f(x - 5)} 355 ${f(x)} 350`, G.dd, 5) + line(`M${f(x)} 380 Q${f(x + 6)} 371 ${f(x)} 362 Q${f(x - 5)} 355 ${f(x)} 350`, G.lt, 2.6); }
    b += band(42, 344, 336, 8) + band(42, 378, 336, 5);
    for (const x of [44, 376]) b += rect(x - 6, 340, 12, 44, 'url(#tg)', 3, `stroke="${G.dd}" stroke-width="1.5"`) + ball(x, 332, 8);
    return svg(420, 430, b, TG);
  }

  // ------------------------------------------------------------------
  //  Cephe katmanları: kaide 460x280, kat 300x180, saat katı 420x430; gövdenin üstüne aynı yere konur.
  const PINK = ['#D6337F', '#E8559A', '#B81F68', '#F48CBC', '#DB4A8E'], LEAF = ['#4E7D3E', '#3C6630', '#6A9A4E'];
  /** Çiçek kümesi: altta yapraklar, üstte çiçekler. */
  function bloom(r, x, y, R, n, colors, leaf) {
    let b = '';
    for (let i = 0; i < n * (leaf || 0.8); i++) { const a = r() * 6.283, d = Math.sqrt(r()) * R * 1.12, q = [x + Math.cos(a) * d, y + Math.sin(a) * d]; b += ell(q[0], q[1], 7, 4, LEAF[Math.floor(r() * 3)], `transform="rotate(${f(r() * 180)} ${f(q[0])} ${f(q[1])})"`); }
    for (let i = 0; i < n; i++) { const a = r() * 6.283, d = Math.sqrt(r()) * R * 0.92, px = x + Math.cos(a) * d, py = y + Math.sin(a) * d, s = 4.2 + r() * 2.4, c = colors[Math.floor(r() * colors.length)], t = r() * 2; b += [0, 2.09, 4.19].map(k => { const p = pol(px, py, s * 0.62, t + k); return circ(p[0], p[1], s * 0.72, c); }).join('') + circ(px, py, 1.5, '#FFF2D6'); }
    return b;
  }
  /** Tırmanan dal: noktalar boyunca gövde ve kümeler. */
  function vine(r, pts, R) {
    let b = line('M' + pts.map(p => f(p[0]) + ' ' + f(p[1])).join(' L'), '#5A3A22', 6) + line('M' + pts.map(p => f(p[0] - 1) + ' ' + f(p[1])).join(' L'), '#8A6238', 2.5);
    for (let i = 0; i + 1 < pts.length; i++) {
      const [x0, y0] = pts[i], [x1, y1] = pts[i + 1], n = Math.max(1, Math.round(Math.hypot(x1 - x0, y1 - y0) / (R * 0.85)));
      for (let k = 0; k < n; k++) { const t = (k + r() * 0.5) / n, q = R * (0.62 + r() * 0.6); b += bloom(r, x0 + (x1 - x0) * t + (r() - 0.5) * R * 0.8, y0 + (y1 - y0) * t, q, Math.round(q * 0.85), PINK); }
    }
    return b;
  }
  const flag = (x, y, w, h, c, dk) => path(`M${x + 3} ${y + 5} h${w} v${h} l${-w / 2} -16 l${-w / 2} 16 Z`, '#1C0E06', 'opacity="0.28"') + path(`M${x} ${y} h${w} v${h} l${-w / 2} -16 l${-w / 2} 16 Z`, c) + path(`M${x + w * 0.62} ${y} h${w * 0.38} v${h} l${-w * 0.38} ${f(-12)} Z`, dk, 'opacity="0.5"')
    + path(`M${x + 4} ${y + 6} V${y + h - 8} M${x + w - 4} ${y + 6} V${y + h - 8}`, 'none', 'stroke="#F2CF72" stroke-width="2"') + rect(x - 4, y - 5, w + 8, 7, '#8A5E10', 3) + rect(x - 4, y - 6, w + 8, 4, '#F2CF72', 2)
    + circ(x + w / 2, y + h * 0.4, w * 0.3, '#F2CF72') + circ(x + w / 2, y + h * 0.4, w * 0.22, '#FFF8E4') + line(`M${x + w / 2} ${f(y + h * 0.4 - w * 0.15)} V${f(y + h * 0.4)} l${f(w * 0.1)} ${f(w * 0.06)}`, '#4A2E1C', 2);
  /** Üçgen bayraklı ip: iki uç arasında sarkar. */
  function bunting(x0, x1, y, sag, n) {
    const at = t => [x0 + (x1 - x0) * t, y + sag * 4 * t * (1 - t)]; let b = '';
    for (let i = 0; i < n; i++) { const a = at((i + 0.12) / n), c = at((i + 0.88) / n), m = [(a[0] + c[0]) / 2, (a[1] + c[1]) / 2 + (x1 - x0) / n * 1.05]; b += path(`M${f(a[0])} ${f(a[1])} L${f(c[0])} ${f(c[1])} L${f(m[0])} ${f(m[1])} Z`, ['#C8322E', '#F2C443', '#3E78B8', '#F7EBCB', '#E8764A'][i % 5], 'stroke="#2A1408" stroke-width="1" stroke-opacity="0.35"'); }
    return b + line(`M${x0} ${y} Q${(x0 + x1) / 2} ${y + sag * 2} ${x1} ${y}`, '#5A3A22', 2.5);
  }
  const RED = ['#D8332E', '#F0524A', '#F7D24E', '#FFF4E4', '#EE7A9E'];
  /** Çiçek dolu saksı kutusu. */
  function planter(r, x, y, w) {
    let b = ''; for (let i = 0; i * 16 < w - 8; i++) b += bloom(r, x + 10 + i * 16, y - 8 - r() * 7, 13, 9, RED, 1.1);
    b += rect(x, y, w, 17, '#7A3E22', 3) + rect(x, y, w, 6, '#C2754A', 3);
    for (let i = 0; i * 30 < w - 16; i++) b += bloom(r, x + 14 + i * 30 + r() * 8, y + 8 + r() * 10, 9, 4, RED, 1.6);
    return b;
  }
  function facade(kind, piece) {
    const r = rnd(kind * 71 + piece * 13 + 5); let b = '';
    if (piece === 0) {
      if (kind === 1) b += vine(r, [[66, 262], [74, 190], [60, 120], [82, 52], [150, 34], [214, 26]], 25) + vine(r, [[398, 262], [392, 206], [402, 168]], 22) + bloom(r, 84, 246, 26, 24, PINK, 1.4) + bloom(r, 386, 250, 22, 18, PINK, 1.4);
      if (kind === 2) b += bunting(56, 230, 56, 11, 7) + bunting(230, 404, 56, 11, 7) + [56, 230, 404].map(x => circ(x, 56, 5, '#8A5E10') + circ(x - 1, 55, 3.4, '#F2CF72')).join('');
      if (kind === 4) for (const x of [94, 366]) b += path(`M${x - 25} 196 h50 l-7 40 h-36 Z`, '#8E4A28', 'stroke="#5A2A14" stroke-width="2"') + path(`M${x - 25} 196 h22 l-4 40 h-11 Z`, '#C9794E') + rect(x - 29, 190, 58, 10, '#C2754A', 3) + bloom(r, x, 170, 31, 34, RED, 1.3) + bloom(r, x, 146, 20, 16, RED, 1.3);
      return svg(460, 280, b);
    }
    if (piece === 1) {
      if (kind === 1) b += vine(r, [[48, 180], [40, 128], [60, 84], [42, 38], [52, 0]], 24) + vine(r, [[60, 78], [96, 46], [146, 30]], 16) + bloom(r, 254, 166, 17, 13, PINK, 1.2);
      if (kind === 2) b += flag(42, 24, 36, 132, '#C8322E', '#7E1512') + flag(222, 24, 36, 132, '#2F62A6', '#17355E');
      if (kind === 4) b += planter(r, 88, 154, 124);
      return svg(300, 180, b);
    }
    if (kind === 1) b += vine(r, [[60, 430], [76, 396], [58, 340], [80, 280], [66, 210], [82, 140], [70, 84]], 23) + vine(r, [[76, 398], [140, 404], [196, 394]], 20) + vine(r, [[372, 392], [330, 402], [300, 396]], 17);
    if (kind === 2) b += bunting(60, 210, 60, 8, 7) + bunting(210, 360, 60, 8, 7) + bunting(48, 210, 388, 10, 7) + bunting(210, 372, 388, 10, 7);
    if (kind === 4) b += planter(r, 48, 352, 324);
    return svg(420, 430, b);
  }

  // ------------------------------------------------------------------
  //  Meydanın süsleri
  /** Fıskiyeli havuz: 340x230, dibi 222; fıskiye ağzı (170,52). */
  function fountain() {
    let b = ell(170, 206, 164, 22, '#1C0E06', 'opacity="0.3"') + path('M14 158 Q14 218 170 218 Q326 218 326 158 Z', '#A9987A') + path('M14 158 Q14 218 170 218 L170 158 Z', '#D9CBAC');
    b += range(9).map(i => rect(34 + i * 32, 170 + Math.sin((i + 0.5) / 9 * Math.PI) * 14, 16, 22, '#8C7A5A', 3, 'opacity="0.5"')).join('') + ell(170, 156, 160, 30, '#8C7A5A') + ell(170, 153, 160, 30, '#F1E6CC') + ell(170, 153, 142, 23, '#2E7FA6') + ell(170, 156, 136, 19, '#5CB6D8') + ell(130, 152, 60, 7, '#BFE8F5', 'opacity="0.7"');
    b += path('M154 156 Q160 128 156 104 L184 104 Q180 128 186 156 Z', '#C9B894') + path('M154 156 Q160 128 156 104 L168 104 L168 156 Z', '#F1E6CC') + ell(170, 102, 66, 16, '#A9987A') + ell(170, 99, 66, 15, '#F6EDD6') + ell(170, 99, 55, 10, '#3E93BA') + ell(158, 98, 26, 4, '#BFE8F5', 'opacity="0.8"');
    b += path('M162 98 Q166 78 162 64 L178 64 Q174 78 178 98 Z', '#D9CBAC') + ell(170, 62, 18, 6, '#F6EDD6') + circ(170, 56, 6, '#C9A45C');
    return svg(340, 230, b);
  }
  /** Lale tarhı: 380x130, dibi 122. */
  function tulips() {
    const r = rnd(57), C = [['#D8332E', '#F0665C'], ['#F2B62E', '#FFDC6A'], ['#E0609A', '#F59AC2'], ['#7C4AA6', '#A97CCB'], ['#F7EFE0', '#FFFFFF']]; let b = ell(190, 114, 186, 14, '#1C0E06', 'opacity="0.28"') + ell(190, 96, 182, 30, '#8C7A5A') + ell(190, 92, 182, 30, '#E6D8B8') + ell(190, 92, 166, 23, '#5A3A22') + ell(190, 90, 160, 19, '#6A4A2C');
    for (let j = 0; j < 4; j++) for (let i = 0; i < 17 - Math.abs(j - 1.5) * 2; i++) {
      const n = 17 - Math.abs(j - 1.5) * 2, x = 190 + (i - (n - 1) / 2) * 19 + (r() - 0.5) * 5, y = 80 + j * 9, h = 34 + r() * 12, c = C[(j + Math.floor(i / 4)) % 5];
      b += line(`M${f(x)} ${f(y)} q2 ${f(-h / 2)} 0 ${f(-h)}`, '#4E8A3E', 3) + path(`M${f(x)} ${f(y)} q-10 -10 -8 ${f(-h * 0.6)} q8 8 8 ${f(h * 0.6)} Z`, '#5E9A48') + path(`M${f(x - 7)} ${f(y - h - 8)} l3.5 5 l3.5 -7 l3.5 7 l3.5 -5 q2 14 -7 17 q-9 -3 -7 -17 Z`, c[0]) + path(`M${f(x - 7)} ${f(y - h - 8)} l3.5 5 l1.5 -3 q-2 9 0 14 q-7 -4 -5 -16 Z`, c[1]);
    }
    return svg(380, 130, b);
  }
  /** Eski tramvay: 460x230, tekerlek dibi 222. */
  function tram() {
    let b = ell(230, 220, 200, 8, '#1C0E06', 'opacity="0.35"') + [96, 146, 314, 364].map(x => circ(x, 202, 20, '#1E2428') + circ(x, 202, 13, '#7E8F98') + circ(x, 202, 5, '#22292E')).join('') + rect(60, 184, 340, 14, '#22292E', 4);
    b += path('M22 176 L30 66 H430 L438 176 Q438 190 424 190 H36 Q22 190 22 176 Z', '#8E1A1C') + path('M26 172 L33 66 H427 L434 172 Q434 184 422 184 H38 Q26 184 26 172 Z', '#C8322E') + path('M31 104 L33 60 H427 L429 104 Z', '#F6EAD0') + rect(28, 126, 404, 5, '#F2CF72') + rect(27, 166, 406, 4, '#F2CF72');
    b += rect(18, 44, 424, 20, '#5A3416', 9) + rect(18, 42, 424, 14, '#A9673A', 7) + path('M60 42 Q230 20 400 42 Z', '#7A4A24') + line('M230 30 L300 4', '#22292E', 4) + circ(301, 4, 5, '#7E8F98');
    for (let i = 0; i < 6; i++) b += rect(92 + i * 47, 70, 38, 50, '#5A3416', 5) + rect(95 + i * 47, 73, 32, 44, '#8FC3DA', 4) + path(`M${97 + i * 47} 116 L${113 + i * 47} 74 h9 L${106 + i * 47} 116 Z`, '#FFFFFF', 'opacity="0.35"');
    for (const x of [40, 384]) b += rect(x, 70, 36, 112, '#5A3416', 5) + rect(x + 4, 74, 28, 48, '#8FC3DA', 3) + rect(x + 4, 130, 28, 48, '#A3282A', 3);
    b += [110, 157, 204, 251, 298, 345].map((x, i) => circ(x, 96, 8, ['#F2C9A1', '#DDA77B', '#F2C9A1', '#B57D53', '#F2C9A1', '#DDA77B'][i]) + path(`M${x - 11} 117 q0 -14 11 -14 q11 0 11 14 Z`, ['#3E6FA3', '#E0A93B', '#4F8F6A', '#7C5BA6', '#C8553D', '#E8E2D4'][i])).join('');
    b += circ(20, 160, 10, '#5A3416') + circ(20, 160, 7, '#FFE9A8') + circ(440, 160, 10, '#5A3416') + circ(440, 160, 7, '#FFE9A8') + rect(166, 136, 128, 24, '#F6EAD0', 5) + `<text x="230" y="154" text-anchor="middle" font-family="Liberation Sans,Arial,sans-serif" font-weight="700" font-size="17" fill="#8E1A1C">MEYDAN</text>`;
    return svg(460, 230, b);
  }
  /** Çınar: 380x460, dibi 446. */
  function plane() {
    const r = rnd(91), G = ['#3E6E3A', '#4E8446', '#639C54', '#7DB366']; let b = ell(190, 446, 120, 12, '#1C0E06', 'opacity="0.3"') + path('M160 448 Q174 380 168 300 L120 220 L136 212 L180 268 L186 190 L204 190 L206 262 L256 206 L270 216 L216 300 Q212 380 228 448 Z', '#6A5236') + path('M160 448 Q174 380 168 300 L120 220 L128 216 L182 288 Q190 380 184 448 Z', '#9A8058');
    const at = [[110, 200, 70], [270, 196, 72], [190, 120, 86], [96, 134, 60], [288, 128, 60], [190, 206, 66], [140, 84, 58], [244, 78, 58]];
    for (let k = 0; k < 4; k++) for (const [x, y, R] of at) b += circ(x - k * 5, y - k * 9, R * (1 - k * 0.2), G[k], k ? 'opacity="0.75"' : '');
    for (let i = 0; i < 150; i++) { const [x, y, R] = at[i % at.length], a = r() * 6.283, d = Math.sqrt(r()) * R; b += path(`M${f(x + Math.cos(a) * d)} ${f(y + Math.sin(a) * d)} q8 -9 15 0 q-7 8 -15 0 Z`, G[1 + Math.floor(r() * 3)]); }
    return svg(380, 460, b);
  }
  /** Çay bahçesi masası: 260x150, dibi 142. */
  function teaTable() {
    let b = ell(130, 138, 120, 9, '#1C0E06', 'opacity="0.28"');
    for (const x of [34, 226]) b += line(`M${x - 18} 136 L${x - 12} 98 M${x + 18} 136 L${x + 12} 98`, '#5A3416', 6) + rect(x - 26, 88, 52, 13, '#7A4A24', 4) + rect(x - 26, 87, 52, 6, '#C2925A', 3);
    b += line('M88 136 L100 66 M172 136 L160 66', '#5A3416', 7) + path('M62 56 H198 L206 92 q-10 8 -19 0 q-10 8 -19 0 q-10 8 -19 0 q-10 8 -19 0 q-10 8 -19 0 q-10 8 -19 0 q-10 8 -18 0 q-9 6 -20 0 Z', '#C8322E');
    b += range(7).map(i => rect(66 + i * 20, 56, 9, 36, '#F7EBCB', 0, 'opacity="0.85"')).join('') + ell(130, 55, 70, 10, '#E0564A') + ell(130, 53, 70, 9, '#F08A7A');
    for (const x of [104, 156]) b += ell(x, 52, 14, 4, '#FFFFFF') + path(`M${x - 7} 28 q3 9 -1 14 q0 8 8 8 q8 0 8 -8 q-4 -5 -1 -14 Z`, '#C24A1C', 'opacity="0.92"') + path(`M${x - 7} 28 h14 v5 h-14 Z`, '#FFFFFF', 'opacity="0.7"');
    b += path('M122 50 V34 q0 -8 9 -8 q9 0 9 8 V50 Z', '#B9C2C9') + rect(124, 22, 14, 5, '#8E99A2', 2) + line('M140 34 q9 2 6 11', '#8E99A2', 3);
    return svg(260, 150, b);
  }

  // ---- çatılar: 420x390, dibi 390
  const finial = (x, y, h, top) => rect(x - 3.5, y - h, 7, h, G.dd, 2) + rect(x - 2, y - h, 3, h, G.lt, 1) + ball(x, y - h * 0.18, h * 0.15) + ball(x, y - h * 0.48, h * 0.1) + (top === 1
    ? path(`M${x - 34} ${y - h} q34 18 68 0 l-10 -12 h-48 Z`, G.md, `stroke="${G.dd}" stroke-width="2"`) + rect(x - 2, y - h - 46, 4, 36, G.dd) + path(`M${x + 4} ${y - h - 44} q24 16 26 30 h-26 Z`, G.lt, `stroke="${G.dd}" stroke-width="1.5"`) + path(`M${x - 4} ${y - h - 38} q-18 12 -20 24 h20 Z`, G.md, `stroke="${G.dd}" stroke-width="1.5"`)
    : top === 2 ? path(range(10).map(i => { const r = i % 2 ? 9 : 21, p = pol(x, y - h - 12, r, -1.571 + i * 0.628); return (i ? 'L' : 'M') + f(p[0]) + ' ' + f(p[1]); }).join(' ') + 'Z', G.lt, `stroke="${G.dd}" stroke-width="2"`)
      : path(`M${x - 5} ${y - h} L${x} ${y - h - h * 0.4} L${x + 5} ${y - h} Z`, G.lt, `stroke="${G.dd}" stroke-width="1.5"`));
  function towRoof(k) {
    let b = '';
    const drum = (x, y, w, h, n) => rect(x, y, w, h, 'url(#dw)') + range(n).map(i => path(archD(x + w * (i + 0.5) / n, y + h - 6, 26, h - 16), '#8C7A58') + pane(x + w * (i + 0.5) / n, y + h - 6, 20, h - 22)).join('') + rect(x, y, w, h, 'url(#sh)');
    const defs = DEFS + lg('dw', [[0, '#F2E6C9'], [1, '#CDBB94']], 1);
    if (k === 0) {
      b += drum(88, 322, 244, 68, 6) + rect(76, 312, 268, 14, '#DCCBA2', 4) + rect(76, 321, 268, 5, '#8C7A58', 2);
      const d = 'M80 312 C80 214 142 134 210 122 C278 134 340 214 340 312 Z';
      b += path(d, 'url(#ld)') + `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">`;
      for (const q of [-0.86, -0.6, -0.3, 0, 0.3, 0.6, 0.86]) b += line(`M210 118 C${f(210 + q * 110)} 160 ${f(210 + q * 134)} 230 ${f(210 + q * 132)} 316`, '#46565E', 5) + line(`M207 118 C${f(207 + q * 110)} 160 ${f(207 + q * 134)} 230 ${f(207 + q * 132)} 316`, '#C6D4DA', 1.8, 'opacity="0.8"');
      for (let j = 0; j < 4; j++) b += line(`M70 ${290 - j * 44} Q210 ${306 - j * 44} 350 ${290 - j * 44}`, '#46565E', 2, 'opacity="0.45"');
      b += path('M112 300 C108 222 150 158 196 138 C160 178 140 236 142 304 Z', '#FFFFFF', 'opacity="0.28"') + '</g>' + circ(210, 122, 13, '#5D6E76') + circ(207, 119, 7, '#A9B9C0');
      return svg(420, 390, b, defs + lg('ld', [[0, '#A9BBC3'], [0.4, '#7F939C'], [1, '#48585F']]));
    }
    if (k === 1) {
      b += rect(84, 356, 252, 34, 'url(#dw)') + range(12).map(i => rect(92 + i * 20.5, 344, 12, 18, '#E9DCBB', 2)).join('') + rect(84, 356, 252, 34, 'url(#sh)');
      for (const x of [96, 324]) b += rect(x - 17, 306, 34, 84, '#E6D6B2') + rect(x + 6, 306, 11, 84, '#A58E62', 0, 'opacity="0.5"') + pane(x, 356, 12, 32) + path(`M${x - 23} 308 L${x} 246 L${x + 23} 308 Z`, '#3F6B63') + path(`M${x} 246 L${x + 23} 308 H${x + 4} Z`, '#26463F');
      const d = 'M102 356 Q180 262 210 62 Q240 262 318 356 Z';
      b += path(d, 'url(#cn)') + `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">`;
      for (let j = 0; j < 20; j++) { const y = 352 - j * 15; for (let i = -1; i < 14; i++) b += path(`M${f(92 + i * 18 + (j % 2) * 9)} ${y} q9 12 18 0`, 'none', 'stroke="#25453F" stroke-width="2.4" opacity="0.7"'); }
      b += path('M140 356 Q194 262 208 70 L198 150 Q178 270 116 356 Z', '#FFFFFF', 'opacity="0.24"') + '</g>';
      b += path('M182 296 L210 262 L238 296 Z', '#26463F') + rect(188, 294, 44, 40, '#E6D6B2') + pane(210, 330, 22, 30);
      return svg(420, 390, b, defs + lg('cn', [[0, '#7FB3A4'], [0.42, '#4E8478'], [1, '#26463F']]));
    }
    if (k === 2) {
      b += drum(94, 330, 232, 60, 5) + rect(80, 320, 260, 14, '#F2E6C9', 4) + rect(80, 329, 260, 5, '#8C7A58', 2);
      const d = 'M98 320 C40 262 74 182 142 158 C184 142 202 116 210 78 C218 116 236 142 278 158 C346 182 380 262 322 320 Z';
      b += path(d, '#7A5208') + path(d, 'url(#gd)', 'transform="translate(210 200) scale(0.985) translate(-210 -200)"') + `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">`;
      for (const q of [-0.92, -0.66, -0.34, 0, 0.34, 0.66, 0.92]) b += line(`M210 80 C${f(210 + q * 20)} 150 ${f(210 + q * 190)} 190 ${f(210 + q * 118)} 324`, '#8E6210', 6) + line(`M206 80 C${f(206 + q * 20)} 150 ${f(206 + q * 190)} 190 ${f(206 + q * 118)} 324`, '#FFF3BE', 2.4);
      b += path('M112 296 C84 240 108 194 160 172 C130 204 124 250 140 306 Z', '#FFFFFF', 'opacity="0.55"') + '</g>';
      return svg(420, 390, b, defs + lg('gd', [[0, '#FFF0AE'], [0.35, '#F2C443'], [0.7, '#D69B22'], [1, '#9A6A10']]));
    }
    if (k === 3) {
      // Açık köşk: çan oyunda sütunların arkasına çizilir
      b += rect(82, 366, 256, 24, '#F2E6C9', 3) + rect(82, 382, 256, 8, '#B79C6B', 2);
      for (const x of [90, 154, 240, 304]) b += rect(x, 214, 26, 152, 'url(#cl)') + rect(x - 5, 354, 36, 14, '#F2E6C9', 3) + rect(x - 5, 206, 36, 14, '#F2E6C9', 3) + rect(x - 5, 364, 36, 4, '#A58E62');
      b += path('M112 214 Q135 190 158 214 Z M180 214 Q210 184 240 214 Z M264 214 Q286 190 308 214 Z', '#CDBB94') + rect(74, 192, 272, 18, '#F2E6C9', 4) + rect(74, 204, 272, 6, '#A58E62', 2);
      const d = 'M80 192 Q104 126 174 106 Q198 98 210 70 Q222 98 246 106 Q316 126 340 192 Z';
      b += path(d, 'url(#cu)') + `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">` + [-0.8, -0.45, 0, 0.45, 0.8].map(q => line(`M210 72 Q${f(210 + q * 60)} 120 ${f(210 + q * 140)} 196`, '#5E3416', 4)).join('') + path('M104 186 Q124 136 184 116 Q148 146 142 190 Z', '#FFFFFF', 'opacity="0.3"') + '</g>';
      return svg(420, 390, b, defs + lg('cl', [[0, '#FFFFFF'], [0.5, '#EADBB8'], [1, '#AD966A']]) + lg('cu', [[0, '#E0A070'], [0.45, '#B4693A'], [1, '#6A3818']]));
    }
    // Fener odası
    b += rect(84, 366, 252, 24, '#F4F1EA', 3) + rect(84, 382, 252, 8, '#B9B2A2', 2) + range(15).map(i => rect(92 + i * 16.6, 336, 5, 32, '#D8453A', 2)).join('') + rect(86, 330, 248, 8, '#C23A30', 3);
    b += rect(136, 196, 148, 170, '#5F8CA0') + rect(136, 196, 148, 170, 'url(#gl)', 0, 'opacity="0.85"') + ell(210, 292, 34, 50, '#FFF6CE') + ell(210, 292, 22, 38, '#FFE48A') + rect(180, 338, 60, 28, '#7A8790', 4) + path('M146 196 L176 196 L150 366 L136 366 L136 250 Z', '#FFFFFF', 'opacity="0.4"');
    for (const x of [132, 178, 234, 280]) b += rect(x, 196, 8, 170, '#8E241C') + rect(x, 196, 3, 170, '#E8685A');
    b += rect(136, 276, 148, 6, '#8E241C') + rect(118, 182, 184, 18, '#C23A30', 5) + rect(118, 194, 184, 6, '#7A1C14', 3);
    b += path('M124 182 Q142 116 210 104 Q278 116 296 182 Z', 'url(#rd)') + path('M144 176 Q156 130 196 116 Q170 142 170 178 Z', '#FFFFFF', 'opacity="0.35"') + circ(210, 106, 12, '#8E241C');
    return svg(420, 390, b, defs + lg('rd', [[0, '#F07A66'], [0.45, '#CC4234'], [1, '#7A1C14']]));
  }
  function trimRoof(k) {
    const P = [[122, 62, 0], [66, 40, 1], [82, 44, 2], [74, 42, 0], [100, 62, 0]][k];
    let b = finial(210, P[0], P[1], P[2]);
    if (k === 0) b += band(78, 314, 264, 6);
    if (k === 1) b += band(84, 366, 252, 6) + ball(96, 244, 6) + ball(324, 244, 6);
    if (k === 2) b += band(82, 322, 256, 6);
    if (k === 3) b += band(76, 196, 268, 6) + range(4).map(i => band([85, 149, 235, 299][i], 346, 36, 6) + band([85, 149, 235, 299][i], 222, 36, 6)).join('');
    if (k === 4) b += band(120, 186, 180, 5) + band(86, 370, 248, 5);
    return svg(420, 390, b, TG);
  }

  // ---- kadranlar 760x760, yarıçap 372
  const ROMAN = ['XII', 'I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];
  function towDial(k) {
    const c = 380, R = 372, P = [
      { face: ['#FFFDF6', '#EFE6CF'], ink: '#2B2620', ring: '#B08A3A', plate: ['#FFFFFF', '#E4D9BD'], rim: '#8C6A26' },
      { face: ['#3A3A44', '#17171C'], ink: '#F2CF72', ring: '#C99A3A', plate: ['#2B2B33', '#101014'], rim: '#D9AE4E' },
      { face: ['#3C82C4', '#1B4C86'], ink: '#FFFFFF', ring: '#6FD0DA', plate: ['#FFFFFF', '#DCE8F0'], rim: '#C4362B' },
      { face: ['#FFFBE6', '#FFD98A'], ink: '#5A3A10', ring: '#C08A34', plate: ['#FFFFFF', '#FFE9B4'], rim: '#A8742A' },
    ][k];
    let b = circ(c, c, R, 'url(#fc)');
    if (k === 0) b += range(72).map(i => { const p = pol(c, c, 60, i * 0.0873), q = pol(c, c, 210, i * 0.0873); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#E2D6B8', 2, 'opacity="0.8"'); }).join('') + circ(c, c, 212, 'none', 'stroke="#C9A85A" stroke-width="5"') + range(8).map(i => { const a = i * 0.785, p = pol(c, c, 118, a); return `<g transform="translate(${f(p[0])} ${f(p[1])}) rotate(${f(a * 57.3 + 90)})">` + path('M0 -52 C26 -30 26 14 0 44 C-26 14 -26 -30 0 -52 Z', '#E9DDC0', 'stroke="#CDB47A" stroke-width="3"') + '</g>'; }).join('');
    if (k === 1) b += range(24).map(i => { const a = i * 0.2618, p = pol(c, c, 40, a), q = pol(c, c, i % 2 ? 150 : 208, a); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#C99A3A', i % 2 ? 3 : 5, 'opacity="0.75"') + circ(q[0], q[1], i % 2 ? 5 : 8, '#F2CF72'); }).join('') + circ(c, c, 220, 'none', 'stroke="#C99A3A" stroke-width="5"') + circ(c, c, 62, '#17171C', 'stroke="#C99A3A" stroke-width="5"');
    if (k === 2) {
      // Çini: lale ve karanfiller
      b += circ(c, c, 218, '#F4F8FB') + circ(c, c, 210, 'none', 'stroke="#1B4C86" stroke-width="6"');
      for (let i = 0; i < 12; i++) { const a = i * 0.5236, p = pol(c, c, 128, a); b += `<g transform="translate(${f(p[0])} ${f(p[1])}) rotate(${f(a * 57.3 + 90)})">` + (i % 2 ? path('M0 60 C-6 30 -5 20 0 6', 'none', 'stroke="#2E8C7A" stroke-width="6"') + path('M0 10 C-32 -4 -26 -44 -14 -62 C-8 -46 -4 -42 0 -66 C4 -42 8 -46 14 -62 C26 -44 32 -4 0 10 Z', '#C4362B', 'stroke="#8E1F18" stroke-width="3"') : path('M0 62 V10', 'none', 'stroke="#2E8C7A" stroke-width="6"') + path('M-4 44 C-34 30 -36 8 -30 -6 C-12 4 -4 22 -4 44 Z M4 44 C34 30 36 8 30 -6 C12 4 4 22 4 44 Z', '#36A795') + circ(0, -22, 26, '#2A66A6') + range(8).map(j => { const q = pol(0, -22, 24, j * 0.785); return circ(q[0], q[1], 8, '#4FB6C6'); }).join('') + circ(0, -22, 10, '#FFFFFF')) + '</g>'; }
      b += circ(c, c, 56, '#1B4C86') + range(8).map(j => { const q = pol(c, c, 34, j * 0.785); return ell(q[0], q[1], 17, 10, '#4FB6C6', `transform="rotate(${j * 45} ${f(q[0])} ${f(q[1])})"`); }).join('') + circ(c, c, 18, '#C4362B');
    }
    if (k === 3) b += range(12).map(i => { const p = pol(c, c, 20, i * 0.5236 + 0.262), q = pol(c, c, 368, i * 0.5236 + 0.262); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#B98A3E', 7); }).join('') + [110, 206].map(r => circ(c, c, r, 'none', 'stroke="#B98A3E" stroke-width="7"')).join('') + range(12).map(i => { const a = i * 0.5236, p = pol(c, c, 158, a); return circ(p[0], p[1], 26, '#FFFFFF', 'opacity="0.75" stroke="#B98A3E" stroke-width="5"'); }).join('') + circ(c, c, 60, '#FFFFFF', 'opacity="0.8" stroke="#B98A3E" stroke-width="6"');
    // Dakika yolu
    b += circ(c, c, 346, 'none', `stroke="${P.ring}" stroke-width="4"`) + circ(c, c, 368, 'none', `stroke="${P.rim}" stroke-width="8"`);
    for (let i = 0; i < 60; i++) { const a = i * 0.10472, big = i % 5 === 0, p = pol(c, c, 350, a), q = pol(c, c, big ? 366 : 362, a); b += line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, P.ink, big ? 9 : 4); }
    // Mine rakam plakaları
    for (let i = 0; i < 12; i++) {
      const a = i * 0.5236 - 1.5708, [x, y] = pol(c, c, 282, a), big = i % 3 === 0, r = big ? 58 : 47;
      b += circ(x, y + 3, r + 2, '#000000', 'opacity="0.25"') + circ(x, y, r, P.rim) + circ(x, y, r - 5, 'url(#pt)') + `<text x="${f(x)}" y="${f(y + (big ? 19 : 14))}" ${SERIF} font-size="${big ? 56 : i === 8 ? 34 : 41}" font-weight="bold" fill="${k === 2 ? (big ? '#C4362B' : '#1B4C86') : P.ink}" text-anchor="middle">${ROMAN[i]}</text>`;
    }
    return svg(760, 760, b, rg('fc', [[0, P.face[0]], [1, P.face[1]]], 0.42, 0.36, 0.72) + rg('pt', [[0, P.plate[0]], [1, P.plate[1]]], 0.4, 0.3, 0.8));
  }

  // ------------------------------------------------------------------
  //  Meydan: 1020x900, yer çizgisi y=430. night: yalnız yanan pencereler ve fener ışıkları
  function square(night) {
    const r = rnd(41), L = []; let b = '';
    const glow = (x, y, R, a) => circ(x, y, R, 'url(#lt)', `opacity="${a || 0.8}"`);
    function house(x, w, h, col, dk, o) {
      const y = 430 - h; let q = '';
      if (!night) {
        q += rect(x, y, w, h, col) + rect(x + w * 0.74, y, w * 0.26, h, dk, 0, 'opacity="0.45"') + rect(x - 6, y - 4, w + 12, 12, '#F4E9D2', 2) + rect(x - 6, y + 5, w + 12, 4, dk);
        if (o.roof === 'flat') q += rect(x + 10, y - 22, w - 20, 20, dk);
        else { q += path(`M${x - 12} ${y - 2} L${x + 18} ${y - 48} H${x + w - 18} L${x + w + 12} ${y - 2} Z`, '#B5543A') + path(`M${x + w * 0.62} ${y - 48} H${x + w - 18} L${x + w + 12} ${y - 2} H${x + w * 0.72} Z`, '#8A3A26') + range(3).map(i => line(`M${x - 4 + i * 9} ${y - 13 - i * 13} H${x + w + 4 - i * 9}`, '#8A3A26', 2.4, 'opacity="0.5"')).join('') + rect(x + w * 0.24, y - 70, 18, 32, '#8E5A44') + rect(x + w * 0.24 - 3, y - 73, 24, 7, '#D9B99A'); }
      }
      const cols = Math.floor(w / 50), rows = Math.floor((h - 96) / 74);
      for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
        const cx = x + w * (i + 0.5) / cols, by = y + 26 + j * 74 + 48, lit = r() < 0.6;
        if (night) { if (lit) q += rect(cx - 12, by - 40, 24, 40, '#FFD98A', o.arch ? 11 : 2) + glow(cx, by - 20, 40, 0.55); continue; }
        q += rect(cx - 16, by - 45, 32, 49, '#F7EEDA', o.arch ? 14 : 3) + rect(cx - 12, by - 40, 24, 40, '#5B7F95', o.arch ? 11 : 2) + path(`M${cx - 12} ${by} V${by - 28} L${cx + 6} ${by - 40} H${cx + 12} Z`, '#FFFFFF', 'opacity="0.2"') + rect(cx - 1, by - 40, 2.5, 40, '#F7EEDA') + rect(cx - 12, by - 22, 24, 2.5, '#F7EEDA');
        if (o.shut) q += rect(cx - 27, by - 42, 12, 44, o.shut, 2) + rect(cx + 15, by - 42, 12, 44, o.shut, 2) + range(5).map(k => rect(cx - 25, by - 38 + k * 8, 8, 2, '#00000040') + rect(cx + 17, by - 38 + k * 8, 8, 2, '#00000040')).join('');
        if (j === rows - 1 && o.flower) q += rect(cx - 18, by + 2, 36, 8, '#8A4A24', 2) + range(5).map(k => circ(cx - 14 + k * 7, by, 4.5, ['#E0503C', '#F2A0B4', '#F2C443'][k % 3])).join('');
      }
      // Dükkân katı
      if (night) q += rect(x + 12, 372, w - 24, 48, '#FFDf9A', 3) + glow(x + w / 2, 400, w * 0.6, 0.5);
      else {
        q += rect(x + 6, 352, w - 12, 78, '#4A2E1E', 3) + rect(x + 12, 372, w - 24, 50, '#8FB9C9', 2) + path(`M${x + 12} 422 L${x + 12} 390 L${x + w * 0.4} 372 H${x + w * 0.6} Z`, '#FFFFFF', 'opacity="0.28"') + rect(x + w / 2 - 14, 374, 28, 56, '#5E3A22', 2) + rect(x + w / 2 - 9, 380, 18, 28, '#A9CBD8', 1);
        const n = Math.round(w / 18), sw = (w + 8) / n; for (let i = 0; i < n; i++) q += path(`M${f(x - 4 + i * sw)} 346 h${f(sw)} v22 q${f(-sw / 2)} 10 ${f(-sw)} 0 Z`, i % 2 ? '#FFFFFF' : o.awn);
        q += rect(x + 14, 326, w - 28, 22, dk, 4) + `<text x="${x + w / 2}" y="343" ${SANS} font-size="17" font-weight="bold" fill="#FFF3D6" text-anchor="middle" letter-spacing="1">${o.name}</text>`;
      }
      return q;
    }
    b += house(-34, 138, 312, '#E9C27E', '#A9793C', { shut: '#3E7A6A', awn: '#C23A28', name: 'LOKUM', flower: 1 });
    b += house(108, 122, 268, '#D98F7A', '#99523E', { arch: 1, awn: '#2F62A6', name: 'KİTAP' });
    b += house(234, 100, 226, '#A9C4B4', '#5F8672', { shut: '#F4EFE2', awn: '#D9A62E', name: 'ÇAY', flower: 1, roof: 'flat' });
    b += house(690, 104, 236, '#E7D9BE', '#A9946A', { arch: 1, awn: '#3E7A6A', name: 'PASTA', roof: 'flat' });
    b += house(798, 118, 290, '#8FB0CC', '#56789A', { shut: '#F4EFE2', awn: '#C23A28', name: 'SAATÇİ' });
    b += house(920, 140, 322, '#E2A35E', '#A56A2C', { arch: 1, awn: '#2F62A6', name: 'FIRIN', flower: 1 });
    if (!night) {
      // Zemin: kulenin çevresinde halka halka taş
      b += '<clipPath id="gc"><rect x="0" y="430" width="1020" height="470"/></clipPath><g clip-path="url(#gc)">' + rect(0, 430, 1020, 470, 'url(#gr)');
      const C = [510, 486]; b += '<g opacity="0.9">';
      for (let i = 11; i >= 1; i--) { const R = 90 + i * 74; b += ell(C[0], C[1], R, R * 0.36, i % 2 ? '#DCCDAE' : '#CDBC99', 'stroke="#A8966F" stroke-width="2"'); }
      b += '</g>';
      for (let i = 0; i < 36; i++) { const a = i * 0.1745, p = [C[0] + Math.cos(a) * 240, C[1] + Math.sin(a) * 86], q = [C[0] + Math.cos(a) * 1000, C[1] + Math.sin(a) * 360]; if (q[1] > 432 && p[1] > 432) b += line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#A8966F', 2, 'opacity="0.55"'); }
      b += '</g>' + rect(0, 428, 1020, 6, '#A08D68');
      // Kaldırım gölgesi
      b += rect(-10, 430, 356, 12, '#5A4A2E', 0, 'opacity="0.3"') + rect(684, 430, 350, 12, '#5A4A2E', 0, 'opacity="0.3"');
      const tree = (x, y, s) => { const R = rnd(x); return `<g transform="translate(${x} ${y}) scale(${s})">` + ell(0, 4, 46, 10, '#3A2E18', 'opacity="0.3"') + path('M-9 0 Q-5 -60 -12 -96 L14 -96 Q5 -60 10 0 Z', '#7A5232') + [[0, -148, 60], [-44, -120, 42], [44, -122, 44], [-22, -178, 44], [26, -176, 42]].map(p => circ(p[0], p[1], p[2], '#4E8A4A')).join('') + [[-10, -156, 46], [-46, -128, 28], [34, -132, 28], [-24, -186, 28]].map(p => circ(p[0], p[1], p[2], '#6BA85C')).join('') + range(16).map(() => circ(-60 + R() * 110, -200 + R() * 100, 5 + R() * 6, R() < 0.5 ? '#8CC474' : '#4E8A4A', 'opacity="0.8"')).join('') + '</g>'; };
      b += tree(316, 446, 0.72) + tree(704, 446, 0.72);
      const planter = x => ell(x, 520, 44, 9, '#3A2E18', 'opacity="0.3"') + path(`M${x - 34} 484 h68 l-8 34 h-52 Z`, '#B5653E') + rect(x - 38, 478, 76, 10, '#CC7E54', 3) + range(9).map(i => circ(x - 30 + i * 7.6, 474 - (i % 3) * 5, 8, ['#5F9A50', '#7DB868'][i % 2])).join('') + range(6).map(i => circ(x - 25 + i * 10, 466 - (i % 2) * 6, 5.5, ['#E0503C', '#FFFFFF', '#F2C443'][i % 3])).join('');
      b += planter(168) + planter(852);
      // Simit arabası
      b += ell(930, 640, 74, 14, '#3A2E18', 'opacity="0.3"') + rect(866, 556, 128, 62, '#C23A28', 6) + rect(866, 556, 128, 10, '#E8705A', 4) + `<text x="930" y="600" ${SANS} font-size="27" font-weight="bold" fill="#FFF3D6" text-anchor="middle">SİMİT</text>` + rect(872, 506, 116, 52, '#DDF1F7', 4, 'opacity="0.75" stroke="#F2CF72" stroke-width="4"') + range(5).map(i => circ(888 + i * 21, 544, 9, 'none', 'stroke="#C67A2E" stroke-width="6"')).join('') + range(4).map(i => circ(898 + i * 21, 528, 9, 'none', 'stroke="#D98A3A" stroke-width="6"')).join('') + path('M856 508 Q930 470 1004 508 Z', '#C23A28') + path('M892 494 Q930 476 968 494 L974 508 H886 Z', '#FFFFFF') + [892, 968].map(x => circ(x, 624, 18, '#4A2E1E') + circ(x, 624, 12, '#D9A62E') + circ(x, 624, 4, '#4A2E1E')).join('');
      // Bank
      b += ell(92, 636, 78, 12, '#3A2E18', 'opacity="0.3"') + [32, 146].map(x => rect(x, 590, 8, 46, '#2E3A3E', 2)).join('') + range(3).map(i => rect(18, 566 + i * 13, 150, 9, '#A8683A', 3)).join('') + rect(14, 606, 158, 10, '#C08048', 3);
    }
    // Fenerler
    for (const x of [262, 758]) {
      if (night) b += glow(x, 330, 120, 0.95) + glow(x, 330, 46, 1) + rect(x - 11, 312, 22, 34, '#FFF3C4', 5) + ell(x, 540, 120, 24, 'url(#lt)', 'opacity="0.55"');
      else b += ell(x, 540, 26, 6, '#3A2E18', 'opacity="0.35"') + rect(x - 5, 350, 10, 188, '#2E3A3E', 3) + rect(x - 14, 524, 28, 14, '#2E3A3E', 4) + rect(x - 9, 440, 18, 8, '#4A5A60', 3) + path(`M${x - 18} 350 L${x - 13} 308 H${x + 13} L${x + 18} 350 Z`, '#2E3A3E') + path(`M${x - 13} 346 L${x - 10} 313 H${x + 10} L${x + 13} 346 Z`, '#FFF1C6') + path(`M${x - 18} 308 L${x} 288 L${x + 18} 308 Z`, '#2E3A3E') + circ(x, 286, 4, '#F2CF72');
    }
    return svg(1020, 900, b, lg('gr', [[0, '#D9CAA9'], [1, '#B8A67F']], 1) + rg('lt', [[0, '#FFDE8E', 0.9], [0.4, '#FFC45A', 0.35], [1, '#FFB040', 0]], 0.5, 0.5, 0.5));
  }
  /** Uzak manzara: deniz, tepeler, Galata, köprü. Rengi oyunda saate göre çarpılır. 1020x420 */
  function farCity() {
    const r = rnd(9); let b = path('M0 220 Q160 120 330 190 T680 170 T1020 200 V420 H0 Z', '#C6DAE4') + path('M0 260 Q200 180 420 240 T820 220 T1020 250 V420 H0 Z', '#AFC9D6');
    // Köprü
    b += line('M-20 292 H1040', '#9BB7C6', 7) + [250, 770].map(x => rect(x - 5, 156, 10, 150, '#8FAEBE')).join('') + line('M-20 250 Q120 300 250 160 Q510 420 770 160 Q900 300 1040 250', '#8FAEBE', 4) + range(28).map(i => { const x = 272 + i * 17.8, t = (x - 510) / 260; return line(`M${f(x)} ${f(289 - Math.abs(t) * Math.abs(t) * 128)} V292`, '#A3BECB', 1.6); }).join('');
    // Kule ve kubbe
    b += rect(86, 170, 54, 190, '#9DB9C7') + rect(78, 160, 70, 16, '#8FAEBE') + path('M80 160 L113 78 L146 160 Z', '#86A6B7') + rect(110, 58, 5, 24, '#86A6B7');
    b += path('M846 300 A62 62 0 0 1 970 300 Z', '#9DB9C7') + path('M874 262 A34 34 0 0 1 942 262 Z', '#A9C3CF') + [826, 986].map(x => rect(x - 5, 170, 10, 190, '#9DB9C7') + rect(x - 8, 214, 16, 7, '#8FAEBE') + path(`M${x - 7} 170 L${x} 130 L${x + 7} 170 Z`, '#86A6B7')).join('');
    for (let i = 0; i < 26; i++) { const x = i * 41 - 10, h = 34 + r() * 54, w = 36 + r() * 14; b += rect(x, 372 - h, w, h + 50, ['#A5BECB', '#B2C8D3', '#9AB5C3'][i % 3]) + range(4).map(k => rect(x + 7 + (k % 2) * 14, 380 - h + Math.floor(k / 2) * 18, 7, 9, '#8AA8B8')).join(''); }
    return svg(1020, 420, b);
  }
  function cloud(k) {
    const P = k ? [[60, 74, 30], [100, 56, 40], [148, 50, 46], [200, 62, 38], [240, 78, 26]] : [[50, 70, 28], [92, 54, 38], [136, 66, 32], [172, 78, 22]];
    return svg(k ? 280 : 210, 116, rect(P[0][0] - 24, 74, P[P.length - 1][0] - P[0][0] + 48, 28, '#E3EEF4', 14) + P.map(p => circ(p[0], p[1] + 4, p[2], '#E3EEF4')).join('') + P.map(p => circ(p[0] - 2, p[1] - 4, p[2] * 0.92, '#FFFFFF')).join(''));
  }
  /** Açılışta arkası dönük kalabalık: 1020x250 */
  function crowd(k) {
    const r = rnd(k ? 77 : 23), C = ['#C8553D', '#3E6FA3', '#4F8F6A', '#E0A93B', '#7C5BA6', '#D37FA0', '#4A4F5C', '#E8E2D4'], H = ['#2A1D15', '#5A3A22', '#8C6A44', '#B9B4AC', '#1F1A18', '#A0522D'], S = ['#F2C9A1', '#DDA77B', '#B57D53'];
    let b = ''; const n = k ? 10 : 12;
    for (let i = 0; i < n; i++) {
      const x = (i + 0.5) * 1020 / n + (r() - 0.5) * 30, y = 92 + r() * 46, s = 0.92 + r() * 0.26, c = C[Math.floor(r() * 8)], h = H[Math.floor(r() * 6)], sk = S[Math.floor(r() * 3)], up = r();
      b += `<g transform="translate(${f(x)} ${f(y)}) scale(${f(s)})">`;
      if (up < 0.34) b += line('M-40 74 Q-62 20 -50 -34', c, 22) + circ(-50, -42, 13, sk);
      if (up > 0.2 && up < 0.5) b += line('M40 74 Q62 20 52 -34', c, 22) + circ(52, -42, 13, sk);
      if (up > 0.86) b += line('M40 74 Q56 30 40 -16', c, 22) + rect(20, -52, 40, 28, '#22262C', 5) + rect(24, -48, 32, 20, '#8FC7E2', 2) + circ(40, -20, 11, sk);
      b += path('M-56 190 V84 Q-54 46 -20 42 H20 Q54 46 56 84 V190 Z', c) + path('M20 42 Q54 46 56 84 V190 H26 Z', '#00000026') + rect(-12, 26, 24, 24, sk, 8) + circ(0, 0, 34, sk) + circ(-34, 6, 7, sk) + circ(34, 6, 7, sk);
      const t = Math.floor(r() * 4);
      b += t === 0 ? path('M-36 16 Q-42 -40 0 -42 Q42 -40 36 16 Q24 34 0 34 Q-24 34 -36 16 Z', h) : t === 1 ? path('M-38 60 Q-46 -42 0 -44 Q46 -42 38 60 Q20 70 0 68 Q-20 70 -38 60 Z', h) : t === 2 ? path('M-36 8 Q-40 -40 0 -42 Q40 -40 36 8 Q18 26 0 26 Q-18 26 -36 8 Z', h) + circ(0, -48, 16, h) : path('M-36 6 Q-38 -30 0 -32 Q38 -30 36 6 Q18 24 0 24 Q-18 24 -36 6 Z', h) + path('M-40 -10 Q-34 -50 0 -50 Q34 -50 40 -10 Q0 -22 -40 -10 Z', C[(i + 3) % 8]);
      b += '</g>';
    }
    return svg(1020, 250, b);
  }

  // ------------------------------------------------------------------
  //  Dökümhane ve çan
  const BELL = [0.98, 0.8, 0.69, 0.63, 0.6, 0.57, 0.52, 0.42, 0.24]; // yarı genişlik (ağızdan tepeye), MiniCast.BellHalf ile aynı
  const bellD = (cx, bot, R) => { const P = range(33).map(i => { const q = i / 32 * 8, k = Math.min(7, Math.floor(q)); return [(BELL[k] + (BELL[k + 1] - BELL[k]) * (q - k)) * R, bot - i / 32 * 2 * R]; }); return 'M' + P.map(p => `${f(cx + p[0])} ${f(p[1])}`).join(' L') + ' L' + P.slice().reverse().map(p => `${f(cx - p[0])} ${f(p[1])}`).join(' L') + ' Z'; };
  function foundry() {
    const r = rnd(5); let b = rect(0, 0, 1020, 1700, '#3A2520');
    for (let j = 0; j < 48; j++) for (let i = -1; i < 14; i++) { const x = i * 80 + (j % 2) * 40, y = j * 30; b += rect(x + 2, y + 2, 76, 26, ['#4E322A', '#5A3A30', '#482D26', '#553529'][Math.floor(r() * 4)], 3); }
    b += rect(0, 0, 1020, 1440, 'url(#dk)');
    for (const x of [90, 390, 690]) { b += path(archD(x + 120, 420, 230, 330), '#1C1210') + path(archD(x + 120, 412, 210, 312), 'url(#sk)') + range(3).map(i => rect(x + 60 + i * 56, 110, 7, 302, '#1C1210')).join('') + range(4).map(i => rect(x + 15, 170 + i * 62, 210, 7, '#1C1210')).join('') + rect(x, 408, 240, 18, '#6A4A3C', 3); }
    // Ray ve vinç kirişi
    b += rect(0, 470, 1020, 34, '#20262C') + rect(0, 470, 1020, 8, '#59666E') + range(17).map(i => circ(30 + i * 60, 490, 5, '#59666E')).join('');
    // Ocak
    b += rect(770, 760, 280, 700, '#2A1A16', 20) + rect(782, 772, 260, 690, '#6A3E30', 16) + range(16).map(j => range(4).map(i => rect(786 + i * 66 + (j % 2) * 24, 778 + j * 42, 60, 37, j % 3 ? '#7A4838' : '#8A5442', 3)).join('')).join('') + path(archD(908, 1240, 190, 250), '#1C0E0A') + path(archD(908, 1236, 164, 226), 'url(#fr)') + [[850, 60], [884, 100], [920, 74], [956, 92]].map(p => path(`M${p[0] - 20} 1236 Q${p[0] - 26} ${1236 - p[1]} ${p[0]} ${1236 - p[1] * 1.7} Q${p[0] + 24} ${1236 - p[1]} ${p[0] + 20} 1236 Z`, '#FFE89A', 'opacity="0.85"')).join('') + circ(908, 1140, 330, 'url(#gw)');
    // Duvarda aletler
    b += rect(40, 700, 190, 14, '#6A4A34', 4) + rect(62, 712, 10, 210, '#8A5530', 4) + rect(44, 912, 46, 30, '#7C868E', 5) + rect(122, 712, 10, 250, '#5F6870', 4) + path('M104 962 h46 l-8 46 h-30 Z', '#7C868E') + rect(186, 712, 9, 190, '#8A5530', 4) + path('M168 902 q22 40 46 0 l-6 40 h-34 Z', '#59626A');
    b += rect(0, 1440, 1020, 260, 'url(#fl)') + rect(0, 1440, 1020, 8, '#7A5E50') + range(9).map(i => line(`M${510 + (i - 4) * 90} 1448 L${510 + (i - 4) * 230} 1700`, '#241814', 4, 'opacity="0.6"')).join('') + [1500, 1580].map(y => line(`M0 ${y} H1020`, '#241814', 4, 'opacity="0.5"')).join('');
    return svg(1020, 1700, b, lg('dk', [[0, '#180C0A', 0.1], [0.6, '#180C0A', 0.3], [1, '#180C0A', 0.55]], 1) + lg('sk', [[0, '#3E5C80'], [1, '#C98A6A']], 1) + rg('fr', [[0, '#FFF3B0'], [0.5, '#FF9A2A'], [1, '#B32A0C']], 0.5, 0.8, 0.8) + rg('gw', [[0, '#FF9A3A', 0.5], [1, '#FF6A1A', 0]], 0.5, 0.5, 0.5) + lg('fl', [[0, '#4E3A30'], [1, '#2A1E18']], 1));
  }
  /** Kum kalıbı: çan biçimli boşluğu delik. Boşluk (400, 180-700), yarıçap 260; döküm ağzı üstte. 800x840 */
  function moldBox() {
    const r = rnd(31), hole = bellD(400, 700, 260), fun = 'M318 60 H482 L440 186 H360 Z';
    let b = `<mask id="h"><rect width="800" height="840" fill="#fff"/><path d="${hole}" fill="#000"/><path d="${fun}" fill="#000"/></mask><g mask="url(#h)">` + rect(18, 60, 764, 760, '#000', 26, 'opacity="0.4"');
    b += rect(10, 40, 780, 764, '#4E2E18', 24) + rect(10, 36, 780, 758, 'url(#wd)', 24) + range(7).map(i => rect(10, 60 + i * 108, 780, 3, '#3A1E0C', 0, 'opacity="0.5"')).join('') + rect(52, 60, 696, 712, '#8A6438', 10) + rect(56, 64, 688, 704, 'url(#sd)', 8);
    for (let i = 0; i < 420; i++) b += circ(62 + r() * 676, 70 + r() * 692, 1.5 + r() * 3.4, r() < 0.5 ? '#F0D3A0' : '#9A7444', `opacity="${f(0.3 + r() * 0.4)}"`);
    b += `<path d="${hole}" fill="none" stroke="#7A5226" stroke-width="22" opacity="0.65"/><path d="${fun}" fill="none" stroke="#7A5226" stroke-width="20" opacity="0.6"/>`;
    for (const x of [10, 748]) b += [120, 400, 680].map(y => rect(x, y, 42, 60, '#59626A', 6) + rect(x + 3, y + 3, 36, 48, '#8E99A2', 5) + circ(x + 21, y + 16, 5, '#39424B') + circ(x + 21, y + 40, 5, '#39424B')).join('');
    b += '</g>' + `<path d="${hole}" fill="none" stroke="#3A2412" stroke-width="5" opacity="0.8"/>`;
    return svg(800, 840, b, WOOD + rg('sd', [[0, '#DDB87E'], [1, '#B98C52']], 0.45, 0.35, 0.8));
  }
  /** Çan: ağzı 640, tepesi 120, ortası 300, yarıçap 260. 600x720 */
  function bell() {
    const d = bellD(300, 640, 260); let b = path('M256 128 Q250 60 300 56 Q350 60 344 128', 'none', 'stroke="#6B4312" stroke-width="34"') + path('M256 128 Q250 62 300 58 Q350 62 344 128', 'none', 'stroke="#D29A3E" stroke-width="22"') + circ(300, 668, 34, '#5A3A12') + circ(292, 660, 15, '#B9853A');
    b += path(d, '#5A3A12', 'transform="translate(0 6)"') + path(d, 'url(#b)') + `<clipPath id="k"><path d="${d}"/></clipPath><g clip-path="url(#k)">`;
    for (const y of [214, 232, 470, 488, 566, 584]) b += path(`M30 ${y} Q300 ${y + 26} 570 ${y}`, 'none', 'stroke="#7E5216" stroke-width="6" opacity="0.75"') + path(`M30 ${y - 4} Q300 ${y + 22} 570 ${y - 4}`, 'none', 'stroke="#FFE7A2" stroke-width="3" opacity="0.7"');
    b += range(7).map(i => { const x = 156 + i * 48, y = 536 + Math.sin(i / 6 * Math.PI) * 12; return `<g transform="translate(${x} ${f(y)})">` + path('M0 -20 L8 -6 L22 0 L8 6 L0 20 L-8 6 L-22 0 L-8 -6 Z', '#F6D27A', 'stroke="#8A5E18" stroke-width="2.5"') + '</g>'; }).join('');
    b += circ(300, 356, 62, '#8A5E18') + circ(300, 354, 58, '#E0AA48') + circ(300, 354, 46, '#C08A30') + range(12).map(i => { const p = pol(300, 354, 38, i * 0.5236), q = pol(300, 354, 46, i * 0.5236); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#FFE7A2', 4); }).join('') + line('M300 354 V324 M300 354 L322 366', '#FFF3C4', 6);
    b += path('M196 640 Q206 380 236 190 Q180 300 130 640 Z', '#FFFFFF', 'opacity="0.38"') + path('M420 200 Q440 400 500 640 H570 V200 Z', '#3A1E06', 'opacity="0.26"') + '</g>' + path('M42 622 Q300 664 558 622 L560 642 Q300 690 40 642 Z', '#F2C868', 'stroke="#7E5216" stroke-width="4"');
    return svg(600, 720, b, lg('b', [[0, '#A8701E'], [0.25, '#F6D27A'], [0.55, '#CF9436'], [1, '#7A4C12']]));
  }
  /** Pota: dönme noktası (240,190), ağzı sağda (452,84). 480x420 */
  function pot() {
    let b = path('M40 70 H400 L356 360 Q330 402 220 402 Q110 402 84 360 Z', '#17191C', 'transform="translate(0 6)"') + path('M40 66 H400 L356 356 Q330 398 220 398 Q110 398 84 356 Z', 'url(#p)') + path('M372 60 L462 78 Q440 110 392 134 Z', '#2A2E33') + path('M376 64 L454 80 Q434 104 394 124 Z', '#5F6870');
    b += ell(222, 68, 186, 34, '#17191C') + ell(222, 64, 184, 32, '#6F7A83') + ell(222, 66, 164, 24, '#7A2A08') + ell(222, 68, 158, 21, 'url(#h)') + ell(190, 64, 60, 7, '#FFFBE0', 'opacity="0.9"') + path('M360 62 L452 80 L440 90 L366 82 Z', '#FFC24A');
    b += rect(56, 176, 330, 22, '#8E99A2', 6) + rect(56, 176, 330, 7, '#DCE3E8', 4) + range(7).map(i => circ(76 + i * 48, 187, 5, '#39424B')).join('') + circ(240, 190, 34, '#17191C') + circ(240, 188, 30, '#9AA5AE') + circ(240, 188, 12, '#2A2E33') + path('M96 210 Q110 350 170 380 Q120 380 100 350 Z', '#FFFFFF', 'opacity="0.18"');
    return svg(480, 420, b, lg('p', [[0, '#6F7A83'], [0.35, '#4A5259'], [1, '#22262A']]) + lg('h', [[0, '#FFF3A8'], [0.5, '#FFC24A'], [1, '#FF8A1E']]));
  }

  // ------------------------------------------------------------------
  //  Kadran atölyesi: ferah hol, kadranı taşıyan ahşap ayaklık. 1020x1700, kadranın ortası (510,730)
  function hall() {
    const r = rnd(15); let b = rect(0, 0, 1020, 1700, 'url(#wl)');
    // Çatı makasları ve ışıklık
    b += rect(0, 0, 1020, 230, '#BFE0EA') + range(8).map(i => rect(i * 146 - 6, 0, 10, 230, '#4A5E66')).join('') + rect(0, 110, 1020, 10, '#4A5E66') + path('M0 220 H1020 V252 H0 Z', '#5F7680') + range(7).map(i => line(`M${i * 170} 252 L${i * 170 + 85} 330 L${i * 170 + 170} 252`, '#5F7680', 9)).join('') + rect(0, 326, 1020, 14, '#4A5E66');
    // Duvar kâğıdı: mavi kopya planlar
    const plan = (x, y, w, h, a, k) => `<g transform="translate(${x} ${y}) rotate(${a})">` + rect(4, 6, w, h, '#000', 4, 'opacity="0.2"') + rect(0, 0, w, h, '#2F66A0', 4) + range(Math.floor(w / 20)).map(i => rect(i * 20, 0, 1, h, '#FFFFFF', 0, 'opacity="0.18"')).join('') + range(Math.floor(h / 20)).map(i => rect(0, i * 20, w, 1, '#FFFFFF', 0, 'opacity="0.18"')).join('') + (k ? circ(w / 2, h / 2, w * 0.34, 'none', 'stroke="#FFFFFF" stroke-width="3"') + range(12).map(i => { const p = pol(w / 2, h / 2, w * 0.28, i * 0.5236), q = pol(w / 2, h / 2, w * 0.34, i * 0.5236); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#FFFFFF', 3); }).join('') : line(`M${w * 0.3} ${h * 0.9} V${h * 0.35} L${w * 0.5} ${h * 0.1} L${w * 0.7} ${h * 0.35} V${h * 0.9} Z M${w * 0.3} ${h * 0.55} H${w * 0.7}`, '#FFFFFF', 3)) + '</g>';
    b += plan(28, 400, 130, 170, -4, 0) + plan(866, 390, 140, 150, 5, 1) + plan(20, 1000, 120, 120, 3, 1);
    // Ahşap ayaklık
    b += path('M250 380 L306 380 L190 1330 L120 1330 Z', '#6B4022') + path('M256 380 L296 380 L178 1330 L132 1330 Z', '#A8703C') + path('M770 380 L714 380 L830 1330 L900 1330 Z', '#6B4022') + path('M764 380 L724 380 L842 1330 L888 1330 Z', '#93602F') + rect(196, 356, 628, 50, '#6B4022', 8) + rect(200, 356, 620, 40, '#B9793E', 8) + rect(150, 1140, 720, 44, '#6B4022', 6) + rect(154, 1140, 712, 34, '#A8703C', 6) + [240, 780].map(x => circ(x, 376, 11, '#59626A') + circ(x, 374, 8, '#DCE3E8')).join('');
    b += rect(0, 1330, 1020, 370, 'url(#fl)') + range(8).map(i => rect(0, 1330 + i * i * 6 + i * 8, 1020, 3, '#7A5A38', 0, 'opacity="0.5"')).join('') + range(11).map(i => line(`M${510 + (i - 5) * 100} 1330 L${510 + (i - 5) * 210} 1700`, '#7A5A38', 3, 'opacity="0.4"')).join('');
    // Boya kutuları, merdiven
    b += rect(24, 1262, 70, 74, '#DCE3E8', 6) + rect(24, 1262, 70, 16, '#2F62A6', 4) + path('M40 1278 q4 26 10 0 Z', '#2F62A6') + rect(70, 1290, 56, 60, '#DCE3E8', 6) + rect(70, 1290, 56, 14, '#D9A62E', 4) + rect(936, 860, 12, 490, '#8A5530', 4) + rect(1000, 860, 12, 490, '#8A5530', 4) + range(9).map(i => rect(940, 890 + i * 52, 66, 10, '#B9793E', 3)).join('');
    return svg(1020, 1700, b, lg('wl', [[0, '#E9E2D0'], [0.8, '#CFC3A8'], [1, '#B9AA8A']], 1) + lg('fl', [[0, '#B08A5C'], [1, '#7E5E3A']], 1));
  }

  // ------------------------------------------------------------------
  //  Kulenin içi: arkadan görünen kadranın yuvası (510,480) r 236; demir çerçeve; ahşap döşeme. 1020x1900
  function room() {
    const r = rnd(27); let b = rect(0, 0, 1020, 1900, '#5B4A3C');
    for (let j = 0; j < 27; j++) for (let i = -1; i < 9; i++) { const x = i * 130 + (j % 2) * 65, y = j * 66; b += rect(x + 2, y + 2, 126, 62, ['#7A6652', '#6E5B48', '#806B56', '#74604C', '#685542'][Math.floor(r() * 5)], 8) + rect(x + 8, y + 6, 110, 5, '#FFF1D0', 3, 'opacity="0.12"'); }
    b += rect(0, 0, 1020, 1900, 'url(#vg)');
    // Kadranın yuvası
    b += circ(510, 480, 282, '#3A2C20') + circ(510, 478, 276, '#A08A68') + range(24).map(i => { const a = i * 0.2618, p = pol(510, 478, 240, a), q = pol(510, 478, 276, a); return line(`M${f(p[0])} ${f(p[1])} L${f(q[0])} ${f(q[1])}`, '#5E4C36', 4); }).join('') + circ(510, 480, 242, '#241A12');
    // Kirişler
    for (const x of [18, 930]) b += rect(x + 6, 0, 74, 1700, '#000', 0, 'opacity="0.25"') + rect(x, 0, 74, 1700, 'url(#wd)') + range(7).map(i => line(`M${x + 12 + i * 9} 0 Q${x + 18 + i * 8} 800 ${x + 10 + i * 9} 1700`, '#3A1E0C', 2, 'opacity="0.35"')).join('');
    b += rect(0, 150, 1020, 60, '#4E2E18', 0, 'opacity="0"') + path('M92 780 L250 1000 L92 1000 Z', 'none');
    // Demir çerçeve
    const bar = (x, y, w, h) => rect(x + 5, y + 7, w, h, '#000', 6, 'opacity="0.35"') + rect(x, y, w, h, '#1F282D', 6) + rect(x + 3, y + 3, w - 6, h - 6, 'url(#ir)', 5);
    b += bar(130, 790, 36, 720) + bar(854, 790, 36, 720) + bar(110, 780, 800, 38) + bar(110, 1290, 800, 34) + [148, 872].map(x => [799, 1050, 1307, 1470].map(y => circ(x, y, 10, '#1F282D') + circ(x - 1, y - 2, 7, '#93A2AA')).join('')).join('');
    b += line('M166 1290 Q240 1240 260 1140 M854 1290 Q780 1240 760 1140', '#1F282D', 14) + line('M166 1288 Q240 1238 260 1138 M854 1288 Q780 1238 760 1138', '#5C6C74', 7);
    b += rect(0, 1510, 1020, 390, 'url(#fd)') + range(9).map(i => rect(0, 1510 + i * 44, 1020, 4, '#2E1A0C', 0, 'opacity="0.55"')).join('') + rect(0, 1504, 1020, 12, '#B9793E') + range(14).map(() => rect(r() * 980, 1514 + Math.floor(r() * 8) * 44, 4, 40, '#2E1A0C', 0, 'opacity="0.5"')).join('');
    return svg(1020, 1900, b, WOOD + rg('vg', [[0, '#FFE2A8', 0.22], [0.5, '#1A0E06', 0.05], [1, '#1A0E06', 0.6]], 0.5, 0.3, 0.75) + lg('ir', [[0, '#7E8F98'], [0.5, '#53626A'], [1, '#35424A']]) + lg('fd', [[0, '#8A5A32'], [1, '#4E2E16']], 1));
  }
  /** Taş ağırlık: 150x230, halkası (75,14) */
  function weight() {
    let b = circ(75, 22, 15, 'none', 'stroke="#22292E" stroke-width="10"') + circ(75, 22, 15, 'none', 'stroke="#8E99A2" stroke-width="5"') + rect(17, 46, 122, 178, '#000', 16, 'opacity="0.35"') + rect(14, 40, 122, 178, '#22292E', 16) + rect(18, 44, 114, 170, 'url(#w)', 13) + rect(14, 78, 122, 14, '#22292E') + rect(14, 166, 122, 14, '#22292E') + rect(14, 78, 122, 5, '#B9C2C9') + rect(14, 166, 122, 5, '#B9C2C9') + `<text x="75" y="142" ${SANS} font-size="34" font-weight="bold" fill="#22292E" text-anchor="middle">200</text>`;
    return svg(150, 230, b, lg('w', [[0, '#DCE3E8'], [0.35, '#9AA5AE'], [1, '#4E5A62']]));
  }
  /** Sarkacın topuzu: 220x220 */
  const bob = () => svg(220, 220, circ(116, 120, 98, '#000', 'opacity="0.35"') + circ(110, 110, 100, '#6B4312') + circ(110, 109, 96, 'url(#b)') + circ(110, 109, 74, 'none', 'stroke="#8A5E18" stroke-width="5"') + circ(110, 109, 70, 'none', 'stroke="#FFF1BE" stroke-width="2.5"') + range(8).map(i => { const p = pol(110, 109, 44, i * 0.785); return ell(p[0], p[1], 20, 10, '#C08A30', `transform="rotate(${i * 45} ${f(p[0])} ${f(p[1])})" stroke="#8A5E18" stroke-width="2.5"`); }).join('') + circ(110, 109, 17, '#8A5E18') + circ(108, 107, 12, '#FFE7A2') + path('M34 84 Q50 34 104 24 Q64 50 52 98 Z', '#FFFFFF', 'opacity="0.55"'), rg('b', [[0, '#FFEDB0'], [0.5, '#E3B03C'], [1, '#A8701E']], 0.36, 0.3, 0.8));

  const FN = { towBase, towFloor, towHouse, trimBase, trimFloor, trimHouse, towRoof, trimRoof, towDial, square, farCity, cloud, crowd, foundry, moldBox, bell, pot, hall, room, weight, bob, facade, fountain, tulips, tram, plane, teaTable };
  for (const k of Object.keys(FN)) Art['tower_' + k] = FN[k];

  function towerJobs() {
    const J = [], add = (file, fn, args, scale, quant, format) => {
      const m = /viewBox="0 0 ([\d.]+) ([\d.]+)"/.exec(FN[fn].apply(null, args));
      J.push({ file: 'Kule/' + file, fn: 'tower_' + fn, args, w: +m[1], h: +m[2], scale: scale || 1, trim: false, quantize: quant !== false && !format, format, bg: format ? '#201612' : undefined });
    };
    for (let m = 0; m < 4; m++) add('dial' + m, 'towDial', [m]);
    for (let q = 0; q < MAT.length; q++) { const b = 'b' + q % 4 + ['', 'a', 'b', 'c', 'd'][q >> 2]; add(b + '_base', 'towBase', [q], 1.5); add(b + '_floor', 'towFloor', [q], 1.5); add(b + '_house', 'towHouse', [q], 1.5); }
    add('t_base', 'trimBase', [], 1.5); add('t_floor', 'trimFloor', [], 1.5); add('t_house', 'trimHouse', [], 1.5);
    for (const k of [1, 2, 4]) ['base', 'floor', 'house'].forEach((p, i) => add('c' + k + '_' + p, 'facade', [k, i], 1.5));
    add('fountain', 'fountain', [], 1.2); add('tulips', 'tulips', [], 1.4); add('tram', 'tram', [], 1.4); add('plane', 'plane', [], 1.2); add('tea', 'teaTable', [], 1.2);
    for (let k = 0; k < 5; k++) { add('roof' + k, 'towRoof', [k], 1.5); add('t_roof' + k, 'trimRoof', [k], 1.5); }
    add('square', 'square', [false], 1.2); add('lights', 'square', [true], 0.6, false); add('far', 'farCity', []);
    add('cloud0', 'cloud', [0]); add('cloud1', 'cloud', [1]); add('crowd0', 'crowd', [0], 1, false); add('crowd1', 'crowd', [1], 1, false);
    add('foundry', 'foundry', [], 1, false, 'jpg'); add('mold', 'moldBox', []); add('bell', 'bell', []); add('pot', 'pot', []);
    add('hall', 'hall', [], 1, false, 'jpg'); add('room', 'room', [], 1, false, 'jpg'); add('weight', 'weight', [], 1.3); add('bob', 'bob', [], 1.3);
    return J;
  }
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(towerJobs());
})(typeof window !== 'undefined' ? window : globalThis);
