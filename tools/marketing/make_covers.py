"""Обложки 1280x720 из игровых кадров: кадр + 2 строки текста.
Запуск:  python tools/marketing/make_covers.py
Варианты описаны в VARIANTS; каждый проверяет один крючок.
Вместе с обложками пишется check.png: все варианты в размере ленты (320 и 168 px) — по нему видно, читается ли текст."""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW = os.path.join(ROOT, "MetroidvanyGame", "Screenshots", "itch", "raw")
OUT = os.path.join(ROOT, "design", "marketing", "attempt_05")
FONT = r"C:\Windows\Fonts\impact.ttf"
CREAM, ORANGE = (255, 240, 205), (255, 160, 40)
W, H = 1280, 720

# name, кадр, (сдвиг кадра по вертикали 0..1), строки [(текст, цвет)], сторона текста, тёмная подложка
VARIANTS = [
    ("A_price", "v7.png", 0.55, [("ПЛАТЯТ ТОЛЬКО", CREAM), ("ЗА ЖИВОГО", ORANGE)], "left"),
    ("B_limit", "v5.png", 0.70, [("ОДНА РУКА.", CREAM), ("НОГ НЕТ.", ORANGE)], "left"),
    ("C_dare", "v1.png", 0.35, [("НЕ УРОНИ", CREAM), ("ЕГО", ORANGE)], "right"),
]


def frame(path, vshift):
    im = Image.open(path).convert("RGB")
    w, h = im.size
    ch = round(w * H / W)
    top = round((h - ch) * vshift)
    return im.crop((0, top, w, top + ch)).resize((W, H), Image.LANCZOS)


def shade(im, side):
    """Затемнение под текстом: градиент от края к центру, сверху сильнее."""
    px = Image.new("L", (W, H), 0)
    d = px.load()
    for x in range(W):
        fx = x / W if side == "left" else 1 - x / W
        kx = max(0.0, 1 - fx / 0.62)
        for y in range(H):
            ky = max(0.0, 1 - (y / H) / 0.75)
            d[x, y] = int(170 * kx * ky)
    return Image.composite(Image.new("RGB", (W, H), (8, 12, 24)), im, px)


def fit(draw, text, max_w, size):
    while size > 40:
        f = ImageFont.truetype(FONT, size)
        if draw.textlength(text, font=f) <= max_w:
            return f
        size -= 4
    return f


def make(name, src, vshift, lines, side):
    im = shade(frame(os.path.join(RAW, src), vshift), side)
    d = ImageDraw.Draw(im)
    max_w = int(W * 0.50)
    y = 40
    for text, color in lines:
        f = fit(d, text, max_w, 150)
        tw = d.textlength(text, font=f)
        x = 48 if side == "left" else W - 48 - tw
        d.text((x, y), text, font=f, fill=color, stroke_width=7, stroke_fill=(10, 10, 14))
        y += f.size + 12
    p = os.path.join(OUT, name + ".png")
    im.save(p)
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    ims = [make(*v) for v in VARIANTS]
    # проверка в размере ленты: 320 px (главная) и 168 px (боковая колонка), цвет и ч/б
    sheet = Image.new("RGB", (340 * len(ims), 200 + 115 + 115), (24, 24, 24))
    for i, im in enumerate(ims):
        sheet.paste(im.resize((320, 180), Image.LANCZOS), (10 + 340 * i, 10))
        small = im.resize((168, 94), Image.LANCZOS)
        sheet.paste(small, (10 + 340 * i, 205))
        sheet.paste(small.convert("L").convert("RGB"), (10 + 340 * i, 315))
    sheet.save(os.path.join(OUT, "check.png"))


if __name__ == "__main__":
    main()
