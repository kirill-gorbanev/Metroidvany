"""Самопроверка каркаса и панель на одну страницу.

  python tools/marketing/selfcheck.py            проверить и пересобрать design/marketing/dashboard.html
  python tools/marketing/selfcheck.py --today 2026-12-22   проверить на другую дату

Данные: design/marketing/state.json. Код возврата 1, если есть дыра."""
import argparse
import datetime
import html
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from preflight import BAD  # noqa: E402
import author_load  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
MK = os.path.join(ROOT, "design", "marketing")
FRAME_START = datetime.date(2026, 12, 15)  # с этого дня критерии обязаны стоять до выхода
OK, WARN, FAIL = "ok", "warn", "fail"
MARK = {OK: "держит", WARN: "слабое место", FAIL: "дыра"}
COLOR = {OK: "#2e7d4f", WARN: "#b7791f", FAIL: "#b83232"}
# откуда правило: методика, из которой взята проверка
TOC = "теория ограничений: система идёт со скоростью узкого места, а оно здесь автор"
LEAN = "бережливый стартап: гипотеза и порог до опыта, решение по цифре"
PDCA = "цикл Деминга: план, дело, проверка, правка"
KANBAN = "канбан: предел незавершённой работы"
AARRR = "воронка AARRR: у каждого звена своя цифра"
FUSE = "декларативный предохранитель: сначала показать, потом делать"
GD = "плейтест: первые две минуты решают, останется ли игрок"


def calendar(st, today):
    rows = []
    for a in st["attempts"]:
        if a["measured"] and a["verdict"]:
            continue
        day = d(a["date"])
        if not a["measured"]:
            rows.append((day, "№%d выходит: %s" % (a["id"], a["what"])))
            rows.append((day + datetime.timedelta(days=2), "№%d: снимок цифр через 48 часов" % a["id"]))
        rows.append((day + datetime.timedelta(days=7), "№%d: снимок и вердикт" % a["id"]))
    return sorted(r for r in rows if r[0] >= today)


def d(s):
    return datetime.date.fromisoformat(s)


