---
name: reference-live-bot-contact-normals
description: Arm2 hero — manual-step bots can miss live-only bugs; use the live bot; Unity contact normals come in PhysX pair order
metadata:
  node_type: memory
  type: reference
  originSessionId: fc34bcce-9c0f-47b2-ae36-81f53da11e38
  modified: 2026-12-12T07:33:54.224Z
---

Two facts found 2026-12-12 while chasing the author's «торможение с альпинистом на площадке» (design/platform_lab.md, «Строка И»):

- **Unity contact normals are not guaranteed to point toward the receiver.** `ContactPoint.normal` follows the PhysX pair order, which flips when a collider is re-inserted into the physics scene (disabled/enabled, added, removed). `Arm2BodyContact` / `Arm2HandContact` now orient the normal toward their own collider; any new code reading contact normals must do the same.
- **A bug that the manual-step bots (`HeroArm2Sim`, `Platformer01Sim`, `PlatformLabSim.Row*`) cannot reproduce may still be real.** Use the live bot: `PlatformLabSim.LiveStart(...)` / `LiveReplay(...)` (game runs by itself, input goes through `Arm2Input.StartPlayback`); works in Mountain01 Play too. In editor-update callbacks `Screen.width` is the editor window — use `cam.pixelWidth`.

State recordings (`*_state.csv`) carry `bc;bcup;bcflip` columns (body contacts, supporting ones, flipped normals) — check them first when the author reports «вис»/«нет опоры». Related: [[feedback-mechanic-pipeline]], [[feedback-mcp-sim-guard]].
