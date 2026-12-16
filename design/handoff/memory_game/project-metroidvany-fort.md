---
name: project-metroidvany-fort
description: Metroidvany demo — loc 1 fortress-prison; v2 is FULL 3D third-person stone fort from Quaternius CC0 kits; files and pipeline
metadata:
  node_type: memory
  type: project
  originSessionId: b490ffc7-9ce2-42aa-8eb1-c835c5155e3c
  modified: 2026-11-14T17:32:23.706Z
---

D:\Metroidvany is the author's demo. First location: a fortress on the kingdom's edge turned prison; the player starts in a cell.
- 2026-11-14 the author settled it: the game is **full 3D, third-person camera**, the fortress is **STONE**. v1 (2.5D wooden palisade cross-section) was rejected as small, empty, without direction, not lived-in and boring.
- v2 scene: blender/fort_prison_loc01_v2_3d.blend. Scripts: build_fort3d.py, fort_interior3d.py, fort_check3d.py (raycast walkability of loops A–E), fort_markup3d.py, fort_render3d.py. Doc: design/location_01_fort.md (v2 section). Role layers: design/gameplay_loops.md v2 and design/narrative_reading.md v2.
- Assets: Quaternius Medieval Village + Fantasy Props MegaKit (CC0), downloaded with the author's OK to assets_ext/. Plus local Unity packs (FantasyEnvironments etc.). Blender 4.4: D:\AddData\blender-launcher.exe; the MCP addon autostarts.
- Kit grid: wall 2×3 m, floor 2×2 m, stair 3 m rise. The stone side of a wall piece faces right of the line direction.

- 2026-11-14 walker: Unity project D:\Metroidvany\MetroidvanyGame (Unity 6000.3.9f1, URP, Input System only). Scene Assets/Scenes/Fortress.unity is built by the menu Fortress/Build Walker Scene from Assets/Location/Fortress.fbx (exported by blender/export_unity.py). Scripts are in Assets/Scripts/Walker. Fortress/Check Walk Points checks the 6 teleport points.
- The author's Unity MCP is CoplayDev unity-mcp 10.3 over HTTP at 127.0.0.1:8080 (D:\Metroidvany\.mcp.json). `uvx mcpforunityserver==10.3.0` fails on this machine (pywin32 file lock, os error 32). A working cached server is ...\uv\cache\archive-v0\6kQl5TTARUfyXJRs\Scripts\mcp-for-unity.exe --transport http --http-url http://127.0.0.1:8080. Batch-mode camera captures render navy shadows (no ambient); judge visuals from the live Editor.

