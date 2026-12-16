---
name: project-hero-character
description: "Main player character spec — disabled man (one eye, no ear, one arm, no legs), burns and torture marks, swappable clothing, IK-driven not animation-driven"
metadata:
  node_type: memory
  type: project
  originSessionId: b784e873-d204-4f7f-aeb7-542f40f7236d
  modified: 2026-11-25T16:02:01.311Z
---

Author, 2026-11-18: the main playable character is made in Blender, in the same style as the Quaternius set (Universal Base Characters + Modular Outfits). He has one eye, no ear, one arm and no legs. The only control is his one hand. There will be few animations; motion comes from IK and interactivity. He needs a thorough rig.

Author's feedback on the first mock (Superhero_Male + peasant shirt, grey beard): "мужик не нравится — так просто". He must show **burns and marks of torture**, not look like a clean, plain man.

Author, 2026-11-18, after mock v2:
- Body: **emaciated**, not athletic.
- Hair: **not grey**.
- Face: the kind old-man features are wrong. Make them **harsher**.
- Mood: **"как побитая собака"** (like a beaten dog): hunched and wary. He must **evoke sympathy**, so the player thinks "I'll play as him".

**Clothing will change** over the game: ordinary clothes worn over the body, swapped. So the base body must be the bare damaged body, with outfits as separate meshes on the same skeleton (body hidden or masked under clothes).

**Why:** he is the main character and the prisoner of the fortress (see [[project-metroidvany-fort]]); movement is not walking (see [[project-player-disabled]]).

