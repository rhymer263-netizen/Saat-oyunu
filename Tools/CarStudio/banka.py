"""Zaman Bank'ın resimleri: kart (1000x600), kumbara, kasa, bayraklar; takvimdeki gazetenin başlığı."""
from sokak import *
from dukkan import el, cerceve
from manzara import gr, rad, grp
from takvim import svg, don, halka_, bsaat, np_acilar
def kart():
    """Banka kartı: guilloche halkalar, çip, temassız simgesi, sağda büyük saat kadranı. Yazıları oyun yazar."""
    s = r(0, 0, 1000, 600, 'url(#z)') + ''.join(halka_(860, 330, 60 + i * 26, '#FFF', 2, .07) for i in range(26)) + ''.join(halka_(120, 720, 90 + i * 30, '#7FE0D0', 2, .06) for i in range(18))
    s += c(860, 330, 208, '#FFF', .05) + halka_(860, 330, 208, '#E8C566', 5, .55) + halka_(860, 330, 190, '#E8C566', 2, .4) + ''.join(l('M%.1f %.1f L%.1f %.1f' % (860 + 176 * math.sin(a), 330 - 176 * math.cos(a), 860 + (142 if i % 3 == 0 else 158) * math.sin(a), 330 - (142 if i % 3 == 0 else 158) * math.cos(a)), '#E8C566', 8 if i % 3 == 0 else 5, .6) for i, a in enumerate(np_acilar(12)))
    s += l('M860 330 L778 276', '#E8C566', 12, .75) + l('M860 330 L944 214', '#E8C566', 8, .75) + c(860, 330, 11, '#E8C566', .9)
    s += p('M0 0 H420 L120 600 H0 Z', '#FFF', .035) + p('M520 0 H640 L340 600 H220 Z', '#FFF', .03)
    s += r(62, 206, 116, 88, 'url(#cip)', 14) + l('M62 236 H102 M62 264 H102 M138 236 H178 M138 264 H178 M102 206 V294 M138 206 V294', '#8A6420', 3.5, .8) + cerceve(102, 228, 36, 44, '#8A6420', 3, 8, .8)
    s += ''.join(f'<path d="M{212+i*17} {222-i*9} q{18+i*4} {28+i*9} 0 {56+i*18}" fill="none" stroke="#FFF" stroke-width="7" stroke-linecap="round" opacity=".75"/>' for i in range(3))
    # logo: sütunlu bina + ad
    b = p('M-34 -12 L0 -36 L34 -12 Z', '#E8C566') + r(-32, -8, 64, 6, '#E8C566') + ''.join(r(X, 2, 8, 26, '#E8C566') for X in (-26, -9, 8, 22)) + r(-36, 32, 72, 8, '#E8C566', 2)
    return svg(s + grp(b, 100, 96, 1.05) + t(156, 116, 48, 'ZAMAN BANK', '#FFF4DC', 6, 'start') + r(0, 592, 1000, 8, '#E8C566', 0, .8), f'<linearGradient id="z" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#1C8A84"/><stop offset=".5" stop-color="#0F5A66"/><stop offset="1" stop-color="#0A3444"/></linearGradient>' + gr('cip', (0, '#F6DE96'), (1, '#C99A3A')), 1000, 600)
def para(x, y, n, k=1.0): return ''.join(grp(el(0, 0, 46, 16, '#B8842A') + r(-46, -14, 92, 14, '#D9A93C') + el(0, -14, 46, 16, '#F6D06A') + el(0, -14, 33, 11, '#E0B04A'), x + (3 if i % 2 else -2), y - i * 15 * k, k) for i in range(n))
def kumbara():
    """Teneke banka kumbarası: kulplu, yuvarlak köşeli; yanında bozuk paralar."""
    s = el(250, 440, 200, 26, '#000', .28) + l('M176 128 Q176 52 250 52 Q324 52 324 128', '#C9CED6', 15) + r(92, 118, 316, 318, 'url(#k)', 44) + p('M300 118 H364 a44 44 0 0 1 44 44 V392 a44 44 0 0 1 -44 44 H300 Z', '#000', .15) + r(92, 118, 316, 60, '#FFF', 44, .13) + r(180, 138, 140, 17, '#0A2C36', 8) + r(180, 138, 140, 5, '#000', 4, .5)
    s += don(el(0, 0, 40, 40, '#F6D06A') + halka_(0, 0, 30, '#C98A2A', 4) + t(0, 14, 38, '₺', '#B0752A', 0), 250, 92) + r(180, 143, 140, 14, '#0E6A6C') + r(116, 210, 268, 134, '#FFF4DC', 14) + cerceve(126, 220, 248, 114, '#C9A23B', 3, 8)
    s += grp(p('M-34 -12 L0 -36 L34 -12 Z', '#0F5A66') + r(-32, -8, 64, 6, '#0F5A66') + ''.join(r(X, 2, 8, 20, '#0F5A66') for X in (-26, -9, 8, 22)) + r(-36, 26, 72, 7, '#0F5A66', 2), 250, 264, .82) + t(250, 322, 25, 'ZAMAN BANK', '#0F5A66', 2)
    s += c(250, 388, 21, '#D9B24A') + r(245, 380, 10, 18, '#5A3A18', 4) + c(250, 380, 7, '#5A3A18') + r(110, 428, 40, 16, '#0A2C36', 5) + r(350, 428, 40, 16, '#0A2C36', 5)
    return svg(s + para(436, 440, 5) + para(80, 446, 3) + para(376, 456, 1), gr('k', (0, '#1C9A90'), (1, '#0C4C5A')), 520, 480)
