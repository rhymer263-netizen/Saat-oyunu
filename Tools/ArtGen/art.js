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

    // ---------------- Müşteri tipleri için ek parçalar ----------------
    const BODY = 'M30 720 L30 650 Q40 528 188 484 Q244 468 300 468 Q356 468 412 484 Q560 528 570 650 L570 720 Z';
    const INK = '#2A1A10';

    // Arka saçlar
    add('hairback_ponytail', 'hair',
      `<path d="M318 150 Q448 150 452 284 Q456 390 420 486 Q404 492 398 476 Q418 380 410 300 Q402 214 318 196 Z" fill="${G87}"/>` +
      `<path d="M424 300 Q436 380 414 460" stroke="${G68}" stroke-width="5" fill="none" opacity="0.5"/>`);
    add('hairback_afro', 'hair', `<circle cx="300" cy="238" r="176" fill="${G87}"/>`);
    add('hairback_wavy', 'hair',
      `<path d="M166 300 Q148 136 300 120 Q452 136 434 300 Q470 360 440 420 Q474 480 444 548 Q300 600 156 548 Q126 480 160 420 Q130 360 166 300 Z" fill="${G70}"/>`);

    // Ön saçlar (+ parlaklık)
    add('hair_ponytail', 'hair',
      `<path d="M178 298 Q176 156 300 146 Q424 156 422 298 Q408 222 346 202 Q300 186 254 202 Q192 222 178 298 Z" fill="#FFFFFF"/>` +
      `<path d="M250 190 Q300 176 370 196" stroke="${G75}" stroke-width="4" fill="none" opacity="0.6"/>` +
      `<circle cx="372" cy="170" r="12" fill="${G68}"/>`);
    add('hair_ponytail_shine', null, SHINE);
    {
      let ring = '';
      for (let i = 0; i <= 12; i++) {
        const a = Math.PI * (1.02 + 0.96 * i / 12);
        ring += `<circle cx="${(300 + 128 * Math.cos(a)).toFixed(1)}" cy="${(262 + 104 * Math.sin(a)).toFixed(1)}" r="30" fill="#FFFFFF"/>`;
      }
      add('hair_afro', 'hair', `<path d="M176 300 Q168 168 300 160 Q432 168 424 300 Q412 234 300 222 Q188 234 176 300 Z" fill="#FFFFFF"/>` + ring);
      add('hair_afro_shine', null, `<path d="M220 150 Q300 108 384 150" stroke="#FFFFFF" stroke-width="14" fill="none" opacity="0.14" stroke-linecap="round"/>`);
    }
    add('hair_buzz', 'hair', `<path d="${SHORT_CAP}" fill="${G87}" opacity="0.55"/>` +
      `<path d="M178 276 L196 270 L196 316 L184 316 Z" fill="${G87}" opacity="0.55"/><path d="M422 276 L404 270 L404 316 L416 316 Z" fill="${G87}" opacity="0.55"/>`);
    add('hair_buzz_shine', null, `<path d="M240 178 Q292 162 350 174" stroke="#FFFFFF" stroke-width="8" fill="none" stroke-linecap="round" opacity="0.1"/>`);
    add('hair_wavy', 'hair',
      `<path d="M178 300 Q172 154 300 142 Q428 154 422 300 Q402 214 330 200 Q286 232 236 230 Q196 246 178 300 Z" fill="#FFFFFF"/>` +
      `<path d="M178 290 Q150 340 178 390 Q156 440 186 500 L214 494 Q190 444 208 396 Q186 344 204 302 Z" fill="#FFFFFF"/>` +
      `<path d="M422 290 Q450 340 422 390 Q444 440 414 500 L386 494 Q410 444 392 396 Q414 344 396 302 Z" fill="#FFFFFF"/>`);
    add('hair_wavy_shine', null, SHINE);
    {
      let spikes = '';
      const tips = [[196, 196, 170, 150], [232, 168, 222, 104], [272, 152, 276, 86], [314, 150, 334, 84], [356, 160, 384, 102], [394, 186, 432, 144]];
      for (const [x, y, tx, ty] of tips) spikes += `<path d="M${x - 30} ${y + 22} L${tx} ${ty} L${x + 30} ${y + 14} Z" fill="#FFFFFF"/>`;
      add('hair_spiky', 'hair', `<path d="${SHORT_CAP}" fill="#FFFFFF"/>` + spikes + SIDEBURNS);
      add('hair_spiky_shine', null, `<path d="M262 120 L276 96 M322 118 L334 94" stroke="#FFFFFF" stroke-width="6" opacity="0.22" stroke-linecap="round"/>`);
    }
    add('hair_messy', 'hair', `<path d="${SHORT_CAP}" fill="#FFFFFF"/>` +
      `<path d="M206 222 Q236 250 262 222 Q270 258 300 236 Q318 262 340 232 Q360 256 392 222 Q384 196 300 190 Q220 196 206 222 Z" fill="#FFFFFF"/>` +
      `<path d="M232 150 L218 120 L256 142 Z M296 140 L300 108 L318 140 Z M360 146 L384 118 L380 156 Z" fill="#FFFFFF"/>` + SIDEBURNS);
    add('hair_messy_shine', null, SHINE);

    // Şapkalar ve başörtüsü (şapka rengiyle boyanır)
    const SCARF = 'M162 300 Q150 116 300 104 Q450 116 438 300 Q450 400 410 470 Q440 500 452 560 Q300 600 148 560 Q160 500 190 470 Q150 400 162 300 Z ' +
      'M300 190 Q206 196 196 300 Q194 418 300 452 Q406 418 404 300 Q394 196 300 190 Z';
    add('headscarf', 'cap',
      `<path d="${SCARF}" fill="#FFFFFF" fill-rule="evenodd"/>` +
      `<path d="M300 190 Q206 196 196 300 Q194 418 300 452 Q406 418 404 300 Q394 196 300 190 Z" fill="none" stroke="${G75}" stroke-width="8"/>` +
      `<path d="M226 470 Q300 506 374 470 M210 520 Q300 556 390 520" stroke="${G75}" stroke-width="5" fill="none" opacity="0.6"/>`);
    {
      let dots = '';
      for (let y = 120; y < 590; y += 34)
        for (let x = 150 + ((y / 34) % 2) * 17; x < 452; x += 34) dots += `<circle cx="${x}" cy="${y}" r="5"/>`;
      add('headscarf_dots', null,
        `<g clip-path="url(#scarfclip)" fill="#FFFFFF" opacity="0.32">${dots}</g>`,
        `<clipPath id="scarfclip"><path d="${SCARF}" clip-rule="evenodd"/></clipPath>`);
    }
    add('beanie', 'cap',
      `<path d="M174 254 Q166 104 300 96 Q434 104 426 254 Z" fill="#FFFFFF"/>` +
      `<path d="M168 226 Q300 200 432 226 L434 270 Q300 246 166 270 Z" fill="${G75}"/>` +
      [210, 240, 270, 300, 330, 360, 390].map(x => `<path d="M${x} 212 L${x} 258" stroke="${G68}" stroke-width="4" opacity="0.7"/>`).join('') +
      `<circle cx="300" cy="94" r="26" fill="${G87}"/>`);
    add('flatcap', 'cap',
      `<path d="M172 246 Q170 150 300 136 Q434 146 432 232 Q300 206 172 246 Z" fill="#FFFFFF"/>` +
      `<path d="M188 244 Q300 206 424 234 Q446 252 418 266 Q300 240 204 272 Q172 268 188 244 Z" fill="${G70}"/>` +
      `<path d="M206 178 Q300 150 398 172" stroke="${G75}" stroke-width="4" fill="none" opacity="0.6"/>`);
    add('beret', 'cap',
      `<ellipse cx="278" cy="176" rx="150" ry="58" fill="#FFFFFF" transform="rotate(-9 278 176)"/>` +
      `<path d="M168 214 Q300 186 420 192" stroke="${G75}" stroke-width="10" fill="none" stroke-linecap="round"/>` +
      `<path d="M266 124 L262 100" stroke="${G70}" stroke-width="10" stroke-linecap="round"/>`);
    add('sunhat', 'cap',
      `<ellipse cx="300" cy="222" rx="226" ry="46" fill="${G87}"/>` +
      `<path d="M206 222 Q204 112 300 106 Q396 112 394 222 Z" fill="#FFFFFF"/>` +
      `<path d="M208 196 Q300 178 392 196 L394 220 Q300 204 206 220 Z" fill="${G68}"/>`);
    add('sunhat_band', null, `<path d="M208 198 Q300 180 392 198 L393 214 Q300 198 207 214 Z" fill="#C0392B" opacity="0.85"/>`);
    add('headband', 'cap',
      `<path d="M176 238 Q300 196 424 238 L424 270 Q300 230 176 270 Z" fill="#FFFFFF"/>` +
      `<path d="M176 246 Q300 206 424 246" stroke="${G75}" stroke-width="3" fill="none"/>`);

    // Yüz ayrıntıları
    add('wrinkles', null,
      `<g stroke="#5A2E1A" stroke-width="4" fill="none" stroke-linecap="round" opacity="0.3">` +
      `<path d="M252 214 Q300 204 348 214 M262 228 Q300 220 338 228"/>` +
      `<path d="M206 296 L194 290 M206 306 L192 308 M394 296 L406 290 M394 306 L408 308"/>` +
      `<path d="M262 344 Q248 372 262 400 M338 344 Q352 372 338 400"/>` +
      `<path d="M236 326 Q254 336 272 326 M328 326 Q346 336 364 326"/></g>`);
    {
      let f = '';
      const pts = [[226, 340], [240, 354], [252, 338], [218, 356], [246, 368], [374, 340], [360, 354], [348, 338], [382, 356], [354, 368], [290, 330], [310, 330]];
      for (const [x, y] of pts) f += `<circle cx="${x}" cy="${y}" r="3.4"/>`;
      add('freckles', null, `<g fill="#A0522D" opacity="0.5">${f}</g>`);
    }
    add('goatee', 'hair', `<path d="M272 404 Q300 466 328 404 Q318 424 300 426 Q282 424 272 404 Z" fill="#FFFFFF"/>`);
    add('longbeard', 'hair',
      `<path d="M182 296 Q180 470 300 560 Q420 470 418 296 Q410 332 402 368 Q384 434 300 442 Q216 434 198 368 Q190 332 182 296 Z" fill="#FFFFFF"/>` +
      `<path d="M262 470 Q300 520 338 470 M250 446 Q300 500 350 446" stroke="${G75}" stroke-width="3" fill="none" opacity="0.5"/>`);

    // Aksesuarlar
    add('sunglasses', null,
      `<g fill="#15171C" stroke="#0E0E10" stroke-width="5">` +
      `<path d="M218 280 L288 280 L284 316 Q252 340 224 318 Z"/><path d="M312 280 L382 280 L376 318 Q348 340 316 316 Z"/></g>` +
      `<path d="M288 288 Q300 282 312 288" stroke="#0E0E10" stroke-width="6" fill="none"/>` +
      `<path d="M218 288 L184 282 M382 288 L416 282" stroke="#0E0E10" stroke-width="6"/>` +
      `<path d="M232 290 L256 290 M326 290 L350 290" stroke="#FFFFFF" stroke-width="5" opacity="0.35" stroke-linecap="round"/>`);
    add('roundglasses', null,
      `<g fill="rgba(200,225,255,0.14)" stroke="#B8913A" stroke-width="5">` +
      `<circle cx="254" cy="302" r="30"/><circle cx="346" cy="302" r="30"/></g>` +
      `<path d="M284 298 Q300 288 316 298" stroke="#B8913A" stroke-width="5" fill="none"/>` +
      `<path d="M224 298 L186 288 M376 298 L414 288" stroke="#B8913A" stroke-width="5"/>` +
      `<path d="M240 286 Q248 280 258 280" stroke="#FFFFFF" stroke-width="4" fill="none" opacity="0.6" stroke-linecap="round"/>`);
    add('headphones', 'cap',
      `<path d="M204 486 Q206 444 250 432 M396 486 Q394 444 350 432" stroke="#FFFFFF" stroke-width="14" fill="none" stroke-linecap="round"/>` +
      `<ellipse cx="200" cy="494" rx="42" ry="30" fill="${G87}" transform="rotate(-18 200 494)"/>` +
      `<ellipse cx="400" cy="494" rx="42" ry="30" fill="${G87}" transform="rotate(18 400 494)"/>` +
      `<ellipse cx="204" cy="488" rx="26" ry="16" fill="${G70}" transform="rotate(-18 204 488)"/>` +
      `<ellipse cx="396" cy="488" rx="26" ry="16" fill="${G70}" transform="rotate(18 396 488)"/>`);
    add('stethoscope', null,
      `<path d="M240 478 Q222 560 262 610 Q300 650 338 610 Q378 560 360 478" stroke="#2B2B2E" stroke-width="9" fill="none" stroke-linecap="round"/>` +
      `<path d="M338 610 Q352 650 340 682" stroke="#2B2B2E" stroke-width="8" fill="none" stroke-linecap="round"/>` +
      `<circle cx="340" cy="690" r="18" fill="#C9CED6" stroke="#8C9196" stroke-width="4"/>` +
      `<circle cx="336" cy="686" r="5" fill="#FFFFFF" opacity="0.7"/>`);
    add('camera', null,
      `<path d="M206 486 L372 720" stroke="#1E1E22" stroke-width="12"/>` +
      `<rect x="330" y="618" width="128" height="84" rx="12" fill="#26272B"/>` +
      `<rect x="348" y="606" width="40" height="18" rx="4" fill="#26272B"/>` +
      `<circle cx="402" cy="660" r="30" fill="#3A3C42" stroke="#8C9196" stroke-width="5"/>` +
      `<circle cx="402" cy="660" r="16" fill="#1B2838"/><circle cx="396" cy="654" r="5" fill="#FFFFFF" opacity="0.6"/>` +
      `<rect x="342" y="630" width="18" height="10" rx="2" fill="#C9CED6"/>`);
    add('scarf', 'tie',
      `<path d="M232 456 Q300 500 368 456 L376 496 Q300 548 224 496 Z" fill="#FFFFFF"/>` +
      `<path d="M254 500 L232 650 L278 654 L290 510 Z" fill="${G87}"/>` +
      `<path d="M236 640 L232 664 M248 642 L246 666 M260 644 L260 668 M272 646 L274 668" stroke="${G75}" stroke-width="4" stroke-linecap="round"/>` +
      `<path d="M240 476 Q300 512 360 476" stroke="${G75}" stroke-width="4" fill="none" opacity="0.6"/>`);
    add('bowtie', 'tie',
      `<path d="M300 494 L250 470 L250 520 Z" fill="#FFFFFF"/><path d="M300 494 L350 470 L350 520 Z" fill="#FFFFFF"/>` +
      `<rect x="288" y="482" width="24" height="24" rx="6" fill="${G75}"/>`);
    add('piercing', null,
      `<circle cx="178" cy="336" r="10" fill="none" stroke="#C9CED6" stroke-width="4"/>` +
      `<circle cx="420" cy="330" r="5" fill="#C9CED6"/><circle cx="414" cy="312" r="4" fill="#C9CED6"/>`);
    add('print_bolt', null,
      `<path d="M318 560 L270 630 L300 630 L282 690 L338 612 L306 612 L326 560 Z" fill="#F2C94C" stroke="#2A2A2A" stroke-width="4" stroke-linejoin="round"/>`);
    add('print_code', null,
      `<text x="300" y="640" text-anchor="middle" ${FONT} font-weight="bold" font-size="64" fill="#FFFFFF" opacity="0.85">&lt;/&gt;</text>`);

    // Kıyafetler
    add('hoodie_hood', 'cloth',
      `<path d="M186 494 Q300 420 414 494 Q426 512 402 526 Q300 472 198 526 Q174 512 186 494 Z" fill="${G75}"/>` +
      `<path d="M206 500 Q300 452 394 500" stroke="${G68}" stroke-width="4" fill="none"/>`);
    add('hoodie_pocket', 'cloth', `<path d="M196 720 L218 640 L382 640 L404 720" fill="none" stroke="${G68}" stroke-width="5"/>`);
    add('hoodie_strings', null,
      `<path d="M280 506 Q274 560 278 608 M320 506 Q326 560 322 608" stroke="#F2F2F2" stroke-width="7" fill="none" stroke-linecap="round"/>` +
      `<rect x="272" y="604" width="12" height="20" rx="3" fill="#C9CED6"/><rect x="316" y="604" width="12" height="20" rx="3" fill="#C9CED6"/>`);
    add('tracksuit_collar', 'cloth',
      `<path d="M240 456 Q300 484 360 456 L368 498 Q300 526 232 498 Z" fill="${G87}" stroke="${G68}" stroke-width="3"/>` +
      `<path d="M300 512 L300 720" stroke="${G68}" stroke-width="5"/>` +
      `<rect x="292" y="520" width="16" height="30" rx="4" fill="${G68}"/>`);
    add('tracksuit_stripes', null,
      `<g stroke="#FFFFFF" stroke-width="9" fill="none" opacity="0.92" stroke-linecap="round">` +
      `<path d="M190 492 Q96 520 56 646"/><path d="M200 506 Q114 534 78 652"/>` +
      `<path d="M410 492 Q504 520 544 646"/><path d="M400 506 Q486 534 522 652"/></g>`);
    add('leather_inner', 'shirt', `<path d="M236 470 Q300 506 364 470 L330 700 L270 700 Z" fill="#FFFFFF"/>`);
    add('leather_lapels', 'cloth',
      `<path d="M228 474 L292 700 L200 600 L176 500 Z" fill="${G75}"/><path d="M372 474 L308 700 L400 600 L424 500 Z" fill="${G75}"/>` +
      `<path d="M228 474 L292 700 M372 474 L308 700" stroke="${G68}" stroke-width="4"/>`);
    add('leather_shine', null,
      `<path d="M120 560 Q100 600 96 660" stroke="#FFFFFF" stroke-width="10" fill="none" opacity="0.16" stroke-linecap="round"/>` +
      `<path d="M480 560 Q500 600 504 660" stroke="#FFFFFF" stroke-width="10" fill="none" opacity="0.12" stroke-linecap="round"/>` +
      `<path d="M410 600 L412 700" stroke="#C9CED6" stroke-width="4" stroke-dasharray="6 6"/>` +
      `<rect x="404" y="590" width="14" height="22" rx="3" fill="#C9CED6"/>`);
    add('vest_sleeves', 'shirt',
      `<path d="M30 720 L30 650 Q40 528 188 484 L216 478 Q196 600 214 720 Z" fill="#FFFFFF"/>` +
      `<path d="M570 720 L570 650 Q560 528 412 484 L384 478 Q404 600 386 720 Z" fill="#FFFFFF"/>` +
      `<path d="M120 720 L120 620 M480 720 L480 620" stroke="${G75}" stroke-width="4"/>`);
    add('vest_front', 'cloth',
      `<path d="M216 478 L300 600 L384 478 M300 600 L300 720" stroke="${G68}" stroke-width="5" fill="none"/>` +
      `<circle cx="300" cy="628" r="7" fill="${G68}"/><circle cx="300" cy="668" r="7" fill="${G68}"/><circle cx="300" cy="706" r="7" fill="${G68}"/>` +
      `<path d="M236 620 L270 620 M330 620 L364 620" stroke="${G68}" stroke-width="5" stroke-linecap="round"/>`);
    add('turtleneck', 'cloth',
      `<path d="M240 404 L360 404 L368 494 Q300 518 232 494 Z" fill="${G87}"/>` +
      `<path d="M238 432 Q300 452 362 432 M236 462 Q300 484 364 462" stroke="${G68}" stroke-width="4" fill="none"/>`);
    add('polo_collar', 'cloth',
      `<path d="M244 460 L300 494 L268 520 L228 476 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="3"/>` +
      `<path d="M356 460 L300 494 L332 520 L372 476 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="3"/>` +
      `<path d="M288 494 L288 586 L312 586 L312 494" stroke="${G68}" stroke-width="3" fill="none"/>` +
      `<circle cx="300" cy="530" r="5" fill="${G68}"/><circle cx="300" cy="562" r="5" fill="${G68}"/>`);
    add('labcoat_lapels', 'cloth',
      `<path d="M234 480 L300 650 L212 566 L192 498 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="4"/>` +
      `<path d="M366 480 L300 650 L388 566 L408 498 Z" fill="#FFFFFF" stroke="${G68}" stroke-width="4"/>` +
      `<path d="M300 650 L300 720" stroke="${G68}" stroke-width="4"/>` +
      `<path d="M126 600 L126 720 M474 600 L474 720" stroke="${G75}" stroke-width="3"/>`);
    add('labcoat_pocket', null,
      `<rect x="390" y="600" width="70" height="60" rx="6" fill="none" stroke="#B9BEC6" stroke-width="4"/>` +
      `<rect x="404" y="576" width="9" height="36" rx="3" fill="#2E4A7A"/><rect x="420" y="582" width="9" height="30" rx="3" fill="#B03A2E"/>`);
    add('cardigan_inner', 'shirt', `<path d="M262 470 Q300 494 338 470 L352 720 L248 720 Z" fill="#FFFFFF"/>`);
    add('cardigan_trim', 'cloth',
      `<path d="M262 470 L248 720" stroke="${G75}" stroke-width="16"/><path d="M338 470 L352 720" stroke="${G75}" stroke-width="16"/>` +
      `<circle cx="239" cy="560" r="7" fill="${G68}"/><circle cx="235" cy="620" r="7" fill="${G68}"/><circle cx="231" cy="680" r="7" fill="${G68}"/>`);
    {
      let fl = '';
      const spots = [[110, 610], [190, 680], [420, 600], [500, 680], [250, 580], [360, 690], [70, 700], [530, 610], [150, 540], [450, 530]];
      for (const [x, y] of spots) {
        let petals = '';
        for (let i = 0; i < 5; i++) {
          const a = i * Math.PI * 2 / 5;
          petals += `<ellipse cx="${(x + 15 * Math.cos(a)).toFixed(1)}" cy="${(y + 15 * Math.sin(a)).toFixed(1)}" rx="12" ry="8" transform="rotate(${(a * 180 / Math.PI).toFixed(0)} ${(x + 15 * Math.cos(a)).toFixed(1)} ${(y + 15 * Math.sin(a)).toFixed(1)})"/>`;
        }
        fl += `<g fill="#FFF6E0" opacity="0.85">${petals}</g><circle cx="${x}" cy="${y}" r="7" fill="#F2C94C"/>`;
        fl += `<path d="M${x + 28} ${y + 10} Q${x + 48} ${y - 6} ${x + 60} ${y + 18} Q${x + 40} ${y + 22} ${x + 28} ${y + 10} Z" fill="#3E8E5A" opacity="0.8"/>`;
      }
      add('hawaii_print', null, `<g clip-path="url(#bodyclip)">${fl}</g>`, `<clipPath id="bodyclip"><path d="${BODY}"/></clipPath>`);
    }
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
  // opt.mode: '' (önden), 'face' (3D için üstten kasa+çerçeve+kadran), 'hands' (3D akrep-yelkovan hücreleri).
  // opt.info: 3D modelin ölçüleri buraya yazılır (bkz. watch-art.js).
  function watch(m, opt) {
    const mode = (opt && opt.mode) || '', info = (opt && opt.info) || {}, face = mode === 'face';
    const push = (k, v) => { (info[k] = info[k] || []).push(v); };
    const P = {
      circle: r => `M${200 - r} 280 A${r} ${r} 0 1 1 ${200 + r} 280 A${r} ${r} 0 1 1 ${200 - r} 280 Z`,
      rect: (x, y, w, h, rx) => `M${x + rx} ${y} H${x + w - rx} A${rx} ${rx} 0 0 1 ${x + w} ${y + rx} V${y + h - rx} A${rx} ${rx} 0 0 1 ${x + w - rx} ${y + h} ` +
        `H${x + rx} A${rx} ${rx} 0 0 1 ${x} ${y + h - rx} V${y + rx} A${rx} ${rx} 0 0 1 ${x + rx} ${y} Z`,
      pts: s => 'M' + s.trim().split(' ').map(p => p.replace(',', ' ')).join(' L') + ' Z',
    };
    const st = m.style, nm = m.name || '';
    const caseC = st.caseColor, dial = st.dialColor, strap = st.strapColor;
    const feat = (st.features || '').split(',').map(x => x.trim()).filter(Boolean);
    const has = k => feat.includes(k);
    const f = {
      chrono: has('chrono') || /Krono/.test(nm),
      diver: has('diver') || /Okyanus|Dalgıç/.test(nm),
      gmt: has('gmt') || /GMT/.test(nm),
      bigdate: /Büyük Tarih/.test(nm),
      moon: has('moon') || /Ay Fazı/.test(nm),
      tourbillon: has('tourbillon') || /Tourbillon/.test(nm),
      diamonds: /Elmaslı/.test(nm),
      pilot: has('pilot') || /Pilot/.test(nm),
      date: has('date') || (!feat.length && /Otomatik|Titanyum|Klasik|Miras|Kraliyet|Platin|Çelik/.test(nm)),
      fluted: has('fluted'),
      stripes: has('stripes'),
      square: !!st.square,
      bezel: st.bezel || '', bezel2: st.bezel2 || '',
      bracelet: has('bracelet') || (!has('leather') && strap.toLowerCase() === caseC.toLowerCase() && m.id !== 't0_hasir' && m.id !== 't0_silikon'),
      mesh: m.id === 't0_hasir',
      rubber: ['#222222', '#2E86DE'].includes(strap.toUpperCase()) || m.id === 't0_silikon',
      luxury: m.tier >= 4,
      gold: lum(caseC) > 0.45 && rgb(caseC)[0] > rgb(caseC)[2] + 40,
      // Marka imzaları: lion (aslan madalyonu), greek (Grek deseni), roman (Roma rakamları + demiryolu), cabochon (mavi
      // taşlı kurma kolu), guard (kurma kolu siperi), tank (dikey kenarlı dikdörtgen kasa), screws (vidalı kare çerçeve),
      // octagon (vidalı sekizgen çerçeve), grid (kareli kadran), skeleton (iskelet kadran)
      lion: has('lion'), greek: has('greek'), roman: has('roman'), cabochon: has('cabochon'), guard: has('guard'),
      tank: has('tank'), screws: has('screws'), octagon: has('octagon'), grid: has('grid'), skeleton: has('skeleton'),
    };
    const mk = face ? 0.3 : 1; // 3D dokusunda metal geçişi yumuşak
    const oct = (r, rot) => Array.from({ length: 8 }, (_, i) => { const a = (i * 45 + (rot || 22.5)) * Math.PI / 180; return (200 + r * Math.cos(a)).toFixed(1) + ',' + (280 + r * Math.sin(a)).toFixed(1); }).join(' ');
    const dialShape = f.octagon ? `<polygon points="${oct(112)}"/>` : f.tank ? '<rect x="128" y="172" width="144" height="216" rx="10"/>'
      : st.square ? '<rect x="104" y="184" width="192" height="192" rx="26"/>' : '<circle cx="200" cy="280" r="114"/>';
    const idx = f.luxury || (f.gold && lum(dial) > 0.5) ? '#C9A13B' : lum(dial) < 0.5 ? '#F1F1EC' : '#262626';
    const handFill = lum(dial) < 0.5 ? '#F4F4EE' : '#1E1E1E';
    const defs = `
      <linearGradient id="metal" x1="0" y1="0" x2="1" y2="1">
        <stop offset="0" stop-color="${shade(caseC, 0.5 * mk)}"/><stop offset="0.45" stop-color="${caseC}"/><stop offset="1" stop-color="${shade(caseC, -0.4 * mk)}"/></linearGradient>
      <linearGradient id="metalH" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stop-color="${shade(caseC, -0.35 * mk)}"/><stop offset="0.5" stop-color="${shade(caseC, 0.35 * mk)}"/><stop offset="1" stop-color="${shade(caseC, -0.35 * mk)}"/></linearGradient>
      <radialGradient id="dialG" cx="0.42" cy="0.36" r="0.75">
        <stop offset="0" stop-color="${shade(dial, 0.2)}"/><stop offset="1" stop-color="${shade(dial, -0.25)}"/></radialGradient>
      <linearGradient id="strapG" x1="0" x2="1">
        <stop offset="0" stop-color="${shade(strap, -0.3)}"/><stop offset="0.5" stop-color="${shade(strap, 0.1)}"/><stop offset="1" stop-color="${shade(strap, -0.3)}"/></linearGradient>
 <clipPath id="dialClip">${dialShape}</clipPath>
      <pattern id="grid" width="11" height="11" patternUnits="userSpaceOnUse"><rect width="11" height="11" fill="${shade(dial, -0.3)}"/><rect x="1.5" y="1.5" width="8" height="8" rx="1" fill="${shade(dial, 0.12)}"/></pattern>
      <radialGradient id="gem" cx="0.35" cy="0.3" r="0.8"><stop offset="0" stop-color="#9DB8FF"/><stop offset="0.5" stop-color="#2A4FBF"/><stop offset="1" stop-color="#0E1F5C"/></radialGradient>
      <pattern id="mesh" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
        <rect width="9" height="9" fill="${shade(strap, 0.1)}"/><path d="M0 0 L0 9" stroke="${shade(strap, -0.35)}" stroke-width="3"/></pattern>`;
    if (st.digital) return svg(400, 560, digitalWatch(m), defs);
    if (mode === 'hands') return legacyHands(f, dial, handFill, defs, info);

    let b = '';
    info.digital = false;
    info.strap = f.bracelet ? { kind: 'bracelet', x0: 150, x1: 250, y0: 26, y1: 116 } : f.mesh ? { kind: 'mesh', x0: 150, x1: 250, y0: 0, y1: 101.8 }
      : { kind: f.rubber ? 'rubber' : 'leather', x0: 150, x1: 250, y0: 0, y1: 96 };
    if (!face) {
      b += global.Art.strap2d(m, { x0: 150, x1: 250, top: 176, bottom: 384, kind: info.strap.kind });
    }

    // Kulplar, kurma kolu ve kronograf düğmeleri
    for (const [x, y] of [[134, 116], [242, 116], [134, 386], [242, 386]]) push('blocks', { kind: 'lug', x, y, w: 24, h: 58 });
    if (f.chrono) for (const a of [-40, 40]) push('crowns', { deg: 90 + a, size: 24 / 32, len: 1, kind: 'pusher' });
    push('crowns', { deg: 90, size: f.cabochon ? 0.85 : 1, kind: f.cabochon ? 'cabochon' : 'crown' });
    if (f.guard) push('crowns', { deg: 90, size: 1, kind: 'guard' });
    if (face) b += '';
    else {
    for (const [x, y] of [[134, 116], [242, 116], [134, 386], [242, 386]])
      b += `<rect x="${x}" y="${y}" width="24" height="58" rx="9" fill="url(#metal)"/>`;
    if (f.chrono)
      for (const a of [-40, 40]) b += `<rect x="334" y="268" width="30" height="24" rx="5" fill="url(#metalH)" transform="rotate(${a} 200 280)"/>`;
    if (f.cabochon) {
      const cx = f.tank ? 312 : 336;
      b += `<rect x="${cx - 6}" y="272" width="16" height="16" rx="3" fill="url(#metalH)"/>`;
      b += `<circle cx="${cx + 16}" cy="280" r="13" fill="url(#metal)"/><circle cx="${cx + 17}" cy="280" r="9" fill="url(#gem)"/><circle cx="${cx + 14}" cy="276" r="2.5" fill="#FFF" opacity="0.8"/>`;
      if (f.guard) b += `<path d="M326 248 Q378 250 374 280 Q378 310 326 312" stroke="url(#metal)" stroke-width="9" fill="none" stroke-linecap="round"/>`;
    } else {
      b += `<rect x="334" y="264" width="30" height="32" rx="6" fill="url(#metalH)"/>`;
      for (let i = 0; i < 4; i++) b += `<path d="M${341 + i * 6} 266 L${341 + i * 6} 294" stroke="${shade(caseC, -0.45)}" stroke-width="2" opacity="0.6"/>`;
    }
    }

    // 3D hatları: kasa, çerçeve, kadran
    if (f.octagon) { info.case = [P.rect(76, 156, 248, 248, 70), P.pts(oct(146))]; info.bezel = [P.pts(oct(142))]; info.bezelH = 0.06; }
    else if (f.tank) { info.case = [P.rect(92, 150, 216, 260, 18)]; info.bezel = [P.rect(118, 162, 164, 236, 12)]; info.bezelH = 0.01; }
    else if (f.square) { info.case = [P.rect(70, 150, 260, 260, 46)]; info.bezel = [f.screws ? P.rect(80, 160, 240, 240, 38) : P.rect(88, 168, 224, 224, 34)]; info.bezelH = f.screws ? 0.03 : 0.012; }
    else {
      info.case = [P.circle(142)];
      info.bezel = [P.circle(f.greek ? 131 : f.bezel || f.fluted || f.diver || f.diamonds ? 130 : 128)];
      info.bezelH = f.bezel || f.diver ? 0.1 : f.fluted ? 0.075 : 0.05;
    }

    // Kasa ve çerçeve
    if (f.octagon) {
      b += `<rect x="76" y="156" width="248" height="248" rx="70" fill="url(#metal)"/>`;
      b += `<rect x="78" y="158" width="244" height="244" rx="68" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
    } else if (f.tank) {
      b += `<rect x="92" y="150" width="216" height="260" rx="18" fill="url(#metal)"/>`;
      for (const x of [92, 276]) b += `<rect x="${x}" y="150" width="32" height="260" rx="14" fill="url(#metalH)"/><rect x="${x + 6}" y="160" width="4" height="240" rx="2" fill="#FFF" opacity="0.35"/>`;
      b += `<rect x="118" y="162" width="164" height="236" rx="12" fill="${shade(caseC, -0.15)}"/>`;
    } else if (f.square) {
      b += `<rect x="70" y="150" width="260" height="260" rx="46" fill="url(#metal)"/>`;
      b += `<rect x="72" y="152" width="256" height="256" rx="44" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
      b += `<rect x="88" y="168" width="224" height="224" rx="34" fill="${shade(caseC, -0.12)}"/>`;
    } else {
      b += `<circle cx="200" cy="280" r="142" fill="url(#metal)"/>`;
      b += `<circle cx="200" cy="280" r="140" fill="none" stroke="${shade(caseC, 0.55)}" stroke-width="3" opacity="0.7"/>`;
    }
    if (f.octagon) {
      // Sekizgen çerçeve ve sekiz altıgen vida
      b += `<polygon points="${oct(146)}" fill="${shade(caseC, -0.3)}"/><polygon points="${oct(142)}" fill="url(#metal)"/>`;
      b += `<polygon points="${oct(142)}" fill="none" stroke="${shade(caseC, 0.6)}" stroke-width="2.5" opacity="0.8"/>`;
      b += `<polygon points="${oct(118)}" fill="${shade(caseC, -0.25)}"/>`;
      for (let i = 0; i < 8; i++) {
        const a = (i * 45 + 22.5) * Math.PI / 180, x = 200 + 130 * Math.cos(a), y = 280 + 130 * Math.sin(a);
        b += `<circle cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="7.5" fill="${shade(caseC, 0.45)}" stroke="${shade(caseC, -0.45)}" stroke-width="1.5"/>`;
        b += `<polygon points="${Array.from({ length: 6 }, (_, k) => { const t = k * Math.PI / 3 + a; return (x + 4 * Math.cos(t)).toFixed(1) + ',' + (y + 4 * Math.sin(t)).toFixed(1); }).join(' ')}" fill="${shade(caseC, -0.4)}"/>`;
      }
    } else if (f.tank) {
      // dikey kenarlar kasada çizildi
    } else if (f.square) {
      if (f.screws) {
        b += `<rect x="80" y="160" width="240" height="240" rx="38" fill="${shade(caseC, 0.12)}" stroke="${shade(caseC, -0.35)}" stroke-width="2"/>`;
        for (const [x, y] of [[100, 180], [200, 172], [300, 180], [308, 280], [300, 380], [200, 388], [100, 380], [92, 280]])
          b += `<circle cx="${x}" cy="${y}" r="6.5" fill="${shade(caseC, 0.5)}" stroke="${shade(caseC, -0.45)}" stroke-width="1.5"/><path d="M${x - 4} ${y} L${x + 4} ${y}" stroke="${shade(caseC, -0.5)}" stroke-width="2" transform="rotate(35 ${x} ${y})"/>`;
      }
    } else if (f.greek) {
      // Siyah mineli çerçevede altın Grek (meander) deseni
      b += `<circle cx="200" cy="280" r="131" fill="#141414"/><circle cx="200" cy="280" r="131" fill="none" stroke="#D4AF37" stroke-width="3"/>`;
      for (let i = 0; i < 28; i++)
        b += `<path d="M-7 ${-110} L-7 ${-124} L7 ${-124} L7 ${-114} L0 ${-114} L0 ${-119}" stroke="#E2BE55" stroke-width="2.6" fill="none" stroke-linejoin="miter" transform="translate(200 280) rotate(${i * 360 / 28})"/>`;
      b += `<circle cx="200" cy="280" r="109" fill="none" stroke="#D4AF37" stroke-width="2.5"/>`;
    } else if (f.bezel) {
      // Renkli dönen çerçeve (iki renkliyse üst yarı / alt yarı)
      const c1 = f.bezel, c2 = f.bezel2 || f.bezel;
      b += `<path d="M70 280 A130 130 0 0 1 330 280 Z" fill="${c1}"/><path d="M70 280 A130 130 0 0 0 330 280 Z" fill="${c2}"/>`;
      b += `<circle cx="200" cy="280" r="130" fill="none" stroke="${shade(caseC, 0.3)}" stroke-width="2"/>`;
      for (let i = 0; i < 60; i++) {
        const big = i % 5 === 0;
        if (f.gmt && i % 5 !== 0) continue;
        b += `<rect x="198.5" y="${152 + (big ? 0 : 3)}" width="${big ? 4 : 2}" height="${big ? 14 : 8}" fill="#EDEDED" transform="rotate(${i * 6} 200 280)" opacity="${big ? 0.95 : 0.6}"/>`;
      }
      b += `<path d="M190 151 L210 151 L200 166 Z" fill="#F7E9A8"/>`;
    } else if (f.fluted) {
      b += `<circle cx="200" cy="280" r="130" fill="${shade(caseC, 0.15)}"/>`;
      for (let i = 0; i < 72; i++)
        b += `<rect x="198" y="150" width="4" height="16" rx="2" fill="${i % 2 ? shade(caseC, 0.55) : shade(caseC, -0.25)}" transform="rotate(${i * 5} 200 280)"/>`;
      b += `<circle cx="200" cy="280" r="116" fill="${shade(caseC, -0.2)}"/>`;
    } else if (f.diver) {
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
    const dr = f.octagon ? 104 : f.square ? 100 : f.greek ? 104 : f.diver || f.diamonds || f.bezel ? 108 : 114;
    info.dial = [f.octagon ? P.pts(oct(112)) : f.tank ? P.rect(128, 172, 144, 216, 10) : st.square ? P.rect(104, 184, 192, 192, 26) : P.circle(dr)];
    if (f.octagon || f.tank) {
      b += dialShape.replace('/>', ` fill="url(#dialG)"/>`);
      b += dialShape.replace('/>', ` fill="none" stroke="${shade(dial, -0.45)}" stroke-width="3" opacity="0.6"/>`);
    } else if (f.square) {
      b += `<rect x="104" y="184" width="192" height="192" rx="26" fill="url(#dialG)"/>`;
      b += `<rect x="104" y="184" width="192" height="192" rx="26" fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`;
    } else {
      b += `<circle cx="200" cy="280" r="${dr}" fill="url(#dialG)"/>`;
      b += `<circle cx="200" cy="280" r="${dr}" fill="none" stroke="${shade(dial, -0.45)}" stroke-width="4" opacity="0.6"/>`;
    }
    if (f.stripes) {
      let lines = '';
      for (let y = 160; y < 400; y += 9) lines += `<rect x="60" y="${y}" width="280" height="3.5" fill="${lum(dial) < 0.5 ? '#FFFFFF' : '#000000'}" opacity="0.09"/>`;
      b += `<g clip-path="url(#dialClip)">${lines}</g>`;
    }
    if (f.grid) b += `<g clip-path="url(#dialClip)"><rect x="60" y="150" width="280" height="270" fill="url(#grid)" opacity="0.85"/></g>`;
    if (f.skeleton) {
      // İskelet: köprüler ve dişliler görünür
      const gear = (cx, cy, r, n, c) => {
        let g = `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${c}" stroke-width="3"/>`;
        for (let i = 0; i < n; i++) g += `<rect x="${cx - 2}" y="${cy - r - 5}" width="4" height="6" fill="${c}" transform="rotate(${i * 360 / n} ${cx} ${cy})"/>`;
        for (let i = 0; i < 4; i++) g += `<rect x="${cx - 1.5}" y="${cy - r}" width="3" height="${r}" fill="${c}" transform="rotate(${i * 90 + 20} ${cx} ${cy})"/>`;
        return g;
      };
      b += `<g clip-path="url(#dialClip)"><rect x="60" y="150" width="280" height="270" fill="#0E0F12" opacity="0.55"/>` +
        gear(150, 232, 30, 18, '#C9A24A') + gear(252, 236, 24, 14, '#A8ADB3') + gear(248, 318, 16, 10, '#C9A24A') + gear(156, 314, 20, 12, '#A8ADB3') +
        `<path d="M110 270 Q200 236 290 274 M120 330 Q200 300 284 348" stroke="${shade(caseC, 0.2)}" stroke-width="10" fill="none" opacity="0.9"/></g>`;
    }
    // Kadranın sınırına doğru bir noktayı bul (yuvarlak, kare ya da dikdörtgen kadran)
    const hx = f.tank ? 72 : (f.square && !f.octagon) ? 96 : dr, hy = f.tank ? 108 : hx;
    const edge = (a, inset) => {
      const dx = Math.sin(a), dy = -Math.cos(a);
      const t = (f.square || f.tank) && !f.octagon ? Math.min((hx - inset) / Math.max(1e-6, Math.abs(dx)), (hy - inset) / Math.max(1e-6, Math.abs(dy))) : hx - inset;
      return [200 + dx * t, 280 + dy * t];
    };
    if (f.roman) {
      const ink = lum(dial) < 0.5 ? '#EDE6D2' : '#1B1B1B';
      const RN = ['XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];
      // demiryolu dakika izi
      if (f.square || f.tank) {
        const ix = hx - 34, iy = hy - 34;
        b += `<rect x="${200 - ix}" y="${280 - iy}" width="${2 * ix}" height="${2 * iy}" fill="none" stroke="${ink}" stroke-width="1.4"/><rect x="${200 - ix + 6}" y="${280 - iy + 6}" width="${2 * ix - 12}" height="${2 * iy - 12}" fill="none" stroke="${ink}" stroke-width="1.4"/>`;
      } else {
        b += `<circle cx="200" cy="280" r="${dr - 36}" fill="none" stroke="${ink}" stroke-width="1.4"/><circle cx="200" cy="280" r="${dr - 42}" fill="none" stroke="${ink}" stroke-width="1.4"/>`;
        for (let i = 0; i < 60; i++) b += `<rect x="199.4" y="${280 - dr + 36}" width="1.2" height="6" fill="${ink}" transform="rotate(${i * 6} 200 280)"/>`;
      }
      for (let h = 0; h < 12; h++) {
        const a = h * Math.PI / 6, [x, y] = edge(a, f.tank ? 16 : 18);
        const fs = f.tank ? 19 : 22;
        b += `<text x="${x.toFixed(1)}" y="${(y + fs * 0.36).toFixed(1)}" font-family="Georgia, 'DejaVu Serif', serif" font-size="${fs}" fill="${ink}" text-anchor="middle">${RN[h]}</text>`;
      }
    } else
    for (let i = 0; i < 60; i++) {
      if (i % 5 === 0) continue;
      b += `<rect x="199.2" y="${280 - dr + 4}" width="1.6" height="6" fill="${idx}" opacity="0.55" transform="rotate(${i * 6} 200 280)"/>`;
    }
    const i0 = b.length;
    if (!f.roman) for (let h = 0; h < 12; h++) {
      const quarter = h % 3 === 0;
      // Kabarık indeks dokusunda alt kadranların altında kalanlar yok
      if (mode === 'marks' && !h && f.octagon) continue; // marka plakası
      if (mode === 'marks' && h && ((f.chrono && quarter) || ((f.tourbillon || f.moon) && h === 6))) continue;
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

    if (mode === 'marks') return svg(400, 560, f.roman ? '' : b.slice(i0), defs);
    info.marks = !f.roman;

    // Marka ve alt yazı
    if (f.lion) {
      // Aslan başı madalyonu (Versene'nin imzası): iki kat yele, kulaklar, badem gözler, geniş burun
      const cy = f.chrono ? 210 : 226, R = f.chrono ? 21 : 31, k = R / 30;
      let L = `<g transform="translate(200 ${cy}) scale(${k})">`;
      for (let i = 0; i < 14; i++) L += `<path d="M-7 -20 Q0 -40 7 -20 Z" fill="#B8862A" transform="rotate(${i * 360 / 14 + 12})"/>`;
      for (let i = 0; i < 14; i++) L += `<path d="M-6 -18 Q0 -33 6 -18 Z" fill="#E2BE55" transform="rotate(${i * 360 / 14})"/>`;
      L += `<circle cx="-13" cy="-15" r="5" fill="#C9A24A" stroke="#7A5A18" stroke-width="1.5"/><circle cx="13" cy="-15" r="5" fill="#C9A24A" stroke="#7A5A18" stroke-width="1.5"/>`;
      L += `<path d="M-15 -8 Q-16 -19 0 -19 Q16 -19 15 -8 Q16 6 9 14 Q0 20 -9 14 Q-16 6 -15 -8 Z" fill="#E8C96A" stroke="#7A5A18" stroke-width="1.8"/>`;
      L += `<path d="M-10 -6 L-4 -4 L-10 -2 Z M10 -6 L4 -4 L10 -2 Z" fill="#3A2608"/>`;
      L += `<path d="M-5 0 L5 0 L3 5 L-3 5 Z" fill="#5A3E10"/><path d="M0 5 L0 9 M-6 9 Q-3 13 0 9 Q3 13 6 9" stroke="#5A3E10" stroke-width="1.8" fill="none" stroke-linecap="round"/>`;
      L += `<path d="M-4 -12 L0 -8 L4 -12" stroke="#B8862A" stroke-width="1.5" fill="none"/></g>`;
      b += L;
    }
    const brandFont = f.roman ? "font-family=\"Georgia, 'DejaVu Serif', serif\" font-style=\"italic\"" : f.lion || f.octagon ? "font-family=\"Georgia, 'DejaVu Serif', serif\"" : FONT;
    const brandText = f.roman ? m.brand : m.brand.toLocaleUpperCase('tr-TR');
    const brandY = f.bigdate ? 352 : f.lion ? (f.chrono ? 248 : 340) : f.roman ? (f.tank ? 240 : 252) : 222;
    if (f.octagon) b += `<rect x="176" y="${brandY - 18}" width="48" height="24" rx="4" fill="${shade(dial, -0.45)}" stroke="#D4AF37" stroke-width="1.5"/>`;
    const brandSize = f.roman ? (f.tank ? 19 : 23) : f.lion && f.chrono ? 14 : 19, brandFill = f.roman ? (lum(dial) < 0.5 ? '#EDE6D2' : '#1B1B1B') : idx;
    if (m.brand) info.brand = { x: 200, y: brandY, size: brandSize, serif: !!(f.roman || f.lion || f.octagon), italic: !!f.roman, bold: true, color: brandFill, text: brandText };
    if (m.brand && !face) b += `<text x="200" y="${brandY}" ${brandFont} font-size="${brandSize}" font-weight="bold" letter-spacing="${f.roman ? 0.5 : 2.5}" fill="${brandFill}" text-anchor="middle">${brandText}</text>`;
    if (m.tier >= 2 && !f.bigdate && !f.roman && !f.lion) b += `<text x="200" y="240" ${FONT} font-size="10" letter-spacing="2" fill="${idx}" opacity="0.7" text-anchor="middle">${f.diver ? '200 M' : f.chrono ? 'KRONOGRAF' : 'OTOMATİK'}</text>`;

    // Komplikasyonlar
    const sub = lum(dial) < 0.5 ? shade(dial, 0.16) : shade(dial, -0.1);
    if (f.chrono) {
      for (const [x, y] of [[154, 284], [246, 284], [200, 334]]) {
        b += `<circle cx="${x}" cy="${y}" r="25" fill="${sub}" stroke="${idx}" stroke-width="2" opacity="0.95"/>`;
        for (let i = 0; i < 12; i++) b += `<rect x="${x - 0.8}" y="${y - 24}" width="1.6" height="5" fill="${idx}" transform="rotate(${i * 30} ${x} ${y})"/>`;
        b += `<rect x="${x - 1.5}" y="${y - 19}" width="3" height="21" fill="${idx}" transform="rotate(${(x * 7 + y) % 360} ${x} ${y})"/>`;
      }
    }
    if (f.date && !f.chrono) {
      info.date = { x: 267, y: 286, size: 16, color: '#222', bold: true };
      b += `<rect x="252" y="268" width="30" height="24" rx="3" fill="#FAFAF6" stroke="${shade(caseC, -0.3)}" stroke-width="2"/>` + (face ? '' : `<text x="267" y="286" ${FONT} font-size="16" font-weight="bold" fill="#222" text-anchor="middle">17</text>`);
    }
    if (f.bigdate)
      for (const [x, d] of [[180, '2'], [204, '4']])
        b += `<rect x="${x - 2}" y="204" width="22" height="30" rx="3" fill="#FAFAF6" stroke="${idx}" stroke-width="2"/><text x="${x + 9}" y="227" ${FONT} font-size="22" font-weight="bold" fill="#222" text-anchor="middle">${d}</text>`;
    if (f.moon)
      b += `<path d="M168 340 A32 32 0 0 1 232 340 Z" fill="#14244A" stroke="${idx}" stroke-width="2"/>` +
           `<circle cx="190" cy="326" r="11" fill="#F3E2A0"/><circle cx="214" cy="322" r="1.8" fill="#FFF"/><circle cx="222" cy="333" r="1.4" fill="#FFF"/><circle cx="178" cy="334" r="1.2" fill="#FFF"/>`;
    if (f.tourbillon) info.tourbillon = { x: 200, y: 336, r: 26 };
    if (f.tourbillon && face) b += `<circle cx="200" cy="336" r="32" fill="#151515" stroke="${idx}" stroke-width="3"/>`;
    else if (f.tourbillon)
      b += `<circle cx="200" cy="336" r="32" fill="#151515" stroke="${idx}" stroke-width="3"/>` +
           `<circle cx="200" cy="336" r="22" fill="none" stroke="#D9B44A" stroke-width="3"/>` +
           `<path d="M200 314 L200 358 M181 325 L219 347 M181 347 L219 325" stroke="#D9B44A" stroke-width="2.5"/>` +
           `<circle cx="200" cy="336" r="9" fill="none" stroke="#E8D9A8" stroke-width="2"/><circle cx="200" cy="336" r="3" fill="#C2283A"/>`;

    if (face) return svg(400, 560, b, defs);

    // Akrep, yelkovan, saniye (vitrin saatlerinin klasik 10:10 duruşu)
    const handStroke = lum(dial) < 0.5 ? shade(dial, -0.5) : '#000000';
    const hand = (a, pts) => `<polygon points="${pts}" fill="${handFill}" stroke="${handStroke}" stroke-width="2" transform="translate(200 280) rotate(${a})"/>`;
    if (f.roman) {
      const blue = (a, len) => `<polygon points="-5,10 -4,${-len + 16} 0,${-len} 4,${-len + 16} 5,10" fill="#1E3C9A" stroke="#0E1F5C" stroke-width="1.5" transform="translate(200 280) rotate(${a})"/>`;
      b += blue(305, f.tank ? 58 : 62) + blue(60, f.tank ? 86 : 96);
      b += `<circle cx="200" cy="280" r="6" fill="#1E3C9A"/>`;
      b += `<path d="M112 230 A${dr} ${dr} 0 0 1 238 172" stroke="#FFFFFF" stroke-width="16" fill="none" opacity="0.12" stroke-linecap="round"/>`;
      return svg(400, 560, b, defs);
    }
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

  /** 3D akrep-yelkovan hücreleri (watch-art.js'teki handsAtlas ile aynı düzen). */
  function legacyHands(f, dial, handFill, defs, info) {
    const handStroke = lum(dial) < 0.5 ? shade(dial, -0.5) : '#000000';
    const cell = (i, body) => body ? `<g transform="translate(${20 + 40 * i} 130)">${body}</g>` : '';
    let hour, minute, second = '', gmt = '';
    if (f.roman) {
      const blue = len => `<polygon points="-5,10 -4,${-len + 16} 0,${-len} 4,${-len + 16} 5,10" fill="#1E3C9A" stroke="#0E1F5C" stroke-width="1.5"/>`;
      hour = blue(f.tank ? 58 : 62); minute = blue(f.tank ? 86 : 96);
    } else {
      const hand = pts => `<polygon points="${pts}" fill="${handFill}" stroke="${handStroke}" stroke-width="2"/>`;
      hour = hand('-7,12 -6,-50 0,-62 6,-50 7,12'); minute = hand('-5,14 -4,-86 0,-98 4,-86 5,14');
      if (f.gmt) gmt = `<rect x="-1.5" y="-84" width="3" height="84" fill="#C8372D"/><path d="M-9 -80 L9 -80 L0 -98 Z" fill="#C8372D"/>`;
      second = `<rect x="-1.2" y="-102" width="2.4" height="124" fill="#C8372D"/><circle cx="0" cy="16" r="5" fill="#C8372D"/>`;
    }
    info.hands = { gmt: !!gmt, second: !!second, any: true };
    return svg(160, 160, cell(0, hour) + cell(1, minute) + cell(2, second) + cell(3, gmt), defs);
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
  // ------------------------------------------------------------------
  //  Dükkân içi: her semtin kendi duvarı (duvarlarda saat yok; eşyalar ayrı çizilir)
  //  Koordinatlar: asıl sahne alttaki 1240 piksel (y=0 sahnenin tepesi). Tezgâhın üst kenarı y=420'de,
  //  alt panel y=680'den aşağısını kapatır; telefon uzadıkça y<0 tarafında daha çok duvar görünür.
  // ------------------------------------------------------------------
  const THEMES = {
    mahalle: { wall: '#24443E', wall2: '#2C5249', panel: '#6B4226', panelLight: '#8C5A33', panelDark: '#4A2C18', trim: '#C9A24A', glow: '#FFE7A8', pattern: 'stripe' },
    carsi: { wall: '#B98A5A', wall2: '#A9784A', panel: '#2F5D7C', panelLight: '#3F7898', panelDark: '#1E3E55', trim: '#E0B65A', glow: '#FFD89A', pattern: 'stone' },
    kadikoy: { wall: '#8C4A36', wall2: '#7A3E2C', panel: '#23403F', panelLight: '#2F5553', panelDark: '#152928', trim: '#B9C2C0', glow: '#FFE2B0', pattern: 'brick' },
    bagdat: { wall: '#E6DCCB', wall2: '#D9CDB8', panel: '#CFC8BE', panelLight: '#EDE8E1', panelDark: '#9C9286', trim: '#B8954A', glow: '#FFF4D6', pattern: 'panels' },
    nisantasi: { wall: '#1C2233', wall2: '#242C40', panel: '#14161C', panelLight: '#2A2D36', panelDark: '#08090C', trim: '#D4AF37', glow: '#FFE9B8', pattern: 'molding' },
  };

  function wallPattern(t) {
    switch (t.pattern) {
      case 'stone':
        return `<pattern id="wallp" width="160" height="80" patternUnits="userSpaceOnUse">
          <rect width="160" height="80" fill="${t.wall}"/>
          <rect x="3" y="3" width="74" height="34" rx="5" fill="${t.wall2}"/><rect x="83" y="3" width="74" height="34" rx="5" fill="${shade(t.wall, 0.06)}"/>
          <rect x="-37" y="43" width="74" height="34" rx="5" fill="${shade(t.wall, 0.04)}"/><rect x="43" y="43" width="74" height="34" rx="5" fill="${t.wall2}"/>
          <rect x="123" y="43" width="74" height="34" rx="5" fill="${shade(t.wall, 0.04)}"/></pattern>`;
      case 'brick':
        return `<pattern id="wallp" width="120" height="60" patternUnits="userSpaceOnUse">
          <rect width="120" height="60" fill="${shade(t.wall, -0.35)}"/>
          <rect x="2" y="2" width="56" height="26" rx="2" fill="${t.wall}"/><rect x="62" y="2" width="56" height="26" rx="2" fill="${t.wall2}"/>
          <rect x="-28" y="32" width="56" height="26" rx="2" fill="${t.wall2}"/><rect x="32" y="32" width="56" height="26" rx="2" fill="${shade(t.wall, 0.06)}"/>
          <rect x="92" y="32" width="56" height="26" rx="2" fill="${t.wall2}"/></pattern>`;
      case 'panels':
        return `<pattern id="wallp" width="180" height="240" patternUnits="userSpaceOnUse">
          <rect width="180" height="240" fill="${t.wall}"/>
          <rect x="18" y="20" width="144" height="200" rx="4" fill="none" stroke="${t.wall2}" stroke-width="6"/>
          <rect x="30" y="32" width="120" height="176" rx="3" fill="none" stroke="${shade(t.wall, 0.4)}" stroke-width="2"/></pattern>`;
      case 'molding':
        return `<pattern id="wallp" width="200" height="300" patternUnits="userSpaceOnUse">
          <rect width="200" height="300" fill="${t.wall}"/>
          <rect x="20" y="24" width="160" height="252" rx="6" fill="${t.wall2}"/>
          <rect x="20" y="24" width="160" height="252" rx="6" fill="none" stroke="${t.trim}" stroke-width="3" opacity="0.55"/>
          <path d="M100 120 l10 30 l-10 30 l-10 -30 Z" fill="${t.trim}" opacity="0.18"/></pattern>`;
      default:
        return `<pattern id="wallp" width="80" height="80" patternUnits="userSpaceOnUse">
          <rect width="80" height="80" fill="${t.wall}"/><rect x="0" y="0" width="34" height="80" fill="${t.wall2}" opacity="0.5"/>
          <path d="M57 26 q6 10 0 20 q-6 -10 0 -20 Z" fill="${t.wall2}" opacity="0.9"/></pattern>`;
    }
  }

  /** Semte özgü duvar süsü (saat değil): kemerler, boru, pencere şeritleri... */
  function districtAccent(id, t) {
    let b = '';
    if (id === 'carsi') {
      // Çini bordürlü iki kemer niş
      for (const cx of [300, 780]) {
        const arch = `M${cx - 150} 200 L${cx - 150} -380 Q${cx - 150} -560 ${cx} -560 Q${cx + 150} -560 ${cx + 150} -380 L${cx + 150} 200 Z`;
        b += `<path d="${arch}" fill="${shade(t.wall, -0.22)}"/>`;
        b += `<path d="${arch}" fill="none" stroke="${t.panelLight}" stroke-width="18"/>`;
        b += `<path d="${arch}" fill="none" stroke="#F2EBDD" stroke-width="5" stroke-dasharray="14 10"/>`;
      }
      b += `<rect x="0" y="-640" width="1080" height="40" fill="${t.panel}"/>`;
      for (let x = 10; x < 1080; x += 60) b += `<path d="M${x} -620 l20 -14 l20 14 l-20 14 Z" fill="#F2EBDD" opacity="0.85"/><circle cx="${x + 20}" cy="-620" r="5" fill="#C0392B"/>`;
    } else if (id === 'kadikoy') {
      // Duvarda boru hattı ve beton kiriş
      b += `<rect x="0" y="-700" width="1080" height="70" fill="#5F6766"/><rect x="0" y="-636" width="1080" height="8" fill="#3E4544"/>`;
      b += `<path d="M0 -560 L1080 -560" stroke="#3E4544" stroke-width="20"/><path d="M0 -560 L1080 -560" stroke="#6F7877" stroke-width="12"/>`;
      for (const x of [200, 560, 920]) b += `<rect x="${x - 14}" y="-578" width="28" height="36" rx="4" fill="#4A5251"/>`;
      b += `<path d="M1040 -560 L1040 200" stroke="#3E4544" stroke-width="20"/><path d="M1040 -560 L1040 200" stroke="#6F7877" stroke-width="12"/>`;
    } else if (id === 'bagdat') {
      // Pirinç şeritli uzun pervaz ve tavan silmesi
      b += `<rect x="0" y="-700" width="1080" height="56" fill="${shade(t.wall, 0.4)}"/><rect x="0" y="-648" width="1080" height="6" fill="${t.trim}"/>`;
      for (const x of [240, 540, 840]) b += `<rect x="${x - 3}" y="-640" width="6" height="840" fill="${t.trim}" opacity="0.5"/>`;
    } else if (id === 'nisantasi') {
      // Altın çıta ve yumuşak tavan ışığı şeridi
      b += `<rect x="0" y="-720" width="1080" height="60" fill="#0E1018"/><rect x="0" y="-664" width="1080" height="6" fill="${t.trim}"/>`;
      b += `<rect x="0" y="-656" width="1080" height="40" fill="${t.glow}" opacity="0.12"/>`;
    } else {
      // Mahalle: sade bir takvim yaprağı ve iki askılı lamba
      b += `<rect x="0" y="-700" width="1080" height="40" fill="${t.panelDark}"/><rect x="0" y="-662" width="1080" height="8" fill="${t.panelLight}"/>`;
    }
    return b;
  }

  /** H: resmin yüksekliği. Asıl sahne alttaki 1240 piksellik kısımdır; telefon uzadıkça üstteki duvar görünür. */
  function shopBackground(H, districtId) {
    H = H || 1240;
    const id = THEMES[districtId] ? districtId : 'mahalle';
    const t = THEMES[id], dy = H - 1240;
    const dark = lum(t.wall) < 0.5;
    const defs = wallPattern(t) + `
      <radialGradient id="glow" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stop-color="${t.glow}" stop-opacity="${dark ? 0.4 : 0.3}"/><stop offset="1" stop-color="${t.glow}" stop-opacity="0"/></radialGradient>
      <linearGradient id="brass" x1="0" x2="1"><stop offset="0" stop-color="${shade(t.trim, -0.3)}"/><stop offset="0.5" stop-color="${shade(t.trim, 0.3)}"/><stop offset="1" stop-color="${shade(t.trim, -0.3)}"/></linearGradient>
      <linearGradient id="rail" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${t.panelLight}"/><stop offset="1" stop-color="${t.panel}"/></linearGradient>
      <radialGradient id="vignette" gradientUnits="userSpaceOnUse" cx="540" cy="${dy + 200}" r="${Math.max(900, H * 0.6)}">
        <stop offset="0.5" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="${dark ? 0.55 : 0.4}"/></radialGradient>`;
    let b = `<rect width="1080" height="${H}" fill="url(#wallp)"/>`;
    b += `<g transform="translate(0 ${dy})">`;
    b += districtAccent(id, t);
    // Tavandan sarkan iki lamba (yüksekte) ve duvara düşen ışık
    for (const x of [270, 810]) {
      b += `<path d="M${x} ${-dy} L${x} -760" stroke="#1E1E1E" stroke-width="4"/>`;
      b += `<path d="M${x - 24} -760 L${x + 24} -760 L${x + 56} -712 L${x - 56} -712 Z" fill="url(#brass)"/>`;
      b += `<ellipse cx="${x}" cy="-710" rx="40" ry="10" fill="#FFF4C8"/>`;
      b += `<ellipse cx="${x}" cy="-420" rx="330" ry="420" fill="url(#glow)"/>`;
    }
    // Alt lambri (tezgâhın arkasında kalan duvar)
    b += `<rect x="0" y="200" width="1080" height="1040" fill="${t.panel}"/>`;
    b += `<rect x="0" y="188" width="1080" height="26" fill="url(#rail)"/><rect x="0" y="212" width="1080" height="5" fill="${t.panelDark}"/>`;
    for (let i = 0; i < 4; i++) {
      const x = 28 + i * 262;
      b += `<rect x="${x}" y="244" width="236" height="400" rx="6" fill="${shade(t.panel, 0.06)}" stroke="${t.panelDark}" stroke-width="5"/>`;
      b += `<rect x="${x + 18}" y="262" width="200" height="364" rx="4" fill="none" stroke="${shade(t.panel, 0.22)}" stroke-width="3" opacity="0.6"/>`;
    }
    b += `</g>`;
    b += `<rect width="1080" height="${H}" fill="url(#vignette)"/>`;
    return svg(1080, H, b, defs);
  }

  /** Ön tezgâh (müşterinin önü), 1080 x 260. Camlı bölmenin içi boş: oyuncunun saatleri Unity'de konur. */
  function counter() {
    const t = { wood: '#7A4A28', woodLight: '#A76B3C', woodDark: '#4A2C18', velvet: '#4A1C2A' };
    const defs = `
      <linearGradient id="top" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${shade(t.woodLight, 0.15)}"/><stop offset="1" stop-color="${t.woodLight}"/></linearGradient>
      <linearGradient id="velvet" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${shade(t.velvet, -0.3)}"/><stop offset="1" stop-color="${t.velvet}"/></linearGradient>`;
    let b = `<rect x="0" y="0" width="1080" height="54" fill="url(#top)"/>`;
    b += `<rect x="0" y="0" width="1080" height="6" fill="${shade(t.woodLight, 0.35)}"/><rect x="0" y="48" width="1080" height="8" fill="${t.woodDark}"/>`;
    b += `<rect x="0" y="56" width="1080" height="204" fill="${t.wood}"/>`;
    b += `<rect x="36" y="74" width="1008" height="150" rx="8" fill="url(#velvet)"/>`;
    b += `<rect x="36" y="74" width="1008" height="22" rx="8" fill="#000" opacity="0.25"/>`;
    b += `<rect x="0" y="236" width="1080" height="24" fill="${t.woodDark}"/>`;
    return svg(1080, 260, b, defs);
  }

  /** Tezgâh camı: saatlerin üstüne biner (yansıma + çerçeve), 1080 x 260 */
  function counterGlass() {
    const defs = `<linearGradient id="glass" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.18"/><stop offset="0.5" stop-color="#FFFFFF" stop-opacity="0.03"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0.12"/></linearGradient>`;
    let b = `<rect x="36" y="74" width="1008" height="150" rx="8" fill="url(#glass)"/>`;
    for (const x of [120, 470, 820]) b += `<path d="M${x} 80 L${x + 60} 80 L${x - 30} 220 L${x - 90} 220 Z" fill="#FFFFFF" opacity="0.08"/>`;
    b += `<rect x="36" y="74" width="1008" height="150" rx="8" fill="none" stroke="#4A2C18" stroke-width="6"/>`;
    return svg(1080, 260, b, defs);
  }

  // ------------------------------------------------------------------
  //  Eşya mağazası: her eşya kendi tuvalinde (dükkândaki yerinin boyutunda) çizilir
  // ------------------------------------------------------------------
  /**
   * Eşyaların sahnedeki yeri: [x, y (sahnenin tepesinden, 1240'lık kısım), genişlik, yükseklik]. Unity de bunu kullanır
   * (Views/Screens/ScreenView.cs). Her semtin kendi eşyaları var; aynı semttekiler birbirini kapatmayacak yerde durur.
   * Yeni eşyaların çizimleri furniture-art.js'te.
   */
  const FURNITURE_SLOTS = {
    // Mahalle Arası
    guguklu: [25, -330, 190, 420],
    kanarya: [470, -700, 180, 340],
    bitki: [10, 180, 160, 250],
    kasa: [215, 270, 150, 160],
    kedi: [400, 268, 210, 160],
    semaver: [620, 130, 150, 300],
    tavla: [770, 170, 300, 260],
    // Kapalıçarşı
    cini: [175, -610, 250, 300],
    fener: [640, -720, 260, 340],
    bakir_tabela: [900, -640, 170, 320],
    hali: [490, -340, 320, 230],
    sandik: [15, 250, 230, 180],
    ekspertiz: [395, 150, 240, 280],
    sedef_sehpa: [760, 200, 300, 230],
    // Kadıköy
    tuval: [240, -610, 320, 240],
    vapur: [590, -560, 300, 190],
    tabela: [890, -650, 170, 330],
    sifreli_kasa: [850, -10, 180, 220],
    boga: [0, 130, 195, 300],
    gramofon: [200, 90, 190, 340],
    espresso: [610, 140, 200, 290],
    // Bağdat Caddesi
    manzara: [250, -580, 300, 210],
    sertifika: [250, -320, 220, 150],
    dis_vitrin: [0, -330, 230, 520],
    akvaryum: [545, -230, 240, 660],
    parmak_kasa: [228, 262, 150, 168],
    makaron: [360, 180, 180, 250],
    koltuk: [770, 150, 310, 280],
    // Nişantaşı
    avize: [600, -700, 220, 300],
    kurma_dolabi: [250, -610, 320, 250],
    portre: [830, -280, 210, 260],
    buyuk_kasa: [845, -5, 180, 230],
    bust: [25, -230, 190, 660],
    piyano: [225, 90, 430, 340],
    kordon: [650, 240, 200, 190],
  };

  const GOLD = '#D4AF37';
  const goldDefs = `<linearGradient id="gold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#F3D77A"/><stop offset="0.5" stop-color="${GOLD}"/><stop offset="1" stop-color="#8E6B1F"/></linearGradient>`;

  function frame(x, y, w, h, inner, th) {
    th = th || 18;
    return `<rect x="${x + 6}" y="${y + 8}" width="${w}" height="${h}" rx="4" fill="#000" opacity="0.3"/>` +
      `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="4" fill="url(#gold)"/>` +
      `<rect x="${x + th / 2}" y="${y + th / 2}" width="${w - th}" height="${h - th}" rx="2" fill="none" stroke="#7A5A18" stroke-width="2"/>` +
      `<g>${inner}</g>` +
      `<rect x="${x + th}" y="${y + th}" width="${w - 2 * th}" height="${h - 2 * th}" fill="none" stroke="#5E4410" stroke-width="3"/>`;
  }

  const FURNITURE_ART = {
    dis_vitrin() {
      const defs = goldDefs + `<linearGradient id="street" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9FD0E8"/><stop offset="0.7" stop-color="#E8F1F2"/><stop offset="1" stop-color="#B9B2A4"/></linearGradient>
        <linearGradient id="gl" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF" stop-opacity="0.35"/><stop offset="0.5" stop-color="#FFF" stop-opacity="0.04"/><stop offset="1" stop-color="#FFF" stop-opacity="0.2"/></linearGradient>`;
      let b = `<rect x="0" y="0" width="226" height="520" fill="#3B2414"/>`;
      b += `<rect x="16" y="16" width="194" height="488" fill="url(#street)"/>`;
      // karşı binalar
      b += `<path d="M16 200 L60 200 L60 150 L110 150 L110 210 L150 210 L150 170 L210 170 L210 330 L16 330 Z" fill="#C9B9A0" opacity="0.8"/>`;
      for (const [x, y] of [[28, 220], [76, 170], [124, 230], [170, 190], [170, 250], [76, 250]]) b += `<rect x="${x}" y="${y}" width="22" height="30" fill="#8FB5C9"/>`;
      // tente
      b += `<path d="M0 0 L226 0 L226 70 L0 70 Z" fill="#B23A2E"/>`;
      for (let x = 0; x < 226; x += 56) b += `<rect x="${x + 28}" y="0" width="28" height="70" fill="#F2EBDD"/>`;
      for (let x = 0; x < 226; x += 28) b += `<path d="M${x} 70 Q${x + 14} 92 ${x + 28} 70 Z" fill="${(x / 28) % 2 ? '#F2EBDD' : '#B23A2E'}"/>`;
      // vitrin rafları ve saatler
      for (const [y, n] of [[330, 3], [420, 3]]) {
        b += `<rect x="16" y="${y + 50}" width="194" height="12" fill="#6B4226"/>`;
        for (let i = 0; i < n; i++) {
          const cx = 50 + i * 62, c = ['#D4AF37', '#B8BEC6', '#C9897A'][(i + y / 10) % 3];
          b += `<rect x="${cx - 7}" y="${y + 4}" width="14" height="48" rx="4" fill="#2B2B2B"/>`;
          b += `<circle cx="${cx}" cy="${y + 26}" r="19" fill="${c}"/><circle cx="${cx}" cy="${y + 26}" r="14" fill="#F5F2EA"/>`;
          b += `<path d="M${cx} ${y + 26} l-5 -6 M${cx} ${y + 26} l7 -3" stroke="#222" stroke-width="2" stroke-linecap="round"/>`;
        }
      }
      b += `<rect x="16" y="16" width="194" height="488" fill="url(#gl)"/>`;
      b += `<path d="M40 110 L80 110 L30 300 L16 300 L16 200 Z" fill="#FFF" opacity="0.18"/>`;
      b += `<rect x="16" y="16" width="194" height="488" fill="none" stroke="#2A180C" stroke-width="6"/>`;
      b += `<rect x="70" y="282" width="90" height="34" rx="6" fill="#F7E9C4"/><text x="115" y="306" text-anchor="middle" ${FONT} font-size="20" font-weight="bold" fill="#7A2A20">SAAT</text>`;
      return svg(230, 520, b, defs);
    },
    tabela() {
      const defs = `<filter id="neon" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="6" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>`;
      let b = `<rect x="66" y="0" width="8" height="30" fill="#222"/><rect x="96" y="0" width="8" height="30" fill="#222"/>`;
      b += `<rect x="20" y="26" width="130" height="296" rx="18" fill="#141821"/><rect x="20" y="26" width="130" height="296" rx="18" fill="none" stroke="#2E3546" stroke-width="6"/>`;
      b += `<rect x="34" y="40" width="102" height="268" rx="12" fill="none" stroke="#FF5FA8" stroke-width="5" filter="url(#neon)"/>`;
      ['S', 'A', 'A', 'T'].forEach((ch, i) => {
        b += `<text x="85" y="${100 + i * 62}" text-anchor="middle" ${FONT} font-size="58" font-weight="bold" fill="#FFF6D0" stroke="#FFB238" stroke-width="3" filter="url(#neon)">${ch}</text>`;
      });
      return svg(170, 330, b, defs);
    },
    avize() {
      const defs = goldDefs + `<radialGradient id="cry" cx="0.4" cy="0.3" r="0.7"><stop offset="0" stop-color="#FFFFFF"/><stop offset="1" stop-color="#BFE3F5" stop-opacity="0.7"/></radialGradient>
        <radialGradient id="halo" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF4C8" stop-opacity="0.55"/><stop offset="1" stop-color="#FFF4C8" stop-opacity="0"/></radialGradient>`;
      let b = `<ellipse cx="110" cy="170" rx="110" ry="110" fill="url(#halo)"/>`;
      b += `<rect x="106" y="0" width="8" height="90" fill="url(#gold)"/>`;
      b += `<ellipse cx="110" cy="96" rx="26" ry="14" fill="url(#gold)"/>`;
      b += `<path d="M30 160 Q110 230 190 160" stroke="url(#gold)" stroke-width="10" fill="none"/>`;
      b += `<path d="M60 130 Q110 175 160 130" stroke="url(#gold)" stroke-width="8" fill="none"/>`;
      b += `<path d="M110 100 L110 200" stroke="url(#gold)" stroke-width="10"/>`;
      for (const x of [30, 60, 110, 160, 190]) {
        const y = x === 110 ? 120 : (x === 30 || x === 190 ? 150 : 122);
        b += `<rect x="${x - 7}" y="${y - 30}" width="14" height="30" rx="3" fill="#FFF8E6"/><path d="M${x} ${y - 46} q8 10 0 16 q-8 -6 0 -16 Z" fill="#FFC94A"/>`;
        b += `<rect x="${x - 12}" y="${y - 2}" width="24" height="8" rx="3" fill="url(#gold)"/>`;
      }
      for (let i = 0; i < 9; i++) {
        const x = 40 + i * 17.5, y = 180 + Math.sin(i / 8 * Math.PI) * 50;
        b += `<path d="M${x} ${y} L${x + 7} ${y + 22} L${x} ${y + 40} L${x - 7} ${y + 22} Z" fill="url(#cry)" stroke="#9CC7DD" stroke-width="1.5"/>`;
      }
      b += `<path d="M110 200 L122 236 L110 290 L98 236 Z" fill="url(#cry)" stroke="#9CC7DD" stroke-width="2"/>`;
      return svg(220, 300, b, defs);
    },
    manzara() {
      const defs = goldDefs + `<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F6B26B"/><stop offset="1" stop-color="#FCE3B0"/></linearGradient>`;
      let inner = `<rect x="18" y="18" width="264" height="174" fill="url(#sky)"/>`;
      inner += `<circle cx="200" cy="80" r="26" fill="#FFF1C2"/>`;
      inner += `<path d="M18 130 Q80 96 140 122 Q200 100 282 118 L282 192 L18 192 Z" fill="#6E8E7A"/>`;
      inner += `<rect x="18" y="140" width="264" height="52" fill="#3E7CA6"/>`;
      inner += `<path d="M18 140 Q60 132 100 140 L100 146 L18 146 Z" fill="#5C7A66"/>`;
      inner += `<path d="M40 128 L46 98 L52 128 Z M120 126 L124 106 L128 126 Z" fill="#4A6455"/>`;
      inner += `<path d="M60 128 Q80 110 100 128 Z" fill="#4A6455"/>`;
      for (let i = 0; i < 5; i++) inner += `<path d="M${40 + i * 50} ${160 + (i % 2) * 12} q10 -5 20 0" stroke="#D9ECF5" stroke-width="3" fill="none" opacity="0.8"/>`;
      inner += `<path d="M180 170 L220 170 L214 180 L186 180 Z" fill="#F2EBDD"/><path d="M200 150 L200 170 L214 168 Z" fill="#FFF"/>`;
      return svg(300, 210, frame(0, 0, 300, 210 - 6, inner, 18), defs);
    },
    sertifika() {
      const defs = goldDefs;
      let b = '';
      for (const [x, ribbon] of [[0, '#B23A2E'], [114, '#2D63A8']]) {
        let inner = `<rect x="${x + 12}" y="12" width="82" height="116" fill="#FBF6E8"/>`;
        inner += `<rect x="${x + 22}" y="26" width="62" height="6" fill="#7A5A18"/>`;
        for (let i = 0; i < 4; i++) inner += `<rect x="${x + 22}" y="${44 + i * 12}" width="${i === 3 ? 40 : 62}" height="4" fill="#9A8F78"/>`;
        inner += `<circle cx="${x + 70}" cy="104" r="13" fill="${ribbon}"/><circle cx="${x + 70}" cy="104" r="8" fill="url(#gold)"/>`;
        inner += `<path d="M${x + 64} 114 l-6 14 l8 -4 l4 8 Z" fill="${ribbon}"/>`;
        b += frame(x, 0, 106, 140, inner, 12);
      }
      return svg(220, 150, b, defs);
    },
    hali() {
      const c = { red: '#9E2B2B', dark: '#5A1A1A', cream: '#F2E3C2', blue: '#2E4F7A', gold: '#D9A441' };
      let b = `<rect x="0" y="6" width="320" height="10" rx="5" fill="#5A3A1E"/><circle cx="6" cy="11" r="9" fill="#C9A24A"/><circle cx="314" cy="11" r="9" fill="#C9A24A"/>`;
      b += `<rect x="20" y="14" width="280" height="190" fill="${c.red}"/>`;
      b += `<rect x="32" y="26" width="256" height="166" fill="none" stroke="${c.cream}" stroke-width="8"/>`;
      b += `<rect x="44" y="38" width="232" height="142" fill="${c.dark}"/>`;
      for (const x of [100, 160, 220]) {
        b += `<path d="M${x} 52 L${x + 34} 109 L${x} 166 L${x - 34} 109 Z" fill="${c.gold}"/>`;
        b += `<path d="M${x} 72 L${x + 20} 109 L${x} 146 L${x - 20} 109 Z" fill="${c.blue}"/>`;
        b += `<path d="M${x} 94 L${x + 8} 109 L${x} 124 L${x - 8} 109 Z" fill="${c.cream}"/>`;
      }
      for (let x = 44; x < 276; x += 16) b += `<path d="M${x} 38 l8 8 l8 -8 Z M${x} 180 l8 -8 l8 8 Z" fill="${c.red}"/>`;
      for (let x = 24; x < 300; x += 8) b += `<rect x="${x}" y="204" width="3" height="22" fill="${c.cream}"/>`;
      return svg(320, 230, b, '');
    },
    portre() {
      const defs = goldDefs + `<radialGradient id="bgp" cx="0.5" cy="0.4" r="0.7"><stop offset="0" stop-color="#5B4A36"/><stop offset="1" stop-color="#1E1712"/></radialGradient>`;
      let inner = `<rect x="22" y="22" width="166" height="216" fill="url(#bgp)"/>`;
      inner += `<path d="M40 238 Q48 170 105 162 Q162 170 170 238 Z" fill="#1F2633"/>`;
      inner += `<path d="M92 166 L105 200 L118 166 Z" fill="#F2EBDD"/><path d="M101 176 L105 206 L109 176 Z" fill="#7A2030"/>`;
      inner += `<rect x="94" y="132" width="22" height="34" fill="#C98E6A"/>`;
      inner += `<ellipse cx="105" cy="112" rx="34" ry="42" fill="#D9A07A"/>`;
      inner += `<path d="M71 104 Q74 64 105 62 Q138 64 139 104 Q132 80 105 80 Q80 80 71 104 Z" fill="#E7E3DA"/>`;
      inner += `<path d="M86 128 Q105 118 124 128 Q114 136 105 130 Q96 136 86 128 Z" fill="#E7E3DA"/>`;
      inner += `<circle cx="92" cy="106" r="4" fill="#2B1E16"/><circle cx="118" cy="106" r="4" fill="#2B1E16"/>`;
      inner += `<path d="M84 98 l14 -3 M112 95 l14 3" stroke="#B9B4A8" stroke-width="4" stroke-linecap="round"/>`;
      let b = frame(0, 0, 204, 254, inner, 22);
      b += `<rect x="72" y="226" width="60" height="18" rx="3" fill="#E9D27C"/>`;
      return svg(210, 260, b, defs);
    },
    gramofon() {
      const defs = goldDefs + `<radialGradient id="horn" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#5A1E14"/><stop offset="0.7" stop-color="#B8643A"/><stop offset="1" stop-color="#E8A060"/></radialGradient>`;
      let b = `<rect x="20" y="170" width="150" height="170" fill="#6B4226"/><rect x="14" y="160" width="162" height="18" rx="4" fill="#8C5A33"/>`;
      b += `<rect x="34" y="196" width="122" height="120" rx="6" fill="#5A361E" stroke="#3B2414" stroke-width="4"/>`;
      b += `<circle cx="95" cy="256" r="8" fill="url(#gold)"/>`;
      b += `<rect x="40" y="128" width="110" height="34" rx="4" fill="#4A2C18"/><ellipse cx="95" cy="128" rx="52" ry="10" fill="#1A1A1A"/><ellipse cx="95" cy="127" rx="14" ry="3" fill="#B23A2E"/>`;
      b += `<path d="M128 128 L128 96 Q128 80 112 74" stroke="url(#gold)" stroke-width="8" fill="none" stroke-linecap="round"/>`;
      b += `<path d="M112 74 L60 40 Q20 70 10 30 Q30 -6 74 4 L100 64 Z" fill="url(#horn)"/>`;
      b += `<ellipse cx="42" cy="22" rx="34" ry="26" fill="#3A140C" transform="rotate(-30 42 22)"/>`;
      b += `<ellipse cx="42" cy="22" rx="34" ry="26" fill="none" stroke="#E8A060" stroke-width="5" transform="rotate(-30 42 22)"/>`;
      // nota
      b += `<path d="M150 40 l0 -26 l16 -4 l0 24" stroke="#F2EBDD" stroke-width="4" fill="none"/><circle cx="146" cy="40" r="6" fill="#F2EBDD"/><circle cx="162" cy="34" r="6" fill="#F2EBDD"/>`;
      return svg(190, 340, b, defs);
    },
    ekspertiz() {
      const defs = goldDefs;
      let b = `<rect x="10" y="120" width="220" height="22" rx="4" fill="#8C5A33"/><rect x="10" y="138" width="220" height="10" fill="#4A2C18"/>`;
      b += `<rect x="24" y="148" width="16" height="132" fill="#5A361E"/><rect x="200" y="148" width="16" height="132" fill="#5A361E"/>`;
      b += `<rect x="40" y="148" width="160" height="50" fill="#6B4226"/><rect x="104" y="166" width="32" height="8" rx="4" fill="url(#gold)"/>`;
      b += `<rect x="30" y="112" width="180" height="10" rx="3" fill="#2E6B4A"/>`;
      // lamba
      b += `<path d="M44 112 L44 60 L90 24" stroke="#2B2B2B" stroke-width="7" fill="none" stroke-linecap="round"/>`;
      b += `<path d="M76 10 L126 30 L110 52 L64 30 Z" fill="#2E6B4A"/><ellipse cx="92" cy="44" rx="18" ry="6" fill="#FFF4C8" transform="rotate(25 92 44)"/>`;
      b += `<path d="M86 48 L130 112 L60 112 Z" fill="#FFF4C8" opacity="0.18"/>`;
      // büyüteç
      b += `<circle cx="170" cy="84" r="22" fill="#CFE6F0" opacity="0.6" stroke="#2B2B2B" stroke-width="6"/><path d="M186 100 L206 112" stroke="#6B4226" stroke-width="8" stroke-linecap="round"/>`;
      // açık saat
      b += `<circle cx="104" cy="104" r="12" fill="#B8BEC6"/><circle cx="104" cy="104" r="7" fill="#D4AF37"/>`;
      // terazi
      b += `<rect x="146" y="104" width="34" height="8" fill="#2B2B2B"/>`;
      return svg(240, 280, b, defs);
    },
    semaver() {
      const defs = goldDefs + `<linearGradient id="cop" x1="0" x2="1"><stop offset="0" stop-color="#8E4A26"/><stop offset="0.45" stop-color="#E7A06A"/><stop offset="1" stop-color="#7A3A1C"/></linearGradient>`;
      let b = `<rect x="10" y="150" width="130" height="16" rx="4" fill="#8C5A33"/><rect x="20" y="166" width="12" height="134" fill="#5A361E"/><rect x="118" y="166" width="12" height="134" fill="#5A361E"/>`;
      b += `<rect x="20" y="240" width="110" height="10" fill="#6B4226"/>`;
      b += `<path d="M50 150 L56 138 L94 138 L100 150 Z" fill="url(#cop)"/>`;
      b += `<path d="M46 138 Q40 80 56 54 L94 54 Q110 80 104 138 Z" fill="url(#cop)"/>`;
      b += `<rect x="58" y="40" width="34" height="16" rx="4" fill="url(#cop)"/>`;
      b += `<path d="M60 40 Q58 14 75 10 Q92 14 90 40 Z" fill="#F2EBDD"/><path d="M60 40 Q58 14 75 10 Q92 14 90 40 Z" fill="none" stroke="#2E4F7A" stroke-width="3"/>`;
      b += `<path d="M64 30 l22 0" stroke="#2E4F7A" stroke-width="3"/>`;
      b += `<path d="M44 76 Q30 76 32 96" stroke="url(#gold)" stroke-width="5" fill="none"/><path d="M106 76 Q120 76 118 96" stroke="url(#gold)" stroke-width="5" fill="none"/>`;
      b += `<path d="M98 112 L118 118 L118 124 L100 122 Z" fill="url(#gold)"/>`;
      // ince belli çay bardağı
      for (const x of [16, 122]) {
        b += `<path d="M${x - 8} 124 Q${x - 2} 136 ${x - 6} 148 L${x + 6} 148 Q${x + 2} 136 ${x + 8} 124 Z" fill="#B3261E" opacity="0.85"/>`;
        b += `<ellipse cx="${x}" cy="150" rx="12" ry="3" fill="#F2EBDD"/>`;
      }
      b += `<path d="M70 4 q6 -8 0 -14 M82 6 q6 -8 0 -14" stroke="#FFF" stroke-width="3" fill="none" opacity="0.5"/>`;
      return svg(150, 300, b, defs);
    },
    koltuk() {
      const defs = `<linearGradient id="lea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9A4A2A"/><stop offset="1" stop-color="#5E2814"/></linearGradient>`;
      let b = `<ellipse cx="155" cy="270" rx="150" ry="10" fill="#000" opacity="0.3"/>`;
      b += `<rect x="50" y="20" width="210" height="160" rx="30" fill="url(#lea)"/>`;
      for (let i = 0; i < 4; i++) for (let j = 0; j < 3; j++) b += `<circle cx="${86 + i * 46}" cy="${56 + j * 40}" r="5" fill="#3E1A0C"/>`;
      b += `<rect x="40" y="160" width="230" height="70" rx="20" fill="url(#lea)"/><rect x="60" y="160" width="190" height="20" rx="10" fill="#A85A36"/>`;
      b += `<rect x="6" y="96" width="70" height="150" rx="32" fill="url(#lea)"/><rect x="234" y="96" width="70" height="150" rx="32" fill="url(#lea)"/>`;
      b += `<ellipse cx="41" cy="104" rx="34" ry="14" fill="#B4643E"/><ellipse cx="269" cy="104" rx="34" ry="14" fill="#B4643E"/>`;
      b += `<rect x="30" y="240" width="18" height="40" rx="4" fill="#2B1A0E"/><rect x="262" y="240" width="18" height="40" rx="4" fill="#2B1A0E"/>`;
      b += `<path d="M70 40 Q150 24 240 40" stroke="#FFF" stroke-width="6" opacity="0.15" fill="none"/>`;
      return svg(310, 280, b, defs);
    },
    bitki() {
      let b = `<path d="M40 170 L50 250 L110 250 L120 170 Z" fill="#B8643A"/><rect x="34" y="160" width="92" height="20" rx="6" fill="#C9744A"/>`;
      const leaves = [[80, 160, 0, 90, '#46995F'], [80, 160, -38, 80, '#3E8E57'], [80, 160, 36, 84, '#4FA368'], [80, 160, -70, 66, '#3A8250'],
        [80, 160, 70, 70, '#46995F'], [80, 160, -14, 60, '#5BB476'], [80, 160, 18, 72, '#3E8E57']];
      for (const [x, y, a, l, c] of leaves) {
        b += `<g transform="rotate(${a} ${x} ${y})"><path d="M${x} ${y} L${x} ${y - l}" stroke="#2F6B41" stroke-width="4"/>` +
          `<ellipse cx="${x}" cy="${y - l - 26}" rx="22" ry="38" fill="${c}"/><path d="M${x} ${y - l + 8} L${x} ${y - l - 58}" stroke="#2F6B41" stroke-width="2" opacity="0.6"/></g>`;
      }
      return svg(160, 250, b, '');
    },
  };

  // Kasalar: çelik kasa (yerde, gramofonun önünde). Hırsız girse de içindeki saatler güvende.
  FURNITURE_ART.kasa = function () {
    const defs = goldDefs + '<linearGradient id="steel" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#5C8A74"/><stop offset="1" stop-color="#1F3A2E"/></linearGradient>';
    let b = '<ellipse cx="75" cy="154" rx="66" ry="6" fill="#000" opacity="0.3"/>';
    b += '<rect x="18" y="136" width="16" height="18" rx="3" fill="#2B2B2B"/><rect x="116" y="136" width="16" height="18" rx="3" fill="#2B2B2B"/>';
    b += '<rect x="8" y="12" width="134" height="128" rx="10" fill="url(#steel)" stroke="#132820" stroke-width="4"/>';
    b += '<rect x="20" y="24" width="110" height="104" rx="6" fill="none" stroke="url(#gold)" stroke-width="4"/>';
    b += '<rect x="12" y="38" width="8" height="18" rx="2" fill="#9AA0A6"/><rect x="12" y="98" width="8" height="18" rx="2" fill="#9AA0A6"/>';
    b += '<circle cx="64" cy="72" r="26" fill="url(#gold)"/><circle cx="64" cy="72" r="19" fill="#22262B"/>';
    for (let i = 0; i < 12; i++) b += '<rect x="63" y="55" width="2" height="6" fill="#E8C45A" transform="rotate(' + (i * 30) + ' 64 72)"/>';
    b += '<circle cx="64" cy="72" r="8" fill="url(#gold)"/><path d="M64 72 L64 58" stroke="#E8C45A" stroke-width="3" stroke-linecap="round"/>';
    b += '<rect x="102" y="52" width="10" height="40" rx="5" fill="url(#gold)"/><circle cx="107" cy="52" r="7" fill="url(#gold)"/><circle cx="107" cy="92" r="7" fill="url(#gold)"/>';
    b += '<rect x="44" y="108" width="62" height="12" rx="3" fill="url(#gold)"/>';
    b += '<path d="M24 20 L70 20" stroke="#FFF" stroke-width="4" opacity="0.25" stroke-linecap="round"/>';
    return svg(150, 160, b, defs);
  };
  // Duvara gömülü büyük kasa: duvarda çelik çerçeve, içinde çarklı kapı (koltuğun arkasında kalır).
  FURNITURE_ART.buyuk_kasa = function () {
    const defs = goldDefs + '<linearGradient id="iron" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#717983"/><stop offset="1" stop-color="#2A2F36"/></linearGradient>';
    let b = '<rect x="2" y="2" width="176" height="226" rx="10" fill="#000" opacity="0.35"/>';
    b += '<rect x="6" y="4" width="168" height="220" rx="10" fill="#4A5058" stroke="#23272D" stroke-width="4"/>';
    for (const [x, y] of [[16, 14], [164, 14], [16, 214], [164, 214], [90, 14], [90, 214]]) b += '<circle cx="' + x + '" cy="' + y + '" r="4" fill="#8C949C"/>';
    b += '<rect x="20" y="24" width="140" height="180" rx="8" fill="#1A1D22"/>';
    b += '<rect x="24" y="28" width="132" height="172" rx="8" fill="url(#iron)" stroke="url(#gold)" stroke-width="4"/>';
    b += '<rect x="36" y="40" width="108" height="148" rx="6" fill="none" stroke="#23272D" stroke-width="3" opacity="0.6"/>';
    const cx = 90, cy = 100;
    b += '<circle cx="' + cx + '" cy="' + cy + '" r="34" fill="none" stroke="url(#gold)" stroke-width="6"/>';
    for (let i = 0; i < 3; i++) b += '<rect x="' + (cx - 3) + '" y="' + (cy - 44) + '" width="6" height="88" rx="3" fill="#C9A24A" transform="rotate(' + (i * 60) + ' ' + cx + ' ' + cy + ')"/>';
    for (let i = 0; i < 6; i++) {
      const a = i * Math.PI / 3 - Math.PI / 2;
      b += '<circle cx="' + (cx + Math.cos(a) * 44).toFixed(1) + '" cy="' + (cy + Math.sin(a) * 44).toFixed(1) + '" r="6" fill="#F3D77A" stroke="#8E6B1F" stroke-width="2"/>';
    }
    b += '<circle cx="' + cx + '" cy="' + cy + '" r="12" fill="#22262B" stroke="url(#gold)" stroke-width="4"/>';
    b += '<circle cx="90" cy="162" r="15" fill="url(#gold)"/><circle cx="90" cy="162" r="10" fill="#22262B"/><path d="M90 162 L90 153" stroke="#E8C45A" stroke-width="3" stroke-linecap="round"/>';
    b += '<rect x="18" y="52" width="10" height="28" rx="3" fill="#9AA0A6"/><rect x="18" y="146" width="10" height="28" rx="3" fill="#9AA0A6"/>';
    b += '<path d="M36 36 L90 32" stroke="#FFF" stroke-width="5" opacity="0.2" stroke-linecap="round"/>';
    return svg(180, 230, b, defs);
  };

  function furniture(id) { return FURNITURE_ART[id](); }

  // ------------------------------------------------------------------
  //  Haritadaki mekânlar: toptancı, mobilyacı, reklam ajansı, güvenlik şirketi, saat fuarı, bit pazarı.
  //  Arka plan 1080 x 1300 (Unity üstten hizalar). Satıcı y≈360'tan başlar, tezgâh y≈720'de.
  //  Tezgâh ayrı çizilir (1080 x 300; tezgâhın yüzeyi y=80'de, üstünde duran eşyalar 0..80).
  // ------------------------------------------------------------------
  const VENUES = {
    toptanci: { color: '#D2782E', icon: 'truck' },
    mobilyaci: { color: '#8E5BB5', icon: 'sofa' },
    reklam: { color: '#D94B6A', icon: 'megaphone' },
    guvenlik: { color: '#3B6FB0', icon: 'shield' },
    fuar: { color: '#E0A43A', icon: 'tent' },
    bitpazari: { color: '#8A6A4A', icon: 'search' },
    atolye: { color: '#B07A2A', icon: 'wrench' },
    fabrika: { color: '#4F6475', icon: 'gear' },
    mezat: { color: '#8A2438', icon: 'gavel' },
  };

  // Yalnız haritada tabelası olanlar (ekranı başka türlü çizilir)
  const MARKERS = {
    kule: { color: '#2D6CA8', icon: 'clock' },
  };

  function venueDefs(extra) {
    return `<radialGradient id="vglow" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF3CF" stop-opacity="0.45"/><stop offset="1" stop-color="#FFF3CF" stop-opacity="0"/></radialGradient>
      <radialGradient id="vvig" gradientUnits="userSpaceOnUse" cx="540" cy="560" r="900"><stop offset="0.5" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.5"/></radialGradient>` + (extra || '');
  }

  function hangingLamp(x, y, color) {
    return `<path d="M${x} 0 L${x} ${y}" stroke="#1E1E1E" stroke-width="4"/>` +
      `<path d="M${x - 30} ${y} L${x + 30} ${y} L${x + 60} ${y + 50} L${x - 60} ${y + 50} Z" fill="${color}"/>` +
      `<ellipse cx="${x}" cy="${y + 52}" rx="44" ry="10" fill="#FFF4C8"/>` +
      `<ellipse cx="${x}" cy="${y + 250}" rx="300" ry="300" fill="url(#vglow)"/>`;
  }

  function box(x, y, w, h, label) {
    let b = `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="3" fill="#C8955A"/>`;
    b += `<rect x="${x}" y="${y}" width="${w}" height="${h * 0.22}" fill="#B07F48"/>`;
    b += `<rect x="${x + w / 2 - 6}" y="${y}" width="12" height="${h}" fill="#D9B27A" opacity="0.8"/>`;
    b += `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="3" fill="none" stroke="#8A6236" stroke-width="3"/>`;
    if (label) b += `<text x="${x + w / 2}" y="${y + h * 0.7}" text-anchor="middle" ${FONT} font-size="${Math.min(22, w / 4)}" font-weight="bold" fill="#5A3A1E">${label}</text>`;
    return b;
  }

  function venueToptanci() {
    let b = `<rect width="1080" height="1300" fill="#8F8A80"/>`;
    for (let y = 300; y < 1300; y += 90) b += `<rect x="0" y="${y}" width="1080" height="4" fill="#7A756C"/>`;
    for (let x = 0; x < 1080; x += 180) b += `<rect x="${x}" y="300" width="4" height="1000" fill="#7A756C" opacity="0.6"/>`;
    // tavan: çelik makaslar
    b += `<rect x="0" y="0" width="1080" height="300" fill="#5E625F"/>`;
    b += `<rect x="0" y="230" width="1080" height="22" fill="#3E4240"/><rect x="0" y="40" width="1080" height="16" fill="#3E4240"/>`;
    for (let x = 0; x < 1080; x += 120) b += `<path d="M${x} 252 L${x + 60} 56 L${x + 120} 252" stroke="#3E4240" stroke-width="10" fill="none"/>`;
    // sağda kepenk
    b += `<rect x="690" y="280" width="370" height="460" fill="#2A2D2C"/>`;
    b += `<rect x="700" y="290" width="350" height="230" fill="#B9C2C0"/>`;
    for (let y = 296; y < 520; y += 18) b += `<rect x="700" y="${y}" width="350" height="6" fill="#9AA3A1"/>`;
    b += `<rect x="700" y="520" width="350" height="220" fill="#DCE9EE"/>`; // dışarısı
    b += `<rect x="760" y="560" width="250" height="160" rx="10" fill="#E8EEF0"/><rect x="760" y="560" width="250" height="40" fill="#D2782E"/>`;
    b += `<text x="885" y="590" text-anchor="middle" ${FONT} font-size="26" font-weight="bold" fill="#FFF">KARGO</text>`;
    b += `<rect x="690" y="270" width="370" height="20" fill="#D2B33A"/>`;
    for (let x = 690; x < 1060; x += 40) b += `<path d="M${x} 270 l20 0 l-10 20 l-20 0 Z" fill="#1E1E1E"/>`;
    // solda raflar
    for (const x of [30, 340]) {
      b += `<rect x="${x}" y="290" width="16" height="460" fill="#D2782E"/><rect x="${x + 300}" y="290" width="16" height="460" fill="#D2782E"/>`;
      for (const y of [420, 560, 700]) b += `<rect x="${x}" y="${y}" width="316" height="16" fill="#2E5D9A"/>`;
      b += box(x + 24, 330, 120, 90, 'SAAT') + box(x + 156, 350, 140, 70, '') + box(x + 30, 480, 90, 80, '') + box(x + 130, 460, 160, 100, 'KIRILIR');
      b += box(x + 24, 610, 130, 90, '') + box(x + 170, 630, 120, 70, 'SAAT');
    }
    b += hangingLamp(300, 260, '#3E4240') + hangingLamp(820, 260, '#3E4240');
    b += `<rect x="0" y="740" width="1080" height="560" fill="#6E6A62"/>`;
    b += `<rect width="1080" height="1300" fill="url(#vvig)"/>`;
    return svg(1080, 1300, b, venueDefs());
  }

  function venueMobilyaci() {
    const defs = venueDefs(`<pattern id="dam" width="120" height="140" patternUnits="userSpaceOnUse"><rect width="120" height="140" fill="#E9D8C0"/>
      <path d="M60 20 Q80 50 60 70 Q40 50 60 20 Z M60 70 Q90 90 60 120 Q30 90 60 70 Z" fill="#DCC6A6"/><circle cx="0" cy="70" r="8" fill="#DCC6A6"/><circle cx="120" cy="70" r="8" fill="#DCC6A6"/></pattern>` + goldDefs);
    let b = `<rect width="1080" height="1300" fill="url(#dam)"/>`;
    b += `<rect x="0" y="0" width="1080" height="250" fill="#5A3A2A"/><rect x="0" y="240" width="1080" height="24" fill="#C9A24A"/><rect x="0" y="262" width="1080" height="10" fill="#7A4A2E"/>`;
    // (Tabela yok: üst şeridin arkasında kalıyordu; mekânın adı zaten sağ üstteki çipte.)
    // sol: koltuk takımı ve ayaklı lamba
    b += `<rect x="20" y="560" width="300" height="150" rx="30" fill="#5E7F6E"/><rect x="40" y="500" width="260" height="110" rx="30" fill="#6F927F"/>`;
    b += `<rect x="0" y="580" width="60" height="130" rx="24" fill="#5E7F6E"/><rect x="290" y="580" width="60" height="130" rx="24" fill="#5E7F6E"/>`;
    b += `<rect x="70" y="540" width="80" height="60" rx="14" fill="#D9A441"/><rect x="190" y="540" width="80" height="60" rx="14" fill="#B23A2E"/>`;
    b += `<path d="M90 300 L60 300 L40 360 L110 360 Z" fill="#F2E3C2"/><rect x="72" y="360" width="6" height="200" fill="#2B2B2B"/><ellipse cx="75" cy="330" rx="80" ry="90" fill="url(#vglow)"/>`;
    // duvarda aynalar
    b += `<ellipse cx="260" cy="400" rx="62" ry="82" fill="url(#gold)"/><ellipse cx="260" cy="400" rx="50" ry="70" fill="#CFE2EA"/><path d="M236 360 L270 340" stroke="#FFF" stroke-width="6" opacity="0.6"/>`;
    // sağ: vitrin dolabı (satılan ürün)
    b += `<rect x="760" y="300" width="300" height="440" rx="10" fill="#6B4226"/><rect x="776" y="316" width="268" height="400" fill="#4A1C2A"/>`;
    for (const y of [420, 520, 620]) b += `<rect x="776" y="${y}" width="268" height="8" fill="#C9A24A"/>`;
    for (const [x, y] of [[820, 380], [900, 380], [980, 380], [840, 480], [940, 480], [860, 580], [960, 580], [900, 680]]) b += `<circle cx="${x}" cy="${y}" r="16" fill="#D4AF37"/><circle cx="${x}" cy="${y}" r="11" fill="#F5F2EA"/>`;
    b += `<rect x="776" y="316" width="268" height="400" fill="#FFF" opacity="0.1"/><path d="M800 320 L840 320 L790 700 L780 700 Z" fill="#FFF" opacity="0.15"/>`;
    b += `<rect x="830" y="270" width="160" height="40" rx="8" fill="#F2E3C2"/><text x="910" y="298" text-anchor="middle" ${FONT} font-size="22" font-weight="bold" fill="#6B4226">VİTRİN</text>`;
    // ortada tablolar
    b += `<rect x="560" y="310" width="160" height="120" fill="url(#gold)"/><rect x="574" y="324" width="132" height="92" fill="#3E7CA6"/><path d="M574 380 Q620 350 660 372 Q690 360 706 370 L706 416 L574 416 Z" fill="#6E8E7A"/>`;
    b += hangingLamp(540, 280, '#C9A24A');
    b += `<rect x="0" y="740" width="1080" height="560" fill="#7A4A2E"/>`;
    b += `<rect width="1080" height="1300" fill="url(#vvig)"/>`;
    return svg(1080, 1300, b, defs);
  }

  function venueReklam() {
    const defs = venueDefs(`<filter id="neon2" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="5" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>`);
    let b = `<rect width="1080" height="1300" fill="#EDEFF2"/>`;
    b += `<rect x="0" y="0" width="1080" height="260" fill="#2C3E50"/>`;
    for (let x = 60; x < 1080; x += 180) b += `<rect x="${x}" y="226" width="100" height="10" rx="5" fill="#FFF4C8"/><ellipse cx="${x + 50}" cy="330" rx="140" ry="120" fill="url(#vglow)"/>`;
    b += `<rect x="0" y="260" width="1080" height="40" fill="#1ABC9C"/>`;
    // posterler
    const posters = [[30, 330, 200, 280, '#F39C12', '%50', 'İNDİRİM'], [250, 360, 170, 220, '#E74C3C', 'YENİ', 'SEZON'], [780, 330, 260, 190, '#3498DB', 'SAAT', 'ZAMANI'], [800, 540, 220, 170, '#9B59B6', '★★★', 'KAMPANYA']];
    for (const [x, y, w, h, c, big, small] of posters) {
      b += `<rect x="${x + 6}" y="${y + 8}" width="${w}" height="${h}" fill="#000" opacity="0.15"/><rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${c}"/>`;
      b += `<rect x="${x + 12}" y="${y + 12}" width="${w - 24}" height="${h - 24}" fill="none" stroke="#FFF" stroke-width="3" opacity="0.6"/>`;
      b += `<text x="${x + w / 2}" y="${y + h * 0.55}" text-anchor="middle" ${FONT} font-size="${Math.round(h * 0.28)}" font-weight="bold" fill="#FFF">${big}</text>`;
      b += `<text x="${x + w / 2}" y="${y + h * 0.8}" text-anchor="middle" ${FONT} font-size="${Math.round(h * 0.11)}" font-weight="bold" fill="#FFF">${small}</text>`;
    }
    // grafik tahtası
    b += `<rect x="460" y="330" width="280" height="190" rx="8" fill="#FFF" stroke="#BDC3C7" stroke-width="5"/>`;
    b += `<path d="M490 490 L550 450 L600 470 L660 400 L710 360" stroke="#1ABC9C" stroke-width="8" fill="none" stroke-linecap="round"/>`;
    for (const [x, h] of [[500, 30], [540, 50], [580, 40], [620, 70], [660, 90]]) b += `<rect x="${x}" y="${500 - h}" width="24" height="${h}" fill="#E74C3C" opacity="0.5"/>`;
    // bitki
    b += `<path d="M40 700 L50 740 L110 740 L120 700 Z" fill="#ECF0F1"/>`;
    for (const a of [-40, -15, 15, 40]) b += `<ellipse cx="80" cy="630" rx="16" ry="54" fill="#27AE60" transform="rotate(${a} 80 700)"/>`;
    b += `<rect x="0" y="740" width="1080" height="560" fill="#BDC3C7"/>`;
    b += `<rect width="1080" height="1300" fill="url(#vvig)"/>`;
    return svg(1080, 1300, b, defs);
  }

  function venueGuvenlik() {
    const defs = venueDefs(`<radialGradient id="vault" cx="0.4" cy="0.35" r="0.7"><stop offset="0" stop-color="#C9D1D9"/><stop offset="1" stop-color="#5B6670"/></radialGradient>`);
    let b = `<rect width="1080" height="1300" fill="#28323F"/>`;
    for (let x = 0; x < 1080; x += 135) for (let y = 300; y < 1300; y += 150) b += `<rect x="${x + 4}" y="${y + 4}" width="127" height="142" rx="4" fill="#2F3A49"/>`;
    b += `<rect x="0" y="0" width="1080" height="280" fill="#1B222C"/><rect x="0" y="270" width="1080" height="10" fill="#4A90E2" opacity="0.7"/>`;
    // tavan kamerası
    b += `<rect x="520" y="200" width="16" height="50" fill="#555"/><rect x="480" y="236" width="100" height="44" rx="10" fill="#DDE3E8" transform="rotate(12 530 258)"/><circle cx="572" cy="270" r="12" fill="#1B222C"/><circle cx="572" cy="270" r="5" fill="#E74C3C"/>`;
    // sol: monitör duvarı
    b += `<rect x="20" y="310" width="380" height="300" rx="8" fill="#111"/>`;
    const scenes = ['#3E6E8E', '#5C7F5A', '#7A5E3E', '#4E4E6E', '#3E6E8E', '#6E3E4E'];
    for (let i = 0; i < 6; i++) {
      const x = 34 + (i % 3) * 122, y = 324 + Math.floor(i / 3) * 140;
      b += `<rect x="${x}" y="${y}" width="112" height="128" fill="${scenes[i]}"/>`;
      b += `<rect x="${x + 20}" y="${y + 60}" width="30" height="50" fill="#000" opacity="0.3"/><circle cx="${x + 80}" cy="${y + 70}" r="14" fill="#000" opacity="0.3"/>`;
      b += `<rect x="${x}" y="${y}" width="112" height="128" fill="#9FE3B0" opacity="0.08"/><circle cx="${x + 100}" cy="${y + 12}" r="5" fill="#E74C3C"/>`;
      b += `<text x="${x + 8}" y="${y + 20}" ${FONT} font-size="13" fill="#B8F5C6">KAM ${i + 1}</text>`;
    }
    // sağ: kasa kapısı
    b += `<circle cx="860" cy="500" r="210" fill="#1B222C"/><circle cx="860" cy="500" r="190" fill="url(#vault)"/><circle cx="860" cy="500" r="150" fill="none" stroke="#7D8794" stroke-width="10"/>`;
    for (let i = 0; i < 12; i++) b += `<circle cx="${860 + Math.cos(i * Math.PI / 6) * 170}" cy="${500 + Math.sin(i * Math.PI / 6) * 170}" r="9" fill="#7D8794"/>`;
    b += `<circle cx="860" cy="500" r="50" fill="#A9B3BD" stroke="#5B6670" stroke-width="6"/>`;
    for (let i = 0; i < 3; i++) b += `<rect x="855" y="390" width="10" height="110" rx="5" fill="#5B6670" transform="rotate(${i * 120} 860 500)"/>`;
    // kalkan logosu
    b += `<g transform="translate(470 330) scale(1.1)">${iconBody('shield', '#4A90E2')}</g>`;
    b += `<text x="540" y="500" text-anchor="middle" ${FONT} font-size="34" font-weight="bold" fill="#BFD7F2">GÜVENLİK</text>`;
    b += `<rect x="0" y="740" width="1080" height="560" fill="#1B222C"/>`;
    b += `<rect width="1080" height="1300" fill="url(#vvig)"/>`;
    return svg(1080, 1300, b, defs);
  }

  /** Saat fuarı: tavan kirişli büyük salon, stantlar, flamalar, kırmızı halı. */
  function venueFuar() {
    const defs = venueDefs('<linearGradient id="hall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1B2540"/><stop offset="1" stop-color="#3B4C72"/></linearGradient>' +
      '<linearGradient id="beam" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF6D8" stop-opacity="0.38"/><stop offset="1" stop-color="#FFF6D8" stop-opacity="0"/></linearGradient>' + goldDefs);
    let b = '<rect width="1080" height="1300" fill="url(#hall)"/>';
    for (let x = 0; x < 1080; x += 216) b += '<rect x="' + (x + 6) + '" y="260" width="204" height="480" fill="#2C3A5E" opacity="0.55"/>';
    // tavan ve kafes kiriş
    b += '<rect x="0" y="0" width="1080" height="240" fill="#121931"/>';
    b += '<rect x="0" y="44" width="1080" height="10" fill="#5A6478"/><rect x="0" y="92" width="1080" height="10" fill="#5A6478"/>';
    for (let x = 0; x < 1080; x += 48) b += '<path d="M' + x + ' 54 L' + (x + 24) + ' 92 L' + (x + 48) + ' 54" stroke="#5A6478" stroke-width="4" fill="none"/>';
    // spot ışıkları ve huzmeler
    for (const x of [90, 330, 750, 990]) {
      b += '<path d="M' + (x - 14) + ' 118 L' + (x + 14) + ' 118 L' + (x + 150) + ' 740 L' + (x - 150) + ' 740 Z" fill="url(#beam)"/>';
      b += '<rect x="' + (x - 3) + '" y="100" width="6" height="12" fill="#2B2B2B"/><rect x="' + (x - 18) + '" y="108" width="36" height="22" rx="6" fill="#2B2B2B"/><ellipse cx="' + x + '" cy="130" rx="13" ry="5" fill="#FFF4C8"/>';
    }
    // pankart
    b += '<path d="M300 102 L300 118 M780 102 L780 118" stroke="#9AA0A6" stroke-width="4"/>';
    b += '<rect x="262" y="116" width="556" height="104" rx="10" fill="#B8322A"/><rect x="274" y="128" width="532" height="80" rx="6" fill="none" stroke="#F3D77A" stroke-width="4"/>';
    b += '<text x="540" y="190" text-anchor="middle" ' + FONT + ' font-size="64" font-weight="bold" fill="#FFF4D6">SAAT FUARI</text>';
    // flamalar
    const flags = ['#E74C3C', '#F1C40F', '#2ECC71', '#3498DB', '#9B59B6', '#E67E22'];
    for (const [x0, x1] of [[0, 250], [830, 1080]]) {
      b += '<path d="M' + x0 + ' 232 Q' + ((x0 + x1) / 2) + ' 282 ' + x1 + ' 232" stroke="#DDD" stroke-width="3" fill="none"/>';
      for (let i = 0, n = 6; i < n; i++) {
        const t = (i + 0.5) / n, x = x0 + (x1 - x0) * t, y = 232 + 50 * 2 * t * (1 - t) - 2;
        b += '<path d="M' + (x - 14).toFixed(0) + ' ' + y.toFixed(0) + ' L' + (x + 14).toFixed(0) + ' ' + y.toFixed(0) + ' L' + x.toFixed(0) + ' ' + (y + 34).toFixed(0) + ' Z" fill="' + flags[(i + (x0 ? 3 : 0)) % flags.length] + '"/>';
      }
    }
    // uzakta gezen ziyaretçiler
    for (const [x, h, c] of [[610, 150, '#4E5D82'], [680, 170, '#56658C'], [720, 140, '#4A587C'], [380, 160, '#4E5D82']]) {
      b += '<circle cx="' + x + '" cy="' + (740 - h) + '" r="17" fill="' + c + '"/><path d="M' + (x - 26) + ' 740 L' + (x - 22) + ' ' + (760 - h) + ' Q' + x + ' ' + (740 - h + 10) + ' ' + (x + 22) + ' ' + (760 - h) + ' L' + (x + 26) + ' 740 Z" fill="' + c + '"/>';
    }
    // stantlar: solda İsviçre, sağda Vintage
    const stand = (x, w, head, label, panel) => {
      let s = '<rect x="' + x + '" y="300" width="' + w + '" height="64" rx="6" fill="' + head + '"/>';
      s += '<text x="' + (x + w / 2) + '" y="344" text-anchor="middle" ' + FONT + ' font-size="34" font-weight="bold" fill="#FFF">' + label + '</text>';
      s += '<rect x="' + (x + 10) + '" y="364" width="' + (w - 20) + '" height="300" fill="' + panel + '"/>';
      s += '<rect x="' + x + '" y="364" width="10" height="376" fill="' + shade(head, -0.25) + '"/><rect x="' + (x + w - 10) + '" y="364" width="10" height="376" fill="' + shade(head, -0.25) + '"/>';
      // vitrin
      s += '<rect x="' + (x + 20) + '" y="610" width="' + (w - 40) + '" height="130" fill="#5A3A22"/><rect x="' + (x + 20) + '" y="560" width="' + (w - 40) + '" height="56" fill="#CFE6F0" opacity="0.55"/>';
      s += '<rect x="' + (x + 20) + '" y="556" width="' + (w - 40) + '" height="6" fill="url(#gold)"/>';
      for (let i = 0; i < 4; i++) {
        const cx = x + 50 + i * (w - 100) / 3;
        s += '<circle cx="' + cx.toFixed(0) + '" cy="596" r="13" fill="#D4AF37"/><circle cx="' + cx.toFixed(0) + '" cy="596" r="8" fill="#F5F2EA"/>';
      }
      s += '<path d="M' + (x + 30) + ' 566 L' + (x + 60) + ' 566 L' + (x + 40) + ' 612 L' + (x + 24) + ' 612 Z" fill="#FFF" opacity="0.35"/>';
      return s;
    };
    b += stand(16, 300, '#C0392B', 'İSVİÇRE', '#F4F1EA');
    b += '<circle cx="166" cy="456" r="62" fill="url(#gold)"/><circle cx="166" cy="456" r="52" fill="#FFFDF6"/>';
    for (let i = 0; i < 12; i++) b += '<rect x="164" y="408" width="4" height="10" fill="#333" transform="rotate(' + (i * 30) + ' 166 456)"/>';
    b += '<path d="M166 456 L166 418 M166 456 L194 470" stroke="#222" stroke-width="6" stroke-linecap="round"/><circle cx="166" cy="456" r="6" fill="#C0392B"/>';
    b += stand(764, 300, '#1F7A72', 'VİNTAGE', '#EADCC2');
    b += frame(800, 392, 104, 136, '<rect x="814" y="406" width="76" height="108" fill="#7A5E3E"/><circle cx="852" cy="450" r="24" fill="#E8D9B8"/><path d="M852 450 L852 434 M852 450 L864 456" stroke="#5A3A22" stroke-width="4"/>', 12);
    b += frame(922, 404, 112, 110, '<rect x="934" y="416" width="88" height="86" fill="#3E5E7A"/><text x="978" y="470" text-anchor="middle" ' + FONT + ' font-size="26" font-weight="bold" fill="#F3D77A">1950</text>', 12);
    // zemin: kırmızı halı
    b += '<rect x="0" y="740" width="1080" height="560" fill="#7E2424"/><rect x="0" y="740" width="1080" height="14" fill="#5A1818"/>';
    b += '<rect x="0" y="770" width="1080" height="8" fill="#C9A24A" opacity="0.6"/>';
    b += '<rect width="1080" height="1300" fill="url(#vvig)"/>';
    return svg(1080, 1300, b, defs);
  }

  /** Bit pazarı: açık hava, gerili tenteler, ampul zinciri, eski eşyalarla dolu tezgâhlar. */
  function venueBitpazari() {
    const defs = venueDefs('<linearGradient id="fsky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#76B3DE"/><stop offset="0.75" stop-color="#EBDDBE"/></linearGradient>');
    let b = '<rect width="1080" height="1300" fill="url(#fsky)"/>';
    b += '<circle cx="900" cy="120" r="56" fill="#FFF3C4" opacity="0.9"/>';
    for (const [x, y, s] of [[180, 120, 1], [560, 70, 0.8]]) b += '<g transform="translate(' + x + ' ' + y + ') scale(' + s + ')"><ellipse cx="0" cy="0" rx="70" ry="24" fill="#FFF" opacity="0.85"/><ellipse cx="-30" cy="-14" rx="36" ry="24" fill="#FFF" opacity="0.85"/><ellipse cx="26" cy="-18" rx="40" ry="28" fill="#FFF" opacity="0.85"/></g>';
    // eski ahşap evler (uzakta)
    const houses = [[0, 260, '#B5654A'], [150, 300, '#D9B26A'], [300, 250, '#7E9C8A'], [470, 290, '#C98B5E'], [640, 240, '#A9725A'], [800, 280, '#D7C08A'], [950, 250, '#8E8FA6']];
    for (const [x, top, c] of houses) {
      b += '<rect x="' + x + '" y="' + top + '" width="160" height="' + (740 - top) + '" fill="' + c + '"/>';
      b += '<path d="M' + (x - 8) + ' ' + top + ' L' + (x + 80) + ' ' + (top - 50) + ' L' + (x + 168) + ' ' + top + ' Z" fill="' + shade(c, -0.35) + '"/>';
      b += '<rect x="' + (x + 30) + '" y="' + (top + 40) + '" width="100" height="70" fill="' + shade(c, 0.12) + '" stroke="' + shade(c, -0.3) + '" stroke-width="4"/>';
      for (const wx of [x + 42, x + 88]) b += '<rect x="' + wx + '" y="' + (top + 50) + '" width="30" height="50" fill="#5A6E7E"/>';
    }
    b += '<rect x="0" y="420" width="1080" height="320" fill="#000" opacity="0.12"/>';
    // ampul zinciri
    b += '<path d="M0 230 Q540 330 1080 230" stroke="#3A2E24" stroke-width="3" fill="none"/>';
    for (let i = 1; i < 18; i++) {
      const t = i / 18, x = 1080 * t, y = 230 + 100 * 2 * t * (1 - t);
      b += '<path d="M' + x.toFixed(0) + ' ' + y.toFixed(0) + ' l0 10" stroke="#3A2E24" stroke-width="3"/><circle cx="' + x.toFixed(0) + '" cy="' + (y + 18).toFixed(0) + '" r="9" fill="#FFE08A"/><circle cx="' + x.toFixed(0) + '" cy="' + (y + 18).toFixed(0) + '" r="22" fill="#FFE08A" opacity="0.25"/>';
    }
    // tahta tabela
    b += '<rect x="372" y="80" width="12" height="150" fill="#5A3A22"/><rect x="696" y="80" width="12" height="150" fill="#5A3A22"/>';
    b += '<path d="M350 104 L730 96 L736 196 L344 204 Z" fill="#A6764A" stroke="#5A3A22" stroke-width="6"/>';
    for (const y of [132, 166]) b += '<path d="M352 ' + y + ' L730 ' + (y - 6) + '" stroke="#8C6038" stroke-width="3"/>';
    b += '<text x="540" y="174" text-anchor="middle" ' + FONT + ' font-size="62" font-weight="bold" fill="#FFF4DA" transform="rotate(-1.2 540 160)">BİT PAZARI</text>';
    // tenteler
    const tent = (x0, x1, c1, c2) => {
      let s = '<path d="M' + x0 + ' 300 L' + x1 + ' 300 L' + (x1 + 20) + ' 392 L' + (x0 - 20) + ' 392 Z" fill="' + c1 + '"/>';
      const n = 6, w = (x1 - x0 + 40) / n;
      for (let i = 0; i < n; i += 2) s += '<path d="M' + (x0 + (x1 - x0) * i / n) + ' 300 L' + (x0 + (x1 - x0) * (i + 1) / n) + ' 300 L' + (x0 - 20 + w * (i + 1)) + ' 392 L' + (x0 - 20 + w * i) + ' 392 Z" fill="' + c2 + '"/>';
      for (let i = 0; i < n; i++) s += '<path d="M' + (x0 - 20 + w * i) + ' 392 q' + (w / 2) + ' 26 ' + w + ' 0 Z" fill="' + (i % 2 ? c2 : c1) + '"/>';
      s += '<rect x="' + (x0 - 10) + '" y="300" width="8" height="440" fill="#4A3424"/><rect x="' + (x1 + 2) + '" y="300" width="8" height="440" fill="#4A3424"/>';
      return s;
    };
    b += tent(20, 330, '#C0392B', '#F2E3C2');
    b += tent(760, 1060, '#2E6B8E', '#F2E3C2');
    // solda: halı asılı, tezgâhta radyo, lamba, demlik
    b += '<rect x="40" y="420" width="140" height="190" fill="#8E2B2B"/><rect x="52" y="432" width="116" height="166" fill="none" stroke="#E0B65A" stroke-width="6"/><path d="M110 450 L150 515 L110 580 L70 515 Z" fill="#2E4F7A"/><path d="M110 480 L130 515 L110 550 L90 515 Z" fill="#E0B65A"/>';
    b += '<rect x="196" y="470" width="120" height="80" rx="10" fill="#7A4E2E"/><rect x="206" y="480" width="60" height="60" rx="6" fill="#D9C7A0"/>';
    for (let i = 0; i < 4; i++) b += '<path d="M210 ' + (490 + i * 13) + ' L262 ' + (490 + i * 13) + '" stroke="#8C7350" stroke-width="3"/>';
    b += '<circle cx="290" cy="496" r="10" fill="#3A2E24"/><circle cx="290" cy="526" r="10" fill="#3A2E24"/>';
    b += '<rect x="10" y="620" width="340" height="120" fill="#7A5638"/><rect x="10" y="620" width="340" height="14" fill="#9A7048"/>';
    b += '<path d="M60 620 L60 580 Q60 560 80 560 L96 560 Q116 560 116 580 L116 620 Z" fill="#B87333"/><path d="M116 580 Q136 584 132 600" stroke="#B87333" stroke-width="6" fill="none"/><circle cx="88" cy="556" r="8" fill="#B87333"/>';
    b += '<rect x="166" y="596" width="22" height="24" fill="#5A6E3A"/><path d="M160 596 Q177 540 194 596 Z" fill="#E6D6A8" opacity="0.9"/><ellipse cx="177" cy="580" rx="40" ry="40" fill="url(#vglow)"/>';
    b += '<rect x="228" y="584" width="90" height="36" fill="#C8955A"/><rect x="236" y="576" width="74" height="10" fill="#8E3A2E"/><rect x="240" y="566" width="66" height="10" fill="#2E5D7A"/>';
    // sağda: gramofon borusu, kuş kafesi, sandıklar
    b += '<path d="M800 520 Q840 470 900 430 L930 470 Q870 500 830 540 Z" fill="#C9A24A"/><ellipse cx="915" cy="450" rx="30" ry="34" fill="#E3C46A" transform="rotate(-36 915 450)"/><rect x="784" y="534" width="70" height="40" rx="4" fill="#6B4226"/>';
    b += '<path d="M960 420 Q1000 380 1040 420 L1040 540 L960 540 Z" fill="none" stroke="#B8B0A0" stroke-width="5"/>';
    for (let x = 972; x < 1040; x += 14) b += '<path d="M' + x + ' 404 L' + x + ' 540" stroke="#B8B0A0" stroke-width="3"/>';
    b += '<rect x="954" y="536" width="92" height="10" rx="3" fill="#8C7350"/><path d="M990 470 q14 -10 24 4 l-8 10 Z" fill="#E67E22"/>';
    b += '<rect x="730" y="620" width="340" height="120" fill="#7A5638"/><rect x="730" y="620" width="340" height="14" fill="#9A7048"/>';
    b += box(760, 560, 110, 60, 'ESKİ') + box(890, 570, 90, 50, '') + box(990, 580, 70, 40, '');
    // zemin: arnavut kaldırımı
    b += '<rect x="0" y="740" width="1080" height="560" fill="#7D7466"/>';
    for (let y = 750, r = 0; y < 1300; y += 44, r++) for (let x = (r % 2) * -40; x < 1080; x += 80) b += '<rect x="' + (x + 4) + '" y="' + y + '" width="72" height="38" rx="14" fill="#8C8374"/>';
    b += '<rect width="1080" height="1300" fill="url(#vvig)"/>';
    return svg(1080, 1300, b, defs);
  }

  /** Saat atölyesi (Bağdat Caddesi): ahşap duvar, alet panosu, parça çekmeceleri, duvar saati, cadde penceresi. */
  function venueAtolye() {
    const defs = venueDefs('<linearGradient id="wood" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#6B4226"/><stop offset="0.5" stop-color="#7E5030"/><stop offset="1" stop-color="#6B4226"/></linearGradient>' +
      '<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9FD3F0"/><stop offset="1" stop-color="#F6E2B8"/></linearGradient>');
    let b = '<rect width="1080" height="1300" fill="url(#wood)"/>';
    for (let x = 0; x < 1080; x += 90) b += `<rect x="${x}" y="0" width="3" height="740" fill="#4E3018" opacity="0.5"/>`;
    b += hangingLamp(300, 120, '#2E5E3E') + hangingLamp(780, 100, '#2E5E3E');
    // Sol: alet panosu (delikli levha) — tornavidalar, cımbızlar, kasa açacağı
    b += '<rect x="30" y="300" width="420" height="300" rx="10" fill="#C9A878"/>';
    for (let y = 318; y < 590; y += 26) for (let x = 48; x < 440; x += 26) b += `<circle cx="${x}" cy="${y}" r="3.5" fill="#8C6A44"/>`;
    const cols = ['#C0392B', '#2E86DE', '#F1C40F', '#27AE60', '#8E44AD'];
    for (let i = 0; i < 5; i++) {
      const x = 70 + i * 40;
      b += `<rect x="${x - 7}" y="340" width="14" height="70" rx="6" fill="${cols[i]}"/><rect x="${x - 2}" y="410" width="4" height="${50 + i * 8}" fill="#B8BEC6"/>`;
    }
    for (let i = 0; i < 3; i++) b += `<path d="M${300 + i * 34} 330 L${292 + i * 34} 440 M${300 + i * 34} 330 L${308 + i * 34} 440" stroke="#D8D8D8" stroke-width="5" stroke-linecap="round"/>`;
    b += '<circle cx="380" cy="520" r="44" fill="none" stroke="#5A6470" stroke-width="10"/><rect x="372" y="470" width="16" height="16" fill="#5A6470"/>';
    b += '<rect x="70" y="500" width="200" height="70" rx="6" fill="#3B2A1E"/>';
    for (let i = 0; i < 4; i++) b += `<rect x="${80 + i * 48}" y="510" width="40" height="50" rx="4" fill="#5A3E28"/><rect x="${92 + i * 48}" y="530" width="16" height="6" rx="3" fill="#C9A24A"/>`;
    // Sağ: cadde penceresi ve büyük duvar saati
    b += '<rect x="640" y="250" width="400" height="330" rx="12" fill="#3B2A1E"/><rect x="658" y="268" width="364" height="294" fill="url(#sky)"/>';
    b += '<rect x="658" y="430" width="364" height="132" fill="#9C8C74"/><rect x="658" y="470" width="364" height="10" fill="#C9B998"/>';
    for (let i = 0; i < 5; i++) b += `<rect x="${672 + i * 72}" y="${360 + (i % 2) * 20}" width="52" height="${80 - (i % 2) * 20}" fill="${['#E8C9A0', '#D9A86C', '#F1DDBB', '#C9A27A', '#E3B58A'][i]}"/>`;
    b += '<circle cx="980" cy="350" r="30" fill="#4E7A3A"/><rect x="976" y="370" width="8" height="70" fill="#5A3E28"/>';
    b += '<rect x="836" y="268" width="8" height="294" fill="#3B2A1E"/><rect x="658" y="412" width="364" height="8" fill="#3B2A1E"/>';
    b += '<circle cx="540" cy="200" r="92" fill="#3B2A1E"/><circle cx="540" cy="200" r="78" fill="#F4EBD6"/>';
    for (let h = 0; h < 12; h++) b += `<rect x="537" y="128" width="6" height="${h % 3 ? 10 : 18}" fill="#3B2A1E" transform="rotate(${h * 30} 540 200)"/>`;
    b += '<rect x="536" y="150" width="8" height="54" rx="4" fill="#1E1E1E" transform="rotate(-50 540 200)"/><rect x="537" y="138" width="6" height="66" rx="3" fill="#1E1E1E" transform="rotate(60 540 200)"/><circle cx="540" cy="200" r="7" fill="#C9A24A"/>';
    b += `<rect x="440" y="312" width="200" height="56" rx="10" fill="#2E5E3E" stroke="#C9A24A" stroke-width="4"/><text x="540" y="350" text-anchor="middle" ${FONT} font-size="30" font-weight="bold" fill="#F4E3B0">ATÖLYE</text>`;
    // Zemin: ahşap parke
    b += '<rect x="0" y="740" width="1080" height="560" fill="#5A3A22"/>';
    for (let y = 740, r = 0; y < 1300; y += 40, r++) for (let x = (r % 2) * -60; x < 1080; x += 120) b += `<rect x="${x + 2}" y="${y + 2}" width="116" height="36" fill="#6B4528"/>`;
    b += '<rect width="1080" height="1300" fill="url(#vvig)"/>';
    return svg(1080, 1300, b, defs);
  }

  /** Saat fabrikası (Nişantaşı): testere çatı, bant hattı, robot kol, kalite kontrol ışıkları. */
  function venueFabrika() {
    const defs = venueDefs('<linearGradient id="fwall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3A4652"/><stop offset="1" stop-color="#56636F"/></linearGradient>');
    let b = '<rect width="1080" height="1300" fill="url(#fwall)"/>';
    // Testere dişli çatı ve ışık alan camlar
    for (let x = 0; x < 1080; x += 180) b += `<path d="M${x} 230 L${x + 180} 100 L${x + 180} 230 Z" fill="#2A323A"/><path d="M${x + 12} 222 L${x + 168} 110 L${x + 168} 222 Z" fill="#BFE3F2" opacity="0.55"/>`;
    b += '<rect x="0" y="230" width="1080" height="16" fill="#E0A43A"/>';
    for (let x = 0; x < 1080; x += 60) b += `<rect x="${x}" y="230" width="30" height="16" fill="#1E1E1E" transform="skewX(-30)"/>`;
    // Tuğla duvar
    for (let y = 260, r = 0; y < 740; y += 34, r++) for (let x = (r % 2) * -50; x < 1080; x += 100) b += `<rect x="${x + 3}" y="${y + 3}" width="94" height="28" rx="2" fill="#7A4A3A" opacity="0.35"/>`;
    // Sol: robot kol
    b += '<rect x="80" y="560" width="160" height="40" rx="8" fill="#2A323A"/><rect x="140" y="420" width="40" height="150" rx="14" fill="#E0A43A"/>';
    b += '<circle cx="160" cy="420" r="28" fill="#2A323A"/><rect x="150" y="300" width="36" height="130" rx="14" fill="#E0A43A" transform="rotate(35 160 420)"/>';
    b += '<circle cx="232" cy="318" r="22" fill="#2A323A"/><path d="M240 330 L270 360 M250 322 L286 344" stroke="#B8BEC6" stroke-width="8" stroke-linecap="round"/>';
    // Sağ: bant hattı ve üstünde saatler
    b += '<rect x="560" y="520" width="520" height="40" rx="20" fill="#1E2328"/>';
    for (let x = 580; x < 1080; x += 40) b += `<circle cx="${x}" cy="540" r="12" fill="#5A6470"/>`;
    for (let i = 0; i < 5; i++) {
      const x = 600 + i * 100;
      b += `<rect x="${x - 14}" y="472" width="28" height="50" rx="5" fill="#3B2A1E"/><circle cx="${x}" cy="496" r="24" fill="#B8BEC6"/><circle cx="${x}" cy="496" r="18" fill="${['#1A1A1A', '#1F4E8C', '#F5F5F0', '#1E5631', '#1A1A1A'][i]}"/>`;
      b += `<path d="M${x} 496 L${x} 482 M${x} 496 L${x + 10} 500" stroke="${i === 2 ? '#1E1E1E' : '#F4F4EE'}" stroke-width="3" stroke-linecap="round"/>`;
    }
    b += '<rect x="560" y="560" width="20" height="180" fill="#2A323A"/><rect x="1040" y="560" width="20" height="180" fill="#2A323A"/>';
    // Kalite kontrol lambaları ve tabela
    b += `<rect x="640" y="300" width="300" height="70" rx="10" fill="#2A323A" stroke="#E0A43A" stroke-width="4"/><text x="790" y="347" text-anchor="middle" ${FONT} font-size="34" font-weight="bold" fill="#F2C230">FABRİKA</text>`;
    for (let i = 0; i < 3; i++) b += `<circle cx="${700 + i * 90}" cy="420" r="16" fill="${['#2ECC71', '#F2C230', '#E74C3C'][i]}"/><circle cx="${700 + i * 90}" cy="420" r="30" fill="${['#2ECC71', '#F2C230', '#E74C3C'][i]}" opacity="0.18"/>`;
    // Zemin: boyalı beton, sarı güvenlik şeridi
    b += '<rect x="0" y="740" width="1080" height="560" fill="#4A535C"/><rect x="0" y="760" width="1080" height="14" fill="#F2C230" opacity="0.8"/>';
    for (let x = 0; x < 1080; x += 160) b += `<rect x="${x}" y="900" width="150" height="4" fill="#3A4249"/>`;
    b += '<rect width="1080" height="1300" fill="url(#vvig)"/>';
    return svg(1080, 1300, b, defs);
  }

  function venueMezat() {
    const defs = venueDefs('<linearGradient id="mzw" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7A2D39"/><stop offset="1" stop-color="#4A1822"/></linearGradient>' +
      '<linearGradient id="mzp" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#7F1724"/><stop offset="0.5" stop-color="#B02A3C"/><stop offset="1" stop-color="#7F1724"/></linearGradient>');
    let b = '<rect width="1080" height="1300" fill="url(#mzw)"/>';
    for (let r = 0; r < 8; r++) for (let i = 0; i < 11; i++) {
      const x = 10 + i * 108 + (r % 2) * 54, y = 90 + r * 84;
      b += `<path d="M${x} ${y - 20} L${x + 13} ${y} L${x} ${y + 20} L${x - 13} ${y} Z" fill="#8F3A47" opacity="0.45"/>`;
    }
    // Lambri
    b += '<rect x="0" y="620" width="1080" height="180" fill="#5E3820"/><rect x="0" y="612" width="1080" height="12" fill="#A9763F"/>';
    for (let i = 0; i < 7; i++) b += `<rect x="${14 + i * 154}" y="644" width="136" height="134" rx="8" fill="none" stroke="#8C5C36" stroke-width="5"/>`;
    // Perdeler ve püsküllü pervaz
    for (const s of [0, 1]) for (let i = 0; i < 5; i++) {
      const x = s ? 1080 - i * 32 - 34 : i * 32;
      b += `<rect x="${x}" y="0" width="34" height="790" fill="url(#mzp)" opacity="${1 - i * 0.04}"/>`;
    }
    b += '<rect x="0" y="0" width="1080" height="120" fill="#8C1A28"/>';
    for (let i = 0; i < 12; i++) b += `<path d="M${i * 90} 116 Q${i * 90 + 45} 190 ${i * 90 + 90} 116" fill="#A32638" stroke="#D9A441" stroke-width="7"/>`;
    // Avize
    b += '<rect x="536" y="0" width="8" height="190" fill="#D9A441"/><path d="M380 210 Q540 370 700 210" fill="none" stroke="#D9A441" stroke-width="10"/><path d="M440 200 Q540 280 640 200" fill="none" stroke="#D9A441" stroke-width="8"/>';
    for (let i = -3; i <= 3; i++) {
      const x = 540 + i * 53, y = 285 - Math.abs(i) * 26;
      b += `<rect x="${x - 6}" y="${y - 38}" width="12" height="34" fill="#FFF7E6"/><circle cx="${x}" cy="${y - 48}" r="10" fill="#FFF3C0"/><ellipse cx="${x}" cy="${y - 48}" rx="80" ry="80" fill="url(#vglow)"/><path d="M${x} ${y + 34} L${x + 8} ${y + 16} L${x} ${y} L${x - 8} ${y + 16} Z" fill="#BFE0F2" opacity="0.85"/>`;
    }
    // Kürsünün yanında kadife kaide ve spot
    b += '<path d="M800 120 L860 120 L950 660 L710 660 Z" fill="#FFF0BE" opacity="0.12"/><rect x="740" y="640" width="180" height="150" rx="14" fill="#4A0F1A"/><rect x="728" y="620" width="204" height="44" rx="20" fill="#A32638"/><rect x="740" y="700" width="180" height="8" fill="#D9A441"/>';
    // Zemin
    b += '<rect x="0" y="790" width="1080" height="510" fill="#6E4526"/><rect x="0" y="790" width="1080" height="12" fill="#C68C52"/>';
    for (let y = 850, r = 0; y < 1300; y += 70, r++) b += `<rect x="0" y="${y}" width="1080" height="4" fill="#4E2F18" opacity="0.7"/>`;
    b += '<rect width="1080" height="1300" fill="url(#vvig)"/>';
    return svg(1080, 1300, b, defs);
  }

  function venueBackground(id) {
    switch (id) {
      case 'toptanci': return venueToptanci();
      case 'mobilyaci': return venueMobilyaci();
      case 'reklam': return venueReklam();
      case 'fuar': return venueFuar();
      case 'bitpazari': return venueBitpazari();
      case 'atolye': return venueAtolye();
      case 'fabrika': return venueFabrika();
      case 'mezat': return venueMezat();
      default: return venueGuvenlik();
    }
  }

  /** Mekânın tezgâhı, 1080 x 300 (yüzey y=80). */
  function venueCounter(id) {
    const st = {
      toptanci: { top: '#B98B5A', body: '#8C6A44', dark: '#5A4128', trim: '#D2782E' },
      mobilyaci: { top: '#8C5A33', body: '#6B4226', dark: '#4A2C18', trim: '#C9A24A' },
      reklam: { top: '#FFFFFF', body: '#ECF0F1', dark: '#95A5A6', trim: '#1ABC9C' },
      guvenlik: { top: '#9AA5B1', body: '#4E5A66', dark: '#2C343C', trim: '#4A90E2' },
      fuar: { top: '#F4F1EA', body: '#B8322A', dark: '#7A1E18', trim: '#D4AF37' },
      bitpazari: { top: '#A67C52', body: '#7A5638', dark: '#4E3524', trim: '#C9A06A' },
      atolye: { top: '#3E6B4E', body: '#7A4E2C', dark: '#4E3018', trim: '#C9A24A' },
      fabrika: { top: '#9AA5B1', body: '#46525E', dark: '#2A323A', trim: '#E0A43A' },
      mezat: { top: '#9A6236', body: '#6B3E22', dark: '#42240F', trim: '#D9A441' },
    }[id];
    let b = `<rect x="0" y="80" width="1080" height="50" fill="${st.top}"/><rect x="0" y="80" width="1080" height="6" fill="#FFF" opacity="0.3"/>`;
    b += `<rect x="0" y="130" width="1080" height="170" fill="${st.body}"/><rect x="0" y="130" width="1080" height="10" fill="${st.dark}"/>`;
    b += `<rect x="0" y="200" width="1080" height="14" fill="${st.trim}"/>`;
    for (let x = 60; x < 1080; x += 240) b += `<rect x="${x}" y="230" width="200" height="56" rx="6" fill="none" stroke="${st.dark}" stroke-width="4" opacity="0.6"/>`;
    if (id === 'toptanci') {
      b += box(30, 10, 120, 72, '') + box(60, -40, 90, 52, '');
      b += `<rect x="900" y="40" width="120" height="44" rx="4" fill="#2B2B2B"/><rect x="910" y="20" width="100" height="26" rx="4" fill="#3E4240"/><rect x="920" y="26" width="80" height="14" fill="#7CE09D"/>`;
    } else if (id === 'mobilyaci') {
      for (let i = 0; i < 5; i++) b += `<rect x="${40 + i * 16}" y="${30 + i * 4}" width="110" height="52" rx="4" fill="${['#B23A2E', '#D9A441', '#5E7F6E', '#2E4F7A', '#8E5BB5'][i]}"/>`;
      b += `<path d="M960 82 L960 20 L930 20" stroke="#2B2B2B" stroke-width="6" fill="none"/><path d="M900 0 L950 0 L940 24 L910 24 Z" fill="#C9A24A"/>`;
    } else if (id === 'reklam') {
      b += `<rect x="60" y="20" width="170" height="62" rx="6" fill="#2C3E50"/><rect x="70" y="28" width="150" height="46" fill="#3498DB"/><rect x="40" y="78" width="210" height="8" rx="3" fill="#95A5A6"/>`;
      b += `<rect x="920" y="30" width="44" height="52" rx="6" fill="#E74C3C"/><path d="M964 44 q18 0 18 16 q0 16 -18 16" stroke="#E74C3C" stroke-width="6" fill="none"/>`;
    } else if (id === 'fuar') {
      for (let i = 0; i < 4; i++) b += '<rect x="' + (50 + i * 6) + '" y="' + (50 - i * 8) + '" width="130" height="32" rx="3" fill="' + ['#F4F1EA', '#E9DCC0', '#F4F1EA', '#B8322A'][i] + '" stroke="#C9BFA8" stroke-width="2"/>';
      b += '<text x="133" y="20" text-anchor="middle" ' + FONT + ' font-size="16" font-weight="bold" fill="#FFF">KATALOG</text>';
      b += '<ellipse cx="960" cy="78" rx="44" ry="8" fill="#5A3A22"/><path d="M924 76 Q924 34 960 34 Q996 34 996 76 Z" fill="#D4AF37"/><rect x="956" y="22" width="8" height="14" rx="3" fill="#8E6B1F"/>';
    } else if (id === 'bitpazari') {
      b += '<rect x="40" y="0" width="220" height="82" rx="6" fill="#C8955A" stroke="#8A6236" stroke-width="4" transform="rotate(-3 150 40)"/>';
      b += '<text x="150" y="54" text-anchor="middle" ' + FONT + ' font-size="30" font-weight="bold" fill="#3A2414" transform="rotate(-3 150 40)">PAZARLIK OLUR</text>';
      b += '<rect x="880" y="22" width="150" height="60" rx="10" fill="#6B4226"/><rect x="892" y="32" width="70" height="40" rx="5" fill="#D9C7A0"/><circle cx="996" cy="44" r="9" fill="#2B2B2B"/><circle cx="996" cy="66" r="7" fill="#2B2B2B"/><path d="M920 22 L900 -4" stroke="#555" stroke-width="4"/>';
    } else if (id === 'atolye') {
      // Yeşil çuha üstünde parça tepsisi, cımbız ve büyüteç lambası
      b += '<rect x="40" y="40" width="230" height="42" rx="8" fill="#2E2A26"/>';
      for (let i = 0; i < 6; i++) b += '<circle cx="' + (64 + i * 36) + '" cy="60" r="13" fill="#4A443E"/><circle cx="' + (64 + i * 36) + '" cy="60" r="' + (5 + (i % 3) * 2) + '" fill="' + ['#D8D8D8', '#C9A13B', '#1A1A1A', '#B8BEC6', '#1F4E8C', '#F5F5F0'][i] + '"/>';
      b += '<path d="M300 78 L380 50 M302 74 L384 58" stroke="#B8BEC6" stroke-width="5" stroke-linecap="round"/>';
      b += '<path d="M960 82 L960 30 L900 22" stroke="#2B2B2B" stroke-width="8" fill="none"/><circle cx="878" cy="28" r="26" fill="#2B2B2B"/><circle cx="878" cy="28" r="19" fill="#BFE3F2" opacity="0.85"/><path d="M866 20 Q872 14 880 14" stroke="#FFF" stroke-width="3" fill="none" opacity="0.7"/>';
      b += '<rect x="920" y="70" width="80" height="14" rx="4" fill="#2B2B2B"/>';
    } else if (id === 'mezat') {
      // Tokmak, katalog ve numaralı pankartlar
      b += '<rect x="60" y="62" width="120" height="22" rx="8" fill="#4A2B17"/><rect x="60" y="56" width="120" height="16" rx="8" fill="#8C5C36"/>';
      b += '<g transform="rotate(-14 200 40)"><rect x="120" y="30" width="190" height="16" rx="8" fill="#9A6236"/><rect x="74" y="4" width="60" height="68" rx="12" fill="#6B3E1E"/><rect x="74" y="18" width="60" height="8" fill="#D9A441"/><rect x="74" y="50" width="60" height="8" fill="#D9A441"/></g>';
      for (let i = 0; i < 3; i++) b += '<rect x="' + (853 + i * 66) + '" y="50" width="10" height="34" rx="4" fill="#8C5C36"/><circle cx="' + (858 + i * 66) + '" cy="34" r="31" fill="#A9763F"/><circle cx="' + (858 + i * 66) + '" cy="34" r="26" fill="#F3E6C4"/><text x="' + (858 + i * 66) + '" y="44" text-anchor="middle" ' + FONT + ' font-size="30" font-weight="bold" fill="#3A2410">' + [7, 12, 21][i] + '</text>';
    } else if (id === 'fabrika') {
      // Kontrol paneli ve kask
      b += '<rect x="50" y="14" width="200" height="68" rx="8" fill="#2A323A"/>';
      for (let i = 0; i < 4; i++) b += '<circle cx="' + (84 + i * 44) + '" cy="40" r="11" fill="' + ['#2ECC71', '#E0A43A', '#E74C3C', '#3498DB'][i] + '"/>';
      b += '<rect x="70" y="60" width="160" height="10" rx="4" fill="#7CE09D" opacity="0.8"/>';
      b += '<path d="M900 82 Q900 20 960 20 Q1020 20 1020 82 Z" fill="#F2C230"/><rect x="888" y="74" width="144" height="10" rx="4" fill="#D9A91F"/><rect x="952" y="18" width="16" height="30" rx="5" fill="#D9A91F"/>';
    } else {
      b += `<rect x="60" y="24" width="120" height="58" rx="6" fill="#2C343C"/>`;
      for (let i = 0; i < 9; i++) b += `<rect x="${72 + (i % 3) * 34}" y="${32 + Math.floor(i / 3) * 16}" width="26" height="11" rx="2" fill="#9AA5B1"/>`;
      b += `<rect x="930" y="10" width="40" height="72" rx="8" fill="#1B222C"/><rect x="944" y="-10" width="6" height="24" fill="#1B222C"/><circle cx="950" cy="40" r="6" fill="#7CE09D"/>`;
    }
    return svg(1080, 300, b, '');
  }

  /** Haritadaki mekân işareti (tabela direği), 150 x 190 */
  function venueMarker(id) {
    const v = VENUES[id] || MARKERS[id];
    let b = `<ellipse cx="75" cy="182" rx="26" ry="7" fill="#000" opacity="0.35"/>`;
    b += `<rect x="70" y="110" width="10" height="72" fill="#4A3A2A"/>`;
    b += `<rect x="13" y="12" width="124" height="112" rx="26" fill="${shade(v.color, -0.35)}"/>`;
    b += `<rect x="13" y="6" width="124" height="112" rx="26" fill="${v.color}" stroke="${shade(v.color, -0.4)}" stroke-width="4"/>`;
    b += `<rect x="25" y="18" width="100" height="88" rx="18" fill="${shade(v.color, -0.2)}"/>`;
    b += `<g transform="translate(39 26) scale(0.56)">${iconBody(v.icon, '#FFFFFF')}</g>`;
    b += `<path d="M30 30 Q44 16 70 14" stroke="#FFFFFF" stroke-width="6" fill="none" opacity="0.35" stroke-linecap="round"/>`;
    return svg(150, 190, b, '');
  }


  /** Saatin üstünde durduğu kadife yastık, 280 x 90 */
  function pillow() {
    const defs = `<radialGradient id="pl" cx="0.5" cy="0.3" r="0.7"><stop offset="0" stop-color="#A63A58"/><stop offset="0.7" stop-color="#5A1A2E"/><stop offset="1" stop-color="#3E1020"/></radialGradient>`;
    return svg(280, 90,
      `<ellipse cx="140" cy="62" rx="134" ry="24" fill="#000" opacity="0.35"/>` +
      `<ellipse cx="140" cy="46" rx="132" ry="38" fill="url(#pl)"/>` +
      `<ellipse cx="128" cy="30" rx="70" ry="10" fill="#FFFFFF" opacity="0.12"/>`, defs);
  }

  // Yaprak takvimin çizgi üstünde duran rakamları (Playfair Display Black, OFL): [genişlik, çizgi], 116 yüksek
  const RAKAM = [
    [109.3, 'M54.7 -115.5Q69 -115.5 79.7 -108.6Q90.4 -101.8 96.3 -88.9Q102.2 -76 102.2 -57.6Q102.2 -39.7 96.2 -26.2Q90.1 -12.8 79.3 -5.3Q68.5 2.2 54.6 2.2Q40.3 2.2 29.6 -4.6Q18.9 -11.5 13 -24.5Q7 -37.4 7 -55.7Q7 -73.6 13.1 -87Q19.2 -100.5 30 -108Q40.8 -115.5 54.7 -115.5ZM54.1 -112.6Q45.8 -112.6 41.6 -98.1Q37.4 -83.5 37.4 -56.3Q37.4 -28.3 42.2 -14.5Q46.9 -0.6 55.2 -0.6Q63.7 -0.6 67.8 -15.2Q71.8 -29.8 71.8 -57Q71.8 -85 67.1 -98.8Q62.4 -112.6 54.1 -112.6Z'],
    [65.9, 'M50.2 -114.9V-14.9Q50.2 -10.4 51.3 -7.9Q52.3 -5.4 54.6 -4.4Q57 -3.4 60.8 -3.4V0Q57.3 -0.2 50.5 -0.4Q43.7 -0.6 36.6 -0.6Q27.8 -0.6 19.2 -0.4Q10.6 -0.2 6.1 0V-3.4Q11.7 -3.4 15 -4.8Q18.4 -6.2 19.9 -9.8Q21.4 -13.3 21.4 -19.7V-89.3Q21.4 -94.9 19.9 -97.5Q18.4 -100.2 14.7 -101Q11 -101.8 4.5 -101.8V-105.1Q22.1 -107 32.7 -109.7Q43.4 -112.3 50.2 -114.9Z'],
    [90.6, 'M42.9 -115.5Q53.8 -115.5 62.4 -112.2Q71 -109 76 -102.6Q81 -96.3 81 -86.9Q81 -78.4 76.7 -71Q72.5 -63.7 65 -56.3Q57.6 -49 48.1 -40.8Q38.6 -32.6 28 -22.4H69.1Q72.8 -22.4 75.8 -24.2Q78.7 -26.1 79.4 -30.9H83Q82.9 -29.1 82.7 -26.6Q82.6 -24 82.6 -21.8Q82.6 -18.1 82.8 -12.1Q83 -6.1 83.7 0H33.3Q22.7 0 16.2 -0.2Q9.6 -0.3 3.4 0V-3.2Q11.4 -9.4 18.6 -16.5Q25.8 -23.5 31.8 -31.4Q37.8 -39.2 42.1 -47.8Q46.4 -56.3 48.7 -65.6Q51 -74.9 51 -85Q51 -96.2 48.4 -101.8Q45.8 -107.5 41.8 -109.6Q37.9 -111.7 33.9 -111.7Q30.9 -111.7 28.2 -110.9Q25.4 -110.1 23.8 -108.6Q29.6 -107 32.2 -102.8Q34.9 -98.6 34.9 -93.9Q34.9 -87.2 30.3 -83.7Q25.8 -80.2 20 -80.2Q13.6 -80.2 10 -84.2Q6.4 -88.2 6.4 -93.6Q6.4 -99 9.6 -102.8Q12.8 -106.6 16.3 -108.8Q21 -111.7 27.5 -113.6Q34.1 -115.5 42.9 -115.5Z'],
    [92.0, 'M44 -115.5Q60.5 -115.5 70.6 -109.5Q80.8 -103.5 80.8 -92.6Q80.8 -85.3 75.9 -79.3Q71 -73.3 62.3 -69Q53.6 -64.8 42.2 -62.4Q54.7 -61.9 64.8 -58.2Q74.9 -54.6 80.9 -47.8Q86.9 -41 86.9 -31.4Q86.9 -23.4 82.7 -17.1Q78.6 -10.9 71.4 -6.6Q64.3 -2.2 55.4 0Q46.6 2.2 37.1 2.2Q29.8 2.2 23.7 1Q17.6 -0.2 13 -2.7Q8.5 -5.4 6.6 -8.8Q4.6 -12.2 4.6 -15.7Q4.6 -21.3 8.5 -25Q12.3 -28.8 19.4 -28.8Q26.1 -28.8 30.4 -25.3Q34.7 -21.8 34.7 -15.8Q34.7 -10.6 31.3 -7.1Q27.8 -3.7 23.2 -2.4Q24.5 -2.1 26.6 -1.7Q28.6 -1.3 32 -1.3Q40.3 -1.3 45.9 -5.4Q51.5 -9.4 54.4 -16.5Q57.3 -23.5 57.3 -32.5Q57.3 -44.2 52.7 -51.9Q48.2 -59.7 39.8 -60.5Q38.2 -59.2 36.6 -58.2Q34.9 -57.1 32.8 -57.1Q31.7 -57.1 30.6 -57.6Q29.6 -58.1 29.6 -59.5Q29.6 -61.3 31.1 -61.9Q32.6 -62.6 35 -62.6Q35.8 -62.6 36.6 -62.5Q37.3 -62.4 38.1 -62.4Q44.6 -67.4 47.8 -73.7Q50.9 -80 50.9 -89.4Q50.9 -100.6 46.6 -106.5Q42.4 -112.3 35.7 -112.3Q33.1 -112.3 30.6 -111.9Q28.2 -111.5 26.4 -110.2Q32 -108.2 34.7 -104.1Q37.4 -100 37.4 -95.5Q37.4 -89 32.9 -85.4Q28.3 -81.8 22.6 -81.8Q16.2 -81.8 12.6 -85.8Q9 -89.8 9 -95.5Q9 -101 11.8 -104.6Q14.7 -108.2 18.9 -110.4Q23 -112.6 29.4 -114.1Q35.8 -115.5 44 -115.5Z'],
    [89.6, 'M67.4 -115.5 67 -110.4 3.8 -24.8 13 -40.3H85.3V-21.6H0.3V-25ZM69.9 -115.5V-17Q69.9 -11.2 70.6 -8.3Q71.4 -5.4 73.4 -4.5Q75.5 -3.5 79.7 -3.2V0Q75.7 -0.3 68.9 -0.4Q62.1 -0.5 54.4 -0.5Q48.5 -0.5 42.7 -0.4Q37 -0.3 33 0V-3.2Q38.4 -3.5 41.2 -4.5Q44 -5.4 45 -8.3Q45.9 -11.2 45.9 -17V-83.5L67.4 -115.5Z'],
    [87.0, 'M73.1 -121.3Q73 -119 72.8 -115.5Q72.6 -112 72.6 -108.8Q72.6 -104.3 72.9 -100.2Q73.1 -96 73.8 -90.9H17.9L14.7 -61Q20.5 -66.1 27.8 -68.2Q35 -70.4 43.7 -70.4Q55.8 -70.4 64.4 -66.1Q73 -61.8 77.5 -53.9Q82.1 -46.1 82.1 -35.7Q82.1 -24.2 76.2 -15.7Q70.2 -7.2 60.1 -2.5Q49.9 2.2 37.1 2.2Q31.7 2.2 25 1.1Q18.2 0 12.8 -3.8Q9.1 -6.6 6.9 -10.4Q4.6 -14.2 4.6 -18.9Q4.6 -25 8.6 -29.2Q12.6 -33.4 19.7 -33.4Q25.6 -33.4 29.4 -30.2Q33.1 -26.9 33.1 -20.3Q33.1 -14.2 29.6 -10.1Q26.1 -5.9 20.3 -3.7Q22.6 -2.4 25.4 -1.7Q28.2 -1 32 -1Q35.8 -1 39.5 -2.2Q43.2 -3.4 46 -6.8Q48.8 -10.2 50.5 -16.8Q52.2 -23.4 52.2 -33.9Q52.2 -43.2 50.1 -50.3Q48 -57.4 43.9 -61.5Q39.8 -65.6 33.4 -65.6Q30.1 -65.6 25.1 -64.2Q20.2 -62.9 14.6 -57.3L11.5 -57.6L17.4 -113.9Q20.6 -113.3 24.6 -113.3H57.6Q63.2 -113.3 65.9 -115Q68.6 -116.8 69.4 -121.3Z'],
    [102.1, 'M61.3 -115.5Q63.2 -115.5 66.9 -115.2Q70.6 -114.9 75 -113.8Q79.5 -112.6 83.5 -110.1Q87.7 -107.5 89.9 -103.9Q92.2 -100.3 92.2 -96Q92.2 -89.9 87.8 -85.8Q83.5 -81.8 76.5 -81.8Q69.6 -81.8 65.8 -85.5Q62.1 -89.3 62.1 -95Q62.1 -100.2 65.2 -104.2Q68.3 -108.2 74.2 -109.9Q71.7 -111.4 68.6 -111.9Q65.6 -112.5 63.2 -112.5Q57.9 -112.5 53.2 -109.7Q48.5 -106.9 44.9 -100.1Q41.3 -93.3 39.2 -81.4Q37.1 -69.4 37.1 -51Q37.1 -36.3 38.4 -26.6Q39.7 -16.8 41.9 -11.2Q44.2 -5.6 46.9 -3.3Q49.6 -1 52.5 -1Q56 -1 59 -4.3Q62.1 -7.7 64 -15.3Q65.9 -22.9 65.9 -35.7Q65.9 -52.3 62.6 -59.6Q59.4 -66.9 53.9 -66.9Q52 -66.9 49.5 -65.9Q47 -65 44.6 -62.7Q42.1 -60.5 40.1 -56.8Q38.1 -53.1 37.1 -47.8L35.2 -46.9Q36.2 -56.5 40.1 -61.8Q44 -67.2 49.7 -69.4Q55.4 -71.7 61.3 -71.7Q70.2 -71.7 78.2 -67.8Q86.1 -63.8 91 -56Q95.8 -48.2 95.8 -36.3Q95.8 -23.5 89.9 -15Q84 -6.4 74.2 -2.1Q64.3 2.2 52.2 2.2Q29.4 2.2 18.3 -11.3Q7.2 -24.8 7.2 -50.9Q7.2 -70.7 13.8 -85.2Q20.5 -99.7 32.6 -107.6Q44.8 -115.5 61.3 -115.5Z'],
    [84.0, 'M85.4 -113.3V-109.9Q77 -98.6 71 -89.6Q65.1 -80.6 61.4 -73Q57.8 -65.3 55.7 -57.8Q53.6 -50.4 52.9 -42.1Q52.2 -33.8 52.3 -23.4Q52.3 -20 52.6 -17Q53 -14.1 53 -10.9Q53 -5.4 49.6 -1.6Q46.2 2.2 38.2 2.2Q30.4 2.2 27.1 -2Q23.8 -6.2 23.8 -11.5Q23.8 -20.2 26.7 -28.9Q29.6 -37.6 34.6 -46.4Q39.7 -55.2 46.1 -63.7Q52.5 -72.2 59.5 -80.3Q66.6 -88.5 73.4 -95.8L71.2 -90.9H19.8Q14.4 -90.9 11.6 -88.4Q8.8 -85.9 8 -79.7H4.3Q4.8 -84.8 4.8 -92.8Q4.8 -95.8 4.6 -101.5Q4.3 -107.2 3.7 -113.3Q9.6 -113.1 16.9 -113Q24.2 -112.8 31.4 -112.8Q38.6 -112.8 44 -112.8Q58.2 -112.8 67.7 -113Q77.1 -113.1 85.4 -113.3Z'],
    [97.3, 'M49.8 -115.5Q60.8 -115.5 69 -112.6Q77.1 -109.6 81.6 -104.5Q86.1 -99.4 86.1 -92.8Q86.1 -85 79.4 -79.4Q72.6 -73.9 60 -68.8L58.7 -71Q60.8 -73.9 61.8 -77.9Q62.9 -81.9 63.3 -85.8Q63.7 -89.6 63.7 -92Q63.7 -101.9 59.7 -107.3Q55.7 -112.6 48.8 -112.6Q43.4 -112.6 40.7 -109.6Q38.1 -106.6 38.1 -101.9Q38.1 -95.5 42 -89.4Q45.9 -83.4 52 -77.6Q58.1 -71.8 65 -66Q71.8 -60.2 77.9 -54.1Q84 -48 87.9 -41.5Q91.8 -35 91.8 -27.7Q91.8 -19 86.2 -12.3Q80.5 -5.6 70.6 -1.7Q60.6 2.2 47.8 2.2Q36.8 2.2 27.2 -0.9Q17.6 -4 11.8 -10.2Q5.9 -16.5 5.9 -25.4Q5.9 -32.8 9.8 -38.3Q13.8 -43.8 20.4 -47.9Q27 -52 35.4 -55L36.6 -52.8Q32.5 -47.8 31 -41.3Q29.6 -34.7 29.6 -28.6Q29.6 -21 31.4 -14.6Q33.1 -8.2 37.3 -4.4Q41.4 -0.6 48.6 -0.6Q54.1 -0.6 57.4 -2.6Q60.8 -4.6 62.3 -8Q63.8 -11.4 63.8 -15.4Q63.8 -22.6 60 -28.6Q56.2 -34.7 50.2 -40.2Q44.3 -45.8 37.5 -51.2Q30.7 -56.6 24.8 -62.3Q18.9 -68 15 -74.5Q11.2 -81 11.2 -88.8Q11.2 -98.2 16.7 -104.2Q22.2 -110.1 31.1 -112.8Q40 -115.5 49.8 -115.5Z'],
    [102.1, 'M50.9 -115.5Q71.5 -115.5 83.2 -101.9Q94.9 -88.3 94.9 -61.6Q94.9 -42.4 88.1 -28Q81.3 -13.6 69.4 -5.7Q57.6 2.2 42.2 2.2Q36.6 2.2 30.6 1.3Q24.6 0.3 18.6 -3.2Q14.9 -5.4 12.4 -9.1Q9.9 -12.8 9.9 -17.1Q9.9 -23.5 14.2 -27.5Q18.6 -31.5 25.6 -31.5Q32.2 -31.5 36.1 -27.9Q40 -24.3 40 -17.6Q40 -13.6 37 -9.4Q34.1 -5.1 27.8 -3.4Q30.6 -1.9 33.5 -1.4Q36.5 -0.8 39 -0.8Q44 -0.8 48.6 -3.5Q53.3 -6.2 57 -12.8Q60.6 -19.4 62.8 -30.6Q65 -41.9 65 -58.9Q65 -75.4 63.7 -85.8Q62.4 -96.3 60.2 -102.1Q58.1 -107.8 55.4 -110.1Q52.8 -112.3 50.1 -112.3Q46.2 -112.3 43 -109Q39.8 -105.6 38 -97.9Q36.2 -90.2 36.2 -77.3Q36.2 -61 39.4 -53.7Q42.7 -46.4 48.2 -46.4Q50.1 -46.4 52.6 -47.5Q55 -48.6 57.5 -51.2Q60 -53.8 62 -58.1Q64 -62.4 65 -68.6L66.9 -69.6Q65.9 -58.9 62.2 -52.8Q58.6 -46.7 52.8 -44.2Q47 -41.6 39.7 -41.6Q31.5 -41.6 23.8 -45.5Q16.2 -49.4 11.2 -57.4Q6.2 -65.3 6.2 -77.1Q6.2 -89.9 12.1 -98.4Q17.9 -106.9 28.1 -111.2Q38.2 -115.5 50.9 -115.5Z'],
  ];
  const DAY_LEAF = [406, 596];

  /** Duvardaki yaprak takvimin mukavvası, ipi ve alttaki yaprak destesi, 500 x 790 (dükkânın adını oyun yazar) */
  function dayBoard() {
    const defs = `<filter id="dbS" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="8"/></filter>
      <linearGradient id="dbB" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8C2C3A"/><stop offset="1" stop-color="#6A1C28"/></linearGradient>
      <radialGradient id="dbN" cx="0.35" cy="0.3" r="0.8"><stop offset="0" stop-color="#F6E1A4"/><stop offset="1" stop-color="#9A7326"/></radialGradient>`;
    let b = `<rect x="34" y="72" width="450" height="700" rx="18" fill="#000" opacity="0.42" filter="url(#dbS)"/>`;
    b += `<rect x="25" y="56" width="450" height="700" rx="18" fill="url(#dbB)" stroke="#4E121C" stroke-width="5"/>`;
    b += `<rect x="36" y="67" width="428" height="678" rx="11" fill="none" stroke="#D9B25A" stroke-width="3"/>`;
    for (const x of [96, 404]) b += `<circle cx="${x}" cy="68" r="6" fill="#3A1018"/>`;
    b += `<path d="M250 20 L96 68 M250 20 L404 68" stroke="#3A261A" stroke-width="5" stroke-linecap="round"/>`;
    b += `<circle cx="250" cy="18" r="12" fill="url(#dbN)" stroke="#6B4E18" stroke-width="2.5"/>`;
    for (const [i, c] of [[3, '#CDBD98'], [2, '#DCCDAB'], [1, '#EADFC3']]) b += `<rect x="${47 + i * 2}" y="${134 + i * 4}" width="${DAY_LEAF[0]}" height="${DAY_LEAF[1]}" rx="4" fill="${c}" stroke="#B5A37C" stroke-width="0.8"/>`;
    return svg(500, 790, b, defs);
  }

  /** Takvimin tek yaprağı: üst kenarı koparma çizgili, 406 x 596 */
  function dayLeaf() {
    const [w, h] = DAY_LEAF, defs = `<linearGradient id="dlS" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7A5A30" stop-opacity="0.26"/><stop offset="0.07" stop-color="#7A5A30" stop-opacity="0"/><stop offset="1" stop-color="#7A5A30" stop-opacity="0.08"/></linearGradient>`;
    let top = `M0 7`;
    for (let x = 0; x < w; x += 14) top += ` L${x + 7} ${x % 28 ? 1 : 3} L${Math.min(w, x + 14)} 7`;
    const d = `${top} L${w} ${h - 4} Q${w} ${h} ${w - 4} ${h} L4 ${h} Q0 ${h} 0 ${h - 4} Z`;
    return svg(w, h, `<path d="${d}" fill="#FBF4E2"/><path d="${d}" fill="url(#dlS)"/>`, defs);
  }

  /** Yaprakları tutan pirinç çıta, 426 x 26 */
  function dayBar() {
    const defs = `<linearGradient id="dyB" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F6E1A4"/><stop offset="0.5" stop-color="#D4AC4E"/><stop offset="1" stop-color="#9A7326"/></linearGradient>`;
    return svg(426, 30, `<rect x="2" y="6" width="422" height="24" rx="6" fill="#000" opacity="0.25"/><rect x="0" y="0" width="426" height="24" rx="6" fill="url(#dyB)"/><rect x="4" y="3" width="418" height="4" rx="2" fill="#FFF" opacity="0.5"/>` +
      [44, 213, 382].map(x => `<circle cx="${x}" cy="12" r="5" fill="#6B4E18"/><circle cx="${x - 1}" cy="11" r="2" fill="#F6E1A4"/>`).join(''), defs);
  }

  /** Takvimin büyük rakamları: 10 hücre yan yana (beyaz, oyun boyar), 1200 x 124 */
  function dayDigits() {
    return svg(1200, 124, RAKAM.map(([w, d], i) => `<path transform="translate(${i * 120 + 60 - w / 2} 119)" d="${d}" fill="#FFF"/>`).join(''), '');
  }

  /** Tahsilat görevlisinin evrak çantası (tezgâhın üstünde durur): koyu deri, pirinç kilitler, sapı. 300 x 230. */
  function briefcase() {
    const defs = `<linearGradient id="bcL" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5A3622"/><stop offset="1" stop-color="#2E1A10"/></linearGradient>
      <linearGradient id="bcB" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F3D886"/><stop offset="1" stop-color="#A8812E"/></linearGradient>`;
    let b = `<ellipse cx="150" cy="214" rx="140" ry="12" fill="#000" opacity="0.35"/>`;
    // sap
    b += `<path d="M112 70 L112 40 Q112 22 130 22 L170 22 Q188 22 188 40 L188 70" fill="none" stroke="#24140C" stroke-width="16" stroke-linecap="round"/>`;
    b += `<path d="M118 60 L118 42 Q118 30 131 30 L169 30 Q182 30 182 42 L182 60" fill="none" stroke="#6B4129" stroke-width="5" stroke-linecap="round"/>`;
    b += `<rect x="100" y="60" width="22" height="20" rx="4" fill="url(#bcB)"/><rect x="178" y="60" width="22" height="20" rx="4" fill="url(#bcB)"/>`;
    // gövde
    b += `<rect x="14" y="72" width="272" height="138" rx="16" fill="url(#bcL)" stroke="#1E110A" stroke-width="3"/>`;
    b += `<path d="M30 80 L270 80" stroke="#8A5A3A" stroke-width="3" opacity="0.6"/>`;
    // kapak çizgisi ve dikiş
    b += `<path d="M14 116 L286 116" stroke="#1E110A" stroke-width="4"/>`;
    b += `<rect x="24" y="82" width="252" height="118" rx="10" fill="none" stroke="#C9A27A" stroke-width="2" stroke-dasharray="6 5" opacity="0.45"/>`;
    // kilitler
    for (const x of [62, 206]) {
      b += `<rect x="${x}" y="104" width="32" height="26" rx="4" fill="url(#bcB)" stroke="#6E5418" stroke-width="2"/>`;
      b += `<rect x="${x + 11}" y="112" width="10" height="10" rx="2" fill="#5A4314"/>`;
    }
    b += `<path d="M24 196 Q150 204 276 196" stroke="#000" stroke-width="3" opacity="0.25" fill="none"/>`;
    return svg(300, 230, b, defs);
  }

  /** Elektrik kesintisinde tezgâha konan gemici feneri. */
  function lantern() {
    const defs = `<linearGradient id="lnM" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#7A2A20"/><stop offset="0.35" stop-color="#D8563F"/><stop offset="0.6" stop-color="#B53F2D"/><stop offset="1" stop-color="#5E1D16"/></linearGradient>
      <linearGradient id="lnB" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#8A6420"/><stop offset="0.4" stop-color="#F6D98A"/><stop offset="1" stop-color="#8A6420"/></linearGradient>
      <radialGradient id="lnG" cx="0.5" cy="0.62" r="0.62"><stop offset="0" stop-color="#FFF6CF"/><stop offset="0.45" stop-color="#FFD67A" stop-opacity="0.92"/><stop offset="1" stop-color="#F29A3A" stop-opacity="0.45"/></radialGradient>
      <linearGradient id="lnF" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFE27A"/><stop offset="0.6" stop-color="#FFB23C"/><stop offset="1" stop-color="#FF7A2A"/></linearGradient>`;
    let b = `<ellipse cx="100" cy="316" rx="86" ry="11" fill="#000" opacity="0.35"/>`;
    // tel sap ve yan borular
    b += `<path d="M34 108 Q26 14 100 12 Q174 14 166 108" fill="none" stroke="#C9C3B4" stroke-width="6" stroke-linecap="round"/>`;
    b += `<rect x="84" y="6" width="32" height="14" rx="7" fill="#5A3A22"/>`;
    b += `<path d="M70 88 Q34 92 34 126 L34 246" fill="none" stroke="url(#lnM)" stroke-width="13"/><path d="M130 88 Q166 92 166 126 L166 246" fill="none" stroke="url(#lnM)" stroke-width="13"/>`;
    // baca
    b += `<path d="M66 100 L76 56 L124 56 L134 100 Z" fill="url(#lnM)" stroke="#4A150F" stroke-width="3"/><rect x="70" y="46" width="60" height="13" rx="6" fill="url(#lnB)"/>`;
    for (const x of [84, 100, 116]) b += `<circle cx="${x}" cy="78" r="5" fill="#2A0C08"/>`;
    // cam ve alev
    b += `<path d="M66 104 Q40 170 68 232 L132 232 Q160 170 134 104 Z" fill="url(#lnG)" stroke="#FFF3D0" stroke-width="3"/>`;
    b += `<path d="M100 146 Q122 180 116 204 Q112 222 100 222 Q88 222 84 204 Q78 180 100 146 Z" fill="url(#lnF)"/><path d="M100 178 Q110 196 107 208 Q104 218 100 218 Q96 218 93 208 Q90 196 100 178 Z" fill="#FFFBE6"/>`;
    b += `<path d="M66 122 Q54 168 68 214" fill="none" stroke="#FFFFFF" stroke-width="6" opacity="0.6" stroke-linecap="round"/>`;
    b += `<path d="M58 168 Q100 180 142 168" fill="none" stroke="#C9C3B4" stroke-width="3.5"/><path d="M61 132 Q100 142 139 132" fill="none" stroke="#C9C3B4" stroke-width="3.5"/>`;
    // yakıt haznesi
    b += `<rect x="60" y="230" width="80" height="16" rx="6" fill="url(#lnB)"/>`;
    b += `<path d="M24 262 Q28 244 60 244 L140 244 Q172 244 176 262 L182 304 Q182 314 170 314 L30 314 Q18 314 18 304 Z" fill="url(#lnM)" stroke="#4A150F" stroke-width="3"/>`;
    b += `<path d="M26 284 Q100 296 174 284" fill="none" stroke="#FFB9A4" stroke-width="3" opacity="0.5"/><circle cx="152" cy="254" r="9" fill="url(#lnB)" stroke="#6E5418" stroke-width="2"/>`;
    return svg(200, 330, b, defs);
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
      case 'sofa':
        return `<rect x="24" y="34" width="80" height="44" rx="12" fill="${c}"/><rect x="10" y="56" width="26" height="44" rx="10" fill="${c}"/><rect x="92" y="56" width="26" height="44" rx="10" fill="${c}"/>` +
          `<rect x="30" y="72" width="68" height="22" rx="6" fill="${c}"/><rect x="34" y="70" width="60" height="6" rx="3" fill="${DARK}" opacity="0.3"/><rect x="16" y="98" width="10" height="16" rx="3" fill="${c}"/><rect x="102" y="98" width="10" height="16" rx="3" fill="${c}"/>`;
      case 'shield':
        return `<path d="M64 10 L108 26 L108 60 Q108 98 64 118 Q20 98 20 60 L20 26 Z" fill="${c}"/><path d="M64 26 L92 36 L92 60 Q92 86 64 100 Z" fill="${DARK}" opacity="0.25"/>`;
      case 'sun': {
        let s = `<circle cx="64" cy="64" r="24" fill="${c}"/>`;
        for (let i = 0; i < 8; i++) s += `<rect x="60" y="10" width="8" height="20" rx="4" fill="${c}" transform="rotate(${i * 45} 64 64)"/>`;
        return s;
      }
      case 'bulb':
        return `<path d="M64 8 A42 42 0 0 0 40 84 Q48 90 48 98 L80 98 Q80 90 88 84 A42 42 0 0 0 64 8 Z" fill="${c}"/>` +
          `<rect x="48" y="102" width="32" height="8" rx="4" fill="${c}"/><rect x="54" y="113" width="20" height="8" rx="4" fill="${c}"/>` +
          `<path d="M70 30 L50 58 L63 58 L56 82 L80 50 L66 50 Z" fill="${DARK}" opacity="0.8"/>`;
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
      case 'arrowleft':
        return `<path d="M14 64 L62 20 L62 48 L112 48 L112 80 L62 80 L62 108 Z" fill="${c}"/>`;
      case 'swap':
        return `<path d="M16 34 L84 34 L84 18 L116 44 L84 70 L84 54 L16 54 Z" fill="${c}"/><path d="M112 74 L44 74 L44 58 L12 84 L44 110 L44 94 L112 94 Z" fill="${c}"/>`;
      case 'arrowdown':
        return `<path d="M64 114 L108 66 L80 66 L80 16 L48 16 L48 66 L20 66 Z" fill="${c}"/>`;
      case 'warning':
        return `<path d="M64 12 L120 110 Q122 116 116 116 L12 116 Q6 116 8 110 Z" fill="${c}"/><rect x="58" y="44" width="12" height="40" rx="6" fill="${DARK}"/><circle cx="64" cy="98" r="7" fill="${DARK}"/>`;
      case 'info':
        return `<circle cx="64" cy="64" r="52" fill="${c}"/><rect x="57" y="54" width="14" height="44" rx="6" fill="${DARK}"/><circle cx="64" cy="36" r="8" fill="${DARK}"/>`;
      case 'watch':
        return `<rect x="46" y="8" width="36" height="30" rx="6" fill="${c}"/><rect x="46" y="90" width="36" height="30" rx="6" fill="${c}"/>` +
          `<circle cx="64" cy="64" r="34" fill="${c}"/><circle cx="64" cy="64" r="24" fill="${DARK}" opacity="0.75"/><path d="M64 64 L64 48 M64 64 L76 70" stroke="${c}" stroke-width="5" stroke-linecap="round"/>`;
      case 'phone':
        return `<rect x="34" y="8" width="60" height="112" rx="14" fill="${c}"/><rect x="42" y="22" width="44" height="78" rx="4" fill="${DARK}" opacity="0.75"/><rect x="54" y="13" width="20" height="4" rx="2" fill="${DARK}" opacity="0.6"/><circle cx="64" cy="110" r="5" fill="${DARK}" opacity="0.6"/>`;
      case 'heart':
        return `<path d="M64 112 Q14 76 14 44 Q14 18 40 18 Q56 18 64 34 Q72 18 88 18 Q114 18 114 44 Q114 76 64 112 Z" fill="${c}"/>`;
      case 'bank':
        return `<path d="M64 10 L116 38 L12 38 Z" fill="${c}"/><rect x="14" y="42" width="100" height="8" fill="${c}"/>` +
          [22, 46, 74, 98].map(x => `<rect x="${x}" y="54" width="10" height="46" fill="${c}"/>`).join('') +
          `<rect x="10" y="102" width="108" height="16" rx="3" fill="${c}"/>`;
      case 'gavel':
        return `<g transform="rotate(-40 64 64)"><rect x="30" y="18" width="56" height="30" rx="7" fill="${c}"/><rect x="24" y="14" width="10" height="38" rx="4" fill="${c}"/><rect x="82" y="14" width="10" height="38" rx="4" fill="${c}"/>` +
          `<rect x="52" y="46" width="12" height="62" rx="5" fill="${c}"/></g><rect x="62" y="104" width="56" height="14" rx="5" fill="${c}"/>`;
      case 'wrench':
        return `<path d="M88 14 Q70 14 64 30 Q60 42 66 52 L18 100 Q12 108 20 116 Q28 122 36 114 L84 66 Q96 72 106 66 Q118 58 116 40 L100 54 L86 48 L82 32 Z" fill="${c}"/>`;
      case 'camera':
        return `<path d="M14 42 Q14 32 24 32 L42 32 L50 18 L78 18 L86 32 L104 32 Q114 32 114 42 L114 102 Q114 112 104 112 L24 112 Q14 112 14 102 Z" fill="${c}"/>` +
          `<circle cx="64" cy="70" r="26" fill="${DARK}" opacity="0.8"/><circle cx="64" cy="70" r="16" fill="${c}"/><circle cx="98" cy="46" r="5" fill="${DARK}" opacity="0.6"/>`;
      case 'clock':
        return `<circle cx="64" cy="64" r="50" fill="none" stroke="${c}" stroke-width="12"/><path d="M64 34 L64 66 L86 78" stroke="${c}" stroke-width="10" fill="none" stroke-linecap="round" stroke-linejoin="round"/>`;
      case 'home':
        return `<path d="M64 14 L118 60 L102 60 L102 114 L74 114 L74 82 L54 82 L54 114 L26 114 L26 60 L10 60 Z" fill="${c}"/>`;
      case 'car': // yandan araba: gövde, kabin, iki teker
        return `<path d="M8 86 L8 66 Q8 58 18 56 L34 54 L48 32 Q52 26 60 26 L86 26 Q94 26 98 32 L110 54 Q120 56 120 66 L120 86 Z" fill="${c}"/>` +
          `<path d="M44 52 L54 36 L70 36 L70 52 Z M78 36 L90 36 L98 52 L78 52 Z" fill="${DARK}" opacity="0.55"/>` +
          `<circle cx="34" cy="90" r="16" fill="${c}" stroke="${DARK}" stroke-width="6" stroke-opacity="0.5"/><circle cx="94" cy="90" r="16" fill="${c}" stroke="${DARK}" stroke-width="6" stroke-opacity="0.5"/>` +
          `<circle cx="34" cy="90" r="5" fill="${DARK}" opacity="0.5"/><circle cx="94" cy="90" r="5" fill="${DARK}" opacity="0.5"/>`;
      case 'cloud':
        return '<path d="M34 98 Q8 98 8 74 Q8 50 34 50 Q40 22 68 22 Q94 22 100 48 Q122 50 122 74 Q122 98 96 98 Z" fill="' + c + '"/>';
      case 'rain':
        return '<path d="M30 74 Q8 74 8 54 Q8 34 30 34 Q36 10 62 10 Q86 10 92 32 Q116 34 116 54 Q116 74 94 74 Z" fill="' + c + '"/>' +
          [[36, 86], [64, 90], [92, 86], [50, 106], [78, 108]].map(([x, y]) => '<path d="M' + x + ' ' + y + ' l-7 14" stroke="' + c + '" stroke-width="8" stroke-linecap="round"/>').join('');
      case 'snow': {
        let s = '';
        for (let i = 0; i < 3; i++) s += '<g transform="rotate(' + (i * 60) + ' 64 64)"><path d="M64 12 L64 116" stroke="' + c + '" stroke-width="10" stroke-linecap="round"/>' +
          '<path d="M50 22 L64 36 L78 22 M50 106 L64 92 L78 106" stroke="' + c + '" stroke-width="8" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>';
        return s + '<circle cx="64" cy="64" r="13" fill="' + c + '"/>';
      }
      case 'gift':
        return '<rect x="20" y="58" width="88" height="58" rx="6" fill="' + c + '"/><rect x="12" y="40" width="104" height="22" rx="5" fill="' + c + '"/>' +
          '<rect x="56" y="40" width="16" height="76" fill="' + DARK + '" opacity="0.35"/><rect x="20" y="62" width="88" height="6" fill="' + DARK + '" opacity="0.25"/>' +
          '<ellipse cx="46" cy="26" rx="20" ry="11" transform="rotate(24 46 26)" fill="' + c + '"/><ellipse cx="82" cy="26" rx="20" ry="11" transform="rotate(-24 82 26)" fill="' + c + '"/>' +
          '<ellipse cx="46" cy="26" rx="9" ry="4" transform="rotate(24 46 26)" fill="' + DARK + '" opacity="0.3"/><ellipse cx="82" cy="26" rx="9" ry="4" transform="rotate(-24 82 26)" fill="' + DARK + '" opacity="0.3"/>' +
          '<circle cx="64" cy="36" r="8" fill="' + c + '"/>';
      case 'trophy':
        return '<path d="M34 12 L94 12 L94 46 Q94 82 64 86 Q34 82 34 46 Z" fill="' + c + '"/>' +
          '<path d="M34 22 L20 22 Q12 22 12 32 Q14 56 38 62 M94 22 L108 22 Q116 22 116 32 Q114 56 90 62" stroke="' + c + '" stroke-width="8" fill="none" stroke-linecap="round"/>' +
          '<rect x="56" y="84" width="16" height="16" fill="' + c + '"/><rect x="38" y="98" width="52" height="10" rx="3" fill="' + c + '"/><rect x="28" y="106" width="72" height="14" rx="4" fill="' + c + '"/>' +
          '<path d="M50 24 L50 50" stroke="' + DARK + '" stroke-width="6" opacity="0.25" stroke-linecap="round"/><path d="M64 34 l5 10 l11 1 l-8 7 l3 11 l-11 -6 l-11 6 l3 -11 l-8 -7 l11 -1 Z" fill="' + DARK + '" opacity="0.3"/>';
      case 'mask':
        return '<path d="M8 54 Q10 34 34 34 Q52 34 64 44 Q76 34 94 34 Q118 34 120 54 Q122 82 96 88 Q78 90 64 74 Q50 90 32 88 Q6 82 8 54 Z" fill="' + c + '"/>' +
          '<ellipse cx="38" cy="60" rx="15" ry="10" fill="' + DARK + '"/><ellipse cx="90" cy="60" rx="15" ry="10" fill="' + DARK + '"/>' +
          '<path d="M10 56 Q0 68 6 84 M118 56 Q128 68 122 84" stroke="' + c + '" stroke-width="5" fill="none" stroke-linecap="round"/>';
      case 'crown':
        return '<path d="M16 98 L10 38 L40 64 L64 24 L88 64 L118 38 L112 98 Z" fill="' + c + '"/><rect x="14" y="100" width="100" height="16" rx="5" fill="' + c + '"/>' +
          '<circle cx="10" cy="34" r="8" fill="' + c + '"/><circle cx="64" cy="20" r="9" fill="' + c + '"/><circle cx="118" cy="34" r="8" fill="' + c + '"/>' +
          '<circle cx="64" cy="78" r="8" fill="' + DARK + '" opacity="0.35"/><circle cx="38" cy="84" r="6" fill="' + DARK + '" opacity="0.35"/><circle cx="90" cy="84" r="6" fill="' + DARK + '" opacity="0.35"/>';
      case 'doc': // garanti belgesi: köşesi kıvrık kâğıt, satırlar ve mühür
        return `<path d="M26 10 L84 10 L106 32 L106 118 L26 118 Z" fill="${c}"/><path d="M84 10 L84 32 L106 32 Z" fill="${DARK}" opacity="0.35"/>` +
          `<rect x="40" y="44" width="50" height="8" rx="4" fill="${DARK}" opacity="0.55"/><rect x="40" y="62" width="50" height="8" rx="4" fill="${DARK}" opacity="0.55"/>` +
          `<rect x="40" y="80" width="30" height="8" rx="4" fill="${DARK}" opacity="0.55"/><circle cx="86" cy="98" r="12" fill="${DARK}" opacity="0.55"/>`;
      case 'museum': // sütunlu bina
        return `<path d="M64 8 L120 38 L8 38 Z" fill="${c}"/><rect x="12" y="42" width="104" height="10" fill="${c}"/>` +
          `<rect x="20" y="56" width="14" height="44" fill="${c}"/><rect x="45" y="56" width="14" height="44" fill="${c}"/>` +
          `<rect x="70" y="56" width="14" height="44" fill="${c}"/><rect x="95" y="56" width="14" height="44" fill="${c}"/>` +
          `<rect x="8" y="104" width="112" height="14" rx="3" fill="${c}"/>`;
      case 'music': // iki bağlı sekizlik nota
        return `<path d="M44 26 L112 12 L112 30 L44 44 Z" fill="${c}"/><rect x="44" y="26" width="10" height="70" fill="${c}"/><rect x="102" y="12" width="10" height="72" fill="${c}"/>` +
          `<ellipse cx="34" cy="98" rx="20" ry="15" fill="${c}"/><ellipse cx="92" cy="86" rx="20" ry="15" fill="${c}"/>`;
      case 'gear': { // ayarlar: sekiz dişli çark
        let s = '';
        for (let i = 0; i < 8; i++) s += `<rect x="54" y="6" width="20" height="28" rx="5" fill="${c}" transform="rotate(${i * 45} 64 64)"/>`;
        return s + `<circle cx="64" cy="64" r="40" fill="${c}"/><circle cx="64" cy="64" r="17" fill="${DARK}" opacity="0.85"/>`;
      }
      case 'play': // oynat / dükkâna gir
        return `<path d="M40 22 L104 64 L40 106 Z" fill="${c}" stroke="${c}" stroke-width="12" stroke-linejoin="round"/>`;
      case 'tent': {
        let s = '<path d="M64 16 L118 70 L10 70 Z" fill="' + c + '"/><rect x="20" y="70" width="88" height="46" fill="' + c + '" opacity="0.85"/>';
        for (let i = 0; i < 5; i++) s += '<path d="M' + (10 + i * 21.6).toFixed(1) + ' 70 q10.8 13 21.6 0 Z" fill="' + c + '"/>';
        s += '<path d="M64 16 L44 70 M64 16 L84 70" stroke="' + DARK + '" stroke-width="5" opacity="0.3"/>';
        s += '<path d="M50 116 L64 86 L78 116 Z" fill="' + DARK + '" opacity="0.6"/>';
        s += '<path d="M64 18 L64 2" stroke="' + c + '" stroke-width="4"/><path d="M66 2 L86 8 L66 14 Z" fill="' + c + '"/>';
        return s;
      }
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
  // Öğretici el: işaret parmağı yukarıda, parmak ucu (104, 16) noktasında (Unity'de pivot 0.406, 0.938).
  function tutHand() {
    const defs = `<linearGradient id="h" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="1" stop-color="#E4DDD2"/></linearGradient>` +
      `<linearGradient id="c" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F7D468"/><stop offset="1" stop-color="#C9962A"/></linearGradient>`;
    const hand = 'M84 128 L84 36 Q84 14 104 14 Q124 14 124 36 L124 100 Q126 86 140 86 Q156 86 157 102 Q162 92 172 94 Q186 97 186 114 ' +
      'Q194 108 200 114 Q210 122 206 142 L200 180 Q194 208 164 214 L118 214 Q92 210 80 190 L56 156 Q46 140 60 132 Q72 126 84 140 Z';
    return svg(256, 256,
      `<path d="${hand}" transform="translate(7 9)" fill="#000" opacity="0.32"/>` +
      `<path d="${hand}" fill="url(#h)" stroke="#2A1E14" stroke-width="8" stroke-linejoin="round"/>` +
      `<path d="M124 100 L124 136 M157 102 Q159 118 156 130 M186 114 Q187 126 184 136 M84 140 Q96 156 112 160" fill="none" stroke="#2A1E14" stroke-width="6" stroke-linecap="round" opacity="0.75"/>` +
      `<path d="M96 30 Q98 22 106 21" fill="none" stroke="#FFFFFF" stroke-width="6" stroke-linecap="round" opacity="0.9"/>` +
      `<rect x="100" y="200" width="108" height="44" rx="12" transform="rotate(-6 154 222)" fill="url(#c)" stroke="#2A1E14" stroke-width="8"/>` +
      `<path d="M112 214 L196 205" stroke="#FFF3C4" stroke-width="5" stroke-linecap="round" opacity="0.7"/>`, defs);
  }


  // ------------------------------------------------------------------
  //  Saat kusurları: saat çiziminin (400 x 560) üstüne binen katmanlar
  // ------------------------------------------------------------------
  function seeded(n) { let x = n; return () => { x = (x * 16807) % 2147483647; return (x - 1) / 2147483646; }; }

  function defectOverlay(kind) {
    const r = seeded({ dirt: 11, scratch: 23, strap: 37, crack: 51 }[kind]);
    let b = '';
    if (kind === 'dirt') {
      // Kahverengi lekeler, toz ve parmak izi
      for (let i = 0; i < 14; i++) {
        const a = r() * Math.PI * 2, d = r() * 125, x = 200 + d * Math.cos(a), y = 280 + d * Math.sin(a);
        b += `<ellipse cx="${x.toFixed(0)}" cy="${y.toFixed(0)}" rx="${(10 + r() * 26).toFixed(0)}" ry="${(7 + r() * 18).toFixed(0)}" fill="#5A4026" opacity="${(0.3 + r() * 0.25).toFixed(2)}" transform="rotate(${(r() * 180).toFixed(0)} ${x.toFixed(0)} ${y.toFixed(0)})"/>`;
      }
      for (let i = 0; i < 70; i++) {
        const a = r() * Math.PI * 2, d = r() * 140;
        b += `<circle cx="${(200 + d * Math.cos(a)).toFixed(0)}" cy="${(280 + d * Math.sin(a)).toFixed(0)}" r="${(1.5 + r() * 3).toFixed(1)}" fill="#3E2C1A" opacity="0.45"/>`;
      }
      for (let i = 0; i < 6; i++) b += `<ellipse cx="236" cy="236" rx="${14 + i * 7}" ry="${18 + i * 8}" fill="none" stroke="#6B5236" stroke-width="2" opacity="0.22"/>`;
      for (const [y0, y1] of [[10, 170], [390, 550]])
        for (let i = 0; i < 8; i++) b += `<ellipse cx="${(160 + r() * 80).toFixed(0)}" cy="${(y0 + r() * (y1 - y0)).toFixed(0)}" rx="${(8 + r() * 14).toFixed(0)}" ry="${(5 + r() * 9).toFixed(0)}" fill="#4A3420" opacity="0.28"/>`;
    } else if (kind === 'scratch') {
      // Camda ve kasada ince çizikler
      for (let i = 0; i < 16; i++) {
        const a = r() * Math.PI * 2, d = r() * 110, x = 200 + d * Math.cos(a), y = 280 + d * Math.sin(a);
        const len = 30 + r() * 80, t = r() * Math.PI;
        const x2 = x + len * Math.cos(t), y2 = y + len * Math.sin(t);
        b += `<path d="M${x.toFixed(0)} ${y.toFixed(0)} Q${((x + x2) / 2 + 8).toFixed(0)} ${((y + y2) / 2 - 6).toFixed(0)} ${x2.toFixed(0)} ${y2.toFixed(0)}" stroke="#FFFFFF" stroke-width="${(2.4 + r() * 2.2).toFixed(1)}" opacity="${(0.65 + r() * 0.3).toFixed(2)}" fill="none" stroke-linecap="round"/>`;
      }
      for (let i = 0; i < 10; i++) {
        const a = r() * Math.PI * 2;
        b += `<path d="M${(200 + 132 * Math.cos(a)).toFixed(0)} ${(280 + 132 * Math.sin(a)).toFixed(0)} l${(r() * 18 - 9).toFixed(0)} ${(r() * 18 - 9).toFixed(0)}" stroke="#2A2A2A" stroke-width="2.5" opacity="0.55" stroke-linecap="round"/>`;
      }
    } else if (kind === 'strap') {
      // Yıpranmış, çatlamış kayış (üst ve alt)
      for (const [y0, y1] of [[6, 168], [392, 554]]) {
        for (let i = 0; i < 9; i++) {
          const y = y0 + 10 + i * (y1 - y0 - 20) / 8;
          b += `<path d="M152 ${y.toFixed(0)} q12 ${(r() * 8 - 4).toFixed(0)} 24 0 t24 0 t24 0 t24 0" stroke="#1A120A" stroke-width="2.5" opacity="0.45" fill="none"/>`;
        }
        for (let i = 0; i < 5; i++) b += `<ellipse cx="${(158 + r() * 84).toFixed(0)}" cy="${(y0 + r() * (y1 - y0)).toFixed(0)}" rx="${(10 + r() * 14).toFixed(0)}" ry="${(6 + r() * 10).toFixed(0)}" fill="#D8CBB0" opacity="0.3"/>`;
      }
      // Alt kayışta yırtık
      b += `<path d="M146 500 L172 492 L162 506 L190 498 L178 512 L146 514 Z" fill="#14100C" opacity="0.85"/>`;
      b += `<path d="M254 470 L232 476 L244 482 L226 490 L254 494 Z" fill="#14100C" opacity="0.8"/>`;
    } else {
      // Bozuk: çatlak cam, durmuş akrep-yelkovan
      const cx = 238, cy = 246;
      for (let i = 0; i < 8; i++) {
        const t = i * Math.PI / 4 + r() * 0.5;
        let x = cx, y = cy, d = `M${cx} ${cy}`;
        const n = 3 + Math.floor(r() * 2);
        for (let k = 0; k < n; k++) {
          const step = 22 + r() * 22, tt = t + (r() - 0.5) * 0.6;
          x += step * Math.cos(tt); y += step * Math.sin(tt);
          if ((x - 200) * (x - 200) + (y - 280) * (y - 280) > 112 * 112) break;
          d += ` L${x.toFixed(0)} ${y.toFixed(0)}`;
        }
        b += `<path d="${d}" stroke="#111111" stroke-width="4" opacity="0.6" fill="none" stroke-linejoin="round"/>`;
        b += `<path d="${d}" stroke="#FFFFFF" stroke-width="1.6" opacity="0.9" fill="none" stroke-linejoin="round" transform="translate(1.5 -1.5)"/>`;
      }
      for (const rr of [18, 40]) b += `<circle cx="${cx}" cy="${cy}" r="${rr}" fill="none" stroke="#FFFFFF" stroke-width="1.5" opacity="0.55" stroke-dasharray="9 7"/>`;
      b += `<circle cx="${cx}" cy="${cy}" r="6" fill="#FFFFFF" opacity="0.7"/>`;
      b += `<circle cx="200" cy="280" r="114" fill="#2A2A30" opacity="0.18"/>`;
    }
    return svg(400, 560, b, '');
  }

  // ------------------------------------------------------------------
  //  Üretilecek dosyaların listesi (build.js kullanır)
  // ------------------------------------------------------------------
  const TINTED_ICONS = ['menu', 'shop', 'cabinet', 'truck', 'hammer', 'map', 'check', 'x', 'chat', 'lock', 'people', 'search',
    'flag', 'tag', 'plus', 'minus', 'shield', 'sun', 'moon', 'bulb', 'megaphone', 'sparkle', 'key', 'box', 'arrowup', 'arrowdown',
    'warning', 'info', 'watch', 'sofa', 'arrowleft', 'swap',
    'phone', 'heart', 'bank', 'gavel', 'wrench', 'camera', 'clock', 'home',
    'cloud', 'rain', 'snow', 'gift', 'trophy', 'mask', 'crown', 'tent', 'doc', 'museum', 'music', 'gear', 'play', 'car'];

  function jobs(catalog) {
    const J = [];
    const add = (file, fn, args, w, h, opt) => J.push(Object.assign({ file, fn, args, w, h, scale: 1, trim: false }, opt || {}));
    // Uzun ekranlar için 2340 yüksek; Unity alttan hizalar, üstü kırpılır. Her semtin kendi dükkân içi var.
    for (const id of Object.keys(THEMES)) add('Shop/background_' + id, 'shopBackground', [2340, id], 1080, 2340);
    add('Shop/counter', 'counter', [], 1080, 260);
    add('Shop/counter_glass', 'counterGlass', [], 1080, 260);
    for (const id of Object.keys(FURNITURE_SLOTS)) {
      const s = FURNITURE_SLOTS[id];
      add('Furniture/' + id, 'furniture', [id], s[2], s[3]);
    }
    add('Shop/pillow', 'pillow', [], 280, 90);
    add('Shop/takvim', 'dayBoard', [], 500, 790, { scale: 1.25 });
    add('Shop/takvim_yaprak', 'dayLeaf', [], 406, 596);
    add('Shop/takvim_cita', 'dayBar', [], 426, 30, { scale: 1.25 });
    add('Shop/takvim_rakam', 'dayDigits', [], 1200, 124);
    add('Shop/briefcase', 'briefcase', [], 300, 230);
    add('Shop/lantern', 'lantern', [], 200, 330);
    for (const m of catalog) add('Watches/' + m.id, 'watch', [m], 400, 560);
    for (const k of ['dirt', 'scratch', 'strap', 'crack']) add('Watches/fx_' + k, 'defectOverlay', [k], 400, 560);
    for (const p of customerParts()) add('Customer/' + p.name, 'customerPart', [p.name], 600, 720, { scale: 1.2, trim: true, tint: p.tint });
    add('Map/istanbul', 'istanbulMap', [], 1080, 1160);
    for (const id of Object.keys(VENUES)) {
      add('Map/venue_' + id, 'venueMarker', [id], 150, 190);
      // Toptancı, reklam ajansı ve güvenlik oyunda canlı çizilir (Core/Mini); mobilyacının resmi sadece kısa filmde durur
      if (id === 'toptanci' || id === 'reklam' || id === 'guvenlik') continue;
      add('Venues/' + id, 'venueBackground', [id], 1080, 1300);
      if (id !== 'mobilyaci') add('Venues/' + id + '_counter', 'venueCounter', [id], 1080, 300);
    }
    for (const id of Object.keys(MARKERS)) add('Map/venue_' + id, 'venueMarker', [id], 150, 190);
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
    add('UI/hand', 'tutHand', [], 256, 256);
    return J;
  }

  global.Art = {
    customerParts, customerPart, watch, shopBackground, counter, counterGlass, furniture, FURNITURE_SLOTS, FURNITURE_ART, THEMES, venueMarker, venueBackground, venueCounter, VENUES, pillow, dayBoard, dayLeaf, dayBar, dayDigits, briefcase, lantern,
    cabCrown, cabFrame, cabVelvet, cabSpot, cabShelf, cabBase, cabGlass,
    istanbulMap, pin, icon, iconBody, moodFace, knob, bubbleTail, dashed, softShadow, glow, zigzag, tutHand,
    defectOverlay,
    jobs, EXPRESSIONS, shade, lum,
  };
})(typeof window !== 'undefined' ? window : globalThis);
