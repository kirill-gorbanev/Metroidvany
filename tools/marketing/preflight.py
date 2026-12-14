"""Проверка перед выпуском. Ничего не меняет, только читает.

  python tools/marketing/preflight.py                      общая проверка
  python tools/marketing/preflight.py --episode <папка>    и что лежит в папке ролика
  python tools/marketing/preflight.py --text a.txt b.md    знаки, которые выдают ИИ, в публичных текстах

Код возврата 1, если есть строка [!!]."""
import argparse
import datetime
import os
import shutil
import subprocess
import sys
import urllib.request

BS = chr(92)
LONG = "D:" + BS + "obs_vv" + BS + "long"
PATHS = [
    ("правила монтажа", LONG + BS + "ПРАВИЛА-МОНТАЖА.md"),
    ("сборщик ролика (эп. 8)", LONG + BS + "2026-11-29_ep08" + BS + "build" + BS + "build.py"),
    ("сборщик значков", LONG + BS + "2026-12-02_ep09" + BS + "thumbs" + BS + "thumb.py"),
    ("сборщик статьи DTF", LONG + BS + "dtf_build.py"),
    ("сборщик коротких роликов", "D:" + BS + "obs_vv" + BS + "shorts" + BS + "2026-11-14_17-42-54" + BS + "build" + BS + "vshort.cjs"),
    ("ffmpeg проекта монтажа", "D:/NJS/OpenChatCut/node_modules/ffmpeg-static/ffmpeg.exe"),
]
# знаки, которые автор запретил в публичных текстах
BAD = {"\u2014": "длинное тире", "\u2013": "среднее тире", "\u2192": "стрелка", "\u2190": "стрелка",
       "\u00ab": "ёлочка", "\u00bb": "ёлочка", "\u2026": "знак многоточия", "\u201c": "кавычка-лапка",
       "\u201d": "кавычка-лапка", "\u201e": "кавычка-лапка", "\u00a0": "неразрывный пробел"}
fails = 0


def say(ok, text):
    global fails
    if ok is False:
        fails += 1
    print({True: "[ok]", False: "[!!]", None: "[ ?]"}[ok], text)


def run(cmd):
    try:
        return subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=60).stdout
    except Exception as e:  # noqa: BLE001
        return ""


def general():
    for name in ("ffmpeg", "ffprobe"):
        say(shutil.which(name) is not None, name + " в PATH")
    enc = run(["ffmpeg", "-hide_banner", "-encoders"])
    say("h264_nvenc" in enc, "кодировщик h264_nvenc (после фильтра subtitles добавлять -pix_fmt yuv420p)")
    for name, p in PATHS:
        say(os.path.exists(p), name + ": " + p)
    free = shutil.disk_usage("D:/").free / 2 ** 30
    say(free > 20, "свободно на D: %.0f ГБ (нужно больше 20)" % free)
    try:
        urllib.request.urlopen("http://localhost:5199/", timeout=3)
        say(True, "OpenChatCut отвечает на localhost:5199")
    except Exception:  # noqa: BLE001
        say(None, "OpenChatCut не запущен (нужен только для монтажа через редактор; сборщики на ffmpeg работают без него)")
    try:
        from PIL import Image  # noqa: F401
        say(True, "Pillow установлен (make_covers.py)")
    except ImportError:
        say(None, "Pillow не установлен: make_covers.py не запустится, thumb.py работает без него")
    rec = "D:/obs_vv"
    files = sorted((f for f in os.listdir(rec) if f.lower().endswith(".mkv")), reverse=True)[:5]
    print("     последние записи OBS:")
    for f in files:
        streams = run(["ffprobe", "-v", "error", "-select_streams", "a", "-show_entries", "stream=index", "-of", "csv=p=0", os.path.join(rec, f)]).split()
        dur = run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", os.path.join(rec, f)]).strip()
        try:
            dur = "%d:%02d" % divmod(int(float(dur)), 60)
        except ValueError:
            dur = "?"
        print("       %s  %s  звуковых дорожек: %d" % (f, dur, len(streams)))


def episode(folder):
    say(os.path.isdir(folder), "папка ролика: " + folder)
    if not os.path.isdir(folder):
        return
    rows = []
    for root, _, names in os.walk(folder):
        for n in names:
            p = os.path.join(root, n)
            rows.append((os.path.getmtime(p), os.path.relpath(p, folder), os.path.getsize(p)))
    rows.sort(reverse=True)
    print("     последние изменения в папке:")
    for t, rel, size in rows[:12]:
        print("       %s  %8.1f МБ  %s" % (datetime.datetime.fromtimestamp(t).strftime("%d.%m %H:%M"), size / 2 ** 20, rel))


def text(files):
    for f in files:
        if not os.path.exists(f):
            say(False, "нет файла " + f)
            continue
        hits = []
        with open(f, encoding="utf-8", errors="replace") as fh:
            for i, line in enumerate(fh, 1):
                for ch, name in BAD.items():
                    if ch in line:
                        hits.append("       строка %d: %s: %s" % (i, name, line.strip()[:70]))
        say(not hits, "знаки в " + f + (": чисто" if not hits else ": найдено %d" % len(hits)))
        print("\n".join(hits[:40]))


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("--episode")
    ap.add_argument("--text", nargs="*")
    a = ap.parse_args()
    if a.text:
        text(a.text)
    else:
        general()
    if a.episode:
        episode(a.episode)
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
