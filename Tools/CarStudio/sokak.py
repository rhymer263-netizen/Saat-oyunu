"""Oyunun mahallesi: ilan fotoğraflarının çizim arka planı (düz renk + hafif geçiş)."""
import resvg_py, math, random, os
W, H = 1600, 1200
def r(x, y, w, h, f, rx=0, o=1, e=''): return f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{rx}" fill="{f}" opacity="{o}" {e}/>'
def p(d, f, o=1, e=''): return f'<path d="{d}" fill="{f}" opacity="{o}" {e}/>'
def l(d, c, w, o=1, e=''): return f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" opacity="{o}" stroke-linecap="round" {e}/>'
def c(x, y, q, f, o=1): return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{q}" fill="{f}" opacity="{o}"/>'
def t(x, y, s, txt, f, sp=2, a='middle'): return f'<text x="{x}" y="{y}" font-family="Liberation Sans" font-weight="bold" font-size="{s}" letter-spacing="{sp}" text-anchor="{a}" fill="{f}">{txt}</text>'
def awning(x, y, w, h, a, b, n=9):
    s = ''; q = w / n
    for i in range(n):
        f = a if i % 2 == 0 else b; X = x + i * q
        s += p(f'M{X} {y} h{q} v{h} a{q/2} {q/2} 0 0 1 {-q} 0 Z', f)
    return s + r(x, y, w, 9, '#000', 0, .12) + r(x, y + h - 6, w, 6, '#000', 0, .07) + r(x + 8, y + h + q / 2, w - 16, 26, '#1A1020', 0, .22)
def window(x, y, w, h, frame, lit=False, shut=None, pots=False):
    s = r(x - 9, y - 9, w + 18, h + 18, frame, 3) + r(x, y, w, h, '#F2D58A' if lit else '#5E8493') + (p(f'M{x+w*.15} {y+h} L{x+w*.5} {y} h{w*.2} L{x+w*.35} {y+h} Z', '#FFF', .16))
    s += r(x + w / 2 - 3.5, y, 7, h, frame) + r(x, y + h * .36, w, 6, frame) + r(x - 16, y + h + 9, w + 32, 12, '#F3E7CF', 3) + r(x - 12, y + h + 21, w + 24, 7, '#000', 0, .13)
    if shut:
        for X in (x - 9 - w * .52, x + w + 9):
            s += r(X, y - 9, w * .52, h + 18, shut, 3) + ''.join(r(X + 7, y + 4 + k * 15, w * .52 - 14, 6, '#000', 2, .17) for k in range(int((h - 6) / 15)))
    if pots:
        s += r(x - 4, y + h - 10, w + 8, 20, '#B4532F', 4)
        for k in range(5): X = x + w * (k + .5) / 5; s += c(X, y + h - 14, 13, '#3E8050') + c(X - 4, y + h - 22, 5.5, ['#E0564A', '#F4C04C', '#E57BA0'][k % 3])
    return s
def watch(x, y, q, band, face, rim):
    a = l(f'M{x} {y} l{q*.02} {-q*.5}', '#22252C', q * .09) + l(f'M{x} {y} l{q*.38} {-q*.18}', '#22252C', q * .09)
    return r(x - q * .42, y - q * 1.9, q * .84, q * 3.8, band, q * .2) + c(x, y, q, rim) + c(x, y, q * .78, face) + a
