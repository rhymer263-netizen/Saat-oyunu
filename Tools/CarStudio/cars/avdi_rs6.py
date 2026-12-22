from kit import *

class Car_(Kit):
    """Avdi RS6 Avant: alçak, geniş çamurluklu spor steyşın, siyah, siyah paket, 22 inç jant, kırmızı kaliper."""
    L, H = 486, 141
    wz = 38.5; wheels = [(108, 38.5), (400.6, 38.5)]; xmid = 240
    bf, pf, br, pr = 26, 2.6, 18, 2.7
    k_low, k_gh, k_belt = 5.5, 6.0, 1.8
    flare, flare_w, well = 3.2, 9, 3.0
    paint = dict(color='#050608', metal=.1, rough=.3, flake=.1)
    glass_tint, glass_reflect = '#2E3438', 1.5
    def __init__(s):
        s.S = Rect(108, 292.6); d = s.S.d
        s.F = View(385, [(316, 139), (394, 97), (446, 86), (474, 70), (500, 60), (562, 27), (580, 15)], [(316, .72), (394, .65), (446, .60), (580, .595)])
        s.R = View(390, [(316, 139), (396, 103), (420, 98), (446, 83), (516, 50), (566, 25), (590, 8)], [(316, .70), (396, .66), (420, .62), (590, .615)])
        F, R = s.F, s.R
        low = d('M-88 20 L-102 26 L-106 40 L-108 60 L-106 72 Q-104 82 -98 90 L-93 98 L22 99 L122 97 L236 92.5 L255 92 Q305 91 342 87.5 Q366 84 374 77 Q378.5 72 378 60 L378 38 Q375 22 369 16 Q362 12.5 350 12 L250 15 L40 15 L-60 16 Z')
        gh = d('M-98 90 L-92 100 Q-80 116 -60 126 Q-45 134 -30 136 L50 139.5 L120 139 Q140 138 150 134 L240 92 L266 84 L266 72 L-98 72 Z')
        zk = [14, 24, 36, 48, 60, 72, 82, 90, 98]
        s.setup(low, gh, {0: [82, 89, 92.5, 94, 94.5, 94, 91.5, 87, 80], 108: [84, 92, 94, 95, 96, 96.5, 95, 91, 83], 250: [84, 92, 90, 89.5, 91.5, 94, 93.5, 90, 82], 400: [84, 92, 94, 95, 96, 95.5, 91, 85, 77], 486: [84, 90, 92, 93, 93, 91, 85, 77, 68]}, zk,
                {30: [86, 80, 71, 62, 55], 120: [88, 83, 74, 64, 57], 250: [88, 83, 74, 64, 57], 340: [87, 80, 69, 59, 52], 430: [84, 76, 66, 56, 48]}, [84, 98, 114, 131, 141])
        s.crease([(6, 92), (120, 91), (250, 89), (400, 86), (470, 82)], 1.4, 3, 9, 15); s.crease([(150, 34), (250, 30), (350, 29)], 2.2, 10, 4, 30)
        s.hl = F.d('M222 444 L298 457 L303 468 L288 476 L240 472 Q222 462 222 444 Z'); s.grl = F.d('M306 462 L464 462 L478 496 L470 530 L452 562 L318 562 L300 530 L292 496 Z')
        s.duct = F.d('M218 486 L280 500 L294 540 L262 566 L230 560 Q218 520 218 486 Z')
        s.engrave('front', s.hl, 4, .35, 442); s.engrave('front', s.grl, 4, .6, 450, sym=False); s.engrave('front', s.duct, 4.5, .8, 442)
        s.tl = R.d('M228 420 L318 422 L326 446 L234 446 Z'); s.engrave('rear', s.tl, .6, .35, 40)
        s.engrave('rear', R.d('M322 424 L458 424 L448 462 L332 462 Z'), 1.6, 1.2, 60, sym=False)
        s.draw()
    def extra(s, x, y, z, f, fine): return smin(f, capsule(x, np.abs(y), z, (52, 0, 134), (57, 50, 131), 1.8), 6)
    def draw(s):
        d, F, R = s.S.d, s.F, s.R; m = s.sidemap()
        m.add(d('M-92 101 Q-74 119 -51 130 Q-38 134.5 -29 135 L48 137 L118 137.5 L148 136 L232 95 L122 97.5 L24 98.5 Z'), BLK, rough=.12)
        for g in ('M-84 103 Q-69 118 -49 127 Q-38 131 -30 131.5 L45 133 L21 101.5 Z', 'M30 101.5 L54 133 L116.5 134 L117.5 100.5 Z', 'M126.5 100.5 L125.5 134 L146 133.5 Q150 132 152 130 L216 99.5 Z'): m.add(d(g), glass=1)
        for g in ('M22 99 Q28 74 14 52', 'M122 98 L122 24', 'M238 92 Q242 60 238 24', 'M240 92 Q310 91 366 82', 'M22 99 Q38 70 52 28'): m.add(d(g), color='#1E2024', rough=.5, stroke=.7, height=.05)
        m.add(d('M44 8 L250 8 L250 27 L44 27 Z'), '#08080A', rough=.3); m.add(d('M-120 40 L-92 30 L-70 25 L-70 32 L-90 37 L-120 47 Z'), '#0A0A0B', rough=.35)
        f = s.frontmap((444, 240, 92)); g = 'M-77 96 Q0 101 77 96 L60 132 Q0 136 -60 132 Z'
        f.add(g, BLK, rough=.12, stroke=2.4); f.add(g, glass=1)
        f.add(s.hl, '#0A0C11', 0, .12, both=True); f.add(F.d('M226 451 L292 462'), **LED, stroke=1.4, both=True)
        for x in range(236, 296, 9): f.add(F.d(f'M{x} {456 + (x - 236) * .15:.1f} L{x + 2} {466 + (x - 236) * .1:.1f}'), **{**LED, 'emit': 5}, stroke=.9, both=True)
        f.add(s.grl, '#050506', rough=.4)
        hx = [(3.1 * math.cos(math.pi / 3 * k), 3.1 * math.sin(math.pi / 3 * k)) for k in range(6)]
        for i in range(-13, 14):
            for j in range(12):
                y, z = i * 4.9, 26 + j * 5.6 + (2.8 if i % 2 else 0)
                if abs(y) < 52 and z < 77: f.add('M' + ' L'.join('%.2f %.2f' % (y + a, z + b) for a, b in hx) + ' Z', '#3A3D42', .6, .3, stroke=.55)
        f.add(s.grl, '#1A1B1E', .5, .25, stroke=1.4); f.add(s.duct, '#060607', rough=.45, both=True)
        f.add(F.d('M224 548 L292 536'), '#1D1F22', .3, .3, stroke=1.6, both=True); f.add(F.d('M230 570 Q385 578 540 570 L540 596 L230 596 Z'), '#0A0A0B', rough=.3)
        r = s.rearmap((42, 170, 99)); g = 'M-74 103 Q0 100 74 103 L56 129 Q0 133 -56 129 Z'
        r.add(g, BLK, rough=.12, stroke=3); r.add(g, glass=1); r.add('M-18 134.4 L18 134.4 L18 132.8 L-18 132.8 Z', '#C4121A', emit=1, rough=.3)
        r.add(R.d('M228 420 Q390 414 552 420 L552 446 Q390 442 228 446 Z'), '#060607', rough=.12); r.add(s.tl, '#3A080C', rough=.12, both=True); r.add(R.d('M232 425 L314 427'), **REDL, stroke=1.5, both=True)
        for x in range(240, 318, 11): r.add(R.d(f'M{x} 431 L{x + 2} 442'), **REDL, stroke=1.4, both=True)
        r.add(R.d('M322 424 L458 424 L448 462 L332 462 Z'), '#0A0B0D', rough=.3); r.add(R.d('M268 446 Q276 484 302 492 L478 492 Q504 484 512 446'), color='#1E2024', rough=.5, stroke=.8, height=.05)
        r.add(R.d('M226 512 Q390 526 554 512 L548 600 L232 600 Z'), '#070708', rough=.35); r.add(R.d('M250 520 Q390 532 530 520'), '#5A5D62', .8, .25, stroke=1.0)
        r.add(R.d('M226 516 L236 516 L236 556 L228 556 Z'), '#B0141B', rough=.2, emit=.3, both=True); r.text(-R.y(480), 88, 5.4, 'RS6')
        t = s.topmap(); t.add('M110 48 L262 48 Q266 0 262 -48 L110 -48 Q106 0 110 48 Z', '#040405', rough=.06)
        for q in (1, -1): t.add(f'M350 {52 * q} Q410 {46 * q} 470 {30 * q}', color='#000', stroke=1.8, height=.34, h_only=True)
    def dress(s, root):
        F, R = s.F, s.R; blk, body, al = mat(BLK, 0, .12, coat=1), mat('#050608', .1, .2, coat=1), mat('#8E9196', 1, .2)
        wheels(s, root, dict(rr=30.6, w=28.5, kind='tri5', face='#1B1C1F', side='#0A0B0C', face_rough=.25, side_metal=.4, caliper='#C8141E', cap='#101114', dish=4.2))
        x = 108 + 208; mirrors(s, root, x, s.ysurf(x, 91) - 4, 100, blk, blk, size=(10, 11, 7))
        handles(s, root, (140, 248), 87, body, 22); s.lens(root, 'front', s.hl, lim=442); s.lens(root, 'rear', s.tl, '#D04048', lim=40)
        plate(root, s.xsurf(0, 44) - .4, 44, '34 RS 6060'); plate(root, s.xsurf(0, 86, False) + 1.0, 86, '34 RS 6060', front=False)
        lg = letter_logo('A', 128, 146); badge(root, s.xsurf(0, 71) - 1.2, 69, 6, draw=lg); badge(root, s.xsurf(0, 102, False), 103, 0.1, front=False, draw=lg)
        exhaust(root, s.xsurf(66, 34, False) - 3, 66, 35, 11, 6.2, al, 14)
        for q in (1, -1):
            xs = np.linspace(80, 255, 30); tube('ray', [(x, q * 54, s.zsurf(x, 54) + 2.0 * min(1, 7 * min(k, 1 - k))) for x, k in zip(xs, np.linspace(0, 1, 30))], 1.0, blk, root)
            pts = [(x, q * (s.ysurf(x, 22) + 1.2), 20 + 2 * math.sin((x - 155) / 200 * math.pi)) for x in np.linspace(158, 352, 16)]; tube('marşpiyel', pts, 1.5, blk, root)
        cabin(s, root, 258, 160, 50, 78, mat('#1A1B1E', 0, .5), mat('#141518', 0, .6), wheel_x=314)
