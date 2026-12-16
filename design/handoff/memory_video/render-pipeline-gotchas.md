---
name: render-pipeline-gotchas
description: "This machine: bash heredoc strips backslashes in python scripts; nvenc after subtitles filter gives yuv444p unless -pix_fmt yuv420p; no PIL; ffmpeg glob input unsupported"
metadata:
  type: reference
---

Грабли сборки на этой машине (Windows, Git Bash, ffmpeg-static в D:/NJS/OpenChatCut/node_modules/ffmpeg-static/ffmpeg.exe):
- Питон-скрипт, записанный через bash heredoc, теряет двойные обратные косые. В скриптах писать chr(92) вместо литерала.
- h264_nvenc после фильтра subtitles выдаёт yuv444p (High 4:4:4), такой файл не везде играет. Всегда добавлять -pix_fmt yuv420p.
- В Python нет PIL: текст на картинках делать через ASS и фильтр subtitles с fontsdir='C\:/Windows/Fonts'.
- У ffmpeg нет -pattern_type glob, брать шаблон k%02d.jpg.
- Пониженный приоритет: subprocess с creationflags=0x4000, -threads 2. См. [[low-power-rendering]].
- Карта «время исходника в время ролика» для эп1-эп8 лежит в build/tmap.json каждой папки, слова по времени исходника в w.json.

**How to apply:** сверяться перед тем, как писать новый сборщик.
