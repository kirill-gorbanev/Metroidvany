---
name: project-hdrp
description: "Metroidvany moved URP→HDRP on Unity 6.6 (2026-11-19); light scale EV9, Fortress shaders generated, scene auto-conversion on save"
metadata:
  node_type: memory
  type: project
  originSessionId: 1fac928e-b350-43b2-91b0-5962dc9b69bc
  modified: 2026-11-19T11:10:35.184Z
---

2026-11-19: MetroidvanyGame moved to Unity 6000.6.2f1 + HDRP 17.6 (URP removed; rollback ref `refs/backup/pre-hdrp`).

- Fixed exposure EV 9; builders keep "URP-scale" numbers (sun ~1.3, torch ~1). `FortRender` (Assets/Scripts/Rendering) converts: lights ×LightScale, emission/sky ×NitsScale. Lights < 60 on scene save = URP-scale and get converted (HdrpSetup sceneSaving hook).
- Atmosphere per scene = Volume "HDRP Atmosphere" built from RenderSettings ambient/fog (gradient sky, fog+volumetric, ACES, SSAO, contact shadows, SSR); colors taken as-is, not .linear (URP used them raw — first try with .linear was 4× too dark).
- Fortress/LitWorldUV|LitVertexColor = generated from HDRP/Lit by `tools/gen_hdrp_shaders.py`; edit `FortLitData.hlsl`, rerun after Unity upgrades. CreaseGrime = Custom Pass "Crease Grime".
- World-UV walls (MI_UnevenBrick/Plaster/Brick) DO use normal maps in the lit pass; only old URP DepthNormals skipped them. Dropping them made walls look flat (user noticed).
- Tonemapping None (URP had none; ACES crushed dusk shadows → flat relief). Stone/wood _NormalScale 1.6 (KitSetup Textured default).
- HDRP default profile had motion blur on — set to 0 (user wants the URP look, no blur).
- Material props via FortRender only (no _BaseMap/_BumpMap/_Cull names).
- Terrains (Grid_fortress/_wip, Grid_test/_wip; made by hand, not by code) kept an embedded URP Terrain/Lit material → ground invisible, collider still there. Fixed to HDRP DefaultHDTerrainMaterial. New terrains: check materialTemplate.
- Scene view black with lighting toggle off: editor light is invisible at fixed EV9 — keep Scene lighting on.

**Why:** user asked for HDRP graphics. **How to apply:** new builder code uses FortRender; regenerate shaders on Unity update. Related: [[project-metroidvany-fort]], [[feedback-grid-assembly-rules]].

2026-11-19 later: user rejected see-through walls («верни камеру без прозрачных стен»). Removed SeeThroughCamera/Setup/shader; OrbitCamera = plain 3rd-person spring arm (snaps in on occlusion, eases out). Don't reintroduce wall cutaways.
