"""Katmanları oyun tarzında boyar (Blender'sız, hızlı)."""
import sys, os, json, re, numpy as np
from PIL import Image, ImageDraw, ImageFilter
H0 = os.path.dirname(os.path.abspath(__file__)); from yol import OUT
src = open(os.path.join(H0, 'toon.py')).read(); exec(src[src.index('def ramp('):src.index('SHOTS = ')])
PAL = {
    'agustos_av109': ('#5E0A14', '#971320', '#C81E28', '#EA443A', '#FFB49A'), 'sansiker_75': ('#7C93AC', '#B4C5D6', '#EAF0F5', '#FCFDFE', '#FFFFFF'),
    'renol_klio': ('#0A1A55', '#12309A', '#1F4FD0', '#4E86EE', '#C6DCFF'),
    'folks_pasat': ('#434952', '#737B85', '#A3ABB4', '#CBD1D7', '#FFF4E2'),
    'bmv_520i': ('#191D24', '#2A3039', '#404855', '#626D7E', '#D6D0C6'),
    'porse_kayen': ('#6A7180', '#A3ACBA', '#DDE2E9', '#F6F8FA', '#FFFFFF'),
    'bmv_z4': ('#1E0B38', '#38165F', '#582590', '#7A42B6', '#B07ADC'),
    'reync_sport': ('#231E1C', '#3A3330', '#574E49', '#7C716A', '#E6C7A8'),
    'avdi_rs6': ('#090A12', '#161926', '#2A2F42', '#565F86', '#C2A8E8'),
    'ferari_f12': ('#5A0A16', '#9C1220', '#D01E28', '#EE4438', '#FFB08A'), 'mersedis_s680': ('#08080B', '#141519', '#24252B', '#454850', '#E0B08C'), 'mersedis_g63': ('#08080B', '#141519', '#24252B', '#454850', '#E0B08C'), 'tofus_sahin': ('#3C0B1C', '#6B1328', '#9C2034', '#C23C41', '#F0957A')}
GECE = ('avdi_rs6',)
PAL2 = {'mersedis_s680': ('#B4A991', ('#5F5545', '#8D8069', '#B5A88C', '#D8CCB0', '#FFF3DC'))}
def car(name, sh, W=1600, H=1200, k=None):
    r = {m: np.asarray(Image.open(f'{OUT}/{name}_{sh}_{m}.png').convert('RGBA')).astype(np.float32) / 255 for m in ('color', 'mask', 'normal')}; k = r['color'].shape[1] / W
    if name == 'mersedis_g63':                              # sinyaller turuncu
        a = np.abs(r['mask'][..., 2] * 255 - 168) < 1; a &= (r['mask'][..., 1] < .1) & (r['mask'][..., 0] < .1); r['color'][a, :3] = rgb('#F0962C')
    j = json.load(open(f'{OUT}/{name}_{sh}.json')); im = shade(r, PAL[name], j['view'], k, PAL2.get(name))
    sd = Image.new('L', (W, H), 0); ImageDraw.Draw(sd).polygon([tuple(p) for p in j['golge']], fill=165); sd = sd.filter(ImageFilter.GaussianBlur(5))
    if name in GECE:                                         # gece: camlar mor lacivert, farlar ışıldar
        a = np.asarray(im).astype(np.float32); m = np.asarray(Image.fromarray(((r['mask'][..., 0] > .5) * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS)).astype(np.float32)[..., None] / 255
        q = a[..., :3]; q = q * (1 - m) + (q * [.42, .40, .62] + [16, 8, 40]) * m; a[..., :3] = np.clip(q * [.97, .95, 1.03], 0, 255); im = Image.fromarray(a.astype(np.uint8), 'RGBA')
        c = np.asarray(r['color'].astype(np.float32)); lum = c[..., :3]; f = ((lum.min(-1) > .93) & (lum[..., 2] > .985) | ((lum[..., 0] > .9) & (lum[..., 1] < .2))) & (r['mask'][..., 1] < .5) & (c[..., 3] > .5); f[:, int(f.shape[1] * .47):int(f.shape[1] * .53)] &= sh != 'on'
        g = Image.fromarray((f * 255).astype(np.uint8)).resize((W, H)); g = g.filter(ImageFilter.MaxFilter(5)); w = np.maximum(np.asarray(g.filter(ImageFilter.GaussianBlur(9))), np.asarray(g.filter(ImageFilter.GaussianBlur(26))) * 1.2); w = np.clip(w / 255 * 1.5, 0, .75)
        t = (255, 74, 80) if sh == 'arka34' else (214, 236, 255); ay = Image.new('RGBA', (W, H), t + (0,)); ay.putalpha(Image.fromarray((w * 255).astype(np.uint8)))
    res = Image.new('RGBA', (W, H), (38, 26, 52, 0)); res.putalpha(sd); res.alpha_composite(im)
    if name in GECE: res.alpha_composite(ay)
    res.save(f'{OUT}/{name}_{sh}.png'); return res
if __name__ == '__main__':
    for sh in sys.argv[2].split(','): car(sys.argv[1], sh)
