---
name: episode-order-hook-first
description: "«Игра на 40 лет» episodes: don't open with the Unity demo — cold-open teaser from the board, demo moved to middle/end"
metadata:
  node_type: memory
  type: feedback
  originSessionId: a9358736-06c4-49b8-b4e8-3b1a98bc63ad
  modified: 2026-11-20T17:15:30.055Z
---

On 2026-11-20 episode 1 of «Игра на 40 лет» had 0 views after 22 hours. Before episode 2 was cut, the author asked to change the order: the recording opens with the Unity game presentation, and that should go to the middle or the end instead.

**Why:** the author thinks the opening loses viewers. The Unity demo is not a hook.

**How to apply:**
- Start with a cold-open teaser of about 20–25 s, made from the most surprising lines on the board.
- Then the greeting, using only the last of the greeting takes.
- Then the board.
- Put the Unity demo at a natural break in the middle, for example after a «базовая схема» summary.
- End with the farewell and a fade to black.

The episode-2 builder supports reordered segments: `D:\obs_vv\long\2026-11-20_20-16-02\build\build.py` + `edit.json` ("segments" in output order). Episode 3 (2026-11-21) was recorded as two files (a short countries take + the main take); they are joined into `D:\obs_vv\long6-11-21_ep03\combined.mkv` (part 2 offset 287.25 s) and reordered by topic: teaser → greeting → roots/map → magic+history → effects verbs → Unity → geography → magic locations → countries → farewell. Builder: `...6-11-21_ep03uilduild.py` + `edit.json`. Related: [[long-video-edit-style]], [[low-power-rendering]].
