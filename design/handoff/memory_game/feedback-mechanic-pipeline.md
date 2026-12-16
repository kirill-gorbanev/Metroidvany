---
name: feedback-mechanic-pipeline
description: "Agreed cycle for adding a hero mechanic — decompose, invariants+feel goal, seam matrix, stands, implement, sentinels+bot+regression, report, author feels, fix"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 3e66d9f9-2003-4bf8-b3a4-8d5105fd8e96
  modified: 2026-11-19T05:18:41.989Z
---

Author agreed (2026-11-19) on a working cycle for every new hero-prototype mechanic, so Claude catches most bugs itself instead of the author finding them by crawling:

0. Decompose into steps "one rule = one step"; author approves order.
1. Rule in 1–2 sentences + invariants (body not in walls, hand ≤ L, arm not through body, height change ≤ threshold, input always reaches logic) + **feel goal** (game-designer agent, once per mechanic).
2. Seam matrix: new rule × each old system (thresholds, walls, auto-avoid, arm↔body, turn in place, grip/release, movers, input) × typical geometry (wall, corner of two obstacles, edge, thin wall, gap just wider than body, stair top/bottom, moving support, exact threshold). One line per cell, skip empty — "middle", no fortune-telling.
3. Stands: scenarios + arena spots, **signed** so the author can walk them.
4. Minimal implementation as a separate block.
5. Run: scenarios + per-frame sentinels (invariants, stuck = input but no motion, jump) + random bot on all arenas; feel metrics (rejected inputs, gestures per action, traverse time, jitter, surprise releases).
6. Regression on old scenarios.
7. Report: passed / fixed / what only the author can check.
8. Author plays: 3 questions (did what you wanted? where unclear why not? hard-as-intended or inconvenient?). "Неудобно" → game-designer/UX agents get rule+code+quote (not Claude's conclusion), return 2–3 options; author picks.
9. «Зафиксировали» → md + commit + tag. Stop rule: a fix breaks something else twice → roll back to tag, revise the rule.

**Why:** the author found seam bugs (old × new mechanics) by hand; most are logically predictable or catchable by sentinels (the corner trap = stuck detector). Feel stays the author's.
**How to apply:** run this for every mechanic in [[project-hero-character]] proto; roles only at steps 1 and on "неудобно", not every iteration. See [[feedback-mechanics-blocks]].
