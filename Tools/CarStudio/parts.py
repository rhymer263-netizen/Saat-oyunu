"""Ortak parçalar: jant, lastik, disk, ayna, kol, koltuk, torpido, plaka, egzoz, far içi."""
import math, numpy as np, os
from geo import *
from scene import *

# ------------------------------------------------------------------ tekerlek

def rot2(p, a):
    c, s = math.cos(a), math.sin(a)
    return np.c_[p[:, 0] * c - p[:, 1] * s, p[:, 0] * s + p[:, 1] * c]

def bar_poly(r0, r1, w0, w1, a0=0.0, a1=0.0, curve=0.0, n=14):
    """Göbekten jant kenarına kol: genişliği w0->w1, açısı a0->a1 (derece)."""
    t = np.linspace(0, 1, n)
    r = r0 + (r1 - r0) * t
    a = np.radians(a0 + (a1 - a0) * t + curve * np.sin(math.pi * t))
    w = w0 + (w1 - w0) * t
    c = np.c_[r * np.cos(a), r * np.sin(a)]
    d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]
    nn = np.c_[-d[:, 1], d[:, 0]]
    return np.vstack([c + nn * w[:, None] / 2, (c - nn * w[:, None] / 2)[::-1]])

STYLES = {}
def style(name):
    def f(g): STYLES[name] = g; return g
    return f

@style('tri5')       # BMV: beş takım, kolları çatallanan
def _(rr):
    o = []
    for i in range(5):
        b = i * 72 + 90
        for s in (-1, 1):
            o.append((bar_poly(5, rr - 1.2, 3.4, 2.6, b + s * 6, b + s * 11), 0))
            o.append((bar_poly(rr * .50, rr - 1.2, 2.2, 2.0, b + s * 10, b + s * 26), 0))
    return o
@style('five')       # beş kalın kol
def _(rr): return [(bar_poly(4, rr - 1, 7.2, 5.0, i * 72 + 90, i * 72 + 90), 0) for i in range(5)]
@style('twin5')      # beş çift kol
def _(rr): return [(bar_poly(4, rr - 1, 3.6, 3.0, i * 72 + 90 + s * 7, i * 72 + 90 + s * 13), 0) for i in range(5) for s in (-1, 1)]
@style('multi')      # on çift ince kol
def _(rr): return [(bar_poly(4, rr - 1, 2.2, 1.9, i * 36 + 90 + s * 5, i * 36 + 90 + s * 9), 0) for i in range(10) for s in (-1, 1)]
@style('star5')      # Ferari: uçta ikiye ayrılan beş kol
def _(rr):
    o = []
    for i in range(5):
        b = i * 72 + 90
        o.append((bar_poly(4, rr * .62, 5.4, 4.6, b, b), 0))
        for s in (-1, 1): o.append((bar_poly(rr * .5, rr - 1, 3.4, 2.6, b + s * 1.5, b + s * 9), 0))
    return o
@style('steel8')     # Şahin: sekiz delikli alaşım
def _(rr): return [(bar_poly(3, rr - 1, 5.6, 6.6, i * 45, i * 45), 0) for i in range(8)]
@style('six')
def _(rr): return [(bar_poly(4, rr - 1, 5.2, 7.0, i * 60 + 90, i * 60 + 90), 0) for i in range(6)]
@style('turbine')
def _(rr): return [(bar_poly(5, rr - 1, 3.0, 4.2, i * 24, i * 24 + 16), 0) for i in range(15)]
@style('vee7')
def _(rr): return [(bar_poly(5, rr - 1, 2.8, 2.3, i * 360 / 7 + 90 + s * 3, i * 360 / 7 + 90 + s * 15), 0) for i in range(7) for s in (-1, 1)]

from yol import TMP as CACHE
def cached(fn):
    """Pahalı ağları (jant) diske saklar."""
    import hashlib, inspect
    def g(*a, **k):
        key = os.path.join(CACHE, fn.__name__ + '_' + hashlib.md5((repr((a, sorted(k.items()))) + inspect.getsource(fn) + repr(sorted(inspect.getsource(v) for v in STYLES.values()))).encode()).hexdigest()[:12] + '.npz')
        if os.path.exists(key):
            d = np.load(key); return d['v'], d['t'], d['n']
        v, t, n = fn(*a, **k); np.savez(key, v=v, t=t, n=n); return v, t, n
    return g

