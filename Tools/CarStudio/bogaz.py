"""Boğaz kıyısında gün batımı: pahalı arabaların ilan arka planı."""
import math, random, os
from sokak import r, p, l, c, W, H, save
def dome(x, y, q, f): return p(f'M{x-q} {y} a{q} {q*.92} 0 0 1 {2*q} 0 Z', f) + r(x - 1.5, y - q * .92 - q * .3, 3, q * .32, f)
def mosque(x, y, k, f):
    s = r(x - 46 * k, y - 34 * k, 92 * k, 40 * k, f) + dome(x, y - 32 * k, 34 * k, f) + dome(x - 38 * k, y - 26 * k, 14 * k, f) + dome(x + 38 * k, y - 26 * k, 14 * k, f)
    for d in (-60, 60): s += r(x + d * k - 3.4 * k, y - 104 * k, 6.8 * k, 110 * k, f) + r(x + d * k - 6 * k, y - 78 * k, 12 * k, 4 * k, f) + p(f'M{x+d*k-4*k} {y-104*k} h{8*k} L{x+d*k} {y-130*k} Z', f)
    return s
def cloud(x, y, k, o=.85, f='#FFF1DC'): return f'<g transform="translate({x} {y}) scale({k})" opacity="{o}">' + f'<path d="M-90 20 q-24 0 -22 -16 q4 -18 30 -14 q8 -34 44 -32 q22 -26 54 -6 q30 -6 34 20 q32 -2 34 22 q0 26 -26 26 Z" fill="{f}"/></g>'
def yali(x, y, w, h, f, roof='#B5523C', lit=(1,), floors=2, trim='#FFF3DC'):
    s = r(x, y - h, w, h, f) + r(x, y - h, w, 4, trim) + r(x + w - w * .12, y - h, w * .12, h, '#3A2040', 0, .12)
    s += p(f'M{x-7} {y-h} L{x+12} {y-h-20} H{x+w-12} L{x+w+7} {y-h} Z', roof) + r(x - 7, y - h - 2, w + 14, 4, trim)
    n = max(2, int(w / 19)); q = (w - 10) / n; i = 0
    for fl in range(floors):
        fy = y - h + 11 + fl * (h - 12) / floors
        for k in range(n): s += r(x + 5 + q * k + q * .22, fy, q * .56, (h - 12) / floors * .64, '#FFD98A' if i % 5 in lit else '#53677F', 1.5); i += 1
        if fl: s += r(x, fy - 7, w, 2.5, trim, 0, .8)
    bw = w * .3; bx = x + w * .5 - bw / 2; s += r(bx, y - h - 8, bw, h * .60, f) + r(bx, y - h - 8, bw, h * .6, '#FFF', 0, .14) + p(f'M{bx-4} {y-h-8} L{bx+bw/2} {y-h-28} L{bx+bw+4} {y-h-8} Z', roof) + ''.join(r(bx + 4 + j * (bw - 6) / 3, y - h + 3, (bw - 6) / 3 - 3, h * .3, '#FFD98A', 1.5) for j in range(3))
    return s + r(x - 3, y - 5, w + 6, 5, '#D9C7A8')
