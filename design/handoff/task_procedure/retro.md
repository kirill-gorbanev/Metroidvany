---
description: Turn every review finding and user correction into a fix of its cause — a rule, the concept map, a case or a test — so the same finding never comes back
argument-hint: Findings (blank = the findings of the last review/fix-review in this chat)
---

# Retro

Code fixes remove one finding; retro removes the reason it was possible. Runs inside `/task` after review, or by hand.

## Input

$ARGUMENTS

## Limits

No subagents, tests or MCP. Edits only to `.claude/task|commands|memory/*.md`, `Docs/cases/*.md`, CLAUDE.md, `Tools/app-map/`.

## Step 1 — Find the cause of each finding

Walk the steps back — handoff ← review ← code ← tests ← cases ← map/size — to the first step whose output was
already wrong (a token or time overrun too); every later step only built on it, so the fix goes there, as the first that fits:

- **No rule** — nothing in `review.md` §2 or a memory file forbids it → `appmap.py tacit-add` + its detector and `selftest` case when code can check it, else a rule line.
- **Map gap** — a family member was missed or is not in `concepts.md`, or `appmap.py` did not show it → the concepts.md line or the `appmap.py` rule with its `selftest` case.
- **Case gap** — the behavior was never stated → a case in `Docs/cases/<key>.md` and its test.
- **Not followed** — the rule, map line or case existed and was skipped → the step that should have
  caught it; a miss already in any `review-decisions` log or twice in one task → rewrite that step, never "no change".
- **Wrong ticket** — the finding came from building a ticket line that a requirement, test, decision
  or the code contradicted → the ticket check in `cases.md`; tell the user so the ticket is corrected.
- **Not a finding** — declined with proof → a `review.md` §0 example so it is not raised again.

## Step 2 — Change the instructions: add one, remove two

Every edit of an instruction file follows this — from retro or a user request:

- **Sharpen before adding.** If an existing line nearly covers it, rewrite that line; nothing is added.
- **Adding one line costs two** in the same file: lines no finished task needed, repeats of another file, examples a rule
  already says, numbers nobody measured. Can't find two → don't add; tell the user why the line matters.
- **Delete on sight.** A line a finished task shows to be wrong, unused or duplicated is deleted, without the add rule.
- A line that would forbid what a pinned test or a `declined` reason allows is not added.

## Step 3 — Report

Short lines to the user: finding → cause → the line added (and the two removed) or deleted. Append to
`.claude/review-decisions/<branch>.md` and one row to `.claude/memory/method_ledger.md` (method, cost, verdict keep|drop|trial): `retro | review|user | <finding> | <cause> | +<file:line or tacit:<id>> −<file:line> −<file:line>`.
