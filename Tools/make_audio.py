"""YANKI - oyundaki bütün sesleri ve müziği sıfırdan sentezler (kayıt veya hazır örnek kullanılmaz).
Çalıştırma: python Tools/make_audio.py"""
import os, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve, lfilter

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Yanki', 'Audio')

def rng(s): return np.random.default_rng(s)
def T(d): return np.arange(int(d * SR)) / SR
def bp(x, lo=None, hi=None, o=2):
    if lo and hi: s = butter(o, [lo, hi], 'band', fs=SR, output='sos')
    elif lo: s = butter(o, lo, 'high', fs=SR, output='sos')
    else: s = butter(o, hi, 'low', fs=SR, output='sos')
    return sosfilt(s, x, axis=0)
def noise(d, seed): return rng(seed).standard_normal(int(d * SR))
def slow(d, rate, seed, lo=0., hi=1.):
    """Yavaş değişen yumuşak rastgele eğri."""
    n = int(d * rate) + 4; p = rng(seed).random(n)
    x = np.linspace(0, n - 3, int(d * SR)); i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f)
    return lo + (hi - lo) * (p[i] * (1 - f) + p[i + 1] * f)
def env(n, a, d, p=1.):
    t = np.arange(n) / SR; return np.minimum(t / max(a, 1e-4), 1) * np.exp(-np.maximum(t - a, 0) / d) ** p
def ir(d, seed, hi=5000, pre=.012):
    n = int(d * SR); r = rng(seed); t = np.arange(n) / SR
    x = r.standard_normal((n, 2)) * np.exp(-t * 6.9 / d)[:, None]
    x = bp(x, 120, hi, 1); x = np.vstack([np.zeros((int(pre * SR), 2)), x]); return x / np.sqrt((x ** 2).sum(0))
def rev(x, d=2.2, wet=.3, seed=5, hi=5000, tail=True):
    if x.ndim == 1: x = np.stack([x, x], 1)
    k = ir(d, seed, hi); w = np.stack([fftconvolve(x[:, c], k[:, c]) for c in (0, 1)], 1)
    n = len(w) if tail else len(x); y = np.zeros((n, 2)); y[:len(x)] += x * (1 - wet * .4); y += w[:n] * wet; return y
def loop(x, f=1.5):
    """Başı ve sonu çapraz geçişle birleştirip kesintisiz döngü yapar."""
    n = int(f * SR); a = np.linspace(0, 1, n); a = np.sin(a * np.pi / 2); b = a[::-1]
    if x.ndim == 2: a = a[:, None]; b = b[:, None]
    y = x[:-n].copy(); y[:n] = y[:n] * a + x[-n:] * b; return y
def save(name, x, peak=.85, mono=False):
    x = np.asarray(x, float)
    if mono and x.ndim == 2: x = x.mean(1)
    x = x - x.mean(0); x = x / (np.abs(x).max() + 1e-9) * peak
    p = os.path.join(OUT, name + '.wav'); os.makedirs(os.path.dirname(p), exist_ok=True)
    wavfile.write(p, SR, (x * 32767).astype(np.int16))
def add(buf, x, t, g=1.):
    i = int(t * SR); n = min(len(x), len(buf) - i)
    if n > 0: buf[i:i + n] += x[:n] * g

# ---------- çalgılar ----------
def pluck(f, d=2.5, bright=.5, seed=0):
    """Karplus-Strong teli: bağlama benzeri."""
    n = int(d * SR); per = SR / f; N = int(per); r = rng(seed)
    ex = bp(r.standard_normal(N + 8), None, 1500 + 7000 * bright, 1)[:N]; ex -= ex.mean()
    x = np.zeros(n); x[:N] = ex; frac = per - N; dec = .9965 if f < 220 else .994
    a = np.zeros(N + 3); a[0] = 1; a[N] = -dec * .5 * (1 - frac); a[N + 1] = -dec * .5; a[N + 2] = -dec * .5 * frac
    y = lfilter([1.], a, x); body = bp(y, 180, 900, 1) * .8 + y * .6
    return body * np.minimum(1, (n - np.arange(n)) / (.08 * SR)) / (np.abs(body).max() + 1e-9)
def ney(f, d, seed=0, g0=None):
    """Nefesli, titreşimli flüt sesi."""
    t = T(d); vib = 1 + .006 * np.sin(2 * np.pi * 5.1 * t + seed) * np.clip((t - .35) / .5, 0, 1)
    fr = f * vib
    if g0: fr = fr * (g0 / f) ** np.exp(-t / .06)
    ph = 2 * np.pi * np.cumsum(fr) / SR
    tone = np.sin(ph) + .42 * np.sin(2 * ph + .4) + .22 * np.sin(3 * ph) + .07 * np.sin(4 * ph)
    br = bp(noise(d, seed + 99), f * .9, min(f * 5, 9000), 1) * .30
    e = np.clip(t / .13, 0, 1) * np.clip((d - t) / .22, 0, 1); e = e * (.8 + .2 * slow(d, 3, seed))
    return (tone * .5 + br) * e
