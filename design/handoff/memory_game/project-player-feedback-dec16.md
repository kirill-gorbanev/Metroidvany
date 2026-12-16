---
name: project-player-feedback-dec16
description: What real players and DTF readers said about the Mountain 01 demo (Dec 15–16, 2026) — recurring complaints and the recommendations the author called top
metadata:
  type: project
---

Sources: the silent playtest recording of 2026-12-15 and 21 comments under the DTF article «Демку скачали два человека» read on 2026-12-16. Full breakdowns: `D:\Metroidvany\design\feedback\2026-12-15_playtest_01.md` and `2026-12-16_dtf_comments.md`. The author said of the comments: «многие рекомендации топ», to be built into build 2.

Recurring points (more than one person):
- **The robot is unreadable in pictures.** Two commenters could not tell where the robot is; the climber on its back reads as the main character.
- **Passing through geometry somewhere** — the tester and one player; neither named the place.
- **itch is not trusted**; Steam was recommended three times, VK Play once. The author agrees the source must be a trusted brand; Steam costs money, which is his decision.
- **Players quit early**: tester in the reception building within 2 minutes, DTF player after falling from checkpoint 2 to 1.

Recommendations the author valued:
- First line of the page needs the player's verb: «Вы ведёте однорукого робота вверх по горе, и каждый захват это решение» (matches the author's own "every second you decide where to put the hand").
- Telemetry instead of "tell me how far you got" — implemented without network as a run code shown on pause/end screens (`PfRunLog`).
- Music must not layer different tracks; lift controls only near the lift; climber breathing must not be heard far away; remind about R after a big fall — all in build 2.
- Write to small streamers of similar games (Only Up, Getting Over It, Cairn were named).

**Why:** this is the only direct evidence of how strangers experience the game; the author ranks it above marketing metrics ([[feedback-gamedesign-priority]]).

**How to apply:** before proposing game or page changes, check whether these points are already closed in `gd_backlog`; treat the robot's readability as an open design question for the author, not something to fix silently. One commenter's funnel maths was wrong (he mixed article views with page views) — check numbers before adopting a diagnosis.

Marketing result recorded the same morning (author: «мы наконец пробились на dtf — зафиксируй, как работает маркетинг»). The failure post of 2026-12-15 got 2583 feed impressions, 359 opens, 250 read-throughs, 22 comments, 9 link clicks (screenshot in `design/marketing/dtf_02/stats_2026-12-16.png`). What it was made of: a title with a loss and a real small number, the author's own words, a "Решать вам" vote, topic «Инди», evening posting — and a gameplay GIF as the very first block, which the author added on his own initiative and says helped. DTF's number under a post («3.5K») is total interactions, not views; compare posts by opens and link clicks. The leak that remains: 9 of 359 openers clicked through to the game.
