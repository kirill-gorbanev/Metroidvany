---
name: dtf-articles
description: "«Игра на 40 лет» episodes also go to DTF as articles: author's words, html preview + plain txt, cropped frames + clean infographics"
metadata:
  node_type: memory
  type: project
  originSessionId: 6b9bbac0-6dee-4429-95f4-48a9b224c5cb
  modified: 2026-11-27T12:49:59.979Z
---

Since 2026-11-22 each long episode also gets a DTF article in `<episode>/dtf/`. These were done: ep1 (`2026-11-19_20-17-10`) and ep2 (`2026-11-20_20-16-02`), ep3 (`2026-11-21_ep03`).

- The text is built from the transcript in the author's own words: his theses, examples and phrases, condensed. Bridges and headings are mine. No AI filler. The author checked it and said it doesn't read as slop.
- Pasting into DTF from a browser loses the formatting: lists merge and bold disappears. So:
  - `dtf-текст.txt` goes into the editor, with blocks separated by blank lines and `>>> КАРТИНКА` markers;
  - `dtf-вставка.html` is a preview only.
  - Both are built by `D:\obs_vv\long\dtf_build.py <dtf folder>` from `dtf-статья.md`.
- The author liked the html format.
- Images:
  - board frames cropped tight and upscaled, so the board text is readable;
  - plus clean infographics drawn with ffmpeg drawtext (ep2: `info.py`, `info_cycle.py`). Use only things he actually said; don't invent rows.
- Length: after ep2 (1350 words) the author said it was too much text. From ep3 on, aim for ~500–600 words, keep only the brightest ideas, one scheme plus frames.
- The author publishes himself. DTF account «Мифические Игры», 2 subscribers.
- Stats seen 2026-11-27 (views / comments): ep1 531 / 1 (in «Инди»), ep2 1.2K / 1 («Инди», title «Власть по расписанию: как я придумываю политику для игры, которую делаю 40 лет»), ep3 808 / 2, ep4 678 / 0, ep5 521 / 0 after one day. Ep3–5 were posted without the «Инди» topic (he forgot); remind him to set it. Every post has 2 likes. Too few posts to prove a cause. On 2026-11-27 the author said the articles lack space for discussion, «особенно в конце». From ep6 the ending is a separate «Решать вам» block: a real A/B choice from the episode's open fork, a promise to do what the majority picks, plus one concrete question; the YouTube pinned comment repeats it. He then added that DTF readers can vote without commenting, by post reactions (the set is: ruble, heart, fire, sunglasses, laughing, pikachu, crying, neutral, angry, eyes). So the A/B choice is tied to two reactions (ep06: eyes vs fire) and the comment question is optional. Same day: «оч важное надо писать у самих картинок, чтобы при просмотре по вертикали всё было понятно». So every frame carries its key point on the picture itself (dark bar on top, see ep06 `dtf/img_titles.py`) and a caption that states the point, not just what is shown; the choice goes in as a card image too. My guess for ep6: a concrete, slightly provocative title (neural network failed) plus a direct question to readers.

Related: [[long-video-edit-style]], [[cut-duplicated-content]].
