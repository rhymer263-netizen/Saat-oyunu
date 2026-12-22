"""Araba tanımı: iki silüet (alt gövde, kabin), genişlik yüzeyleri, tekerlek yuvaları, oyma / kabartmalar ve malzeme haritaları."""
import re, math, io
import numpy as np
import resvg_py
from PIL import Image
from geo import *

class PhotoMap:
    """Yan fotoğraftan ölçülen pikselleri cm'ye çevirir: rw, fw teker merkezleri; uçlar ayrı ölçeklenir."""
    def __init__(s, rw, fw, x0, x1, gy, wb, rear, front, zs=1.0):
        s.rw, s.fw, s.x0, s.x1, s.gy, s.wb, s.rear, s.front = rw, fw, x0, x1, gy, wb, rear, front
        s.k = (fw - rw) / wb; s.zs = zs
    def X(s, x):
        if x < s.rw: return s.rear - (s.rw - x) * s.rear / (s.rw - s.x0)
        if x > s.fw: return s.rear + s.wb + (x - s.fw) * s.front / (s.x1 - s.fw)
        return s.rear + (x - s.rw) / s.k
    def Z(s, y): return (s.gy - y) / s.k * s.zs
    def d(s, t):
        return re.sub(r'(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)', lambda m: '%.2f %.2f' % (s.X(float(m[1])), s.Z(float(m[2]))), t)

class FrontMap:
    """Ön / arka fotoğraf pikselleri -> (y, z) cm."""
    def __init__(s, cx, gy, ky, kz): s.cx, s.gy, s.ky, s.kz = cx, gy, ky, kz
    def d(s, t):
        return re.sub(r'(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)', lambda m: '%.2f %.2f' % ((s.cx - float(m[1])) * s.ky, (s.gy - float(m[2])) * s.kz), t)
    def y(s, px): return (s.cx - px) * s.ky
    def z(s, py): return (s.gy - py) * s.kz

def mirror(d, c=0.0):
    return re.sub(r'(-?\d+(?:\.\d+)?)\s+(-?\d+(?:\.\d+)?)', lambda m: '%.3f %s' % (2 * c - float(m[1]), m[2]), d)