def shop(x, g, w):                                       # oyuncunun kendi dükkânı
    h = 372; y = g - h; s = r(x, y, w, h, '#1F6B54', 6) + r(x, y, w, 8, '#2F8A6C', 4)
    s += r(x + 18, y + 16, w - 36, 74, '#164E3E', 8) + f'<rect x="{x+26}" y="{y+24}" width="{w-52}" height="58" rx="5" fill="none" stroke="#D9A93C" stroke-width="3"/>' + t(x + w / 2, y + 66, 40, 'SAAT DÜKKÂNI', '#F2C84B', 5)
    vw = w * .60; s += r(x + 22, y + 108, vw, 192, '#123F33', 4) + r(x + 32, y + 118, vw - 20, 172, 'url(#vit)')
    for k, (b, f, m) in enumerate((('#C9A23B', '#F6EED8', '#D9B24A'), ('#8D949E', '#2D5C92', '#C5CAD0'), ('#6E3A20', '#FBF6E8', '#C98B7A'), ('#2A2C33', '#1E2026', '#AEB4BC'))): s += watch(x + 32 + (vw - 20) * (k + .5) / 4, y + 192, 23, b, f, m)
    s += r(x + 32, y + 240, vw - 20, 10, '#7A4A26') + r(x + 32, y + 250, vw - 20, 40, '#5A2A38') + p(f'M{x+60} {y+290} L{x+140} {y+118} h50 L{x+110} {y+290} Z', '#FFF', .13) + p(f'M{x+130} {y+290} L{x+210} {y+118} h16 L{x+146} {y+290} Z', '#FFF', .13)
    s += r(x + 22, y + 312, vw, 44, '#2A7D63', 4) + r(x + 34, y + 322, vw - 24, 24, '#1F6B54', 3)
    dx = x + vw + 40; dw = w - vw - 62; s += r(dx, y + 108, dw, h - 108, '#123F33', 4) + r(dx + 10, y + 118, dw - 20, h - 118, '#7A4A26') + r(dx + 24, y + 134, dw - 48, 134, '#F0D28A') + p(f'M{dx+34} {y+268} L{dx+dw-60} {y+134} h24 L{dx+66} {y+268} Z', '#FFF', .28)
    s += r(dx + 32, y + 176, dw - 64, 34, '#C8372D', 5) + t(dx + dw / 2, y + 201, 21, 'AÇIK', '#FFF4DC', 2) + r(dx + 24, y + 286, dw - 48, 62, '#653A1C', 3) + c(dx + dw - 22, y + 284, 6, '#E8B93E')
    return s
def grocer(x, g, w):
    h = 372; y = g - h; s = r(x, y, w, h, '#7B4A2B') + r(x + 14, y + 14, w - 28, 66, '#B5382C', 8) + t(x + w / 2, y + 61, 38, 'MAHALLE BAKKALI', '#FFF1D4', 2)
    s += r(x + 20, y + 130, w - 40, h - 130, '#3B2A2A') + r(x + 32, y + 142, w * .52, h - 160, '#5B4238')
    rnd = random.Random(4)
    for k in range(3):
        yy = y + 196 + k * 50; s += r(x + 32, yy, w * .52, 6, '#C98F4E'); X = x + 40
        while X < x + 24 + w * .52: q = rnd.choice((13, 16, 20)); hh = rnd.choice((22, 28, 33)); s += r(X, yy - hh, q, hh, rnd.choice(('#E6B23D', '#D2553F', '#3F8F7A', '#F2E3C2', '#4F7FB0')), 3); X += q + 5
    dx = x + w * .62; s += r(dx, y + 142, w * .3, h - 142, '#8FC0C6') + p(f'M{dx+10} {g} L{dx+80} {y+142} h34 L{dx+44} {g} Z', '#FFF', .22) + l(f'M{dx} {y+142} V{g} M{dx+w*.3} {y+142} V{g}', '#C98F4E', 9)
    s += awning(x + 4, y + 88, w - 8, 52, '#D0453A', '#FBF0DA', 11)
    for k, (f, m) in enumerate((('#F08A2C', '#D6701A'), ('#C9382F', '#A3271F'), ('#7DB04A', '#5E8E33'))):
        X = x + 26 + k * 104; Y = g - 60; s += ''.join(c(X + 15 + j * 17, Y - (6 if j % 2 else 0), 13, f if (j + k) % 2 else m) for j in range(5)) + r(X, Y, 98, 52, '#C4925A', 4) + r(X, Y + 15, 98, 5, '#8A5E33') + r(X, Y + 32, 98, 5, '#8A5E33') + r(X, Y, 98, 5, '#E0B47C', 2)
    return s
