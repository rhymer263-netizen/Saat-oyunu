"""İçten fotoğraf: ön camdan manzara, göğüs, direksiyon, koltuklar. Renkler ve parçalar arabaya göre değişir."""
import math, re, sys, os
from sokak import r, p, l, c, t, W, H, save
import bogaz
K = '#0D0D12'                                             # ince çizgi rengi
def vent(x, y, q, ring='#C9CED6', spin=0):
    s = c(x, y + 5, q + 5, '#000', .35) + c(x, y, q, ring) + c(x, y, q - 5, '#5C616B') + c(x, y, q - 9, '#101116')
    for k in range(9): a = spin + k * 2 * math.pi / 9; s += p(f'M{x+q*.2*math.cos(a)} {y+q*.2*math.sin(a)} L{x+(q-11)*math.cos(a-.17)} {y+(q-11)*math.sin(a-.17)} A{q-11} {q-11} 0 0 1 {x+(q-11)*math.cos(a+.17)} {y+(q-11)*math.sin(a+.17)} Z', '#4A4E58')
    return s + c(x, y, q * .24, ring) + c(x, y, q * .16, '#24262C') + p(f'M{x-q+3} {y} A{q-3} {q-3} 0 0 1 {x} {y-q+3} L{x} {y-q+7} A{q-7} {q-7} 0 0 0 {x-q+7} {y} Z', '#FFF', .5)
def clock(x, y, q, rim='#D9B24A', face='#FBF4E2'):
    s = c(x, y + 4, q + 3, '#000', .35) + c(x, y, q, rim) + c(x, y, q * .84, face)
    for k in range(12): a = k * math.pi / 6; s += l(f'M{x+q*.74*math.sin(a)} {y-q*.74*math.cos(a)} L{x+q*(.56 if k%3==0 else .64)*math.sin(a)} {y-q*(.56 if k%3==0 else .64)*math.cos(a)}', '#2A2620', q * (.09 if k % 3 == 0 else .05))
    for a, n, w in ((305, .44, .11), (60, .62, .08)): a = math.radians(a); s += l(f'M{x} {y} L{x+q*n*math.sin(a)} {y-q*n*math.cos(a)}', '#2A2620', q * w)
    return s + c(x, y, q * .08, '#C8372D') + p(f'M{x-q*.6} {y+q*.2} L{x+q*.1} {y-q*.68} h{q*.24} L{x-q*.4} {y+q*.42} Z', '#FFF', .3)
def quilt(pid, d, col, lo, hi, ink, st=58, ang=1.0):
    """Baklava dikişli deri."""
    s = f'<clipPath id="{pid}"><path d="{d}"/></clipPath>' + p(d, col); g = ''
    for k in range(-40, 60):
        X = k * st; g += l(f'M{X} 880 L{X+360*ang} 1240', lo, 4, .85) + l(f'M{X} 880 L{X-360*ang} 1240', lo, 4, .85) + l(f'M{X+3} 878 L{X+3+360*ang} 1238', hi, 1.8, .5) + l(f'M{X+3} 878 L{X+3-360*ang} 1238', hi, 1.8, .5)
    return s + f'<g clip-path="url(#{pid})">{g}</g>' + l(d, ink, 3, .8)