@cached
def rim_mesh(rr, kind='tri5', dish=3.5, thick=3.0, h=0.3, w=19.0, lip=1.0, mono=False):
    """Jant ağı: (u, d, w) -> x, y dışa, z. mono: delikli tek parça disk."""
    R = rr + 1
    if mono:
        holes = []
        for i in range(mono):
            a = i * 2 * math.pi / mono + math.pi / 2
            p = np.array([[math.cos(t) * rr * .155, math.sin(t) * rr * .115] for t in np.linspace(0, 2 * math.pi, 40, endpoint=False)])
            holes.append(rot2(p + [rr * .63, 0], a))
        F = poly_field(holes, -R, R, -R, R, 0.2)
    else:
        F = poly_field([p for p, _ in STYLES[kind](rr)], -R, R, -R, R, 0.2)
    def f(x, y, z):
        r = np.hypot(x, z)
        face = -dish * (1 - (r / rr)**2) * 1.0 - 0.6                    # göbeğe doğru içeri
        if mono: face = -1.2 + 1.0 * np.cos(np.clip(r / rr, 0, 1) * 5.2) * 0.8 - 0.4
        p = F(x, z)
        if mono: sp = smax(np.maximum(r - rr + .5, -p), np.abs(y - face + thick / 2) - thick / 2, 0.8)
        else: sp = smax(np.maximum(p, r - rr + 0.4), np.abs(y - face + thick / 2) - thick / 2, 0.9)
        hub = smax(r - 7.2, np.abs(y - (-dish - 0.6) + 2.5) - 2.8, 0.8) if not mono else np.full_like(r, 9.)
        f = smin(sp, hub, 1.2)
        # beş bijon yuvası
        a = np.arctan2(z, x); seg = 2 * math.pi / 5
        aa = (a + seg / 2) % seg - seg / 2
        q = np.hypot(r * np.cos(aa) - 4.9, r * np.sin(aa)) - 1.15
        if not mono: f = smax(f, -np.maximum(q, (-dish - 2.2) - y), 0.3)
        # kenar dudağı ve gövde
        barrel = smax(np.abs(r - rr + 0.7) - 0.7, np.abs(y + w / 2) - w / 2, 0.5)
        lipr = np.hypot(r - rr + 0.4, y + 0.3) - lip * 0.8
        return smin(f, smin(barrel, lipr, 0.6), 0.6)
    return surface(f, (-R - .5, -w - 1, -R - .5), (R + .5, 2, R + .5), h, coarse=4, refine=1)

