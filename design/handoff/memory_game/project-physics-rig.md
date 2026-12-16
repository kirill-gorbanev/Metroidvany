---
name: project-physics-rig
description: "Key mechanic since 2026-11-14 — Euphoria-like physics rig for people, animals, animated objects; stool, humans v2 (ragdoll) and v3 P1 (animation + reaction on top, bench page «v3: отклик»), environment interaction, lessons"
metadata:
  node_type: memory
  type: project
  originSessionId: b490ffc7-9ce2-42aa-8eb1-c835c5155e3c
  modified: 2026-11-15T09:47:44.455Z
---

**ABANDONED (author, 2026-11-25): «мы от него отказались — работал криво».** Don't use `Assets/Scripts/Rig/` as a base or reference for the hero controller.

On 2026-11-14 the author made this the key mechanic. They want the functionality of "Euphoria (GTA 4)", not that exact mechanic: an advanced physics rig with fine physical interactions. It must work for people and animals, and also for animated objects, e.g. a stool rig that walks on its 4 legs. The author wants **test situations** they can launch and watch. After the rig: location work, then mechanics, plot and branches.

**Characters**
- The author OK'd the Quaternius set: Universal Base Characters, Modular Character Outfits – Fantasy, UAL 1/2. All CC0, Humanoid rig.
- The author worried they look "very lowpoly". The real ones are about 13k tris and smooth.
- Proposed check: drop one free character into the hall before committing. Downloads need the author's explicit OK.
- **Animals rejected:**
  - Quaternius 2021 animals: rejected outright.
  - ithappy Animals FREE: cartoony.
  - Styloo: flat lowpoly, $3, no horse.
  - Decide animals at stage 3: a paid stylized pack or Sketchfab picks.

**Stage 1 built (2026-11-14), all 7 situations verified in Play**
- Code:
  - `Assets/Scripts/Rig/`: RigMuscle (ConfigurableJoint slerp drive to a target), RigBody (tone, hits/stun, recovery), RigPart, LegGait (generic N-leg gait), RigWander, RigDraw (GL debug lines).
  - `Assets/Scripts/Rig/Tests/`: RigTestBench (keys 1–7, mouse poke/drag, B ball, T slow-mo, G lines, Tab possess), BenchCamera.
  - `Assets/Editor/RigBuilder.cs`, menu Fortress/Rig/Build Living Stool + Test Scene. It builds in an additive temp scene.
- Output: `Assets/Rig/Prefabs/LivingStool.prefab`, `Assets/Scenes/RigTests.unity`.
- The kit Stool is already separate parts: seat, 4 legs, 2 low stretchers. The stretchers are dropped. No Blender needed.

**Lessons from tuning**
- Upright/righting torque must be scaled by whole-body tilt inertia (mass × h²). Acceleration mode on the light seat gave ~0.08 N·m and the stool fell.
- Upright assist is driven by tone ("life"), not by foot contact. Contact has a 0.18 s memory.
- Rigid legs can't shorten:
  - lift comes from leg angle (≤50°, joint 55°) with an outward swing;
  - the swing must end at landAt, not "where the foot reached", or the stance spreads and the body sinks;
  - pick the landing on a higher step ahead when it is reachable.
- Ball volley pauses while the target is down. Wander re-goals after 1.5 s stuck. Default mouse poke is 6 N·s.

**Unity via MCP**
- Never enter Play while compiling. That crashed Unity at 22:39: Mono "forced synchronous recompile" during play reload.
- The unfocused editor freezes Play at frame 2 unless `Application.runInBackground = true`. The bench sets it.
- After a Unity restart the author must press Connect in Window → MCP for Unity.

**Living-object requirement (author, 2026-11-15)**
- The rig must animate objects with 4, 3 or 2 legs, and also **flexible figures**: chains and soft shapes such as a book, a rope, a cloth or a sack.
- The game is high-narrative: living objects "speak" through body language.
- So body-language patterns must be **abundant**: a large library of gestures and moods (nod, shake, bow, cower, perk up, tremble, sulk, beckon, recoil, sigh, celebrate…) usable by any rig.
- Design LegGait and the muscles so N legs plus a spine/chain rig share the same pattern layer.

