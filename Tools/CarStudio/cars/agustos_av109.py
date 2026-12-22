from kit import *

def levha(root, ad, pts, a, b, m, eksen='y'):
    """Çokgeni kalınlaştırıp levha yapar: eksen y ise pts=(x,z), z ise pts=(x,y)."""
    p = np.array(pts, float); q = sum(p[i, 0] * p[(i + 1) % len(p), 1] - p[(i + 1) % len(p), 0] * p[i, 1] for i in range(len(p)))
    if q < 0: p = p[::-1]
    n = len(p); f = (lambda u, v, w: (u, w, v)) if eksen == 'y' else (lambda u, v, w: (u, v, w))
    v = []; t = []
    def yuz(k):
        i = len(v); v.extend(k); t.extend([(i, i + j, i + j + 1) for j in range(1, len(k) - 1)])
    yon = -1 if eksen == 'y' else 1
    yuz([f(*c, a) for c in (p if yon < 0 else p[::-1])]); yuz([f(*c, b) for c in (p[::-1] if yon < 0 else p)])
    for i in range(n):
        c, d = p[i], p[(i + 1) % n]; k = [f(*c, a), f(*d, a), f(*d, b), f(*c, b)]; yuz(k if yon > 0 else k[::-1])
    return mesh(ad, np.array(v), np.array(t), None, m, root)

