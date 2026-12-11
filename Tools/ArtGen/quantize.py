#!/usr/bin/env python3
"""Verilen PNG'leri 256 renkli (saydamlıklı) paletli PNG'ye çevirir: atölye parçaları ~10 kat küçülür.
build.js çağırır; Pillow yoksa dosyalar olduğu gibi kalır."""
import sys
from PIL import Image

for path in sys.argv[1:]:
    im = Image.open(path).convert('RGBA')
    im.quantize(256, method=Image.Quantize.FASTOCTREE).save(path, 'PNG', optimize=True)
