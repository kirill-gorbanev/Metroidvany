#!/bin/bash
# Кладёт файлы в ветку media открытого репозитория и печатает ссылки для вставки на itch и DTF.
#   bash tools/marketing/media_push.sh <файл> [файл...]
# В ветке media лежат только медиа: рабочая папка, текущая ветка и остальные коммиты не трогаются и не публикуются.
set -e
cd "$(git rev-parse --show-toplevel)"
export GIT_INDEX_FILE="$(pwd)/.git/media.index"; rm -f "$GIT_INDEX_FILE"
git fetch -q origin media 2>/dev/null && git update-ref refs/heads/media FETCH_HEAD || true
parent=$(git rev-parse -q --verify refs/heads/media || true)
[ -n "$parent" ] && git read-tree "$parent"
for f in "$@"; do h=$(git hash-object -w "$f"); git update-index --add --cacheinfo 100644,$h,"gif/$(basename "$f")"; done
tree=$(git write-tree)
commit=$(git commit-tree $tree ${parent:+-p $parent} -m "Медиа: $(basename -a "$@" | tr '\n' ' ')")
git update-ref refs/heads/media $commit
unset GIT_INDEX_FILE; rm -f .git/media.index
git push -q origin media
for f in "$@"; do echo "https://raw.githubusercontent.com/kirill-gorbanev/Metroidvany/media/gif/$(basename "$f")"; done
