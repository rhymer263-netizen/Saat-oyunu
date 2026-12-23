"""Sarı Site'nin atölye ve fabrika resimleri: satılık (ilan) ve çalışırken (acik), dıştan, içeriden, akşam.
   Deneme: python atolye.py fabrika:acik  ->  fabrika_acik.png"""
import math, sys
from sokak import r, p, l, c, t, watch, cat, pot, W, H, save
from bogaz import cloud, gull
from manzara import gr, rad, grp, out, tas, cam, agac, topiar
from dukkan import G, ORTAK, SAATLER, el, cerceve, parla, koli, merdiven, ampul, tas_duvar, bisiklet, parke, oda, yanq, zemin
def levha(x, y, q, alt):
    """Sarı ilan levhası (x orta, y üst kenar, q genişlik)."""
    X = x - q / 2; s = r(X + 6, y + 8, q, q * .56, '#000', 6, .25) + r(X, y, q, q * .56, '#FFD43B', 6) + r(X, y, q, q * .13, '#2A2200', 6) + t(x, y + q * .098, q * .078, 'SAHİBİNDEN', '#FFD43B', q * .012)
    return s + t(x, y + q * .325, q * .165, 'SATILIK', '#2A2200', 2) + t(x, y + q * .475, q * .09, alt, '#2A2200', 2) + ''.join(c(a, y + q * .17, 5, '#D0453A') for a in (X + 14, X + q - 14))
def saat(x, y, q, kasa='#2B2F38', yuz='#FFF6E0', on=True):
    s = c(x, y, q * 1.16, kasa) + c(x, y, q * 1.04, '#D9B24A') + c(x, y, q, yuz)
    for i in range(12): a = i * math.pi / 6; k = .16 if i % 3 == 0 else .08; s += l(f'M{x+q*.9*math.sin(a):.1f} {y-q*.9*math.cos(a):.1f} L{x+q*(.9-k)*math.sin(a):.1f} {y-q*(.9-k)*math.cos(a):.1f}', '#2B2F38', q * (.07 if i % 3 == 0 else .04))
    for a, u, w in ((-1.02, .5, .09), (1.02, .74, .06)): s += l(f'M{x} {y} L{x+q*u*math.sin(a):.1f} {y-q*u*math.cos(a):.1f}', '#2B2F38', q * w)
    return s + c(x, y, q * .08, '#D0453A')
def cark(x, y, q, f, dis=12, bos='#000'):
    s = ''.join(f'<rect x="{x-q*.13:.1f}" y="{y-q*1.2:.1f}" width="{q*.26:.1f}" height="{q*.4:.1f}" rx="2" fill="{f}" transform="rotate({i*360/dis:.1f} {x} {y})"/>' for i in range(dis))
    return s + c(x, y, q, f) + c(x, y, q * .66, bos, .25) + ''.join(l(f'M{x} {y} L{x+q*.8*math.cos(a):.1f} {y+q*.8*math.sin(a):.1f}', f, q * .16) for a in [i * math.pi * 2 / 5 for i in range(5)]) + c(x, y, q * .26, f) + c(x, y, q * .1, bos, .4)
def aplik(x, y, on, f='#22332E', q=1.0):                 # duvardan çıkan sac lamba
    return l(f'M{x} {y} q0 {-34*q} {30*q} {-34*q}', f, 6 * q) + p(f'M{x+14*q} {y-46*q} h{34*q} l{16*q} {30*q} h{-66*q} Z', f) + (el(x + 31 * q, y - 12 * q, 24 * q, 8 * q, '#FFF1C0') + el(x + 31 * q, y + 14 * q, 120 * q, 110 * q, 'url(#isk)') if on else el(x + 31 * q, y - 14 * q, 24 * q, 7 * q, '#B9BEC4'))
def sarkit(x, y0, y1, on, f='#2F6E58', q=1.0):           # tavandan sarkan sac lamba
    s = l(f'M{x} {y0} V{y1-30*q}', '#2B2F38', 4) + p(f'M{x-15*q} {y1-34*q} h{30*q} l{30*q} {34*q} h{-90*q} Z', f) + r(x - 47 * q, y1 - 3 * q, 94 * q, 7 * q, '#000', 2, .22)
    return s + (p(f'M{x-44*q} {y1+3*q} h{88*q} l{70*q} {170*q} h{-228*q} Z', '#FFE9AE', .2) + el(x, y1 + 4 * q, 34 * q, 9 * q, '#FFF3C8') if on else el(x, y1 + 3 * q, 32 * q, 7 * q, '#C9CED2'))
