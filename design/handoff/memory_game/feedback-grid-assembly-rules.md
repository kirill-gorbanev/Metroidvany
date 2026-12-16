---
name: feedback-grid-assembly-rules
description: Author approved the grid-kit graphics; next step after verification is formal assembly rules + generator helper used via MCP
metadata:
  node_type: memory
  type: feedback
  originSessionId: b490ffc7-9ce2-42aa-8eb1-c835c5155e3c
  modified: 2026-11-14T08:28:30.696Z
---

2026-11-14 the author on the Unity grid-kit test piece: «по графике все топ».
Next step, once the author has verified the work: write formal assembly rules and a helper generator script (Python or C#). Use MCP plus that helper to build a strong location.

Construction defects the author caught on the test piece, now fixed in level/gridc.py:
- Quaternius wall openings have no reveals. Every door or arch needs DoorFrame_Round_*; every window needs a Window_*1 insert. Otherwise the wall reads as a plane and shows holes.
- The door leaf must be centred in its frame: hinge at +0.51 m along the wall.
- Wall pieces are 3.12 m tall. Scale them to the 3 m storey, or the top beam pokes out of the ground and stacked walls overlap.
- Corner pillars go only on L-corners and wall ends, shifted to the convex side so they don't stick into rooms.
- A room that contains water still needs its walls above the water, otherwise you see under the ground.
- Water edges need a stone coping (Prop_ExteriorBorder_Straight1) over the seam.

Second round of author reviews on the same day (approved results):
- Ground-level paving is painted as a terrain layer, with a noisy edge blended both ways — author: «идеал».
- Corners need no columns: a corner block in the same world-UV masonry.
- The seam shader is CreaseGrime plus SSAO, with convex edge wear.
- Hatch: half-cell opening, light planks laid across the floorboards, chain handle.
- The well has a stone shaft through the slab below.
- Stairs only against a wall, and never blocking a window ([D1]).
- The rules live in level/ASSEMBLY_RULES.md, and compiler errors carry the rule ID.

Process:
- Build into Grid_<loc>_wip and render every new joint from outside, inside, below and under the ground.
- Only then rebuild the author's scene; the author sees live intermediate states otherwise.

**Why:** the author inspects every seam in the Scene view and reports holes and overlaps immediately.
**How to apply:**
- Turn these rules into ASSEMBLY_RULES alongside level/FORMAT.md.
- Verify each new construction case with close renders (FortressSetup.Shot via MCP execute_code) before handing it over.
- Related: [[feedback-unity-assembly]], [[feedback-location-quality]].
