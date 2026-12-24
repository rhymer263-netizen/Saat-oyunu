"""Takvim uygulamasının resimleri (1600x800): İstanbul'da hava (mevsim mevsim), özel günler, usta ziyareti, tamirci yarışması."""
from sokak import *
from bogaz import mosque, cloud, tree, cypress, ferry, gull
from manzara import *
from dukkan import el, cerceve, koli
from kisi import pirilti, yildiz
H2 = 800
def svg(s, d='', w=W, h=H2): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}"><defs>{d}</defs>{s}</svg>'
def don(s, x, y, a=0, k=1.0): return f'<g transform="translate({x} {y}) rotate({a}) scale({k})">{s}</g>'
def halka_(x, y, q, f, w, o=1): return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{q}" fill="none" stroke="{f}" stroke-width="{w}" opacity="{o}"/>'
# ------------------------------------------------------------------ hava
GOK = dict(gunesli=((0, '#4E9FD6'), (.55, '#9CD2E6'), (1, '#FCE9C2')), bulutlu=((0, '#7E97AC'), (.6, '#AFC1CC'), (1, '#DADFDC')),
           yagmurlu=((0, '#46566C'), (.6, '#71859A'), (1, '#9FB0BB')), karli=((0, '#8FA6BC'), (.6, '#BCCBD8'), (1, '#E9EEF2')))
SU = dict(gunesli=('#8CC7D2', '#2E7C9C'), bulutlu=('#A3B5BF', '#54707F'), yagmurlu=('#73889A', '#34495C'), karli=('#AFC0CC', '#5A7488'))
YAPRAK = dict(kis=None, ilkbahar=(('#D9719F', '#B95587', '#F2A3C4'), ('#6FA860', '#4F8A52', '#A3CF82')), yaz=(('#4F8A52', '#3B6E45', '#7DB36A'), ('#5B9A54', '#417A4A', '#8CC172')),
              sonbahar=(('#D98A34', '#B4622A', '#F0B85A'), ('#C4602E', '#97432A', '#E89350')))
def ciplak(x, y, k, kar):
    s = p(f'M{x-10*k} {y} L{x-5*k} {y-120*k} h{10*k} L{x+10*k} {y} Z', '#5F4538')
    D = ('M0 -112 Q-10 -160 -46 -190', 'M0 -112 Q6 -170 0 -226', 'M0 -112 Q16 -156 52 -184', 'M-24 -168 Q-30 -196 -22 -222', 'M28 -166 Q34 -196 28 -218', 'M-34 -178 Q-56 -176 -72 -186', 'M38 -174 Q58 -170 74 -180', 'M0 -190 Q14 -206 20 -226')
    q = ''.join(l(d, '#5F4538', w) for d, w in zip(D, (9, 9, 9, 6, 6, 6, 6, 5)))
    if kar: q += ''.join(l(d, '#F7FBFE', 4, .95, 'transform="translate(-2 -4)"') for d in D)
    return s + grp(q, x, y, k)
def agac_m(x, y, k, m, i, kar=False): return ciplak(x, y, k, kar) if YAPRAK[m] is None else agac(x, y, k, *YAPRAK[m][i % 2]) + (''.join(el(x + dx * k, y + dy * k, q * k, q * .34 * k, '#F7FBFE') for dx, dy, q in ((-44, -178, 34), (0, -230, 40), (42, -186, 34))) if kar else '')
def semsiye(x, y, k, f, g_, manto='#2F4A6A'):
    s = r(-13, -78, 11, 78, '#26303C', 3) + r(5, -78, 11, 78, '#1E2732', 3) + p('M-24 -62 Q-26 -150 0 -154 Q28 -150 27 -62 Z', manto) + c(2, -172, 19, '#E8B48C') + p('M-18 -176 q4 -22 24 -20 q16 2 15 20 Z', '#4A2F26')
    s += l('M20 -128 L34 -150 V-236', '#2B2F38', 5) + p('M-74 -204 Q-64 -284 34 -290 Q132 -284 142 -204 Q126 -220 106 -206 Q88 -222 70 -206 Q52 -222 34 -206 Q14 -222 -4 -206 Q-22 -222 -38 -206 Q-58 -220 -74 -204 Z', f) + p('M34 -290 Q132 -284 142 -204 Q126 -220 106 -206 Q88 -222 70 -206 Q66 -262 34 -290 Z', g_)
    return grp(s + l('M34 -290 V-300', '#2B2F38', 5), x, y, k)
def kardanadam(x, y, k):
    s = el(0, 2, 84, 12, '#6E8296', .35) + c(0, -54, 60, '#FBFDFE') + c(0, -134, 42, '#FBFDFE') + p('M10 -112 a60 60 0 0 1 0 116 a64 64 0 0 0 0 -116 Z', '#C4D3DF', .8) + p('M10 -174 a42 42 0 0 1 6 80 a46 46 0 0 0 -6 -80 Z', '#C4D3DF', .8)
    s += p('M-40 -110 Q0 -92 40 -110 L38 -94 Q0 -76 -38 -94 Z', '#C8372D') + p('M20 -96 l22 46 l-18 6 l-18 -44 Z', '#A82B24') + c(-14, -144, 5, '#2B2F38') + c(16, -144, 5, '#2B2F38') + p('M2 -136 l34 8 l-34 6 Z', '#EE8A32') + l('M-14 -118 Q2 -110 18 -118', '#2B2F38', 3.4)
    s += r(-44, -178, 88, 10, '#26303C', 4) + r(-28, -226, 56, 52, '#26303C', 4) + r(-28, -190, 56, 11, '#C8372D') + ''.join(c(0, yy, 5, '#2B2F38') for yy in (-70, -46)) + l('M-54 -72 L-104 -104 M-88 -94 l-6 -18 M54 -72 L104 -92', '#5F4538', 6)
    return grp(s + don(watch(0, 0, 11, '#7A3E22', '#FFF8E6', '#D9B24A'), 82, -83, 68), x, y, k)
