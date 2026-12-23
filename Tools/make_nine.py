"""Nine'nin dokuları: aynı yüzün 70, 55, 35 ve 19 yaşındaki hali, yün hırkası ve basma kumaşları.

Kaynak: Microsoft Rocketbox (MIT) f007 başı ve f011 gövdesi. Kırışıklıklar bir yükseklik haritasına çizilir;
aynı harita hem rengi koyultur hem de normal haritasına oyuk olarak eklenir.
Kullanım:  python Tools/make_nine.py
"""
import os
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

CH = "Assets/Yanki/Art/Characters/"
OUT = CH + "Nine/"
os.makedirs(OUT, exist_ok=True)
W = 2048
rng = np.random.default_rng(1971)


def load(p, mode="RGB"):
    return np.asarray(Image.open(CH + p).convert(mode), dtype=np.float32) / 255.0


def save(a, name, **kw):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT + name, **kw)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def luma(c):
    return c[..., 0] * 0.3 + c[..., 1] * 0.59 + c[..., 2] * 0.11


# ---------------------------------------------------------------- kırışıklık çizimi
# Koordinatlar yüzün 1100 x 1150'lik kırpılmış görüntüsünde ölçüldü.
def tex(p):
    return 573.4 + p[0] / 1.2207, 204.8 + p[1] / 1.2207


def curve(points, n=40):
    """Noktalardan geçen yumuşak eğri (Catmull-Rom)."""
    p = [points[0]] + list(points) + [points[-1]]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = (np.array(q, float) for q in p[i - 1:i + 3])
        for t in np.linspace(0, 1, n):
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return out


def stroke(layer, points, width, depth, taper=True):
    pts = [tex(p) for p in curve(points)]
    im = Image.new("F", (W, W), 0)
    d = ImageDraw.Draw(im)
    for i in range(len(pts) - 1):
        k = np.sin(np.pi * (i + 0.5) / (len(pts) - 1)) ** 0.6 if taper else 1.0
        d.line([pts[i], pts[i + 1]], fill=float(depth * k), width=max(1, round(width)))
    x = [q[0] for q in pts]; y = [q[1] for q in pts]
    m = int(width * 4 + 8)
    x0, x1, y0, y1 = max(0, int(min(x)) - m), min(W, int(max(x)) + m), max(0, int(min(y)) - m), min(W, int(max(y)) + m)
    part = gaussian_filter(np.asarray(im)[y0:y1, x0:x1], width * 0.45)
    layer[y0:y1, x0:x1] = np.maximum(layer[y0:y1, x0:x1], part)


def both(layer, points, width, depth):
    stroke(layer, points, width, depth)
    stroke(layer, [(1100 - x, y) for x, y in points], width, depth)


def wrinkles(age):
    """0..1 arası oyuk derinliği. age 0 = genç, 1 = 70 yaş."""
    g = np.zeros((W, W), np.float32)
    if age <= 0:
        return g
    a = age
    for i, y in enumerate((165, 200, 236, 272, 306)[: 2 + round(3 * a)]):
        w = rng.uniform(-6, 6, 5)
        stroke(g, [(270 + 12 * i, y + 16 + w[0]), (400, y - 4 + w[1]), (550, y + 8 + w[2]), (700, y - 4 + w[3]), (830 - 12 * i, y + 16 + w[4])], 5, 0.75 * a)
    both(g, [(530, 325), (524, 365), (532, 400)], 5, 0.7 * a)                                      # kaş arası
    for ex, ey in ((212, 398), (196, 432), (194, 468), (204, 506), (224, 540)):                    # kaz ayakları
        both(g, [(296, 455 + (ey - 455) * 0.25), ((296 + ex) / 2, (455 + ey) / 2 + 4), (ex, ey)], 4, 0.8 * a)
    both(g, [(448, 478), (420, 520), (370, 532), (312, 508)], 7, 0.95 * a)                         # göz altı torbası
    both(g, [(452, 500), (420, 556), (360, 572), (288, 536)], 6, 0.65 * a)
    both(g, [(446, 432), (380, 396), (300, 424), (262, 462)], 6, 0.6 * a)                          # düşen göz kapağı
    both(g, [(466, 612), (432, 654), (398, 716), (384, 776)], 12, 0.85 * min(1, a + 0.15))          # burun kenarından ağza
    both(g, [(426, 776), (408, 812), (402, 862)], 9, 0.62 * a)                                      # ağız köşesi
    both(g, [(352, 690), (318, 760), (322, 830)], 9, 0.28 * a)
    if a > 0.5:
        for x in range(462, 650, 17):                                                             # dudak üstü ince çizgiler
            stroke(g, [(x, 688 + abs(x - 550) * 0.18), (x + (x - 550) * 0.03, 726 + abs(x - 550) * 0.2)], 3, 0.55 * a)
        for x in range(480, 640, 22):
            stroke(g, [(x, 822), (x + (x - 550) * 0.05, 850)], 3, 0.4 * a)
        stroke(g, [(480, 880), (550, 866), (620, 880)], 6, 0.6 * a)
    for y in (1000, 1062, 1128):                                                                  # boyun
        stroke(g, [(180, y - 40), (380, y), (550, y + 12), (720, y), (920, y - 40)], 9, 0.6 * a)
    # Tenin ince kuru dokusu: yatay ve çapraz iki gürültünün sırtları
    n = gaussian_filter(rng.normal(size=(W, W)), (2.2, 9)); m = gaussian_filter(rng.normal(size=(W, W)), (8, 2.4))
    fine = np.maximum(smooth(1.0, 2.4, n / n.std()), 0.7 * smooth(1.2, 2.6, m / m.std()))
    return np.maximum(g, (0.15 * a * gaussian_filter(fine, 0.8)).astype(np.float32))


