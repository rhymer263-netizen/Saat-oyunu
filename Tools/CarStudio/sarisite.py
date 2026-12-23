"""Sarı Site'nin dükkân ve eleman resimlerini oyuna yazar: python sarisite.py [semt, atolye, fabrika ya da t1..t5, c1, c2...]   (verilmezse hepsi)
   Assets/Resources/Art/Site/<semt>_open|closed|evening|empty|inside|night.jpg (960x720)
   atolye_, fabrika_ aynı adlarla; ayrıca _work.jpg (içerisi, çalışırken)
   staff_<tür>.jpg (960x720, kişinin arkası) + staff_<tür>_front.png (960x252, önündeki tezgâh; saydam). Kişiyi oyun kendisi çizer."""
import sys, os, io, re, hashlib
import resvg_py
from PIL import Image
import dukkan, kisi, atolye
KOK = os.environ.get('SAAT_KOK') or os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
YER, ARABA = 'Assets/Resources/Art/Site', 'Assets/Resources/Art/Cars'
FOTO = dict(open=('acik', False), closed=('kapali', False), evening=('acik', True), empty=('ilan', False), night=('ilan', True))
def meta(yol, ornek):
    """İçe aktarma ayarı araçlarınkiyle aynı (fotoğraf: normal sıkıştırma, saydam ön parça: yüksek kalite)."""
    h = os.path.join(KOK, yol + '.meta')
    if os.path.exists(h): return
    m = open(os.path.join(KOK, ARABA, ornek), encoding='utf-8').read()
    open(h, 'w', encoding='utf-8', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + hashlib.md5(('saat-oyunu/' + yol).encode()).hexdigest(), m, count=1))
def cizim(svg): return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=1600))))
def foto(svg, ad):
    y = f'{YER}/{ad}.jpg'; cizim(svg).convert('RGB').resize((960, 720), Image.LANCZOS).save(os.path.join(KOK, y), quality=88, optimize=True, progressive=False, subsampling=0); meta(y, 'folks_pasat_1.jpg.meta')
def on(svg, ad):
    y = f'{YER}/{ad}.png'; cizim(svg).convert('RGBA').crop((0, 780, 1600, 1200)).resize((960, 252), Image.LANCZOS).save(os.path.join(KOK, y), optimize=True); meta(y, 'folks_pasat.png.meta')
if __name__ == '__main__':
    os.makedirs(os.path.join(KOK, YER), exist_ok=True)
    for a in (sys.argv[1:] or list(dukkan.D) + list(atolye.YER) + ['t1', 't2', 't3', 't4', 't5', 'c1', 'c2']):
        if a in dukkan.D:
            for ad, (m, gece) in FOTO.items(): foto(dukkan.dis(a, m, gece), f'{a}_{ad}')
            foto(dukkan.ic(a), a + '_inside')
        elif a in atolye.YER:
            for ad, (m, gece) in FOTO.items():
                if ad != 'closed': foto(atolye.dis(a, m, gece), f'{a}_{ad}')
            foto(atolye.ic(a, 'ilan'), a + '_inside'); foto(atolye.ic(a, 'acik'), a + '_work')
        else: foto(kisi.arka(a), 'staff_' + a); on(kisi.on(a), f'staff_{a}_front')
        print(a, 'tamam')
