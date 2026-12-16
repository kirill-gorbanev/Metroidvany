---
name: feedback-uniform-rules
description: "A movement rule (e.g. auto-avoid) must work for everything solid, uniformly — no per-object-type exceptions to re-check"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 2d07617a-5f72-433e-8cec-39b352a07ef3
  modified: 2026-11-23T09:09:20.438Z
---

Author (2026-11-23, after auto-avoid did not work near red cubes): «я думал мы делаем так, чтобы всегда работало и не приходилось это правило перепроверять и где-то оставлять, а где-то убирать!!!»

A body rule like auto-avoid / slide / block should be defined once over "everything solid for the body" (ideally physics colliders), not as per-type lists (walls yes, items no, stones no). If a type must behave differently, that comes from its physical properties (mass, solid or not), not from a special case in the rule.

**Why:** per-type exceptions (items removed from avoid on request, stones non-solid since 2026-11-21) made the behaviour inconsistent and the author had to re-discover where it applies.
**How to apply:** when changing a body rule, apply it to the shared notion of "solid" rather than adding/removing a type; when the author asks to exclude a type, point out the inconsistency and offer the property-based version. Ties into moving the body onto physics — see [[project-physics-rig]], [[feedback-no-whole-mechanic]].
