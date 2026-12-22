"""Her aracın içten fotoğrafı: ön camda kendi manzarası, kendi göğsü, direksiyonu ve koltukları."""
import math, re, random, sys
from sokak import r, p, l, c, t, W, H, save, street
from ic import vent, clock, quilt, wheel, K
import manzara as m
from bogaz import scene as bogaz
def ici(svg): return re.sub(r'^<svg[^>]*>|</svg>$', '', svg)
def lg(i, *st): return f'<linearGradient id="{i}" x1="0" y1="0" x2="0" y2="1">' + ''.join(f'<stop offset="{o}" stop-color="{f}"/>' for o, f in st) + '</linearGradient>'
def cer(x, y, w, h, rx, f, s, sw): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{f}" stroke="{s}" stroke-width="{sw}"/>'
def kvent(x, y, w, h, cr='#C9CED6', n=4):
    return cer(x, y, w, h, 9, '#101116', cr, 4) + ''.join(r(x + 7, y + 7 + j * (h - 12) / n, w - 14, (h - 12) / n * .45, '#4A4E58', 2) for j in range(n)) + r(x + w / 2 - 3, y + 6, 6, h - 12, '#6A6F7B', 2)
def kadran(x, y, q, face, ink, a, col, n=8, lab='', rim='#8A909C', s0=-130, s1=130):
    s = c(x, y, q, rim) + c(x, y, q - 4, face)
    for k in range(n + 1): b = math.radians(s0 + (s1 - s0) * k / n); s += l(f'M{x+(q-9)*math.sin(b)} {y-(q-9)*math.cos(b)} L{x+(q-(20 if k%2==0 else 15))*math.sin(b)} {y-(q-(20 if k%2==0 else 15))*math.cos(b)}', ink, 3.4 if k % 2 == 0 else 2)
    b = math.radians(a); return s + (t(x, y + q * .56, q * .25, lab, ink, 0) if lab else '') + l(f'M{x-q*.16*math.sin(b)} {y+q*.16*math.cos(b)} L{x+q*.70*math.sin(b)} {y-q*.70*math.cos(b)}', col, q * .075) + c(x, y, q * .12, '#15161B') + p(f'M{x-q*.7} {y+q*.1} A{q*.72} {q*.72} 0 0 1 {x+q*.1} {y-q*.7} L{x+q*.02} {y-q*.52} A{q*.52} {q*.52} 0 0 0 {x-q*.52} {y+q*.08} Z', '#FFF', .12)
def harita(x, y, w, h, yer, i, koyu=False):
    a, b, d, e = ('#24324A', '#1C4A6A', '#3E5472', '#7FD0F0') if koyu else ('#D9E6D2', '#7FB9D2', '#FFFFFF', '#2F7BE0')
    s = f'<clipPath id="hr{i}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="12"/></clipPath><g clip-path="url(#hr{i})">' + r(x, y, w, h, a) + p(f'M{x} {y} H{x+w*.42} Q{x+w*.34} {y+h*.5} {x+w*.18} {y+h*.62} T{x} {y+h} Z', b)
    s += l(f'M{x+w*.16} {y+h} Q{x+w*.3} {y+h*.56} {x+w*.5} {y+h*.56} T{x+w*.78} {y+h*.24} T{x+w} {y+h*.14}', d, h * .085) + l(f'M{x+w*.64} {y+h} Q{x+w*.6} {y+h*.66} {x+w*.72} {y+h*.34} T{x+w*.78} {y} M{x+w*.36} {y+h} Q{x+w*.5} {y+h*.82} {x+w} {y+h*.76}', d, h * .05)
    s += l(f'M{x+w*.32} {y+h*.64} Q{x+w*.4} {y+h*.56} {x+w*.5} {y+h*.56} Q{x+w*.58} {y+h*.555} {x+w*.645} {y+h*.42}', e, h * .055) + c(x + w * .32, y + h * .64, h * .075, '#FFF') + c(x + w * .32, y + h * .64, h * .05, e)
    s += p(f'M{x+w*.65} {y+h*.42} q{-h*.12} {-h*.14} {-h*.12} {-h*.215} a{h*.12} {h*.12} 0 0 1 {h*.24} 0 q0 {h*.075} {-h*.12} {h*.215} Z', '#D8323C') + c(x + w * .65, y + h * .21, h * .045, '#FFF')
    q = len(yer) * h * .105 + 26; return s + r(x + 9, y + h - h * .25 - 7, q, h * .25, '#15161B', 7) + t(x + 9 + q / 2, y + h - h * .25 - 7 + h * .175, h * .145, yer, '#FFF', 1) + '</g>'
def dijital(x, y, w, h, a, b, no='P', saat='10:24'):
    s = ''
    for X, n, col, ang in ((x + w * .23, '0', a, 215), (x + w * .77, no, b, 250)): q = h * .36; s += c(X, y + h * .52, q, '#0C1428') + l(f'M{X-q*.72} {y+h*.52+q*.72} A{q} {q} 0 1 1 {X+q*.72} {y+h*.52+q*.72}', '#33528A', 7) + l(f'M{X-q*.72} {y+h*.52+q*.72} A{q} {q} 0 0 1 {X-q*.93} {y+h*.52-q*.38}', col, 7) + t(X, y + h * .52 + q * .28, q * .74, n, '#FFF', 0)
    return s + t(x + w / 2, y + h * .30, h * .125, saat, '#CFE4F5', 1) + p(f'M{x+w*.44} {y+h*.88} L{x+w*.485} {y+h*.44} h{w*.03} L{x+w*.56} {y+h*.88} Z', '#3E6AAE') + l(f'M{x+w*.5} {y+h*.82} v{-h*.08} M{x+w*.5} {y+h*.66} v{-h*.07}', '#FFF', 4)
def parla(x, y, w, h, o=.10): return p(f'M{x+w*.10} {y} h{w*.16} L{x+w*.14} {y+h} h{-w*.10} Z', '#FFF', o)
# ---------------------------------------------------------------- süs, direksiyon, koltuk çeşitleri
def sus(k):
    ip = l('M800 204 V262', '#8E2A36', 4)
    if k == 'nazar': return ip + c(800, 286, 27, '#1E4FA8') + c(800, 286, 19, '#F7FAFC') + c(800, 286, 12.5, '#6EB6E0') + c(800, 286, 6.5, '#10131C') + c(791, 275, 5, '#FFF', .75) + r(794, 312, 12, 12, '#D9B24A', 3) + ''.join(l(f'M{800+q*3.4} 324 L{800+q*5.4} 372', '#B8303C', 3.6) for q in range(-2, 3))
    if k == 'cam': return l('M800 204 V240', '#F4F4F0', 3) + ''.join(p(f'M{800-w} {y} L800 {y-h_} L{800+w} {y} Z', '#2F8A4E') for w, y, h_ in ((20, 270, 34), (28, 296, 40), (36, 324, 44))) + r(794, 322, 12, 14, '#7A4A26') + t(800, 314, 13, 'ÇAM', '#EAF7E4', 1)
    if k == 'tespih': return ''.join(c(800 + 24 * math.sin(a), 262 - 56 * math.cos(a), 6.4, '#C9822E') + c(798 + 24 * math.sin(a), 260 - 56 * math.cos(a), 2, '#FFE3A8') for a in [i * 2 * math.pi / 22 for i in range(22)]) + r(796, 318, 8, 22, '#E8B93E', 3) + ''.join(l(f'M800 338 L{800+q*4} 374', '#8E2A36', 3) for q in (-2, -1, 0, 1, 2))
    if k == 'saat': return l('M800 204 V250', '#D9B24A', 4) + c(800, 256, 8, '#D9B24A') + clock(800, 292, 32)
    if k == 'zar': return ''.join(l(f'M800 204 L{x+17} {y}', '#F4F4F0', 3) + f'<g transform="rotate({a} {x+17} {y+17})">' + r(x, y, 36, 36, '#F7F4EC', 7) + ''.join(c(x + 18 + u * 10, y + 18 + v * 10, 3.6, '#1A1B20') for u, v in ((-1, -1), (1, 1), (0, 0), (-1, 1), (1, -1))) + '</g>' for x, y, a in ((762, 248, -12), (806, 272, 10)))
    return ''