def wheel(x, y, q, logo, rim='#1B1C22', hi='#3A3D47', dik='#C8323A', metal='#C2C8D0'):
    fl = y + q * .86                                      # altı düz simit
    dis = lambda o: f'M{x-o*.52} {fl+o-q} A{o} {o} 0 1 1 {x+o*.52} {fl+o-q} Z'; ic = lambda o: f'M{x-o*.52} {fl-(q-o)} A{o} {o} 0 1 1 {x+o*.52} {fl-(q-o)} Z'
    i = q * .80; s = f'<path d="{dis(q)} {ic(i)}" transform="translate(0 14)" fill="#000" fill-opacity=".30" fill-rule="evenodd"/>'
    s += p(f'M{x-i*.97} {y+q*.02} Q{x-q*.5} {y-q*.10} {x-q*.30} {y-q*.17} H{x+q*.30} Q{x+q*.5} {y-q*.10} {x+i*.97} {y+q*.02} L{x+i*.95} {y+q*.22} Q{x+q*.5} {y+q*.24} {x+q*.24} {y+q*.40} H{x-q*.24} Q{x-q*.5} {y+q*.24} {x-i*.95} {y+q*.22} Z', '#24262E')
    s += p(f'M{x-q*.17} {y+q*.3} H{x+q*.17} L{x+q*.24} {fl-q*.16} H{x-q*.24} Z', metal) + p(f'M{x-q*.09} {y+q*.36} H{x+q*.09} L{x+q*.13} {fl-q*.17} H{x-q*.13} Z', '#24262E')
    for d in (-1, 1):
        s += p(f'M{x+d*q*.36} {y-q*.08} Q{x+d*q*.55} {y-q*.04} {x+d*q*.72} {y+q*.05} L{x+d*q*.70} {y+q*.17} Q{x+d*q*.5} {y+q*.17} {x+d*q*.36} {y+q*.2} Z', metal) + p(f'M{x+d*q*.39} {y-q*.045} Q{x+d*q*.55} {y-q*.01} {x+d*q*.69} {y+q*.07} L{x+d*q*.675} {y+q*.145} Q{x+d*q*.5} {y+q*.14} {x+d*q*.39} {y+q*.165} Z', '#15161B')
        s += ''.join(c(x + d * q * (.45 + .085 * k), y + q * (.065 + .012 * k), q * .025, '#DDE2E8') for k in range(3))
    s += f'<path d="{dis(q)} {ic(i)}" fill="{rim}" fill-rule="evenodd"/>' + l(dis(q), K, 3) + l(ic(i), K, 3) + l(ic(q * .835), dik, 2.6, .95, 'stroke-dasharray="9 7"')
    a0, a1 = math.radians(205), math.radians(318); m = q * .925; s += l(f'M{x+m*math.cos(a0)} {y+m*math.sin(a0)} A{m} {m} 0 0 1 {x+m*math.cos(a1)} {y+m*math.sin(a1)}', hi, q * .055)
    s += r(x - q * .035, y - q * .985, q * .07, q * .175, dik, 3)
    s += p(f'M{x-q*.32} {y-q*.17} Q{x} {y-q*.27} {x+q*.32} {y-q*.17} L{x+q*.27} {y+q*.25} Q{x} {y+q*.40} {x-q*.27} {y+q*.25} Z', '#2E3039') + l(f'M{x-q*.32} {y-q*.17} Q{x} {y-q*.27} {x+q*.32} {y-q*.17} L{x+q*.27} {y+q*.25} Q{x} {y+q*.40} {x-q*.27} {y+q*.25} Z', K, 2.6)
    return s + c(x, y + q * .04, q * .135, metal) + c(x, y + q * .04, q * .112, '#15161B') + t(x, y + q * .04 + q * .062, q * .175, logo, '#F2F4F7', 0)
