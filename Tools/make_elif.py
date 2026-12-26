"""Elif'in dokuları: 1971'in ilkokul çocuğu. Saç kumral, kurdele beyaz, siyah önlük, beyaz yaka, lastik ayakkabı.

Kaynak: Microsoft Rocketbox (MIT) Female_Child_01. Oradaki eşofman üstü, kot ve spor ayakkabının kıvrımları
(açıklık-koyuluk) korunur, yalnız renkleri ve yakası yeniden boyanır. Önlüğün eteğini NineGen.cs diker.
Kullanım:  python Tools/make_elif.py <Female_Child_01 klasörü: fbx + tga dokular>
"""
import os
import shutil
import sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, median_filter

SRC = sys.argv[1]
OUT = "Assets/Yanki/Art/Characters/Female_Child_01/"
W = 2048
K = W / 1400                                   # aşağıdaki ölçüler 1400 noktalık önizlemede alındı
Y, X = (np.mgrid[0:W, 0:W] + 0.5) / K
rng = np.random.default_rng(1971)


def load(name): return np.asarray(Image.open(f"{SRC}/{name}.tga").convert("RGB"), dtype=np.float32) / 255
def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT + name, quality=93)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def luma(c): return c @ np.array([0.3, 0.59, 0.11], np.float32)
def box(x0, y0, x1, y1): return ((X > x0) & (X < x1) & (Y > y0) & (Y < y1)).astype(np.float32)
def mix(a, b, k): return a * (1 - k[..., None]) + b * k[..., None]


def poly(points, blur):
    im = Image.new("L", (W, W), 0); ImageDraw.Draw(im).polygon([(x * K, y * K) for x, y in points], fill=255)
    return gaussian_filter(np.asarray(im, np.float32) / 255, blur)


def head():
    c = load("cf001_head_color")
    scalp = poly([(0, 595), (90, 562), (170, 545), (215, 490), (285, 442), (330, 426), (378, 438), (420, 400), (470, 350), (520, 292), (590, 250), (650, 212), (700, 187), (760, 182),
                  (800, 215), (850, 260), (900, 310), (950, 370), (1000, 432), (1025, 443), (1060, 426), (1112, 442), (1150, 475), (1190, 520), (1230, 570), (1290, 600), (1400, 595), (1400, 0), (0, 0)], 13)
    tail = box(770, 868, 1400, 1400) * (1 - poly([(560, 868), (1400, 868), (1400, 872), (1200, 905), (1010, 940), (850, 1085), (770, 1090)], 2))
    hair = np.clip(scalp + tail, 0, 1)
    tie = np.clip(poly([(735, 1290), (800, 1284), (905, 1296), (985, 1284), (1030, 1315), (1030, 1400), (735, 1400)], 2)                       # pembe toka
                  + poly([(1128, 1160), (1152, 1200), (1172, 1255), (1205, 1312), (1245, 1345), (1220, 1400), (1085, 1400), (1015, 1228)], 2)
                  + poly([(0, 232), (62, 236), (76, 270), (86, 300), (78, 348), (0, 350)], 3) + poly([(1400, 232), (1332, 236), (1326, 270), (1314, 300), (1322, 346), (1400, 348)], 3), 0, 1)
    brown = c ** 1.08 * np.array([0.74, 0.61, 0.50], np.float32)
    c = mix(c, brown, hair * (1 - tie))
    white = np.clip(0.42 + 0.62 * luma(c), 0, 0.93)[..., None] * np.array([1, 0.985, 0.95], np.float32)
    c = mix(c, white, tie)
    brow = gaussian_filter(box(545, 334, 665, 366) + box(742, 334, 852, 366), 6); l = luma(c)
    c = mix(c, c * np.array([0.66, 0.58, 0.52], np.float32), brow * step(0.01, 0.07, gaussian_filter(l, 26) - l))
    save(c, "cf001_head_color.jpg")


