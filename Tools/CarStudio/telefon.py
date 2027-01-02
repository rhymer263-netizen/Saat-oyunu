"""Telefonun ve yaprak takvimin resimlerini oyuna yazar: python telefon.py [hava, ozel, gun, banka, duvar, simge]   (verilmezse hepsi)
   Assets/Resources/Art/Calendar/<mevsim>_<hava>.jpg, <özel gün>.jpg, usta.jpg, yarisma.jpg, <günün olayı>.jpg (960x480), gazete.png
   Assets/Resources/Art/Bank/card.jpg (1000x600), kumbara.png, kasa.png, chf.png, jpy.png, usd.png
   Assets/Resources/Art/Phone/duvar_<vakit>_<hava>.jpg (800x1520), app_<uygulama>.png, madalya_<maden>.png,
   mezat_<renk>.jpg, trend.jpg, soylenti.jpg, hikaye.png"""
import sys, os, io, hashlib
from multiprocessing import Pool
import resvg_py
from PIL import Image
import takvim, gunler, banka, duvar
from sarisite import KOK, meta
TAK, BAN, TEL = ('Assets/Resources/Art/' + k for k in ('Calendar', 'Bank', 'Phone'))
def yaz(a):
    yer, ad, svg, en, boy = a
    im = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=en * 2)))); y = f'{yer}/{ad}'
    if ad.endswith('.jpg'): im.convert('RGB').resize((en, boy), Image.LANCZOS).save(os.path.join(KOK, y), quality=88, optimize=True, progressive=False, subsampling=0); meta(y, 'folks_pasat_1.jpg.meta')
    else: im.convert('RGBA').resize((en, boy), Image.LANCZOS).save(os.path.join(KOK, y), optimize=True); meta(y, 'folks_pasat.png.meta')
    return y
def klasor(y):
    os.makedirs(os.path.join(KOK, y), exist_ok=True); h = os.path.join(KOK, y + '.meta')
    if not os.path.exists(h): open(h, 'w', newline='\n').write(f"fileFormatVersion: 2\nguid: {hashlib.md5(('saat-oyunu/' + y).encode()).hexdigest()}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
def isler(ne):
    if 'hava' in ne: yield from ((TAK, f'{m}_{w}.jpg', takvim.hava(m, w), 960, 480) for m, w in takvim.HAVA)
    if 'ozel' in ne: yield from ((TAK, k + '.jpg', f(), 960, 480) for k, f in takvim.OZEL.items())
    if 'gun' in ne: yield from ((TAK, k + '.jpg', f(), 960, 480) for k, f in gunler.GUN.items())
    if 'banka' in ne:
        yield (TAK, 'gazete.png', banka.gazete(), 1000, 180); yield (BAN, 'card.jpg', banka.kart(), 1000, 600)
        yield (BAN, 'kumbara.png', banka.kumbara(), 416, 384); yield (BAN, 'kasa.png', banka.kasa(), 416, 384)
        yield from ((BAN, k + '.png', banka.bayrak(k), 128, 128) for k in banka.BAYRAK)
    if 'duvar' in ne: yield from ((TEL, f'duvar_{v}_{w}.jpg', duvar.duvar(v, w), 800, 1520) for v, w in duvar.DUVAR)
    if 'simge' in ne:
        yield from ((TEL, f'app_{k}.png', f(), 256, 256) for k, f in duvar.SIMGE.items()); yield from ((TEL, f'madalya_{k}.png', duvar.madalya(k), 256, 320) for k in duvar.MADEN)
        yield from ((TEL, f'mezat_{k}.jpg', duvar.sahne(k), 495, 600) for k in duvar.PERDE); yield from ((TEL, k + '.jpg', duvar.gundem(k), 1000, 420) for k in ('trend', 'soylenti'))
        yield (TEL, 'hikaye.png', duvar.halka_hikaye(), 160, 160)
if __name__ == '__main__':
    klasor(TAK); klasor(BAN); klasor(TEL)
    with Pool(4) as h:
        for y in h.imap(yaz, isler(sys.argv[1:] or ('hava', 'ozel', 'gun', 'banka', 'duvar', 'simge'))): print(y)
