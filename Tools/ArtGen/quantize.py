#!/usr/bin/env python3
"""Verilen PNG'leri 256 renkli (saydamlıklı) paletli PNG'ye çevirir: atölye parçaları ~10 kat küçülür.
build.js çağırır; Pillow yoksa dosyalar olduğu gibi kalır.
Dolu pikseller kendi renklerine göre (k-ortalama) seçilmiş ayrı bir palet alır; yumuşak geçişler basamaklanmaz. Kenarların
yarı saydam pikselleri kalan renkleri kullanır. numpy yoksa eski, kaba yöntemle küçültülür."""
import sys
from PIL import Image

try:
    import numpy as np
except ImportError:
    np = None

SOFT = 48  # yarı saydam kenarlara ayrılan renk


def shrink(im):
    if np is None:
        return im.quantize(256, method=Image.Quantize.FASTOCTREE)
    a = np.array(im)
    h, w = a.shape[:2]
    out = np.zeros((h, w), np.uint8)
    pal = [(0, 0, 0, 0)]
    solid, soft = a[..., 3] >= 250, (a[..., 3] > 0) & (a[..., 3] < 250)
    if solid.any():
        px = a[solid][:, :3]
        q = Image.fromarray(px.reshape(1, -1, 3), 'RGB').quantize(255 - SOFT, method=Image.Quantize.MEDIANCUT, kmeans=4)
        colors = np.array(q.getpalette()[:(255 - SOFT) * 3], np.uint8).reshape(-1, 3)
        idx = np.array(q).reshape(-1)
        out[solid] = idx + len(pal)
        pal += [(*map(int, c), 255) for c in colors]
    if soft.any():
        px = a[soft].reshape(1, -1, 4)
        q = Image.fromarray(px, 'RGBA').quantize(SOFT, method=Image.Quantize.FASTOCTREE)
        colors = np.array(q.getpalette('RGBA')[:SOFT * 4], np.uint8).reshape(-1, 4)
        out[soft] = np.array(q).reshape(-1) + len(pal)
        pal += [tuple(map(int, c)) for c in colors]
    p = Image.fromarray(out, 'P')
    p.putpalette([v for c in pal for v in c[:3]])
    p.info['transparency'] = bytes(c[3] for c in pal)
    return p


for path in sys.argv[1:]:
    p = shrink(Image.open(path).convert('RGBA'))
    p.save(path, 'PNG', optimize=True, **({'transparency': p.info['transparency']} if 'transparency' in p.info else {}))
