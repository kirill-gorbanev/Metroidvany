---
name: feedback-mechanics-blocks
description: "Build complex mechanics from separate working blocks (components) for emergent behavior, not one monolith"
metadata:
  node_type: memory
  type: feedback
  originSessionId: b784e873-d204-4f7f-aeb7-542f40f7236d
  modified: 2026-11-18T15:02:47.355Z
---

Author, 2026-11-18, while the hero's one-hand control kept breaking: «делай эту комплексную механику с помощью отдельных рабочих блоков — чтобы потом получать эмерджентное поведение, чем пытаться всё сразу реализовать».

**Why:** a monolithic controller made every fix break something else (wall crawling got worse after adding turning, the arm "broke", dragging stopped working). The author wants behavior to emerge from combining small, independently working parts.

**How to apply:**
- Split a mechanic into small blocks: input/gestures, reach, grip, pull, objects, auto-reach, hook, turn, collision, motor, body feed.
- Each block is its own component with one job. Blocks share only a blackboard (the core state), run in a fixed order, and can be disabled and tested alone.
- Add or fix one block at a time and verify it before the next.
- Related: [[project-hero-character]], [[project-physics-rig]].