def eskidirek(x, y, q):
    s = f'<circle cx="{x}" cy="{y+12}" r="{q}" fill="none" stroke="#000" stroke-width="22" opacity=".3"/>' + p(f'M{x-q*.95} {y-q*.04} L{x-q*.30} {y-q*.20} H{x+q*.30} L{x+q*.95} {y-q*.04} L{x+q*.93} {y+q*.16} L{x+q*.32} {y+q*.30} H{x-q*.32} L{x-q*.93} {y+q*.16} Z', '#26262C') + l(f'M{x-q*.90} {y+q*.01} L{x-q*.30} {y-q*.14} H{x+q*.30} L{x+q*.90} {y+q*.01}', '#4A4A54', 5)
    s += f'<circle cx="{x}" cy="{y}" r="{q}" fill="none" stroke="{K}" stroke-width="27"/><circle cx="{x}" cy="{y}" r="{q}" fill="none" stroke="#2A2A31" stroke-width="21"/>' + l(f'M{x-q*.80} {y-q*.62} A{q*1.01} {q*1.01} 0 0 1 {x+q*.46} {y-q*.90}', '#565662', 6)
    s += ''.join(l(f'M{x+(q-10)*math.cos(a)} {y+(q-10)*math.sin(a)} L{x+(q+10)*math.cos(a)} {y+(q+10)*math.sin(a)}', '#15151A', 2.4, .8) for a in [i * math.pi / 30 for i in range(60)])
    return s + r(x - q * .34, y - q * .17, q * .68, q * .44, '#34343D', 14) + r(x - q * .30, y - q * .13, q * .60, q * .05, '#565662', 4) + c(x, y + q * .06, q * .12, '#C2C8D0') + c(x, y + q * .06, q * .09, '#7A1E2C') + t(x, y + q * .11, q * .14, 'T', '#FFF', 0)
def koltuk(d, kir, acik, koyu, desen, dik):
    m_ = lambda q: f'{800+d*q}'
    dis = f'M{m_(214)} 1200 L{m_(232)} 1010 Q{m_(240)} 948 {m_(300)} 936 Q{m_(460)} 912 {m_(610)} 936 Q{m_(672)} 948 {m_(684)} 1010 L{m_(716)} 1200 Z'; ic_ = f'M{m_(300)} 1200 L{m_(312)} 1016 Q{m_(316)} 976 {m_(352)} 970 Q{m_(460)} 954 {m_(560)} 970 Q{m_(598)} 976 {m_(604)} 1016 L{m_(622)} 1200 Z'
    s = p(dis, '#000', .35, 'transform="translate(0 -14)"') + p(dis, kir) + p(f'M{m_(232)} 1010 Q{m_(240)} 948 {m_(300)} 936 Q{m_(460)} 912 {m_(610)} 936 Q{m_(672)} 948 {m_(684)} 1010 Q{m_(668)} 964 {m_(606)} 952 Q{m_(460)} 930 {m_(304)} 952 Q{m_(248)} 962 {m_(232)} 1010 Z', acik) + l(dis, K, 3.5); i = 'l' if d < 0 else 'r'
    if desen == 'baklava': s += quilt('q' + i, ic_, koyu[1], koyu[0], acik, K, 62, .9)
    else:
        s += f'<clipPath id="q{i}"><path d="{ic_}"/></clipPath>' + p(ic_, koyu[1]) + f'<g clip-path="url(#q{i})">'; X0 = 800 + d * 460
        if desen == 'kumas':
            for j in range(-12, 13): s += r(X0 + j * 30 - 7, 930, 14, 280, koyu[0]) + r(X0 + j * 30 + 9, 930, 3, 280, acik, 0, .8)
            s += ''.join(l(f'M{X0-200} {950+j*16} h400', koyu[0], 3, .35) for j in range(17))
        elif desen == 'dikey': s += ''.join(l(f'M{X0+j*36} 940 L{X0+j*41} 1200', koyu[0], 6) + l(f'M{X0+j*36+5} 940 L{X0+j*41+5} 1200', acik, 2.4, .7) for j in range(-5, 6))
        elif desen == 'yatay': s += ''.join(l(f'M{X0-200} {990+j*42} Q{X0} {974+j*42} {X0+200} {990+j*42}', koyu[0], 7) + l(f'M{X0-200} {996+j*42} Q{X0} {980+j*42} {X0+200} {996+j*42}', acik, 2.6, .7) for j in range(6))
        elif desen == 'petek': s += ''.join(l('M' + ' L'.join(f'{X0-190+a*40+(b%2)*20+22*math.cos(q*math.pi/3+.52):.0f} {960+b*35+22*math.sin(q*math.pi/3+.52):.0f}' for q in range(7)), dik, 2.4, .5) for a in range(10) for b in range(8))
        elif desen == 'delik': s += ''.join(c(X0 - 180 + a * 20 + (b % 2) * 10, 966 + b * 17, 3, koyu[0]) for a in range(19) for b in range(14))
        s += '</g>' + l(ic_, K, 3, .8)
    return s + l(ic_, dik, 2.6, .6, 'stroke-dasharray="10 8"')
def serit(k, x0, y0, x1, y1, i):
    """Yolcu tarafındaki süs şeridi: ahşap, karbon, alüminyum, düz renk."""
    d = f'M{x0} {y0} H{x1} L{x1+12} {y1+12} Q{(x0+x1)/2} {y1-4} {x0-10} {y1} Z'; s = f'<clipPath id="sr{i}"><path d="{d}"/></clipPath>'
    a, b = {'ahsap': ('#3A2A24', '#6B4A38'), 'ceviz': ('#6B3E22', '#94603A'), 'gri_ahsap': ('#4A4640', '#6E685E'), 'karbon': ('#1A1B20', '#33363F'), 'alu': ('#8A929E', '#B4BBC6'), 'siyah': ('#101116', '#2A2C34')}.get(k, (k, k)); s += p(d, a) + f'<g clip-path="url(#sr{i})">'
    if k in ('ahsap', 'ceviz', 'gri_ahsap'): s += ''.join(l(f'M{x0-12} {y0+8+q*13} Q{(x0+x1)/2} {y0+3+q*13+(q%3)*4} {x1+14} {y0+12+q*13}', b, 3, .6) for q in range(9))
    elif k == 'karbon': s += ''.join(r(x0 - 12 + u * 14, y0 + v * 10, 13, 9, b, 1, .9 if (u + v) % 2 else .25) for u in range(int((x1 - x0) / 14) + 3) for v in range(12))
    elif k == 'alu': s += ''.join(l(f'M{x0-12} {y0+4+q*7} H{x1+14}', b if q % 2 else '#747C88', 1.6, .6) for q in range(18))
    else: s += p(f'M{x0+60} {y1+20} L{x0+150} {y0-4} h60 L{x0+120} {y1+20} Z', '#FFF', .14)
    return s + '</g>'
