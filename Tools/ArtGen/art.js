// Saat Dükkanı: oyunun bütün çizimlerini SVG olarak üreten fonksiyonlar.
// build.js bunları PNG'ye çevirip Assets/Resources/Art altına yazar; Unity de oradan yükler.
// Çizimlerin hepsi bu proje için elle tasarlandı (başka bir oyundan alınmadı).
(function (global) {
  'use strict';

  // ------------------------------------------------------------------
  //  Yardımcılar
  // ------------------------------------------------------------------
  function rgb(h) { const v = parseInt(h.replace('#', ''), 16); return [(v >> 16) & 255, (v >> 8) & 255, v & 255]; }
  function hex(c) { return '#' + c.map(x => Math.max(0, Math.min(255, Math.round(x))).toString(16).padStart(2, '0')).join(''); }
  /** k < 0 koyulaştırır, k > 0 açar (-1..1). */
  function shade(h, k) { const c = rgb(h); return hex(c.map(x => (k < 0 ? x * (1 + k) : x + (255 - x) * k))); }
  function lum(h) { const c = rgb(h).map(x => x / 255); return c[0] * 0.299 + c[1] * 0.587 + c[2] * 0.114; }
  function svg(w, h, body, defs) {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">` +
      `<defs>${defs || ''}</defs>${body}</svg>`;
  }
  const FONT = 'font-family="Liberation Sans, Arial, sans-serif"';
  const WHITE = '#FFFFFF';
  const G87 = shade(WHITE, -0.13), G75 = shade(WHITE, -0.25), G70 = shade(WHITE, -0.3), G68 = shade(WHITE, -0.32);

  // ------------------------------------------------------------------
  //  Müşteri: renklendirilebilir katmanlar (600 x 720 tuval)
  //  "tint" kanalı olan parçalar beyaz/gri çizilir; Unity'de Image.color ile çarpılarak
  //  müşterinin ten, saç, kıyafet... rengini alır. tint = null olanlar olduğu gibi kullanılır.
  // ------------------------------------------------------------------
  const EXPRESSIONS = ['bigsmile', 'happy', 'neutral', 'annoyed', 'angry'];

  const BROWS = {
    bigsmile: [[226, 250], [254, 230], [284, 242]],
    happy: [[226, 254], [254, 236], [284, 246]],
    neutral: [[226, 254], [254, 245], [284, 250]],
    annoyed: [[226, 246], [256, 247], [284, 258]],
    angry: [[228, 238], [258, 248], [286, 264]],
  };

  const LIP = '#5E1F1F';
  const MOUTHS = {
    bigsmile: `<path d="M256 378 Q300 436 344 378 Q300 394 256 378 Z" fill="${LIP}"/><path d="M265 382 Q300 393 335 382 L332 391 Q300 401 268 391 Z" fill="#FFFFFF"/>`,
    happy: `<path d="M264 384 Q300 414 336 384" stroke="${LIP}" stroke-width="8" fill="none" stroke-linecap="round"/>`,
    neutral: `<path d="M272 392 Q300 398 328 392" stroke="${LIP}" stroke-width="8" fill="none" stroke-linecap="round"/>`,
    annoyed: `<path d="M270 398 Q300 384 330 398" stroke="${LIP}" stroke-width="8" fill="none" stroke-linecap="round"/>`,
    angry: `<path d="M262 404 Q300 374 338 404" stroke="${LIP}" stroke-width="9" fill="none" stroke-linecap="round"/>`,
  };

  const SIDEBURNS = `<path d="M178 276 L198 268 L198 338 L184 338 Z" fill="#FFFFFF"/><path d="M422 276 L402 268 L402 338 L416 338 Z" fill="#FFFFFF"/>`;
  const SHINE = `<path d="M234 184 Q292 162 354 176" stroke="#FFFFFF" stroke-width="10" fill="none" stroke-linecap="round" opacity="0.16"/>`;
  const SHORT_CAP = 'M176 300 Q164 162 300 142 Q436 162 424 300 Q416 236 382 212 Q342 194 300 198 Q240 196 206 220 Q184 246 176 300 Z';

  function customerParts() {
    const P = [];
    const add = (name, tint, body, defs) => P.push({ name, tint, svg: svg(600, 720, body, defs) });

    // Arka saç
    add('hairback_long', 'hair', `<path d="M168 300 Q150 136 300 122 Q450 136 432 300 L450 552 Q300 596 150 552 Z" fill="${G70}"/>`);
    add('hairback_bun', 'hair', `<circle cx="300" cy="136" r="62" fill="#FFFFFF"/>`);
    add('hairback_bun_shine', null, `<path d="M258 116 Q300 88 342 116" stroke="#FFFFFF" stroke-width="9" fill="none" opacity="0.22" stroke-linecap="round"/>`);

    // Gövde ve boyun
    add('body', 'cloth',
      `<path d="M30 720 L30 650 Q40 528 188 484 Q244 468 300 468 Q356 468 412 484 Q560 528 570 650 L570 720 Z" fill="url(#torso)"/>`,
      `<linearGradient id="torso" x1="0" x2="1" y1="0" y2="0"><stop offset="0" stop-color="${G68}"/><stop offset="0.28" stop-color="#FFFFFF"/>` +
      `<stop offset="0.72" stop-color="#FFFFFF"/><stop offset="1" stop-color="${G68}"/></linearGradient>`);
    add('neck', 'skin',
      `<path d="M248 370 L248 476 Q300 510 352 476 L352 370 Z" fill="${G87}"/>` +
      `<path d="M248 414 Q300 450 352 414 L352 438 Q300 472 248 438 Z" fill="${G70}" opacity="0.45"/>`);

    // Kıyafetler
    add('jacket_shirt', 'shirt', `<path d="M244 470 L300 590 L356 470 Z" fill="#FFFFFF"/>`);
    add('jacket_tie', 'tie',
      `<path d="M287 488 L313 488 L320 570 L300 618 L280 570 Z" fill="#FFFFFF"/>` +
      `<path d="M289 474 L311 474 L315 494 L300 503 L285 494 Z" fill="${G75}"/>`);
    add('jacket_collar', 'shirt',
      `<path d="M246 464 L300 506 L272 526 L234 482 Z" fill="#FFFFFF"/><path d="M354 464 L300 506 L328 526 L366 482 Z" fill="#FFFFFF"/>`);
    add('jacket_lapels', 'cloth',
      `<path d="M234 480 L300 650 L212 566 L192 498 Z" fill="${G68}"/><path d="M366 480 L300 650 L388 566 L408 498 Z" fill="${G68}"/>` +
      `<path d="M234 480 L300 650 M366 480 L300 650" stroke="#FFFFFF" stroke-width="3" opacity="0.6"/>` +
      `<rect x="420" y="560" width="60" height="10" rx="4" fill="#FFFFFF" opacity="0.4"/>`);
    add('shirt_collar', 'cloth',
      `<path d="M246 462 L300 500 L264 530 L230 480 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="3"/>` +
      `<path d="M354 462 L300 500 L336 530 L370 480 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="3"/>` +
      `<path d="M300 500 L300 720" stroke="${G68}" stroke-width="4"/>` +
      `<circle cx="300" cy="560" r="6" fill="${G68}"/><circle cx="300" cy="620" r="6" fill="${G68}"/><circle cx="300" cy="680" r="6" fill="${G68}"/>`);
    add('sweater_neck', 'cloth',
      `<path d="M244 470 Q300 520 356 470" stroke="${G68}" stroke-width="18" fill="none" stroke-linecap="round"/>` +
      `<path d="M244 470 Q300 520 356 470" stroke="#FFFFFF" stroke-width="4" fill="none" opacity="0.5"/>`);
    add('blouse_neck', 'skin', `<path d="M250 470 Q300 540 350 470" fill="${G87}"/>`);
    add('blouse_trim', 'cloth', `<path d="M246 468 Q300 548 354 468" stroke="${G87}" stroke-width="10" fill="none"/>`);
    add('necklace', null, `<path d="M262 486 Q300 530 338 486" stroke="#E5BD52" stroke-width="4" fill="none"/><circle cx="300" cy="526" r="8" fill="#E5BD52"/><circle cx="298" cy="523" r="3" fill="#FFF3C2"/>`);
    add('tshirt_neck', 'cloth', `<path d="M250 472 Q300 506 350 472" stroke="${G68}" stroke-width="12" fill="none" stroke-linecap="round"/>`);

    // Kulaklar, küpeler, kafa
    let ears = '', rings = '';
    for (const s of [-1, 1]) {
      const x = 300 + s * 118;
      ears += `<ellipse cx="${x}" cy="304" rx="24" ry="36" fill="#FFFFFF"/><ellipse cx="${x + s * 3}" cy="306" rx="11" ry="20" fill="${G87}"/>`;
      rings += `<circle cx="${x + s * 2}" cy="344" r="8" fill="#E5BD52"/><circle cx="${x}" cy="342" r="3" fill="#FFF3C2"/>`;
    }
    add('ears', 'skin', ears);
    add('earrings', null, rings);
    add('head', 'skin',
      `<path d="M180 286 Q180 148 300 148 Q420 148 420 286 Q420 398 346 430 Q300 448 254 430 Q180 398 180 286 Z" fill="url(#face)"/>`,
      `<radialGradient id="face" cx="0.42" cy="0.36" r="0.78"><stop offset="0" stop-color="#FFFFFF"/>` +
      `<stop offset="0.65" stop-color="#FFFFFF"/><stop offset="1" stop-color="${G87}"/></radialGradient>`);
    add('blush', null, `<circle cx="230" cy="352" r="22" fill="#E8665A" opacity="0.2"/><circle cx="370" cy="352" r="22" fill="#E8665A" opacity="0.2"/>`);

    // Gözler ve göz kapakları
    let open = '', closed = '', lidsAnnoyed = '', lidsAngry = '';
    for (const s of [-1, 1]) {
      const x = 300 + s * 46, y = 302;
      open += `<ellipse cx="${x}" cy="${y}" rx="16" ry="19" fill="#FFFFFF"/>` +
              `<circle cx="${x - s}" cy="${y + 3}" r="10.5" fill="#2A1A10"/><circle cx="${x + 3}" cy="${y - 2}" r="3.6" fill="#FFFFFF"/>`;
      closed += `<path d="M${x - 17} ${y + 5} Q${x} ${y - 15} ${x + 17} ${y + 5}" stroke="#2A1A10" stroke-width="7" fill="none" stroke-linecap="round"/>`;
      lidsAnnoyed += `<path d="M${x - 21} ${y - 23} L${x + 21} ${y - 23} L${x + 21} ${y - 3} Q${x} ${y - 9} ${x - 21} ${y - 3} Z" fill="#FFFFFF"/>`;
      const yl = s < 0 ? y - 13 : y + 1, yr = s < 0 ? y + 1 : y - 13;
      lidsAngry += `<path d="M${x - 21} ${y - 25} L${x + 21} ${y - 25} L${x + 21} ${yr} L${x - 21} ${yl} Z" fill="#FFFFFF"/>`;
    }
    add('eyes_open', null, open);
    add('eyes_closed', null, closed);
    add('lids_annoyed', 'skin', lidsAnnoyed);
    add('lids_angry', 'skin', lidsAngry);

    // Kaşlar ve ağız (her ifade için)
    for (const ex of EXPRESSIONS) {
      let b = '';
      for (const s of [-1, 1]) {
        const q = BROWS[ex].map(([x, y]) => [s < 0 ? x : 600 - x, y]);
        b += `<path d="M${q[0][0]} ${q[0][1]} Q${q[1][0]} ${q[1][1]} ${q[2][0]} ${q[2][1]}" stroke="${G70}" stroke-width="12" fill="none" stroke-linecap="round"/>`;
      }
      add('brows_' + ex, 'hair', b);
      add('mouth_' + ex, null, MOUTHS[ex]);
    }

    add('nose', 'skin', `<path d="M302 300 Q288 338 300 349 Q312 353 320 345" stroke="${G70}" stroke-width="6" fill="none" stroke-linecap="round"/>`);

    // Sakal, kirli sakal, bıyık
    const beard = 'M182 296 Q184 450 300 472 Q416 450 418 296 Q410 332 402 368 Q384 434 300 442 Q216 434 198 368 Q190 332 182 296 Z';
    add('beard', 'hair', `<path d="${beard}" fill="#FFFFFF"/>`);
    add('stubble', 'hair', `<path d="${beard}" fill="${G70}" opacity="0.22"/>`);
    add('mustache', 'hair', `<path d="M254 362 Q276 338 300 352 Q324 338 346 362 Q332 380 300 368 Q268 380 254 362 Z" fill="#FFFFFF"/>`);

    // Ön saç modelleri (+ ayrı parlaklık katmanı)
    add('hair_short', 'hair', `<path d="${SHORT_CAP}" fill="#FFFFFF"/>` + SIDEBURNS);
    add('hair_short_shine', null, SHINE);
    add('hair_sidepart', 'hair', `<path d="${SHORT_CAP}" fill="#FFFFFF"/>` +
      `<path d="M202 232 Q236 172 320 182 Q392 192 420 254 Q380 214 320 218 Q250 222 202 268 Z" fill="#FFFFFF" stroke="${G87}" stroke-width="3"/>` + SIDEBURNS);
    add('hair_sidepart_shine', null, SHINE);
    {
      let base = `<path d="M176 304 Q164 164 300 146 Q436 164 424 304 Q410 236 300 214 Q190 236 176 304 Z" fill="#FFFFFF"/>`, shine = '';
      for (let i = 0; i <= 10; i++) {
        const a = Math.PI * (1.08 + 0.84 * i / 10);
        const x = 300 + 126 * Math.cos(a), y = 262 + 122 * Math.sin(a);
        base += `<circle cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="36" fill="#FFFFFF" stroke="${G87}" stroke-width="2"/>`;
        shine += `<circle cx="${(x - 8).toFixed(1)}" cy="${(y - 8).toFixed(1)}" r="12" fill="#FFFFFF" opacity="0.12"/>`;
      }
      add('hair_curly', 'hair', base);
      add('hair_curly_shine', null, shine);
    }
    add('hair_bald', 'hair',
      `<path d="M176 342 Q166 266 194 230 L212 248 Q194 282 198 342 Z" fill="#FFFFFF"/>` +
      `<path d="M424 342 Q434 266 406 230 L388 248 Q406 282 402 342 Z" fill="#FFFFFF"/>`);
    add('hair_bald_shine', null, `<ellipse cx="262" cy="196" rx="46" ry="18" fill="#FFFFFF" opacity="0.2" transform="rotate(-16 262 196)"/>`);
    add('hair_long', 'hair',
      `<path d="M178 300 Q176 156 300 144 Q424 156 422 300 Q404 220 346 204 Q320 234 300 236 Q280 234 254 204 Q196 220 178 300 Z" fill="#FFFFFF"/>` +
      `<path d="M178 290 Q164 392 188 492 L214 486 Q196 392 204 302 Z" fill="#FFFFFF"/>` +
      `<path d="M422 290 Q436 392 412 492 L386 486 Q404 392 396 302 Z" fill="#FFFFFF"/>`);
    add('hair_long_shine', null, SHINE);
    add('hair_bun', 'hair',
      `<path d="M178 298 Q176 158 300 148 Q424 158 422 298 Q406 220 346 204 Q300 188 254 204 Q194 220 178 298 Z" fill="#FFFFFF"/>` +
      `<path d="M300 152 L300 202" stroke="${G70}" stroke-width="4" opacity="0.5"/>`);
    add('hair_bun_shine', null, SHINE);
    add('hair_cap', 'hair', SIDEBURNS);
    add('cap', 'cap',
      `<path d="M170 266 Q166 158 300 142 Q434 158 430 266 Q300 238 170 266 Z" fill="#FFFFFF"/>` +
      `<path d="M176 262 Q300 228 436 262 Q452 280 430 292 Q300 262 182 286 Q164 278 176 262 Z" fill="${G70}"/>` +
      `<circle cx="300" cy="148" r="8" fill="${G70}"/>`);
    add('cap_shine', null, `<path d="M200 200 Q300 160 400 200" stroke="#FFFFFF" stroke-width="5" fill="none" opacity="0.3"/>`);

    // Gözlük
    add('glasses', null,
      `<g fill="rgba(190,220,255,0.16)" stroke="#1C1C1C" stroke-width="6">` +
      `<rect x="222" y="274" width="64" height="54" rx="20"/><rect x="314" y="274" width="64" height="54" rx="20"/></g>` +
      `<path d="M286 296 Q300 288 314 296" stroke="#1C1C1C" stroke-width="6" fill="none"/>` +
      `<path d="M222 294 L186 286 M378 294 L414 286" stroke="#1C1C1C" stroke-width="6"/>` +
      `<path d="M232 282 L246 282" stroke="#FFFFFF" stroke-width="4" opacity="0.6" stroke-linecap="round"/>`);
    return P;
  }

  function customerPart(name) {
    const p = customerParts().find(x => x.name === name);
    if (!p) throw new Error('Bilinmeyen müşteri parçası: ' + name);
    return p.svg;
  }

  // ------------------------------------------------------------------
  //  Saat (önden), 400 x 560. m: katalogdaki model (catalog.json)
  // ------------------------------------------------------------------
  function watch(m) {
    const st = m.style, nm = m.name || '';
    const caseC = st.caseColor, dial = st.dialColor, strap = st.strapColor;
    const f = {
      chrono: /Krono/.test(nm),
      diver: /Okyanus|Dalgıç/.test(nm),
      gmt: /GMT/.test(nm),
      bigdate: /Büyük Tarih/.test(nm),
      moon: /Ay Fazı/.test(nm),
      tourbillon: /Tourbillon/.test(nm),
      diamonds: /Elmaslı/.test(nm),
      pilot: /Pilot/.test(nm),
      date: /Otomatik|Titanyum|Klasik|Miras|Kraliyet|Platin|Çelik/.test(nm),
      bracelet: strap.toLowerCase() === caseC.toLowerCase() && m.id !== 't0_hasir' && m.id !== 't0_silikon',
      mesh: m.id === 't0_hasir',
      rubber: ['#222222', '#2E86DE'].includes(strap.toUpperCase()) || m.id === 't0_silikon',
      luxury: m.tier >= 4,
      gold: lum(caseC) > 0.45 && rgb(caseC)[0] > rgb(caseC)[2] + 40,
    };
    const idx = f.luxury || (f.gold && lum(dial) > 0.5) ? '#C9A13B' : lum(dial) < 0.5 ? '#F1F1EC' : '#262626';
    const handFill = lum(dial) < 0.5 ? '#F4F4EE' : '#1E1E1E';
    const defs = `
      <linearGradient id="metal" x1="0" y1="0" x2="1" y2="1">
        <stop offset="0" stop-color="${shade(caseC, 0.5)}"/><stop offset="0.45" stop-color="${caseC}"/><stop offset="1" stop-color="${shade(caseC, -0.4)}"/></linearGradient>
      <linearGradient id="metalH" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stop-color="${shade(caseC, -0.35)}"/><stop offset="0.5" stop-color="${shade(caseC, 0.35)}"/><stop offset="1" stop-color="${shade(caseC, -0.35)}"/></linearGradient>
      <radialGradient id="dialG" cx="0.42" cy="0.36" r="0.75">
        <stop offset="0" stop-color="${shade(dial, 0.2)}"/><stop offset="1" stop-color="${shade(dial, -0.25)}"/></radialGradient>
      <linearGradient id="strapG" x1="0" x2="1">
        <stop offset="0" stop-color="${shade(strap, -0.3)}"/><stop offset="0.5" stop-color="${shade(strap, 0.1)}"/><stop offset="1" stop-color="${shade(strap, -0.3)}"/></linearGradient>
      <pattern id="mesh" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
        <rect width="9" height="9" fill="${shade(strap, 0.1)}"/><path d="M0 0 L0 9" stroke="${shade(strap, -0.35)}" stroke-width="3"/></pattern>`;
    if (st.digital) return svg(400, 560, digitalWatch(m), defs);

    let b = '';
    b += strapPart(f, strap, 0, 176, true);
    b += strapPart(f, strap, 384, 560, false);

    // Kulplar, kurma kolu ve kronograf düğmeleri
    for (const [x, y] of [[134, 116], [242, 116], [134, 386], [242, 386]])
      b += `<rect x="${x}" y="${y}" width="24" height="58" rx="9" fill="url(#metal)"/>`;
    if (f.chrono)
      for (const a of [-40, 40]) b += `<rect x="334" y="268" width="30" height="24" rx="5" fill="url(#metalH)" transform="rotate(${a} 200 280)"/>`;
    b += `<rect x="334" y="264" width="30" height="32" rx="6" fill="url(#metalH)"/>`;
    for (let i = 0; i < 4; i++) b += `<path d="M${341 + i * 6} 266 L${341 + i * 6} 294" stroke="${shade(caseC, -0.45)}" stroke-width="2" opacity="0.6"/>`;

    // Kasa ve çerçeve
    b += `<circle cx="200" cy="280" r="142" fill="url(#metal)"/>`;
    b += `<circle cx="200" cy="280" r="140" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
    if (f.diver) {
      b += `<circle cx="200" cy="280" r="130" fill="${shade(dial, -0.45)}"/>`;
      for (let i = 0; i < 60; i++) {
        const big = i % 5 === 0;
        b += `<rect x="198.5" y="${152 + (big ? 0 : 3)}" width="${big ? 4 : 2}" height="${big ? 16 : 9}" fill="#EDEDED" transform="rotate(${i * 6} 200 280)" opacity="${big ? 0.95 : 0.6}"/>`;
      }
      b += `<path d="M190 151 L210 151 L200 166 Z" fill="#F7E9A8"/>`;
    } else if (f.diamonds) {
      b += `<circle cx="200" cy="280" r="130" fill="${shade(caseC, -0.08)}"/>`;
      for (let i = 0; i < 32; i++) {
        const a = i * Math.PI * 2 / 32, x = 200 + 122 * Math.cos(a), y = 280 + 122 * Math.sin(a);
        b += `<circle cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="7.5" fill="#F8FBFF" stroke="#B9D3E8" stroke-width="2"/>`;
      }
      b += `<path d="M118 196 l6 -14 l6 14 l14 6 l-14 6 l-6 14 l-6 -14 l-14 -6 Z" fill="#FFFFFF" opacity="0.9"/>`;
    } else {
      b += `<circle cx="200" cy="280" r="128" fill="${shade(caseC, -0.12)}"/>`;
      b += `<circle cx="200" cy="280" r="121" fill="${shade(caseC, 0.25)}"/>`;
    }

    // Kadran
    const dr = f.diver || f.diamonds ? 108 : 114;
    b += `<circle cx="200" cy="280" r="${dr}" fill="url(#dialG)"/>`;
    b += `<circle cx="200" cy="280" r="${dr}" fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`;
    for (let i = 0; i < 60; i++) {
      if (i % 5 === 0) continue;
      b += `<rect x="199.2" y="${280 - dr + 4}" width="1.6" height="6" fill="${idx}" opacity="0.55" transform="rotate(${i * 6} 200 280)"/>`;
    }
    for (let h = 0; h < 12; h++) {
      const quarter = h % 3 === 0;
      if (f.pilot && quarter) {
        const a = h * Math.PI / 6, r = dr - 26;
        const x = 200 + r * Math.sin(a), y = 280 - r * Math.cos(a) + 10;
        b += `<text x="${x.toFixed(1)}" y="${y.toFixed(1)}" ${FONT} font-size="30" font-weight="bold" fill="${idx}" text-anchor="middle">${h === 0 ? 12 : h}</text>`;
        continue;
      }
      if (f.date && h === 3 && !f.chrono) continue; // tarih penceresi
      const w = quarter ? 10 : 6, len = quarter ? 22 : 16;
      b += `<rect x="${200 - w / 2}" y="${280 - dr + 10}" width="${w}" height="${len}" rx="2" fill="${idx}" transform="rotate(${h * 30} 200 280)"/>`;
    }
    if (f.pilot) b += `<path d="M186 ${280 - dr + 8} L214 ${280 - dr + 8} L200 ${280 - dr + 32} Z" fill="${idx}"/>`;

    // Marka ve alt yazı
    if (m.brand) b += `<text x="200" y="${f.bigdate ? 352 : 222}" ${FONT} font-size="19" font-weight="bold" letter-spacing="2.5" fill="${idx}" text-anchor="middle">${m.brand.toLocaleUpperCase('tr-TR')}</text>`;
    if (m.tier >= 2 && !f.bigdate) b += `<text x="200" y="240" ${FONT} font-size="10" letter-spacing="2" fill="${idx}" opacity="0.7" text-anchor="middle">${f.diver ? '200 M' : f.chrono ? 'KRONOGRAF' : 'OTOMATİK'}</text>`;

    // Komplikasyonlar
    const sub = lum(dial) < 0.5 ? shade(dial, 0.16) : shade(dial, -0.1);
    if (f.chrono) {
      for (const [x, y] of [[154, 284], [246, 284], [200, 334]]) {
        b += `<circle cx="${x}" cy="${y}" r="25" fill="${sub}" stroke="${idx}" stroke-width="2" opacity="0.95"/>`;
        for (let i = 0; i < 12; i++) b += `<rect x="${x - 0.8}" y="${y - 24}" width="1.6" height="5" fill="${idx}" transform="rotate(${i * 30} ${x} ${y})"/>`;
        b += `<rect x="${x - 1.5}" y="${y - 19}" width="3" height="21" fill="${idx}" transform="rotate(${(x * 7 + y) % 360} ${x} ${y})"/>`;
      }
    }
    if (f.date && !f.chrono) b += `<rect x="252" y="268" width="30" height="24" rx="3" fill="#FAFAF6" stroke="${shade(caseC, -0.3)}" stroke-width="2"/><text x="267" y="286" ${FONT} font-size="16" font-weight="bold" fill="#222" text-anchor="middle">17</text>`;
    if (f.bigdate)
      for (const [x, d] of [[180, '2'], [204, '4']])
        b += `<rect x="${x - 2}" y="204" width="22" height="30" rx="3" fill="#FAFAF6" stroke="${idx}" stroke-width="2"/><text x="${x + 9}" y="227" ${FONT} font-size="22" font-weight="bold" fill="#222" text-anchor="middle">${d}</text>`;
    if (f.moon)
      b += `<path d="M168 340 A32 32 0 0 1 232 340 Z" fill="#14244A" stroke="${idx}" stroke-width="2"/>` +
           `<circle cx="190" cy="326" r="11" fill="#F3E2A0"/><circle cx="214" cy="322" r="1.8" fill="#FFF"/><circle cx="222" cy="333" r="1.4" fill="#FFF"/><circle cx="178" cy="334" r="1.2" fill="#FFF"/>`;
    if (f.tourbillon)
      b += `<circle cx="200" cy="336" r="32" fill="#151515" stroke="${idx}" stroke-width="3"/>` +
           `<circle cx="200" cy="336" r="22" fill="none" stroke="#D9B44A" stroke-width="3"/>` +
           `<path d="M200 314 L200 358 M181 325 L219 347 M181 347 L219 325" stroke="#D9B44A" stroke-width="2.5"/>` +
           `<circle cx="200" cy="336" r="9" fill="none" stroke="#E8D9A8" stroke-width="2"/><circle cx="200" cy="336" r="3" fill="#C2283A"/>`;

    // Akrep, yelkovan, saniye (vitrin saatlerinin klasik 10:10 duruşu)
    const handStroke = lum(dial) < 0.5 ? shade(dial, -0.5) : '#000000';
    const hand = (a, pts) => `<polygon points="${pts}" fill="${handFill}" stroke="${handStroke}" stroke-width="2" transform="translate(200 280) rotate(${a})"/>`;
    b += hand(305, '-7,12 -6,-50 0,-62 6,-50 7,12');
    b += hand(60, '-5,14 -4,-86 0,-98 4,-86 5,14');
    if (f.gmt) b += `<g transform="translate(200 280) rotate(128)"><rect x="-1.5" y="-84" width="3" height="84" fill="#C8372D"/><path d="M-9 -80 L9 -80 L0 -98 Z" fill="#C8372D"/></g>`;
    b += `<g transform="translate(200 280) rotate(212)"><rect x="-1.2" y="-102" width="2.4" height="124" fill="#C8372D"/><circle cx="0" cy="16" r="5" fill="#C8372D"/></g>`;
    b += `<circle cx="200" cy="280" r="8" fill="url(#metal)"/><circle cx="200" cy="280" r="3" fill="#333"/>`;

    // Cam parlaması
    b += `<path d="M112 230 A${dr} ${dr} 0 0 1 238 172" stroke="#FFFFFF" stroke-width="16" fill="none" opacity="0.12" stroke-linecap="round"/>`;
    b += `<path d="M120 262 A${dr - 14} ${dr - 14} 0 0 1 150 206" stroke="#FFFFFF" stroke-width="6" fill="none" opacity="0.18" stroke-linecap="round"/>`;
    return svg(400, 560, b, defs);
  }

  function strapPart(f, strap, y0, y1, top) {
    const x0 = 150, x1 = 250, w = x1 - x0;
    let b = '';
    if (f.bracelet) {
      for (let y = top ? y1 - 30 : y0; top ? y > y0 - 30 : y < y1; y += top ? -30 : 30) {
        b += `<rect x="${x0 + 30}" y="${y + 2}" width="${w - 60}" height="26" rx="6" fill="url(#metalH)"/>`;
        b += `<rect x="${x0 - 2}" y="${y + 2}" width="30" height="26" rx="6" fill="url(#metal)"/>`;
        b += `<rect x="${x1 - 28}" y="${y + 2}" width="30" height="26" rx="6" fill="url(#metal)"/>`;
      }
      return b;
    }
    const taper = top ? `M${x0 - 4} ${y0} L${x1 + 4} ${y0} L${x1} ${y1} L${x0} ${y1} Z` : `M${x0} ${y0} L${x1} ${y0} L${x1 + 4} ${y1} L${x0 - 4} ${y1} Z`;
    b += `<path d="${taper}" fill="${f.mesh ? 'url(#mesh)' : 'url(#strapG)'}"/>`;
    if (!f.mesh && !f.rubber)
      b += `<path d="M${x0 + 9} ${y0} L${x0 + 9} ${y1} M${x1 - 9} ${y0} L${x1 - 9} ${y1}" stroke="${shade(strap, 0.35)}" stroke-width="2.5" stroke-dasharray="9 7" opacity="0.8"/>`;
    if (!top && !f.mesh)
      for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${y0 + 60 + i * 30}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
    if (f.rubber) b += `<path d="M${x0 + 20} ${y0} L${x0 + 20} ${y1} M${x1 - 20} ${y0} L${x1 - 20} ${y1}" stroke="${shade(strap, 0.15)}" stroke-width="3" opacity="0.5"/>`;
    return b;
  }

  function digitalWatch(m) {
    const caseC = m.style.caseColor, strap = m.style.strapColor;
    let b = '';
    b += `<path d="M146 0 L254 0 L250 170 L150 170 Z" fill="url(#strapG)"/><path d="M150 390 L250 390 L254 560 L146 560 Z" fill="url(#strapG)"/>`;
    for (let i = 0; i < 4; i++) b += `<ellipse cx="200" cy="${450 + i * 28}" rx="6" ry="7" fill="${shade(strap, -0.55)}"/>`;
    b += `<path d="M168 0 L168 170 M232 0 L232 170 M168 390 L168 560 M232 390 L232 560" stroke="${shade(strap, 0.2)}" stroke-width="3" opacity="0.4"/>`;
    for (const [x, y] of [[80, 196], [80, 330], [306, 196], [306, 330]]) b += `<rect x="${x}" y="${y}" width="14" height="34" rx="5" fill="url(#metalH)"/>`;
    b += `<rect x="88" y="140" width="224" height="280" rx="54" fill="url(#metal)"/>`;
    b += `<rect x="88" y="140" width="224" height="280" rx="54" fill="none" stroke="${shade(caseC, 0.5)}" stroke-width="3" opacity="0.5"/>`;
    b += `<rect x="110" y="176" width="180" height="208" rx="30" fill="#151515"/>`;
    b += `<rect x="126" y="214" width="148" height="128" rx="14" fill="${m.style.dialColor}"/>`;
    b += `<rect x="126" y="214" width="148" height="44" rx="14" fill="#FFFFFF" opacity="0.08"/>`;
    b += `<text x="200" y="314" font-family="DejaVu Sans Mono, monospace" font-size="52" font-weight="bold" fill="#1E2A1E" opacity="0.08" text-anchor="middle">88:88</text>`;
    b += `<text x="200" y="314" font-family="DejaVu Sans Mono, monospace" font-size="52" font-weight="bold" fill="#1E2A1E" text-anchor="middle">10:10</text>`;
    b += `<text x="200" y="244" ${FONT} font-size="17" font-weight="bold" fill="#1E2A1E" text-anchor="middle" opacity="0.85">PZT 17</text>`;
    b += m.brand
      ? `<text x="200" y="372" ${FONT} font-size="15" font-weight="bold" letter-spacing="2" fill="#BDBDBD" text-anchor="middle">${m.brand.toLocaleUpperCase('tr-TR')}</text>`
      : `<text x="200" y="372" ${FONT} font-size="13" letter-spacing="2" fill="#8A8A8A" text-anchor="middle">DIGITAL</text>`;
    return b;
  }

  // ------------------------------------------------------------------
  //  Dükkân: arka duvar (alta hizalı; üstte fazladan duvar payı var), tezgâh, yastık, tabela, not kâğıdı
  // ------------------------------------------------------------------
  const WOOD = { wall: '#24443E', stripe: '#2C5249', wood: '#6B4226', woodLight: '#8C5A33', woodDark: '#4A2C18', brass: '#C9A24A' };

  /** H: resmin yüksekliği. Asıl sahne alttaki 1240 piksellik kısımdır; telefon uzadıkça üstteki duvar görünür. */
  function shopBackground(H) {
    H = H || 1240;
    const t = WOOD, dy = H - 1240;
    const defs = `
      <pattern id="paper" width="80" height="80" patternUnits="userSpaceOnUse">
        <rect width="80" height="80" fill="${t.wall}"/><rect x="0" y="0" width="34" height="80" fill="${t.stripe}" opacity="0.5"/>
        <path d="M57 26 q6 10 0 20 q-6 -10 0 -20 Z" fill="${t.stripe}" opacity="0.9"/></pattern>
      <radialGradient id="glow" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stop-color="#FFE7A8" stop-opacity="0.42"/><stop offset="1" stop-color="#FFE7A8" stop-opacity="0"/></radialGradient>
      <linearGradient id="brass" x1="0" x2="1"><stop offset="0" stop-color="${shade(t.brass, -0.3)}"/><stop offset="0.5" stop-color="${shade(t.brass, 0.3)}"/><stop offset="1" stop-color="${shade(t.brass, -0.3)}"/></linearGradient>
      <linearGradient id="woodV" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${t.woodLight}"/><stop offset="1" stop-color="${t.wood}"/></linearGradient>
      <radialGradient id="vignette" gradientUnits="userSpaceOnUse" cx="540" cy="${dy + 560}" r="${Math.max(900, H * 0.62)}">
        <stop offset="0.55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.55"/></radialGradient>`;
    let b = `<rect width="1080" height="${H}" fill="url(#paper)"/>`;
    b += `<rect x="0" y="0" width="1080" height="38" fill="${t.woodDark}"/><rect x="0" y="38" width="1080" height="8" fill="${t.woodLight}"/>`;
    b += `<g transform="translate(0 ${dy})">`;
    b += wallClock(178, 300, 96, t, 140, 225);
    b += pendulumClock(930, 150, t);
    b += shelf(36, 600, 330, t);
    b += `<rect x="66" y="534" width="78" height="66" rx="6" fill="#8E2B36"/><rect x="66" y="534" width="78" height="14" rx="5" fill="#A83A46"/>` +
         `<rect x="156" y="548" width="92" height="52" rx="6" fill="#1F4E8C"/><rect x="156" y="548" width="92" height="12" rx="5" fill="#2D63A8"/>` +
         `<path d="M262 600 L262 532 Q290 500 318 532 L318 600 Z" fill="${t.woodLight}"/><circle cx="290" cy="550" r="17" fill="#F3EAD2"/>` +
         `<path d="M290 550 L290 539 M290 550 L298 554" stroke="#333" stroke-width="3" stroke-linecap="round"/>`;
    b += shelf(744, 700, 300, t);
    b += `<path d="M786 700 L792 650 L846 650 L852 700 Z" fill="#B8643A"/><rect x="784" y="646" width="70" height="12" rx="4" fill="#C9744A"/>` +
         `<ellipse cx="804" cy="616" rx="16" ry="34" fill="#3E8E57" transform="rotate(-24 804 616)"/>` +
         `<ellipse cx="836" cy="612" rx="16" ry="36" fill="#4FA368" transform="rotate(20 836 612)"/>` +
         `<ellipse cx="820" cy="602" rx="14" ry="40" fill="#46995F"/>` +
         `<ellipse cx="946" cy="696" rx="58" ry="8" fill="#000" opacity="0.25"/>` +
         `<path d="M898 696 L898 628 Q898 590 946 586 Q994 590 994 628 L994 696 Z" fill="#CFE6F0" opacity="0.28"/>` +
         `<path d="M912 690 L912 632" stroke="#FFF" stroke-width="5" opacity="0.4" stroke-linecap="round"/>` +
         `<circle cx="946" cy="652" r="22" fill="${t.brass}"/><circle cx="946" cy="652" r="16" fill="#1A1A1A"/>` +
         `<rect x="886" y="692" width="120" height="10" rx="3" fill="${t.woodDark}"/>`;
    for (const x of [300, 780]) b += `<circle cx="${x}" cy="210" r="250" fill="url(#glow)"/>`;
    b += `</g>`;
    for (const x of [300, 780]) {
      b += `<path d="M${x} 46 L${x} ${120 + dy}" stroke="#1E1E1E" stroke-width="4"/>`;
      b += `<path d="M${x - 24} ${120 + dy} L${x + 24} ${120 + dy} L${x + 56} ${168 + dy} L${x - 56} ${168 + dy} Z" fill="url(#brass)"/>`;
      b += `<ellipse cx="${x}" cy="${170 + dy}" rx="40" ry="10" fill="#FFF4C8"/>`;
    }
    b += `<g transform="translate(0 ${dy})">`;
    b += `<rect x="0" y="800" width="1080" height="440" fill="${t.wood}"/>`;
    b += `<rect x="0" y="790" width="1080" height="24" fill="url(#woodV)"/><rect x="0" y="812" width="1080" height="5" fill="${t.woodDark}"/>`;
    for (let i = 0; i < 4; i++) {
      const x = 28 + i * 262;
      b += `<rect x="${x}" y="846" width="236" height="380" rx="6" fill="${shade(t.wood, 0.06)}" stroke="${t.woodDark}" stroke-width="5"/>`;
      b += `<rect x="${x + 18}" y="864" width="200" height="344" rx="4" fill="none" stroke="${shade(t.wood, 0.2)}" stroke-width="3" opacity="0.6"/>`;
    }
    b += `</g>`;
    b += `<rect width="1080" height="${H}" fill="url(#vignette)"/>`;
    return svg(1080, H, b, defs);
  }

  function wallClock(cx, cy, r, t, minuteAngle, hourAngle) {
    let b = `<circle cx="${cx + 6}" cy="${cy + 8}" r="${r}" fill="#000" opacity="0.25"/>`;
    b += `<circle cx="${cx}" cy="${cy}" r="${r}" fill="${t.woodDark}"/><circle cx="${cx}" cy="${cy}" r="${r - 10}" fill="url(#brass)"/>`;
    b += `<circle cx="${cx}" cy="${cy}" r="${r - 18}" fill="#F4ECD6"/>`;
    for (let h = 0; h < 12; h++) {
      const q = h % 3 === 0;
      b += `<rect x="${cx - (q ? 3 : 1.5)}" y="${cy - r + 24}" width="${q ? 6 : 3}" height="${q ? 16 : 10}" fill="#2B2B2B" transform="rotate(${h * 30} ${cx} ${cy})"/>`;
    }
    b += `<rect x="${cx - 4}" y="${cy - 44}" width="8" height="48" rx="3" fill="#2B2B2B" transform="rotate(${hourAngle} ${cx} ${cy})"/>`;
    b += `<rect x="${cx - 3}" y="${cy - 62}" width="6" height="66" rx="3" fill="#2B2B2B" transform="rotate(${minuteAngle} ${cx} ${cy})"/>`;
    b += `<circle cx="${cx}" cy="${cy}" r="7" fill="#B23A2E"/>`;
    return b;
  }

  function pendulumClock(cx, top, t) {
    const body = `M${cx - 64} ${top + 420} L${cx - 64} ${top + 70} Q${cx - 64} ${top} ${cx} ${top} Q${cx + 64} ${top} ${cx + 64} ${top + 70} L${cx + 64} ${top + 420} Z`;
    let b = `<rect x="${cx - 62}" y="${top + 6}" width="132" height="420" rx="18" fill="#000" opacity="0.25"/>`;
    b += `<path d="${body}" fill="${t.woodLight}"/><path d="${body}" fill="none" stroke="${t.woodDark}" stroke-width="6"/>`;
    b += `<circle cx="${cx}" cy="${top + 78}" r="46" fill="url(#brass)"/><circle cx="${cx}" cy="${top + 78}" r="38" fill="#F4ECD6"/>`;
    for (let h = 0; h < 12; h++) b += `<rect x="${cx - 1.5}" y="${top + 44}" width="3" height="8" fill="#2B2B2B" transform="rotate(${h * 30} ${cx} ${top + 78})"/>`;
    b += `<rect x="${cx - 3}" y="${top + 52}" width="6" height="28" rx="2" fill="#2B2B2B" transform="rotate(20 ${cx} ${top + 78})"/>`;
    b += `<rect x="${cx - 2}" y="${top + 46}" width="4" height="34" rx="2" fill="#2B2B2B" transform="rotate(250 ${cx} ${top + 78})"/>`;
    b += `<rect x="${cx - 40}" y="${top + 146}" width="80" height="250" rx="10" fill="#1D1410" opacity="0.85"/>`;
    b += `<path d="M${cx} ${top + 150} L${cx + 14} ${top + 330}" stroke="url(#brass)" stroke-width="5"/>`;
    b += `<circle cx="${cx + 15}" cy="${top + 346}" r="22" fill="url(#brass)"/>`;
    b += `<path d="M${cx - 30} ${top + 160} L${cx - 30} ${top + 380}" stroke="#FFFFFF" stroke-width="5" opacity="0.12"/>`;
    return b;
  }

  function shelf(x, y, w, t) {
    return `<rect x="${x + 6}" y="${y + 8}" width="${w}" height="22" fill="#000" opacity="0.25"/>` +
      `<rect x="${x}" y="${y}" width="${w}" height="20" rx="3" fill="url(#woodV)"/>` +
      `<path d="M${x + 30} ${y + 20} L${x + 30} ${y + 60} L${x + 50} ${y + 20} Z M${x + w - 30} ${y + 20} L${x + w - 30} ${y + 60} L${x + w - 50} ${y + 20} Z" fill="${t.woodDark}"/>`;
  }

  /** Ön tezgâh (müşterinin önü), 1080 x 260 */
  function counter() {
    const t = { wood: '#7A4A28', woodLight: '#A76B3C', woodDark: '#4A2C18', velvet: '#4A1C2A' };
    const defs = `
      <linearGradient id="top" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${shade(t.woodLight, 0.15)}"/><stop offset="1" stop-color="${t.woodLight}"/></linearGradient>
      <linearGradient id="velvet" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${shade(t.velvet, -0.3)}"/><stop offset="1" stop-color="${t.velvet}"/></linearGradient>
      <linearGradient id="glass" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.16"/><stop offset="0.5" stop-color="#FFFFFF" stop-opacity="0.02"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0.1"/></linearGradient>`;
    let b = `<rect x="0" y="0" width="1080" height="54" fill="url(#top)"/>`;
    b += `<rect x="0" y="0" width="1080" height="6" fill="${shade(t.woodLight, 0.35)}"/><rect x="0" y="48" width="1080" height="8" fill="${t.woodDark}"/>`;
    b += `<rect x="0" y="56" width="1080" height="204" fill="${t.wood}"/>`;
    b += `<rect x="36" y="74" width="1008" height="150" rx="8" fill="url(#velvet)"/>`;
    for (const [x, c] of [[150, '#D4AF37'], [330, '#B8BEC6'], [510, '#C9897A'], [700, '#B8BEC6'], [880, '#D4AF37']]) {
      b += `<ellipse cx="${x}" cy="186" rx="62" ry="10" fill="#000" opacity="0.3"/>`;
      b += `<rect x="${x - 54}" y="160" width="108" height="20" rx="8" fill="${shade(c, -0.35)}"/>`;
      b += `<circle cx="${x}" cy="166" r="30" fill="${c}"/><circle cx="${x}" cy="166" r="23" fill="#F5F2EA"/>`;
      b += `<path d="M${x} 166 L${x - 10} 156 M${x} 166 L${x + 12} 158" stroke="#222" stroke-width="3" stroke-linecap="round"/>`;
    }
    b += `<rect x="36" y="74" width="1008" height="150" rx="8" fill="url(#glass)"/>`;
    for (const x of [120, 470, 820]) b += `<path d="M${x} 80 L${x + 60} 80 L${x - 30} 220 L${x - 90} 220 Z" fill="#FFFFFF" opacity="0.07"/>`;
    b += `<rect x="36" y="74" width="1008" height="150" rx="8" fill="none" stroke="${t.woodDark}" stroke-width="6"/>`;
    b += `<rect x="0" y="236" width="1080" height="24" fill="${t.woodDark}"/>`;
    return svg(1080, 260, b, defs);
  }

  /** Saatin üstünde durduğu kadife yastık, 280 x 90 */
  function pillow() {
    const defs = `<radialGradient id="pl" cx="0.5" cy="0.3" r="0.7"><stop offset="0" stop-color="#A63A58"/><stop offset="0.7" stop-color="#5A1A2E"/><stop offset="1" stop-color="#3E1020"/></radialGradient>`;
    return svg(280, 90,
      `<ellipse cx="140" cy="62" rx="134" ry="24" fill="#000" opacity="0.35"/>` +
      `<ellipse cx="140" cy="46" rx="132" ry="38" fill="url(#pl)"/>` +
      `<ellipse cx="128" cy="30" rx="70" ry="10" fill="#FFFFFF" opacity="0.12"/>`, defs);
  }

  /** Kapıya asılan tabela ("KAPALI" / "AÇIK"), 380 x 300 */
  function sign(text, color) {
    const defs = `<linearGradient id="sw" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#A06A3C"/><stop offset="1" stop-color="#6B4226"/></linearGradient>`;
    let b = `<path d="M190 18 L70 120 M190 18 L310 120" stroke="#2A1A10" stroke-width="5"/>`;
    b += `<circle cx="190" cy="18" r="12" fill="#C9A24A" stroke="#7A5A1E" stroke-width="3"/>`;
    b += `<rect x="32" y="114" width="324" height="170" rx="22" fill="#000" opacity="0.3"/>`;
    b += `<rect x="24" y="104" width="332" height="172" rx="22" fill="url(#sw)" stroke="#4A2C18" stroke-width="6"/>`;
    b += `<rect x="44" y="124" width="292" height="132" rx="14" fill="${color}"/>`;
    b += `<rect x="44" y="124" width="292" height="40" rx="14" fill="#FFFFFF" opacity="0.12"/>`;
    b += `<text x="190" y="214" ${FONT} font-size="64" font-weight="bold" letter-spacing="3" fill="#FFF8E6" text-anchor="middle">${text}</text>`;
    b += `<circle cx="70" cy="120" r="7" fill="#C9A24A"/><circle cx="310" cy="120" r="7" fill="#C9A24A"/>`;
    return svg(380, 300, b, '');
  }

  /** İğneyle tutturulmuş not kâğıdı (ipucu için), 480 x 320 */
  function note() {
    let b = `<rect x="22" y="30" width="442" height="276" rx="6" fill="#000" opacity="0.3"/>`;
    b += `<path d="M14 20 L466 14 L470 292 Q300 304 18 298 Z" fill="#F7F0DF"/>`;
    b += `<path d="M14 20 L466 14 L470 60 Q300 66 16 64 Z" fill="#EFE3C4"/>`;
    for (let y = 104; y < 290; y += 46) b += `<path d="M40 ${y} L444 ${y - 3}" stroke="#C9D8E6" stroke-width="2"/>`;
    b += `<circle cx="240" cy="30" r="17" fill="#B23A2E"/><circle cx="234" cy="24" r="6" fill="#FFFFFF" opacity="0.5"/>`;
    return svg(480, 320, b, '');
  }

  // ------------------------------------------------------------------
  //  Vitrin dolabı parçaları (Unity'de raf sayısına göre dizilir)
  // ------------------------------------------------------------------
  function cabCrown() {
    const defs = `<linearGradient id="cwv" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#A06A3C"/><stop offset="1" stop-color="#5E3820"/></linearGradient>
      <linearGradient id="brassP" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F0D27A"/><stop offset="1" stop-color="#A9822F"/></linearGradient>`;
    let b = `<path d="M0 100 L0 34 Q0 8 26 8 L974 8 Q1000 8 1000 34 L1000 100 Z" fill="url(#cwv)"/>`;
    b += `<rect x="0" y="82" width="1000" height="10" fill="#3E2314" opacity="0.6"/>`;
    b += `<rect x="340" y="20" width="320" height="58" rx="12" fill="url(#brassP)" stroke="#7A5A1E" stroke-width="3"/>`;
    return svg(1000, 100, b, defs);
  }
  function cabFrame() {
    const defs = `<linearGradient id="cw" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#4E2D1A"/><stop offset="0.5" stop-color="#835030"/><stop offset="1" stop-color="#4E2D1A"/></linearGradient>`;
    return svg(1000, 16, `<rect width="1000" height="16" fill="url(#cw)"/>`, defs);
  }
  function cabVelvet() {
    const defs = `<radialGradient id="velv" cx="0.5" cy="0.3" r="0.95"><stop offset="0" stop-color="#5C2338"/><stop offset="1" stop-color="#240A14"/></radialGradient>`;
    return svg(940, 600, `<rect width="940" height="600" fill="url(#velv)"/>`, defs);
  }
  function cabSpot() {
    const defs = `<radialGradient id="spot" cx="0.5" cy="0" r="0.9"><stop offset="0" stop-color="#FFE6A8" stop-opacity="0.38"/><stop offset="1" stop-color="#FFE6A8" stop-opacity="0"/></radialGradient>`;
    return svg(240, 280, `<rect width="240" height="280" fill="url(#spot)"/>`, defs);
  }
  function cabShelf() {
    return svg(940, 28,
      `<rect x="0" y="0" width="940" height="14" fill="#BFE0EA" opacity="0.3"/>` +
      `<rect x="0" y="0" width="940" height="3" fill="#FFFFFF" opacity="0.75"/>` +
      `<rect x="0" y="14" width="940" height="10" fill="#000" opacity="0.35"/>`, '');
  }
  function cabBase() {
    return svg(1000, 50,
      `<path d="M0 0 L1000 0 L1000 36 Q1000 50 986 50 L14 50 Q0 50 0 36 Z" fill="#45281A"/>` +
      `<rect x="0" y="0" width="1000" height="6" fill="#A06A3C" opacity="0.7"/>`, '');
  }
  function cabGlass() {
    let b = '';
    const W = 940, H = 900;
    for (const [a, z, o] of [[0.06, 0.16, 0.08], [0.22, 0.27, 0.05], [0.55, 0.66, 0.07], [0.74, 0.78, 0.04]]) {
      const x0 = W * a, x1 = W * z, d = H * 0.35;
      b += `<path d="M${x0 + d} 0 L${x1 + d} 0 L${x1 - d * 0.2} ${H} L${x0 - d * 0.2} ${H} Z" fill="#FFFFFF" opacity="${o}"/>`;
    }
    b += `<rect x="4" y="4" width="${W - 8}" height="${H - 8}" rx="8" fill="none" stroke="#2E1A10" stroke-width="8"/>`;
    b += `<rect x="10" y="10" width="${W - 20}" height="${H - 20}" rx="6" fill="none" stroke="#FFFFFF" stroke-width="2" opacity="0.18"/>`;
    return svg(W, H, b, '');
  }

  // ------------------------------------------------------------------
  //  İstanbul haritası (stilize), 1080 x 1160 ve raptiyeler
  // ------------------------------------------------------------------
  function istanbulMap() {
    const land = '#D9CBA3', landDk = '#A88F5E', park = '#A7B77C', sea = '#2E6E8E';
    const defs = `
      <linearGradient id="sea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${shade(sea, 0.1)}"/><stop offset="1" stop-color="${shade(sea, -0.2)}"/></linearGradient>
      <pattern id="dots" width="26" height="26" patternUnits="userSpaceOnUse"><circle cx="4" cy="4" r="2" fill="${landDk}" opacity="0.18"/></pattern>`;
    let b = `<rect width="1080" height="1160" fill="url(#sea)"/>`;
    for (let i = 0; i < 24; i++) {
      const x = (i * 197) % 1040 + 20, y = 820 + ((i * 89) % 320);
      if ((x < 520 && y < 930) || (x > 640 && y < 1020)) continue;
      b += `<path d="M${x} ${y} q12 -10 24 0 q12 10 24 0" stroke="#FFFFFF" stroke-width="3" fill="none" opacity="0.18"/>`;
    }
    const europe = 'M0 0 L520 0 Q500 70 512 130 Q534 200 516 270 Q492 340 512 420 Q532 500 500 570 Q486 640 514 700 L524 790 Q500 840 452 866 Q380 888 270 898 Q160 906 0 918 Z';
    const asia = 'M606 0 L1080 0 L1080 978 Q1010 982 950 990 Q880 1000 820 1030 Q790 1048 760 1052 Q742 1040 736 1020 Q712 994 690 1000 Q664 1010 646 990 Q628 962 640 930 Q650 900 634 860 Q612 820 604 790 Q594 740 600 700 Q614 640 596 580 Q580 500 606 420 Q626 340 600 270 Q584 190 610 120 Q622 60 606 0 Z';
    for (const d of [europe, asia]) {
      b += `<path d="${d}" fill="${landDk}" transform="translate(0 8)" opacity="0.6"/>`;
      b += `<path d="${d}" fill="${land}" stroke="${landDk}" stroke-width="5"/><path d="${d}" fill="url(#dots)"/>`;
    }
    b += `<path d="M522 716 L522 764 Q448 752 378 736 Q300 716 226 676 Q214 668 222 656 Q300 690 382 708 Q452 722 522 716 Z" fill="url(#sea)" stroke="${landDk}" stroke-width="4"/>`;
    for (const [x, y, rx, ry] of [[150, 300, 90, 50], [330, 470, 60, 34], [860, 300, 110, 60], [880, 640, 80, 46], [380, 800, 50, 24], [960, 860, 70, 34]])
      b += `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${park}" opacity="0.75"/>`;
    for (const d of ['M0 560 Q200 520 380 600 Q450 630 500 620', 'M80 780 Q240 760 400 800', 'M640 520 Q800 560 1080 520', 'M700 860 Q860 900 1080 860', 'M760 980 Q900 940 1080 940', 'M260 0 Q300 300 420 560'])
      b += `<path d="${d}" stroke="#FFFFFF" stroke-width="7" fill="none" opacity="0.45" stroke-linecap="round"/>`;
    for (const y of [300, 520]) {
      b += `<path d="M488 ${y} L628 ${y - 6}" stroke="#E9E4D6" stroke-width="10" stroke-linecap="round"/>`;
      b += `<path d="M514 ${y - 26} L514 ${y + 6} M602 ${y - 32} L602 ${y}" stroke="#B23A2E" stroke-width="6"/>`;
      b += `<path d="M488 ${y - 2} Q514 ${y - 40} 558 ${y - 6} Q602 ${y - 44} 628 ${y - 8}" stroke="#B23A2E" stroke-width="3" fill="none"/>`;
    }
    b += `<g transform="translate(90 1070)"><circle r="56" fill="#F4ECD6" stroke="${landDk}" stroke-width="4"/><path d="M0 -44 L12 0 L0 44 L-12 0 Z" fill="#B23A2E"/><path d="M0 0 L12 0 L0 44 L-12 0 Z" fill="#4A4A4A"/>` +
         `<text x="0" y="-48" ${FONT} font-size="20" font-weight="bold" fill="#4A4A4A" text-anchor="middle" dy="-8">K</text></g>`;
    return svg(1080, 1160, b, defs);
  }

  /** kind: owned | active | locked | open — 140 x 176 */
  function pin(kind) {
    const color = { owned: '#3FA563', active: '#E8B830', locked: '#7D8594', open: '#4A90E2' }[kind];
    const shape = 'M70 166 Q34 120 18 92 A58 58 0 1 1 122 92 Q106 120 70 166 Z';
    let b = `<ellipse cx="70" cy="168" rx="26" ry="7" fill="#000" opacity="0.35"/>`;
    b += `<path d="${shape}" fill="${shade(color, -0.3)}" transform="translate(0 4)"/>`;
    b += `<path d="${shape}" fill="${color}" stroke="${shade(color, -0.35)}" stroke-width="4"/>`;
    b += `<circle cx="70" cy="66" r="44" fill="${shade(color, -0.25)}"/>`;
    b += `<g transform="translate(36 32) scale(0.53)">${iconBody(kind === 'locked' ? 'lock' : 'shop', '#FFFFFF')}</g>`;
    b += `<path d="M38 44 Q50 22 76 20" stroke="#FFFFFF" stroke-width="6" fill="none" opacity="0.35" stroke-linecap="round"/>`;
    return svg(140, 176, b, '');
  }

  // ------------------------------------------------------------------
  //  İkonlar, 128 x 128. Tek renkliler beyaz üretilir ve Unity'de boyanır.
  // ------------------------------------------------------------------
  const DARK = '#1A1F2C';
  function iconBody(name, color) {
    const c = color || '#FFFFFF';
    switch (name) {
      case 'coin':
        return `<circle cx="64" cy="66" r="52" fill="#B8892A"/><circle cx="64" cy="60" r="52" fill="#E8B830"/><circle cx="64" cy="60" r="40" fill="none" stroke="#C99A1E" stroke-width="6"/>` +
          `<path d="M54 32 L54 84 Q54 90 60 89 Q82 86 88 66" stroke="#B07F14" stroke-width="8" stroke-linecap="round" stroke-linejoin="round" fill="none"/>` +
          `<path d="M40 58 L74 46 M40 72 L74 60" stroke="#B07F14" stroke-width="7" stroke-linecap="round"/>` +
          `<path d="M38 38 Q50 24 70 22" stroke="#FFF3C2" stroke-width="6" fill="none" stroke-linecap="round" opacity="0.8"/>`;
      case 'star':
        return `<path d="M64 10 L79 44 L116 47 L88 71 L97 108 L64 89 L31 108 L40 71 L12 47 L49 44 Z" fill="#F2C744" stroke="#C99A1E" stroke-width="5" stroke-linejoin="round"/>` +
          `<path d="M50 46 L60 30" stroke="#FFF6CF" stroke-width="5" stroke-linecap="round" opacity="0.8"/>`;
      case 'calendar':
        return `<rect x="14" y="22" width="100" height="94" rx="16" fill="#F4F1EA"/><path d="M14 38 Q14 22 30 22 L98 22 Q114 22 114 38 L114 50 L14 50 Z" fill="#D9534F"/>` +
          `<rect x="34" y="10" width="10" height="26" rx="5" fill="#555"/><rect x="84" y="10" width="10" height="26" rx="5" fill="#555"/>` +
          [0, 1, 2].map(r => [0, 1, 2, 3].map(k => `<rect x="${28 + k * 20}" y="${62 + r * 16}" width="12" height="9" rx="2" fill="#9AA0AA"/>`).join('')).join('');
      case 'menu':
        return `<rect x="24" y="32" width="80" height="12" rx="6" fill="${c}"/><rect x="24" y="58" width="80" height="12" rx="6" fill="${c}"/><rect x="24" y="84" width="80" height="12" rx="6" fill="${c}"/>`;
      case 'shop':
        return `<rect x="22" y="56" width="84" height="58" rx="6" fill="${c}" opacity="0.95"/><rect x="54" y="78" width="22" height="36" rx="3" fill="${DARK}" opacity="0.8"/>` +
          `<path d="M14 56 L24 22 L104 22 L114 56 Z" fill="${c}"/>` + [0, 1, 2, 3, 4].map(i => `<path d="M${14 + i * 20} 56 q10 14 20 0" fill="${c}"/>`).join('') +
          `<path d="M34 22 L30 56 M54 22 L54 56 M74 22 L78 56 M94 22 L102 56" stroke="${DARK}" stroke-width="4" opacity="0.35"/>`;
      case 'cabinet':
        return `<rect x="20" y="14" width="88" height="102" rx="8" fill="none" stroke="${c}" stroke-width="9"/><path d="M24 62 L104 62" stroke="${c}" stroke-width="7"/>` +
          `<circle cx="48" cy="42" r="11" fill="${c}"/><circle cx="82" cy="42" r="11" fill="${c}"/><circle cx="64" cy="90" r="12" fill="${c}"/><path d="M84 86 L96 74" stroke="${c}" stroke-width="5" opacity="0.6"/>`;
      case 'truck':
        return `<rect x="8" y="34" width="70" height="52" rx="6" fill="${c}"/><path d="M78 50 L102 50 L118 68 L118 86 L78 86 Z" fill="${c}"/><path d="M84 56 L99 56 L109 68 L84 68 Z" fill="${DARK}" opacity="0.7"/>` +
          `<circle cx="34" cy="92" r="14" fill="${DARK}" stroke="${c}" stroke-width="6"/><circle cx="96" cy="92" r="14" fill="${DARK}" stroke="${c}" stroke-width="6"/>`;
      case 'hammer':
        return `<rect x="56" y="48" width="16" height="72" rx="7" fill="${c}" transform="rotate(-38 64 64)"/><path d="M30 22 L76 22 Q92 22 92 36 L92 46 L30 46 Q18 46 18 34 Q18 22 30 22 Z" fill="${c}" transform="rotate(-38 64 64)"/>`;
      case 'map':
        return `<path d="M64 118 Q24 70 24 46 Q24 12 64 12 Q104 12 104 46 Q104 70 64 118 Z" fill="${c}"/><circle cx="64" cy="46" r="16" fill="${DARK}" opacity="0.8"/>`;
      case 'check':
        return `<path d="M24 66 L52 94 L104 36" stroke="${c}" stroke-width="18" fill="none" stroke-linecap="round" stroke-linejoin="round"/>`;
      case 'x':
        return `<path d="M32 32 L96 96 M96 32 L32 96" stroke="${c}" stroke-width="18" stroke-linecap="round"/>`;
      case 'chat':
        return `<path d="M18 30 Q18 16 32 16 L96 16 Q110 16 110 30 L110 74 Q110 88 96 88 L56 88 L32 110 L36 88 L32 88 Q18 88 18 74 Z" fill="${c}"/>` +
          `<circle cx="44" cy="52" r="8" fill="${DARK}"/><circle cx="64" cy="52" r="8" fill="${DARK}"/><circle cx="84" cy="52" r="8" fill="${DARK}"/>`;
      case 'lock':
        return `<path d="M38 56 L38 40 Q38 14 64 14 Q90 14 90 40 L90 56" stroke="${c}" stroke-width="12" fill="none"/><rect x="24" y="54" width="80" height="62" rx="12" fill="${c}"/><circle cx="64" cy="80" r="9" fill="${DARK}"/><rect x="60" y="84" width="8" height="18" rx="3" fill="${DARK}"/>`;
      case 'people':
        return `<circle cx="46" cy="44" r="18" fill="${c}"/><path d="M14 108 Q14 70 46 70 Q78 70 78 108 Z" fill="${c}"/><circle cx="88" cy="38" r="15" fill="${c}" opacity="0.7"/><path d="M70 66 Q80 60 92 62 Q118 66 116 100 L84 100" fill="${c}" opacity="0.7"/>`;
      case 'search':
        return `<circle cx="54" cy="54" r="32" fill="none" stroke="${c}" stroke-width="12"/><path d="M78 78 L110 110" stroke="${c}" stroke-width="16" stroke-linecap="round"/><path d="M38 44 Q42 34 52 32" stroke="${c}" stroke-width="5" fill="none" opacity="0.6" stroke-linecap="round"/>`;
      case 'flag':
        return `<rect x="24" y="12" width="9" height="106" rx="4" fill="${c}"/><path d="M33 16 L106 16 L90 40 L106 64 L33 64 Z" fill="${c}"/>`;
      case 'tag':
        return `<path d="M18 22 L62 22 L112 72 L72 112 L22 62 Z" fill="${c}"/><circle cx="42" cy="44" r="9" fill="${DARK}"/>`;
      case 'plus':
        return `<path d="M64 26 L64 102 M26 64 L102 64" stroke="${c}" stroke-width="14" stroke-linecap="round"/>`;
      case 'minus':
        return `<path d="M26 64 L102 64" stroke="${c}" stroke-width="14" stroke-linecap="round"/>`;
      case 'shield':
        return `<path d="M64 10 L108 26 L108 60 Q108 98 64 118 Q20 98 20 60 L20 26 Z" fill="${c}"/><path d="M64 26 L92 36 L92 60 Q92 86 64 100 Z" fill="${DARK}" opacity="0.25"/>`;
      case 'sun': {
        let s = `<circle cx="64" cy="64" r="24" fill="${c}"/>`;
        for (let i = 0; i < 8; i++) s += `<rect x="60" y="10" width="8" height="20" rx="4" fill="${c}" transform="rotate(${i * 45} 64 64)"/>`;
        return s;
      }
      case 'moon':
        return `<path d="M84 18 A48 48 0 1 0 110 84 A40 40 0 1 1 84 18 Z" fill="${c}"/><circle cx="96" cy="30" r="4" fill="${c}"/><circle cx="108" cy="52" r="3" fill="${c}"/>`;
      case 'megaphone':
        return `<path d="M20 52 L60 52 L104 22 L104 106 L60 76 L20 76 Z" fill="${c}"/><rect x="14" y="50" width="16" height="28" rx="4" fill="${c}"/>` +
          `<path d="M36 76 L46 110 L62 110 L54 76" fill="${c}"/><path d="M112 50 Q120 64 112 78" stroke="${c}" stroke-width="6" fill="none" stroke-linecap="round"/>`;
      case 'sparkle':
        return `<path d="M54 14 Q60 50 94 56 Q60 62 54 102 Q48 62 14 56 Q48 50 54 14 Z" fill="${c}"/><path d="M96 70 Q99 86 114 89 Q99 92 96 108 Q93 92 78 89 Q93 86 96 70 Z" fill="${c}"/>`;
      case 'key':
        return `<circle cx="40" cy="64" r="24" fill="none" stroke="${c}" stroke-width="12"/><path d="M62 64 L114 64 M100 64 L100 84 M86 64 L86 80" stroke="${c}" stroke-width="12" stroke-linecap="round"/>`;
      case 'box':
        return `<path d="M64 14 L112 36 L64 58 L16 36 Z" fill="${c}"/><path d="M16 42 L60 62 L60 116 L16 94 Z" fill="${c}" opacity="0.8"/><path d="M68 62 L112 42 L112 94 L68 116 Z" fill="${c}" opacity="0.6"/>`;
      case 'arrowup':
        return `<path d="M64 14 L108 62 L80 62 L80 112 L48 112 L48 62 L20 62 Z" fill="${c}"/>`;
      case 'arrowdown':
        return `<path d="M64 114 L108 66 L80 66 L80 16 L48 16 L48 66 L20 66 Z" fill="${c}"/>`;
      case 'warning':
        return `<path d="M64 12 L120 110 Q122 116 116 116 L12 116 Q6 116 8 110 Z" fill="${c}"/><rect x="58" y="44" width="12" height="40" rx="6" fill="${DARK}"/><circle cx="64" cy="98" r="7" fill="${DARK}"/>`;
      case 'info':
        return `<circle cx="64" cy="64" r="52" fill="${c}"/><rect x="57" y="54" width="14" height="44" rx="6" fill="${DARK}"/><circle cx="64" cy="36" r="8" fill="${DARK}"/>`;
      case 'watch':
        return `<rect x="46" y="8" width="36" height="30" rx="6" fill="${c}"/><rect x="46" y="90" width="36" height="30" rx="6" fill="${c}"/>` +
          `<circle cx="64" cy="64" r="34" fill="${c}"/><circle cx="64" cy="64" r="24" fill="${DARK}" opacity="0.75"/><path d="M64 64 L64 48 M64 64 L76 70" stroke="${c}" stroke-width="5" stroke-linecap="round"/>`;
      default:
        throw new Error('Bilinmeyen ikon: ' + name);
    }
  }
  function icon(name, color) { return svg(128, 128, iconBody(name, color)); }

  /** Müşterinin ruh hali yüzü (sabır göstergesi). mood: 0 (kızgın) .. 3 (mutlu) */
  function moodFace(mood) {
    const c = ['#E25B4B', '#F08A3C', '#F2C744', '#5BC27A'][mood];
    const mouth = ['M40 92 Q64 70 88 92', 'M42 88 Q64 80 86 88', 'M42 84 L86 84', 'M38 76 Q64 104 90 76'][mood];
    const brows = mood === 0 ? '<path d="M34 38 L56 48 M94 38 L72 48" stroke="#3A2A1A" stroke-width="7" stroke-linecap="round"/>' : '';
    return svg(128, 128,
      `<circle cx="64" cy="64" r="58" fill="${shade(c, -0.25)}"/><circle cx="64" cy="60" r="56" fill="${c}"/>` +
      `<ellipse cx="46" cy="56" rx="7" ry="10" fill="#3A2A1A"/><ellipse cx="82" cy="56" rx="7" ry="10" fill="#3A2A1A"/>` + brows +
      `<path d="${mouth}" stroke="#3A2A1A" stroke-width="8" fill="none" stroke-linecap="round"/>`);
  }

  // ------------------------------------------------------------------
  //  Arayüz parçaları
  // ------------------------------------------------------------------
  function knob() {
    const defs = `<radialGradient id="k" cx="0.4" cy="0.35" r="0.7"><stop offset="0" stop-color="#FFF3C4"/><stop offset="0.55" stop-color="#E8B830"/><stop offset="1" stop-color="#A8761A"/></radialGradient>`;
    return svg(128, 128, `<circle cx="64" cy="70" r="52" fill="#000" opacity="0.35"/><circle cx="64" cy="62" r="54" fill="#FFF8E6"/><circle cx="64" cy="62" r="46" fill="url(#k)"/>` +
      `<path d="M54 46 L54 78 M64 44 L64 80 M74 46 L74 78" stroke="#A8761A" stroke-width="5" stroke-linecap="round" opacity="0.55"/>`, defs);
  }
  function bubbleTail() {
    return svg(110, 160, `<path d="M76 8 Q58 96 18 150 Q76 120 100 70 Z" fill="#FFFFFF"/>`);
  }
  function dashed() {
    return svg(160, 160, `<rect x="5" y="5" width="150" height="150" rx="26" fill="none" stroke="#FFFFFF" stroke-width="6" stroke-dasharray="18 12"/>`);
  }
  function softShadow() {
    const defs = `<radialGradient id="s" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#000" stop-opacity="0.6"/><stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient>`;
    return svg(256, 64, `<ellipse cx="128" cy="32" rx="128" ry="32" fill="url(#s)"/>`, defs);
  }
  function glow() {
    const defs = `<radialGradient id="g" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF" stop-opacity="1"/><stop offset="0.45" stop-color="#FFF" stop-opacity="0.55"/><stop offset="1" stop-color="#FFF" stop-opacity="0"/></radialGradient>`;
    return svg(256, 256, `<circle cx="128" cy="128" r="128" fill="url(#g)"/>`, defs);
  }
  function zigzag() {
    return svg(40, 20, `<path d="M0 0 L40 0 L40 4 L20 20 L0 4 Z" fill="#FFFFFF"/>`);
  }

  // ------------------------------------------------------------------
  //  Üretilecek dosyaların listesi (build.js kullanır)
  // ------------------------------------------------------------------
  const TINTED_ICONS = ['menu', 'shop', 'cabinet', 'truck', 'hammer', 'map', 'check', 'x', 'chat', 'lock', 'people', 'search',
    'flag', 'tag', 'plus', 'minus', 'shield', 'sun', 'moon', 'megaphone', 'sparkle', 'key', 'box', 'arrowup', 'arrowdown',
    'warning', 'info', 'watch'];

  function jobs(catalog) {
    const J = [];
    const add = (file, fn, args, w, h, opt) => J.push(Object.assign({ file, fn, args, w, h, scale: 1, trim: false }, opt || {}));
    add('Shop/background', 'shopBackground', [2340], 1080, 2340); // uzun ekranlar için; Unity alttan hizalar, üstü kırpılır
    add('Shop/counter', 'counter', [], 1080, 260);
    add('Shop/pillow', 'pillow', [], 280, 90);
    add('Shop/sign_closed', 'sign', ['KAPALI', '#B23A2E'], 380, 300);
    add('Shop/sign_open', 'sign', ['AÇIK', '#2E8B4E'], 380, 300);
    add('Shop/note', 'note', [], 480, 320);
    for (const m of catalog) add('Watches/' + m.id, 'watch', [m], 400, 560);
    for (const p of customerParts()) add('Customer/' + p.name, 'customerPart', [p.name], 600, 720, { scale: 1.2, trim: true, tint: p.tint });
    add('Map/istanbul', 'istanbulMap', [], 1080, 1160);
    for (const k of ['owned', 'active', 'locked', 'open']) add('Map/pin_' + k, 'pin', [k], 140, 176);
    add('Cabinet/crown', 'cabCrown', [], 1000, 100);
    add('Cabinet/frame', 'cabFrame', [], 1000, 16);
    add('Cabinet/velvet', 'cabVelvet', [], 940, 600);
    add('Cabinet/spot', 'cabSpot', [], 240, 280);
    add('Cabinet/shelf', 'cabShelf', [], 940, 28);
    add('Cabinet/base', 'cabBase', [], 1000, 50);
    add('Cabinet/glass', 'cabGlass', [], 940, 900);
    for (const n of ['coin', 'star', 'calendar']) add('Icons/' + n, 'icon', [n], 128, 128);
    for (const n of TINTED_ICONS) add('Icons/' + n, 'icon', [n, '#FFFFFF'], 128, 128);
    for (let i = 0; i < 4; i++) add('Icons/mood' + i, 'moodFace', [i], 128, 128);
    add('UI/knob', 'knob', [], 128, 128);
    add('UI/bubble_tail', 'bubbleTail', [], 110, 160);
    add('UI/dashed', 'dashed', [], 160, 160);
    add('UI/shadow', 'softShadow', [], 256, 64);
    add('UI/glow', 'glow', [], 256, 256);
    add('UI/zigzag', 'zigzag', [], 40, 20);
    return J;
  }

  global.Art = {
    customerParts, customerPart, watch, shopBackground, counter, pillow, sign, note,
    cabCrown, cabFrame, cabVelvet, cabSpot, cabShelf, cabBase, cabGlass,
    istanbulMap, pin, icon, iconBody, moodFace, knob, bubbleTail, dashed, softShadow, glow, zigzag,
    jobs, EXPRESSIONS, shade, lum,
  };
})(typeof window !== 'undefined' ? window : globalThis);
