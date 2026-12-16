---
name: feedback-item-physics
description: "Hero items use real Unity physics (Rigidbody, mass, friction); since 2026-11-25 the hero controller itself moves to Unity physics too"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 16190ed5-71ac-4854-8468-46b5589682c1
  modified: 2026-11-25T16:02:05.982Z
---

Items the hero carries (`ProtoItem`): real **Unity physics** — Rigidbody, mass, friction, stacks, falling, «pull out from under» — never hand-made AABB tricks.

History: on 2026-11-22 the author said «используй наконец уже physics движок юнити», «без физики игра будет выглядеть плохо» (AABB stacking made items float on tilted boxes). At that time the hero controller stayed «from positions». **On 2026-11-25 the author moved the hero controller itself to Unity physics** (Rigidbody + effector + joints + colliders + FixedUpdate) — see `design/prompt_fable_hero_controller.md`.

**How to apply:**
- Decide contacts and support via colliders, not bounding boxes.
- The hand must not push items while the player is just moving the cursor (author: «чтобы я кистью не толкался»). Whether items are solid for the arm without being moved is an open question for the author.
- A carried item follows the physical hand. If the hand can't reach it, the item drops. It is never pulled toward a stuck hand.

Related: [[project-physics-rig]], [[feedback-mechanics-blocks]], [[feedback-controller-absolute-rules]].
