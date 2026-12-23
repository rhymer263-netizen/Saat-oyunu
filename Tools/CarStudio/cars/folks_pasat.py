from kit import *

class Car_(Kit):
    """Folks Pasat 1.6 TDI: 4,77 m sedan, gümüş gri; alçak yatay burun, farlarla birleşen krom ızgara, boydan boya omuz çizgisi."""
    L, H = 477, 146
    wz = 33.5; wheels = [(108, 33.5), (387, 33.5)]; xmid = 235
    bf, pf, br, pr = 30, 2.5, 18, 2.6
    k_low, k_gh, k_belt = 4.2, 5.0, 1.6
    crown = 3.0; gcrown = 3.5
    smooth_low, smooth_gh = 1.8, 3.0
    flare, flare_w = 1.3, 6.0
    oran = (.96, 1, 1.03)
    paint = dict(color='#A9B0B7', metal=.85, rough=.3, flake=.35)
    glass_tint, glass_reflect = '#66737A', 1.5
    def __init__(s):
        s.S = Side(0, 1, 0); d = s.S.d; s.F = View(0, [(-146, 146), (0, 0)], 1); s.R = s.F; F = s.F
        low = d('M10 -27 L4 -38 Q1 -46 1 -55 Q2 -64 6 -70 L9 -84 Q9 -96 8 -103 Q9 -108 17 -108 L44 -107 L104 -105.5 L240 -103 L368 -101.5 L400 -97.5 Q430 -93 450 -86.5 Q463 -81.5 468 -76 L472 -64 Q477 -56 477 -47 L475 -33 Q472 -24 460 -21 L420 -19.5 L130 -19.5 L40 -22 Q18 -23 10 -27 Z')
        gh = d('M50 -104 L58 -107 Q84 -114 104 -124.5 Q130 -138 166 -143.5 Q200 -146.5 236 -146.5 Q268 -146 292 -140 Q316 -132 338 -119.5 L374 -99.5 L374 -86 L50 -86 Z')
        zk = [14, 24, 36, 50, 62, 74, 84, 92, 100, 110]
        s.setup(low, gh, {0: [76, 84, 87.0, 87.6, 87.9, 88.2, 88.4, 86.5, 82, 75], 108: [82, 88.5, 91.0, 91.3, 91.6, 91.9, 92.1, 89.2, 85, 77], 240: [80, 87.5, 89.6, 90, 90.4, 90.8, 91.2, 89.4, 86, 80],
                          387: [82, 88.5, 91.0, 91.3, 91.6, 91.9, 91.2, 87.4, 80, 72], 477: [80, 86, 88, 88, 87.4, 86.4, 82, 76, 68, 60]}, zk,
                {80: [79, 71, 62, 52, 46], 150: [83.5, 76.5, 67, 57, 50.5], 240: [85, 78.5, 69.5, 59.5, 53], 330: [83, 77, 67.5, 57.5, 51], 390: [80, 73, 63, 53, 47]}, [86, 102, 118, 136, 147])
        s.crease([(6, 96.5), (110, 93.5), (240, 91), (387, 88.5), (462, 80)], 2.6, 1.6, 9, 8)
        s.crease([(146, 41), (240, 34.5), (346, 38)], 1.3, 7, 4.5, 26)
        s.hl = F.d('M-36 -77 L-60 -79.5 L-86 -82.5 Q-92 -82.5 -91 -77 Q-88 -70 -78 -66.8 L-58 -64.6 L-36 -63.6 Z')
        s.grl = F.d('M-36 -77.4 Q0 -79.4 36 -77.4 L36 -62 Q0 -61 -36 -62 Z'); s.low_ = F.d('M-52 -43 L52 -43 L45 -25 L-45 -25 Z'); s.duct = F.d('M-57 -43 L-82 -46 Q-86 -46 -85 -41 L-80 -29 L-52 -25 Z')
        s.engrave('front', s.hl, 1.6, .35, 430); s.engrave('front', s.grl, 2.2, .4, 440, sym=False); s.engrave('front', s.low_, 4.5, .7, 420, sym=False); s.engrave('front', s.duct, 3.2, .7, 410)
        s.tl = [F.d('M-92 -98 Q-84 -101 -72 -101 L-56 -100.5 L-56 -85 L-80 -83.5 Q-92 -84 -92 -98 Z'), F.d('M-54 -100.5 L-33 -99.5 Q-28 -96 -34 -91 L-54 -85.2 Z')]
        for q in s.tl: s.engrave('rear', q, .7, .35, 23)
        s.engrave('rear', F.d('M-29 -76.5 L29 -76.5 L32 -61 L-32 -61 Z'), 1.6, 1.2, 60, sym=False)
        s.draw()
    def draw(s):
        d, F = s.S.d, s.F
        m = s.sidemap()
        m.add(d('M92 -106.5 Q120 -126 152 -136 Q186 -143 226 -143 Q264 -143 288 -137 Q312 -129.5 332 -118 L356 -103.2 Z'), BLK, rough=.12)
        for g in ('M103 -108.6 Q118 -119.5 139 -128.5 L144 -107.6 Z', 'M147 -131.3 Q184 -139.8 226 -139.8 L229 -105.8 L151 -107.4 Z', 'M239 -139.8 Q266 -139 285 -133.8 Q306 -126.8 326 -115.4 L345 -104 L240 -105.6 Z'): m.add(d(g), glass=1)
        m.add(d('M90 -106.4 L240 -103.9 L357 -102.6'), **CHR, stroke=2.4); m.add(d('M90 -106.8 Q119 -127.4 152 -137.6 Q186 -144.4 226 -144.4 Q265 -144.4 289 -138.4 Q313 -131 333 -119.2 L357 -102.8'), **CHR, stroke=2.0)
        for g in ('M235 -103.5 L238 -60 L236 -23', 'M349 -102 Q346 -62 338 -23', 'M147 -106 Q151 -84 150 -66 Q152 -42 164 -23'): m.add(d(g), **gap(.85))
        m.add(d('M368 -100.5 Q418 -95 452 -84'), **gap(.6)); m.add(d('M62 -84 L80 -84.5 L79 -69 L63 -68.5 Z'), **gap(.4))
        m.add(d('M150 -27 L344 -28.5'), **CHR, stroke=1.8); m.add(d('M146 -21.5 L345 -21.5 L345 -17 L146 -17 Z'), '#0B0B0C', rough=.5)
        m.add(d('M374 -80 L392 -81.4'), **CHR, stroke=1.6)
        m.add(d('M-4 -102 L25 -101 L20 -92 L23 -84 L-4 -84 Z'), '#B3141D', rough=.12); m.add(d('M0 -96.6 L19 -97.4'), **REDL, stroke=2)
        f = s.frontmap((430, 235, 98))
        g = 'M-73 102.5 Q0 108 73 102.5 L55.5 139 Q0 143.5 -55.5 139 Z'
        f.add(g, BLK, rough=.12, stroke=2.2); f.add(g, glass=1)
        f.add(s.hl, '#0A0C0F', 0, .12, both=True)
        f.add(F.d('M-88 -76.5 L-80 -70.4 L-58 -67.2 L-38 -66'), **LED, stroke=1.9, both=True)
        f.add(F.d('M-86 -80.3 L-60 -77.4 L-38 -75.4'), '#8FA0B0', 1, .2, stroke=.6, both=True)
        for y in (50, 67): f.add(circ(y, 72.8 + (y - 50) * .07, 3.6), '#DCE8F6', .2, .1, 3, both=True); f.add(circ(y, 72.8 + (y - 50) * .07, 3.7), '#7D8894', 1, .2, stroke=.7, both=True)
        f.add(s.grl, '#070809', rough=.5)
        for z in (64.6, 68.6, 72.6, 76.4): f.add(f'M-36 {z} L36 {z}', **CHR, stroke=1.35)
        f.add('M-90 72 Q-84 64.6 -60 62.4 L-36 61.2 L36 61.2 L60 62.4 Q84 64.6 90 72', **CHR, stroke=1.5)
        f.add(s.low_, '#08090A', rough=.55); f.add(s.duct, '#08090A', rough=.5, both=True)
        for z in (29.5, 33.5, 37.5): f.add(f'M-47 {z} L47 {z}', '#24272C', rough=.5, stroke=.8)
        f.add('M-82 43 L-78 31 L-54 27.6 L54 27.6 L78 31 L82 43', **CHR, stroke=1.7)
        f.add('M-76 37.6 L-62 36.4', **LED, stroke=2.2, both=True)
        f.add('M-80 20.5 L80 20.5 L76 15 L-76 15 Z', '#0A0A0B', rough=.5)
        f.add('M-88 84.6 Q-62 82 -37 79.6 Q0 81.4 37 79.6 Q62 82 88 84.6', **gap(.8))
        r = s.rearmap((40, 200, 108))
        g = 'M-68 109 Q0 106.5 68 109 L52 137 Q0 141.5 -52 137 Z'
        r.add(g, BLK, rough=.12, stroke=2.2); r.add(g, glass=1); r.add('M-14 136 L14 136 L14 134.4 L-14 134.4 Z', '#C4121A', emit=1.2, rough=.3)
        for q in s.tl: r.add(q, '#6E0A12', rough=.12, both=True)
        r.add('M-87 96.6 L-60 97.4', **REDL, stroke=2.0, both=True); r.add('M-86 88.4 L-66 88 L-60 91.6 L-66 94', **REDL, stroke=1.6, both=True); r.add('M-51 97.2 L-36 96.6', **REDL, stroke=2.0, both=True); r.add('M-51 89.4 L-42 92', **REDL, stroke=1.6, both=True)
        r.add('M-55 105 L-55 62 Q-55 57.5 -49 57.5 L49 57.5 Q55 57.5 55 62 L55 105', **gap(.85)); r.add('M-86 47 L-70 46 L-70 43.4 L-86 44.4 Z', '#B0141C', rough=.2, emit=.2, both=True)
        r.add('M-70 33 L70 33 L64 19 L-64 19 Z', '#08090B', rough=.4); r.add('M-84 33.6 L84 33.6', **CHR, stroke=1.6)
        r.add('M-82 31.8 L-56 31.8 L-58 23.4 L-79 23.4 Z', **CHR, both=True); r.add('M-79 30 L-59 30 L-60.4 25.2 L-77 25.2 Z', '#050506', rough=.6, both=True)
        r.text(0, 81.5, 5, 'PASAT', color='#23262B', metal=0, spacing=3.4); r.text(42, 79.5, 3.6, 'TDI', color='#23262B', metal=0, italic=True)
        t = s.topmap()
        for q in (1, -1): t.add(f'M374 {76 * q} Q424 {74 * q} 458 {62 * q}', **gap(.6))
    def dress(s, root):
        blk, body, ch = mat(BLK, 0, .15, coat=1), mat('#A9B0B7', .85, .28, coat=1), mat('#E8EAEC', 1, .1)
        wheels(s, root, dict(rr=24.2, w=22, kind='twin5', face='#DDE0E4', side='#4A4E56', caliper='#3A3B3E', cap='#101114', dish=3))
        mirrors(s, root, 332, s.ysurf(332, 102) - 4, 109.5, body, blk, size=(9, 10, 6.6))
        handles(s, root, (168, 254), 85.5, body, 20)
        for x in (168, 254):
            for q in (1, -1): prim('kol krom', 'box', (x, q * (s.ysurf(x, 85.5) + 2.7), 86.2), (18.5, .3, .5), ch, root)
        plate(root, s.xsurf(0, 51.5) + .5, 51.5, '34 SRS 34'); plate(root, s.xsurf(0, 68.6, False) + 1.2, 68.8, '34 SRS 34', front=False)
        logo = letter_logo('FV', 92, 133, fill='#0E1116')
        badge(root, s.xsurf(0, 70.4) + .6, 70.4, 8.4, draw=logo); badge(root, s.xsurf(0, 93, False), 93, 5.8, front=False, draw=logo)
        cabin(s, root, 250, 160, 56, 76, mat('#2A2C30', 0, .6), mat('#17181A', 0, .6))
