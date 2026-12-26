"""Yikik koy evini Blender'da kurar ve Unity icin FBX yazar.
  blender -b -P Tools/Blender/ev.py -- Kayikhane
Olculeri evler.json verir, onu Unity yazar (menu: Yanki > Gelistirici > Blender: ev listesini yaz).
Duvarlar, kapi ve pencereler HouseGen.cs ile aynidir, carpisma kutularina oturur.
Koordinat: fonksiyonlar Unity'nin (x, y yukari, z) duzeninde calisir, en sonda Blender eksenine cevrilir."""
import bpy, sys, json, math, os
import numpy as np
from mathutils import Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
TEX = os.path.join(ROOT, "Assets/Yanki/Art/Textures/"); OUT = os.environ.get("EV_OUT") or os.path.join(ROOT, "Assets/Yanki/Art/Blender/")
NAME = sys.argv[sys.argv.index("--") + 1]
S = {**dict(w=8, d=7, h=2.9, ruin=0.6, upper=True, backDoor=False, doorAt=0.5, doorWidth=1.15, seed=1, partition=False, tall=0, items=[]), **json.load(open(HERE + "/evler.json", encoding="utf8"))[NAME]}
rng = np.random.default_rng(S["seed"]); THICK, BASE, TILE, DOOR = 0.48, -0.4, 2.2, 2.6
Z = np.load(HERE + "/tas.npz"); HMAP, LAB = Z["h"], Z["lab"]; PX = HMAP.shape[0]; PPM = PX / TILE; SH = int(Z["shift"]) / PPM
R = lambda a, b: float(rng.uniform(a, b))
def n1(x, y=0.0, z=0.0): return noise.noise(Vector((float(x), float(y), float(z))))      # -1..1

def orient(V, F, D):
    """Yuzleri verilen yone (D) baktirir: ters duran yuzun kose sirasi cevrilir."""
    V, F, D = np.asarray(V, float), np.asarray(F, int).copy(), np.asarray(D, float); nrm = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); ters = (nrm * D).sum(1) < 0; F[ters] = F[ters][:, ::-1]; return F
def mid(V, F): return np.asarray(V, float)[np.asarray(F, int)].mean(1)

class Kit:                                                             # malzeme basina kose, uv ve yuz toplar
    def __init__(s): s.m = {}
    def add(s, mat, v, f, uv):
        V, F, U = s.m.setdefault(mat, ([], [], [])); o = sum(len(a) for a in V)
        V.append(np.asarray(v, float).reshape(-1, 3)); U.append(np.asarray(uv, float).reshape(-1, 2)); F.append(np.asarray(f, int).reshape(-1, 4) + o)
    def obj(s, name, mats):
        obs = []
        for mat, (V, F, U) in s.m.items():
            v, f, u = np.vstack(V), np.vstack(F), np.vstack(U)
            me = bpy.data.meshes.new(name + mat); vb = np.c_[-v[:, 0], -v[:, 2], v[:, 1]]                      # Unity -> Blender
            me.from_pydata(vb.tolist(), [], [[q for i, q in enumerate(t) if q not in t[:i]] for t in f[:, ::-1].tolist()])     # ayna cevirme yuzleri dondurur, sira ters yazilir; me.update()
            lay = me.uv_layers.new(name="UVMap"); li = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", li); lay.data.foreach_set("uv", u[li].ravel())
            me.materials.append(mats(mat)); ob = bpy.data.objects.new(name + mat, me); bpy.context.collection.objects.link(ob); obs.append(ob)
        return obs

# ---------------------------------------------------------------- duvar duzeni (HouseGen.Layout)
def layout():
    w, d, hw, hd = S["w"], S["d"], S["w"] / 2, S["d"] / 2
    def win(a, b): n = max(0, int(math.floor((b - a) / 2.3 + 1e-4))); return [(a + (b - a) * (i + .5) / n - .45, a + (b - a) * (i + .5) / n + .45, .95, 2.15) for i in range(n)]
    door, dw = w * S["doorAt"], S["doorWidth"] / 2
    f = [(door - dw, door + dw, 0, DOOR)] + win(.5, door - dw - .3) + win(door + dw + .3, w - .5)
    back = [(w * .5 - .6, w * .5 + .6, 0, DOOR)] if S["backDoor"] else win(w * .3, w * .7)
    return [((-hw, -hd), 0, w, f), ((hw, -hd), -90, d, win(.7, d - .7)), ((hw, hd), 180, w, back), ((-hw, hd), 90, d, win(.7, d - .7))] + ([((-hw + w * .62, -hd), -90, d, [(d * .5 - .65, d * .5 + .65, 0, DOOR)])] if S["partition"] else [])
WALLS = layout(); TH = [THICK] * 4 + [.13]; SHIFT = (S["seed"] - 21) * 1.913        # her ev fotografin baska yerinden baslar
def world(wall, p):                                                    # duvar yereli -> ev yereli (Unity Euler y)
    (sx, sz), yaw, _, _ = wall; a = math.radians(yaw); c, s = math.cos(a), math.sin(a); p = np.asarray(p, float).reshape(-1, 3)
    return np.c_[sx + p[:, 0] * c + p[:, 2] * s, p[:, 1] + BASE, sz - p[:, 0] * s + p[:, 2] * c]

