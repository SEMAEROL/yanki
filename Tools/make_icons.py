"""Arayüz ikonlarını ve parçacık dokularını çizer (hazır görsel kullanılmaz)."""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Yanki', 'Art', 'Ui')
S = 512
def new(): im = Image.new('L', (S, S), 0); return im, ImageDraw.Draw(im)
def save(im, name, size=128, blur=0):
    if blur: im = im.filter(ImageFilter.GaussianBlur(blur))
    im = im.resize((size, size), Image.LANCZOS); out = Image.new('RGBA', (size, size), (255, 255, 255, 0)); out.putalpha(im); out.save(os.path.join(OUT, name + '.png'))
def flame(cx, cy, w, h, n=60):
    t = np.linspace(0, 1, n); r = np.sin(np.pi * t ** 0.62) * w / 2 * (1 - 0.25 * t); sway = np.sin(t * 3.4) * w * 0.10
    return [(cx + sway[i] + r[i], cy - h * t[i]) for i in range(n)] + [(cx + sway[i] - r[i], cy - h * t[i]) for i in reversed(range(n))]
im, d = new(); d.polygon(flame(256, 470, 270, 430), fill=255); d.polygon(flame(256, 455, 120, 200), fill=70); save(im, 'ic_flame')
im, d = new(); d.ellipse((24, 24, 488, 488), outline=255, width=34); save(im, 'ic_ring')
im, d = new(); d.ellipse((8, 8, 504, 504), fill=255); save(im, 'ic_disc')
im, d = new(); d.polygon([(256, 40)] + [(256 + 165 * np.sin(a), 330 - 165 * np.cos(a)) for a in np.linspace(-1.05 + 2 * np.pi, 1.05, 60)], fill=255); save(im, 'ic_drop')
im, d = new(); d.polygon([(70, 330), (120, 190), (230, 120), (360, 140), (445, 250), (430, 370), (300, 420), (140, 410)], fill=255); d.line([(230, 120), (250, 250), (445, 250)], fill=120, width=14); d.line([(250, 250), (140, 410)], fill=120, width=14); save(im, 'ic_stone')
im, d = new()
for i, r in enumerate((90, 160, 230)): d.arc((150 - r, 256 - r, 150 + r, 256 + r), -48, 48, fill=255 - i * 45, width=34)
d.ellipse((110, 216, 190, 296), fill=255); save(im, 'ic_echo')
im, d = new(); d.polygon([(256 + 230 * np.cos(a), 256 + (120 if np.sin(a) > 0 else 120) * np.sin(a) * abs(np.sin(a)) ** 0.2) for a in np.linspace(0, 2 * np.pi, 120)], fill=255); d.ellipse((180, 180, 332, 332), fill=0); d.ellipse((214, 214, 298, 298), fill=255); save(im, 'ic_eye')
im, d = new(); d.rounded_rectangle((8, 8, 504, 504), 80, fill=255); save(im, 'ui_round')
g = np.linspace(0, 1, 256); Image.fromarray((np.dstack([np.full((8, 256), 255)] * 3 + [np.tile((1 - g) ** 1.6 * 255, (8, 1))])).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'ui_fade.png'))
y, x = np.mgrid[-1:1:128j, -1:1:128j]; r = np.sqrt(x * x + y * y); a = np.clip(1 - r, 0, 1) ** 2
def rgba(al, name): o = np.full((128, 128, 4), 255, np.uint8); o[..., 3] = np.clip(al * 255, 0, 255); Image.fromarray(o, 'RGBA').save(os.path.join(OUT, name + '.png'))
rgba(a, 'fx_soft'); rng = np.random.default_rng(2); n = np.zeros((128, 128))
for f in (4, 8, 16, 32): n += np.asarray(Image.fromarray(rng.random((f, f)).astype(np.float32)).resize((128, 128), Image.BICUBIC)) / (f ** 0.6)
n = (n - n.min()) / (n.max() - n.min()); rgba(a ** 0.7 * n ** 1.3 * 1.3, 'fx_smoke')
p = np.random.default_rng(5); H, W = 1024, 760; base = np.zeros((H, W, 3)); fib = np.asarray(Image.fromarray(p.random((H // 2, W // 2)).astype(np.float32)).resize((W, H), Image.BICUBIC)); st = sum(np.asarray(Image.fromarray(p.random((f, f)).astype(np.float32)).resize((W, H), Image.BICUBIC)) / (i + 1) for i, f in enumerate((3, 6, 13, 27)))
st = (st - st.min()) / (st.max() - st.min()); yy, xx = np.mgrid[0:H, 0:W]; edge = np.minimum(np.minimum(xx, W - xx), np.minimum(yy, H - yy)) / 90.; shade = np.clip(0.72 + 0.28 * np.clip(edge, 0, 1), 0, 1) * (0.86 + 0.16 * st) + (fib - 0.5) * 0.05
base = np.dstack([shade * 226, shade * 205, shade * 165]); al = np.clip((edge * 90 - 6 - 9 * st) / 3, 0, 1) * 255; Image.fromarray(np.dstack([np.clip(base, 0, 255), al]).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'ui_paper.png'))
print(sorted(os.listdir(OUT)))
