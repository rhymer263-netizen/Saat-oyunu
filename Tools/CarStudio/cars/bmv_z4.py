from kit import *

class Car_(Kit):
    """BMV Z4: iki kişilik üstü açık roadster, mor metalik, uzun kaput, 19 inç siyah jant, mavi kaliper."""
    H = 129; acik = True
    wz = 33.2; xmid = 215
    bf, pf, br, pr = 26, 2.5, 20, 2.6
    k_low, k_gh, k_belt = 6.5, 5, 2
    crown = 4.0
    flare, flare_w = 2.4, 9
    paint = dict(color='#3B1656', metal=.8, rough=.28, flake=.4)
    def __init__(s):
        s.pm = PhotoMap(185, 633, 30, 761, 396, 247, 92, 82); d = s.pm.d; s.L = 421; s.wheels = [(92, 33.2), (339, 33.2)]
        s.F = View(392, [(203, 131), (292, 95), (340, 77), (396, 52), (424, 42), (482, 28), (520, 16)], [(203, .46), (292, .43), (340, .40), (520, .394)])
        s.R = View(400, [(256, 105), (290, 91), (320, 78), (384, 56), (432, 38), (488, 20)], [(256, .43), (290, .425), (488, .425)])
        F, R = s.F, s.R
        low = d('M62 358 L40 348 L31 326 L30 292 L33 270 L40 252 L44 238 L50 226 L47 217 Q50 211 64 209 L140 205 Q200 205 236 211 L300 226 Q380 230 440 230 L505 229 Q570 232 620 238 Q670 245 706 256 Q734 266 746 284 L758 304 L762 320 L758 348 Q750 366 730 368 L580 370 L255 371 L120 366 Z')
        zk = [12, 22, 34, 46, 58, 70, 80, 90, 100]
        s.setup(low, None, {0: [78, 84, 87, 88, 88, 87, 85, 81, 74], 92: [80, 87, 89, 90.5, 91.5, 92, 91, 87, 79], 210: [80, 87.5, 85, 84.5, 87, 89.5, 89, 85, 77], 339: [80, 87, 89.5, 91, 91.5, 90, 85.5, 78, 70], 421: [79, 86, 88, 88, 86.5, 82, 75, 68, 60]}, zk, None, None)
        s.crease([(12, 84), (95, 82), (180, 76), (260, 70)], 1.8, 3, 11, 30); s.crease([(120, 40), (210, 35), (290, 30)], 2.0, 11, 6, 30)
        X = s.pm.X; s.cab = f'M{X(262):.1f} -58 Q{X(256):.1f} 0 {X(262):.1f} 58 L{X(420):.1f} 64 Q{X(478):.1f} 58 {X(484):.1f} 0 Q{X(478):.1f} -58 {X(420):.1f} -64 Z'
        s.engrave('top', s.cab, 42, 1.4, 60, sym=False)
        s.hl = F.d('M160 338 Q190 332 230 352 L238 372 Q234 392 214 396 Q186 396 168 384 Q158 366 160 338 Z'); s.grl = F.d('M262 380 Q326 370 392 384 Q458 370 522 380 Q528 404 514 424 Q458 430 392 426 Q326 430 270 424 Q256 404 262 380 Z')
        s.duct = F.d('M158 410 L214 418 L222 486 L176 492 Q156 450 158 410 Z'); s.low_ = F.d('M256 440 L528 440 L518 506 L266 506 Z')
        s.engrave('front', s.hl, 4, .4, 375); s.engrave('front', s.grl, 3, .6, 385, sym=False); s.engrave('front', s.duct, 4, .8, 372); s.engrave('front', s.low_, 3.5, .8, 380, sym=False)
        s.tl = R.d('M182 288 Q250 284 300 292 L304 302 Q292 312 270 316 L214 320 Q188 314 182 288 Z'); s.engrave('rear', s.tl, .6, .4, 45)
        s.engrave('rear', R.d('M326 338 L474 338 L468 384 L332 384 Z'), 1.6, 1.6, 60, sym=False)
        s.draw()
    def extra(s, x, y, z, f, fine): return smin(f, capsule(x, np.abs(y), z, (12, 0, 104.5), (19, 62, 101), 1.5), 6)
    def draw(s):
        d, F, R = s.pm.d, s.F, s.R; m = s.sidemap()
        for g in ('M270 226 Q276 300 262 366', 'M505 230 Q512 290 500 360', 'M505 231 Q610 238 690 254'): m.add(d(g), **gap(.85))
        m.add(d('M255 354 L572 350 L572 385 L255 385 Z'), '#0B0B0C', rough=.4); m.add(d('M514 268 L536 266 L526 296 L506 312 L502 306 L518 290 Z'), '#08080A', rough=.4, height=.2)
        m.add(d('M20 332 L112 344 L112 372 L20 372 Z'), '#0B0B0C', rough=.4); m.add(d('M650 356 L765 348 L765 380 L650 380 Z'), '#0B0B0C', rough=.4)
        m.add(d('M206 232 L236 232 L236 262 L206 262 Z'), **gap(.4))
        f = s.frontmap((378, 300, 90))
        f.add(s.hl, '#0A0C10', 0, .12, both=True); f.add(F.d('M170 350 Q176 376 200 380 L222 378'), **LED, stroke=1.5, both=True); f.add(F.d('M196 358 L226 366 L226 372'), **LED, stroke=1.3, both=True)
        f.add(s.grl, '#050506', rough=.4)
        for i in range(-12, 13):
            for j in range(4): 
                y = i * 4.3 + (2.1 if j % 2 else 0); f.add(f'M{y - 1.2:.1f} {43 + j * 3.6} L{y + 1.2:.1f} {43 + j * 3.6}', '#5A5E64', 1, .3, stroke=.8) if abs(y) < 48 else None
        f.add(s.grl, '#1C1E22', .5, .25, stroke=1.1); f.add(s.duct, '#070708', rough=.45, both=True); f.add(F.d('M168 424 L208 432 M178 470 L214 466'), '#26282C', .3, .35, stroke=1.6, both=True)
        f.add(s.low_, '#070708', rough=.45); f.add(F.d('M150 506 Q392 516 634 506 L634 560 L150 560 Z'), '#0B0B0C', rough=.35)
        f.add(F.d('M238 340 Q300 356 340 372 Q392 380 444 372 Q484 356 546 340'), **gap(.7))
        r = s.rearmap((46, 100, 100)); r.add(s.tl, '#4A0A0E', rough=.12, both=True); r.add(R.d('M188 296 Q250 291 296 297'), **REDL, stroke=1.6, both=True); r.add(R.d('M196 312 L262 309 L292 301'), **REDL, stroke=1.3, both=True)
        r.add(R.d('M300 304 Q306 390 330 404 L470 404 Q494 390 500 304'), **gap(.85)); r.add(R.d('M180 430 Q400 446 620 430 L612 520 L188 520 Z'), '#0A0A0B', rough=.3)
        r.text(-R.y(318), 91, 6.4, 'Z4', italic=True)
        for x in (340, 370, 400, 430, 460): r.add(R.d(f'M{x} 446 L{x} 480'), '#1E2023', .3, .3, stroke=1.4)
        t = s.topmap(); X = s.pm.X
        for q in (1, -1): t.add(f'M{X(505):.1f} {74 * q} Q360 {70 * q} 396 {44 * q}', **gap(.7)); t.add(f'M{X(520):.1f} {34 * q} Q350 {30 * q} 392 {22 * q}', color='#000', stroke=1.8, height=.33, h_only=True)
        t.add(f'M{X(170):.1f} -56 Q{X(164):.1f} 0 {X(170):.1f} 56 L{X(262):.1f} 60 L{X(262):.1f} -60 Z', '#0A0A0B', rough=.7); t.add(s.cab, '#0A0A0B', rough=.5, stroke=2.4)
        t.add(f'M{X(505):.1f} -62 Q{X(520):.1f} 0 {X(505):.1f} 62', '#050506', rough=.6, stroke=4)
    def dress(s, root):
        F, R, X, Z = s.F, s.R, s.pm.X, s.pm.Z; blk, body, al = mat(BLK, 0, .12, coat=1), mat('#3B1656', .8, .26, coat=1), mat('#A9ADB2', 1, .2)
        wheels(s, root, dict(rr=26.4, w=25, kind='twin5', face='#26282C', side='#0C0D0E', face_rough=.2, side_metal=.4, caliper='#1C50C8', cap='#0E1A33', dish=3.4))
        # ön cam
        U, V = np.meshgrid(np.linspace(-1, 1, 41), np.linspace(0, 1, 13), indexing='ij')
        def ws(u, v): return np.stack([X(507) + (X(368) - X(507)) * v - (16 - 8 * v) * u * u, u * (64 - 11 * v), Z(233) + (Z(160) - Z(233)) * v + (2.2 * v - 1.5 * (1 - v)) * (1 - u * u)], -1)
        P = ws(U, V).reshape(-1, 3); q = [(i * 13 + j, (i + 1) * 13 + j, (i + 1) * 13 + j + 1, i * 13 + j + 1) for i in range(40) for j in range(12)]
        mesh('ön cam', P, np.array(q), None, clear_glass('#C9D6DA', 1.3), root)
        ed = [ws(np.array(-1.), np.array(v)) for v in np.linspace(0, 1, 12)] + [ws(np.array(u), np.array(1.)) for u in np.linspace(-.97, .97, 30)] + [ws(np.array(1.), np.array(v)) for v in np.linspace(1, 0, 12)]
        tube('çerçeve', [tuple(p) for p in ed], 2.0, blk, root); tube('cam altı', [tuple(ws(np.array(u), np.array(0.))) for u in np.linspace(-1, 1, 30)], 1.2, blk, root)
        x = X(440); mirrors(s, root, x, s.ysurf(x, 86) - 4, 100, body, blk, size=(9, 10.5, 6.5)); handles(s, root, (X(310),), 76.5, body, 19)
        s.lens(root, 'front', s.hl, lim=375); s.lens(root, 'rear', s.tl, '#D04048', lim=45)
        for px, py in ((188, 364), (212, 372)): y, z = F.y(px, py), F.z(py); lamp_unit(root, s.xsurf(y, z) - 3.2, y, z, 5, 3.4, 3, 6, yaw=.5)
        plate(root, s.xsurf(0, 34) + .4, 34, '34 BZ 2025'); plate(root, s.xsurf(0, 63.5, False) + 1.0, 63.5, '34 BZ 2025', front=False)
        badge(root, s.xsurf(0, 68), 68, 4.2, tilt=.75); badge(root, s.xsurf(0, 90, False), 90, 4.2, front=False, tilt=.1)
        exhaust(root, s.xsurf(54, 30, False) - 3, 54, 30, 5, 5, al, 14)
        seat, dash = mat('#17181A', 0, .5), mat('#101113', 0, .55); xs = X(286)
        cabin(s, root, xs + 22, 0, 52, 74, seat, dash, floor=36, wheel_x=X(415), rows=1)
        for q in (1, -1):                                                         # devrilme halkaları
            tube('halka', [(X(236), q * (38 + 13 * math.cos(a)), 104 + 15 * math.sin(a)) for a in np.linspace(-.3, math.pi + .3, 24)], 1.7, al, root)
