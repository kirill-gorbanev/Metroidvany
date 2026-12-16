---
description: Fix review findings test-first — a red test proves each bug before any code changes; no red test, no change
argument-hint: Findings to fix (file:line list, "accepted" from the decision log, or blank for the last review in this chat)
---

# Fix Review Findings

Fixes findings from the `review` step or `/code-review` one at a time. A bug is fixed only after a test has
shown it red on the current code. If no red test can be made, the code is not touched.

## Target

$ARGUMENTS

## 0. Pick the findings

- Blank target → the Blockers from the last review in this chat. `accepted` → the `accepted` lines of
  `.claude/review-decisions/<branch>.md` (branch with `/` → `-`) that have no `fixed in <sha>` yet.
- Never take Questions, Proposals, or anything `declined`/`deferred` — list them as skipped.
- Read `.claude/task/review.md` (code rules), the CLAUDE.md sections **Test Naming** and
  **PlayMode tests**, and the memory file for the feature before writing anything.
- Print the queue: for each finding — `file:line`, kind (Bug or Rule), and the planned proof
  (test name, or "mechanical"). Then work through it in order, one finding at a time.

## 1. Rule findings (style, dead code, tracking fields) — mechanical

1. Confirm the violation was introduced by the diff (`git show <base>:<path>`); if the base line
   already had it, stop: propose `declined | old code`.
2. `grep` the tests for the line. A test that pins it or a `Description` that explains it means it is
   deliberate: stop, propose `declined` with the test name.
3. Make the smallest change that removes the violation and touches no other line. It must not
   change behavior; if it would, treat the finding as a Bug (section 2).
4. Recompile; zero `error CS`. Go to section 4.

## 2. Bug findings — red test first

1. **Write the test** against the current, unfixed code:
   - It replays the real entry path from the finding's failure scenario (e.g. bind → unbind → rebind,
     context-menu reopen = `OnViewResumed`), not a private helper.
   - EditMode for ViewModel/service/element logic; PlayMode (FakeBackend) only when it needs real
     scenes. Fakes from `Assets/App/Tests/Fakes/` or the FakeBackend; seed data, never skip.
   - Name `Method_Scenario_ExpectedResult` with the expected *correct* behavior, and
     `[Test, Description("<finding in one sentence>")]`.
   - The assert checks the observable result from the scenario (a destroyed texture still shown, a
     second ClearUrl, a missing reload), not that some method was called.
2. **Recompile**, then run only that test (section 5). Do not edit `Assets/` while it runs.
3. **Read the result:**
   - **Red, for the reason in the scenario** → proven. Go to step 4.
   - **Red for another reason** → find where it breaks. In the test setup, a fake that cannot run the
     path, or state left by another test → fix that setup or fake, never the assert, and rerun. In
     production code on the path → that is a finding of its own, not a test bug.
   - **Green** → the finding does not reproduce. Do not change the code. Keep or delete the test as
     the user prefers, and propose `declined | <test name> passes on <sha>`.
   - **Cannot be written** (needs a device, a real network, timing that FakeAppBoot.Clock cannot
     drive, hand-tuned layout without coverage) → do not change the code. Propose
     `deferred | no reproducible test: <why>`.
4. **Fix** with the smallest change that makes the test pass, touching no other lines.
5. **Rerun** the new test plus the existing tests of the same class/feature. All green → section 4.
   Anything else red → revert the fix (keep the test), report which test broke and why, and stop on
   this finding; propose `deferred` with that reason.

## 3. Never

- Change production code for a finding that has no red test (Bug) or no introduced violation (Rule).
- Weaken, delete, or `Ignore` an existing test to get green.
- Fix two findings in one step, or "improve" lines next to the fix.
- Add code comments; use `[FormerlySerializedAs]`; touch hand-tuned layout code listed in
  `review.md` §0 — report only.

## 4. After each finding

Show the diff and the test results. Commit on my own after a green run: one commit per finding (test + fix), exact paths.

## 5. Running tests

Run only the new test and the tests of the same class, by name — never Run All (only on the user's
command). Before a run: Play mode off, compile finished, no pending edits.

## 6. End of run

Short lines: finding → `fixed` + test name, `declined` + evidence, `deferred` + reason, or `skipped`.
Offer to write these to the decision log (`fixed in <sha>` for fixed ones); write only the statuses
the user confirms.