# ---------------------------------------------------------------- baş
yy, xx = np.mgrid[0:W, 0:W].astype(np.float32)
cx, cy = (xx - 573.4) * 1.2207, (yy - 204.8) * 1.2207          # kırpılmış yüz koordinatları
head, head_n = load("Female_Adult_07/f007_head_color.jpg"), load("Female_Adult_07/f007_head_normal.jpg")
L = luma(head)
inner = 1 - smooth(0.92, 1.04, np.sqrt(((cx - 550) / 440) ** 2 + ((cy - 560) / 490) ** 2))
island = ((xx < 0.36 * W) & (yy > 0.585 * W))                   # ağız içi ve göz küresi
ear = np.exp(-(((np.abs(xx - W / 2) - 512) / 105) ** 2 + ((yy - 715) / 165) ** 2) ** 3)
hair = smooth(0.46, 0.30, L) * (1 - inner) * ~island * (L > 0.012) * (1 - ear)
brow = smooth(0.50, 0.34, L) * inner * (np.abs(cy - 376) < 34) * ((cx > 235) & (cx < 865))
lips = np.exp(-(((cx - 550) / 135) ** 2 + ((cy - 772) / 60) ** 2) ** 2)
eyes = np.exp(-(((np.abs(cx - 550) - 174) / 84) ** 2 + ((cy - 462) / 34) ** 2) ** 2) * (cy < 600)
skin = np.clip(1 - hair - 0.8 * eyes, 0, 1) * ~island


def aged_head(age, grey, tag):
    g = wrinkles(age)
    c = head.copy()
    # ten: solar, sararır, lekelenir
    pale = c * 0.86 + np.array([0.11, 0.09, 0.075]) * luma(c)[..., None]
    blur = gaussian_filter(rng.normal(size=(W, W)), 7); spots = smooth(2.1, 3.0, blur / blur.std()) * 0.5 + smooth(1.6, 3, (b2 := gaussian_filter(rng.normal(size=(W, W)), 26)) / b2.std()) * 0.25
    pale = pale * (1 - (spots * inner)[..., None] * np.array([0.26, 0.40, 0.52]) * age)
    k = (skin * age)[..., None]
    c = c * (1 - k) + pale * k
    red = (lips * age * 0.75)[..., None]
    c = c * (1 - red) + (luma(c)[..., None] * np.array([1.22, 0.95, 0.86])) * red
    gk = (g * skin)[..., None]
    c *= 1 - gk * np.array([0.34, 0.46, 0.50])
    ridge = np.clip(gaussian_filter(g, 7) - g, 0, 1) * skin
    c *= 1 + 0.22 * ridge[..., None]
    # saç ve kaş: ağarma tel tel başlar
    strand = gaussian_filter(rng.normal(size=(W, W)), (0.7, 22)); strand = strand / strand.std()
    amount = np.clip(0.55 * grey + 0.6 * smooth(1.8 - 2.6 * grey, 3.2 - 2.6 * grey, strand), 0, 1) if 0 < grey < 0.95 else np.full((W, W), float(grey > 0))
    silver = np.clip(luma(head)[..., None] * 1.9 + 0.17, 0, 0.86) * np.array([1.0, 0.985, 0.96])
    h = ((hair + brow * 0.75) * amount)[..., None]
    c = c * (1 - h) + silver * h
    save(c, f"{tag}_head_color.jpg", quality=93)
    gy, gx = np.gradient(gaussian_filter(-g, 0.8))
    n = head_n * 2 - 1
    s = 5.5 * skin
    n = np.dstack([n[..., 0] - gx * s, n[..., 1] + gy * s, n[..., 2]])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(n * 0.5 + 0.5, f"{tag}_head_normal.jpg", quality=93)


def strands(grey, tag, covered):
    """Saç telleri. Başörtülü yaşlarda yalnız kirpikler kalır."""
    o = load("Female_Adult_07/f007_opacity_color.png", "RGBA")
    lash = (xx > 0.765 * W) & (yy > 0.67 * W) & (yy < 0.80 * W)
    lu = luma(o)[..., None]
    silver = np.clip(lu * 1.9 + 0.17, 0, 0.86) * np.array([1.0, 0.985, 0.96])
    k = grey * (~lash)[..., None]
    o[..., :3] = o[..., :3] * (1 - k) + silver * k
    if covered:
        o[..., 3] *= lash
    save(o, f"{tag}_opacity_color.png")


