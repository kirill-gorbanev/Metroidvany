---
name: feedback-mcp-sim-guard
description: "Unity MCP sim scripts must check Play is running and the hero has started, otherwise they corrupt the saved scene"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 2d07617a-5f72-433e-8cec-39b352a07ef3
  modified: 2026-11-25T10:31:35.059Z
---

Every MCP `execute_code` script that teleports or ticks the hero (DiagSetSpawn/DiagReset/Tick/MoveBodyXZ) must first check:
- `EditorApplication.isPlaying`;
- that the hero has run `Start`: `shoulderLift > 0`, read by reflection.

If either check fails, abort.

**Why:** on 2026-11-25 such a script ran while Play was stopped (or before Start). It moved the hero inside HeroArena and zeroed its cube heights. The scene was then saved like that, so the author played a corrupted scene ("застрял", body height 0). The fix was rebuilding via Fortress/Hero/Build Arena. Separately, recompiling during Play resets the hero's static and non-serialized state: Physics.simulationMode falls back to FixedUpdate, obstacles are emptied, line renderers become null. That makes the game look broken.

**How to apply:**
- Stop Play before compiling.
- Wait until `isCompiling` is false before entering Play.
- Set `Application.runInBackground = true`, otherwise Play stalls at frame 1 while Unity is unfocused.
- Guard every sim script as above.
- If the scene looks wrong, rebuild it with the arena builder instead of hand-fixing it.

Related: [[project-physics-rig]].
