"""3D modelden oyunun çizim tarzında düz renkli resim: renk, maske ve yön katmanları çekilir, gölge iki üç düz tonla boyanır."""
import sys, os, math, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scene import *
import scene
from build import build, TMP
from bpy_extras.object_utils import world_to_camera_view
from PIL import Image, ImageDraw, ImageFilter
from yol import OUT

def flat(mode):
    """Bütün malzemeleri ışıksız düz renge çevirir. mode: color / mask / normal"""
    for k, m in enumerate(bpy.data.materials):
        if not m.use_nodes: continue
        nt = m.node_tree; N, L = nt.nodes, nt.links; govde = m == scene.PM.get('mat')
        out = next((n for n in N if n.type == 'OUTPUT_MATERIAL'), None)
        em = N.get('duz') or N.new('ShaderNodeEmission'); em.name = 'duz'
        for l in list(em.inputs[0].links): L.remove(l)
        def mix(f, a, b):
            n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'
            for i, v in ((0, f), (6, a), (7, b)):
                if isinstance(v, (tuple, float, int)): n.inputs[i].default_value = v
                else: L.new(v, n.inputs[i])
            return n.outputs[2]
        if mode == 'normal':
            g = N.new('ShaderNodeNewGeometry'); v = N.new('ShaderNodeVectorMath'); v.operation = 'MULTIPLY_ADD'; L.new(g.outputs['Normal'], v.inputs[0]); v.inputs[1].default_value = (.5,) * 3; v.inputs[2].default_value = (.5,) * 3
            L.new(v.outputs[0], em.inputs[0])
        elif govde:
            P = scene.PM; gt = N.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = .5; L.new(P['glass'], gt.inputs[0])
            if mode == 'color': c = mix(gt.outputs[0], mix(P['alpha'], mix(P['cav'], hexc(P['paint']), (.02, .017, .024, 1)), P['color']), (.1, .3, .4, 1))
            else: c = mix(gt.outputs[0], mix(P['alpha'], mix(P['cav'], (0, 1, 0, 1), (0, 0, .2, 1)), (0, 0, .4, 1)), (1, 0, 0, 1))
            L.new(c, em.inputs[0])
        else:
            b = next((n for n in N if n.type == 'BSDF_PRINCIPLED'), None)
            if m.name.startswith('cam'):                                         # ayrı cam (üstü açık arabanın ön camı)
                em.inputs[0].default_value = (.1, .3, .4, 1) if mode == 'color' else (1, 0, 0, 1); L.new(em.outputs[0], out.inputs[0]); continue
            mr = next((n for n in N if n.type == 'MAP_RANGE'), None) if m.name.startswith('jant') else None
            if mr and mode == 'color':                                          # jant: dışa bakan yüz açık, araları koyu
                mr.inputs[1].default_value, mr.inputs[2].default_value = .52, .58; pr = [n for n in N if n.type == 'BSDF_PRINCIPLED']; L.new(mix(mr.outputs[0], tuple(pr[0].inputs['Base Color'].default_value), tuple(pr[1].inputs['Base Color'].default_value)), em.inputs[0])
            elif mode == 'mask': em.inputs[0].default_value = (0, 1 if m.get('boya') else 0, .5 + (k * 37 % 50) / 100, 1)
            elif b and b.inputs['Base Color'].links: L.new(b.inputs['Base Color'].links[0].from_socket, em.inputs[0])
            elif b: em.inputs[0].default_value = b.inputs['Base Color'].default_value
        L.new(em.outputs[0], out.inputs[0])

def passes(path, w, h, k=3):
    sc = bpy.context.scene; c = sc.cycles; c.use_denoising = False; c.use_adaptive_sampling = False; c.max_bounces = 0; c.pixel_filter_type = 'BOX'; c.filter_width = .01
    sc.view_settings.look = 'None'; sc.render.use_persistent_data = False; sc.render.dither_intensity = 0; r = {}
    for m in ('color', 'mask', 'normal'):
        sc.view_settings.view_transform = 'Standard' if m == 'color' else 'Raw'; flat(m)
        render(f'{path}_{m}.png', int(w * k), int(h * k), 1, True); r[m] = np.asarray(Image.open(f'{path}_{m}.png').convert('RGBA')).astype(np.float32) / 255
    return r

