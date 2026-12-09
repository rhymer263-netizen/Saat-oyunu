// Giriş ekranı (ana menü) çizimleri: akşam vakti saatçi dükkânının önü (arkada şehir silueti), oyunun logosu
// ve gökyüzünde süzülen martı. art.js'ten sonra yüklenir ve window.Art'a eklenir. Hepsi bu proje için elle
// tasarlandı. Sahnedeki bazı noktaların yeri (pencereler, kapı, lamba, baca) MenuScreen.cs'te de kullanılır:
// biri değişirse ötekini de değiştir.
(function (global) {
  'use strict';
  const Art = global.Art;
  const shade = Art.shade;

  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }
  const f1 = v => (Math.round(v * 10) / 10).toString();
  const poly = (pts, fill, extra) => `<polygon points="${pts.map(p => f1(p[0]) + ',' + f1(p[1])).join(' ')}" fill="${fill}" ${extra || ''}/>`;
  const rect = (x, y, w, h, fill, extra) => `<rect x="${f1(x)}" y="${f1(y)}" width="${f1(w)}" height="${f1(h)}" fill="${fill}" ${extra || ''}/>`;
  const SERIF = 'font-family="Bitstream Charter, Caladea, Liberation Serif, serif" font-weight="bold"';
  const SANS = 'font-family="Liberation Sans, Arial, sans-serif" font-weight="bold"';

  // Sahnenin renkleri (akşam)
  const C = {
    skyTop: '#0B1030',
    far: '#7E4C7C', mid: '#2E1F4A', midLit: '#FFCF86',
    wood: '#1C463C', woodDark: '#123129', woodLight: '#2E6556',
    gold: '#D6A73A', goldLight: '#F4D27A', goldDark: '#8E6A1E',
    awnRed: '#B13E30', awnCream: '#EEDDBE',
    velvet: '#6A1D30', velvetDark: '#4A1222', velvetLight: '#9A3A52',
    tile: '#7A3A2C', tileLight: '#A0523A', tileDark: '#4E2219',
    walk: '#463E5A', walkDark: '#383049', curb: '#5E5576',
    cobble: '#2A2539', cobbleLight: '#3A3450', street: '#1D1A29',
    glass1: '#FFEBB8', glass2: '#F8C576', glass3: '#DE8C44',
  };

  // ------------------------------------------------------------------
  //  Gökyüzü, yıldızlar, bulutlar, uzak şehir
  // ------------------------------------------------------------------

  function sky(W) {
    const r = seeded(4242);
    let b = rect(0, 0, W, 1060, 'url(#tsky)');
    b += `<circle cx="600" cy="1010" r="520" fill="url(#tsun)"/>`;
    // Yıldızlar: tepede sık ve parlak, ufka doğru seyrek ve soluk
    for (let i = 0; i < 150; i++) {
      const y = Math.pow(r(), 1.6) * 780 + 8, x = r() * W;
      const k = 1 - y / 820;
      const size = 1.1 + r() * 2.1 * (0.5 + k * 0.5);
      b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(size)}" fill="#FFF6E0" opacity="${f1((0.25 + r() * 0.65) * (0.35 + 0.65 * k))}"/>`;
    }
    // Birkaç büyük, ışıltılı yıldız
    for (const [x, y, s] of [[96, 120, 1], [318, 54, 0.7], [690, 92, 0.85], [988, 210, 0.75], [178, 430, 0.6], [936, 520, 0.55], [560, 300, 0.5]]) {
      b += `<circle cx="${x}" cy="${y}" r="${f1(16 * s)}" fill="url(#tstar)"/>`;
      b += `<path d="M${x} ${f1(y - 13 * s)} L${f1(x + 2.4 * s)} ${f1(y - 2.4 * s)} L${f1(x + 13 * s)} ${y} L${f1(x + 2.4 * s)} ${f1(y + 2.4 * s)} L${x} ${f1(y + 13 * s)} L${f1(x - 2.4 * s)} ${f1(y + 2.4 * s)} L${f1(x - 13 * s)} ${y} L${f1(x - 2.4 * s)} ${f1(y - 2.4 * s)} Z" fill="#FFF8E6"/>`;
    }
    // İnce, ufuk ışığıyla alttan aydınlanan bulut şeritleri
    const cloud = (x, y, w, h, o) => {
      let s = `<g opacity="${o}">`;
      s += `<ellipse cx="${x}" cy="${y}" rx="${w}" ry="${h}" fill="#5C3A78"/>`;
      s += `<ellipse cx="${x - w * 0.35}" cy="${y - h * 0.6}" rx="${w * 0.45}" ry="${h * 0.9}" fill="#5C3A78"/>`;
      s += `<ellipse cx="${x + w * 0.2}" cy="${y - h * 0.8}" rx="${w * 0.4}" ry="${h}" fill="#5C3A78"/>`;
      s += `<ellipse cx="${x + w * 0.05}" cy="${y + h * 0.55}" rx="${w * 0.9}" ry="${h * 0.45}" fill="#D9787A" opacity="0.75"/>`;
      return s + '</g>';
    };
    b += cloud(220, 720, 170, 14, 0.55) + cloud(820, 664, 210, 16, 0.5) + cloud(560, 806, 150, 11, 0.45) + cloud(1010, 780, 120, 10, 0.4);
    return b;
  }

  /** Uzak şehir: puslu tepe, küçük evler; ortada uzak bir cami; solda büyük cami, sağda kule. */
  function skyline() {
    const r = seeded(77);
    let b = '';
    // Puslu uzak tepe ve evler
    let far = 'M0 1060 L0 960';
    for (let x = 0; x <= 1080; x += 40) far += ` L${x} ${f1(950 + Math.sin(x / 140) * 14 + r() * 10)}`;
    far += ' L1080 1060 Z';
    b += `<path d="${far}" fill="${C.far}" opacity="0.8"/>`;
    for (let x = 0; x < 1080; x += 26 + r() * 30) {
      const h = 14 + r() * 26;
      b += rect(x, 958 - h, 18 + r() * 16, h + 30, C.far, 'opacity="0.85"');
    }
    // Ortada, uzakta küçük bir cami (puslu)
    const hz = '#5E3A68';
    b += rect(600, 880, 120, 90, hz) + `<path d="M610 884 A50 44 0 0 1 710 884 Z" fill="${hz}"/>`;
    b += rect(658, 822, 4, 20, hz) + rect(586, 760, 9, 210, hz) + rect(725, 760, 9, 210, hz);
    b += poly([[585, 762], [596, 762], [590.5, 724]], hz) + poly([[724, 762], [735, 762], [729.5, 724]], hz);
    b += rect(582, 806, 17, 5, hz) + rect(721, 806, 17, 5, hz);
    // Büyük cami (sol): gövde, yarım kubbeler, kubbe, minareler
    const m = C.mid;
    b += '<g transform="translate(80 0)">';
    b += rect(92, 968, 320, 60, m) + rect(122, 930, 262, 60, m);
    b += `<path d="M106 974 A26 24 0 0 1 158 974 Z" fill="${m}"/><path d="M348 974 A26 24 0 0 1 400 974 Z" fill="${m}"/>`;
    b += `<path d="M110 938 A54 40 0 0 1 218 938 Z" fill="${m}"/><path d="M290 938 A54 40 0 0 1 398 938 Z" fill="${m}"/>`;
    b += rect(170, 878, 166, 60, m);
    b += `<path d="M160 884 A93 80 0 0 1 346 884 Z" fill="${m}"/>`;
    b += rect(251, 770, 4, 36, m) + `<circle cx="253" cy="790" r="6" fill="${m}"/>`;
    for (let i = 0; i < 7; i++) b += rect(186 + i * 20, 902, 8, 20, C.midLit, 'opacity="0.55" rx="4"');
    for (const mx of [56, 440]) {
      b += rect(mx, 740, 18, 290, m) + poly([[mx - 2, 742], [mx + 20, 742], [mx + 9, 666]], m) + rect(mx + 8, 650, 2, 20, m);
      b += rect(mx - 6, 812, 30, 9, m) + rect(mx - 6, 880, 30, 9, m) + rect(mx - 3, 800, 24, 4, m) + rect(mx - 3, 868, 24, 4, m);
    }
    b += '</g>';
    // Kule (sağ)
    b += poly([[826, 1030], [890, 1030], [884, 834], [832, 834]], m);
    b += rect(822, 792, 72, 44, m) + rect(812, 828, 92, 10, m);
    for (let i = 0; i < 4; i++) b += `<path d="M${830 + i * 16} 826 L${830 + i * 16} 808 A4 4 0 0 1 ${838 + i * 16} 808 L${838 + i * 16} 826 Z" fill="${C.midLit}" opacity="0.85"/>`;
    b += poly([[814, 794], [902, 794], [858, 690]], m) + rect(857, 668, 2, 26, m);
    for (const [x, y] of [[848, 880], [862, 930], [846, 975]]) b += rect(x, y, 7, 12, C.midLit, 'opacity="0.6" rx="3"');
    return b;
  }

  // ------------------------------------------------------------------
  //  Komşu binalar
  // ------------------------------------------------------------------

  function shutter(x, y, w, h) {
    let b = rect(x, y, w, h, '#33304E');
    for (let yy = y + 8; yy < y + h; yy += 16) b += rect(x, yy, w, 5, '#26233C');
    b += rect(x, y, w, 10, '#1E1B30');
    return b;
  }

  function neighbors() {
    let b = '';
    // Sol: ahşap ev, cumbada ışık yanıyor
    b += rect(-10, 560, 128, 1250, '#262A4E');
    for (let y = 580; y < 1800; y += 22) b += rect(-10, y, 128, 3, '#20244A', 'opacity="0.7"');
    b += poly([[-10, 540], [138, 540], [126, 572], [-10, 572]], '#1A1530');
    b += rect(-10, 632, 118, 250, '#30366A') + rect(-10, 876, 122, 14, '#1E2244') + rect(-10, 626, 122, 12, '#1E2244');
    b += rect(14, 664, 72, 136, 'url(#twarm)') + rect(46, 664, 6, 136, '#30366A') + rect(14, 722, 72, 6, '#30366A');
    b += `<path d="M14 664 L34 664 Q30 720 14 760 Z" fill="#B0463A" opacity="0.8"/><path d="M86 664 L66 664 Q70 720 86 760 Z" fill="#B0463A" opacity="0.8"/>`;
    b += rect(14, 664, 72, 136, 'none', 'stroke="#1E2244" stroke-width="6"');
    b += rect(18, 960, 66, 110, '#191C38') + rect(10, 952, 82, 10, '#1E2244') + rect(10, 1070, 82, 10, '#1E2244');
    b += rect(18, 960, 30, 110, '#2C3266') + rect(54, 960, 30, 110, '#2C3266');
    b += shutter(-10, 1440, 120, 360);
    b += rect(108, 560, 10, 1250, '#15142A', 'opacity="0.8"');
    // Sağ: sıvalı bina, saksılı aydınlık pencere ve yağmur borusu
    b += rect(962, 650, 130, 1160, '#3B2645');
    b += poly([[946, 632], [1090, 632], [1090, 664], [956, 664]], '#22142A');
    b += rect(990, 716, 72, 126, 'url(#twarm)') + rect(1023, 716, 6, 126, '#3B2645') + rect(990, 770, 72, 6, '#3B2645');
    b += rect(990, 716, 72, 126, 'none', 'stroke="#28182F" stroke-width="7"');
    b += rect(982, 842, 88, 22, '#5A3324');
    for (const [x, c] of [[994, '#D8443A'], [1012, '#F07A5A'], [1030, '#D8443A'], [1048, '#F2A0B0'], [1062, '#D8443A']])
      b += `<circle cx="${x}" cy="838" r="9" fill="#3E7A3A"/><circle cx="${x}" cy="832" r="7" fill="${c}"/>`;
    b += rect(990, 940, 72, 124, '#22162A') + rect(990, 940, 34, 124, '#4A3056') + rect(1028, 940, 34, 124, '#4A3056');
    b += rect(984, 1064, 84, 10, '#28182F');
    b += shutter(980, 1450, 110, 350);
    b += rect(966, 664, 12, 1140, '#24152C') + rect(968, 664, 3, 1140, '#4E3558');
    for (const y of [760, 1000, 1240, 1480, 1720]) b += rect(962, y, 20, 8, '#1A0F20');
    return b;
  }

  // ------------------------------------------------------------------
  //  Dükkân
  // ------------------------------------------------------------------

  /** Vitrindeki kol saati (yastığın üstünde dik duran). */
  function wristWatch(x, y, gold, strap) {
    const caseC = gold ? '#E2B54A' : '#D4DAE0', caseD = gold ? '#9A7424' : '#8C969E';
    let b = `<ellipse cx="${x}" cy="${y + 30}" rx="26" ry="6" fill="#000" opacity="0.3"/>`;
    b += `<ellipse cx="${x}" cy="${y + 4}" rx="24" ry="27" fill="#EFE2C8"/><ellipse cx="${x - 6}" cy="${y - 6}" rx="12" ry="14" fill="#FFF6E4" opacity="0.6"/>`;
    b += rect(x - 8, y - 23, 16, 54, strap, 'rx="5"');
    b += `<circle cx="${x}" cy="${y}" r="20" fill="${caseD}"/><circle cx="${x}" cy="${y - 1}" r="18.5" fill="${caseC}"/>`;
    b += `<circle cx="${x}" cy="${y}" r="14" fill="${gold ? '#FFF6E2' : '#1E2A3A'}"/>`;
    b += rect(x + 19, y - 3, 5, 6, caseD, 'rx="2"');
    const hand = gold ? '#3A2A18' : '#E8EEF2';
    b += `<path d="M${x} ${y} L${x} ${y - 10} M${x} ${y} L${x + 7} ${y + 3}" stroke="${hand}" stroke-width="2.4" stroke-linecap="round"/>`;
    b += `<path d="M${x - 10} ${y - 8} Q${x - 4} ${y - 14} ${x + 4} ${y - 13}" stroke="#FFFFFF" stroke-width="3" fill="none" opacity="0.6" stroke-linecap="round"/>`;
    return b;
  }

  /** Küçük ayakta asılı cep saati. */
  function pocketWatch(x, y) {
    let b = rect(x - 2, y - 66, 4, 66, '#8E6A1E') + rect(x - 22, y - 68, 44, 5, '#B88A2E', 'rx="2"');
    b += `<ellipse cx="${x}" cy="${y}" rx="26" ry="5" fill="#000" opacity="0.25"/>`;
    b += `<path d="M${x - 12} ${y - 64} Q${x - 4} ${y - 52} ${x} ${y - 48}" stroke="#E2B54A" stroke-width="2" fill="none"/>`;
    b += `<circle cx="${x}" cy="${y - 44}" r="5" fill="none" stroke="#E2B54A" stroke-width="2.5"/>`;
    b += `<circle cx="${x}" cy="${y - 22}" r="20" fill="#9A7424"/><circle cx="${x}" cy="${y - 23}" r="18.5" fill="#E8BE52"/>`;
    b += `<circle cx="${x}" cy="${y - 22}" r="14" fill="#FFF6E2"/>`;
    b += `<path d="M${x} ${y - 22} L${x - 6} ${y - 30} M${x} ${y - 22} L${x + 9} ${y - 20}" stroke="#3A2A18" stroke-width="2.2" stroke-linecap="round"/>`;
    return b;
  }

  /** Açık hediye kutusunda saat. */
  function boxedWatch(x, y) {
    let b = `<ellipse cx="${x}" cy="${y + 2}" rx="40" ry="6" fill="#000" opacity="0.28"/>`;
    b += poly([[x - 36, y - 30], [x + 36, y - 30], [x + 30, y - 66], [x - 30, y - 66]], '#1E2A44');
    b += rect(x - 36, y - 30, 72, 30, '#2A3A5E', 'rx="3"') + rect(x - 30, y - 26, 60, 16, '#F2E8D6', 'rx="3"');
    b += `<circle cx="${x}" cy="${y - 22}" r="12" fill="#E2B54A"/><circle cx="${x}" cy="${y - 22}" r="8.5" fill="#FFF6E2"/>`;
    b += rect(x - 36, y - 4, 72, 4, '#D6A73A');
    return b;
  }

  /** Vitrin camı: içi sıcak ışıklı, üstte kadife saçak, basamaklı kadife sergi, saatler, cam yansıması. */
  function shopWindow(x0, x1, y0, y1, variant) {
    const cx = (x0 + x1) / 2, w = x1 - x0;
    let b = rect(x0, y0, w, y1 - y0, C.wood);
    b += rect(x0 + 6, y0 + 6, w - 12, y1 - y0 - 12, 'none', `stroke="${C.gold}" stroke-width="3" opacity="0.8"`);
    const gx0 = x0 + 18, gx1 = x1 - 18, gy0 = y0 + 18, gy1 = y1 - 18, gw = gx1 - gx0;
    b += rect(gx0, gy0, gw, gy1 - gy0, 'url(#tglass)');
    for (let x = gx0 + 10; x < gx1; x += 26) b += rect(x, gy0, 10, gy1 - gy0, '#C8823C', 'opacity="0.12"');
    b += `<circle cx="${cx}" cy="${gy0 + 70}" r="120" fill="url(#tlampglow)"/>`;
    // Kadife saçak ve altın püskül
    b += rect(gx0, gy0, gw, 30, C.velvet);
    const n = 6, sw = gw / n;
    for (let i = 0; i < n; i++) b += `<path d="M${f1(gx0 + i * sw)} ${gy0 + 28} Q${f1(gx0 + (i + 0.5) * sw)} ${gy0 + 58} ${f1(gx0 + (i + 1) * sw)} ${gy0 + 28} Z" fill="${C.velvet}"/>`;
    for (let i = 0; i < n; i++) b += `<circle cx="${f1(gx0 + (i + 0.5) * sw)}" cy="${gy0 + 46}" r="3.5" fill="${C.goldLight}"/>`;
    b += rect(gx0, gy0 + 26, gw, 3, C.gold, 'opacity="0.8"');
    // Sarkan küçük lamba
    b += rect(cx - 1.5, gy0 + 40, 3, 34, '#3A2A18') + poly([[cx - 16, gy0 + 88], [cx + 16, gy0 + 88], [cx + 8, gy0 + 72], [cx - 8, gy0 + 72]], '#B88A2E');
    b += `<ellipse cx="${cx}" cy="${gy0 + 90}" rx="13" ry="4" fill="#FFF8DC"/>`;
    // Basamaklı kadife sergi
    const tierBack = gy1 - 150, tierFront = gy1 - 74;
    b += rect(gx0 + 12, tierBack, gw - 24, gy1 - tierBack, C.velvetDark) + rect(gx0 + 12, tierBack, gw - 24, 6, C.velvetLight);
    b += rect(gx0 + 4, tierFront, gw - 8, gy1 - tierFront, C.velvet) + rect(gx0 + 4, tierFront, gw - 8, 6, C.velvetLight);
    const s = gw / 4;
    if (variant === 0) {
      b += wristWatch(gx0 + s * 0.9, tierBack - 32, true, '#5A3420') + wristWatch(cx, tierBack - 32, false, '#2A2A30') + wristWatch(gx1 - s * 0.9, tierBack - 32, true, '#7A2A1E');
      b += wristWatch(gx0 + s * 0.85, tierFront - 32, false, '#C8C8D0') + pocketWatch(cx, tierFront) + wristWatch(gx1 - s * 0.85, tierFront - 32, true, '#2A2A30');
    } else {
      b += wristWatch(gx0 + s * 0.9, tierBack - 32, false, '#3A2A1E') + boxedWatch(cx, tierBack) + wristWatch(gx1 - s * 0.9, tierBack - 32, true, '#5A3420');
      b += wristWatch(gx0 + s * 0.85, tierFront - 32, true, '#2A2A30') + wristWatch(cx, tierFront - 32, false, '#C8C8D0') + wristWatch(gx1 - s * 0.85, tierFront - 32, false, '#7A2A1E');
    }
    // Küçük fiyat etiketi
    b += `<path d="M${f1(gx1 - s * 0.55)} ${tierFront - 4} L${f1(gx1 - s * 0.4)} ${tierFront + 14}" stroke="#F4EBD8" stroke-width="1.5"/>`;
    b += rect(gx1 - s * 0.48, tierFront + 12, 22, 14, '#F4EBD8', 'rx="2" transform="rotate(-10 ' + f1(gx1 - s * 0.37) + ' ' + (tierFront + 19) + ')"');
    // Cam yansıması
    b += poly([[gx0 + 10, gy0 + 60], [gx0 + 58, gy0 + 60], [gx0 + 18, gy1 - 60], [gx0 - 6 + 10, gy1 - 60]], '#FFFFFF', 'opacity="0.13"');
    b += poly([[gx0 + 74, gy0 + 60], [gx0 + 88, gy0 + 60], [gx0 + 48, gy1 - 60], [gx0 + 34, gy1 - 60]], '#FFFFFF', 'opacity="0.1"');
    b += rect(gx0, gy0, gw, gy1 - gy0, 'none', `stroke="${C.woodDark}" stroke-width="4"`);
    return b;
  }

  function door() {
    let b = rect(444, 1286, 192, 514, C.wood) + rect(450, 1292, 180, 502, 'none', `stroke="${C.gold}" stroke-width="3" opacity="0.8"`);
    // Güneş ışınlı üst pencere
    b += rect(462, 1302, 156, 62, 'url(#tglass)');
    for (let i = 0; i <= 6; i++) {
      const x = 462 + i * 26;
      b += `<path d="M540 1364 L${x} 1302" stroke="${C.wood}" stroke-width="4"/>`;
    }
    b += `<path d="M512 1364 A28 22 0 0 1 568 1364 Z" fill="${C.wood}"/>`;
    b += rect(462, 1302, 156, 62, 'none', `stroke="${C.woodDark}" stroke-width="4"`);
    b += rect(456, 1364, 168, 12, C.woodDark);
    // Kapı kanadı: üstte cam, altta tabla
    b += rect(462, 1378, 156, 420, '#1A4339');
    b += rect(478, 1394, 124, 248, 'url(#tglass)');
    for (let y = 1430; y < 1640; y += 52) b += rect(478, y, 124, 4, '#B8723A', 'opacity="0.25"');
    b += `<circle cx="540" cy="1440" r="90" fill="url(#tlampglow)"/>`;
    // "AÇIK" tabelası
    b += `<path d="M512 1478 L540 1446 L568 1478" stroke="#3A2A18" stroke-width="2" fill="none"/><circle cx="540" cy="1446" r="3" fill="#8E6A1E"/>`;
    b += rect(498, 1476, 84, 40, '#F4EBD8', 'rx="5"') + rect(498, 1476, 84, 40, 'none', 'rx="5" stroke="#2E8B4E" stroke-width="3"');
    b += `<text x="540" y="1505" text-anchor="middle" ${SANS} font-size="25" fill="#2E8B4E">AÇIK</text>`;
    b += poly([[488, 1404], [506, 1404], [482, 1620], [478, 1620], [478, 1440]], '#FFFFFF', 'opacity="0.12"');
    b += rect(478, 1394, 124, 248, 'none', `stroke="${C.woodDark}" stroke-width="5"`);
    b += rect(478, 1660, 124, 116, '#1F4D42') + rect(490, 1672, 100, 92, 'none', `stroke="${C.woodLight}" stroke-width="4"`);
    b += rect(590, 1622, 14, 40, '#B88A2E', 'rx="4"') + `<circle cx="597" cy="1650" r="8" fill="${C.goldLight}"/>`;
    b += rect(462, 1778, 156, 18, '#B88A2E') + rect(462, 1778, 156, 4, C.goldLight, 'opacity="0.7"');
    // Eşik taşı
    b += rect(426, 1794, 228, 22, '#7E7090', 'rx="3"') + rect(426, 1794, 228, 5, '#B6A6C2', 'rx="2"');
    return b;
  }

  /** Vitrinin altındaki tabla: altın yazılı panel. */
  function riser(x0, x1, text) {
    const cx = (x0 + x1) / 2;
    let b = rect(x0, 1664, x1 - x0, 136, C.woodDark);
    b += rect(x0 - 6, 1656, x1 - x0 + 12, 14, C.woodLight) + rect(x0 - 6, 1656, x1 - x0 + 12, 4, C.goldLight, 'opacity="0.5"');
    b += rect(x0 + 16, 1688, x1 - x0 - 32, 88, '#173B33', 'rx="4"') + rect(x0 + 16, 1688, x1 - x0 - 32, 88, 'none', `rx="4" stroke="${C.woodLight}" stroke-width="4"`);
    b += `<text x="${cx}" y="1745" text-anchor="middle" ${SERIF} font-size="30" letter-spacing="3" fill="#06140F" opacity="0.6">${text}</text>`;
    b += `<text x="${cx}" y="1742" text-anchor="middle" ${SERIF} font-size="30" letter-spacing="3" fill="url(#tgoldtext)">${text}</text>`;
    return b;
  }

  function roof() {
    let b = poly([[90, 1002], [252, 912], [828, 912], [990, 1002]], 'url(#ttiles)');
    b += poly([[90, 1002], [252, 912], [828, 912], [990, 1002]], 'url(#troofshade)');
    b += `<path d="M252 912 L90 1002 M828 912 L990 1002" stroke="${C.tileDark}" stroke-width="10" stroke-linecap="round"/>`;
    b += rect(246, 902, 588, 16, C.tileDark, 'rx="8"') + rect(252, 902, 576, 4, '#E8956A', 'opacity="0.6" rx="2"');
    // Saçak: kiremit uçları
    for (let x = 92; x < 990; x += 28) b += `<path d="M${x} 1002 a14 12 0 0 0 28 0 Z" fill="${C.tileLight}"/>`;
    b += rect(84, 1000, 912, 6, C.tileDark);
    // Baca
    b += rect(754, 852, 42, 78, '#6E3A2E') + rect(754, 852, 8, 78, '#8E4E3A') + rect(746, 842, 58, 14, '#4A241C') + rect(748, 842, 54, 4, '#E8956A', 'opacity="0.5"');
    // Saçak altı ve kirişler
    b += rect(84, 1006, 912, 22, '#2A1410');
    for (let x = 104; x < 990; x += 40) b += rect(x, 1006, 14, 16, '#4A2418', 'rx="2"');
    return b;
  }

  function shopFront() {
    let b = '';
    // Gövde ve korniş
    b += rect(100, 1026, 880, 780, C.wood);
    b += rect(96, 1026, 888, 16, C.goldDark) + rect(96, 1028, 888, 5, C.gold);
    // Tabela
    b += rect(146, 1042, 788, 112, '#163C34') + rect(146, 1042, 788, 5, C.woodLight) + rect(146, 1148, 788, 6, '#0E2A24');
    b += rect(160, 1054, 760, 88, 'none', `rx="6" stroke="${C.gold}" stroke-width="5"`);
    b += rect(168, 1062, 744, 72, 'none', `rx="4" stroke="${C.goldDark}" stroke-width="2"`);
    for (const x of [214, 866]) b += `<path d="M${x} 1080 l14 18 l-14 18 l-14 -18 Z" fill="url(#tgoldtext)"/><circle cx="${x}" cy="1098" r="4" fill="#163C34"/>`;
    b += `<text x="540" y="1130" text-anchor="middle" ${SERIF} font-size="84" letter-spacing="20" fill="#06140F" opacity="0.65">SAATÇİ</text>`;
    b += `<text x="540" y="1125" text-anchor="middle" ${SERIF} font-size="84" letter-spacing="20" fill="url(#tgoldtext)">SAATÇİ</text>`;
    // Yan sütunlar ve konsollar
    for (const x of [100, 934]) {
      b += rect(x, 1042, 46, 764, C.wood) + rect(x + 4, 1042, 8, 764, C.woodLight, 'opacity="0.7"') + rect(x + 38, 1042, 8, 764, C.woodDark);
      b += rect(x - 6, 1040, 58, 20, C.goldDark) + rect(x - 6, 1040, 58, 6, C.gold);
      b += `<path d="M${x + 6} 1060 L${x + 40} 1060 Q${x + 40} 1120 ${x + 23} 1150 Q${x + 6} 1120 ${x + 6} 1060 Z" fill="${C.woodDark}"/>`;
      b += `<circle cx="${x + 23}" cy="1092" r="9" fill="${C.gold}"/><circle cx="${x + 23}" cy="1092" r="4" fill="${C.goldDark}"/>`;
      b += rect(x - 6, 1772, 58, 34, C.goldDark) + rect(x - 6, 1772, 58, 6, C.gold);
    }
    // Vitrinler, tablalar ve kapı
    b += shopWindow(162, 414, 1288, 1664, 0) + shopWindow(666, 918, 1288, 1664, 1);
    b += riser(146, 444, 'ALIM · SATIM') + riser(636, 934, 'TAMİR · BAKIM');
    b += door();
    // Tente
    const top0 = 150, top1 = 930, bot0 = 126, bot1 = 954, ty = 1158, by = 1250, n = 14;
    b += poly([[top0, ty], [top1, ty], [bot1, by], [bot0, by]], C.awnCream);
    for (let i = 0; i < n; i += 2) {
      const a = i / n, c = (i + 1) / n;
      b += poly([[top0 + (top1 - top0) * a, ty], [top0 + (top1 - top0) * c, ty], [bot0 + (bot1 - bot0) * c, by], [bot0 + (bot1 - bot0) * a, by]], C.awnRed);
    }
    b += poly([[top0, ty], [top1, ty], [bot1, by], [bot0, by]], 'url(#tawnshade)');
    const sw = (bot1 - bot0) / n;
    for (let i = 0; i < n; i++) {
      const x = bot0 + i * sw;
      b += `<path d="M${f1(x)} ${by - 1} L${f1(x + sw)} ${by - 1} L${f1(x + sw)} ${by + 4} Q${f1(x + sw / 2)} ${by + 34} ${f1(x)} ${by + 4} Z" fill="${i % 2 ? C.awnCream : C.awnRed}"/>`;
    }
    b += rect(bot0, by - 4, bot1 - bot0, 6, '#7A2A20', 'opacity="0.55"');
    b += rect(top0 - 4, ty - 6, top1 - top0 + 8, 8, '#3A2A1E', 'rx="3"');
    // Tentenin gölgesi
    b += rect(146, 1252, 788, 90, 'url(#tundershade)');
    return b;
  }

  // ------------------------------------------------------------------
  //  Kaldırım, sokak, lamba, kedi
  // ------------------------------------------------------------------

  function street() {
    const r = seeded(9);
    let b = rect(0, 1800, 1080, 102, C.walk);
    for (let x = 0; x <= 1080; x += 135) b += rect(x - 2, 1800, 4, 102, C.walkDark);
    b += rect(0, 1850, 1080, 3, C.walkDark);
    b += rect(0, 1902, 1080, 18, C.curb) + rect(0, 1902, 1080, 4, '#7A7096');
    b += rect(0, 1920, 1080, 420, C.street);
    let y = 1924, h = 20, row = 0;
    while (y < 2340) {
      const w = h * 2.3, off = (row % 2) * w * 0.5;
      for (let x = -off; x < 1080; x += w + 6) {
        const c = r() < 0.5 ? C.cobble : shade(C.cobble, 0.06 + r() * 0.06);
        b += rect(x + 3, y, w, h, c, `rx="${f1(h * 0.42)}"`);
        b += rect(x + 3 + w * 0.15, y + 2, w * 0.7, Math.max(2, h * 0.14), C.cobbleLight, `rx="${f1(h * 0.1)}" opacity="0.6"`);
      }
      y += h + 5;
      h = Math.min(54, h * 1.12 + 1);
      row++;
    }
    // Işık: vitrinlerden ve kapıdan kaldırıma, lambadan yere
    b += '<g filter="url(#tsoft)">';
    b += poly([[176, 1800], [400, 1800], [452, 1992], [100, 1992]], 'url(#tspill)');
    b += poly([[680, 1800], [904, 1800], [980, 1992], [628, 1992]], 'url(#tspill)');
    b += poly([[470, 1814], [610, 1814], [700, 2080], [380, 2080]], 'url(#tspill)');
    b += '</g>';
    b += `<ellipse cx="540" cy="1960" rx="520" ry="150" fill="url(#tstreetglow)"/>`;
    b += `<ellipse cx="60" cy="1900" rx="190" ry="44" fill="url(#tstreetglow)"/>`;
    return b;
  }

  function lamp() {
    let b = `<circle cx="58" cy="1166" r="260" fill="url(#tlampbig)"/>`;
    b += rect(50, 1200, 16, 640, '#1C1A26') + rect(52, 1200, 4, 640, '#3E3A52');
    for (const y of [1420, 1600, 1760]) b += rect(44, y, 28, 14, '#1C1A26', 'rx="4"') + rect(46, y + 2, 6, 10, '#3E3A52');
    b += poly([[36, 1840], [80, 1840], [88, 1902], [28, 1902]], '#1C1A26') + rect(24, 1896, 68, 10, '#15131D', 'rx="3"');
    b += rect(40, 1196, 36, 12, '#1C1A26', 'rx="3"');
    b += poly([[28, 1128], [88, 1128], [80, 1198], [36, 1198]], 'url(#tlampglass)');
    b += `<path d="M58 1128 L58 1198 M43 1128 L46 1198 M73 1128 L70 1198" stroke="#1C1A26" stroke-width="3"/>`;
    b += poly([[28, 1128], [88, 1128], [80, 1198], [36, 1198]], 'none', 'stroke="#1C1A26" stroke-width="5"');
    b += poly([[18, 1130], [98, 1130], [58, 1090]], '#1C1A26') + rect(56, 1068, 4, 24, '#1C1A26') + `<circle cx="58" cy="1066" r="6" fill="#1C1A26"/>`;
    b += `<circle cx="58" cy="1160" r="70" fill="url(#tlampcore)"/>`;
    return b;
  }

  /** Kapının solunda, kaldırımda saksıda sardunya. */
  function flowerPot() {
    let b = '';
    const px = 404, py = 1800;
    b += `<ellipse cx="${px}" cy="${py + 40}" rx="34" ry="6" fill="#000" opacity="0.3"/>`;
    b += poly([[px - 24, py], [px + 24, py], [px + 19, py + 40], [px - 19, py + 40]], '#B35A3A') + rect(px - 28, py - 6, 56, 10, '#C96A46', 'rx="3"');
    for (const [dx, dy, rr] of [[-16, -12, 14], [0, -22, 15], [16, -10, 13], [-6, -4, 12], [10, -28, 10]]) b += `<circle cx="${px + dx}" cy="${py + dy}" r="${rr}" fill="#2F6A34"/>`;
    for (const [dx, dy] of [[-14, -22], [4, -34], [18, -20], [-2, -12], [12, -40]]) b += `<circle cx="${px + dx}" cy="${py + dy}" r="6" fill="#E2483C"/><circle cx="${px + dx}" cy="${py + dy}" r="2.5" fill="#FF8A70"/>`;
    return b;
  }

  /** Kaldırımda oturan, vitrine bakan kedi (sırtı ve kulakları ışığı yakalar). */
  function cat() {
    const x = 830, y = 1890, body = '#1B1424', rim = '#F2A35E';
    let b = `<ellipse cx="${x + 4}" cy="${y}" rx="52" ry="8" fill="#000" opacity="0.35"/>`;
    b += `<path d="M${x + 30} ${y - 4} Q${x + 74} ${y - 2} ${x + 70} ${y - 30} Q${x + 66} ${y - 46} ${x + 56} ${y - 40}" stroke="${body}" stroke-width="10" fill="none" stroke-linecap="round"/>`;
    b += `<path d="M${x - 30} ${y} Q${x - 34} ${y - 50} ${x - 14} ${y - 70} Q${x + 6} ${y - 84} ${x + 22} ${y - 64} Q${x + 40} ${y - 36} ${x + 34} ${y} Z" fill="${body}"/>`;
    b += `<circle cx="${x - 16}" cy="${y - 84}" r="24" fill="${body}"/>`;
    b += poly([[x - 38, y - 96], [x - 34, y - 124], [x - 20, y - 104]], body) + poly([[x - 12, y - 106], [x + 2, y - 126], [x + 4, y - 96]], body);
    b += `<path d="M${x - 33} ${y - 120} L${x - 36} ${y - 98} M${x - 38} ${y - 6} Q${x - 40} ${y - 52} ${x - 22} ${y - 70}" stroke="${rim}" stroke-width="3" fill="none" opacity="0.8" stroke-linecap="round"/>`;
    b += `<path d="M${x - 38} ${y - 86} Q${x - 40} ${y - 102} ${x - 30} ${y - 106}" stroke="${rim}" stroke-width="3" fill="none" opacity="0.8" stroke-linecap="round"/>`;
    b += `<ellipse cx="${x - 26}" cy="${y - 86}" rx="4" ry="3" fill="#FFD86A"/><ellipse cx="${x - 10}" cy="${y - 86}" rx="4" ry="3" fill="#FFD86A"/>`;
    return b;
  }

  /** Giriş ekranının arka planı, 1080 x 2340. Unity alttan hizalar; kısa ekranlarda gökyüzünün üstü kırpılır. */
  function titleBackground() {
    const W = 1080, H = 2340;
    const defs = `
      <linearGradient id="tsky" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="1060">
        <stop offset="0" stop-color="${C.skyTop}"/><stop offset="0.3" stop-color="#18204E"/><stop offset="0.52" stop-color="#30296A"/>
        <stop offset="0.68" stop-color="#5E3A7A"/><stop offset="0.8" stop-color="#A9567E"/><stop offset="0.9" stop-color="#E88866"/><stop offset="1" stop-color="#FBC47A"/></linearGradient>
      <radialGradient id="tsun" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFD9A0" stop-opacity="0.65"/><stop offset="0.45" stop-color="#F59A6A" stop-opacity="0.22"/><stop offset="1" stop-color="#F59A6A" stop-opacity="0"/></radialGradient>
      <radialGradient id="tstar" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF6DA" stop-opacity="0.6"/><stop offset="1" stop-color="#FFF6DA" stop-opacity="0"/></radialGradient>
      <linearGradient id="twarm" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFE2A0"/><stop offset="1" stop-color="#F0A050"/></linearGradient>
      <linearGradient id="tglass" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${C.glass1}"/><stop offset="0.55" stop-color="${C.glass2}"/><stop offset="1" stop-color="${C.glass3}"/></linearGradient>
      <radialGradient id="tlampglow" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFFBE8" stop-opacity="0.85"/><stop offset="1" stop-color="#FFFBE8" stop-opacity="0"/></radialGradient>
      <linearGradient id="tgoldtext" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF0B0"/><stop offset="0.5" stop-color="#EBBE4E"/><stop offset="1" stop-color="#B9811E"/></linearGradient>
      <pattern id="ttiles" width="40" height="18" patternUnits="userSpaceOnUse">
        <rect width="40" height="18" fill="${C.tile}"/><path d="M0 18 Q10 2 20 18 Q30 2 40 18" fill="${C.tileLight}" opacity="0.65"/>
        <path d="M0 18 Q10 2 20 18 Q30 2 40 18" fill="none" stroke="${C.tileDark}" stroke-width="2"/></pattern>
      <linearGradient id="troofshade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F09A6A" stop-opacity="0.25"/><stop offset="1" stop-color="#1A0A08" stop-opacity="0.45"/></linearGradient>
      <linearGradient id="tawnshade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.35"/><stop offset="1" stop-color="#000" stop-opacity="0.05"/></linearGradient>
      <linearGradient id="tundershade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.45"/><stop offset="1" stop-color="#000" stop-opacity="0"/></linearGradient>
      <linearGradient id="tspill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFC878" stop-opacity="0.34"/><stop offset="1" stop-color="#FFC878" stop-opacity="0"/></linearGradient>
      <filter id="tsoft" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="14"/></filter>
      <radialGradient id="tstreetglow" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFB868" stop-opacity="0.2"/><stop offset="1" stop-color="#FFB868" stop-opacity="0"/></radialGradient>
      <radialGradient id="tlampbig" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFD38A" stop-opacity="0.42"/><stop offset="0.4" stop-color="#FFC070" stop-opacity="0.14"/><stop offset="1" stop-color="#FFC070" stop-opacity="0"/></radialGradient>
      <radialGradient id="tlampcore" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF6D8" stop-opacity="0.55"/><stop offset="1" stop-color="#FFF6D8" stop-opacity="0"/></radialGradient>
      <linearGradient id="tlampglass" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF8DC"/><stop offset="1" stop-color="#FFC060"/></linearGradient>
      <linearGradient id="tbottom" gradientUnits="userSpaceOnUse" x1="0" y1="1960" x2="0" y2="2340"><stop offset="0" stop-color="#07050C" stop-opacity="0"/><stop offset="1" stop-color="#07050C" stop-opacity="0.75"/></linearGradient>
      <radialGradient id="tvig" gradientUnits="userSpaceOnUse" cx="540" cy="1400" r="1300"><stop offset="0.55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.45"/></radialGradient>`;
    let b = sky(W) + skyline() + neighbors() + roof() + shopFront() + street() + flowerPot() + lamp() + cat();
    b += rect(0, 1960, W, 380, 'url(#tbottom)');
    b += rect(0, 0, W, H, 'url(#tvig)');
    return svg(W, H, b, defs);
  }

  // ------------------------------------------------------------------
  //  Logo
  // ------------------------------------------------------------------

  /**
   * Oyunun logosu: iki satır, kalın harfler; parlak altın yüz, açık iç kenar, koyu dış kontur, altında derinlik
   * ve yumuşak gölge. 1000 x 600 tuval (kırpılmaz). part = 'face' ise sadece altın yüzler beyaz çizilir: Unity bunu
   * maske olarak kullanır, logonun üstünden geçen ışık harflerin dışına taşmaz.
   */
  function titleLogo(part) {
    const W = 1000, H = 600;
    const FONTL = 'font-family="Inter Display, Inter, Liberation Sans, Arial, sans-serif" font-weight="900"';
    const lines = [
      { text: 'SAAT', y: 236, size: 214, spacing: 10 },
      { text: 'DÜKKANI', y: 474, size: 152, spacing: 6 },
    ];
    const defs = `
      <linearGradient id="lgold" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stop-color="#FFF8D2"/><stop offset="0.38" stop-color="#FFE07C"/><stop offset="0.5" stop-color="#F6BA34"/>
        <stop offset="0.78" stop-color="#E69A22"/><stop offset="1" stop-color="#C8741A"/></linearGradient>
      <linearGradient id="ldepth" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8A4E14"/><stop offset="1" stop-color="#5A300A"/></linearGradient>
      <filter id="lblur" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="12"/></filter>`;
    const text = (l, dy, attrs) =>
      `<text x="500" y="${l.y + dy}" text-anchor="middle" ${FONTL} font-size="${l.size}" letter-spacing="${l.spacing}" ${attrs}>${l.text}</text>`;
    const oy = 296;
    const ornament = (stroke, fill, inner) =>
      `<path d="M236 ${oy} L452 ${oy} M548 ${oy} L764 ${oy}" stroke="${fill}" stroke-width="5" stroke-linecap="round"/>` +
      `<path d="M500 ${oy - 22} L522 ${oy} L500 ${oy + 22} L478 ${oy} Z" fill="${fill}" ${stroke}/>` + inner;
    if (part === 'face') return svg(W, H, lines.map(l => text(l, 0, 'fill="#FFFFFF"')).join('') + ornament('', '#FFFFFF', ''), defs);
    let b = '';
    // Yumuşak gölge
    b += `<g filter="url(#lblur)" opacity="0.55">` + lines.map(l => text(l, 26, 'fill="#000" stroke="#000" stroke-width="26" stroke-linejoin="round"')).join('') + '</g>';
    // Derinlik: koyu konturlu alt kopya ve aradaki dolgu
    for (const l of lines) {
      b += text(l, 16, 'fill="#2A1604" stroke="#2A1604" stroke-width="26" stroke-linejoin="round"');
      for (let d = 14; d >= 2; d -= 3) b += text(l, d, 'fill="url(#ldepth)" stroke="url(#ldepth)" stroke-width="14" stroke-linejoin="round"');
    }
    // Ön yüz: koyu dış kontur, açık iç kenar, altın dolgu, üstte ince parlama
    for (const l of lines) {
      b += text(l, 0, 'fill="#2A1604" stroke="#2A1604" stroke-width="24" stroke-linejoin="round"');
      b += text(l, 0, 'fill="#FFF1C0" stroke="#FFF1C0" stroke-width="8" stroke-linejoin="round"');
      b += text(l, 0, 'fill="url(#lgold)"');
    }
    // Satırların arasında küçük süs: iki ince çizgi ve ortada baklava
    b += `<path d="M236 ${oy} L452 ${oy} M548 ${oy} L764 ${oy}" stroke="#2A1604" stroke-width="13" stroke-linecap="round"/>`;
    b += ornament('stroke="#2A1604" stroke-width="7" stroke-linejoin="round"', '#F6C24A', `<path d="M500 ${oy - 14} L508 ${oy} L500 ${oy - 4} Z" fill="#FFF8D2"/>`);
    return svg(W, H, b, defs);
  }

  /** Martı: kanatları yukarıda (0) ya da aşağıda (1), 140 x 70. Akşam ışığında açık leylak. */
  function gull(frame) {
    const body = '#EDE3EE', wing = '#CFC2D8', tip = '#3A3048';
    let b = '';
    if (frame === 0) {
      b += `<path d="M70 40 Q50 12 14 8 Q36 22 44 40 Z" fill="${wing}"/><path d="M70 40 Q90 12 126 8 Q104 22 96 40 Z" fill="${wing}"/>`;
      b += `<path d="M14 8 Q24 12 30 18 L22 14 Z" fill="${tip}"/><path d="M126 8 Q116 12 110 18 L118 14 Z" fill="${tip}"/>`;
    } else {
      b += `<path d="M66 38 Q44 44 12 62 Q38 44 46 34 Z" fill="${wing}"/><path d="M74 38 Q96 44 128 62 Q102 44 94 34 Z" fill="${wing}"/>`;
      b += `<path d="M12 62 Q20 56 26 54 L20 60 Z" fill="${tip}"/><path d="M128 62 Q120 56 114 54 L120 60 Z" fill="${tip}"/>`;
    }
    b += `<ellipse cx="70" cy="40" rx="20" ry="8" fill="${body}"/><circle cx="88" cy="37" r="6" fill="${body}"/>`;
    b += `<path d="M93 37 L101 39 L93 40 Z" fill="#F2B24A"/><path d="M50 40 L42 36 L44 44 Z" fill="${body}"/>`;
    return svg(140, 70, b);
  }

  function titleJobs() {
    const J = [];
    const add = (file, fn, args, w, h, opt) => J.push(Object.assign({ file: 'Menu/' + file, fn, args, w, h, scale: 1, trim: false }, opt || {}));
    add('title_bg', 'titleBackground', [], 1080, 2340);
    add('logo', 'titleLogo', [], 1000, 600);
    add('logo_face', 'titleLogo', ['face'], 1000, 600);
    add('gull_up', 'gull', [0], 140, 70);
    add('gull_down', 'gull', [1], 140, 70);
    return J;
  }

  Object.assign(Art, { titleBackground, titleLogo, gull, TITLE_COLORS: C });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat(titleJobs());
})(typeof window !== 'undefined' ? window : globalThis);
