"""Sarı Site'nin dükkân resimleri: her semtin dükkânı dıştan (kiralık, açık, kapalı), içeriden ve akşam.
   Tabela boş çizilir: dükkânın adını oyun yazar (PhoneScreen.SariSite.cs, SignTop ölçüleri bu dosyadaki h ile aynıdır).
   Deneme: python dukkan.py carsi:acik  ->  carsi_acik.png"""
import math, random, sys
from sokak import r, p, l, c, t, awning, window, watch, grocer, house_door, cat, pot, lamp, W, H, save
from bogaz import cloud, gull
from manzara import gr, rad, grp, out, tas, cam, agac, topiar
G = 905                                                   # duvarın yere değdiği yer
def el(x, y, a, b, f, o=1): return f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{a:.1f}" ry="{b:.1f}" fill="{f}" opacity="{o}"/>'
def cerceve(x, y, w, h, f, k=3, rx=3, o=1): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="none" stroke="{f}" stroke-width="{k}" opacity="{o}"/>'
def parla(x, y, w, h, o=.14): return ''.join(p(f'M{x+w*a} {y+h} L{x+w*a+h*.42} {y} h{w*b} L{x+w*(a+b)} {y+h} Z', '#FFF', o) for a, b in ((.10, .10), (.27, .03)))
def koli(x, y, w, h): return r(x, y - h, w, h, '#C4925A', 3) + r(x, y - h, w, h * .22, '#D9AC76', 3) + r(x + w * .42, y - h, w * .16, h, '#E8CFA0', 0, .8) + r(x + w * .84, y - h, w * .16, h, '#8A5E33', 0, .3)
def merdiven(x, y, h):
    return l(f'M{x} {y} L{x+h*.16} {y-h} M{x+h*.34} {y} L{x+h*.19} {y-h}', '#B98A4E', 11) + ''.join(l(f'M{x+h*.16*q} {y-h*q} L{x+h*.34-h*.15*q} {y-h*q}', '#D9AC6A', 8) for q in (.18, .36, .54, .72, .9)) + r(x + h * .13, y - h - 8, h * .1, 14, '#8A5E33', 3)
def kova(x, y, k, f): return grp(p('M-30 -56 H30 L24 0 H-24 Z', '#DDE3E8') + p('M8 -56 H30 L24 0 H8 Z', '#8E98A4', .5) + el(0, -56, 30, 8, f) + p('M-30 -56 q4 26 10 26 q5 0 6 -18 q3 34 9 34 q6 0 6 -36 Z', f) + l('M-30 -56 Q0 -104 30 -56', '#6A7480', 3), x, y, k)
def ampul(x, y0, y1, on=True): return l(f'M{x} {y0} V{y1-22}', '#3A3440', 4) + r(x - 8, y1 - 26, 16, 16, '#3A3440', 3) + (c(x, y1 + 2, 62, '#FFE7A6', .22) if on else '') + c(x, y1 + 2, 15, '#FFF1C0' if on else '#C9CED2')
SAATLER = (('#C9A23B', '#F6EED8', '#D9B24A'), ('#8D949E', '#2D5C92', '#C5CAD0'), ('#6E3A20', '#FBF6E8', '#C98B7A'), ('#2A2C33', '#1E2026', '#AEB4BC'), ('#7E2B2B', '#FFF', '#D9B24A'), ('#33507A', '#F6EED8', '#C5CAD0'))
# ------------------------------------------------------------------ vitrin camının ardı
def vitrin(x, y, w, h, m, d):
    raf, alt = d['raf'], d['alt']
    if m == 'kapali':
        s = r(x, y, w, h, '#A9B2BB') + ''.join(r(x, y + j * 17, w, 6, '#7E8894', 0, .75) + r(x, y + j * 17 + 6, w, 3, '#D5DBE0', 0, .7) for j in range(int(h / 17) + 1))
        return s + r(x, y, w, 30, '#6A7480') + r(x, y + h - 20, w, 20, '#7E8894') + r(x + w / 2 - 34, y + h - 15, 68, 9, '#4A525E', 4)
    if m == 'ilan':
        s = r(x, y, w, h, 'url(#bos)') + r(x + w * .06, y + h * .30, w * .88, 9, '#7A6656') + r(x + w * .06, y + h * .56, w * .88, 9, '#7A6656') + ''.join(r(x + w * q, y + h * .30, 7, h * .7, '#6A5648') for q in (.09, .9))
        s += koli(x + w * .07, y + h, 92, 70) + koli(x + w * .07 + 26, y + h - 70, 62, 48) + koli(x + w * .82 - 40, y + h, 84, 60) + ampul(x + w * .84, y, y + h * .2, False)
        return s
    s = r(x, y, w, h, 'url(#vit)'); n = max(3, int(w / 112)); q = min(27, h * .092)
    for j, yy in enumerate((y + h * .40, y + h * .80)):
        s += ''.join(watch(x + w * (i + .5) / n, yy - q * 1.92, q, *SAATLER[(i + j * 3 + d['no']) % 6]) for i in range(n)) + r(x + 10, yy, w - 20, 10, raf, 3) + r(x + 10, yy + 10, w - 20, 5, '#000', 2, .15)
    s += r(x, y + h * .88, w, h * .12, alt) + ''.join(r(x + w * (i + .5) / n - 30, y + h * .88 - 15, 60, 22, '#FFF8E8', 5) + c(x + w * (i + .5) / n, y + h * .88 - 6, 6, raf) for i in range(n))
    return s + parla(x, y, w, h)
def ilanlevha(x, y, w, h, dy=0):
    q = min(w * .60, 330); X = x + w / 2 - q / 2; Y = y + h * .5 - q * .28 + dy
    s = r(X + 6, Y + 8, q, q * .56, '#000', 6, .25) + r(X, Y, q, q * .56, '#FFD43B', 6) + r(X, Y, q, q * .13, '#2A2200', 6) + t(x + w / 2, Y + q * .098, q * .078, 'SAHİBİNDEN', '#FFD43B', q * .012)
    s += t(x + w / 2, Y + q * .325, q * .165, 'KİRALIK', '#2A2200', 2) + t(x + w / 2, Y + q * .475, q * .09, 'VEYA SATILIK', '#2A2200', 2)
    return s + ''.join(c(a, Y + b, 5, '#D0453A') for a, b in ((X + 14, q * .17), (X + q - 14, q * .17))) + parla(x, y, w, h, .13)