def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)[..., None]
def rgb(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def over(a, b, t): return a * (1 - t) + b * t

def shade(r, pal, view, k=3, pal2=None):
    """pal: boya tonları (derin, koyu, ana, açık, parlak)."""
    col, mk, n = r['color'][..., :3], r['mask'], r['normal'][..., :3] * 2 - 1
    A = r['color'][..., 3]; n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-6)
    H, W = A.shape; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); glass, paint = mk[..., 0] > .5, (mk[..., 1] > .5) & (mk[..., 0] < .5)
    nz = n[..., 2]; e = .035
    lx = n @ np.array([.45, -.55, .70], np.float32); lx = lx                 # güneş önden, sağ üstten
    ys = np.where(A > .5)[0]; y0, y1 = ys.min(), ys.max(); v = (yy - y0) / (y1 - y0)
    # boya
    deep, dark, base, light, hot = [rgb(c) for c in pal]
    p = np.broadcast_to(dark, col.shape).copy()
    if pal2:                                                                  # iki renkli gövde: üst renk ayrı tonlarla
        ust = np.abs(col - rgb(pal2[0])).max(-1) < .06; paint = paint | ust; u = ust[..., None]
        deep, dark, base, light, hot = [np.where(u, rgb(c), o) for c, o in zip(pal2[1], (deep, dark, base, light, hot))]; p = dark.astype(np.float32).copy()
    p = over(p, base, ramp(lx, .16 - e, .16 + e)); p = over(p, light, ramp(lx, .66 - e, .66 + e)); p = over(p, hot, ramp(lx, .93 - e / 2, .93 + e / 2) * .8)
    p = over(p, deep, ramp(-nz, .30 - e, .30 + e)); p = p * (1.04 - .16 * v[..., None])
    # keskin parlama şeridi: ufuk panosunun yansıması
    d = np.array(view, np.float32); d /= np.linalg.norm(d); rf = d - 2 * (n @ d)[..., None] * n
    s = ramp(rf[..., 2], .33, .345) * (1 - ramp(rf[..., 2], .43, .445)) * ramp(np.abs(n[..., 2]) * -1, -.62, -.60)
    p = over(p, np.ones(3, np.float32), s * .30)
    # diğer yüzeyler: aynı renk, iki ton
    q = col * (.74 + .26 * ramp(lx, .10 - e, .10 + e) + .10 * ramp(lx, .70 - e, .70 + e)); q = over(q, rgb('#FFF3DC'), .06 * ramp(lx, .1, .2)); lum = q.mean(-1, keepdims=True); q = np.where(lum < .09, over(q, rgb('#2A2530'), .75), q)
    o = np.where(paint[..., None], p, q)
    # cam: gök yansıması, eğik ışık çizgileri
    g = over(rgb('#A9D8E2'), rgb('#3E6C82'), np.clip((v / .5), 0, 1)[..., None]); t = (xx + yy * .55) / (W * .001)
    st = np.zeros_like(v)
    for a, b in ((0, 26), (36, 44)): u = (t % 210); st = np.maximum(st, ((u > a) & (u < b)).astype(np.float32))
    g = over(g, np.ones(3, np.float32), st[..., None] * .26); g = g * (.86 + .14 * ramp(lx, .3, .34)); o = np.where(glass[..., None], g, o)
    # parça sınırlarında ince koyu çizgi (dış hatta yok)
    b = mk[..., 2] + mk[..., 0] * 3 + mk[..., 1] * 5; ed = np.zeros(A.shape, bool)
    for dx, dy in ((1, 0), (0, 1)):
        df = np.abs(b - np.roll(b, (dy, dx), (0, 1))) > .008; nn = (n * np.roll(n, (dy, dx), (0, 1))).sum(-1) < .45; ed |= (df | nn)
    ed &= A > .5; m = Image.fromarray((ed * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)); w = np.asarray(m.filter(ImageFilter.GaussianBlur(.8))).astype(np.float32)[..., None] / 255
    o = over(o, o * .42, w * .55)
    im = Image.fromarray((np.dstack([np.clip(o, 0, 1), A]) * 255).astype(np.uint8), 'RGBA'); return im.resize((int(W / k), int(H / k)), Image.LANCZOS)

SHOTS = {'yan': (0, 9.2, 1.0, .72, 66), 'on': (-90, 8.2, 1.25, .66, 84), 'on34': (-37, 7.2, 1.65, .66, 54), 'arka34': (40, 7.2, 1.65, .68, 54), 'ust': (-32, 5.2, 8.4, .75, 58)}
if __name__ == '__main__':
    name, h, views = sys.argv[1], float(sys.argv[2]), sys.argv[3].split(','); W, H = 1600, 1200; k = float(os.environ.get('K', 2))
    sc = reset(); sc.render.threads = 4; c, root = build(name, h)
    pal = getattr(c, 'pal', ('#5A0F22', '#861A2C', '#B4263A', '#D94B4C', '#F58A6E'))
    for o in list(bpy.data.objects):
        if o.name.startswith(('lens', 'far camı', 'stop camı', 'koltuk', 'arka koltuk', 'arka orta', 'torpido', 'ekran', 'konsol', 'simit')) or (o.parent and o.parent.name == 'direksiyon'): o.hide_render = not getattr(c, 'acik', False) or o.name.startswith(('lens', 'far', 'stop'))
        if o.name.startswith('teker'): _o = getattr(c, 'oran', (.93, 1, 1.05)); o.scale = (1.06 / _o[0], 1.05, 1.06 / _o[2]); o.location.z += .02
        if o.name.startswith('ayna'):
            for m in o.data.materials:
                if m and o.name.startswith('ayna') and 'cam' not in o.name and 'kolu' not in o.name: m['boya'] = 1
    oran = getattr(c, 'oran', (.93, 1, 1.05)); root.scale = oran                                               # hafif tombul oran
    for sh in views:
        rot, dist, cz, tz, lens = SHOTS[sh]; ol = getattr(c, 'olcek', {}); olcek = max(c.L / 419.5, c.H / 141 * .84) * ol.get(sh, 1); dist, cz, tz = dist * olcek, cz * olcek, tz * olcek; a = math.radians(rot); cx = ol.get('x', c.L / 2) * S * .93
        root.rotation_euler = (0, 0, a); root.location = (-cx * math.cos(a), -cx * math.sin(a), 0); cam = camera((0, -dist, cz), (0, 0, tz), lens)
        passes(f'{OUT}/{name}_{sh}', W, H, k)
        # yerdeki gölge: tabanın izdüşümü
        bpy.context.view_layer.update(); hl, hw = c.L / 2 * oran[0] * S * .98, c.Wm * S * .98; pts = []
        for t in np.linspace(0, 2 * math.pi, 80, endpoint=False):
            x, y = [math.copysign(abs(f(t))**.35, f(t)) * q for f, q in ((math.cos, hl), (math.sin, hw))]
            w = Vector((x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a), 0)); u = world_to_camera_view(sc, cam, w); pts.append((u.x * W, (1 - u.y) * H))
        json.dump(dict(golge=pts, view=(0, dist, tz - cz)), open(f'{OUT}/{name}_{sh}.json', 'w')); print(sh, flush=True)
