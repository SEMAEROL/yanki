"""Tabelalar ve hedef oku: köyün eski tahta yön tabelası ile bekçilerin yeni uyarı levhası.
Kullanım:  python Tools/make_signs.py"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

UI = "Assets/Yanki/Art/Ui/"
OLD = "Assets/Yanki/Art/Fonts/alegreya_Alegreya.ttf"
NEW = "Assets/Yanki/Art/Fonts/barlowcondensed_BarlowCondensed-Medium.ttf"
rng = np.random.default_rng(3)


def noise(w, h, sx, sy):
    n = Image.fromarray((rng.random((max(2, h // sy), max(2, w // sx))) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(n, dtype=np.float32) / 255


def worn(im, amount):
    """Boyayı yer yer döker."""
    a = np.asarray(im, dtype=np.float32) / 255
    w, h = im.size
    n = 0.5 * noise(w, h, 5, 5) + 0.3 * noise(w, h, 18, 14) + 0.2 * noise(w, h, 60, 40)
    a[..., 3] *= np.clip((n - amount) / 0.08, 0, 1)
    return Image.fromarray((a * 255).astype(np.uint8), "RGBA")


def wood_sign(name, text, left):
    """Ok biçimli tahta: yazı krem boya."""
    W, H = 768, 160
    grain = 0.62 + 0.3 * noise(W, H, 160, 3) + 0.14 * noise(W, H, 40, 2)
    base = np.dstack([grain * 0.36, grain * 0.27, grain * 0.19])
    im = Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    ink = Image.new("RGBA", (W, H), (236, 224, 196, 0)); d = ImageDraw.Draw(ink); f = ImageFont.truetype(OLD, 92 if len(text) < 12 else 74)
    box = d.textbbox((0, 0), text, font=f); x = (W - (box[2] - box[0])) / 2 + (28 if left else -28)
    d.text((x, (H - (box[3] - box[1])) / 2 - box[1]), text, font=f, fill=(236, 224, 196, 255), stroke_width=2, stroke_fill=(236, 224, 196, 255))
    im.alpha_composite(worn(ink, 0.24))
    mask = Image.new("L", (W * 2, H * 2), 0); tip = 120
    pts = [(0, 0), (W * 2 - tip, 0), (W * 2, H), (W * 2 - tip, H * 2), (0, H * 2)]
    ImageDraw.Draw(mask).polygon([(W * 2 - x, y) for x, y in pts] if left else pts, fill=255)
    im.putalpha(mask.resize((W, H), Image.LANCZOS)); im.save(f"{UI}sign_{name}.png")


def warning():
    W, H = 640, 448
    im = Image.new("RGBA", (W, H), (232, 186, 30, 255)); d = ImageDraw.Draw(im)
    d.rectangle([10, 10, W - 11, H - 11], outline=(24, 22, 18, 255), width=9)
    d.polygon([(118, 58), (212, 226), (24 + 0, 226)], fill=(24, 22, 18, 255)); d.polygon([(118, 86), (190, 214), (46, 214)], fill=(232, 186, 30, 255))
    d.polygon([(126, 110), (94, 166), (116, 166), (106, 204), (144, 146), (121, 146), (136, 110)], fill=(24, 22, 18, 255))
    big, small = ImageFont.truetype(NEW, 82), ImageFont.truetype(NEW, 50)
    d.text((232, 48), "ELEKTRİKLİ", font=big, fill=(24, 22, 18, 255)); d.text((232, 132), "KAPI", font=big, fill=(24, 22, 18, 255))
    d.text((36, 258), "Enerji: BEKÇİ KAMPI jeneratörü", font=small, fill=(24, 22, 18, 255))
    d.text((36, 326), "Kablo boyunca  240 V", font=small, fill=(24, 22, 18, 255))
    d.polygon([(548, 340), (604, 364), (548, 388)], fill=(24, 22, 18, 255)); d.rectangle([470, 357, 550, 371], fill=(24, 22, 18, 255))
    a = np.asarray(im, dtype=np.float32); rust = np.clip((0.6 * noise(W, H, 26, 26) + 0.4 * noise(W, H, 7, 7) - 0.745) / 0.06, 0, 1)[..., None]
    a[..., :3] = a[..., :3] * (0.86 + 0.14 * noise(W, H, 90, 60)[..., None]) * (1 - rust) + np.array([88, 46, 24]) * rust
    Image.fromarray(a.astype(np.uint8), "RGBA").save(f"{UI}sign_warning.png")


def arrow():
    S = 256; im = Image.new("L", (S * 4, S * 4), 0); d = ImageDraw.Draw(im); k = S * 4 / 100
    d.polygon([(36 * k, 18 * k), (78 * k, 50 * k), (36 * k, 82 * k), (48 * k, 50 * k)], fill=255)
    m = im.resize((S, S), Image.LANCZOS); o = Image.new("RGBA", (S, S), (255, 255, 255, 0)); o.putalpha(m); o.save(f"{UI}ic_arrow.png")


wood_sign("okul", "OKUL", True); wood_sign("yukari", "YUKARI MAHALLE", False); wood_sign("iskele", "İSKELE", False); wood_sign("kamp", "BEKÇİ KAMPI", False)
warning(); arrow()