def kapi(x, y, w, h, m, d):
    s = r(x, y, w, h, d['koyu'], 4)
    if m == 'kapali':
        s += r(x + 9, y + 9, w - 18, h - 9, '#A9B2BB') + ''.join(r(x + 9, y + 9 + j * 17, w - 18, 6, '#7E8894', 0, .75) for j in range(int((h - 9) / 17))) + r(x + w / 2 - 62, y + h * .34, 124, 52, '#C8372D', 6) + t(x + w / 2, y + h * .34 + 36, 27, 'KAPALI', '#FFF4DC', 2)
        return s + r(x + w / 2 - 22, y + h - 40, 44, 9, '#4A525E', 4)
    s += r(x + 9, y + 9, w - 18, h - 9, d['kapi']) + r(x + 26, y + 28, w - 52, h * .56, 'url(#vit)' if m == 'acik' else 'url(#bos)') + parla(x + 26, y + 28, w - 52, h * .56, .2) + r(x + 26, y + h * .56 + 48, w - 52, h * .44 - 74, '#000', 4, .16) + r(x + w - 24, y + h * .52, 8, 56, '#E8C25A', 4)
    if m == 'acik': s += l(f'M{x+w/2-34} {y+h*.22+4} L{x+w/2} {y+h*.22-22} L{x+w/2+34} {y+h*.22+4}', '#6B4A34', 3) + r(x + w / 2 - 48, y + h * .22, 96, 44, '#2F8A5C', 6) + t(x + w / 2, y + h * .22 + 31, 25, 'AÇIK', '#FFF4DC', 2)
    return s
def dukkan(x, w, h, m, d):
    """Semtin rengiyle dükkân cephesi (x sol kenar, zemin y=G)."""
    y = G - h; a, k, b, z = d['ana'], d['koyu'], d['acik'], d['altin']
    s = r(x - 14, y - 12, w + 28, 22, b, 4) + r(x - 14, y + 8, w + 28, 6, '#000', 0, .18) + r(x, y + 10, w, h - 10, a)
    s += r(x + 20, y + 26, w - 40, 92, k, 6) + cerceve(x + 30, y + 35, w - 60, 74, z, 3, 4)
    if m == 'ilan': s += ''.join(c(X, y + 72, 6, z, .6) for X in (x + 60, x + w - 60)) + t(x + w / 2, y + 87, 44, 'BOŞ DÜKKÂN', z, 10).replace('opacity="1"', '').replace('<text', '<text opacity=".38"')
    ust = y + 136; hh = h - 136; kw = d.get('kw', 190); vw = w - kw - 78; kx = x + 26 if d.get('solkapi') else x + w - kw - 26; vx = x + 26 if not d.get('solkapi') else x + kw + 52
    vh = hh - d['etek']; s += r(vx - 8, ust - 8, vw + 16, vh + 16, k, 4) + vitrin(vx, ust, vw, vh, m, d)
    if d.get('bol'): s += ''.join(r(vx + vw * i / d['bol'] - 5, ust, 10, vh, k) for i in range(1, d['bol'])) if m != 'kapali' else ''
    if m == 'ilan': s += ilanlevha(vx, ust, vw, vh, 22 if d.get('tente') else 0)
    s += r(vx - 16, ust + vh + 6, vw + 32, 14, b, 3)
    if d['etek'] > 50: n = d.get('pano', 3); s += ''.join(r(vx + vw * i / n + 6, ust + vh + 32, vw / n - 12, d['etek'] - 46, k, 4, .55) + cerceve(vx + vw * i / n + 14, ust + vh + 40, vw / n - 28, d['etek'] - 62, b, 2.5, 3, .7) for i in range(n))
    s += kapi(kx, ust - 8, kw, hh + 8, m, d) + r(kx - 14, G - 12, kw + 28, 16, '#E9DFCB', 3)
    if d.get('tente'): s += awning(x - 6, y + 122, w + 12, 50, d['tente'][0], d['tente'][1], 15)
    if d.get('isik') and m == 'acik': s += ''.join(l(f'M{X} {y+22} q0 -30 26 -30', '#2B3440', 5) + p(f'M{X+14} {y-10} h30 l8 22 h-46 Z', '#2B3440') + el(X + 29, y + 46, 86, 40, '#FFE9AE', .26) for X in (x + w * .2, x + w * .5 - 28, x + w * .8 - 56))
    return s
def tas_duvar(x, w, y0, y1, f, a, b, bw=64, bh=24, seed=3, o=.5, q=.5):
    rnd = random.Random(seed); s = r(x, y0, w, y1 - y0, f); j = 0; y = y0
    while y < y1:
        X = x - (j % 2) * bw / 2
        while X < x + w:
            if rnd.random() < q: X0 = max(X, x) + 2; s += r(X0, y + 2, min(X + bw, x + w) - X0 - 2, min(bh, y1 - y) - 4, a if rnd.random() < .6 else b, 3, o)
            X += bw
        y += bh; j += 1
    return s
def balkon(x, y, w, f='#2B3440', cicek=None):
    s = r(x - 8, y, w + 16, 14, '#E6DBC6', 3) + r(x - 4, y + 14, w + 8, 6, '#000', 0, .15) + ''.join(l(f'M{X:.0f} {y-2} v-52', f, 3.4) for X in [x + i * w / 14 for i in range(15)]) + l(f'M{x-4} {y-56} H{x+w+4} M{x-4} {y-6} H{x+w+4}', f, 6) + ''.join(f'<circle cx="{x+(i+.5)*w/7:.0f}" cy="{y-30}" r="10" fill="none" stroke="{f}" stroke-width="3"/>' for i in range(7))
    if cicek: s += ''.join(c(x + 12 + j * (w - 24) / 11, y - 58 - (j % 2) * 9, 15, '#4F8A52' if j % 3 else '#6BA35E') for j in range(12)) + ''.join(c(x + 14 + j * (w - 28) / 9, y - 66 - (j % 3) * 6, 8, cicek) for j in range(10))
    return s
def kemerpen(x, y, w, h, trim, lit=False):
    a = w / 2; s = p(f'M{x-12} {y+h} V{y+a} a{a+12} {a+12} 0 0 1 {w+24} 0 V{y+h} Z', trim) + p(f'M{x} {y+h} V{y+a} a{a} {a} 0 0 1 {w} 0 V{y+h} Z', '#F6D88C' if lit else '#54788C') + p(f'M{x+w*.1} {y+h} L{x+w*.55} {y+a*.6} h{w*.2} L{x+w*.32} {y+h} Z', '#FFF', .15)
    return s + r(x + a - 4, y, 8, h, trim) + r(x, y + a + 14, w, 6, trim) + r(x - 20, y + h, w + 40, 13, trim, 3) + r(x - 16, y + h + 13, w + 32, 6, '#000', 0, .13)