def tree(x, y, q, f): return r(x - 2, y - q * .7, 4, q * .7, '#5A4038') + c(x, y - q * 1.15, q * .62, f) + c(x - q * .42, y - q * .85, q * .46, f) + c(x + q * .42, y - q * .85, q * .46, f) + c(x + q * .15, y - q * 1.3, q * .3, '#FFF', .12)
def cypress(x, y, q): return p(f'M{x} {y-q*2.4} q{q*.5} {q*1.4} 0 {q*2.4} q{-q*.5} {-q} 0 {-q*2.4} Z', '#35605A')
def bridge(y, x0, x1, t0, t1, up):
    deck = y - 58; s = ''; cab = '#7B5468'
    def cable(xa, ya, xb, yb, sag): return f'M{xa} {ya} Q{(xa+xb)/2} {sag} {xb} {yb}'
    top = deck - up; s += l(cable(t0, top, t1, top, 2 * (deck - 14) - top), cab, 5) + l(f'M{x0} {deck} L{t0} {top} M{x1} {deck} L{t1} {top}', cab, 5)
    n = 34
    for k in range(1, n):
        u = k / n; X = t0 + (t1 - t0) * u; Y = top * (1 - u)**2 + 2 * (2 * (deck - 14) - top) * u * (1 - u) + top * u * u; s += l(f'M{X} {Y} V{deck}', cab, 1.6, .75)
    for T in (t0, t1): s += p(f'M{T-15} {y} L{T-10} {top-10} h7 L{T-5} {y} Z M{T+15} {y} L{T+10} {top-10} h-7 L{T+5} {y} Z', '#8E6276') + ''.join(r(T - 11, top + (deck - top) * q, 22, 7, '#8E6276') for q in (.02, .36, .7)) + r(T - 20, y - 8, 40, 10, '#B79C92')
    s += r(x0 - 400, deck, x1 - x0 + 800, 10, '#8E6276') + r(x0 - 400, deck, x1 - x0 + 800, 3, '#FFDCA8')
    return s + ''.join(c(X, deck - 3, 2.2, '#FFE9AE') for X in range(int(x0) - 390, int(x1) + 400, 34))
def ferry(x, y, k):
    s = p('M-150 0 L-138 34 H128 L156 -4 Z', '#F6EFE2') + p('M-143 20 L-138 34 H128 L139 20 Z', '#2B3F5C') + r(-118, -30, 232, 30, '#FBF6EA') + r(-96, -56, 176, 27, '#F1E6D2') + r(-124, -33, 246, 5, '#C9793E') + r(-102, -60, 190, 5, '#C9793E') + r(50, -78, 34, 20, '#FBF6EA')
    s += ''.join(r(-108 + j * 21, -22, 13, 13, '#4E6E86' if j % 3 else '#FFD98A', 2) for j in range(10)) + ''.join(r(-86 + j * 21, -49, 13, 12, '#4E6E86' if (j + 1) % 3 else '#FFD98A', 2) for j in range(7))
    s += p('M-22 -60 L-17 -104 H9 L14 -60 Z', '#E8B22E') + p('M-17 -104 H9 L10 -94 H-18 Z', '#2A2C33') + ''.join(c(-26 - j * 20, -118 - j * 9, 8 + j * 3, '#FFF', .45 - j * .08) for j in range(5))
    return f'<g transform="translate({x} {y}) scale({k})">{s}' + p('M-160 32 H146 l24 8 H-190 Z', '#FFF', .5) + '</g>'
