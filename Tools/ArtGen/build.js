#!/usr/bin/env node
// Saat Dükkanı çizimlerini (art.js) PNG'ye çevirip Unity projesine yazar.
//
//   node Tools/ArtGen/build.js
//
// Sadece bazılarını üretmek için (ör. yeni ikonlar): ARTGEN_ONLY=Icons/gear,Icons/play node Tools/ArtGen/build.js
//
// Gerekenler: Node 18+ ve Playwright (Chromium). Oyunu oynamak için GEREKMEZ; sadece çizimleri
// değiştirdiğinde ya da kataloğa yeni saat eklediğinde çalıştırılır. Saat listesi catalog.json'dan gelir:
//   dotnet run --project Tests/CoreTests -- catalog > Tools/ArtGen/catalog.json
//
// Üretilenler:
//   Assets/Resources/Art/**.png      (+ sprite ayarlı .meta dosyaları)
//   Assets/Scripts/Views/ArtManifest.cs  (müşteri parçalarının yerleri ve renk kanalları)
'use strict';
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');

const ROOT = path.resolve(__dirname, '..', '..');
const ART_DIR = 'Assets/Resources/Art';
const MANIFEST = 'Assets/Scripts/Views/ArtManifest.cs';
const FACES = 'Assets/Scripts/Core/WatchFaces.Generated.cs';
const PARTS = 'Assets/Scripts/Core/WatchParts.Generated.cs';
const SHOWS = 'Assets/Scripts/Core/WatchShowArt.Generated.cs';

function guidFor(rel) {
  return crypto.createHash('md5').update('saat-oyunu/' + rel).digest('hex');
}

// Unity boş değerli anahtarları 'anahtar: ' (sonda boşlukla) yazar; aynı biçimi koru.
function unityYaml(text) {
  return text.replace(/^(\s*(?:userData|assetBundleName|assetBundleVariant|customData|indices|mipmapLimitGroupName):)$/gm, '$1 ');
}

function writeIfChanged(rel, content) {
  const abs = path.join(ROOT, rel);
  const buf = Buffer.isBuffer(content) ? content : Buffer.from(content, 'utf8');
  if (fs.existsSync(abs) && Buffer.compare(fs.readFileSync(abs), buf) === 0) return false;
  fs.mkdirSync(path.dirname(abs), { recursive: true });
  fs.writeFileSync(abs, buf);
  return true;
}

function folderMeta(rel) {
  return unityYaml(`fileFormatVersion: 2
guid: ${guidFor(rel)}
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`);
}

function scriptMeta(rel) {
  return unityYaml(`fileFormatVersion: 2
guid: ${guidFor(rel)}
MonoImporter:
  externalObjects: {}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
  userData:
  assetBundleName:
  assetBundleVariant:
`);
}

/** Sprite olarak içe aktarılan PNG ayarı: mipmap yok, saydamlık kenarları temiz, yüksek kaliteli sıkıştırma. */
function textureMeta(rel, maxSize) {
  return unityYaml(`fileFormatVersion: 2
guid: ${guidFor(rel)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: ${maxSize}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: ${maxSize}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
`);
}

/**
 * 3D dokusu (Watch3D): mipmap'li, sprite değil; kayış deseni tekrar eder (wrap), diğerleri kenarda kesilir.
 */
function texture3DMeta(rel, maxSize, wrap) {
  return textureMeta(rel, maxSize)
    .replace('enableMipMap: 0', 'enableMipMap: 1')
    .replace('alphaIsTransparency: 1', 'alphaIsTransparency: ' + (rel.endsWith('.png') ? 1 : 0))
    .replace('spriteMode: 1', 'spriteMode: 0')
    .replace('textureType: 8', 'textureType: 0')
    .replace('aniso: 1', 'aniso: 4')
    .replace(/wrapU: 1\n    wrapV: 1/, wrap ? 'wrapU: 1\n    wrapV: 0' : 'wrapU: 1\n    wrapV: 1');
}

