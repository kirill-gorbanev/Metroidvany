---
name: project-player-disabled
description: "Player character is disabled — moves by an alternative means, not a normal walking controller; NPCs get the walking controller"
metadata:
  node_type: memory
  type: project
  originSessionId: 908ad5f5-3c65-414a-8636-110826dc9bed
  modified: 2026-11-15T07:29:54.051Z
---

Author, 2026-11-15: "игрок не будет перемещаться с помощью обычного контроллера — у него альтернатива, потому что игрок будет инвалидом". The kind of disability / means of movement (wheelchair, crutches, cane, crawling, carried…) was not yet specified — ask before designing the player controller.

**Why:** it reshapes the player controller, interactions and how NPCs react to the player (help, push, block), and makes the walking-human work an NPC controller first.

**How to apply:** don't build a WASD walking player as the main player; the "instant capsule" v3 motor is for testing/NPC overrides. Focus walking quality (starts, stops, turns, speed matching clips) on NPCs. See [[project-physics-rig]].

**Update 2026-11-25:** the means of movement is known — the hero drags himself with his one hand (grip, pull, push away, turn in place). The full list of his abilities is in `design/hero_arm_knowledge.md`; the new controller is built on Unity physics (`design/prompt_fable_hero_controller.md`).