def bisiklet(x, y, k, f): return grp(''.join(f'<circle cx="{X}" cy="-38" r="38" fill="none" stroke="#2B2F38" stroke-width="7"/>' + ''.join(l(f'M{X} -38 L{X+36*math.cos(a):.0f} {-38+36*math.sin(a):.0f}', '#8E98A4', 1.8) for a in [q * .785 for q in range(8)]) for X in (0, 138)) + l('M0 -38 L46 -98 H112 L64 -38 Z M46 -98 L64 -38 M112 -98 L138 -38 M112 -98 L104 -126 h22', f, 8) + l('M46 -98 L40 -112', '#2B2F38', 7) + r(20, -122, 40, 11, '#5A3A28', 5) + r(112, -118, 50, 34, '#C4925A', 5) + ''.join(c(118 + j * 13, -122 - (j % 2) * 8, 10, q) for j, q in enumerate(('#E57BA0', '#FFF', '#F4C04C'))) + c(64, -38, 9, '#2B2F38'), x, y, k)
def parke(a, b, seed=7):
    s = r(0, G, W, H - G, a) + r(0, G, W, 12, '#1E1A28', 0, .2); rnd = random.Random(seed); yy = G + 70; h = 15.; i = 0
    s += r(0, G + 58, W, 10, '#F6EBD3', 0, .9) + r(0, G + 68, W, 16, '#000', 0, .20) + r(0, G + 84, W, H, b) + ''.join(l(f'M{800+(x-800)*1.0} {G+4} L{800+(x-800)*1.09} {G+58}', '#000', 2, .13) for x in range(-100, 1800, 118)); yy = G + 90
    while yy < H:
        w = h * 3.1; X = -(i % 2) * w / 2 - 20
        while X < W:
            q = rnd.random(); s += r(X + 2, yy + 1.5, w - 4, h - 3, '#FFF' if q < .17 else '#1E1A28', h * .25, .055) if q < .34 else ''; X += w
        s += l(f'M0 {yy+h} H{W}', '#1E1A28', 1.5, .13); yy += h; h *= 1.14; i += 1
    return s
# ------------------------------------------------------------------ semtler
D = {
 'mahalle': dict(no=0, ana='#1F6B54', koyu='#123F33', acik='#2F8A6C', altin='#D9A93C', yazi='#F2C84B', kapi='#7A4A26', raf='#7A4A26', alt='#5A2A38', etek=92, tente=('#D0453A', '#FBF0DA')),
 'carsi': dict(no=1, ana='#2E6C93', koyu='#1C4664', acik='#D9B26A', altin='#E9C878', yazi='#FFE9A8', kapi='#8A4F2A', raf='#A9743C', alt='#7E2B2B', etek=84, bol=2),
 'kadikoy': dict(no=2, ana='#2B3F46', koyu='#1B2A30', acik='#4E6A72', altin='#F08A4B', yazi='#FFF1DC', kapi='#E0703A', raf='#5E4636', alt='#3A2A2A', etek=70, bol=3, solkapi=1, isik=1),
 'bagdat': dict(no=3, ana='#F3EEE4', koyu='#6B5D4E', acik='#FFFFFF', altin='#C9A24A', yazi='#FFF8E6', kapi='#B9A27E', raf='#C9A97C', alt='#E9DFCB', etek=34, bol=3, kw=210, isik=1),
 'nisantasi': dict(no=4, ana='#23242E', koyu='#12131A', acik='#C9A24A', altin='#D9B24A', yazi='#F5D88A', kapi='#3A2A22', raf='#D9B24A', alt='#3A1E2E', etek=62, bol=2, kw=200, isik=1),
}
ORTAK = gr('vit', (0, '#FBE3A8'), (1, '#E0A56E')) + gr('bos', (0, '#8C7F78'), (1, '#5E5358')) + gr('gok', (0, '#7FC0E6'), (1, '#D5EEF6'))
def mahalle(m):
    d = D['mahalle']; T = '#F3E7CF'; s = r(0, 0, W, G, '#E9D7B0') + r(0, G - 540, W, 16, T) + r(0, G - 524, W, 8, '#000', 0, .12)
    s += r(-20, 0, 330, G, '#D98F7C') + r(300, 0, 10, G, '#000', 0, .09) + r(1300, 0, 330, G, '#8FB0BC') + r(1300, 0, 8, G, '#000', 0, .09) + r(-20, G - 540, 330, 16, T) + r(1300, G - 540, 330, 16, T)
    s += window(60, 130, 130, 180, T, True, '#7A4A26', True) + window(470, 110, 140, 200, T, False, '#2C6E58', True) + window(760, 110, 140, 200, T, True, '#2C6E58') + window(1050, 110, 140, 200, T, False, '#2C6E58', True) + window(1410, 130, 130, 180, T, False, '#38617A', True)
    s += l('M610 60 Q800 104 1050 60', '#6A5A50', 3) + ''.join(p(f'M{X} {Y} h{w} v{h} h{-w} Z', f) + r(X + 4, Y - 6, 6, 14, '#C4925A') + r(X + w - 10, Y - 6, 6, 14, '#C4925A') for X, Y, w, h, f in ((660, 74, 60, 70, '#FFF'), (740, 80, 44, 84, '#D2553F'), (806, 82, 66, 60, '#4F7FB0'), (892, 80, 50, 74, '#F4C04C'), (962, 74, 40, 50, '#FFF')))
    s += grp(house_door(0, 0, 170), 74, G, 1.22) + r(1326, G - 300, 300, 300, '#F3E7CF') + cam(1344, G - 282, 300, 230, '#6D98A6') + awning(1316, G - 330, 330, 44, '#3F6C93', '#FBF0DA', 9) + t(1480, G - 356, 40, 'BERBER', '#38617A', 6)
    s += ''.join(p(f'M1330 {G-200+j*34} l22 -18 v18 l-22 18 Z', f) for j, f in enumerate(('#D0453A', '#FFF', '#2E5E9A', '#FFF', '#D0453A')))
    s += dukkan(330, 950, 500, m, d) + parke('#D8C8A8', '#8A8290') + pot(300, G + 34) + grp(cat(0, 0), 1306, G + 40, 1.35)
    return s + (bisiklet(88, G + 60, 1.2, '#2F8A6C') if m != 'kapali' else ''), ''
