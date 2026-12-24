"""Telefonun resimleri: canlı duvar kâğıdı (sabah, gündüz, akşam; açık, yağmurlu, karlı), uygulama simgeleri, madalyalar,
   mezat sahnesi, gündem afişi, hikâye halkası."""
import re
from takvim import *
DW, DH = 1000, 1900
def karis(a, b, k):
    A, B = ([int(x[i:i + 2], 16) for i in (1, 3, 5)] for x in (a, b)); return '#%02X%02X%02X' % tuple(round(u + (v - u) * k) for u, v in zip(A, B))
def boya(s, f, k, sakla=()):
    """Bütün renkleri f'ye doğru çeker (gece, alacakaranlık); sakla: ışıklar aynı kalır."""
    def z(m):
        h = m.group(0)
        if len(h) == 4: h = '#' + ''.join(x * 2 for x in h[1:])
        return h if h.upper() in sakla else karis(h, f, k)
    return re.sub(r'#[0-9A-Fa-f]{6}\b|#[0-9A-Fa-f]{3}\b', z, s)
ISIK = ('#FFE08A', '#FFE9AE', '#FFD98A', '#FFDC94', '#F6D88C', '#FFF2C6')
# ------------------------------------------------------------------ duvar kâğıdı
VAKIT = dict(
    sabah=dict(acik=((0, '#4C78B4'), (.38, '#9DB8DA'), (.58, '#F7C9B4'), (.68, '#FFE3B4')), su=('#F2C3AE', '#4E86A8')),
    gunduz=dict(acik=((0, '#2F86CC'), (.40, '#7FC2E4'), (.68, '#E4F3EC')), su=('#8CCBDA', '#2A7898')),
    aksam=dict(acik=((0, '#10163E'), (.36, '#3A2A6A'), (.56, '#A4466E'), (.67, '#F0995C')), su=('#8A4A74', '#141C46')))