**People (2026-11-15)**
- Downloaded the free Standard packs to `assets_ext/dl` (UAL1/2, Universal Base Characters, Outfits) via `scratchpad/itchdl.py`. itch.io free flow: `/download_url` → download page; the file POST carries no key and relies on the cookie.
- In Unity: `Assets/Characters/Quaternius/{Anim,Base,Hair,Outfits}`. CharacterImport.cs sets Humanoid, except Hair and Parts, which are Generic.
- Free outfits (peasant, ranger) have **no head**. CharacterAssembler.cs cuts the head from the Superhero body by Head/neck_01 weights and binds it, plus eyes, brows and hair, to the outfit bones by name.
- Output in `Assets/Characters/Assembled`: Peasant_Bearded, Ranger_Male, Ranger_Female. They look right.
- Female_Peasant avatar auto-mapping failed.
- UAL clips: Hit_Chest/Head/Knockback, Death01, LayToIdle (get-up), Push_Loop, Walk_Carry_Loop, ClimbUp_1m, idles with torch, lantern or folded arms…

**Stage 2 built (2026-11-15), humans, 6 situations verified in Play (bench page «люди», keys `,` `.`)**
- Code: `Scripts/Rig/Human/HumanPuppet.cs` (states Active/Stagger/Fallen/GettingUp), `HumanDriver.cs` (ghost CharacterController and Speed blend), `RigLayers.cs`.
- Editor: `Editor/RigHumanBuilder.cs`, menu Fortress/Rig/Build Humans. It builds the ghost (Animator + Human.controller + CC) and the visible body: 13 rigidbodies, about 70 kg, ConfigurableJoints, muscles that follow the ghost bones.
- Output: `Assets/Rig/Prefabs/Human_{Peasant_Bearded,Ranger_Male,Ranger_Female}.prefab`.
- RigMuscle now works relative to `connectedBody` and can follow a target bone (`follow`/`followRef`).

**Key lessons**
- Pin the ghost per body with ForceMode.Acceleration. Force on the light pelvis scaled by whole-body mass was numerically unstable (jitter of 4–9 rad/s).
- In stagger: no position pin, only a brake toward ghost velocity. The ghost steps toward the capture point (com + v·0.3), max 2.2 m/s, fading over 1 s. Otherwise the ghost and the body chase each other across the arena.
- Collision hits: dv = relVel × m_other/(m_other + m_body). Re-apply the shove to the body (the pin absorbs it). fallHitObject 1.5, fallHitHead 1.0.
- Trip: the ghost ignores obstacles it "doesn't see". A foot more than 0.3 m behind its ghost bone while barely moving, with the pelvis moving → stagger with no brake.
- Layers 8 RigGhost and 9 RigBody: the ghost collides only with the static world. Otherwise barrels hit the invisible ghost, and the ghost climbs onto stools.
- Results:
  - push 0.35 → sways;
  - 1.0–1.8 → steps about 0.7 m and recovers;
  - 3.6 → falls with arms out, gets up in about 3 s;
  - ledge: falls off and gets up below.
- **Known:** occasional stumble when turning at a waypoint; the getting-up animation is from the back only (no roll from face-down).