def lamba_cini(x, y, q, a, b, e): return l(f'M{x} -10 V{y-q}', '#5A4030', 4) + el(x, y - q, q * .4, 7, '#C9A24A') + c(x, y, q * 1.7, a, .18) + c(x, y, q, a) + ''.join(c(x + q * .62 * math.cos(g), y + q * .62 * math.sin(g), q * .2, b if i % 2 else e) for i, g in enumerate([j * .785 for j in range(8)])) + c(x, y, q * .3, e) + el(x, y + q, q * .32, 6, '#C9A24A')
def kilim(x, y, w, h, a, b, e):
    s = r(x, y, w, h, a, 3) + cerceve(x + 9, y + 9, w - 18, h - 18, e, 5, 2) + ''.join(l(f'M{x+6+j*w/11:.0f} {y+h} v15', '#F3E2C0', 3) for j in range(11)); n = max(2, int(h / 92))
    for i in range(n): Y = y + h * (i + .5) / n; s += p(f'M{x+w/2} {Y-38} L{x+w-26} {Y} L{x+w/2} {Y+38} L{x+26} {Y} Z', b) + p(f'M{x+w/2} {Y-20} L{x+w/2+w*.19} {Y} L{x+w/2} {Y+20} L{x+w/2-w*.19} {Y} Z', e)
    return s
def cini(x, y, w, n, f='#F3EAD6'): q = w / n; return r(x, y, w, q, '#2E6C93') + ''.join(p(f'M{x+(i+.5)*q} {y+4} L{x+(i+.86)*q} {y+q/2} L{x+(i+.5)*q} {y+q-4} L{x+(i+.14)*q} {y+q/2} Z', f) + c(x + (i + .5) * q, y + q / 2, q * .13, '#D0453A') for i in range(n))
def carsi(m):
    d = D['carsi']; s = r(0, 0, W, G, '#E3B878') + tas_duvar(0, W, 0, G, '#E0B474', '#C4925A', '#F0CE94', 74, 30, 5, .45, .4)
    s += p(f'M-60 {G} V360 Q800 -330 1660 360 V-20 H-60 Z', '#F6E3B4') + l('M-60 372 Q800 -318 1660 372', '#2E6C93', 26) + l('M-60 372 Q800 -318 1660 372', '#F3EAD6', 8, 1, 'stroke-dasharray="4 26"') + l('M-60 330 Q800 -360 1660 330', '#B5382C', 9)
    for i in range(23):
        u = (i + .5) / 23; X = -60 + 1720 * u; Y = 360 * (1 - u)**2 - 660 * u * (1 - u) + 360 * u * u - 74
        if Y > -30: s += grp(p('M0 -24 Q14 -8 0 0 Q-14 -8 0 -24 Z M0 24 Q14 8 0 0 Q-14 8 0 24 Z M-24 0 Q-8 14 0 0 Q-8 -14 -24 0 Z M24 0 Q8 14 0 0 Q8 -14 24 0 Z', '#B5382C') + c(0, 0, 6, '#2E6C93'), X, Y, 1.1)
    s += r(-10, 420, 320, G - 420, '#7A4A2B') + r(12, 444, 276, G - 444, '#4A2E22') + kilim(24, 456, 118, 380, '#A3271F', '#1F3A5E', '#E9C878') + kilim(156, 456, 118, 330, '#1F4E5E', '#B5532C', '#F3E2C0') + ''.join(r(20 + (i % 2) * 14, G - 24 * (i + 1), 250, 24, f, 11) + c(270 + (i % 2) * 14, G - 24 * i - 12, 11, '#F3E2C0') for i, f in enumerate(('#A3271F', '#2E6C93', '#C98F3E')))
    s += r(1300, 420, 320, G - 420, '#7A4A2B') + r(1322, 444, 290, G - 444, '#3A2430') + r(1322, G - 90, 290, 90, '#8A5A34') + r(1316, G - 100, 300, 16, '#C98F4E') + ''.join(p(f'M{1340+j*50} {G-100} q-10 -40 14 -46 l-3 -20 h16 l-3 20 q24 6 14 46 Z', f) for j, f in enumerate(('#C9A24A', '#D9D3C8', '#B5652E', '#C9A24A', '#D9D3C8')))
    s += dukkan(330, 950, 520, m, d) + cini(330, G - 566, 950, 19) + r(322, G - 572, 966, 8, '#D9B26A') + r(322, G - 518, 966, 8, '#D9B26A')
    for X, Y, q, a, b, e in ((1372, 510, 34, '#D0453A', '#F4C04C', '#FFF1D0'), (1462, 580, 40, '#2E86AB', '#FFF1D0', '#F4C04C'), (1552, 500, 32, '#4F9A62', '#FFF1D0', '#D0453A'), (1410, 670, 28, '#E08A2C', '#FFF1D0', '#2E6C93'), (1540, 690, 30, '#8A4A86', '#F4C04C', '#FFF1D0'), (250, 250, 40, '#E08A2C', '#FFF1D0', '#B5382C'), (800, 190, 52, '#D0453A', '#F4C04C', '#FFF1D0'), (520, 224, 36, '#2E86AB', '#F4C04C', '#FFF1D0'), (1080, 224, 36, '#4F9A62', '#F4C04C', '#FFF1D0')): s += lamba_cini(X, Y, q, a, b, e)
    s += tas(640, G, 'url(#yol)', '#7A5A48', '#8A6A58', w=.5, st=.5, oa=.13, ob=.09) + r(0, G, W, 12, '#1E1A28', 0, .2)
    return s, gr('yol', (0, '#CDB59A'), (1, '#A88C76'))