def house_door(x, g, w):
    s = r(x, g - 316, w, 316, '#F3E7CF', 4) + p(f'M{x+14} {g} V{g-230} a{w/2-14} {w/2-34} 0 0 1 {w-28} 0 V{g} Z', '#2C5F7C') + p(f'M{x+28} {g-222} a{w/2-28} {w/2-48} 0 0 1 {w-56} 0 Z', '#F2D58A')
    s += ''.join(r(x + 30 + j * (w - 60) / 2 + 4, g - 206 + k * 98, (w - 60) / 2 - 8, 84, '#234C66', 4) for j in range(2) for k in range(2)) + l(f'M{x+w/2} {g-222} V{g}', '#1B3A50', 4) + c(x + w / 2 + 14, g - 112, 6, '#E8B93E')
    return s + r(x - 14, g - 16, w + 28, 16, '#D8C9AC', 2) + r(x - 14, g - 16, w + 28, 4, '#FFF', 0, .4)
def cat(x, y, f='#E39A45', d='#B86F25'):
    s = p(f'M{x} {y} q-4 -44 20 -56 q22 -2 28 24 q6 18 4 32 Z', f) + c(x + 26, y - 66, 18, f) + p(f'M{x+10} {y-74} l2 -20 l14 10 Z M{x+42} {y-74} l-2 -20 l-14 10 Z', f) + l(f'M{x+50} {y-4} q26 2 22 -26', f, 9)
    return s + l(f'M{x+20} {y-82} v8 M{x+27} {y-84} v8 M{x+34} {y-82} v8 M{x+6} {y-30} h12 M{x+4} {y-18} h12', d, 3) + c(x + 19, y - 66, 2.6, '#222') + c(x + 33, y - 66, 2.6, '#222') + p(f'M{x+23} {y-60} h6 l-3 4 Z', '#D9705F')
def lamp(x, g):
    return r(x - 6, g - 520, 12, 520, '#2B3440') + r(x - 14, g - 34, 28, 34, '#222A34', 4) + r(x - 9, g - 300, 18, 10, '#222A34', 3) + p(f'M{x-26} {g-520} L{x+26} {g-520} L{x+18} {g-576} L{x-18} {g-576} Z', '#FFE7A6') + l(f'M{x-26} {g-520} L{x+26} {g-520} L{x+18} {g-576} L{x-18} {g-576} Z', '#2B3440', 5) + p(f'M{x-28} {g-576} L{x+28} {g-576} L{x} {g-604} Z', '#2B3440')
def pot(x, g):
    s = p(f'M{x-30} {g-54} h60 l-9 54 h-42 Z', '#B4532F') + r(x - 34, g - 62, 68, 14, '#C9653C', 3)
    for a, q in ((-46, 60), (-24, 78), (0, 88), (24, 78), (46, 60)): b = math.radians(a - 90); s += p(f'M{x} {g-60} q{q*math.cos(b)*.2-9} {q*math.sin(b)*.6} {q*math.cos(b)} {q*math.sin(b)} q{-q*math.cos(b)*.1+13} {-q*math.sin(b)*.3} {-q*math.cos(b)} {-q*math.sin(b)} Z', '#3E8050' if a % 48 else '#549A61')
    return s