GRI = dict(yagmur=('#5A6C84', .72), kar=('#A9BACB', .66))
def duvar(v, w='acik'):
    gece, yag, kar = v == 'aksam', w == 'yagmur', w == 'kar'; h = 1236; g = 1520; rnd = random.Random(7 + len(v)); q = VAKIT[v]
    gri = lambda f, k=1: f if w == 'acik' else karis(f, karis(GRI[w][0], '#161C40', .62 if gece else 0), GRI[w][1] * k)
    d = gr('gok', *((o, gri(f)) for o, f in q['acik'])) + gr('su', (0, gri(q['su'][0])), (1, gri(q['su'][1], .7))) + rad('gn', '#FFF1C8', .95) + gr('rih', *((o, karis(f, '#1C1A48', .58) if gece else f) for o, f in ((0, '#EEF3F7' if kar else '#CDB89A'), (1, '#BFCDD9' if kar else '#8A7566'))))
    s = r(0, 0, DW, h + 4, 'url(#gok)')
    if gece and w == 'acik':
        s += ''.join(c(rnd.random() * DW, rnd.random() * 820, rnd.choice((1.6, 2.2, 3)), '#FFF', rnd.choice((.45, .7, .9))) for _ in range(110)) + c(230, 690, 150, 'url(#gn)', .5) + c(230, 690, 52, '#FFF4D0') + c(214, 676, 9, '#EBDDAE') + c(248, 704, 13, '#EBDDAE') + c(240, 668, 5, '#EBDDAE')
    elif not gece and w == 'acik':
        X, Y = (300, 1130) if v == 'sabah' else (250, 700)
        s += c(X, Y, 330 if v == 'sabah' else 250, 'url(#gn)') + c(X, Y, 78 if v == 'sabah' else 60, '#FFF3C2')
    bf = karis('#FFFFFF', '#2A2A5C', .55) if gece else '#FFF1E6' if v == 'sabah' else '#FFFFFF'
    if yag: bf = '#333C5E' if gece else '#5D6D83'
    B = ((180, 470, 1.5, .55), (820, 330, 1.7, .5), (560, 760, 1.2, .55), (90, 890, 1.0, .5)) if w == 'acik' else ((160, 150, 2.6, .8), (640, 90, 3.0, .8), (930, 330, 2.4, .75), (300, 420, 2.4, .7), (760, 620, 2.0, .6), (120, 760, 1.9, .6))
    s += ''.join(cloud(x, y, k, o, bf) for x, y, k, o in B)
    # karşı kıyı
    u1, u2 = dict(sabah=('#C9A9B4', '#A08BA2'), gunduz=('#A5CBD2', '#74A6AC'), aksam=('#5A3A6C', '#3A2858'))[v]; u1, u2 = gri(u1, .6), gri(u2, .6)
    s += p(f'M0 {h} V{h-96} Q150 {h-160} 330 {h-118} T700 {h-84} T1000 {h-60} V{h} Z', u1) + mosque(196, h - 104, 1.24, u2) + mosque(482, h - 74, .74, u2) + p(f'M0 {h} V{h-36} Q200 {h-74} 420 {h-46} T900 {h-20} V{h} Z', u2)
    rn2 = random.Random(5); kiyi = ''.join(r(X, h - 24 - rn2.random() * 26, 26, 54, rn2.choice(('#E8D3AE', '#D9A08A', '#F1E3C6', '#C9B79C')), 1, .7) + (r(X + 8, h - 14, 7, 9, '#FFE08A', 1, .9) if gece and rn2.random() < .6 else '') for X in range(0, 620, 29))
    # Galata yamacı
    rn = random.Random(21); P = ('#E8D3AE', '#D98A72', '#F1E3C6', '#8FB5B2', '#E6B26E', '#C97F86', '#B7C3A0', '#F4EAD6', '#D9A06A'); a = ''
    for z, (y0, kk) in enumerate(((-214, .86), (-106, 1.08), (0, 1.36))):
        X = 560 - z * 26
        if z == 1:
            a += kule(764, h - 136, .86) + (p(f'M{764-47} {h-136-358} L764 {h-136-470} L{764+47} {h-136-358} Z', '#F7FBFE') + r(764 - 58, h - 136 - 334, 116, 9, '#F7FBFE', 4) if kar else '')
        while X < 1010:
            q_ = rn.choice((66, 78, 92, 104)) * kk; tep = (76 - 22 * z) * math.exp(-((X - 764) / 210)**2) - (150 - 56 * z) * max(0, (680 - X) / 150); hh = rn.choice((82, 100, 120)) * kk; Y = h + 8 + y0 - tep
            a += ev(X, Y + 120, q_, hh + 80, rn.choice(P), '#F7FBFE' if kar else rn.choice(('#C0654C', '#B5523C', '#A8584A')), rn.randrange(9)); X += q_ + 1
            if rn.random() < .2: a += cypress(X, Y + 54, 32 * kk)
        if z < 2: a += r(480, 0, 540, h, gri('#C9D9E2' if not gece else '#6A5A8A', .5), 0, 0)
    a = f'<clipPath id="kiyi"><path d="M470 0 H1010 V{h+4} H470 Z"/></clipPath><g clip-path="url(#kiyi)">{a}</g>'
    # deniz, vapur, rıhtım
    dn = r(0, h + 2, DW, g - h, 'url(#su)') + r(0, h, DW, 5, '#FFF', 0, .25)
    for _ in range(90): u = rnd.random(); y = h + 10 + u * u * (g - h); Q = 18 + (y - h) * .5; dn += r(rnd.random() * DW - 40, y, Q, 3 + (y - h) * .012, '#FFF', 2, .22)
    if w == 'acik': X = 230 if gece else 300 if v == 'sabah' else 250; dn += ''.join(r(X - (40 + j * 6) / 2 + 15 * math.sin(j * 1.7), h + 10 + j * 16, 40 + j * 6 + 22 * math.sin(j * 2.1), 5, '#FFF1B8', 2, .7) for j in range(17))
    vp = ferry(330, h + 96, 1.42)
    rh = r(0, g, DW, DH - g, 'url(#rih)') + r(0, g, DW, 18, '#FFF' if kar else '#F0E2C4', 2) + r(0, g + 18, DW, 9, '#000', 0, .12) + ''.join(r(X + (70 if j % 2 else 0), g + 66 + j * 54, 142, 6, '#8A7668' if not kar else '#B4C3CF', 3, .35) for j in range(6) for X in range(-60, 1000, 170))
    rh += ''.join(r(X - 9, g - 62, 18, 68, '#2B3440', 4) + c(X, g - 66, 13, '#2B3440') + (el(X, g - 78, 14, 6, '#F7FBFE') if kar else '') for X in range(70, 1000, 215)) + r(0, g - 46, DW, 7, '#2B3440') + r(0, g - 20, DW, 7, '#2B3440') + sokaklamba(864, g + 40, 1.34)
    if gece:
        cam_ = iter(range(9999)); a = re.sub('#557085', lambda m: '#FFDC94' if next(cam_) * 5 % 7 < 3 else m.group(0), a)
        a, kiyi, vp, rh = (boya(z, '#1C1A48', k, ISIK) for z, k in ((a, .56), (kiyi, .5), (vp, .42), (rh, .62)))
    elif v == 'sabah' and w == 'acik': a, kiyi, vp, rh = (boya(z, '#F3A98C', k, ISIK) for z, k in ((a, .2), (kiyi, .24), (vp, .1), (rh, .1)))
    elif w != 'acik': a, kiyi, vp, rh = (boya(z, GRI[w][0], k, ISIK) for z, k in ((a, .22), (kiyi, .4), (vp, .14), (rh, .12)))
    s += kiyi + a + dn + vp + rh
    if gece or yag: s += ''.join(c(864 + dx, g + 40 - 371, 120, 'url(#gn)', .6) for dx in (-56, 56))
    if w == 'acik' and not gece: s += gull(150, 980, 1.2) + gull(330, 900, .9) + gull(470, 990, .7)
    if yag: s += r(0, 0, DW, DH, '#141C38', 0, .14) + ''.join(l(f'M{rnd.random()*1080:.0f} {rnd.random()*DH:.0f} l-17 62', '#E3EDF5', 3.4, rnd.choice((.18, .28, .4))) for _ in range(150))
    if kar: s += ''.join(c(rnd.random() * DW, rnd.random() * DH, rnd.choice((4, 5, 7, 9)), '#FFF', rnd.choice((.55, .75, .9))) for _ in range(150))
    return svg(s, d, DW, DH)
