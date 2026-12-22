from kit import *

class Car_(Kit):
    """Tofuş Şahin 1.6 (2001): köşeli sedan, bordo, siyah plastik tamponlar, 13 inç altı kollu jant."""
    L, H = 419.5, 141
    wz = 28.4; wheels = [(99.7, 28.4), (344.6, 28.4)]; xmid = 215
    bf, pf, br, pr = 9, 3.2, 8, 3.2
    k_low, k_gh, k_belt = 3.2, 4.0, 1.2
    crown, gf, gr, gcrown = 2.5, 10, 10, 3.0
    smooth_low, smooth_gh = 1.2, 1.6
    flare, flare_w, well = 1.0, 4.0, 3.6
    paint = dict(color='#6C0B17', metal=.35, rough=.35, flake=.15)
    glass_tint, glass_reflect = '#8A979C', 1.4
    def __init__(s):
        s.S = Side(64, 405 / 244.8, 380); d = s.S.d
        s.F = View(377, [(28, 139), (136, 98), (150, 97), (242, 76.5), (292, 54), (396, 26)], [(28, .43), (148, .44), (242, .362), (400, .36)])
        s.R = View(383, [(55, 139), (148, 102), (182, 97), (249, 76), (302, 55), (320, 54), (392, 30)], [(55, .42), (148, .43), (182, .36), (400, .345)])
        low = d('M65 292 L73 289 L74 262 L77 232 Q79 222 90 220 L182 213 L250 218 L300 232 L500 232 L540 219 L566 219 L728 250 Q745 253 747 262 L750 290 L757 294 L758 330 L745 336 L200 336 L192 327 L76 327 L65 320 Z')
        gh = d('M184 214 L262 152 Q266 148 276 147 L462 147 Q472 147 476 153 L528 216 L528 250 L184 250 Z')
        zk = [16, 28, 45, 60, 74, 84, 92, 102]
        mid = [74, 78.5, 80.5, 81, 80, 78, 74, 68]
        s.setup(low, gh, {0: [73, 77, 78, 78.5, 77.5, 75.5, 72, 66], 80: mid, 330: mid, 420: [73, 77, 78, 78, 77, 74.5, 71, 66]}, zk,
                {100: [73, 71.5, 64, 56, 53], 200: [75, 73.5, 65.5, 57.5, 54.5], 300: [75, 73.5, 65, 57, 54]}, [80, 90, 112, 134, 142], (6, 1.6))
        s.crease([(5, 88.5), (200, 86.5), (415, 77)], .7, 3, 6, 6)
        bump = [d('M50 289 L192 289 Q194 289 194 292 L195 324 Q195 328 191 328 L50 328 Z'), d('M682 290 L775 292 L775 336 L688 336 Q684 335 683 331 Z')]
        s.bump = bump
        s.raise_('side', bump, 1.6, .8); s.raise_('side', d('M194 297 L682 297 L682 306 L194 306 Z'), .8, .5)
        F, R = s.F, s.R
        s.hl = F.d('M177 246 L268 246 L268 290 L177 290 Z'); s.cor = F.d('M130 246 L174 246 L174 290 L130 291 Z')
        s.grl = F.d('M274 256 L362 256 L362 284 L274 284 Z')
        s.fog = F.d('M200 339 L254 339 L254 367 L200 367 Z')
        s.engrave('front', s.hl, 4.5, .35, 385); s.engrave('front', s.grl, 2.2, .4, 380)
        s.engrave('front', s.fog, 3, .4, 380); s.engrave('front', F.d('M226 372 L528 372 L528 382 L226 382 Z'), 3, .4, 380, sym=False)
        s.engrave('rear', R.d('M290 250 L476 250 L476 303 L290 303 Z'), 1.6, .5, 40, sym=False)
        s.tl = R.d('M145 251 L287 251 L287 300 L145 300 Z')
        s.engrave('rear', s.tl, .8, .35, 13)
        s.draw()
    def draw(s):
        d, F, R = s.S.d, s.F, s.R
        m = s.sidemap()
        for g in ('M244 236 L279 170 Q283 165 292 165 L378 166 L378 237 Z', 'M392 237 L392 166 L470 165 Q478 165 482 172 L540 236 Z'):
            m.add(d(g), '#0A0A0B', rough=.4, stroke=2.6); m.add(d(g), glass=1)
        m.add(d('M301 166 L301 237'), '#0A0A0B', rough=.4, stroke=1.6)
        for g in ('M232 326 L232 240 L240 232 L276 168 Q280 160 292 159', 'M385 326 L385 160', 'M552 326 L552 238 L546 232 L484 166'): m.add(d(g), **gap(.9))
        for g in s.bump + [d('M150 297 L700 297 L700 306 L150 306 Z')]: m.add(g, '#1B1C1E', rough=.55)
        m.add(d('M196 326 L684 326 L684 345 L196 345 Z'), '#161718', rough=.6)
        for g in ('M50 300 L194 300', 'M684 301 L775 302'): m.add(d(g), **gap(.6))
        m.add(d('M733 256 L752 256 L752 291 L733 290 Z'), '#C8D0D6', 0, .2); m.add(d('M733 281 L752 281 L752 291 L733 290 Z'), '#E08A18', rough=.25)
        f = s.frontmap((398, 215, 97))
        f.add('M-66 101.5 Q0 104 66 101.5 L48.5 134.5 Q0 137.5 -48.5 134.5 Z', '#0A0A0B', rough=.4, stroke=2.4)
        f.add('M-66 101.5 Q0 104 66 101.5 L48.5 134.5 Q0 137.5 -48.5 134.5 Z', glass=1)
        f.add(F.d('M150 293 L604 293 L604 420 L150 420 Z'), '#1B1C1E', rough=.55)
        f.add(F.d('M150 301 L604 301'), **gap(.6))
        f.add(F.d('M160 241.5 L594 241.5'), **gap(.9))
        f.add(s.hl, '#DDE2E6', .7, .22, both=True); f.add(s.cor, '#D5DBE0', .2, .2, both=True)
        f.add(F.d('M130 278 L174 278 L174 291 L130 291 Z'), '#E08A18', rough=.25, both=True)
        f.add(s.grl, '#08080A', rough=.6, both=True)
        for y in range(260, 284, 5): f.add(F.d(f'M275 {y} L361 {y}'), '#2A2C30', rough=.5, stroke=.35, both=True, height=.6)
        for x in range(278, 361, 6): f.add(F.d(f'M{x} 257 L{x} 283'), '#2A2C30', rough=.5, stroke=.3, both=True, height=.6)
        f.add(s.fog, '#0B0B0C', rough=.5, both=True); f.add(F.d('M226 372 L528 372 L528 382 L226 382 Z'), '#050506', rough=.6)
        for y in range(344, 367, 6): f.add(F.d(f'M202 {y} L252 {y}'), '#26282B', rough=.5, stroke=.7, both=True)
        r = s.rearmap((15, 200, 98))
        r.add('M-67 104.5 Q0 103 67 104.5 L48.5 134.5 Q0 137.5 -48.5 134.5 Z', '#0A0A0B', rough=.4, stroke=2.4)
        r.add('M-67 104.5 Q0 103 67 104.5 L48.5 134.5 Q0 137.5 -48.5 134.5 Z', glass=1)
        r.add(R.d('M120 249 L646 249 L646 302 L120 302 Z'), '#0B0C0D', rough=.35)
        for q, c, e in (('M120 252 L174 252 L174 299 L120 299 Z', '#3B1418', 0), ('M178 252 L207 252 L207 299 L178 299 Z', '#C4121A', .5), ('M211 252 L247 252 L247 270 L211 270 Z', '#C4121A', .5),
                        ('M211 273 L247 273 L247 299 L211 299 Z', '#3B1418', 0), ('M218 278 L240 278 L240 294 L218 294 Z', '#B9BEC2', 0), ('M251 252 L286 252 L286 299 L251 299 Z', '#C4121A', .5)):
            r.add(R.d(q), c, rough=.2, emit=e, both=True)
        for y in range(258, 298, 6): r.add(R.d(f'M146 {y} L286 {y}'), '#200404', rough=.3, stroke=.25, op=.5, both=True)
        r.add(R.d('M120 318 L646 318 L646 420 L120 420 Z'), '#1B1C1E', rough=.55); r.add(R.d('M130 328 L636 328'), **gap(.6))
        r.add(R.d('M168 184 L166 248'), both=True, **gap(.8)); r.add(R.d('M168 183 L598 183'), **gap(.8)); r.add(R.d('M150 311 L616 311'), **gap(.5))
        r.text(38, 88.5, 5.2, 'ŞAHİN', italic=True)
        t = s.topmap()
        t.add('M302 70 L392 68', both=False, **gap(.8)); t.add('M302 -70 L392 -68', **gap(.8)); t.add('M294 71 L294 -71', '#120406', rough=.7, stroke=3.2)
        t.add('M70 64 L10 66', **gap(.8)); t.add('M70 -64 L10 -66', **gap(.8))
    def dress(s, root):
        F, R = s.F, s.R
        blk, body = mat('#151617', 0, .5), mat('#6C0B17', .35, .32, coat=1)
        wheels(s, root, dict(rr=18.2, w=17, kind='six', face='#CDD1D6', side='#B9BDC2', face_rough=.32, side_rough=.4, side_metal=.8, dish=2.2, caliper='#3A3C3F', cap='#1A1B1D'))
        mirrors(s, root, 283, s.ysurf(283, 93) - 3, 97, body, blk, size=(7.5, 8, 6))
        handles(s, root, (112, 203), 80.5, blk, 17, h=3)
        s.lens(root, 'front', s.hl, lim=380); s.lens(root, 'rear', s.tl, '#F6E9E9', lim=13)
        for y in (F.y(222, 260),):
            for q in (1, -1): prim('ampul', 'sphere', (s.xsurf(y, 66) - 3.2, q * y, 66), (4.5, 7, 7), mat('#F2F5F8', 0, .15, emit=.7), root)
        for q in (1, -1): prim('sis', 'box', (s.xsurf(54, 38) - 1.8, q * F.y(227, 350), 38.3), (1, 15, 6), mat('#DDE2E6', .8, .15), root, bevel=.4)
        plate(root, s.xsurf(0, 43) + .4, 43.5, '16 KD 1997'); plate(root, s.xsurf(0, 65, False) + 1.1, 65.5, '16 KD 1997', front=False)
        g = 'viewBox="0 0 200 200" width="200" height="200"'
        logo = f'<svg xmlns="http://www.w3.org/2000/svg" {g}><circle cx="100" cy="100" r="100" fill="#D8DADD"/><circle cx="100" cy="100" r="84" fill="#5D7590"/><text x="100" y="146" font-family="Liberation Serif" font-weight="bold" font-size="128" fill="#E6ECF2" text-anchor="middle">T</text></svg>'
        badge(root, s.xsurf(0, 65), 65, 4.2, draw=logo); badge(root, s.xsurf(0, 90, False), 90, 4.4, front=False, draw=logo)
        for y0 in (28, -26):                                                    # silecekler
            pts = [(s.xsurf(abs(y), z) + .9, y, z) for y, z in zip(np.linspace(y0 + 16, y0 - 22, 9), np.linspace(100.8, 105.5, 9))]
            tube('silecek', pts, .55, blk, root)
        exhaust(root, 1, 52, 26, 2.2, 2.2, mat('#6A6C70', 1, .4), 40, one=1)
        cabin(s, root, 215, 130, 50, 66, mat('#777B80', 0, .8), mat('#2A2C2F', 0, .7), wheel_x=268)