def body(front):
    c = load("cf001_body_color"); l = luma(c)
    weave = 1 + 0.05 * gaussian_filter(rng.normal(size=(W, W)), 0.8)
    # Kumaşın kıvrımı: açıklığın çevresine oranı. Beyaz şeritler ve alttaki yazı düz kumaş sayılır.
    top, sleeve = box(462, 28, 938, 1222), box(0, 360, 462, 726) + box(938, 360, 1400, 726)
    fold = np.where(top > 0, l / np.median(l[(X > 520) & (X < 880) & (Y > 650) & (Y < 980)]), l / np.median(l[(X > 100) & (X < 400) & (Y > 450) & (Y < 650)]))
    plain = box(462, 60, 938, 93) + box(462, 1034, 938, 1100) + box(430, 360, 466, 726) + box(934, 360, 970, 726) + box(796, 990, 852, 1034)
    fold = np.where(gaussian_filter(plain, 2) > 0.02, 1.0, fold)
    fold = np.clip(fold, 0.35, 1.5) ** 1.5
    cloth = (0.135 * fold * weave)[..., None] * np.array([0.97, 0.98, 1.08], np.float32)
    dress = np.clip(top + sleeve, 0, 1) * (l > 0.004)

    # Beyaz bebe yaka: boyun deliğinin çevresinde, önde iki yuvarlak uç
    dx, dy = (X - 699) / 50, (Y - 580) / 42 * front
    r, a = np.hypot(dx, dy), np.degrees(np.abs(np.arctan2(dx, dy)))
    reach = 1 + 1.22 * np.sqrt(np.clip((a - 4) / 24, 0, 1)) * (1 - 0.18 * step(60, 150, a))
    edge = (reach - r) * 46                                                                            # noktaya yakın uzaklık
    collar = step(-0.8, 0.8, edge)
    cloth *= (1 - 0.55 * step(-9, 0, edge) * (1 - collar))[..., None]                                  # yakanın gölgesi
    linen = (0.86 * np.clip(fold, 0.5, 1.1) ** 0.4 * weave * (1 - 0.13 * np.exp(-((edge - 7) / 1.1) ** 2)))[..., None] * np.array([1, 0.985, 0.94], np.float32)
    cloth = mix(cloth, linen, collar * top)
    for k in range(5):                                                                                 # önde küçük siyah düğmeler
        by = 580 + front * (150 + 62 * k); d = np.hypot(X - 699, Y - by)
        cloth *= (1 - 0.5 * step(8.5, 6.5, d) + 1.5 * np.exp(-((d - 4.5) / 1.2) ** 2) * (Y < by))[..., None]

    legs = box(0, 752, 466, 1400) + box(934, 752, 1400, 1400)
    wool = (np.clip(l, 0.12, 0.85) * 0.36 * weave)[..., None] * np.array([1.0, 0.90, 0.82], np.float32)
    s = np.stack([gaussian_filter(median_filter(c[::2, ::2, i], 5).repeat(2, 0).repeat(2, 1), 2) for i in range(3)], -1)
    skin = step(0.03, 0.08, (s[..., 1] - s[..., 2]) / (s[..., 0] + 0.02))
    feet = (box(160, 0, 470, 402) + box(930, 0, 1240, 402)) * (1 - skin) * (l > 0.004)
    rubber = (0.055 + 0.085 * l ** 1.5)[..., None] * np.array([1, 0.98, 0.96], np.float32)

    c = mix(c, wool, legs); c = mix(c, rubber, feet); c = mix(c, cloth, dress * (1 - feet * (Y < 372)))
    save(c, "cf001_body_color.jpg")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    head(); body(1)
    y, x = np.mgrid[0:512, 0:512]                       # önlüğün etek kumaşı: gövdeyle aynı siyah, ince dokuma
    twill = 0.118 * (1 + 0.05 * np.sin((x + y) * np.pi / 4) + 0.04 * rng.normal(size=(512, 512)))
    save(twill[..., None] * np.array([0.97, 0.98, 1.08]), "onluk_BC.jpg")
    for n in ("head", "body"): save(load(f"cf001_{n}_normal"), f"cf001_{n}_normal.jpg")
    if not os.path.exists(OUT + "Female_Child_01.fbx"): shutil.copy(f"{SRC}/Female_Child_01.fbx", OUT)
