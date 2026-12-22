"""Bir arabayı kurar, istenen fotoğrafları çeker: python build.py <araba> <kalite> <görünüş,...>"""
import sys, os, importlib, time, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scene import *
import parts
from yol import TMP

def build(name, h):
    t = time.time()
    c = importlib.import_module('cars.' + name).Car_()
    c.h = h
    key = os.path.join(TMP, f'{name}_{h}.npz')
    src = max(os.path.getmtime(os.path.join(os.path.dirname(os.path.abspath(__file__)), f)) for f in ('cars/' + name + '.py', 'car.py', 'geo.py'))
    if os.path.exists(key) and os.path.getmtime(key) > src: d = np.load(key); v, f, n, cav = d['v'], d['f'], d['n'], d['cav']
    else:
        v, f, n = c.mesh()
        f0 = c.base(v[:, 0], v[:, 1], v[:, 2]); cav = np.clip((-f0 - .45) / .5, 0, 1).astype(np.float32)
        np.savez(key, v=v.astype(np.float32), f=f.astype(np.int32), n=n.astype(np.float32), cav=cav)
    print('ağ', len(v), round(time.time() - t, 1), flush=True)
    root = empty('araba')
    maps = {}
    for k, (m, lim) in c.maps.items():
        b = os.path.join(TMP, f'{name}_{k}'); m.save(b); maps[k] = (b, m.u0, m.u1, m.v0, m.v1, lim)
    pm = paint_material(root, c.paint, maps, c.glass_tint, c.glass_reflect)
    o = mesh('gövde', v, f, n, pm, root)
    a = o.data.attributes.new('cav', 'FLOAT', 'POINT'); a.data.foreach_set('value', cav)
    c.dress(root)
    print('kurulum', round(time.time() - t, 1), flush=True)
    return c, root

def studio(kind='gri'):
    world('#C4CBD2', 0.45)
    fl = prim('yer', 'box', (250, 0, -5), (6000, 6000, 10), mat('#8E8F90', 0, .28))
    wall = prim('duvar', 'box', (250, 900, 300), (6000, 10, 1200), mat('#D8D9DA', 0, .8))
    panel((2.5, 0, 5.2), (2.5, 0, 0), (7.5, 2.6), 6)
    panel((2.5, -8.5, 2.6), (2.5, 0, .9), (10, 1.4), 4)
    panel((10.5, -4, 2.6), (2.5, 0, .8), (4, 1.6), 5); panel((-5.5, -4, 2.6), (2.5, 0, .8), (4, 1.6), 5)
    panel((11.5, 2.5, 2.2), (2.5, 0, .8), (3, 1.4), 3)

VIEWS = {'side': ((2.53, -13, 1.15), (2.53, 0, .66), 82), 'q': ((9.3, -5.0, 1.6), (2.75, 0, .60), 50), 'front': ((13.2, 0, 1.15), (2.5, 0, .68), 78),
         'rear': ((-8.2, 0, 1.25), (2.5, 0, .70), 78), 'rq': ((-4.3, -4.9, 1.7), (2.3, 0, .62), 50), 'wheel': ((5.6, -3.4, .75), (4.1, -.9, .5), 62)}
if __name__ == '__main__':
    name, h, views = sys.argv[1], float(sys.argv[2]), sys.argv[3].split(',')
    smp = int(sys.argv[4]) if len(sys.argv) > 4 else 32
    sc = reset(); sc.render.threads = int(os.environ.get('THR', 4)); c, root = build(name, h); studio()
    W, H = [int(x) for x in os.environ.get('RES', '800x600').split('x')]
    for k in views:
        loc, tgt, lens = VIEWS[k]; camera(loc, tgt, lens)
        t = time.time(); render(f'{TMP}/../out/{name}_{k}.png', W, H, smp); print(k, round(time.time() - t, 1), flush=True)