**Stage 2b (2026-11-15): environment interaction, bench page «окружение» (8 situations)**
- New code: `Human/HumanGhostIK.cs` (on the ghost model: foot IK on steps with smoothed pelvis, step clearance, hand goals, look-at, seat height, forward lean), `Human/HumanInteract.cs` (pick up / carry / put down, push with effort limit, sit/stand via `RigSeat`, hand-out reflex at doors, E-key `Use()`), `RigSeat.cs`, `Tests/RigTrace.cs` (per-step trace, Dump to file).
- Human.controller: IK pass on layer 0, layer «Carry» (arms mask, Walk_Carry_Loop), states Sitting_*, PickUp_Table, Interact, Idle_Rail_*, Chest_Open, ClimbUp_1m…
- Scene: menu Fortress/Rig/Update Test Scene adds kit props (stairs, platform, door wall, door, bench, table, apple crate, metal crate) and an edit-mode showcase «Люди (витрина)» (hidden in Play). Panel buttons for pages/tests; last test remembered (PlayerPrefs).
- **Bugs that had silently broken the humans since stage 2:**
  - `Clip()` picked `__preview__…` clips (non-looping) → walk froze on the last frame and the body slid. Skip `__preview__`.
  - Quaternius models face −Z of their root → people walked backwards. Ghost = root (CC + HumanDriver) + child «Модель» rotated 180° (Animator + HumanGhostIK there).
  - Walk_Loop natural speed ≈ 0.95 m/s (measured from foot stance) → walkSpeed 1.0, blend threshold 0.95.
  - Avatar «Hips» bone ≠ pelvis here (≈1 m off): use the `pelvis` bone by name.