class Map:
    """Bir bakıştan yansıtılan malzeme haritası: renk+örtü, metal/pürüz/ışık, cam ve yükseklik. Birim cm."""
    def __init__(s, u0, u1, v0, v1, ppc=8):
        s.u0, s.u1, s.v0, s.v1, s.ppc = u0, u1, v0, v1, ppc
        s.e = []
    def add(s, d, color='#0B0C0E', metal=0.0, rough=0.35, emit=0.0, stroke=None, both=False, glass=0, op=1.0, blur=0, height=None, h_only=False, cap='round'):
        for q in ([d, mirror(d)] if both else [d]):
            s.e.append(('p', q, color, metal, rough, emit, stroke, glass, op, blur, height, h_only, cap))
        return s
    def text(s, x, z, size, txt, color='#D8DADD', metal=1.0, rough=0.2, bold=True, italic=False, width=None, spacing=0, family='Liberation Sans', height=0.62):
        s.e.append(('t', (x, z, size, txt, bold, italic, width, spacing, family), color, metal, rough, 0.0, None, 0, 1.0, 0, height, False, ''))
        return s
    def group(s, d, color, stroke, op, blur, cap):
        g = ''
        fl = f' filter="url(#b{blur})"' if blur else ''
        if stroke: return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{stroke}" stroke-linecap="{cap}" stroke-linejoin="round" opacity="{op}"{fl}/>'
        return f'<path d="{d}" fill="{color}" opacity="{op}"{fl}/>'
    def _svg(s, pick, bg=None):
        w, h = s.u1 - s.u0, s.v1 - s.v0
        blurs = sorted({e[9] for e in s.e if e[9]})
        defs = ''.join(f'<filter id="b{b}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="{b}"/></filter>' for b in blurs)
        o = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{s.u0} {-s.v1} {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>'
        if bg: o += f'<rect x="{s.u0}" y="{-s.v1}" width="{w}" height="{h}" fill="{bg}"/>'
        for e in s.e:
            c = pick(e)
            if c is None: continue
            if e[0] == 't':
                x, z, size, txt, bold, italic, width, sp, fam = e[1]
                ln = f' textLength="{width}" lengthAdjust="spacingAndGlyphs"' if width else ''
                o += (f'<text x="{x}" y="{-z}" font-family="{fam}" font-size="{size}" text-anchor="middle" letter-spacing="{sp}" fill="{c}"'
                      f'{" font-weight=\"bold\"" if bold else ""}{" font-style=\"italic\"" if italic else ""}{ln}>{txt}</text>')
            else:
                o += '<g transform="scale(1 -1)">' + s.group(e[1], c, e[6], e[8], e[9], e[12]) + '</g>'
        return o + '</svg>'
    def _png(s, svg):
        b = resvg_py.svg_to_bytes(svg_string=svg, width=int((s.u1 - s.u0) * s.ppc))
        return Image.open(io.BytesIO(bytes(b))).convert('RGBA')
    def save(s, base):
        def c8(v): return max(0, min(255, int(round(v * 255))))
        solid = lambda e: None if e[11] else e
        col = s._png(s._svg(lambda e: None if (e[11] or e[7]) else e[2]))
        # örtüsüz yerlerde renk siyaha kaymasın diye alfa ayrı okunur (düz alfa)
        col.save(base + '_c.png')
        s._png(s._svg(lambda e: None if (e[11] or e[7]) else 'rgb(%d,%d,%d)' % (c8(e[3]), c8(e[4]), c8(min(1, e[5] / 10))), '#005A00')).convert('RGB').save(base + '_m.png')
        s._png(s._svg(lambda e: None if e[11] else ('#ffffff' if e[7] else '#000000'), '#000000')).convert('L').save(base + '_g.png')
        s._png(s._svg(lambda e: None if e[10] is None else 'rgb(%d,%d,%d)' % ((c8(e[10]),) * 3), '#808080')).convert('L').save(base + '_h.png')
        return base

class Car:
    h = 0.5                 # ağ aralığı
    k_low, k_gh, k_belt = 7.0, 6.0, 2.0
    crown, bf, pf, br, pr = 4.0, 26.0, 3.0, 16.0, 3.0
    gf, gr, gcrown = 14.0, 12.0, 4.0
    smooth_low, smooth_gh = 2.5, 3.0
    well = 3.4              # tekerlek ile yuva arası boşluk
    flare, flare_w = 1.2, 7.0
    ground = 0.0
    def setup(s, low, gh, W, Wk, G, Gk, wblur=(6, 2.5), gblur=(6, 3)):
        x0, x1, z0, z1 = -40, s.L + 40, -10, s.H + 40
        s.Flow = poly_field(smooth(path(low), s.smooth_low), x0, x1, z0, z1, 0.5)
        s.Fgh = poly_field(smooth(path(gh), s.smooth_gh), x0, x1, z0, z1, 0.5) if gh else None
        s.FW = width_field(W, Wk, x0, x1, z0, z1, 0.5, wblur)
        s.FG = width_field(G, Gk, x0, x1, z0, z1, 0.5, gblur) if gh else None
        s.Wm = max(max(v) for v in W.values())
        s.engr, s.rais, s.maps = [], [], {}
        s.creases = []
    # --- karakter çizgileri: gövde yanında z=zc(x) eğrisi boyunca kıvrım
    def crease(s, pts, amp, up=3.0, down=8.0, fade=25.0):
        p = np.array(pts, float)
        s.creases.append((p[:, 0], p[:, 1], amp, up, down, fade))
    def width(s, x, z, fine):
        w = s.FW(x, z, fine)
        for px, pz, amp, up, dn, fd in s.creases:
            zc = PchipInterpolator(px, pz)(np.clip(x, px[0], px[-1]))
            env = step(px[0] - 1, px[0] + fd, x) * (1 - step(px[-1] - fd, px[-1] + 1, x))
            dz = z - zc
            w = w + amp * env * np.where(dz > 0, np.exp(-dz / up), np.exp(dz / dn))
        for wx, r in s.wheels:
            if s.flare:
                q = np.hypot(x - wx, z - s.wz)
                w = w + s.flare * np.exp(-np.maximum(q - (r + s.well), 0) / s.flare_w) * step(8, 26, z)
        return w
    def base(s, x, y, z, fine=False):
        ay = np.abs(y); q = np.minimum(ay / s.Wm, 1.15)
        sf, sr = step(s.L - 130, s.L - 25, x), 1 - step(20, 120, x)
        xs = x + s.bf * q**s.pf * sf - s.br * q**s.pr * sr
        d = s.Flow(xs, z + s.crown * q * q, fine)
        w = s.width(x, z, fine)
        k = s.k_low(x, z) if callable(s.k_low) else s.k_low
        f = smax(d, (ay - w) * 0.97, k)
        if s.Fgh is not None:
            xm = s.xmid
            g = s.Fgh(x + s.gf * q * q * step(xm, xm + 110, x) - s.gr * q * q * (1 - step(xm - 110, xm, x)), z + s.gcrown * q * q, fine)
            gw = s.FG(x, z, fine)
            f = smin(f, smax(g, (ay - gw) * 0.95, s.k_gh), s.k_belt)
        return s.extra(x, y, z, f, fine)
    def extra(s, x, y, z, f, fine): return f
    def wells(s, x, y, z, f):
        for wx, r in s.wheels:
            q = np.hypot(x - wx, z - s.wz) - (r + s.well)
            f = smax(f, -np.maximum(q, (s.Wm - 34) - np.abs(y)), 0.8)
        return f
    # --- oyma: çokgenin içi yüzeyden depth kadar içeri
    def engrave(s, view, polys, depth, k=0.6, lim=None, sym=True):
        s.engr.append((view, s.vfield(view, polys, sym), depth, k, lim, sym))
        s.bound(s.engr[-1][1])
    def raise_(s, view, polys, height, k=0.6, lim=None, sym=True):
        s.rais.append((view, s.vfield(view, polys, sym), height, k, lim, sym))
        s.bound(s.rais[-1][1])
    def bound(s, F):
        """Çokgenin (3 cm paylı) kutusu: oyma yalnız burada hesaplanır."""
        i = np.argwhere(F.a < 3)
        F.box = (F.x0 + i[:, 0].min() * F.h, F.x0 + i[:, 0].max() * F.h, F.y0 + i[:, 1].min() * F.h, F.y0 + i[:, 1].max() * F.h)
    def near(s, view, F, lim, sym, x, y, z, f0, dp):
        u, v = s.vcoord(view, x, y, z, sym); a, b, c, d = F.box
        m = (u >= a) & (u <= b) & (v >= c) & (v <= d) & (f0 > -dp - 6) & (f0 < 8)
        if view == 'front': m &= x > (lim - 3 if lim is not None else s.xmid)
        elif view == 'rear': m &= x < (lim + 3 if lim is not None else s.xmid)
        return np.flatnonzero(m)
    def vfield(s, view, polys, sym=True):
        if isinstance(polys, (str, np.ndarray)): polys = [polys]
        ps = [resample(path(p), 0.4) if isinstance(p, str) else p for p in polys]
        if view == 'side': return poly_field(ps, -20, s.L + 20, -5, s.H + 15, 0.35)
        if view == 'top': return poly_field(ps, -20, s.L + 20, -s.Wm - 20 if not sym else -20, s.Wm + 20, 0.35)
        return poly_field(ps, -s.Wm - 20, s.Wm + 20, -5, s.H + 15, 0.3)
    def vcoord(s, view, x, y, z, sym):
        a = np.abs(y) if sym else y
        if view == 'side': return x, z
        if view == 'top': return x, a
        return a, z
    def region(s, view, fld, lim, sym, x, y, z, fine):
        u, v = s.vcoord(view, x, y, z, sym)
        p = fld(u, v, fine)
        if lim is not None:
            p = np.maximum(p, lim - x) if view == 'front' else np.maximum(p, x - lim) if view == 'rear' else p
        if view == 'side': p = np.maximum(p, s.Wm * 0.45 - np.abs(y))
        if view == 'top': p = np.maximum(p, lim - z if lim else -1e3)
        return p
    def body(s, x, y, z, fine=False):
        f0 = s.base(x, y, z, fine)
        f = f0.copy()
        for view, fld, ht, k, lim, sym in s.rais:
            i = s.near(view, fld, lim, sym, x, y, z, f0, 2)
            if len(i): f[i] = smin(f[i], smax(s.region(view, fld, lim, sym, x[i], y[i], z[i], fine), f0[i] - ht, k), k * 0.5)
        f = s.wells(x, y, z, f)
        for view, fld, dp, k, lim, sym in s.engr:
            i = s.near(view, fld, lim, sym, x, y, z, f0, dp)
            if len(i): f[i] = smax(f[i], -smax(s.region(view, fld, lim, sym, x[i], y[i], z[i], fine), -(f0[i] + dp), 0.4), k)
        return f
    def bounds(s): return (-6, -s.Wm - 6, 4), (s.L + 6, s.Wm + 6, s.H + 6)
    def mesh(s):
        lo, hi = s.bounds()
        return surface_par(lambda x, y, z: s.body(x, y, z), lo, hi, s.h, ffine=lambda x, y, z: s.body(x, y, z, True))
    def patch(s, view, polys, offset=0.0, lim=None, h=0.4, sym=True, pad=0.0):
        """Oyulmadan önceki yüzeyin bir parçası (far camı gibi)."""
        fld = s.vfield(view, polys, sym)
        lo, hi = [np.array(b, float) for b in s.bounds()]
        a = fld.a
        inside = np.argwhere(a < 1)
        u = fld.x0 + inside[:, 0] * fld.h; v = fld.y0 + inside[:, 1] * fld.h
        if view in ('front', 'rear'):
            lo[1], hi[1] = u.min() - 1, u.max() + 1; lo[2], hi[2] = v.min() - 1, v.max() + 1
            if view == 'front': lo[0] = (lim if lim is not None else s.L - 90) - 1
            else: hi[0] = (lim if lim is not None else 90) + 1
            if sym: lo[1] = max(lo[1], -2)
        elif view == 'side':
            lo[0], hi[0] = u.min() - 1, u.max() + 1; lo[2], hi[2] = v.min() - 1, v.max() + 1; lo[1] = 20
        fine = lambda x, y, z: s.base(x, y, z, True) - offset
        vv, t, n = surface(lambda x, y, z: s.base(x, y, z) - offset, lo, hi, h, ffine=fine)
        p = s.region(view, fld, lim, sym, vv[:, 0], vv[:, 1], vv[:, 2], True)
        keep = (p[t] < pad).all(1)
        t = t[keep]
        used = np.unique(t); re_ = np.full(len(vv), -1); re_[used] = np.arange(len(used))
        vv, n, t = vv[used], n[used], re_[t]
        if sym:
            m = len(vv)
            v2, n2 = vv * [1, -1, 1], n * [1, -1, 1]
            vv, n, t = np.vstack([vv, v2]), np.vstack([n, n2]), np.vstack([t, t[:, ::-1] + m])
        return vv, t, n
    def xsurf(s, y, z, front=True):
        """Ön (ya da arka) yüzeyin (y,z) noktasındaki x'i."""
        xs = np.linspace(s.L + 4, s.xmid, 1200) if front else np.linspace(-4, s.xmid, 1200)
        f = s.base(xs, np.full_like(xs, y), np.full_like(xs, z), True)
        i = np.argmax(f < 0)
        return float(xs[i])
    def ysurf(s, x, z):
        ys = np.linspace(s.Wm + 6, 10, 500)
        f = s.base(np.full_like(ys, x), ys, np.full_like(ys, z), True)
        return float(ys[np.argmax(f < 0)])
    def zsurf(s, x, y):
        zs = np.linspace(s.H + 6, 10, 700)
        f = s.base(np.full_like(zs, x), np.full_like(zs, y), zs, True)
        return float(zs[np.argmax(f < 0)])
