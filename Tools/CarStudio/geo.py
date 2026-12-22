"""Araba gövdesi: işaretli uzaklık alanından (SDF) yüzey. Birim cm; x arkadan öne, y sola, z yukarı."""
import re, math
import numpy as np
from scipy.ndimage import map_coordinates, gaussian_filter, gaussian_filter1d, spline_filter
from scipy.interpolate import PchipInterpolator
from skimage.measure import marching_cubes
import numba as nb

# ------------------------------------------------------------------ 2B yollar

def path(d, step=0.6):
    """SVG yolu (M L Q C Z, mutlak) -> nokta listesi."""
    tok = re.findall(r'[MLQCZ]|-?\d+(?:\.\d+)?', d)
    pts, i, cur, cmd = [], 0, None, None
    def num():
        nonlocal i
        v = float(tok[i]); i += 1
        return v
    while i < len(tok):
        if tok[i].isalpha():
            cmd = tok[i]; i += 1
            if cmd == 'Z': break
        if cmd == 'M':
            cur = (num(), num()); pts.append(cur); cmd = 'L'
        elif cmd == 'L':
            cur = (num(), num()); pts.append(cur)
        elif cmd == 'Q':
            a = (num(), num()); b = (num(), num())
            n = max(4, int(math.hypot(b[0] - cur[0], b[1] - cur[1]) / step))
            for k in range(1, n + 1):
                t = k / n; u = 1 - t
                pts.append((u * u * cur[0] + 2 * u * t * a[0] + t * t * b[0], u * u * cur[1] + 2 * u * t * a[1] + t * t * b[1]))
            cur = b
        elif cmd == 'C':
            a = (num(), num()); c = (num(), num()); b = (num(), num())
            n = max(6, int(math.hypot(b[0] - cur[0], b[1] - cur[1]) / step))
            for k in range(1, n + 1):
                t = k / n; u = 1 - t
                pts.append(tuple(u**3 * cur[j] + 3 * u * u * t * a[j] + 3 * u * t * t * c[j] + t**3 * b[j] for j in (0, 1)))
            cur = b
    return np.array(pts, float)

def resample(p, step=0.5, closed=True):
    q = np.vstack([p, p[:1]]) if closed else p
    seg = np.hypot(*np.diff(q, axis=0).T)
    keep = np.r_[True, seg > 1e-6]
    q = q[keep]
    s = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]
    n = max(8, int(s[-1] / step))
    t = np.linspace(0, s[-1], n, endpoint=not closed)
    return np.c_[np.interp(t, s, q[:, 0]), np.interp(t, s, q[:, 1])]

def smooth(p, sigma, step=0.5, closed=True):
    """Köşeleri sigma cm kadar yumuşatır."""
    q = resample(p, step, closed)
    if sigma <= 0: return q
    m = 'wrap' if closed else 'nearest'
    return np.c_[gaussian_filter1d(q[:, 0], sigma / step, mode=m), gaussian_filter1d(q[:, 1], sigma / step, mode=m)]

@nb.njit(parallel=True, fastmath=True, cache=True)
def _sdf(poly, xs, ys, out):
    n = len(poly)
    for i in nb.prange(len(xs)):
        for j in range(len(ys)):
            x, y = xs[i], ys[j]
            best, inside = 1e18, False
            k = n - 1
            for m in range(n):
                ax, ay, bx, by = poly[k, 0], poly[k, 1], poly[m, 0], poly[m, 1]
                dx, dy = bx - ax, by - ay
                L = dx * dx + dy * dy
                t = 0.0 if L == 0 else min(1.0, max(0.0, ((x - ax) * dx + (y - ay) * dy) / L))
                qx, qy = x - ax - t * dx, y - ay - t * dy
                d = qx * qx + qy * qy
                if d < best: best = d
                if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax: inside = not inside
                k = m
            d = math.sqrt(best)
            out[i, j] = -d if inside else d