DUVAR = [(v, w) for v in VAKIT for w in ('acik', 'yagmur', 'kar')]
# ------------------------------------------------------------------ uygulama simgeleri (256x256)
def kutu(a, b, s, d='', c0=None):
    return svg(r(6, 12, 244, 244, '#000', 60, .22) + f'<clipPath id="kk"><rect x="6" y="4" width="244" height="244" rx="60"/></clipPath><g clip-path="url(#kk)">' + r(0, 0, 256, 256, 'url(#zz)') + s + r(6, 4, 244, 3, '#FFF', 0, .35) + '</g>', (gr('zz', (0, a), (.5, c0), (1, b), x2=1) if c0 else gr('zz', (0, a), (1, b))) + d, 256, 256)
def s_social():
    s = c(200, 30, 120, '#FFF', .10) + r(40, 78, 176, 132, '#FFF', 30) + p('M88 80 L102 54 H154 L168 80 Z', '#FFF') + c(190, 104, 9, '#C8357A') + c(128, 144, 50, '#2B2340') + c(128, 144, 42, '#FFF8E6') + ''.join(l('M%.1f %.1f L%.1f %.1f' % (128 + 36 * math.sin(a), 144 - 36 * math.cos(a), 128 + 29 * math.sin(a), 144 - 29 * math.cos(a)), '#2B2340', 4.5) for a in np_acilar(12)) + l('M128 144 L112 128', '#2B2340', 7) + l('M128 144 L148 122', '#2B2340', 5.5) + c(128, 144, 5.5, '#E5483D')
    return kutu('#F9A13C', '#7A2FB4', s, '', '#E0407C')
def s_bank():
    G = '#F6D88A'; s = c(128, 260, 190, '#FFF', .07) + p('M128 40 L222 94 H34 Z', G) + p('M128 40 L222 94 H128 Z', '#D9A93C') + c(128, 76, 15, '#11505A') + l('M128 76 V67 M128 76 L135 79', '#FFF', 3.4) + r(40, 98, 176, 16, '#FFF', 4)
    s += ''.join(r(X, 118, 24, 72, '#FFF', 3) + r(X + 15, 118, 9, 72, '#0B3A44', 2, .18) for X in (52, 94, 138, 180)) + r(40, 192, 176, 14, '#FFF', 4) + r(28, 208, 200, 16, G, 5)
    return kutu('#1FA08E', '#0B3F4C', s)
