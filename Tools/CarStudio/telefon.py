"""Takvim ve Zaman Bank'ın resimlerini oyuna yazar: python telefon.py [hava, ozel, banka]   (verilmezse hepsi)
   Assets/Resources/Art/Calendar/<mevsim>_<hava>.jpg, <özel gün>.jpg, usta.jpg, yarisma.jpg (960x480), gazete.png
   Assets/Resources/Art/Bank/card.jpg (1000x600), kumbara.png, kasa.png, chf.png, jpy.png, usd.png"""
import sys, os, io, hashlib
from multiprocessing import Pool
import resvg_py
from PIL import Image
import takvim, banka
from sarisite import KOK, meta
TAK, BAN = 'Assets/Resources/Art/Calendar', 'Assets/Resources/Art/Bank'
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
    if 'banka' in ne:
        yield (TAK, 'gazete.png', banka.gazete(), 1000, 180); yield (BAN, 'card.jpg', banka.kart(), 1000, 600)
        yield (BAN, 'kumbara.png', banka.kumbara(), 416, 384); yield (BAN, 'kasa.png', banka.kasa(), 416, 384)
        yield from ((BAN, k + '.png', banka.bayrak(k), 128, 128) for k in banka.BAYRAK)
if __name__ == '__main__':
    klasor(TAK); klasor(BAN)
    with Pool(4) as h:
        for y in h.imap(yaz, isler(sys.argv[1:] or ('hava', 'ozel', 'banka'))): print(y)