- Lessons:
  - Swing foot under body weight sticks to the floor → in swing (from animation foot height) the foot collider gets a slick material and a 3× pin with full gravity comp.
  - Trips: only when foot/calf touches a steep face against the walk (`RigPart.SteepTime`), lags ≥0.2 m behind, held ≥0.06 s, target not below the foot (descent lag isn't a trip).
  - Collision "hits" count only the other object's approach velocity (walking into a crate is not being hit).
  - PhysX static friction is "sticky" (~2–4× nominal) → pushing uses a feedback effort (≤650 N) at COM height, body collisions with the pushed item ignored; bench crates use their kit BoxCollider + μ 0.2 material.
  - Humanoid foot IK moves the body after OnAnimatorIK → never feed the final pose back (seat height from the clip measurement: pelvis 0.55 above root, 0.15 behind).
  - Placing on a table: lift → move over → lower; lean forward when the target is beyond arm reach.
- The author watches Play themselves: don't restart Play / switch tests while they are in it.


**v3 direction (2026-11-15, author):** "Euphoria = reactions ON TOP of animation, not full physics". v2 was wooden because the visible body is always the ragdoll. Author likes: thrown objects → stepping back, reactions. v2 snapshot: `D:\Metroidvanyersions
ig_v2_okruzhenie_2026-11-15.zip`. Design doc: `D:\Metroidvany\docs
ig_v3_reactions_math.md` (layers L0–L4, decisions, phases P1–P4).
- Core done + verified numerically: `Scripts/Rig/React/ArticulatedResponse.cs`: joint-space mass matrix M from 13 inertia tensors (42 dof), Δq̇ = M⁻¹Jᵀp, effective inverse mass, stance-foot projection, muscle-tone impedance M + h·D + h²·K.
- Decided: visible = animation (Animator Normal); Animation Rigging 1.4.1 for IK; own Burst AnimationScriptPlayable for reaction offsets; own contact solver via effective mass; capture point balance; ragdoll only for falls; body-language channels + Laban effort → second-order dynamics; XPBD + shape matching for flexible objects; Burst, not a Rust DLL (Editor can't unload native DLLs).

**v3 P1 «Живой человек» built (2026-11-15), verified in Play, bench page «v3: отклик» (tests 21–27)**
- Code `Scripts/Rig/V3/`: `HumanMotor` (root: CC on layer 11 RigMover, input/AI → velocity at 25 m/s², instant capsule yaw, step down, `Block(n)` for heavy items, decaying `AddKnock`, NPC avoidance + sidestep), `HumanAnimate` (model: Speed from real velocity, body yaw via 2nd-order spring f2.4 ζ0.8, lean from filtered accel on spine_01, procedural stagger steps via `HumanGhostIK.overridePos`), `HumanReaction` (13 probes on layer 10 RigProbe, ArticulatedResponse, mode δq with K=ω²M, contacts with items and other humans, capture-point balance → sway or knock). `React/SecondOrder.cs`; `Human/IHumanMotion` (HumanGhostIK now takes HumanDriver or HumanMotor). Bench: `Tests/RigTestBenchV3.cs` (partial). Editor: `RigHumanV3Builder` menu Fortress/Rig/Build Humans v3 → `Assets/Rig/Prefabs/HumanV3_*.prefab`, wires bench if RigTests is open. Snapshots: `D:/Metroidvany/versions/rig_v3_P1_before_2026-11-15.zip`, `rig_v3_P1_2026-11-15.zip` (v2: `rig_v2_okruzhenie_2026-11-15.zip`; the v2 path in the line above is garbled). Design doc: `D:/Metroidvany/docs/rig_v3_reactions_math.md`, brief `docs/prompt_rig_v3_P1.md`. Tools: `tools/unity/v3run.py`, `burst.py`, `strip.py`, `drive.py`, `cs.py`.
- Numbers: chest push 15/30/50/75/100 N·s → COM 0.2/0.41/0.67/1.03/1.15 m/s; 30 → joints ~9°, sway ~4°, no step; 75 → 0.58 m back in 3 steps. Ball 1.6 kg 12 m/s → 15–20 N·s (ball momentum change = λ, checked). Barrel 14 kg 5–7 m/s → 40–80 N·s → steps. Stairs: capsule speed exactly 1.25 the whole way. 150 kg crate moves 2 cm, human stops; 15 kg crate rides ahead. 0 console errors; editor ~270–310 fps with 6 humans.
- Tuning that worked: modeHz 1.6, ζ 0.5, gain 1.8 (2.2 Hz was invisible: 2°); joint tone chest 1.2, thigh 1.5, calf 1.2, arms 0.08–0.15; sway 0.8 Hz ×1.5; knockDecay 0.45, stepGain 1.5, stepLead 0.3, stepTrigger 0.14 (0.08 = shuffling); lean 0.25 pitch / 0.12 roll (12° roll on walk turns looked drunk).
- **Lessons:** Avatar Hips = bone `root` (y=0), pelvis is unmapped → apply root offsets to `root` (rewritten every frame), never accumulate on unmapped bones. Supported stance foot has w≈0 → never use supported w when the body walks INTO something (150 kg crate flew at 5 m/s, human–human 160 N·s): use free `InvEffMass`, e=0, cap λ. New swings only while knocked, or a walking NPC steps forever. Light-item carry must be capped at capsule speed (swing foot kicks to 2.6 m/s). Head-on NPC capsules deadlock → avoidance. UAL has no back/strafe clips → stagger feet are procedural. MCP bursts (Shot 1600×900 + codedom per call + slow-mo) drop the editor to 3–4 fps — the author noticed; keep bursts short, never while they watch. No PIL — `tools/unity/strip.py` glues frames via Unity.
- Not done (P1b+): falling/ragdoll + LayToIdle; Burst and Animation Rigging not needed yet (plain C#, humanoid IK); arms penetrate walls; hit-reaction clips unused.

**Author feedback after v3 P1 (2026-11-15):** animations and transitions between them are bad, and so is the speed; the stool must not walk on straight legs — legs must bend. "Develop what exists" toward a cool NPC controller; the player is disabled ([[project-player-disabled]]). Diagnosis: free UAL Standard has only forward Walk/Jog/Sprint + Idle (no starts/stops, turns, strafes, back) — full UAL (same rig, CC0, 8-direction locomotion) is a paid/supporter tier, needs the author's yes; walkSpeed 1.25 sits between Walk 0.95 and Jog 3.2 thresholds (mixed gait); accel 25 m/s² + Speed damping 0.04 s pops idle↔walk. NPCs should be animation-driven (root motion / later motion matching), not the instant capsule.

**Mixamo clips (2026-11-15, author's OK, author's Adobe login in the built-in browser):** 21 clips in `Assets/Characters/Mixamo/Anim/` (FBX for Unity, without skin, X Bot, 30 fps): Walk 1.51 m/s, Walk_Start/Stop, Walk_Back 0.52, Walk_Strafe_Left/Right 1.65, Walk_Turn_180, Walk_Turn_Left, Idle_Breathing, Idle_WeightShift, Turn_Left_90/Right_90 (~100°/s), Turn_Left_180, Stairs_Up 0.36/Down 0.49, Hit_Front/Back/Left/Right (move ~1 m away from the hit), Hit_Shoved_Spin (clipped while walking), Run 4.58. `CharacterImport` handles `/Mixamo/`: clip named after the file, root motion XZ, rotation baked except "turn", Y baked, loop unless start/stop/turn/hit. All valid Humanoid, retarget onto Quaternius people fine (`renders/rig/mixamo_poses.png`). Originals: `C:\Users\Kirill\Downloads\Новая папка (2)\X Bot@*.fbx`. Download flow: the browser saves into that folder, sometimes waits for the author's Save confirmation (.tmp in Downloads); dialog «Download» ref changes each time → `find "Download"` after opening; settings persist. Not yet: Shove Reaction (standing), run start/stop, carry, injured/disabled walks.

**NPC controller on Mixamo clips (2026-11-15), prefabs `HumanNPC_*`, bench v3 page uses them (player test keeps `HumanV3_*`)**
- `V3/HumanNPC.cs` (on model): animation leads (root motion), capsule follows via `HumanMotor.MoveRoot` (`motor.rootMotion`). Modes: Idle → Turn in place (90°/180° clips, rotation warped to exact angle) → Start (Walk_Start from 0.35 s, ×1.3) → Walk (Locomotion 2D blend VelX/VelZ, steering ≤110°/s + `SteerAround`) → Stop (Walk_Stop warped to land on target, 1.13 m) ; Walk_Turn_180 on the way; blocked by human → Sidestep (strafe blend), by heavy → Blocked; hit → clip. Controller `Assets/Rig/Anim/HumanNPC.controller` built by `RigHumanV3Builder.BuildNpcController` (mirror states for right 180 turns). `tempo` 0.9 ±7%.
- Hits: `HumanReaction.Balance` sends full COM dv to `motor.Knocked` when rootMotion; ≥0.45 m/s → Hit clip whose real path (clip.averageSpeed, body frame) is closest to the push, path rotated exactly onto the push and scaled by |dv|/0.9. 15/30 N·s → sway only; 50 → ~1 m; 100 → ~2.3 m. Stop lands within ~7 cm. Stairs fine with Walk + foot IK.
- **Lessons:** Mixamo clips need import «Root Rotation based upon Body Orientation» (keepOriginalOrientation=false) — several clips have the whole character yawed (hits 56°, back −43°, strafes ±54°); with Original the body played turned; rotationOffset made it worse. Then Mixamo bodies face model +Z → NPC model NOT rotated 180° (UAL/player still is); root delta converted model→capsule frame anyway. Blend-tree points = clip.averageSpeed (strafes go diagonally). `SampleAnimation` in edit mode ignores these import options — verify in Play. Rebuilding an AnimatorController then saving prefabs left stale null refs in memory → `SaveAssets` + reimport controller before building prefabs, reimport prefabs after. Walking into heavy: per-step foot impulses pushed 150 kg crate → bodyDriven contact: first bump full, then ≤ `pushForce` 300 N·dt. Probe `fps` from smoothDeltaTime reads ~2 under MCP polling — measure frameCount over idle seconds (real ~200 fps with 6 NPCs).

**Fortress guards → NPC (2026-11-15, author: «фиксируем прогресс; скорость низкая — нужны настройки по движению и бегу; в замке NPC вместо сфер»)**
- `HumanNPC`: `walkSpeed`/`runSpeed` (m/s; clip tempo 0.75–1.45 / 0.75–1.3, walk↔run blend by VelZ; slows to walk 3.2 m before a stop), `run` flag (tested 4.4 m/s), `SetPath(steer, final, remaining)` for navmesh, `face` (turn to look dir on post), `Sleep(center, along, top)` (Mixamo «Laying Idle» = `Sleep_Laying.fbx`, state Sleep; foot IK off — it lifted the lying body 0.3 m; placed by head bone: mesh bottom = head −0.22, head 0.74 from body centre toward pillow at −bedAlong).
- `GuardPatrol` (Scripts/Guards): with a HumanNPC the NavMeshAgent only plans (updatePosition/Rotation=false, nextPosition synced) — npc walks to `steeringTarget`, stops by remaining distance; pass-through waypoints (no wait/look) are taken without stopping; doors still opened by GuardPatrol.
- `Editor/RigGuardNpc.cs`: Convert(placeholder) + menu Fortress/Guards/Replace placeholders with NPC (open scene); `GridSceneBuilder.CreateGuards` calls it (rebuilds keep NPCs). Roles: jailer → Peasant, patrol → Ranger_Male, watch/archer → Ranger_Female. Grid_fortress saved with 6 NPC guards (G1,G3,G5,G6 patrol; G2,G4 sleep). Snapshots `versions/fortress_guards_before_npc_…zip`, `fortress_guards_npc_2026-11-15.zip`.
- Sitting posts done (same day): Mixamo `Sit_Down` (body back 0.34 m, clip chair ≈0.47 m), `Sit_Idle`, `Sit_Up` (+0.34 m). `HumanNPC.SitOn(seat, face)` → turn back to seat → Sit_Down with capsule off (`HumanMotor.Move` moves transform when CC disabled), path warped onto seat, `HumanGhostIK.bodyLift` = seatTop − 0.47 → Sit_Idle; `StandUp()` → Sit_Up → `Place` re-enables CC. `GuardPoint.hasSeat/seatPos/seatFace` filled by `RigGuardNpc.BindSeats` (menu Fortress/Guards/Bind post seats; also in Convert): nearest Chair/Stool/post mesh, seat top & centre from mesh vertices (edit mode reads non-readable meshes), face = away from backrest (Chair_1 backrest at local −z) or post look for stools. Posts: G3 hall chair, G1 jail chair (chair faces E though look=S — sits by chair), G5 watch stool 0.59 m. Verified: G3/G5 sit, wait, stand, continue; hip joints 9 cm above seat.
- Author playtest fixes (same day): sleepers floated with feet up — Mixamo «Laying Idle» is shot on an inclined bed (feet ~0.2 m above head): level the body by rotating the root about the head (FromToRotation head→feet to horizontal), then back (min(chest, hips) − 0.12) to mattress − 0.04 (bed collider top is above the visible blanket). Stand-up put G5 ON the stool — Sit_Up path warped back to the sit-from point and the capsule re-enabled only where `CheckCapsule` is clear. Wall lanterns (box 1.3 m out from the wall, bottom 1.17 m) blocked the player on stairs → `LightToggle.Awake` makes light colliders >0.9 m above floor triggers (E finds interactables with QueryTriggerInteraction.Collide). Player is now a human: `WalkerBody` (Ranger_Male + HumanNPC.controller, VelX/VelZ from capsule motion, yaw from PlayerWalker.body, anim speed ×v/4.58 above run) via `RigPlayerBody` (menu + GridSceneBuilder.CreatePlayer). No crouch/ladder/swim poses yet. Don't restart Play while the author playtests — I did once by mistake.
- Not yet: chase/vision (run unused by AI), pillow side assumed at −along, player crouch/ladder/swim animations.
- Out-of-rig compile: `tools/unity/rigcc/fort_rt.rsp` (rig + Guards + Grid + Walker) and `fort_ed.rsp` (all Editor, needs URP + AI.Navigation refs).

**Next:** stage 3: 2/3-leg and flexible figures with a body-language pattern library; stairs and carrying for humans; animals later., humans after the character download is OK'd: mannequin, push/trip/stairs/ledge tests. Then stage 3, animals. Also a bench and chest "walker". Related: [[feedback-assets-not-models]], [[feedback-no-game-framing]], [[project-metroidvany-fort]].