def pad(fs, d, seed=0, hi=900):
    t = T(d); y = np.zeros((len(t), 2)); r = rng(seed)
    for f in fs:
        for k in range(5):
            det = 1 + (r.random() - .5) * .008; ph = r.random() * 6.28
            w = sum(np.sin(2 * np.pi * f * det * h * t + ph * h) / h ** 1.4 for h in range(1, 7)); pan = r.random()
            y[:, 0] += w * pan; y[:, 1] += w * (1 - pan)
    y = bp(y, 50, hi, 1); return y * (.7 + .3 * slow(d, .35, seed))[:, None] / len(fs)
def drum(kind, seed=0):
    if kind == 'dum': t = T(.7); return np.sin(2 * np.pi * (62 * t + 14 * (1 - np.exp(-t * 26)))) * np.exp(-t * 7) + bp(noise(.7, seed), None, 400) * np.exp(-t * 40) * .3
    t = T(.18); return bp(noise(.18, seed), 900, 5000) * np.exp(-t * 38) + np.sin(2 * np.pi * 420 * t) * np.exp(-t * 45) * .5
def voice(f, d, vowel='u', seed=0, g0=None, breath=.10):
    """Formant sentezi: mırıldanan çocuk / inleyen Suskun."""
    t = T(d); fr = np.full(len(t), float(f)) * (1 + .008 * np.sin(2 * np.pi * 5.4 * t) * np.clip((t - .25) / .4, 0, 1)) * (1 + .004 * (slow(d, 9, seed) - .5))
    if g0: fr *= (g0 / f) ** np.exp(-t / .07)
    ph = np.cumsum(fr) / SR; src = 2 * (ph % 1) - 1; src = bp(src, None, 3800, 1) + noise(d, seed) * breath
    F = {'u': [(330, 1), (800, .35), (2500, .06)], 'm': [(270, 1), (1100, .10), (2300, .04)], 'a': [(750, 1), (1250, .55), (2700, .14)], 'o': [(480, 1), (880, .5), (2500, .07)], 'e': [(520, 1), (1900, .4), (2700, .15)]}[vowel]
    y = sum(bp(src, c * .86, c * 1.16, 1) * g for c, g in F)
    return y * np.clip(t / .07, 0, 1) * np.clip((d - t) / .12, 0, 1)
def bell(f, d=6, seed=0):
    t = T(d); P = [(.5, .6, 1), (1, 1, .8), (1.19, .7, .62), (1.5, .45, .5), (2, .75, .42), (2.51, .3, .3), (3.01, .25, .22), (4.1, .18, .14)]
    y = sum(a * np.sin(2 * np.pi * f * r * t * (1 + .0004 * k) + k) * np.exp(-t / (d * l * .45)) for k, (r, a, l) in enumerate(P))
    return y + bp(noise(d, seed), 1500, 8000) * np.exp(-t * 70) * .4

# ---------- müzik: Re karar, Hicaz (1 b2 3 4 5 b6 b7) ----------
D = 146.83
def hz(s, base=D):
    sc = [0, 1.05, 3.9, 5, 7, 8.05, 10]; o, k = divmod(s, 7); return base * 2 ** ((sc[k] + 12 * o) / 12)
NINNI = [(4, 1.5), (3, .5), (2, 1), (3, 1), (4, 2), (3, 1), (2, 1), (1, 1), (0, 3), (2, 1), (3, 1), (4, 1), (5, 1.5), (4, .5), (3, 1), (2, 1), (3, 1), (2, 1), (1, 1), (0, 4)]