TALL = (S["tall"] + 1) % 4 if S["upper"] else -1                        # ust kattan bir parcanin kaldigi kose
CORNER = [S["h"] * R(.92, 1.12) for _ in range(4)]                     # iki duvarin paylastigi kose yuksekligi
if TALL >= 0: CORNER[TALL] = S["h"] + 2.35
ENDS = {0: (0, 1), 1: (1, 2), 2: (2, 3), 3: (3, 0)}
# Yikik kenar: koseler ve iki aciklik arasi saglam kalir, aciklik ustleri once coker.
OPEN = set()                                                           # lentosu dusmus acikliklar
def profile(i):
    _, _, L, ops = WALLS[i]; sd = S["seed"] * 1.37 + i * 9.1
    def top(x):
        n = .5 + .62 * n1(x * .33 + sd, 3.1) + .25 * n1(x * .95 + sd, 7.7)
        t = S["h"] + .42 - (S["h"] - .95) * min(1, max(0, n * 1.5 - .32) * S["ruin"] * 1.45); t = max(t, 1.42)      # carpisma kutusu yuzunden daha alcagi olmaz
        for c, e in ((ENDS[i][0], x), (ENDS[i][1], L - x)) if i < 4 else ():
            if c == TALL: t = max(t, S["h"] + 2.55 - (S["h"] + 1.0) * e / 3.7 + .55 * n1(e * 1.5 + sd, 5.5) + .2 * n1(e * 4.1 + sd, 6.5))
        for j, (a, b, y0, y1) in enumerate(ops):
            if (i, j) in OPEN and a < x < b: t = min(t, y0 + .04)
        if i == 4: kos = min(TOPS[0 if x < L / 2 else 2]((WALLS[4][0][0] + S["w"] / 2) if x < L / 2 else S["w"] / 2 - WALLS[4][0][0]) - .1, S["h"] + .1); e = max(0, min(x, L - x) - THICK / 2)
        else: kos = CORNER[ENDS[i][int(x > L / 2)]]; e = min(x, L - x)
        g = min(1, max(0, (e - .3) / .5))
        return max(t, min(kos, S["h"] * 1.05) - max(0, e - .42) * 1.25) * g + kos * (1 - g) + .10 * n1(x * 2.7 + sd, 1.3) * g
    return top

