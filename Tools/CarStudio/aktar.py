"""İlan fotoğraflarını ve haritadaki yan görünüşü oyuna yazar: python aktar.py [araba,...]
   Assets/Resources/Art/Cars/<araba>_1..5.jpg (960x720) + <araba>.png (960x400, saydam) + .meta dosyaları."""
import sys, os, re, hashlib
import numpy as np
from PIL import Image
import paint, kare, ici
KOK = os.environ.get('SAAT_KOK') or os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
CARS = 'Assets/Resources/Art/Cars'
def meta(yol, normal):
    """Çizim ayarı ArtGen'inkiyle aynı; fotoğraflar normal sıkıştırılır (65 resim, telefonda az yer tutsun)."""
    m = open(os.path.join(KOK, CARS, 'tofus_sahin.png.meta'), encoding='utf-8').read()
    m = re.sub(r'guid: \w+', 'guid: ' + hashlib.md5(('saat-oyunu/' + yol).encode()).hexdigest(), m)
    if normal: m = m.replace('textureCompression: 2', 'textureCompression: 1').replace('alphaUsage: 1', 'alphaUsage: 0').replace('alphaIsTransparency: 1', 'alphaIsTransparency: 0')
    if not os.path.exists(os.path.join(KOK, yol + '.meta')): open(os.path.join(KOK, yol + '.meta'), 'w', encoding='utf-8', newline='\n').write(m)
def foto(im, c, n):
    y = f'{CARS}/{c}_{n}.jpg'; im.convert('RGB').resize((960, 720), Image.LANCZOS).save(os.path.join(KOK, y), quality=88, optimize=True, progressive=False, subsampling=0); meta(y, True)
def yan(c):
    """Haritada kapının önünde duran küçük resim: gölgesiz, gündüz boyası, tekerlekler altta."""
    g, paint.GECE = paint.GECE, (); d = paint.Image.Image.save
    try: paint.Image.Image.save = lambda *a, **k: None; im = paint.car(c, 'yan')          # diske yazmadan boya
    finally: paint.Image.Image.save = d; paint.GECE = g
    a = np.asarray(im).copy(); r = np.asarray(Image.open(f'{paint.OUT}/{c}_yan_color.png').convert('RGBA').resize((im.width, im.height), Image.LANCZOS))[..., 3]
    ys, xs = np.where(r > 40); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1; k = min(880 / (x1 - x0), 378 / (y1 - y0))
    a[..., 3] = np.where(r > 8, a[..., 3], a[..., 3] // 2); im = Image.fromarray(a, 'RGBA').crop((x0 - 40, y0 - 10, x1 + 40, y1 + 12)); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    t = Image.new('RGBA', (960, 400)); t.alpha_composite(im.crop((max(0, (im.width - 960) // 2), 0, min(im.width, (im.width + 960) // 2), min(im.height, 400))), (max(0, (960 - im.width) // 2), max(0, 400 - im.height))); y = f'{CARS}/{c}.png'; t.save(os.path.join(KOK, y), optimize=True); meta(y, False)
if __name__ == '__main__':
    import io, resvg_py
    for c in (sys.argv[1].split(',') if len(sys.argv) > 1 else list(paint.PAL)):
        for i, v in enumerate(kare.GOR.get(c, ('on34', 'yan', 'on', 'arka34'))): foto(kare.foto(c, v), c, i + 1)
        foto(Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=ici.ciz(c), width=1600)))), c, 5); yan(c); print(c, 'tamam')