def g63():
    kir, koyu, acik = '#A8242F', '#6E1420', '#D8515A'; g1, g2, g3 = '#26272E', '#1A1B20', '#3B3D47'
    man = re.sub(r'^<svg[^>]*>|</svg>$', '', bogaz.scene(h=372, g=640, k=1.0, off=-60, dx=-130, dal=0))
    on = 'M322 128 Q800 92 1278 128 Q1300 131 1306 152 L1398 505 Q1400 520 1384 520 L216 520 Q200 520 202 505 L294 152 Q300 131 322 128 Z'
    sol, sag = 'M0 176 L196 156 L92 548 L0 566 Z', 'M1600 176 L1404 156 L1508 548 L1600 566 Z'
    s = '<defs><clipPath id="cam"><path d="%s %s %s"/></clipPath>' % (on, sol, sag)
    s += f'<linearGradient id="gog" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#34363F"/><stop offset=".25" stop-color="{g1}"/><stop offset="1" stop-color="{g2}"/></linearGradient><linearGradient id="ekr" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#1D3A6B"/><stop offset="1" stop-color="#12203F"/></linearGradient>'
    s += '<linearGradient id="isk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".45"/></linearGradient></defs>'
    s += r(0, 0, W, H, '#1D1E24') + f'<g clip-path="url(#cam)">{man}' + p('M430 90 L610 90 L330 560 L150 560 Z M650 90 L700 90 L420 560 L370 560 Z M1130 90 L1230 90 L960 560 L860 560 Z', '#FFF', .13) + '</g>'
    # kaput ucu ve sinyaller
    s += f'<g clip-path="url(#cam)">' + p('M250 530 L300 470 Q800 440 1300 470 L1350 530 Z', '#1C1D22') + p('M300 470 Q800 440 1300 470 L1304 477 Q800 448 296 477 Z', '#4A4D57') + l('M560 455 L536 530 M1040 455 L1064 530', K, 4) + r(338, 448, 66, 20, '#F0962C', 6) + r(1196, 448, 66, 20, '#F0962C', 6) + r(338, 448, 66, 6, '#FFD08A', 4) + r(1196, 448, 66, 6, '#FFD08A', 4) + '</g>'
    s += l(on, K, 7) + l(sol, K, 6) + l(sag, K, 6)
    # tavan, güneşlikler, ayna, direkler
    s += p('M0 0 H1600 V150 L1404 132 Q800 60 196 132 L0 150 Z', '#33353D') + p('M0 150 L196 132 Q800 60 1404 132 L1600 150 V164 L1404 146 Q800 74 196 146 L0 164 Z', '#121318')
    for d in (-1, 1):
        X = 800 + d * 330; s += p(f'M{X-205} {52+(12 if d<0 else 0)} Q{X} {34} {X+205} {52+(0 if d<0 else 12)} L{X+198} {110+(0 if d<0 else 22)} Q{X} 92 {X-198} {110+(22 if d<0 else 0)} Z', '#454852') + l(f'M{X-188} {104+(18 if d<0 else 0)} Q{X} 86 {X+188} {104+(0 if d<0 else 18)}', '#5C606C', 4)
        s += p(f'M{800+d*500} 134 L{800+d*610} 146 L{800+d*712} 560 L{800+d*600} 530 Z', '#2B2D34') + p(f'M{800+d*500} 134 L{800+d*516} 135 L{800+d*618} 532 L{800+d*600} 530 Z', '#4A4D58')
    s += r(716, 0, 168, 58, '#454852', 16) + r(734, 12, 58, 26, '#FFE9AE', 8) + r(808, 12, 58, 26, '#24262C', 8) + r(792, 56, 16, 64, '#15161B')
    s += r(640, 112, 320, 92, '#15161B', 26) + r(650, 121, 300, 74, '#9CC3CE', 20) + p('M700 195 L774 121 h52 L752 195 Z M850 195 L924 121 h14 L864 195 Z', '#FFF', .35) + r(650, 172, 300, 23, '#5D8791', 0, .5) + l('M664 112 H936', '#4A4D58', 4)
    # nazar boncuğu
    s += l('M800 204 V262', '#8E2A36', 4) + c(800, 286, 27, '#1E4FA8') + c(800, 286, 19, '#F7FAFC') + c(800, 286, 12.5, '#6EB6E0') + c(800, 286, 6.5, '#10131C') + c(791, 275, 5, '#FFF', .75) + r(794, 312, 12, 12, '#D9B24A', 3) + ''.join(l(f'M{800+k*3.4} 324 L{800+k*5.4} 372', '#B8303C', 3.6) for k in range(-2, 3))
    # göğüs
    gg = 'M96 548 Q240 500 420 498 H1180 Q1360 500 1504 548 L1560 640 L1540 850 Q1300 822 1000 828 H600 Q300 822 60 850 L40 640 Z'
    s += p('M0 560 L96 540 L70 860 L0 880 Z M1600 560 L1504 540 L1530 860 L1600 880 Z', '#15161B') + p(gg, 'url(#gog)') + p('M96 548 Q240 500 420 498 H1180 Q1360 500 1504 548 L1510 560 Q1360 514 1180 512 H420 Q240 514 90 560 Z', '#50535F') + l(gg, K, 3)
    s += l('M112 586 Q260 540 420 534 H1180 Q1340 540 1488 586', kir, 3, .95, 'stroke-dasharray="12 8"')
    # yolcu tarafı: kulp, ahşap/karbon şerit
    s += p('M1010 640 H1500 L1512 742 Q1250 726 1000 730 Z', '#3A2A24') + ''.join(l(f'M1008 {650+k*13} Q1250 {646+k*13+(k%3)*3} 1506 {654+k*13}', '#6B4A38', 3, .55) for k in range(7)) + l('M1008 640 H1500', '#C9CED6', 4) + l('M1000 731 Q1250 727 1512 743', '#C9CED6', 4) + l('M1000 742 Q1250 738 1514 754', '#FF4A55', 6, .95) + l('M1000 742 Q1250 738 1514 754', '#FF4A55', 20, .18)
    s += p('M1080 596 Q1082 566 1112 566 H1380 Q1412 566 1416 598 L1418 616 H1386 Q1384 596 1366 596 H1128 Q1112 596 1110 616 H1078 Z', '#15161B') + l('M1090 594 Q1094 574 1114 574 H1378 Q1402 574 1406 594', '#5C606C', 5) + r(1160, 566, 172, 30, kir, 0, .9) + l('M1160 581 H1332', acik, 2.6, .8, 'stroke-dasharray="8 6"')
    # çift ekran tek cam altında
    s += r(262, 546, 744, 176, '#000', 26, .3, 'transform="translate(0 10)"') + r(262, 542, 744, 176, '#0B0C10', 26) + f'<rect x="262" y="542" width="744" height="176" rx="26" fill="none" stroke="#5C606C" stroke-width="4"/>'
    s += r(280, 558, 330, 144, 'url(#ekr)', 14)
    for X, n, col, a in ((356, '0', '#FF5A5F', 215), (534, 'P', '#7FD0F0', 250)): s += c(X, 632, 52, '#0C1428') + l(f'M{X-37} {632+37} A52 52 0 1 1 {X+37} {632+37}', '#33528A', 7) + l(f'M{X-37} {632+37} A52 52 0 0 1 {X-48} 612', col, 7) + t(X, 646, 38, n, '#FFF', 0)
    s += t(445, 604, 18, '19:01', '#CFE4F5', 1) + p('M424 684 L438 622 h14 L466 684 Z', '#3E6AAE') + l('M445 676 v-12 M445 654 v-10 M445 634 v-7', '#FFF', 4)
    s += r(628, 558, 360, 144, '#D9E6D2', 14) + p('M640 558 H790 Q760 620 700 640 T628 690 V572 Q628 558 640 558 Z', '#7FB9D2') + l('M700 702 Q730 640 800 640 T900 592 T988 580', '#FFF', 13) + l('M860 702 Q850 650 880 606 T900 558 M760 702 Q800 676 988 668', '#FFF', 8) + l('M742 652 Q766 640 800 640 Q862 640 884 620', '#2F7BE0', 8) + c(742, 653, 12, '#FFF') + c(742, 653, 8, '#2F7BE0') + p('M886 622 q-17 -20 -17 -31 a17 17 0 0 1 34 0 q0 11 -17 31 Z', '#D8323C') + c(886, 591, 6.5, '#FFF') + r(640, 568, 118, 32, '#15161B', 9, .85) + t(699, 591, 19, 'BOĞAZ', '#FFF', 1)
    s += p('M300 558 h90 L330 702 H294 Q280 702 280 688 V572 Q280 558 294 558 Z M640 558 h60 L650 702 H640 Q628 702 628 690 V572 Q628 558 640 558 Z', '#FFF', .10)
    # orta konsol
    kon = 'M640 734 H960 L990 850 L1010 1200 H590 L610 850 Z'; s += p(kon, '#202127') + l(kon, K, 3) + p('M652 742 H948 L956 836 H644 Z', '#2E3039') + vent(700, 789, 41) + vent(900, 789, 41, spin=.3) + clock(800, 787, 35)
    s += r(636, 850, 328, 46, '#15161B', 12) + ''.join(r(648 + k * 62, 859, 54, 28, '#C2C8D0' if k != 2 else '#C8323A', 7) + r(648 + k * 62, 859, 54, 8, '#FFF', 5, .45) for k in range(5)) + ''.join(l(f'M{662+k*62} 875 h26', '#2A2C33', 4) for k in range(5) if k != 2) + p('M795 866 h10 v7 h-10 Z M790 875 h20 v5 h-20 Z', '#FFF')
    s += p('M632 912 H968 L978 1040 H622 Z', '#3A2A24') + ''.join(l(f'M{630-k*1.4} {926+k*17} Q800 {920+k*17+(k%2)*6} {970+k*1.4} {928+k*17}', '#6B4A38', 3, .55) for k in range(7)) + l('M632 912 H968', '#C9CED6', 4)
    s += r(734, 930, 132, 92, '#15161B', 18) + f'<rect x="734" y="930" width="132" height="92" rx="18" fill="none" stroke="#C9CED6" stroke-width="4"/>' + p('M750 1008 L800 942 h26 L776 1008 Z', '#FFF', .13)
    for X in (680, 920): s += c(X, 976, 36, '#C9CED6') + c(X, 976, 31, '#0E0F13') + p(f'M{X-28} 984 a28 28 0 0 0 56 0 q-28 14 -56 0 Z', '#33353D')
    # kapılar
    for d in (-1, 1):
        m = lambda q: 800 + d * q
        s += p(f'M{m(800)} 868 L{m(738)} 852 L{m(706)} 1200 H{m(800)} Z', '#24262D') + p(f'M{m(800)} 900 L{m(752)} 890 L{m(738)} 1010 L{m(800)} 1030 Z', kir) + l(f'M{m(800)} 912 L{m(760)} 903 L{m(748)} 1000 L{m(800)} 1016', acik, 2.6, .8, 'stroke-dasharray="9 7"') + l(f'M{m(738)} 852 L{m(706)} 1200', K, 4)
        s += vent(m(690), 676, 38, spin=.2)
    # koltuklar
    for d in (-1, 1):
        m = lambda q: f'{800+d*q}'
        dis = f'M{m(214)} 1200 L{m(232)} 1010 Q{m(240)} 948 {m(300)} 936 Q{m(460)} 912 {m(610)} 936 Q{m(672)} 948 {m(684)} 1010 L{m(716)} 1200 Z'; ic = f'M{m(300)} 1200 L{m(312)} 1016 Q{m(316)} 976 {m(352)} 970 Q{m(460)} 954 {m(560)} 970 Q{m(598)} 976 {m(604)} 1016 L{m(622)} 1200 Z'
        s += p(dis, '#000', .35, 'transform="translate(0 -14)"') + p(dis, kir) + p(f'M{m(232)} 1010 Q{m(240)} 948 {m(300)} 936 Q{m(460)} 912 {m(610)} 936 Q{m(672)} 948 {m(684)} 1010 Q{m(668)} 964 {m(606)} 952 Q{m(460)} 930 {m(304)} 952 Q{m(248)} 962 {m(232)} 1010 Z', acik) + l(dis, K, 3.5)
        s += quilt('ql' if d < 0 else 'qr', ic, '#8F1C28', koyu, acik, K, 62, .9) + l(ic, '#F0A0A0', 2.6, .55, 'stroke-dasharray="10 8"')
    s += p('M628 1062 Q800 1040 972 1062 L992 1200 H608 Z', kir) + p('M628 1062 Q800 1040 972 1062 L974 1078 Q800 1056 626 1078 Z', acik) + l('M628 1062 Q800 1040 972 1062 L992 1200 H608 Z', K, 3.5) + l('M800 1052 V1200', koyu, 5) + l('M646 1084 L632 1200 M954 1084 L968 1200', '#F0A0A0', 2.6, .6, 'stroke-dasharray="10 8"')
    s += wheel(446, 762, 218, 'M') + r(0, 960, W, 240, 'url(#isk)')
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}</svg>'
if __name__ == '__main__': from yol import OUT; save(OUT + '/mersedis_g63_foto_ic.png', g63())