class Field:
    """Düzgün ızgarada 2B alan; noktalarda doğrusal (hızlı) ya da kübik (pürüzsüz) okunur."""
    def __init__(self, a, x0, y0, h):
        self.a, self.x0, self.y0, self.h = a.astype(np.float32), x0, y0, h
        self.c = spline_filter(a.astype(np.float64), 3).astype(np.float32)
    def __call__(self, x, y, fine=False):
        c = np.stack([(x - self.x0) / self.h, (y - self.y0) / self.h])
        if fine: return map_coordinates(self.c, c, order=3, mode='nearest', prefilter=False)
        return map_coordinates(self.a, c, order=1, mode='nearest')

def poly_field(polys, x0, x1, y0, y1, h=0.4, blur=0.0):
    """Bir ya da birden çok çokgenin (birleşim) uzaklık alanı."""
    if isinstance(polys, np.ndarray): polys = [polys]
    xs, ys = np.arange(x0, x1 + h, h), np.arange(y0, y1 + h, h)
    best = None
    for p in polys:
        o = np.empty((len(xs), len(ys)))
        _sdf(np.ascontiguousarray(p), xs, ys, o)
        best = o if best is None else np.minimum(best, o)
    if blur > 0: best = gaussian_filter(best, blur / h, mode='nearest')
    return Field(best, x0, y0, h)

def width_field(stations, knots, x0, x1, z0, z1, h=0.5, blur=(5, 2.5)):
    """Yarı genişlik yüzeyi: stations {x: [her z düğümünde yarı genişlik]}."""
    xs, zs = np.arange(x0, x1 + h, h), np.arange(z0, z1 + h, h)
    sx = sorted(stations)
    rows = np.stack([PchipInterpolator(knots, stations[s], extrapolate=False)(np.clip(zs, knots[0], knots[-1])) for s in sx])
    a = PchipInterpolator(sx, rows, axis=0)(np.clip(xs, sx[0], sx[-1]))
    a = gaussian_filter(a, (blur[0] / h, blur[1] / h), mode='nearest')
    return Field(a, x0, z0, h)

# ------------------------------------------------------------------ SDF yardımcıları

def smax(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0.0) / np.maximum(k, 1e-6)
    return np.maximum(a, b) + h * h * h * k * (1 / 6)

def smin(a, b, k): return -smax(-a, -b, k)

def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def box(x, y, z, cx, cy, cz, hx, hy, hz, r=1.0):
    qx, qy, qz = np.abs(x - cx) - hx + r, np.abs(y - cy) - hy + r, np.abs(z - cz) - hz + r
    return np.sqrt(np.maximum(qx, 0)**2 + np.maximum(qy, 0)**2 + np.maximum(qz, 0)**2) + np.minimum(np.maximum(qx, np.maximum(qy, qz)), 0) - r

def ellip(x, y, z, cx, cy, cz, rx, ry, rz, p=2.0):
    q = (np.abs((x - cx) / rx)**p + np.abs((y - cy) / ry)**p + np.abs((z - cz) / rz)**p)**(1 / p)
    return (q - 1) * min(rx, ry, rz)

def capsule(x, y, z, a, b, ra, rb=None):
    rb = ra if rb is None else rb
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1] + (z - a[2]) * d[2]) / (d @ d), 0, 1)
    return np.sqrt((x - a[0] - t * d[0])**2 + (y - a[1] - t * d[1])**2 + (z - a[2] - t * d[2])**2) - (ra + (rb - ra) * t)

# ------------------------------------------------------------------ yüzey çıkarma