def alet(i, x, y, k=1.0):                                # panodaki el aletleri
    A = [r(-7, -52, 14, 44, '#D0453A', 5) + r(-3, -10, 6, 52, '#B9C0C8', 2), r(-7, -52, 14, 44, '#2E86AB', 5) + r(-3, -10, 6, 52, '#B9C0C8', 2), r(-7, -52, 14, 44, '#F4C04C', 5) + r(-3, -10, 6, 52, '#B9C0C8', 2),
         r(-5, -34, 10, 78, '#9A6234', 4) + r(-28, -52, 56, 22, '#8E98A4', 4), l('M-13 44 Q-17 6 -2 -8 L-10 -50 M13 44 Q17 6 2 -8 L10 -50', '#D0453A', 9) + l('M-3 -8 L-9 -50 M3 -8 L9 -50', '#8E98A4', 9) + c(0, -6, 7, '#5A6472'),
         r(-8, 2, 16, 42, '#C98F3E', 5) + p('M-8 2 V-50 H8 V2 Z', '#AEB6BF') + ''.join(l(f'M-7 {-44+j*9} L7 {-50+j*9}', '#7E8894', 2) for j in range(5)), f'<circle cx="0" cy="-22" r="24" fill="#BFE0EA" stroke="#2B2F38" stroke-width="8"/>' + r(-6, 6, 12, 42, '#2B2F38', 5), l('M-6 46 L-9 -4 L-2 -50 M6 46 L9 -4 L2 -50', '#C5CAD0', 5)]
    return grp(A[i % 8], x, y, k)
def mikroskop(x, y, k=1.0): return grp(r(-46, -12, 92, 12, '#2B3440', 4) + p('M-34 -12 q-8 -60 22 -92 l16 12 q-24 26 -18 80 Z', '#E8ECEF') + r(-14, -52, 54, 9, '#2B3440', 2) + grp(r(-13, -46, 26, 74, '#F6F8FA', 5) + r(-9, -70, 18, 26, '#2B3440', 3) + r(-9, 26, 18, 18, '#8E98A4', 2), 8, -104, 1, '') + c(-22, -34, 9, '#D9B24A'), x, y, k)
def tezgah(x, y, w, h, ust='#B98A4E', on='#7A4A26', koyu='#5A3418', cek=4):
    s = r(x + 6, y + 18, w - 12, h - 18, on, 3) + r(x - 10, y, w + 20, 22, ust, 4) + r(x - 10, y + 22, w + 20, 7, '#000', 0, .2)
    q = w / cek; return s + ''.join(cerceve(x + 18 + i * q, y + 44, q - 36, min(46, h * .34), koyu, 4, 4, .8) + r(x + i * q + q / 2 - 16, y + 60, 32, 8, '#E8C25A', 4) for i in range(cek))
def mandren(x, y, k=1.0): return grp(r(-34, -14, 68, 14, '#3E5A6A', 3) + r(-22, -44, 44, 34, '#4F7486', 4) + r(-52, -60, 40, 26, '#5E8698', 4) + r(14, -60, 40, 26, '#5E8698', 4) + r(-12, -56, 26, 14, '#8E98A4') + l('M54 -48 h34 M88 -66 v36', '#AEB6BF', 7), x, y, k)
# ------------------------------------------------------------------ akşam
def karart(s, acikta, hale, renk=('#46539A', '#565CA8', '#4C4A8A')):
    """Her yeri laciverte döndürür; acikta yollarının içi aydınlık kalır, hale noktaları (x, y, r) parlar."""
    s += f'<path d="M0 0 H{W} V{H} H0 Z {" ".join(acikta)}" fill-rule="evenodd" fill="url(#gc)" style="mix-blend-mode:multiply"/>'
    return s + ''.join(el(x, y, q, q, 'url(#hl)', .8) for x, y, q in hale), gr('gc', (0, renk[0]), (.45, renk[1]), (1, renk[2])) + rad('hl', '#FFD98A', .8)
