---
name: feedback-controller-absolute-rules
description: "Hero controller absolute rules — arm and body never pass through solids; slide along surfaces via normal + dot product; everything smooth (no teleports, changes as sequences); Unity physics for consistency"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 16190ed5-71ac-4854-8468-46b5589682c1
  modified: 2026-11-25T13:33:06.375Z
---

Author 2026-11-25 (after the back-descent piece): «самые главные правила — нарушать которые нельзя, которые стоит вписать в контроллер»:
1. Arm (both segments, hand) and body NEVER pass through solids (walls, ledges, blocks) — absolute.
2. Arm and body can and must SLIDE along surfaces: remove the into-surface part of motion via the surface normal and dot product.
3. Smoothness: no teleports, no sharp jumps; any change of position (hand regrip, body shift) is a sequence over time, never a snap.
4. Use Unity physics so systems don't conflict, no jitter, state stays consistent.

**Why:** the descent piece let the arm cut through the ledge corner while hanging; earlier attempts teleported the body sideways. The author wants these as invariants of the controller, not per-feature fixes.
**How to apply:** check every new movement rule against these four before handing over; any code that moves gripHand / body directly (MoveBodyXZ, gripHand +=) must test solids and move gradually. Written as a header in HeroProto.cs. Related: [[feedback-uniform-rules]], [[project-physics-rig]], [[feedback-mechanic-pipeline]].
