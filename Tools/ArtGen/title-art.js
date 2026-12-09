// Giriş ekranının (ana menü) çizimleri: başlık ("Saat Dükkanı", Cormorant Garamond yazı tipiyle, krem renginde) ve
// düğmelerin zemini olan kâğıt fiyat etiketleri (büyük: Dükkâna gir, küçük: Başarımlar/Koleksiyon/Ayarlar).
// art.js'ten sonra yüklenir ve window.Art'a eklenir. Ekranın geri kalanı (arkadaki dükkân, tezgâh, saatler, etiketlerin
// yazısı ve ikonu) Unity'de koddan kurulur: Assets/Scripts/Views/Screens/MenuScreen.cs.
//
// Yazı tipi Tools/ArtGen/fonts/ klasöründedir (SIL Open Font License 1.1, bkz. OFL-CormorantGaramond.txt).
// SVG resim olarak çizildiği için yazı tipi dosyası data: adresiyle SVG'nin içine gömülür; build.js dosyaları
// window.ART_FONTS'a koyar.
(function (global) {
  'use strict';
  const Art = global.Art;

  const TITLE = 'Saat Dükkanı';
  const COLOR = '#ECE3CF';  // MenuScreen.Cream ile aynı
  const W = 1000, H = 240;  // ekrandaki boyutu; PNG iki katı çözünürlükte üretilir

  function fontFaces() {
    const fonts = global.ART_FONTS || {};
    const face = (file, range) => fonts[file]
      ? `@font-face{font-family:'MenuTitle';font-weight:500;unicode-range:${range};` +
        `src:url(data:font/woff2;base64,${fonts[file]}) format('woff2');}`
      : '';
    return face('cormorant-garamond-latin-500-normal', 'U+0000-00FF') +
      face('cormorant-garamond-latin-ext-500-normal', 'U+0100-024F');
  }

  /** Oyunun adı, ortalanmış. 1000 x 240. */
  function menuTitle() {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}">` +
      `<style>${fontFaces()}</style>` +
      `<text x="${W / 2}" y="176" text-anchor="middle" font-family="MenuTitle, 'Liberation Serif', serif" ` +
      `font-weight="500" font-size="168" letter-spacing="2" fill="${COLOR}">${TITLE}</text></svg>`;
  }

  // Etiketin gövdesi çizimin ortasındadır; çevresinde gölge için boşluk bırakılır (MenuScreen.TagPadX/TagPadY ile aynı).
  const PAD_X = 24, PAD_Y = 40;

  /**
   * Kâğıt fiyat etiketi: sol ucu sivri (ipe asılan delik orada), sağ köşeleri hafif yuvarlak, krem kâğıt, içte kesik
   * çizgili kenar, altta yumuşak gölge. w x h gövdenin boyutu; çizim (w + 2*PAD_X) x (h + 2*PAD_Y).
   */
  function priceTag(w, h, hole) {
    const n = Math.round(h * 0.32), r = 10, i = 7;
    const body = (x, y, bw, bh, nn, rr) =>
      `M${x + nn},${y} H${x + bw - rr} Q${x + bw},${y} ${x + bw},${y + rr} V${y + bh - rr} ` +
      `Q${x + bw},${y + bh} ${x + bw - rr},${y + bh} H${x + nn} L${x},${y + bh / 2} Z`;
    const cw = w + PAD_X * 2, ch = h + PAD_Y * 2;
    const hx = PAD_X + n * 0.55, hy = PAD_Y + h / 2;
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${cw} ${ch}" width="${cw}" height="${ch}">` +
      '<defs><linearGradient id="paper" x1="0" y1="0" x2="0" y2="1">' +
      '<stop offset="0" stop-color="#FBF4E3"/><stop offset="1" stop-color="#EADFC4"/></linearGradient>' +
      '<filter id="drop" x="-10%" y="-30%" width="120%" height="170%">' +
      '<feDropShadow dx="0" dy="10" stdDeviation="8" flood-color="#000" flood-opacity="0.42"/></filter></defs>' +
      `<path d="${body(PAD_X, PAD_Y, w, h, n, r)}" fill="url(#paper)" filter="url(#drop)"/>` +
      // üst kenarda ince ışık, alt kenarda hafif koyuluk (kâğıt kalınlığı)
      `<path d="M${PAD_X + n},${PAD_Y + 1.5} H${PAD_X + w - r}" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2"/>` +
      `<path d="M${PAD_X + n},${PAD_Y + h - 1.5} H${PAD_X + w - r}" stroke="#B8A57E" stroke-opacity="0.55" stroke-width="3"/>` +
      // içte kesik çizgi: üst, sağ ve alt kenar boyunca (sivri uçta delik olduğu için orada yok)
      `<path d="M${PAD_X + n + 4},${PAD_Y + i} H${PAD_X + w - i - r + 3} Q${PAD_X + w - i},${PAD_Y + i} ${PAD_X + w - i},${PAD_Y + i + r - 3} ` +
      `V${PAD_Y + h - i - r + 3} Q${PAD_X + w - i},${PAD_Y + h - i} ${PAD_X + w - i - r + 3},${PAD_Y + h - i} H${PAD_X + n + 4}" fill="none" ` +
      'stroke="#7A6E5E" stroke-opacity="0.45" stroke-width="2" stroke-dasharray="8 6"/>' +
      `<circle cx="${hx}" cy="${hy}" r="${hole}" fill="#2A1D12" stroke="#C9A24A" stroke-width="4"/>` +
      `<circle cx="${hx}" cy="${hy}" r="${hole + 2}" fill="none" stroke="#8E6A26" stroke-opacity="0.6" stroke-width="1"/>` +
      '</svg>';
  }

  Object.assign(Art, { menuTitle, priceTag });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat([
    { file: 'Menu/title', fn: 'menuTitle', args: [], w: W, h: H, scale: 2, trim: false },
    { file: 'Menu/tag_big', fn: 'priceTag', args: [800, 160, 13], w: 800 + PAD_X * 2, h: 160 + PAD_Y * 2, scale: 2, trim: false },
    { file: 'Menu/tag_small', fn: 'priceTag', args: [276, 104, 9], w: 276 + PAD_X * 2, h: 104 + PAD_Y * 2, scale: 2, trim: false },
  ]);
})(typeof window !== 'undefined' ? window : globalThis);