- 2026-11-14 v3 (current): the castle is assembled in Unity from grid blocks, no longer from Blender. Pipeline:
  - level/fortress/_gen.py writes site.txt, L-1..L4.txt and dressing.txt. It uses design coordinates cropped to the moat. Rooms are rectangles, walls come from rules, openings are listed. Furniture lives in _dress.py.
  - Then `python -I level/gridc.py fortress` must report 0 errors.
  - Unity menu Fortress/Grid/Build WIP Scene: fortress builds the WIP scene. Grid_fortress (the author's scene) was first built 2026-11-14; Check Support reported 0 floating.
  - Not done yet: the magic circle (the map ends at the moat); keyboard playtest of the castle; Grid_test was not rebuilt with the new wall and roof fixes (needs the author's OK).
- 2026-11-14 v4, after a multi-agent role review (author: "doesn't look like a fortress"; wants bots that navigate and a choice of escape or stealth):
  - Layout:
    - square plan with towers;
    - the keep is a freestanding 6×6 tower (L0..L5 plus a turret);
    - corner towers project 2 cells beyond the curtain;
    - CROP is now (1,1,49,39) with an outer bank as the finish;
    - P crenels (sill 1.2 m);
    - plain=1 and plain_solid give stone with no timber bands.
  - Gameplay layer:
    - bolts follow the author's v2.A design (hatch bolted from above, drain grate from inside, kitchen↔store from the store side, infirmary→cistern one-way);
    - crack C needs the pickaxe;
    - exits are Gate, Wall, Wicket and Drain;
    - 6 guards are defined in _guards.py → guards.txt;
    - navmesh plus GuardPatrol capsules; crouch on Ctrl/C;
    - dusk atmosphere (menu to switch back to the brighter evening).
  - The review's spec and critique live in the session scratchpad and are not in the repo. Deferred: guard vision, hearing and chase; round Blender drums; the CC0 guard model.

- 2026-11-14 v5, after the author's walk of v4:
  - The keep hall is double height: room key `tall=1`, a gallery on L1, the chandelier bottom at 3.7 m. The armory moved to the L2 gatehouse.
  - Wide gate `V` and cart passage `Y` (clear 3.7–4 m, open leaves, portcullis raised).
  - Bridge `_` over the moat; the road continues beyond the map (GroundTerrain).
  - The moat retaining wall is flush under a massif, and its inner corners are closed.
  - The tunnel crack became an arch (no more pickaxe lock).
  - Deck edges have beams.
  - The ladder snaps to its line with radius 0.28; its offset follows the thickest wall in the shaft.
  - The escape banner was removed.
  - Checks: an in-Editor capsule sweep of every ladder (scratchpad `ladcheck.cs.txt`) plus Support and Nav Report.

**Why (v4):** without bot movement and named exits, the stealth or escape choice can't be playtested.

**How to apply (v4):** keep the guard-graph rules (D6) and the stair "no side steps" connectivity when editing maps. Run Nav Report after any rebuild.

**Why:** the next sessions continue iterating this location (the author gives corrections right away).
**How to apply:** rebuild with the snippet in the doc §v2.6. After any geometry change, run fort_check3d.check(). Respect [[feedback-assets-not-models]] and [[feedback-no-plot-items-puzzles]]. The author expects lived-in, dense, directional spaces.

**Playtest feel (2026-11-15):** decorative wall pieces have no colliders (tags pillar/quoin/inner_corner/skirting/plinth/cornice/frame/hatch_frame via `Editor/DecorColliders.cs`, also on rebuild); wall props are triggers; the player slides off furniture/people (`PlayerWalker.SlideOffFurniture`). Camera = pull-in + "dollhouse" (author spec, 4th iteration, 2026-11-15): walls/ceilings behind pull the camera in, not closer than keepMin 1.8 m, never above the hero-room ceiling, lifted over floors below. If still blocked (inside a wall, underground, line of sight cut), `SeeThroughCamera` (auto-added by OrbitCamera) shows only the hero room: box = the hero room from level markup: FortElement.room is a map ZONE LETTER reused all over the castle, so the room is the connected set of Floor cells (FortElement.cell i,j,k) with the same letter, plus the same letter directly one storey up/down (hall gallery); cells ±1 m minus 0.2 wall, top = highest floor + 3 − 0.25 (axis raycasts only as fallback on stairs) — raycasts alone hit stairs/galleries and blacked out half the hall, everything from the inner faces outward dissolves by dither over wallPad 0.5 m, background solid dark, terrain hidden, NPCs outside the box not rendered; inside the box everything nearer than the hero (margin 0.15, band 0.2) is cut on the whole screen within his storey. Opaque kit materials are double-sided with `_ST_CAP`: backfaces = dark 50% checker (author: "flat walls/slits should be meshed"). Outdoors (no ceiling) no box, only the near cut. Shader Kits/Shaders/SeeThrough.hlsl (A/B/C globals), used by LitWorldUV/LitVertexColor/`Fortress/LitSeeThrough` (kit URP-Lit + moat Water.mat). Test renders from another camera: disable SeeThroughCamera first. Open: seam slits between door frames/pillars and walls (level geometry, gridc). The author rejected hiding the hero when the camera gets close.