def kadikoy(m):
    d = D['kadikoy']; s = r(0, 0, W, G, 'url(#gok)') + tas_duvar(320, 970, -10, G, '#A8503A', '#8E3F2E', '#C06A4C', 58, 22, 9, .7, .75) + r(320, G - 560, 970, 24, '#D9CDB8') + r(320, G - 536, 970, 8, '#000', 0, .2)
    for X in (380, 690, 1000):
        s += r(X - 12, 70, 244, 236, '#2B3440', 3) + r(X, 82, 220, 212, '#6F9DB0') + parla(X, 82, 220, 212) + ''.join(r(X + i * 55 - 3, 82, 6, 212, '#2B3440') for i in range(1, 4)) + ''.join(r(X, 82 + i * 71 - 3, 220, 6, '#2B3440') for i in (1, 2)) + r(X - 20, 306, 260, 14, '#D9CDB8', 3)
        if X == 690: s += ''.join(c(X + 20 + j * 22, 298 - (j % 2) * 8, 15, '#4F8A52') for j in range(9))
    s += r(-10, 0, 330, G, '#F0C24E') + r(310, 0, 10, G, '#000', 0, .1)                       # duvar resmi: kedi
    s += c(150, 250, 128, '#E8703A') + p('M20 560 Q20 330 150 330 Q290 330 290 560 Z', '#2F3E5E') + c(155, 300, 96, '#2F3E5E') + p('M66 270 L62 160 L136 218 Z M244 270 L248 160 L174 218 Z', '#2F3E5E') + ''.join(el(X, 292, 22, 26, '#F6E8C0') + el(X, 294, 8, 20, '#1B2434') for X in (118, 192)) + p('M146 326 h18 l-9 11 Z', '#E57BA0') + l('M155 338 q-14 18 -28 6 M155 338 q14 18 28 6 M88 330 L40 318 M88 342 L42 348 M222 330 L270 318 M222 342 L268 348', '#F6E8C0', 4) + ''.join(c(X, Y, 9, '#FFF1D0') for X, Y in ((40, 120), (270, 90), (60, 480), (250, 500), (150, 70)))
    s += r(-10, 560, 330, G - 560, '#5E4636') + r(14, 640, 200, G - 640, '#2B2024') + cam(26, 652, 176, 180, '#F0CE88', .25) + r(232, 640, 76, G - 640, '#3E8050') + r(244, 656, 52, 130, '#F2D58A') + t(150, 616, 40, 'KAHVECİ', '#FFE9B8', 4) + p('M86 800 h60 q0 40 -30 40 q-30 0 -30 -40 Z M146 806 q22 2 18 18 q-6 10 -24 8', '#FFF') + l('M104 786 q8 -12 0 -24 M122 786 q8 -12 0 -24', '#FFF', 4, .8)
    s += r(1290, 0, 330, G, '#5E8E93') + r(1290, 0, 9, G, '#000', 0, .12) + kemerpen(1370, 90, 150, 220, '#EAE2D2', True) + r(1310, 560, 310, G - 560, '#3A2A4A') + t(1470, 616, 42, 'PLAKÇI', '#F4C04C', 6) + r(1330, 640, 300, 200, '#241A30') + ''.join(c(X, Y, 44, '#111') + c(X, Y, 17, f) + c(X, Y, 4, '#FFF') + f'<circle cx="{X}" cy="{Y}" r="32" fill="none" stroke="#444" stroke-width="2"/>' for X, Y, f in ((1390, 700, '#D0453A'), (1492, 716, '#F4C04C'), (1590, 696, '#2E86AB'), (1440, 792, '#4F9A62'), (1544, 796, '#E57BA0')))
    s += dukkan(330, 950, 505, m, d) + parke('#C2B8AE', '#7E7884', 11)
    for i in range(2):                                    # sokak ışıkları
        s += l(f'M-20 {300+i*44} Q800 {388+i*20} 1620 {270+i*50}', '#3A3440', 3, .9)
        for j in range(19): u = (j + .5) / 19; X = -20 + 1640 * u; Y = (300 + i * 44) * (1 - u)**2 + 2 * (388 + i * 20) * u * (1 - u) + (270 + i * 50) * u * u; s += c(X, Y + 10, 17, '#FFE9AE', .28) + c(X, Y + 10, 8, '#FFF3C4')
    s += ''.join(r(0, G + 150 + j * 74, W, 13, '#55505E') + r(0, G + 150 + j * 74, W, 5, '#DCE2E8') for j in (0, 1))
    return s + bisiklet(1318, G + 56, 1.28, '#F08A4B') + p(f'M226 {G+40} l22 -120 h64 l22 120 Z', '#2B2024') + r(246, G - 74, 68, 84, '#3E5E4A', 3) + t(280, G - 40, 19, 'FİLTRE', '#FFF1D0', 1) + t(280, G - 14, 19, 'KAHVE', '#FFF1D0', 1), ''
def bagdat(m):
    d = D['bagdat']; s = r(0, 0, W, G, 'url(#gok)') + cloud(180, 90, 1.2, .9, '#FFF') + cloud(1440, 60, 1., .85, '#FFF')
    s += r(300, -10, 1010, G + 10, '#FBF7EF') + r(300, -10, 1010, 40, '#E4DACA') + ''.join(r(300, Y, 1010, 3, '#DDD2C0') for Y in (120, 210, 300)) + r(280, G - 560, 1050, 26, '#FFFFFF', 3) + r(280, G - 534, 1050, 8, '#000', 0, .13)
    for X in (350, 690, 1030):
        s += r(X - 10, 60, 250, 284, '#B9AE9C') + r(X, 70, 230, 274, '#8CC0D2') + parla(X, 70, 230, 274, .2) + r(X + 111, 70, 8, 274, '#B9AE9C') + r(X - 26, 250, 282, 94, '#DDF0F5', 2, .62) + r(X - 26, 246, 282, 8, '#9AA4AE') + ''.join(c(X - 10 + j * 25, 246 - (j % 2) * 10, 17, '#4F8A52' if j % 3 else '#7DB36A') for j in range(11))
    s += r(-10, 200, 310, G, '#E8D9C0') + r(-10, 200, 310, 20, '#FFF') + cam(30, 270, 100, 130, '#7FB4C8') + cam(170, 270, 100, 130, '#7FB4C8') + r(-10, 470, 310, G, '#7A5A48') + cam(10, 560, 270, 345, '#EFCF95', .3) + t(145, 530, 44, 'KAFE', '#FFF1D0', 8)
    s += r(1310, 160, 310, G, '#DDE4E8') + r(1310, 160, 310, 20, '#FFF') + cam(1350, 230, 100, 150, '#7FB4C8') + cam(1490, 230, 100, 150, '#7FB4C8') + r(1310, 470, 310, G, '#C98A8A') + cam(1330, 560, 280, 345, '#FBE6E0', .3) + t(1470, 530, 44, 'BUTİK', '#FFF6EE', 8) + ''.join(p(f'M{X} 660 q26 -20 52 0 l-6 60 l22 110 h-84 l22 -110 Z', f) + r(X + 22, 830, 8, 70, '#9AA4AE') + c(X + 26, 636, 17, '#EAD2C0') for X, f in ((1382, '#2E5E7A'), (1500, '#D0453A')))
    s += dukkan(330, 950, 515, m, d) + r(0, G, W, H - G, 'url(#yol)') + r(0, G, W, 12, '#1E1A28', 0, .16) + tas(640, G, 'url(#yol)', '#8A7F72', '#A89C8C', w=.62, st=.6, oa=.16, ob=.05)
    s += agac(232, G + 60, 1.65) + agac(1372, G + 60, 1.65, '#5C9A58', '#437A4C', '#8FC27A')
    q = ''.join(p(f'M{105-150+i*50} {G-150} Q{105+(-150+i*50)*.55:.0f} {G-262} 105 {G-272} Q{105+(-100+i*50)*.55:.0f} {G-262} {105-100+i*50} {G-150} q-25 20 -50 0 Z', '#FBF0DA' if i % 2 else '#D0453A') for i in range(6))
    return s + el(105, G + 86, 80, 12, '#1E1A28', .15) + r(99, G - 260, 12, 342, '#8E98A4') + r(60, G + 70, 90, 14, '#5A6472', 5) + q + c(105, G - 274, 8, '#8E98A4'), gr('yol', (0, '#E2D8C8'), (1, '#BDB1A2'))
