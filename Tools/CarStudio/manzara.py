"""Her aracın ilan fotoğrafı başka yerde: düz renkli çizim manzaralar.
Uzak parçalar ufka (y=0), cepheler duvarın dibine (y=0) göre çizilir."""
import math, random
from sokak import r, p, l, c, t, awning, window, cat, pot, W, H, save, street
from bogaz import scene as bogaz, mosque, cloud, cypress, gull, tree, ferry, yali, bridge
def gr(i, *st, x2=0, y2=1): return f'<linearGradient id="{i}" x1="0" y1="0" x2="{x2}" y2="{y2}">' + ''.join(f'<stop offset="{o}" stop-color="{f}"/>' for o, f in st) + '</linearGradient>'
def rad(i, f, a=.9): return f'<radialGradient id="{i}"><stop offset="0" stop-color="{f}" stop-opacity="{a}"/><stop offset=".35" stop-color="{f}" stop-opacity="{a*.45}"/><stop offset="1" stop-color="{f}" stop-opacity="0"/></radialGradient>'
def grp(s, x=0, y=0, k=1.0, e=''): return f'<g transform="translate({x} {y}) scale({k})" {e}>{s}</g>'
def far(s, h, k, off): return grp(grp(s, off - 800), 800, h, k)
def out(s, d=''): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}"><defs>{d}</defs>{s}</svg>'
def rows(h, g, D, st=.95):
    A = (g - h) * D; d = D; q = []
    while d > .5:
        q.append(h + A / d); d -= st
        if q[-1] > H: break
    return q
def tas(h, g, a, b, koyu, D=13, w=.92, seed=5, oa=.16, ob=.10, line=.32, st=.95):
    """Perspektifli kare taş döşeme."""
    q = rows(h, g, D, st); s = r(0, g, W, H - g, a); rnd = random.Random(seed)
    for i, (y0, y1) in enumerate(zip(q, q[1:])):
        wa, wb = (y0 - h) * w, (y1 - h) * w; n = int(W / wa) + 3
        for j in range(-n, n):
            e = (i + j) % 2 == 0
            if e or rnd.random() < .2: s += p(f'M{800+j*wa} {y0} h{wa} L{800+(j+1)*wb} {y1} h{-wb} Z', '#FFF' if e else b, oa if e else ob)
        s += l(f'M0 {y1} H{W}', koyu, 1 + min(3, i * .25), line)
    n = int(24 * max(1, .92 / w)); return s + ''.join(l(f'M{800+j*(g-h)*w} {g} L{800+j*(H-h)*w} {H}', koyu, 1.6, line * .9) for j in range(-n, n + 1))
def asfalt(h, g, fill, seed=3, n=170, dark='#1E1A28', light='#FFF'):
    rnd = random.Random(seed); s = r(0, g, W, H - g, fill)
    for _ in range(n):
        u = rnd.random()**.8; y = g + u * (H - g); q = 10 + u * 70; s += r(rnd.random() * W - 40, y, q, 1.5 + u * 5, dark if rnd.random() < .55 else light, 2, .07)
    return s
def serit(h, X0, y0, y1, w, f, o=1): return p(f'M{800+X0*(y0-h)} {y0} L{800+(X0+w)*(y0-h)} {y0} L{800+(X0+w)*(y1-h)} {y1} L{800+X0*(y1-h)} {y1} Z', f, o)
def cam(x, y, w, h, f='#4E7C94', hi=.18): return r(x, y, w, h, f) + p(f'M{x+w*.12} {y+h} L{x+w*.46} {y} h{w*.2} L{x+w*.32} {y+h} Z', '#FFF', hi)
def agac(x, y, k, a='#4F8A52', b='#3B6E45', hi='#7DB36A'):
    s = p(f'M{x-9*k} {y} L{x-6*k} {y-120*k} h{12*k} L{x+9*k} {y} Z', '#6B4A38')
    for dx, dy, q, f in ((-44, -140, 46, b), (44, -140, 48, b), (0, -170, 58, a), (-30, -196, 40, a), (32, -200, 42, a), (-14, -222, 30, hi), (-40, -160, 20, hi)): s += c(x + dx * k, y + dy * k, q * k, f)
    return s
def cam_agaci(x, y, k, a='#2F6152', kar=True):
    s = r(x - 6 * k, y - 26 * k, 12 * k, 26 * k, '#5A4038')
    for i, (w, yy, hh) in enumerate(((74, 18, 92), (60, 74, 84), (44, 126, 74), (28, 172, 62))):
        s += p(f'M{x-w*k} {y-yy*k} Q{x} {y-(yy-16)*k} {x+w*k} {y-yy*k} L{x} {y-(yy+hh)*k} Z', a) + p(f'M{x} {y-(yy-8)*k} Q{x+w*.6*k} {y-(yy-7)*k} {x+w*k} {y-yy*k} L{x} {y-(yy+hh)*k} Z', '#1E4A44', .45)
        if kar: s += p(f'M{x-w*.92*k} {y-(yy+3)*k} Q{x-w*.5*k} {y-(yy+1)*k} {x-w*.3*k} {y-(yy+13)*k} Q{x} {y-(yy+4)*k} {x+w*.34*k} {y-(yy+15)*k} L{x} {y-(yy+hh)*k} Z', '#F4F9FD')
    return s
def palmiye(x, y, k):
    s = l(f'M{x} {y} Q{x-14*k} {y-150*k} {x+8*k} {y-290*k}', '#8A6446', 17 * k) + ''.join(l(f'M{x-10*k+j*.6*k} {y-j*24*k-14*k} h{16*k}', '#6B4A34', 3 * k) for j in range(11))
    for a in (-168, -140, -110, -78, -46, -18, 8, 172):
        b = math.radians(a); X, Y = x + 8 * k + 128 * k * math.cos(b), y - 290 * k + 92 * k * math.sin(b) + 44 * k; mx, my = x + 8 * k + 74 * k * math.cos(b), y - 290 * k + 110 * k * math.sin(b) - 16 * k
        s += p(f'M{x+8*k} {y-290*k} Q{mx} {my-14*k} {X} {Y} Q{mx} {my+22*k} {x+8*k} {y-290*k} Z', '#3F8A56' if int(a) % 4 else '#2F7048')
    return s + c(x + 4 * k, y - 284 * k, 9 * k, '#C98A3E') + c(x + 16 * k, y - 280 * k, 8 * k, '#B0702E')
# ------------------------------------------------------------------ Klio: tramvaylı cadde
def tram(x, g, k=1.0):
    s = r(-300, -34, 600, 30, '#2A2A33', 6) + ''.join(c(X, -8, 22, '#3A3A45') + c(X, -8, 9, '#8A8F9A') for X in (-190, -120, 120, 190))
    s += r(-320, -128, 640, 100, '#C22B2B', 14) + r(-320, -128, 640, 12, '#E2524A', 6) + r(-320, -62, 640, 7, '#F4DFA8') + r(-314, -236, 628, 112, '#F8EFDC', 8) + r(-332, -256, 664, 26, '#C22B2B', 10) + r(-250, -274, 500, 20, '#8E2020', 8)
    for j in range(8): X = -296 + j * 75; s += cam(X, -222, 60, 88, '#5E8CA0' if j not in (2, 5) else '#F2D58A') + f'<rect x="{X}" y="-222" width="60" height="88" rx="4" fill="none" stroke="#8E5A2E" stroke-width="5"/>'
    s += t(0, -84, 34, 'TÜNEL – TAKSİM', '#F8E3A8', 6) + r(-332, -118, 14, 76, '#8E2020', 4) + r(318, -118, 14, 76, '#8E2020', 4) + c(322, -76, 11, '#FFF0B8') + c(-322, -76, 11, '#FFF0B8') + l('M0 -274 L60 -330', '#3A3A45', 6)
    return grp(s, x, g, k)