def kutu_isik(k): return el(115, G - 106, 130, 110, 'url(#hl)', .8) if k else ''   # kulübenin ışığı
def kutu(x, y, w, h): return f'M{x} {y} h{w} v{h} h{-w} Z'
# ------------------------------------------------------------------ atölye (Bağdat'ın arka sokağı)
def atolye(m):
    a = m == 'acik'; T = '#EAD9BC'; s = r(0, 0, W, G, 'url(#gok)') + cloud(210, 130, 1.3, .9, '#FFF') + cloud(1400, 90, 1.05, .85, '#FFF') + (gull(1230, 200, .9) if a else '')
    s += ''.join(r(x, y, w, G - y, f) + ''.join(r(x + 16 + i * 40, y + 24 + j * 58, 20, 32, '#FFF', 2, .38) for i in range(int((w - 20) / 40)) for j in range(3)) for x, y, w, f in ((-10, 400, 150, '#C9D6DC'), (1470, 380, 150, '#CFDADF'), (120, 460, 180, '#DCE4E6'), (1300, 450, 180, '#D9E2E5')))
    s += agac(96, G - 40, 2.5) + agac(1520, G - 40, 2.5, '#5C9A58', '#437A4C', '#8FC27A') + ''.join(tas_duvar(x, 320, 660, G, '#D8C6A4', '#C4B08A', '#E6D8BC', 70, 30, 8, .6, .5) + r(x - 6, 644, 332, 24, T, 4) + r(x, 668, 320, 7, '#000', 0, .14) for x in (-20, 1300))
    s += '<clipPath id="ev"><path d="M290 905 V338 L800 92 L1310 338 V905 Z"/></clipPath><g clip-path="url(#ev)">' + tas_duvar(290, 1020, 80, G, '#B86C4E', '#9E563C', '#CB8564', 62, 24, 12, .6, .62) + r(290, 80, 1020, 60, '#000', 0, .08) + '</g>'
    s += l('M236 378 L800 104 L1364 378', '#000', 26, .16) + l('M232 364 L800 88 L1368 364', '#8A3F2C', 40) + l('M232 350 L800 74 L1368 350', '#C9694C', 20) + ''.join(l(f'M{800+q*k*568:.0f} {76+q*276:.0f} l0 34', '#8A3F2C', 4, .8) for q in [i / 13 for i in range(1, 13)] for k in (-1, 1))
    s += saat(800, 256, 72) + ''.join(r(x + (0 if j % 2 else -10 * k), 384 + j * 44, 44 + 10 * (j % 2 == 0), 34, T, 3) for x, k in ((286, 0), (1268, 1)) for j in range(12))
    s += r(424, 392, 752, 88, '#0F3328', 10) + r(432, 400, 736, 72, '#1F5A46', 7) + cerceve(442, 409, 716, 54, '#D9A93C', 3, 4) + ''.join(cark(x, 436, 19, '#F2C84B' if a else '#A98F48', 10, '#1F5A46') for x in (484, 1116)) + t(800, 455, 48, 'SAAT ATÖLYESİ', '#F2C84B' if a else '#B49A52', 7)
    X, Y, w, h = 356, 536, 560, 292                         # atölye camı
    s += r(X - 26, Y - 34, w + 52, 26, T, 3) + r(X - 14, Y - 12, w + 28, h + 26, '#22332E', 4)
    if a:
        s += r(X, Y, w, h, 'url(#vit)') + r(X + 26, Y + 16, w - 52, 128, '#C9A06A', 6) + ''.join(c(X + 44 + i * 26, Y + 32 + j * 26, 2, '#8A6234', .7) for i in range(19) for j in range(4)) + ''.join(alet(i, X + 66 + i * 61, Y + 82, .92) for i in range(8))
        s += r(X, Y + h - 66, w, 16, '#C08E52') + r(X, Y + h - 50, w, 50, '#7A4A26') + mikroskop(X + 92, Y + h - 66, .8) + ''.join(watch(X + 196 + i * 72, Y + h - 100, 19, *SAATLER[i]) for i in range(4)) + mandren(X + 492, Y + h - 66, .78) + ''.join(sarkit(X + q, Y - 2, Y + 40, True, '#2F6E58', .8) for q in (140, 420))
    else:
        s += r(X, Y, w, h, 'url(#bos)') + r(X + 30, Y + h * .62, w - 60, 10, '#7A6656') + r(X + 46, Y + h * .62, 10, h * .4, '#6A5648') + r(X + w - 56, Y + h * .62, 10, h * .4, '#6A5648') + koli(X + 26, Y + h, 96, 74) + koli(X + 48, Y + h - 74, 62, 48) + koli(X + w - 118, Y + h, 92, 66) + ampul(X + w - 96, Y, Y + 66, False)
    s += parla(X, Y, w, h, .13) + ''.join(r(X + w * i / 5 - 4, Y, 8, h, '#22332E') for i in range(1, 5)) + ''.join(r(X, Y + h * i / 3 - 3.5, w, 7, '#22332E') for i in (1, 2)) + r(X - 30, Y + h + 14, w + 60, 18, T, 4) + r(X - 24, Y + h + 32, w + 48, 7, '#000', 0, .16)
    if not a: s += levha(X + w / 2, Y + 44, 330, 'ATÖLYE')
    x, y, k = 984, 516, 256                                 # çift kanatlı kapı
    s += r(x - 22, y - 26, k + 44, 28, T, 3) + r(x - 14, y, k + 28, G - y, '#173B30', 4)
    for i in (0, 1):
        q = x + i * k / 2; s += r(q + 3, y + 10, k / 2 - 6, G - y - 10, '#2F8A6C' if a else '#3B7360') + r(q + 18, y + 30, k / 2 - 36, 130, '#F6D88C' if a else '#6E7A7C') + parla(q + 18, y + 30, k / 2 - 36, 130, .2) + r(q + k / 4 - 3, y + 30, 6, 130, '#22332E') + r(q + 18, y + 92, k / 2 - 36, 6, '#22332E')
        s += cerceve(q + 18, y + 184, k / 2 - 36, 180, '#173B30', 6, 3) + l(f'M{q+22+(0 if i else k/2-44)} {y+190} L{q+22+(k/2-44 if i else 0)} {y+358}', '#173B30', 8)
    s += ''.join(r(x + k / 2 + d, y + 172, 7, 56, '#E8C25A', 3) for d in (-20, 13))
    if a: s += l(f'M{x+k/2-30} {y+60} L{x+k/2} {y+38} L{x+k/2+30} {y+60}', '#6B4A34', 3) + r(x + k / 2 - 50, y + 58, 100, 46, '#C8372D', 6) + t(x + k / 2, y + 91, 26, 'AÇIK', '#FFF4DC', 2)
    else: s += l(f'M{x+k/2-18} {y+206} q18 30 34 0', '#AEB6BF', 7) + r(x + k / 2 - 14, y + 216, 28, 26, '#D9A93C', 4) + c(x + k / 2, y + 227, 4, '#3A2A10')
    s += aplik(944, 560, a) + r(x - 24, G - 16, k + 48, 18, '#E9DFCB', 3)
    # sarmaşık
    s += ''.join(c(300 + 26 * math.sin(i * 2.1) + (i % 3) * 9, G - 20 - i * 21, 25 - i * .45, ('#3E8050', '#4F9A62', '#356E46')[i % 3]) for i in range(25)) + ''.join(c(310 + 26 * math.sin(i * 3.7), G - 60 - i * 52, 6, '#F4C04C') for i in range(9))
    s += parke('#D6C6A6', '#8C8490', 21)
    o = pot(944, G + 34) + grp(pot(0, 0), 1296, G + 34, 1.1)
    if a: o += bisiklet(1340, G + 72, 1.3, '#D0453A') + grp(cat(0, 0, '#6A6470', '#3A3440'), 560, G + 44, 1.3)
    else: o += koli(1360, G + 64, 124, 92) + koli(1470, G + 78, 100, 70) + koli(1386, G - 28, 84, 60)
    return s, o, '', ''
