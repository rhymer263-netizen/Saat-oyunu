from car import *
from parts import *

class Car_(Car):
    """BMV 520i (2024): 5,06 m sedan, koyu gri metalik, ikiz böbrek ızgara, ince far ve stop."""
    L, H = 506, 151
    wz = 35; wheels = [(113, 35), (412.5, 35)]; xmid = 250
    bf, pf, br, pr = 34, 2.6, 18, 2.8
    paint = dict(color='#343A44', metal=.8, rough=.3, flake=.3)
    glass_tint, glass_reflect = '#39434A', 1.5
    def __init__(s):
        s.pm = PhotoMap(193.5, 629.5, 52, 740, 495, 299.5, 113, 93.5); d = s.pm.d
        s.F = FrontMap(395, 541, .345, .37); s.R = FrontMap(397, 545, .345, .385)
        low = d('M62 452 L54 432 L53 402 Q56 380 60 362 L64 344 Q67 335 80 334 L118 331 L150 332 L340 339 L486 341 L520 338 Q560 340 600 344 L650 350 Q700 360 722 370 '
                'Q733 375 735 388 L739 420 L740 442 L738 458 Q732 468 716 469 L571 472 L254 472 L134 466 L90 458 Z')
        gh = d('M116 330 Q180 304 232 289 Q262 280 300 278 L360 278 Q410 280 440 290 Q478 309 524 338 L524 366 L116 366 Z')
        zk = [14, 24, 34, 48, 62, 76, 88, 98, 108, 120]
        s.setup(low, gh,
            {0: [78, 84, 87, 89, 90, 90, 88, 84, 78, 70],
             40: [80, 87, 90, 92, 93, 93, 91, 86, 80, 72],
             113: [82, 89, 91, 93, 95, 95.5, 93.5, 88.5, 82, 73],
             190: [80, 90, 90.5, 89.5, 92, 94.5, 93, 89, 84, 74],
             260: [80, 90, 90, 88.5, 91.5, 94.5, 93, 89, 84.5, 74],
             340: [80, 90, 90.5, 89.5, 92, 94.5, 93, 89, 84, 74],
             412: [82, 90, 92, 93.5, 95, 95, 92, 87, 80, 72],
             470: [84, 90, 92, 93, 93, 91.5, 88, 82, 76, 70],
             506: [82, 88, 90, 90.5, 90, 88, 84, 78, 72, 66]}, zk,
            {90: [86, 80, 70, 58, 50], 140: [88, 82, 73, 62, 53], 250: [89, 84, 76, 66, 57], 330: [88, 83, 75, 65, 56], 420: [86, 80, 71, 60, 50]},
            [88, 100, 120, 142, 152])
        s.crease([(30, 92), (113, 94), (260, 91), (400, 88), (480, 80)], 1.0, 4, 14, 40)
        s.crease([(170, 40), (260, 37), (370, 35)], 0.8, 14, 5, 40)
        F, R = s.F, s.R
        s.kid = F.d('M252 334 Q248 330 262 330 L378 334 Q389 336 389 348 L389 404 Q389 418 376 420 L280 420 Q248 418 243 394 L240 352 Q240 337 252 334 Z')
        s.lamp = F.d('M136 314 Q186 322 232 338 L234 352 Q214 366 176 366 Q150 362 137 352 Z')
        s.intake = F.d('M214 432 L395 432 L395 498 L204 492 Z')
        s.duct = F.d('M134 404 L200 418 L192 498 L146 492 Q134 450 134 404 Z')
        s.tail = R.d('M141 291 Q210 288 296 292 L296 324 Q220 326 160 324 Q143 320 141 308 Z')
        s.raise_('front', s.kid, 1.2, 1.2)
        inner = path(s.kid); c = inner.mean(0); s.kidi = resample((inner - c) * [.90, .84] + c, .4)
        s.engrave('front', s.kidi, 5.5, .8)
        s.engrave('front', s.lamp, 5, .4, 420)
        s.engrave('front', s.intake, 6, 1.0)
        s.engrave('front', s.duct, 5, 1.0, 440)
        s.engrave('rear', s.tail, 1.2, .5, 70)
        s.engrave('rear', R.d('M296 330 Q397 324 498 330 L488 384 Q397 390 306 384 Z'), 2.2, 2.5, sym=False)   # plaka çukuru
        s.draw()
    def draw(s):
        d, F, R = s.pm.d, s.F, s.R
        m = Map(-10, s.L + 10, 0, s.H + 10, 8)
        gap = dict(color='#030304', rough=.8, stroke=.85, height=.05)
        # cam bandı: siyah çerçeve, içinde camlar
        m.add(d('M140 336 Q158 319 178 311 Q234 291 300 286 L400 286 Q440 290 462 306 L494 336 L490 345 L354 343 L200 340 Z'), '#050506', rough=.12)
        for g in ('M150 333 Q162 322 178 315 L203 306 L203 336 Z', 'M211 303 Q250 292 300 289 L337 289 L337 338 L211 336 Z', 'M354 289 L400 290 Q436 294 456 308 L486 336 L484 341 L354 339 Z'):
            m.add(d(g), glass=1)
        for g in ('M206 300 Q212 400 256 470', 'M347 290 L352 340 L360 470', 'M522 340 Q532 400 528 470', 'M254 469 L571 469'):
            m.add(d(g), **gap)
        m.add(d('M524 341 Q600 344 668 356'), **{**gap, 'stroke': .4})
        m.add(d('M130 372 L152 372 L152 394 L130 394 Z'), stroke=.35, color='#050506', rough=.8, height=.25)                     # depo kapağı
        m.add(d('M250 474 L575 474 L575 464 L252 463 Z'), '#0A0A0B', rough=.45)
        m.add(d('M540 366 L566 369 L564 376 L542 374 Z'), '#0A0A0B', rough=.2)
        s.maps['side'] = (m, None)
        f = Map(-110, 110, 0, s.H + 10, 10)
        f.add('M-76.5 103.5 Q0 108.5 76.5 103.5 L61.5 142 Q0 146.5 -61.5 142 Z', '#050506', rough=.12)
        f.add('M-72 106.5 Q0 110.5 72 106.5 L58 139 Q0 143 -58 139 Z', glass=1)
        ring = s.kid
        f.add(ring, '#E6E8EA', 1, .12, both=True)
        k = 'M' + ' L'.join('%.2f %.2f' % tuple(p) for p in s.kidi) + ' Z'
        f.add(k, '#060607', 0, .6, both=True)
        f.add(s.lamp, '#0C0D10', 0, .15, both=True)
        f.add(F.d('M150 331 Q190 337 226 347'), '#F4F8FF', 0, .3, 6, stroke=1.0, both=True)
        f.add(F.d('M156 358 Q180 362 214 359'), '#F4F8FF', 0, .3, 5, stroke=.8, both=True)
        f.add(s.intake, '#060607', 0, .6, both=True); f.add(s.duct, '#060607', 0, .5, both=True)
        f.add(F.d('M150 512 Q395 520 640 512 L640 524 Q395 532 150 524 Z'), '#0A0A0B', rough=.4)
        s.maps['front'] = (f, s.xmid)
        r = Map(-110, 110, 0, s.H + 10, 10)
        r.add('M-74 104 Q0 101 74 104 L59 142 Q0 146 -59 142 Z', '#050506', rough=.12)
        r.add('M-69 108 Q0 105 69 108 L56 139 Q0 143 -56 139 Z', glass=1)
        r.add('M-24 137.5 L24 137.5 L23 135.6 L-23 135.6 Z', '#8A0A10', emit=.6, rough=.3)
        r.add(s.tail, '#24060A', rough=.12, both=True)
        r.add(R.d('M144 298 L292 299'), '#FF1E14', emit=6, stroke=1.5, both=True)
        r.add(R.d('M150 316 L292 316'), '#FF1E14', emit=6, stroke=1.5, both=True)
        r.add(R.d('M300 384 Q397 392 494 384'), color='#030304', rough=.8, stroke=.45, height=.1)
        r.add(R.d('M296 292 L300 384'), color='#030304', rough=.8, stroke=.45, height=.1, both=True)
        r.add(R.d('M120 396 Q397 412 674 396'), color='#030304', rough=.8, stroke=.45, height=.1)
        r.add(R.d('M138 410 L150 412 L150 458 L138 455 Z'), '#7A0A10', rough=.15, emit=.3, both=True)
        r.add(R.d('M150 478 Q397 494 644 478 L640 530 L154 530 Z'), '#08080A', rough=.35)
        r.text(-R.y(578), R.z(286), 6.4, '520i', italic=True)
        s.maps['rear'] = (r, 190)
        t = Map(-10, s.L + 10, -100, 100, 6)
        for q in ('M352 78 Q420 76 486 60', 'M486 60 Q490 30 491 0'): t.add(q, color='#030304', rough=.8, stroke=.5, height=.1, both=False); t.add(q.replace(' 7', ' -7').replace(' 60', ' -60'), color='#030304', rough=.8, stroke=.5, height=.1)
        t.add('M150 44 L262 48 Q268 0 262 -48 L150 -44 Q146 0 150 44 Z', '#040405', rough=.06)
        s.maps['top'] = (t, None)
    def extra(s, x, y, z, f, fine):
        ay = np.abs(y)
        # kaputta iki yumuşak kabarıklık, bagajda dudak
        e = step(330, 400, x) * step(500, 470, x) * step(84, 92, z)
        f = f - .9 * e * np.exp(-((ay - (30 + (500 - x) * .05)) / 9)**2)
        lip = capsule(x, ay, z, (12, 0, 110.3), (19, 72, 106.5), 1.4)
        return smin(f, lip, 5)
    def dress(s, root):
        F, R = s.F, s.R
        black = mat('#060607', 0, .15, coat=1); chrome = mat('#E8EAEC', 1, .1)
        wheels(s, root, dict(rr=25.2, w=24.5, kind='tri5', face='#C9CCD0', side='#101114', caliper='#1D3F8F', cap='#0E1A33'))
        mirrors(s, root, 318, s.ysurf(318, 106) - 4, 113, black, size=(9, 10.5, 7))
        handles(s, root, (155, 252), 90.5, mat('#343A44', .8, .3, coat=1), 22, True)
        # böbrek çubukları
        for i in range(8):
            y = (395 - (258 + i * 16.5)) * .345
            zs = np.linspace(47.5, 74.5 - max(0, 2 - i) * 1.4, 9)
            pts = [(s.xsurf(y, z) - 1.1, y, z) for z in zs]
            for q in (1, -1): slat(root, 'çubuk', [(a, b * q, c) for a, b, c in pts], .75, chrome, 1.6)
        # far camı ve iç mercekler
        cam = clear_glass('#F2F6FA', 1.0)
        v, t, n = s.patch('front', s.lamp, 0, 420); mesh('far camı', v, t, n, cam, root)
        for y, z in ((s.F.y(172), s.F.z(349)), (s.F.y(205), s.F.z(352))):
            lamp_unit(root, s.xsurf(y, z) - 3.4, y, z, 7.5, 3, 3, 16, yaw=.35)
        red = clear_glass('#B01018', 1.0)
        v, t, n = s.patch('rear', s.tail, 0, 70); mesh('stop camı', v, t, n, red, root)
        # alt ızgara çubukları
        for z in (22, 27, 32, 37):
            ys = np.linspace(-62, 62, 25)
            slat(root, 'alt çubuk', [(s.xsurf(abs(y), z) - 2.5, y, z) for y in ys], 1.0, mat('#0B0B0C', 0, .4), 2)
        plate(root, s.xsurf(0, 34) + .6, 35, '34 BMV 520')
        plate(root, s.xsurf(0, 74, False) + .8, 74, '34 BMV 520', front=False)
        badge(root, s.xsurf(0, 80.5) , 80.5, 4.1, tilt=.55); badge(root, s.xsurf(0, 98.5, False), 98.5, 4.1, front=False, tilt=.1)
        # köpek balığı anten
        fin = lambda a, b, c: smax(ellip(a, b, c, 168, 0, 146.5, 9, 2.2, 5.5), a - 176, .5)
        shape('anten', fin, (156, -4, 138), (180, 4, 155), .35, black, root, False)
        cabin(s, root, 262, 168, 58, 78, mat('#6E1B22', 0, .5), mat('#141416', 0, .6))