def street(g, off=0, k=1.0, curb=46, pav=64):
    """g: duvarın yere değdiği yükseklik, off: yana kaydırma, k: yapıların boyu."""
    D = f'''<defs><linearGradient id="vit" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F0CF8E"/><stop offset="1" stop-color="#B9708A"/></linearGradient>
    <linearGradient id="yol" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9A9298"/><stop offset="1" stop-color="#6A6270"/></linearGradient>
    <linearGradient id="kal" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#C9B79A"/><stop offset="1" stop-color="#E4D5B8"/></linearGradient>
    <linearGradient id="gol" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2A1A30" stop-opacity=".30"/><stop offset=".75" stop-color="#2A1A30" stop-opacity="0"/></linearGradient>
    <radialGradient id="gun" cx=".8" cy=".1" r="1"><stop offset="0" stop-color="#FFE2A0" stop-opacity=".20"/><stop offset="1" stop-color="#FFE2A0" stop-opacity="0"/></radialGradient></defs>'''
    G = 0; b = ''
    def wall(x, w, f, trim='#F3E7CF'): return r(x, G - 1500, w, 1500, f) + r(x, G - 398, w, 14, trim) + r(x, G - 384, w, 8, '#000', 0, .13) + r(x + w - 10, G - 1500, 10, 1500, '#000', 0, .08)
    b += wall(-560, 380, '#8FB0BC') + house_door(-440, G, 150) + window(-452, G - 610, 116, 150, '#F3E7CF', True)
    b += wall(-180, 640, '#E9D7B0') + shop(-150, G, 580) + window(-60, G - 610, 110, 150, '#F3E7CF', False, '#2C6E58', True) + window(230, G - 610, 110, 150, '#F3E7CF', True, '#2C6E58')
    b += wall(460, 300, '#D98F7C') + house_door(530, G, 150) + window(548, G - 610, 116, 150, '#F3E7CF', False, None, True)
    b += wall(760, 520, '#E7BC6B') + grocer(784, G, 470) + window(840, G - 610, 110, 150, '#F3E7CF', True, '#7A4A26') + window(1090, G - 610, 110, 150, '#F3E7CF', False, '#7A4A26', True)
    b += wall(1280, 520, '#8FB0BC') + window(1360, G - 300, 110, 150, '#F3E7CF', False, '#38617A', True) + house_door(1560, G, 150) + window(1360, G - 610, 110, 150, '#F3E7CF', True)
    b += pot(488, G) + pot(724, G) + cat(1376, G - 146 + 5) + r(-600, G - 26, 2400, 26, '#000', 0, .07)
    s = D + r(0, 0, W, H, '#8FC3DC') + f'<g transform="translate({off} {g}) scale({k})">{b}</g>' + r(0, 0, W, g, 'url(#gol)')
    s += r(0, g, W, pav, 'url(#kal)') + ''.join(l(f'M{x} {g} l{(x-800)*pav*.0016} {pav}', '#A8956F', 2, .55) for x in range(-200, 1900, 105)) + l(f'M0 {g+pav*.45} H{W}', '#A8956F', 2, .5) + r(0, g, W, 9, '#2A1A30', 0, .18)
    s += r(0, g + pav, W, 7, '#F6EBD3') + r(0, g + pav + 7, W, curb - 24, '#B8A98E') + ''.join(l(f'M{x} {g+pav} v{curb-18}', '#8E8069', 3, .7) for x in range(40, 1700, 190))
    y = g + pav + curb - 17; s += r(0, y, W, H - y, 'url(#yol)') + r(0, y, W, 14, '#2A1A30', 0, .25)
    rnd = random.Random(7)                              # parke taşları
    yy = y + 18; h = 9.0; i = 0
    while yy < H:
        w = h * 3.1; X = -(i % 2) * w / 2 + (800 % w) - w
        while X < W: 
            q = rnd.random()
            if q < .30: s += r(X + 1.5, yy + 1, w - 3, h - 2, '#FFF' if q < .15 else '#1E1A28', h * .25, .05)
            X += w
        s += l(f'M0 {yy+h} H{W}', '#4A4755', 1.4, .22); yy += h; h *= 1.10; i += 1
    s += lamp(1490 if off < 100 else 120, g + pav - 6) if k < 1.2 else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}">{s}{r(0,0,W,H,"url(#gun)")}</svg>'
def save(f, svg): open(f, 'wb').write(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=W)))
from yol import OUT as O
SC = {'on34': dict(g=560, off=390, k=1.0), 'yan': dict(g=700, off=400, k=1.28), 'on': dict(g=610, off=560, k=1.15), 'arka34': dict(g=560, off=-250, k=1.0)}
if __name__ == '__main__':
    for n, a in SC.items(): save(f'{O}/s_{n}.png', street(**a))
