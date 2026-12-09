// Giriş ekranının (ana menü) başlığı: "Saat Dükkanı", Cormorant Garamond yazı tipiyle, krem renginde.
// art.js'ten sonra yüklenir ve window.Art'a eklenir. Ekranın geri kalanı (zemin, çizgi, düğmeler) Unity'de
// koddan kurulur: Assets/Scripts/Views/Screens/MenuScreen.cs.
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

  Object.assign(Art, { menuTitle });
  const baseJobs = Art.jobs;
  Art.jobs = catalog => baseJobs(catalog).concat([
    { file: 'Menu/title', fn: 'menuTitle', args: [], w: W, h: H, scale: 2, trim: false },
  ]);
})(typeof window !== 'undefined' ? window : globalThis);
