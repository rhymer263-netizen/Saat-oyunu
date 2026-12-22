"""Sarı Site'nin eleman fotoğrafları: kişinin arkası (jpg) ve önündeki tezgâh (saydam png). Kişiyi oyun kendisi çizer."""
import math, sys
from sokak import r, p, l, c, t, watch, awning, W, H, save
from manzara import gr, rad, out
from dukkan import el, cerceve, parla, tas_duvar, SAATLER, lamba_cini, kova, ORTAK
def saatler(x, y, w, n, q, k=0): return ''.join(watch(x + w * (i + .5) / n, y - q * 1.92, q, *SAATLER[(i + k) % 6]) for i in range(n))
def raf(x, y, w, n, q, k, f): return saatler(x, y, w, n, q, k) + r(x, y, w, 14, f, 3) + r(x, y + 14, w, 9, '#000', 0, .14)
def yildiz(x, y, q, f): return p('M' + ' L'.join(f'{x+q*(1 if i%2==0 else .42)*math.sin(i*math.pi/5):.1f} {y-q*(1 if i%2==0 else .42)*math.cos(i*math.pi/5):.1f}' for i in range(10)) + ' Z', f)
def pirilti(x, y, q, o=.95): return p(f'M{x} {y-q} Q{x+q*.14} {y-q*.14} {x+q} {y} Q{x+q*.14} {y+q*.14} {x} {y+q} Q{x-q*.14} {y+q*.14} {x-q} {y} Q{x-q*.14} {y-q*.14} {x} {y-q} Z', '#FFF', o)
def cay(x, y, k=1.0): return el(x, y, 62 * k, 13 * k, '#FFF') + el(x, y - 3 * k, 42 * k, 8 * k, '#D9E0E4') + p(f'M{x-26*k} {y-92*k} q9 36 3 50 q-4 24 9 38 h{28*k} q13 -14 9 -38 q-6 -14 3 -50 Z', '#FFF', .5) + p(f'M{x-23*k} {y-74*k} q6 24 2 34 q-3 22 8 34 h{26*k} q11 -12 8 -34 q-4 -10 2 -34 Z', '#C4472E')
def tezgah(f, k, ust='#F3E7CF'): return r(0, 1040, W, 160, f) + r(0, 1016, W, 32, ust) + r(0, 1048, W, 12, '#000', 0, .2) + ''.join(cerceve(30 + i * 262, 1084, 236, 150, k, 6, 5, .5) for i in range(6))
def yastik(x, y, f, k, s): return el(x, y + 6, 190, 14, '#000', .2) + p(f'M{x-170} {y} q-14 -60 40 -64 H{x+130} q54 4 40 64 Z', f) + p(f'M{x-150} {y-30} q150 26 300 0 l8 30 H{x-158} Z', k, .5) + f'<g transform="rotate(-90 {x} {y-52})">' + watch(x, y - 52, 40, *s) + '</g>'
def arka(ad):
    d = ''
    if ad == 't1':                                        # sokak tezgâhı
        s = r(0, 0, W, H, '#E9D7B0') + tas_duvar(0, W, 0, H, '#E9D7B0', '#D9C49A', '#F3E4C4', 120, 44, 2, .5, .3) + r(60, 330, 250, 340, '#FFF', 3) + r(76, 346, 218, 150, '#4F7FB0') + watch(185, 421, 34, *SAATLER[2]) + t(185, 560, 38, 'İNDİRİM', '#D0453A', 2) + t(185, 630, 60, '%50', '#2A2A33', 0) + r(1290, 380, 240, 300, '#F4C04C', 3) + t(1410, 500, 42, 'SAAT', '#2A2200', 4) + t(1410, 560, 42, '100 TL', '#D0453A', 0) + l('M1330 600 h160 M1330 630 h120', '#2A2200', 8, .4)
        s += r(0, 0, W, 60, '#7A4A26') + awning(-20, 40, W + 40, 130, '#D0453A', '#FBF0DA', 11) + ''.join(l(f'M{X} 200 V{H}', '#7A4A26', 22) for X in (30, 1570))
    elif ad == 't2':                                      # küçük mahalle dükkânı
        s = r(0, 0, W, H, '#3F7F68') + ''.join(r(i * 84, 0, 36, H, '#4B8D75') for i in range(20)) + r(0, 0, W, 34, '#7A4A26') + ''.join(raf(X, Y, 400, 3, 40, i, '#7A4A26') for i, (X, Y) in enumerate(((40, 420), (1160, 420)))) + r(90, 600, 210, 160, '#C98F4E', 5) + r(108, 618, 174, 124, '#F6EBD3') + p('M108 742 V700 l50 -40 l40 26 l44 -50 l40 44 V742 Z', '#6FA58A') + r(1240, 580, 200, 220, '#FFF', 4) + r(1240, 580, 200, 50, '#D0453A', 4) + t(1340, 616, 32, 'TAKVİM', '#FFF', 1) + t(1340, 752, 96, '24', '#2A2A33', 0)
    elif ad == 't3':                                      # tuğla duvarlı dükkân
        s = tas_duvar(0, W, 0, H, '#B25A42', '#96432F', '#C9745A', 118, 44, 8, .65, .75) + r(0, 60, W, 40, '#5E6A72') + r(0, 96, W, 8, '#000', 0, .2) + ''.join(raf(X, Y, 430, 4, 36, i * 2, '#3A2A2A') for i, (X, Y) in enumerate(((20, 400), (20, 640), (1150, 400), (1150, 640)))) + ''.join(l(f'M{X} 0 V150', '#22262E', 6) + p(f'M{X-60} 196 q0 -50 60 -50 q60 0 60 50 Z', '#22262E') + el(X, 198, 52, 9, '#FFF1C0') + p(f'M{X-54} 200 H{X+54} L{X+190} 760 H{X-190} Z', '#FFE7A6', .12) for X in (240, 1360))
    elif ad == 't4':                                      # Kapalıçarşı
        s = tas_duvar(0, W, 0, H, '#E6BE84', '#D09E62', '#F2D29C', 128, 50, 4, .5, .45)
        for X in (30, 1190): s += p(f'M{X-22} {H} V330 a212 200 0 0 1 424 0 V{H} Z', '#2E6C93') + l(f'M{X-10} {H} V330 a200 188 0 0 1 400 0 V{H}', '#F3EAD6', 9, 1, 'stroke-dasharray="4 24"') + p(f'M{X} {H} V330 a190 178 0 0 1 380 0 V{H} Z', '#8E6238') + raf(X, 480, 380, 3, 40, X // 200, '#D9B26A') + raf(X, 740, 380, 3, 40, X // 200 + 3, '#D9B26A')
        s += ''.join(lamba_cini(X, Y, q, a, b, e) for X, Y, q, a, b, e in ((470, 150, 48, '#D0453A', '#F4C04C', '#FFF1D0'), (1130, 150, 48, '#2E86AB', '#F4C04C', '#FFF1D0'), (640, 70, 34, '#4F9A62', '#F4C04C', '#FFF1D0'), (960, 70, 34, '#E08A2C', '#FFF1D0', '#B5382C')))
    elif ad == 't5':                                      # lüks butik
        d = rad('sp', '#FFE7A6', .55); s = r(0, 0, W, H, '#2C3860') + ''.join(cerceve(20 + i * 262, y, 236, 420, '#C9A24A', 5, 4, .75) for i in range(6) for y in (30, 480))
        for X in (60, 1170): s += r(X - 14, 210, 398, 640, '#C9A24A', 8) + r(X, 224, 370, 612, '#1A2138', 4) + ''.join(el(X + 185, y - 90, 200, 120, 'url(#sp)') + saatler(X, y, 370, 2, 46, i * 2 + X) + r(X, y, 370, 12, '#D9B24A') for i, y in enumerate((420, 624, 828))) + parla(X, 224, 370, 612, .08)
        s += l('M800 -10 V60', '#C9A24A', 8) + ''.join(l(f'M800 60 Q{800+q*.5} 170 {800+q} 110', '#C9A24A', 8) + r(800 + q - 9, 72, 18, 38, '#FFF6E0', 3) + c(800 + q, 60, 48, '#FFE7A6', .28) + c(800 + q, 60, 12, '#FFF1C0') for q in (-190, -100, 100, 190))
    elif ad == 'c1':                                      # pırıl pırıl vitrin
        d = gr('pc', (0, '#9CD3EA'), (1, '#E3F4F8')); s = r(0, 0, W, H, '#F3E9D6') + ''.join(r(X - 18, 90, 446, 700, '#FFF', 6) + r(X, 108, 410, 664, 'url(#pc)') + r(X, 560, 410, 212, '#A9CFA8') + ''.join(c(X + 40 + j * 82, 560 - (j % 2) * 24, 60, '#7DB88A') for j in range(5)) + r(X + 198, 108, 14, 664, '#FFF') + r(X, 360, 410, 14, '#FFF') + parla(X, 108, 410, 664, .3) + r(X - 34, 790, 478, 26, '#FFF', 4) for X in (30, 1160)) + ''.join(pirilti(X, Y, q) for X, Y, q in ((130, 220, 46), (330, 470, 30), (1480, 230, 50), (1270, 520, 32), (560, 130, 26), (1060, 120, 30)))
    else:                                                 # temizlik dolabı
        s = r(0, 0, W, H, '#7FB7C4') + ''.join(r(i * 134 + 3, j * 134 + 3, 128, 128, '#8FC4D0' if (i + j) % 3 else '#A3D2DC', 6) for i in range(12) for j in range(9))
        for X in (40, 1180):
            for y in (430, 730):
                s += ''.join(r(X + 14 + i * 74, y - h, 56, h, f, 10) + r(X + 30 + i * 74, y - h - 26, 24, 30, '#FFF', 4) + r(X + 14 + i * 74, y - h * .62, 56, h * .34, '#FFF', 0, .85) for i, (h, f) in enumerate(((150, '#E8703A'), (120, '#4F9A62'), (164, '#F4C04C'), (134, '#8A4A86'), (150, '#D0453A')))) + r(X, y, 384, 18, '#FFF', 4) + r(X, y + 18, 384, 9, '#000', 0, .14)
        s += ''.join(pirilti(X, Y, q) for X, Y, q in ((520, 180, 34), (1090, 160, 40), (1130, 560, 24), (470, 600, 26)))
    return out(s + r(0, 0, W, H, 'url(#kz)'), ORTAK + d + '<radialGradient id="kz" cx=".5" cy=".42" r=".75"><stop offset=".45" stop-color="#1A1020" stop-opacity="0"/><stop offset="1" stop-color="#1A1020" stop-opacity=".30"/></radialGradient>')
def on(ad):
    if ad == 't1': s = r(0, 1040, W, 160, '#B98A4E') + ''.join(r(0, 1040 + i * 54, W, 6, '#8A5E33') for i in range(1, 3)) + r(0, 1010, W, 36, '#D9AC6A') + p('M120 1012 L190 930 H1410 L1480 1012 Z', '#2E6C93') + ''.join(f'<g transform="translate({250+i*157} 1004) scale(1 .62)">' + watch(0, -66, 34, *SAATLER[i % 6]) + '</g>' for i in range(8)) + r(1290, 1070, 230, 84, '#F4C04C', 4) + t(1405, 1128, 46, '100 TL', '#2A2200', 1)
    elif ad == 't2': s = tezgah('#8A5A34', '#5A3420') + cay(290, 1016, 1.1) + yastik(1220, 1016, '#A3271F', '#6E1B18', SAATLER[2]) + r(420, 960, 120, 58, '#3A3F4A', 8) + r(430, 966, 100, 18, '#A9CFA8', 3)
    elif ad == 't3': s = tezgah('#3A2F38', '#1E1820', '#C9BDB4') + yastik(300, 1016, '#2E6C93', '#1C4664', SAATLER[0]) + r(1170, 996, 210, 22, '#D9B24A', 5) + f'<circle cx="1200" cy="944" r="52" fill="#DDF0F5" fill-opacity=".55" stroke="#22262E" stroke-width="12"/>' + l('M1238 980 L1310 1012', '#22262E', 18) + cay(1450, 1016, 1.0)
    elif ad == 't4': s = tezgah('#2E6C93', '#1C4664', '#E9C878') + yastik(290, 1016, '#7E2B2B', '#5A1C1C', SAATLER[1]) + yastik(1310, 1016, '#7E2B2B', '#5A1C1C', SAATLER[4])
    elif ad == 't5': s = tezgah('#17181F', '#C9A24A', '#3A3B46') + r(0, 1016, W, 6, '#D9B24A') + yastik(300, 1016, '#F3EDE0', '#CFC4B0', SAATLER[0]) + p('M1250 900 h120 q0 74 -40 84 v14 h30 v18 h-100 v-18 h30 v-14 q-40 -10 -40 -84 Z', '#E8C25A') + l('M1250 912 q-44 0 -34 34 q8 22 44 24 M1370 912 q44 0 34 34 q-8 22 -44 24', '#E8C25A', 10) + yildiz(1310, 936, 20, '#FFF4DC')
    else:
        a, b = ('#4F9A62', '#D0453A') if ad == 'c1' else ('#E8703A', '#2E6C93')
        s = tezgah('#F3EDE0', '#CFC4B0', '#FFFFFF') + kova(270, 1022, 2.3, '#8FD0E4') + ''.join(c(X, Y, q, '#FFF', .92) for X, Y, q in ((214, 884, 28), (258, 868, 34), (304, 880, 30), (334, 898, 20), (190, 902, 18))) + p('M1230 1016 V900 q0 -34 28 -40 v-30 h44 v30 q28 6 28 40 V1016 Z', a) + r(1230, 926, 100, 60, '#FFF', 4, .9) + p('M1246 832 h70 v-34 h-96 q-20 0 -24 20 h30 q0 14 20 14 Z', b) + p('M1390 1016 q-8 -50 60 -56 q70 -6 90 56 Z', '#F4C04C') + pirilti(1160, 930, 26)
    return out(s)
if __name__ == '__main__':
    for a in (sys.argv[1:] or ['t1', 't2', 't3', 't4', 't5', 'c1', 'c2']): save(f'{a}_arka.png', arka(a)); save(f'{a}_on.png', on(a))