def hava(m, w):
    """m: kis, ilkbahar, yaz, sonbahar; w: gunesli, bulutlu, yagmurlu, karli."""
    kar, yag, gun = w == 'karli', w == 'yagmurlu', w == 'gunesli'; h = 452; rnd = random.Random(sum(map(ord, m + w)))
    d = gr('gok', *GOK[w]) + gr('su', (0, SU[w][0]), (1, SU[w][1])) + rad('gn', '#FFF6D0', .95) + gr('rih', (0, '#F2F6F9' if kar else '#D9C9AC'), (1, '#C9D5DF' if kar else '#A08C7C'))
    s = r(0, 0, W, h + 4, 'url(#gok)')
    if gun: s += c(560, 150, 260, 'url(#gn)') + c(560, 150, 58, '#FFF4C4')
    B = dict(gunesli=((210, 120, 1.0, .85), (900, 90, .8, .75), (1240, 190, .7, .6)), bulutlu=((160, 110, 1.7, .95), (560, 70, 2.0, .9), (900, 170, 1.5, .85), (1300, 90, 1.9, .9), (330, 220, 1.2, .7)),
             yagmurlu=((140, 80, 2.2, .95), (520, 50, 2.6, .95), (980, 90, 2.3, .95), (1420, 60, 2.6, .95), (760, 170, 1.7, .8)), karli=((180, 90, 2.0, .8), (700, 60, 2.3, .8), (1250, 110, 2.0, .8)))[w]
    bf = dict(gunesli='#FFFFFF', bulutlu='#E9EEF0', yagmurlu='#5A6B80', karli='#F4F7FA')[w]
    s += ''.join(cloud(x, y, k, o, bf if i % 2 or w != 'yagmurlu' else '#4C5C70') for i, (x, y, k, o) in enumerate(B))
    # karşı kıyı: cami siluetleri, tepeler
    u1, u2 = dict(gunesli=('#A9C3C8', '#7FA6A4'), bulutlu=('#9FB0BA', '#7E949C'), yagmurlu=('#66798C', '#53677A'), karli=('#C3D0DA', '#A5B7C4'))[w]
    s += p(f'M0 {h} V{h-60} Q160 {h-104} 360 {h-78} T760 {h-64} T1060 {h-40} V{h} Z', u1) + mosque(250, h - 74, .86, u2) + mosque(668, h - 58, .62, u2) + p(f'M0 {h} V{h-26} Q200 {h-56} 420 {h-34} T900 {h-16} V{h} Z', u2)
    rn2 = random.Random(5)
    s += ''.join(r(X, h - 16 - rn2.random() * 22, 22, 40, rn2.choice(('#E8D3AE', '#D9A08A', '#F1E3C6', '#C9B79C')), 1, .75 if gun else .45) for X in range(0, 900, 25))
    # Galata yamacı
    rn = random.Random(21); P = ('#E8D3AE', '#D98A72', '#F1E3C6', '#8FB5B2', '#E6B26E', '#C97F86', '#B7C3A0', '#F4EAD6', '#D9A06A')
    a = ''
    for z, (y0, kk) in enumerate(((-150, .62), (-74, .78), (0, 1.0))):
        X = 940 - z * 10
        if z == 1: a += kule(1240, h - 96, .62) + (p(f'M{1240-34} {h-96-259} L1240 {h-96-340} L{1240+34} {h-96-259} Q1240 {h-96-268} {1240-34} {h-96-259} Z', '#F7FBFE') + r(1240 - 42, h - 96 - 241, 84, 7, '#F7FBFE', 3) if kar else '')
        while X < 1640:
            q = rn.choice((66, 78, 92, 104)) * kk; tep = (56 - 16 * z) * math.exp(-((X - 1240) / 260)**2) - (110 - 40 * z) * max(0, (1080 - X) / 200); hh = rn.choice((82, 100, 120)) * kk; Y = h + 6 + y0 - tep * 1.0
            f = rn.choice(P); a += ev(X, Y + 90, q, hh + 60, f, '#F7FBFE' if kar else rn.choice(('#C0654C', '#B5523C', '#A8584A')), rn.randrange(9)); X += q + 1
            if rn.random() < .2: a += cypress(X, Y + 40, 24 * kk)
        if z < 2: a += r(860, 0, 800, h, dict(gunesli='#A9CBD6', bulutlu='#A9B9C3', yagmurlu='#53677A', karli='#D3DEE6')[w], 0, 0)
    s += f'<clipPath id="kiyi"><path d="M880 0 H1640 V{h+4} H880 Z"/></clipPath><g clip-path="url(#kiyi)">{a}</g>'
    # deniz, vapur, yakamoz
    g = 668; s += r(0, h + 2, W, g - h, 'url(#su)') + r(0, h, W, 5, '#FFF', 0, .3)
    for _ in range(120): u = rnd.random(); y = h + 8 + u * u * (g - h); q = 16 + (y - h) * .55; s += r(rnd.random() * W - 40, y, q, 2 + (y - h) * .014, rnd.choice(('#FFF', '#FFF', SU[w][1])), 2, .26)
    if gun: s += ''.join(r(560 - (30 + j * 5) / 2 + 13 * math.sin(j * 1.7), h + 8 + j * 12, 30 + j * 5 + 20 * math.sin(j * 2.1), 4, '#FFF1B8', 2, .7) for j in range(14))
    s += ferry(720, h + 62, .92) + (gull(330, 250, .9) + gull(430, 206, .66) + gull(880, 190, .6) if not yag and not kar else '')
    # rıhtım
    s += r(0, g, W, 140, 'url(#rih)') + r(0, g, W, 14, '#FFF' if kar else '#F0E2C4', 2) + r(0, g + 14, W, 7, '#000', 0, .12) + ''.join(r(X, g + 40 + (28 if (X // 120) % 2 else 0), 108, 5, '#8A7668' if not kar else '#B4C3CF', 2, .4) for X in range(-20, 1620, 120))
    s += ''.join(r(X - 7, g - 46, 14, 50, '#2B3440', 3) + c(X, g - 50, 10, '#2B3440') + (el(X, g - 58, 11, 5, '#F7FBFE') if kar else '') for X in range(60, 1640, 185)) + r(0, g - 34, W, 5, '#2B3440') + r(0, g - 14, W, 5, '#2B3440')
    s += agac_m(1500, g + 40, 1.75, m, 0, kar) + agac_m(1290, g + 24, 1.25, m, 1, kar) + sokaklamba(1130, g + 30, .95)
    s += r(1326, g - 6, 128, 12, '#8A5A34', 3) + r(1326, g - 34, 128, 10, '#9A673C', 3) + r(1326, g - 18, 128, 8, '#9A673C', 3) + r(1336, g + 6, 9, 30, '#2B3440') + r(1434, g + 6, 9, 30, '#2B3440') + (r(1324, g - 12, 132, 8, '#F7FBFE', 4) if kar else '')
    if gun or w == 'bulutlu': s += grp(cat(0, 0), 1366, g - 4, .62)
    if m == 'sonbahar': s += ''.join(don(p('M-9 0 Q0 -9 10 0 Q0 9 -9 0 Z', rnd.choice(('#D98A34', '#C4602E', '#F0B85A'))), 1140 + rnd.random() * 440, (g + 18 + rnd.random() * 90) if i < 26 else 380 + rnd.random() * 280, rnd.random() * 180, 1.2) for i in range(38))
    if m == 'ilkbahar': s += ''.join(don(el(0, 0, 7, 4, rnd.choice(('#F2A3C4', '#D9719F', '#FBD3E3'))), 1180 + rnd.random() * 420, (g + 20 + rnd.random() * 80) if i < 24 else 420 + rnd.random() * 230, rnd.random() * 180) for i in range(36))
    if yag:
        s += r(0, 0, W, H2, '#1E2C44', 0, .20) + ''.join(el(X, Y, q, q * .13, '#BFD0DC', .5) for X, Y, q in ((980, 740, 120), (1420, 764, 150), (560, 770, 120), (180, 744, 90)))
        s += c(1130 - 42, g - 247, 60, '#FFE9AE', .30) + c(1130 + 42, g - 247, 60, '#FFE9AE', .30) + semsiye(1010, g + 58, 1.06, '#D8433A', '#B4322C') + semsiye(1226, g + 66, 1.0, '#F0B43C', '#CF8F22', '#5A3A5E')
        s += ''.join(l(f'M{X:.0f} {Y:.0f} l-13 46', '#E3EDF5', 3, rnd.choice((.28, .42, .56))) for X, Y in ((rnd.random() * 1700, rnd.random() * 800 - 30) for _ in range(190)))
    if kar:
        s += kardanadam(1010, g + 86, 1.0) + ''.join(c(rnd.random() * W, rnd.random() * H2, rnd.choice((3, 4, 5, 7)), '#FFF', rnd.choice((.7, .9))) for _ in range(190))
    return svg(s, d)
HAVA = [(m, w) for m in ('kis', 'ilkbahar', 'yaz', 'sonbahar') for w in ('gunesli', 'bulutlu', 'yagmurlu', 'karli') if not (w == 'karli' and m == 'yaz')]
# ------------------------------------------------------------------ hediye masası parçaları
def bsaat(x, y, q, band, face, rim, a=0, krono=False, celik=False):
    """Yakından saat: kayış, kulaklar, kurma kolu, saat çizgileri, camın parlaması."""
    B = q * .62; s = p(f'M{-B} {-q*2.5} h{2*B} L{B*1.16} {-q*.8} h{-2.32*B} Z M{-B} {q*2.5} h{2*B} L{B*1.16} {q*.8} h{-2.32*B} Z', band)
    if celik: s += ''.join(l(f'M{-B*1.05} {yy*q} h{2.1*B}', '#000', q * .05, .22) for yy in (-2.2, -1.9, -1.6, -1.3, 1.3, 1.6, 1.9, 2.2)) + ''.join(r(-B * .34, yy * q - q * .14, B * .68, q * .28, '#FFF', 0, .22) for yy in (-2.05, -1.75, -1.45, 1.45, 1.75, 2.05))
    else: s += l(f'M{-B*.8} {-q*2.4} L{-B*.92} {-q*.95} M{B*.8} {-q*2.4} L{B*.92} {-q*.95} M{-B*.8} {q*2.4} L{-B*.92} {q*.95} M{B*.8} {q*2.4} L{B*.92} {q*.95}', '#FFF', q * .035, .45)
    s += r(q * .96, -q * .13, q * .2, q * .26, rim, q * .05) + c(0, 0, q, rim) + p(f'M{q*.2} {-q*.98} A{q} {q} 0 0 1 {q*.2} {q*.98} A{q*1.3} {q*1.3} 0 0 0 {q*.2} {-q*.98} Z', '#000', .16) + c(0, 0, q * .82, face) + halka_(0, 0, q * .82, '#000', q * .03, .25)
    ink = '#2A2C33' if face[1] in 'FEDfed' else '#F4E9CE'
    s += ''.join(l('M%.1f %.1f L%.1f %.1f' % (q * .72 * math.sin(i * math.pi / 6), -q * .72 * math.cos(i * math.pi / 6), q * .6 * math.sin(i * math.pi / 6), -q * .6 * math.cos(i * math.pi / 6)), ink, q * (.07 if i % 3 == 0 else .04)) for i in range(12))
    if krono: s += ''.join(c(X * q, Y * q, q * .19, '#000', .14) + halka_(X * q, Y * q, q * .19, ink, q * .025) for X, Y in ((-.34, 0), (.34, 0), (0, .36)))
    s += l(f'M0 0 L{-q*.27} {-q*.27}', ink, q * .085) + l(f'M0 0 L{q*.34} {-q*.42}', ink, q * .06) + c(0, 0, q * .07, '#D8433A') + p(f'M{-q*.55} {-q*.5} Q{-q*.2} {-q*.82} {q*.2} {-q*.74} Q{-q*.2} {-q*.6} {-q*.45} {-q*.2} Z', '#FFF', .3)
    return don(s, x, y, a)
def skutu(x, y, k, dis, ic, saat, ku='#F6EAD2'):
    """Açık saat kutusu: kapağı arkada, içindeki yastıkta saat."""
    s = el(0, 6, 190, 20, '#000', .22) + p('M-150 -118 L-134 -262 H134 L150 -118 Z', dis) + p('M-132 -124 L-118 -248 H118 L132 -124 Z', ic) + p('M-168 -118 H168 L156 0 H-156 Z', dis) + p('M-168 -118 H168 L165 -92 H-165 Z', '#FFF', .16) + p('M40 -118 H168 L156 0 H60 Z', '#000', .13)
    return grp(s + f'<clipPath id="kb"><rect x="-150" y="-246" width="300" height="126"/></clipPath>' + el(0, -122, 138, 24, ic) + el(0, -128, 98, 36, ku) + f'<g clip-path="url(#kb)">{saat}</g>' + p('M-168 -118 H168 L165 -100 H-165 Z', dis) + r(-104, -72, 208, 44, '#000', 6, .18) + cerceve(-104, -72, 208, 44, '#E8C566', 2, 6) + t(0, -42, 21, 'SAAT DÜKKÂNI', '#E8C566', 2), x, y, k)
def paket(x, y, w, h, f, b, k=0):
    s = el(x + w / 2, y + 4, w * .58, 11, '#000', .2) + r(x, y - h, w, h, f, 5) + r(x + w * .7, y - h, w * .3, h, '#000', 5, .1) + r(x - 6, y - h - 16, w + 12, h * .24 + 12, f, 5) + r(x - 6, y - h - 16 + h * .24 + 8, w + 12, 6, '#000', 0, .14) + r(x + w * .42, y - h - 16, w * .16, h + 16, b)
    X, Y = x + w / 2, y - h - 16; q = min(w, 120) * .32
    return s + p(f'M{X} {Y} C{X-q*2} {Y-q*1.7} {X-q*2.3} {Y+q*.1} {X} {Y} C{X+q*2} {Y-q*1.7} {X+q*2.3} {Y+q*.1} {X} {Y} Z', b) + p(f'M{X} {Y} C{X-q*1.3} {Y-q*.95} {X-q*1.4} {Y} {X} {Y} C{X+q*1.3} {Y-q*.95} {X+q*1.4} {Y} {X} {Y} Z', '#000', .2) + c(X, Y - 2, q * .26, b)
def kalp(x, y, q, f, hi=True): return p(f'M{x} {y+q} C{x-q*1.7} {y-q*.1} {x-q*.95} {y-q*1.25} {x} {y-q*.45} C{x+q*.95} {y-q*1.25} {x+q*1.7} {y-q*.1} {x} {y+q} Z', f) + (el(x - q * .5, y - q * .42, q * .16, q * .24, '#FFF', .5) if hi else '')
def gul(x, y, q, f, g_): return c(x, y, q, f) + p(f'M{x-q} {y} a{q} {q} 0 0 0 {2*q} 0 q{-q*.5} {q*.5} {-q} {q*.5} t{-q} {-q*.5} Z', g_, .7) + halka_(x, y - q * .1, q * .52, g_, q * .15, .9) + c(x + q * .06, y - q * .1, q * .2, g_)
def papatya(x, y, q, f='#FFF', g_='#F4C04C'): return ''.join(don(el(0, -q * .68, q * .27, q * .44, f), x, y, a) for a in range(0, 360, 45)) + c(x, y, q * .32, g_)
def lale(x, y, q, f, g_): return p(f'M{x-q*.6} {y-q*.3} L{x-q*.55} {y-q*1.1} L{x-q*.2} {y-q*.75} L{x} {y-q*1.25} L{x+q*.2} {y-q*.75} L{x+q*.55} {y-q*1.1} L{x+q*.6} {y-q*.3} Q{x+q*.5} {y+q*.4} {x} {y+q*.42} Q{x-q*.5} {y+q*.4} {x-q*.6} {y-q*.3} Z', f) + p(f'M{x+q*.1} {y-q*.9} L{x+q*.2} {y-q*.75} L{x+q*.55} {y-q*1.1} L{x+q*.6} {y-q*.3} Q{x+q*.5} {y+q*.4} {x} {y+q*.42} Z', g_, .7)
def vazo(x, y, k, f, cicek, yap='#4F8A52'):
    s = el(0, 4, 74, 11, '#000', .2) + ''.join(l(f'M0 -100 Q{X*.4:.0f} {(Y-100)*.6:.0f} {X} {Y}', yap, 6) for X, Y, _ in cicek) + ''.join(don(el(0, -34, 13, 38, yap), X * .45, (Y - 100) * .55, a) for (X, Y, _), a in zip(cicek, (-50, 40, -20, 60, -65, 20, 30)))
    return grp(s + ''.join(z(X, Y) for X, Y, z in cicek) + p('M-46 0 Q-70 -58 -34 -100 H34 Q70 -58 46 0 Z', f) + p('M10 0 Q34 -58 12 -100 H34 Q70 -58 46 0 Z', '#000', .14) + el(0, -100, 35, 8, '#000', .22) + el(-30, -52, 7, 24, '#FFF', .3), x, y, k)
def masa(y, ust, on, ort=None): return r(0, y, W, H2 - y, on) + r(0, y, W, 26, ust) + r(0, y + 26, W, 12, '#000', 0, .2) + (p('M' + ' L'.join(f'{X} {y+26 if i%2==0 else y+86}' for i, X in enumerate(range(-40, 1700, 58))) + f' V{y} H-40 Z', ort) if ort else '')
def kart(x, y, w, h, a, f, yazi, ink, ust=''): return don(r(-w / 2, -h, w, h, '#000', 5, .18, 'transform="translate(6 5)"') + r(-w / 2, -h, w, h, f, 5) + cerceve(-w / 2 + 9, -h + 9, w - 18, h - 18, ink, 2.5, 3, .5) + ust + t(0, -26, 23, yazi, ink, 2), x, y, a)
def desen(f, ne, sx=130, sy=120, o=.16, y1=640): return f'<g opacity="{o}">' + ''.join(ne(x + (sx / 2 if j % 2 else 0), y, f) for j, y in enumerate(range(30, y1, sy)) for x in range(20, W + sx, sx)) + '</g>'
def bardak(x, y, k): return grp(el(0, 0, 58, 11, '#FFF') + el(0, -3, 40, 7, '#D9E0E4') + p('M-25 -88 q9 34 3 48 q-4 23 9 36 h26 q13 -13 9 -36 q-6 -14 3 -48 Z', '#C4501F') + p('M-25 -88 q9 34 3 48 l0 0 q3 -14 1 -22 h42 q-1 -12 4 -26 Z', '#FFF', .35) + el(0, -88, 25, 6, '#E88A4A') + l('M-10 -108 q-9 -13 0 -26 M9 -108 q-9 -13 0 -26', '#FFF', 4, .45), x, y, k)
def fincan(x, y, k, f='#FFF'): return grp(el(0, 0, 66, 12, f) + el(0, -3, 44, 7, '#000', .1) + p('M-38 -56 H38 Q36 -10 14 -5 H-14 Q-36 -10 -38 -56 Z', f) + l('M37 -44 q26 -2 20 18 q-6 12 -26 10', f, 8) + el(0, -56, 38, 8, '#5A3018') + p('M-38 -40 H38 l-2 9 H-36 Z', '#C9A23B') + l('M-10 -74 q-9 -13 0 -26 M9 -74 q-9 -13 0 -26', '#FFF', 4, .45), x, y, k)
def balon_(x, y, q, f, g_, ip): return l(f'M{x} {y+q} Q{x-14} {(y+q+ip)/2} {x+8} {ip}', '#FFF', 2.5, .7) + kalp(x, y, q, f) + p(f'M{x} {y+q} l-8 12 h16 Z', g_)
def kitap(x, y, w, h, f, yz='#F6EFE0'): return r(x, y - h, w, h, f, 4) + r(x + w - 16, y - h + 5, 16, h - 10, yz, 1) + r(x + 22, y - h, 9, h, '#E8C566', 0, .85) + r(x, y - 6, w, 6, '#000', 3, .15)
def kolonya(x, y, k): return grp(el(0, 2, 44, 8, '#000', .2) + r(-36, -120, 72, 120, '#F4D77A', 8) + r(-36, -120, 22, 120, '#FFF', 8, .35) + r(-26, -84, 52, 54, '#FFF8E2', 4) + t(0, -50, 13, 'LİMON', '#7A8A2E', 1) + c(0, -68, 8, '#E3C23A') + r(-14, -146, 28, 28, '#EAD9A0', 3) + r(-19, -166, 38, 24, '#2F6E58', 5), x, y, k)
def flama(y, dip, renk, n=22, x0=-20, x1=1620):
    q = (x1 - x0) / n; f = lambda x: y + dip * 4 * ((x - x0) / (x1 - x0)) * (1 - (x - x0) / (x1 - x0))
    return l(f'M{x0} {y} Q{(x0+x1)/2} {y+2*dip} {x1} {y}', '#FFF', 4, .8) + ''.join(p(f'M{x0+i*q+6:.0f} {f(x0+i*q+6):.0f} L{x0+(i+1)*q-6:.0f} {f(x0+(i+1)*q-6):.0f} L{x0+(i+.5)*q:.0f} {f(x0+(i+.5)*q)+52:.0f} Z', renk[i % len(renk)]) for i in range(n))
ALTIN, GUMUS = ('#FFF8E6', '#DDB04A'), ('#F4F6F8', '#B9C1CA')
# ------------------------------------------------------------------ özel günler
def sevgililer():
    s = r(0, 0, W, H2, 'url(#z)') + desen('#FFF', lambda x, y, f: kalp(x, y, 13, f, False), o=.13) + c(800, 380, 420, 'url(#gn)')
    s += ''.join(balon_(x, y, q, f, g_, 640) for x, y, q, f, g_ in ((330, 250, 74, '#E8475A', '#B72D44'), (468, 170, 58, '#FF8FA3', '#D95F7A'), (226, 380, 50, '#FFB9C6', '#DE8197'), (1290, 210, 66, '#FF8FA3', '#D95F7A'), (1410, 320, 54, '#E8475A', '#B72D44')))
    s += masa(622, '#FFF3EC', '#C93A50', '#FFF3EC') + skutu(800, 700, 1.32, '#8E1F35', '#5E1224', bsaat(0, -150, 62, '#8C4A2C', *ALTIN)) + paket(470, 712, 150, 110, '#F7D3D8', '#D03A50')
    s += don(p('M-24 0 L-70 -160 H70 L24 0 Z', '#F6E2C4') + p('M10 0 L30 -160 H70 L24 0 Z', '#000', .1) + ''.join(gul(X, Y, 29, '#E23A4E', '#A3203A') for X, Y in ((-54, -180), (0, -196), (54, -180), (-28, -226), (28, -228), (0, -160))) + r(-32, -54, 64, 15, '#D03A50', 4), 1150, 712, 14, 1.15)
    return svg(s + fincan(1370, 706, 1.0) + fincan(270, 706, 1.0) + ''.join(kalp(x, y, 9, '#E8475A', False) for x, y in ((650, 722), (690, 740), (960, 728), (1010, 744))), gr('z', (0, '#F48BA0'), (1, '#E86A86')) + rad('gn', '#FFE3E3', .8))
def kadinlar():
    def mimoza(x, y): return ''.join(c(x + dx, y + dy, q, f) for dx, dy, q, f in ((-20, 6, 13, '#F2C53A'), (2, -14, 15, '#FBD95A'), (22, 2, 13, '#F2C53A'), (-8, 20, 12, '#FBD95A'), (14, 22, 11, '#E3AE28'), (-26, -14, 10, '#FBD95A'), (24, -20, 10, '#FBD95A')))
    s = r(0, 0, W, H2, 'url(#z)') + desen('#FFF', lambda x, y, f: papatya(x, y, 17, f, '#B79AD6'), 170, 140, .15) + c(800, 360, 420, 'url(#gn)') + r(1070, 90, 300, 380, '#F6EFE4', 150) + r(1088, 108, 264, 344, '#C9DDEA', 132) + p('M1140 440 L1260 112 h50 L1190 452 Z', '#FFF', .4)
    s += masa(622, '#F3E6D4', '#7A4FA0', '#F3E6D4') + vazo(430, 700, 1.55, '#F3F0FA', [(-92, -196, mimoza), (-34, -246, mimoza), (40, -236, mimoza), (96, -188, mimoza), (2, -178, mimoza), (-62, -140, mimoza), (66, -136, mimoza)], '#7E9C52')
    s += skutu(850, 704, 1.32, '#5C3580', '#3F2160', bsaat(0, -150, 58, '#F0E2C8', '#FFF6F8', '#DDB04A')) + paket(1120, 712, 140, 96, '#F6D77E', '#7A4FA0')
    s += grp(el(0, 2, 46, 8, '#000', .2) + r(-40, -92, 80, 92, '#F5B9CE', 12) + r(-40, -92, 24, 92, '#FFF', 12, .4) + r(-14, -112, 28, 22, '#DDB04A', 3) + c(0, -128, 21, '#F8E6EE'), 1340, 708, 1.1) + kart(210, 716, 170, 130, -6, '#FFF9F0', '8 MART', '#7A4FA0', papatya(0, -84, 26, '#C9A6E4'))
    return svg(s, gr('z', (0, '#C7A8E0'), (1, '#A683CC')) + rad('gn', '#FFF3D8', .7))
def fanus(x, y, k, f, g_): return grp(l('M0 -400 V-96', '#C9A23B', 4) + c(0, -20, 92, f, .22) + p('M-20 -92 H20 L44 -58 H-44 Z', '#C9A23B') + p('M-44 -58 H44 L54 0 L34 46 H-34 L-54 0 Z', f) + p('M-16 -58 H16 L20 0 L12 46 H-12 L-20 0 Z', '#FFF', .4) + p('M44 -58 L54 0 L34 46 H12 L20 0 L16 -58 Z', g_, .5) + r(-38, 46, 76, 12, '#C9A23B', 3) + p('M-10 58 h20 l-10 26 Z', '#C9A23B'), x, y, k)
def hilal(x, y, q, f): return p(f'M{x+q*.35} {y-q*.94} A{q} {q} 0 1 0 {x+q*.35} {y+q*.94} A{q*.78} {q*.78} 0 1 1 {x+q*.35} {y-q*.94} Z', f)
def bayram():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(c(random.Random(i).random() * W, random.Random(i + 99).random() * 420, 2.6, '#FFF', .8) for i in range(60)) + hilal(800, 190, 84, '#FBE39A') + yildiz(850, 190, 28, '#FBE39A')
    s += grp(mosque(0, 0, 2.5, '#164A5A'), 800, 632) + grp(mosque(0, 0, 1.3, '#1E5C6C'), 1330, 632) + grp(mosque(0, 0, 1.3, '#1E5C6C'), 270, 632) + ''.join(c(650 + i * 20, 345 + 40 * math.sin(i / 15 * math.pi), 5, '#FFE9AE') for i in range(16))
    s += fanus(180, 250, 1.1, '#F08A3C', '#B4522A') + fanus(420, 170, .85, '#E8475A', '#A3203A') + fanus(1190, 170, .85, '#6FC0A6', '#2F7A6C') + fanus(1430, 250, 1.1, '#F4C04C', '#C98A2A')
    s += masa(640, '#F3E1BE', '#8E3B2E', '#F3E1BE') + skutu(800, 716, 1.2, '#17606A', '#0D3E46', bsaat(0, -150, 60, '#B9C1CA', '#17606A', '#D7DDE3', celik=True))
    s += grp(el(0, 2, 120, 14, '#000', .2) + p('M-112 -54 H112 Q92 0 40 0 H-40 Q-92 0 -112 -54 Z', '#D9B24A') + p('M20 -54 H112 Q92 0 40 0 Z', '#000', .14) + ''.join(don(p('M-30 -9 L-18 0 L-30 9 Z M30 -9 L18 0 L30 9 Z', f) + el(0, 0, 21, 13, f) + el(-5, -4, 8, 3, '#FFF', .5), X, Y, a) for X, Y, a, f in ((-66, -66, 14, '#E8475A'), (-18, -72, -12, '#5AA7D0'), (36, -68, 20, '#F4C04C'), (76, -64, -20, '#7DB36A'), (-42, -94, -26, '#B07ACC'), (10, -100, 8, '#EE8A32'), (54, -92, -8, '#E8475A'))), 410, 716, 1.2)
    return svg(s + kolonya(1090, 716, 1.15) + fincan(1240, 716, 1.0) + bardak(1400, 716, 1.0) + bardak(210, 716, 1.0), gr('z', (0, '#123B5A'), (.7, '#2E7C8C'), (1, '#8CC0B0')))
def anneler():
    s = r(0, 0, W, H2, 'url(#z)') + desen('#FFF', lambda x, y, f: lale(x, y, 17, f, f), 150, 130, .20) + r(900, 60, 460, 400, '#FFF9EE', 10) + r(920, 80, 420, 360, '#BFE3F0') + cloud(1050, 170, .9, .9, '#FFF') + cloud(1260, 230, .6, .9, '#FFF') + p('M920 440 V360 Q1040 300 1140 350 T1340 330 V440 Z', '#8CC172') + r(1124, 80, 13, 360, '#FFF9EE') + r(920, 250, 420, 11, '#FFF9EE') + r(880, 452, 500, 22, '#F0E2C4', 4)
    s += p('M880 50 H1010 Q1000 260 890 440 Z M1380 50 H1250 Q1260 260 1370 440 Z', '#F7A8B0', .95) + masa(622, '#FFF6E8', '#E08A5C', '#FFF6E8')
    L = [(-80, -206, '#E8475A', '#B72D44'), (-30, -256, '#F4B43C', '#D98A1E'), (30, -250, '#FF8FA3', '#D95F7A'), (84, -204, '#E8475A', '#B72D44'), (0, -190, '#F6EFE0', '#DCCBB0')]
    s += vazo(470, 704, 1.5, '#5E9FBE', [(X, Y, (lambda f, g_: lambda x, y: lale(x, y, 36, f, g_))(f, g_)) for X, Y, f, g_ in L]) + skutu(850, 706, 1.32, '#C8576B', '#8E3447', bsaat(0, -150, 58, '#8C4A2C', '#FFFDF6', '#DDB04A'))
    s += kart(1190, 712, 200, 160, 7, '#FFFDF8', 'CANIM ANNEM', '#C8576B', kalp(0, -102, 32, '#E8475A')) + bardak(1390, 708, 1.1) + paket(180, 712, 130, 100, '#FBE0B0', '#E8475A')
    return svg(s, gr('z', (0, '#FBD5B8'), (1, '#F5B9A0')))
def babalar():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(r(X, 0, 5, 640, '#FFF', 0, .06) for X in range(0, 1640, 64)) + r(110, 70, 480, 22, '#6E4426', 4)
    s += r(110, 270, 480, 20, '#6E4426', 4) + ''.join(r(X, 270 - h, w, h, f, 2) + r(X, 270 - h + 14, w, 6, '#E8C566', 0, .7) for X, w, h, f in ((130, 34, 130, '#9A3A2E'), (168, 28, 150, '#2F5F7C'), (200, 38, 120, '#C98A3E'), (242, 30, 144, '#4F7A5A'), (276, 34, 128, '#7A3E5E'))) + grp(p('M-70 0 L-52 -26 H40 L70 0 Z', '#C8372D') + p('M-34 -26 Q-20 -58 4 -58 Q26 -56 34 -26 Z', '#8FB5C4') + c(-40, 0, 14, '#23252B') + c(42, 0, 14, '#23252B') + c(-40, 0, 6, '#C9CED6') + c(42, 0, 6, '#C9CED6'), 460, 256)
    s += r(1010, 70, 330, 250, '#6E4426', 6) + r(1030, 90, 290, 210, '#BFE3F0') + p('M1030 300 V240 Q1110 190 1190 236 T1320 220 V300 Z', '#7DB36A') + direkli(1180, 282, .5, '#F6F0E4', '#C8372D') + c(800, 300, 380, 'url(#gn)')
    s += masa(622, '#A8703E', '#6B4226') + skutu(800, 706, 1.32, '#23343F', '#16222A', bsaat(0, -150, 63, '#5A3320', '#1F3A52', '#C9CED6', krono=True))
    s += grp(p('M-26 -190 H26 L16 -150 H-16 Z', '#B4322C') + p('M-16 -150 H16 L40 -20 L0 20 L-40 -20 Z', '#C8372D') + ''.join(p(f'M{-22-i*4+4} {-110+i*34} L{20+i*3} {-140+i*34} v14 L{-24-i*4+4} {-96+i*34} Z', '#F4DFA8') for i in range(4)), 470, 712, 1.05)
    s += kart(1130, 712, 210, 160, 6, '#F8F1E0', 'BABAMA', '#23343F', p('M-62 -92 Q-32 -132 0 -104 Q32 -132 62 -92 Q30 -78 0 -96 Q-30 -78 -62 -92 Z', '#3A2A22')) + grp(halka_(-36, -20, 30, '#23252B', 7) + halka_(36, -20, 30, '#23252B', 7) + l('M-6 -24 Q0 -32 6 -24 M-66 -24 L-92 -34 M66 -24 L92 -34', '#23252B', 6) + c(-36, -20, 27, '#CFE3EA', .35) + c(36, -20, 27, '#CFE3EA', .35), 1370, 710, .95) + bardak(290, 708, 1.1)
    return svg(s, gr('z', (0, '#3F6E66'), (1, '#2E5450')) + rad('gn', '#FFE7B0', .45))
def kep(x, y, a, k, f='#23304A', pus='#F4C04C'): return don(p('M-34 6 Q0 26 34 6 V30 Q0 48 -34 30 Z', f) + p('M0 -24 L78 0 L0 24 L-78 0 Z', f) + p('M0 -24 L78 0 L0 24 Z', '#FFF', .1) + l('M0 0 L54 14 V44', pus, 4) + r(49, 42, 10, 20, pus, 2), x, y, a, k)
def mezuniyet():
    rn = random.Random(4); s = r(0, 0, W, H2, 'url(#z)') + c(800, 200, 460, 'url(#gn)') + cloud(240, 130, 1.2, .9, '#FFF') + cloud(1380, 110, 1.3, .9, '#FFF') + cloud(960, 80, .8, .8, '#FFF')
    s += r(260, 330, 1080, 320, '#F1E3C6') + r(260, 330, 1080, 14, '#C9B08A') + p('M600 336 L800 230 L1000 336 Z', '#E8D3AE') + p('M640 330 L800 246 L960 330 Z', '#D4BC92') + c(800, 300, 27, '#FFF') + halka_(800, 300, 27, '#8A5A34', 6) + l('M800 300 V284 M800 300 L812 306', '#2B2F38', 4)
    s += ''.join(r(X, 344, 32, 300, '#FFF8E8') + r(X + 21, 344, 11, 300, '#000', 0, .08) + r(X - 7, 340, 46, 13, '#FFF8E8', 2) for X in (614, 694, 874, 954)) + r(752, 470, 96, 180, '#7A4A26', 4) + ''.join(cam(X, Y, 60, 84, '#5E8CA0') + r(X - 6, Y + 84, 72, 8, '#FFF8E8') for X in (300, 400, 500, 1040, 1140, 1240) for Y in (380, 510))
    s += r(0, 640, W, 160, '#7DB36A') + p('M640 800 L752 650 H848 L960 800 Z', '#E8D9BC') + ''.join(agac(X, 676, 1.25) for X in (120, 1480)) + flama(40, 60, ('#E8475A', '#F4C04C', '#5AA7D0', '#7DB36A'), 24)
    s += ''.join(kep(*q) for q in ((360, 230, -18, 1.15), (560, 150, 12, 1.0), (1060, 170, -10, 1.1), (1240, 270, 20, 1.05), (800, 150, 4, .9))) + ''.join(don(r(-6, -4, 12, 8, rn.choice(('#E8475A', '#F4C04C', '#5AA7D0', '#7DB36A', '#FFF'))), rn.random() * W, rn.random() * 520, rn.random() * 180, 1.3) for _ in range(70))
    s += r(0, 726, W, 74, '#8A5A34') + r(0, 726, W, 14, '#B07A48') + skutu(860, 768, .95, '#23304A', '#141D30', bsaat(0, -150, 62, '#2A2C33', '#20566E', '#C9CED6'))
    return svg(s + don(r(-110, -26, 220, 52, '#FBF4E2', 26) + el(110, 0, 12, 26, '#E3D3B0') + r(-16, -28, 32, 56, '#C8372D') + p('M-10 26 l-14 44 l18 -10 l6 12 l10 -46 Z', '#A82B24'), 600, 736, -8, 1.0) + kep(1140, 726, -4, 1.3), gr('z', (0, '#4E9FD6'), (1, '#CDEAF2')) + rad('gn', '#FFF6D0', .7))
def kurban():
    s = r(0, 0, W, H2, 'url(#z)') + c(1180, 190, 260, 'url(#gn)') + c(1180, 190, 56, '#FFF4C4') + cloud(330, 150, 1.2, .9, '#FFF') + cloud(820, 100, .9, .85, '#FFF') + p('M0 520 Q260 380 560 470 T1080 430 T1600 480 V800 H0 Z', '#9CC27C') + grp(mosque(0, 0, 1.5, '#7FA68C'), 360, 468) + ''.join(ev(X, 500 + dy, 74, 66, f, '#C0654C', i) for i, (X, dy, f) in enumerate(((560, -12, '#F1E3C6'), (640, -20, '#E6B26E'), (980, -44, '#F4EAD6'), (1060, -48, '#D98A72'), (1320, -28, '#F1E3C6'))))
    s += p('M0 600 Q420 510 820 570 T1600 560 V800 H0 Z', '#7DB36A') + flama(30, 70, ('#E8475A', '#FFF', '#2F8A8C', '#F4C04C'), 24)
    yun = ''.join(c(X, Y, q, '#FBF6EA') for X, Y, q in ((-120, -150, 62), (-60, -186, 66), (10, -194, 68), (80, -178, 64), (124, -132, 58), (90, -88, 62), (20, -76, 68), (-60, -80, 66), (-126, -104, 56), (0, -130, 90))) + ''.join(halka_(X, Y, 20, '#DCCFB4', 5, .7) for X, Y in ((-90, -140), (-30, -170), (40, -160), (86, -120), (-50, -100), (20, -104)))
    koc = el(0, 4, 190, 20, '#2A4A2A', .3) + ''.join(r(X, -50, 25, 54, '#5A4438', 5) for X in (-96, -52, 48, 92)) + yun + p('M-206 -196 Q-150 -262 -98 -206 Q-84 -140 -128 -98 Q-168 -76 -192 -112 Q-216 -150 -206 -196 Z', '#6B5244') + ''.join(c(X, Y, q, '#FBF6EA') for X, Y, q in ((-150, -226, 27), (-120, -224, 26), (-176, -214, 20))) + c(-176, -166, 8, '#1E1A18') + c(-178, -169, 3, '#FFF') + el(-186, -122, 9, 5, '#3A2A22') + p('M-102 -178 q52 -8 58 22 q-34 12 -62 -4 Z', '#5A4438')
    koc += l('M-112 -214 q46 -34 66 4 q8 40 -30 40 q-26 -6 -18 -30', '#D9B98A', 19) + l('M-112 -214 q46 -34 66 4 q8 40 -30 40 q-26 -6 -18 -30', '#B08A58', 5, .7) + p('M-128 -92 q34 26 62 -8 l10 18 q-40 42 -84 8 Z', '#C8372D') + c(-104, -70, 15, '#F4C04C') + c(10, -210, 22, '#C2552B', .55)
    s += grp(koc, 700, 716, 1.28) + ''.join(papatya(X, Y, 17) + l(f'M{X} {Y+10} v20', '#4F8A52', 4) for X, Y in ((180, 690), (260, 736), (360, 700), (980, 740), (430, 752))) + paket(1000, 726, 120, 92, '#2F8A8C', '#F4DFA8') + skutu(1260, 738, 1.05, '#7A2B2B', '#4E1818', bsaat(0, -150, 62, '#B9C1CA', '#FFFDF6', '#D7DDE3', celik=True))
    return svg(s, gr('z', (0, '#5FB2DC'), (1, '#E3F2EC')) + rad('gn', '#FFF6D0', .9))
def okul():
    s = r(0, 0, W, H2, 'url(#z)') + cloud(260, 120, 1.2, .9, '#FFF') + cloud(900, 80, .9, .85, '#FFF') + cloud(1430, 150, 1.2, .9, '#FFF') + r(420, 220, 860, 400, '#F0C58A') + r(420, 220, 860, 18, '#C98A4E') + p('M690 226 L850 120 L1010 226 Z', '#D9774A') + r(720, 220, 260, 400, '#F6D9A8') + c(850, 200, 40, '#FFF') + halka_(850, 200, 40, '#8A4A2A', 7) + l('M850 200 V176 M850 200 L868 208', '#2B2F38', 6)
    s += r(744, 270, 212, 50, '#2F5F7C', 6) + t(850, 305, 32, 'İLKOKUL', '#FFF4DC', 5) + r(790, 440, 120, 180, '#7A4A26', 4) + r(800, 450, 46, 170, '#9CC7D4') + r(854, 450, 46, 170, '#9CC7D4') + ''.join(cam(X, Y, 74, 90, '#5E8CA0') + cerceve(X, Y, 74, 90, '#FFF4DC', 7) + r(X - 8, Y + 92, 90, 9, '#FFF4DC') for X in (456, 560, 640 - 6, 1010, 1100, 1190) for Y in (280, 440) if X != 634)
    s += r(0, 612, W, 40, '#D8C9AC') + r(0, 646, W, 154, '#6A6E78') + ''.join(r(X, 720, 110, 10, '#F6EFE0', 3, .85) for X in range(-20, 1620, 210)) + agac(330, 632, 1.4, *YAPRAK['sonbahar'][0]) + agac(1360, 632, 1.4, *YAPRAK['yaz'][0])
    ser = el(0, 4, 300, 18, '#1E1A28', .3) + r(-290, -230, 520, 190, '#F4B72E', 26) + p('M200 -170 H262 Q296 -166 298 -120 V-40 H200 Z', '#F4B72E') + r(-290, -112, 588, 12, '#2B2F38') + r(-290, -84, 588, 7, '#2B2F38') + ''.join(cam(X, -204, 72, 74, '#5E8CA0') for X in (-268, -184, -100, -16)) + r(76, -204, 62, 160, '#5E8CA0', 3) + l('M107 -204 V-44', '#2B2F38', 5) + p('M160 -204 H214 Q250 -200 254 -132 H160 Z', '#8CC0D2') + t(0, -48, 26, 'OKUL TAŞITI', '#2B2F38', 3) + ''.join(c(X, -30, 40, '#23252B') + c(X, -30, 18, '#C9CED6') for X in (-180, 176)) + c(286, -70, 11, '#FFF2C6') + r(-300, -56, 14, 20, '#C8372D', 3)
    cant = lambda f, g_: el(0, 4, 62, 10, '#1E1A28', .3) + l('M-20 -132 q20 -32 40 0', g_, 9) + r(-56, -134, 112, 134, f, 30) + r(-42, -62, 84, 52, g_, 12) + r(-42, -42, 84, 5, '#FFF', 0, .5) + r(-50, -92, 100, 7, g_)
    return svg(s + grp(ser, 430, 716, 1.05) + grp(cant('#D8433A', '#A82B24'), 900, 760, 1.1) + grp(cant('#3F7FB0', '#2A5A86'), 1050, 766, 1.0) + skutu(1300, 772, 1.0, '#2F5F7C', '#1C3C52', bsaat(0, -150, 62, '#26303C', '#D9E6C4', '#4A5058')), gr('z', (0, '#5FB2DC'), (1, '#DDF0F2')))
def ogretmenler():
    s = r(0, 0, W, H2, '#F3E1BE') + r(0, 560, W, 80, '#D9BE94') + r(230, 50, 1140, 450, '#8A5A34', 10) + r(252, 72, 1096, 406, 'url(#z)') + p('M300 460 L560 80 h130 L430 470 Z', '#FFF', .05)
    s += t(800, 200, 74, '24 KASIM', '#FFF8E6', 10) + t(800, 270, 36, 'ÖĞRETMENLER GÜNÜ', '#F4DFA8', 8) + l('M420 330 q26 -34 52 0 t52 0 t52 0', '#F2A3C4', 5, .8) + l('M1090 180 h110 M1090 210 h74', '#FFF8E6', 5, .6) + kalp(1240, 330, 30, '#F2A3C4', False) + papatya(350, 160, 44, '#FFF8E6', '#F4C04C') + r(700, 478, 200, 14, '#B07A48', 3) + r(740, 468, 46, 10, '#FFF', 3) + r(800, 468, 30, 10, '#F2A3C4', 3)
    s += masa(622, '#C98F56', '#8A5A34') + kitap(250, 712, 250, 36, '#2F5F7C') + kitap(266, 676, 224, 32, '#C8372D') + kitap(256, 644, 236, 34, '#4F8A52') + c(372, 588, 34, '#D8433A') + c(394, 588, 30, '#C23228') + p('M382 560 q2 -22 16 -28', '#5A3A22') + l('M382 562 q0 -16 8 -26', '#5A3A22', 5) + p('M390 548 q20 -18 34 -4 q-16 14 -34 4 Z', '#5B9A54')
    s += skutu(800, 708, 1.25, '#3F2A20', '#261812', bsaat(0, -150, 60, '#7A3E22', *ALTIN)) + grp(halka_(-34, -16, 28, '#5A3A22', 6) + halka_(34, -16, 28, '#5A3A22', 6) + l('M-7 -20 Q0 -28 7 -20 M-62 -20 L-86 -28 M62 -20 L86 -28', '#5A3A22', 5), 590, 718, .9)
    C = [(-84, -196), (-30, -250), (34, -246), (88, -194), (0, -186), (-54, -146), (58, -142)]; F = ('#FFF', '#F2A3C4', '#F4C04C', '#FFF', '#E8475A', '#F4C04C', '#F2A3C4')
    return svg(s + vazo(1170, 706, 1.4, '#C8576B', [(X, Y, (lambda f: lambda x, y: papatya(x, y, 38, f, '#F4C04C' if f != '#F4C04C' else '#8A5A34'))(f)) for (X, Y), f in zip(C, F)]) + bardak(1390, 708, 1.1), gr('z', (0, '#35614E'), (1, '#28493C')))
def etiket(x, y, a, k, f, yazi, ip): return l(f'M{x} {y} V{y-ip}', '#E8C566', 3, .8) + don(p('M0 -14 L58 30 V178 Q58 190 46 190 H-46 Q-58 190 -58 178 V30 Z', f) + p('M10 -6 L58 30 V178 Q58 190 46 190 H10 Z', '#000', .12) + c(0, 26, 11, '#1C1A20') + t(0, 128, 54, yazi, '#FFF', 0), x, y, a, k)
def efsane():
    s = r(0, 0, W, H2, 'url(#z)') + c(800, 330, 520, 'url(#gn)') + ''.join(p(f'M{800+60*math.cos(a)} {330+60*math.sin(a)} L{800+1000*math.cos(a-.05)} {330+1000*math.sin(a-.05)} L{800+1000*math.cos(a+.05)} {330+1000*math.sin(a+.05)} Z', '#F4C04C', .06) for a in np_acilar(18))
    s += r(430, 150, 740, 210, '#C8372D', 18) + cerceve(446, 166, 708, 178, '#F4C04C', 5, 12) + t(800, 246, 76, 'EFSANE', '#FFF4DC', 14) + t(800, 322, 64, 'CUMA', '#F4C04C', 24) + ''.join(c(446 + i * 47.2, 150, 7, '#FFE9AE') + c(446 + i * 47.2, 360, 7, '#FFE9AE') for i in range(16))
    s += etiket(250, 190, -6, 1.15, '#E0822E', '%50', 220) + etiket(1350, 180, 6, 1.15, '#2F8A8C', '%40', 220) + etiket(110, 330, 5, .85, '#C8372D', '%30', 360) + etiket(1490, 340, -5, .85, '#7A4FA0', '%60', 380)
    can = lambda x, y, k, f, b, yz: grp(el(0, 4, 100, 12, '#000', .35) + l('M-34 -196 q34 -62 68 0', b, 8) + p('M-90 -196 H90 L80 0 H-80 Z', f) + p('M30 -196 H90 L80 0 H30 Z', '#000', .13) + t(0, -86, 42, yz, b, 1), x, y, k)
    return svg(s + masa(640, '#3A3440', '#1C1A20') + can(440, 716, 1.1, '#F4C04C', '#2B2F38', 'SAAT') + can(300, 724, .85, '#C8372D', '#FFF4DC', '%') + skutu(800, 722, 1.2, '#2B2F38', '#17181D', bsaat(0, -150, 62, '#23252B', '#17181D', '#DDB04A', krono=True)) + can(1150, 716, 1.1, '#2F8A8C', '#FFF4DC', 'SAAT') + can(1310, 724, .85, '#F6EFE0', '#C8372D', '%'), gr('z', (0, '#2A2630'), (1, '#17151B')) + rad('gn', '#F4A83C', .5))
def np_acilar(n): return [i * 2 * math.pi / n for i in range(n)]
def fisek(x, y, q, f): return ''.join(l(f'M{x+q*.3*math.cos(a):.1f} {y+q*.3*math.sin(a):.1f} L{x+q*math.cos(a):.1f} {y+q*math.sin(a):.1f}', f, 5, .9) + c(x + q * 1.14 * math.cos(a), y + q * 1.14 * math.sin(a), 4.5, '#FFF', .9) for a in np_acilar(12))
def yilbasi():
    rn = random.Random(8); s = r(0, 0, W, H2, '#8E2F33') + desen('#F4DFA8', lambda x, y, f: yildiz(x, y, 11, f), 120, 110, .14) + r(560, 40, 700, 470, '#FFF6E6', 14) + r(584, 64, 652, 422, 'url(#z)') + fisek(740, 180, 72, '#F4C04C') + fisek(1080, 150, 60, '#FF8FA3') + fisek(930, 250, 44, '#8CD6E0')
    s += f'<clipPath id="pc"><rect x="584" y="64" width="652" height="422"/></clipPath><g clip-path="url(#pc)">' + p('M584 486 V420 Q760 370 930 410 T1236 390 V486 Z', '#D9E6F0') + kule(1110, 430, .5) + ''.join(ev(X, 440, 70, 70 + (X % 3) * 14, '#46507A', '#F4F9FD', X % 9) for X in (600, 676, 752, 828, 960, 1180)) + ''.join(c(584 + rn.random() * 652, 64 + rn.random() * 422, rn.choice((3, 4, 5)), '#FFF', .9) for _ in range(70)) + '</g>' + r(904, 64, 13, 422, '#FFF6E6') + r(584, 280, 652, 11, '#FFF6E6') + r(540, 504, 740, 22, '#F3E1BE', 4)
    cam_ = cam_agaci(0, 0, 2.15, '#2F7A56', False) + ''.join(c(X, Y, 15, f) + c(X - 4, Y - 5, 4, '#FFF', .7) for X, Y, f in ((-110, -70, '#E8475A'), (-34, -86, '#F4C04C'), (60, -72, '#5AA7D0'), (124, -60, '#E8475A'), (-78, -180, '#5AA7D0'), (6, -192, '#E8475A'), (86, -180, '#F4C04C'), (-46, -292, '#F4C04C'), (40, -300, '#E8475A'), (-4, -390, '#5AA7D0'))) + yildiz(0, -510, 42, '#F4C04C')
    s += masa(650, '#FFF6E6', '#5E1F24', '#FFF6E6') + grp(cam_, 330, 700, 1.0) + paket(160, 730, 110, 80, '#F4C04C', '#C8372D') + paket(440, 736, 130, 96, '#2F8A8C', '#F4DFA8') + skutu(850, 728, 1.2, '#7A1F26', '#4C1016', bsaat(0, -150, 62, '#23252B', '#1C2A44', '#DDB04A')) + paket(1120, 736, 150, 110, '#C8372D', '#F4DFA8') + paket(1300, 736, 100, 150, '#46507A', '#F4C04C')
    s += c(1420, 210, 92, '#6E4426') + c(1420, 210, 78, '#FFF8E6') + ''.join(l('M%.1f %.1f L%.1f %.1f' % (1420 + 66 * math.sin(a), 210 - 66 * math.cos(a), 1420 + 56 * math.sin(a), 210 - 56 * math.cos(a)), '#2B2F38', 5) for a in np_acilar(12)) + l('M1420 210 V166', '#2B2F38', 9) + l('M1420 210 L1412 154', '#2B2F38', 6) + c(1420, 210, 7, '#C8372D')
    s += l('M0 30 Q140 110 280 44 T560 30', '#2F6152', 14) + ''.join(c(20 + i * 40, 46 + 24 * math.sin(i * 1.1), 8, ('#F4C04C', '#FF8FA3', '#8CD6E0')[i % 3]) for i in range(14))
    return svg(s, gr('z', (0, '#141C3E'), (1, '#3A4A80')))
# ------------------------------------------------------------------ usta ve yarışma
def usta():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(r(0, Y, W, 4, '#000', 0, .12) for Y in range(70, 640, 96)) + r(170, 90, 420, 260, '#5A3A22', 8) + ''.join(l(f'M{X} 128 v{n}', '#C9CED6', 9) + r(X - 11, 128 + n - 6, 22, 92, f, 9) + c(X, 124, 6, '#2B2F38') for X, n, f in ((220, 60, '#C8372D'), (280, 40, '#2F5F7C'), (340, 70, '#E0A43A'), (400, 48, '#4F8A52'), (460, 62, '#C8372D'), (530, 40, '#2F5F7C')))
    s += r(1070, 80, 360, 250, '#5A3A22', 6) + r(1088, 98, 324, 214, '#F6EFE0') + t(1250, 150, 26, 'USTALIK BELGESİ', '#5A3A22', 3) + ''.join(r(1130, 176 + i * 22, 240 - (i % 2) * 50, 7, '#C9B79C', 3) for i in range(4)) + c(1360, 276, 22, '#C8372D') + p('M1350 290 l-6 30 l16 -8 l14 8 l-4 -30 Z', '#A82B24')
    s += l('M800 -10 V120', '#2B2F38', 6) + p('M700 176 Q720 112 800 108 Q880 112 900 176 Z', '#2F6E58') + el(800, 178, 100, 12, '#FFE7A6') + p('M704 180 L520 640 H1080 L896 180 Z', '#FFE7A6', .16)
    s += masa(622, '#B98A4E', '#6B4226')
    cr = lambda x, y, q, f, n=16: p('M' + ' L'.join(f'{x+qq*math.cos(a):.1f} {y+qq*math.sin(a):.1f}' for i in range(n * 4) for a, qq in ((i * math.pi / (2 * n), q if i % 4 < 2 else q * .84),)) + ' Z', f) + c(x, y, q * .62, '#000', .12) + c(x, y, q * .16, '#7A2B3A') + halka_(x, y, q * .16, '#F4DFA8', 3)
    s += el(800, 716, 210, 22, '#000', .25) + c(800, 566, 142, '#D9B24A') + c(800, 566, 124, '#EFE3C4') + ''.join(l(f'M{800-118+i*22} {566-90} l70 180', '#D9CBA6', 3, .6) for i in range(8)) + cr(752, 530, 54, '#D9B24A', 18) + cr(848, 520, 42, '#C9CED6', 14) + cr(836, 606, 58, '#D9B24A', 20) + cr(756, 624, 34, '#C9CED6', 12) + l('M836 606 l-46 10', '#5A7FA8', 6) + r(934, 552, 40, 28, '#C9A23B', 5) + p('M694 690 H906 L930 716 H670 Z', '#4A2E1C')
    s += grp(el(0, 4, 170, 16, '#000', .25) + r(-150, -170, 300, 170, '#7A4A2A', 14) + r(-150, -120, 300, 8, '#5A3420') + r(-34, -200, 68, 34, 'none', 0, 1, 'stroke="#5A3420" stroke-width="12"') + ''.join(r(X, -136, 26, 40, '#D9B24A', 4) for X in (-104, 78)) + r(-150, -170, 20, 170, '#5A3420', 8) + r(130, -170, 20, 170, '#5A3420', 8), 400, 712, 1.15)
    s += grp(el(0, 0, 130, 20, '#23252B') + p('M-78 -4 Q-84 -92 -40 -96 Q0 -80 40 -96 Q84 -92 78 -4 Q0 14 -78 -4 Z', '#30333C') + p('M-80 -26 Q0 -4 80 -26 L79 -4 Q0 14 -79 -4 Z', '#C8372D') + p('M20 -88 Q30 -92 40 -96 Q84 -92 78 -4 Q50 6 30 7 Z', '#000', .2), 400, 520, 1.0)
    s += grp(halka_(0, -110, 64, '#2B2F38', 14) + c(0, -110, 57, '#CFE3EA', .5) + p('M-30 -140 Q-10 -160 20 -152 Q-10 -140 -22 -112 Z', '#FFF', .7) + don(r(-11, 0, 22, 92, '#7A4A26', 8), 32, -52, -26), 1190, 716, 1.0) + ''.join(don(p('M0 0 L-9 -150 q9 -14 18 0 Z', f), X, 722, a) for X, a, f in ((1330, 24, '#C9CED6'), (1370, 30, '#AEB4BC'))) + bardak(1460, 708, 1.0)
    return svg(s, gr('z', (0, '#6E5240'), (1, '#8E6A4C')))
def yarisma():
    rn = random.Random(3); s = r(0, 0, W, H2, 'url(#z)') + ''.join(p(f'M{x} -10 L{x+dx-120} 660 H{x+dx+120} Z', '#FFF3C8', .10) for x, dx in ((280, 220), (560, 160), (1040, -160), (1320, -220))) + r(0, 0, W, 34, '#17181D') + ''.join(l(f'M{X} 0 L{X+30} 34 L{X+60} 0', '#4A505C', 5) for X in range(0, 1600, 60)) + ''.join(r(x - 26, 30, 52, 44, '#23252B', 8) + el(x, 74, 24, 7, '#FFE7A6') for x in (280, 560, 1040, 1320))
    s += ''.join(don(r(-7, -4, 14, 9, rn.choice(('#E8475A', '#F4C04C', '#5AA7D0', '#7DB36A', '#FFF'))), rn.random() * W, 80 + rn.random() * 600, rn.random() * 180, 1.3) for _ in range(80))
    s += r(430, 100, 740, 110, '#C8372D', 14) + cerceve(443, 113, 714, 84, '#F4C04C', 4, 10) + t(800, 172, 48, 'TAMİRCİLER KUPASI', '#FFF4DC', 6) + l('M500 100 V34 M1100 100 V34', '#2B2F38', 6)
    s += ''.join(c(X, 560 - (i % 3) * 10, 25, f) + p(f'M{X-36} {650} Q{X-36} {592-(i%3)*10} {X} {588-(i%3)*10} Q{X+36} {592-(i%3)*10} {X+36} 650 Z', f) for i, X in enumerate(range(10, 1620, 62)) for f in (('#2E3A66', '#36447A', '#283258')[i % 3],)) + r(0, 640, W, 160, '#7A4A2E') + r(0, 640, W, 14, '#B07A48') + ''.join(r(0, Y, W, 3, '#000', 0, .14) for Y in (690, 730, 770))
    s += ''.join(r(X, Y, 200, 730 - Y, f) + r(X, Y, 200, 16, '#FFF', 0, .3) + r(X + 150, Y, 50, 730 - Y, '#000', 0, .1) + t(X + 100, Y + 92, 74, n, '#FFF4DC', 0) for X, Y, f, n in ((500, 600, '#8D949E', '2'), (700, 540, '#D9A93C', '1'), (900, 624, '#B0713A', '3')))
    kupa = lambda k, f, g_: el(0, 0, 54, 9, '#000', .2) + r(-44, -20, 88, 20, '#4A2E1C', 4) + p('M-14 -20 L-9 -62 H9 L14 -20 Z', g_) + l('M-52 -148 q-44 2 -36 40 q8 28 52 34 M52 -148 q44 2 36 40 q-8 28 -52 34', g_, 10) + p('M-60 -170 H60 Q58 -72 0 -58 Q-58 -72 -60 -170 Z', f) + p('M14 -170 H60 Q58 -72 0 -58 Q20 -100 14 -170 Z', g_, .6) + el(0, -170, 60, 11, g_) + p('M-44 -156 q4 56 24 74 q-10 -34 -8 -74 Z', '#FFF', .5) + yildiz(0, -124, 21, '#FFF6DC')
    s += grp(kupa(1, '#F4C04C', '#C98A1E'), 800, 542, 1.35) + grp(kupa(1, '#D5DBE1', '#98A2AE'), 600, 602, .72) + grp(kupa(1, '#D08E55', '#9A5C2E'), 1000, 626, .72)
    kr = lambda x, y, k: grp(el(0, 112, 96, 13, '#000', .25) + r(-16, -132, 32, 34, '#98A2AE', 5) + r(-25, -148, 50, 21, '#C8372D', 6) + don(r(-10, -126, 20, 24, '#98A2AE', 4), 0, 0, 40) + c(0, 0, 104, '#C9CED6') + c(0, 0, 88, '#FFFDF6') + ''.join(l('M%.1f %.1f L%.1f %.1f' % (76 * math.sin(a), -76 * math.cos(a), 63 * math.sin(a), -63 * math.cos(a)), '#2B2F38', 6) for a in np_acilar(12)) + p('M0 0 V-70 A70 70 0 0 1 66 -22 Z', '#E8475A', .3) + l('M0 0 L56 -19', '#C8372D', 8) + c(0, 0, 9, '#2B2F38'), x, y, k)
    s += kr(1300, 640, 1.05) + grp(tornavida(), 300, 716, 1.0)
    return svg(s, gr('z', (0, '#1C2550'), (1, '#46509A')))
def tornavida():
    return el(10, 6, 190, 16, '#000', .25) + r(-150, -120, 320, 122, '#C8372D', 10) + r(-150, -120, 320, 28, '#E2524A', 8) + r(-60, -146, 140, 30, 'none', 0, 1, 'stroke="#2B2F38" stroke-width="13"') + r(-16, -104, 52, 30, '#D9B24A', 4) + ''.join(don(r(-6, -150, 12, 90, '#C9CED6', 3) + r(-14, -218, 28, 76, f, 9), X, -40, a) for X, a, f in ((-104, -14, '#F4C04C'), (138, 12, '#3F7FB0'))) + r(-150, -120, 320, 28, '#E2524A', 8) + r(-16, -104, 52, 30, '#D9B24A', 4)
def kalabalik(y, tonlar, adim=74, q=30, x0=-10): return ''.join(c(X, y - (i * 7 % 3) * 12, q, f) + p(f'M{X-q*1.6} {y+130} Q{X-q*1.6} {y+36-(i*7%3)*12} {X} {y+30-(i*7%3)*12} Q{X+q*1.6} {y+36-(i*7%3)*12} {X+q*1.6} {y+130} Z', f) for i, X in enumerate(range(x0, 1640, adim)) for f in (tonlar[i % len(tonlar)],))
def perde(x, w, f, g_, sag=False):
    n = 5; k = w / n; return ''.join(r(x + i * k, 0, k + 1, H2, f if i % 2 else g_) + r(x + i * k, 0, k * .3, H2, '#FFF', 0, .06) for i in range(n)) + r(x + (0 if sag else w - 10), 0, 10, H2, '#000', 0, .18)
def pala(x, y, a, no, f='#FFF4DC'): return don(r(-7, 0, 14, 120, '#7A4A26', 5) + c(0, -34, 52, f) + halka_(0, -34, 44, '#C8372D', 4) + t(0, -18, 44, no, '#C8372D', 0), x, y, a)
def ayakta(ad, x, y, q, *renk, ust=1.42, alt=1.42, **e): return f'<clipPath id="{ad}"><rect x="{x-q*1.4}" y="{y-q*ust}" width="{q*2.8}" height="{q*(ust+alt)}" rx="{q*.12}"/></clipPath><g clip-path="url(#{ad})">{bsaat(x, y, q, *renk, **e)}</g>'
def masasaati(x, y, k): return grp(el(0, 2, 128, 14, '#000', .22) + r(-116, -26, 232, 26, '#6B3A20', 6) + p('M-96 -26 Q-92 -84 -70 -92 A86 86 0 1 1 70 -92 Q92 -84 96 -26 Z', '#8A4B2A') + p('M20 -230 A86 86 0 0 1 70 -92 Q92 -84 96 -26 H56 Z', '#000', .14) + c(0, -142, 70, '#C9A23B') + c(0, -142, 60, '#FFF8E6') + ''.join(l('M%.1f %.1f L%.1f %.1f' % (52 * math.sin(a), -142 - 52 * math.cos(a), 43 * math.sin(a), -142 - 43 * math.cos(a)), '#2A2C33', 4) for a in np_acilar(12)) + l('M0 -142 L-20 -162', '#2A2C33', 6) + l('M0 -142 L24 -174', '#2A2C33', 4) + c(0, -142, 5, '#D8433A') + l('M-14 -50 H14', '#C9A23B', 5), x, y, k)
def mezat():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(p(f'M{X} {Y-26} L{X+18} {Y} L{X} {Y+26} L{X-18} {Y} Z', '#D9A93C', .16) for j, Y in enumerate(range(60, 420, 92)) for X in range(260 + (j % 2) * 55, 1360, 110)) + r(200, 430, 1200, 370, '#5E3620') + r(200, 430, 1200, 16, '#A8703E') + ''.join(cerceve(X, 470, 190, 130, '#8E5A32', 6, 4) for X in range(236, 1380, 226))
    s += p('M800 -20 L470 640 H1130 Z', '#FFF0C4', .20) + r(540, 66, 520, 88, '#4A1420', 10) + cerceve(552, 77, 496, 66, '#E8C566', 3, 6) + t(800, 124, 42, 'MEZAT SALONU', '#F6E3B0', 6)
    s += el(800, 640, 260, 26, '#000', .3) + p('M640 420 H960 L990 640 H610 Z', '#7A1F33') + p('M860 420 H960 L990 640 H880 Z', '#000', .16) + r(622, 398, 356, 34, '#9A2B44', 10) + r(622, 420, 356, 8, '#E8C566', 3) + r(720, 500, 160, 74, '#F6E3B0', 6) + t(800, 550, 40, 'LOT 7', '#5A1626', 2)
    s += p('M724 400 Q742 268 800 258 Q858 268 876 400 Z', '#F1E2C0') + p('M826 262 Q858 276 876 400 H836 Z', '#D9C294') + ayakta('m1', 800, 322, 70, '#5A2E1C', '#FFF8E6', '#E0B04A', ust=1.3, alt=1.1)
    s += grp(r(-120, -230, 240, 330, '#4A2A1A', 10) + r(-140, -252, 280, 34, '#8E5A32', 8) + cerceve(-92, -190, 184, 220, '#C9A23B', 5, 6) + c(0, -80, 44, '#C9A23B') + t(0, -62, 50, '₺', '#4A2A1A', 0) + el(0, -254, 70, 12, '#2E1810') + r(-54, -270, 108, 16, '#7A4A26', 6) + don(r(-10, -8, 150, 17, '#B98A4E', 8) + r(-42, -40, 62, 80, '#7A4A26', 10) + r(-42, -24, 62, 9, '#E8C566') + r(-42, 14, 62, 9, '#E8C566'), 8, -330, -24), 1210, 560, .94)
    s += grp(el(0, 0, 150, 18, '#000', .25) + koli_eski(-110, 0), 390, 640)
    s += perde(-10, 220, '#B4283C', '#96202F') + perde(1390, 220, '#B4283C', '#96202F', True) + p('M-10 0 H1610 V46 Q1500 110 1400 46 Q1300 110 1200 46 Q1100 110 1000 46 Q900 96 800 46 Q700 96 600 46 Q500 110 400 46 Q300 110 200 46 Q100 110 -10 46 Z', '#A3233A') + l('M-10 46 Q100 110 200 46 Q300 110 400 46 Q500 110 600 46 Q700 96 800 46 Q900 96 1000 46 Q1100 110 1200 46 Q1300 110 1400 46 Q1500 110 1610 46', '#E8C566', 7)
    s += pala(330, 560, -10, '12') + pala(1010, 604, 9, '34') + kalabalik(712, ('#2A1620', '#371C28', '#22121A'), 118, 44)
    return svg(s, gr('z', (0, '#5A1626'), (1, '#8A2438')))
def koli_eski(x, y): return r(x, y - 120, 220, 120, '#C9A23B', 6) + r(x + 14, y - 106, 192, 92, '#2F4A5E') + p(f'M{x+14} {y-14} V{y-50} Q{x+70} {y-90} {x+120} {y-56} T{x+206} {y-64} V{y-14} Z', '#5F7F6A') + c(x + 160, y - 84, 12, '#F4D77A')
def gramofon(x, y, k): return grp(el(0, 2, 110, 14, '#000', .22) + r(-90, -76, 180, 76, '#7A4A2A', 6) + r(-90, -76, 180, 12, '#A8703E', 5) + cerceve(-70, -52, 140, 36, '#C9A23B', 3, 4) + el(-10, -80, 74, 12, '#23252B') + l('M56 -80 Q92 -150 34 -170', '#C9A23B', 14) + p('M44 -160 Q-20 -170 -96 -270 Q-10 -330 66 -290 Q104 -230 44 -160 Z', '#E0A93A') + p('M-96 -270 Q-10 -330 66 -290 Q40 -250 -10 -246 Q-60 -246 -96 -270 Z', '#A8741E') + p('M44 -160 Q30 -210 66 -290 Q104 -230 44 -160 Z', '#F4CF6E', .7) + l('M90 -40 h34 v24', '#C9CED6', 9), x, y, k)
def radyo(x, y, k): return grp(el(0, 2, 112, 13, '#000', .22) + r(-104, -132, 208, 132, '#8A4B2A', 22) + r(-88, -116, 104, 100, '#E8D3A4', 12) + ''.join(r(-80, -108 + i * 13, 88, 5, '#B08A54', 2) for i in range(7)) + r(28, -112, 62, 34, '#F6E9C2', 5) + l('M36 -86 H82 M60 -106 V-84', '#C8372D', 3) + c(44, -44, 17, '#3A2418') + c(82, -44, 17, '#3A2418') + c(44, -44, 6, '#E8C566') + c(82, -44, 6, '#E8C566'), x, y, k)
def bitpazari():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(ev(X, 640, w_, h_, f, lit=i) for i, (X, w_, h_, f) in enumerate(((-30, 250, 470, '#C98A6A'), (222, 210, 420, '#8FB0A4'), (434, 240, 500, '#E3BE82'), (676, 230, 440, '#B87A78'), (908, 240, 490, '#D9A06A'), (1150, 220, 430, '#7F9DB0'), (1372, 260, 480, '#D0A488'))))
    s += r(0, 520, W, 280, '#A89A88') + ''.join(r(X + (j % 2) * 40, 520 + j * 26, 74, 22, '#000', 6, .06) for j in range(6) for X in range(-40, 1640, 82))
    s += flama(250, 330, ('#C8372D', '#F4C04C', '#3F7FB0', '#4F8A52'))
    s += r(520, 210, 560, 104, '#FFF4DC', 12) + cerceve(533, 222, 534, 80, '#C8372D', 4, 8) + t(800, 282, 60, 'BİT PAZARI', '#C8372D', 8)
    s += el(800, 780, 900, 40, '#000', .2) + r(-20, 610, 1640, 36, '#C99A62') + r(-20, 640, 1640, 170, '#9A2F2A') + ''.join(p(f'M{X} 646 h44 l-22 40 Z', '#F4C04C', .9) for X in range(-20, 1640, 62)) + ''.join(r(X, 700, 30, 110, '#7E241F') for X in range(30, 1640, 160))
    s += gramofon(420, 612, 1.12) + radyo(1130, 612, 1.12) + masasaati(800, 612, 1.0) + grp(el(0, 2, 60, 9, '#000', .2) + r(-40, -12, 80, 12, '#C9A23B', 4) + p('M-30 -12 Q-44 -50 0 -56 Q44 -50 30 -12 Z', '#C9A23B') + p('M-22 -56 Q-44 -110 -10 -160 H10 Q44 -110 22 -56 Z', '#FFE9B0', .75) + p('M0 -64 q-16 -20 0 -48 q16 28 0 48 Z', '#F08A2E'), 640, 612, 1.0)
    s += kitap(912, 612, 120, 26, '#2F5F7C') + kitap(920, 586, 104, 24, '#8A2B3A') + kitap(908, 562, 112, 22, '#4F8A52') + grp(r(-90, -96, 180, 96, '#C4925A', 4) + r(-90, -96, 180, 20, '#D9AC76', 3) + r(-74, -66, 148, 46, '#FFF4DC', 4) + t(0, -34, 28, 'HEPSİ 50', '#C8372D', 1) + ''.join(ayakta(f'b{X+60}', X, -118, 22, *q, alt=1.0) for X, q in ((-54, ('#5A3420', '#FFF8E6', '#DDB04A')), (0, ('#B9C1CA', '#20566E', '#D7DDE3')), (54, ('#23252B', '#E9E2D0', '#98A2AE')))), 1370, 612, 1.0)
    s += grp(el(0, 0, 70, 10, '#000', .2) + p('M-46 0 Q-70 -70 -20 -96 V-120 H20 V-96 Q70 -70 46 0 Z', '#B87333') + l('M44 -76 Q96 -96 104 -50', '#B87333', 14) + l('M-46 -60 Q-100 -70 -78 -14', '#8E5522', 10) + r(-26, -134, 52, 16, '#8E5522', 5) + c(0, -142, 9, '#8E5522'), 190, 612, 1.05)
    return svg(s, gr('z', (0, '#7FC0E4'), (1, '#F8E2B8')))
def stant(x, f, g_, yazi, saatler):
    return r(x, 190, 380, 470, '#F6EFE0', 8) + r(x, 190, 380, 74, f, 8) + r(x, 230, 380, 34, f) + r(x, 258, 380, 6, g_) + t(x + 190, 242, 38, yazi, '#FFF', 4) + r(x + 24, 292, 332, 150, '#22304E', 8) + ''.join(bsaat(x + 80 + i * 110, 367, 34, *q) for i, q in enumerate(saatler)) + r(x - 14, 520, 408, 18, '#BFE0E8', 4, .9) + r(x - 14, 470, 408, 52, '#DFF1F5', 4, .45) + ''.join(don(bsaat(0, 0, 20, *q), x + 60 + i * 130, 498) for i, q in enumerate(saatler[::-1])) + r(x - 14, 536, 408, 130, f) + r(x - 14, 536, 408, 14, g_) + r(x + 300, 550, 94, 116, '#000', 0, .1)
def fuar():
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(p(f'M{x} -10 L{x+dx-130} 660 H{x+dx+130} Z', '#CFE4FF', .11) for x, dx in ((300, 260), (640, 120), (960, -120), (1300, -260))) + r(0, 0, W, 34, '#14161E') + ''.join(l(f'M{X} 0 L{X+30} 34 L{X+60} 0', '#434A5C', 5) for X in range(0, 1600, 60)) + ''.join(r(x - 26, 30, 52, 44, '#23252B', 8) + el(x, 74, 24, 7, '#E6F1FF') for x in (300, 640, 960, 1300))
    s += r(0, 640, W, 160, '#8A2436') + r(0, 640, W, 10, '#C9A23B')
    s += r(520, 92, 560, 104, '#E8B03A', 12) + cerceve(533, 104, 534, 80, '#FFF4DC', 4, 8) + t(800, 164, 58, 'SAAT FUARI', '#3A2410', 8) + l('M600 92 V34 M1000 92 V34', '#2B2F38', 6)
    a, b, d = ('#7A3E22', '#FFF8E6', '#DDB04A'), ('#B9C1CA', '#20566E', '#D7DDE3'), ('#23252B', '#FFF8E6', '#DDB04A')
    s += stant(90, '#C8372D', '#F4C04C', 'İSVİÇRE', (a, b, d)) + stant(1130, '#2F6E58', '#F4C04C', 'ANTİKA', (d, a, b))
    s += el(800, 700, 240, 34, '#000', .3) + r(600, 636, 400, 62, '#F4EAD4') + el(800, 636, 200, 30, '#FFFDF6') + el(800, 698, 200, 30, '#D9C9A4') + r(600, 640, 400, 58, '#EADDBE') + el(800, 636, 200, 30, '#FFFDF6') + r(600, 660, 400, 10, '#C9A23B') + p('M700 632 Q720 500 800 480 Q880 500 900 632 Z', '#D9C294') + ayakta('f1', 800, 452, 122, '#2B3040', '#123F58', '#E0B04A', krono=True)
    s += kalabalik(742, ('#1B2348', '#222C5A', '#161D3C'), 168, 40, 60)
    return svg(s, gr('z', (0, '#16204A'), (1, '#40549E')))
def yayin(marka=False):
    s = r(0, 0, W, H2, 'url(#z)') + ''.join(p(f'M800 330 L{800+2000*math.cos(a):.0f} {330+2000*math.sin(a):.0f} L{800+2000*math.cos(a+.2):.0f} {330+2000*math.sin(a+.2):.0f} Z', '#FFF', .05) for a in np_acilar(16))
    s += r(0, 0, W, 34, '#14161E') + ''.join(l(f'M{X} 0 L{X+30} 34 L{X+60} 0', '#434A5C', 5) for X in range(0, 1600, 60)) + ''.join(r(x - 26, 30, 52, 44, '#23252B', 8) + el(x, 74, 24, 7, '#FFE7A6') for x in (250, 1350))
    s += r(390, 66, 820, 136, '#E8872E', 34) + r(406, 82, 788, 104, '#B5271F', 24) + ''.join(c(406 + i * 39.4, y, 7, '#FFF6CE' if (i + j) % 3 else '#C98A3A') for i in range(21) for j, y in enumerate((74, 194))) + t(800, 158, 72, 'HANGİ MARKA?' if marka else 'KAÇ PARA EDER?', '#FFF1C4', 6)
    s += r(0, 600, W, 200, '#14254A') + r(0, 600, W, 8, '#5AC8E8') + ''.join(p(f'M{800+k*90} 604 L{800+k*230} 800 L{804+k*230} 800 L{803+k*90} 604 Z', '#5AC8E8', .25) for k in range(-8, 9))
    s += el(800, 604, 230, 26, '#000', .25) + r(620, 548, 360, 52, '#B9862A', 24) + r(620, 532, 360, 44, '#F4C04C', 22) + r(644, 540, 312, 12, '#FFE9A8', 6) + p('M748 536 H852 L826 470 H774 Z', '#15223F') + (ayakta('ye', 800, 392, 92, '#0B1428', '#0B1428', '#0B1428') + c(800, 392, 96, '#0B1428') + t(800, 428, 104, '?', '#5AC8E8', 0) if marka else ayakta('ye', 800, 392, 92, '#5A2E1C', '#FFF8E6', '#E0B04A'))
    for x, f, g_, ad, fiyat in ((250, '#3E86C4', '#2E6696', '1', '12.500'), (1350, '#8A4CB0', '#693886', '2', '19.000')):
        s += c(x, 420, 58, '#101C3C') + p(f'M{x-104} 560 Q{x-104} 482 {x} 478 Q{x+104} 482 {x+104} 560 Z', '#101C3C') + r(x - 150, 540, 300, 190, g_, 24) + r(x - 150, 540, 300, 176, f, 24) + r(x - 160, 528, 320, 28, '#F2EFE8', 14) + r(x - 126, 590, 252, 96, '#101A33', 14) + t(x, 656 if marka else 654, 58 if marka else 50, 'YAZDI' if marka else fiyat + ' TL', '#F4C04C', 1)
    s += grp(r(-150, -46, 300, 92, '#101A33', 16) + cerceve(-150, -46, 300, 92, '#C9A23B', 7, 16) + t(0, 24, 66, '? ? ?', '#F4C04C', 4), 800, 700)
    s += ''.join(don(r(-7, -4, 14, 9, q), x, y, a) for q, x, y, a in (('#E8475A', 330, 250, 30), ('#F4C04C', 520, 300, 80), ('#5AA7D0', 1090, 280, 10), ('#7DB36A', 1240, 240, 60), ('#FFF', 620, 260, 120), ('#F4C04C', 980, 330, 150)))
    return svg(s, gr('z', (0, '#15315C'), (1, '#2F78AC')))
def marka(): return yayin(True)
OZEL = dict(yayin=yayin, marka=marka, sevgililer=sevgililer, kadinlar=kadinlar, bayram=bayram, anneler=anneler, babalar=babalar, mezuniyet=mezuniyet, kurban=kurban, okul=okul, ogretmenler=ogretmenler, efsane=efsane, yilbasi=yilbasi, usta=usta, yarisma=yarisma, fuar=fuar, bitpazari=bitpazari, mezat=mezat)