def bina(x, w, f, trim, dukkan, ad, tente, lit=(1, 4), n=3, kat=3):
    s = r(x, -1100, w, 1100, f) + r(x + w - 12, -1100, 12, 1100, '#2A1A30', 0, .12)
    for q in range(n * kat):
        X = x + (q % n + .5) * w / n; Y = -300 - (q // n) * 190; lt = q in lit
        s += p(f'M{X-42} {Y} V{Y-104} a42 34 0 0 1 84 0 V{Y} Z', trim) + p(f'M{X-31} {Y} V{Y-100} a31 25 0 0 1 62 0 V{Y} Z', '#F6D88C' if lt else '#54788C') + r(X - 3, Y - 122, 6, 122, trim) + r(X - 31, Y - 74, 62, 5, trim) + r(X - 50, Y, 100, 11, trim, 2) + r(X - 46, Y + 11, 92, 6, '#000', 0, .12)
        if q % 2 == 0: s += ''.join(l(f'M{X-44+j*11} {Y-2} v-34', '#2B3440', 3) for j in range(9)) + l(f'M{X-47} {Y-36} h94 M{X-47} {Y-4} h94', '#2B3440', 4)
    s += r(x, -262, w, 20, trim) + r(x, -242, w, 8, '#000', 0, .14) + r(x + 16, -234, w - 32, 234, '#2B2A35')
    s += r(x + 26, -228, w - 52, 48, dukkan, 5) + t(x + w / 2, -193, 30, ad, '#FFF1D0', 3) + cam(x + 28, -140, w * .56, 122, '#F0CE88', .25) + cam(x + w * .66, -140, w * .34 - 30, 140, '#6D98A6') + r(x + 28, -24, w * .56, 24, dukkan)
    return s + awning(x + 20, -180, w - 40, 34, tente, '#FBF0DA', 9)
def tramvay(h, g, k, off, tx, v):
    d = gr('yol', (0, '#A79C97'), (1, '#6F6670')) + gr('gol', (0, '#2A1A30'), (1, '#2A1A30')) + rad('gun', '#FFE2A0', .35)
    B = [(-900, 330, '#C9826E', '#F3E1C6', '#7A2F3A', 'PASTANE', '#C8473E'), (-570, 360, '#E6D3A9', '#FBF3E0', '#24566B', 'KİTABEVİ', '#2F7A8C'), (-210, 330, '#8FB2A6', '#F5ECD6', '#8A3B22', 'ÇİKOLATACI', '#B5652E'), (120, 380, '#E3B27A', '#FBF0DA', '#3D5A2E', 'ÇİÇEKÇİ', '#5E8E4A'), (500, 330, '#B9A7C2', '#F6EDE4', '#5A2A55', 'PLAKÇI', '#8A4A86'), (830, 380, '#DE9A86', '#F8E8D2', '#1F6B54', 'LOKUMCU', '#2E8A6C'), (1210, 360, '#9DBCCB', '#F4F0E4', '#8E3030', 'SİNEMA', '#C8473E'), (1570, 380, '#E8CF9A', '#FBF3E0', '#24566B', 'EMANETÇİ', '#2F7A8C')]
    s = ''.join(bina(*b, lit=((1, 5), (0, 7), (3, 4))[i % 3]) for i, b in enumerate(B)); X = 150
    for j, f in enumerate(('#E0564A', '#F4C04C', '#E57BA0', '#FFF4DC', '#9A5BC0', '#E0564A')): s += p(f'M{X+j*32} 0 l5 -40 h22 l5 40 Z', '#6E7C88') + c(X + 16 + j * 32, -48, 17, '#3E8050') + ''.join(c(X + 16 + j * 32 + a, -56 + b, 7, f) for a, b in ((-10, 0), (8, 3), (0, -10), (-2, 6)))
    s = far(s, g, k, off); q = 0
    for i in range(3):                                   # caddeye asılı ışıklar
        y0 = g - (470 + i * 105) * k; s += l(f'M-40 {y0-30} Q800 {y0+60} {W+40} {y0-46}', '#4A4038', 3, .8); 
        for j in range(17): u = (j + .5) / 17; X = -40 + (W + 80) * u; Y = (1 - u)**2 * (y0 - 30) + 2 * u * (1 - u) * (y0 + 60) + u * u * (y0 - 46); s += c(X, Y + 9, 15, '#FFE9AE', .3) + c(X, Y + 9, 7, '#FFF3C4')
    s += tas(h, g, 'url(#yol)', '#3A3240', '#4A4048', w=.36, st=.42, oa=.055, ob=.06)
    for a in ((-7.1, -5.6) if v != 'on' else (-9, -7.5, 7.5, 9)): pass
    y0, y1 = g + (H - g) * .045, g + (H - g) * .115
    s += ''.join(r(0, y, W, 9, '#4A4550') + r(0, y, W, 3.5, '#DCE2E8') for y in (y0, y1)) + r(0, g, W, 10, '#2A1A30', 0, .25) + tram(tx, y0 + 8, k * .98)
    return out(s + c(1300, 60, 900, 'url(#gun)'), d)
# ------------------------------------------------------------------ Pasat: Galata
def kule(x, y, k):
    s = p('M-62 0 L-56 -300 H56 L62 0 Z', '#D9BE94') + p('M14 0 L12 -300 H56 L62 0 Z', '#8A6A5A', .35) + r(-66, -316, 132, 18, '#EAD6B0') + r(-60, -372, 120, 58, '#CDAF84') + r(16, -372, 44, 58, '#8A6A5A', 0, .35)
    s += ''.join(p(f'M{X-8} -318 v-30 a8 9 0 0 1 16 0 v30 Z', '#3F4C5E') for X in (-44, -22, 0, 22, 44)) + r(-68, -384, 136, 13, '#EAD6B0') + ''.join(l(f'M{X} -384 v-15', '#4A4038', 2.5) for X in range(-64, 66, 10)) + l('M-66 -399 H66', '#4A4038', 3)
    s += r(-42, -420, 84, 38, '#CDAF84') + ''.join(p(f'M{X-6} -384 v-20 a6 7 0 0 1 12 0 v20 Z', '#F6D88C') for X in (-28, -9, 10, 29)) + p('M-54 -418 L0 -548 L54 -418 Z', '#4E6E86') + p('M6 -534 L0 -548 L54 -418 H18 Z', '#2F4A62', .6) + l('M0 -546 V-584', '#D9B24A', 4) + c(0, -574, 5, '#D9B24A')
    rnd = random.Random(2)
    for _ in range(46): Y = -8 - rnd.random() * 280; X = -50 + rnd.random() * 92; s += r(X, Y, 14, 5, '#A98B66' if rnd.random() < .6 else '#F3E2C0', 1, .55)
    return grp(s + ''.join(p(f'M-7 {Y} v-20 a7 8 0 0 1 14 0 v20 Z', '#3F4C5E') for Y in (-60, -140, -220)), x, y, k)
def ev(x, y, w, h, f, roof='#C0654C', lit=0, n=None):
    n = n or max(2, int(w / 30)); q = w / n; fl = max(2, int(h / 44)); s = r(x, y - h, w, h, f) + r(x + w - 9, y - h, 9, h, '#3A2040', 0, .16) + p(f'M{x-5} {y-h} l10 -17 H{x+w-5} l10 17 Z', roof)
    for i in range(fl * n): X, Y = x + (i % n) * q, y - h + 11 + (i // n) * 44; s += r(X + q * .22, Y, q * .56, 26, '#FFDC94' if (i * 7 + lit) % 9 == 0 else '#557085', 2) + r(X + q * .16, Y + 26, q * .68, 4, '#FFF6E4', 0, .8)
    return s
def sokaklamba(x, y, k):
    return r(x - 5 * k, y - 330 * k, 10 * k, 330 * k, '#2B3440') + r(x - 12 * k, y - 26 * k, 24 * k, 26 * k, '#222A34', 3) + l(f'M{x-44*k} {y-308*k} Q{x} {y-340*k} {x+44*k} {y-308*k}', '#2B3440', 7 * k) + ''.join(c(x + d * 44 * k, y - 292 * k, 25 * k, '#FFE9AE', .3) + c(x + d * 44 * k, y - 292 * k, 14 * k, '#FFF2C6') for d in (-1, 1))
def galata(h, g, k, off, tx, v):
    d = gr('gok', (0, '#5BA3D0'), (.6, '#A9D6E4'), (1, '#FBE9C4')) + gr('yol', (0, '#C7BDB2'), (1, '#8B828A')); rnd = random.Random(21)
    s = r(0, 0, W, g, 'url(#gok)'); a = cloud(150, -330, 1.3, .8, '#FFF') + cloud(1200, -390, 1.1, .75, '#FFF') + cloud(1750, -270, .9, .7, '#FFF') + cloud(-420, -300, 1.0, .7, '#FFF')
    P = ('#E8D3AE', '#D98A72', '#F1E3C6', '#8FB5B2', '#E6B26E', '#C97F86', '#B7C3A0', '#F4EAD6', '#D9A06A'); X0 = (tx - 800) / k + 800
    for z, (y0, kk) in enumerate(((-196, .66), (-112, .84), (-14, 1.05))):
        X = -900
        if z == 1: a += kule(X0, -150, .58)
        while X < 2600:
            w = rnd.choice((66, 80, 96, 112)) * kk; tep = (70 - 14 * z) * math.exp(-((X - X0) / 420)**2) - (34 if z < 2 else 0) * (1 - math.exp(-((X - X0) / 900)**2)); hh = rnd.choice((92, 112, 134)) * kk
            a += ev(X, y0 - tep + 60, w, hh + 40, rnd.choice(P), rnd.choice(('#C0654C', '#B5523C', '#A8584A')), rnd.randrange(9)); X += w + rnd.choice((0, 0, 3))
            if rnd.random() < .22: a += cypress(X, y0 - tep + 40, 28 * kk)
        if z < 2: a += r(-900, y0 - 260, 3500, 420, '#A9CBD6' if z == 0 else '#F3DDB8', 0, .22)
    a = grp(grp(a, -800), 800, g - 40 * k, k)
    s += a + gull(1010, 120, .8) + gull(1110, 72, .6) + gull(420, 150, .66)
    s += r(0, g - 52 * k, W, 52 * k, '#D8C5A2') + r(0, g - 62 * k, W, 14 * k, '#F0E2C4', 2) + ''.join(r(X, g - (34 if (X // 90) % 2 else 18) * k, 82, 14 * k, '#B99E7C', 2, .5) for X in range(-20, 1650, 90)) + r(0, g - 48 * k, W, 6 * k, '#000', 0, .14)
    for X in ((120, 1480) if v != 'on' else (90, 1510)): s += agac(X, g + 4, 1.35 * k)
    s += sokaklamba(380 if v in ('arka34', 'on') else 1290, g + 8, 1.05 * k)
    s += tas(h, g, 'url(#yol)', '#3A3240', '#5A5058', w=.44, st=.5, oa=.08, ob=.07) + r(0, g, W, 12, '#2A1A30', 0, .2)
    return out(s, d)
# ------------------------------------------------------------------ 520i: plaza önü
def plaza(h, g, k, off, tx, v):
    d = gr('yol', (0, '#B9BFC9'), (1, '#7F8592')) + gr('cm', (0, '#8CC3DC'), (.5, '#5E95B4'), (1, '#3F6E8E')) + gr('lob', (0, '#FFE9B8'), (1, '#E0A96A')) + rad('gun', '#FFF1C4', .4)
    s = r(-900, -1200, 3500, 1200, 'url(#cm)'); rnd = random.Random(8)
    for j in range(24):                                  # cam cephe
        for i in range(8):
            q = rnd.random() if i or not 9 < j < 15 else .5; X = -900 + j * 146; Y = -330 - (i + 1) * 104
            s += r(X, Y, 146, 104, '#FFE3A0' if q < .07 else '#BFE4F0' if q < .30 else '#2C5470', 0, .85 if q < .07 else .30 if q < .3 else .22 if q < .62 else 0)
    s += ''.join(p(f'M{X} -1200 h{w} L{X-340+w} -330 h{-w} Z', '#FFF', .16) for X, w in ((-300, 120), (-140, 40), (620, 150), (820, 46), (1560, 130), (2200, 90)))
    s += ''.join(r(-900 + j * 146 - 4, -1200, 8, 870, '#DCE4EA') for j in range(25)) + ''.join(r(-900, -330 - i * 104 - 4, 3500, 8, '#DCE4EA') for i in range(9))
    s += r(-900, -338, 3500, 338, '#E9E4DA') + r(-900, -338, 3500, 12, '#FFF') + r(-900, -326, 3500, 10, '#000', 0, .12)
    for X in (-860, -300, 1180, 1740): s += r(X, -270, 480, 250, 'url(#lob)') + ''.join(l(f'M{X+q*96} -270 V-20', '#5A6472', 7) for q in range(6)) + l(f'M{X} -270 h480 M{X} -190 h480', '#5A6472', 7) + p(f'M{X+60} -20 L{X+170} -270 h50 L{X+110} -20 Z M{X+300} -20 L{X+410} -270 h24 L{X+324} -20 Z', '#FFF', .22) + r(X, -20, 480, 20, '#8E97A4')
    s += r(230, -292, 900, 292, '#3A4350') + r(262, -262, 836, 262, 'url(#lob)') + r(262, -262, 836, 26, '#FFF6DA', 0, .7)
    s += r(300, -110, 190, 72, '#7A4A2E', 6) + r(300, -118, 190, 12, '#F3E7CF', 4) + ''.join(c(330 + j * 62, -214, 13, '#FFF8DC') + l(f'M{330+j*62} -240 v16', '#5A6472', 3) for j in range(3))
    s += r(580, -240, 200, 240, '#5A6472', 6) + p('M592 0 V-228 H768 V0 Z', '#A9D2DF') + l('M680 -228 V0 M620 -228 V0 M740 -228 V0', '#5A6472', 6) + r(588, -240, 184, 26, '#2B3440') + l('M650 -120 v50 M710 -120 v50', '#D9B24A', 6)
    s += ''.join(cam(820 + j * 88, -228, 80, 228, '#B9D8DE') + r(816 + j * 88, -240, 6, 240, '#5A6472') for j in range(3))
    s += p('M170 -300 H1190 L1230 -346 H130 Z', '#4A5462') + r(130, -362, 1100, 20, '#5E6A7A', 3) + ''.join(r(X, -346, 14, 346, '#C9D0D8') for X in (196, 1150)) + t(680, -374, 62, 'ZAMAN PLAZA', '#24303E', 12)
    for X in (-60, 1330, 1960, -640): s += r(X, -58, 210, 58, '#8E97A4', 5) + r(X, -58, 210, 9, '#C6CDD6', 4) + ''.join(c(X + 22 + j * 28, -72 - (j % 2) * 9, 27, '#4F8A52' if j % 3 else '#6BA35E') for j in range(7))
    s = r(0, 0, W, g, '#8CC3DC') + far(s, g, k, off)
    s += asfalt(h, g, 'url(#yol)', 6, 120) + ''.join(l(f'M0 {y} H{W}', '#5E6472', 1.4 + i * .3, .4) for i, y in enumerate(rows(h, g, 13, 1.6))) + ''.join(l(f'M{800+j*(g-h)*1.5} {g} L{800+j*(H-h)*1.5} {H}', '#5E6472', 1.8, .35) for j in range(-12, 13))
    s += r(0, g, W, 16, '#DDE2E8') + r(0, g + 16, W, 9, '#5A6070', 0, .45)
    return out(s + c(1400, 40, 800, 'url(#gun)'), d)
# ------------------------------------------------------------------ Kayen: karlı dağ
def kar(h, g, k, off, tx, v):
    d = gr('gok', (0, '#3F8ECB'), (.6, '#8CC8E4'), (1, '#DDF0F5')) + gr('yol', (0, '#7C8794'), (1, '#4C5663')) + gr('dg', (0, '#7F9CBC'), (1, '#A9C3D8')) + rad('gun', '#FFF6D2', .7); rnd = random.Random(14)
    s = r(0, 0, W, g, 'url(#gok)') + c(1230, 90, 420, 'url(#gun)')
    a = cloud(250, -430, 1.2, .8, '#FFF') + cloud(1500, -350, 1.0, .75, '#FFF')
    a += p('M-900 0 L-640 -190 L-520 -130 L-300 -260 L-120 -120 L80 -230 L300 -90 L560 -210 L760 -120 L980 -270 L1200 -130 L1420 -250 L1640 -120 L1900 -240 L2500 0 Z', '#B7CFE0')
    for X, Y, q, f in ((120, -380, 440, 0), (820, -290, 380, 1), (1400, -420, 480, 0), (-520, -330, 420, 1), (2060, -340, 420, 1)):
        a += p(f'M{X-q} 0 L{X} {Y} L{X+q} 0 Z', '#6F8CAA') + p(f'M{X} {Y} L{X+q} 0 H{X+q*.1} L{X+q*.16} {Y*.42} L{X-q*.04} {Y*.6} Z', '#4F6C8E')
        z = Y * .50; a += p(f'M{X} {Y} L{X-q*.5} {z} l{q*.09} {-Y*.02} l{q*.05} {-Y*.10} l{q*.09} {Y*.10} l{q*.06} {-Y*.13} l{q*.09} {Y*.12} l{q*.07} {-Y*.10} L{X+q*.03} {Y*.6} Z', '#FFFFFF') + p(f'M{X} {Y} L{X+q*.03} {Y*.6} l{q*.07} {-Y*.09} l{q*.09} {Y*.08} l{q*.07} {-Y*.10} l{q*.10} {Y*.05} L{X+q*.5} {z} Z', '#C6D9EA')
    a += p('M-900 20 V-50 Q-500 -120 -100 -60 T700 -70 T1500 -56 T2500 -80 V20 Z', '#E6F0F7'); L = []
    for _ in range(120): L.append((rnd.random() * 3300 - 850, -8 - rnd.random() * 52))
    for X, Y in sorted(L, key=lambda q: q[1]): a += cam_agaci(X, Y, .34 + (Y + 60) * .0034, '#3F7068')
    s += far(a, h, k, off) + r(0, h, W, g - h + 4, '#EAF3F9')
    b = p(f'M-900 60 V-70 Q-400 -120 0 -84 T900 -76 T2600 -90 V60 Z', '#F4F9FD') + p(f'M-900 60 V-34 Q-300 -70 200 -40 T1200 -36 T2600 -50 V60 Z', '#DCE9F3')
    X = tx                                               # dağ evi
    b += r(X, -190, 300, 140, '#8E5A36') + ''.join(r(X, -190 + j * 20, 300, 4, '#6B3F24') for j in range(7)) + p(f'M{X-44} -178 L{X+150} -312 L{X+344} -178 L{X+330} -160 L{X+150} -284 L{X-30} -160 Z', '#6B3F24') + p(f'M{X-56} -184 L{X+150} -330 L{X+356} -184 Q{X+342} -170 {X+330} -182 L{X+150} -306 L{X-30} -182 Q{X-44} -168 {X-56} -184 Z', '#FFFFFF') + p(f'M{X} -190 L{X+150} -294 L{X+300} -190 Z', '#A56C42')
    b += r(X + 232, -330, 34, 80, '#8A6A5A') + r(X + 226, -340, 46, 16, '#FFF', 5) + ''.join(c(X + 250 + j * 14, -362 - j * 24, 13 + j * 5, '#FFF', .5 - j * .09) for j in range(5)) + r(X + 122, -250, 56, 46, '#FFD98A', 3) + l(f'M{X+150} -250 v46 M{X+122} -227 h56', '#5A3520', 5)
    for q in (28, 210): b += r(X + q, -154, 62, 58, '#FFD98A', 3) + l(f'M{X+q+31} -154 v58 M{X+q} -125 h62', '#5A3520', 5) + r(X + q - 6, -98, 74, 12, '#FFF', 5)
    b += r(X + 122, -150, 58, 100, '#4A2A1A', 3) + c(X + 170, -100, 4, '#D9B24A') + r(X - 40, -58, 380, 30, '#F4F9FD', 12)
    for q, y, z in ((-700, -40, 1.05), (-520, -30, .8), (-330, -44, 1.15), (-150, -30, .85), (60, -40, 1.0), (260, -28, .75), (700, -30, .8), (900, -44, 1.1), (1080, -28, .8), (1330, -44, 1.2), (1540, -30, .9), (1760, -44, 1.1), (1980, -34, .9), (2200, -40, 1.0)):
        if not X - 90 < q < X + 390: b += cam_agaci(q, y, z)
    for q in range(-860, 2500, 128): b += r(q, -46, 11, 58, '#8E5A36', 2) + r(q - 2, -52, 15, 11, '#FFF', 5) + r(q, -34, 128, 8, '#A56C42')
    s += far(b, g, k, 0 if v != 'arka34' else 0)
    q = ''.join(p(f'M-20 {g+a} Q400 {g+a+10} 800 {g+a+2} T1640 {g+a+4} V{g+z} H-20 Z', f) for a, z, f in ((-4, 60, '#F4F9FD'), (18, 60, '#D3E2EE')))
    s += asfalt(h, g + 30, 'url(#yol)', 4, 90, '#2A3240') + q.replace('V%s' % (g + 60), 'V%s' % (g + 34))
    for _ in range(26): u = rnd.random(); y = g + 50 + u * (H - g - 60); w = 60 + u * 240; s += f'<ellipse cx="{rnd.random()*W:.0f}" cy="{y:.0f}" rx="{w:.0f}" ry="{w*.09:.0f}" fill="#E8F1F8" opacity=".20"/>'
    for sd in (-1, 1): s += p(f'M{800+sd*2.1*(g+34-h)} {g+34} L{800+sd*2.1*(H-h)} {H} H{800+sd*2400} V{g+34} Z', '#EEF5FA')
    s += ''.join(serit(h, X, max(g + 60, h + (H - h) / 3.4), H, .045, '#2E3743', .22) for X in (-.72, .66))
    s += ''.join(c(rnd.random() * W, rnd.random() * H, rnd.choice((2.5, 4, 5.5)), '#FFF', .85) for _ in range(150))
    return out(s, d)
# ------------------------------------------------------------------ Z4: Bodrum sahili
def begonvil(x, y, q, n, seed):
    rnd = random.Random(seed); s = ''.join(c(x + rnd.gauss(0, .42) * q, y + rnd.gauss(0, .30) * q, 11 + rnd.random() * 7, rnd.choice(('#3E8050', '#2F6B45'))) for _ in range(n // 2))
    return s + ''.join(c(x + rnd.gauss(0, .40) * q, y + rnd.gauss(0, .28) * q, rnd.choice((7, 9, 11)), rnd.choice(('#D8327E', '#E8579B', '#F58CBC', '#B8256A'))) for _ in range(n))
def beyazev(x, y, w, h, seed=0, kapi=True):
    s = r(x, y - h, w, h, '#FBF7EE') + r(x + w * .82, y - h, w * .18, h, '#9DB4CC', 0, .38) + r(x - 5, y - h - 9, w + 10, 13, '#FFFFFF', 3)
    n = max(1, int(w / 70)); fl = max(1, int(h / 88))
    for j in range(fl):
        for i in range(n):
            X = x + w * (i + .5) / n; Y = y - h + 22 + j * 86
            if j == fl - 1 and i == 0 and kapi: s += p(f'M{X-19} {y} v-52 a19 17 0 0 1 38 0 v52 Z', '#1F6FB5') + l(f'M{X} {y} v-66', '#124A7E', 3) + c(X + 8, y - 28, 3, '#F2D58A')
            else: s += r(X - 15, Y, 30, 38, '#4A7C98', 3) + r(X - 27, Y - 2, 12, 42, '#2A82C9', 2) + r(X + 15, Y - 2, 12, 42, '#2A82C9', 2) + r(X - 18, Y + 38, 36, 6, '#E8DCC4', 2)
    return s
def yelken(x, y, k, f='#FFF'): return grp(p('M-60 0 L-46 20 H44 L62 -4 Z', '#8E4A2A') + r(-58, -3, 118, 5, '#F3E7CF') + l('M0 0 V-150', '#6B4A38', 5) + p('M6 -146 Q58 -80 54 -12 H6 Z', f) + p('M-6 -130 Q-46 -70 -44 -12 H-6 Z', '#F3E2C6'), x, y, k)
def bodrum(h, g, k, off, tx, v):
    d = gr('gok', (0, '#2E8FD0'), (.7, '#8AD0EA'), (1, '#E4F6F4')) + gr('dnz', (0, '#2C8EB8'), (.5, '#2FB0C0'), (1, '#7ADCD2')) + gr('yol', (0, '#F1E2C6'), (1, '#C9AE90')) + rad('gun', '#FFF6D2', .8); rnd = random.Random(5)
    s = r(0, 0, W, h + 2, 'url(#gok)') + c(340, 70, 400, 'url(#gun)') + c(340, 70, 46, '#FFF8DC'); a = cloud(900, -360, .9, .7, '#FFF') + cloud(1650, -300, 1.0, .65, '#FFF')
    a += p('M-900 2 V-60 Q-600 -130 -260 -70 T300 -40 L520 2 Z M900 2 Q1200 -110 1560 -96 T2500 -70 V2 Z', '#8FB3BE') + p('M-900 2 V-40 Q-560 -96 -200 -44 L-20 2 Z', '#7F9E78')
    X = 700; a += p(f'M{X-200} 2 L{X-168} -36 H{X+190} L{X+224} 2 Z', '#A98F6E')       # kale
    for q, w, hh in ((-150, 60, 120), (-96, 190, 74), (70, 54, 150), (120, 60, 96)): a += r(X + q, -34 - hh, w, hh, '#D9BC8C') + r(X + q + w * .7, -34 - hh, w * .3, hh, '#8A6A5A', 0, .28) + ''.join(r(X + q + j * 13, -42 - hh, 8, 9, '#D9BC8C') for j in range(int(w / 13))) + ''.join(r(X + q + 14 + j * 30, -34 - hh * .6, 7, 14, '#5E5048', 3) for j in range(int(w / 30)))
    a += l(f'M{X+97} -184 v-52', '#6B4A38', 4) + p(f'M{X+99} -236 h36 v22 h-36 Z', '#D8323C') + c(X + 114, -225, 6, '#FFF') + c(X + 116.5, -225, 5, '#D8323C')
    s += far(a, h, k, off) + f'<rect x="0" y="{h+1}" width="{W}" height="{g-h}" fill="url(#dnz)"/>'
    for _ in range(120): u = rnd.random(); y = h + 6 + u * u * (g - h); q = 16 + (y - h) * .6; s += r(rnd.random() * W - 40, y, q, 2 + (y - h) * .012, rnd.choice(('#FFF', '#FFF', '#1F7A98')), 2, .35)
    yk = .5 + (g - h) * .0011; s += yelken(260 if v != 'arka34' else 1080, h + 26, yk) + yelken(1160 if v != 'arka34' else 420, h + 16, yk * .7, '#FBE3B8') + yelken(1010, h + 60, yk * 1.1) * (v == 'yan')
    E = ''                                               # yamaçta beyaz evler
    for sd in ((1,) if v in ('on34', 'yan') else (-1,) if v == 'arka34' else (-1, 1)):
        b = p('M330 60 Q420 -90 640 -190 T1300 -330 V60 Z', '#7F9E68') + p('M360 60 Q470 -50 700 -120 T1300 -230 V60 Z', '#6B8C5C')
        for x, y, w, hh in ((620, -176, 110, 90), (760, -214, 130, 96), (920, -246, 120, 100), (540, -96, 120, 96), (690, -112, 150, 104), (870, -140, 140, 110), (430, -6, 150, 112), (610, -6, 130, 128), (770, -10, 170, 140), (960, -10, 200, 180)): b += beyazev(x, y, w, hh) if sd > 0 else f'<g transform="translate({2*x+w} 0) scale(-1 1)">{beyazev(x, y, w, hh)}</g>'
        b += begonvil(600, -96, 60, 70, 1) + begonvil(770, -110, 70, 80, 2) + begonvil(450, -40, 46, 50, 3) + ''.join(cypress(q, w, 34) for q, w in ((590, -30), (755, -130), (520, -100), (950, -170)))
        E += f'<g transform="translate({800} {g-40*k}) scale({sd*k} {k})">{b}</g>'
    s += E + r(0, g - 44 * k, W, 46 * k, '#FBF7EE') + r(0, g - 54 * k, W, 14 * k, '#FFFFFF', 3) + r(0, g - 40 * k, W, 6 * k, '#7F9CB8', 0, .35) + r(0, g - 8, W, 10, '#5A6A80', 0, .22)
    for X, q in ((190, 1), (560, 2), (1030, 3), (1440, 4)): s += begonvil(X, g - 48 * k, 74 * k, 90, q + 10)
    s += palmiye(70 if v != 'arka34' else 1530, g + 6, 1.35 * k)
    s += tas(h, g, 'url(#yol)', '#A98464', '#A98B70', w=.44, st=.5, oa=.13, ob=.08, line=.26) + r(0, g, W, 12, '#2A3050', 0, .16)
    return out(s, d)
# ------------------------------------------------------------------ Reync: Kapadokya
def peri(x, y, k, seed, f='#E8BE94', g_='#B9805E', cap='#7F5A48', w=1.0):
    rnd = random.Random(seed); H_ = 250 + rnd.random() * 70; e = 46 * w
    s = p(f'M{-e*1.25} 0 Q{-e*.95} {-H_*.5} {-e*.42} {-H_*.86} L{e*.42} {-H_*.86} Q{e*.95} {-H_*.5} {e*1.3} 0 Z', f) + p(f'M{e*.10} 0 Q{e*.25} {-H_*.5} {e*.12} {-H_*.86} H{e*.42} Q{e*.95} {-H_*.5} {e*1.3} 0 Z', g_, .55)
    s += ''.join(l(f'M{-e*(1.12-j*.18)} {-H_*(.10+j*.2)} q{e} {8} {e*(2.0-j*.36)} -4', g_, 4, .35) for j in range(4)) + p(f'M{-e*.62} {-H_*.84} Q{-e*.5} {-H_*1.02} 0 {-H_*1.10} Q{e*.62} {-H_*1.0} {e*.66} {-H_*.84} Q0 {-H_*.79} {-e*.62} {-H_*.84} Z', cap) + p(f'M{e*.1} {-H_*1.08} Q{e*.62} {-H_*1.0} {e*.66} {-H_*.84} Q{e*.4} {-H_*.81} {e*.16} {-H_*.81} Z', '#4A3230', .5)
    if seed % 2: s += p(f'M{-e*.36} {-H_*.34} v-24 a11 11 0 0 1 22 0 v24 Z', '#5E3E38') + r(-e * .1, -H_ * .58, 15, 18, '#5E3E38', 4) + r(-e * .55, -H_ * .16, 14, 17, '#5E3E38', 4)
    return grp(s, x, y, k)
def balon(x, y, k, a, b, e='#F8E3A8'):
    s = p('M-14 58 L-9 84 H9 L14 58 Z', 'none') + l('M-20 56 L-11 86 M20 56 L11 86', '#5A3A30', 2) + r(-13, 84, 26, 19, '#8E5A36', 3) + r(-13, 84, 26, 5, '#C98F4E', 2)
    s += p('M0 -74 C46 -74 66 -40 66 -10 C66 24 34 44 20 60 H-20 C-34 44 -66 24 -66 -10 C-66 -40 -46 -74 0 -74 Z', a) + p('M0 -74 C20 -74 30 -40 30 -10 C30 24 14 44 9 60 H-9 C-14 44 -30 24 -30 -10 C-30 -40 -20 -74 0 -74 Z', b) + p('M0 -74 C46 -74 66 -40 66 -10 C66 24 34 44 20 60 H9 C40 30 52 -30 0 -74 Z', '#3A2040', .20)
    return grp(s + r(-60, -14, 120, 13, e, 6, .85) + p('M-46 -34 q8 -22 26 -28 q-14 14 -16 32 Z', '#FFF', .4), x, y, k)
def kapadokya(h, g, k, off, tx, v):
    d = gr('gok', (0, '#6E8FC8'), (.45, '#E7A9A6'), (.8, '#FBD3A0'), (1, '#FFE9BE')) + gr('yol', (0, '#E2B58A'), (1, '#A9745A')) + rad('gun', '#FFF3C8', .9); rnd = random.Random(6)
    s = r(0, 0, W, g, 'url(#gok)') + c(900 + tx, h - 70, 380, 'url(#gun)') + c(900 + tx, h - 70, 50, '#FFF8DC')
    a = cloud(100, -260, 1.0, .5, '#FFF1DC') + cloud(1500, -330, 1.1, .45, '#FFF1DC') + p('M-900 4 V-70 L-600 -110 L-300 -110 L-240 -80 L100 -84 L160 -120 L620 -124 L700 -76 L1200 -70 L1290 -130 L1800 -134 L1880 -90 L2500 -96 V4 Z', '#CB9390')
    for i in range(26): a += peri(-860 + i * 130 + rnd.random() * 60, 6, .34 + rnd.random() * .14, i, '#DDA98C', '#B07A6E', '#8E6660')
    s += far(a, h, k, off) + r(0, h, W, g - h + 4, '#D9A583')
    B = [(170, -250, 1.15, '#C8323A', '#F4C04C'), (520, -330, .8, '#2F6FA8', '#F3E2C6'), (1040, -300, .95, '#E07B2E', '#FBE3B8'), (1370, -210, 1.3, '#3F8F7A', '#F4DFA8'), (1210, -400, .5, '#8A4A86', '#F0C2D0'), (740, -190, .42, '#C8323A', '#FFF1D4'), (320, -420, .46, '#E6B23D', '#C8473E'), (900, -430, .4, '#3F8F7A', '#FFF'), (1590, -390, .62, '#C8323A', '#F3E2C6'), (30, -400, .56, '#2F6FA8', '#F4C04C')]
    s += far(''.join(balon(x, y, z * .82, a_, b_) for x, y, z, a_, b_ in B), h, max(k, .96), 0)
    b = p('M-900 70 V-60 Q-500 -130 -100 -70 T760 -50 T1600 -84 T2600 -60 V70 Z', '#D29B78')
    for x, z, q, w in ((-560, 1.2, 3, 1.1), (-380, .9, 4, 1), (-150, 1.35, 5, 1.15), (20, 1.0, 6, .95), (170, .74, 7, 1), (1080, .8, 8, 1), (1240, 1.3, 9, 1.15), (1420, 1.02, 10, 1), (1600, 1.4, 11, 1.2), (1800, .95, 12, 1), (2000, 1.3, 13, 1)): b += peri(x, 6, z, q, w=w)
    b += p('M-900 70 V-14 Q-300 -60 200 -20 T1100 -16 T2600 -34 V70 Z', '#C58B68') + ''.join(c(q, -14 + rnd.random() * 14, 12 + rnd.random() * 14, rnd.choice(('#8A9A5E', '#A3A866', '#75854E'))) for q in range(-880, 2500, 74))
    s += far(b, g, k, 0) + asfalt(h, g, 'url(#yol)', 9, 150, '#7A4A3A', '#FFE9C4')
    for _ in range(60): u = rnd.random(); y = g + 14 + u * (H - g); q = 4 + u * 14; s += f'<ellipse cx="{rnd.random()*W:.0f}" cy="{y:.0f}" rx="{q:.1f}" ry="{q*.5:.1f}" fill="#8E5E48" opacity=".55"/>' + f'<ellipse cx="{0}" cy="0" rx="0" ry="0"/>'
    return out(s + ''.join(serit(h, X, g + 40, H, .10, '#7A4A3A', .16) for X in (-.86, .70)), d)
# ------------------------------------------------------------------ RS6: gece şehir
def gece(h, g, k, off, tx, v):
    d = gr('gok', (0, '#0E1236'), (.55, '#2C1F5E'), (.85, '#7A2F78'), (1, '#C8507C')) + gr('yol', (0, '#544C86'), (1, '#2C284E')) + rad('ay', '#FFF3D0', .6) + rad('nb', '#FF5FA8', .55) + rad('nm', '#4FD8F0', .5) + rad('ns', '#FFD27A', .5); rnd = random.Random(17)
    s = r(0, 0, W, h + 4, 'url(#gok)') + ''.join(c(rnd.random() * W, rnd.random() * h * .6, rnd.choice((1.6, 2.2, 3)), '#FFF', .7) for _ in range(70)) + c(1240 + tx, 96, 210, 'url(#ay)') + c(1240 + tx, 96, 40, '#FFF6DC') + c(1256 + tx, 86, 36, '#2A2060', .85)
    a = ''
    for z, (f, wf, lo, hi) in enumerate((('#4A2F78', '#C77FB0', 150, 300), ('#2B2257', '#FFD27A', 90, 250), ('#1A1740', '#FFE3A0', 50, 150))):
        X = -900
        while X < 2600:
            w = rnd.choice((52, 66, 84, 104)); H_ = lo + rnd.random() * (hi - lo); a += r(X, -H_, w, H_ + 80, f)
            q = rnd.random()
            if q < .25: a += r(X + w / 2 - 2, -H_ - 44, 4, 44, f) + c(X + w / 2, -H_ - 44, 4, '#FF4A5C')
            elif q < .45: a += p(f'M{X} {-H_} L{X+w*.5} {-H_-30} L{X+w} {-H_} Z', f)
            elif q < .55: a += r(X + 8, -H_ - 12, w - 16, 12, f)
            n = int((w - 10) / 13)
            for j in range(int(H_ / 17)):
                for i in range(n):
                    if rnd.random() < (.22, .42, .5)[z]: a += r(X + 8 + i * 13, -H_ + 10 + j * 17, 7, 10, rnd.choice((wf, wf, '#8FD8F0', '#FF9FC0')), 1, (.5, .85, .95)[z])
            X += w + rnd.choice((0, 4, 10))
    s += far(a, h, k, off)
    # yan yana neonlu dükkânlar
    b = r(-900, -210, 3500, 214, '#1B1838')
    for i, (X, w, f, n, q) in enumerate(((-840, 330, '#FF5FA8', 'GECE KUAFÖRÜ', 'nb'), (-500, 300, '#4FD8F0', 'OTOPARK 24', 'nm'), (-190, 320, '#FFD27A', 'KÖFTECİ', 'ns'), (140, 330, '#B98CFF', 'PLAK BAR', 'nb'), (480, 340, '#4FD8F0', 'SAAT TAMİR', 'nm'), (830, 320, '#FF5FA8', 'LUNAPARK', 'nb'), (1160, 330, '#FFD27A', 'ÇORBACI 7/24', 'ns'), (1500, 330, '#4FD8F0', 'SİNEMA', 'nm'), (1840, 330, '#FF5FA8', 'DÖNER', 'nb'))):
        b += r(X, -226 - (i % 3) * 26, w, 230 + (i % 3) * 26, ('#241F48', '#2B2350', '#201C40')[i % 3]) + r(X + 22, -126, w - 44, 108, ('#FFCF86', '#8FE0EC', '#F7A8C6')[i % 3], 3, .9) + ''.join(r(X + 22 + j * (w - 44) / 4, -126, 6, 108, '#1B1838') for j in range(5)) + r(X + 22, -60, w - 44, 42, '#1B1838', 0, .28)
        b += f'<ellipse cx="{X+w/2}" cy="-168" rx="{w*.62}" ry="70" fill="url(#{q})"/>' + f'<rect x="{X+26}" y="-196" width="{w-52}" height="50" rx="10" fill="#14122C" stroke="{f}" stroke-width="5"/>' + t(X + w / 2, -161, 29, n, f, 3) + t(X + w / 2, -161, 29, n, '#FFF', 3).replace('<text ', '<text opacity=".45" ')
    b += ''.join(r(X, -330, 9, 334, '#12101F') + r(X - 46, -334, 100, 8, '#12101F', 3) + c(X - 38, -322, 46, 'url(#ns)') + r(X - 52, -328, 30, 9, '#FFF1C4', 4) for X in (-540, 440, 1130, 1810))
    s += far(b, g, k, off * .8)
    s += r(0, g, W, H - g, 'url(#yol)') + r(0, g, W, 20, '#7E74B4') + r(0, g + 20, W, 8, '#1E1A38')
    for X, f, w in ((-560, '#4FD8F0', 200), (-60, '#FFD27A', 180), (300, '#B98CFF', 170), (650, '#4FD8F0', 190), (990, '#FF5FA8', 200), (1330, '#FFD27A', 180), (1670, '#4FD8F0', 190)):   # ıslak yolda yansıma
        x = 800 + k * (X + off * .8 - 800)
        for j in range(15): y = g + 34 + j * (H - g) / 15; q = w * k * (1 - j * .035) * (.55 + .45 * rnd.random()); s += r(x - q / 2 + rnd.gauss(0, 12), y, q, 6 + j * 1.3, f, 4, .30 - j * .012)
    for _ in range(70): u = rnd.random(); y = g + 30 + u * (H - g); q = 30 + u * 130; s += r(rnd.random() * W - 40, y, q, 2 + u * 3, '#8F86D8', 2, .16)
    s += f'<ellipse cx="800" cy="{g+190}" rx="760" ry="200" fill="url(#nb)" opacity=".55"/>'
    y0 = h + (g - h) * 1.9; s += ''.join(serit(h, X, y0 + i * (y0 - h) * .9, y0 + i * (y0 - h) * .9 + (y0 - h) * .5, .09, '#F3EEDC', .5) for X in (-2.2, 2.1) for i in range(6))
    return out(s, d)
# ------------------------------------------------------------------ F12: yarış pisti
def bayrak(x, y, k, f1, f2, dama=False):
    s = r(-3, -150, 6, 150, '#DDE2E8') + p('M3 -148 Q30 -158 56 -146 T104 -146 V-92 Q78 -84 56 -94 T3 -94 Z', f1)
    if dama: s += ''.join(r(5 + i * 16.3, -147 + j * 13 + 3 * math.sin(i * .9), 16.3, 13, '#17181D') for i in range(6) for j in range(4) if (i + j) % 2)
    else: s += p('M3 -122 Q30 -130 56 -120 T104 -120 V-92 Q78 -84 56 -94 T3 -94 Z', f2)
    return grp(s, x, y, k)
def pist(h, g, k, off, tx, v):
    d = gr('gok', (0, '#3C97D6'), (.8, '#A5DAEE'), (1, '#E3F4F4')) + gr('yol', (0, '#6B6C78'), (1, '#43434F')); rnd = random.Random(31)
    s = r(0, 0, W, g, 'url(#gok)'); a = cloud(80, -350, 1.2, .9, '#FFF') + cloud(1460, -390, 1.1, .85, '#FFF') + cloud(820, -430, .8, .8, '#FFF')
    a += p('M-900 4 V-60 Q-500 -130 -80 -64 T800 -80 T1700 -60 T2600 -90 V4 Z', '#7FB08A') + ''.join(tree(X, -30 - rnd.random() * 26, 26, rnd.choice(('#4F8A5A', '#3F7A50', '#6BA35E'))) for X in range(-880, 2560, 58))
    s += far(a, h, k, off) + r(0, h - 6, W, g - h + 8, '#6FB05A')
    b = ''
    for X in (-900, 760):                                # tribünler
        b += p(f'M{X} -40 V-120 L{X+30} -300 H{X+820} V-40 Z', '#C9CED8') + r(X - 20, -350, 870, 22, '#D8323C', 5) + r(X - 20, -350, 870, 7, '#F2F4F7', 3) + ''.join(r(X + 60 + j * 180, -330, 9, 290, '#8E97A4') for j in range(5))
        for j in range(7):
            y = -286 + j * 34; b += r(X + 24 - j * 3, y + 16, 796 + j * 3, 16, '#9AA3B2')
            for i in range(33):
                if rnd.random() < .88: x = X + 36 + i * 23.4 + (j % 2) * 9; b += r(x - 8, y + 3, 16, 16, rnd.choice(('#D8323C', '#F4C04C', '#2F6FA8', '#F7F4EC', '#3F8F7A', '#E07B2E')), 5) + c(x, y - 2, 6.4, rnd.choice(('#E8B48C', '#C98A62', '#F1C9A4')))
    X = 20                                               # pit binası
    b += r(X, -250, 690, 210, '#F2F4F7') + r(X, -250, 690, 60, '#24303E') + ''.join(cam(X + 14 + j * 84, -242, 74, 44, '#6FA6BE') for j in range(8)) + r(X - 14, -272, 718, 24, '#D8323C', 4) + ''.join(r(X + 14 + j * 135, -160, 122, 120, '#3A4350') + r(X + 14 + j * 135, -160, 122, 26, ('#D8323C', '#F4C04C', '#2F6FA8', '#3F8F7A', '#E07B2E')[j]) + t(X + 75 + j * 135, -140, 20, str(j + 1), '#FFF', 0) for j in range(5)) + r(X + 110, -326, 470, 54, '#F2F4F7', 5) + r(X + 110, -326, 470, 7, '#D8323C', 3) + t(X + 345, -285, 36, 'SAAT GRAND PRIX', '#24303E', 6)
    s += far(b, g - 14 * k, k, off)
    # kale: pist üstü tak
    q = far(''.join(bayrak(X, -96, .9, f1, f2, dm) for X, f1, f2, dm in ((-380, '#F7F4EC', '', True), (60, '#D8323C', '#F7F4EC', False), (400, '#F4C04C', '#24303E', False), (720, '#F7F4EC', '', True), (1180, '#2F6FA8', '#F7F4EC', False), (1500, '#F7F4EC', '', True), (1800, '#D8323C', '#F7F4EC', False))), g, k, off); s += q
    y = g - 70 * k; s += r(0, y, W, 56 * k, '#E9ECF1') + r(0, y, W, 6 * k, '#FFF') + ''.join(r(X, y + 9 * k, 190, 38 * k, f, 3) + t(X + 95, y + 36 * k, 24 * k, n, '#FFF', 2) for X, f, n in ((-60, '#24303E', 'TİK TAK'), (170, '#D8323C', 'SARISİTE'), (400, '#2F6FA8', 'SAATGRAM'), (630, '#3F8F7A', 'ZAMAN BANK'), (860, '#24303E', 'TİK TAK'), (1090, '#D8323C', 'SARISİTE'), (1320, '#E07B2E', 'KEMERCİ'), (1550, '#2F6FA8', 'SAATGRAM')))
    s += ''.join(c(X, g - 6 * k, 15 * k, ('#D8323C', '#F2F4F7')[(i // 2) % 2]) + c(X, g - 6 * k, 6 * k, '#24262E') for i, X in enumerate(range(0, 1620, int(29 * k)))) + r(0, g + 6 * k, W, 30, '#5EA04E')
    y = g + 22 * k; q = 74 * k; s += ''.join(p(f'M{X} {y+22*k} L{X+8} {y} h{q} L{X+q} {y+22*k} Z', ('#D8323C', '#F6F4EE')[i % 2]) for i, X in enumerate(range(-80, 1700, int(q)))) + r(0, y + 22 * k, W, 5 * k, '#8E8E98')
    y += 27 * k; s += r(0, y, W, H - y, 'url(#yol)')
    for _ in range(170): u = rnd.random()**.8; Y = y + u * (H - y); w = 10 + u * 70; s += r(rnd.random() * W - 40, Y, w, 1.5 + u * 4, '#1E1A28' if rnd.random() < .6 else '#FFF', 2, .07)
    if v != 'yan':
        for q in (-1.25, 1.12): s += serit(h, q, y, H, .10, '#F6F4EE', .85)
        s += ''.join(serit(h, q, y, H, .16, '#1E1A28', .22) for q in (-.72, .44))
    else: s += r(0, H - 150, W, 16, '#F6F4EE', 0, .85) + r(0, 960, W, 34, '#1E1A28', 0, .16) + r(0, 1060, W, 26, '#1E1A28', 0, .12)
    Y = h + (H - h) * .52; n = 26; dl = (H - h) * .055     # damalı çizgi arabanın önünde
    return out(s, d)
# ------------------------------------------------------------------ S 680: lüks otel önü
def topiar(x, g, k=1.0):
    s = p('M-34 -62 h68 l-10 62 h-48 Z', '#F6EEDD') + r(-40, -72, 80, 16, '#D9B24A', 3) + r(-5, -112, 10, 44, '#6B4A38')
    for y, q in ((-128, 42), (-196, 32), (-246, 22)): s += c(0, y, q, '#2F6B45') + c(-q * .25, y - q * .25, q * .62, '#3F8A56') + ''.join(c(q * .55 * math.cos(a), y + q * .5 * math.sin(a), 3.4, '#FFE9AE') for a in (0.3, 1.6, 2.7, 4.0, 5.2))
    return grp(s, x, g, k)
def otel(h, g, k, off, tx, v):
    d = gr('gok', (0, '#2A2A5E'), (1, '#B0608A')) + gr('dv', (0, '#D9B98A'), (1, '#F3DDB4')) + gr('ic', (0, '#FFE9AE'), (1, '#E8A860')) + gr('yol', (0, '#B49C94'), (1, '#6A5868')) + gr('hali', (0, '#A8242F'), (1, '#C8323A')) + rad('sc', '#FFDFA0', .65); T, S, A = '#FBF1DC', '#C9A277', '#D9A93C'
    s = r(-1000, -1100, 3700, 1100, 'url(#dv)') + ''.join(r(-1000, -1100 + i * 58, 3700, 3, S, 0, .35) for i in range(19))
    for i in range(3):
        for j in range(12):
            X = -870 + j * 290; Y = -470 - i * 240
            if i == 0 and 380 < X + 60 < 1180: continue
            s += c(X + 60, Y + 90, 150, 'url(#sc)', .5) + p(f'M{X-14} {Y+170} V{Y} a74 62 0 0 1 148 0 V{Y+170} Z', T) + p(f'M{X+4} {Y+164} V{Y+4} a56 46 0 0 1 112 0 V{Y+164} Z', '#FFDC94' if (i + j) % 3 else '#6A5C86') + r(X + 57, Y - 40, 6, 206, T) + r(X + 4, Y + 44, 112, 6, T) + p(f'M{X+8} {Y+164} Q{X+10} {Y+60} {X+44} {Y-10} Q{X+20} {Y-4} {X+4} {Y+10} V{Y+164} Z M{X+112} {Y+164} Q{X+110} {Y+60} {X+76} {Y-10} Q{X+100} {Y-4} {X+116} {Y+10} V{Y+164} Z', '#B8303C', .85)
            s += r(X - 26, Y + 166, 172, 13, T, 3) + ''.join(l(f'M{X-18+q*14} {Y+166} v-32', '#3A2A34', 3) for q in range(12)) + l(f'M{X-20} {Y+134} h160', A, 5)
    s += r(-1000, -372, 3700, 26, T) + r(-1000, -346, 3700, 9, '#6A3A3A', 0, .22)
    for X in (-880, -560, -240, 1230, 1550, 1870): s += p(f'M{X} 0 V-210 a90 84 0 0 1 180 0 V0 Z', T) + p(f'M{X+16} 0 V-206 a74 70 0 0 1 148 0 V0 Z', 'url(#ic)') + r(X + 86, -276, 8, 276, T) + r(X + 16, -176, 148, 7, T) + ''.join(c(X + 90 + a, -210, 15, '#FFF4D0') for a in (-38, 38)) + p(f'M{X+16} 0 V-206 q14 -60 44 -66 q-12 110 -30 266 Z M{X+164} 0 V-206 q-14 -60 -44 -66 q12 110 30 266 Z', '#A8242F')
    # giriş: sütunlar, altın saçak, döner kapı, avize, kırmızı halı
    s += r(330, -372, 860, 372, '#4A2A34') + r(350, -340, 820, 340, 'url(#ic)') + c(760, -230, 300, 'url(#sc)')
    s += l('M760 -345 V-300', A, 6) + ''.join(p(f'M{760-w} {y} Q760 {y+w*.55} {760+w} {y} L{760+w*.8} {y+14} Q760 {y+w*.55+12} {760-w*.8} {y+14} Z', A) + ''.join(c(760 + w * q / 4, y + 4 + (16 - q * q) * w * .017, 7, '#FFF8DC') for q in range(-4, 5)) for w, y in ((92, -262), (62, -292), (34, -312)))
    s += r(610, -196, 300, 196, A, 6) + r(622, -184, 276, 184, '#A9D2DF') + ''.join(r(X, -184, 7, 184, A) for X in (688, 757, 826)) + l('M676 -100 v50 M844 -100 v50', '#FFF1C4', 7) + p('M640 0 L700 -184 h28 L668 0 Z M790 0 L850 -184 h16 L806 0 Z', '#FFF', .3)
    for X in (372, 486, 990, 1104): s += r(X, -340, 44, 340, T) + r(X + 30, -340, 14, 340, S, 0, .55) + r(X - 9, -340, 62, 20, A, 3) + r(X - 9, -20, 62, 20, A, 3) + ''.join(l(f'M{X+9+q*9} -314 V-26', S, 2, .7) for q in range(3))
    s += p('M270 -372 H1250 L1310 -432 H210 Z', '#7A1E2C') + r(206, -462, 1108, 34, A, 5) + r(206, -462, 1108, 9, '#FFE9A8', 4) + ''.join(p(f'M{224+j*42} -428 h34 l-17 24 Z', A) + c(241 + j * 42, -400, 4, '#FFF1C4') for j in range(26))
    s += t(760, -486, 66, 'GRAND ZAMAN', '#7A1E2C', 14) + ''.join(c(236 + j * 40, -445, 5, '#FFF8DC') for j in range(27))
    s += p('M560 0 H960 L1010 34 H510 Z', 'url(#hali)') + ''.join(r(X, -76, 8, 76, A) + c(X + 4, -80, 8, '#FFE9A8') for X in (540, 640, 872, 972)) + l('M544 -66 Q592 -30 644 -66 M876 -66 Q924 -30 976 -66', '#A8242F', 9)
    s += ''.join(topiar(X, 6, 1.05) for X in (300, 1218, -20, -330, 1470, 1800))
    s = r(0, 0, W, g, 'url(#gok)') + far(s, g, k, off)
    s += tas(h, g, 'url(#yol)', '#4A3A50', '#5A4858', w=.62, st=.7, oa=.10, ob=.10, line=.3) + r(0, g, W, 12, '#2A1A30', 0, .22)
    x = 800 + k * (760 + off - 800); s += p(f'M{x-200*k} {g} H{x+200*k} L{800+(x+200*k-800)*(H-h)/(g-h)} {H} H{800+(x-200*k-800)*(H-h)/(g-h)} Z', '#B8303C', .92) + l(f'M{x-190*k} {g} L{800+(x-190*k-800)*(H-h)/(g-h)} {H} M{x+190*k} {g} L{800+(x+190*k-800)*(H-h)/(g-h)} {H}', A, 7, .9)
    s += f'<ellipse cx="{x}" cy="{g+60}" rx="{520*k}" ry="120" fill="url(#sc)" opacity=".55"/>'
    return out(s, d)
# ------------------------------------------------------------------ yer düzlemine izdüşüm (stüdyo kamerasıyla aynı)
KAM = {'on34': (2400, 1.65, 7.2, 270), 'arka34': (2400, 1.65, 7.2, 277), 'yan': (2933, 1.0, 9.2, 511), 'on': (3733, 1.25, 8.2, 331)}
def yer(v, X, Y):
    F, cz, D, h = KAM[v]; z = max(.4, D + Y); return 800 + F * X / z, h + F * cz / z
def yol(v, pts): return 'M' + ' L'.join('%.1f %.1f' % yer(v, *q) for q in pts) + ' Z'
def halka(v, R, r_, f, o=1, n=90):
    a = [(R * math.cos(t_ * 2 * math.pi / n), R * math.sin(t_ * 2 * math.pi / n)) for t_ in range(n)]; b = [(x * r_ / R, y * r_ / R) for x, y in a]
    return p(yol(v, a) + (' ' + yol(v, b) if r_ else ''), f, o, 'fill-rule="evenodd"')
# ------------------------------------------------------------------ Yat: marina, açık deniz, koy
def deniz(h, g0, W0=1600, seed=9, renk=('#FFF6E4', '#FFF', '#1F6680'), n=170, o=.34):
    rnd = random.Random(seed); s = ''
    for _ in range(n):
        u = rnd.random(); y = h + 6 + u**1.7 * (H - h); q = 16 + (y - h) * .42; s += p(f'M{rnd.random()*W0-60:.0f} {y:.0f} q{q*.25:.0f} {-q*.05:.1f} {q*.5:.0f} 0 t{q*.5:.0f} 0 q{-q*.25:.0f} {q*.09:.1f} {-q*.5:.0f} {q*.02:.1f} t{-q*.5:.0f} 0 Z', rnd.choice(renk), o)
    return s
def direkli(x, y, k, f, b): return grp(l('M0 -14 V-330', '#8A94A2', 6) + l('M0 -326 L-104 -18 M0 -326 L112 -22 M-40 -200 H40 M-28 -262 H28', '#8A94A2', 2.4) + r(-96, -50, 110, 15, b, 7) + p('M-122 -26 L-104 12 H92 Q118 4 132 -30 Q0 -12 -122 -26 Z', f) + p('M-116 -12 L-104 12 H92 Q104 8 113 -2 Q0 6 -116 -12 Z', '#1F3A55', .85) + p('M-52 -24 Q-44 -46 -20 -46 H34 Q56 -42 72 -22 Z', '#FBF7EE') + ''.join(r(X, -39, 13, 9, '#4E7C94', 3) for X in (-34, -14, 6, 26)), x, y, k)
def fener(x, y, k): return grp(p('M-24 0 L-15 -170 H15 L24 0 Z', '#FBF7EE') + ''.join(p(f'M{-24+a*9/170} {-a} L{-24+(a+34)*9/170} {-a-34} H{24-(a+34)*9/170} L{24-a*9/170} {-a} Z', '#D0453A') for a in (34, 102)) + r(-23, -180, 46, 11, '#24303E', 3) + r(-13, -210, 26, 30, '#FFE9A8') + l('M0 -210 V-180', '#24303E', 3) + p('M-20 -208 L0 -234 L20 -208 Z', '#D0453A') + c(0, -195, 60, '#FFE9A8', .25), x, y, k)
def marina(h, g, k, off, tx, v):
    d = gr('gok', (0, '#5A8FCB'), (.5, '#C9B4DC'), (.85, '#FFC9A8'), (1, '#FFE6BE')) + gr('dnz', (0, '#E8B7A6'), (.12, '#8DB4C2'), (.45, '#3F8DA6'), (1, '#1F6080')) + rad('gun', '#FFF3C8', .9); rnd = random.Random(33)
    s = r(0, 0, W, h + 3, 'url(#gok)') + c(360 + tx, h - 74, 330, 'url(#gun)') + c(360 + tx, h - 74, 44, '#FFF8DC')
    a = cloud(700, -360, 1.1, .6, '#FFF1E4') + cloud(1500, -300, 1.2, .55, '#FFF1E4') + cloud(140, -420, .9, .5, '#FFF1E4') + p('M-900 4 V-80 Q-560 -150 -200 -90 T520 -110 T1200 -80 T1900 -130 T2600 -80 V4 Z', '#A98FB4') + p('M-900 4 V-44 Q-500 -100 -60 -54 T860 -66 T1700 -46 T2600 -74 V4 Z', '#7E7FA0')
    P = ('#F4E3C4', '#E8B58E', '#F7EFE0', '#D98A72', '#B9CBC0', '#F1D9A8'); X = -880
    while X < 2560: w = rnd.choice((74, 92, 110)); a += ev(X, 4, w, rnd.choice((60, 78, 104)), rnd.choice(P), rnd.choice(('#C0654C', '#B5523C')), rnd.randrange(9)); X += w + rnd.choice((2, 10, 26))
    for X in range(-860, 2560, 120): a += palmiye(X + rnd.random() * 50, 8, .30)
    s += far(a, h, k, off) + r(0, h + 1, W, H - h, 'url(#dnz)')
    s += ''.join(r(360 + tx - q / 2 + rnd.gauss(0, 8), h + 8 + j * 15, q, 4 + j * .25, '#FFF1C4', 3, .6 - j * .022) for j in range(24) for q in (60 + 4 * j + 40 * rnd.random(),)) + deniz(h, g)
    # mendirek, fener, iskele ve direkler
    s += far(p('M-900 26 L-880 -6 H40 L74 26 Z', '#B9A08C') + ''.join(c(-880 + i * 27, 14 + (i % 3) * 5, 17, ('#CDB59E', '#A68D7C', '#8E7768')[i % 3]) for i in range(35)) + fener(10, -4, .9), h + 26 * k, k, off + (300 if v != 'arka34' else 1500))
    B = [(-700, 1.0), (-470, .86), (-260, 1.08), (-20, .9), (190, 1.02), (420, .84), (650, 1.06), (880, .92), (1110, 1.08), (1340, .86), (1560, 1.0), (1800, .92), (2040, 1.06)]
    q = ''.join(direkli(X, 0, z, ('#FBF7EE', '#F4E9D2', '#FFFFFF')[i % 3], ('#2F6FA8', '#C8473E', '#3F8F7A', '#E0A23C')[i % 4]) + p(f'M{X-110*z} 14 H{X+110*z} l-30 26 H{X-70*z} Z', '#174A64', .32) for i, (X, z) in enumerate(B))
    s += far(q, g - 40 * k, k * .96, off)
    y = g - 14 * k; s += r(0, y, W, 22 * k, '#C98F5A') + r(0, y, W, 5 * k, '#E9B983') + ''.join(r(X, y, 3, 22 * k, '#8E5E34') for X in range(-10, 1620, 44)) + r(0, y + 22 * k, W, 12 * k, '#6B4226') + r(0, y + 34 * k, W, 20 * k, '#0F3E55', 0, .35)
    for X in range(40, 1640, 260): s += r(X, y - 44 * k, 15 * k, 84 * k, '#8E5E34', 3) + r(X, y - 44 * k, 15 * k, 9 * k, '#F7EFE0', 3) + c(X + 7 * k, y - 2 * k, 11 * k, '#F4F4F0') + c(X + 7 * k, y - 2 * k, 5 * k, '#C8323A')
    return out(s + gull(300, 90, .8) + gull(400, 54, .6) + gull(1180, 120, .7), d)
def acikdeniz(h, g, k, off, tx, v):
    d = gr('gok', (0, '#2F86C8'), (.7, '#9AD3EA'), (1, '#EAF6F2')) + gr('dnz', (0, '#3F9DBB'), (.4, '#1F7DA3'), (1, '#135A82')); rnd = random.Random(4)
    a = cloud(180, -330, 1.3, .9, '#FFF') + cloud(1360, -390, 1.1, .85, '#FFF') + cloud(860, -250, .8, .8, '#FFF') + p('M-900 4 V-30 Q-600 -96 -260 -50 T260 -12 L330 4 Z M1040 4 Q1240 -84 1520 -70 T2600 -50 V4 Z', '#7FA6B4') + p('M-900 4 V-14 Q-560 -52 -200 -22 L0 4 Z M1330 4 Q1500 -48 1760 -40 T2600 -26 V4 Z', '#6F9A78')
    s = r(0, 0, W, h + 3, 'url(#gok)') + far(a, h, k, 0) + r(0, h + 1, W, H - h, 'url(#dnz)') + deniz(h, g, n=200, renk=('#FFF', '#BFE8F2', '#0E4A6E')) + yelken(1330, h + 34, .6) + yelken(170, h + 22, .42, '#FBE3B8')
    return out(s + gull(520, 150, .9) + gull(640, 104, .7) + gull(1220, 210, .8), d)
def koy(h, g, k, off, tx, v):                            # tepeden turkuaz koy
    d = '<radialGradient id="koy" cx=".62" cy=".46" r=".85"><stop offset="0" stop-color="#4FD0CC"/><stop offset=".5" stop-color="#2AA8B8"/><stop offset="1" stop-color="#157A9A"/></radialGradient>'; rnd = random.Random(12)
    s = r(0, 0, W, H, 'url(#koy)')
    for x, y, q in ((980, 520, 300), (420, 860, 230), (1250, 900, 260), (640, 240, 200)): s += p(f'M{x-q} {y} q{q*.2} {-q*.6} {q} {-q*.55} t{q} {q*.6} q{-q*.3} {q*.5} {-q} {q*.42} t{-q} {-q*.47} Z', '#7FE3D6', .22)
    s += p('M1600 0 H1010 Q1090 60 1180 70 T1320 190 T1440 300 T1500 470 T1600 560 Z', '#F6E4BC') + p('M1600 0 H1010 Q1090 60 1180 70 T1320 190 T1440 300 T1500 470 T1600 560 V600 Q1490 520 1462 470 T1400 320 T1280 210 T1150 96 T960 0 Z', '#FFF', .5) + p('M1600 0 H1110 Q1190 40 1270 60 T1400 180 T1520 300 T1600 420 Z', '#7FA45E') + p('M1600 0 H1230 Q1310 30 1380 70 T1500 180 T1600 270 Z', '#5F8A4C')
    s += p('M0 1200 V840 Q60 850 90 900 T190 980 T300 1060 T380 1200 Z', '#B99E86') + p('M0 1200 V890 Q50 900 70 950 T160 1030 T250 1110 T300 1200 Z', '#8E9A62') + ''.join(c(x, y, q, f) for x, y, q, f in ((330, 960, 26, '#A68D7C'), (396, 1030, 18, '#B99E86'), (240, 880, 20, '#A68D7C'), (430, 1120, 24, '#A68D7C'), (1420, 640, 18, '#A68D7C'), (1360, 560, 12, '#B99E86')))
    for _ in range(26): x, y = 1300 + rnd.random() * 300, rnd.random() * 200; s += (c(x + 6, y + 8, 22, '#2A4A34', .3) + c(x, y, 22, rnd.choice(('#4F7F45', '#6B9A55', '#3F6F40')))) if x - 1290 > y * 1.1 else ''
    for x, y, a, b in ((1270, 250 - 90, '#D8323C', '#FFF'), (1350, 254, '#2F6FA8', '#FFF'), (1200, 50, '#F4C04C', '#FFF'), (1440, 380, '#E07B2E', '#FFF')): s += c(x + 7, y + 9, 26, '#6B4A38', .3) + ''.join(p(f'M{x} {y} L{x+26*math.cos(q*math.pi/4)} {y+26*math.sin(q*math.pi/4)} A26 26 0 0 1 {x+26*math.cos((q+1)*math.pi/4)} {y+26*math.sin((q+1)*math.pi/4)} Z', a if q % 2 else b) for q in range(8))
    for _ in range(90): x, y, q = rnd.random() * W, rnd.random() * H, 20 + rnd.random() * 46; s += l(f'M{x:.0f} {y:.0f} q{q*.25:.0f} -7 {q*.5:.0f} 0 t{q*.5:.0f} 0', '#EFFFFB', 3, .32)
    for x, y, a in ((520, 1010, '#FF8FB0'), (610, 1070, '#FFD25A')): s += c(x + 8, y + 12, 28, '#0E5A74', .3) + c(x, y, 28, a) + c(x, y, 13, '#37B4BE')
    return out(s, d)
# ------------------------------------------------------------------ Helikopter: gökdelen pisti
def helipist(h, g, k, off, tx, v):
    d = gr('gok', (0, '#4E9AD2'), (.6, '#A9D5EA'), (1, '#FCE6C6')) + gr('yol', (0, '#8E95A6'), (1, '#5C6274')) + gr('pus', (0, '#F4DDC4'), (1, '#9FBBD0')); rnd = random.Random(44)
    s = r(0, 0, W, h + 4, 'url(#gok)') + r(0, h, W, g - h + 20, 'url(#pus)'); a = cloud(220, -300, 1.2, .9, '#FFF') + cloud(1320, -350, 1.3, .85, '#FFF') + cloud(820, -410, .9, .8, '#FFF') + cloud(1850, -260, 1, .8, '#FFF') + cloud(-420, -330, 1.1, .8, '#FFF')
    a += p('M-900 6 V-26 Q-300 -60 200 -30 T1200 -34 T2600 -28 V6 Z', '#A9BFCB') + bridge(10, 330 + tx, 900 + tx, 430 + tx, 800 + tx, 80) + mosque(150 + tx, -6, .7, '#B79AA0') + mosque(1120 + tx, -6, .8, '#B79AA0')
    for z, (f, w_, lo, hi, y0) in enumerate((('#A9C0D0', '#DCEAF0', 40, 170, 30), ('#7FA0B8', '#CFE4EE', 20, 190, 110), ('#5E86A4', '#BFE0EC', 0, 150, 260))):
        X = -900
        while X < 2600:
            w = rnd.choice((58, 74, 92, 116)); q = lo + rnd.random()**1.6 * (hi - lo) - (0 if z < 2 else 60); t_ = y0 - q - 40; a += r(X, t_, w, 700, f) + r(X + w * .72, t_, w * .28, 700, '#2A3A5E', 0, .16)
            if rnd.random() < .3: a += r(X + w * .4, t_ - 26, 4, 26, f)
            n = int(w / 15); a += ''.join(r(X + 6 + i * 15, t_ + 10 + j * 17, 9, 9, w_ if rnd.random() < .8 else '#FFE3A0', 1, .7) for i in range(n) for j in range(6 if z < 2 else 12))
            X += w + rnd.choice((6, 16, 40, 70))
    s += far(a, h, k, off)
    # çatı kenarı: korkuluk, ışıklar, rüzgâr tulumu
    y = g; s += r(0, y - 58 * k, W, 6 * k, '#E9EDF2') + r(0, y - 32 * k, W, 4 * k, '#C9D0D8') + ''.join(r(X, y - 60 * k, 6 * k, 62 * k, '#E9EDF2') for X in range(-20, 1640, 116)) + r(0, y - 6, W, H - y + 6, 'url(#yol)') + r(0, y - 8 * k, W, 16 * k, '#C9CED8') + r(0, y + 8 * k, W, 7, '#3A4052', 0, .5)
    X = 1400 if v != 'arka34' else 210; s += r(X, y - 250 * k, 8 * k, 250 * k, '#E9EDF2') + grp(p('M0 -16 L34 -13 V13 L0 16 Z M66 -10 L98 -7 V7 L66 10 Z', '#F07A2E') + p('M34 -13 L66 -10 V10 L34 13 Z M98 -7 L124 -4 V5 L98 7 Z', '#FFF4E4') + f'<ellipse cx="0" cy="0" rx="5" ry="16" fill="#8E3A1C"/>', X + 8 * k, y - 236 * k, k * 1.15, 'transform-origin="0 0"')
    for _ in range(110): u = rnd.random()**.8; Y = y + 20 + u * (H - y); w = 14 + u * 80; s += r(rnd.random() * W - 40, Y, w, 1.5 + u * 4, '#2A3042' if rnd.random() < .6 else '#FFF', 2, .09)
    if v == 'ucus': return out(s, d)
    s += halka(v, 2.75, 0, '#4A5064', .55) + halka(v, 2.75, 2.58, '#F4C04C') + halka(v, 2.40, 2.33, '#FFF', .8)
    T = {'on34': -37, 'yan': 0, 'on': -90, 'arka34': 40}[v]; a_ = math.radians(T + 90); R_ = lambda q: (q[0] * math.cos(a_) - q[1] * math.sin(a_), q[0] * math.sin(a_) + q[1] * math.cos(a_))
    for b in ([(-.95, -1.25), (-.55, -1.25), (-.55, 1.25), (-.95, 1.25)], [(.55, -1.25), (.95, -1.25), (.95, 1.25), (.55, 1.25)], [(-.56, -.2), (.56, -.2), (.56, .2), (-.56, .2)]): s += p(yol(v, [R_(q) for q in b]), '#FBF7EE')
    for i in range(24): X, Y = yer(v, 3.0 * math.cos(i * math.pi / 12), 3.0 * math.sin(i * math.pi / 12)); q = (Y - h) * .016; s += c(X, Y, q * 2.6, '#8FF0C0', .25) + c(X, Y - q * .3, q, '#C9FFE2')
    return out(s, d)
def ucus(h, g, k, off, tx, v):                           # Boğaz'ın üstünde uçarken
    m = bogaz(h=880, g=1400, k=1.0, off=-40, dx=-560, dal=0); return m