class Car_(Kit):
    """Ağustos AV109: çift motorlu kırmızı helikopter, beyaz kuşak, üç tekerlekli iniş takımı."""
    H = 150; L = 420; wz = 30; xmid = 250; wheels = []
    bf, pf, br, pr = 0, 2, 0, 2
    k_low, k_gh, k_belt, crown = 16, 6, 2, 0
    paint = dict(color='#C81E28', metal=.1, rough=.3, flake=0)
    olcek = {'yan': 1.08, 'on34': 1.12, 'arka34': 1.12, 'on': 1.42, 'x': 236}
    def __init__(s):
        low = 'M14 93 L22 101 L180 113 Q206 134 238 136 L300 134 Q322 130 330 116 L346 111 Q384 92 406 70 Q421 56 418 48 Q411 38 384 35 L250 32 Q224 35 204 54 Q184 78 166 83 L22 87 Z'
        zk = [32, 48, 72, 96, 114, 134]
        s.setup(low, None, {14: [3, 3, 4, 5, 5, 3], 100: [7, 7, 9, 10, 9, 7], 175: [13, 15, 18, 18, 16, 12], 225: [25, 30, 33, 31, 25, 17], 320: [27, 33, 35, 32, 26, 18], 372: [24, 30, 31, 25, 17, 10], 405: [15, 21, 20, 13, 8, 5], 420: [7, 12, 12, 7, 5, 3]}, zk, None, None, wblur=(8, 4)); s.draw()
    def draw(s):
        m = s.sidemap(); C = '#0B0C10'
        m.add('M10 86 L176 96 Q230 84 300 62 L420 58 L420 51 L300 53 Q222 72 176 86 L10 78 Z', '#F6F1E6', rough=.3); m.add('M10 80 L176 90 Q226 76 300 57 L420 54', color='#D9A93C', stroke=1.6)
        for q in ('M232 74 Q232 70 236 70 L270 68 Q275 68 275 73 L275 100 Q275 105 270 105 L240 104 Q232 103 232 96 Z', 'M283 72 Q283 67 288 67 L322 66 Q327 66 327 71 L327 101 Q327 106 322 106 L288 106 Q283 106 283 101 Z', 'M336 71 Q336 66 341 66 L398 65 Q403 66 400 71 Q386 90 366 101 Q352 108 340 108 Q336 108 336 103 Z'):
            m.add(q, C, rough=.2, stroke=3.0); m.add(q, glass=1)
        for q in ('M279 114 L279 38', 'M331 112 L331 40', 'M226 104 L226 44', 'M226 44 L331 38', 'M236 116 L322 116'): m.add(q, **gap(.8))
        m.add('M372 42 Q388 40 402 46 L396 56 Q382 56 374 53 Z', C, rough=.2, stroke=2); m.add('M372 42 Q388 40 402 46 L396 56 Q382 56 374 53 Z', glass=1)
        m.add('M206 120 L230 122 L230 130 L212 129 Z', '#1C1E24', rough=.5); m.add('M296 120 L318 120 L314 129 L296 130 Z', '#1C1E24', rough=.5)
        m.text(120, 100.5, 8.5, 'TC-SAT', '#F6F1E6', spacing=1)
        f = s.frontmap((332, 332, 60)); g = 'M2 66 L30 67 Q27 96 12 109 L2 111 Z'; f.add(g, C, rough=.2, stroke=3, both=True); f.add(g, glass=1, both=True); f.add('M6 44 L17 44 Q19 54 15 57 L6 57 Z', C, rough=.2, stroke=1.6, both=True); f.add('M6 44 L17 44 Q19 54 15 57 L6 57 Z', glass=1, both=True)
        s.rearmap((60, 60, 90)); s.topmap()
    def dress(s, root):
        kir = mat('#C81E28', 0, .3); kir['boya'] = 1; bey, kara, gri, sari, al = mat('#F6F1E6', 0, .4), mat('#23262E', 0, .5), mat('#4A4E5A', .2, .4), mat('#F0B62E', 0, .4), mat('#C9CED6', 1, .2)
        # kuyruk: dikey yüzgeç, yatay kanat, kuyruk pervanesi
        levha(root, 'yüzgeç', [(8, 92), (30, 101), (14, 160), (-10, 163), (-12, 158)], -2, 2, kir); levha(root, 'yüzgeç tepe', [(16.5, 150), (14, 160.4), (-10.4, 163.4), (-12.4, 158), (-8, 146)], -2.3, 2.3, bey); levha(root, 'alt yüzgeç', [(8, 90), (30, 88), (12, 60), (0, 62)], -1.8, 1.8, kir)
        levha(root, 'kanat', [(66, -42), (84, -40), (90, 0), (84, 40), (66, 42), (62, 0)], 95, 98, kir, 'z')
        for q in (1, -1): levha(root, 'kanat ucu', [(62, 86), (84, 88), (80, 110), (62, 112)], q * 42 - 1, q * 42 + 1, bey)
        prim('göbek arka', 'cyl', (18, -9, 112), (7, 7, 10), gri, root, (math.pi / 2, 0, 0), .6)
        for a in (35, 215): a = math.radians(a); c, d = math.cos(a), math.sin(a); levha(root, 'kuyruk pali', [(18 + c * 5 - d * 3, 112 + d * 5 + c * 3), (18 + c * 34 - d * 3, 112 + d * 34 + c * 3), (18 + c * 34 + d * 3, 112 + d * 34 - c * 3), (18 + c * 5 + d * 3, 112 + d * 5 - c * 3)], -14, -12.6, kara); levha(root, 'pal ucu a', [(18 + c * 29 - d * 3.1, 112 + d * 29 + c * 3.1), (18 + c * 34.4 - d * 3.1, 112 + d * 34.4 + c * 3.1), (18 + c * 34.4 + d * 3.1, 112 + d * 34.4 - c * 3.1), (18 + c * 29 + d * 3.1, 112 + d * 29 - c * 3.1)], -14.2, -12.4, sari)
        # ana pervane
        X, Z = 268, 153; prim('direk', 'cyl', (X, 0, 143), (9, 9, 22), gri, root, bevel=.5); prim('göbek', 'cyl', (X, 0, Z), (24, 24, 5), kara, root, bevel=1); prim('göbek üst', 'sphere', (X, 0, Z + 3), (15, 15, 9), al, root)
        for k in range(4):
            a = math.radians(24 + 90 * k); c, d = math.cos(a), math.sin(a); n = 9; v, t = [], []
            for i in range(n + 1):
                r = 9 + 192 * i / n; z = Z + 1 - 9 * (i / n)**2; w = 2.4 if i == 0 else 5.6
                v += [(X + c * r - d * w, d * r + c * w, z + .8), (X + c * r + d * w, d * r - c * w, z + .8), (X + c * r - d * w, d * r + c * w, z - .8), (X + c * r + d * w, d * r - c * w, z - .8)]
            for i in range(n):
                e = 4 * i
                for q in ((0, 1, 5, 4), (3, 2, 6, 7), (2, 0, 4, 6), (1, 3, 7, 5)): q = [e + j for j in q]; t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
            mesh('pal', np.array(v), np.array(t), None, kara, root); r0, r1, z = 183, 202, Z - 7.6; levha(root, 'pal ucu', [(X + c * r0 - d * 5.7, d * r0 + c * 5.7), (X + c * r1 - d * 6, d * r1 + c * 6), (X + c * r1 + d * 6, d * r1 - c * 6), (X + c * r0 + d * 6, d * r0 - c * 6)], z - .3, z + 1.7, sari, 'z')
        # iniş takımı, egzoz, projektör, anten
        las, jnt = mat('#22232A', 0, .8), mat('#D5D9DE', 1, .2)
        for x, y in ((372, 0), (236, 36), (236, -36)):
            tube('dikme', [(x - 6 * (y == 0), y * .62, 44), (x, y, 10)], 2.4, al, root); prim('lastik', 'cyl', (x, y, 10), (20, 20, 8), las, root, (math.pi / 2, 0, 0), 2); prim('göbek j', 'cyl', (x, y, 10), (10, 10, 8.8), jnt, root, (math.pi / 2, 0, 0), .4)
        for q in (1, -1): tube('egzoz', [(238, q * 17, 124), (218, q * 24, 125)], 5.5, gri, root); prim('egzoz ağzı', 'cyl', (217, q * 24.4, 125), (8.4, 8.4, 1.5), mat('#0C0D11', 0, .8), root, (0, math.pi / 2, q * -.33))
        prim('projektör', 'sphere', (356, 0, 32), (11, 11, 9), mat('#F6F8FC', 0, .2), root); tube('anten', [(300, 0, 130), (292, 0, 146)], .8, kara, root)