**Build (2026-11-18, author approved the direction "Да, делай"):**
- Script `blender/hero/build_hero.py` builds `hero.blend` in background Blender (`D:/AddData/blender.exe -b --factory-startup -P …`). Textures are baked in Cycles from rest-pose masks (attribute `rest`).
- Export: `MetroidvanyGame/Assets/Characters/Hero/Hero.fbx` + `Textures/`, Humanoid via CharacterImport.
- `check_hero.py` renders checks into `blender/hero/renders/`.
- Injured side is +X (character's left).
- Amputated bones (calves, feet, left forearm and hand, left fingers) stay in the skeleton without weights, so the Humanoid avatar still builds.
- Extra deform bone `eye_r`.
- Blender-only IK controls `CTRL_hand_r/elbow_r/look` sit under `root`, are non-deform and are not exported.
- Shape keys: Blink_R, Brow_Sad, Brow_Angry, Wince, Mouth_Frown, Breath_In. Brows share the brow keys.
- Skin has 5 zone materials (Head/Torso/ArmR/StumpArm/StumpLegs); an outfit hides zones by swapping a material.
- `fit_outfit()`:
  - thins clothes ×0.45;
  - cuts and caps them at the stumps;
  - pushes cloth out of the body by the neighbourhood-max offset — per-vertex push made the layers z-fight.
- **Stumps are collapsed, never cut:** `collapse_limbs` squeezes everything past the stump into a hemisphere, and the amputated bones' weights move to the stump bone.
  - Cutting plus caps failed again and again: torn boundary loops, holes_fill with sides=0 fills nothing, inset-dome spikes, open sleeves with backfaces culled in Unity.
  - Collapsing keeps the mesh closed, and cloth gets sewn ends for free.
  - The body keeps its full vert count.
- Seated pelvis height is 0.13 (lowest point about 0 above the floor).
- Hair is painted into the skin texture (the mesh cut looked jagged). The ear is crumpled into a nub, not cut out.

**Movement (author, 2026-11-18):** both modes.
- Usually **sitting**: he pulls himself along with the hand.
- He **lies down and crawls** prone on long stretches, under low passages, or when tired.
- Control is the **mouse**: the cursor is where the hand reaches; LMB grabs or braces; dragging back with LMB held pulls the body toward the hand.

**Unity (2026-11-18):**
- Code lives in `Scripts/Hero`:
  - `HeroBody` — procedural pose in LateUpdate, axis-agnostic world-space;
  - `HeroController` — mouse input, CharacterController, scripted input `scripted/scriptPoint/scriptHold/scriptToggleProne` for tests;
  - `HeroOutfit` — hides zones by material name `_Skin_<Zone>`;
  - `HeroCamera`.
- `Editor/HeroBuilder` (menu Fortress/Hero) builds `Characters/Hero/Hero.prefab` and `Scenes/HeroTest.unity`. `tools/unity/hero_set.py x z hold [t] [shot]` drives the hero in Play.
- Lessons:
  - Hero.fbx imports as **Generic**: Humanoid fails even with the unweighted leg bones kept.
  - Unity reorders submeshes, so zones are found by material name, never by index.
  - Model forward = Cross(right shoulder line, up), not head→eye_r (the eye is off-center: 21° error).
  - Reach lean must bend mostly at the hip (pelvis 60%) with feedback until the hand reaches; spine-only bending barely lowers the shoulder.
  - Pull uses mouse pixel delta along camera axes, not the world point under the cursor: the camera follows the body, which caused feedback jitter.
  - Pull direction and turning are measured from the body center, not the shoulder.

**Control spec (author, 2026-11-18):** Figma file U8JYlwwVIohg6eS472jbYr, node 1102:2 «Frame 5», read via TalkToFigma.
- Hand direction = cursor; joints have human-like degrees of freedom.
- Mirror the mouse at sufficient arm bend: drag toward you pulls the body, away pushes it, limited by the elbow-bend range.
- Lifting is done the same way, from the arm bend. The obstacle height limit relative to body size means he can't climb high ledges.
- His small size lets him crawl through gaps.
- Push: LMB + fast swipe on a movable object = physics impulse (mass matters, ma = N − g − F).
- Auto-grab: LMB within radius r of a ledge or protrusion snaps the hand to it. Input buffer and coyote time apply to grabs, not only platforming.
- Shoulder + head drag = LOCK: the object is hooked and moves with the crawling body without flying away.
- Light objects: grab with LMB. Release during a swipe = throw; a smooth release = place it; release at the head = carry it on the head (LOCK).
- Camera: RMB orbits around the body. A LMB click on the ground turns the character; he never rotates by himself.
- Author: never let the hand or body pass inside objects. Clip the shoulder→target vector by the surface plane (`ClipByPlanes`); lean backs off when the head or chest is blocked.
- **v4 (2026-11-18): blocks architecture** ([[feedback-mechanics-blocks]]).
  - `HeroController` is now only the core: blackboard + pipeline. Blocks live in `Scripts/Hero/Blocks`, run by `Order`, and are auto-added in Awake. Order: Input 0, Posture 10, Reach 20, Grip 30, Objects 38, Pull 40, AutoReach 50, Turn 60, Collide 70, Motor 80, Hook 85, Feed 90.
  - The monolith v3 is backed up in `tools/unity/HeroController_v3_monolith.cs.txt`.
  - Author answers: RMB = camera only; re-reach automatic; a mouse loop toggles "under/over" a surface; reverse grip (hand behind) = only move backward toward the hand.
  - Fixes: the elbow was always straight because lean held the arm at 95%. Now HeroFeed sets `elbowTarget` (0.85→0.55 as you pull) and lean has a deadband. Elbow pole flips up when the target is behind/under. Held objects are moved by direct position (`MovePosition` in Update barely moved them).
- v2/v3 history: MMB = lie/sit.
- **Spec doc:** `design/hero_arm_knowledge.md` (old `hero_control_proto.md` deleted 2026-11-25; in git before `f28ed03`).
- **SUPERSEDED 2026-11-25:** the new hero controller is built on **Unity physics** (Rigidbody + effector + joints + colliders + FixedUpdate) — see `design/prompt_fable_hero_controller.md`, `design/hero_arm_knowledge.md`, [[feedback-controller-absolute-rules]]. The «из позиций» notes below are history of the old `HeroProto`: keep its gestures, feel and thresholds, not its no-physics method.
- **Proto, «из позиций» (2026-11-18, author approved: «зафиксировали»).** Author rejected the simulation approach as «натужно»: think in positions, not physics. (Superseded — see line above.)
  - Files: `Scripts/Hero/Proto/HeroProto.cs` and `Editor/HeroProtoBuilder.cs` (menu Fortress/Hero/Build Proto Scene). Scene `Scenes/HeroProto.unity`: cubes only, no physics, no animation, flat floor.
  - Points: body B (shoulder = body center), hand H; L = a + b.
  - LMB = ray on the floor plane, clamped to reach → the hand is planted. Green line = the body's travel along B→H, from arm extended to arm bent; it is never longer than C = a + b − bend.
  - Along the line on screen: toward you = body to the hand, away = back. Pixels map 1:1 to the line's screen length.
  - The sideways component = turn in place («лопасти вертолёта»): the body rotates around its center and the hand and line orbit it, together with along-motion, without jerks. One stroke can go further than C.
  - Forward/back: travelling face-first uses full gesture (`forwardSpeed` 1), backwards 0.45 (`backSpeed`), blended by the angle between travel and the body's facing. A white arrow shows the facing.
  - «Лицо там, где рука»: reach is a sector in front of the facing, not a full circle (`sectorLeft` 70° across the chest, `sectorRight` 110° to the arm side). The cursor and clicks clamp to the sector edge, and the sector turns with the body.
  - Camera is its own block, `Proto/ProtoOrbitCamera`: RMB drag orbits around the body (yaw/pitch), the wheel zooms, it follows the body smoothly but not its yaw (`followBodyYaw` is off). While RMB is held, the hand and gesture freeze (`ProtoOrbitCamera.Orbiting`).
  - Author fixed («ЗАФИКСИРОВАЛИ»):
    - LMB sideways = turn in place, mouse right = turn right. Approved state: `deg = −sidePx`, with the camera BEHIND the body. Never change the sign.
    - The gesture is decomposed LOCALLY (screen = camera behind = body): `along = −md.y` (drag down = toward the hand), `sidePx = md.x`. This equals the old trajectory-relative split when the hand is ahead. The old split rotated with the on-screen line, so turning «went wrong» once the hand was at the side and the author couldn't maneuver.
    - Root cause of the «reverted turn» complaints: when the course was built the body started at yaw −90 while the camera stayed at yaw 0. A misaligned camera makes the turn look inverted. Fix the camera, not the sign; I wrongly flipped the sign twice and angered the author.
    - Turn zone `turnZone` = 180° (±90° from the face) per grip. Movement fades past 100° (`moveAllAround` false); the author did NOT want movement at 360°.
    - `turnSensitivity` 0.4 with smoothing;
    - camera yaw follows the body turn; RMB + vertical mouse = camera pitch.
  - Obstacle course (2026-11-18), no physics:
    - the body is a circle r 0.2 against rectangles from the bounds of the cubes under `obstaclesRoot`; it stops at the last free point on its line;
    - the hand is pushed out of obstacles;
    - the course: corridor → right turn → 3-pillar slalom → 0.55 m gap → finish pad;
    - hints are hidden (`showHints` false).
  - Author asked «не мешай» while testing: don't toggle Play or rebuild during their test; edit code only and compile outside Unity.
  - **Shoulder at the side (author fixed, 2026-11-18):** `shoulderSide` 0.2 m to the right of the face (model `upperarm_r` ≈ 0.21), rotates with the body; the travel line runs through shoulder→hand, body = shoulder − offset. Turn stops if |S−H| leaves [dMin, L]; the body is never placed into a wall (slide from the real body position, depenetrate if stuck). Recorded in `design/hero_control_proto.md`.
  - Author: "читай md" means read it, not write to it — write into the md only when they say «зафиксировали».
  - Values set during Play revert on exit; write scene values outside Play. Game view Gizmos also reset.
  - **Surface Y (author fixed, 2026-11-18):** "a point on the surface, and the whole algorithm stays" — XZ logic unchanged; cursor ray hits relief triangles (`surfaceRoot` «Рельеф (Y)», not under obstaclesRoot) or floor; `Height(x,z)` = top surface under the point; body/shoulder/hand/elbow y follow it. No climb limit yet. Recorded in the md.
  - **Git (2026-11-18):** repo at `D:\Metroidvany` (local, no remote), `.gitignore` drops Unity Library/Temp/Logs, assets_ext, renders, export, *.blend. Tag `proto-surfaceY` = rollback point for the fixed proto logic (noted in the md). Commit only when the author asks. When the author says «зафиксировали / все зафиксируем» → write the md AND commit + annotated tag. Tag `proto-levels` (commit 092ba08) = thresholds/levels/auto-avoid/arena 2, all fixed by the author and recorded in the md.
  - **Arena 2** `Scenes/HeroArena2.unity` (menu Fortress/Hero/Build Arena 2, `Editor/HeroArenaBuilder.cs`): three heights — upper 1.8 (stairs + gallery + bridge over the main path), main 0.6, tunnel 0 (main raised because the surface logic has an infinite floor at y 0, no pits below). Railing posts are obstacles (crawl between them), rails are decor. Climb threshold (2026-11-18, not yet fixed by author): `LevelHeight(p, fromY, up)` = ray down from fromY+up (things above don't lift him); if the nearest face ABOVE that start faces up → inside a solid → TooHigh = wall (Blocked + ContactNormal slide along it). `maxStep` 0.4 body, `handUp` 0.5 hand; down any depth. Script-tested: stairs up, gallery side stops, under bridge stays 0.6, tunnel 0→0.6. Joints: elbow rests only on own-level surface (else hangs mid shoulder–hand), hand keeps last y over a too-high ledge. **Author principle: "input always works, cut after input"** — up close to a ledge the hand still grips (`HandAtLedge`: last reachable point on shoulder→cursor), the forbidden move (climb) isn't executed by Blocked, allowed ones (back off, turn) pass; nearEnd uses min(dMin, current dist) so gripping close doesn't jerk the body back. Thin walls: `HandAtLedge` marches shoulder→target in 2 cm steps and stops before the first wall rect (gap 3 cm) or too-high ledge (PushOut used to push the hand to the FAR side of a thin wall). Shoulder is a 5 cm circle: `ShoulderBlocked` in Blocked + ContactNormal; turn in place stops if the shoulder would enter a wall. Input zone: the cursor-below-body problem (ray hits floor behind → 180°) is open. Tried `inputShift` (cursor +0.25 screen height) — author rejected («так тоже не подходит»), reverted to 0 (field kept). Offered alternatives: screen direction+distance from the body mapped into the sector, or a joystick box under the body — author chose "as before" for now. Stuck-in-corner (railing post + stairs base): read live state with the author's Play left running — that works well. Author's fix: **auto-avoid by anti-vector** (`Repulsion`: walls/posts/too-high ledges/shoulder walls push within `avoidMargin` 0.12, `avoidGain` 1; steered move goes through the Slide+RebuildLine branch). Body now rounds the post with 7 cm clearance. Arena slot between stairs and «Обход 1» widened 0.4 → 0.8 m («Обход 1» now x 4.3–6.4); body passes north from the corner. Keep passages ≥ 0.8 m (body 0.4 + shoulder + avoid margin). **Arm can't pass through own body** (`armKeepOut` 0.15 from body center): HandAtLedge rotates the direction toward the face to the limit keeping length (shortening along the ray made the hand jump to the chest) — cross-chest limit ≈ 41° at any reach; turn in place stops when the arm would go deeper into the body (outward always allowed). **Lower threshold** (author): `maxDrop` 0.4 body (Climbable false below groundY − maxDrop → edge acts as a wall), `handDown` 0.5 hand (`HandOk`). Gallery/bridge edges and tunnel pits are now edges; stairs down still work. Prefab cube materials were scene-embedded → magenta in other scenes; arena builder repaints them.
  - **Moving elements (2026-11-18, not yet fixed):** block `Proto/ProtoMover` (offset ping-pong with wait, continuous `spinSpeed`, stepped `spinStep`; `Delta` matrix + `StepId`, order −100). HeroProto: mover meshes kept in mover-local space, rays transformed (unnormalized dir keeps t); `Carry()` at start of Update moves body (pos, level, yaw) with `rideMover` and grip hand/line with `handMover`; different supports → rebuild line, release grip if > L or hand outside handUp/handDown. Platforms sit 1 cm above the floor so the hero stands ON them. **Arena 3** `Scenes/HeroArena3.unity` (menu Build Arena 3): lift 0.6↔1.8 flush with the gallery (a 10 cm gap = drop edge, can't step off), turntable 25°/s, two shuttles over a 4 m chasm, rotating bridge 90° steps with 4 s stops (continuous spin was too fast to board). All script-tested.
  - **Arena 4** (2026-11-19, location only — author: «не делай механику, итерационно, локация вначале»): `Scenes/HeroArena4.unity`, menu Build Arena 4. Carousels 30/60/120 °/s with center pole + 4 rim handles (decor on the mover, future grips); ramps to a 1.8 ledge: 30° and 45° both rails, 60° rail right (arm side), 60° rail left, 60° no rails; stairs back. Next mechanics (one by one, later): falling off a fast carousel, hand grip to not fall on a hard turn, climbing steep slopes only by holding the railing.
  - **Climbing / вскарабкивание (2026-11-19, first full run of [[feedback-mechanic-pipeline]], NOT yet fixed by author):**
    - Infra: `Proto/ProtoWatch` (sentinels), `Proto/ProtoBot` (drives the same input as the mouse; fuzz/route; trap probe), `Editor/HeroSim` (manual-tick sim in Play: `Fuzz`, `Stand`, `Arena5`, `Feel5`). HeroProto got `Tick(dt)`, `driver` input, `ManualTick`, Diag* accessors.
    - In sim, the first execute_code after entering Play returns null (domain reload); just call again. The scene can silently become a different one after a recompile → always OpenScene before Play. Long sims (>~60 s of ticks per call) time out MCP while Unity keeps working.
    - Mechanic is a partial class block `Proto/HeroProto.Climb.cs`: steep > 35° (exit 32°) → slide after a 0.2 s window; hand on steep non-hold slips 6 cm and lets go; `ProtoHold` (rails, carousel poles/handles) snap by cursor ray, reach by 3D; a ledge up to `climbUp` 0.8 is grabbable only if it is solid below (not a roof) and in 3D reach; at the edge, pull lifts the body (`climbPerPx` 0.0012); once lifted enough, it mantles automatically; releasing before the crest drops it back.
    - Author after walking it (2026-11-19): «в целом да», but rails felt bad. My first fix (screen-pixel radius 70 px, only reachable points near the cursor) made it WORSE: it dropped the old fallback "nearest reachable point of the same rail". Now: hover near ANY part of a rail (even out of reach) → hand takes the nearest reachable point. Radius `holdSnapScreen` 0.15 of screen height on slopes/no-floor, `holdSnapScreenFloor` 0.06 over good flat floor (a big radius everywhere stole floor grips near rails on the deck). Lesson: when enlarging an input radius, keep "snap to nearest valid point" semantics.
    - **Fixed by author 2026-11-19** → md + commit 290cb71 + tag `proto-climb` (also covers movers, arenas 3–5, sentinels/bot).
    - **Arena 6** `Scenes/HeroArena6.unity` (menu Build Arena 6), built after the fix. Obstacle course in 3 rows (snake), 13 signed legs.
      - Row A: slalom, steps, ledges 0.3 and 0.5, tunnel.
      - Row B: ledge 0.7, 45° rail-right slope to a 1.8 deck, narrow railed bridge, 60° no-rail descent.
      - Row C: chasm shuttle, turntable with pole, lift to a 1.8 balcony, stairs, finish.
      - `HeroSim.Course6(perLeg)`.
      - Found by it: the cursor ray hit the tunnel roof or the bridge above, so the hand landed 0.5 m toward the camera. `FloorPoint` now passes through overhead surfaces that have own-level floor beneath. Not yet fixed by the author.
      - The bot is weak at turning 90°+ and overshoots, so a failed leg often means the bot, not the course. Verify legs from a correct start pose.
    - Game-designer feel goals were met, except hand slip: 12 cm, target 5–10.
    - **Arena 5** `Scenes/HeroArena5.unity` (menu Build Arena 5): 11 signed stands. All 11 behave as designed in `HeroSim.Arena5`; the left-rail 60° is flaky (bot needs 44–115 gestures).
    - Seam bugs found by the bot and fixed:
      - arm through body when sliding (old bug);
      - body snapped onto the line on a cross-chest grip (old bug);
      - tunnel trap: climbUp hid the floor under the roof, now two-stage `HandHit`;
      - crest jump;
      - reach shrinking with height (`ArmReachStep`);
      - mover raycast cost (per-part bounds).
    - Open: on the 120°/s carousel, a hand holding the static floor overstretches for a frame before release (next mechanic); one 16 cm jump near a shuttle edge; free hand lerp can cut a wall corner.
  - Model experiment (2026-11-18): `Proto/ProtoHeroModel` drives `HeroBody` from proto points (menu «Proto: модель вместо кубиков» / «обратно к кубикам»). It worked, but the camera behind shows only the back, no face — author went back to cubes with hints and Game Gizmos ON. Model arm 0.49 vs proto L 0.62 → heavy lean.
  - Next: carry the proto rules into the hero.
  - Verified by script: carry, head LOCK, push impulse, climb 40 cm yes / 60 cm no, hand clipping, click-turn.
  - The shoulder hook was not tested.
  - The editor in the background runs about 3 fps, so scripted swipes are slow: lower `swipeSpeed` when testing.
  - `HeroBuilder` rebuilds HeroTest in place when the scene is open (saving over an open scene silently fails).
  - Unity `??` on GetComponent doesn't work.

**How to apply:** show a reference or concept before modeling. Keep the Quaternius 65-bone skeleton so outfits and the rig stack ([[project-physics-rig]]) fit. Mock work is in the session scratchpad `hero/concept.py`, built by background `D:/AddData/blender.exe -b`.
