#!/bin/bash
# Проверка собранного демо в exe: запускает сборку в окне с отладочными аргументами, ждёт, закрывает только свой процесс, печатает строки из Player.log.
#   bash tools/marketing/exe_check.sh <папка сборки> <имя прогона> <секунд> [аргументы игры...]
BUILD="$1"; NAME="$2"; SECS="$3"; shift 3
OUT="D:/Metroidvany/MetroidvanyGame/Screenshots/b2/exe"; mkdir -p "$OUT"
LOG="$OUT/$NAME.log"
"$BUILD/Mountain01.exe" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$(cygpath -w "$LOG")" -shot="$(cygpath -w "$OUT/$NAME")" "$@" &
PID=$!
sleep "$SECS"
kill $PID 2>/dev/null; sleep 1
grep -a -E "^\[(Начало|Приёмная|Забег|Финал)\]|Exception|САМОПРОВЕРКА" "$LOG" | head -40
ls "$OUT" | grep "^$NAME" | wc -l
