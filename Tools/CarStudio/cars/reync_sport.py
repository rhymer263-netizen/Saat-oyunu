from kit import *

class Car_(Kit):
    """Reync Sport: büyük SUV, antrasit metalik, yüzen tavan, ince far ve boydan boya siyah stop bandı."""
    H = 174.5
    wz = 40.5; xmid = 235
    bf, pf, br, pr = 24, 2.7, 16, 2.8
    k_low, k_gh, k_belt = 8.0, 5.0, 1.6
    flare, flare_w = 1.4, 8
    paint = dict(color='#4B4745', metal=.85, rough=.3, flake=.35)
    glass_tint, glass_reflect = '#2E3438', 1.5
    def __init__(s):
        s.S = Rect(98.4, 299.7, 1.2, 1.36); d = s.S.d; s.L = s.S.X(357); s.wheels = [(98.4, 40.5), (398.1, 40.5)]
        s.F = View(390, [(228, 172), (302, 124), (368, 105), (410, 89), (458, 69), (500, 53), (558, 28)], [(228, .52), (302, .49), (368, .452), (558, .452)])
        s.R = View(427, [(228, 173), (322, 136), (342, 128), (366, 118), (457, 89), (512, 71), (520, 66), (558, 42), (566, 34)], [(228, .47), (322, .465), (566, .47)])
        F, R = s.F, s.R
        low = d('M-62 38 L-75 46 L-79.5 60 L-80.5 82 L-81.5 100 Q-81 120 -77 130 L-72 134 L8 133 L112 129 L200 126 L228 126 L248 121 Q300 117 326 111 Q343 105 350.5 95 L355 85 L357 70 L356 45 Q354 30 346 28 L250 28 L50 28 L-40 33 Z')
        gh = d('M-77 128 L-72 138 Q-62 152 -50 160 Q-40 166 -26 168 L0 170 L148 174 Q158 173 166 168 L228 126 L254 117 L254 104 L-77 104 Z')
        zk = [20, 34, 48, 64, 82, 98, 112, 122, 132]
        s.setup(low, gh, {0: [84, 91, 95, 97, 98, 97.5, 95.5, 92, 84], 98: [86, 95, 99, 100, 101, 101, 99.5, 96, 88], 240: [86, 95, 96, 96.5, 98.5, 100, 99.5, 97, 89], 398: [86, 95, 99, 100, 101, 100, 96, 89, 80], 476: [86, 94, 97, 98.5, 98.5, 96, 90, 82, 73]}, zk,
                {20: [92, 86, 78, 70, 64], 110: [94, 90, 81, 72, 66], 240: [95, 91.5, 82, 72.5, 66], 330: [93, 88, 78, 69, 62], 420: [88, 82, 73, 64, 57]}, [110, 124, 144, 164, 176])
        s.crease([(6, 122), (110, 120), (240, 117), (395, 112)], 1.0, 3, 14, 20); s.crease([(150, 50), (240, 47), (340, 47)], 1.0, 9, 6, 30)
        s.hl = F.d('M184 366 Q228 370 264 376 L266 404 Q232 410 198 410 Q184 398 184 366 Z'); s.grl = F.d('M262 380 L390 380 L390 424 L270 424 Q260 408 262 380 Z')
        s.intk = F.d('M246 460 L390 458 L390 500 L272 498 Q252 480 246 460 Z'); s.duct = F.d('M168 456 L228 464 L238 520 L188 528 Q168 492 168 456 Z')
        s.engrave('front', s.hl, 4, .4, 440); s.engrave('front', s.grl, 2.8, .6, 450); s.engrave('front', s.intk, 4.5, .8, 440); s.engrave('front', s.duct, 4, .9, 440)
        s.band = R.d('M214 342 Q427 336 640 342 L638 366 Q427 362 216 366 Z'); s.engrave('rear', s.band, .8, .4, 40, sym=False)
        s.tl = R.d('M214 344 L302 342 L302 364 L216 366 Z')
        s.engrave('rear', R.d('M290 456 L564 456 Q556 490 546 514 L308 514 Q298 490 290 456 Z'), 1.8, 1.5, 60, sym=False)
        s.draw()
    def draw(s):
        d, F, R = s.S.d, s.F, s.R
        m = s.sidemap()
        m.add(d('M-73 135 Q-62 152 -46 163 Q-34 167.5 -18 168 L150 173 Q158 172 166 167.5 L222 127 L112 128.5 L8 131.5 Z'), BLK, rough=.12)
        for g in ('M-66 138 Q-57 152 -42 160 L-20 164 L26 166.5 L7 134.5 Z', 'M17 134 L38 167 L102 169 L103.5 132 Z', 'M112.5 131.5 L112 169.5 L148 170 Q156 169 163 165 L212 130 Z'): m.add(d(g), glass=1)
        for g in ('M8 131 Q14 110 0 92', 'M108 130 L110 36', 'M228 125 Q233 80 226 36', 'M230 123 Q296 117 346 101', 'M8 131 Q22 90 56 42'): m.add(d(g), **gap(.85))
        m.add(d('M40 22 L262 22 L258 40 L44 39.5 Z'), '#0B0B0D', rough=.4); m.add(d('M46 41 L256 41.5'), **CHR, stroke=.9)
        m.add(d('M236 98 L264 104 L267 101.5 L244 95.5 Z'), BLK, rough=.15, height=.3); m.add(d('M-100 44 L-62 38 L-40 35 L-40 44 L-62 46 L-100 54 Z'), '#0E0F11', rough=.35)
        m.add(d('M330 22 L352 22 L352 42 L332 41 Z'), '#0B0B0D', rough=.4)
        f = s.frontmap((440, 230, 116)); g = 'M-76 127 Q0 132 76 127 L62 165 Q0 169.5 -62 165 Z'
        f.add(g, BLK, rough=.12, stroke=2.6); f.add(g, glass=1)
        f.add(s.hl, '#0B0D12', 0, .12, both=True); f.add(F.d('M190 372 Q228 374 258 380'), **LED, stroke=1.2, both=True)
        f.add(s.grl, '#0A0B0D', rough=.35, both=True); f.add(F.d('M262 380 L518 380 Q522 408 510 424 L270 424 Q258 408 262 380 Z'), **CHR, stroke=1.0)
        for j, y in enumerate((388, 397, 406, 415)):
            for i in range(-9, 10):
                x = 390 + i * 13 + (6 if j % 2 else 0)
                if 272 < x < 508: f.add(F.d(f'M{x - 4.6} {y} L{x + 4.6} {y}'), '#8E9298', 1, .3, stroke=1.3)
        f.add(s.intk, '#08090B', rough=.5, both=True); f.add(s.duct, '#08090B', rough=.45, both=True); f.add(F.d('M228 462 L250 459 L262 480 L236 486 Z'), '#08090B', rough=.4, both=True)
        for y in (470, 482, 492): f.add(F.d(f'M262 {y} L518 {y}'), '#1D1F23', rough=.4, stroke=1.4)
        f.add(F.d('M180 494 L232 488'), '#B9BDC2', 1, .2, stroke=1.4, both=True); f.add(F.d('M236 536 L544 536 L534 566 L246 566 Z'), '#0A0B0D', rough=.4)
        f.text(0, 109.5, 5.6, 'REYNC SPORT', spacing=5.5); f.add(F.d('M196 362 Q290 374 390 374 Q490 374 584 362'), **gap(.7))
        r = s.rearmap((45, 170, 132)); g = 'M-76 139 Q0 136 76 139 L64 162 Q0 166 -64 162 Z'
        r.add(g, BLK, rough=.12, stroke=3); r.add(g, glass=1); r.add('M-22 169 L22 169 L22 167.6 L-22 167.6 Z', '#C4121A', emit=1, rough=.3)
        r.add(s.band, '#08090A', rough=.1); r.add(s.tl, '#4A0A0E', rough=.12, both=True)
        for q in ('M216 349 L298 347.5', 'M217 359 L298 358'): r.add(R.d(q), **REDL, stroke=1.6, both=True)
        r.text(0, 120.6, 6.4, 'REYNC SPORT', spacing=4.4)
        r.add(R.d('M290 456 L564 456 Q556 490 546 514 L308 514 Q298 490 290 456 Z'), '#0E0F12', rough=.4)
        r.add(R.d('M224 366 Q236 430 292 446 L562 446 Q618 430 630 366'), **gap(.9)); r.add(R.d('M222 484 L280 490 L279 496 L224 491 Z'), '#B0141B', rough=.2, emit=.25, both=True)
        r.add(R.d('M210 524 Q427 534 644 524 L640 600 L214 600 Z'), '#0B0C0E', rough=.35); r.add(R.d('M262 532 Q427 541 592 532'), **CHR, stroke=1.2)
        t = s.topmap(); t.add('M120 56 L252 56 Q256 0 252 -56 L120 -56 Q116 0 120 56 Z', '#060607', rough=.06)
        for q in (1, -1): t.add(f'M345 {66 * q} Q400 {62 * q} 455 {48 * q}', color='#000', stroke=1.6, height=.36, h_only=True)
    def extra(s, x, y, z, f, fine): return smin(f, capsule(x, np.abs(y), z, (54, 0, 168), (60, 56, 165), 2.2), 5)
    def dress(s, root):
        F, R = s.F, s.R; blk, body, al = mat(BLK, 0, .15, coat=1), mat('#4B4745', .85, .28, coat=1), mat('#D9DCDF', 1, .16)
        wheels(s, root, dict(rr=30, w=28, kind='twin5', face='#D3D6DA', side='#1A1B1E', caliper='#2A2C30', cap='#101114', dish=3.4))
        x = s.S.X(190); mirrors(s, root, x, s.ysurf(x, 118) - 5, 128, blk, blk, size=(12, 12, 9))
        handles(s, root, (s.S.X(30), s.S.X(136)), 113.5, body, 24, True)
        s.lens(root, 'front', s.hl, lim=440); s.lens(root, 'rear', s.tl, '#D04048', lim=40)
        for px in (212, 238): y, z = F.y(px, 392), F.z(393); lamp_unit(root, s.xsurf(y, z) - 3, y, z, 7.5, 4, 3, 10, yaw=.4)
        plate(root, s.xsurf(0, 46) + .5, 46, '34 RYS 923'); plate(root, s.xsurf(0, 80, False) + 1.3, 80, '34 RYS 923', front=False)
        cabin(s, root, 262, 160, 78, 84, mat('#1C1D20', 0, .5), mat('#17181A', 0, .6))