NL = int(LAB.max()) + 1
def stones(x, y, ox, oy):
    c, q = np.floor((x + ox) * PPM).astype(int), np.floor((y + oy) * PPM).astype(int); l = LAB[(LAB.shape[0] - 1 - q) % LAB.shape[0], c % LAB.shape[1]]
    return l, l + NL * ((c // LAB.shape[1]) % 3 + 3 * ((q // LAB.shape[0]) % 5))
def hsample(x, y, ox, oy):
    u, v = (x + ox) * PPM - .5, LAB.shape[0] - 1 - ((y + oy) * PPM - .5); a, b = np.floor(u).astype(int), np.floor(v).astype(int); fu, fv = u - a, v - b; g = lambda i, j: HMAP[j % PX, i % PX]
    return (g(a, b) * (1 - fu) + g(a + 1, b) * fu) * (1 - fv) + (g(a, b + 1) * (1 - fu) + g(a + 1, b + 1) * fu) * fv

def face(k, i, side):
    """Duvarin bir yuzu. side -1: dis, +1: ic. Fotografin her tasi one cikar; tepedeki taslar butun butun kopar."""
    wall = WALLS[i]; _, _, L, ops = wall; top = TOPS[i]; TT = TH[i]; ext = THICK / 2 * (1 if side < 0 and i < 4 else -1); inner = side > 0 or i == 4
    gx, gy = .030, .024; nx, ny = int(round((L + 2 * ext) / gx)), int(math.ceil((max(top(q) for q in np.linspace(0, L, 60)) + .35) / gy)); HT = ny * gy; xs = np.linspace(-ext, L + ext, nx + 1); ys = np.linspace(0, HT, ny + 1)
    ox, oy = 3.1 * i + (1.7 if side > 0 else 0) + .5 + SHIFT, .13 * i + SHIFT * .31; ox += TILE * 40; oy += TILE * 40
    cx, cy = np.meshgrid((xs[1:] + xs[:-1]) / 2, (ys[1:] + ys[:-1]) / 2); _, lab = stones(cx, cy, ox, oy); lab = np.unique(lab, return_inverse=True)[1].reshape(cx.shape)
    cnt = np.bincount(lab.ravel()) + 1e-9; mx = np.bincount(lab.ravel(), cx.ravel(), len(cnt)) / cnt; my = np.bincount(lab.ravel(), cy.ravel(), len(cnt)) / cnt
    keep = np.array([c > 1 and my[q] < top(mx[q]) + (.05 * n1(q * 3.7, i) if not inner else .06 * n1(q * 5.1, i) - .05) for q, c in enumerate(cnt)])
    K = keep[lab]; tx = np.array([top(x) for x in cx[0]])
    for j, (x0, x1, y0, y1) in enumerate(ops):                          # acikligin iki yani: ortadan kesilen taslarin kalan yarisi durur
        if (i, j) in OPEN: K |= (((cx > x0 - .4) & (cx < x0)) | ((cx > x1) & (cx < x1 + .4))) & (cy < tx[None] - .14)
    for x0, x1, y0, y1 in ops: K &= ~((cx > x0) & (cx < x1) & (cy > y0) & (cy < y1))
    var = np.zeros_like(K); var[0] = K[0]                               # yere kadar baska tasa degmeyen, havada kalan taslar atilir
    while True:
        y_ = var.copy(); y_[1:] |= var[:-1]; y_[:-1] |= var[1:]; y_[:, 1:] |= var[:, :-1]; y_[:, :-1] |= var[:, 1:]; y_ &= K
        if (y_ == var).all(): break
        var = y_
    K = var
    # kose noktalari: tasin yuksekligi + tasin kendi cikintisi + duvarin genel egriligi
    X, Y = np.meshgrid(xs, ys); ls, _ = stones(X, Y, ox, oy); own = np.array([n1(q * 1.7, 5.5) for q in range(NL)])
    disp = hsample(X, Y, ox, oy) * .024 + own[ls] * .014
    disp += np.array([[.035 * n1(x * .55 + i * 4, y * .6, side) for x in xs] for y in ys])
    Zf = side * (TT / 2 + disp)
    P = np.stack([X, Y, Zf], -1); idx = np.arange((ny + 1) * (nx + 1)).reshape(ny + 1, nx + 1); UV = np.stack([X + ox - SH, Y + oy - SH], -1)
    q = np.stack([idx[:-1, :-1], idx[1:, :-1], idx[1:, 1:], idx[:-1, 1:]], -1)[K]; q = q if side < 0 else q[:, ::-1]
    v, u, f = [P.reshape(-1, 3)], [UV.reshape(-1, 2)], [q]; n = P.shape[0] * P.shape[1]
    # kopan taslarin yan ve ust yuzleri: icteki dolguya kadar iner; kapi ve pencerede iki yuz ortada bulusur
    pad = np.pad(K, 1); inop = np.zeros_like(pad)
    for x0, x1, y0, y1 in ops: inop[1:-1, 1:-1] |= (cx > x0) & (cx < x1) & (cy > y0) & (cy < y1)
    deep = np.array([.17 + .05 * n1(q * 2.3, 9.1) for q in range(len(cnt))])
    sv, su, sf = [], [], []
    for dy, dx, e in ((0, -1, ((0, 0), (1, 0))), (0, 1, ((1, 1), (0, 1))), (1, 0, ((1, 0), (1, 1))), (-1, 0, ((0, 1), (0, 0)))):
        nb = pad[1 + dy:pad.shape[0] - 1 + dy, 1 + dx:pad.shape[1] - 1 + dx]; io = inop[1 + dy:pad.shape[0] - 1 + dy, 1 + dx:pad.shape[1] - 1 + dx]
        r, c = np.nonzero(K & ~nb)
        for j, w in zip(r, c):
            A, B = P[j + e[0][0], c0 := w + e[0][1]], P[j + e[1][0], w + e[1][1]]; dd = TT / 2 + .02 if io[j, w] or dx else min(TT / 2, deep[lab[j, w]])
            iz = side * max(0, TT / 2 - dd); Ai, Bi = A.copy(), B.copy(); Ai[2] = Bi[2] = iz; jit = 0 if io[j, w] else .012
            Ai[:2] += jit * n1(A[0] * 9, A[1] * 9, 1), jit * n1(A[0] * 9, A[1] * 9, 2); Bi[:2] += jit * n1(B[0] * 9, B[1] * 9, 1), jit * n1(B[0] * 9, B[1] * 9, 2)
            o = n + len(sv); sv += [A, Ai, Bi, B]; t = dd * (.45 if not io[j, w] else 1); g = np.array([-dx * t, -dy * t]) if not io[j, w] else np.array([dx * t, dy * t])
            ua, ub = A[:2] + (ox - SH, oy - SH), B[:2] + (ox - SH, oy - SH); su += [ua, ua + g, ub + g, ub]; sf.append([o, o + 1, o + 2, o + 3] if side < 0 else [o + 3, o + 2, o + 1, o])
    if sv: v.append(np.array(sv)); u.append(np.array(su)); f.append(np.array(sf))
    v = np.vstack(v); used = np.zeros(len(v), bool); f = np.vstack(f); used[f] = True; m = np.cumsum(used) - 1
    k.add("tas", world(wall, v[used]), m[f], np.vstack(u)[used])
    colh = np.where(K.any(0), ny - np.argmax(K[::-1], 0), 0) * gy
    return (xs[1:] + xs[:-1]) / 2, colh, (K, xs, ys)

def core(k, i, xo, ho, xi, hi):
    """Iki yuzun arasindaki moloz dolgu: kopan yerin ustunde gorunen, topragi ve yosunu tutmus yuzey."""
    wall = WALLS[i]; L = wall[2]; xs = np.arange(-THICK / 2 + .03, L + THICK / 2 - .03, .06); zs = np.linspace(-TH[i] / 2 + .04, TH[i] / 2 - .04, 7)
    lo = np.minimum(np.interp(xs, xo, ho), np.interp(xs, xi, hi, left=9, right=9)); lo = np.minimum(np.minimum(lo, np.roll(lo, 1)), np.roll(lo, -1)); lo = np.convolve(np.pad(lo, 2, "edge"), np.ones(5) / 5, "valid")
    X, Zg = np.meshgrid(xs, zs, indexing="ij"); Y = np.array([[lo[a] - .02 + .05 * n1(x * 4, z * 5, i) + .035 * n1(x * 11, z * 11, i) - abs(z) * .15 for z in zs] for a, x in enumerate(xs)])
    P = np.stack([X, Y, Zg], -1).reshape(-1, 3); idx = np.arange(len(P)).reshape(X.shape)
    mid = (xs[1:] + xs[:-1]) / 2; ok = np.abs(np.diff(lo)) < .28
    for m_, x_ in enumerate(mid): ok[m_] |= not any(a - .2 < x_ < b + .2 for a, b, _, _ in wall[3])
    for j, (a, b, y0, y1) in enumerate(wall[3]):
        if (i, j) in OPEN or y0 > .1: ok &= ~((mid > a - .05) & (mid < b + .05)) | (lo[1:] < y0 + .1) | ((lo[1:] > y1 + .1) & ((i, j) not in OPEN))
        else: ok &= ~((mid > a - .05) & (mid < b + .05)) | (lo[1:] > y1 + .1)
    q = np.stack([idx[:-1, :-1], idx[:-1, 1:], idx[1:, 1:], idx[1:, :-1]], -1)[ok].reshape(-1, 4)
    k.add("yosun", world(wall, P), q, np.c_[P[:, 0], P[:, 2] + P[:, 1]])

def fill(k, i, A, B):
    """Dis ve ic yuzun taslari ayri yerden kopar; yalniz birinin kaldigi yerde arkasi bos gorunmesin diye ortaya moloz perdesi cekilir."""
    v, f = [], []
    for (K, xs, ys), (K2, x2, y2) in ((A, B), (B, A)):
        cx, cy = (xs[1:] + xs[:-1]) / 2, (ys[1:] + ys[:-1]) / 2; a = np.searchsorted(x2, cx) - 1; b = np.searchsorted(y2, cy) - 1; ok = (a >= 0) & (a < K2.shape[1]); other = np.zeros_like(K); rows = np.flatnonzero(b < K2.shape[0])
        other[np.ix_(rows, np.flatnonzero(ok))] = K2[np.ix_(b[rows], a[ok])]; other[:, ~ok] = True                                          # kosede oteki yuz yok, orayi kose taslari orter
        for q, c in zip(*np.nonzero(K & ~other)): o = len(v); v += [(xs[c], ys[q], 0), (xs[c], ys[q + 1], 0), (xs[c + 1], ys[q + 1], 0), (xs[c + 1], ys[q], 0)]; f.append([o, o + 1, o + 2, o + 3])
    if v: P = np.array(v, float); P[:, 2] += [.025 * n1(x * 5, y * 5, i) for x, y, _ in v]; k.add("yosun", world(WALLS[i], P), f, P[:, :2])

# ---------------------------------------------------------------- tek taslar
STONES = []
def pick(big):
    global STONES
    if not STONES:
        for q in rng.choice(LAB.max(), 260, replace=False):
            r, c = np.nonzero(LAB == q)
            if len(r) < 700: continue
            u0, u1, v0, v1 = np.percentile(c, 12), np.percentile(c, 88), np.percentile(r, 14), np.percentile(r, 86); STONES.append(((u0 / PPM - SH), (u1 / PPM - SH), ((LAB.shape[0] - 1 - v1) / PPM - SH), ((LAB.shape[0] - 1 - v0) / PPM - SH)))
        STONES.sort(key=lambda t: -(t[1] - t[0]) * (t[3] - t[2]))
    return STONES[int(R(0, len(STONES) * (.3 if big else 1)))]

def block(k, c, size, rot, big=False, rough=.09, mat="tas", tosurf=None, seg=(4, 2, 3)):
    """Kirik, koseleri yuvarlanmis tas. Kaplamasi fotografin tek bir tasindan gelir, uzerinde derz cizgisi olmaz."""
    sx, sy, sz = np.asarray(size) / 2; u0, u1, v0, v1 = pick(big); sd = R(0, 99); V, U, F = [], [], []
    ax = [(0, 1, 2, 1), (0, 1, 2, -1), (2, 1, 0, -1), (2, 1, 0, 1), (0, 2, 1, -1), (0, 2, 1, 1)]
    for a, b, n, sg in ax:
        na, nb = seg[a], seg[b]; o = len(V)
        for j in range(nb + 1):
            for i in range(na + 1):
                p = np.zeros(3); p[a] = 2 * i / na - 1; p[b] = 2 * j / nb - 1; p[n] = sg
                e = np.sort(np.abs(p)); r = 1 - .07 * (e[1] > .99) - .10 * (e[0] > .99)                      # kenar ve kose yuvarlama
                w = p * r; d = 1 + rough * 1.6 * n1(w[0] * 1.1 + sd, w[1] * 1.1, w[2] * 1.1) + rough * n1(w[0] * 2.6 + sd, w[1] * 2.6, w[2] * 2.6); V.append(w * d * (sx, sy, sz))
                fu, fv = i / na, j / nb; k_ = 1 if n != 1 else .8; U.append((u0 + (u1 - u0) * fu, v0 + (v1 - v0) * fv * k_))
        for j in range(nb):
            for i in range(na):
                q = [o + j * (na + 1) + i, o + (j + 1) * (na + 1) + i, o + (j + 1) * (na + 1) + i + 1, o + j * (na + 1) + i + 1]; F.append(q if (sg < 0) == ((a, b, n) in ((0, 1, 2),)) or (sg > 0 and (a, b, n) in ((2, 1, 0), (0, 2, 1))) else q[::-1])
    F = orient(V, F, mid(V, F))
    V = np.array(V) @ np.array(Matrix.Rotation(0, 3, "X") if rot is None else rot.to_matrix()).T + np.asarray(c, float); k.add(mat, V, F, U)
from mathutils import Euler
def ry(yaw, tx=0, tz=0): return Euler((math.radians(tx), math.radians(yaw), math.radians(tz)), "XYZ")

def timber(k, a, b, w, h, broken=(0, 0), mat="ahsap", sag=0.0):
    """Curumus kiris: lifli yuzey, hafif egri, kirik uclari sivri sivri."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); d /= L; up = np.array([0, 1, 0.]) if abs(d[1]) < .95 else np.array([1., 0, 0]); s = np.cross(up, d); s /= np.linalg.norm(s); t = np.cross(d, s)
    plank = mat == "doseme"; ns = max(3, int(L / .4)) if plank else max(4, int(L / .22)); ring = 8 if plank else 12; sd = R(0, 99); V, U, F = [], [], []; per = 2 * (w + h)
    ang = np.linspace(0, 1, ring, endpoint=False)
    def corner(q):
        z = q * 4; e, f = int(z) % 4, z - int(z); c = [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1)]; p = np.array(c[e]) * (1 - f) + np.array(c[e + 1]) * f; return p * (.93 if abs(abs(p[0]) - abs(p[1])) < .1 else 1)
    for i in range(ns + 1):
        m = i / ns
        for j in range(ring + 1):
            p = corner(ang[j % ring]); g = 1 + .13 * n1(j % ring * 2.1 + sd, m * L * .6) + .06 * n1(j % ring * 5.3 + sd, m * L * 3); l = m * L
            for end, br in ((0, broken[0]), (1, broken[1])):
                if br and i == end * ns: l += (1 if end else -1) * br * (.5 + .9 * n1(j % ring * 3.3 + sd, end * 7)); g *= .8
            V.append(a + d * l + s * p[0] * w / 2 * g + t * p[1] * h / 2 * g + np.array([0, -sag * math.sin(m * math.pi), 0]) + .02 * n1(m * L * .7 + sd, 4) * s); U.append((j / ring * per + sd, l + sd) if mat != "doseme" else (l + sd, j / ring * per + sd))
    for i in range(ns):
        for j in range(ring): o = i * (ring + 1) + j; F.append([o, o + 1, o + ring + 2, o + ring + 1])
    for end in (0, 1):
        c = len(V); o = end * ns * (ring + 1); V.append(np.mean(V[o:o + ring], 0) + d * (.02 if end else -.02) * (0 if plank else 1)); U.append((sd, sd))
        for j in range(ring): F.append([c, o + j + 1, o + j, c] if not end else [c, o + j, o + j + 1, c])
    V = np.array(V); C = V[:(ns + 1) * (ring + 1)].reshape(ns + 1, ring + 1, 3)[:, :ring].mean(1); D = mid(V, F)
    D[:ns * ring] -= np.repeat((C[1:] + C[:-1]) / 2, ring, 0); D[ns * ring:] = np.repeat([-d, d], ring, 0)
    k.add(mat, V, orient(V, F, D), U)

def rooftile(k, c, rot, half=False):
    L, r, V, U, F = (.2 if half else .38), .085, [], [], []; u, v = R(0, 1.5), R(0, 1.5)
    for t in (0, .012):
        for i in range(3):
            for j in range(7): a = math.pi * j / 6; q = (r - t) * (1 - .12 * i / 2); V.append((q * math.cos(a), q * math.sin(a) * .8, (i / 2 - .5) * L)); U.append((u + j * .035, v + i / 2 * L))
    for t in (0, 1):
        for i in range(2):
            for j in range(6): o = t * 21 + i * 7 + j; q = [o, o + 1, o + 8, o + 7]; F.append(q[::-1] if t == 0 else q)
    for j in range(6):
        for i in (0, 2): F.append([i * 7 + j, i * 7 + j + 1, 21 + i * 7 + j + 1, 21 + i * 7 + j][::(-1 if i else 1)])
    M = mid(V, F); D = M * (1, 1, 0); D[12:24] *= -1; D[24::2] = (0, 0, -1); D[25::2] = (0, 0, 1); F = orient(V, F, D)
    k.add("kiremit", np.array(V) @ np.array(rot.to_matrix()).T + np.asarray(c, float), F, U)

# ---------------------------------------------------------------- kurulum
TOPS = [profile(i) for i in range(len(WALLS))]
for i, w in enumerate(WALLS):
    for j, (a, b, y0, y1) in enumerate(w[3]):
        if min(TOPS[i](x) for x in np.linspace(a - .1, b + .1, 9)) < y1 + .34: OPEN.add((i, j))
duvar, parca = Kit(), Kit()
hw, hd, T2 = S["w"] / 2, S["d"] / 2, THICK / 2; H = []
for i in range(len(WALLS)):
    xo, ho, ko = face(duvar, i, -1); xi, hi, ki = face(duvar, i, 1); fill(duvar, i, ko, ki); core(duvar, i, xo, ho, xi, hi); H.append((xo, np.minimum(ho, np.interp(xo, xi, hi, left=9, right=9))))
for i, wall, sd in [(i, w, 1) for i, w in enumerate(WALLS)] + [(4, w, -1) for w in WALLS[4:]]:        # sivanin dokulmeden kalan parcalari
    L, ops, top = wall[2], wall[3], TOPS[i]; g = .045; xs = np.arange(T2, L - T2 + .001, g); ys = np.arange(.34, max(top(q) for q in np.linspace(0, L, 60)) + .1, g); X, Y = np.meshgrid(xs, ys); cx, cy = X[:-1, :-1] + g / 2, Y[:-1, :-1] + g / 2
    fld = lambda x, y: min((top(x) - .22 + .3 * n1(x * 1.9, y * 1.9, i + 30) - y) * 1.5, n1(x * .8 + i * 5 + SHIFT, y * .9, 40 + (sd < 0) * 7) + .5 * n1(x * 2.6, y * 2.6, 41 + i) + .22 * n1(x * 8, y * 8, 42) + .06)
    FV = np.array([[fld(x, y) for x in xs] for y in ys]); K = (FV[:-1, :-1] + FV[1:, :-1] + FV[:-1, 1:] + FV[1:, 1:]) > 0
    gy, gx = np.gradient(FV, g); gg = gx**2 + gy**2 + 1e-6; pk = np.pad(K, 1); cnt = pk[:-1, :-1].astype(int) + pk[1:, :-1] + pk[:-1, 1:] + pk[1:, 1:]; edge = (cnt > 0) & (cnt < 4)
    for x0, x1, y0, y1 in ops: K &= ~((cx > x0 - .05) & (cx < x1 + .05) & (cy > y0 - .05) & (cy < y1 + .05))
    off = np.array([[.035 * n1(x * .55 + i * 4, y * .6, sd) + .040 + .006 * n1(x * 3, y * 3, 6) for x in xs] for y in ys]); jx = np.where(edge, np.clip(-FV * gx / gg, -g * .7, g * .7), 0); jy = np.where(edge, np.clip(-FV * gy / gg, -g * .7, g * .7), 0)
    for back in (0, 1):                                                 # on yuz ve kenar kalinligi
        P = np.stack([X + jx, Y + jy, sd * (TH[i] / 2 + off - back * .035)], -1); idx = np.arange(X.size).reshape(X.shape); q = np.stack([idx[:-1, 1:], idx[1:, 1:], idx[1:, :-1], idx[:-1, :-1]], -1)[K][:, ::sd]
        if back == 0: A = P; k0 = q; duvar.add("siva", world(wall, P.reshape(-1, 3)), q, np.c_[-X.ravel(), Y.ravel()])
        else:
            pad = np.pad(K, 1); vs, us, fs = [], [], []
            for dy, dx, e in ((0, -1, ((0, 0), (1, 0))), (0, 1, ((1, 1), (0, 1))), (1, 0, ((1, 0), (1, 1))), (-1, 0, ((0, 1), (0, 0)))):
                for r, c in zip(*np.nonzero(K & ~pad[1 + dy:pad.shape[0] - 1 + dy, 1 + dx:pad.shape[1] - 1 + dx])):
                    a, b = (r + e[0][0], c + e[0][1]), (r + e[1][0], c + e[1][1]); o = len(vs); vs += [A[a], P[a], P[b], A[b]]; us += [(-A[a][0], A[a][1]), (-A[a][0] + .03, A[a][1]), (-A[b][0] + .03, A[b][1]), (-A[b][0], A[b][1])]; fs.append([o + 3, o + 2, o + 1, o][::sd])
            if vs: duvar.add("siva", world(wall, vs), fs, us)
corner = [(-hw, -hd, 0, 0), (hw, -hd, 0, 1), (hw, hd, 2, 0), (-hw, hd, 2, 1)]
for sx, sz, wi, far in corner:                                          # kose taslari: bir uzun bir kisa, ustte seyrelir
    y, n = BASE, 0; xo, ho = H[wi]; topy = (ho[-9:] if far else ho[:9]).min() + BASE
    while y < topy - .05:
        h = min(R(.19, .33), max(.12, topy - y + .05)); lx, lz = ((.66, .5) if n % 2 else (.5, .66)); cx, cz = sx - math.copysign(lx / 2 - T2 - .022, sx), sz - math.copysign(lz / 2 - T2 - .022, sz)
        block(parca, (cx, y + h / 2, cz), (lx, h - .008, lz), ry(R(-1.2, 1.2)), True, .035); y += h; n += 1
for i, wall in enumerate(WALLS):                                        # tepede oynamis, yerinden kaymis taslar
    xo, h = H[i]
    for _ in range(int(wall[2] * (5 if i < 4 else 2))):
        x = R(.1, wall[2] - .1); y = float(np.interp(x, xo, h))
        if any(a - .1 < x < b + .1 and y < y1 + .1 for a, b, y0, y1 in wall[3]): continue
        s = (R(.16, .42), R(.05, .11), R(.14, .30) * (1 if i < 4 else .6)); p = world(wall, (x, y + s[1] * .15, R(-.09, .09) * TH[i] / THICK))[0]; block(parca, p, s, ry(-wall[1] + R(-28, 28), R(-9, 9), R(-9, 9)), False, .10, seg=(3, 2, 2))
    for a, b, y0, y1 in wall[3]:                                        # lentolar
        m = float(np.interp((a + b) / 2, xo, h)); w = b - a
        if m > y1 + .06:
            for z in ((-.13, .13) if i < 4 else (0,)): timber(parca, world(wall, (a - .28, y1 + .05, z))[0], world(wall, (b + .28, y1 + .03, z))[0], .2, .13, sag=.02)
        elif y0 < .1 and i < 4:                                                # kapinin dusen kirisi bir ucuyla duvarda asili
            q = 1 if R(0, 1) < .5 else -1; e = b if q > 0 else a; l = R(.2, .75); near = any(min(abs(e + q * .5 - c), abs(e + q * .5 - d)) < .35 for c, d, _, _ in wall[3] if (c, d) != (a, b))
            if R(0, 1) < .7 and not near: timber(parca, world(wall, (e + q * .25, min(y1, float(np.interp(e + q * .2, xo, h))) + .06, -.02))[0], world(wall, (e + q * (.3 + l), .42, -R(.55, .95)))[0], R(.13, .18), R(.13, .17), (0, .16))
        if y0 > .1: block(parca, world(wall, ((a + b) / 2, y0 - .03, -.05))[0], (w + .24, .085, .5), ry(-wall[1], R(-1, 1), R(-2, 2)), True, .03)          # denizlik tasi
        if y0 > .1 and R(0, 1) < .55: timber(parca, world(wall, (a + .05, y0, -.1))[0], world(wall, (a + .07, min(y1, m + .3), -.1))[0], .075, .085, (0, .1 if m < y1 else 0))
# Ic: cokmus cati kirisleri, kiremitler, tahta doseme
door = -hw + S["w"] * S["doorAt"]
nb = int(round((S["d"] - .9) / .185))
for i in range(nb):
    z = -hd + .45 + (i + .5) * (S["d"] - .9) / nb; x = -hw + .45
    while x < hw - .5:
        l = min(R(1.4, 2.6), hw - .45 - x)
        if l < .25: break
        if R(0, 1) > .12 * S["ruin"] * 2: timber(parca, (x + .008, -.008 + R(-.012, .004), z), (x + l - .008, -.008 + R(-.012, .006), z + R(-.008, .008)), .172, .035, (0, 0), "doseme")
        x += l
duvar.add("camur", [(-hw + .3, -.05, -hd + .3), (-hw + .3, -.05, hd - .3), (hw - .3, -.05, hd - .3), (hw - .3, -.05, -hd + .3)], [[0, 1, 2, 3]], [(0, 0), (0, S["d"]), (S["w"], S["d"]), (S["w"], 0)])
ITEMS = [(x, z, r) for x, z, r in S["items"]]; DOORS = [world(w, ((a + b) / 2, 0, 0))[0][[0, 2]] for w in WALLS for a, b, y0, y1 in w[3] if y0 < .1]
def free(x, z, r): return all(math.hypot(x - a, z - b) > r + min(q, .8) for a, b, q in ITEMS) and all(math.hypot(x - a, z - b) > r + .75 for a, b in DOORS)
def lean():
    """Bir ucu duvara dayanmis kiris: ayagi duvara yakin durur, yurume yolunu kapatmaz; pencereye ve kapiya dayanmaz."""
    for _ in range(40):
        i = int(R(0, 4)); w = WALLS[i]; x = R(.9, w[2] - .9); y = min(float(np.interp(x, *H[i])) - .12, R(1.7, 2.7)); f = x + R(-.5, .5); far = R(.35, .75)
        if any(a - .22 < x < b + .22 for a, b, _, _ in w[3]) or not .5 < f < w[2] - .5: continue
        foot = world(w, (f, .46, T2 + far))[0]
        if free(foot[0], foot[2], .2): return timber(parca, foot, world(w, (x, y, T2 + .09))[0], R(.12, .17), R(.13, .19), (0, .22))
def lying():
    """Yerde yatan kiris: iki ucu da yerde."""
    for _ in range(40):
        l = R(1.3, 2.7); q = R(0, math.pi); x, z = R(-hw + .6, hw - .6), R(-hd + .6, hd - .6); dx, dz = math.cos(q) * l / 2, math.sin(q) * l / 2
        if max(abs(x) + abs(dx) - hw, abs(z) + abs(dz) - hd) > -.4 or not all(free(x + dx * t, z + dz * t, .15) for t in (-1, -.5, 0, .5, 1)): continue
        if S["partition"] and (x - dx - WALLS[4][0][0]) * (x + dx - WALLS[4][0][0]) < .04: continue
        return timber(parca, (x - dx, .085, z - dz), (x + dx, R(.085, .12), z + dz), R(.12, .17), R(.12, .15), (.25, .2))
for i in range(int(round(3 + S["ruin"] * 6 * max(1, S["w"] / 9)))): lean() if i % 3 else lying()
if TALL >= 0:                                                           # ust kat: duvarda kalan doseme kirislerinin kirik uclari ve ahsap hatil
    for i in (0, 2):
        w = WALLS[i]; e0 = TALL == ENDS[i][0]
        if TALL not in ENDS[i]: continue
        for n in range(6):
            x = .5 + n * .62; x = x if e0 else w[2] - x
            if np.interp(x, *H[i]) < S["h"] + .75: break
            timber(parca, world(w, (x, S["h"] + .46, T2 - .1))[0], world(w, (x + R(-.03, .03), S["h"] + .46 - R(0, .12), T2 + R(.25, 1.0)))[0], .13, .16, (0, .3))
    for i in range(4):
        if TALL not in ENDS[i]: continue
        w = WALLS[i]; e0 = TALL == ENDS[i][0]; q = [x for x in np.arange(.1, w[2] - .3, .1) if np.interp(x if e0 else w[2] - x, *H[i]) < S["h"] + .62]; l = (q[0] if q else w[2] - .3) - .1
        if l > .7:
            for z in (-T2 - .012, T2 + .0): timber(parca, world(w, (.02 if e0 else w[2] - .02, S["h"] + .36, z))[0], world(w, (l if e0 else w[2] - l, S["h"] + .36, z))[0], .11, .12, (0, .2))
for i in range(int(46 * S["ruin"])): 
    a = R(-hw + .6, hw - .6); z = R(-hd + .6, hd - .6)
    if abs(a - door) < .8 and z < 0 or not free(a, z, 0): continue
    rooftile(parca, (a, R(.02, .06), z), ry(R(0, 360), R(-14, 14), R(-20, 20)), R(0, 1) < .45)
HEAP = {}
def settle(p, s):
    """Tasi yere ya da altindaki taslarin ustune oturtur."""
    r = max(1, int(max(s[0], s[2]) / 2 / .1)); a, b = int(round(p[0] / .1)), int(round(p[2] / .1)); cells = [(a + i, b + j) for i in range(-r, r + 1) for j in range(-r, r + 1) if i * i + j * j <= r * r + 1]
    base = float(np.mean([HEAP.get(c, 0) for c in cells])); p[1] = base + s[1] * .22
    for c in cells: HEAP[c] = max(HEAP.get(c, 0), base + s[1] * .62)
# Duvar dibindeki moloz: en cok, duvarin alcak kaldigi yerin altinda birikir
for i, wall in enumerate(WALLS):
    xo, h = H[i]; miss = np.clip(S["h"] + .4 - h, .05, 9) ** 1.6; miss /= miss.sum()
    for _ in range(int(wall[2] * (12 if i < 4 else 3))):
        x = float(rng.choice(xo, p=miss)) + R(-.25, .25); big = R(0, 1) < .3; s = (R(.28, .56), R(.09, .16), R(.2, .36)) if big else (R(.12, .3), R(.045, .09), R(.1, .2)); inside = R(0, 1) < (.24 if i < 4 else .5)
        r = abs(float(rng.normal(0, .2 if inside else .36))); z = (TH[i] / 2 + .10 + r) * (1 if inside else -1); p = world(wall, (x, .4, z))[0]
        if any(y0 < .1 and a - .45 < x < b + .45 for a, b, y0, y1 in wall[3]) or HEAP.get((int(round(p[0] / .1)), int(round(p[2] / .1))), 0) > (.17 if inside else .3) or (inside and not free(p[0], p[2], -.1)): continue
        settle(p, s)
        block(parca, p, s, ry(R(0, 360), R(-13, 13), R(-13, 13)), big, .12, seg=(3, 2, 2))

# ---------------------------------------------------------------- Blender nesneleri
bpy.ops.wm.read_factory_settings(use_empty=True)
FILES = dict(tas=("rustic_stone_wall_02", 2.2), yosun=("mossy_stone_wall", 2.4), siva=("damaged_plaster", 2.4), ahsap=("weathered_planks", 1.8), kiremit=("clay_roof_tiles_02", 1.9), doseme=("weathered_brown_planks", 1.7), camur=("brown_mud_rocks_01", 2.0)); made = {}
def material(n):
    if n in made: return made[n]
    m = made[n] = bpy.data.materials.new("bl_" + n); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; f, tile = FILES[n]
    uv = t.nodes.new("ShaderNodeUVMap"); mp = t.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / tile, 1 / tile, 1); t.links.new(uv.outputs[0], mp.inputs[0])
    for suf, sock in (("_BC.jpg", "Base Color"), ("_N.jpg", "Normal")):
        im = t.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(TEX + f + suf, check_existing=True); t.links.new(mp.outputs[0], im.inputs[0])
        if sock == "Normal": im.image.colorspace_settings.name = "Non-Color"; nm = t.nodes.new("ShaderNodeNormalMap"); t.links.new(im.outputs[0], nm.inputs["Color"]); t.links.new(nm.outputs[0], b.inputs["Normal"])
        else: t.links.new(im.outputs[0], b.inputs[sock])
    b.inputs["Roughness"].default_value = .9; return m
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def merge(obs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = name; return o
def shrink(o, ratio):
    bpy.context.view_layer.objects.active = o; w = o.modifiers.new("w", "WELD"); w.merge_threshold = .0008; bpy.ops.object.modifier_apply(modifier="w")
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = ratio; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="d")
def smooth(o, ang): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(ang))
def kenar_isigi(me):
    """Sivanin kirik kenari isigi duvarin yonunden alsin: yoksa golgedeki duvarda arkadan gelen ay isigiyla tek basina parlar."""
    mi = [m.name for m in me.materials].index("bl_siva") if "bl_siva" in me.materials else -1; n = len(me.polygons)
    mat, area, st, tot = (np.zeros(n, t) for t in (int, float, int, int)); nor = np.zeros(n * 3); lv = np.zeros(len(me.loops), int); cn = np.zeros(len(me.loops) * 3)
    for a, k in ((mat, "material_index"), (area, "area"), (st, "loop_start"), (tot, "loop_total"), (nor, "normal")): me.polygons.foreach_get(k, a)
    me.loops.foreach_get("vertex_index", lv); me.corner_normals.foreach_get("vector", cn); nor = nor.reshape(-1, 3); cn = cn.reshape(-1, 3); siva = np.nonzero(mat == mi)[0]
    if mi < 0 or not len(siva): return
    f = np.repeat(np.arange(n), tot); lf = np.isin(f, siva); lab = np.arange(len(me.vertices))                    # her sivanin parcasini bul
    while True:
        pm = np.full(n, len(lab)); np.minimum.at(pm, f[lf], lab[lv[lf]]); yeni = lab.copy(); np.minimum.at(yeni, lv[lf], pm[f[lf]])
        if (yeni == lab).all(): break
        lab = yeni
    ada = lab[lv[st[siva]]]; top = np.zeros((len(lab), 3)); np.add.at(top, ada, nor[siva] * area[siva, None]); yon = np.zeros_like(top); ek = np.abs(top[:, :2]).argmax(1); r = np.arange(len(top)); yon[r, ek] = np.sign(top[r, ek])
    d = np.zeros((n, 3)); d[siva] = yon[ada]; kenar = (mat == mi) & ((nor * d).sum(1) < .8); k = kenar[f]; cn[k] = d[f[k]]
    me.normals_split_custom_set(cn.tolist()); print("SIVA kenar yuzu", int(kenar.sum()), "/", len(siva), "parca", len(np.unique(ada)))
bpy.ops.object.select_all(action="DESELECT")
w = duvar.obj("d_", material); raw = sum(map(tris, w))
for o in w: 
    if "tas" in o.name: shrink(o, .13)
    elif "siva" in o.name: shrink(o, .3)
    elif "yosun" in o.name: shrink(o, .3)
def golge_govdesi():
    """Golgeyi dusuren sade govde: gorunen taslarin 5 cm icinde kalir, bu yuzden duvarin yuzune leke yapmaz."""
    k = Kit()
    for i, wall in enumerate(WALLS):
        x, h = H[i]; L, ops, t = wall[2], [(a - .04, b + .04, y0 - .04, y1 + .04) for a, b, y0, y1 in wall[3]], max(TH[i] / 2 - .05, .012); u0, u1 = -THICK / 2 + .05, L + THICK / 2 - .05
        xs = np.unique(np.round(np.r_[np.arange(u0, u1, .14), u1, [q for o in ops for q in o[:2]]], 3)); top = np.interp(xs, x, h) - .03; v, f = [], []
        for x0, x1, h0, h1 in zip(xs, xs[1:], top, top[1:]):
            o = next((o for o in ops if o[0] < (x0 + x1) / 2 < o[1]), None)
            for y0, y1, y2 in ([(0, h0, h1)] if o is None else [(0, min(h0, o[2]), min(h1, o[2])), (o[3], h0, h1)]):
                if min(y1, y2) < y0 + .04: continue
                n = len(v); v += [(x0, y0, -t), (x1, y0, -t), (x1, y2, -t), (x0, y1, -t), (x0, y0, t), (x1, y0, t), (x1, y2, t), (x0, y1, t)]
                f += [[n + q for q in r] for r in ((0, 3, 2, 1), (4, 5, 6, 7), (3, 7, 6, 2), (0, 4, 7, 3), (1, 2, 6, 5), (0, 1, 5, 4))]
        k.add("tas", world(wall, v), f, np.zeros((len(v), 2)))
    obs = k.obj("g_", material)
    for o in parca.obj("gp_", material):                                    # kiris, doseme ve moloz da golge dusurur; kiremit kirigi dusurmez
        if "kiremit" in o.name: bpy.data.objects.remove(o); continue
        shrink(o, .5 if "ahsap" in o.name else .25)
        obs.append(o)
    g = merge(obs, "Golge"); g.data.materials.clear(); g.data.materials.append(material("tas")); g.data.polygons.foreach_set("material_index", np.zeros(len(g.data.polygons), int)); return g
golge = golge_govdesi()
lod0 = merge(w + parca.obj("p_", material), NAME); smooth(lod0, 48); kenar_isigi(lod0.data)
print("UCGEN ham", raw, "son", tris(lod0), "golge", tris(golge), "malzeme", [m.name for m in lod0.data.materials])
os.makedirs(OUT, exist_ok=True); os.makedirs(HERE + "/blend", exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.wm.save_as_mainfile(filepath=HERE + "/blend/" + NAME + ".blend", relative_remap=True, copy=True)
for m in made.values(): m.node_tree.nodes.clear()                      # FBX'e yalniz malzeme adi gitsin, bilgisayardaki klasor yolu yazilmasin
bpy.ops.export_scene.fbx(filepath=OUT + NAME + ".fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", path_mode="STRIP", add_leaf_bones=False)