# ---------------------------------------------------------------- araba içi
CZ = {
 'tofus_sahin': dict(man=lambda: street(g=640, off=150, k=1.0), kaput='#6B1328', kaput2='#C23C41', tavan=('#8A8478', '#A8A294', '#6A6458'), g=('#3A3630', '#2A2723', '#5A544A'), kol='#7A7468', koltuk=('#7A6A58', '#A08E76', ('#5E5042', '#8C7A64'), 'kumas'), dik='#C9B79A', sus='nazar', tip='eski', serit='#4A443C', kapi='#4A443C'),
 'renol_klio': dict(man=lambda: m.tramvay(h=372, g=640, k=1.0, off=-100, tx=520, v='on34'), kaput='#1F4FD0', kaput2='#7FAAF6', tavan=('#5A5E68', '#767B87', '#3E424C'), g=('#2A2C34', '#1D1F25', '#454956'), koltuk=('#2E313A', '#4A4F5C', ('#1E2026', '#3A3E49'), 'yatay'), dik='#4E86EE', sus='cam', tip='yuzen', serit='#1F4FD0', isik='#4E86EE', logo='R', yer='BEYOĞLU', kon='vites', kapi='#1F4FD0', vent='kare'),
 'folks_pasat': dict(man=lambda: m.galata(h=372, g=640, k=1.0, off=0, tx=1040, v='on34'), kaput='#59616D', kaput2='#A9B2BE', tavan=('#B9B4A8', '#D2CDC0', '#98938A'), g=('#2B2C31', '#1E1F23', '#4A4B52'), koltuk=('#B49C7C', '#D4BF9E', ('#8E7858', '#C4AC8A'), 'dikey'), dik='#F3E6CC', sus='tespih', tip='analog2', serit='alu', logo='FV', yer='GALATA', kon='kol', kapi='#B49C7C', vent='kare'),
 'bmv_520i': dict(man=lambda: m.plaza(h=372, g=640, k=1.0, off=80, tx=0, v='on34'), kaput='#404855', kaput2='#7E8A9C', tavan=('#4A4D57', '#646874', '#2E3038'), g=('#26282F', '#1A1B21', '#454954'), koltuk=('#8E1E26', '#C2464E', ('#64141C', '#A62C36'), 'dikey'), dik='#E0B48A', sus=None, tip='kavis', serit='gri_ahsap', isik='#4FA8F0', logo='BMV', yer='LEVENT', kon='kristal', kapi='#8E1E26', vent='ince'),
 'porse_kayen': dict(man=lambda: m.kar(h=372, g=640, k=1.0, off=0, tx=930, v='on34'), kaput='#DDE2E9', kaput2='#FFFFFF', tavan=('#C9B08C', '#E0CBAA', '#A08864'), g=('#4A3626', '#33251A', '#6E543C'), koltuk=('#B48A5C', '#D6AE80', ('#8A6640', '#C49C6C'), 'delik'), dik='#F6E3C4', sus=None, tip='bes', serit='ceviz', logo='PK', yer='ULUDAĞ', kon='kol', kapi='#B48A5C', vent='kare', saat=True),
 'bmv_z4': dict(man=lambda: m.bodrum(h=372, g=640, k=1.0, off=-250, tx=0, v='yan'), kaput='#582590', kaput2='#B07ADC', tavan=None, g=('#24232B', '#191820', '#433F50'), koltuk=('#E8E2D6', '#FFFFFF', ('#C4BCAC', '#F3EEE4'), 'yatay'), dik='#582590', sus=None, tip='kavis', serit='#582590', isik='#B07ADC', logo='BMV', yer='BODRUM', kon='kol', kapi='#E8E2D6', vent='ince'),
 'reync_sport': dict(man=lambda: m.kapadokya(h=372, g=640, k=1.0, off=0, tx=60, v='yan'), kaput='#574E49', kaput2='#A89A8E', tavan=('#D9D0C0', '#EFE8DA', '#B4AA98'), g=('#3A3634', '#282524', '#5C5652'), koltuk=('#C3C7CC', '#EDEFF2', ('#979CA4', '#D6D9DD'), 'delik'), dik='#8E7858', sus=None, tip='yuzen', serit='gri_ahsap', logo='RS', yer='GÖREME', kon='dugme', kapi='#C3C7CC', vent='ince'),
 'avdi_rs6': dict(man=lambda: m.gece(h=372, g=640, k=1.0, off=-60, tx=-60, v='on34'), kaput='#1C2030', kaput2='#6E78A8', tavan=('#1C1D26', '#2C2E3A', '#101118'), g=('#1E1F29', '#14151C', '#3A3C4C'), koltuk=('#1E2029', '#3A3D4C', ('#121319', '#262833'), 'petek'), dik='#E23A48', sus=None, tip='avdi', serit='karbon', isik='#FF3A6A', logo='A', yer='MASLAK', kon='kol', kapi='#262833', vent='ince', gece=True),
 'ferari_f12': dict(man=lambda: m.pist(h=372, g=640, k=1.0, off=-40, tx=0, v='on34'), kaput='#D01E28', kaput2='#FF8A78', tavan=('#22232A', '#383A44', '#14151A'), g=('#26262C', '#1A1A1F', '#44444E'), koltuk=('#C8963E', '#E8BC64', ('#96682A', '#B88636'), 'spor'), dik='#FFF1D0', sus=None, tip='yaris', serit='karbon', logo='F', yer='PİST', kon='ucdugme', kapi='#C8963E', vent='yuvarlak'),
 'mersedis_s680': dict(man=lambda: m.otel(h=372, g=640, k=1.0, off=40, tx=0, v='on34'), kaput='#B5A88C', kaput2='#FFF3DC', tavan=('#E4D9C6', '#F7F0E2', '#C2B59E'), g=('#4A3426', '#33241A', '#7A5C44'), koltuk=('#EADFCB', '#FFFAEE', ('#C4B498', '#F1E8D8'), 'baklava'), dik='#B08A5A', sus='saat', tip='dik', serit='ceviz', isik='#FFB866', logo='M', yer='NİŞANTAŞI', kon=None, kapi='#EADFCB', vent='yuvarlak'),
}
def araba(ad):
    C = CZ[ad]; g1, g2, g3 = C['g']; tip = C['tip']; isik = C.get('isik'); kir, acik, koyu, desen = C['koltuk']; dik = C['dik']; tv = C['tavan']
    on = 'M322 128 Q800 92 1278 128 Q1300 131 1306 152 L1398 505 Q1400 520 1384 520 L216 520 Q200 520 202 505 L294 152 Q300 131 322 128 Z' if tv else 'M330 96 Q800 58 1270 96 Q1294 99 1300 120 L1398 505 Q1400 520 1384 520 L216 520 Q200 520 202 505 L300 120 Q306 99 330 96 Z'
    sol, sag = 'M0 176 L196 156 L92 548 L0 566 Z', 'M1600 176 L1404 156 L1508 548 L1600 566 Z'
    s = f'<defs><clipPath id="i_cam"><path d="{on} {sol} {sag}"/></clipPath>' + lg('i_gog', (0, g3), (.25, g1), (1, g2)) + lg('i_ekr', (0, '#1D3A6B'), (1, '#12203F')) + '<linearGradient id="i_isk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".42"/></linearGradient></defs>'
    man = ici(C['man']()); isilti = p('M430 60 L610 60 L330 560 L150 560 Z M650 60 L700 60 L420 560 L370 560 Z M1130 60 L1230 60 L960 560 L860 560 Z', '#FFF', .12)
    s += (r(0, 0, W, H, '#1D1E24') + f'<g clip-path="url(#i_cam)">{man}{isilti}</g>') if tv else man + r(0, 560, W, 640, '#17161C') + f'<g clip-path="url(#i_cam)">{isilti}</g>'
    # kaput ucu
    s += '<g clip-path="url(#i_cam)">' + p('M210 530 L300 474 Q800 436 1300 474 L1390 530 Z', C['kaput']) + p('M300 474 Q800 436 1300 474 L1308 482 Q800 446 292 482 Z', C['kaput2']) + l('M560 456 L530 530 M1040 456 L1070 530', K, 3, .6) + '</g>' + l(on, K, 7) + (l(sol, K, 6) + l(sag, K, 6) if tv else '')
    if tv:
        s += p('M0 0 H1600 V150 L1404 132 Q800 60 196 132 L0 150 Z', tv[0]) + p('M0 150 L196 132 Q800 60 1404 132 L1600 150 V164 L1404 146 Q800 74 196 146 L0 164 Z', K)
        for d in (-1, 1):
            X = 800 + d * 330; s += p(f'M{X-205} {52+(12 if d<0 else 0)} Q{X} {34} {X+205} {52+(0 if d<0 else 12)} L{X+198} {110+(0 if d<0 else 22)} Q{X} 92 {X-198} {110+(22 if d<0 else 0)} Z', tv[1]) + l(f'M{X-188} {104+(18 if d<0 else 0)} Q{X} 86 {X+188} {104+(0 if d<0 else 18)}', tv[2], 4)
            s += p(f'M{800+d*500} 134 L{800+d*610} 146 L{800+d*712} 560 L{800+d*600} 530 Z', tv[2]) + p(f'M{800+d*500} 134 L{800+d*516} 135 L{800+d*618} 532 L{800+d*600} 530 Z', tv[1])
        s += r(716, 0, 168, 58, tv[1], 16) + r(734, 12, 58, 26, '#FFE9AE', 8) + r(808, 12, 58, 26, tv[2], 8) + r(792, 56, 16, 64, '#15161B')
    else: s += l('M300 118 Q306 97 330 94 Q800 56 1270 94 Q1294 97 1300 118', '#1A1A20', 22) + l('M300 118 L204 510 M1300 118 L1396 510', '#1A1A20', 26) + l('M306 104 Q800 50 1294 104', '#4A4A56', 5) + r(792, 70, 16, 50, '#15161B')
    dy = 0 if tv else -6; s += f'<g transform="translate(0 {dy})">' + r(640, 112, 320, 92, '#15161B', 26) + r(650, 121, 300, 74, '#4A4478' if C.get('gece') else '#9CC3CE', 20) + p('M700 195 L774 121 h52 L752 195 Z M850 195 L924 121 h14 L864 195 Z', '#FFF', .3) + r(650, 172, 300, 23, '#5D8791' if not C.get('gece') else '#2A2648', 0, .5) + l('M664 112 H936', '#4A4D58', 4) + '</g>' + sus(C['sus'])
    # göğüs gövdesi
    gg = 'M96 548 Q240 500 420 498 H1180 Q1360 500 1504 548 L1560 640 L1540 850 Q1300 822 1000 828 H600 Q300 822 60 850 L40 640 Z' if tip != 'eski' else 'M90 540 H1510 L1556 640 L1540 850 H60 L44 640 Z'
    s += p('M0 560 L96 540 L70 860 L0 880 Z M1600 560 L1504 540 L1530 860 L1600 880 Z', g2) + p(gg, 'url(#i_gog)') + (p('M96 548 Q240 500 420 498 H1180 Q1360 500 1504 548 L1510 560 Q1360 514 1180 512 H420 Q240 514 90 560 Z', g3) if tip != 'eski' else r(90, 540, 1420, 14, g3)) + l(gg, K, 3)
    if tip != 'eski': s += l('M112 586 Q260 540 420 534 H1180 Q1340 540 1488 586', dik, 3, .9, 'stroke-dasharray="12 8"') + serit(C['serit'], 1010, 640, 1392, 730, 'a') + l('M1008 640 H1392', '#C9CED6', 4) + l('M1000 731 Q1200 727 1404 742', '#C9CED6', 4)
    if isik: s += l('M1000 744 Q1250 740 1514 756', isik, 6, .95) + l('M1000 744 Q1250 740 1514 756', isik, 20, .2)
    CR = '#C9CED6'; vt = C.get('vent', 'kare')
    def kv(x, y, w=108, h=62, sp=0): return vent(x + w / 2, y + h / 2, 38, spin=sp) if vt == 'yuvarlak' else kvent(x, y, w, h, CR) if vt == 'kare' else r(x - 6, y + 14, w + 12, 26, '#0E0F13', 8) + l(f'M{x-6} {y+27} h{w+12}', CR, 5) + r(x + w * .42, y + 11, 14, 32, CR, 4)
    s += (kv(82, 640, 96, 60) + kv(1420, 640, 96, 60)) if tip != 'eski' else ''
    kon = 'M640 734 H960 L990 850 L1010 1200 H590 L610 850 Z'; yer = C.get('yer', ''); gece = C.get('gece')
    s += p(kon, g2) + l(kon, K, 3)
    if tip == 'eski':
        # gösterge kutusu, teyp, ısıtma sürgüleri, el freni
        s += p('M250 600 Q250 516 300 510 H650 Q690 516 690 600 V716 H250 Z', '#201E1B') + l('M250 600 Q250 516 300 510 H650 Q690 516 690 600', '#5A544A', 5) + r(272, 540, 396, 164, '#101114', 12) + kadran(372, 622, 68, '#1A1B20', '#F3EEDC', -118, '#F07A2E', 10, 'km/h') + kadran(568, 622, 68, '#1A1B20', '#F3EEDC', -130, '#F07A2E', 8, 'd/dk') + kadran(470, 590, 30, '#1A1B20', '#F3EEDC', -30, '#F07A2E', 4) + r(446, 646, 48, 20, '#2A3A2A', 3) + t(470, 662, 15, '148217', '#D9E8C0', 0) + ''.join(c(446 + q * 16, 686, 5, f) for q, f in enumerate(('#C8372D', '#E8B93E', '#3F8F5A', '#4E86EE')))
        s += kvent(720, 566, 108, 62, '#5A544A') + kvent(838, 566, 108, 62, '#5A544A') + kvent(1390, 566, 108, 62, '#5A544A') + kvent(104, 566, 108, 62, '#5A544A')
        s += r(980, 566, 386, 62, '#3A3630', 6) + t(1173, 608, 34, 'Şahin', '#C9B79A', 2) + r(980, 660, 520, 150, '#332F2A', 10) + l('M980 660 h520', '#5A544A', 4) + r(1190, 684, 100, 24, '#1A1916', 6) + r(1196, 688, 88, 8, '#5A544A', 4)
        s += r(706, 648, 254, 176, '#1D1B18', 10) + r(720, 662, 226, 82, '#121317', 6) + r(734, 672, 118, 30, '#25402A', 4) + t(793, 695, 22, 'SAAT FM', '#9BE08A', 1) + r(734, 708, 198, 28, '#2A2C33', 4) + r(744, 713, 178, 18, '#0C0D10', 3) + r(790, 716, 86, 12, '#F0E3C4', 2) + t(833, 726, 10, 'KARIŞIK 98', '#8E2A2A', 0) + ''.join(r(862 + q * 24, 674, 18, 24, '#C9CED6', 3) for q in range(3)) + c(712, 780, 0, '#000')
        s += ''.join(r(728, 762 + q * 20, 210, 6, '#0C0D10', 3) + r(728 + f * 180, 755 + q * 20, 22, 20, '#C9B79A', 4) for q, f in enumerate((.25, .7, .45)))
        s += p('M700 850 H900 L930 1200 H670 Z', '#26231F') + p('M752 1010 Q750 930 800 926 Q850 930 848 1010 L870 1060 H730 Z', '#1A1816') + ''.join(l(f'M{744+q*6} {1050-q*30} Q800 {1040-q*30} {856-q*6} {1050-q*30}', '#3A3630', 4) for q in range(4)) + l('M800 940 L794 846', '#8A909C', 11) + c(793, 834, 27, '#1A1816') + c(793, 834, 21, '#7A1E2C') + t(793, 842, 21, 'T', '#FFF', 0) + c(784, 825, 5, '#FFF', .5)
    elif tip in ('kavis', 'avdi'):
        d = 'M262 556 Q264 544 278 543 L640 541 Q850 540 1026 562 Q1040 564 1039 578 L1026 700 Q1024 716 1008 715 L278 717 Q262 716 262 702 Z' if tip == 'kavis' else 'M262 556 Q262 542 276 542 H604 Q618 542 618 556 V704 Q618 718 604 718 H276 Q262 718 262 704 Z'
        s += p(d, '#000', .3, 'transform="translate(0 10)"') + p(d, '#0B0C10') + l(d, '#5C606C', 4) + r(280, 558, 322, 144, 'url(#i_ekr)', 14)
        if tip == 'kavis': s += dijital(280, 558, 322, 144, '#F0A03A', '#7FD0F0', 'D', '09:41') + parla(280, 558, 322, 144) + '<g transform="rotate(2.4 800 630)">' + harita(626, 560, 372, 140, yer, 'a') + parla(626, 560, 372, 140) + '</g>'
        else: s += t(441, 654, 74, '0', '#FFF', 0) + t(441, 684, 18, 'km/h', '#B8C0D8', 1) + l('M306 678 Q306 584 380 580 H502 Q576 584 576 678', '#3A3F5E', 12) + l('M306 678 Q306 584 380 580 H410', '#E23A48', 12) + t(441, 604, 19, 'RS SPOR', '#FF8A98', 3) + parla(280, 558, 322, 144) + r(664, 548, 340, 166, '#0B0C10', 16) + harita(676, 560, 316, 142, yer, 'a', True) + parla(676, 560, 316, 142) + f'<rect x="664" y="548" width="340" height="166" rx="16" fill="none" stroke="#5C606C" stroke-width="4"/>'
        if tip == 'avdi': s += r(660, 742, 280, 88, '#0B0C10', 12) + t(712, 798, 36, '21°', '#FF8A98', 0) + t(888, 798, 36, '21°', '#8FD0F8', 0) + c(800, 786, 26, '#262A3E') + ''.join(l(f'M800 786 L{800+20*math.cos(a)} {786+20*math.sin(a)}', '#C9CEE8', 5) for a in (0, 1.05, 2.1, 3.14, 4.19, 5.24))
        else: s += kv(664, 742, 120, 50) + kv(816, 742, 120, 50) + r(700, 806, 200, 24, '#0E0F13', 8) + t(800, 825, 17, '21°  |  21°', '#CFE4F5', 1)
    elif tip == 'yuzen':
        s += p('M262 720 V592 Q264 524 330 520 H560 Q622 524 626 592 V720 Z', g2) + l('M262 716 V592 Q264 524 330 520 H560 Q622 524 626 592 V716', g3, 5) + r(282, 552, 324, 152, 'url(#i_ekr)', 14) + dijital(282, 552, 324, 152, '#FF5A5F' if ad == 'renol_klio' else '#E8C890', '#7FD0F0', 'P', '14:05') + parla(282, 552, 324, 152)
        s += r(672, 484, 268, 236, '#000', 20, .28, 'transform="translate(0 10)"') + cer(672, 480, 268, 236, 20, '#0B0C10', '#8A909C', 4) + harita(686, 494, 240, 158, yer, 'a') + ''.join(c(716 + q * 56, 684, 17, f) for q, f in enumerate(('#2F9E62', '#D8574A', '#3B7DC2', '#E8A03A'))) + parla(686, 494, 240, 206, .12)
        s += kv(664, 740, 120, 54, .1) + kv(816, 740, 120, 54, .4) + ''.join(c(X, 820, 21, CR) + c(X, 820, 16, '#15161B') + l(f'M{X} 820 v-13', '#FFF', 3) for X in (690, 800, 910))
    elif tip == 'analog2':
        s += p('M262 720 V592 Q264 524 330 520 H560 Q622 524 626 592 V720 Z', '#17181C') + l('M262 716 V592 Q264 524 330 520 H560 Q622 524 626 592 V716', g3, 5) + kadran(356, 626, 66, '#111318', '#F4F6F8', -130, '#E23A2E', 8, 'x1000') + kadran(532, 626, 66, '#111318', '#F4F6F8', -130, '#E23A2E', 10, 'km/h') + r(426, 580, 36, 90, '#1A3050', 5) + t(444, 620, 17, '19°', '#CFE4F5', 0) + t(444, 650, 17, 'P', '#CFE4F5', 0)
        s += r(690, 548, 262, 172, '#15161B', 14) + kvent(704, 556, 112, 42, CR, 3) + kvent(826, 556, 112, 42, CR, 3) + harita(706, 608, 230, 104, yer, 'a') + parla(706, 608, 230, 104) + ''.join(c(X, 786, 30, CR) + c(X, 786, 25, '#15161B') + l(f'M{X} 786 l{q} -20', '#FFF', 4) for X, q in ((690, -10), (910, 10))) + r(740, 762, 120, 48, '#0E1624', 8) + t(800, 795, 26, '21.5°', '#8FD0F8', 0) + clock(976, 588, 20, '#C9CED6', '#17181C') if False else s and '' or ''
    elif tip == 'bes':
        for x, y, q, f, lab, a in ((308, 640, 50, '#111318', '°C', -20), (588, 640, 50, '#111318', 'bar', 10), (370, 628, 62, '#111318', '', 0), (526, 628, 62, '#111318', '', 0)): s += c(x, y, q + 8, g2)
        s += p('M250 716 Q244 580 330 560 Q448 508 566 560 Q652 580 646 716 Z', '#1A1512') + l('M250 716 Q244 580 330 560 Q448 508 566 560 Q652 580 646 716', g3, 6) + ''.join(kadran(x, y, q, f, i_, a, '#E23A2E', n, lab) for x, y, q, f, i_, a, n, lab in ((304, 652, 42, '#111318', '#F4F6F8', -40, 4, '°C'), (592, 652, 42, '#111318', '#F4F6F8', 20, 4, 'bar'), (362, 632, 56, '#111318', '#F4F6F8', -130, 8, 'km/h'), (534, 632, 56, '#17324A', '#F4F6F8', 70, 6, ''), (448, 622, 70, '#F7F2E4', '#1A1512', -130, 8, 'x1000')))
        s += cer(682, 552, 278, 166, 16, '#0B0C10', '#8A909C', 4) + harita(696, 566, 250, 138, yer, 'a') + parla(696, 566, 250, 138) + clock(1180, 548, 40, '#C9CED6', '#F7F2E4') + kv(664, 742, 116, 58) + kv(820, 742, 116, 58) + t(1254, 700, 34, 'Kayen', '#F6E3C4', 3)
    elif tip == 'yaris':
        s += p('M250 716 Q240 560 340 528 H556 Q656 560 646 716 Z', '#141418') + l('M250 716 Q240 560 340 528 H556 Q656 560 646 716', '#C8963E', 5) + r(274, 578, 96, 124, 'url(#i_ekr)', 10) + r(526, 578, 96, 124, 'url(#i_ekr)', 10) + t(322, 622, 20, 'YAĞ', '#CFE4F5', 0) + t(322, 660, 30, '92°', '#FFF', 0) + t(574, 622, 20, 'TUR', '#CFE4F5', 0) + t(574, 660, 26, '1:42.8', '#FFD25A', 0) + kadran(448, 624, 88, '#F4C430', '#17181D', -128, '#D01E28', 10, 'x1000', '#C9CED6')
        s += vent(724, 604, 46, spin=.1) + vent(876, 604, 46, spin=.5) + vent(800, 560, 26, spin=.3) + r(690, 676, 220, 40, '#15161B', 10) + t(800, 705, 26, 'F12', '#E8BC64', 6) + ''.join(cer(664 + q * 96, 748, 80, 62, 30, '#1A1A1F', '#C9CED6', 4) + t(704 + q * 96, 790, 28, n, f, 0) for q, (n, f) in enumerate((('R', '#FFF'), ('OTO', '#E8BC64'), ('PS', '#FFF')))) + r(1060, 566, 390, 52, '#17181D', 10) + t(1255, 602, 28, '6.2 L V12   740 bg', '#FF8A78', 1)
    elif tip == 'dik':
        s += cer(276, 536, 336, 180, 18, '#0B0C10', '#C9B48E', 4) + r(292, 552, 304, 148, 'url(#i_ekr)', 12) + dijital(292, 552, 304, 148, '#FFB866', '#F3E1C0', 'P', '20:15') + parla(292, 552, 304, 148)
        s += vent(700, 556, 32) + vent(800, 550, 32, spin=.2) + vent(900, 556, 32, spin=.4) + ''.join(p(q, '#000', 0) for q in ()) + p('M676 604 H924 L948 930 H652 Z', '#0B0C10') + l('M676 604 H924 L948 930 H652 Z', '#C9B48E', 5) + harita(690, 620, 220, 150, yer, 'a') + ''.join(r(684 - i_ * 5 + q * (78 + i_ * 2), 786 + i_ * 62, 68, 50, f, 10) for i_ in range(2) for q, f in enumerate((('#B08A5A', '#5A4636', '#5A4636'), ('#5A4636', '#5A4636', '#B08A5A'))[i_])) + t(795, 819, 24, '21°', '#FFF', 0) + parla(690, 620, 230, 300, .08)
        s += serit('ceviz', 640, 946, 960, 1050, 'b') + l('M640 946 H962', '#D9C49A', 4) + cer(748, 966, 104, 58, 14, '#F3E8D2', '#C9B48E', 4) + p('M768 1014 L800 976 h20 L788 1014 Z', '#FFF', .6)
    if tip == 'analog2':
        s += p('M262 720 V592 Q264 524 330 520 H560 Q622 524 626 592 V720 Z', '#17181C') + l('M262 716 V592 Q264 524 330 520 H560 Q622 524 626 592 V716', g3, 5) + kadran(354, 626, 66, '#111318', '#F4F6F8', -130, '#E23A2E', 8, 'x1000') + kadran(534, 626, 66, '#111318', '#F4F6F8', -130, '#E23A2E', 10, 'km/h') + r(424, 580, 40, 92, '#1A3050', 5) + t(444, 618, 17, '19°', '#CFE4F5', 0) + t(444, 652, 20, 'P', '#CFE4F5', 0)
        s += cer(680, 538, 280, 182, 14, '#15161B', '#5C606C', 3) + kvent(694, 548, 122, 46, CR, 3) + kvent(824, 548, 122, 46, CR, 3) + harita(694, 606, 252, 106, yer, 'a') + parla(694, 606, 252, 106) + ''.join(c(X, 786, 32, CR) + c(X, 786, 26, '#15161B') + l(f'M{X} 786 l{q} -20', '#FFF', 4) for X, q in ((692, -10), (908, 10))) + r(738, 758, 124, 54, '#0E1624', 8) + t(800, 795, 28, '21.5°', '#8FD0F8', 0)
    # orta konsol alt kısmı
    k = C.get('kon')
    if k in ('kol', 'vites', 'kristal', 'dugme', 'ucdugme'):
        s += r(636, 850, 328, 46, '#15161B', 12) + ''.join(r(648 + q * 62, 859, 54, 28, '#5C616B' if q != 2 else (isik or dik), 7) + r(648 + q * 62, 859, 54, 8, '#FFF', 5, .3) for q in range(5)) if k != 'ucdugme' else ''
        s += serit(C['serit'], 634, 912, 966, 1040, 'b') + l('M632 912 H968', '#C9CED6', 4) + ''.join(c(X, 976, 36, '#C9CED6') + c(X, 976, 31, '#0E0F13') + p(f'M{X-28} 984 a28 28 0 0 0 56 0 q-28 14 -56 0 Z', '#33353D') for X in ((680, 920) if k != 'ucdugme' else ()))
    if k in ('kol', 'kristal'):
        cr = k == 'kristal'; s += cer(744, 926, 112, 100, 18, '#15161B', '#C9CED6', 4) + (p('M768 1006 L760 940 L784 922 H816 L840 940 L832 1006 Z', '#BFE4F4') + p('M784 922 H816 L822 950 H778 Z', '#F2FBFF') + p('M778 950 L760 940 L768 1006 L786 1006 Z', '#8FC3DA') + p('M822 950 L840 940 L832 1006 L814 1006 Z', '#74AFCB') if cr else p('M770 1008 L776 946 Q800 928 824 946 L830 1008 Z', '#2E3039') + p('M776 946 Q800 928 824 946 L825 960 Q800 944 775 960 Z', '#6A6F7B') + r(786, 966, 28, 32, '#C9CED6', 5)) + t(872, 0, 1, '', '#FFF')
    if k == 'vites': s += p('M738 1030 Q748 976 776 966 H824 Q852 976 862 1030 Z', '#17181C') + ''.join(l(f'M{748+q*7} {1018-q*18} Q800 {1006-q*18} {852-q*7} {1018-q*18}', '#3A3E49', 4) for q in range(3)) + l('M800 970 V918', '#C9CED6', 12) + r(774, 872, 52, 56, '#17181C', 20) + cer(782, 880, 36, 30, 8, '#C9CED6', '#8A909C', 2) + t(800, 901, 15, '1 3 5', '#17181C', 0)
    if k == 'dugme': s += c(800, 976, 46, '#C9CED6') + c(800, 976, 38, '#26272E') + c(800, 976, 27, '#C9CED6') + c(800, 976, 22, '#33353D') + t(800, 984, 22, 'P', '#FFD98A', 0)
    if k == 'ucdugme': s += ''.join(cer(660 + q * 98, 936, 84, 84, 42, '#26262C', '#C9CED6', 5) + t(702 + q * 98, 989, 30, n, f, 0) for q, (n, f) in enumerate((('1', '#FFF'), ('N', '#E8BC64'), ('L', '#FFF')))) + r(640, 846, 320, 50, '#1A1A1F', 12) + p('M690 858 h40 l-8 26 h-24 Z M780 858 h40 l-8 26 h-24 Z M870 858 h40 l-8 26 h-24 Z', '#D01E28')
    # kapılar
    for d in (-1, 1):
        q = lambda u: 800 + d * u
        s += p(f'M{q(800)} 868 L{q(738)} 852 L{q(706)} 1200 H{q(800)} Z', g1) + p(f'M{q(800)} 900 L{q(752)} 890 L{q(738)} 1010 L{q(800)} 1030 Z', C['kapi']) + l(f'M{q(800)} 912 L{q(760)} 903 L{q(748)} 1000 L{q(800)} 1016', dik, 2.6, .8, 'stroke-dasharray="9 7"') + l(f'M{q(738)} 852 L{q(706)} 1200', K, 4)
        if isik: s += l(f'M{q(800)} 884 L{q(750)} 874', isik, 6)
    if desen == 'spor':
        for d in (-1, 1): s += koltuk(d, kir, acik, koyu, 'dikey', dik)
        s += ''.join(p(f'M{800+d*400} 1200 L{800+d*418} 968 h{d*84} L{800+d*520} 1200 Z', '#D01E28', .9) for d in (-1, 1))
    else: s += koltuk(-1, kir, acik, koyu, desen, dik) + koltuk(1, kir, acik, koyu, desen, dik)
    if tip != 'eski': s += p('M628 1062 Q800 1040 972 1062 L992 1200 H608 Z', kir) + p('M628 1062 Q800 1040 972 1062 L974 1078 Q800 1056 626 1078 Z', acik) + l('M628 1062 Q800 1040 972 1062 L992 1200 H608 Z', K, 3.5) + l('M800 1052 V1200', koyu[0], 5) + l('M646 1084 L632 1200 M954 1084 L968 1200', dik, 2.6, .6, 'stroke-dasharray="10 8"')
    if tip == 'eski': s += eskidirek(462, 770, 212)
    else:
        w = {'mersedis_s680': dict(rim='#5A3A24', hi='#94683E', dik='#F3E1C0'), 'porse_kayen': dict(rim='#33251A', hi='#6E543C', dik=dik), 'folks_pasat': dict(dik='#8A909C'), 'reync_sport': dict(rim='#2A2624', hi='#5C5652', dik='#D9C7A8'), 'ferari_f12': dict(rim='#17181D', hi='#44464F', dik='#FFD25A', metal='#26272E')}.get(ad, dict(dik=dik)); s += wheel(446, 762, 218, C['logo'] if len(C['logo']) < 3 else '', **w)
        if C['logo'] == 'BMV': s += c(446, 771, 25, '#0D0E11') + f'<circle cx="446" cy="771" r="24" fill="none" stroke="#D8DADD" stroke-width="3"/>' + c(446, 771, 17, '#1F4FA8') + p('M' + ' L'.join(f'{446+(5.2 if q%2 else 12.5)*math.cos(-math.pi/2+q*math.pi/5):.1f} {771+(5.2 if q%2 else 12.5)*math.sin(-math.pi/2+q*math.pi/5):.1f}' for q in range(10)) + ' Z', '#FFF')
        if ad == 'ferari_f12': s += c(362, 858, 23, '#8E1018') + c(362, 856, 20, '#E22A34') + t(362, 853, 9, 'MOTOR', '#FFF', 0) + t(362, 865, 9, 'BAŞLAT', '#FFF', 0) + c(530, 858, 21, '#C9CED6') + c(530, 858, 16, '#D01E28') + l('M530 858 l9 -13', '#FFF', 5) + ''.join(c(396 + q * 20, 557, 6, f) for q, f in enumerate(('#3FBF6A', '#3FBF6A', '#FFD25A', '#FFD25A', '#E22A34', '#E22A34')))
    if gece: s += r(0, 498, W, 702, '#1A1050', 0, .20)
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}{r(0, 960, W, 240, "url(#i_isk)")}</svg>'
# ---------------------------------------------------------------- yat: kaptan köprüsü
def dumen(x, y, q):
    s = f'<circle cx="{x}" cy="{y+12}" r="{q}" fill="none" stroke="#000" stroke-width="26" opacity=".28"/>'
    s += ''.join(l(f'M{x} {y} L{x+q*math.cos(a)} {y+q*math.sin(a)}', K, 19) + l(f'M{x} {y} L{x+q*math.cos(a)} {y+q*math.sin(a)}', '#C9CED6', 13) + l(f'M{x-3*math.sin(a)} {y+3*math.cos(a)} L{x+q*math.cos(a)-3*math.sin(a)} {y+q*math.sin(a)+3*math.cos(a)}', '#F4F6F8', 4) for a in [math.radians(90 + 72 * i) for i in range(5)])
    s += f'<circle cx="{x}" cy="{y}" r="{q}" fill="none" stroke="{K}" stroke-width="33"/><circle cx="{x}" cy="{y}" r="{q}" fill="none" stroke="#8E4A24" stroke-width="27"/><circle cx="{x}" cy="{y}" r="{q+5}" fill="none" stroke="#B9683A" stroke-width="8"/>' + l(f'M{x-q*.78} {y-q*.66} A{q*1.02} {q*1.02} 0 0 1 {x+q*.40} {y-q*.94}', '#E8A870', 7)
    s += ''.join(l(f'M{x+(q-13)*math.cos(a)} {y+(q-13)*math.sin(a)} L{x+(q+13)*math.cos(a)} {y+(q+13)*math.sin(a)}', '#5A2A14', 4) for a in [math.radians(18 + 36 * i) for i in range(10)])
    return s + c(x, y, q * .23, '#C9CED6') + c(x, y, q * .185, '#24405C') + p(f'M{x} {y-q*.13} v{q*.22} M{x} {y} Z', 'none') + l(f'M{x} {y-q*.09} V{y+q*.10} M{x-q*.05} {y-q*.045} h{q*.10} M{x-q*.095} {y+q*.03} Q{x-q*.08} {y+q*.10} {x} {y+q*.10} Q{x+q*.08} {y+q*.10} {x+q*.095} {y+q*.03}', '#F6F1E6', 5) + c(x, y - q * .11, 5, '#F6F1E6')