# ------------------------------------------------------------------ fabrika (Nişantaşı'nın arkası)
def kamyonet(x, y, k): return grp(el(150, 4, 250, 14, '#1E1A28', .25) + r(-80, -210, 310, 180, '#F6F1E6', 10) + r(-80, -84, 310, 24, '#E0A43A') + p('M230 -30 V-170 H306 q14 0 22 14 l38 62 q8 12 8 24 v40 Z', '#F6F1E6') + r(230, -84, 144, 24, '#E0A43A') + p('M250 -150 H302 l34 58 H250 Z', '#6D98A6') + r(-84, -40, 462, 18, '#46525E', 6) + saat(76, -142, 40) + ''.join(c(X, -24, 38, '#23262E') + c(X, -24, 18, '#C5CAD0') for X in (0, 296)) + r(362, -66, 14, 18, '#FFE7A6', 3), x, y, k)
def serit_dik(x, y, w, h, n):
    s = f'<clipPath id="u{int(x)}{int(y)}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath>'; q = max(w, h) / n
    return s + f'<g clip-path="url(#u{int(x)}{int(y)})">' + r(x, y, w, h, '#F4C04C') + ''.join(p(f'M{x+i*q*(w>h)-20} {y+i*q*(w<=h)} l{q*.5} 0 l{40 if w<=h else -h} {q*.5 if w<=h else h} l{-q*.5} 0 Z', '#23262E') if w > h else p(f'M{x} {y+i*q+w*.6} L{x+w} {y+i*q} v{q*.5} L{x} {y+i*q+w*.6+q*.5} Z', '#23262E') for i in range(-1, n + 2)) + '</g>'