def tire_mesh(r, rr, w, n=160):
    """Lastik kesiti döndürülür; sırtta üç kanal."""
    hw = w / 2
    prof = [(rr - 0.3, -hw * .80), (rr + 0.8, -hw * .93), (rr + (r - rr) * .45, -hw * 1.03), (r - 1.9, -hw * .97), (r - 0.55, -hw * .86), (r - 0.1, -hw * .70)]
    for c in (-.46, 0, .46):
        prof += [(r, (c - .055) * hw * 1.0 - .02), (r - .8, (c - .05) * hw), (r - .8, (c + .05) * hw), (r, (c + .055) * hw + .02)]
    prof += [(q, -y) for q, y in reversed(prof[:6])]
    # ince örnekle
    P = np.array(prof); s = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]
    t = np.unique(np.r_[np.linspace(0, s[-1], 110), s]); P = np.c_[np.interp(t, s, P[:, 0]), np.interp(t, s, P[:, 1])]
    m = len(P); th = np.linspace(0, 2 * math.pi, n, endpoint=False)
    v = np.stack([np.outer(np.cos(th), P[:, 0]), np.repeat(P[None, :, 1], n, 0), np.outer(np.sin(th), P[:, 0])], -1).reshape(-1, 3)
    i, j = np.meshgrid(np.arange(n), np.arange(m - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); k = (i + 1) % n
    f = np.c_[i * m + j, i * m + j + 1, k * m + j + 1, k * m + j]
    return v, f

def tire_mat():
    m = bpy.data.materials.new('lastik'); m.use_nodes = True
    N, L = m.node_tree.nodes, m.node_tree.links
    b = N['Principled BSDF']; b.inputs['Base Color'].default_value = (.012, .012, .013, 1); b.inputs['Roughness'].default_value = .55; b.inputs['Specular IOR Level'].default_value = .35
    tc = N.new('ShaderNodeTexCoord'); xyz = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Object'], xyz.inputs[0])
    at = N.new('ShaderNodeMath'); at.operation = 'ARCTAN2'; L.new(xyz.outputs[2], at.inputs[0]); L.new(xyz.outputs[0], at.inputs[1])
    ay = N.new('ShaderNodeMath'); ay.operation = 'ABSOLUTE'; L.new(xyz.outputs[1], ay.inputs[0])
    k = N.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; L.new(ay.outputs[0], k.inputs[0]); k.inputs[1].default_value = 260; k.inputs[2].default_value = 0
    a = N.new('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'; L.new(at.outputs[0], a.inputs[0]); a.inputs[1].default_value = 70; L.new(k.outputs[0], a.inputs[2])
    s = N.new('ShaderNodeMath'); s.operation = 'SINE'; L.new(a.outputs[0], s.inputs[0])
    g = N.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; L.new(s.outputs[0], g.inputs[0]); g.inputs[1].default_value = .72
    bp = N.new('ShaderNodeBump'); bp.invert = True; bp.inputs['Distance'].default_value = .006; L.new(g.outputs[0], bp.inputs['Height'])
    # yalnız sırtta (yarıçap büyükken)
    ln = N.new('ShaderNodeVectorMath'); ln.operation = 'LENGTH'
    cb = N.new('ShaderNodeCombineXYZ'); L.new(xyz.outputs[0], cb.inputs[0]); L.new(xyz.outputs[2], cb.inputs[2]); L.new(cb.outputs[0], ln.inputs[0])
    gt = N.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; L.new(ln.outputs[1], gt.inputs[0]); gt.inputs[1].default_value = 0; gt.name = 'esik'
    L.new(gt.outputs[0], bp.inputs['Strength']); L.new(bp.outputs[0], b.inputs['Normal'])
    return m

def rim_mat(face, side, face_rough=.22, side_rough=.3, side_metal=.6):
    """Tıraşlı jant: dışa bakan yüz parlak metal, kol araları koyu."""
    m = bpy.data.materials.new('jant'); m.use_nodes = True
    N, L = m.node_tree.nodes, m.node_tree.links; N.clear()
    out = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader')
    a, b = N.new('ShaderNodeBsdfPrincipled'), N.new('ShaderNodeBsdfPrincipled')
    a.inputs['Base Color'].default_value = hexc(side); a.inputs['Metallic'].default_value = side_metal; a.inputs['Roughness'].default_value = side_rough; a.inputs['Coat Weight'].default_value = .6
    b.inputs['Base Color'].default_value = hexc(face); b.inputs['Metallic'].default_value = 1; b.inputs['Roughness'].default_value = face_rough; b.inputs['Coat Weight'].default_value = .4
    tc = N.new('ShaderNodeTexCoord'); x = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Normal'], x.inputs[0])
    r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = .86; r.inputs[2].default_value = .93; L.new(x.outputs[1], r.inputs[0])
    L.new(r.outputs[0], mx.inputs[0]); L.new(a.outputs[0], mx.inputs[1]); L.new(b.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], out.inputs[0])
    return m

def wheels(car, root, spec):
    """spec: r, rr, w, kind, face, side, caliper, mono, dish, cap"""
    rr, w = spec['rr'], spec.get('w', 24)
    v, t, n = rim_mesh(rr, spec.get('kind', 'five'), spec.get('dish', 3.5), spec.get('thick', 3.0), mono=spec.get('mono', False), h=spec.get('h', 0.32), lip=spec.get('lip', 1.0))
    rmat = rim_mat(spec.get('face', '#D8DADD'), spec.get('side', '#15161A'), spec.get('face_rough', .22), spec.get('side_rough', .3), spec.get('side_metal', .6))
    tm = tire_mat(); disc = mat('#8E9094', 1, .32); hat = mat('#3A3B3E', .8, .45); dark = mat('#08080A', 0, .8)
    cal = mat(spec.get('caliper', '#2B2D31'), .1, .3, coat=1.0)
    cap = mat(spec.get('cap', '#101114'), .2, .25, coat=1.0); capr = mat('#C9CCD0', 1, .15)
    rimo = mesh('jant0', v, t, n, rmat); rimo.hide_render = True
    done = {}
    for wx, r in car.wheels:
        if r not in done:
            tv, tf = tire_mesh(r, rr, w); done[r] = mesh('lastik0', tv, tf, None, tm); done[r].hide_render = True
            tm.node_tree.nodes['esik'].inputs[1].default_value = (r - 1.6) * S
        ty = car.track / 2 if hasattr(car, 'track') else car.Wm - w / 2 - 1.5
        for side in (1, -1):
            e = empty('teker'); e.parent = root; e.location = (wx * S, side * ty * S, car.wz * S)
            e.rotation_euler = (0, spec.get('turn', .35) * (1 if side > 0 else -1), 0 if side > 0 else math.pi)
            for src, off in ((done[r], 0), (rimo, w / 2 * .9)):
                o = bpy.data.objects.new(src.name[:-1], src.data); link(o, e); o.location = (0, off * S, 0)
            d = prim('disk', 'cyl', (0, w / 2 - 11, 0), (rr * 1.36, rr * 1.36, 2.2), disc, e, (math.pi / 2, 0, 0), .15, 96)
            prim('disk2', 'cyl', (0, w / 2 - 9.6, 0), (rr * .74, rr * .74, 3), hat, e, (math.pi / 2, 0, 0), .4)
            prim('arka', 'cyl', (0, -w / 2 + 3, 0), (rr * 1.9, rr * 1.9, 1), dark, e, (math.pi / 2, 0, 0))
            cr = -spec.get('turn', .35) * (1 if side > 0 else -1)
            g = empty('kaliper'); g.parent = e; g.rotation_euler = (0, cr + (math.radians(200) if side > 0 else math.radians(-20)), 0)
            for k in range(-3, 4):
                a = k * .13
                prim('kal', 'box', (rr * .60 * math.cos(a), w / 2 - 9.6, rr * .60 * math.sin(a)), (rr * .30, 7, rr * .13), cal, g, (0, -a, 0), .8)
            fy = w / 2 * .9 - spec.get('dish', 3.5) - (.4 if not spec.get('mono') else -3.1)
            prim('gobek', 'cyl', (0, fy, 0), (6.6, 6.6, 1.2), capr, e, (math.pi / 2, 0, 0), .3)
            prim('gobek2', 'cyl', (0, fy + .25, 0), (5.8, 5.8, 1.2), cap, e, (math.pi / 2, 0, 0), .2)

# ------------------------------------------------------------------ dış parçalar

def shape(name, f, lo, hi, h, m, root, mirror=True, refine=1):
    v, t, n = surface(f, lo, hi, h, refine=refine)
    o = mesh(name, v, t, n, m, root)
    if mirror:
        q = mesh(name + '2', v * [1, -1, 1], t[:, ::-1], n * [1, -1, 1], m, root)
        return o, q
    return o

def mirrors(car, root, x, y, z, m_cap, m_arm=None, size=(9, 11, 7.5), glass=True, arm=True):
    """Dış ayna: önden yuvarlak kapak, arkada cam; ayak kapıya."""
    sx, sy, sz = size
    def f(a, b, c):
        e = ellip(a, b, c, x + 2, y + sy * .9, z, sx * 1.25, sy, sz, 2.6)
        e = smax(e, (x - sx * .35) - a, 1.2)
        return e
    shape('ayna', f, (x - 16, y - 6, z - sz - 3), (x + 18, y + 2 * sy + 4, z + sz + 3), .45, m_cap, root)
    if arm:
        def g(a, b, c): return capsule(a, b, c, (x + 1, y - 8, z - sz * .9), (x + 2, y + sy * .7, z - sz * .55), 2.4, 2.0)
        shape('ayna kolu', g, (x - 6, y - 14, z - sz - 6), (x + 10, y + sy + 6, z + 4), .5, m_arm or m_cap, root)
    if glass:
        gm = mat('#C8D0D8', 1, .02)
        for s in (1, -1): prim('ayna cam', 'box', (x - sx * .36, s * (y + sy * .92), z), (.4, sy * 1.62, sz * 1.5), gm, root, bevel=.18)

def handles(car, root, xs, z, m, w=20, flush=False, h=2.6):
    for x in xs:
        y = car.ysurf(x, z)
        y1 = car.ysurf(x - w * .4, z); y2 = car.ysurf(x + w * .4, z); yaw = math.atan2(y2 - y1, w * .8)
        for s in (1, -1):
            prim('kol', 'box', (x, s * (y + (.35 if flush else 1.5)), z), (w, 1.2 if flush else 2.0, h), m, root, (0, 0, yaw * s), .55)
            if not flush:
                for q in (-.38, .38): prim('kol ayak', 'box', (x + q * w, s * (y + .3), z), (3, 2.2, h * .8), m, root, (0, 0, yaw * s), .4)

def plate(root, x, z, txt, front=True, back='#F4F4F0', ink='#111111', w=52, h=11.2, tilt=0.0, tr=True):
    """Plaka: dokusu haritayla çizilir."""
    import resvg_py, tempfile
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 520 112" width="520" height="112"><rect width="520" height="112" rx="8" fill="{back}"/>'
           f'<rect x="3" y="3" width="514" height="106" rx="6" fill="none" stroke="{ink}" stroke-width="4"/>' +
           ('<rect x="5" y="5" width="44" height="102" rx="4" fill="#1E3C9A"/><text x="27" y="98" font-family="Liberation Sans" font-size="24" font-weight="bold" fill="#fff" text-anchor="middle">TR</text>' if tr else '') +
           f'<text x="{284 if tr else 260}" y="88" font-family="Liberation Sans" font-size="92" font-weight="bold" fill="{ink}" text-anchor="middle" textLength="{424 if tr else 380}" lengthAdjust="spacingAndGlyphs">{txt}</text></svg>')
    f = os.path.join(tempfile.gettempdir(), 'plaka_%s.png' % ''.join(c for c in txt if c.isalnum()))
    open(f, 'wb').write(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=1040)))
    m = bpy.data.materials.new('plaka'); m.use_nodes = True
    N, L = m.node_tree.nodes, m.node_tree.links
    i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f); L.new(i.outputs[0], N['Principled BSDF'].inputs['Base Color']); N['Principled BSDF'].inputs['Roughness'].default_value = .35
    me = bpy.data.meshes.new('plaka'); a, b = w / 2 * S, h / 2 * S; s = 1 if front else -1
    me.from_pydata([(0, -a * s, -b), (0, a * s, -b), (0, a * s, b), (0, -a * s, b)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(); 
    for k, c in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)]): uv.data[k].uv = c
    me.materials.append(m)
    o = link(bpy.data.objects.new('plaka', me), root); o.location = ((x + .9 * s) * S, 0, z * S); o.rotation_euler = (0, -tilt * s, 0)
    b2 = prim('plaka altı', 'box', (x, 0, z), (1.4, w + 1.6, h + 1.4), mat('#0A0A0B', 0, .5), root, (0, -tilt * s, 0), .3)
    return o

