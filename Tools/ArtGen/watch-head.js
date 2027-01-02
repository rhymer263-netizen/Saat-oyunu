// Saatin gövdesi: kasa, kulplar, kurma kolu, çerçeve, kadran, indeksler, yazılar ve akrep-yelkovan (400 x 560, ortası 200,280).
// Her modelin kendi tasarımı vardır: özellik kelimeleri (Catalog.cs) ne olduğunu, DESIGN tablosu nasıl göründüğünü söyler.
// Aynı çizim 3D modelin dokusunu ve ölçülerini de verir (bkz. watch-art.js: 'face', 'hands', 'marks' kipleri ve INFO).
// art.js'ten sonra, watch-art.js'ten önce yüklenir. Hepsi bu proje için elle tasarlandı.
(function (global) {
  'use strict';
  const Art = global.Art, lum = Art.lum;
  const CX = 200, CY = 280, D2R = Math.PI / 180;
  const f1 = v => (Math.round(v * 10) / 10).toString(), f2 = v => (Math.round(v * 100) / 100).toString();
  const rgb = h => { const v = parseInt(h.replace('#', ''), 16); return [(v >> 16) & 255, (v >> 8) & 255, v & 255]; };
  const hex = a => '#' + a.map(v => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('').toUpperCase();
  const mix = (a, b, t) => { const p = rgb(a), q = rgb(b); return hex(p.map((v, i) => v + (q[i] - v) * t)); };
  const pol = (r, deg) => [CX + r * Math.sin(deg * D2R), CY - r * Math.cos(deg * D2R)];
  const rot = deg => `transform="rotate(${f2(deg)} ${CX} ${CY})"`;
  const seeded = n => { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; };
  const isDark = c => lum(c) < 0.5;
  const SANS = 'font-family="Liberation Sans, Arial, sans-serif"', SERIF = "font-family=\"'DejaVu Serif', Georgia, serif\"",
    ROMAN = 'font-family="Liberation Serif, \'Times New Roman\', serif"', DIN = 'font-family="Inter Display, Inter, Arial, sans-serif"',
    BOOK = 'font-family="Caladea, Georgia, serif"', SOFT = 'font-family="Carlito, Calibri, Arial, sans-serif"';
  const GOLD = '#C9A13B', BLUE = '#223F9E', RED = '#CC3326', CREAM = '#EBDDAA', LUME = '#F3F2E4';

  // ------------------------------------------------------------------
  //  Ortak durum (çizim boyunca)
  // ------------------------------------------------------------------
  let MODE = '', INFO = {}, FLAT = false;
  const isFace = () => MODE === 'face';
  const note = (key, v) => { (INFO[key] = INFO[key] || []).push(v); };

  /** Metalin tonu: açık yanı beyaza (altında sıcak beyaza), koyu yanı kendi gölge rengine gider; altın kirli kahverengiye dönmez. */
  function tone(c, k) {
    const [r, g, b] = rgb(c), warm = r > b + 40 && r > 120, rose = warm && g < r * 0.78;
    if (k >= 0) return mix(c, warm ? rose ? '#FFEDE4' : '#FFF8DC' : '#FFFFFF', Math.min(1, k));
    return mix(c, warm ? rose ? '#4A2119' : '#553706' : lum(c) < 0.3 ? '#050608' : '#1E252D', Math.min(1, -k));
  }

  /** Işığın parlak metalde yaptığı açık-koyu dilimler (0 = saat 12); ışık sol üstten gelir. */
  function glint(deg) {
    const c = a => Math.max(0, Math.cos((deg - a) * D2R));
    return 0.62 * Math.pow(c(318), 7) + 0.3 * Math.pow(c(140), 12) + 0.22 * Math.pow(c(20), 26) - 0.44 * Math.pow(c(62), 4) - 0.4 * Math.pow(c(236), 4) - 0.25 * Math.pow(c(168), 18);
  }
  const sector = (r0, r1, a0, a1) => {
    const [x0, y0] = pol(r0, a0), [x1, y1] = pol(r0, a1), [x2, y2] = pol(r1, a1), [x3, y3] = pol(r1, a0), big = a1 - a0 > 180 ? 1 : 0;
    return `M${f1(x0)} ${f1(y0)}A${r0} ${r0} 0 ${big} 1 ${f1(x1)} ${f1(y1)}L${f1(x2)} ${f1(y2)}A${r1} ${r1} 0 ${big} 0 ${f1(x3)} ${f1(y3)}Z`;
  };
  const ring = (r0, r1, fill, extra) => `<circle cx="${CX}" cy="${CY}" r="${f2((r0 + r1) / 2)}" fill="none" stroke="${fill}" stroke-width="${f2(r0 - r1)}" ${extra || ''}/>`;
  const disc = (r, fill, extra) => `<circle cx="${CX}" cy="${CY}" r="${f2(r)}" fill="${fill}" ${extra || ''}/>`;
  const line = (r, col, w, op) => `<circle cx="${CX}" cy="${CY}" r="${f2(r)}" fill="none" stroke="${col}" stroke-width="${w}" ${op ? `opacity="${op}"` : ''}/>`;

  /** Parlak metal halka: dönen ışık dilimleri. k karşıtlık, turn ışığın kayması (pahta ters yansır). */
  function sheen(c, r0, r1, k, turn) {
    k = (k === undefined ? 1 : k) * (FLAT ? 0.22 : 1);
    let s = ring(r0, r1, c), from = 0, last = null;
    const n = 72, q = i => Math.round(glint((i + 0.5) * 360 / n + (turn || 0)) * k * 22) / 22;
    for (let i = 0; i <= n; i++) {
      const v = i < n ? q(i) : null;
      if (v === last) continue;
      if (last) s += `<path d="${sector(r0, r1, from * 360 / n - 0.25, i * 360 / n + 0.25)}" fill="${tone(c, last)}"/>`;
      from = i; last = v;
    }
    return s;
  }
  /** Parlak pah: dışı aydınlık, içi koyu ince halka çifti. */
  const chamfer = (c, r0, r1) => sheen(c, r0, r1, 1.25, 180);

  const pathOf = pts => 'M' + pts.map(p => f1(p[0]) + ' ' + f1(p[1])).join('L') + 'Z';
  const circleP = r => `M${f1(CX - r)} ${CY} A${r} ${r} 0 1 1 ${f1(CX + r)} ${CY} A${r} ${r} 0 1 1 ${f1(CX - r)} ${CY} Z`;
  const rectP = (x, y, w, h, rx) => `M${x + rx} ${y} H${x + w - rx} A${rx} ${rx} 0 0 1 ${x + w} ${y + rx} V${y + h - rx} A${rx} ${rx} 0 0 1 ${x + w - rx} ${y + h} ` +
    `H${x + rx} A${rx} ${rx} 0 0 1 ${x} ${y + h - rx} V${y + rx} A${rx} ${rx} 0 0 1 ${x + rx} ${y} Z`;
  const bez = (a, b, c, d, n) => Array.from({ length: n + 1 }, (_, i) => {
    const t = i / n, u = 1 - t;
    return [0, 1].map(k => u * u * u * a[k] + 3 * u * u * t * b[k] + 3 * u * t * t * c[k] + t * t * t * d[k]);
  });

  // ------------------------------------------------------------------
  //  Tasarımlar. lug: kulbun biçimi; face: kadran; num: rakamların yazısı; crown: kurma kolu; hands: ibreler...
  // ------------------------------------------------------------------
  // Kulp: xi/xo ucun iç ve dış kenarı (kadranın ortasından), yt ucun yüksekliği, join kasaya kavuştuğu açı (12'den), lean dışa
  // eğimi, cut ucun eğik kesimi, facet parlak pahı.
  const LUG = {
    dress: { xo: 79, yt: 166, join: 48, lean: 0.1, cut: 5, len: 0.9, round: 6 },             // ince, kıvrık: klasik saat
    classic: { xo: 84, yt: 167, join: 56, lean: 0.14, cut: 5, len: 1, round: 5, facet: 5 },  // orta kalınlık
    sport: { xo: 88, yt: 168, join: 70, lean: 0.24, cut: 8, len: 1.05, round: 4, facet: 6 },     // kasayla bütün, omuzlu: dalgıç ve spor
    lyre: { xo: 88, yt: 171, join: 68, lean: 0.2, cut: 12, len: 1.1, round: 3, facet: 12 },  // burgulu kulp (Psi)
    sharp: { xo: 88, yt: 169, join: 60, lean: 0.3, cut: 3, len: 0.5, round: 1.5, facet: 9 }, // keskin köşeli (Sekio)
    long: { xo: 86, yt: 177, join: 58, lean: 0.12, cut: 12, len: 0.8, round: 2, facet: 10 }, // uzun ve kesik (Tagg)
    field: { xo: 81, yt: 166, join: 50, lean: 0.02, cut: 2, len: 0.6, round: 3, facet: 4 },  // düz, asker işi
    chunky: { xo: 95, yt: 166, join: 68, lean: 0.12, cut: 4, len: 0.7, round: 7, facet: 7 }, // iri (Dizel)
    molded: { xo: 88, yt: 160, join: 72, lean: 0.34, cut: 10, len: 1, round: 9 },            // kalıptan çıkma plastik
    wire: { xo: 73, yt: 160, join: 34, lean: 0, cut: 0, len: 0.5, round: 4 },                // tel kulp
  };
  const DESIGN = {
    // Markasız
    t0_klasik: { lug: 'dress', track: 'rail', num: 'sans', sec: RED },
    t0_silikon: { lug: 'molded', finish: 'plastic', idx: 'bubble', hands: 'rounded', sec: '#F2682C' },
    t0_hasir: { lug: 'wire', idx: 'slim', hands: 'needle', strapW: 120 },
    t0_altin: { lug: 'classic', idx: 'roman', hands: 'dauphine', face: 'rosette', bezel: 'coin' },
    t0_cocuk: { lug: 'molded', finish: 'plastic', idx: 'kid', hands: 'kid' },
    t0_taraftar: { lug: 'molded', finish: 'plastic', face: 'fan', idx: 'wedge', hands: 'sword', sec: '#16294F' },
    t0_askeri: { lug: 'field', finish: 'matte', idx: 'field', hands: 'syringe', num: 'din' },
    t0_kadin: { lug: 'dress', R: 126, strapW: 88, idx: 'gem', hands: 'needle', bezel: 'stones', face: 'pearl' },
    t0_krono: { lug: 'classic', idx: 'baton', hands: 'baton', bezel: 'tachy', insert: '#161616' },
    t0_ahsap: { lug: 'wire', finish: 'wood', face: 'wood', idx: 'slim', hands: 'needle' },
    // Ekonomik
    t1_kasi_minimal: { lug: 'molded', finish: 'plastic', idx: 'arabic', num: 'soft', hands: 'pencil', track: 'small24' },
    t1_svoc_gent: { lug: 'molded', finish: 'plastic', idx: 'arabic', num: 'din', hands: 'rounded', R: 134, sec: '#D8433A' },
    t1_sekio_asker: { lug: 'sport', finish: 'matte', idx: 'field', num: 'sans', hands: 'sword', crownDeg: 120 },
    t1_kasi_dalgic: { lug: 'sport', idx: 'wedge', hands: 'arrow', fish: true },
    t1_kasi_edifis: { lug: 'sharp', idx: 'baton', hands: 'baton', insert: '#15171A', sub: 'ring' },
    t1_people_ekoisik: { lug: 'field', idx: 'field', num: 'sans', hands: 'syringe' },
    t1_people_pilot: { lug: 'classic', idx: 'pilot', num: 'din', hands: 'syringe', finish: 'matte' },
    t1_sekio_besli: { lug: 'sport', idx: 'baton', hands: 'sword' },
    t1_lorien_bambi: { lug: 'dress', idx: 'roman', hands: 'breguet', face: 'silk' },
    t1_lorien_kamakura: { lug: 'sport', idx: 'dagger', hands: 'sword' },
    t1_lorien_gunesay: { lug: 'dress', idx: 'slim', hands: 'dauphine' },
    t1_timeks_haftasonu: { lug: 'field', idx: 'field', num: 'soft', hands: 'pencil' },
    t1_timeks_marlin: { lug: 'dress', idx: 'marlin', num: 'book', hands: 'pencil', R: 134 },
    t1_timeks_q: { idx: 'blocks', hands: 'baton' },
    t1_dizel_megasef: { lug: 'chunky', idx: 'baton', hands: 'baton', bezel: 'screwed' },
    t1_dizel_babacan: { lug: 'chunky', idx: 'baton', hands: 'baton', bezel: 'screwed' },
    t1_dizel_kalkan: { lug: 'chunky', idx: 'baton', hands: 'sword' },
    // Orta segment
    t2_svoc_aygorevi: { lug: 'lyre', finish: 'matte', idx: 'baton', hands: 'baton' },
    t2_people_guclu: { idx: 'baton', hands: 'baton' },
    t2_hamilten_haki: { lug: 'field', idx: 'field', num: 'sans', hands: 'sword', R: 136 },
    t2_lorien_yildiz: { lug: 'classic', idx: 'facet', hands: 'dauphine', R: 138 },
    t2_hamilten_caz: { lug: 'classic', idx: 'facet', hands: 'dauphine' },
    t2_hamilten_ventura: {},
    t2_hamilten_murf: { lug: 'field', idx: 'arabic', num: 'din', hands: 'cathedral', track: 'rail' },
    t2_sekio_samuray: { lug: 'sharp', idx: 'bullet', hands: 'samurai' },
    t2_sekio_hizolcer: { lug: 'sharp', idx: 'baton', hands: 'baton' },
    t2_people_promaster: { lug: 'sport', idx: 'dots', hands: 'sword', minute: '#F07A2A' },
    t2_sekio_kaplumbaga: { idx: 'dots', hands: 'arrow' },
    t2_sekio_kokteyl: { lug: 'dress', idx: 'facet', hands: 'dauphine', face: 'cocktail' },
    t2_sekio_dagci: { lug: 'classic', idx: 'alpinist', num: 'book', hands: 'cathedral' },
    t2_kissot_lokle: { lug: 'dress', idx: 'roman', hands: 'dauphine', face: 'clous' },
    t2_kissot_prx: { idx: 'slim', hands: 'baton' },
    t2_kissot_denizyildizi: { lug: 'sport', idx: 'bullet', hands: 'sword' },
    t2_kissot_centilmen: { lug: 'classic', idx: 'facet', hands: 'baton' },
    t2_mango_buyukkron: { lug: 'field', idx: 'arabic', num: 'book', hands: 'cathedral', crown: 'onion' },
    t2_mango_dalgic65: { lug: 'dress', idx: 'sixtyfive', hands: 'sword', num: 'din' },
    t2_mango_akuis: { lug: 'chunky', idx: 'bullet', hands: 'sword', link: true },
    t2_versene_medusa: { lug: 'dress', bezel: 'greek', idx: 'none', hands: 'dauphine' },
    t2_versene_saray: { lug: 'classic', idx: 'facet', hands: 'dauphine', bezel: 'stones' },
    t2_versene_grek: { lug: 'classic', bezel: 'greek', idx: 'facet', hands: 'dauphine' },
    t2_versene_krono: { lug: 'sharp', idx: 'baton', hands: 'sword' },
    // Premium
    t3_tagg_formul: { lug: 'long', idx: 'blocks', hands: 'sword', crown: 'guarded' },
    t3_shortines_hidro: { lug: 'sport', idx: 'conquest', num: 'din', hands: 'sword' },
    t3_shortines_ruh: { lug: 'classic', idx: 'arabic', num: 'din', hands: 'sword', crown: 'onion' },
    t3_sekio_kar: { lug: 'sharp', idx: 'facet', hands: 'dauphine' },
    t3_tagg_suyarisci: { lug: 'long', idx: 'bullet', hands: 'sword' },
    t3_shortines_fetih: { lug: 'classic', idx: 'facet', hands: 'baton' },
    t3_tagg_karera: { lug: 'long', idx: 'baton', hands: 'baton' },
    t3_shortines_ayfazi: { lug: 'dress', idx: 'arabic', num: 'book', hands: 'leaf', numCol: '#1F3F96' },
    t3_psi_sutoprak: { lug: 'lyre', idx: 'bullet', hands: 'arrowslim' },
    t3_psi_denizusta: { lug: 'lyre', idx: 'dots', hands: 'skelsword' },
    t3_tagg_monako: { idx: 'blocks', hands: 'baton' },
    t3_psi_hizusta: { lug: 'lyre', idx: 'stick', hands: 'pencil' },
    t3_psi_takimyildiz: { lug: 'dress', idx: 'facet', hands: 'dauphine' },
    t3_kartal_kare: {}, t3_kartal_balon: {},
    // Lüks
    t4_roler_tarihci: { lug: 'sport', idx: 'facet', hands: 'baton' },
    t4_roler_denizalti: { lug: 'sport', idx: 'dots', hands: 'mercedes' },
    t4_roler_gmt: { lug: 'sport', idx: 'dots', hands: 'mercedes' },
    t4_roler_kozmograf: { lug: 'sport', idx: 'facet', hands: 'baton' },
    t4_roler_gunluk: { lug: 'sport', idx: 'facet', hands: 'baton' },
    t4_petek_kalatrava: { lug: 'dress', idx: 'facet', hands: 'dauphine' },
    t4_petek_gezgin: { idx: 'arabic', num: 'din', hands: 'baton' },
    t4_petek_kabuk: { idx: 'facet', hands: 'baton' },
    t4_petek_ayfazi: { lug: 'dress', idx: 'facet', hands: 'dauphine' },
    t4_petek_tourbillon: { lug: 'dress', idx: 'roman', hands: 'breguet' },
    // Ultra lüks
    t5_hublo_morsafir: { lug: null }, t5_sekio_kodo: { lug: 'sharp', hands: 'dauphine', idx: 'facet' },
    t5_tagg_plazma: { lug: 'long', hands: 'baton' }, t5_roler_gokkusagi: { lug: 'sport', hands: 'baton' },
    t5_yakup_kumarhane: { lug: 'dress' }, t5_luiviton_tambur: { lug: 'dress', hands: 'dauphine', idx: 'facet' },
    t5_yakup_opera: { lug: 'dress' }, t5_purnel_kacis: { lug: 'chunky', hands: 'skelsword' },
  };

  /** Özelliklerden ve DESIGN'dan modelin bütün tasarımı. */
  function specOf(m) {
    const st = m.style, D = DESIGN[m.id] || {};
    const feat = (st.features || '').split(',').map(x => x.trim()).filter(Boolean), F = {};
    for (const k of feat) F[k] = true;
    const S = Object.assign({ id: m.id, brand: m.brand || '', tier: m.tier, name: m.name || '', F }, { c: st.caseColor, dial: st.dialColor, strap: st.strapColor });
    S.dark = isDark(S.dial);
    const [cr, , cb] = rgb(S.c);
    S.gold = lum(S.c) > 0.45 && cr > cb + 40;
    S.bez1 = st.bezel || ''; S.bez2 = st.bezel2 || '';
    S.finish = D.finish || 'metal';
    S.link = !!D.link || !!F.hscrews;
    // Kasanın biçimi
    S.shape = F.ventura ? 'ventura' : F.octagon ? 'octagon' : F.porthole ? 'porthole' : F.cushion ? 'cushion' : F.tank ? 'tank' : F.guard && F.cabochon ? 'pebble'
      : F.hypercar ? 'hyper' : F.reverso ? 'reverso' : st.square ? 'square' : F.integrated && !S.link && !F.hscrews ? 'tonneau' : 'round';
    const over = !!F.oversize;
    S.R = D.R || (over ? 149 : F.thin ? 137 : 142);
    // Çerçeve: ring (dönen/takimetreli), yoksa ince ya da düz
    const rings = S.bez1 || F.diver || F.tachy || F.bezel24 || F.bezelnums || F.rainbow || F.baguettebezel;
    S.bezel = D.bezel || (F.rainbow || F.baguettebezel ? 'gems' : F.hscrews ? 'hscrews' : F.bezelscrews ? 'screwed' : F.dodeca ? 'dodeca' : F.grip ? 'grip' : F.tachy ? 'tachy' : F.bezel24 ? 'h24'
      : F.sliderule ? 'slide' : F.scallop ? 'dive' : rings ? 'dive' : F.fluted ? 'fluted' : F.coinedge ? 'coin' : F.greek ? 'greek' : F.claws ? 'claws' : F.thin ? 'thin' : 'step');
    const R = S.R;
    S.R0 = { thin: R - 4, step: R - 11, fluted: R - 8, coin: R - 8, tachy: R - 6, dive: R - 4, h24: R - 4, slide: R - 6, grip: R - 6, screwed: R - 9, hscrews: R - 8, gems: R - 7, stones: R - 6, greek: R - 8, claws: R - 8, dodeca: R - 4 }[S.bezel];
    S.dr = { thin: R - 11, step: R - 23, fluted: R - 27, coin: R - 24, tachy: R - 34, dive: R - 35, h24: R - 36, slide: R - 32, grip: R - 32, screwed: R - 30, hscrews: R - 30, gems: R - 33, stones: R - 20, greek: R - 34, claws: R - 31, dodeca: R - 36 }[S.bezel];
    if (S.shape === 'porthole') { S.R0 = 124; S.dr = 108; }
    if (S.shape === 'octagon') { S.R0 = 140; S.dr = 110; }
    if (S.shape === 'square') { S.R0 = 122; S.dr = 104; }
    if (S.shape === 'tonneau') { S.R0 = S.bezel === 'dive' ? 134 : 128; S.dr = S.bezel === 'dive' ? 105 : 117; }
    if (S.shape === 'cushion') { S.R0 = 131; S.dr = 103; }
    if (S.shape === 'pebble') { S.R0 = 133; S.dr = 124; }
    if (F.ventura) S.dr = 68;
    if (F.hypercar) S.dr = 84;
    if (F.reverso) S.dr = 82;
    if (F.opera) S.dr = 122;
    // Kayışın genişliği
    const w = D.strapW || (F.ventura ? 136 : F.hypercar ? 140 : F.reverso ? 152 : over ? 136 : S.shape === 'tonneau' ? 132 : S.shape === 'porthole' ? 132 : S.shape === 'octagon' ? 134 : S.shape === 'tank' ? 138
      : S.shape === 'square' ? 138 : F.thin ? 116 : 124);
    S.x0 = CX - w / 2; S.x1 = CX + w / 2;
    // Kulplar (kaynaşan bilezikte ve özel kasalarda yok)
    S.lug = null;
    if (S.shape === 'round' && D.lug !== null) {
      const L = Object.assign({}, LUG[D.lug || 'classic']), grow = R - 142;
      const xi = w / 2 + 1.5;
      S.lug = Object.assign(L, { xi, xo: xi + (L.xo - 62), yt: L.yt + grow * 0.8, kind: D.lug || 'classic' });
      if (S.lug.kind === 'wire') S.lug.xo = xi + 8;
    }
    S.idx = D.idx || (F.romans || F.roman ? 'roman' : F.arabic ? 'arabic' : 'facet');
    S.hands = D.hands || (F.dauphine ? 'dauphine' : F.sword ? 'sword' : F.baton ? 'baton' : 'dauphine');
    S.num = D.num || 'sans'; S.track = D.track || ''; S.face = D.face || ''; S.sec = D.sec || ''; S.minute = D.minute || '';
    S.crown = D.crown || (F.bigcrown ? 'onion' : 'std'); S.crownDeg = D.crownDeg || (F.leftcrown ? 270 : F.crown4 ? 120 : 90);
    S.numCol = D.numCol || ''; S.insert = D.insert || ''; S.fish = !!D.fish; S.sub = D.sub || '';
    // Renkler
    const gold = F.goldidx || F.goldhands || (S.gold && !S.dark) || (m.tier >= 4 && S.gold);
    S.metal = gold ? S.gold ? tone(S.c, -0.12) : GOLD : '#C6CDD5';
    S.ink = S.dark ? '#EFEFE8' : S.gold && !F.romans ? '#4A3A1C' : '#22252B';
    S.lume = F.cream ? CREAM : LUME;
    return S;
  }

  // ------------------------------------------------------------------
  //  Kasa hatları
  // ------------------------------------------------------------------

  /** Sağ üst çeyreğin noktaları (y yukarı, merkeze göre): 12'den 3'e. Kulplu kasada kulbun hattı da içinde. */
  function lugQuad(R, L) {
    const q = [], yi = Math.sqrt(R * R - L.xi * L.xi), ai = Math.asin(L.xi / R) / D2R;
    for (let a = 0; a < ai; a += 4) q.push([R * Math.sin(a * D2R), R * Math.cos(a * D2R)]);
    const r = L.round, y1 = L.yt - L.cut;
    q.push([L.xi, yi], [L.xi, L.yt - r], [L.xi + r * 0.3, L.yt - r * 0.3], [L.xi + r, L.yt]);
    const dx = L.xo - L.xi, top = [L.xo - r, L.yt - L.cut * (dx - r) / dx];
    q.push(top, [L.xo - r * 0.3, y1 - r * 0.35]);
    const outer = lugOuter(R, L);
    q.push(...outer);
    for (let a = L.join + 4; a < 90; a += 4) q.push([R * Math.sin(a * D2R), R * Math.cos(a * D2R)]);
    return q;
  }
  function lugOuter(R, L) {
    const p0 = [L.xo, L.yt - L.cut - L.round], j = L.join * D2R, p3 = [R * Math.sin(j), R * Math.cos(j)];
    const d = Math.hypot(p3[0] - p0[0], p3[1] - p0[1]), n = Math.hypot(L.lean, 1);
    return bez(p0, [p0[0] + L.lean / n * d * 0.42 * L.len, p0[1] - d * 0.42 * L.len / n], [p3[0] - Math.cos(j) * d * 0.4, p3[1] + Math.sin(j) * d * 0.4], p3, 14);
  }
  /** Dört yöne aynalanmış kapalı hat (SVG koordinatı). */
  function mirror(q) {
    const tr = q.map(([x, y]) => [CX + x, CY - y]), br = q.slice().reverse().map(([x, y]) => [CX + x, CY + y]);
    const bl = q.map(([x, y]) => [CX - x, CY + y]), tl = q.slice().reverse().map(([x, y]) => [CX - x, CY - y]);
    return tr.concat([[CX + q.R || 0, CY]].slice(0, 0), br, bl, tl);
  }
  const SQUARE_Q = (h, w, c, bulge) => { // yumuşak kare: yarı yükseklik, yarı genişlik, köşe, kenarların dışa bombesi
    const q = [];
    for (let i = 0; i <= 8; i++) { const x = (w - c) * i / 8; q.push([x, h + bulge * (1 - Math.pow(x / (w - c), 2))]); }
    for (let i = 1; i <= 8; i++) { const a = i / 9 * 90 * D2R; q.push([w - c + c * Math.sin(a), h - c + c * Math.cos(a)]); }
    for (let i = 0; i <= 8; i++) { const y = (h - c) * (1 - i / 8); q.push([w + bulge * (1 - Math.pow(y / (h - c), 2)), y]); }
    return q;
  };
  function caseQuad(S) {
    const R = S.R, hw = (S.x1 - S.x0) / 2;
    switch (S.shape) {
      // Fıçı: bilezikle aynı hizada başlayan düz üst kenar, yana açılan omuzlar
      case 'tonneau': {
        const xs = hw + 13, yt = 158, q = [];
        for (let i = 0; i <= 6; i++) q.push([xs * i / 6 - (i === 6 ? 3 : 0), yt]);
        return q.concat(bez([xs, yt - 4], [xs + 22, yt - 34], [R + 1, 78], [R + 1, 0], 22));
      }
      case 'cushion': {
        const q = [];
        for (let i = 0; i <= 6; i++) { const x = (hw + 14) * i / 6; q.push([x, 152 - 2 * (x / hw) * (x / hw)]); }
        return q.concat(bez([hw + 20, 146], [hw + 62, 128], [150, 74], [150, 0], 22));
      }
      case 'octagon': { // yumuşatılmış geniş gövde: bileziğe inen omuzlar
        const q = [];
        for (let i = 0; i <= 6; i++) q.push([(hw + 8) * i / 6, 156]);
        return q.concat(bez([hw + 12, 153], [hw + 44, 128], [144, 88], [146, 46], 16), [[146, 24], [146, 0]]);
      }
      case 'square': return SQUARE_Q(S.F.screws ? 134 : 132, S.F.screws ? 134 : 132, S.F.chrono2 ? 30 : S.F.screws ? 38 : 46, S.F.chrono2 ? 3 : 2);
      default: return null;
    }
  }

  // ------------------------------------------------------------------
  //  Parçalar
  // ------------------------------------------------------------------
  function defsOf(S) {
    const c = S.c, k = FLAT ? 0.25 : 1, t = v => tone(c, v * k), plastic = S.finish === 'plastic' || S.finish === 'wood', p = plastic ? 0.55 : S.finish === 'matte' ? 0.6 : 1;
    const g = (id, a, stops) => `<linearGradient id="${id}" ${a}>${stops.map(([o, v]) => `<stop offset="${o}" stop-color="${typeof v === 'string' ? v : t(v * p)}"/>`).join('')}</linearGradient>`;
    const dial = S.dial;
    return g('metal', 'x1="0" y1="0" x2="1" y2="1"', [[0, 0.62], [0.18, 0.32], [0.4, 0.06], [0.6, -0.16], [0.78, -0.36], [1, -0.1]]) +
      g('metalH', 'x1="0" y1="0" x2="1" y2="0"', [[0, -0.35], [0.3, 0.45], [0.55, 0.1], [1, -0.4]]) +
      g('metalV', 'x1="0" y1="0" x2="0" y2="1"', [[0, -0.1], [0.16, 0.55], [0.42, 0.12], [0.75, -0.42], [1, -0.22]]) +
      g('edge', 'x1="0" y1="0" x2="1" y2="1"', [[0, 0.95], [0.3, 0.6], [0.52, 0], [0.76, -0.5], [0.93, -0.3], [1, 0.25]]) +
      `<linearGradient id="edge2" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${tone(S.metal, 0.5)}"/><stop offset="0.5" stop-color="${tone(S.metal, -0.1)}"/><stop offset="1" stop-color="${tone(S.metal, -0.45)}"/></linearGradient>` +
      `<radialGradient id="dialG" cx="0.42" cy="0.36" r="0.78"><stop offset="0" stop-color="${mix(dial, '#FFFFFF', S.dark ? 0.16 : 0.35)}"/><stop offset="0.55" stop-color="${dial}"/><stop offset="1" stop-color="${mix(dial, '#000000', S.dark ? 0.34 : 0.14)}"/></radialGradient>` +
      `<radialGradient id="vig" cx="0.5" cy="0.5" r="0.5"><stop offset="0.55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="${S.dark ? 0.42 : 0.14}"/></radialGradient>` +
      `<linearGradient id="glare" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.34"/><stop offset="0.6" stop-color="#FFF" stop-opacity="0.07"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></linearGradient>` +
      `<pattern id="grain" width="5" height="60" patternUnits="userSpaceOnUse"><path d="M1 0V60" stroke="#FFF" stroke-width="0.6" opacity="0.5"/><path d="M3.4 0V60" stroke="#000" stroke-width="0.6" opacity="0.35"/></pattern>`;
  }

  /** Ahşap damarı (kasa ve kadran). */
  function woodGrain(c, clip) {
    const r = seeded(77);
    let s = '';
    for (let i = 0; i < 44; i++) {
      const x = 30 + i * 8 + r() * 5, a = (r() - 0.5) * 22;
      s += `<path d="M${f1(x)} 90 C${f1(x + a)} 200 ${f1(x - a)} 360 ${f1(x + a * 0.4)} 470" stroke="${r() < 0.6 ? mix(c, '#2A1405', 0.5) : mix(c, '#FFE2B0', 0.35)}" stroke-width="${f1(0.8 + r() * 2.2)}" fill="none" opacity="${f2(0.25 + r() * 0.35)}"/>`;
    }
    return `<g clip-path="url(#${clip})">${s}</g>`;
  }

  /** Gövde: dış hat, fırçalı üst yüz ve kenarında parlak pah. */
  function bodyShape(S, d, flats) {
    const c = S.c, metal = S.finish === 'metal';
    let b = '';
    if (!isFace()) b += `<path d="${d}" fill="none" stroke="${tone(c, -0.82)}" stroke-width="3" stroke-linejoin="round" opacity="0.85"/>`;
    b += `<clipPath id="bodyC"><path d="${d}"/></clipPath><path d="${d}" fill="url(#metal)"/>`;
    if (S.finish === 'wood') b += woodGrain(c, 'bodyC');
    else if (metal) b += `<path d="${d}" fill="url(#grain)" opacity="0.28"/>`;
    b += flats || '';
    if (S.finish === 'plastic' || S.finish === 'wood') {
      b += `<g clip-path="url(#bodyC)"><path d="${d}" fill="none" stroke="#FFF" stroke-width="9" opacity="0.16" transform="translate(3 3)"/><path d="${d}" fill="none" stroke="#000" stroke-width="10" opacity="0.2" transform="translate(-3 -3)"/></g>`;
      return b;
    }
    b += `<g clip-path="url(#bodyC)" stroke-linejoin="round"><path d="${d}" fill="none" stroke="${tone(c, -0.55)}" stroke-width="12" opacity="${FLAT ? 0.18 : 0.5}"/><path d="${d}" fill="none" stroke="url(#edge)" stroke-width="9"/></g>`;
    return b;
  }

  /** Kulpların parlak pahı: her kulpta ışığa göre ayrı tonda uzun yüz. */
  function lugFacets(S) {
    const L = S.lug;
    if (!L || !L.facet || S.finish !== 'metal') return '';
    const o = lugOuter(S.R, L), n = o.length - 1, inner = o.map((p, i) => {
      const a = o[Math.max(0, i - 1)], b = o[Math.min(n, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, w = L.facet * Math.pow(1 - i / n, 0.8);
      return [p[0] + dy / l * w, p[1] - dx / l * w];
    });
    const tip = [L.xo - L.facet, L.yt - L.cut * (1 - L.facet / (L.xo - L.xi))];
    const poly = [tip, [L.xo, L.yt - L.cut]].concat(o, inner.slice().reverse());
    return [[-1, 1, 0.75], [1, 1, -0.3], [-1, -1, 0.1], [1, -1, -0.6]].map(([sx, sy, k]) => `<path d="${pathOf(poly.map(([x, y]) => [CX + sx * x, CY - sy * y]))}" fill="${tone(S.c, k * (FLAT ? 0.3 : 1))}"/>`).join('');
  }

  function caseBody(S, x) {
    const F = S.F, R = S.R;
    if (x) return x; // özel kasalar (motorlu, ters yüz): watch-art.js
    let d, b = '', polar;
    if (S.shape === 'ventura') {
      d = Art.ventura.path(0); polar = d;
      b = bodyShape(S, d);
      for (const k of [6, 10]) b += `<path d="${Art.ventura.path(k)}" fill="none" stroke="${tone(S.c, -0.6)}" stroke-width="1.5" opacity="0.6"/><path d="${Art.ventura.path(k + 1.4)}" fill="none" stroke="${tone(S.c, 0.8)}" stroke-width="1" opacity="0.7"/>`;
    } else if (S.shape === 'porthole') {
      if (F.ears) for (const s of [-1, 1]) {
        // Lomboz menteşeleri
        const ex = s < 0 ? 42 : 326;
        note('blocks', { kind: 'ear', x: ex, y: 242, w: 32, h: 76 });
        if (!isFace()) b += `<path d="M${CX + s * 128} 238 L${CX + s * 152} 244 Q${CX + s * 159} 247 ${CX + s * 159} 256 V304 Q${CX + s * 159} 313 ${CX + s * 152} 316 L${CX + s * 128} 322 Z" fill="url(#metal)" stroke="${tone(S.c, -0.75)}" stroke-width="2"/>` +
          `<path d="M${CX + s * 152} 248 V312" stroke="${tone(S.c, s < 0 ? 0.8 : -0.3)}" stroke-width="5"/>`;
      }
      d = portP(137, 142, 64); polar = d;
      // Bileziğe inen omuzlar
      const sh = q => `M${S.x0 - 15} ${CY - q * 118} L${S.x0 - 5} ${CY - q * 158} H${S.x1 + 5} L${S.x1 + 15} ${CY - q * 118} Z`;
      if (!isFace()) for (const q of [1, -1]) b += `<path d="${sh(q)}" fill="url(#metal)" stroke="${tone(S.c, -0.8)}" stroke-width="2.4"/><path d="M${S.x0 - 4} ${CY - q * 156} H${S.x1 + 4}" stroke="${tone(S.c, 0.7)}" stroke-width="2.4"/>`;
      b += bodyShape(S, d);
    } else if (S.shape === 'tank') {
      // Dikey kollu dikdörtgen: kolların ucu kulp olur
      const hx = 104, hy = 146;
      polar = rectP(CX - hx, CY - 132, hx * 2, 264, 10); d = polar;
      for (const s of [-1, 1]) for (const q of [-1, 1]) note('blocks', { kind: 'lug', x: s < 0 ? CX - hx : CX + hx - 30, y: q < 0 ? CY - hy : CY + hy - 58, w: 30, h: 58 });
      b = bodyShape(S, d);
      if (!isFace()) for (const s of [-1, 1]) {
        const bx = s < 0 ? CX - hx - 1 : CX + hx - 31;
        b += `<rect x="${bx}" y="${CY - hy}" width="32" height="${hy * 2}" rx="12" fill="url(#metalH)" stroke="${tone(S.c, -0.75)}" stroke-width="2"/><rect x="${bx + 8}" y="${CY - hy + 9}" width="5" height="${hy * 2 - 18}" rx="2.5" fill="#FFF" opacity="0.55"/>`;
      } else for (const s of [-1, 1]) b += `<rect x="${s < 0 ? CX - hx : CX + hx - 30}" y="${CY - 132}" width="30" height="264" fill="url(#metalH)"/>`;
    } else if (S.shape === 'pebble') {
      // Çakıl taşı gibi bombeli, kısa kulplu
      const L = { xi: 63.5, xo: 82, yt: 158, join: 52, lean: 0.3, cut: 4, len: 1, round: 5 };
      S.lug = L;
      polar = circleP(R); d = isFace() ? polar : pathOf(mirror(lugQuad(R, L)));
      lugBlocks(S);
      b = bodyShape(S, d);
      b += `<g opacity="${FLAT ? 0.3 : 1}"><ellipse cx="160" cy="222" rx="104" ry="92" fill="#FFF" opacity="0.16" clip-path="url(#bodyC)"/></g>`;
    } else {
      const q = caseQuad(S);
      if (q) { d = pathOf(mirror(q)); polar = d; b = bodyShape(S, d); if (S.shape === 'square') lugsSquare(S, v => { b = v + b; }); }
      else {
        polar = circleP(R);
        d = S.lug && !isFace() ? pathOf(mirror(lugQuad(R, S.lug))) : polar;
        lugBlocks(S);
        b = bodyShape(S, d, isFace() ? '' : lugFacets(S));
        if (F.oversize && S.finish === 'metal' && !isFace()) for (const [sx, sy] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) b += screw(CX + sx * (S.lug.xi + 15), CY + sy * 146, 6, tone(S.c, 0.35), sx * sy * 30);
      }
      if (S.shape === 'octagon') { INFO.case = [polar, pathOf(octo(146))]; return b; }
    }
    INFO.case = [polar];
    return b;
  }
  /** Köşeli kasanın kulpları: bilezikte omuz, deri kayışta dört kısa kol. */
  function lugsSquare(S, add) {
    if (S.F.bracelet) {
      if (isFace()) return;
      add([1, -1].map(q => `<path d="M${S.x0 - 24} ${CY - q * 118} Q${S.x0 - 16} ${CY - q * 146} ${S.x0 - 4} ${CY - q * 158} H${S.x1 + 4} Q${S.x1 + 16} ${CY - q * 146} ${S.x1 + 24} ${CY - q * 118} Z" fill="url(#metal)" stroke="${tone(S.c, -0.8)}" stroke-width="2.4"/>` +
        `<path d="M${S.x0 - 3} ${CY - q * 155.5} H${S.x1 + 3}" stroke="${tone(S.c, 0.75)}" stroke-width="2.4"/><path d="M${S.x0 + 6} ${CY - q * 154} V${CY - q * 130} M${S.x1 - 6} ${CY - q * 154} V${CY - q * 130}" stroke="${tone(S.c, -0.5)}" stroke-width="1.6" opacity="0.6"/>`).join(''));
      return;
    }
    const w = 24, gap = (S.x1 - S.x0) / 2 + 1, h = 52, top = CY - 162;
    let s = '';
    for (const sx of [-1, 1]) for (const q of [-1, 1]) {
      const x = sx < 0 ? CX - gap - w : CX + gap, y = q < 0 ? top : CY + 162 - h;
      note('blocks', { kind: 'lug', x, y, w, h });
      if (!isFace()) {
        // Uca doğru incelen, içe dönük kol
        const p = (a, b) => `${f1(CX + sx * (gap + a))} ${f1(CY + q * b)}`;
        s += `<path d="M${p(0, 110)} L${p(0, 159)} Q${p(1, 163)} ${p(5, 163)} L${p(15, 161)} Q${p(20, 159)} ${p(22, 152)} L${p(31, 110)} Z" fill="url(#metal)" stroke="${tone(S.c, -0.8)}" stroke-width="2.4" stroke-linejoin="round"/>` +
          `<path d="M${p(15, 159)} Q${p(18, 158)} ${p(20, 151)} L${p(28, 114)}" stroke="${tone(S.c, sx < 0 ? 0.75 : -0.4)}" stroke-width="4" fill="none"/>`;
      }
    }
    add(s);
  }
  /** 3D için kulpların ölçüsü: dikdörtgen + ucundan kasaya doğru iç ve dış kenar (kesit tablosu). */
  function lugBlocks(S) {
    const L = S.lug;
    if (!L) return;
    const o = lugOuter(S.R, L), at = y => {
      if (y >= o[0][1]) return L.xo - 0.6 * (y - o[0][1]) * (L.round > 4 ? 0.9 : 0.3);
      for (let i = 1; i < o.length; i++) if (o[i][1] <= y) { const t = (y - o[i][1]) / Math.max(1e-6, o[i - 1][1] - o[i][1]); return o[i][0] + (o[i - 1][0] - o[i][0]) * t; }
      return Math.sqrt(Math.max(0, S.R * S.R - y * y)) - 1;
    };
    const y0 = Math.max(56, Math.min(96, S.R * Math.cos(L.join * D2R))), prof = [];
    for (let i = 0; i <= 10; i++) { const y = y0 + (L.yt - 1 - y0) * i / 10; prof.push(Math.round((at(y) - L.xi) * 10) / 10); }
    for (const sx of [-1, 1]) for (const q of [-1, 1])
      note('blocks', { kind: 'lug', x: sx < 0 ? CX - L.xo : CX + L.xi, y: q < 0 ? CY - L.yt : CY + y0, w: L.xo - L.xi, h: L.yt - y0 });
    INFO.lug = { xi: L.xi, y0, yt: L.yt, w: prof, facet: L.facet || 3 };
  }
  const octo = (r, turn) => Array.from({ length: 8 }, (_, i) => pol(r, i * 45 + (turn === undefined ? 22.5 : turn)));
  /** Köşeleri yuvarlatılmış sekizgen (Petek): yarı genişlik, yarı yükseklik, köşe. */
  const portP = (w, h, c) => `M${f1(CX - w + c)} ${f1(CY - h)}L${f1(CX + w - c)} ${f1(CY - h)}Q${f1(CX + w - c * 0.18)} ${f1(CY - h + c * 0.1)} ${f1(CX + w)} ${f1(CY - h + c)}L${f1(CX + w)} ${f1(CY + h - c)}` +
    `Q${f1(CX + w - c * 0.18)} ${f1(CY + h - c * 0.1)} ${f1(CX + w - c)} ${f1(CY + h)}L${f1(CX - w + c)} ${f1(CY + h)}Q${f1(CX - w + c * 0.18)} ${f1(CY + h - c * 0.1)} ${f1(CX - w)} ${f1(CY + h - c)}L${f1(CX - w)} ${f1(CY - h + c)}Q${f1(CX - w + c * 0.18)} ${f1(CY - h + c * 0.1)} ${f1(CX - w + c)} ${f1(CY - h)}Z`;

  function screw(x, y, r, col, deg) {
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r + 1)}" fill="${tone(col, -0.8)}"/><circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r)}" fill="${col}"/><path d="M${f1(x - r * 0.6)} ${f1(y - r * 0.62)}A${f1(r * 0.85)} ${f1(r * 0.85)} 0 0 1 ${f1(x + r * 0.6)} ${f1(y - r * 0.62)}" stroke="#FFF" stroke-width="1" fill="none" opacity="0.8"/>` +
      `<rect x="${f1(x - r * 0.75)}" y="${f1(y - 0.9)}" width="${f1(r * 1.5)}" height="1.8" fill="${tone(col, -0.85)}" transform="rotate(${deg || 30} ${f1(x)} ${f1(y)})"/>`;
  }

  // ---- Kurma kolu, kronograf düğmeleri, siper, valf ---------------------------------------------------
  /** Kasanın deg yönündeki kenarı (merkezden uzaklık). */
  function rimAt(S, deg) {
    if (S.shape === 'ventura') return 156;
    if (S.shape === 'tank') return 104;
    const q = caseQuad(S);
    if (S.shape === 'porthole') return S.F.ears ? 157 : 137;
    if (!q) return S.R;
    const a = ((deg % 180) + 180) % 180, t = Math.abs(a > 90 ? 180 - a : a) * D2R;
    let best = S.R;
    for (let i = 1; i < q.length; i++) {
      const a0 = Math.atan2(q[i - 1][0], q[i - 1][1]), a1 = Math.atan2(q[i][0], q[i][1]);
      if ((a0 - t) * (a1 - t) <= 0 && a0 !== a1) { const k = (t - a0) / (a1 - a0); best = Math.hypot(q[i - 1][0] + (q[i][0] - q[i - 1][0]) * k, q[i - 1][1] + (q[i][1] - q[i - 1][1]) * k); }
    }
    return best;
  }
  function crownAt(S, deg, size, kind) {
    const c = S.c, x = CX + rimAt(S, deg) - 3, plastic = S.finish === 'plastic';
    let s = '';
    if (kind === 'cab') {
      // Mavi taşlı
      s += `<rect x="${f1(x)}" y="271" width="10" height="18" fill="url(#metalV)"/><path d="M${f1(x + 9)} 266 H${f1(x + 20)} Q${f1(x + 26)} 270 ${f1(x + 26)} 280 Q${f1(x + 26)} 290 ${f1(x + 20)} 294 H${f1(x + 9)} Z" fill="url(#metalV)" stroke="${tone(c, -0.8)}" stroke-width="1.6"/>`;
      for (let i = 0; i < 6; i++) { const y = 280 + 13 * Math.sin((i - 2.5) * 0.5); s += `<path d="M${f1(x + 11)} ${f1(y)} H${f1(x + 20)}" stroke="${tone(c, -0.6)}" stroke-width="1" opacity="0.7"/>`; }
      s += `<path d="M${f1(x + 24)} 270 Q${f1(x + 38)} 272 ${f1(x + 38)} 280 Q${f1(x + 38)} 288 ${f1(x + 24)} 290 Z" fill="#2A4FBF" stroke="#0E1F5C" stroke-width="1.4"/><ellipse cx="${f1(x + 29)}" cy="276" rx="3.4" ry="2.4" fill="#FFF" opacity="0.8"/>`;
      return `<g ${rot(deg - 90)}>${s}</g>`;
    }
    const onion = kind === 'onion', h = (onion ? 40 : 31) * size, w = (onion ? 26 : 19) * size, x1 = x + 7, hy = h / 2, o = tone(c, -0.82);
    s += `<rect x="${f1(x - 2)}" y="${f1(CY - h * 0.3)}" width="12" height="${f1(h * 0.6)}" fill="url(#metalV)" stroke="${o}" stroke-width="1.4"/>`;
    const body = onion ? `M${f1(x1)} ${f1(CY - hy * 0.62)} Q${f1(x1 + w * 0.5)} ${f1(CY - hy * 1.1)} ${f1(x1 + w)} ${f1(CY - hy * 0.66)} V${f1(CY + hy * 0.66)} Q${f1(x1 + w * 0.5)} ${f1(CY + hy * 1.1)} ${f1(x1)} ${f1(CY + hy * 0.62)} Z`
      : `M${f1(x1 + 2)} ${f1(CY - hy)} H${f1(x1 + w - 3)} Q${f1(x1 + w)} ${f1(CY - hy + 1)} ${f1(x1 + w)} ${f1(CY - hy + 5)} V${f1(CY + hy - 5)} Q${f1(x1 + w)} ${f1(CY + hy - 1)} ${f1(x1 + w - 3)} ${f1(CY + hy)} H${f1(x1 + 2)} Q${f1(x1)} ${f1(CY + hy)} ${f1(x1)} ${f1(CY + hy - 3)} V${f1(CY - hy + 3)} Q${f1(x1)} ${f1(CY - hy)} ${f1(x1 + 2)} ${f1(CY - hy)} Z`;
    s += `<path d="${body}" fill="url(#metalV)" stroke="${o}" stroke-width="1.7"/>`;
    // Tırtıklar kolun ekseni boyunca; kenarlara doğru sıklaşır
    const n = onion ? 8 : 9;
    for (let i = 0; i < n; i++) {
      const y = CY + hy * 0.88 * Math.sin((i - (n - 1) / 2) / ((n - 1) / 2) * 1.25), inset = onion ? 3 + Math.abs(y - CY) * 0.12 : 2.5;
      s += `<path d="M${f1(x1 + inset)} ${f1(y)} H${f1(x1 + w - inset - 1.5)}" stroke="${tone(c, -0.7)}" stroke-width="${onion ? 2 : 1.5}" opacity="${plastic ? 0.5 : 0.8}"/><path d="M${f1(x1 + inset)} ${f1(y + 1.5)} H${f1(x1 + w - inset - 1.5)}" stroke="${tone(c, 0.7)}" stroke-width="0.8" opacity="0.7"/>`;
    }
    s += `<path d="M${f1(x1 + w - 1.6)} ${f1(CY - hy * (onion ? 0.56 : 0.72))} V${f1(CY + hy * (onion ? 0.56 : 0.72))}" stroke="${tone(c, 0.75)}" stroke-width="1.6" opacity="0.8"/>`;
    return `<g ${rot(deg - 90)}>${s}</g>`;
  }
  function pusherAt(S, deg, kind) {
    const c = S.c, x = CX + rimAt(S, deg) - 3, o = tone(c, -0.82);
    const s = kind === 'screwpush'
      ? `<rect x="${f1(x)}" y="267" width="14" height="26" rx="3" fill="url(#metalV)" stroke="${o}" stroke-width="1.6"/>` + [271, 275.5, 280, 284.5, 289].map(y => `<path d="M${f1(x + 3)} ${y} H${f1(x + 12)}" stroke="${tone(c, -0.65)}" stroke-width="1.3"/>`).join('') +
        `<rect x="${f1(x + 13)}" y="271" width="11" height="18" rx="2.5" fill="url(#metalV)" stroke="${o}" stroke-width="1.6"/>`
      : kind === 'block' ? `<path d="M${f1(x)} 265 L${f1(x + 15)} 268 Q${f1(x + 18)} 269 ${f1(x + 18)} 272 V288 Q${f1(x + 18)} 291 ${f1(x + 15)} 292 L${f1(x)} 295 Z" fill="url(#metalV)" stroke="${o}" stroke-width="1.7"/><path d="M${f1(x + 14)} 271 V289" stroke="${tone(c, 0.7)}" stroke-width="1.6"/>`
      : `<rect x="${f1(x)}" y="274" width="14" height="12" fill="url(#metalV)" stroke="${o}" stroke-width="1.5"/><rect x="${f1(x + 12)}" y="269" width="10" height="22" rx="3.5" fill="url(#metalV)" stroke="${o}" stroke-width="1.6"/><path d="M${f1(x + 19)} 273 V287" stroke="${tone(c, 0.75)}" stroke-width="1.4" opacity="0.8"/>`;
    return `<g ${rot(deg - 90)}>${s}</g>`;
  }
  function crowns(S) {
    const F = S.F, main = S.crownDeg, c = S.c;
    let b = '';
    if (S.shape === 'reverso' || S.shape === 'hyper') return b;
    if (S.shape === 'ventura') {
      note('crowns', { deg: 90, size: 1.1, kind: 'crown' });
      b += `<path d="M336 258 L${CX + 158} 268 L${CX + 158} 292 L336 302 Z" fill="url(#metalV)" stroke="${tone(c, -0.82)}" stroke-width="2"/>`;
      return b + crownAt(S, 90, 1.1, 'std');
    }
    if (F.cabochon) {
      note('crowns', { deg: 90, size: 0.85, kind: 'cabochon' });
      b += crownAt(S, 90, 1, 'cab');
      if (F.guard) {
        note('crowns', { deg: 90, size: 1, kind: 'guard' });
        b += `<path d="M330 243 Q388 244 388 280 Q388 316 330 317" stroke="${tone(c, -0.82)}" stroke-width="13" fill="none" stroke-linecap="round"/><path d="M330 243 Q388 244 388 280 Q388 316 330 317" stroke="url(#metal)" stroke-width="9.5" fill="none" stroke-linecap="round"/>` +
          `<path d="M334 241 Q384 242 386 274" stroke="#FFF" stroke-width="2.2" fill="none" opacity="0.7" stroke-linecap="round"/>`;
      }
      return b;
    }
    if (F.guards || S.crown === 'guarded' || F.bez24g) {
      // Siper: kasadan kurma koluna uzanan iki omuz
      note('crowns', { deg: main, size: 1, kind: 'guard' });
      const g = s => `M${CX + 118} ${CY + s * 62} Q${CX + 150} ${CY + s * 48} ${CX + S.R + 11} ${CY + s * 25} L${CX + S.R + 10} ${CY + s * 17.5} L${CX + 128} ${CY + s * 17.5} Z`;
      b += `<g ${rot(main - 90)}>` + [-1, 1].map(s => `<path d="${g(s)}" fill="url(#metal)" stroke="${tone(c, -0.82)}" stroke-width="2.6" stroke-linejoin="round"/><path d="M${CX + 128} ${CY + s * 56} Q${CX + 150} ${CY + s * 45} ${CX + S.R + 9} ${CY + s * 25}" stroke="${tone(c, s < 0 ? 0.7 : -0.35)}" stroke-width="3" fill="none"/>`).join('') + '</g>';
    }
    const put = (deg, size, kind) => { note('crowns', { deg, size: Math.round(size * (kind === 'onion' ? 1.35 : 1) * 100) / 100, kind: 'crown' }); return crownAt(S, deg, size, kind); };
    const size = F.oversize ? 1.15 : S.R < 130 ? 0.78 : F.thin ? 0.84 : S.crown === 'onion' ? 1.12 : 1;
    b += F.twocrown ? put(62, 0.9, 'std') + put(118, 0.9, 'std') : put(main, size, S.crown === 'onion' ? 'onion' : 'std');
    if (F.valve) b += put(302, 0.72, 'std');
    if (F.chrono || F.mrdaddy) {
      const kind = F.screwpush ? 'screwpush' : S.lug && ['sharp', 'chunky'].includes(S.lug.kind) || S.shape === 'octagon' || S.shape === 'square' ? 'block' : 'pump';
      for (const a of [-1, 1]) {
        const deg = S.crownDeg === 270 ? 90 + a * 32 : main + a * 33;
        note('crowns', { deg, size: 22 / 32, len: 1, kind: kind === 'screwpush' ? 'screwpush' : 'pusher' });
        b += pusherAt(S, deg, kind);
      }
    }
    if (F.gemcrown) { const x = CX + S.R + 23; b += `<path d="M${x} 269 L${x + 12} 280 L${x} 291 L${x - 7} 280 Z" fill="#EEF3F8" stroke="#8A96A2" stroke-width="1.2"/><path d="M${x} 269 V291 M${x - 7} 280 H${x + 12}" stroke="#FFF" stroke-width="0.9"/>`; }
    return b;
  }

  // ---- Çerçeve ----------------------------------------------------------------------------------------
  const num = (r, deg, txt, size, col, font, extra) => `<text x="${CX}" y="${f1(CY - r + size * 0.36)}" ${font || SANS} font-size="${size}" font-weight="bold" fill="${col}" text-anchor="middle" ${extra || ''} ${rot(deg)}>${txt}</text>`;
  const tick = (r0, r1, deg, w, col, op) => `<rect x="${f2(CX - w / 2)}" y="${f1(CY - r0)}" width="${w}" height="${f1(r0 - r1)}" fill="${col}" ${op ? `opacity="${op}"` : ''} ${rot(deg)}/>`;

  /** Renkli halka: kenarında metal dudak, üstünde cam gibi parıltı; iki renkliyse 9-3 çizgisinden ayrılır. */
  function insertRing(S, r0, r1, c1, c2) {
    let b = ring(r0, r1, c1);
    if (c2) b += `<path d="${sector(r0, r1, 90, 270)}" fill="${c2}"/>`;
    if (!FLAT) {
      b += `<path d="${sector(r0, r1, 292, 346)}" fill="#FFF" opacity="0.13"/><path d="${sector(r0, r1, 302, 330)}" fill="#FFF" opacity="0.1"/><path d="${sector(r0, r1, 118, 150)}" fill="#FFF" opacity="0.07"/>`;
      b += line(r0 - 0.8, '#000', 1.8, 0.4) + line(r1 + 0.8, '#000', 1.8, 0.4);
    }
    return b;
  }
  function knurl(S, r, n, depth) {
    // Dalgıç halkasının tırtıklı kenarı
    const pts = [];
    for (let i = 0; i < n * 4; i++) pts.push(pol(r + (i % 4 < 2 ? depth : -depth), i * 90 / n + 45 / n));
    return `<path d="${pathOf(pts)}" fill="${tone(S.c, -0.75)}"/>` + sheen(S.c, r - depth - 0.4, r - 9, 1) + (() => {
      let s = '';
      for (let i = 0; i < n; i++) s += `<path d="${sector(r + depth - 0.6, r - depth - 1, (i + 0.52) * 360 / n - 180 / n * 0.5, (i + 0.52) * 360 / n + 180 / n * 0.5)}" fill="${tone(S.c, (glint((i + 0.5) * 360 / n) + 0.1) * (FLAT ? 0.3 : 1))}"/>`;
      return s;
    })();
  }

  function bezelRing(S, m) {
    const F = S.F, c = S.c, R0 = S.R0, dr = S.dr, mark = F.cream ? CREAM : '#F2F2EE';
    const set = (d, h) => { INFO.bezel = [d]; INFO.bezelH = h; };
    if (S.shape === 'hyper') { set(rectP(106, 152, 188, 252, 42), 0.03); return ''; }
    if (S.shape === 'reverso') { set(rectP(112, 160, 176, 240, 8), 0.012); return ''; }
    if (S.shape === 'ventura') {
      set(Art.ventura.path(13), 0.025);
      const d = Art.ventura.path(13);
      return `<path d="${d}" fill="url(#metal)"/><path d="${d}" fill="none" stroke="${tone(c, 0.8)}" stroke-width="2.4"/><path d="${Art.ventura.path(19)}" fill="none" stroke="${tone(c, -0.7)}" stroke-width="4"/>`;
    }
    if (S.shape === 'tank') {
      set(rectP(CX - 73, CY - 120, 146, 240, 5), 0.01);
      return `<rect x="${CX - 74}" y="${CY - 121}" width="148" height="242" rx="6" fill="${tone(c, -0.7)}"/><rect x="${CX - 72}" y="${CY - 119}" width="144" height="238" rx="5" fill="url(#edge)"/>`;
    }
    if (S.shape === 'square') {
      const q = S.F.screws;
      set(q ? rectP(CX - 121, CY - 121, 242, 242, 34) : rectP(CX - 114, CY - 114, 228, 228, F.chrono2 ? 20 : 34), q ? 0.03 : 0.014);
      if (!q) return `<rect x="${CX - 114}" y="${CY - 114}" width="228" height="228" rx="${F.chrono2 ? 20 : 34}" fill="url(#edge)"/><rect x="${CX - 110}" y="${CY - 110}" width="220" height="220" rx="${F.chrono2 ? 17 : 31}" fill="${tone(c, F.chrono2 ? -0.12 : 0.12)}"/>`;
      // Vidalı kare çerçeve: kasa fırçalı, çerçeve parlak
      let b = `<rect x="${CX - 122}" y="${CY - 122}" width="244" height="244" rx="35" fill="${tone(c, -0.72)}"/><rect x="${CX - 120}" y="${CY - 120}" width="240" height="240" rx="33" fill="url(#edge)"/><rect x="${CX - 116}" y="${CY - 116}" width="232" height="232" rx="30" fill="url(#metal)"/>`;
      for (const [x, y] of [[-97, -100], [0, -108], [97, -100], [108, 0], [97, 100], [0, 108], [-97, 100], [-108, 0]]) b += screw(CX + x, CY + y, 5.6, tone(c, 0.3), x + y * 2);
      return b;
    }
    if (S.shape === 'porthole') {
      set(portP(R0 - 3, R0, 54), 0.04);
      // Fırçalı üst yüz, çevresinde parlak pah
      return `<path d="${portP(R0 - 2, R0 + 1, 54)}" fill="${tone(c, -0.72)}"/><path d="${portP(R0 - 4, R0 - 1, 53)}" fill="url(#edge)"/><path d="${portP(R0 - 8, R0 - 5, 51)}" fill="url(#metal)"/><path d="${portP(R0 - 8, R0 - 5, 51)}" fill="url(#grain)" opacity="0.3"/>` +
        `<path d="${portP(dr + 1, dr + 4, 47)}" fill="${tone(c, -0.6)}"/>`;
    }
    if (S.shape === 'octagon') {
      const o = r => pathOf(octo(r));
      set(o(142), 0.06);
      let b = `<path d="${o(147)}" fill="#15171A"/><path d="${o(144)}" fill="url(#edge)"/><path d="${o(138)}" fill="url(#metal)"/><path d="${o(138)}" fill="url(#grain)" opacity="0.35"/>` + disc(dr + 7, tone(c, -0.6)) + sheen(c, dr + 6, dr, 1, 180);
      // Sekiz altıgen vida
      for (let i = 0; i < 8; i++) {
        const [x, y] = pol(127, i * 45), hexa = (r, t) => pathOf(Array.from({ length: 6 }, (_, k) => [x + r * Math.cos((k * 60 + t) * D2R), y + r * Math.sin((k * 60 + t) * D2R)]));
        b += `<path d="${hexa(8.6, i * 45)}" fill="${tone(c, -0.75)}"/><path d="${hexa(7, i * 45)}" fill="${tone(c, 0.55)}"/><rect x="${f1(x - 5.4)}" y="${f1(y - 1.1)}" width="10.8" height="2.2" fill="${tone(c, -0.75)}" transform="rotate(${i * 45} ${f1(x)} ${f1(y)})"/>`;
      }
      return b;
    }
    const gap = disc(R0 + 2, tone(c, -0.72), `opacity="${FLAT ? 0.45 : 0.9}"`); // kasa ile çerçevenin arasındaki gölge
    const lip = dr2 => sheen(c, dr2 + 4, dr2, 0.9, 180);
    set(circleP(R0), { thin: 0.015, step: 0.05, fluted: 0.075, coin: 0.075, grip: 0.11, screwed: 0.06, hscrews: 0.05, stones: 0.06, claws: 0.05, greek: 0.06 }[S.bezel] || 0.1);
    let b = gap;
    switch (S.bezel) {
      case 'thin': return b + sheen(c, R0, dr, 1) + line(dr + 1.2, tone(c, -0.6), 1.6, 0.6);
      case 'step': // dışta parlak pah, ortada fırçalı düz yüz, içte ince parlak dudak
        if (S.finish === 'plastic' || S.finish === 'wood') return b + disc(R0, tone(c, 0.1)) + (S.finish === 'wood' ? `<clipPath id="bzW"><path d="${circleP(R0)}"/></clipPath>` + woodGrain(tone(c, 0.1), 'bzW') : '') + line(R0 - 2, '#FFF', 2.4, 0.35) + line(dr + 1.5, '#000', 3, 0.35);
        return b + sheen(c, R0, R0 - 5, 1.1) + sheen(tone(c, -0.05), R0 - 5, dr + 3, 0.55, 30) + lip(dr);
      case 'coin': {
        b += sheen(c, R0, dr, 0.8);
        for (let i = 0; i < 100; i++) b += tick(R0, R0 - 9, i * 3.6, 2.5, tone(c, (i % 2 ? 0.55 : -0.55) * (FLAT ? 0.5 : 1)));
        return b + line(R0 - 9.6, tone(c, -0.7), 1.4, 0.7) + lip(dr);
      }
      case 'fluted': {
        // Yivler: her dişin aydınlık ve gölge yüzü, ışığın geldiği yere göre
        const n = 60, r1 = dr + 4;
        for (let i = 0; i < n * 2; i++) {
          const a = i * 180 / n, v = i % 2 ? 0.42 : -0.34, g = glint(a);
          b += `<path d="${sector(R0, r1, a - 0.06, a + 180 / n + 0.06)}" fill="${tone(c, FLAT ? v * 0.5 : Math.max(-0.75, Math.min(0.95, v + g * 0.75)))}"/>`;
        }
        return b + line(R0 - 0.6, tone(c, -0.65), 1.3, 0.8) + lip(dr);
      }
      case 'grip': {
        b += disc(R0, tone(c, -0.45));
        for (let i = 0; i < 30; i++) b += `<path d="${sector(R0, dr + 8, i * 12 - 4, i * 12 + 4)}" fill="${tone(c, glint(i * 12) * (FLAT ? 0.3 : 1) + 0.12)}"/><path d="${sector(R0, dr + 8, i * 12 + 2.6, i * 12 + 4)}" fill="${tone(c, -0.5)}"/>`;
        return b + sheen(c, dr + 9, dr, 1, 180);
      }
      case 'screwed': {
        const n = F.bezelscrews ? 8 : 8;
        b += sheen(c, R0, R0 - 5, 1.1) + sheen(tone(c, -0.06), R0 - 5, dr + 4, 0.5, 30) + lip(dr);
        for (let i = 0; i < n; i++) { const [x, y] = pol((R0 + dr) / 2, 22.5 + i * 45); b += screw(x, y, 5.4, tone(c, lum(c) < 0.35 ? 0.45 : 0.3), 22.5 + i * 45); }
        return b;
      }
      case 'hscrews': {
        b += sheen(c, R0, R0 - 5, 1.1) + sheen(tone(c, 0.05), R0 - 5, dr + 3, 0.6, 30) + lip(dr);
        for (let i = 0; i < 6; i++) {
          const a = 30 + i * 60, [x, y] = pol((R0 + dr) / 2 + 1, a);
          b += `<circle cx="${f1(x)}" cy="${f1(y)}" r="8.6" fill="#3A3F46"/><circle cx="${f1(x)}" cy="${f1(y)}" r="7.4" fill="#DDE2E8"/><path d="M-3.6 -4.4 V4.4 M3.6 -4.4 V4.4 M-3.6 0 H3.6" stroke="#3E444C" stroke-width="2.3" transform="translate(${f1(x)} ${f1(y)}) rotate(${a + 20})"/>`;
        }
        return b;
      }
      case 'stones': {
        // Tek sıra pırlanta
        b += sheen(c, R0, dr, 0.7);
        const n = Math.round((R0 + dr) * Math.PI / 15);
        for (let i = 0; i < n; i++) { const [x, y] = pol((R0 + dr) / 2, i * 360 / n); b += stone(x, y, Math.min(6.4, (R0 - dr) / 2 - 1), i * 37); }
        return b;
      }
      case 'gems': {
        b += disc(R0, F.rainbow ? tone(c, 0.1) : '#111214') + line(R0 - 1, tone(c, 0.5), 2);
        for (let i = 0; i < 36; i++) b += Art.gem.baguette(CX, CY - R0 + 3, (R0 + dr) * Math.PI / 36 - 1.4, R0 - dr - 7, F.rainbow ? Art.gem.rainbow(i / 36) : '#EEF3F8', i * 10);
        return b + sheen(c, dr + 3.5, dr, 0.9, 180);
      }
      case 'greek': {
        // Mineli halkada altın Grek deseni
        const g = S.gold ? c : '#D4AF37', w = R0 - 5 - dr - 4, r1 = R0 - 5, n = 26;
        b += sheen(g, R0, r1, 1) + ring(r1, dr + 4, '#131315');
        for (let i = 0; i < n; i++) b += `<path d="M${f1(-w * 0.62)} ${f1(-(r1 - w + 3.2))} V${f1(-(r1 - 3.2))} H${f1(w * 0.5)} V${f1(-(r1 - w * 0.72))} H${f1(-w * 0.12)} V${f1(-(r1 - w * 0.42))}" stroke="${tone(g, 0.25 + glint(i * 360 / n) * 0.5)}" stroke-width="2.5" fill="none" transform="translate(${CX} ${CY}) rotate(${f2(i * 360 / n)})"/>`;
        return b + sheen(g, dr + 4, dr, 1, 180);
      }
      case 'claws': {
        b += sheen(c, R0, R0 - 4, 1.1) + sheen(tone(c, 0.06), R0 - 4, dr + 3, 0.45, 20) + lip(dr);
        for (let h = 0; h < 12; h++) if (h % 6 !== 3) b += num((R0 + dr) / 2 - 1, h * 30, ROMANS[h], 14, tone(c, -0.72), ROMAN);
        for (const a of [84, 96, 264, 276]) b += `<path d="M${CX - 6} ${CY - R0 - 1} H${CX + 6} L${CX + 4.6} ${CY - dr + 2} H${CX - 4.6} Z" fill="url(#metalH)" stroke="${tone(c, -0.7)}" stroke-width="1.3" ${rot(a)}/>`;
        return b;
      }
    }
    // Renkli halkalılar: dalgıç, 24 saat, takimetre, hesap cetveli
    const knurled = S.bezel !== 'tachy' && S.bezel !== 'slide';
    const c1 = S.insert || S.bez1 || (S.bezel === 'tachy' ? '#15171A' : mix(S.dial, '#000000', 0.5)), c2 = S.bez2;
    let out = R0 - 4.5;
    if (S.bezel === 'dodeca') {
      // On iki köşeli çelik halka ve üstünde altı kabara
      const pts = Array.from({ length: 12 }, (_, i) => pol(R0 + 4, i * 30 + 15));
      INFO.bezel = [pathOf(Array.from({ length: 12 }, (_, i) => pol(R0 + 2, i * 30 + 15)))];
      b = `<path d="${pathOf(pts.map(p => [CX + (p[0] - CX) * 1.015, CY + (p[1] - CY) * 1.015]))}" fill="${tone(c, -0.75)}"/><path d="${pathOf(pts)}" fill="url(#metal)"/>`;
      for (let i = 0; i < 12; i++) b += `<path d="${pathOf([pts[i], pts[(i + 1) % 12], pol(R0 - 8, i * 30 + 45), pol(R0 - 8, i * 30 + 15)])}" fill="${tone(c, glint(i * 30 + 30) * (FLAT ? 0.3 : 1.1))}"/>`;
      for (let i = 0; i < 12; i += 1) b += `<rect x="${CX - 4}" y="${f1(CY - R0 + 2)}" width="8" height="7" rx="2" fill="${tone(c, 0.5)}" stroke="${tone(c, -0.7)}" stroke-width="1" ${rot(i * 30)}/>`;
      out = R0 - 9;
    } else if (F.scallop) {
      // Dalgalı kenar (Deniz Ustası)
      const pts = [];
      for (let i = 0; i < 180; i++) pts.push(pol(R0 - 0.5 + 2.6 * Math.cos(i * 2 * 12 * D2R), i * 2));
      b += `<path d="${pathOf(pts.map(p => [CX + (p[0] - CX) * 1.012, CY + (p[1] - CY) * 1.012]))}" fill="${tone(c, -0.75)}"/><clipPath id="scl"><path d="${pathOf(pts)}"/></clipPath><g clip-path="url(#scl)">${sheen(c, R0 + 4, out - 1, 1)}</g>`;
    } else if (knurled) b += knurl(S, R0, F.diver ? 60 : 72, F.diver ? 1.7 : 1.1);
    else b += sheen(c, R0, out - 1, 1.1);
    const inn = dr + 3.5, mid = (out + inn) / 2, wd = out - inn;
    b += insertRing(S, out, inn, c1, c2);
    if (S.bezel === 'tachy') {
      for (const v of [400, 300, 240, 200, 180, 160, 140, 120, 110, 100, 90, 80, 70, 60]) b += num(mid - 1.5, 3600 / v * 6, v, 11.5, mark, DIN) + (v > 60 ? tick(out - 1.2, out - 4.6, 3600 / v * 6 - 7.5 * (v > 99 ? 1 : 0.8), 1.5, mark, 0.8) : '');
      b += [...'TAKİMETRE'].map((ch, i) => num(mid - 1.5, 9.5 + i * 4.3, ch, 7.8, mark, DIN)).join('');
    } else if (S.bezel === 'h24') {
      for (let h = 2; h < 24; h += 2) b += num(mid, h * 15, h, 16, mark, DIN);
      for (let h = 1; h < 24; h += 2) b += `<circle cx="${CX}" cy="${f1(CY - mid)}" r="2.1" fill="${mark}" ${rot(h * 15)}/>`;
      b += `<path d="M${CX - 9} ${f1(CY - out + 2)} H${CX + 9} L${CX} ${f1(CY - inn - 1)} Z" fill="${LUME}"/>`;
    } else if (S.bezel === 'slide') {
      for (let i = 0; i < 90; i++) b += tick(out - 1, out - (i % 5 ? 4 : 7), i * 4, 1.3, mark, 0.9);
      [10, 12, 14, 16, 18, 20, 25, 30, 35, 40, 45, 50, 60, 70, 80].forEach((v, i) => { b += num(mid - 3, i * 24, v, 9.6, v === 60 || v === 10 ? '#F2B24A' : mark, DIN); });
    } else {
      // Dakika halkası: 12'de ışıklı üçgen, onlarda rakam, ilk çeyrekte tek tek dakikalar
      for (let i = 1; i < 60; i++) {
        if (i % 10 === 0) b += num(mid, i * 6, i, Math.min(17, wd * 0.78), mark, DIN);
        else if (i % 5 === 0) b += `<rect x="${CX - 2.4}" y="${f1(CY - out + 3.5)}" width="4.8" height="${f1(wd - 7)}" rx="1.6" fill="${mark}" ${rot(i * 6)}/>`;
        else if (i < (F.diver ? 20 : 60)) b += tick(out - 3.5, out - (F.diver ? 11 : 7.5), i * 6, 1.8, mark, 0.9);
      }
      b += `<path d="M${CX - 11} ${f1(CY - out + 2.5)} H${CX + 11} L${CX} ${f1(CY - inn - 1.5)} Z" fill="${mark}"/><circle cx="${CX}" cy="${f1(CY - out + wd * 0.38)}" r="3.6" fill="#B9EBC2" stroke="#3E6B49" stroke-width="0.8"/>`;
    }
    return b + sheen(c, inn, dr, 0.9, 180);
  }
  /** Yuvarlak kesim taş. */
  function stone(x, y, r, turn) {
    const p = k => [x + r * 0.62 * Math.cos((k * 45 + turn) * D2R), y + r * 0.62 * Math.sin((k * 45 + turn) * D2R)];
    return `<circle cx="${f1(x)}" cy="${f1(y)}" r="${f1(r)}" fill="#DCE8F1" stroke="#7F8E9B" stroke-width="0.9"/><path d="${pathOf([0, 1, 2, 3, 4, 5, 6, 7].map(p))}" fill="#F7FBFE" stroke="#A9BAC8" stroke-width="0.6"/>` +
      `<path d="${pathOf([p(0), p(1), [x, y]])}" fill="#AFC4D6"/><path d="${pathOf([p(3), p(4), [x, y]])}" fill="#FFFFFF"/><path d="${pathOf([p(5), p(6), [x, y]])}" fill="#C7D7E4"/>`;
  }
  const ROMANS = ['XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];

  Art.head = { specOf, tone, mix, sheen, ring, disc, line, sector, glint, pol, rot, num, tick, screw, stone, defsOf, bodyShape, caseBody, crowns, bezelRing, octo, portP, pathOf, rectP, circleP, bez, woodGrain, seeded, lum, isDark, rgb, hex, f1, f2,
    F: { SANS, SERIF, ROMAN, DIN, BOOK, SOFT }, C: { GOLD, BLUE, RED, CREAM, LUME }, ROMANS,
    begin(mode, info) { const p = [MODE, INFO, FLAT]; MODE = mode; INFO = info; FLAT = mode === 'face'; return p; }, end(p) { [MODE, INFO, FLAT] = p; } };
})(typeof window !== 'undefined' ? window : globalThis);
