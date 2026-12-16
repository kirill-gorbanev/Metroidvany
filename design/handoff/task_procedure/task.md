---
description: The only entry point — MANDATORY for any Figma link, screen, UI, animation, feature or fix in this repo; routes the request (task, review, fix, council, cases, UITK screen) and sizes it min / medium / max
argument-hint: Jira key, task text, "review <target>", "council <proposal>", ...; optional level first — min | medium | max
---

# Task

## Input

$ARGUMENTS

`/task` is the only command the user types. The steps live in `.claude/task/` (`cases`, `council`,
`implement`, `review`, `fix-review`, `retro`, `handoff`); each one works on its own when routed to directly.

## Mandatory entry (user 2026-12-15)

This file is the work procedure for **every** request that touches the repository — whichever AI or agent reads it
(Claude Code, Codex, Cursor, a subagent, a workflow). Never replace it with an own plan.
- A **Figma link** (figma.com URL, node id, «вот макет») is a task input, not a thing to open and improvise from:
  the first move is this file, then the Figma data it asks for.
- Any task text, Jira key, fix, screen, animation, «сделай как в фигме» → this file, even when no `/task` was typed.
  Not through the slash command (an agent without skills, a subagent, a pasted link) → read this file and
  `.claude/task/*.md` yourself and follow them in order. Only a pure question with no edit is exempt.
- First line of the reply: `task: <level> — <routed to>` (printed after **Step 0** and **Size**). A reply that
  starts work without it did not go through the skill — stop and start again from here.

## Route

- Jira key or task text → size it (below).
- `review <target>`, a PR, "check the diff" → `review.md`.
- `fix`, `accepted` → `fix-review.md`.
- `council <proposal>` → `council.md`.
- `cases <key>` → `cases.md`. `retro` → `retro.md`.
- UI Toolkit screens vs a base branch / Figma → `/uitk-screen-check`, level max.
- A UI Toolkit screen from Figma by hand → `/uitk-playbook`. Git junk → `/git-clean`.
  Memory docs → `/update-memory`. Founder changelog of a branch or chat → `/changelog`.
- An animation task (anything that moves, fades or scales over time) → the source is always the Figma timeline,
  exported to JSON — never a description in words. Export first, then build from the JSON: `motion-fx` →
  **Animation from the Figma timeline** (user 2026-12-14).

## Step 0 — Figma motion (every Figma link, before anything is written)

Open every node of the link and read what is **in the file**, not what a picture or a sentence says (user 2026-12-15:
the skill used to describe Figma motion in words or ask for an mp4 although the file already holds it):
- **Motion:** every frame/node with a timeline or prototype animation → export its `manualKeyframeTracks`, `timelines[0].duration`,
  each key's `timelinePosition`, `value` and cubic bezier (Figma MCP `get_motion_context`, or the TalkToFigma export in
  `motion-fx` → **Animation from the Figma timeline**) into `Docs/figma-animations/<frame>.json`. Prototype
  transitions (`get_reactions` / `get_interaction_context`) are motion too. Code and tests read the JSON numbers, never retyped values.
- **No mp4, no words:** a video or a verbal description is never the source and never the check. The motion is in
  the file → use it; the file really has none → say «в фигме анимации нет» and ask for it, do not invent.
- **Static:** variables/tokens (`get_variable_defs`), layout data (`get_design_context`/`get_metadata`) as before.

## Step 0.5 — Logical or declarative (every item, before Size)

Split the request (and each Figma node of it) into items and mark each one, printed as a list:
- **logical** — «если <условие>, то <результат>», checkable true/false: exact values from Figma/JSON/tokens, show/hide
  rules, data, navigation → do it.
- **declarative** — a word of feeling or dynamics («плавнее», «сочнее», «живее», «пружинит», «выглядит не так»), or
  motion/look with no exact source → **not done yet**. Say in one line which word makes it declarative.

A declarative item is never answered with a metaphor and never tuned by eye in code. It is turned into **parameters the
user turns in the Inspector** (user 2026-12-15: «простые переменные в инспектор» instead of words and metaphors) and
offered as a proposal, no code until the user confirms:

| parameter (C# field) | type | default | source | what it changes |
|---|---|---|---|---|
| `_appearDuration` | float, s | 0.40 | Figma timeline JSON key 1 | length of the fade-in |
| `_appearCurve` | `AnimationCurve` | cubic-bezier(0.2, 0, 0, 1) | JSON easing | acceleration |
| `_riseOffset` | float, px | 10 | house motion | start offset |

- Time, distance, scale, alpha, color, delay, stagger → `[SerializeField]` float/`Color`/`Vector2` (`[Range]` where
  the span is known); acceleration → `AnimationCurve` (UI Toolkit: the `.uss` `transition-*` value plus a field the C# animation reads);
  a group of parameters used by several screens → one `ScriptableObject` config, not copies. Defaults come from
  the Figma/JSON numbers, else the house motion in `motion-fx`; the source is named per row.
- If-then wording goes with it: «если <событие>, то <параметр> от <a> до <b> за <t> с по кривой <name>».
- Confirmed → the item is logical, build it with the parameters wired and read in code (no hard-coded copy of a default).
  A declarative item stays out of the commit until then; the final report lists it as `waiting for confirmation`.

## Step 0.7 — Tools, roles and models (user 2026-12-15)

The skills, roles and model modes the harness offers are part of the procedure, not an extra. Checked as if-then, once
per task, right after Step 0.5:
- **If** the task is not a one-file `min` → search the skill catalog before designing: `SearchSkills` / `ListSkills`
  (the skill finder; `SearchPlugins` for the org's plugins) with keywords from the task (screen, animation, UI/UX,
  layout, analysis, review). A skill that fits → invoke it and follow it; print `skills: <name — why>` or
  `skills: none found for <keywords>`. Never skip the search because the task «looks known».
- **If** the item is how something should look, work or be used (a new screen, flow, state, empty/error case) → run the
  design / UI-UX / analyzer skill or role found above on it **before** code, and take its output (states, hierarchy,
  spacing logic, an optimized UXML/USS structure) as input to the map in Size. The repository's own rules still win
  over a skill's generic advice (tokens, `UIToolkitView`, USS by hand, reuse first).
- **If** a Figma motion item exists → `motion-fx` (and `figma:figma-implement-motion`); a UI Toolkit screen from
  Figma → `/uitk-playbook` or the converter; a localization key → `pending-localization`; a crash/report → `report-triage`.
- **Model per delegated step** (the `model` of the Agent tool; the main session cannot switch itself): reading,
  grep sweeps, listing, mechanical edits, renames → `haiku`; features, bug fixes, a design/analysis pass, tests → `sonnet`;
  an independent review, an unclear cause, a new shared pattern or architecture → `opus`; `fable` only for the
  hardest of these, and never because of a guess. Delegation follows the level (`min`/`look`/`medium` no agents,
  `max` agents) and the Investigation Efficiency rule; the pick is printed in the size line as `models: <step → model>`.
  Never delegate just to change the model of a step the main session does in a few calls.

## Size

**Reuse first (user 2026-12-15).** Before a single new file or a copy from Figma, search the repository for what already
exists — without being reminded and **even when Figma marks no component** (a missing mark in Figma means nothing):
`appmap.py elements`, `like`, `predict` for the screen; `grep -ril` for the visible text, icon name, USS class and
likely type name in `Assets/App` (C#, `.uxml`, `.uss`, prefabs, `BorderCatalog`, `Icons.uss`, `UIDesignTokens`);
the twin screen's UXML. Found → `reuse` (extend it by a field/variant, never fork it). Every `new` row must name
the searches that found nothing; a copy of an existing element is `replace copy`, not `new`.

Map first: `.claude/memory/concepts.md`, then `python3 Tools/app-map/appmap.py design spec <screen>` and `elements` for every touched
screen, `design new --name X --like <twin>` for a new one (UI Toolkit is the reference; a uGUI port takes its Toolkit twin). Print one row per part of the task — part → existing
core / element / `like` / `predict` equivalent → `reuse` | `replace copy` (L) | `new: <why nothing fits, searches done>`. The level follows the `new` rows
(a level typed in the input wins); print `level: <level> — <why>, estimate ~<n>k tokens` and go on.

- **min** — one file (+ its test), outside every family, no new pattern, screen, DI registration,
  serialized field, prefab/UXML or hand-tuned layout. Edit → `Tools/fastbuild/fastbuild.py build` (compile, seconds, no Unity) → its test, if any → self-check
  the diff against `review.md` §2 → `Tools/checks/assets.py check --diff` when an asset, style, .meta or icon
  name was added, moved or deleted → `Tools/testmap/testmap.py delta` when a test was added (removed ≥ 2 × added) →
  one line to the user. Nothing else runs.
- **look** — the change is only how something looks or sits: USS/UXML values, text/icon alignment and positioning,
  spacing, sizes, colors, token values, visual prefab values — on one screen or as a shared style default. Edit → compile
  only when C# changed → commit → one line to the user with what to check by eye in the Editor. **Zero tests:** no
  `testmap.py run`, no `hub_tests`, no fixtures, no new or rewritten tests, no PlayMode; a test that pins the old look is
  edited in the same commit, not run. The user's eye is the check (user 2026-11-16, «критически нарушаешь»: a row-text
  alignment fix on journal_locked ran the whole diff map — 815 EditMode + 6 PlayMode groups).
- **medium** — one feature, one or two families, no new shared pattern. Steps 1–4, no agents — except the
  deep round `review.md` §0 requires (purchases/Ports, auth, saved user data, multiplayer logic).
- **max** — several families, a new screen or shared pattern, or a UITK screen check. Steps 1–4 with
  agents (council, `/code-review` high, workflows). A replace/delete that moves an existing behavior onto an
  existing mechanism (callers untouched, one small screen) is **medium** even when it adds a screen (user 2026-10-30).

The work outgrows its level → say so in one line and switch.
A follow-up inside a finished task is sized by its own diff: a few lines in one class is **min**, one EditMode test.

## Step 1 — Cases

Run `cases.md`. Nothing is asked mid-task: a question with a default → `assumed:`; one without a default
or a ticket conflict → its cases wait, everything else goes on, the question goes to the handoff report.

## Step 2 — Red tests

For every gap, on every in-scope family member, write the test first (CLAUDE.md **Test Naming**,
**PlayMode tests**, `review.md` §2 — test code too; waits and counts from the case wording) and run it. Red when the behavior is missing — for the expected reason. Green means the
behavior already exists: keep it only if it asserts a requirement or case line (else `pins current`).
Red for another reason → `fix-review.md` §2 step 3; an assert is never weakened.

## Step 3 — Code

`implement.md` Step 4 and `review.md` §2. Only the map's `new` rows are written; a `crutches` value of the twin is not copied (take
the token/core it approximates); a per-screen copy of a system with a core, or on a second family member → `council.md`.
Run the new tests and the existing tests of the touched classes: green.

## Step 4 — Review and retro

Moves step 6 runs the review. Each new test: merge into an existing one or a `TestCase`, or delete as a duplicate; every
test file the task touches → `python3 Tools/testmap/testmap.py prune <files> --apply`, then its `cleanup` lines, one report
line per deletion (another fixture's scenario and USS-class checks stay). Blockers → `fix-review.md` once, round 2 on the
fixes only, no third. Every finding and every user message after my "done" → `retro.md`.

## Step 5 — Handoff

Medium and max: `handoff.md`. The task is done only when it reports `ready for review`; min ends at its self-check.

## Moves — forward, back, rethink (user 2026-12-15)

Every step has exactly three exits, each decided by a check that prints pass/fail — never by a feeling of «вроде готово».
**Forward** = the check passed. **Back** = it failed: return to the named step, fix the cause there, not here.
**Rethink** = the same check failed twice, or the step cost twice its share: stop repeating, change the approach as written.
Print the move at each exit: `step <n> → forward | back to <m>: <failed check> | rethink: <new approach>`.

| # | step | forward when | back to | rethink (2nd fail) |
|---|---|---|---|---|
| 1 | Input | the source is named (Figma nodes read + motion JSON saved, or the task text) and each platform limit it leans on is checked in code or docs | — | ask the user for the missing source, one question |
| 2 | Map | each part has `reuse` / `replace copy` / `new` + searches done | 1: a part has no source | two `new` in one family → `council.md` |
| 3 | Split | each item is an «если X, то Y» line marked logical or look; a look item has a parameter table; a UI with no Figma source also gets three if-then rows (status, control, minimalism): «если поверх экрана — ≤ 1/3 высоты и сворачивается», «если выбор — выбранное видно до подтверждения», «по умолчанию только используемое, остальное по кнопке» | 2: an item stands on a part the map lacks | the item is too vague to split → ask for one example of «хорошо» |
| 4 | Cases + red test (logical) | each case has a test that fails for the expected reason | 2: the case touches an unmapped member | the rule cannot be tested in EditMode → move it to the class that owns it |
| 5 | Code | `fastbuild.py build` exit 0; the step-4 tests green in one run after step 6's read of the diff | 4: a test is wrong; 2: nothing to reuse after all | second red on one test → reread the reference screen, do not patch around |
| 6 | Self-check + review | `assets.py check` 0 new; `appmap.py check` 0 new; `testmap.py delta` removed ≥ 2 × added (tests of a new case with nothing to replace are exempt: ≤ 1 test per case), before the first Unity run; then `review.md` + `/code-review medium` (high at max) on `git diff <target>...HEAD`: every important finding fixed through `fix-review.md` (red test first) or declined by the user, decision log written | 5 | the same finding twice → `retro.md` rewrites the step that let it through |
| 7 | Look gallery (look items) | analyzer clean (`appmap.py design`, `norms`, `outliers`); I saw each look item myself (one capture per state; captures need UnityMCP → asked once at step 1); 3 variants shown; the user picked a number | 3: the parameter table lacks what he asks to change | round 3 without a pick → hand the exposed parameters to the user, stop tuning |
| 8 | Deliver | `python3 Tools/metrics/taskmeter.py gate <session> --after "<task words>"` exit 0 (steps 1–6 printed, review ran), then `ready for review` + its `session` line | the first step the gate names | — |
| 9 | Revise | «принято» | the step the remark belongs to: logic → 4, look → 7, wrong part → 2 | 3rd remark on one item → say «не справляюсь» with what was tried (**Stop**) |

- A step is never skipped and never done «заодно» with the next one; a weak model follows the table row by row.
- Step 7: a look item is delivered as 3 variants that differ in 1–2 parameters (capture or live switch); the answer is a
  number, not a description. Accepted values are what `taskmeter.py taste` reads back from git as the taste profile.
- Measured, not self-reported: `python3 Tools/metrics/taskmeter.py session <id>` (cost, tail share, redo look/logic, test
  runs) at steps 8 and 9; weekly `scan`. Targets and baseline: `Docs/metrics/framework.md`. One row per costly or
  failed method goes to `.claude/memory/method_ledger.md` (`keep|drop|trial`); `drop` deletes its instruction line.
- Read memory by need (matched families only); cut command output; tests and code lines are reported `+a −r`.

## Tests

Compile is checked without Unity: `python3 Tools/fastbuild/fastbuild.py build` (`--base dev` for the whole branch)
builds the touched assemblies and their dependents through dotnet in seconds, errors only, exit 1 on any. Unity is
opened for tests, imports and captures — never just to see whether the code compiles. An asmdef change needs the
.csproj refreshed by Unity first (fastbuild says so).

Which tests run is decided by the test map, not by hand (user 2026-11-12): `python3 Tools/testmap/testmap.py run --base dev`
maps the diff to its tests, each with the reason it was picked — tests that name a changed type (none → one hop
through the code using it, or — for a type used by more than 20 files — only through the files that read its changed
members; none → no tests and a `no tests on the change` note, never a whole `[Category]`), a changed test file, tests that name a changed
asset, tests a changed `Docs/cases` md names — and runs the **fast** lane at once: EditMode tests that pass without
Unity (`Tools/testmap/lanes.tsv`), in seconds, on the fastbuild DLLs. The rest is the **unity** batch ([UnityTest],
PlayMode, anything that needs the engine), run once per batch: MCP `run_tests` with `test_names` = the plain lines of
`unity-editmode.txt` and `group_names` = its `group:` lines, PlayMode the same with `unity-playmode.txt` and
`mode=PlayMode`. MCP does not answer → `testmap.py unity` for EditMode (UnityLane.cs through `unity cmd run_script`;
checks Play mode and compile itself, stops when Unity does not answer); PlayMode → `unity cmd run_tests --mode playmode
--async_tests true --filter <fixture>`, the result read from `Temp/pipeline_test_status.json` (a synchronous PlayMode
call returns 0/0, not a pass) — never PlayMode through `run_script` (it hung the Editor, 2026-11-12). Report per test:
name, status, first line of the error, path to the log. A fast test red → it goes to the unity batch too. New or
moved tests → `testmap.py classify --verify` before the commit (lanes change only on a real run; fast green but red in
Unity stays `only-unity`). Run All (EditMode + PlayMode) only on the user's command. Before every run, mine included: `isPlaying` false (the user may be in Play — ask first), no compile errors,
refresh done, no edits until it ends. No commit without a green run (**look**: no run at all, "tests not run" in the commit); Unity unavailable → "tests not run" in the commit.
Unity or the MCP bridge stops answering (a poll times out, `no_unity_session`, a run that does not come back) →
stop at once and tell the user what is pending; never chain waits or polls on a hung Editor (user 2026-10-16).

**Batch, then run once** (user 2026-10-22: «все сделать - а потом тест запустить, когда вся пачка готова»). Every
run recompiles and blocks the Editor for minutes, so:
- finish the whole batch first — code, tests, md — then one Refresh/compile and one run covering every touched fixture;
  never compile + run after each edit, never fixtures one by one;
- red-first is shown by evidence already in hand (a logged value, a failing assert read from the code path), not by a
  separate red run; a separate red run only when nothing else proves the test can fail;
- experiments (temporary probe tests) — one round at most; if it does not settle the cause, report what is known;
- while the user tunes or checks by hand — no runs at all until they ask.

## Stop

Send "не справляюсь: <why>, <what I tried>, <what I need>" and stop when two fix rounds in a row made
no progress, the estimate is exceeded twice over, or the task needs something not allowed (branch
switch, hand-tuned layout code without tests).