def slat(root, name, pts, w, m, d=None):
    """Yassı çubuk: noktalar boyunca, w eni (yola dik, yüzeyde), d derinliği (x)."""
    P = np.array(pts, float); d = d or w
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]
    X = np.array([1., 0, 0]); U = np.cross(T, X); U /= np.maximum(np.linalg.norm(U, axis=1)[:, None], 1e-6); V = np.cross(U, T)
    ring = [(-.5, -.5), (-.5, .35), (-.32, .5), (.32, .5), (.5, .35), (.5, -.5)]
    v = np.concatenate([P[:, None] + U[:, None] * np.array([r[0] for r in ring])[None, :, None] * w + V[:, None] * np.array([r[1] for r in ring])[None, :, None] * d], 0).reshape(-1, 3)
    k = len(ring); f = []
    for i in range(len(P) - 1):
        for j in range(k): f.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j))
    o = mesh(name, v, np.array(f), None, m, root)
    for e in (range(k), [(len(P) - 1) * k + j for j in reversed(range(k))]): pass
    o.data.set_sharp_from_angle(angle=math.radians(40))
    return o

def exhaust(root, x, y, z, rx, rz, m, depth=9, dark=None, one=0):
    """Yassı ya da yuvarlak egzoz ucu (arkaya bakar)."""
    def f(a, b, c):
        q = ((np.abs((b - y) / rx))**3 + (np.abs((c - z) / rz))**3)**(1 / 3)
        o = (q - 1) * min(rx, rz)
        return smax(np.maximum(o, -(o + .5)), np.abs(a - x - depth / 2) - depth / 2, .3)
    shape('egzoz', f, (x - 1, y - rx - 1, z - rz - 1), (x + depth + 1, y + rx + 1, z + rz + 1), .25, m, root, not one) if one != -1 else shape('egzoz', lambda a, b, c: f(a, -b, c), (x - 1, -y - rx - 1, z - rz - 1), (x + depth + 1, -y + rx + 1, z + rz + 1), .25, m, root, False)
    for s in ((one,) if one else (1, -1)): prim('egzoz iç', 'cyl', (x + 1.2, s * y, z), (rz * 1.8, rx * 1.8, .5), dark or mat('#020202', 0, 1), root, (0, math.pi / 2, 0))