def s_auction():
    s = c(128, 250, 180, '#000', .12) + don(r(-12, 6, 24, 120, '#F2C98A', 10) + r(3, 6, 9, 120, '#B98A4E', 6) + r(-62, -44, 124, 56, '#8E4A26', 14) + r(-62, -44, 124, 18, '#C27A44', 10) + r(-50, -48, 15, 64, '#F6D88A', 4) + r(35, -48, 15, 64, '#F6D88A', 4), 108, 92, -46)
    s += r(28, 178, 200, 50, '#FFF', 16) + c(56, 203, 11, '#E5483D') + t(142, 216, 36, 'CANLI', '#8E1530', 2)
    return kutu('#F0574A', '#7A1430', s)
def s_calendar():
    s = r(0, 0, 256, 78, '#E5483D') + r(0, 70, 256, 8, '#B4322C') + r(0, 78, 256, 190, '#FFFDF6') + ''.join(c(X, 24, 9, '#7A1E1A', .55) for X in (74, 182))
    return kutu('#FFFDF6', '#E9E0CC', s)
def madalya_(x, y, q, a, b, hi, kenar): return ''.join(don(p(f'M{-q*.2} {-q*.98} L0 {-q*1.13} L{q*.2} {-q*.98} Z', kenar), x, y, i * 15) for i in range(24)) + c(x, y, q, kenar) + c(x, y, q * .9, a) + p(f'M{x-q*.63} {y-q*.63} A{q*.9} {q*.9} 0 0 1 {x+q*.63} {y+q*.63} Z', hi, .5) + c(x, y, q * .7, b) + halka_(x, y, q * .7, hi, q * .035, .8)
def s_badges():
    s = c(128, 240, 170, '#FFF', .06) + p('M64 0 H112 L150 118 L112 140 Z', '#E5483D') + p('M192 0 H144 L106 118 L144 140 Z', '#4A90E2') + p('M64 0 H80 L122 128 L112 140 Z', '#FFF', .3) + p('M192 0 H176 L134 128 L144 140 Z', '#FFF', .3)
    return kutu('#5B4BB0', '#241C5A', s + madalya_(128, 158, 66, '#F6C945', '#E0A426', '#FFF0B4', '#B87A16') + yildiz(128, 158, 36, '#FFF6D8'))
def s_sarisite():
    s = c(40, 30, 120, '#FFF', .22) + p('M128 34 L226 112 H30 Z', '#2A2200') + r(164, 44, 24, 48, '#2A2200') + r(54, 108, 148, 72, '#2A2200') + r(74, 122, 42, 42, '#FFE45C', 5) + l('M95 122 V164 M74 143 H116', '#2A2200', 5) + r(138, 118, 42, 62, '#FFE45C', 5) + c(171, 150, 4.5, '#2A2200')
    return kutu('#FFE45C', '#F2B705', s + r(24, 182, 208, 46, '#2A2200', 14) + t(128, 215, 34, 'sarı site', '#FFE45C', 0))
SIMGE = dict(social=s_social, bank=s_bank, auction=s_auction, calendar=s_calendar, badges=s_badges, sarisite=s_sarisite)
# ------------------------------------------------------------------ madalyalar (320x400), simgeyi oyun koyar: merkez (160, 246)
MADEN = dict(bronz=(('#C9804A', '#A8622F', '#F0BC90', '#7E4420'), ('#3F7FB0', '#2C5F8A')), gumus=(('#C3CBD4', '#9CA7B3', '#FFFFFF', '#6E7A88'), ('#4F8A52', '#38683B')),
             altin=(('#F6C945', '#E0A426', '#FFF0B4', '#B87A16'), ('#C8372D', '#96241C')), elmas=(('#8FE3EE', '#4FB4CC', '#FFFFFF', '#2A7A98'), ('#7A4FC0', '#553391')), kilit=(('#3A3442', '#2B2632', '#564E60', '#28232E'), ('#38323F', '#2B2632')))
