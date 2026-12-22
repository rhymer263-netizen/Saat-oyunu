from kit import *

class Car_(Kit):
    """Renol Klio (2024): 4,05 m hatchback, parlak mavi, gizli arka kapı kolu, dikey gündüz farları."""
    L, H = 404, 142
    wz = 32; xmid = 200
    bf, pf, br, pr = 26, 2.6, 17, 2.6
    k_low, k_gh, k_belt = 6.5, 6.0, 2.5
    paint = dict(color='#0A2FC0', metal=.55, rough=.3, flake=.3)
    glass_tint, glass_reflect = '#2C3338', 1.5
    def __init__(s):
        s.pm = PhotoMap(115, 636, 10, 774, 432, 258.3, 62.5, 83); d = s.pm.d
        s.wheels = [(62.5, 32), (320.8, 32)]
        s.F = View(412, [(80, 141), (178, 99), (254, 84), (314, 65), (412, 44), (518, 18)], [(80, .313), (178, .313), (254, .285), (518, .277)])
        s.R = View(382, [(97, 141), (119, 136), (224, 104), (240, 100), (302, 84), (340, 70), (392, 47), (452, 28), (510, 15)], [(97, .32), (224, .33), (300, .305), (510, .30)])
        F, R = s.F, s.R
        low = d('M26 378 L14 350 L11 318 Q12 292 22 270 L34 242 L50 222 L90 216 L300 230 L530 234 L566 224 L640 238 Q692 247 714 257 Q730 266 738 284 L750 304 Q768 316 773 332 L772 362 Q770 388 756 395 L190 395 L44 381 Z')
        gh = d('M34 246 L72 204 L82 180 L84 170 Q96 164 112 161 L150 153 Q200 148.5 260 148 L340 148 Q382 149 412 157 Q470 174 566 224 L566 258 L34 258 Z')
        zk = [14, 24, 36, 48, 60, 74, 86, 96, 106]
        s.setup(low, gh, {0: [76, 82, 86, 88, 88, 87, 85, 81, 75], 62: [80, 87, 89.5, 90, 90, 89.5, 88, 84, 77], 190: [80, 87.5, 86.5, 86, 88, 89.5, 88.5, 85, 78], 320: [80, 87, 89.5, 90, 89.5, 87.5, 84, 79, 72], 404: [80, 86, 88, 87.5, 86, 82, 76, 70, 64]}, zk,
                {30: [84, 76, 68, 60, 54], 100: [86, 80, 71, 62, 56], 200: [86.5, 81, 72, 63, 57], 300: [84, 78, 68, 59, 53]}, [84, 100, 116, 133, 143])
        s.crease([(6, 92), (60, 90), (130, 86)], 1.5, 3, 9, 30); s.crease([(230, 88), (320, 87), (395, 80)], 1.2, 3, 9, 25); s.crease([(90, 42), (200, 36), (270, 34)], 1.2, 9, 5, 30)
        s.hl = F.d('M94 252 Q152 262 214 286 L220 304 Q168 314 104 314 Q94 290 90 252 Z')
        s.grl = F.d('M196 292 Q300 300 412 284 Q524 300 628 292 L606 366 Q412 382 218 366 Z'); s.low_ = F.d('M172 412 Q412 426 652 412 L636 494 Q412 508 188 494 Z')
        s.vd = F.d('M84 318 L128 330 L124 446 L88 440 Z')
        s.engrave('front', s.hl, 4.5, .4, 350); s.engrave('front', s.grl, 2.5, .7, 360, sym=False); s.engrave('front', s.low_, 5, .8, 350, sym=False); s.vd = d('M733 312 L770 318 L770 374 L740 374 Z'); s.engrave('side', s.vd, 1.6, .7)
        s.tl = R.d('M96 246 Q130 238 238 240 Q246 246 238 256 Q190 272 140 294 Q110 302 98 294 Z'); s.engrave('rear', s.tl, .8, .4, 55)
        s.engrave('rear', R.d('M262 384 Q382 376 502 384 L496 462 Q382 470 268 462 Z'), 2, 2, 60, sym=False); s.engrave('rear', R.d('M84 392 L118 400 L120 452 L90 450 Z'), 2, .8, 40)
        s.draw()
    def draw(s):
        d, F, R = s.pm.d, s.F, s.R; CH = dict(color='#E4E6E8', metal=1, rough=.12)
        m = s.sidemap()
        m.add(d('M126 194 Q148 170 172 164 L300 158 L410 160 Q438 164 460 176 L536 236 L322 233 L294 231 L150 204 Z'), BLK, rough=.15)
        for g in ('M156 192 Q168 172 184 168 L292 163 L294 227 L160 202 Z', 'M326 162 L410 164 Q436 168 456 180 L524 233 L326 230 Z'): m.add(d(g), glass=1)
        for g in ('M122 200 Q140 240 154 280 Q164 322 160 380', 'M318 232 L320 386', 'M540 238 Q546 290 540 388', 'M564 226 Q640 244 714 262'): m.add(d(g), **gap(.85))
        m.add(d('M210 366 L540 379'), **CH, stroke=1.7); m.add(d('M150 384 L720 392 L720 400 L150 400 Z'), '#0B0B0C', rough=.5); m.add(d('M16 350 L52 354 L48 384 L20 384 Z'), '#0B0B0C', rough=.5)
        m.add(s.vd, '#08080A', rough=.4)
        for y in range(321, 372, 8): m.add(d(f'M{742 + (y - 322) * .1} {y} L766 {y + 1}'), '#F4F8FF', 0, .3, 6, stroke=1.3)
        f = s.frontmap((350, 200, 94)); g = 'M-71 98.5 Q0 103 71 98.5 L56 134.5 Q0 139 -56 134.5 Z'
        f.add(g, BLK, rough=.12, stroke=2.4); f.add(g, glass=1)
        f.add(s.hl, '#0A0C11', 0, .12, both=True); f.add(F.d('M110 264 Q160 274 206 293'), '#F4F8FF', 0, .3, 7, stroke=1.3, both=True)
        f.add(s.grl, '#08090B', rough=.35)
        for j, y in enumerate(range(300, 370, 11)):
            for i in range(-9, 10):
                x = 412 + i * 22 + (11 if j % 2 else 0); a = 206 + (y - 292) * .3
                if a + 8 < x < 824 - a - 8 and abs(x - 412) > 36: f.add(F.d(f'M{x - 6} {y} L{x + 6} {y}'), '#C9CCD0', 1, .2, stroke=.9)
        f.add(F.d('M200 296 Q300 304 412 288 Q524 304 624 296'), '#0B0C0E', rough=.15, stroke=2.2)
        f.add(s.low_, '#08090B', rough=.5)
        for y in (430, 450, 470): f.add(F.d(f'M180 {y} Q412 {y + 12} 644 {y}'), '#23252A', rough=.4, stroke=1.0)
        f.add(F.d('M126 257 Q200 274 250 284 Q340 292 412 272 Q484 292 574 284 Q624 274 698 257'), **gap(.8))
        r = s.rearmap((52, 160, 101)); g = R.d('M214 130 Q220 121 238 121 L526 121 Q544 121 550 130 Q572 170 588 222 Q382 231 176 222 Q192 170 214 130 Z')
        r.add(g, BLK, rough=.12, stroke=3.4); r.add(g, glass=1); r.add(R.d('M352 104 L412 104 L412 111 L352 111 Z'), '#C4121A', emit=1, rough=.3)
        r.add(s.tl, '#3A0A10', rough=.12, both=True); r.add(R.d('M104 252 L228 249'), '#FF5030', emit=7, stroke=1.5, both=True); r.add(R.d('M106 266 L198 258'), '#FF2016', emit=5, stroke=1.1, both=True); r.add(R.d('M108 280 L168 270'), '#FF2016', emit=5, stroke=1.1, both=True)
        r.add(R.d('M112 332 Q382 352 652 332'), **gap(.9)); r.add(R.d('M176 226 Q150 280 114 332'), both=True, **gap(.7))
        r.add(R.d('M84 392 L118 400 L120 452 L90 450 Z'), '#07080A', rough=.4, both=True)
        r.add(R.d('M116 476 Q382 492 648 476 L640 530 L124 530 Z'), '#0A0A0C', rough=.4); r.add(R.d('M104 465 L160 471 L160 476 L104 470 Z'), '#B0141B', rough=.2, emit=.2, both=True)
        r.text(0, 74.6, 5.4, 'KLİO', spacing=6)
        t = s.topmap()
        for q in (1, -1): t.add(f'M302 {62 * q} Q345 {50 * q} 376 {24 * q}', color='#000', stroke=1.6, height=.34, h_only=True)
    def dress(s, root):
        blk, body = mat(BLK, 0, .12, coat=1), mat('#0A2FC0', .55, .28, coat=1)
        wheels(s, root, dict(rr=22.2, w=20.5, kind='five', face='#D3D6DA', side='#8D9196', caliper='#2F3134', cap='#1A1B1D', dish=2.6))
        x = s.pm.X(512); mirrors(s, root, x, s.ysurf(x, 98) - 4, 100, blk, blk, size=(9, 10, 7.5))
        x = s.pm.X(368); handles(s, root, (x,), 81.5, body, 20)
        s.lens(root, 'front', s.hl, lim=350); s.lens(root, 'rear', s.tl, '#E06068', lim=55)
        for px in (140, 170): 
            y = F_ = s.F.y(px, 290); z = s.F.z(290); lamp_unit(root, s.xsurf(y, z) - 3.4, y, z, 6, 3, 3, 9, yaw=.5)
        plate(root, s.xsurf(0, 36) + .3, 36, '34 KLO 24'); plate(root, s.xsurf(0, 37, False) + 1.2, 38, '34 KLO 24', front=False)
        logo = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200"><circle cx="100" cy="100" r="100" fill="#0C0D10"/><circle cx="100" cy="100" r="90" fill="none" stroke="#E6E8EA" stroke-width="12"/><text x="103" y="142" font-family="Liberation Sans" font-weight="bold" font-size="120" fill="#fff" text-anchor="middle">R</text></svg>'
        badge(root, s.xsurf(0, 71.5) + .3, 71.5, 7.4, draw=logo, tilt=.1); badge(root, s.xsurf(0, 90, False), 90, 5.6, front=False, draw=logo, tilt=.35)
        fin = lambda a, b, c: smax(ellip(a, b, c, 84, 0, 139, 8, 2.1, 6), a - 91, .5); shape('anten', fin, (72, -4, 132), (96, 4, 148), .35, blk, root, False)
        cabin(s, root, 205, 118, 54, 74, mat('#2A2C30', 0, .7), mat('#18191B', 0, .6), wheel_x=262)