def denizharitasi(x, y, w, h, i):
    s = f'<clipPath id="dh{i}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="10"/></clipPath><g clip-path="url(#dh{i})">' + r(x, y, w, h, '#2F7FB8') + p(f'M{x} {y} H{x+w*.36} Q{x+w*.30} {y+h*.3} {x+w*.16} {y+h*.34} T{x} {y+h*.62} Z M{x+w} {y+h} H{x+w*.5} Q{x+w*.56} {y+h*.72} {x+w*.74} {y+h*.74} T{x+w} {y+h*.4} Z', '#E9C45C')
    s += l(f'M{x} {y+h*.72} Q{x+w*.24} {y+h*.46} {x+w*.42} {y+h*.24} T{x+w*.5} {y}', '#8CC4E4', 3) + l(f'M{x+w*.4} {y+h} Q{x+w*.5} {y+h*.62} {x+w*.72} {y+h*.62} T{x+w} {y+h*.26}', '#8CC4E4', 3) + l(f'M{x+w*.20} {y+h*.86} L{x+w*.44} {y+h*.5} L{x+w*.72} {y+h*.36} L{x+w*.86} {y+h*.14}', '#FF5A6A', 4, 1, 'stroke-dasharray="10 7"')
    return s + ''.join(t(x + w * a, y + h * b, 13, n, '#CFE8F6', 0) for a, b, n in ((.3, .56, '24'), (.55, .22, '38'), (.62, .52, '17'), (.12, .8, '9'))) + p(f'M{x+w*.44} {y+h*.42} l10 26 l-10 -6 l-10 6 Z', '#FFF') + r(x + 8, y + h - 34, 100, 26, '#0E2A44', 6) + t(x + 58, y + h - 15, 15, 'BODRUM', '#FFF', 1) + '</g>'