def fabrika(m):
    a = m == 'acik'; T = '#E6DCCA'; s = r(0, 0, W, G, 'url(#gok)') + cloud(170, 120, 1.3, .9, '#FFF') + cloud(560, 70, .8, .8, '#FFF')
    s += ''.join(r(x, y, w, G - y, f) for x, y, w, f in ((-10, 360, 120, '#B9CBD6'), (90, 420, 130, '#C6D5DD'), (1400, 340, 110, '#B9CBD6'), (1490, 410, 120, '#C6D5DD')))
    s += p('M1208 420 L1220 136 H1292 L1304 420 Z', '#A8523C') + ''.join(p(f'M{1220-(y-136)*.042:.1f} {y} H{1292+(y-136)*.042:.1f} l1.7 36 H{1218.3-(y-136)*.042:.1f} Z', f) for y, f in ((136, '#6E3226'), (190, '#F3E7CF'), (262, '#F3E7CF'))) + r(1212, 128, 88, 14, '#6E3226', 3)
    if a: s += ''.join(c(1260 + i * 33 + 8 * math.sin(i * 2), 106 - i * 9 + 8 * math.cos(i), 20 + i * 5, '#FFF', .8 - i * .09) for i in range(8))
    n = 6; x0, w0 = 96, 1408; q = w0 / n                       # testere çatı
    for i in range(n): X = x0 + i * q; s += p(f'M{X} 430 V292 L{X+q} 430 Z', '#4E5B66') + p(f'M{X+16} 420 V322 L{X+q-46} 420 Z', '#BFE3EE' if not a else '#FFE9B0') + ''.join(l(f'M{X+16+j*44} 420 V{322+j*44*.54+4:.0f}', '#4E5B66', 5) for j in range(1, 4)) + l(f'M{X-4} 288 L{X+q} 428', '#2F3941', 10)
    s += tas_duvar(x0, w0, 430, G, '#A85F4A', '#8E4C39', '#BC7760', 66, 26, 31, .5, .6) + r(x0 - 12, 424, w0 + 24, 24, T, 3) + r(x0, 448, w0, 8, '#000', 0, .18) + r(x0, G - 72, w0, 72, '#7E8894') + r(x0, G - 76, w0, 8, '#5A6472')
    for X in (140, 292, 444, 1026, 1178, 1330):                # büyük atölye camları
        s += r(X - 12, 552, 144, 238, T, 3) + r(X, 564, 120, 214, 'url(#vit)' if a else '#5E7682') + (r(X, 700, 120, 78, '#3E4954', 0, .55) + cark(X + 38, 700, 26, '#D9B24A', 10) + cark(X + 84, 686, 20, '#8E98A4', 9) if a else r(X + 14, 730, 60, 48, '#C4925A', 2, .6)) + parla(X, 564, 120, 214, .16) + ''.join(r(X + 40 * j - 3, 564, 6, 214, '#2F3941') for j in (1, 2)) + ''.join(r(X, 564 + 53.5 * j - 3, 120, 6, '#2F3941') for j in (1, 2, 3)) + r(X - 18, 790, 156, 14, T, 3)
    s += r(606, 190, 388, G - 190, '#56636F') + r(606, 190, 388, 14, '#7E8C98') + ''.join(r(X, 204, 12, G - 204, '#000', 0, .12) for X in (606, 982)) + r(584, 168, 432, 30, T, 4) + r(606, 198, 388, 8, '#000', 0, .2) + p('M640 168 L800 104 L960 168 Z', T) + p('M690 160 L800 118 L910 160 Z', '#56636F')
    s += saat(800, 316, 86, '#2F3941')
    s += r(536, 436, 528, 92, '#1D242B', 10) + r(544, 444, 512, 76, '#2F3941', 7) + cerceve(554, 453, 492, 58, '#E0A43A', 3, 4) + t(800, 499, 44, 'SAAT FABRİKASI', '#F4C04C' if a else '#A98F58', 3)
    x, y, w = 662, 578, 276; s += serit_dik(x - 24, y - 22, w + 48, 22, 12) + serit_dik(x - 24, y, 24, G - y, 11) + serit_dik(x + w, y, 24, G - y, 11)
    if a:
        s += r(x, y, w, G - y, 'url(#vit)') + r(x, y, w, 34, '#8E98A4') + ''.join(r(x, y + 6 + j * 11, w, 3, '#5A6472') for j in range(3)) + ''.join(sarkit(x + q, y + 34, y + 84, True, '#2F3941', .62) for q in (70, 206)) + grp(r(-34, -22, 68, 22, '#2F3941', 5) + l('M0 -20 L-14 -90 L52 -132', '#E0A43A', 22) + c(-14, -90, 15, '#2F3941') + c(0, -20, 14, '#2F3941') + l('M52 -132 l22 16 M52 -132 l26 -6', '#8E98A4', 8), x + 66, G - 98, .92)
        s += r(x, G - 98, w, 18, '#2B2F38', 8) + ''.join(c(x + 14 + i * 25, G - 89, 7, '#8E98A4') for i in range(11)) + ''.join(r(x + i, G - 80, 14, 80, '#46525E') for i in (24, 238)) + ''.join(watch(x + 126 + i * 48, G - 122, 13, *SAATLER[i + 1]) for i in range(3))
    else: s += r(x, y, w, G - y, '#A9B2BB') + ''.join(r(x, y + j * 18, w, 6, '#7E8894', 0, .8) + r(x, y + j * 18 + 6, w, 3, '#D5DBE0', 0, .7) for j in range(18)) + r(x + w / 2 - 34, G - 24, 68, 10, '#4A525E', 4) + levha(800, y + 70, 250, 'FABRİKA')
    s += aplik(560, 580, a, '#2F3941') + grp(aplik(0, 0, a, '#2F3941'), 1040, 580, 1, '').replace('scale(1)', 'scale(-1 1)') 
    s += r(0, G, W, H - G, 'url(#asf)') + r(0, G, W, 12, '#1E1A28', 0, .24) + p(f'M{x} {G} H{x+w} L{x+w+150} {H} H{x-150} Z', '#FFF', .07) + ''.join(l(f'M{x-8+(w+16)*(k>0)} {G+8} L{800+k*300} {H}', '#F4C04C', 10, .9) for k in (-1, 1)) + ''.join(p(f'M{a_} {G+70} h70 l{d} 200 h-92 Z', '#FFF', .16) for a_, d in ((140, -70), (300, -56), (1230, 56), (1390, 70)))
    if a: o = kamyonet(1130, G + 96, 1.12) + koli(560, G + 34, 84, 62)
    else: o = r(1180, G + 58, 300, 16, '#A9743C', 3) + ''.join(r(1190 + i * 128, G + 74, 34, 18, '#7A4A26') for i in range(3)) + koli(1196, G + 58, 124, 92) + koli(1326, G + 58, 136, 104) + koli(1240, G - 34, 110, 78) + ''.join(l(f'M{X} {G+4} q-6 -26 -16 -34 M{X} {G+4} q0 -30 2 -44 M{X} {G+4} q6 -24 18 -30', '#5F8A4E', 5) for X in (150, 410, 1010))
    o += r(40, G - 176, 150, 210, '#F3E7CF', 6) + r(28, G - 194, 174, 26, '#D0453A', 5) + t(115, G - 26, 24, 'GÜVENLİK', '#6A5A4A', 1) + r(206, G - 62, 26, 96, '#46525E', 4)   # nöbetçi kulübesi ve bariyer
    b = ''.join(r(i * 44, -9, 44, 18, '#D0453A' if i % 2 == 0 else '#FFF') for i in range(7))
    o += f'<g transform="translate(219 {G-46}) rotate({-62 if a else -4})">{b}</g>' + c(219, G - 46, 13, '#2F3941')
    return s, o, cam(58, G - 148, 114, 84, '#F6D88C' if a else '#6D98A6'), gr('asf', (0, '#8E8C96'), (1, '#62606E'))
