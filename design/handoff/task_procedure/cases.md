---
description: Turn a task's test-case checklist (Jira or pasted) into a case matrix — test level, existing test or gap, sibling screens from the concept map
argument-hint: Jira key (e.g. PU-276) or the pasted checklist
---

# Cases

## Input

$ARGUMENTS

## Limits

No subagents, no Unity MCP, no test runs, no code edits. Search tests with `grep`
only; read a test body only when its name is ambiguous.

## Step 1 — Get the checklist

- A Jira key: the Atlassian connector or Claude in Chrome (read only); neither → ask for the pasted
  checklist and stop. Pasted text is used as is.

Keep the task's own wording and section headings; number the cases `S<section>.<n>`.

## Step 2 — Load context (once)

- `.claude/memory/concepts.md` and the memory files its matched families point to — requirements sections only.

## Step 3 — Classify every case

- **Families** — concepts.md ids, by what the case observes and every system `appmap.py systems <screen>` marks C or L.
- **Channels** — every channel the case touches; the case is done only when each one is checked:
  - logic → EditMode at the class that owns the rule (a shared service or params equality, not the screen);
  - look → the Figma node through TalkToFigma: sizes, paddings, fonts, colors vs the screen's USS/UXML; the
    visible Figma text wins over the layer name; sizes that depend on runtime layout → PlayMode;
  - text → keys only (`SetKey`), no `LocalizationStatic.Get` or raw strings in Views; every key is filled in each language
    of both admin panels (dev and prod), else it is in the pending list (`pending-localization` skill) and named in every
    report until it lands;
  - data → protos (`Infrastructure/Grpc/Protos/**`) and the mapper; missing → `backend: <field / rpc>`;
  - entries → every screen that opens this one (callers of its `ScreenId`), each checked;
  - siblings → every family member and every path through the shared service (Ports, IAP, subscription):
    `same` (gets its own check), `n/a` (quote the allowed difference), `?`;
  - device → only what the Editor cannot run (real call, hardware insets, audio feel).
- **Test level** — EditMode or PlayMode (real scene: layout, gesture, navigation, transitions).
- **Existing test** — start from `appmap.py cases <screen>` (the screen's standing contract cases with their tests or `gap`; ticket cases add to them), then list the method names of the screen's test files once (`grep -oE` per file) and
  match each case; quote `Class.Method` or `gap`. A test with no requirement or case line behind it
  pins the current code, not the business rule → `pins current`, a question for the user.
- **Open question** — a design decision or another task. An ambiguous ticket word is resolved by the
  code's existing entry points; quote the `file:line` that decided it.
- **Ticket check** — `ok` or `conflict: <proof>`, below.

### Ticket check

The ticket is a claim. First look for the reading under which it agrees with the sources («Save
активна» = for tracks other than the saved one) and take it as `assumed:`. `conflict` only when no
reading agrees and it contradicts, with proof, a memory requirement or decision, Figma, a pinned test,
a `declined` reason, an allowed difference, another case, or the code (the "bug" cannot happen, or the
"expected" behavior breaks a family member). A conflict is never assumed or built as written: it goes
to the user with the proof, my alternative and who decides; only its cases wait.

## Step 4 — Output

Save the matrix to `Docs/cases/<key>.md` without asking: `id | case | families | channels | test |
siblings / entries | question | ticket check`. Other steps read it instead of the ticket. Show the user:

1. ticket conflicts, each with its proof and what I would do instead;
2. questions without a default and `pins current` tests (a `?` sibling or a question with a default
   becomes `assumed: <default>`);
3. backend requests (`backend:` lines) and the cases waiting for them;
4. divergences — a family member behaving differently with no allowed difference: a bug for this task
   or a `council.md` candidate (and the concepts.md edit);
5. device checks as checkbox lines.