def madalya(ad):
    (a, b, hi, k), (k1, k2) = MADEN[ad]; q = 104
    s = p('M82 0 H142 L190 128 L142 168 Z', k1) + p('M238 0 H178 L130 128 L178 168 Z', k2) + p('M96 0 H108 L156 150 L146 160 Z M224 0 H212 L164 150 L174 160 Z', '#FFF', .28 if ad != 'kilit' else .06)
    s += el(160, 356, 84, 12, '#000', .25) + madalya_(160, 246, q, a, b, hi, k)
    if ad == 'elmas': s += pirilti(248, 160, 24) + pirilti(78, 322, 17)
    if ad == 'altin': s += pirilti(244, 166, 18)
    return svg(s, '', 320, 400)
# ------------------------------------------------------------------ mezat sahnesi (660x800): saat oyunda gelir
PERDE = dict(bordo=('#7A1A30', '#5E1224', '#B4283C', '#96202F'), lacivert=('#22345E', '#16234A', '#3A5590', '#2C4478'), yesil=('#1F5A48', '#134036', '#3A8068', '#2C6A56'))
def sahne(ad):
    a, b, p1, p2 = PERDE[ad]
    s = r(0, 0, 660, 800, 'url(#z)') + ''.join(p(f'M{X} {Y-22} L{X+15} {Y} L{X} {Y+22} L{X-15} {Y} Z', '#F6D88A', .10) for j, Y in enumerate(range(90, 620, 84)) for X in range(110 + (j % 2) * 44, 600, 88))
    s += p('M330 -30 L70 700 H590 Z', '#FFF0C4', .20) + c(330, 330, 300, 'url(#gn)') + r(0, 660, 660, 140, '#3A2014') + r(0, 660, 660, 12, '#6E4426') + el(330, 712, 250, 30, '#000', .3)
    s += p('M130 640 H530 L552 716 Q330 744 108 716 Z', p1) + el(330, 640, 200, 30, p2) + el(330, 634, 186, 25, p1) + p('M112 700 Q330 730 548 700 L552 716 Q330 744 108 716 Z', '#E8C566')
    for x0, sg in ((-30, 0), (560, 1)): s += ''.join(r(x0 + i * 26, 0, 27, 800, p1 if i % 2 else p2) for i in range(5)) + r(x0 + (0 if sg else 122), 0, 8, 800, '#000', 0, .2)
    s += p('M-10 0 H670 V60 Q610 120 550 60 Q480 116 410 60 Q330 116 250 60 Q180 116 110 60 Q50 120 -10 60 Z', p2) + l('M-10 60 Q50 120 110 60 Q180 116 250 60 Q330 116 410 60 Q480 116 550 60 Q610 120 670 60', '#E8C566', 6)
    return svg(s, gr('z', (0, b), (1, a)) + rad('gn', '#FFF0C4', .5), 660, 800)
# ------------------------------------------------------------------ gündem afişi (1000x420): yazı ve saatler oyunda gelir
def gundem(ad):
    a, m, b, ok = dict(trend=('#F2703C', '#D8336E', '#7A2FB4', '#FFE9AE'), soylenti=('#33408E', '#2A2E72', '#171A48', '#8FB4FF'))[ad]
    s = r(0, 0, 1000, 420, 'url(#z)') + ''.join(p(f'M760 210 L{760+900*math.cos(q):.0f} {210+900*math.sin(q):.0f} L{760+900*math.cos(q+.13):.0f} {210+900*math.sin(q+.13):.0f} Z', '#FFF', .07) for q in np_acilar(24)) + c(760, 210, 190, '#FFF', .12) + c(760, 210, 140, '#FFF', .12)
    s += l('M-10 380 L120 330 L200 356 L330 268 L420 300 L560 190', ok, 9, .28) + p('M560 190 l-46 8 l28 32 Z', ok, .28)
    if ad == 'soylenti': s += ''.join(t(x, y, q, '?', '#FFF', 0).replace('fill=', f'opacity="{o}" fill=') for x, y, q, o in ((560, 130, 120, .16), (930, 380, 150, .14), (470, 400, 90, .10), (905, 110, 80, .12)))
    else: s += ''.join(pirilti(x, y, q) for x, y, q in ((575, 90, 20), (930, 70, 26), (950, 350, 20), (560, 350, 14)))
    return svg(s, gr('z', (0, a), (.5, m), (1, b), x2=1), 1000, 420)
def halka_hikaye(): return svg(halka_(80, 80, 73, 'url(#z)', 9), gr('z', (0, '#F9C13C'), (.5, '#E0407C'), (1, '#8A3FC4'), x2=1), 160, 160)