YER = dict(atolye=atolye, fabrika=fabrika)
def dis(ad, m, gece=False):
    s, o, k, d = YER[ad](m); d = ORTAK + rad('isk', '#FFF0C0', .75) + d; a = m == 'acik'
    if gece:
        if ad == 'atolye':
            yol = [kutu(356, 536, 560, 292), kutu(1002, 546, 92, 130), kutu(1130, 546, 92, 130), 'M800 184 a72 72 0 1 0 .1 0 Z'] + ([kutu(432, 400, 736, 72)] if a else [])
            hale = [(975, 560, 130), (800, 256, 170)] + ([(636, 700, 380)] if a else [(820, 602, 120)])
        else:
            yol = [kutu(662, 578, 276, G - 578), 'M800 230 a86 86 0 1 0 .1 0 Z'] + ([kutu(544, 444, 512, 76)] + [kutu(X, 564, 120, 214) for X in (140, 292, 444, 1026, 1178, 1330)] + [f'M{96+i*234.67+16:.0f} 420 V322 L{96+(i+1)*234.67-46:.0f} 420 Z' for i in (0, 1, 4, 5)] + ['M581 420 V322 L606 336 V420 Z'] if a else [kutu(292, 564, 120, 214)])
            hale = [(591, 580, 140), (1009, 580, 140), (800, 316, 190)] + ([(800, 760, 330)] if a else [])
        if not a: s += r(292, 564, 120, 214, '#FFD98A', 0, .45) if ad == 'fabrika' else r(356, 536, 560, 292, '#FFD98A', 0, .12)
        s, q = karart(s, yol, hale); d += q + '<filter id="ks" color-interpolation-filters="sRGB"><feColorMatrix values=".31 0 0 0 0  0 .34 0 0 0  0 0 .62 0 0  0 0 0 1 0"/></filter>'
        o = f'<g filter="url(#ks)">{o}</g>'; k += kutu_isik(k)
        s += p(f'M356 {G} H916 L1020 {H} H250 Z', '#FFD98A', .16) if ad == 'atolye' else p(f'M662 {G} H938 L1070 {H} H530 Z', '#FFD98A', .17 if a else .07)
    return out(s + o + k, d)
# ------------------------------------------------------------------ içeriden
def govde(tv, dv, yn, dg, z, sp):
    s = r(0, 0, W, H, tv) + p('M0 -30 L380 250 H1220 L1600 -30 L1220 236 H380 Z', '#000', .05) + r(380, 250, 840, 550, dv) + dg + p('M0 -30 L380 250 V800 L0 1017 Z', yn) + p('M1600 -30 L1220 250 V800 L1600 1017 Z', yn) + z
    s += r(380, 772, 840, 28, sp) + yanq(0, .949, 1, .975, sp) + yanq(0, .949, 1, .975, sp, True)
    return s + p('M0 -30 L380 250 V800 L0 1017 Z', '#000', .08) + r(380, 250, 840, 24, '#000', 0, .08)
def yancam(sag, on, kare=4):
    s = yanq(.14, .20, .90, .74, '#22332E', sag) + yanq(.17, .23, .87, .71, '#BFE3F0', sag) + yanq(.17, .52, .87, .71, '#7DB36A', sag) + yanq(.30, .40, .44, .71, '#D98F7C', sag) + yanq(.60, .34, .78, .71, '#E9D7B0', sag) + yanq(.24, .23, .36, .71, '#FFF', sag, .25)
    return s + ''.join(yanq(.17 + .7 * i / kare - .008, .22, .17 + .7 * i / kare + .012, .72, '#22332E', sag) for i in range(1, kare)) + yanq(.16, .465, .88, .485, '#22332E', sag)