def nisantasi(m):
    d = D['nisantasi']; T = '#F6EEDC'; s = r(0, 0, W, G, '#E9DDC4') + ''.join(r(310, Y, 980, 3, '#CDBE9F') for Y in range(20, 380, 46)) + r(300, G - 566, 1000, 30, T, 3) + r(300, G - 536, 1000, 8, '#000', 0, .14) + ''.join(r(X, G - 536, 26, 22, T, 3) for X in range(320, 1290, 62))
    for X, q in ((392, '#E57BA0'), (725, '#D0453A'), (1058, '#E57BA0')): s += kemerpen(X, 30, 150, 260, T, X == 725) + p(f'M{X+75} -6 l22 26 h-44 Z', T) + c(X + 75, 14, 7, '#C9A24A') + balkon(X - 34, 318, 218, '#23242E', q)
    s += r(-10, 0, 320, G, '#C9B7A6') + r(300, 0, 10, G, '#000', 0, .12) + kemerpen(80, 60, 140, 240, T) + r(-10, 470, 312, G, '#5E2B3A') + r(10, 560, 270, 345, '#2A1420') + r(22, 572, 246, 333, '#F6D9C8') + t(126, 530, 35, 'MÜCEVHER', '#F5D88A', 2) + ''.join(p(f'M{X-44} 792 Q{X-46} 726 {X-15} 716 V690 q15 -10 30 0 V716 Q{X+46} 726 {X+44} 792 Z', '#3A1E2E') + ''.join(c(X + 27 * math.sin(a), 722 + 30 * math.cos(a), 5, '#FFF') for a in [-1.35 + j * .39 for j in range(8)]) + c(X, 760, 8, f) + r(X - 48, 790, 96, 115, '#EED2BE') + r(X - 48, 790, 96, 10, '#C9A24A') for X, f in ((86, '#2E86AB'), (206, '#D0453A')))
    s += r(1290, 0, 330, G, '#B9C2C6') + r(1290, 0, 9, G, '#000', 0, .12) + kemerpen(1390, 60, 140, 240, T, True) + r(1298, 470, 320, G, '#1F4A44') + r(1320, 560, 290, 345, '#12302C') + r(1332, 572, 290, 333, '#F3E3C4') + t(1470, 532, 42, 'TERZİ', '#F5D88A', 10) + ''.join(p(f'M{X-46} 700 q46 -34 92 0 l-8 190 h-76 Z', f) + p(f'M{X-14} 684 L{X} 760 L{X+14} 684 Z', '#FFF') + l(f'M{X} 694 V752', q, 7) + r(X - 5, 660, 10, 26, '#8A5A34') + r(X - 3, 890, 6, 15, '#8A5A34') for X, f, q in ((1400, '#2B2F48', '#B5382C'), (1530, '#5A4636', '#2E6C93')))
    s += dukkan(330, 950, 515, m, d) + tas(640, G, 'url(#yol)', '#3A3240', '#8A8490', w=.42, st=.5, oa=.16, ob=.14) + r(0, G, W, 12, '#1E1A28', 0, .22)
    kx = 330 + 950 - 200 - 26; s += p(f'M{kx-4} {G+4} H{kx+204} L{kx+270} {H} H{kx+20} Z', '#8E1F2E') + l(f'M{kx+6} {G+4} L{kx+34} {H} M{kx+194} {G+4} L{kx+254} {H}', '#D9B24A', 5)
    s += ''.join(grp(topiar(0, 0, 1.0), X, G + 34, 1.0) for X in (kx - 46, 1330)) + lamp(286, G + 60)
    return s, gr('yol', (0, '#CFC8C0'), (1, '#9A939C'))
SEMT = dict(mahalle=mahalle, carsi=carsi, kadikoy=kadikoy, bagdat=bagdat, nisantasi=nisantasi)
def dis(ad, m, gece=False):
    s, d = SEMT[ad](m); d = ORTAK + d
    if gece: s, q = gecele(ad, m, s); d += q
    return out(s, d)
def gecele(ad, m, s):
    """Akşam: her yer laciverte döner, vitrin, tabela ve lambalar aydınlık kalır."""
    d = D[ad]; x, w = 330, 950; h = {'mahalle': 500, 'carsi': 520, 'kadikoy': 505}.get(ad, 515); y = G - h; ust = y + 136; kw = d.get('kw', 190); vw = w - kw - 78; sk = d.get('solkapi'); vx = x + kw + 52 if sk else x + 26; vh = h - 136 - d['etek']; kx = x + 26 if sk else x + w - kw - 26; tn = 42 if d.get('tente') else 0
    q = gr('gc', *(((0, '#6A5F9A'), (1, '#5C5290')) if ad == 'carsi' else ((0, '#46539A'), (.45, '#565CA8'), (1, '#4C4A8A')))) + rad('hl', '#FFD98A', .8)
    dl = f'M{vx} {ust+tn} h{vw} v{vh-tn} h{-vw} Z M{kx+26} {ust+20+tn} h{kw-52} v{(h-128)*.56-tn:.0f} h{-(kw-52)} Z' + (f' M{x+30} {y+35} h{w-60} v74 h{-(w-60)} Z' if m == 'acik' else '')
    isikli = {'mahalle': [(60, 130, 130, 180), (760, 110, 140, 200)], 'kadikoy': [(690, 82, 220, 212), (26, 652, 176, 180), (244, 656, 52, 130)], 'bagdat': [(1030, 70, 230, 176)], 'nisantasi': [(22, 572, 246, 333), (1376, 572, 224, 333)]}.get(ad, [])
    dl += ''.join(f' M{a} {b} h{e} v{g} h{-e} Z' for a, b, e, g in isikli)
    s += f'<path d="M0 0 H{W} V{H} H0 Z {dl}" fill-rule="evenodd" fill="url(#gc)" style="mix-blend-mode:multiply"/>'
    s += ''.join(r(a, b, e, g, '#FFD98A', 0, .45) for a, b, e, g in isikli)
    isik = '#FFD98A'; s += p(f'M{vx} {G} H{vx+vw} L{vx+vw+110} {H} H{vx-110} Z', isik, .17) + p(f'M{kx+20} {G} H{kx+kw-20} L{kx+kw+30} {H} H{kx-30} Z', isik, .15) + el(vx + vw / 2, ust + vh * .55, vw * .8, vh * 1.1, 'url(#hl)', .42)
    L = {'mahalle': [], 'carsi': [(1372, 510, 90), (1462, 580, 100), (1552, 500, 90), (250, 250, 110), (800, 190, 150), (520, 224, 100), (1080, 224, 100)], 'kadikoy': [(X, 350 - abs(X - 800) * .05, 46) for X in range(40, 1600, 86)], 'bagdat': [], 'nisantasi': [(286, G - 492, 170)]}[ad]
    if ad == 'mahalle': s += lamp(1316, G + 60) + el(1316, G - 488, 190, 170, 'url(#hl)', .9); L = []
    return s + ''.join(el(a, b, e, e, 'url(#hl)', .85) for a, b, e in L), q
