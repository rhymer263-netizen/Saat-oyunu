"""Ultra lüks saatlerin 3D incelemedeki gösteri sesleri: Assets/Resources/Show/*.ogg
ve olay zamanları (nota, vuruş, patlama): Assets/Scripts/Core/WatchShow.Generated.cs

    python3 gosteri.py            # hepsi
    python3 gosteri.py opera kodo # yalnız bunlar (zaman tablosu yine tam yazılır)

Besteler kamu malı: Mozart Türk Marşı (K.331), Beethoven Für Elise ve Neşeye Övgü. Çalgılar MuseScore_General
(Assets/Resources/Music/LISANS.txt); motor, top, kalp, şimşek sesleri burada sıfırdan üretilir.
Hareketler (Core/WatchShow.cs) buradaki zamanlara uyar: sesi değiştirince ikisi birlikte yenilenir."""
import os, sys, subprocess, wave
import numpy as np
from concurrent.futures import ProcessPoolExecutor
from stage import Song, Track, N, line, filt, room, SR
from scipy.signal import fftconvolve

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.join(HERE, '..', '..')
OUT = os.path.join(REPO, 'Assets', 'Resources', 'Show')
TMP = os.environ.get('GOSTERI_TMP', '/tmp/gosteri')
GEN = os.path.join(REPO, 'Assets', 'Scripts', 'Core', 'WatchShow.Generated.cs')

# ---------------------------------------------------------------- araçlar
def sec(d): return int(d * SR)
def env(n, a, d): # hızlı yükselen, üstel sönen zarf
    t = np.arange(n) / SR
    return np.minimum(1, t / max(a, 1e-4)) * np.exp(-t / d)
def put(x, y, at, g=1.0, pan=0.0):
    i = sec(at)
    if i >= len(x): return
    y = y[:len(x) - i]; th = (pan + 1) * np.pi / 4
    x[i:i + len(y), 0] += y * g * np.cos(th) * 1.414; x[i:i + len(y), 1] += y * g * np.sin(th) * 1.414
def noise(n, seed): return np.random.default_rng(seed).normal(size=n)
def tone(f, d, dec, harm=((1, 1.0),), a=.002):
    n = sec(d); t = np.arange(n) / SR
    return sum(g * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (k ** .6) / dec) for k, g in harm) * np.minimum(1, t / a)
def sweep(f, d): # f: saniye -> Hz (dizi)
    return np.sin(2 * np.pi * np.cumsum(f) / SR)
def interp(pts, n): return np.interp(np.arange(n) / SR, [p[0] for p in pts], [p[1] for p in pts])
def reverb(x, secs=1.0, wet=.25, bright=5200):
    ir = room(secs, bright=bright); n = len(x)
    return x + wet * np.stack([fftconvolve(x[:, c], ir[:, c])[:n] for c in (0, 1)], 1)