def atolye_ic(a):
    dg = tas_duvar(380, 840, 250, 800, '#B86C4E', '#9E563C', '#CB8564', 58, 23, 14, .6, .65)
    s = govde('#E9DCC4', '#B86C4E', '#8A4F38', dg, zemin('tahta', '#B98A5A', '#A67646', '#6B4426'), '#5A3418') + ''.join(p(f'M{800+k*u} -40 L{800+k*u*.42} 250 h{24 if k > 0 else -24} L{800+k*u+k*66} -40 Z', '#7A4A26') for u in (150, 560) for k in (-1, 1)) + r(380, 250, 840, 22, '#5A3418')
    s += yancam(False, a) + p('M330 836 L560 812 L1010 1010 L640 1110 Z', '#FFF3C4', .34)
    s += r(452, 318, 560, 196, '#8A5A34', 8) + r(462, 328, 540, 176, '#C9A06A', 5) + ''.join(c(480 + i * 28, 346 + j * 28, 2.4, '#8A6234', .75) for i in range(19) for j in range(6))   # alet panosu
    if a: s += ''.join(alet(i, 506 + i * 65, 418, 1.12) for i in range(8))
    else: s += ''.join(f'<g opacity=".28">{alet(i, 506 + i * 65, 418, 1.12)}</g>' for i in (0, 2, 3, 5, 6)) + alet(4, 506 + 65, 418, 1.12) + alet(1, 506 + 7 * 65, 418, 1.12)
    s += saat(1118, 392, 58) + el(760, 822, 380, 18, '#1E1A28', .24) + tezgah(440, 634, 640, 176, '#C99A5C', '#8A5632', '#5A3418', 4)
    if a:
        s += mikroskop(540, 634, 1.05) + r(622, 622, 200, 12, '#2F6E58', 3) + ''.join(watch(654 + i * 62, 592, 17, *SAATLER[i + 1]) for i in range(3)) + mandren(1010, 634, .95) + ''.join(cark(866 + i * 38, 618 - (i % 2) * 6, 13, f, 9) for i, f in enumerate(('#D9B24A', '#C98B7A')))
        s += ''.join(sarkit(x, -20, 236, True, '#2F6E58', 1.35) for x in (620, 940))
    else: s += mandren(1010, 634, .95) + r(560, 616, 110, 18, '#8E98A4', 3) + sarkit(620, -20, 236, False, '#2F6E58', 1.35) + sarkit(940, -20, 236, False, '#2F6E58', 1.35)
    for v in (.30, .48, .66): s += yanq(.10, v, .84, v + .022, '#C99A5C', True) + yanq(.10, v + .022, .84, v + .036, '#000', True, .2)
    for u in (.12, .47, .82): s += yanq(u, .22, u + .02, .84, '#8A5632', True)
    if a:
        for v, F in ((.30, ('#D0453A', '#2E6C93', '#F4C04C')), (.48, ('#2F6E58', '#C98F3E', '#8A4A86')), (.66, ('#2E86AB', '#D0453A', '#E7BC6B'))):
            for i, u in enumerate((.22, .36, .58, .72)): X, Y = oda(u, v, True); k = .8 + u * .7; s += r(X - 24 * k, Y - 38 * k + 6, 48 * k, 38 * k, F[i % 3], 4) + r(X - 12 * k, Y - 26 * k + 6, 24 * k, 12 * k, '#FFF1D0', 2)
    else:
        X, Y = oda(.30, .48, True); s += koli(X - 40, Y + 3, 62, 44); X, Y = oda(.66, .66, True); s += koli(X - 48, Y + 6, 90, 62)
    s += el(720, 946, 66, 10, '#1E1A28', .25) + l('M690 940 L706 866 M750 940 L734 866 M698 906 H742', '#5A6472', 8) + el(720, 862, 50, 14, '#D0453A') + el(720, 857, 50, 12, '#E8604F')  # tabure
    if a: s += grp(cat(0, 0), 1090, 950, 1.5) + el(250, 1056, 190, 18, '#1E1A28', .2) + r(110, 940, 280, 112, '#8A5632', 6) + r(98, 926, 304, 20, '#C99A5C', 4) + ''.join(cark(160 + i * 62, 906 - (i % 2) * 6, 24, f, 11) for i, f in enumerate(('#D9B24A', '#8E98A4', '#C98B7A', '#D9B24A')))
    else: s += el(1240, 940, 130, 14, '#1E1A28', .2) + merdiven(1130, 942, 400) + el(300, 1016, 180, 18, '#1E1A28', .2) + koli(170, 1016, 170, 126) + koli(330, 1032, 130, 96) + koli(196, 892, 116, 84)
    return out(s, ORTAK)
def bant(a):
    """Dipten öne gelen bant hattı."""
    s = p('M640 800 H800 L720 1200 H60 Z', '#1E1A28', .2) + p('M752 742 V792 L590 1200 V1130 Z', '#46525E') + p('M640 742 H752 L590 1130 H90 Z', '#2B2F38') + r(90, 1130, 500, 80, '#3E4A55') + p('M656 746 H736 L556 1118 H142 Z', '#3A414B')
    for i in range(15): u = (i / 15) ** 1.7; y = 750 + 360 * u; x0 = 656 - 502 * u; x1 = 736 - 176 * u; s += l(f'M{x0:.0f} {y:.0f} H{x1:.0f}', '#5A6472', 2 + 5 * u)
    s += l('M640 740 L86 1130', '#E0A43A', 9) + l('M752 740 L594 1130', '#E0A43A', 9) + l('M86 1132 H594', '#E0A43A', 10) + ''.join(c(150 + k * 76, 1172, 15, '#8E98A4') + c(150 + k * 76, 1172, 6, '#2B2F38') for k in range(6))
    if a:
        for i, u in enumerate((.03, .13, .27, .47, .74)): q = 15 + 42 * u; x = 696 - 349 * u; y = 750 + 360 * u; s += el(x, y + 4, q * 1.5, q * .5, '#1E1A28', .35) + r(x - q * 1.3, y - q * .35, q * 2.6, q * .6, '#E8ECEF', 4) + watch(x, y - q * 1.7, q, *SAATLER[i])
    return s
def robot(x, y, k, a, ters=False):
    s = el(0, 6, 92, 14, '#1E1A28', .25) + r(-70, -34, 140, 38, '#2F3941', 6) + r(-48, -74, 96, 44, '#46525E', 8) + l('M0 -80 L36 -236', '#E0A43A', 46) + l(f'M36 -236 L{-104 if a else -40} {-300 if a else -150}', '#F4C04C', 36) + c(0, -80, 32, '#2F3941') + c(0, -80, 13, '#E8ECEF') + c(36, -236, 28, '#2F3941') + c(36, -236, 11, '#E8ECEF')
    X, Y = (-104, -300) if a else (-40, -150); s += c(X, Y, 18, '#2F3941') + l(f'M{X} {Y} l-14 54 m0 0 l-18 26 m18 -26 l16 28', '#8E98A4', 11)
    return f'<g transform="translate({x} {y}) scale({-k if ters else k} {k})">{s}</g>'
