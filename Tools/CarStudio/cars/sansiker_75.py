from kit import *
from cars.agustos_av109 import levha

class Car_(Kit):
    """Sansiker 75 Flybridge: beyaz yat, tik güverte, üst köprü, sert tente."""
    H = 132; L = 420; wz = 0; xmid = 215; wheels = []
    bf, pf, br, pr = 0, 2, 0, 2
    k_low, k_gh, k_belt, crown, gf, gr, gcrown = 3, 5, 2, 0, 16, 0, 2
    smooth_low, smooth_gh = 1.2, 3
    paint = dict(color='#F2F5F8', metal=0, rough=.3, flake=0)
    olcek = {'yan': 1.06, 'on34': 1.10, 'arka34': 1.10, 'on': 1.05, 'ust': .9}
    def __init__(s):
        low = 'M0 -8 L-2 28 L62 29 Q180 33 262 40 Q350 48 421 58 L424 55 Q406 18 374 -8 Z'
        gh = 'M74 24 L70 78 L250 79 Q276 76 300 62 L338 46 L352 34 L352 24 Z'
        zk = [-8, 6, 20, 36, 48, 58]
        s.setup(low, gh, {0: [44, 48, 50, 51, 51, 51], 150: [44, 50, 52.5, 54, 54, 54], 250: [36, 45, 50, 53.5, 54.5, 55], 310: [24, 34, 42, 48, 51, 52], 360: [10, 19, 28, 37, 42, 45], 400: [1, 5, 11, 19, 25, 29], 424: [0, 0, 1, 3, 5, 8]}, zk, {70: [43, 42.5, 41, 39], 230: [43, 42.5, 40, 37], 290: [36, 35, 31, 26], 330: [25, 23, 19, 16], 352: [14, 12, 10, 8]}, [28, 48, 66, 80], wblur=(5, 2), gblur=(5, 2)); s.draw()
    def draw(s):
        m = s.sidemap(); C = '#16202C'; T = '#C98F5A'
        g = 'M150 11 L258 14 Q276 15 268 21 L262 27 L156 23 Q146 18 150 11 Z'; m.add(g, C, stroke=2.2); m.add(g, glass=1)
        for x in (176, 204, 232): m.add(f'M{x} 10 L{x+5} 28', color='#F2F5F8', stroke=2.4)
        g = 'M288 19 L330 25 L324 32 L286 28 Z'; m.add(g, C, stroke=2); m.add(g, glass=1); g = 'M40 13 L92 14 L88 20 L42 19 Z'; m.add(g, C, stroke=2); m.add(g, glass=1)
        g = 'M84 45 L292 50 L300 55 L272 67 L250 72 L88 70 Z'; m.add(g, C, stroke=2.4); m.add(g, glass=1)
        for x in (128, 172, 216): m.add(f'M{x} 44 L{x+4} 74', color='#F2F5F8', stroke=3.4)
        m.add('M256 48 L236 76', color='#F2F5F8', stroke=4.6); m.add('M0 36 Q180 38 262 46 Q350 54 420 63', color='#9FB2C4', stroke=.1)
        m.add('M-4 24.5 L62 25.5 Q180 29 262 35.6 Q350 43.6 421 53.6', color='#2F4A62', stroke=1.3); m.add('M-10 -10 L440 -10 L440 3.5 L-10 3.5 Z', '#24405C', rough=.5); m.add('M-10 4.6 L440 4.6', color='#D9A93C', stroke=1.2)
        m.text(338, 38.4, 7.4, 'TİK TAK', '#24405C', italic=True, spacing=1)
        f = s.frontmap((236, 236, 60)); g = 'M-34 60 L-31 74 Q0 78 31 74 L34 60 Q0 62 -34 60 Z'; f.add(g, C, stroke=2.4); f.add(g, glass=1); f.add('M-12 59 L-10 78 M12 59 L10 78', color='#F2F5F8', stroke=2)
        r = s.rearmap((90, 90, 60)); r.add('M-50 28.5 L50 28.5 L50 29.5 L-50 29.5 Z', T); r.add('M-34 34 L34 34 L34 72 L-34 72 Z', C, stroke=2.4); r.add('M-34 34 L34 34 L34 72 L-34 72 Z', glass=1); r.add('M-11.5 34 L-11.5 72 M11.5 34 L11.5 72', color='#F2F5F8', stroke=2.4)
        r.add('M-40 6 L-14 6 L-14 23 L-40 23 Z M14 6 L40 6 L40 23 L14 23 Z', color='#9FB2C4', stroke=.8); r.text(0, 14, 9, 'TİK TAK', '#24405C', italic=True, spacing=1); r.text(0, 8, 4.6, 'BODRUM', '#24405C', spacing=1)
        t = s.topmap(); t.add('M3 -48 L74 -48 L74 48 L3 48 Z', T)
        for y in range(-44, 48, 8): t.add(f'M3 {y} L74 {y}', color='#8E5E34', stroke=.8)
        t.add('M74 -52 L250 -53 L330 -46 L330 -40 L250 -46 L74 -46 Z M74 52 L250 53 L330 46 L330 40 L250 46 L74 46 Z', T); t.add('M352 -26 L392 -14 L396 0 L392 14 L352 26 Z', T)
        for y in (-18, -10, -2, 6, 14): t.add(f'M353 {y} L{394-abs(y)*.4} {y}', color='#8E5E34', stroke=.8)
    def dress(s, root):
        bey = mat('#F2F5F8', 0, .3); bey['boya'] = 1; al, tik, min_, koyu, ip = mat('#C6CED8', 1, .2), mat('#C98F5A', 0, .5), mat('#E9D2AE', 0, .6), mat('#26323F', 0, .4), mat('#F6F1E6', 0, .6); cam_ = clear_glass()
        levha(root, 'yüzme platformu', [(-30, -46), (0, -50), (0, 50), (-30, 46), (-34, 0)], 5, 9, bey, 'z'); levha(root, 'platform tik', [(-28, -43), (-1, -46), (-1, 46), (-28, 43), (-31.5, 0)], 9, 9.6, tik, 'z')
        # üst köprü tabanı ve parapeti
        def ova(x0, x1, w0, w1, burun=30, n=14): return [(x0, -w0), (x1 - burun, -w1)] + [(x1 - burun + burun * math.sin(a), -w1 * math.cos(a)) for a in np.linspace(0, math.pi, n)][1:-1] + [(x1 - burun, w1), (x0, w0)]
        levha(root, 'saçak', ova(20, 262, 47, 45, 44), 77, 82.5, bey, 'z'); levha(root, 'köprü tik', ova(24, 236, 40, 37, 34), 82.5, 83, tik, 'z')
        dis, ic = ova(66, 252, 44, 41, 40), ova(66, 244, 39.5, 36, 36); n = len(dis)
        v, t = [], []
        def dort(a, b, c, d): i = len(v); v.extend([a, b, c, d]); t.extend([(i, i + 1, i + 2), (i, i + 2, i + 3)])
        yk = lambda x: 82 + 13 * float(np.clip((x - 66) / 40, .35, 1))
        for i in range(n - 1):
            (a, b), (c, d), (e, g), (k, l) = dis[i], dis[i + 1], ic[i], ic[i + 1]
            dort((a, b, 82), (c, d, 82), (c * .985 + 2, d * .97, yk(c)), (a * .985 + 2, b * .97, yk(a))); dort((k, l, 82), (e, g, 82), (e, g, yk(a)), (k, l, yk(c))); dort((a * .985 + 2, b * .97, yk(a)), (c * .985 + 2, d * .97, yk(c)), (k, l, yk(c)), (e, g, yk(a)))
        mesh('parapet', np.array(v), np.array(t), None, bey, root)
        v, t = [], []                                                              # köprü rüzgârlığı
        for i in range(n - 1):
            (a, b), (c, d) = dis[i], dis[i + 1]
            if a > 190 and c > 190: dort((a * .985 + 1, b * .96, 95), (c * .985 + 1, d * .96, 95), (c * .985 - 11, d * .88, 107), (a * .985 - 11, b * .88, 107)); 
        v0 = len(v); mesh('camlık', np.array(v), np.array(t), None, cam_, root); mesh('camlık iç', np.array(v), np.array([q[::-1] for q in t]), None, cam_, root)
        # sert tente, ayaklar, radar, anten
        levha(root, 'tente', ova(92, 214, 38, 34, 24), 124, 128, bey, 'z'); levha(root, 'tente altı', ova(94, 212, 36, 32, 22), 123, 124, koyu, 'z')
        for q in (1, -1):
            levha(root, 'ayak arka', [(84, 84), (100, 84), (118, 124), (100, 124)], q * 37 - 1.6, q * 37 + 1.6, bey); tube('ayak ön', [(222, q * 33, 95), (196, q * 30, 124)], 1.3, al, root)
        for x, y, r in ((112, 17, 9), (112, -17, 9)): prim('kubbe', 'sphere', (x, y, 128 + r), (r * 2, r * 2, r * 2.2), bey, root); prim('kubbe alt', 'cyl', (x, y, 129), (r * 1.7, r * 1.7, 5), bey, root)
        prim('radar', 'box', (150, 0, 135), (5, 32, 4), bey, root, (0, 0, .5), 1); prim('radar ayak', 'cyl', (150, 0, 130), (7, 7, 8), koyu, root); tube('anten', [(104, 0, 128), (92, 0, 172)], .7, al, root); tube('anten2', [(120, 0, 128), (112, 0, 160)], .6, al, root)
        # oturma, güneşlenme minderleri, kıç bayrağı, korkuluk
        for x, y, w, d in ((96, 0, 30, 56), (150, 24, 60, 16), (150, -24, 60, 16)): prim('minder', 'box', (x, y, 88), (w, d, 10), min_, root, bevel=2)
        prim('dümen masası', 'box', (214, 0, 90), (14, 30, 16), bey, root, bevel=2); prim('minder ön', 'box', (328, 0, 53), (34, 26, 6), min_, root, (0, .28, 0), 2)
        prim('kıç masa', 'box', (40, 0, 42), (22, 40, 2.4), tik, root, bevel=.6); prim('masa ayağı', 'cyl', (40, 0, 36), (5, 5, 12), al, root); prim('kıç minder', 'box', (12, 0, 36), (14, 74, 13), min_, root, bevel=2)
        tube('gönder', [(-1, 0, 29), (-14, 0, 66)], .9, al, root); levha(root, 'bayrak', [(-13.4, 64), (-9.4, 51), (-36, 45), (-41, 58)], -.4, .4, mat('#D8232E', 0, .5))
        for q in (1, -1):
            for e in (1, -1): prim('ay', 'cyl', (-24 , e * .55, 54.8), (7, 7, .3), ip, root, (math.pi / 2, 0, 0)) if q > 0 else prim('ay iç', 'cyl', (-25.6, e * .62, 54.4), (5.4, 5.4, .3), mat('#D8232E', 0, .5), root, (math.pi / 2, 0, 0))
            xs = np.linspace(236, 416, 24); P = [(x, q * (np.interp(x, [236, 250, 310, 360, 400, 416], [53, 53.5, 50.5, 43, 26, 12]) - 2), np.interp(x, [236, 262, 420], [38, 40, 57]) + 15 * min(1, (x - 236) / 26)) for x in xs]; tube('korkuluk', P, .9, al, root); tube('korkuluk2', [(a, b, c - 7) for a, b, c in P[4:]], .6, al, root)
            for a, b, c in P[4::3]: tube('dikme', [(a, b, c), (a, b, c - 16)], .7, al, root)
            tube('yan korkuluk', [(76, q * 52, 44), (236, q * 53, 50)], .8, al, root); [tube('dikme', [(x, q * 52.5, 33 + (x - 76) * .035), (x, q * 52.5, 44.5 + (x - 76) * .037)], .6, al, root) for x in range(84, 240, 24)]
        tube('ırgat', [(404, 0, 56), (404, 0, 62)], 3, al, root)