def kasa():
    """Sigorta: kapısı aralık çelik kasa, önünde kalkan."""
    s = el(250, 440, 210, 26, '#000', .28) + r(60, 90, 340, 340, '#5C6A7C', 22) + r(60, 90, 340, 24, '#FFF', 22, .14) + r(92, 122, 276, 276, '#232C38', 12) + r(92, 258, 276, 12, '#4A586A')
    s += f'<clipPath id="r1"><rect x="92" y="122" width="276" height="136"/></clipPath><g clip-path="url(#r1)">' + ''.join(don(bsaat(0, 0, 36, *q), X, 196, 0) for X, q in ((152, ('#7A3E22', '#FFF8E6', '#DDB04A')), (240, ('#B9C1CA', '#20566E', '#D7DDE3')), (326, ('#23252B', '#FFF8E6', '#DDB04A')))) + '</g>'
    s += ''.join(r(X, 362 - i * 18, 60, 15, '#F0C04C' if i % 2 else '#DDA83A', 3) for X in (110, 176) for i in range(3)) + r(84, 420, 60, 22, '#3E4A5A', 5) + r(316, 420, 60, 22, '#3E4A5A', 5)
    s += p('M400 90 L478 62 Q486 62 486 72 V450 Q486 460 478 458 L400 430 Z', '#6E7D90') + p('M412 112 L466 94 V428 L412 408 Z', '#4A586A') + c(440, 262, 25, '#C9CED6') + ''.join(l(f'M440 262 L{440+30*math.cos(a):.0f} {262+40*math.sin(a):.0f}', '#C9CED6', 8) for a in (0.5, 2.6, 4.7)) + c(440, 262, 11, '#7A8798')
    k = 'M250 214 Q312 252 372 252 Q378 392 250 460 Q122 392 128 252 Q188 252 250 214 Z'
    return svg(s + grp(p(k, '#FFF4DC') + grp(p(k, '#2F9A66'), 250 * .09, 337 * .09, .91) + p('M250 236 Q306 268 358 270 Q360 382 250 440 Z', '#1F7A4E') + l('M196 334 L236 374 L312 294', '#FFF', 28), 0, 8), '', 520, 480)
BAYRAK = {'chf': r(0, 0, 200, 200, '#D8372D') + r(82, 42, 36, 116, '#FFF') + r(42, 82, 116, 36, '#FFF'), 'jpy': r(0, 0, 200, 200, '#FFF') + c(100, 100, 48, '#C8283A'),
          'usd': ''.join(r(0, i * 200 / 13, 200, 200 / 13 + .5, '#C8372D' if i % 2 == 0 else '#FFF') for i in range(13)) + r(0, 0, 108, 200 * 7 / 13, '#2F4A86') + ''.join(c(14 + i * 20 + (10 if j % 2 else 0), 13 + j * 19, 4.6, '#FFF') for j in range(5) for i in range(5 if j % 2 == 0 else 4))}
def bayrak(k): return svg(f'<clipPath id="y"><circle cx="100" cy="100" r="94"/></clipPath><g clip-path="url(#y)">{BAYRAK[k]}<circle cx="100" cy="100" r="94" fill="none" stroke="#000" stroke-width="10" opacity=".12"/></g>' + halka_(100, 100, 95, '#FFF', 8), '', 200, 200)
def gazete():
    """Gazete başlığı: ÇARŞI POSTASI (saydam)."""
    T = lambda x, y, s, txt, sp=0, a='middle', st='': f'<text x="{x}" y="{y}" font-family="DejaVu Serif" font-weight="bold" font-size="{s}" letter-spacing="{sp}" text-anchor="{a}" fill="#2A211B" {st}>{txt}</text>'
    ku = lambda x: c(x, 92, 44, '#2A211B') + c(x, 92, 37, '#F3E6CB') + ''.join(l('M%.1f %.1f L%.1f %.1f' % (x + 31 * math.sin(a), 92 - 31 * math.cos(a), x + 25 * math.sin(a), 92 - 25 * math.cos(a)), '#2A211B', 3.4) for a in np_acilar(12)) + l(f'M{x} 92 L{x-13} 78 M{x} 92 L{x+17} 72', '#2A211B', 4.6)
    return svg(r(0, 4, 1000, 7, '#2A211B') + r(0, 16, 1000, 2.5, '#2A211B') + ku(62) + ku(938) + T(500, 122, 80, 'ÇARŞI POSTASI', 3) + r(0, 160, 1000, 2.5, '#2A211B') + r(0, 168, 1000, 7, '#2A211B'), '', 1000, 180)