# ------------------------------------------------------------------ içeriden
def oda(u, v, sag=False):                                 # yan duvarda nokta: u 0 dip, 1 ön; v 0 tavan, 1 yer
    X = 380 - 380 * u; a, b = 250 - 280 * u, 800 + 217 * u; return (1600 - X if sag else X), a + (b - a) * v
def yanq(u0, v0, u1, v1, f, sag=False, o=1): return p('M' + ' L'.join('%.1f %.1f' % oda(u, v, sag) for u, v in ((u0, v0), (u1, v0), (u1, v1), (u0, v1))) + ' Z', f, o)
def zemin(tip, a, b, k):
    Q = 'M380 800 H1220 L1600 1017 V1200 H0 V1017 Z'; s = p(Q, a); ys = [800, 826, 860, 906, 968, 1052, 1166, 1320]
    if tip == 'tahta':
        for j in range(-16, 17):
            X = 800 + j * 62; s += l(f'M{X} 800 L{800+(X-800)*2.75:.0f} 1260', k, 2.6, .5)
            for i in range(0, 7, 2): yy = ys[i + (j % 2)] if i + (j % 2) < 8 else 1300; q = 1 + (yy - 800) / 263; s += l(f'M{800+j*62*q:.0f} {yy} H{800+(j+1)*62*q:.0f}', k, 2.6, .5)
            if j % 3 == 0: s += p(f'M{X} 800 h62 L{800+(X+62-800)*2.75:.0f} 1260 H{800+(X-800)*2.75:.0f} Z', b, .5)
    else:
        n = 9 if tip == 'dama' else 7
        for i in range(7):
            y0, y1 = ys[i], ys[i + 1]; q0, q1 = 1 + (y0 - 800) / 263, 1 + (y1 - 800) / 263
            for j in range(-n - 3, n + 3):
                if (i + j) % 2 == 0: g = 840 / n / 1; s += p(f'M{800+j*g*q0:.0f} {y0} h{g*q0:.0f} L{800+(j+1)*g*q1:.0f} {y1} H{800+j*g*q1:.0f} Z', b, 1 if tip == 'dama' else .45)
            s += l(f'M0 {y0} H1600', k, 2, .3)
    return f'<clipPath id="zm"><path d="{Q}"/></clipPath><g clip-path="url(#zm)">{s}</g>'