def save(name, x, lufs=-16, title='', q='4', fade=.25):
    f = sec(fade); x[-f:] *= np.linspace(1, 0, f)[:, None]
    x = x / (np.abs(x).max() + 1e-9) * .9
    x = np.tanh(x * 1.15) / np.tanh(1.15) * .9
    os.makedirs(TMP, exist_ok=True); os.makedirs(OUT, exist_ok=True); p = f'{TMP}/{name}.wav'
    def dump(y):
        w = wave.open(p, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
    dump(x)
    import re
    r = subprocess.run(['ffmpeg', '-hide_banner', '-i', p, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr
    I = float(re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1]); g = min(10 ** ((lufs - I) / 20), .97 / np.abs(x).max())
    dump(x * g); ogg(name, p, title, q)
    print(f'{name}: {len(x) / SR:.1f} sn {I + 20 * np.log10(g):.1f} LUFS {os.path.getsize(f"{OUT}/{name}.ogg") // 1024} KB')
def ogg(name, src, title, q='4'):
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', src, '-codec:a', 'libvorbis', '-q:a', q, '-metadata', f'title={title}', '-metadata', 'artist=Saat Dükkânı', f'{OUT}/{name}.ogg'], check=True)
def readwav(p):
    w = wave.open(p); return np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, 2).astype(np.float64) / 32768

def notes(s, *tracks): # çalınan bütün notalar: (saniye, nota)
    return sorted((s.time(t), N(p)) for tr in tracks for t, d, p, v in tr.notes)

# ---------------------------------------------------------------- piyano (Opera)
def chordline(tr, txt, start, v, human=None):
    """'[C4 E4]:.5 r:1 A3:.5>' ; köşeli ayraç akor"""
    import re
    t = start; out = []
    for tok in re.findall(r'\[[^\]]*\]:[\d.]+[<>~]*|[^\s|]+:[\d.]+[<>~]*', txt):
        names, d = tok.rsplit(':', 1); acc = 1.0
        while d[-1] in '<>~': acc *= {'>': 1.2, '<': .8, '~': .97}[d[-1]]; d = d[:-1]
        d = float(d)
        if names != 'r':
            ps = names.strip('[]').split()
            for k, p in enumerate(ps): tr.note(t + k * .006, d * (.55 if d <= .5 else .9), p, v * acc * (1 if k == len(ps) - 1 else .85))
            out.append((t, d, N(ps[-1]), acc))
        t += d
    return out, t

def octave(txt): # 'A5:.5 B5:.5' -> sekizli
    r = []
    for tok in txt.split():
        if tok == '|' or tok[0] == 'r': r.append(tok); continue
        n, d = tok.split(':'); lo = n[:-1] + str(int(n[-1]) - 1); r.append(f'[{lo} {n}]:{d}')
    return ' '.join(r)

OPERA_LEAD = 1.9  # perde kapanır, açılır, sonra müzik
def opera():
    s = Song('opera', 128, seed=7, rv=1.5, bright=6000, title='Türk Marşı')
    r = Track(s, 'sag', 0, gain=0, pan=.12, send=.16, jit=.003, eq=[(2500, 1.5, 1)]); l = Track(s, 'sol', 0, gain=-3.5, pan=-.14, send=.14, jit=.003)
    b0 = OPERA_LEAD * 128 / 60
    A = '''B4:.25 A4:.25 G#4:.25 A4:.25 | C5:.5> r:.5 D5:.25 C5:.25 B4:.25 C5:.25 | E5:.5> r:.5 F5:.25 E5:.25 D#5:.25 E5:.25 |
      B5:.25> A5:.25 G#5:.25 A5:.25 B5:.25> A5:.25 G#5:.25 A5:.25 |'''
    a1 = A + ' C6:1> A5:.5 C6:.5 | [G5 B5]:.5> [F#5 A5]:.5 [E5 G5]:.5 [F#5 A5]:.5 | [G5 B5]:.5> [F#5 A5]:.5 [E5 G5]:.5 [F#5 A5]:.5 | [G5 B5]:.5> [F#5 A5]:.5 [E5 G5]:.5 [D#5 F#5]:.5 | E5:1 '
    B = '''[C5 E5]:.5 [D5 F5]:.5 | [E5 G5]:.5> [E5 G5]:.5 A5:.25 G5:.25 F5:.25 E5:.25 | [B4 D5]:1> [C5 E5]:.5 [D5 F5]:.5 | [E5 G5]:.5> [E5 G5]:.5 A5:.25 G5:.25 F5:.25 E5:.25 | [B4 D5]:1>
      [A4 C5]:.5 [B4 D5]:.5 | [C5 E5]:.5> [C5 E5]:.5 F5:.25 E5:.25 D5:.25 C5:.25 | [G#4 B4]:1> [A4 C5]:.5 [B4 D5]:.5 | [C5 E5]:.5> [C5 E5]:.5 F5:.25 E5:.25 D5:.25 C5:.25 | [G#4 B4]:1> '''
    a2 = A + ' C6:1> A5:.5 B5:.5 | C6:.5> B5:.5 A5:.5 G#5:.5 | A5:.5> E5:.5 F5:.5 D5:.5 | C5:1> B4:.125 C5:.125 B4:.125 C5:.125 B4:.25 A4:.125 B4:.125 | A4:1 '
    C = octave('''A5:.5 B5:.5 | C#6:1> A5:.5 B5:.5 | C#6:.5> B5:.5 A5:.5 G#5:.5 | F#5:.5> G#5:.5 A5:.5 B5:.5 | G#5:.5> E5:.5 A5:.5 B5:.5 |
      C#6:1> A5:.5 B5:.5 | C#6:.5> B5:.5 A5:.5 G#5:.5 | F#5:.5> B5:.5 G#5:.5 E5:.5 |''') + ' [A4 C#5 E5 A5]:1> r:.5 [A4 C#5 E5 A5]:.5> [A4 C#5 E5 A5]:.5> r:.5 [A4 C#5 E5 A5]:2> '
    mel = []; t = b0
    for txt, v in ((a1, .58), (B, .62), (a2, .6), (C, .82)):
        m, t = chordline(r, txt, t, v); mel += m
    ce = '[C4 E4]:.5'; be = '[B3 E4]:.5'
    bar = lambda a, c, k=3: f'{a}:.5> ' + ' '.join([c] * k) + ' | '
    LA = bar('A3', ce) + bar('A3', ce) + f'A3:.5> {ce} A3:.5 {ce} | '
    L1 = 'r:1 | ' + LA + bar('A3', ce) + bar('E3', be) + bar('E3', be) + 'E3:.5> [B3 E4]:.5 B2:.5 [A3 D#4]:.5 | E3:1 r:1 | '
    L2 = 'C3:.5> C4:.5 E3:.5 E4:.5 | G3:1 r:1 | C3:.5> C4:.5 E3:.5 E4:.5 | G3:1 r:1 | A2:.5> A3:.5 C3:.5 C4:.5 | E3:1 r:1 | A2:.5> A3:.5 C3:.5 C4:.5 | E3:1 r:1 | '
    L3 = LA + bar('F3', '[A3 C4 D#4]:.5') + 'E3:.5> [A3 E4]:.5 D3:.5 [F3 B3]:.5 | C3:.5> [E3 A3]:.5 D3:.5 [F3 B3]:.5 | E3:.5> [A3 C4]:.5 E3:.5 [G#3 D4]:.5 | [A2 A3]:1 r:1 | '
    _, tl = chordline(l, L1 + L2 + L3, b0, .5)
    for i, c in enumerate('A A|A F#m|D B7|E E|A A|A F#m|D E7|A'.split('|')):  # yeniçeri bandosu: kırık akorlar
        for h, sym in enumerate(c.split()):
            V = {'A': 'A2 C#3 E3 A3', 'F#m': 'F#2 C#3 F#3 A3', 'D': 'D2 A2 D3 F#3', 'B7': 'B1 A2 D#3 F#3', 'E': 'E2 B2 E3 G#3', 'E7': 'E2 B2 D3 G#3'}[sym].split()
            for k, p in enumerate(V): l.note(tl + i * 2 + h - .09 + k * .03, .5, p, .62 + .05 * k)
            if not (i == 7): l.note(tl + i * 2 + h + .5, .35, V[-1], .5)
    e = tl + 14
    for at in (1.5, 2): [l.note(e + at, .4, p, .78) for p in ('A1', 'A2', 'E3')]
    [l.note(e + 3, 2, p, .85) for p in ('A1', 'A2', 'E3', 'A3')]
    s.render(t, f'{TMP}/opera1', tail=1.2, lufs=-16); ogg('opera', f'{TMP}/opera1.wav', 'Türk Marşı (Mozart)')
    return dict(len=s.time(t) + 1.2, notes=notes(s, r, l))

def elise():
    s = Song('elise', 74, seed=11, rv=1.7, bright=5200, title='Für Elise')   # vuruş: sekizlik çift = 1
    r = Track(s, 'sag', 0, gain=0, pan=.1, send=.2, jit=.005); l = Track(s, 'sol', 0, gain=-4, pan=-.12, send=.2, jit=.005)
    b0 = OPERA_LEAD * 74 / 60; q = .25
    def run(tr, txt, t, v, hold):
        ev, e = line(txt, t)
        for a, d, p, acc in ev: tr.note(a, max(d, hold), p, v * acc)
        return [(a, p) for a, d, p, _ in ev], e
    T = 'E5:.25> D#5:.25 E5:.25 B4:.25 D5:.25 C5:.25 | A4:.5> r:.25 C4:.25 E4:.25 A4:.25 | B4:.5> r:.25 E4:.25 {} | '
    th1 = 'E5:.25< D#5:.25< | ' + T.format('G#4:.25 B4:.25') + 'C5:.5> r:.25 E4:.25 E5:.25 D#5:.25 | ' + T.format('C5:.25 B4:.25')
    th = th1 + 'A4:.5> r:.25 B4:.25 C5:.25 D5:.25 | E5:.75> G4:.25 F5:.25 E5:.25 | D5:.75> F4:.25 E5:.25 D5:.25 | C5:.75> E4:.25 D5:.25 C5:.25 | B4:.5> r:.25 E4:.25 E5:.25 r:.25 | r:.25 E5:.25 E6:.25 r:.25 r:.25 D#5:.25 | E5:.25 r:.25 r:.25 D#5:.25 E5:.25 D#5:.25 | '
    th2 = T.format('G#4:.25 B4:.25') + 'C5:.5> r:.25 E4:.25 E5:.25 D#5:.25 | ' + T.format('C5:.25 B4:.25') + 'A4:2 '
    m1, t = run(r, th + th2, b0, .6, .3)
    A, E, C, G = 'A2:.25 E3:.25 A3:.25 r:.75 | ', 'E2:.25 E3:.25 G#3:.25 r:.75 | ', 'C3:.25 G3:.25 C4:.25 r:.75 | ', 'G2:.25 G3:.25 B3:.25 r:.75 | '
    R = 'r:1.5 | '
    strain = R + A + E + A + R + A + E
    run(l, 'r:.5 | ' + strain + A + C + G + A + 'E2:.25 E3:.25 r:.25 r:.25 r:.25 E4:.25 | ' + R + R + strain + 'A2:.25 E3:.25 A3:1.5 ', b0, .44, .6)
    s.render(t, f'{TMP}/elise1', tail=1.0, lufs=-17); ogg('elise', f'{TMP}/elise1.wav', 'Für Elise (Beethoven)')
    return dict(len=s.time(t) + 1.0, notes=notes(s, r, l))

# ---------------------------------------------------------------- gökkuşağı: her taş bir nota
def gokkusagi():
    bpm = 138; s = Song('gokkusagi', bpm, seed=5, rv=1.8, bright=7000, title='Neşeye Övgü')
    c = Track(s, 'selesta', 8, gain=0, pan=.05, send=.3, jit=.002); g = Track(s, 'glok', 9, gain=-9, pan=.25, send=.35, jit=.002)
    h = Track(s, 'arp', 46, gain=-4, pan=-.2, send=.28, jit=.004); k = Track(s, 'yaylı', 48, gain=-13, pan=0, send=.4, lp=4200)
    b0 = 1.2 * bpm / 60; L = 'E5:1 E5:1 F5:1 G5:1 | G5:1 F5:1 E5:1 D5:1 | C5:1 C5:1 D5:1 E5:1 | '
    mel, t = line(L + 'E5:1.5 D5:.5 D5:2 | ' + L + 'D5:1.5 C5:.5 C5:2', b0)
    for a, d, p, acc in mel:
        c.note(a, d * .95, p + 12, .72); g.note(a, d * .9, p + 24, .5)
    for i, sym in enumerate('C G C G C G C C'.split()):
        V = {'C': ['C3', 'G3', 'C4', 'E4', 'G4', 'C5', 'E5', 'G5'], 'G': ['G2', 'D3', 'G3', 'B3', 'D4', 'G4', 'B4', 'D5']}[sym]
        for j in range(8): h.note(b0 + i * 4 + j * .5, .9, V[j if i % 2 == 0 else [0, 2, 4, 6, 5, 4, 3, 2][j]], .42 + .08 * (j == 0))
        for p in {'C': ['C4', 'E4', 'G4'], 'G': ['B3', 'D4', 'G4']}[sym]: k.note(b0 + i * 4, 3.95, p, .4)
    gl = [N(x) for x in ('C4', 'D4', 'E4', 'G4', 'A4', 'C5', 'D5', 'E5', 'G5', 'A5', 'C6', 'D6', 'E6', 'G6', 'A6', 'C7')]  # baş ve son süpürme
    for j, p in enumerate(gl): h.note(b0 - 2.2 + j * .125, .8, p, .3 + .02 * j)
    e = b0 + 32
    for j, p in enumerate(gl): h.note(e - .6 + j * .11, 1.5, p, .4 + .02 * j)
    for p in ('C5', 'E5', 'G5', 'C6'): c.note(e + 1.2, 3, p, .7)
    g.note(e + 1.2, 3, 'C7', .6)
    s.render(e + 2.2, f'{TMP}/gok', tail=1.6, lufs=-17); ogg('gokkusagi', f'{TMP}/gok.wav', 'Neşeye Övgü (Beethoven)')
    return dict(len=s.time(e + 2.2) + 1.6, notes=[(s.time(a), p) for a, d, p, _ in mel], son=[s.time(e - .6), s.time(e + 1.2)])

# ---------------------------------------------------------------- tambur: darbuka
def tambur():
    bpm = 118; s = Song('tambur', bpm, seed=3, rv=.8, title='Darbuka')
    d = Track(s, 'darbuka', 0, gain=0, pan=0, send=.14, drum=True, jit=.002, eq=[(95, 4, .9)]); z = Track(s, 'tef', 0, gain=-9, pan=.3, send=.2, drum=True, jit=.003, hp=1500)
    b0 = .5; hits = []
    M = ['D.T.T.D.T...', ]
    def bar(t, pat, v=.8, st=.25):
        for i, ch in enumerate(pat):
            if ch == '.': continue
            a = t + i * st
            if ch == 'D': d.note(a, .5, 64, v, True); d.note(a, .5, 36, v * .8, True)
            elif ch == 'T': d.note(a, .2, 60, v * .9, True); d.note(a, .2, 62, v * .5, True)
            else: d.note(a, .15, 60, v * .42, True)
            if ch != 'k': hits.append((a, 0 if ch == 'D' else 1))
    P = ['D.TkT.kkD.kkT.kk', 'D.TkT.kkD.kkT.TT', 'DkTkTkDkDkTkTkkk', 'D.D.T.kkD.TkT.TT', 'DkkTkkTkDkTkTkTk', 'D.TT.TT.D.D.TTTT']
    for i, p in enumerate(P): bar(b0 + i * 4, p, .74 + .03 * i)
    for i in range(48):
        if i < 48: z.note(b0 + 4 + i * .5, .2, 54, .5 if i % 2 else .32)
    t = b0 + 24
    for j in range(16): d.note(t + j * .125, .1, 60, .35 + .035 * j, True)
    hits += [(t + j * .5, 1) for j in range(4)]
    for p in (64, 36, 60): d.note(t + 2, 1, p, 1.0, True)
    hits.append((t + 2, 0))
    s.render(t + 2.6, f'{TMP}/tam', tail=1.0, lufs=-16); ogg('tambur', f'{TMP}/tam.wav', 'Darbuka')
    hits.sort()
    return dict(len=s.time(t + 2.6) + 1.0, notes=[(s.time(a), k) for a, k in hits])

# ---------------------------------------------------------------- rulet
RULET = dict(len=12.0, birak=.35, dus=6.3, sek=[6.75, 7.1, 7.36, 7.55, 7.68], dur=10.9)
def rulet():
    n = sec(RULET['len']); x = np.zeros((n, 2)); t = np.arange(n) / SR
    roll = interp([(0, 0), (.35, 0), (.5, 1), (3, .8), (RULET['dus'], .45), (RULET['sek'][0], .05), (RULET['sek'][-1], 0), (12, 0)], n)
    speed = interp([(0, 3.2), (RULET['dus'], 1.0), (12, .8)], n); ph = np.cumsum(speed) / SR  # topun turu
    nz = filt(noise(n, 1), 'band', [700, 2600]) + .5 * filt(noise(n, 2), 'band', [180, 420]) * 2.2
    wob = .72 + .28 * np.cos(2 * np.pi * ph); pan = .7 * np.sin(2 * np.pi * ph)
    y = nz * roll * wob * .5
    x[:, 0] += y * np.sqrt((1 - pan) / 2) * 1.3; x[:, 1] += y * np.sqrt((1 + pan) / 2) * 1.3
    turn = interp([(0, 0), (.6, 1), (6, .55), (RULET['dur'], 0), (12, 0)], n)  # çarkın uğultusu
    x += (filt(noise(n, 3), 'low', 240) * turn * .7)[:, None]
    ivory = ((1, 1), (2.31, .7), (3.9, .5), (6.2, .25))
    def knock(at, g, f=1900, p=0): put(x, tone(f, .12, .018, ivory) + .5 * tone(f * .31, .12, .03), at, g, p)
    knock(.12, .5, 1400); knock(RULET['birak'], .9, 1500)
    knock(RULET['dus'], .5, 2100, -.4)
    for i, a in enumerate(RULET['sek']):
        knock(a, 1.2 * .82 ** i, 1750 + 90 * (i % 3), .5 * (-1) ** i); knock(a + .045, .5 * .8 ** i, 2300, -.3 * (-1) ** i)
    a = 1.0 # çarkın dili: bölmeler geçtikçe tık tık
    th = np.cumsum(turn) / SR * 2.2; k = np.floor(th * 4)
    for i in np.where(np.diff(k) > 0)[0]: put(x, tone(3200, .03, .006), i / SR, .10 + .05 * turn[i], .2)
    bell = ((1, 1), (2.0, .5), (2.76, .5), (5.4, .25), (8.1, .1))
    put(x, tone(1568, 1.1, .5, bell), RULET['dur'], .55); put(x, tone(2093, 1.1, .55, bell), RULET['dur'] + .16, .5, .2)
    save('rulet', reverb(x, .7, .16), -18, 'Rulet'); return RULET

# ---------------------------------------------------------------- büyük patlama
PATLAMA = dict(len=10.0, pat=[1.7, 3.3, 4.7, 6.3], yuk=[.0, 2.45, 3.9, 5.4])
def patlama():
    n = sec(PATLAMA['len']); x = np.zeros((n, 2)); rs = np.random.default_rng(8)
    m = sec(1.7); t = np.arange(m) / SR  # yükselen enerji
    y = filt(noise(m, 1), 'band', [300, 5000]) * (t / 1.7) ** 3 * .35 + sweep(90 * 2 ** (t / 1.7 * 3.2), m) * (t / 1.7) ** 2 * .28 + sweep(135 * 2 ** (t / 1.7 * 3.2), m) * (t / 1.7) ** 2 * .18
    put(x, y, 0)
    for i, (a, b) in enumerate(zip(PATLAMA['yuk'], PATLAMA['pat'])):
        if i: # havai fişek ıslığı
            k = sec(b - a - .12); u = np.arange(k) / k
            put(x, sweep(900 + 1500 * u - 500 * u ** 4 + 40 * np.sin(u * 60), k) * np.sin(np.pi * u) ** .6 * .11 + filt(noise(k, 20 + i), 'band', [1500, 4200]) * np.sin(np.pi * u) * .05, a, 1, -.5 + .45 * i)
        big = 1.25 if i in (0, 3) else .8
        k = sec(1.6); u = np.arange(k) / SR
        boom = sweep(38 + 95 * np.exp(-u * 11), k) * np.exp(-u * 3.0) * 1.5 + filt(noise(k, 40 + i), 'low', 700) * np.exp(-u * 5) * 1.4 + filt(noise(k, 50 + i), 'high', 2500) * np.exp(-u * 24) * .7
        put(x, boom, b, big, -.3 + .25 * i)
        for j in range(85 if big > 1 else 50): # çıtırtı
            at = b + .28 + rs.exponential(.5); c = sec(.03)
            if at < PATLAMA['len'] - .2: put(x, filt(noise(c, 1000 * i + j), 'high', 2200) * env(c, .0004, .004), at, .28 * np.exp(-(at - b) / 1.1), rs.uniform(-.9, .9))
    k = sec(2.6); sh = np.zeros(k) # sondaki pırıltı
    for j, f in enumerate((1568, 1975, 2349, 3136, 3951)): sh[sec(j * .09):] += tone(f, 2.6, .6)[:k - sec(j * .09)] * .11
    put(x, sh, 7.2, 1, .1)
    save('patlama', reverb(x, 1.6, .3, 3800), -15, 'Büyük Patlama', fade=.6); return PATLAMA

# ---------------------------------------------------------------- kodo: kalp atışı
def kodo():
    beats = []; t = .7
    for iv in [1.0, .96, .9, .82, .74, .66, .6, .55, .52, .5, .5, .5, .5, .54, .62, .74, .9, 1.02]: beats.append(round(t, 3)); t += iv
    L = t + .9; n = sec(L); x = np.zeros((n, 2))
    def thump(f, d, g): k = sec(.5); u = np.arange(k) / SR; return (sweep(f * (1 + .9 * np.exp(-u * 45)), k) * np.exp(-u / d) + filt(noise(k, int(f)), 'low', 160) * np.exp(-u / .03) * 1.1) * g
    for i, b in enumerate(beats):
        iv = (beats[i + 1] - b) if i + 1 < len(beats) else 1
        g = .85 + .35 * min(1, (1 - iv) * 2); put(x, thump(52, .13, 1.25), b, g); put(x, thump(64, .09, .85), b + iv * .3, g, .05)
    tick = tone(5200, .03, .004, ((1, 1), (1.7, .6))) ; tock = tone(3900, .03, .005, ((1, 1), (1.5, .6)))
    for i in range(int((L - .4) * 8)): put(x, tick if i % 2 else tock, .15 + i / 8, .06 + .03 * (i % 8 == 0), .3 if i % 2 else -.3)
    k = sec(L); u = np.arange(k) / SR; pad = sum(np.sin(2 * np.pi * f * u + p) for f, p in ((110, 0), (164.8, 1), (220.4, 2), (329.6, .5))) * interp([(0, 0), (4, .05), (8, .1), (L - 1.5, .05), (L, 0)], k)
    x += (filt(pad, 'low', 900) * .5)[:, None]
    save('kodo', reverb(x, 1.2, .18, 2600), -17, 'Kalp Atışı', fade=.5); return dict(len=L, beats=beats)

# ---------------------------------------------------------------- plazma
def plazma():
    rs = np.random.default_rng(4); L = 10.5; n = sec(L); x = np.zeros((n, 2)); u = np.arange(n) / SR
    zaps = [1.35]; t = 1.35
    while t < 8.1: t += rs.uniform(.16, .55); zaps.append(round(t, 3))
    zaps = [z for z in zaps if z < 8.3] + [8.75]
    lev = interp([(0, 0), (1.3, .5), (1.4, .8), (8.3, .9), (8.75, 1.1), (8.85, .5), (10, 0), (L, 0)], n)
    hum = sum(np.sign(np.sin(2 * np.pi * f * u)) * g for f, g in ((100, .5), (200.7, .25), (50, .5)))
    x += (filt(hum, 'low', 1100) * lev * .18 + filt(noise(n, 2), 'band', [2500, 7000]) * lev * (.06 + .05 * np.sign(np.sin(2 * np.pi * 100 * u))))[:, None]
    m = sec(1.35); v = np.arange(m) / SR; put(x, sweep(180 * 2 ** (v / 1.35 * 3.6), m) * (v / 1.35) ** 1.5 * .22, 0)
    for i, z in enumerate(zaps):
        last = i == len(zaps) - 1; k = sec(.9 if last else .22); w = np.arange(k) / SR; r = np.random.default_rng(100 + i)
        gate = (filt(np.abs(r.normal(size=k)), 'low', 90) > .78).astype(float)
        y = (filt(r.normal(size=k), 'high', 1400) * (.35 + gate) + np.sign(np.sin(2 * np.pi * np.cumsum(r.uniform(60, 2400, k // 200 + 1).repeat(200)[:k]) / SR)) * .5) * np.exp(-w / (.3 if last else .055))
        if last: y += sweep(60 + 60 * np.exp(-w * 8), k) * np.exp(-w * 4) * 2.0
        put(x, y, z, 1.2 if last else r.uniform(.35, .8), r.uniform(-.8, .8))
    save('plazma', reverb(x, .8, .15), -19, 'Plazma', fade=.5); return dict(len=L, zaps=zaps)

# ---------------------------------------------------------------- V16
DEVIR = [(0, 0), (.25, 0), (.3, .07), (1.0, .08), (1.12, .42), (1.7, .17), (2.7, .165), (3.0, .55), (3.35, .22), (3.9, .2), (4.3, .75), (4.75, .3), (5.1, .28), (6.0, .95), (6.25, .97), (6.3, .9), (6.5, 1.0), (7.5, 1.0), (8.7, .2), (9.9, .165), (10.5, .0), (11.3, 0)]
GERI = [7.7, 7.86, 7.95, 8.15, 8.42]   # gaz kesilince egzoz patlamaları
def motor():
    L = 11.3; n = sec(L); rpm = interp(DEVIR, n); rpm = filt(rpm, 'low', 9, 1); x = np.zeros((n, 2)); u = np.arange(n) / SR; rs = np.random.default_rng(6)
    hz = 8 + rpm * 118                       # krank (dev/sn)
    ph = np.cumsum(hz) / SR
    # Ateşleme darbeleri: V16 dört zamanlı -> turda 8; silindirler hafif farklı (gırtlaklı ses)
    gain = np.array([1, .72, .9, .66, 1.05, .78, .88, .7, .98, .74, .93, .64, 1.02, .8, .86, .69])
    f = ph * 8; idx = np.floor(f).astype(int) % 16; fr = f - np.floor(f)
    pulse = np.exp(-fr * 5.2) * (1 - np.exp(-fr * 60)) * gain[idx]
    pulse -= filt(pulse, 'low', 18)
    eng = filt(pulse, 'low', 3800) + .55 * np.sin(2 * np.pi * ph * 4) + .34 * np.sin(2 * np.pi * ph * 2 + .6) + .28 * np.sin(2 * np.pi * ph * 8 + 1)
    # Egzoz borusunun tınısı (sabit biçimler)
    form = eng * .5 + 1.5 * filt(eng, 'band', [90, 210]) + 1.1 * filt(eng, 'band', [380, 620]) + .8 * filt(eng, 'band', [1100, 1700])
    thr = np.clip(np.gradient(rpm) * SR * .9 + .35, .12, 1.0); thr = filt(thr, 'low', 6, 1); on = interp([(0, 0), (1.0, 0), (1.15, 1), (10.0, 1), (10.5, 0), (L, 0)], n)
    br = filt(noise(n, 1), 'band', [150, 2500]) * (pulse + .5) * .5
    y = np.tanh((form * (.45 + .8 * rpm) + br * (.3 + rpm)) * (1.1 + 1.6 * thr)) * (.26 + .74 * rpm ** .7) * on
    d = sec(.011); x[:, 0] += y; x[d:, 1] += y[:-d] * .6; x[:, 1] += y * .5
    turbo = sweep(1800 + 6200 * rpm ** 1.3, n) * np.clip(rpm - .3, 0, 1) ** 2 * .05 * on; x += turbo[:, None]
    for i in range(6): put(x, filt(noise(sec(.1), 60 + i), 'band', [300, 1800]) * env(sec(.1), .004, .03) + tone(150 + 12 * (i % 2), .1, .04, ((1, 1), (3, .5))), .3 + i * .118, .55)   # marş
    for i, g in enumerate(GERI): k = sec(.35); w = np.arange(k) / SR; put(x, filt(noise(k, 80 + i), 'low', 1500) * np.exp(-w * 26) * 2.2 + sweep(75 + 90 * np.exp(-w * 30), k) * np.exp(-w * 16), g, [1, .7, .8, .9, .6][i], rs.uniform(-.6, .6))
    save('motor', reverb(x, .5, .12, 3200), -16, 'V16'); return dict(len=L)

# ---------------------------------------------------------------- çift tourbillon
TUR = [(0, 0), (.6, .06), (2.2, .2), (5.2, 1.0), (7.4, 1.0), (10.2, .05), (10.8, 0), (11.4, 0)]
def firildak():
    L = 11.4; n = sec(L); v = interp(TUR, n); v = filt(v, 'low', 5, 1); x = np.zeros((n, 2)); ph = np.cumsum(2 + v * 78) / SR; u = np.arange(n) / SR
    for j, (m, g, p) in enumerate(((1, .5, 0), (2.02, .3, .4), (5, .2, -.4), (8.03, .14, .5))): # iki kafes: hafif akortsuz vınlama
        y = np.sin(2 * np.pi * ph * m * 4) * (.55 + .45 * np.sin(2 * np.pi * ph * .5 + j)) * v ** 1.1 * g
        x[:, 0] += y * (1 - p) * .5; x[:, 1] += y * (1 + p) * .5
    w = filt(noise(n, 3), 'band', [500, 3800]) * v ** 1.6 * (.5 + .3 * np.sin(2 * np.pi * ph * .5)); x += (w * .28)[:, None]
    k = np.floor(np.cumsum(3 + v * 26) / SR) # dişlilerin tıkırtısı
    for a in np.where(np.diff(k) > 0)[0]: put(x, tone(2600 + 900 * (k[a] % 3), .04, .006, ((1, 1), (1.6, .7))), a / SR, .2 * (1 - .55 * v[a]), .6 * (-1) ** int(k[a]))
    for j, f in enumerate((1046, 1318, 1568, 2093)): put(x, tone(f, 1.6, .5, ((1, 1), (2.76, .25), (5.4, .1))), 5.15 + j * .085, .2, -.4 + .27 * j)
    put(x, tone(1318, .8, .25, ((1, 1), (2.7, .3))), 10.75, .25)
    save('firildak', reverb(x, 1.0, .2), -18, 'Fırıldak'); return dict(len=L)

# ---------------------------------------------------------------- ters yüz
TERS = dict(len=13.6, kay=[.25, .95], don=[1.0, 2.3], gir=[2.4, 2.95], kay2=[9.7, 10.3], don2=[10.35, 11.6], gir2=[11.7, 12.2], cal=[3.6, 4.3, 5.0, 5.7, 6.7, 7.0, 7.7, 8.0])
def tersyuz():
    n = sec(TERS['len']); x = np.zeros((n, 2)); bell = ((1, 1), (2.0, .35), (2.76, .5), (5.4, .22), (8.93, .08))
    def slide(a, b, g=1): k = sec(b - a); u = np.arange(k) / k; put(x, filt(noise(k, int(a * 100)), 'band', [1800, 6500]) * np.sin(np.pi * u) ** .7 * (.7 + .3 * np.sign(np.sin(u * 190))) * .22, a, g)
    def click(a, g=1): put(x, tone(2300, .09, .012, ((1, 1), (1.47, .8), (3.1, .4))) + tone(420, .09, .02) * .9 + filt(noise(sec(.09), 9), 'high', 2500) * env(sec(.09), .0003, .006) * .7, a, g)
    def whoosh(a, b): k = sec(b - a); u = np.arange(k) / k; put(x, filt(noise(k, 77), 'band', [250, 1500]) * np.sin(np.pi * u) ** 1.5 * .35, a)
    for s, d, g in (('kay', 'don', 'gir'), ('kay2', 'don2', 'gir2')):
        click(TERS[s][0], .6); slide(*TERS[s]); click(TERS[s][1], .7); whoosh(*TERS[d]); click(TERS[d][1], .9); slide(*TERS[g]); click(TERS[g][1], 1.3)
    f = [N(z) for z in ('E5', 'C5', 'D5', 'G4', 'G4', 'D5', 'E5', 'C5')]  # çeyrek çanı: meşhur kule havası
    for a, p in zip(TERS['cal'], (76, 72, 74, 67, 67, 74, 76, 72)): put(x, tone(440 * 2 ** ((p - 69) / 12), 2.6, .8, bell), a, .5, .15 if p > 72 else -.15)
    save('tersyuz', reverb(x, 1.9, .3), -18, 'Ters Yüz', fade=.5); return TERS

ALL = dict(opera=opera, elise=elise, gokkusagi=gokkusagi, tambur=tambur, rulet=rulet, patlama=patlama, kodo=kodo, plazma=plazma, motor=motor, firildak=firildak, tersyuz=tersyuz)
def run(k): return k, ALL[k]()
def cs(r):
    fl = lambda v: f'{round(float(v), 3):g}f'; arr = lambda a: 'new[] { ' + ', '.join(fl(v) for v in a) + ' }'
    o = ['// <auto-generated>', '// Tools/MusicGen/gosteri.py tarafından seslerle birlikte üretildi; elle değiştirme.', '// </auto-generated>', 'namespace SaatOyunu.Core', '{',
         '    /// <summary>Gösteri seslerinin süreleri ve olay zamanları (saniye).</summary>', '    internal static class ShowTimes', '    {']
    c = lambda n, v: o.append(f'        public const float {n} = {fl(v)};'); a = lambda n, v: o.append(f'        public static readonly float[] {n} = {arr(v)};')
    for k, n in (('opera', 'Opera'), ('elise', 'Elise'), ('gokkusagi', 'Rainbow'), ('tambur', 'Drum')):
        c(n + 'Length', r[k]['len']); a(n + 'At', [t for t, _ in r[k]['notes']]); o.append(f'        public static readonly int[] {n}Note = new[] {{ ' + ', '.join(str(p) for _, p in r[k]['notes']) + ' };')
    c('RainbowFinale', r['gokkusagi']['son'][0]); c('RainbowChord', r['gokkusagi']['son'][1]); c('OperaLead', OPERA_LEAD)
    c('RouletteLength', RULET['len']); c('RouletteLaunch', RULET['birak']); c('RouletteDrop', RULET['dus']); c('RouletteStop', RULET['dur']); a('RouletteHops', RULET['sek'])
    c('BangLength', PATLAMA['len']); a('BangAt', PATLAMA['pat']); c('HeartLength', r['kodo']['len']); a('HeartAt', r['kodo']['beats']); c('PlasmaLength', r['plazma']['len']); a('PlasmaAt', r['plazma']['zaps'])
    c('EngineLength', DEVIR[-1][0]); a('EngineT', [p[0] for p in DEVIR]); a('EngineRpm', [p[1] for p in DEVIR]); a('EnginePops', GERI)
    c('SpinLength', TUR[-1][0]); a('SpinT', [p[0] for p in TUR]); a('SpinSpeed', [p[1] for p in TUR]); c('FlipLength', TERS['len'])
    a('FlipOut', TERS['kay'] + TERS['don'] + TERS['gir']); a('FlipBack', TERS['kay2'] + TERS['don2'] + TERS['gir2']); a('FlipChimes', TERS['cal'])
    return '\n'.join(o + ['    }', '}', ''])

if __name__ == '__main__':
    import json
    want = sys.argv[1:] or list(ALL); os.makedirs(TMP, exist_ok=True); os.makedirs(OUT, exist_ok=True); cache = f'{TMP}/olay.json'
    res = json.load(open(cache)) if os.path.exists(cache) else {}
    with ProcessPoolExecutor(4) as ex:
        for k, v in ex.map(run, want): res[k] = v
    json.dump(res, open(cache, 'w'))
    if all(k in res for k in ALL): open(GEN, 'w', encoding='utf-8').write(cs(res)); print('yazıldı: WatchShow.Generated.cs')
