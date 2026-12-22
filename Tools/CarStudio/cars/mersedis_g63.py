from kit import *

class Car_(Kit):
    """Mersedis G 63: kutu gibi arazi aracı, siyah, yuvarlak farlar, dikey çubuklu ızgara, arkada stepne kabı."""
    H = 198
    wz = 39.75; xmid = 220
    bf, pf, br, pr = 7, 3.4, 5, 3.4
    k_low, k_gh, k_belt = 3.4, 5.0, 1.2
    crown, gf, gr, gcrown = 2.0, 7, 3, 2.4
    smooth_low, smooth_gh = 1.0, 1.4
    flare, well = 0, 4.2
    paint = dict(color='#040405', metal=.0, rough=.3, flake=0)
    glass_tint, glass_reflect = '#3A4146', 1.5
    def __init__(s):
        s.S = Rect(88, 289, 1.07, 1.12, 0, .953); d = s.S.d; s.L = s.S.X(357); s.wheels = [(88, 39.75), (377, 39.75)]
        s.F = View(400, [(123, 197), (252, 134), (310, 119), (366, 99), (432, 73), (530, 42)], .363); s.R = View(400, [(110, 197), (287, 137), (414, 94), (444, 80), (470, 70), (520, 45)], .363)
        low = d('M-60 56 L-70 58 L-71 87 L-70.5 138 L-60 140 L224 138 L232 135 Q290 131.5 330 128.5 Q340 127 342 118 L343 76 L342 50 L240 48 L60 48 L-40 50 Z')
        gh = d('M-70.5 130 L-70 192 Q-69 200 -62 203 L-55 207.5 L190 207.5 Q196 207 197 201 L199 196 L225 137 L230 124 Z')
        zk = [40, 55, 70, 90, 110, 122, 134]
        s.setup(low, gh, {0: [86, 87.5, 88, 88, 88, 87.5, 86.5], 200: [86, 87.5, 88, 88, 88, 87.5, 86.5], 445: [84, 86, 86.5, 86.5, 85.5, 84, 81]}, zk, {0: [87, 86, 82, 77.5, 75.5], 300: [87, 86, 82, 77.5, 75.5]}, [118, 132, 160, 188, 200], (6, 1.2))
        s.Wm = 97
        s.hl = circ(68, 98.5, 11); s.engrave('front', s.hl, 3.2, .4, 380)
        s.grl = 'M-52 113 Q0 116 52 113 L50 95 Q48 82 42 79 L-42 79 Q-48 82 -50 95 Z'; s.engrave('front', s.grl, 3, .8, 380, sym=False)
        s.duct = 'M58 67 L88 67 L88 53 Q86 47 80 47 L58 47 Z'; s.engrave('front', s.duct, 3.5, .8, 400); s.engrave('front', 'M-40 64 L40 64 L38 48 L-38 48 Z', 3, .8, 400, sym=False)
        s.tl = 'M66 92.5 L88 92.5 L88 81 Q88 79.5 86 79.5 L66 79.5 Z'; s.engrave('rear', s.tl, .6, .3, 40)
        s.draw()
    def extra(s, x, y, z, f, fine):
        ay = np.abs(y)
        for wx, r in s.wheels:                                                    # geniş çamurluk kaşları
            q = np.hypot(x - wx, (z - s.wz) * .97)
            e = smax(smax(q - (r + 12), ay - 96.5, 2.5), np.maximum(70 - ay, 42 - z), 1.0)
            f = smin(f, e, 1.6)
        xf, xr = s.S.X(349), s.S.X(-75)
        c = 10 * (ay / 96)**4
        f = smin(f, smax(smax(np.abs(x + c - xf) - 9.5, np.abs(z - 56) - 14, 3), ay - 96, 4), 1.0)      # ön tampon
        f = smin(f, smax(smax(np.abs(x - c * .6 - xr) - 7.5, np.abs(z - 69) - 11.5, 3), ay - 95, 4), 1.0)  # arka tampon
        hood = smax(smax(ay - 47, np.abs(z - 124) - 9, 3), np.maximum(x - s.S.X(326), s.S.X(236) - x), 3)
        return f
    def draw(s):
        d, F, R = s.S.d, s.F, s.R; m = s.sidemap(); W = 1.6
        G = ('M-52 190 Q-52 194 -48 194 L23 194 Q27 194 27 190 L27 142 Q27 138 23 138 L-48 138 Q-52 138 -52 142 Z', 'M43 188 Q43 192 47 192 L106 192 Q110 192 110 188 L110 141 Q110 137 106 137 L47 137 Q43 137 43 141 Z', 'M129 188 Q129 192 133 192 L186 192 Q192 192 195 186 L213 146 L210 138 L133 138 Q129 138 129 142 Z')
        for g in G: m.add(d(g), '#17181A', rough=.4, stroke=W * 2.2); m.add(d(g), glass=1); m.add(d(g), '#5A5E63', .9, .3, stroke=.35)
        for g in ('M32 196 L32 52', 'M119.5 196 L119.5 52', 'M222 140 L222 100 Q226 74 240 56', 'M-70 197 L198 198', 'M-70 88 L-46 88', 'M60 88 L232 87'): m.add(d(g), **gap(.9))
        for a, b in ((-62, 27), (60, 115), (148, 218), (240, 334)):
            m.add(d(f'M{a} 106.6 L{b} 106.6 L{b} 112.6 L{a} 112.6 Z'), '#0B0B0C', rough=.45, height=.95); m.add(d(f'M{a + 1} 109.6 L{b - 1} 109.6'), '#B9BDC2', 1, .2, stroke=.7)
        m.add(d('M-62 126 L336 124'), '#000', stroke=.6, rough=.4, height=.35); m.text(s.S.X(238), 104 * .953, 4.2, 'V8', italic=True)
        f = s.frontmap((370, 220, 126)); g = 'M-70 139 Q0 142 70 139 L64 184 Q0 187 -64 184 Z'
        f.add(g, '#0A0A0B', rough=.3, stroke=2.6); f.add(g, glass=1)
        f.add('M-88 116 L-54 114 L-52 78 L-88 76 Z', '#050506', rough=.12, both=False); f.add('M88 116 L54 114 L52 78 L88 76 Z', '#050506', rough=.12)
        f.add(s.hl, '#17191D', .2, .2, both=True); f.add(circ(68, 98.5, 9.6), **LED, stroke=1.4, both=True); f.add('M60.5 98.5 L75.5 98.5', '#2A2D32', .6, .3, stroke=.8, both=True)
        f.add(s.grl, '#050506', rough=.5); f.add(s.grl, '#C9CCD0', 1, .15, stroke=.8); f.add(s.duct, '#050506', rough=.5, both=True)
        for y in (64, 71, 78): f.add(f'M{y} 66 L{y} 48.5', '#1C1E21', .3, .35, stroke=1.6, both=True)
        f.add('M-40 64 L40 64 L38 48 L-38 48 Z', '#050506', rough=.6)
        r = s.rearmap((60, 160, 136)); g = 'M-50 142 L50 142 L50 186 L-50 186 Z'
        r.add(g, '#0A0A0B', rough=.3, stroke=2.6); r.add(g, glass=1); r.add('M-20 193.6 L20 193.6 L20 191.4 L-20 191.4 Z', '#C4121A', emit=1.6, rough=.3)
        r.add('M-64 192 L-64 82 L64 82 L64 192 Z', **gap(.9)); r.add(s.tl, '#2A0508', rough=.12, both=True); r.add('M69 90 L85 90 L85 82.2 L69 82.2 Z', **REDL, stroke=1.7, both=True)
        r.add('M52 74 L86 74 L86 71.4 L52 71.4 Z', '#8A0E10', rough=.2, both=True); r.text(76, 107, 5, 'G 63'); r.text(-76, 107, 4.4, 'V8', italic=True)
        t = s.topmap(); 
        for q in (1, -1): t.add(f'M{s.S.X(236):.1f} {60 * q} L{s.S.X(334):.1f} {56 * q}', color='#000', stroke=1.6, height=.32, h_only=True)
    def dress(s, root):
        blk, ch, al = mat('#040405', 0, .18, coat=1), mat('#D9DCDF', 1, .16), mat('#A9ADB1', 1, .28)
        wheels(s, root, dict(rr=28.6, w=27, kind='vee7', face='#1E1F22', side='#0A0B0C', face_rough=.25, side_metal=.4, caliper='#C8141E', cap='#101114', dish=4))
        X = s.S.X; x = X(204); mirrors(s, root, x, s.ysurf(x, 134) - 5, 138, blk, blk, size=(9, 11, 9.5))
        for q in (1, -1):
            for x in (X(46), X(134)): prim('kol', 'box', (x, q * 90.2, 109), (15, 3.4, 3.4), blk, root, bevel=1.1); prim('kilit', 'cyl', (x + 5, q * 92, 109), (2.6, 2.6, .6), ch, root, (math.pi / 2, 0, 0))
            prim('basamak', 'box', (X(147), q * 89, 42), (190, 17, 4.4), blk, root, bevel=1.2); prim('basamak krom', 'box', (X(147), q * 97.4, 42.5), (186, .6, 1.4), ch, root)
            for x in (X(70), X(84)): prim('egzoz', 'cyl', (x, q * 88, 35.5), (9, 5.6, 18), ch, root, (math.pi / 2, 0, 0), .5); prim('egzoz iç', 'cyl', (x, q * 96.9, 35.5), (7.4, 4.2, .4), mat('#020202', 0, 1), root, (math.pi / 2, 0, 0))
            prim('sinyal', 'box', (X(327), q * 74, 125.5), (20, 10, 5), mat('#E8902A', .1, .2, coat=1), root, bevel=1.8); prim('sinyal2', 'box', (X(333), q * 74, 125.5), (6, 8.6, 3.6), mat('#E08A18', 0, .2), root, bevel=1)
            prim('kanca', 'box', (X(357) + 1.4, q * 44, 57), (2.4, 8, 24), al, root, bevel=.7); prim('kanca2', 'box', (X(-83) + .5, q * 44, 69), (2, 6, 20), al, root, bevel=.6)
            for z in (150, 175): prim('menteşe', 'cyl', (X(221) if z < 160 else X(120), q * 88, z - 40), (2, 2, 7), blk, root)
        prim('karter', 'box', (X(352), 0, 41.5), (8, 126, 4), ch, root, bevel=1)
        for y in range(-42, 43, 6):
            if abs(y) > 9: slat(root, 'dikey', [(s.xsurf(abs(y), z) - 1.0, y, z) for z in np.linspace(80, 113, 8)], 1.0, ch, 1.8)
        s.lens(root, 'front', s.hl, lim=380); s.lens(root, 'rear', s.tl, '#D04048', lim=40)
        for q in (1, -1): prim('mercek', 'sphere', (s.xsurf(68, 98.5) - 3, q * 68, 98.5), (6, 9, 9), mat('#CFDCEA', .3, .06, emit=.8), root)
        lg = letter_logo('M', 116, 141); badge(root, s.xsurf(0, 96) + .2, 96.5, 9, draw=lg); 
        xs = -7.5; zc, yc = 112, 13
        prim('stepne', 'cyl', (X(-71) - 7, yc, zc), (78, 78, 17), blk, root, (0, math.pi / 2, 0), 4.5, 96); prim('stepne2', 'cyl', (X(-71) - 15.6, yc, zc), (62, 62, 1.6), blk, root, (0, math.pi / 2, 0), .7, 96)
        o = badge(root, X(-71) - 16.6, zc, 6.2, front=False, draw=lg); o.location.y = yc * S; bpy.data.objects['amblem altı.001'].location.y = yc * S
        prim('kapı kolu', 'box', (X(-71) - 1.2, -45, 98), (2.6, 20, 5), blk, root, bevel=1)
        plate(root, X(357) + 1.6, 56, '34 G 6363'); plate(root, X(-83) + .2, 69, '34 G 6363', front=False)
        for y0 in (30, -30):
            tube('silecek', [(s.xsurf(abs(y), z) + .9, y, z) for y, z in zip(np.linspace(y0 + 20, y0 - 22, 9), np.linspace(140.5, 145, 9))], .55, mat('#0A0A0B', 0, .5), root)
        cabin(s, root, 250, 160, 92, 76, mat('#5A1218', 0, .5), mat('#17181A', 0, .6), wheel_x=302, floor=52)
