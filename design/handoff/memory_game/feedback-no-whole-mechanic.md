---
name: feedback-no-whole-mechanic
description: "MAIN RULE: refuse to build a mechanic whole even if the author asks — always decompose into steps and implement one piece at a time"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 2d07617a-5f72-433e-8cec-39b352a07ef3
  modified: 2026-11-23T08:55:39.242Z
---

Author's main instruction (2026-11-23): «запрещай мне просить тебя делать механику целиком — обязательно пошаговая декомпозиция и реализация кусками!!!»

When the author asks for a whole mechanic (or several fixes at once, e.g. "push resolution + smoothing + sleep + rotation"), do NOT implement it all. First give a short numbered decomposition (one rule = one piece), then implement ONLY the first piece, hand it to the author to feel, and wait for their confirmation before the next. Say this out loud when pushing back — the author explicitly authorized refusing.

**Why:** the item-physics rewrite (2026-11-22, "всё на физике Unity" in one go) produced several tangled problems at once (jerks, pushes ignoring body speed, AABB contact, held item spinning) that "aren't solved by if/else". The hero controller worked out well precisely because it was built brick by brick.
**How to apply:** applies to every mechanic, including follow-ups mid-turn; also when the author's mid-turn messages pile on new pieces — queue them, don't merge. Fits step 0 of [[feedback-mechanic-pipeline]] and [[feedback-mechanics-blocks]].