# ---------------------------------------------------------------- hırka
body = load("Female_Adult_11/f011_body_color.jpg")
bl = luma(body)
warm = body[..., 0] - body[..., 2]
flesh = gaussian_filter((smooth(0.36, 0.46, bl) * smooth(0.10, 0.18, warm)).astype(np.float32), 1.5)


def cardigan(color, age, tag):
    detail = np.clip(bl / 0.165, 0, 2.6)[..., None] ** 0.85
    wool = np.clip(np.array(color)[None, None] * detail, 0, 1)
    f = flesh[..., None]
    hand = body * (1 - 0.10 * age) * (1 - age * 0.35 * smooth(2, 3, (q := gaussian_filter(rng.normal(size=(W, W)), 6)) / q.std())[..., None] * np.array([0.5, 0.8, 1.0]))
    out = wool * (1 - f) + hand * f
    save(np.asarray(Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS), dtype=np.float32) / 255, f"{tag}_body_color.jpg", quality=92)


# ---------------------------------------------------------------- basma kumaş (döşenebilir)
def fabric(tag, base, petals, heart, leaf, count, size, seed, S=512):
    r = np.random.default_rng(seed)
    im = Image.new("RGB", (S * 3, S * 3), tuple(int(v) for v in base))
    d = ImageDraw.Draw(im)
    n = count
    spots = [((i + 0.5 + 0.5 * (j % 2) + r.uniform(-.14, .14)) * S / n, (j + 0.5 + r.uniform(-.14, .14)) * S / n, r.uniform(0, 6.28), r.uniform(0.8, 1.2) * size, petals[r.integers(len(petals))]) for i in range(n) for j in range(n)]
    for ox in range(3):
        for oy in range(3):
            for x, y, a, s, col in spots:
                X, Y = x + ox * S, y + oy * S
                for k in (0.6, 3.7):                                                               # iki yaprak
                    lx, ly = X + np.cos(a + k) * s * 1.7, Y + np.sin(a + k) * s * 1.7
                    d.line([X, Y, lx, ly], fill=tuple(leaf), width=max(1, int(s * 0.28)))
                    d.ellipse([lx - s * .42, ly - s * .3, lx + s * .42, ly + s * .3], fill=tuple(leaf))
                for p in range(5):
                    px, py = X + np.cos(a + p * 1.2566) * s * 0.62, Y + np.sin(a + p * 1.2566) * s * 0.62
                    d.ellipse([px - s * .5, py - s * .5, px + s * .5, py + s * .5], fill=tuple(col))
                d.ellipse([X - s * .34, Y - s * .34, X + s * .34, Y + s * .34], fill=tuple(heart))
    t = np.asarray(im.crop((S, S, 2 * S, 2 * S)), dtype=np.float32) / 255
    y, x = np.mgrid[0:S, 0:S]
    weave = 1 + 0.045 * np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2) + 0.05 * np.roll(r.normal(size=(S, S)), 1, 0) * 0.5
    fade = r.normal(size=(S, S)); fade = gaussian_filter(fade, 40, mode="wrap"); fade = 1 + 0.10 * fade / fade.std() * 0.5
    save(t * (weave * fade)[..., None], f"{tag}_BC.jpg", quality=92)


AGES = {"n70": (1.0, 1.0, True, (0.235, 0.165, 0.19)), "n55": (0.62, 0.55, True, (0.17, 0.235, 0.175)),
        "n35": (0.22, 0.08, True, (0.36, 0.115, 0.12)), "n19": (0.0, 0.0, False, (0.62, 0.555, 0.45))}
CLOTH = [("etek_n70", (28, 30, 46), [(214, 210, 200), (170, 176, 205)], (190, 150, 70), (70, 84, 92), 8, 9, 1),
         ("etek_n55", (74, 46, 32), [(212, 160, 74), (190, 98, 52)], (96, 40, 24), (96, 104, 60), 7, 11, 2),
         ("etek_n35", (30, 24, 28), [(190, 44, 46), (214, 90, 84)], (232, 190, 96), (62, 96, 62), 6, 14, 3),
         ("etek_n19", (72, 112, 158), [(240, 238, 226), (246, 214, 120)], (226, 160, 50), (84, 128, 92), 7, 12, 4),
         ("orti_n70", (226, 220, 208), [(126, 140, 178), (170, 120, 140)], (214, 176, 90), (134, 152, 126), 9, 7, 5),
         ("orti_n55", (196, 178, 146), [(150, 74, 48), (96, 110, 70)], (222, 190, 110), (110, 116, 76), 8, 8, 6),
         ("orti_n35", (168, 34, 40), [(244, 232, 214), (240, 190, 90)], (60, 24, 30), (60, 96, 70), 7, 10, 7)]


def one_age(tag):
    global rng
    rng = np.random.default_rng(1971)
    age, grey, covered, wool = AGES[tag]
    aged_head(age, grey, tag); strands(grey, tag, covered); cardigan(wool, age, tag)
    return tag


if __name__ == "__main__":
    for c in CLOTH:
        fabric(*c)
    with ProcessPoolExecutor(4) as pool:                    # dört yaş birbirinden bağımsız
        print(*pool.map(one_age, AGES))
