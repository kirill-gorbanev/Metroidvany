"""Картинки к статье DTF: главное написано на самой картинке, без чёрных плашек (обводка и затемнённый кадр).
Запуск: python tools/marketing/make_dtf_images.py"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageEnhance, ImageFilter
from make_covers import RAW, frame, shade, CREAM, ORANGE, W, H

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "design", "marketing", "dtf_02")
IMPACT = r"C:\Windows\Fonts\impact.ttf"
ARIAL = r"C:\Windows\Fonts\arialbd.ttf"
INK = (10, 10, 14)


def dim(src, vshift, k=0.38, blur=3):
    im = frame(os.path.join(RAW, src), vshift).filter(ImageFilter.GaussianBlur(blur))
    return ImageEnhance.Brightness(im).enhance(k)


def text(d, xy, s, font, fill, stroke=6):
    d.text(xy, s, font=font, fill=fill, stroke_width=stroke, stroke_fill=INK)


def wrap(d, s, font, width):
    lines, cur = [], ""
    for w in s.split():
        t = (cur + " " + w).strip()
        if d.textlength(t, font=font) <= width:
            cur = t
        else:
            lines.append(cur)
            cur = w
    return lines + [cur]


def img1():
    im = shade(frame(os.path.join(RAW, "v7.png"), 0.55), "left")
    d = ImageDraw.Draw(im)
    text(d, (48, 36), "2 СКАЧИВАНИЯ", ImageFont.truetype(IMPACT, 118), CREAM, 7)
    text(d, (48, 176), "ЗА СУТКИ", ImageFont.truetype(IMPACT, 118), ORANGE, 7)
    text(d, (52, 330), "месяц работы, игра готова", ImageFont.truetype(ARIAL, 40), CREAM, 4)
    im.save(os.path.join(OUT, "1-dva-skachivaniya.png"))
    return im


def img2():
    im = dim("v1.png", 0.35)
    d = ImageDraw.Draw(im)
    rows = [("21 400", "раз показали ролик", CREAM), ("512", "посмотрели", CREAM),
            ("19", "открыли страницу игры", CREAM), ("2", "скачали", ORANGE)]
    num = ImageFont.truetype(IMPACT, 124)
    lab = ImageFont.truetype(ARIAL, 46)
    y = 44
    for n, l, c in rows:
        nw = d.textlength(n, font=num)
        text(d, (470 - nw, y), n, num, c, 7)
        text(d, (510, y + 52), l, lab, c, 4)
        y += 162
    im.save(os.path.join(OUT, "2-voronka.png"))
    return im


def img3():
    im = dim("v5.png", 0.70)
    d = ImageDraw.Draw(im)
    big = ImageFont.truetype(IMPACT, 96)
    f = ImageFont.truetype(ARIAL, 44)
    small = ImageFont.truetype(ARIAL, 36)
    text(d, (48, 30), "РЕШАТЬ ВАМ: первая строка страницы", ImageFont.truetype(ARIAL, 44), CREAM, 4)
    y = 120
    for letter, line, how, c in [("А", "Однорукий робот. Раненый альпинист. Гора.", "ставьте глаза", CREAM),
                                 ("Б", "У робота одна рука и нет ног. На спине у него живой человек.", "ставьте огонь", ORANGE)]:
        text(d, (48, y), letter, big, c, 7)
        yy = y + 8
        for ln in wrap(d, line, f, W - 230):
            text(d, (150, yy), ln, f, c, 4)
            yy += 58
        text(d, (150, yy + 6), how, small, (230, 230, 230), 3)
        y += 290
    im.save(os.path.join(OUT, "3-reshat-vam.png"))
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    ims = [img1(), img2(), img3()]
    sheet = Image.new("RGB", (660 * 3 + 20, 390), (24, 24, 24))
    for i, im in enumerate(ims):
        sheet.paste(im.resize((640, 360), Image.LANCZOS), (20 + 660 * i, 15))
    sheet.save(os.path.join(OUT, "check.jpg"), quality=88)
