---
name: feedback-unity-assembly
description: Location is assembled and its LD/GD reworked in Unity from grid blocks; Blender only makes new art elements
metadata:
  node_type: memory
  type: feedback
  originSessionId: b490ffc7-9ce2-42aa-8eb1-c835c5155e3c
  modified: 2026-11-14T08:05:57.120Z
---

2026-11-14 the author: «я буду пересобирать в юнити — блендер пока только для создания новых элементов; сборка и переработка лвл диза и геймдиза в юнити, а арт в блендере».

Also from the same review of the Blender-built v2 seen in Unity:
- Walls must be full blocks that tile on a grid. No planes and no hollow cut openings.
- Windows need frames, glass or bars.
- No exits to nowhere, no overlapping pieces, nothing floating.
- Each element should be a separate thing the author can make interactive.
- Short on coziness: solve it with AI-agent roles for level design and environment art.

**Why:** v2 was hand-placed by coordinates in Blender and boolean-cut. In Unity it showed hollow walls, floating stairs and objects, floor holes, a broken well and an unexplained glowing ring.

**How to apply:**
- Build locations in Unity from prefab blocks on a 2×2 m grid with 3 m storeys. The Quaternius kits are in Assets/Kits.
- The text maps in level/<loc>/ and gridc.py are the agents' first-draft path. The author then edits in Unity.
- Never move layout work back into Blender. Use Blender only to author a new asset that is missing.
- See [[project-metroidvany-fort]] and [[feedback-location-quality]].