def surface(f, lo, hi, h, coarse=4, band=None, refine=2, ffine=None):
    """f(x,y,z)=0 yüzeyi. Önce seyrek ızgara, sonra yalnız yüzeyin yakınındaki bloklar; en son tepe noktaları f'e çekilir."""
    ffine = ffine or f
    lo, hi = np.array(lo, float), np.array(hi, float)
    n = (np.ceil((hi - lo) / (h * coarse) - 1e-6).astype(int)) * coarse + 1
    ax = [lo[i] + h * np.arange(n[i]) for i in range(3)]
    H = h * coarse
    ca = [a[::coarse] for a in ax]
    G = np.meshgrid(*ca, indexing='ij')
    c = f(*[g.ravel() for g in G]).reshape(G[0].shape).astype(np.float32)
    band = band or H * 1.9
    near = np.abs(c) < band
    # blokları genişlet
    from scipy.ndimage import binary_dilation, zoom
    cell = near[:-1, :-1, :-1] | near[1:, 1:, 1:] | near[1:, :-1, :-1] | near[:-1, 1:, :-1] | near[:-1, :-1, 1:]
    vol = np.repeat(np.repeat(np.repeat(c[:-1, :-1, :-1], coarse, 0), coarse, 1), coarse, 2)
    vol = np.pad(vol, ((0, 1),) * 3, mode='edge')
    idx = np.argwhere(cell)
    off = np.stack(np.meshgrid(*[np.arange(coarse + 1)] * 3, indexing='ij'), -1).reshape(-1, 3)
    for s in range(0, len(idx), 20000):
        q = (idx[s:s + 20000, None, :] * coarse + off[None]).reshape(-1, 3)
        v = f(ax[0][q[:, 0]], ax[1][q[:, 1]], ax[2][q[:, 2]])
        vol[q[:, 0], q[:, 1], q[:, 2]] = v
    f = None
    if not (vol.min() < 0 < vol.max()): raise ValueError('yüzey yok')
    v, t, _, _ = marching_cubes(vol, 0.0, spacing=(h, h, h))
    v = v + lo
    e = h * 0.35
    def grad(p):
        g = np.zeros_like(p)                       # dört noktalı (dörtyüzlü) türev
        for d in ((1, -1, -1), (-1, -1, 1), (-1, 1, -1), (1, 1, 1)):
            a = p + np.array(d) * e
            g += ffine(a[:, 0], a[:, 1], a[:, 2])[:, None] * np.array(d)
        return g / (4 * e)
    for _ in range(refine):
        g = grad(v)
        val = ffine(v[:, 0], v[:, 1], v[:, 2])
        g2 = np.maximum((g * g).sum(1), 0.05)
        mv = np.clip(val / g2, -h * 0.5, h * 0.5)
        v = v - g * mv[:, None]
    g = grad(v)
    nrm = g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)
    # üçgen yönünü normale uydur
    fn = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    flip = (fn * nrm[t].mean(1)).sum(1) < 0
    if flip.mean() > 0.5: t = t[:, ::-1]
    return v, t, nrm

_JOB = None
def _slab(k):
    f, ff, lo, hi, h, refine = _JOB[0]; a, b = _JOB[1][k]
    l, u = np.array(lo, float), np.array(hi, float); l[0], u[0] = a, b
    try: return surface(f, l, u, h, refine=refine, ffine=ff)
    except ValueError: return None

def surface_par(f, lo, hi, h, ffine=None, refine=1, parts=12, procs=4):
    """surface() ama x boyunca dilimlere bölünmüş, dilimler ayrı süreçlerde."""
    global _JOB
    import multiprocessing as mp
    H = h * 4; n = int(math.ceil((hi[0] - lo[0]) / H)); cut = [lo[0] + H * round(n * i / parts) for i in range(parts + 1)]
    _JOB = ((f, ffine or f, lo, hi, h, refine), list(zip(cut[:-1], cut[1:])))
    with mp.get_context('fork').Pool(procs) as p: out = [o for o in p.map(_slab, range(parts), chunksize=1) if o]
    m = np.cumsum([0] + [len(o[0]) for o in out])
    return np.vstack([o[0] for o in out]), np.vstack([o[1] + a for o, a in zip(out, m)]), np.vstack([o[2] for o in out])
