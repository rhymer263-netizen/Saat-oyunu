#!/usr/bin/env node
// Saat Dükkanı çizimlerini (art.js) PNG'ye çevirip Unity projesine yazar.
//
//   node Tools/ArtGen/build.js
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
const { chromium } = require('playwright');

const ROOT = path.resolve(__dirname, '..', '..');
const ART_DIR = 'Assets/Resources/Art';
const MANIFEST = 'Assets/Scripts/Views/ArtManifest.cs';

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

/** Tarayıcıda çalışır: SVG'yi istenen boyutta çizer, istenirse boş kenarları kırpar, PNG döndürür. */
async function renderInPage(job) {
  const text = window.Art[job.fn].apply(null, job.args);
  const W = Math.round(job.w * job.scale), H = Math.round(job.h * job.scale);
  const sized = text.replace(/^<svg([^>]*?) width="[^"]*" height="[^"]*"/, `<svg$1 width="${W}" height="${H}"`);
  const img = new Image();
  img.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(sized);
  await img.decode();
  const c = document.createElement('canvas');
  c.width = W; c.height = H;
  const ctx = c.getContext('2d');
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
  return { png: out.toDataURL('image/png').split(',')[1], rect: [x0, y0, x1 - x0, y1 - y0], canvas: [W, H], size: [x1 - x0, y1 - y0] };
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
    else if (e.name.endsWith('.png')) out.push(rel);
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
  await page.addScriptTag({ path: path.join(__dirname, 'watch-art.js') });
  const jobs = await page.evaluate(cat => window.Art.jobs(cat), catalog);

  const parts = [];
  let canvas = null, changed = 0;
  const produced = new Set();
  for (const job of jobs) {
    const r = await page.evaluate(renderInPage, job);
    const rel = `${ART_DIR}/${job.file}.png`;
    produced.add(rel);
    if (writeIfChanged(rel, Buffer.from(r.png, 'base64'))) changed++;
    ensureFolderMetas(path.posix.dirname(rel));
    // .meta her seferinde aynı içerikle yazılır (üretilen görselin ayarı da üretilir).
    writeIfChanged(rel + '.meta', textureMeta(rel, Math.max(r.size[0], r.size[1]) > 2048 ? 4096 : 2048));
    if (job.file.startsWith('Customer/')) {
      parts.push({ name: job.file.slice('Customer/'.length), tint: job.tint, rect: r.rect });
      canvas = r.canvas;
    }
  }
  await browser.close();

  // Artık üretilmeyen eski görselleri sil.
  for (const rel of listPngs(ART_DIR)) {
    if (produced.has(rel)) continue;
    fs.unlinkSync(path.join(ROOT, rel));
    if (fs.existsSync(path.join(ROOT, rel + '.meta'))) fs.unlinkSync(path.join(ROOT, rel + '.meta'));
    console.log('silindi: ' + rel);
  }

  writeIfChanged(MANIFEST, manifestSource(parts, canvas));
  if (!fs.existsSync(path.join(ROOT, MANIFEST + '.meta'))) writeIfChanged(MANIFEST + '.meta', scriptMeta(MANIFEST));
  console.log(`${jobs.length} görsel üretildi (${changed} tanesi değişti), ${parts.length} müşteri parçası.`);
})().catch(e => { console.error(e); process.exit(1); });
