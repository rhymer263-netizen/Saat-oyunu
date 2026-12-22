from kit import *
KUM = '#B4A991'

class Car_(Kit):
    """Mersedis S 680: çok uzun lüks sedan, üstü kum beji altı siyah, dikey krom ızgara, delikli tek parça jant."""
    H = 150
    wz = 36; xmid = 300
    bf, pf, br, pr = 26, 2.7, 22, 2.7
    k_low, k_gh, k_belt = 6.5, 6.5, 2
    crown = 3.5
    flare, flare_w = 1.0, 8
    paint = dict(color='#0A0B0D', metal=.2, rough=.25, flake=.1)
    def __init__(s):
        s.pm = PhotoMap(454, 1688, 66, 1934, 1000, 339.6, 116, 90, 1.025); d = s.pm.d; s.L = 545.6; s.wheels = [(116, 36), (455.6, 36)]
        s.F = View(400, [(75, 149), (201, 99), (262, 90), (297, 82), (343, 67), (402, 54), (437, 42), (476, 32), (505, 22)], [(75, .40), (201, .345), (297, .312), (505, .305)])
        s.R = View(400, [(72, 149), (178, 111), (240, 97), (282, 86), (361, 62), (414, 47), (452, 36), (480, 26)], [(72, .40), (178, .345), (240, .322), (480, .318)])
        F, R = s.F, s.R
        low = d('M96 626 Q100 619 112 617 L200 604 L262 594 L600 616 L1394 631 L1500 640 L1600 651 L1700 666 Q1800 686 1880 704 Q1910 712 1918 724 L1926 770 L1932 836 Q1934 870 1928 900 Q1920 910 1900 912 L1800 916 L1500 916 L1000 916 L600 914 L300 922 L200 908 Q120 896 90 882 Q74 870 70 850 L66 790 L72 760 L76 700 L80 664 Q84 640 96 626 Z')
        gh = d('M250 622 L256 595 Q300 581 350 563 Q420 538 470 520 Q540 494 620 484 Q760 470 900 469 Q1040 470 1112 488 Q1180 506 1260 548 Q1330 588 1394 631 L1450 644 L1450 690 L250 690 Z')
        zk = [24, 36, 48, 60, 72, 84, 94, 102, 110]
        s.setup(low, gh, {0: [84, 90, 93, 94, 94, 92.5, 90, 85, 76], 116: [86, 92, 95, 96, 96, 95.5, 93.5, 90, 83], 280: [88, 93, 94.5, 95.5, 95.5, 95, 93.5, 90, 84], 456: [86, 92, 95, 96, 95.5, 93, 88, 82, 74], 545: [86, 92, 94, 94, 91.5, 86, 78, 70, 62]}, zk,
                {60: [82, 70, 60, 51, 45], 150: [90, 82, 73, 63, 55], 280: [91, 83, 73, 62.5, 55], 380: [88, 80, 69, 58, 50], 440: [82, 72, 61, 51, 44]}, [92, 108, 124, 140, 150])
        s.crease([(8, 99), (120, 99), (300, 96), (460, 88), (530, 82)], 1.0, 3, 12, 18); s.crease([(160, 40), (300, 36), (420, 38)], 1.4, 9, 6, 30)
        s.hl = F.d('M94 284 L208 314 L220 322 L188 346 L122 337 Q96 322 94 284 Z'); s.grl = F.d('M226 324 L240 306 Q400 292 560 306 L574 324 L574 344 L512 432 L480 442 L320 442 L288 432 L226 344 Z')
        s.duct = F.d('M116 412 Q134 402 172 402 Q206 408 214 426 Q220 450 206 466 Q160 474 120 462 Q106 438 116 412 Z')
        s.engrave('front', s.hl, 2.4, .4, 470); s.engrave('front', s.grl, 4, .5, 480, sym=False); s.engrave('front', s.duct, 3, .6, 480)
        s.tl = R.d('M124 244 L284 250 L258 268 L196 283 L130 280 Z'); s.engrave('rear', s.tl, .5, .35, 40)
        s.draw()
    def draw(s):
        d, F, R = s.pm.d, s.F, s.R; m = s.sidemap()
        split = 'L1830 712 L1800 705 L1700 695 L1600 682 L1500 668 L1450 660 L1400 651 L1300 648 L1100 645 L900 643 L600 641 L450 645 L350 648 L250 652 L150 657 L30 660 Z'
        m.add(d('M30 380 L1990 380 L1990 730 L1860 716 ' + split), KUM, .6, .3)
        m.add(d('M80 658 L150 657 L250 652 L350 648 L450 645 L600 641 L900 643 L1100 645 L1300 648 L1400 651 L1450 660 L1500 668 L1600 682 L1700 695 L1800 705 L1846 714'), '#E8DCC0', 1, .2, stroke=.9)
        for g in ('M521 620 Q513 598 534 570 Q562 536 600 518 L600 620 Z', 'M609 513 Q700 501 800 497 L952 495 L960 624 L608 622 Z', 'M995 497 L1060 497 Q1130 500 1182 513 Q1250 536 1298 570 Q1330 596 1347 623 L1031 628 Z'): m.add(d(g), glass=1); m.add(d(g), BLK, rough=.2, stroke=1.2)
        m.add(d('M954 496 L990 496 L1031 628 L961 627 Z'), '#C9CCD0', 1, .15)
        m.add(d('M491 624 Q496 596 520 566 Q556 524 612 506 Q700 495 800 492 L960 490 Q1060 490 1120 500 Q1200 518 1270 556 Q1320 586 1356 626 Z'), '#E4E6E8', 1, .12, stroke=1.2)
        for g in ('M594 640 Q588 690 566 736', 'M1003 640 L1012 896', 'M1420 642 Q1433 700 1429 800 Q1426 860 1419 896', 'M572 740 Q600 800 640 890'): m.add(d(g), **gap(.8))
        m.add(d('M632 887 L1000 896 L1504 905'), **CHR, stroke=1.1); m.add(d('M60 850 Q170 862 238 872'), **CHR, stroke=1.4)
        m.add(d('M1458 694 L1528 696 Q1532 700 1528 704 L1458 704 Q1454 699 1458 694 Z'), **CHR)
        f = s.frontmap((478, 286, 94)); g = F.d('M190 200 L254 86 Q400 76 546 86 L610 200 Q400 206 190 200 Z')
        f.add(F.d('M40 40 L760 40 L760 292 L560 300 Q400 286 240 300 L40 280 Z'), KUM, .6, .3)
        f.add(g, BLK, rough=.12, stroke=2.4); f.add(g, glass=1); f.add(F.d('M200 296 Q400 268 600 296'), **gap(.7))
        f.add(s.hl, '#0A0C11', 0, .12, both=True); f.add(F.d('M98 288 L206 316'), **LED, stroke=1.2, both=True)
        for x, y in ((122, 308), (162, 330)):
            for a, b in ((0, -13), (-11, 8), (11, 8)): f.add(F.d(f'M{x} {y} L{x + a} {y + b}'), **LED, stroke=1.9, both=True)
        f.add(circ(F.y(146), F.z(310), 3.6), **LED, both=True); f.add(circ(F.y(188), F.z(326), 3.0), **LED, both=True)
        f.add(s.grl, '#07080A', rough=.4); f.add(s.grl, **CHR, stroke=3.6)
        for i in range(-13, 14):
            x = 400 + i * 12.4; a = abs(i) * 12.4; y1 = 440 if a < 80 else 440 - (a - 80) * 1.02; f.add(F.d(f'M{x:.1f} {306 + a * .02:.1f} L{x:.1f} {y1:.1f}'), **CHR, stroke=1.25)
        f.add(s.duct, '#08090B', rough=.45, both=True); f.add(s.duct, **CHR, stroke=3.0, both=True)
        for i in range(4):
            for j in range(3): f.add(F.d(f'M{132 + i * 22 + (j % 2) * 9} {420 + j * 16} l8 7 l-8 7 l-8 -7 Z'.replace('l8 7 l-8 7 l-8 -7', f'L{140 + i * 22 + (j % 2) * 9} {427 + j * 16} L{132 + i * 22 + (j % 2) * 9} {434 + j * 16} L{124 + i * 22 + (j % 2) * 9} {427 + j * 16}')), '#5E636B', 1, .3, both=True)
        f.add(F.d('M96 470 Q160 486 230 474 Q270 458 300 456 L500 456 Q530 458 570 474 Q640 486 704 470'), **CHR, stroke=3.2); f.add(F.d('M230 490 L570 490'), **CHR, stroke=1)
        r = s.rearmap((66, 190, 116)); g = R.d('M194 176 L230 110 Q250 94 290 93 Q400 89 510 93 Q550 94 570 110 L606 176 Q400 170 194 176 Z')
        r.add(R.d('M40 30 L760 30 L760 240 L40 240 Z'), KUM, .6, .3); r.add(g, BLK, rough=.12, stroke=3); r.add(g, glass=1); r.add(R.d('M100 240 L700 240'), **CHR, stroke=1.3)
        r.add(s.tl, '#3A080C', rough=.12, both=True)
        for x in (142, 176, 214):
            for a, b in ((0, -11), (-10, 7), (10, 7)): r.add(R.d(f'M{x} {263 - (x - 142) * .03:.0f} L{x + a} {263 + b}'), **REDL, stroke=1.9, both=True)
        r.add(R.d('M184 180 Q186 300 238 336 Q400 350 562 336 Q614 300 616 180'), **gap(.8)); r.add(R.d('M134 358 L218 356 L216 365 L138 366 Z'), '#C41A22', rough=.2, both=True)
        r.add(R.d('M130 424 Q150 412 200 411 L600 411 Q650 412 670 424'), **CHR, stroke=2.4); r.add(R.d('M256 448 L544 448'), **CHR, stroke=1.0); r.text(-R.y(560), 100.5, 4.4, 'MERSEDİS', spacing=1.2)
        t = s.topmap(); [t.add(q, KUM, .6, .3) for q in ('M-10 -110 L60 -110 L60 110 L-10 110 Z', 'M146 -58 L296 -58 L296 58 L146 58 Z', 'M380 -110 L560 -110 L560 110 L380 110 Z')]; t.add('M190 50 L292 50 Q298 0 292 -50 L190 -50 Q184 0 190 50 Z', '#060708', rough=.06)
        for q in (1, -1): t.add(f'M432 {72 * q} Q490 {64 * q} 528 {44 * q}', color='#000', stroke=1.8, height=.33, h_only=True)
    def dress(s, root):
        F, R, X = s.F, s.R, s.pm.X; blk, body, chr_ = mat(BLK, 0, .12, coat=1), mat('#0A0B0D', .2, .22, coat=1), mat('#E4E6E8', 1, .12)
        wheels(s, root, dict(rr=28.6, w=26, mono=5, face='#B9BFC9', side='#34373C', caliper='#2A2C30', cap='#C9CCD0'))
        x = X(1290); mirrors(s, root, x, s.ysurf(x, 104) - 4, 114, mat(KUM, .6, .28, coat=1), blk, size=(11, 12, 7.5)); handles(s, root, (X(632), X(1058)), 91, chr_, 25, True)
        plate(root, s.xsurf(0, 33) + .5, 33, '34 MYB 680'); plate(root, s.xsurf(0, 84, False) - .6, 84, '34 MYB 680', front=False)
        lg = letter_logo('M', 120, 142); badge(root, s.xsurf(0, 103, False), 103, 4.4, front=False, draw=lg, tilt=.2)
        x = s.L - 16; z = s.zsurf(x, 0); prim('yıldız ayak', 'cyl', (x, 0, z + 2), (1.4, 1.4, 5), chr_, root, bevel=.2); badge(root, x, z + 8.5, 4.2, draw=lg)
        exhaust(root, s.xsurf(65, 36, False) - 3, 65, 36, 14, 5.6, chr_, 14)
        cabin(s, root, 310, 170, 62, 80, mat('#D8CDB8', 0, .5), mat('#17181A', 0, .6))