def checks(st, today):
    out = []
    # геймдизайн идёт первым: он в приоритете над маркетингом
    block = [b for b in st.get("gd_backlog", []) if b["class"] == "блокирует" and b["status"] == "открыто"]
    out.append((FAIL if block else OK, "Геймдизайн: в выпущенном билде нет блокирующих находок",
                "открыто %d: %s" % (len(block), "; ".join(b["id"] + " " + b["what"] for b in block)) if block else "блокирующих находок нет", GD))
    waiting = [b for b in st.get("gd_backlog", []) if b["status"] == "ждёт плейтеста"]
    builds = st.get("builds", [])
    if builds:
        on_itch = max((b["id"] for b in builds if b.get("on_itch")), default=0); newest = max(b["id"] for b in builds)
        stale = on_itch < newest and any(b["class"] == "блокирует" for b in waiting)
        out.append((FAIL if stale else OK, "Геймдизайн: на itch лежит билд с исправленным началом",
                    "на itch билд %d, исправления в билде %d: новые игроки по-прежнему попадают в старое начало" % (on_itch, newest) if stale else "на itch билд %d" % on_itch, GD))
    if waiting:
        out.append((WARN, "Геймдизайн: исправления проверены новым игроком", "сделано в новом билде, но плейтеста ещё не было: " + ", ".join(b["id"] for b in waiting), GD))
    pts = st.get("playtests", [])
    last = pts[-1] if pts else None
    out.append((OK if last else FAIL, "Геймдизайн: у билда есть молчаливый плейтест с записью",
                "плейтест %d от %s: играл %d с, дошёл: %s" % (last["id"], last["date"], last["played_sec"], last["reached"]) if last else "плейтеста нет", GD))
    if last:
        t = last.get("first_hold_on_rock_sec")
        out.append((OK if (t is not None and t <= 10) else FAIL, "Геймдизайн: первый хват на скале не позже 10-й секунды",
                    "%s с" % t if t is not None else "в плейтесте игрок до скалы не дошёл", GD))
        out.append((OK if last.get("saw_climber") else FAIL, "Геймдизайн: игрок увидел альпиниста в первые две минуты",
                    "да" if last.get("saw_climber") else "нет", GD))
    newpush = [a for a in st["attempts"] if d(a["date"]) > today and a["place"] in ("YouTube", "DTF")]
    if block:
        out.append((WARN if newpush else OK, "Приоритет: новые зрители не ведутся на билд с блокирующими находками",
                    "запланировано: " + ", ".join("№%d" % a["id"] for a in newpush) if newpush else "новых выпусков на этот билд не запланировано", GD))
    att = st["attempts"]
    new = [a for a in att if d(a["date"]) >= FRAME_START]
    bad = [a for a in new if not a["criteria"]]
    out.append((FAIL if bad else OK, "Критерии записаны до выхода",
                "без критериев: " + ", ".join("№%d" % a["id"] for a in bad) if bad else "%d из %d новых попыток" % (len(new), len(new)), LEAN))
    nochange = [a for a in new if not a.get("change")]
    out.append((FAIL if nochange else OK, "Каждая новая попытка несёт одну правку из прошлых выводов",
                "без правки: " + ", ".join("№%d" % a["id"] for a in nochange) if nochange else "у всех новых попыток записано, что изменено", PDCA))
    open_ = [a for a in att if not a["measured"]]
    out.append((OK if len(open_) <= st["wip_limit"] else FAIL, "В работе не больше %d вещей сразу" % st["wip_limit"],
                "открыто: %d" % len(open_), KANBAN))
    for sg in st["stages"]:
        out.append((OK if sg["has_data"] else FAIL, "Звено «%s» измеряется" % sg["name"], "%s: %s" % (sg["metric"], sg["last"]), AARRR))
    late = [a for a in att if d(a["date"]) + datetime.timedelta(days=2) <= today and not a["measured"]]
    out.append((FAIL if late else OK, "Цифры сняты через 48 часов",
                "нет цифр: " + ", ".join("№%d" % a["id"] for a in late) if late else "по всем вышедшим", LEAN))
    nov = [a for a in att if d(a["date"]) + datetime.timedelta(days=7) <= today and not a["verdict"]]
    out.append((FAIL if nov else OK, "Вердикт через 7 дней",
                "нет вердикта: " + ", ".join("№%d" % a["id"] for a in nov) if nov else "по всем, кому пора", PDCA))
    for c in st["chain"]:
        s = {"yes": OK, "weak": WARN, "unknown": WARN, "no": FAIL}[c["state"]]
        out.append((s, "Ссылка: %s → %s" % (c["from"], c["to"]), c["note"], AARRR))
    au = st["author"]
    n = len(au["actions"])
    out.append((OK if n <= au["budget"] else FAIL, "Нагрузка на автора в выпуске",
                "%d действий при бюджете %d (было %d)" % (n, au["budget"], au["before"]), TOC))
    dec = st["declarative"]
    naked = [x["item"] for x in dec if not x["etalon"] and not x["show"]]
    out.append((FAIL if naked else OK, "Предохранитель: у каждой декларативной вещи есть эталон или показ до работы",
                "без эталона и без показа: " + "; ".join(naked) if naked else "%d вещей: %d по эталону, %d через показ" % (
                    len(dec), sum(1 for x in dec if x["etalon"]), sum(1 for x in dec if not x["etalon"])), FUSE))
    loop = [x["item"] for x in dec if x["rounds"] > st["fuse"]["max_rounds"]]
    out.append((FAIL if loop else OK, "Предохранитель: переделок словами не больше %d" % st["fuse"]["max_rounds"],
                "зациклилось: " + "; ".join(loop) if loop else "ни одна вещь не зациклилась", FUSE))
    out.append((OK if st["risk"]["current"] else WARN, "В выпуске есть одна глупая ставка", st["risk"]["current"] or "нет", "решение автора 14.12: высокий риск ради большой награды"))
    out_ = [pl["name"] for pl in st["publish"]["places"] if not pl["signed_in"]]
    out.append((WARN if out_ else OK, "ИИ может публиковать сам", "нет входа в браузере: " + ", ".join(out_) if out_ else "вход есть на всех площадках", TOC))
    al = author_load.summary(today); wb = st["author"].get("waste_budget", 2); cn = al["counts"]
    out.append((OK if al["waste"] <= wb else FAIL, "Автора не заставляют повторять и отвечать на вопросы",
                "сегодня по журналам сессий: новых просьб %d, ответов на вопросы ИИ %d, повторов и недовольства %d; потерь %d при пределе %d"
                % (cn["новая просьба"], cn["ответ на вопрос ИИ"], cn["повтор или недовольство"], al["waste"], wb), TOC))
    tp = os.path.join(MK, "templates_public.txt")
    hits = sum(open(tp, encoding="utf-8").read().count(ch) for ch in BAD)
    out.append((OK if not hits else FAIL, "Публичные шаблоны без запрещённых знаков", "чисто" if not hits else "найдено %d" % hits, "правило автора"))
    guess = [t["name"] for t in st["thresholds"].values() if "предложение" in t["source"]]
    out.append((WARN if guess else OK, "Пороги стоят на данных",
                "без данных, по догадке ИИ: " + ", ".join(guess) if guess else "все", LEAN))
    li = st["lists"]
    out.append((OK if li["templates"] else WARN, "Отбор даёт шаблоны",
                "шаблонов %d, кандидатов %d, мёртвого %d" % (li["templates"], li["candidates"], li["dead"]), "отбор"))
    return out


