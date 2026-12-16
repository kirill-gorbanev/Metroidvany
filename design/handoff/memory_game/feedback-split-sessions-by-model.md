---
name: feedback-split-sessions-by-model
description: Author wants work split into sub-sessions with the cheapest capable model per piece (token economy)
metadata:
  node_type: memory
  type: feedback
  originSessionId: f6bd82e0-1a8d-404b-9c9c-c5e79df3f8a6
  modified: 2026-12-09T17:04:16.510Z
---

Author (2026-12-09, Metroidvany, after a very long single session on «Гора 01»): «разделить задачи… разделение моделей Fable, Sonnet, Opus, подключение мелких агентов и, возможно, локальных; максимальная оптимизация по токенам; всё, что можно разделить на подсессии, нужно разделить; всё, что может слабая модель, должна делать слабая модель».

**Why:** one long Fable session grew huge and expensive; most pieces (video review, mechanical Unity edits, asset prep) don't need the top model or the whole history.

**How to apply:** when a request has several independent pieces, start separate fresh sessions with compact self-contained briefs and pick the model per piece: Sonnet/Haiku for read-only analysis and mechanical edits, Opus for design/art-heavy work, Fable only for controller-level reasoning. My own interpretation of the limits: the Unity editor is one shared instance on a weak PC, so sessions that compile or enter Play must run one at a time (queue them); only non-editor work (video, Blender, docs) runs in parallel. See [[feedback-no-unity-mcp-for-code]], [[feedback-commit-each-step]].
