from kit import *

class Car_(Kit):
    """Folks Pasat 1.6 TDI: 4,77 m sedan, gümüş gri, krom çıtalar, beş kollu jant."""
    L, H = 477, 147
    wz = 33.5; wheels = [(101, 33.5), (380, 33.5)]; xmid = 235
    bf, pf, br, pr = 26, 2.7, 15, 2.8
    k_low, k_gh, k_belt = 6.0, 5.5, 2.0
    paint = dict(color='#8F979F', metal=.85, rough=.3, flake=.35)
    glass_tint, glass_reflect = '#66737A', 1.5
    def __init__(s):
        s.S = Side(0, 1, 0); d = s.S.d; s.F = View(0, [(-146, 146), (0, 0)], 1); s.R = s.F; F = s.F
        low = d('M8 -34 L3 -48 Q0 -62 2 -76 L4 -94 Q6 -101 14 -104 L64 -106 L104 -103 L240 -101 L360 -103 L400 -101 L444 -96 Q466 -92 473 -84 Q478 -76 477 -64 L476 -44 Q475 -28 464 -22 L420 -19 L130 -18 L34 -23 Z')
        gh = d('M66 -104 Q86 -107 100 -112 C132 -132 166 -146 210 -147 L272 -147 Q300 -146 318 -138 C338 -126 360 -108 384 -101 L384 -86 L66 -86 Z')
        zk = [14, 24, 36, 50, 64, 78, 90, 100, 112]
        s.setup(low, gh, {0: [78, 84, 87.5, 89, 89.5, 88.5, 85, 79, 72], 101: [80, 87, 90, 91.5, 91.8, 90.5, 87, 81, 73], 240: [79, 87.5, 88.5, 89.5, 91.2, 91, 88, 83, 75],
                          380: [80, 87, 90, 91.5, 91.8, 90, 86, 80, 72], 477: [80, 85, 87, 88, 87.5, 85, 80, 73, 66]}, zk,
                {90: [80, 73, 65, 55, 48], 150: [83, 77, 67.5, 57.5, 51], 240: [84.5, 79, 70, 60, 53.5], 330: [83, 78, 68, 58, 51], 400: [81, 75, 65, 55, 48]}, [86, 100, 116, 138, 148])
        s.crease([(8, 95.5), (120, 93.5), (300, 91.5), (465, 88)], 1.2, 2.5, 9, 14)
        s.crease([(150, 45), (250, 45), (345, 47)], .8, 4, 10, 30)
        s.hl = F.d('M-33 -73 L-36 -82.5 Q-60 -86 -82 -86.5 Q-94 -87 -96 -80 L-92 -75 Q-60 -72 -33 -73 Z')
        s.grl = F.d('M-37 -84.5 L37 -84.5 L36 -69 L-36 -69 Z'); s.low_ = F.d('M-46 -45 L46 -45 L42 -26 L-42 -26 Z'); s.duct = F.d('M-49 -46 L-79 -46 Q-85 -46 -84 -41 L-81 -30 L-51 -27.5 Z')
        s.engrave('front', s.hl, 4.5, .35, 444); s.engrave('front', s.grl, 3, .5, 440, sym=False); s.engrave('front', s.low_, 5, .8, 420, sym=False); s.engrave('front', s.duct, 3.5, .8, 410)
        s.tl = [F.d('M-98 -91 Q-92 -99.5 -78 -100 L-57 -100 L-57 -86.5 L-96 -84.5 Z'), F.d('M-55 -100 L-33 -99 Q-30.5 -96 -32.5 -92 L-55 -86.5 Z')]
        for q in s.tl: s.engrave('rear', q, .9, .35, 36)
        s.engrave('rear', F.d('M-29 -68.5 L29 -68.5 L31 -54 L-31 -54 Z'), 1.6, 1.4, 60, sym=False)
        s.draw()
    def draw(s):
        d, F = s.S.d, s.F; CH = dict(color='#E4E6E8', metal=1, rough=.12)
        m = s.sidemap()
        m.add(d('M108 -105 C128 -121 150 -135 172 -141 Q190 -144.5 212 -144.5 L270 -144.5 Q298 -143.5 314 -136 L358 -104 Z'), BLK, rough=.12)
        for g in ('M116 -107 C127 -117 140 -126 153 -131 L155 -107 Z', 'M161 -133 C176 -139 192 -141 212 -141 L240 -141 L240 -107 L161 -107 Z', 'M249 -141 L270 -141 Q296 -140 310 -134 L348 -108 L249 -107 Z'): m.add(d(g), glass=1)
        m.add(d('M108 -104 L357 -104.5'), **CH, stroke=1.3); m.add(d('M107 -104.5 C140 -132 172 -145 212 -145.5 L270 -145.5 Q300 -144.5 315 -137 L358 -105'), **CH, stroke=1.1)
        for g in ('M244.5 -104 L246 -24', 'M356 -104 Q352 -60 344 -24', 'M156 -104 L151 -78 Q146 -54 151 -24'): m.add(d(g), **gap(.85))
        m.add(d('M374 -101 Q420 -97.5 452 -90'), **gap(.6)); m.add(d('M70 -76 L88 -76 L88 -60 L70 -60 Z'), **gap(.4))
        m.add(d('M140 -28 L345 -30 L345 -18 L140 -18 Z'), '#0B0B0C', rough=.5); m.add(d('M146 -30 L344 -32'), **CH, stroke=1.5)
        f = s.frontmap((444, 235, 96))
        g = 'M-70 102 Q0 107 70 102 L54 139 Q0 143 -54 139 Z'
        f.add(g, BLK, rough=.12, stroke=2.4); f.add(g, glass=1)
        f.add(s.hl, '#0A0C0F', 0, .12, both=True)
        f.add(F.d('M-90 -84 Q-60 -85.5 -37 -82'), '#8FA0B0', 1, .2, stroke=.5, both=True)
        f.add(F.d('M-92 -76.4 Q-60 -73.6 -36 -74.4'), '#F4F8FF', 0, .3, 7, stroke=1.2, both=True)
        f.add(s.grl, '#070809', rough=.5)
        f.add(s.low_, '#08090A', rough=.55); f.add(s.duct, '#08090A', rough=.5, both=True)
        for z in (31, 36, 41): f.add(f'M-44 {z} L44 {z}', '#1D2024', rough=.5, stroke=.8)
        f.add('M-79 34.5 L-54 32.5', **CH, stroke=1.3, both=True); f.add('M-74 22.5 L74 22.5', **CH, stroke=1.5)
        f.add('M-78 19 L78 19 L76 12 L-76 12 Z', '#0A0A0B', rough=.5)
        f.add('M-80 88.5 Q-50 88 -38 86 Q0 87.5 38 86 Q50 88 80 88.5', **gap(.8))
        r = s.rearmap((36, 200, 105))
        g = 'M-66 107 Q0 104 66 107 L50 138.5 Q0 142 -50 138.5 Z'
        r.add(g, BLK, rough=.12, stroke=2.4); r.add(g, glass=1); r.add('M-14 137.4 L14 137.4 L14 136 L-14 136 Z', '#C4121A', emit=1.2, rough=.3)
        for q in s.tl: r.add(q, '#2A0508', rough=.12, both=True)
        r.add('M-92 95.5 L-66 95.5 L-61 92 L-66 88.5 L-92 88.5', '#FF2016', emit=6, stroke=1.4, both=True); r.add('M-53 96.5 L-40 96.5 L-36 93.5 L-40 90.5 L-53 90', '#FF2016', emit=6, stroke=1.4, both=True)
        r.add('M-56 104 L-56 74 Q-56 69 -50 69 L50 69 Q56 69 56 74 L56 104', **gap(.85)); r.add('M-86 50 L-72 50 L-72 47.6 L-86 47.6 Z', '#9A1014', rough=.2, emit=.2, both=True)
        r.add('M-66 32 L66 32 L62 19 L-66 19 Z', '#08090B', rough=.4); r.add('M-85 32 L85 32', **CH, stroke=1.5)
        r.add('M-83 30.5 L-58 30.5 L-60 23 L-80 23 Z', **CH, both=True); r.add('M-79.5 29 L-61.5 29 L-63 24.6 L-77.5 24.6 Z', '#050506', rough=.6, both=True)
        r.text(0, 76.5, 5, 'PASAT', spacing=3.4); r.text(40, 76.5, 3.6, 'TDI', italic=True)
        t = s.topmap()
        for q in (1, -1): t.add(f'M388 {74 * q} Q440 {71 * q} 470 {44 * q}', **gap(.7)); t.add(f'M385 {30 * q} Q430 {27 * q} 468 {22 * q}', color='#000', stroke=1.2, height=.38, h_only=True)
    def dress(s, root):
        blk, body, ch = mat(BLK, 0, .15, coat=1), mat('#8F979F', .85, .28, coat=1), mat('#E8EAEC', 1, .1)
        wheels(s, root, dict(rr=23.2, w=22, kind='twin5', face='#D0D3D7', side='#6D7176', caliper='#3A3B3E', cap='#101114', dish=3))
        mirrors(s, root, 336, s.ysurf(336, 103) - 4, 110.5, body, blk, size=(9, 10, 6.8))
        handles(s, root, (170, 262), 87.5, body, 20); 
        for x in (170, 262):
            for q in (1, -1): prim('kol krom', 'box', (x, q * (s.ysurf(x, 87.5) + 2.7), 88.2), (18.5, .3, .5), ch, root)
        for z in (71.6, 75, 78.4, 81.8):
            for a, b in ((-37, -8.2), (8.2, 37)): slat(root, 'ızgara', [(s.xsurf(abs(y), z) - .6, y, z) for y in np.linspace(a, b, 10)], 1.15, ch, 1.8)
        s.lens(root, 'front', s.hl, lim=444); s.lens(root, 'rear', s.tl, '#D8404A', lim=36)
        for y in (58, 71): 
            x = s.xsurf(y, 79.5)
            for q in (1, -1): prim('mercek', 'sphere', (x - 3.5, q * y, 79.6), (5, 6.8, 6.8), mat('#DCE8F6', .2, .06, emit=1.6), root); tube('halka', [(x - 2, q * y + 3.7 * math.cos(a), 79.6 + 3.7 * math.sin(a)) for a in np.linspace(0, 6.28, 25)[:-1]], .35, ch, root, True)
        plate(root, s.xsurf(0, 54) + .5, 54.5, '34 SRS 34'); plate(root, s.xsurf(0, 61, False) + 1.2, 61.3, '34 SRS 34', front=False)
        logo = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200"><circle cx="100" cy="100" r="100" fill="#0E1116"/><circle cx="100" cy="100" r="90" fill="none" stroke="#E6E8EA" stroke-width="13"/><text x="100" y="134" font-family="Liberation Sans" font-weight="bold" font-size="96" fill="#fff" text-anchor="middle">FV</text></svg>'
        badge(root, s.xsurf(0, 76.8) + .4, 76.8, 7.6, draw=logo); badge(root, s.xsurf(0, 90.5, False), 90.5, 5.6, front=False, draw=logo)
        cabin(s, root, 250, 160, 56, 76, mat('#2A2C30', 0, .6), mat('#17181A', 0, .6))
