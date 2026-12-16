---
name: cut-duplicated-content
description: "Long episodes: cut search/brainstorm passages whose results the author voices again later, and recaps; never put the dullest part early"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 6b9bbac0-6dee-4429-95f4-48a9b224c5cb
  modified: 2026-11-26T12:39:01.608Z
---

On 2026-11-22 the author called this the critical problem of the episode 3 draft. A ~10-minute pass through a verb dictionary («эффект А… бальзамировать… забытие/забятие») was kept, even though he later voices every useful verb again as a magical location. I had also placed it at minute 5, so the dullest, most redundant part came first. He said: «больше такого не делай!»

**Why:** viewers hear the same content twice, and a boring stretch near the start loses them (episode 1 got 0 views).

**How to apply:**
- Before ordering segments, scan the transcript for duplication:
  - search or brainstorm passes whose results reappear later (keep only where the results are used);
  - recaps ("как я говорил", "из интересных: …", "мы уже говорили");
  - the same idea told twice.
- Cut the earlier or weaker copy. Keep one short bridge line, e.g. «достаточно открыть список глаголов» → «даже такой набор нам подойдёт».
- Rank segments by interest. Never place a slow or list-like segment in the first third.
- When explaining the order to the author, name what was cut as duplicated.

**Slips and timelapse (ep06, 2026-11-26):** the author found an uncut slip-with-repeat in the first draft and said to check the whole transcript, not just the spot he names: «по тексту-расшифровке быстро можно просмотреть, найти, вырезать». Before the first render, scan the kept words for restarts («то, как я запишу, то, как я сделаю», «стрелу, стрелу», «юнитивская, юнитивская физика») and cut the first take. In the same message he called the silent-gap speed-up «слишком дёрганное и быстрое» (it was `tl_max` 0.5 s). Ep06 now uses `tl_max` 2.5 / `tl_div` 6 on the board and `tl_max` 6 / `tl_div` 2.5 for Unity gameplay; he has not yet confirmed these values.

Related: [[episode-order-hook-first]], [[long-video-edit-style]].