/** Tarayıcıda çalışır: SVG'yi istenen boyutta çizer, istenirse boş kenarları kırpar, PNG (ya da JPEG) döndürür. */
async function renderInPage(job) {
  let text = window.Art[job.fn].apply(null, job.args);
  if (job.crop) text = text.replace(/viewBox="[^"]*"/, `viewBox="${job.crop.join(' ')}"`);
  const W = Math.round(job.w * job.scale), H = Math.round(job.h * job.scale);
  const sized = text.replace(/^<svg([^>]*?) width="[^"]*" height="[^"]*"/, `<svg$1 width="${W}" height="${H}"`);
  const img = new Image();
  img.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(sized);
  await img.decode();
  // Gömülü yazı tipi (data: adresli @font-face) resim çözüldükten sonra yüklenir; o zamana kadar yazı görünmez.
  // Çizim birkaç kez üst üste aynı çıkana kadar bekle.
  if (sized.includes('@font-face')) {
    const probe = document.createElement('canvas');
    probe.width = W; probe.height = H;
    const pctx = probe.getContext('2d');
    let last = -1, same = 0;
    for (let k = 0; k < 100 && same < 4; k++) {
      await new Promise(r => setTimeout(r, 50));
      pctx.clearRect(0, 0, W, H);
      pctx.drawImage(img, 0, 0, W, H);
      const d = pctx.getImageData(0, 0, W, H).data;
      let n = 0;
      for (let i = 3; i < d.length; i += 4) if (d[i]) n++;
      same = n > 0 && n === last ? same + 1 : 0;
      last = n;
    }
  }
  const c = document.createElement('canvas');
  c.width = W; c.height = H;
  const ctx = c.getContext('2d');
  if (job.bg) { ctx.fillStyle = job.bg; ctx.fillRect(0, 0, W, H); }
  ctx.drawImage(img, 0, 0, W, H);
  let x0 = 0, y0 = 0, x1 = W, y1 = H;
  if (job.trim) {
    const d = ctx.getImageData(0, 0, W, H).data;
    x0 = W; y0 = H; x1 = -1; y1 = -1;
    for (let y = 0; y < H; y++) {
      for (let x = 0; x < W; x++) {
        if (d[(y * W + x) * 4 + 3] === 0) continue;
        if (x < x0) x0 = x;
        if (x > x1) x1 = x;
        if (y < y0) y0 = y;
        if (y > y1) y1 = y;
      }
    }
    if (x1 < 0) throw new Error('Boş çizim: ' + job.file);
    const pad = 2;
    x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad);
    x1 = Math.min(W, x1 + 1 + pad); y1 = Math.min(H, y1 + 1 + pad);
  }
  const out = document.createElement('canvas');
  out.width = x1 - x0; out.height = y1 - y0;
  out.getContext('2d').drawImage(c, x0, y0, x1 - x0, y1 - y0, 0, 0, x1 - x0, y1 - y0);
  const jpg = job.format === 'jpg';
  return { png: out.toDataURL(jpg ? 'image/jpeg' : 'image/png', 0.9).split(',')[1], rect: [x0, y0, x1 - x0, y1 - y0], canvas: [W, H], size: [x1 - x0, y1 - y0] };
}

const TINTS = { null: 'None', skin: 'Skin', hair: 'Hair', cloth: 'Cloth', shirt: 'Shirt', tie: 'Tie', cap: 'Cap' };

function manifestSource(parts, canvas) {
  const lines = parts.map(p =>
    `            new CustomerPartInfo("${p.name}", TintChannel.${TINTS[p.tint]}, ${p.rect.join(', ')}),`);
  return `// <auto-generated>
// Tools/ArtGen/build.js tarafından üretildi; elle değiştirme. Yeniden üretmek için: node Tools/ArtGen/build.js
// </auto-generated>
namespace SaatOyunu.Views
{
    /// <summary>
    /// Müşteri çiziminin katmanları: her parçanın ${canvas[0]}x${canvas[1]} piksellik tuvaldeki yeri (sol üstten)
    /// ve hangi renkle boyandığı. Görseller: Assets/Resources/Art/Customer/
    /// </summary>
    public static class ArtManifest
    {
        public const float CustomerCanvasWidth = ${canvas[0]}f;
        public const float CustomerCanvasHeight = ${canvas[1]}f;

        public static readonly CustomerPartInfo[] CustomerParts =
        {
${lines.join('\n')}
        };
    }
}
`;
}

