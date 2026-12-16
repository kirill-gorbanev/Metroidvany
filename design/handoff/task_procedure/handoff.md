---
description: Last step of /task medium/max — base merged, the tests of the diff green (both lanes), every touched screen checked by eye against Figma, all committed; only then "ready for review"
argument-hint: Jira key or task slug (blank = the task of this chat)
---

# Handoff

"Done" means the human only reviews. Every gate below passes, or the report starts with
`not ready: <gate> — <why>` — a gate is never skipped silently. Questions do not stop the gates: they go
to the report.

## Input

$ARGUMENTS

## Gate 1 — Base

`git fetch origin dev`; it fails here without SSH → the newer of local `dev` / `origin/dev`, its date in the
report ("base: local dev of <date>, fetch unavailable" — the user merges the fresh one before the PR).
Behind → `git merge` it into the branch. Conflicts only in this task's files → resolve; in anyone else's
logic → `not ready: base`. No branch switch, rebase or amend. Review diffs use this base.

## Gate 2 — Tests of the diff

Before Unity: `node Tools/localization/pending-keys.mjs check` — no key of this diff under «shown by the app but missing
from the list» (`pending-localization` skill adds it; a key from outside the diff goes to the report); admins unreachable →
`check --offline` and «prod not checked» in the report.
`python3 Tools/checks/assets.py check` — 0 new findings vs `dev` (broken style refs, unknown
icon classes, file/.meta pairs, duplicate GUIDs, GUID refs to missing or deleted assets); a new one is fixed,
never listed as old. Seconds, no Unity.
`python3 Tools/testmap/testmap.py delta --base dev` — «один добавил — два удалил» for tests (user 2026-11-12): removed ≥
2 × added (a `TestCase` row counts, a rename with the same body does not). Short → delete or merge duplicates and
assert-less tests next to the new ones (it lists them; `testmap.py inventory` for more) before the report. Only a real
exception passes with `allow-tests: <reason>` in the commit body — it stays visible in the history.

After the last code edit: `python3 Tools/testmap/testmap.py classify --verify` when tests were added or moved, then
`testmap.py run --base dev` — the fast lane at once, then its unity batch once (`task.md` Tests: MCP, CLI fallback,
`isPlaying` before each run, no edits while it runs). Run All (EditMode + PlayMode) only on the user's command.
- Red on a path through `git diff dev...HEAD` → fix through `fix-review.md` §2 (the test stays, the
  code changes), then rerun the map.
- Red off that path → run that fixture alone. Green alone → still mine (CLAUDE.md: every test passes in
  Run All). Red alone too → base failure: listed, not fixed.
- Two fix rounds without progress → `not ready: tests`.

## Gate 3 — Eye check

For every screen the diff changes, in every state and entry of its `look` cases: a temporary PlayMode
test (FakeAppBoot, the case's seed) opens the state and saves a Game view capture at 639×852 and a
phone size; TalkToFigma `export_node_as_image` gives the same node. Read both images side by side:
layout, overlaps, clipping, spacing, colors, texts, empty/skeleton/error states. Exact numbers stay with
the cases Figma-data check — this gate catches what numbers miss. Unfocused Editor (black or stale frames) →
`not ready: eye check — focus the Editor`. A look fix (USS/UXML) needs no rerun; a code fix reruns its fixtures;
the temp test and `Assets/Temp` captures are deleted. **Medium: no captures** — the report names the states
to look at and the user checks by eye (user 2026-10-30).

## Gate 4 — Commit

- Every `Docs/cases/<key>.md` line names a test, `device` or `backend:`; the memory files of touched
  families say what the code now does.
- Every task file is committed (exact paths, attribution, no push). Junk and files that are not the
  task's stay uncommitted and untouched (`/git-clean` Step 2 classifies them).

## Report (one message, short lines, no tables)

1. `ready for review` or `not ready: …`; branch and commit list.
2. Gates: base merged at `<sha>`; tests of the diff (fast / unity counts) green or what is red and why; eye check per
   screen/state — ok or the diff found and fixed.
3. Per channel, family member and entry: checked / not checked / found.
4. Assumptions (`assumed:`), ticket conflicts with proof, council verdicts, deferred items with trigger.
5. Open questions — all of them, here, never mid-task.
6. Device checks as checkbox lines; files left uncommitted.