def gull(x, y, k): return f'<g transform="translate({x} {y}) scale({k})">' + p('M-34 -8 Q-16 -22 0 0 Q16 -22 34 -8 Q15 -11 3 9 Q0 12 -3 9 Q-15 -11 -34 -8 Z', '#FFF9EC') + p('M-34 -8 Q-28 -14 -22 -14 L-24 -9 Z M34 -8 Q28 -14 22 -14 L24 -9 Z', '#56606E') + '</g>'
def scene(h, g, k=1.0, off=0, D=12.2, dx=0, dal=1):
    """h: ufuk, g: rıhtımın kenarı, k: korkuluk boyu, off: karşı kıyının kayması."""
    s = f'''<defs><linearGradient id="gok" x1="0" y1="{h-560}" x2="0" y2="{h}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#4F8FC4"/><stop offset=".45" stop-color="#9CCBD8"/><stop offset=".74" stop-color="#FBDDA6"/><stop offset="1" stop-color="#F5A274"/></linearGradient>
    <linearGradient id="deniz" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#E9A27F"/><stop offset=".22" stop-color="#7FA5AC"/><stop offset="1" stop-color="#2F6F8C"/></linearGradient>
    <linearGradient id="tas" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#E3CDAA"/><stop offset="1" stop-color="#A48C84"/></linearGradient>
    <radialGradient id="gn"><stop offset="0" stop-color="#FFF3BE" stop-opacity=".95"/><stop offset=".3" stop-color="#FFE3A0" stop-opacity=".5"/><stop offset="1" stop-color="#FFD98A" stop-opacity="0"/></radialGradient></defs>'''
    sx = 1190 + dx; s += r(0, 0, W, h + 2, 'url(#gok)') + c(sx, h - 96, 330, 'url(#gn)') + c(sx, h - 96, 62, '#FFF1B8')
    s += cloud(260 + dx, h - 250, 1.25, .7) + cloud(760 + dx, h - 330, .9, .6) + cloud(1450 + dx, h - 262, 1.0, .65) + cloud(1010 + dx, h - 196, .6, .5) + cloud(40 + dx, h - 420, 1.1, .5) + cloud(1200 + dx, h - 450, 1.3, .45)
    s += f'<g transform="translate({off} 0)">' + p(f'M-400 {h} V{h-70} Q-200 {h-120} 60 {h-86} T560 {h-92} T1080 {h-66} T1560 {h-104} T2200 {h-70} V{h} Z', '#DE9A86')
    s += mosque(250, h - 72, .72, '#C27E7E') + mosque(1480, h - 78, .86, '#C27E7E') + bridge(h, 330, 1260, 520, 1110, 150)
    s += p(f'M-400 {h} V{h-46} Q-160 {h-92} 120 {h-60} T500 {h-26} L620 {h} Z M1040 {h} L1130 {h-30} Q1300 {h-78} 1500 {h-58} T1980 {h-62} V{h} Z', '#8C7F76') + p(f'M-400 {h} V{h-30} Q-160 {h-66} 120 {h-44} T500 {h-14} L560 {h} Z M1090 {h} L1160 {h-20} Q1300 {h-54} 1500 {h-40} T1980 {h-44} V{h} Z', '#5E7F6B')
    rnd = random.Random(3)
    for X in list(range(-380, 470, 26)) + list(range(1170, 1960, 26)): s += tree(X, h - 14 - rnd.random() * 16, rnd.choice((15, 19, 23)), rnd.choice(('#4F8064', '#6B9A6C', '#3F6F60', '#D67E9C')))
    for X in (-130, 96, 402, 1236, 1532, 1700): s += cypress(X, h - 6, 20)
    Y = [(-350, 104, 58, '#E8D3AE'), (-222, 88, 50, '#C9685A'), (-108, 122, 66, '#F4EAD6'), (38, 92, 52, '#7FB0B4'), (150, 116, 62, '#E6A25E'), (290, 84, 48, '#F1DDB8'), (388, 74, 42, '#C97F86'), (1192, 84, 46, '#F1DDB8'), (1294, 118, 64, '#C9685A'), (1430, 92, 52, '#F4EAD6'), (1540, 110, 58, '#84B39C'), (1668, 100, 54, '#E8B567'), (1790, 110, 60, '#F4EAD6')]
    ev = ''.join(yali(x, h + 3, w, q, f, lit=((0, 3), (1,), (2, 4))[i % 3]) for i, (x, w, q, f) in enumerate(Y)); s += ev + '</g>'
    e = g - 4; s += r(0, h + 2, W, H - h, 'url(#deniz)') if False else f'<rect x="0" y="{h+2}" width="{W}" height="{g-h}" fill="url(#deniz)"/>'
    s += f'<g transform="translate({off} 0)">' + ''.join(r(x + 4, h + 3, w - 8, q * .62, f, 0, .34) for x, w, q, f in Y) + '</g>'
    rnd = random.Random(9)
    for _ in range(150):
        u = rnd.random(); y = h + 6 + u * u * (g - h); q = 18 + (y - h) * .7; s += r(rnd.random() * W - 40, y, q, 2 + (y - h) * .012, rnd.choice(('#FFF1CF', '#FFF', '#245D7A')), 2, .28)
    for j in range(16): y = h + 6 + j * (g - h) / 16; q = 50 + 34 * math.sin(j * 2.1) + j * 3; s += r(sx - q / 2 + 12 * math.sin(j * 1.7), y, q, 3.4 + j * .3, '#FFF1B8', 3, .75)
    s += ferry(dal and 1370 + dx * .4 or 300, h + 30, .72) if g - h > 60 else ''
    s += gull(980 + dx, h - 160, .8) + gull(1066 + dx, h - 212, .6) + gull(700 + dx, h - 226, .66) + gull(330 + dx, h - 150, .7)
    # rıhtım: perspektifli taş döşeme
    A = (g - h) * D; s += r(0, g, W, H - g, 'url(#tas)'); rnd = random.Random(5); st = .95; d = D
    rows = []
    while d > 1.2:
        rows.append(h + A / d); d -= st
        if rows[-1] > H: break
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        wa, wb = (a - h) * .92, (b - h) * .92; n = int(W / wa) + 3
        for j in range(-n, n):
            if (i + j) % 2 == 0 or rnd.random() < .2: s += p(f'M{800+j*wa} {a} h{wa} L{800+(j+1)*wb} {b} h{-wb} Z', '#FFF6DF' if (i + j) % 2 == 0 else '#7A5F68', .16 if (i + j) % 2 == 0 else .10)
        s += l(f'M0 {b} H{W}', '#7F6A68', 1 + i * .25, .35)
    s += ''.join(l(f'M{800+j*(g-h)*.92} {g} L{800+j*(H-h)*.92} {H}', '#7F6A68', 1.6, .30) for j in range(-22, 23))
    # korkuluk: taş babalar, dökme demir parmaklık
    kh = 150 * k; s += r(0, g - 16 * k, W, 20 * k, '#EADABB') + r(0, g + 4 * k, W, 7 * k, '#8E776F', 0, .8) + r(0, g + 11 * k, W, 16 * k, '#3A2440', 0, .16)
    s += r(0, g - kh, W, 9 * k, '#24414B') + r(0, g - kh, W, 3 * k, '#5D8791') + r(0, g - 34 * k, W, 7 * k, '#24414B')
    ad = 24 * k; X = -10
    while X < W: s += r(X, g - kh, 4.6 * k, kh - 16 * k, '#24414B') + c(X + 2.3 * k, g - kh * .56, 5.2 * k, '#C9A24A'); X += ad
    for X in range(-60, 1700, int(400 * k)):
        w = 58 * k; s += r(X, g - kh - 12 * k, w, kh + 6 * k, '#EADABB') + r(X + w * .74, g - kh - 12 * k, w * .26, kh + 6 * k, '#6A4A58', 0, .22) + r(X - 7 * k, g - kh - 24 * k, w + 14 * k, 14 * k, '#F8ECD2', 3) + r(X - 7 * k, g - 12 * k, w + 14 * k, 16 * k, '#F8ECD2', 3) + r(X + w * .2, g - kh + 8 * k, w * .5, kh - 40 * k, '#D6C09B', 3)
        s += r(X + w / 2 - 4 * k, g - kh - 86 * k, 8 * k, 64 * k, '#24414B') + c(X + w / 2, g - kh - 100 * k, 34 * k, '#FFE9AE', .28) + c(X + w / 2, g - kh - 100 * k, 18 * k, '#FFF2C6') + r(X + w / 2 - 10 * k, g - kh - 122 * k, 20 * k, 6 * k, '#24414B', 2)
    if dal:                                              # erguvan dalı
        rnd = random.Random(12); s += l('M-20 -10 Q160 40 330 26 M120 22 Q190 90 250 112 M40 6 Q70 80 60 150', '#5E3B3A', 9)
        for (x, y, q) in ((40, 20, 74), (130, 26, 62), (220, 30, 56), (310, 28, 42), (66, 96, 50), (62, 150, 34), (186, 82, 44), (246, 112, 34)):
            for _ in range(int(q * .75)): a, b = rnd.random() * 6.28, rnd.random()**.6 * q; s += c(x + b * math.cos(a), y + b * .7 * math.sin(a), rnd.choice((7, 9, 11)), rnd.choice(('#D9628F', '#E985AB', '#F3A9C4', '#C24F7E')))
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}</svg>'
SC = {'on34': dict(h=300, g=596, k=1.0, off=0), 'yan': dict(h=511, g=716, k=1.05, off=0, D=14.2), 'on': dict(h=350, g=676, k=1.35, off=130, D=13.5, dx=90), 'arka34': dict(h=300, g=596, k=1.0, off=-190, dx=-1000, dal=0)}
