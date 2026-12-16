"""Сколько раз автору пришлось вмешаться сегодня: считает его сообщения по журналам сессий Claude этого проекта.
  python tools/marketing/author_load.py [ГГГГ-ММ-ДД]
Классы: «новая просьба» (его работа: идея и реакция), «ответ на вопрос ИИ», «повтор или недовольство» (ИИ не сделал с первого раза).
Два последних класса это потери: система должна сводить их к нулю."""
import datetime, glob, io, json, os, re, sys

DIR = os.path.expanduser("~/.claude/projects/D--Metroidvany")
REPEAT = re.compile(r"!!!|\?\?\?|опять|ещ[её] раз|ещ[её] плавнее|по \d+ раз|по сто раз|а где|почему|переспрашива", re.I)
ASK = re.compile(r"\?\s*$|ждёт вашего|нужно от вас|что нужно от вас|ответ нужен|скажите|перетащите", re.I)


def clean(c):
    if isinstance(c, list):
        if any(b.get("type") == "tool_result" for b in c):
            return ""
        c = " ".join(b.get("text", "") for b in c if b.get("type") == "text")
    c = re.sub(r"<system-reminder>.*?</system-reminder>", "", c or "", flags=re.S).strip()
    if not c or c.startswith("<") or c.startswith("[Image:") or c.startswith("[Request interrupted") or c.startswith("Base directory") or "cross-session-message" in c or "side-sessions-event" in c:
        return ""
    return c


def tracked():
    """Журналы только тех сессий, что записаны в state.json (поле sessions): в папке проекта лежат и чужие разговоры, их не читаем."""
    st = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "design", "marketing", "state.json")
    try:
        return {x["id"]: x["name"] for x in json.load(io.open(st, encoding="utf-8")).get("sessions", [])}
    except (OSError, ValueError):
        return {}


def load(day):
    out = []; names = tracked()
    for f in glob.glob(os.path.join(DIR, "*.jsonl")):
        if os.path.basename(f)[:-6] not in names:
            continue
        if datetime.date.fromtimestamp(os.path.getmtime(f)) < day:
            continue
        rows, last, first = [], "", True
        for line in io.open(f, encoding="utf-8", errors="replace"):
            try:
                o = json.loads(line)
            except ValueError:
                continue
            m = o.get("message") or {}
            ts = (o.get("timestamp") or "")[:10]
            if o.get("type") == "assistant":
                c = m.get("content")
                if isinstance(c, list):
                    for b in c:
                        if b.get("type") == "text" and b.get("text", "").strip():
                            last = b["text"]
            elif o.get("type") == "user":
                t = clean(m.get("content"))
                if not t:
                    continue
                if first and len(t) > 1200:      # бриф при запуске сессии
                    first = False
                    continue
                first = False
                if ts and ts != day.isoformat():
                    continue
                kind = "повтор или недовольство" if REPEAT.search(t) else ("ответ на вопрос ИИ" if ASK.search(last[-500:]) else "новая просьба")
                rows.append((kind, t[:90].replace("\n", " ")))
        if rows:
            out.append((names[os.path.basename(f)[:-6]], rows))
    return out


def summary(day=None):
    day = day or datetime.date.today()
    data = load(day)
    c = {"новая просьба": 0, "ответ на вопрос ИИ": 0, "повтор или недовольство": 0}
    for _, rows in data:
        for k, _ in rows:
            c[k] += 1
    return {"day": day.isoformat(), "sessions": len(data), "counts": c, "waste": c["ответ на вопрос ИИ"] + c["повтор или недовольство"], "data": data}


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    s = summary(datetime.date.fromisoformat(sys.argv[1]) if len(sys.argv) > 1 else None)
    print("%s: сессий %d, новых просьб %d, ответов на вопросы %d, повторов %d, потерь всего %d" % (
        s["day"], s["sessions"], s["counts"]["новая просьба"], s["counts"]["ответ на вопрос ИИ"], s["counts"]["повтор или недовольство"], s["waste"]))
    for sid, rows in s["data"]:
        print(" сессия", sid)
        for k, t in rows:
            print("   %-24s %s" % (k, t))