def m_theme():
    d = 78.; b = np.zeros((int((d + 5) * SR), 2)); beat = .92; r = rng(1)
    b += np.vstack([pad([D / 2, D * .75, D], d, 3, 700) * .30, np.zeros((5 * SR, 2))])
    arp = [0, 4, 7, 4, 2, 4, 7, 9]; t = 3.
    k = 0
    while t < d - 4:
        s = arp[k % 8] + (0 if (k // 16) % 2 == 0 else [0, -1, 0, 0, 1, 0, -1, 0][k % 8])
        x = pluck(hz(s, D / 2 if k % 8 == 0 else D), 3.4, .32 + .2 * r.random(), k); p = .35 + .3 * r.random()
        add(b, np.stack([x * p, x * (1 - p)], 1), t + r.random() * .012, .34 + .12 * r.random()); t += beat / 2; k += 1
    t = 3. + beat * 8
    for rep in range(2):
        prev = None
        for i, (s, l) in enumerate(NINNI):
            f = hz(s + (7 if rep else 7)); x = ney(f, l * beat * 1.02, i + rep * 40, prev); prev = f
            add(b, np.stack([x * .55, x * .45], 1), t, .30); t += l * beat
        t += beat * 4
    save('Music/theme', rev(b, 3.4, .55, 8)[:int((d + 5) * SR)] * np.clip((d + 5 - np.arange(int((d + 5) * SR)) / SR) / 5, 0, 1)[:, None], .8)
def m_explore():
    d = 66.; b = pad([D / 4, D / 2, D * .53], d, 11, 420) * .5 + pad([D * 1.06, D * 1.5], d, 12, 900) * slow(d, .12, 4, 0, .5)[:, None] * .22
    r = rng(5); t = 4.
    while t < d - 6:
        x = pluck(hz(int(r.choice([0, 1, 4, 5, 7])), D), 4., .22, int(t * 10)); p = r.random(); add(b, np.stack([x * p, x * (1 - p)], 1), t, .22)
        if r.random() < .35: add(b, np.stack([x * p, x * (1 - p)], 1), t + .31, .12)
        t += r.uniform(3.2, 7.5)
    save('Music/explore', loop(rev(b, 4, .6, 9, tail=False), 5), .6)
def m_danger():
    bpm = 118; bt = 60 / bpm; bars = 12; d = bars * 4 * bt; b = np.zeros((int((d + 2) * SR), 2)); pat = 'D.t.D.ttD.t.DttD'
    for bar in range(bars):
        for i, c in enumerate(pat):
            if c != '.': x = drum('dum' if c == 'D' else 'tek', bar * 16 + i); add(b, np.stack([x, x * .8], 1), (bar * 4 + i / 4) * bt, .9 if c == 'D' else .32)
        for i in range(8):
            f = hz([0, 0, 1, 0, 0, 1, 2, 1][i] + [0, 0, 3, 1][bar % 4], D / 2); t = T(bt * .5); x = bp(np.sign(np.sin(2 * np.pi * f * t)) * .5 + 2 * ((f * t) % 1) - 1, None, 500 + 60 * bar) * np.exp(-t * 6); add(b, np.stack([x, x], 1), (bar * 4 + i / 2) * bt, .5)
    st = pad([D, D * 1.06, D * 1.5], d + 2, 21, 1700) * slow(d + 2, 6, 3, .2, 1)[:, None] * .5; b[:len(st)] += st[:len(b)]
    y = rev(b, 1.6, .25, 6, tail=False); n = int(d * SR); y[:len(y) - n] += y[n:]; save('Music/danger', y[:n], .8)
def m_finale():
    bpm = 104; bt = 60 / bpm; d = 32 * 4 * bt; b = np.zeros((int((d + 6) * SR), 2))
    for q in range(16):
        c = [[0, 4, 7], [0, 4, 7], [3, 7, 10], [1, 5, 8]][q % 4]; x = pad([hz(s, D) for s in c] + [hz(c[0], D / 2)], 8 * bt + 1.5, 30 + q, 700 + 90 * q); e = np.clip(np.arange(len(x)) / SR / 1.2, 0, 1) * np.clip((len(x) - np.arange(len(x))) / SR / 1.4, 0, 1); add(b, x * e[:, None], q * 8 * bt, .5)
    for bar in range(32):
        for i, c in enumerate('D...D.t.D..tD.tt' if bar > 7 else 'D.......D.......'):
            if c != '.': x = drum('dum' if c == 'D' else 'tek', bar * 16 + i); add(b, np.stack([x * .8, x], 1), (bar * 4 + i / 4) * bt, (.8 if c == 'D' else .3) * min(1, .4 + bar / 16))
        for i in range(16):
            if bar > 3: x = pluck(hz([0, 4, 7, 4][i % 4] + [0, 0, 3, 1][(bar // 2) % 4], D), 1.2, .6, bar * 16 + i); add(b, np.stack([x * (.3 + .4 * (i % 2)), x * (.7 - .4 * (i % 2))], 1), (bar * 4 + i / 4) * bt, .28)
    t = 8 * 4 * bt; prev = None
    for rep in range(2):
        for i, (s, l) in enumerate(NINNI):
            f = hz(s + 7 + 7 * 0); x = ney(f, l * bt * 1.4, i + 7, prev) + .6 * ney(f * 2, l * bt * 1.4, i + 70); prev = f; add(b, np.stack([x, x], 1), t, .34); t += l * bt * 1.36
    save('Music/finale', rev(b, 2.8, .4, 4)[:len(b)], .85)
def m_ending():
    d = 58.; b = np.zeros((int((d + 6) * SR), 2)); beat = 1.02; b[:int(d * SR)] += pad([D, D * 1.26, D * 1.5], d, 44, 1100) * np.clip(np.arange(int(d * SR)) / SR / 6, 0, 1)[:, None] * .3; t = 3.; prev = None
    for i, (s, l) in enumerate(NINNI):
        f = hz(s, D * 2); x = voice(f, l * beat * 1.02, 'u', i, prev, .05); prev = f; add(b, np.stack([x * .5, x * .5], 1), t, .9)
        for h in (0, 2, 4): add(b, np.stack([pluck(hz(s + h - 7, D), 3, .3, i * 3 + h)] * 2, 1), t + h * .02, .16)
        t += l * beat
    save('Music/ending', rev(b, 3.6, .5, 3)[:len(b)], .8)
def m_hum():
    beat = .95; tot = sum(l for _, l in NINNI) * beat + 2.5; b = np.zeros(int(tot * SR)); t = .2; prev = None
    for i, (s, l) in enumerate(NINNI): f = hz(s, D * 2); add(b, voice(f, l * beat * .98, 'm', i, prev, .07), t); prev = f; t += l * beat
    save('Sfx/elif_ninni', b, .8, True)

def call():
    d = 1.9; t = T(d); f = np.where(t < .32, 392., 523.) * (1 + .012 * np.sin(2 * np.pi * 5.6 * t) * (t > .6)); f = bp(np.concatenate([np.full(2000, f[0]), f]), None, 9, 1)[2000:]; f = np.clip(f, 330, 560)
    ph = np.cumsum(f) / SR; src = 2 * (ph % 1) - 1; src = bp(src, None, 5200, 1) + noise(d, 3) * .06
    def vow(F): return sum(bp(src, c * .88, c * 1.13, 1) * g for c, g in F)
    e = vow([(560, 1), (1950, .5), (2700, .25)]); i = vow([(330, 1), (2350, .55), (3000, .3)]); m = np.clip((t - .22) / .16, 0, 1)
    y = (e * (1 - m) + i * m) * np.clip(t / .05, 0, 1) * np.clip((1.45 - t) / .4, 0, 1) * (1 - .45 * np.exp(-((t - .30) / .05) ** 2)); y[t > 1.42] = 0; y += bp(noise(d, 8), 3500, 9000, 1) * np.exp(-((t - 1.47) / .07) ** 2) * .10
    x = rev(y, 3.6, .5, 21, 4200); e1 = np.zeros_like(x)
    for k, (dl, g) in enumerate(((.55, .35), (1.15, .2), (1.8, .11))): n = int(dl * SR); w = bp(x, None, 2600 - 700 * k, 1); e1[n:] += w[:-n] * g
    save('Sfx/echo_call', x + e1, .85)
    b = np.zeros(int(3.6 * SR)); tt = .1
    for i, (s, l) in enumerate(((4, .5), (3, .3), (2, .4), (4, 1.0))): add(b, voice(hz(s, D * 2), l * 1.05, 'm' if i < 3 else 'u', i, None, .07), tt); tt += l
    save('Sfx/elif_reply', rev(b, 3, .5, 22), .7, True)

# ---------- ortam ----------
def a_night():
    d = 44.; L = []
    for s in (1, 2):
        g = slow(d, .5, s, .25, 1) ** 1.6; w = bp(noise(d, s), 90, 520, 1) * g + bp(noise(d, s + 10), 600, 1500, 2) * g ** 2 * .22
        w += bp(noise(d, s + 20), None, 90, 1) * .8 * slow(d, .3, s + 3); L.append(w)
    b = np.stack(L, 1) * .5; r = rng(3)
    for _ in range(26):
        f = r.uniform(900, 1900); t = T(.16); x = np.sin(2 * np.pi * (f * t + f * .9 * t * t)) * np.exp(-t * 38); p = r.random(); add(b, np.stack([x * p, x * (1 - p)], 1), r.uniform(0, d - 2), r.uniform(.05, .2))
    for _ in range(3): x = voice(r.uniform(300, 420), 1.3, 'o', int(r.random() * 99), r.uniform(330, 470), .3) * .16; p = r.random(); add(b, rev(x * p, 4, .9, 2, 2200), r.uniform(4, d - 8), .5)
    save('Ambience/night', loop(b, 3), .55)
def a_water():
    d = 24.; b = np.zeros((int(d * SR), 2)); r = rng(9)
    for _ in range(46): l = r.uniform(.8, 2.2); n = int(l * SR); x = bp(r.standard_normal(n), r.uniform(200, 400), r.uniform(900, 2600), 1) * np.sin(np.linspace(0, np.pi, n)) ** 2; p = r.random(); add(b, np.stack([x * p, x * (1 - p)], 1), r.uniform(0, d - l), r.uniform(.2, .7))
    for _ in range(150): f = r.uniform(350, 1300); t = T(.05); x = np.sin(2 * np.pi * (f * t + f * 5 * t * t)) * np.exp(-t * 70); p = r.random(); add(b, np.stack([x * p, x * (1 - p)], 1), r.uniform(0, d - 1), r.uniform(.05, .28))
    save('Ambience/water', loop(b, 2), .5)
def a_memory():
    d = 32.; b = pad([D * 2, D * 2.52, D * 3], d, 8, 1500) * .10; r = rng(12)
    for bird in range(4):
        f0 = r.uniform(2300, 4300); pan = r.random(); t0 = r.uniform(0, 3)
        while t0 < d - 2:
            for k in range(r.integers(2, 7)): l = r.uniform(.05, .13); t = T(l); x = np.sin(2 * np.pi * (f0 * t + r.uniform(-9000, 9000) * t * t / 2)) * np.sin(np.pi * t / l); add(b, np.stack([x * pan, x * (1 - pan)], 1), t0 + k * .14, .12)
            t0 += r.uniform(2, 6)
    bz = np.sin(2 * np.pi * np.cumsum(slow(d, 2, 5, 205, 240)) / SR); b += np.stack([bz * slow(d, .6, 6), bz * slow(d, .6, 7)], 1) * .03
    for _ in range(9): x = voice(r.uniform(330, 520), .4, r.choice(['a', 'e', 'o']), int(r.random() * 500), r.uniform(300, 600), .1); add(b, rev(x, 1.5, .8, 3, 2500), r.uniform(1, d - 3), .10)
    save('Ambience/memory', loop(rev(b, 2, .4, 13, tail=False), 2), .5)
def a_fire():
    d = 10.; b = bp(noise(d, 2), 80, 500, 1) * slow(d, 7, 2, .3, 1) * .35; r = rng(4)
    for _ in range(80): n = int(r.uniform(.002, .02) * SR); x = r.standard_normal(n) * np.exp(-np.arange(n) / n * 5); add(b, bp(x, 1200, 9000, 1), r.uniform(0, d - .1), r.uniform(.2, 1.4))
    save('Ambience/fire', loop(b, 1), .5, True)
def a_gen():
    d = 8.; t = T(d); f = 27 * (1 + .01 * np.sin(2 * np.pi * .7 * t)); ph = np.cumsum(f) / SR; x = sum(np.sin(2 * np.pi * ph * h + h) / h ** .7 for h in range(1, 24)); p = np.exp(-((ph * 2) % 1) * 5); y = bp(x, 40, 900, 1) * (.5 + p) + bp(noise(d, 3), 300, 2600, 1) * p * .8
    save('Ambience/generator', loop(y, 1), .7, True)
def a_flood():
    d = 26.; b = np.stack([bp(noise(d, 1 + c), 30, 240, 1) * 1.6 * slow(d, 1, c, .6, 1) + bp(noise(d, 4 + c), 300, 2400, 1) * .5 * slow(d, 2, c + 5, .4, 1) for c in (0, 1)], 1); save('Ambience/flood', loop(b, 3), .9)
def a_siren():
    d = 18.; t = T(d); f = 250 + 260 * (.5 - .5 * np.cos(2 * np.pi * t / 6)) ; ph = 2 * np.pi * np.cumsum(f) / SR; x = np.tanh(2.4 * np.sin(ph) + .8 * np.sin(2 * ph)) + .5 * np.tanh(2 * np.sin(ph * 1.007)); save('Ambience/siren', rev(bp(x, 200, 2400, 1), 5, .75, 17, 2600, tail=False), .7)

# ---------- efektler ----------
def steps():
    for v in range(5):
        r = rng(v + 50); n = int(.42 * SR); t = np.arange(n) / SR; k = r.uniform(.85, 1.15)
        sq = bp(noise(.42, v), 160 * k, 900 * k, 1) * env(n, .02, .07) + bp(noise(.42, v + 9), 700, 2600, 1) * np.clip(1 - np.abs(t - .17) / .07, 0, 1) * .5
        for _ in range(5): f = r.uniform(300, 900); q = T(.04); add(sq, np.sin(2 * np.pi * (f * q + f * 8 * q * q)) * np.exp(-q * 80), r.uniform(.08, .26), .5)
        save(f'Sfx/step_mud_{v}', sq + np.sin(2 * np.pi * 70 * t) * env(n, .004, .035) * .9, .7, True)
        w = np.sin(2 * np.pi * 105 * k * t) * env(n, .002, .045) + np.sin(2 * np.pi * 233 * k * t) * env(n, .002, .03) * .6 + bp(noise(.42, v + 20), 400, 3000, 1) * env(n, .001, .012) * .7
        if v % 2: w += bp(np.sign(np.sin(2 * np.pi * np.cumsum(np.linspace(210, 330, n)) / SR)), 500, 2000, 1) * env(n, .06, .06) * .06
        save(f'Sfx/step_wood_{v}', w, .7, True)
        save(f'Sfx/step_stone_{v}', bp(noise(.42, v + 30), 900 * k, 5500, 1) * env(n, .001, .016) + np.sin(2 * np.pi * 130 * k * t) * env(n, .001, .02) * .8 + bp(noise(.42, v + 31), 2500, 8000, 1) * env(n, .03, .05) * .15, .6, True)
        x = bp(noise(.42, v + 40), 300, 3500, 1) * env(n, .03, .09)
        for _ in range(9): f = r.uniform(400, 1500); q = T(.05); add(x, np.sin(2 * np.pi * (f * q + f * 6 * q * q)) * np.exp(-q * 60), r.uniform(.04, .33), .5)
        save(f'Sfx/step_water_{v}', x, .7, True)
def suskun():
    for v in range(4):
        r = rng(v + 70); d = r.uniform(1.8, 2.8); f = r.uniform(68, 98); t = T(d)
        x = voice(f, d, 'o', v, f * r.uniform(.8, 1.3), .5) + .7 * voice(f * 1.49, d, 'u', v + 5, f * 1.7, .4); g = .55 + .45 * np.sign(np.sin(2 * np.pi * slow(d, 3, v, 9, 21) * t)) ; x = x * bp(g, None, 60, 1)
        for _ in range(16): fb = r.uniform(180, 520); q = T(.09); add(x, np.sin(2 * np.pi * (fb * q + fb * 3 * q * q)) * np.exp(-q * 34), r.uniform(.1, d - .2), .05)
        save(f'Sfx/suskun_groan_{v}', rev(x, 1.4, .35, 2, 3000), .8, True)
    for v in range(2):
        d = 1.7; t = T(d); f = 320 + 190 * np.exp(-((t - .35) / .3) ** 2) + 30 * slow(d, 22, v); ph = np.cumsum(f) / SR; s = (2 * (ph % 1) - 1) + (2 * ((ph * 1.51) % 1) - 1) * .7 + noise(d, v) * .7
        y = sum(bp(s, c * .85, c * 1.2, 1) * g for c, g in ((700, 1), (1500, .9), (2900, .5))); save(f'Sfx/suskun_scream_{v}', rev(np.tanh(y * 3) * np.clip(t / .05, 0, 1) * np.clip((d - t) / .7, 0, 1), 2, .4, 3, 4000), .9, True)
    d = 3.4; x = sum(voice(f, d, 'a', i, None, .25) * np.sin(np.linspace(0, np.pi, int(d * SR))) for i, f in enumerate((196, 247, 294))); save('Sfx/suskun_peace', rev(x, 3.5, .7, 4), .7, True)
    d = 5.; x = bp(noise(d, 8), 250, 1100, 1) * (np.sin(2 * np.pi * T(d) / 2.5) ** 2) * slow(d, 14, 3, .5, 1); r = rng(5)
    for _ in range(38): f = r.uniform(150, 420); q = T(.08); add(x, np.sin(2 * np.pi * (f * q + f * 3 * q * q)) * np.exp(-q * 40), r.uniform(0, d - .2), .5)
    save('Sfx/suskun_breath', loop(x, .6), .5, True)
def misc():
    d = 1.1; t = T(d); f = 2750 + 130 * np.sign(np.sin(2 * np.pi * 34 * t)); x = np.sin(2 * np.pi * np.cumsum(f) / SR) * (.7 + .3 * np.sin(2 * np.pi * 34 * t)) + bp(noise(d, 1), 2000, 6000, 1) * .18; save('Sfx/whistle', rev(x * np.clip(t / .02, 0, 1) * np.clip((d - t) / .05, 0, 1) * (np.abs(t - .42) > .05), 1.8, .4, 7), .8, True)
    d = .9; t = T(d); x = bp(noise(d, 2), 500, 3000, 1) * (np.exp(-t * 5) * .6 + (t > .62) * .5); x += np.sin(2 * np.pi * 1450 * t) * (t < .08) * .8; save('Sfx/radio', x, .6, True)
    d = 2.6; r = rng(8); t = T(d); x = np.zeros(len(t)); a = 0.
    for i in range(9): l = r.uniform(.12, .24); f = r.uniform(105, 150); y = voice(f, l, r.choice(['a', 'o', 'e', 'u']), i, f * 1.15, .25); add(x, y, a + .1); a += l + r.uniform(.02, .10)
    save('Sfx/radio_voice', np.tanh(bp(x, 500, 2600, 2) * 6) * .5 + bp(noise(d, 3), 700, 3500, 1) * .07, .6, True)
    n = int(.8 * SR); t = np.arange(n) / SR; save('Sfx/match', bp(noise(.8, 4), 1800, 9000, 1) * (env(n, .05, .10) + .35 * env(n, .2, .25)), .5, True)
    n = int(2.6 * SR); t = np.arange(n) / SR; x = bp(noise(2.6, 5), 60, 1100, 1) * env(n, .12, .6) + bp(noise(2.6, 6), 1500, 7000, 1) * env(n, .04, .25) * .3 + sum(np.sin(2 * np.pi * f * t) * env(n, .5, 1.0) * .12 for f in (293.7, 440, 587.3, 740)); save('Sfx/lamp_ignite', rev(x, 3, .5, 9), .9)
    n = int(.25 * SR); t = np.arange(n) / SR; save('Sfx/lantern_on', bp(noise(.25, 7), 1500, 6000, 1) * env(n, .001, .012) + np.sin(2 * np.pi * 1850 * t) * env(n, .001, .03) * .4 + bp(noise(.25, 8), 100, 900, 1) * env(n, .05, .06) * .7, .5, True)
    save('Sfx/lantern_off', bp(noise(.25, 9), 300, 2200, 1) * env(n, .01, .05) + np.sin(2 * np.pi * 1300 * t) * env(n, .001, .02) * .3, .4, True)
    n = int(.4 * SR); t = np.arange(n) / SR; save('Sfx/throw', bp(noise(.4, 10), 350, 1800, 1) * np.sin(np.pi * np.clip(t / .3, 0, 1)) ** 2, .45, True)
    for v in range(3):
        n = int(.5 * SR); t = np.arange(n) / SR; k = 1 + v * .13; x = sum(np.sin(2 * np.pi * f * k * t) * env(n, .0008, d) for f, d in ((820, .03), (1530, .02), (2480, .014))) + bp(noise(.5, v), 1500, 7000, 1) * env(n, .0005, .012); add(x, x[:9000].copy(), .13 + v * .02, .35); save(f'Sfx/stone_hit_{v}', rev(x, 1.1, .3, 5), .8, True)
    n = int(.5 * SR); t = np.arange(n) / SR
    for v in range(2): save(f'Sfx/hurt_{v}', np.sin(2 * np.pi * (75 - v * 8) * t) * env(n, .003, .09) + bp(noise(.5, v + 60), 150, 1200, 1) * env(n, .004, .05) + voice(330 - 30 * v, .5, 'a', v, 410, .5) * .7 * env(n, .02, .13), .85, True)
    d = 1.8; t = T(d); x = np.zeros(len(t))
    for t0, g in ((.02, 1), (.32, .7), (.92, 1), (1.22, .7)): q = T(.28); add(x, np.sin(2 * np.pi * (48 * q + 6 * (1 - np.exp(-q * 30)))) * np.exp(-q * 15), t0, g)
    save('Sfx/heartbeat', x, .9, True)
    n = int(.5 * SR); t = np.arange(n) / SR; save('Sfx/pickup', sum(pluck(f, .5, .5, i) * np.concatenate([np.zeros(int(i * .07 * SR)), np.ones(n - int(i * .07 * SR))]) for i, f in enumerate((hz(7), hz(9), hz(11)))), .5)
    x = np.zeros(int(.9 * SR)); r = rng(3)
    for _ in range(14): l = r.uniform(.02, .09); m = int(l * SR); add(x, bp(r.standard_normal(m), 1500, 9000, 1) * np.hanning(m), r.uniform(0, .7), r.uniform(.3, 1))
    save('Sfx/paper', x, .45)
    x = np.zeros(int(.7 * SR))
    for i in range(6): f = r.uniform(2200, 5200); q = T(.2); add(x, np.sin(2 * np.pi * f * q) * np.exp(-q * 30), r.uniform(0, .4), r.uniform(.3, 1))
    save('Sfx/keys', x, .5, True)
    d = 1.7; t = T(d); f = 95 + 210 * slow(d, 5, 4) ** 2; p = (np.cumsum(f) / SR) % 1; x = np.exp(-p * 14) * np.clip(t / .1, 0, 1) * np.clip((d - t) / .3, 0, 1); y = bp(x, 380, 2600, 1) + bp(x, 900, 1300, 2) * 1.5; add(y, np.sin(2 * np.pi * 85 * T(.3)) * np.exp(-T(.3) * 18), 1.35, .6); save('Sfx/door_open', rev(y, 1.2, .3, 6), .7, True)
    x = np.zeros(int(.6 * SR))
    for t0 in (0, .13, .3): n2 = int(.12 * SR); add(x, bp(noise(.12, int(t0 * 100)), 300, 2500, 1) * env(n2, .001, .02) + np.sin(2 * np.pi * 180 * T(.12)) * env(n2, .001, .03), t0)
    save('Sfx/door_locked', x, .6, True)
    save('Sfx/bell', rev(bell(523, 6.5), 4, .45, 11), .9, True); save('Sfx/tower_bell', rev(bell(196, 9), 5, .5, 12), .9)
    d = 2.2; t = T(d); f = 27 * np.exp(-t * 1.2); ph = np.cumsum(f) / SR; save('Sfx/generator_stop', bp(sum(np.sin(2 * np.pi * ph * h) / h ** .7 for h in range(1, 20)), 40, 900, 1) * np.exp(-t * 1.5), .7, True)
    n = int(1.3 * SR); x = bp(noise(1.3, 14), 150, 3000, 1) * env(n, .02, .22); r = rng(15)
    for _ in range(30): f = r.uniform(250, 1100); q = T(.07); add(x, np.sin(2 * np.pi * (f * q + f * 5 * q * q)) * np.exp(-q * 45), r.uniform(.05, 1.1), .4)
    save('Sfx/splash', x, .8, True)
    n = int(.09 * SR); save('Sfx/ui_hover', pluck(hz(14), .3, .3, 1) * env(int(.3 * SR), .001, .05), .25); save('Sfx/ui_click', pluck(hz(7), .5, .6, 2) * env(int(.5 * SR), .001, .12), .45)
    n = int(2.8 * SR); t = np.arange(n) / SR; x = np.sin(2 * np.pi * (44 * t + 16 * (1 - np.exp(-t * 5)))) * np.exp(-t * 1.9) + bp(noise(2.8, 16), 100, 900, 1) * env(n, .01, .3) * .4 + pad([D * 1.06, D * 1.5, D * 1.59], 2.8, 5, 2200)[:, 0] * env(n, .02, .8) * .5; save('Sfx/sting', rev(x, 2.5, .4, 10), .9)
    d = 3.; t = T(d); x = np.zeros(len(t)); r = rng(22)
    for k in range(5): l = .32; q = T(l); add(x, bp(r.standard_normal(len(q)), 500 if k % 2 else 350, 2300 if k % 2 else 1700, 1) * np.sin(np.pi * q / l) ** 1.3, k * .58, .6 if k % 2 else 1)
    save('Sfx/breath_run', loop(x[:int(2.9 * SR)], .1), .4, True)
    for v, (f, w) in enumerate(((560, 'a'), (640, 'e'))): save(f'Sfx/elif_gasp_{v}', voice(f, .38, w, v, f * .75, .6), .5, True)

def props():
    for v in range(3):   # boş tahta kova / tabure
        n = int(.7 * SR); t = np.arange(n) / SR; k = 1 + v * .11
        x = sum(np.sin(2 * np.pi * f * k * t) * env(n, .001, d) * g for f, d, g in ((212, .075, 1), (388, .05, .7), (655, .03, .5), (1120, .015, .3))) + bp(noise(.7, v + 80), 500, 3500, 1) * env(n, .0006, .016) * .8
        add(x, x[:14000].copy(), .16 + v * .03, .4); add(x, x[:9000].copy(), .29 + v * .02, .18); save(f'Sfx/prop_wood_{v}', rev(x, 1.0, .25, 5), .8, True)
    for v in range(3):   # bakır tencere, güğüm
        n = int(1.3 * SR); t = np.arange(n) / SR; k = 1 + v * .09
        x = sum(np.sin(2 * np.pi * f * k * t + i) * env(n, .0008, d) * g for i, (f, d, g) in enumerate(((612, .32, 1), (1187, .24, .8), (1743, .18, .6), (2610, .11, .5), (3925, .06, .35)))) + bp(noise(1.3, v + 90), 2500, 9000, 1) * env(n, .0004, .01)
        add(x, x[:22000].copy(), .14 + v * .03, .45); add(x, x[:16000].copy(), .25 + v * .04, .22); save(f'Sfx/prop_metal_{v}', rev(x, 1.3, .3, 6), .7, True)

ALL = [call, m_theme, m_explore, m_danger, m_finale, m_ending, m_hum, a_night, a_water, a_memory, a_fire, a_gen, a_flood, a_siren, steps, suskun, misc, props]
def run(i): ALL[i](); return ALL[i].__name__
if __name__ == '__main__':
    want = sys.argv[1:]                      # örnek: python make_audio.py call misc
    ids = [i for i, f in enumerate(ALL) if not want or f.__name__ in want]
    with ProcessPoolExecutor(6) as ex: print(', '.join(ex.map(run, ids)))
