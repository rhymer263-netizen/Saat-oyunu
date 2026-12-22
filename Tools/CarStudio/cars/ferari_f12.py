from kit import *

class Car_(Kit):
    """Ferari F12: uzun kaputlu, geriye kayan tavanlı iki kapılı, kırmızı, beş yıldız kollu gümüş jant, sarı kalkan."""
    H = 127
    wz = 34.6; xmid = 235
    bf, pf, br, pr = 30, 2.35, 22, 2.5
    k_low, k_gh, k_belt = 7, 7, 3
    crown = 4.0
    flare, flare_w = 2.6, 9
    paint = dict(color='#C8141E', metal=.1, rough=.25, flake=.1)
    def __init__(s):
        s.pm = PhotoMap(312, 936, 113, 1107, 753, 272, 84, 106, .99); d = s.pm.d; s.L = 462; s.wheels = [(84, 34.6), (356, 34.6)]
        s.F = View(398, [(310, 127), (359, 91), (382, 77), (400, 71), (432, 57), (454, 42), (494, 22), (516, 11)], [(310, .66), (359, .58), (400, .545), (520, .53)])
        s.R = View(401, [(310, 126), (361, 101), (368, 97), (388, 79), (406, 70), (430, 58), (450, 45), (477, 35), (508, 14)], [(310, .63), (361, .60), (388, .58), (520, .575)])
        F, R = s.F, s.R
        low = d('M127 535 L160 527 Q230 528 312 521 L443 536 L716 545 L735 540 Q800 542 890 550 Q990 566 1050 592 Q1092 612 1105 632 L1103 660 Q1101 685 1107 700 L1103 713 L1040 716 L735 715 L380 713 L238 708 L162 690 L115 656 L113 625 Q116 595 128 565 L133 548 Z')
        gh = d('M168 534 L190 522 Q236 512 300 495 Q360 477 420 467 Q480 459 530 461 Q585 466 630 487 L700 520 Q718 530 735 540 L764 549 L764 580 L168 580 Z')
        zk = [14, 24, 36, 48, 60, 72, 82, 90, 98]
        s.setup(low, gh, {0: [76, 84, 88, 90, 91, 89, 84, 78, 68], 84: [86, 92, 94, 96, 97, 97, 95.5, 91, 83], 215: [87, 92, 89, 87, 86.5, 89, 92, 90, 82], 356: [86, 92, 94, 95, 95.5, 94, 90, 84, 75], 440: [85, 92, 92, 90, 86, 79, 70, 61, 52], 462: [78, 88, 87, 83, 76, 67, 58, 50, 44]}, zk,
                {20: [72, 58, 47, 38, 32], 100: [82, 72, 62, 53, 46], 200: [83, 75, 66, 57, 51], 270: [81, 72, 61, 51, 45], 345: [74, 62, 51, 43, 38]}, [84, 98, 110, 121, 128])
        s.crease([(6, 90), (84, 92), (170, 78), (270, 62)], 1.8, 3, 11, 26); s.crease([(130, 34), (215, 30), (290, 26)], 2.2, 10, 6, 28)
        s.hl = F.d('M252 380 Q272 382 288 400 Q296 414 292 431 Q276 434 264 428 Q250 410 252 380 Z'); s.grl = F.d('M264 455 Q330 450 398 450 Q466 450 532 455 L518 484 Q460 498 398 499 Q336 498 278 484 Z')
        s.fin = F.d('M246 468 L262 474 L286 500 L262 506 L238 498 Z'); s.engrave('front', s.hl, .5, .4, 330); s.engrave('front', s.grl, 4.5, .7, 400, sym=False); s.engrave('front', s.fin, 3, .7, 400)
        s.tl = circ(R.y(277), 79, 9.6); s.engrave('rear', s.tl, 1.6, .5, 30)
        s.difL, s.plk = R.d('M250 450 L355 453 L376 512 L238 512 L240 472 Z'), R.d('M352 402 L450 402 L450 432 L352 432 Z')
        s.engrave('rear', s.difL, 2.6, .8, 34); s.engrave('rear', s.plk, 1.4, .8, 40, sym=False)
        s.kes = d('M752 606 L806 575 L862 561 L820 584 L790 606 Z'); s.engrave('side', s.kes, 3.5, .8)
        s.draw()
    def extra(s, x, y, z, f, fine): return smin(f, capsule(x, np.abs(y), z, (8, 0, 99.5), (15, 62, 96), 1.6), 7)
    def draw(s):
        d, F, R = s.pm.d, s.F, s.R; m = s.sidemap()
        for g in ('M330 503 Q380 487 438 482 L438 537 Q385 523 330 503 Z', 'M445 482 Q500 478 550 487 Q590 500 624 517 L624 543 L445 537 Z', 'M632 520 L700 545 L632 544 Z'): m.add(d(g), BLK, rough=.12, stroke=2.2); m.add(d(g), glass=1)
        for g in ('M441 540 Q424 552 419 576 Q416 640 422 709', 'M716 548 Q721 620 713 709'): m.add(d(g), **gap(.85))
        m.add(d('M380 706 L740 708 L740 730 L380 726 Z'), '#0B0B0C', rough=.4); m.add(s.kes, '#0A0506', rough=.6)
        m.add(d('M113 655 L162 684 L230 698 L230 730 L100 730 Z'), '#0B0B0C', rough=.4)
        m.add(d('M1058 676 L1112 668 L1112 700 L1070 702 Z'), '#0B0B0C', rough=.4)
        f = s.frontmap((330, 196, 90)); g = F.d('M284 359 L306 327 Q398 315 490 327 L512 359 Q398 354 284 359 Z')
        f.add(g, BLK, rough=.12, stroke=2.6); f.add(g, glass=1)
        f.add(s.hl, '#20242B', 0, .12, both=True); f.add(F.d('M258 384 Q276 394 286 424'), **LED, stroke=2.0, both=True) if False else None; f.add(F.d('M258 385 Q274 392 284 412 L288 428'), **LED, stroke=1.0, both=True); f.add(circ(F.y(270), F.z(410), 4.2), '#E8EEF6', 0, .2, both=True); f.add(circ(F.y(281), F.z(424), 2.4), '#C8D2DE', 0, .2, both=True)
        f.add(s.grl, '#070708', rough=.45)
        for y in (464, 474, 484): f.add(F.d(f'M272 {y} L524 {y}'), '#2A2C31', .3, .35, stroke=1.4)
        f.add(s.fin, '#070708', rough=.45, both=True); f.add(F.d('M262 508 Q398 512 534 508 L528 540 L268 540 Z'), '#0B0B0C', rough=.4)
        f.add(F.d('M296 417 Q398 432 500 417'), **gap(.7))
        r = s.rearmap((38, 120, 104)); g = R.d('M322 360 Q316 352 324 340 L338 320 Q401 314 464 320 L478 340 Q486 352 480 360 Q401 364 322 360 Z')
        r.add(g, BLK, rough=.12, stroke=3); r.add(g, glass=1)
        r.add(s.tl, '#1A0406', rough=.2, both=True); r.add(circ(R.y(277), 79, 7.4), '#D8141C', rough=.2, both=True); r.add(circ(R.y(277), 79, 4.4), '#3A0608', rough=.2, both=True); r.add(circ(R.y(277), 79, 2.2), '#FF6A5A', rough=.2, both=True)
        r.add(s.difL, '#0A0A0B', rough=.45, both=True); r.add(R.d('M376 512 L238 512 L238 560 L564 560 L564 512 Z'), '#0A0A0B', rough=.45); r.add(s.plk, '#0A0A0B', rough=.45); r.add(R.d('M392 448 L410 448 L410 470 L392 470 Z'), '#14060A', rough=.3)
        r.add(R.d('M250 372 Q401 380 552 372'), **gap(.7)); r.add(R.d('M296 380 Q300 410 340 440'), **gap(.6), both=True)
        t = s.topmap(); X = s.pm.X
        t.add(f'M396 {-17} L402 -15 Q405 0 402 15 L396 17 Q400 0 396 -17 Z', '#0B0305', rough=.6)
        for q in (1, -1): t.add(f'M{X(735):.1f} {66 * q} Q350 {62 * q} 404 {40 * q}', **gap(.7)); t.add(f'M{X(770):.1f} {40 * q} Q360 {36 * q} 400 {24 * q}', color='#000', stroke=1.8, height=.33, h_only=True)
    def dress(s, root):
        F, R, X = s.F, s.R, s.pm.X; blk, body, al = mat(BLK, 0, .12, coat=1), mat('#C8141E', .1, .2, coat=1), mat('#B4B8BE', 1, .2)
        wheels(s, root, dict(rr=27.4, w=27, kind='star5', face='#D5D9DE', side='#6E737A', caliper='#F2C21A', cap='#F2C21A', dish=3.6))
        x = X(650); mirrors(s, root, x, s.ysurf(x, 92) - 3, 101, body, blk, size=(10, 11, 6.5)); handles(s, root, (X(460),), 80, body, 17, True)
        z = 28; plate(root, s.xsurf(0, 44) - .6, 32, '34 FR 012', h=9.6, w=44); plate(root, s.xsurf(0, 64, False) + .9, 64, '34 FR 012', front=False, w=48, h=10.4)
        nal = '<path d="M72 140 V92 a28 28 0 0 1 56 0 V140" fill="none" stroke="%s" stroke-width="17" stroke-linecap="round"/>'
        kal = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200"><circle cx="100" cy="100" r="100" fill="#F2C21A"/><circle cx="100" cy="100" r="93" fill="none" stroke="#1A1200" stroke-width="10"/>' + nal % '#111' + '</svg>'
        badge(root, s.xsurf(0, 57) + .9, 57.4, 3.6, draw=kal, tilt=.7); badge(root, s.xsurf(0, 83, False), 83, 4.4, front=False, draw=kal, tilt=.1)
        for y in (77.5, 65.5): exhaust(root, s.xsurf(y, 34, False) - 3.5, y, 34, 5.4, 5.4, al, 13)
        cabin(s, root, 222, 0, 50, 74, mat('#17181A', 0, .5), mat('#101113', 0, .55), wheel_x=280, rows=1)
