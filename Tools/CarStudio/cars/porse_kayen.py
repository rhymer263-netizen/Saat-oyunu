from kit import *

class Car_(Kit):
    """Porşe Kayen S E-Hibrit (2016): 4,83 m SUV, beyaz, oval dört noktalı farlar, 21 inç on çift kollu jant."""
    H = 168
    wz = 37.1; xmid = 240
    bf, pf, br, pr = 24, 2.8, 17, 2.7
    k_low, k_gh, k_belt = 6.0, 6.0, 2.0
    crown = 2.5
    flare, flare_w = 1.8, 8
    paint = dict(color='#E9ECEE', metal=.0, rough=.35, flake=0)
    glass_tint, glass_reflect = '#3A4248', 1.5
    def __init__(s):
        s.S = Rect(101, 289.5, 101 / 85, 95 / 70.5, 74, .9); d = s.S.d; s.L = s.S.X(360); s.wheels = [(101, 37.1), (390.5, 37.1)]
        s.F = View(413, [(42, 166), (155, 122), (212, 103), (326, 77), (384, 60), (452, 41), (520, 20)], [(42, .33), (155, .355), (212, .322), (520, .315)])
        s.R = View(402, [(46, 167), (204, 121), (226, 116), (298, 94), (400, 65), (456, 49), (530, 27), (600, 0)], [(46, .33), (204, .30), (298, .32), (600, .32)])
        F, R = s.F, s.R
        low = d('M-78 40 L-84 52 L-85.5 75 L-85 112 Q-84 126 -78 133 L-66 141 L-20 138 L120 131 L200 125 L236 131 L250 128 Q300 122 330 112 Q348 104 354 95 L358.5 86 L360 70 L358 50 Q356 35 346 31 L250 30 L50 30 L-40 34 Z')
        gh = d('M-76 132 L-66 145 L-54 156 Q-46 166 -30 172 L0 177.5 L150 178 Q168 178 176 174 L240 132 L266 122 L266 108 L-76 108 Z')
        zk = [20, 34, 48, 62, 78, 94, 106, 116, 128]
        s.setup(low, gh, {0: [82, 89, 93, 95, 96, 95, 92, 87, 79], 101: [84, 93, 96, 97, 98, 97.5, 95, 91, 83], 240: [84, 92, 92.5, 93, 95.5, 97, 96, 92.5, 85], 390: [84, 93, 96.5, 97.5, 98, 97, 94, 88, 79], 483: [84, 92, 94.5, 96, 96, 93.5, 88, 80, 70]}, zk,
                {30: [86, 80, 71, 62, 55], 110: [90, 86, 77, 67, 60], 240: [92, 88, 78, 68, 61], 330: [90, 84, 74, 64, 57], 420: [86, 78, 68, 60, 52]}, [104, 118, 138, 160, 170])
        s.crease([(20, 111), (110, 109), (240, 107), (370, 103)], 1.0, 4, 12, 40); s.crease([(150, 50), (240, 47), (330, 47)], 1.2, 7, 8, 30)
        s.hl = F.d('M118 240 Q138 210 176 212 Q206 216 214 246 L216 300 Q212 326 186 326 Q150 324 132 304 Q114 280 118 240 Z')
        s.intk = F.d('M236 384 Q413 376 590 384 Q606 386 606 400 L602 440 Q600 452 586 452 L240 452 Q226 452 224 440 L220 400 Q220 386 236 384 Z'); s.duct = F.d('M108 366 L206 384 L208 432 L130 430 Q112 400 108 366 Z')
        s.engrave('front', s.hl, 4.5, .5, 428); s.engrave('front', s.intk, 5, .8, 440, sym=False); s.engrave('front', s.duct, 4, .8, 438)
        s.engrave('front', circ(F.y(154), F.z(455), 5.2), 2.5, .5, 438)
        s.tl = R.d('M98 232 Q140 220 178 226 Q206 232 218 262 L218 292 Q200 300 150 298 Q112 296 100 282 Z'); s.engrave('rear', s.tl, .6, .5, 60)
        s.engrave('rear', R.d('M296 303 L508 303 L512 365 L292 365 Z'), 1.6, 1.5, 60, sym=False)
        s.draw()
    def draw(s):
        d, F, R = s.S.d, s.F, s.R
        m = s.sidemap()
        m.add(d('M-26 137 Q-26 152 -13 166 Q-2 175 11 177 L168 178.5 L216 139 L220 122 L122 128 Z'), BLK, rough=.15)
        for g in ('M-20 139 Q-22 152 -10 165 Q0 173 12 175 L36 176 L36 137 Z', 'M42 176 L112 177 L112 133 L42 136 Z', 'M122 177 L166 177 L206 143 L205 127 L122 131 Z'): m.add(d(g), glass=1)
        for g in ('M5 136 Q8 112 -4 96', 'M117.5 130 L118 38', 'M232 128 Q236 80 228 38', 'M240 131 Q300 124 346 103', 'M5 136 Q14 90 60 44'): m.add(d(g), **gap(.85))
        m.add(d('M36 24 L266 24 L262 43 L40 42 Z'), '#141517', rough=.5); m.add(d('M-100 38 L-60 40 L-62 46 L-100 52 Z'), '#1C1D20', rough=.5)
        m.add(d('M330 26 L352 26 L352 42 L334 42 Z'), '#141517', rough=.5)
        for r_, w in ((37.1 + 4.6, .5),): 
            for wx in (101, 390.5): m.add('M' + ' L'.join('%.2f %.2f' % (wx + r_ * math.cos(a), 37.1 + r_ * math.sin(a)) for a in np.linspace(.1, math.pi - .1, 40)), color='#C9CCCE', rough=.4, stroke=.5)
        f = s.frontmap((430, 240, 114)); g = 'M-72 126 Q0 131 72 126 L58 159 Q0 164 -58 159 Z'
        f.add(g, BLK, rough=.12, stroke=2.4); f.add(g, glass=1)
        f.add(s.hl, '#101216', 0, .15, both=True); f.add(s.intk, '#08090B', rough=.5); f.add(s.duct, '#08090B', rough=.5, both=True)
        for y in (402, 419, 436): f.add(F.d(f'M224 {y} L602 {y}'), '#1C1E22', rough=.45, stroke=1.4); f.add(F.d(f'M118 {y - 8} L206 {y + 4}'), '#1C1E22', rough=.45, stroke=1.2, both=True)
        f.add(F.d('M112 356 Q160 366 208 380'), '#EEF3FA', 0, .25, 3, stroke=2.0, both=True)
        f.add(circ(F.y(154), F.z(455), 5.2), '#08090B', both=True); f.add(F.d('M130 480 Q413 500 696 480 L696 540 L130 540 Z'), '#1A1B1E', rough=.5)
        f.add(F.d('M222 226 Q212 300 232 326 Q413 340 594 326 Q614 300 604 226'), **gap(.85))
        r = s.rearmap((62, 160, 119)); g = 'M-67 124 Q0 120.5 67 124 L58 151 Q0 155 -58 151 Z'
        r.add(g, BLK, rough=.12, stroke=2.6); r.add(g, glass=1); r.add('M-60 156 Q0 161 60 156 L58 166 Q0 171 -58 166 Z', BLK, rough=.15); r.add('M-20 163.5 L20 163.5 L20 161.8 L-20 161.8 Z', '#C4121A', emit=1, rough=.3)
        r.add(s.tl, '#5A0A10', rough=.12, both=True)
        for q in ('M108 244 Q160 236 206 250', 'M108 256 Q160 250 212 262', 'M110 268 L214 274'): r.add(R.d(q), **REDL, stroke=1.5, both=True)
        r.add(R.d('M112 284 L212 288'), '#D8DCE0', 0, .2, .5, stroke=1.4, both=True)
        r.add(R.d('M218 302 Q228 362 262 400 Q402 414 542 400 Q576 362 586 302'), **gap(.9)); None
        r.add(R.d('M100 456 Q402 470 704 456 L720 560 L84 560 Z'), '#1C1D20', rough=.5); r.add(R.d('M104 418 L190 438 L188 448 L104 432 Z'), '#B0141B', rough=.2, emit=.25, both=True)
        r.text(0, 107, 6.2, 'KAYEN', spacing=7); r.text(0, 100.4, 3.6, 'S E-Hibrit', italic=True, bold=False)
        t = s.topmap(); t.add('M150 46 L262 46 Q266 0 262 -46 L150 -46 Q146 0 150 46 Z', '#060607', rough=.06)
    def extra(s, x, y, z, f, fine):                                               # bagaj üstü rüzgârlık
        e = capsule(x, np.abs(y), z, (47, 0, 160.5), (53, 54, 157.5), 2.6)
        return smin(f, e, 6)
    def dress(s, root):
        F, R = s.F, s.R; blk, body, al = mat(BLK, 0, .2, coat=1), mat('#E9ECEE', 0, .3, coat=1), mat('#D9DCDF', 1, .16)
        wheels(s, root, dict(rr=27, w=27, kind='multi', face='#D6D9DC', side='#A9ADB1', side_metal=.9, caliper='#1E1F22', cap='#C9A227', dish=3.2))
        x = s.S.X(204); mirrors(s, root, x, s.ysurf(x, 114) - 5, 121, body, blk, size=(11, 11.5, 8.5))
        handles(s, root, (s.S.X(20), s.S.X(132)), 108, body, 21)
        s.lens(root, 'front', s.hl, lim=428); s.lens(root, 'rear', s.tl, '#D04048', lim=60)
        for px, py, r in ((176, 244, 5.2), (170, 290, 6.0)):
            y, z = F.y(px, py), F.z(py); X = s.xsurf(y, z) - 3.6
            for q in (1, -1): prim('mercek', 'sphere', (X, q * y, z), (6, 2 * r, 2 * r), mat('#CFDCEA', .3, .06, emit=.9), root); tube('halka', [(X + 1, q * y + (r + .6) * math.cos(a), z + (r + .6) * math.sin(a)) for a in np.linspace(0, 6.28, 25)[:-1]], .6, al, root, True)
        for i in range(4):
            y, z = F.y(146 + (i % 2) * 14, 262), F.z(238 + (i // 2) * 14)
            for q in (1, -1): prim('led', 'sphere', (s.xsurf(y, z) - 1.6, q * y, z), (2, 2.2, 2.2), mat('#F4F8FF', 0, .3, emit=9), root)
        plate(root, s.xsurf(0, 47) + .6, 41, '34 KYN 016'); plate(root, s.xsurf(0, 84, False) + 1.2, 83.5, '34 KYN 016', front=False)
        crest = letter_logo('PK', 84, 130, '#C9A227', '#3A0C10', '#3A2A08'); badge(root, s.xsurf(0, 86), 86, 3.8, draw=crest, tilt=.5)
        exhaust(root, s.xsurf(78, 40, False) - 3, 78, 38, 10, 5.2, al, 16)
        for q in (1, -1):                                                         # tavan rayları
            xs = np.linspace(s.S.X(-28), s.S.X(150), 30); y = 58
            tube('ray', [(x, q * y, s.zsurf(x, y) + (2.8 * min(1, 6 * min(k, 1 - k)))) for x, k in zip(xs, np.linspace(0, 1, 30))], 1.35, mat('#17181A', .3, .35), root)
        cabin(s, root, 262, 160, 72, 82, mat('#B48A5C', 0, .5), mat('#8A6A48', 0, .55))