def yat():
    man = ici(m.acikdeniz(h=392, g=700, k=1.0, off=0, tx=0, v='on34')); s = '<defs>' + lg('i_kon', (0, '#FFFFFF'), (1, '#C9D4E0')) + lg('i_tik', (0, '#D9A06A'), (1, '#A66C3C')) + '<linearGradient id="i_isk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".4"/></linearGradient></defs>' + man
    # baş güverte: tik, minder, korkuluk, ırgat
    s += p('M300 640 Q560 470 770 414 Q800 408 830 414 Q1040 470 1300 640 Z', '#F6F9FC') + p('M380 640 Q590 496 776 434 Q800 428 824 434 Q1010 496 1220 640 Z', 'url(#i_tik)') + ''.join(l(f'M{800+q*70} 640 L{800+q*9} 436', '#7E4E2A', 2.5, .7) for q in range(-6, 7)) + p('M560 640 L640 524 H960 L1040 640 Z', '#E9D2AE') + p('M640 524 H960 L968 536 H632 Z', '#FBF0DA') + l('M800 524 V640', '#B99A70', 4) + r(784, 446, 32, 22, '#8A94A2', 5)
    for d in (-1, 1): s += l(f'M{800+d*500} 566 Q{800+d*240} 408 {800+d*14} 368', '#E9EDF2', 7) + l(f'M{800+d*500} 604 Q{800+d*240} 436 {800+d*14} 390', '#C9CED6', 4) + ''.join(l(f'M{800+d*x} {y} v{q}', '#E9EDF2', 5) for x, y, q in ((440, 530, 90), (340, 470, 74), (240, 424, 54), (150, 396, 40), (70, 377, 34)))
    s += l('M800 366 V300', '#C9CED6', 5) + p('M803 302 h44 v28 h-44 Z', '#D8232E') + c(821, 316, 8, '#FFF') + c(824, 316, 6.6, '#D8232E')
    # ön cam çerçevesi ve tavan
    cam3 = 'M60 176 L470 150 L446 560 L0 600 V190 Z M500 148 H1100 L1124 556 H476 Z M1130 150 L1540 176 L1600 190 V600 L1154 560 Z'
    s += p('M0 0 H1600 V1200 H0 Z ' + cam3, '#EDF1F5', 1, 'fill-rule="evenodd"') + l(cam3, K, 6) + p('M150 160 L230 156 L110 590 L30 596 Z M620 148 H740 L640 556 H520 Z M780 148 h34 L714 556 h-34 Z M1290 160 L1350 164 L1330 580 L1270 574 Z', '#FFF', .14)
    s += p('M0 0 H1600 V120 Q800 70 0 120 Z', '#C98F5A') + ''.join(l(f'M0 {18+q*22} Q800 {-26+q*22} 1600 {18+q*22}', '#A66C3C', 3, .7) for q in range(5)) + p('M0 120 Q800 70 1600 120 V136 Q800 86 0 136 Z', '#FFFFFF') + p('M0 136 Q800 86 1600 136 V142 Q800 92 0 142 Z', K, .8) + ''.join(c(x, y, 22, '#FFF6D8', .5) + c(x, y, 13, '#FFF6D8') for x, y in ((260, 62), (560, 44), (1040, 44), (1340, 62)))
    s += r(596, 100, 408, 66, '#15161B', 14) + ''.join(cer(610 + q * 98, 110, 86, 46, 8, '#1D3A6B', '#5C606C', 3) + t(653 + q * 98, 130, 13, a, '#8FD0F8', 0) + t(653 + q * 98, 150, 19, b, '#FFF', 0) for q, (a, b) in enumerate((('HIZ', '18 kn'), ('DERİNLİK', '24 m'), ('RÜZGÂR', '7 kn'), ('ROTA', '214°'))))
    # konsol
    s += p('M0 640 Q300 566 800 560 T1600 640 V1200 H0 Z', 'url(#i_kon)') + p('M0 640 Q300 566 800 560 T1600 640 V662 Q1300 588 800 582 T0 662 Z', '#FFF') + l('M0 640 Q300 566 800 560 T1600 640', K, 3) + p('M210 668 Q800 584 1390 668 L1440 900 H160 Z', '#17212E') + l('M210 668 Q800 584 1390 668 L1440 900 H160 Z', '#C9A25C', 5)
    s += cer(516, 640, 276, 176, 14, '#0B0C10', '#8A909C', 4) + denizharitasi(530, 654, 248, 148, 'a') + parla(530, 654, 248, 148, .12) + cer(818, 640, 276, 176, 14, '#0B0C10', '#8A909C', 4) + r(832, 654, 248, 148, '#0A2A22', 10) + ''.join(f'<circle cx="956" cy="728" r="{q}" fill="none" stroke="#2F8A62" stroke-width="2.5"/>' for q in (22, 44, 66)) + p('M956 728 L1018 704 A66 66 0 0 0 990 672 Z', '#58E0A0', .4) + ''.join(c(x, y, 5, '#8CFFC4') for x, y in ((980, 700), (926, 690), (912, 754), (1000, 762))) + t(868, 676, 15, 'RADAR', '#8CFFC4', 1)
    s += clock(1180, 706, 46, '#C9A25C') + kadran(1290, 716, 46, '#F7F2E4', '#1A1512', -60, '#D01E28', 8, 'YAKIT', '#C9A25C') + c(800, 590, 34, '#24303E') + c(800, 586, 27, '#8FC3DA') + l('M800 566 V606 M780 586 H820', '#F6F1E6', 3) + p('M800 566 l6 20 h-12 Z', '#D8323C')
    s += ''.join(cer(530 + q * 62, 836, 50, 34, 8, '#2E3A4A', '#C9A25C', 2) + c(555 + q * 62, 853, 6, f) for q, f in enumerate(('#3FBF6A', '#3FBF6A', '#FFD25A', '#3FBF6A', '#E22A34', '#3FBF6A', '#FFD25A', '#3FBF6A', '#3FBF6A')))
    # gaz kolları, kahve, kaptan şapkası
    s += p('M840 930 H1070 L1090 1080 H820 Z', '#17212E') + l('M840 930 H1070 L1090 1080 H820 Z', '#C9A25C', 4) + ''.join(r(X - 9, 960, 18, 92, '#0B0C10', 8) + l(f'M{X} 1010 L{X+a} 902', '#C9CED6', 14) + c(X + a, 896, 24, '#8E1C24') + c(X + a - 7, 888, 7, '#FFF', .45) for X, a in ((910, -8), (1000, 6)))
    s += p('M1190 1010 Q1200 940 1310 936 Q1420 940 1430 1010 Q1310 1040 1190 1010 Z', '#FBFCFD') + p('M1206 1000 Q1310 1030 1414 1000 L1418 1034 Q1310 1066 1202 1034 Z', '#1F2F45') + p('M1212 1040 Q1310 1072 1408 1040 Q1400 1084 1310 1090 Q1220 1084 1212 1040 Z', '#15161B') + l('M1204 1034 Q1310 1066 1416 1034', '#E8B93E', 7) + c(1310, 1018, 15, '#E8B93E') + t(1310, 1024, 17, '⚓', '#1F2F45', 0)
    for d in (-1, 1):
        q = lambda u: 800 + d * u; s += p(f'M{q(420)} 1200 Q{q(430)} 1112 {q(520)} 1104 H{q(800)} V1200 Z', '#E9D2AE') + p(f'M{q(420)} 1200 Q{q(430)} 1112 {q(520)} 1104 H{q(800)} V1122 H{q(526)} Q{q(446)} 1130 {q(438)} 1200 Z', '#FBF0DA') + l(f'M{q(420)} 1200 Q{q(430)} 1112 {q(520)} 1104 H{q(800)}', K, 3.5) + l(f'M{q(480)} 1200 Q{q(486)} 1150 {q(540)} 1146 H{q(800)}', '#B08A5A', 3, .8, 'stroke-dasharray="11 8"')
    s += dumen(370, 860, 196)
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}{r(0, 1000, W, 200, "url(#i_isk)")}</svg>'
# ---------------------------------------------------------------- helikopter: kokpit
def ufuk(x, y, w, h, i): return f'<clipPath id="uf{i}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="8"/></clipPath><g clip-path="url(#uf{i})">' + r(x, y, w, h, '#3E97D8') + p(f'M{x} {y+h*.56} L{x+w} {y+h*.48} V{y+h} H{x} Z', '#9A5E32') + l(f'M{x} {y+h*.56} L{x+w} {y+h*.48}', '#FFF', 3) + ''.join(l(f'M{x+w*.4} {y+h*q} h{w*.2}', '#FFF', 2.5, .8) for q in (.2, .34, .7, .84)) + l(f'M{x+w*.22} {y+h*.52} h{w*.18} l{w*.05} {h*.06} M{x+w*.78} {y+h*.52} h{-w*.18} l{-w*.05} {h*.06}', '#FFD25A', 5) + r(x + 4, y + h * .4, w * .17, h * .22, '#0B0C10', 3) + t(x + 4 + w * .085, y + h * .55, h * .11, '120', '#FFF', 0) + r(x + w * .81, y + h * .4, w * .17, h * .22, '#0B0C10', 3) + t(x + w * .895, y + h * .55, h * .11, '900', '#FFF', 0) + '</g>'
def heli():
    man = ici(m.helipist(h=330, g=900, k=1.35, off=120, tx=120, v='ucus')); s = '<defs>' + lg('i_gog', (0, '#4A4D59'), (.2, '#2C2E37'), (1, '#1A1B21')) + '<linearGradient id="i_isk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".42"/></linearGradient></defs>' + man
    cam = 'M776 150 V612 L430 640 Q210 640 150 700 L84 420 Q110 200 260 160 Q500 120 776 150 Z M824 150 V612 L1170 640 Q1390 640 1450 700 L1516 420 Q1490 200 1340 160 Q1100 120 824 150 Z M0 300 L44 420 L110 760 L0 900 Z M1600 300 L1556 420 L1490 760 L1600 900 Z'
    s += p('M0 0 H1600 V1200 H0 Z ' + cam, '#C81E28', 1, 'fill-rule="evenodd"') + l(cam, '#17181D', 26) + l(cam, '#3A3D47', 9) + p('M330 150 L450 140 L330 640 L190 660 Z M490 138 h40 L420 636 l-44 4 Z M1240 146 L1330 160 L1250 640 L1150 636 Z', '#FFF', .13)
    s += p('M0 960 L170 740 H1430 L1600 960 V1200 H0 Z', '#33353F') + l('M0 960 L170 740 H1430 L1600 960', K, 4) + ''.join(l(f'M0 {980+q*46} H1600', '#26272F', 5) for q in range(5)) + p('M0 0 H1600 V120 Q1200 96 800 100 T0 120 Z', '#26272F') + p('M470 0 H1130 L1090 168 Q800 190 510 168 Z', '#17181D') + l('M470 0 L510 168 Q800 190 1090 168 L1130 0', '#4A4D59', 5)
    s += ''.join(r(548 + q * 50, 22, 32, 44, '#2E3039', 5) + l(f'M{564+q*50} 46 L{564+q*50+(4 if q%3 else -4)} {28 if q%3 else 62}', '#C9CED6', 8) for q in range(11)) + ''.join(cer(560 + q * 82, 88, 64, 40, 8, ('#7A2A20', '#2A5A3A', '#6A5A20', '#2A5A3A', '#2A5A3A', '#7A2A20')[q], '#5C606C', 3) + t(592 + q * 82, 114, 14, n, '#FFF4DC', 0) for q, n in enumerate(('YANGIN', 'YAKIT', 'BUZ', 'MOTOR 1', 'MOTOR 2', 'ACİL')))
    s += l('M800 172 V232', '#17181D', 12) + cer(752, 226, 96, 80, 18, '#17181D', '#5C606C', 4) + c(800, 266, 29, '#8FC3DA') + l('M800 242 V290 M776 266 H824', '#F6F1E6', 3) + t(800, 260, 20, 'K', '#D8323C', 0) + r(772, 300, 56, 330, '#17181D') + r(780, 300, 8, 330, '#4A4D59')
    # gösterge paneli
    d = 'M250 640 Q290 590 420 584 H1180 Q1310 590 1350 640 L1400 900 H1010 L1030 1200 H570 L590 900 H200 Z'; s += p(d, '#000', .3, 'transform="translate(0 -14)"') + p(d, 'url(#i_gog)') + l(d, K, 4) + p('M250 640 Q290 590 420 584 H1180 Q1310 590 1350 640 L1354 656 Q1300 610 1180 604 H420 Q300 610 246 656 Z', '#5C606C') + l('M290 636 Q330 618 420 616 H1180 Q1270 618 1310 636', '#E2404A', 3, .9, 'stroke-dasharray="12 8"')
    for i, X in enumerate((272, 500, 890, 1118)):
        s += cer(X, 660, 210, 190, 14, '#0B0C10', '#6A6F7B', 4) + ''.join(r(X + 18 + q * 36, 836, 26, 8, '#4A4E58', 3) for q in range(5))
        if i in (0, 3): s += ufuk(X + 14, 674, 182, 154, i)
        else: s += r(X + 14, 674, 182, 154, '#081018', 8) + ''.join(f'<path d="M{X+105-q} 806 A{q} {q} 0 0 1 {X+105+q} 806" fill="none" stroke="#3E7A94" stroke-width="2.5"/>' for q in (36, 66)) + ''.join(l(f'M{X+105+80*math.cos(a)} {806-80*math.sin(a)} L{X+105+90*math.cos(a)} {806-90*math.sin(a)}', '#CFE4F5', 3) for a in [math.pi * q / 8 for q in range(9)]) + l(f'M{X+105} 800 L{X+118} 752 L{X+150} 706', '#E85AD8', 5) + p(f'M{X+105} 784 l10 26 h-20 Z', '#FFF') + t(X + 60, 696, 15, 'BOĞAZ', '#58E0A0', 1) + t(X + 160, 696, 15, '040°', '#8FD0F8', 0)
        s += parla(X + 14, 674, 182, 154, .10)
    s += c(800, 706, 44, '#5C606C') + c(800, 706, 38, '#17181D') + f'<clipPath id="yp"><circle cx="800" cy="706" r="34"/></clipPath><g clip-path="url(#yp)">' + r(760, 666, 80, 44, '#3E97D8') + r(760, 706, 80, 40, '#9A5E32') + '</g>' + l('M776 706 h16 M808 706 h16', '#FFD25A', 5) + kadran(800, 806, 42, '#111318', '#F4F6F8', -40, '#E23A2E', 8, 'x100')
    s += ''.join(cer(622, 884 + q * 62, 356, 50, 9, '#22242B', '#5C606C', 3) + r(640, 895 + q * 62, 150, 28, '#081018', 5) + t(715, 916 + q * 62, 22, n, '#58E0A0', 2) + c(840, 909 + q * 62, 15, '#C9CED6') + c(840, 909 + q * 62, 11, '#2E3039') + c(900, 909 + q * 62, 15, '#C9CED6') + c(900, 909 + q * 62, 11, '#2E3039') + r(928, 899 + q * 62, 36, 20, '#6A6F7B', 4) for q, n in enumerate(('118.100', '121.500', '7000', '113.70')))
    # kumanda kolları, koltuklar, kulaklık
    for q in (-1, 1):
        x = 800 + q * 400; s += l(f'M{x} 1120 Q{x-6} 990 {x+4} 900', '#17181D', 26) + l(f'M{x-5} 1110 Q{x-11} 990 {x-2} 906', '#4A4D59', 6) + p(f'M{x-24} 910 Q{x-28} 836 {x+2} 822 Q{x+30} 834 {x+30} 906 Z', '#22242B') + l(f'M{x-24} 910 Q{x-28} 836 {x+2} 822 Q{x+30} 834 {x+30} 906', '#5C606C', 4) + c(x - 5, 846, 9, '#D8232E') + r(x + 8, 852, 12, 18, '#C9CED6', 4)
        m_ = lambda u: f'{800+q*u}'; e = f'M{m_(196)} 1200 L{m_(214)} 1070 Q{m_(222)} 1016 {m_(290)} 1008 Q{m_(420)} 992 {m_(560)} 1008 Q{m_(640)} 1018 {m_(650)} 1078 L{m_(680)} 1200 Z'; ek = f'M{m_(290)} 1200 L{m_(300)} 1082 Q{m_(304)} 1050 {m_(340)} 1046 Q{m_(420)} 1036 {m_(520)} 1046 Q{m_(556)} 1050 {m_(562)} 1082 L{m_(584)} 1200 Z'
        s += p(e, '#2A2B33') + p(f'M{m_(214)} 1070 Q{m_(222)} 1016 {m_(290)} 1008 Q{m_(420)} 992 {m_(560)} 1008 Q{m_(640)} 1018 {m_(650)} 1078 Q{m_(630)} 1034 {m_(560)} 1026 Q{m_(420)} 1010 {m_(294)} 1026 Q{m_(232)} 1034 {m_(214)} 1070 Z', '#5C606C') + l(e, K, 3.5) + quilt('ks' + ('l' if q < 0 else 'r'), ek, '#1E1F26', '#111217', '#4A4D59', K, 58, .9) + l(ek, '#E2404A', 3, .9, 'stroke-dasharray="10 8"')
        s += p(f'M{m_(330)} 1010 L{m_(350)} 1200 h{q*44} L{m_(372)} 1006 Z', '#8E1C24', .95)
    s += '<g transform="translate(1356 236) rotate(8)">' + l('M-58 60 Q-60 -40 0 -44 Q60 -40 58 60', '#17181D', 17) + l('M-52 40 Q-52 -30 0 -35', '#5C606C', 4) + ''.join(r(X - 23, 40, 46, 78, '#2F6B45', 18) + r(X - 15, 50, 30, 58, '#1E4A30', 13) for X in (-58, 58)) + l('M-58 116 Q-40 150 0 146', '#17181D', 6) + c(4, 146, 9, '#17181D') + '</g>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}{r(0, 1000, W, 200, "url(#i_isk)")}</svg>'
OZEL = {'sansiker_75': yat, 'agustos_av109': heli}
def ciz(ad):
    if ad == 'mersedis_g63': from ic import g63; return g63()
    return OZEL[ad]() if ad in OZEL else araba(ad)
if __name__ == '__main__':
    from PIL import Image
    from yol import OUT
    ad = sys.argv[1].split(',') if len(sys.argv) > 1 else list(CZ) + list(OZEL); im = []
    for a in ad: save(f'{OUT}/{a}_foto_ic.png', ciz(a)); im.append(Image.open(f'{OUT}/{a}_foto_ic.png').convert('RGB').resize((800, 600)))
    K_ = Image.new('RGB', (2400, 600 * -(-len(im) // 3)))
    for i, q in enumerate(im): K_.paste(q, (i % 3 * 800, i // 3 * 600))
    K_.save(OUT + '/i.jpg', quality=88)
