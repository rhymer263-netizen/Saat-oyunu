"""İlan fotoğrafı: araba çizimi + kendi manzarası. python kare.py <araba> <görünüş,...>"""
import sys, io, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint, manzara as m, sokak, resvg_py
from bogaz import scene as bogaz, SC as BSC
from PIL import Image, ImageDraw, ImageFilter
AY = {'on34': dict(h=300, g=575, k=1.0), 'yan': dict(h=511, g=706, k=1.22), 'on': dict(h=345, g=640, k=1.15), 'arka34': dict(h=300, g=575, k=1.0), 'ust': dict(h=0, g=0, k=1), 'ucus': dict(h=300, g=575, k=1.0)}
OF = {'renol_klio': ('tramvay', {'on34': (60, 150), 'yan': (0, 1560), 'on': (330, 60), 'arka34': (-420, 1500)}), 'folks_pasat': ('galata', {'on34': (0, 1290), 'yan': (0, 330), 'on': (0, 1330), 'arka34': (0, 300)}),
      'bmv_520i': ('plaza', {'on34': (-330, 0), 'yan': (120, 0), 'on': (130, 0), 'arka34': (330, 0)}), 'porse_kayen': ('kar', {'on34': (0, 1050), 'yan': (0, 1010), 'on': (0, 1130), 'arka34': (-500, 120)}),
      'bmv_z4': ('bodrum', {'on34': (-340, 0), 'yan': (-480, 0), 'on': (-520, 0), 'arka34': (330, 0)}), 'reync_sport': ('kapadokya', {'on34': (0, 0), 'yan': (0, 320), 'on': (200, -560), 'arka34': (-400, -620)}),
      'avdi_rs6': ('gece', {'on34': (-40, 0), 'yan': (160, -200), 'on': (100, 0), 'arka34': (-330, -900)}), 'ferari_f12': ('pist', {'on34': (-150, 0), 'yan': (330, 0), 'on': (430, 0), 'arka34': (-560, 0)}),
      'mersedis_s680': ('otel', {'on34': (-270, 0), 'yan': (40, 0), 'on': (40, 0), 'arka34': (330, 0)}), 'agustos_av109': ('helipist', {'on34': (0, 0), 'yan': (200, 300), 'on': (-160, -200), 'arka34': (-300, 60)}),
      'sansiker_75': ('marina', {'on34': (0, 0), 'yan': (0, 0), 'arka34': (-260, 860), 'ust': (0, 0)})}
OZEL = {('sansiker_75', 'yan'): 'acikdeniz', ('sansiker_75', 'ust'): 'koy'}
GOR = {'sansiker_75': ('on34', 'yan', 'ust', 'arka34')}
KES = {'on34': (100, 0), 'yan': (80, 0), 'arka34': (50, 0), 'on': (80, 0), 'ust': (60, 60)}   # 1440x1080 kırpma
def svg(s): return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=s, width=1600)))).convert('RGBA')
def sahne(c, v):
    if c == 'tofus_sahin': return svg(sokak.street(**sokak.SC[v]))
    if c == 'mersedis_g63': return svg(bogaz(**BSC[v]))
    fn, o = OF[c]; return svg(getattr(m, OZEL.get((c, v), fn))(off=o[v][0], tx=o[v][1], v=v, **AY[v]))
def su(b, a, v):
    """Seyir hâlindeki yat: baş dalgası ve arkada köpük izi."""
    f = 'M60 850 Q170 822 300 836 T700 838 T1100 834 T1400 812 Q1430 806 1452 818 Q1420 838 1380 846 T1120 858 T760 864 T360 866 T40 884 Q-20 880 -20 862 Q20 852 60 850 Z'; g = 'M-20 872 Q120 850 320 856 T800 852 T1240 846 T1400 826 Q1350 850 1220 862 T780 872 T300 880 T-20 902 Z'
    b.alpha_composite(svg(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1600 1200"><path d="{f}" fill="#DFF4FA" opacity=".92"/><path d="{g}" fill="#FFFFFF"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="{q}" fill="#FFF" opacity=".9"/>' for x, y, q in ((1412, 796, 9), (1436, 784, 6), (1392, 786, 5), (1454, 804, 5), (40, 838, 10), (90, 826, 7), (10, 822, 5), (150, 830, 6))) + '</svg>')); return b
def foto(c, v):
    b = sahne(c, v); a = Image.open(f'{paint.OUT}/{c}_{v}.png').convert('RGBA'); b.alpha_composite(a); b = su(b, a, v) if (c, v) == ('sansiker_75', 'yan') else b; x, y = KES[v]; return b.convert('RGB').crop((x, y, x + 1440, y + 1080))
if __name__ == '__main__':
    cs = sys.argv[1].split(','); K = Image.new('RGB', (640 * 4, 480 * len(cs)))
    for j, c in enumerate(cs):
        for i, v in enumerate(GOR.get(c, ('on34', 'yan', 'on', 'arka34'))):
            f = foto(c, v); f.resize((1200, 900), Image.LANCZOS).save(f'{paint.OUT}/f_{c}_{i+1}.png'); K.paste(f.resize((640, 480), Image.LANCZOS), (i * 640, j * 480))
    K.save(sys.argv[2] if len(sys.argv) > 2 else f'{paint.OUT}/b.jpg', quality=90)
