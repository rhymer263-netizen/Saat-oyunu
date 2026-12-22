"""Araba tanımlarını kısaltan ortak işler."""
from car import *
from parts import *
NUM = re.compile(r'(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)')

class View:
    """Ön / arka fotoğraf pikseli -> (y, z) cm; derinlik farkı için ölçek yüksekliğe göre değişir."""
    def __init__(s, cx, zt, kt):
        s.cx = cx; a = np.array(sorted(zt), float); s.zp, s.zv = a[:, 0], a[:, 1]
        k = np.array(sorted(kt), float) if isinstance(kt, (list, tuple)) else np.array([[0, kt], [1000, kt]]); s.kp, s.kv = k[:, 0], k[:, 1]
    def z(s, py):
        if py < s.zp[0]: return s.zv[0] + (py - s.zp[0]) * (s.zv[1] - s.zv[0]) / (s.zp[1] - s.zp[0])
        if py > s.zp[-1]: return s.zv[-1] + (py - s.zp[-1]) * (s.zv[-1] - s.zv[-2]) / (s.zp[-1] - s.zp[-2])
        return float(np.interp(py, s.zp, s.zv))
    def k(s, py): return float(np.interp(py, s.kp, s.kv))
    def y(s, px, py=None): return (s.cx - px) * s.k(py if py is not None else s.kp[-1])
    def d(s, t): return NUM.sub(lambda m: '%.2f %.2f' % ((s.cx - float(m[1])) * s.k(float(m[2])), s.z(float(m[2]))), t)

class Side:
    """Düz ölçekli yan çizim pikseli -> cm."""
    def __init__(s, x0, k, gy): s.x0, s.k_, s.gy = x0, k, gy
    def X(s, x): return (x - s.x0) / s.k_
    def Z(s, y): return (s.gy - y) / s.k_
    def d(s, t): return NUM.sub(lambda m: '%.2f %.2f' % (s.X(float(m[1])), s.Z(float(m[2]))), t)

GAP = dict(color='#030304', rough=.8, stroke=.8, height=.05)
def gap(w=.8, h=.05): return {**GAP, 'stroke': w, 'height': h}
BLK = '#060607'

def poly_d(p): return 'M' + ' L'.join('%.2f %.2f' % tuple(q) for q in p) + ' Z'
def inset(d, sx, sy): p = resample(path(d), .4) if isinstance(d, str) else d; c = (p.max(0) + p.min(0)) / 2; return (p - c) * [sx, sy] + c

class Kit(Car):
    ppc = 8
    glass_tint, glass_reflect = '#4A555C', 1.5
    lamp_lim, tail_lim = None, None
    def sidemap(s): m = Map(-10, s.L + 10, 0, s.H + 12, 8); s.maps['side'] = (m, None); return m
    def frontmap(s, lim=None): m = Map(-115, 115, 0, s.H + 12, 9); s.maps['front'] = (m, lim or s.xmid); return m
    def rearmap(s, lim=None): m = Map(-115, 115, 0, s.H + 12, 9); s.maps['rear'] = (m, lim or s.xmid - 60); return m
    def topmap(s): m = Map(-10, s.L + 10, -110, 110, 6); s.maps['top'] = (m, None); return m
    def lens(s, root, view, d, tint='#F2F6FA', reflect=1.0, off=0.0, lim=None, sym=True):
        for q in ([d] if isinstance(d, (str, np.ndarray)) else d):
            v, t, n = s.patch(view, q, off, lim, sym=sym); mesh('lens', v, t, n, clear_glass(tint, reflect), root)
    def bars(s, root, zs, half, m, w=1.0, d=1.6, back=1.2, front=True, y0=None):
        """Yatay ızgara çubukları (yüzeyden back cm içeride)."""
        for z in zs:
            h = half(z) if callable(half) else half
            for a, b in ([(-h, h)] if y0 is None else [(-h, -y0), (y0, h)]):
                ys = np.linspace(a, b, 25); q = 1 if front else -1
                slat(root, 'yatay', [(s.xsurf(abs(y), z, front) - q * back, y, z) for y in ys], w, m, d)
    def vbars(s, root, ys, z0, z1, m, w=.8, d=1.6, back=1.1):
        for y in ys:
            a, b = (z0(abs(y)) if callable(z0) else z0), (z1(abs(y)) if callable(z1) else z1)
            slat(root, 'dikey', [(s.xsurf(abs(y), z) - back, y, z) for z in np.linspace(a, b, 9)], w, m, d)

class Rect:
    """Kırpılmış yan çizim: x arka tekere göre cm, uçlar fr/ff ile, h0 üstü hs ile ölçekli."""
    def __init__(s, rear, wb, fr=1, ff=1, h0=0, hs=1): s.rear, s.wb, s.fr, s.ff, s.h0, s.hs = rear, wb, fr, ff, h0, hs
    def X(s, x): return s.rear + (x * s.fr if x < 0 else x if x <= s.wb else s.wb + (x - s.wb) * s.ff)
    def Z(s, y): return y if y <= s.h0 else s.h0 + (y - s.h0) * s.hs
    def d(s, t): return NUM.sub(lambda m: '%.2f %.2f' % (s.X(float(m[1])), s.Z(float(m[2]))), t)

def letter_logo(txt, size=120, y=142, fill='#0C0D10', ink='#fff', ring='#E6E8EA', fam='Liberation Sans', extra=''):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200"><circle cx="100" cy="100" r="100" fill="{fill}"/><circle cx="100" cy="100" r="90" fill="none" stroke="{ring}" stroke-width="12"/>{extra}'
            f'<text x="100" y="{y}" font-family="{fam}" font-weight="bold" font-size="{size}" fill="{ink}" text-anchor="middle">{txt}</text></svg>')
CHR = dict(color='#E4E6E8', metal=1, rough=.12)
LED = dict(color='#F4F8FF', metal=0, rough=.3, emit=7)
REDL = dict(color='#FF2016', metal=0, rough=.3, emit=6)
def circ(y, z, r, n=48): return 'M' + ' L'.join('%.2f %.2f' % (y + r * math.cos(a), z + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)) + ' Z'
def both(z): return (z, -z)