def fabrika_ic(a):
    dg = tas_duvar(380, 840, 250, 800, '#A85F4A', '#8E4C39', '#BC7760', 58, 23, 33, .5, .6) + ''.join(r(420 + i * 262, 316, 236, 170, '#2F3941', 3) + r(430 + i * 262, 326, 216, 150, '#CFE9F2') + parla(430 + i * 262, 326, 216, 150, .3) + ''.join(r(430 + i * 262 + 54 * j - 3, 326, 6, 150, '#2F3941') for j in (1, 2, 3)) + r(430 + i * 262, 398, 216, 6, '#2F3941') for i in range(3))
    s = govde('#7E8C98', '#A85F4A', '#6E7A86', dg, zemin('karo', '#A3A7AE', '#ADB1B8', '#6A6E78'), '#F4C04C')
    for i in range(4):                                      # çatı camları ve çelik kirişler
        u0, u1 = i / 4, (i + .62) / 4; X0, Y0, X1, Y1 = 380 * u0, -30 + 280 * u0, 380 * u1, -30 + 280 * u1; s += p(f'M{X0+240*(1-u0)+40:.0f} {Y0:.0f} H{1360-X0-240*(1-u0)+200:.0f} L{1360-X1-240*(1-u1)+200:.0f} {Y1:.0f} H{X1+240*(1-u1)+40:.0f} Z', '#FFF3C4' if a else '#D6EAF1', .95)
    for i in range(4): u = (i + .8) / 4; X, Y = 380 * u, -30 + 280 * u; k = 2.2 - 1.2 * u; s += r(X, Y - 10 * k, 1600 - 2 * X, 13 * k, '#3E4A55') + r(X, Y - 10 * k, 1600 - 2 * X, 4 * k, '#5E6C78')
    s += yancam(False, a, 5) + ''.join(yanq(u, .06, u + .05, .95, '#4E5B66', sag) + yanq(u, .06, u + .015, .95, '#7E8C98', sag) for u in (0, .93) for sag in (False, True))
    s += r(1010, 560, 176, 240, '#2F3941', 4) + r(1022, 572, 152, 228, '#A9B2BB') + ''.join(r(1022, 578 + j * 16, 152, 5, '#7E8894', 0, .8) for j in range(14)) + r(470, 540, 260, 60, '#2F3941', 8) + cerceve(478, 548, 244, 44, '#E0A43A', 3, 4) + t(600, 580, 27, 'ÜRETİM HATTI', '#F4C04C' if a else '#A98F58', 1) + ''.join(c(800 + i * 46, 570, 15, '#2F3941') + c(800 + i * 46, 570, 10, f if a and i == 0 else '#5A6472') + (c(800 + i * 46, 570, 26, f, .3) if a and i == 0 else '') for i, f in enumerate(('#4FD07E', '#F4C04C', '#D0453A')))
    s += p('M820 800 H836 L1010 1200 H966 Z M1180 800 H1196 L1560 1200 H1510 Z', '#F4C04C') + bant(a)
    s += yanq(.30, .56, .84, .92, '#3E4A55', True) + yanq(.33, .60, .55, .74, '#8FE3B4' if a else '#5A6472', True) + yanq(.59, .60, .81, .74, '#8FC8E8' if a else '#5A6472', True) + ''.join(yanq(.35 + i * .08, .79, .40 + i * .08, .84, f if a else '#6A7480', True) for i, f in enumerate(('#D0453A', '#F4C04C', '#4FD07E', '#2E86AB', '#F4C04C', '#D0453A')))   # kumanda panosu
    if a: s += robot(900, 846, .74, True) + robot(1040, 1040, 1.25, True) + ''.join(sarkit(x, 90, 236, True, '#2F3941', 1.1) for x in (560, 1040)) + el(1330, 1128, 170, 18, '#1E1A28', .22) + koli(1190, 1124, 150, 110) + koli(1344, 1136, 160, 120) + koli(1230, 1014, 120, 88)
    else: s += robot(900, 846, .74, False) + el(1200, 1052, 210, 18, '#1E1A28', .22) + r(1010, 1034, 380, 16, '#A9743C', 3) + ''.join(r(1022 + i * 160, 1050, 40, 18, '#7A4A26') for i in range(3)) + koli(1030, 1034, 170, 126) + koli(1206, 1034, 170, 118) + koli(1090, 908, 150, 104) + ''.join(sarkit(x, 90, 236, False, '#2F3941', 1.1) for x in (560, 1040))
    return out(s, ORTAK)
def ic(ad, m): return (atolye_ic if ad == 'atolye' else fabrika_ic)(m == 'acik')
if __name__ == '__main__':
    for a in (sys.argv[1:] or list(YER)):
        ad, _, m = a.partition(':')
        for q in ([m] if m else ['ilan', 'ic', 'gece', 'acik', 'is', 'aksam']):
            save(f'{ad}_{q}.png', ic(ad, 'acik' if q == 'is' else 'ilan') if q in ('ic', 'is') else dis(ad, {'gece': 'ilan', 'aksam': 'acik'}.get(q, q), q in ('gece', 'aksam')))