/** Atölye parçası verebilen saatler ve kadran ölçüleri (watch-art.js partInfo): Core/WatchParts.Generated.cs */
function partsSource(infos) {
  const items = infos.map(p => `            Add(${JSON.stringify(p.id)}, ${p.dr}f, ${p.logoY}f, ${p.logoSize}f);`);
  return `// <auto-generated>
// Tools/ArtGen/build.js tarafından saat çizimlerinden üretildi; elle değiştirme. Yeniden üretmek için: node Tools/ArtGen/build.js
// </auto-generated>
namespace SaatOyunu.Core
{
    public static partial class WatchParts
    {
        static partial void Fill()
        {
${items.join('\n')}
        }
    }
}
`;
}

/** Ultra lüks saatlerin çalışan parçaları (watch-show.js): Core/WatchShowArt.Generated.cs */
function showsSource(parts) {
  const fl = v => (Math.round(v * 100000) / 100000).toString() + 'f';
  const items = parts.map(p => `            Add(${JSON.stringify(p.key)}, ${JSON.stringify(p.n)}, ${[p.x, p.y, p.w, p.h, p.u0, p.v0, p.u1, p.v1].map(fl).join(', ')});`);
  return `// <auto-generated>
// Tools/ArtGen/build.js tarafından saat çizimlerinden üretildi; elle değiştirme. Yeniden üretmek için: node Tools/ArtGen/build.js
// </auto-generated>
namespace SaatOyunu.Core
{
    public static partial class WatchShowArt
    {
        static partial void Fill()
        {
${items.join('\n')}
        }
    }
}
`;
}

/** 3D saat ölçüleri (watch-art.js watchInfo): Core/WatchFaces.Generated.cs */
function facesSource(faces) {
  const num = v => (Math.round(v * 1000) / 1000).toString();
  const fl = v => num(v) + 'f';
  const arr = a => '{ ' + a.map(fl).join(', ') + ' }';
  const str = v => JSON.stringify(v || '');
  const hex6 = c => { let h = (c || '#222222').replace('#', '').toUpperCase(); if (h.length === 3) h = h.split('').map(x => x + x).join(''); return h.slice(0, 6); };
  const label = l => l ? `new WatchFaceLabel(${fl(l.x)}, ${fl(l.y)}, ${fl(l.size)}, 0x${hex6(l.color)}u, ${!!l.bold}, ${!!l.italic}, ${!!l.serif}, ${str(l.text)})` : 'null';
  const block = b => `new WatchFaceBlock(WatchFaceBlockKind.${b.kind[0].toUpperCase() + b.kind.slice(1)}, ${fl(b.x)}, ${fl(b.y)}, ${fl(b.w)}, ${fl(b.h)})`;
  const crown = c => `new WatchFaceCrown(WatchFaceCrownKind.${c.kind[0].toUpperCase() + c.kind.slice(1)}, ${fl(c.deg)}, ${fl(c.size)}, ${fl(c.len || 1)})`;
  const items = faces.map(f => `            Add(new WatchFace
            {
                Id = ${str(f.id)},
                Digital = ${!!f.digital},
                CaseR = new float[] ${arr(f.caseR)},
                BezelR = new float[] ${arr(f.bezelR)},
                DialR = new float[] ${arr(f.dialR)},
                BezelHeight = ${fl(f.bezelH)},
                Blocks = new WatchFaceBlock[] { ${f.blocks.map(block).join(', ')} },
                Crowns = new WatchFaceCrown[] { ${f.crowns.map(crown).join(', ')} },
                Lug = ${f.lug ? `new WatchFaceLug(${fl(f.lug.xi)}, ${fl(f.lug.y0)}, ${fl(f.lug.yt)}, ${fl(f.lug.facet)}, new float[] ${arr(f.lug.w)})` : 'null'},
                Finish = WatchFaceFinish.${(f.finish || 'metal')[0].toUpperCase() + (f.finish || 'metal').slice(1)},
                Strap = new WatchFaceStrap(WatchFaceStrapKind.${f.strap.kind[0].toUpperCase() + f.strap.kind.slice(1)}, ${fl(f.strap.x0)}, ${fl(f.strap.x1)}, ${fl(f.strap.y0)}, ${fl(f.strap.y1)}),
                Brand = ${label(f.brand)},
                Date = ${label(f.date)},
                Lcd = ${label(f.lcd)},
                Tourbillon = ${f.tourbillon ? `new float[] { ${fl(f.tourbillon.x)}, ${fl(f.tourbillon.y)}, ${fl(f.tourbillon.r)} }` : 'null'},
                Cyclops = ${f.cyclops ? `new float[] { ${fl(f.cyclops.x)}, ${fl(f.cyclops.y)}, ${fl(f.cyclops.w)}, ${fl(f.cyclops.h)} }` : 'null'},
                Hands = ${!!f.hands.any},
                GmtHand = ${!!f.hands.gmt},
                SecondHand = ${!!f.hands.second},
                Marks = ${!!f.marks},
            });`);
  return `// <auto-generated>
// Tools/ArtGen/build.js tarafından saat çizimlerinden üretildi; elle değiştirme. Yeniden üretmek için: node Tools/ArtGen/build.js
// </auto-generated>
namespace SaatOyunu.Core
{
    public static partial class WatchFaces
    {
        static partial void Fill()
        {
${items.join('\n')}
        }
    }
}
`;
}