DISARI = dict(mahalle=('#BFE3F0', '#E0A392', '#F6DE9A'), carsi=('#F6E3B4', '#DDAE70', '#8A4F2A'), kadikoy=('#BFE3F0', '#E8C15A', '#5E8E93'), bagdat=('#BFE3F0', '#EFE6D6', '#8CC0D2'), nisantasi=('#CFE3EE', '#E4D6BA', '#5A7688'))
def ic(ad):
    d = D[ad]; tv = '#F3EDE0'
    if ad == 'mahalle': dv, yn, dg = '#3F7F68', '#356E5A', ''.join(r(380 + i * 42, 250, 18, 550, '#4B8D75') for i in range(20)); z = zemin('tahta', '#B98A5A', '#A67646', '#6B4426')
    elif ad == 'carsi': dv, yn, dg = '#E6BE84', '#D3A668', tas_duvar(380, 840, 250, 800, '#E6BE84', '#D09E62', '#F2D29C', 66, 28, 4, .55, .45); z = zemin('karo', '#C98A62', '#B5744E', '#6B4426')
    elif ad == 'kadikoy': dv, yn, dg = '#B25A42', '#994934', tas_duvar(380, 840, 250, 800, '#B25A42', '#96432F', '#C9745A', 58, 22, 8, .7, .75); z = zemin('karo', '#A8A4A2', '#B8B4B0', '#4A4650')
    elif ad == 'bagdat': dv, yn, dg = '#F6EFE2', '#E6DCCA', ''.join(cerceve(396 + i * 137, y, 121, h, '#DCCFB8', 5) for i in range(6) for y, h in ((270, 210), (500, 210))); z = zemin('karo', '#F3EDE4', '#DDD3C6', '#A89C8C')
    else: dv, yn, dg = '#2C3860', '#222B4C', ''.join(cerceve(396 + i * 137, y, 121, h, '#C9A24A', 3.5, 3, .8) + p(f'M{396+i*137+60} {y+h/2-26} l12 26 l-12 26 l-12 -26 Z', '#C9A24A', .8) for i in range(6) for y, h in ((270, 210), (500, 210))); z = zemin('dama', '#F0EAE0', '#34343F', '#1B1B22')
    s = r(0, 0, W, H, tv) + p('M0 -30 L380 250 H1220 L1600 -30 V-40 H0 Z', tv) + p('M0 -30 L380 250 H1220 L1600 -30 L1220 236 H380 Z', '#000', .05) + r(380, 250, 840, 550, dv) + dg
    s += p('M0 -30 L380 250 V800 L0 1017 Z', yn) + p('M1600 -30 L1220 250 V800 L1600 1017 Z', yn) + z
    sp = {'mahalle': '#7A4A26', 'carsi': '#2E6C93', 'kadikoy': '#2B3440', 'bagdat': '#FFFFFF', 'nisantasi': '#1A1D2C'}[ad]
    s += r(380, 772, 840, 28, sp) + yanq(0, .949, 1, .975, sp) + yanq(0, .949, 1, .975, sp, True) + r(380, 250, 840, 16, sp if ad != 'kadikoy' else '#6A7480') + p('M0 -30 L380 250 V266 L0 -2 Z M1600 -30 L1220 250 V266 L1600 -2 Z', sp)
    s += p('M0 -30 L380 250 V800 L0 1017 Z', '#000', .07) + r(380, 266, 840, 26, '#000', 0, .06)
    # sol duvarda sokak penceresi ve yere düşen ışık
    s += yanq(.18, .20, .86, .80, sp) + yanq(.22, .24, .82, .76, DISARI[ad][0]) + yanq(.22, .50, .82, .76, DISARI[ad][1]) + ''.join(yanq(u, .56, u + .07, .68, DISARI[ad][2]) for u in (.27, .39, .57, .69)) + yanq(.30, .24, .42, .76, '#FFF', False, .3) + yanq(.505, .22, .535, .78, sp) + yanq(.2, .47, .84, .49, sp)
    s += p('M330 836 L560 812 L1010 1010 L640 1110 Z', '#FFF3C4', .34) + p('M452 823 L468 821 L850 1052 L824 1060 Z', '#000', .10)
    # sağ duvarda boş raflar
    for v in (.24, .40, .56): s += yanq(.10, v, .84, v + .020, d['raf'], True) + yanq(.10, v + .020, .84, v + .034, '#000', True, .16)
    for u in (.12, .47, .82): s += yanq(u, .20, u + .02, .74, d['raf'], True)
    X, Y = oda(.30, .40, True); s += koli(X - 40, Y + 3, 62, 44); X, Y = oda(.68, .56, True); s += ''.join(r(X - 40 + i * 2, Y - 14 * (i + 1) + 5, 74 - i * 6, 12, q, 2) for i, q in enumerate(('#D0453A', '#2E6C93', '#F4C04C')))
    # dip duvar: semte göre
    if ad == 'mahalle': s += r(470, 640, 170, 124, '#EDE6D8', 6) + ''.join(r(478 + i * 23, 648, 15, 108, '#D5CCBA', 6) for i in range(7)) + r(1010, 330, 120, 150, '#FFF', 3) + r(1010, 330, 120, 34, '#D0453A', 3) + t(1070, 356, 22, 'TAKVİM', '#FFF', 1) + t(1070, 444, 66, '7', '#2A2A33', 0)
    if ad == 'carsi':
        for X0 in (450, 960): s += p(f'M{X0-14} 772 V420 a109 109 0 0 1 218 0 V772 Z', '#2E6C93') + l(f'M{X0-7} 772 V420 a102 102 0 0 1 204 0 V772', '#F3EAD6', 6, 1, 'stroke-dasharray="3 14"') + p(f'M{X0} 772 V420 a95 95 0 0 1 190 0 V772 Z', '#9A6E44') + r(X0, 560, 190, 12, '#C98F4E')
        s += lamba_cini(800, 210, 46, '#D0453A', '#F4C04C', '#FFF1D0')
    if ad == 'kadikoy': s += r(440, 330, 330, 260, '#2B3440') + r(452, 342, 306, 236, '#A9D6E4') + p('M452 578 V500 l60 -50 l50 34 l70 -80 l126 90 V578 Z', '#7FA0A8') + ''.join(r(452 + i * 76.5 - 3, 342, 6, 236, '#2B3440') for i in (1, 2, 3)) + r(452, 418, 306, 6, '#2B3440') + r(452, 496, 306, 6, '#2B3440') + l('M1180 250 V772 M380 300 H1220', '#8E98A4', 14) + ''.join(r(X0, 292, 18, 18, '#6A7480', 2) for X0 in (560, 900, 1172))
    if ad == 'bagdat': s += r(560, 320, 480, 380, '#FFF', 4) + r(574, 334, 452, 352, '#A9D8EC') + cloud(720, 420, .8, .9, '#FFF') + '<clipPath id="pn"><path d="M574 334 H1026 V686 H574 Z"/></clipPath><g clip-path="url(#pn)">' + ''.join(c(X0, 640 - (i % 2) * 26, 58, '#6FAF6A' if i % 2 else '#5C9A58') for i, X0 in enumerate(range(600, 1040, 70))) + '</g>' + r(574, 686, 452, 14, '#FFF') + r(796, 334, 10, 352, '#FFF') + r(1026, 334, 14, 366, '#FFF') + r(560, 700, 480, 14, '#E6DCCA')
    if ad == 'nisantasi': s += r(640, 470, 320, 302, '#EDE6DC', 4) + r(620, 456, 360, 26, '#FFFFFF', 4) + p('M700 772 V640 a100 90 0 0 1 200 0 V772 Z', '#1B1B22') + r(700, 300, 200, 140, '#C9A24A', 6) + r(714, 314, 172, 112, '#A9C9D6', 3) + p('M714 426 V380 l50 -26 l40 20 l82 -34 V426 Z', '#7FA0B4') + l('M800 -20 V96', '#C9A24A', 6) + ''.join(l(f'M800 96 Q{800+q*.5} 190 {800+q} 140', '#C9A24A', 6) + r(800 + q - 7, 112, 14, 28, '#FFF6E0', 3) + c(800 + q, 104, 34, '#FFE7A6', .3) + c(800 + q, 104, 9, '#FFF1C0') for q in (-120, -62, 62, 120)) + c(800, 156, 16, '#C9A24A')
    if ad != 'nisantasi' and ad != 'carsi': s += ampul(800, -20, 176)
    # bırakılan tezgâh, merdiven, boya, koliler
    if ad != 'nisantasi': tz = {'bagdat': '#C9A97C', 'carsi': '#8A4F2A', 'kadikoy': '#5E4636'}.get(ad, '#7A4A26'); s += el(806, 842, 226, 16, '#1E1A28', .22) + r(600, 690, 410, 146, tz, 4) + r(588, 676, 434, 20, '#F3E7CF', 4) + ''.join(cerceve(616 + i * 130, 712, 118, 104, '#000', 4, 3, .22) for i in range(3))
    s += el(1240, 930, 130, 14, '#1E1A28', .2) + merdiven(1120, 934, 420) + kova(1068, 948, 1.15, '#F4C04C') + kova(1150, 978, 1.0, '#E8703A')
    s += el(312, 1010, 170, 18, '#1E1A28', .2) + koli(180, 1010, 170, 126) + koli(330, 1026, 130, 96) + koli(204, 886, 116, 84)
    return out(s, ORTAK)
if __name__ == '__main__':
    for a in (sys.argv[1:] or list(D)):
        ad, _, m = a.partition(':')
        for q in ([m] if m else ['ilan', 'acik', 'kapali', 'gece', 'aksam', 'ic']):
            save(f'{ad}_{q}.png', ic(ad) if q == 'ic' else dis(ad, {'gece': 'ilan', 'aksam': 'acik'}.get(q, q), q in ('gece', 'aksam')))