def bar(value, t):
    top = max(t["ready"] * 1.25, value * 1.1, 1e-9)
    pct = lambda x: 100.0 * x / top  # noqa: E731
    col = COLOR[FAIL] if value < t["min"] else (COLOR[WARN] if value < t["ready"] else COLOR[OK])
    num = ("%g" % value).replace(".", ",")
    return (
        '<div class="row"><div class="lab">%s</div><div class="track">'
        '<div class="fill" style="width:%.1f%%;background:%s"></div>'
        '<div class="tick" style="left:%.1f%%"><span>минимум %s</span></div>'
        '<div class="tick r" style="left:%.1f%%"><span>готово %s</span></div>'
        '</div><div class="val" style="color:%s">%s</div></div>'
    ) % (html.escape(t["name"]), max(pct(value), 0.6), col, pct(t["min"]), ("%g" % t["min"]).replace(".", ","),
         pct(t["ready"]), ("%g" % t["ready"]).replace(".", ","), col, num)


def page(st, res, today):
    e = html.escape
    n_ok = sum(1 for r in res if r[0] == OK)
    n_warn = sum(1 for r in res if r[0] == WARN)
    n_fail = sum(1 for r in res if r[0] == FAIL)
    h = ['<!doctype html><html lang="ru"><meta charset="utf-8"><title>Каркас</title><style>'
         'body{font:15px/1.45 Segoe UI,Arial,sans-serif;color:#1c1c1c;background:#fff;margin:24px auto;max-width:880px;padding:0 20px}'
         'h1{font-size:22px;margin:0 0 4px}h2{font-size:16px;margin:28px 0 10px}.sub{color:#666;margin:0 0 18px}'
         '.sum{display:flex;gap:10px;margin:12px 0}.sum div{flex:1;border:1px solid #ddd;border-radius:8px;padding:10px 14px}'
         '.sum b{display:block;font-size:26px}'
         'table{border-collapse:collapse;width:100%}td{padding:6px 8px;border-bottom:1px solid #eee;vertical-align:top}'
         '.st{white-space:nowrap;font-weight:600}.note{color:#666}'
         '.card{border:1px solid #ddd;border-radius:8px;padding:12px 14px;margin:10px 0}.card h3{margin:0 0 2px;font-size:15px}'
         '.row{display:flex;align-items:center;gap:10px;margin:22px 0 6px}.lab{width:170px}.val{width:52px;text-align:right;font-weight:600}'
         '.track{position:relative;flex:1;height:14px;background:#f0f0f0;border-radius:7px}'
         '.fill{height:14px;border-radius:7px}.tick{position:absolute;top:-5px;height:24px;border-left:2px solid #555}'
         '.tick span{position:absolute;top:-17px;left:-2px;font-size:11px;color:#555;white-space:nowrap}'
         '.tick.r span{left:auto;right:2px}'
         'ol{margin:6px 0;padding-left:22px}li{margin:4px 0}.cut li{color:#666}'
         '</style>',
         '<h1>Каркас: прочный или нет</h1><p class="sub">Проверено %s. Пересобрать: python tools/marketing/selfcheck.py</p>' % today.strftime("%d.%m.%Y"),
         '<div class="sum"><div style="color:%s"><b>%d</b>держит</div><div style="color:%s"><b>%d</b>слабых мест</div>'
         '<div style="color:%s"><b>%d</b>дыр</div></div>' % (COLOR[OK], n_ok, COLOR[WARN], n_warn, COLOR[FAIL], n_fail),
         '<h2>Проверки</h2><table>']
    for s, name, note, lens in sorted(res, key=lambda r: [FAIL, WARN, OK].index(r[0])):
        h.append('<tr><td class="st" style="color:%s">%s</td><td>%s<div class="note">%s</div></td><td class="note" style="width:30%%">%s</td></tr>'
                 % (COLOR[s], MARK[s], e(name), e(note), e(lens)))
    h.append('</table>')

    if st.get("gd_backlog"):
        h.append('<h2>Геймдизайн: находки плейтестов</h2><p class="note">%s</p><table>' % e(st.get("priority", "")))
        for b in st["gd_backlog"]:
            c = COLOR[FAIL] if (b["class"] == "блокирует" and b["status"] == "открыто") else (COLOR[OK] if b["status"] == "закрыто" else COLOR[WARN])
            h.append('<tr><td class="st" style="color:%s">%s</td><td>%s %s<div class="note">%s%s</div></td><td class="note" style="width:18%%">%s</td></tr>'
                     % (c, e(b["class"]), e(b["id"]), e(b["what"]), e(b["evidence"]), (" · срез %d" % b["slice"]) if b.get("slice") else "", e(b["status"])))
        h.append('</table>')

    h.append('<h2>Календарь: что сработает само</h2><table>')
    for day, what in calendar(st, today):
        h.append('<tr><td class="st">%s</td><td>%s</td></tr>' % (day.strftime("%d.%m"), e(what)))
    h.append('</table>')

    au = st["author"]
    h.append('<h2>Ваши действия в выпуске %s: %d вместо %d</h2><ol>' % (d(au["release"]).strftime("%d.%m"), len(au["actions"]), au["before"]))
    for a in au["actions"]:
        h.append('<li>%s<div class="note">%s</div></li>' % (e(a["what"]), e(a["note"])))
    h.append('</ol><div class="note">Один раз, не в счёт выпуска:</div><ol class="cut">')
    h.extend('<li>%s</li>' % e(x) for x in au.get("once", []))
    h.append('</ol><div class="note">Что ИИ забрал у вас:</div><ol class="cut">')
    h.extend('<li>%s</li>' % e(x) for x in au["taken_by_ai"])
    h.append('</ol>')

    h.append('<h2>Декларативный предохранитель</h2><p class="note">Вещь без эталона не делается целиком, пока вы не увидели пробу. '
             'Больше %d переделок словами нельзя: дальше только показ вариантов. Каждое ваше «да» становится эталоном.</p><table>' % st["fuse"]["max_rounds"])
    for x in st["declarative"]:
        h.append('<tr><td class="st" style="color:%s">%s</td><td>%s<div class="note">Что увидите: %s</div></td></tr>'
                 % (COLOR[OK] if x["etalon"] else COLOR[WARN], "по эталону" if x["etalon"] else "сначала проба", e(x["item"]), e(x["show"])))
    h.append('</table><p class="note">Эталонов записано: %d. ' % len(st["etalons"]) + "; ".join(e(t["what"]) for t in st["etalons"]) + '.</p>')

    h.append('<h2>Публикация</h2><p>%s</p><p class="note">%s</p><ol>' % (e(st["publish"]["rule"]), e(st["publish"]["money"])))
    h.extend('<li>%s</li>' % e(x) for x in st["publish"]["order"])
    h.append('</ol><table>')
    for pl in st["publish"]["places"]:
        h.append('<tr><td class="st" style="color:%s">%s</td><td>%s<div class="note">%s</div></td></tr>'
                 % (COLOR[OK] if pl["signed_in"] else COLOR[WARN], "вход есть" if pl["signed_in"] else "входа нет", e(pl["name"]), e(pl["note"])))
    h.append('</table>')

    h.append('<h2>Слои: кто что делает</h2><table>')
    for l in st["layers"]:
        h.append('<tr><td class="st">%s</td><td>%s<div class="note">%s</div></td></tr>' % (e(l["layer"]), e(l["who"]), e(l["what"])))
    h.append('</table>')

    h.append('<h2>Попытки против порогов</h2>')
    th = st["thresholds"]
    for a in st["attempts"]:
        h.append('<div class="card"><h3>№%d · %s · %s · %s</h3>' % (a["id"], d(a["date"]).strftime("%d.%m"), e(a["place"]), e(a["what"])))
        if a["metrics"]:
            h.append('<div class="note">%s</div>' % e(a["facts"]))
            h.extend(bar(v, th[k]) for k, v in a["metrics"].items())
            if a.get("hidden"):
                h.append('<div class="note" style="margin-top:8px">Скрытая статистика: %s</div>'
                         % e("; ".join("%s: %s" % kv for kv in a["hidden"].items())))
            h.append('<div class="note" style="margin-top:8px">Вердикт: %s</div>' % (e(a["verdict"]) or "рано, ждём 7 дней"))
        else:
            h.append('<div class="note">Ещё не вышло. Критерии записаны: %s. Правка из прошлых выводов: %s</div>'
                     % ("да" if a["criteria"] else "нет", e(a.get("change") or "нет")))
        h.append('</div>')
    h.append('<p class="note">Откуда пороги: ' + "; ".join("%s: %s" % (e(t["name"]), e(t["source"])) for t in th.values()) + '.</p>')
    return "\n".join(h)


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("--today")
    a = ap.parse_args()
    today = d(a.today) if a.today else datetime.date.today()
    st = json.load(open(os.path.join(MK, "state.json"), encoding="utf-8"))
    res = checks(st, today)
    for s, name, note, _ in res:
        print("[%s] %s: %s" % ({OK: "ok", WARN: " ?", FAIL: "!!"}[s], name, note))
    print("календарь:")
    for day, what in calendar(st, today):
        print("  %s  %s" % (day.strftime("%d.%m"), what))
    with open(os.path.join(MK, "dashboard.html"), "w", encoding="utf-8", newline="\n") as f:
        f.write(page(st, res, today))
    sys.exit(1 if any(r[0] == FAIL for r in res) else 0)


if __name__ == "__main__":
    main()