function ensureFolderMetas(rel) {
  // rel: Assets/... altındaki bir klasör; kendisi ve üstleri için .meta yaz (Assets'in kendisi hariç).
  const parts = rel.split('/');
  for (let i = 2; i <= parts.length; i++) {
    const dir = parts.slice(0, i).join('/');
    if (!fs.existsSync(path.join(ROOT, dir + '.meta'))) writeIfChanged(dir + '.meta', folderMeta(dir));
  }
}

function listPngs(dirRel) {
  const out = [];
  const abs = path.join(ROOT, dirRel);
  if (!fs.existsSync(abs)) return out;
  for (const e of fs.readdirSync(abs, { withFileTypes: true })) {
    const rel = dirRel + '/' + e.name;
    if (e.isDirectory()) out.push(...listPngs(rel));
    else if (e.name.endsWith('.png') || e.name.endsWith('.jpg')) out.push(rel);
  }
  return out;
}

(async () => {
  const catalog = JSON.parse(fs.readFileSync(path.join(__dirname, 'catalog.json'), 'utf8'));
  const browser = await chromium.launch();
  const page = await browser.newPage();
  await page.setContent('<!DOCTYPE html><html><head><meta charset="utf-8"></head><body></body></html>');
  await page.addScriptTag({ path: path.join(__dirname, 'art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'minigame-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'mini-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'watch-head.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'watch-dial.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'watch-lcd.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'watch-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'caliber-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'strap-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'watch-show.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'furniture-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'title-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'saatgram-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'tower-art.js') });
  await page.addScriptTag({ path: path.join(__dirname, 'room-art.js') });
  // Gömülü yazı tipleri (fonts/*.woff2, ör. giriş ekranının başlığı): SVG resim olarak çizildiğinden yazı tipi
  // sayfadan okunamaz, data: adresiyle SVG'nin içine gömülür.
  const fontDir = path.join(__dirname, 'fonts');
  const fonts = {};
  if (fs.existsSync(fontDir)) {
    for (const f of fs.readdirSync(fontDir)) {
      if (f.endsWith('.woff2')) fonts[f.slice(0, -6)] = fs.readFileSync(path.join(fontDir, f)).toString('base64');
    }
  }
  await page.evaluate(f => { window.ART_FONTS = f; }, fonts);
  const all = await page.evaluate(cat => window.Art.jobs(cat), catalog);
  const only = (process.env.ARTGEN_ONLY || '').split(',').map(x => x.trim()).filter(Boolean);
  const jobs = only.length ? all.filter(j => only.some(o => j.file === o || j.file.startsWith(o + '/') || o.startsWith('*') && j.file.includes(o.slice(1)))) : all;
  const faces = await page.evaluate(cat => cat.map(m => window.Art.watchInfo(m)), catalog);
  const partInfos = await page.evaluate(cat => cat.filter(m => window.Art.partDonor(m)).map(m => window.Art.partInfo(m)), catalog);
  writeIfChanged(PARTS, partsSource(partInfos));
  if (!fs.existsSync(path.join(ROOT, PARTS + '.meta'))) writeIfChanged(PARTS + '.meta', scriptMeta(PARTS));

  writeIfChanged(FACES, facesSource(faces));
  writeIfChanged(SHOWS, showsSource(await page.evaluate(() => window.Art.showInfo())));
  if (!fs.existsSync(path.join(ROOT, SHOWS + '.meta'))) writeIfChanged(SHOWS + '.meta', scriptMeta(SHOWS));
  const parts = [];
  let canvas = null, changed = 0;
  const produced = new Set();
  for (const job of jobs) {
    const r = await page.evaluate(renderInPage, job);
    const rel = `${ART_DIR}/${job.file}.${job.format === 'jpg' ? 'jpg' : 'png'}`;
    produced.add(rel);
    if (writeIfChanged(rel, Buffer.from(r.png, 'base64'))) changed++;
    ensureFolderMetas(path.posix.dirname(rel));
    // .meta her seferinde aynı içerikle yazılır (üretilen görselin ayarı da üretilir).
    const maxSize = Math.max(r.size[0], r.size[1]) > 2048 ? 4096 : 2048;
    writeIfChanged(rel + '.meta', job.tex3d ? texture3DMeta(rel, Math.min(maxSize, job.max3d || 1024), job.wrap) : textureMeta(rel, maxSize));
    if (job.file.startsWith('Customer/')) {
      parts.push({ name: job.file.slice('Customer/'.length), tint: job.tint, rect: r.rect });
      canvas = r.canvas;
    }
  }
  await browser.close();
  // Atölye parçaları paletli PNG'ye sıkıştırılır (Pillow gerekir; yoksa büyük ama doğru kalır).
  const toQuantize = jobs.filter(j => j.quantize).map(j => path.join(ROOT, `${ART_DIR}/${j.file}.png`));
  if (toQuantize.length) {
    try {
      for (let i = 0; i < toQuantize.length; i += 100)
        execFileSync('python3', [path.join(__dirname, 'quantize.py'), ...toQuantize.slice(i, i + 100)], { stdio: 'inherit' });
    } catch (e) {
      console.warn('Uyarı: parçalar sıkıştırılamadı (python3 + Pillow gerekli): ' + e.message);
    }
  }
  // Müşteri parçalarının hepsi üretildiyse (ör. ARTGEN_ONLY=Customer) katman listesi de güncellenir.
  if (only.length && parts.length === all.filter(j => j.file.startsWith('Customer/')).length) {
    writeIfChanged(MANIFEST, manifestSource(parts, canvas));
    console.log(`${parts.length} müşteri parçasının listesi yazıldı.`);
  }
  if (only.length) {
    console.log(`${jobs.length} görsel üretildi (${changed} tanesi değişti); sadece: ${only.join(', ')}`);
    return;
  }

  // Artık üretilmeyen eski görselleri sil.
  for (const rel of listPngs(ART_DIR)) {
    if (produced.has(rel)) continue;
    fs.unlinkSync(path.join(ROOT, rel));
    if (fs.existsSync(path.join(ROOT, rel + '.meta'))) fs.unlinkSync(path.join(ROOT, rel + '.meta'));
    console.log('silindi: ' + rel);
  }

  writeIfChanged(MANIFEST, manifestSource(parts, canvas));
  writeIfChanged(FACES, facesSource(faces));
  writeIfChanged(SHOWS, showsSource(await page.evaluate(() => window.Art.showInfo())));
  if (!fs.existsSync(path.join(ROOT, SHOWS + '.meta'))) writeIfChanged(SHOWS + '.meta', scriptMeta(SHOWS));
  if (!fs.existsSync(path.join(ROOT, FACES + '.meta'))) writeIfChanged(FACES + '.meta', scriptMeta(FACES));
  if (!fs.existsSync(path.join(ROOT, MANIFEST + '.meta'))) writeIfChanged(MANIFEST + '.meta', scriptMeta(MANIFEST));
  console.log(`${jobs.length} görsel üretildi (${changed} tanesi değişti), ${parts.length} müşteri parçası.`);
})().catch(e => { console.error(e); process.exit(1); });