# ------------------------------------------------------------------ iç mekân (camdan görünen)

def cabin(car, root, x_front, x_rear, zs, half, m_seat, m_dash, floor=28, wheel_x=None, left=True, rows=2, lum=True):
    """Koltuklar, torpido, direksiyon. x_front: ön koltuk minderinin ortası, x_rear: arka sıra; zs: minder yüksekliği."""
    def seat(cx, cy, w, h_back):
        def f(a, b, c):
            cush = box(a, b, c, cx + 4, cy, zs - 6, 25, w, 8, 6)
            ang = (c - zs) * .28
            back = box(a + ang, b, c, cx - 22, cy, zs + h_back * .46, 7.5, w * .95, h_back * .52, 6)
            head = box(a + ang, b, c, cx - 21, cy, zs + h_back + 9, 5, 12, 8, 4.5)
            bol = np.minimum(capsule(a + ang, b, c, (cx - 16, cy - w * .86, zs + 4), (cx - 16, cy - w * .8, zs + h_back * .8), 5), capsule(a + ang, b, c, (cx - 16, cy + w * .86, zs + 4), (cx - 16, cy + w * .8, zs + h_back * .8), 5))
            return smin(smin(cush, back, 4), np.minimum(smin(bol, back, 4), head), .5)
        return f
    L = half * .52
    for cy in (L, -L): shape('koltuk', seat(x_front, cy, 24, 52), (x_front - 60, cy - 32, zs - 18), (x_front + 34, cy + 32, zs + 76), 1.2, m_seat, root, mirror=False)
    if rows > 1:
        for cy in (L, -L): shape('arka koltuk', seat(x_rear, cy, 30, 50), (x_rear - 60, cy - 38, zs - 18), (x_rear + 34, cy + 38, zs + 74), 1.4, m_seat, root, mirror=False)
        prim('arka orta', 'box', (x_rear - 24, 0, zs + 22), (12, 24, 46), m_seat, root, (0, -.27, 0), 4)
    prim('zemin', 'box', ((x_front + x_rear) / 2 + 20 if rows > 1 else x_front + 25, 0, floor), (290 if rows > 1 else 160, half * 1.7, 3), mat('#141416', 0, .9), root)
    dx = wheel_x or x_front + 62
    prim('torpido', 'box', (dx + 32, 0, zs + 25), (52, half * 1.66, 26), m_dash, root, (0, .12, 0), 7)
    prim('ekran', 'box', (dx + 3, 4 if left else -4, zs + 40), (2, 62, 11), mat('#05060A', 0, .1, coat=1), root, (0, .15, 0), 1)
    prim('konsol', 'box', (dx - 20, 0, zs + 2), (90, 22, 22), m_dash, root, (0, 0, 0), 4)
    wy = L if left else -L
    g = empty('direksiyon'); g.parent = root; g.location = ((dx - 9) * S, wy * S, (zs + 34) * S); g.rotation_euler = (0, math.radians(-66), 0)
    ring = [(18 * math.cos(a), 18 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 48, endpoint=False)]
    sw = mat('#121214', 0, .45)
    tube('simit', ring, 1.5, sw, g, True)
    prim('göbek', 'cyl', (0, 0, -1), (13, 13, 5), sw, g, (0, 0, 0), 1.5)
    prim('kol', 'box', (0, 0, 0), (4, 34, 2), sw, g, (0, 0, 0), .8)

def lamp_unit(root, x, y, z, w, h, d, emit=14, color='#EAF1FF', both=True, yaw=0.0):
    """Farın içindeki ışıklı mercek kutusu."""
    for s in ((1, -1) if both else (1,)):
        prim('far', 'box', (x, s * y, z), (d, w + 1.4, h + 1.4), mat('#B9BEC6', 1, .12), root, (0, 0, -s * yaw), .5)
        prim('far ışık', 'box', (x + d * .5 + .1, s * y, z), (.5, w, h), mat(color, 0, .2, emit=emit), root, (0, 0, -s * yaw), .15)

def badge(root, x, z, r, front=True, tilt=0.0, draw=None, name='BMV'):
    """Yuvarlak parodi amblem (gerçek logo değil): halkada yazı, ortada yıldız."""
    import resvg_py, tempfile
    st = ' '.join('%.1f,%.1f' % (100 + (15 if i % 2 else 36) * math.cos(-math.pi / 2 + i * math.pi / 5), 104 + (15 if i % 2 else 36) * math.sin(-math.pi / 2 + i * math.pi / 5)) for i in range(10))
    svg = draw or (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200"><circle cx="100" cy="100" r="100" fill="#0D0E11"/><circle cx="100" cy="100" r="94" fill="none" stroke="#D8DADD" stroke-width="8"/>'
        f'<circle cx="100" cy="104" r="54" fill="#1F4FA8" stroke="#D8DADD" stroke-width="5"/><polygon points="{st}" fill="#fff"/><text x="100" y="42" font-family="Liberation Sans" font-weight="bold" font-size="32" fill="#fff" text-anchor="middle" letter-spacing="7">{name}</text></svg>')
    f = os.path.join(tempfile.gettempdir(), 'amblem_%s.png' % abs(hash(svg)))
    open(f, 'wb').write(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=512)))
    m = bpy.data.materials.new('amblem'); m.use_nodes = True
    N, L = m.node_tree.nodes, m.node_tree.links
    i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f); b = N['Principled BSDF']
    L.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .2; b.inputs['Coat Weight'].default_value = 1; b.inputs['Metallic'].default_value = .3
    s = 1 if front else -1; n = 40
    v = [(0, 0, 0)] + [(0, r * S * math.cos(a), r * S * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)]
    me = bpy.data.meshes.new('amblem'); me.from_pydata(v, [], [(0, 1 + k, 1 + (k + 1) % n) if front else (0, 1 + (k + 1) % n, 1 + k) for k in range(n)])
    uv = me.uv_layers.new()
    for l in me.loops:
        c = me.vertices[l.vertex_index].co; uv.data[l.index].uv = (.5 + s * c.y / (2 * r * S), .5 + c.z / (2 * r * S))
    me.materials.append(m)
    o = link(bpy.data.objects.new('amblem', me), root); o.location = ((x + (.1 + .62 * math.cos(tilt)) * s) * S, 0, (z + .62 * math.sin(tilt)) * S); o.rotation_euler = (0, -tilt * s, 0)
    c = prim('amblem altı', 'cyl', (x + .1 * s, 0, z), (r * 2 + .3, r * 2 + .3, 1.0), mat('#C9CCD0', 1, .15), root, (0, math.pi / 2 - tilt * s, 0), .2)
    return o
