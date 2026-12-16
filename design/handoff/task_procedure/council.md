---
description: Senior council — three senior agents argue for and against a new pattern/shared abstraction, a scored verdict decides ADD / DEFER / REJECT
argument-hint: The proposal (e.g. "shared base for AddMusicToolkitView and MusicShopToolkitView") or a review Proposal id
---

# Senior Council

Decides whether a **new pattern, abstraction or shared component** enters the codebase. Patterns and
MVVM are the base of this project: the council does not lower them, it decides whether one more
pattern is worth it. Rules from `.claude/task/review.md` (layers, ViewModel, state) are not
up for debate — a proposal that breaks them is vetoed, not scored.

## Proposal

$ARGUMENTS

## When it runs

- `review.md` produced a **Proposal** (new abstraction, interface, extracted class, moved code).
- During the `implement` step the same behavior has to be written in a second or third screen (siblings:
  Add Music / Music Shop / Music Edit, etc.) and a shared component would replace the copy.
- The user asks for it.

Never for a plain Blocker fix, renaming, or code that reuses an existing pattern as is.

## Budget

Agents read only the files in the dossier (max 6), run no tests, no Unity MCP, no edits. If the
dossier cannot be written in one page, tell the user what is unclear instead of running the council.

## Step 1 — Dossier (main agent, ≤ 1 page)

Write it to the session scratchpad as `council-<slug>.md`:

1. **Proposal** — one sentence: what is extracted/introduced and where it lives (layer, folder).
2. **Copies** — every place with the duplicated behavior, `file:line` ranges.
3. **Business link** — the requirement ids (`.claude/memory/*.md`, e.g. music_playback R3/R4) and
   task cases (Jira checklist lines) that demand the places behave the same.
4. **Closest existing pattern** — an existing base class/service in this repo the proposal
   would mirror (e.g. `UIToolkitView<TViewModel,TState>`, `AMandalaElementView`), or "none".
5. **Blast radius** — prefabs/UXML/serialized fields, hand-tuned layout files, tests touching it.
6. **Files for agents** — at most 6 paths.

## Step 2 — Opening round (3 agents in parallel, `model: sonnet`)

Spawn three agents with the dossier pasted into the prompt. Each answers in ≤ 250 words, in the
format below, every claim with `file:line` or a quoted requirement — claims without proof are ignored.

| Agent | Role | Argues |
|---|---|---|
| **Architect** | Owner of MVVM, layers, DI, existing patterns | For consistency: does the proposal fit an existing pattern, keep VM pure, keep View dumb |
| **Maintainer** | Pays for every abstraction later; YAGNI, regressions, review noise | Against by default: cost, risk, what breaks, what a minimal copy-free alternative looks like |
| **Product/QA** | Owns business cases and sibling screens | Which user-visible cases diverge today / would diverge after the change; can each be pinned by an EditMode test |

Answer format for every agent:

```
Position: ADD | DEFER | REJECT
Scores: D=_ B=_ F=_ T=_ R=_ C=_   (rubric below, each with one-line proof)
Veto: none | <veto id> — <proof>
Minimal alternative: <one sentence, or "none">
```

## Step 3 — Rebuttal round

Send each agent (SendMessage) the other two answers. Each replies in ≤ 120 words: which opposing
claim is wrong and why (with proof), and whether it changes any score or veto. One round only.

## Step 4 — Verdict (main agent)

Per criterion take the **median** of the three final scores. A veto stands unless a rebuttal
disproved it with proof.

### Rubric (each criterion 0 / 1 / 2)

The weights and thresholds are a guess, not a measurement. Until 5 gut verdicts are logged
(**Gut check**), the rubric only suggests; the user's verdict decides.

| Id | Criterion | 0 | 1 | 2 | Weight |
|---|---|---|---|---|---|
| D | Duplication | 1 place | 2 places | 3+ places or a known next one | +3 |
| B | Business sync | no requirement links them | cases overlap | a requirement/task case says they must behave the same | +3 |
| F | Fit with existing patterns | new kind of abstraction | close to an existing one | mirrors an existing base/service | +2 |
| T | Testability | not testable | PlayMode only | the shared behavior is pinned in EditMode | +2 |
| R | Risk | local, no serialized/layout impact | prefabs/UXML touched | hand-tuned layout or serialized fields renamed | −2 |
| C | Cost | ≤ 300 changed lines | ≤ 1000 | more | −1 |

**Score = 3D + 3B + 2F + 2T − 2R − C** (range −6 … 20).

| Score | Verdict |
|---|---|
| ≥ 9, no veto | **ADD** — implement it test-first (red tests for the shared cases on every sibling first) |
| 6 … 8, no veto | **DEFER** — write a checkable trigger (see **DEFER rules**) |
| < 6, or any veto | **REJECT** — keep the minimal alternative, if any |

### Vetoes

- V1 Breaks a `review.md` §2 rule (layer, ViewModel, state, subscriptions, static).
- V2 Touches hand-tuned layout code without test coverage (`BorderContainer`,
  `BottomStackHeightSync`, `Bottom*View`).
- V3 No red test can be written for the shared behavior.
- V4 Requires renaming a serialized field without the YAML keys in the same diff.

## Gut check (until 5 are logged)

Before Steps 2–4, send the user the proposal in two sentences and ask for one word — ADD, DEFER or
REJECT — and one phrase why. Then run the council without telling the agents. The user's verdict
decides. Log `council-gut | C<n> | user <verdict>: <phrase> | rubric <score> <verdict>`. After 5 gut
lines, propose the smallest weight/threshold change that makes the rubric agree with all of them;
apply it on the user's "yes".

## Step 5 — Report and log

Tell the user in three lines: verdict and score, the strongest argument for, the strongest against.
After the gut check, ADD ≥ 9 without veto and REJECT with a veto are applied without asking; 6…8 goes
to the user. Append to `.claude/review-decisions/<branch>.md`:

```
council-add    | C<n> | <scope> | <proposal> | score <n> (D_ B_ F_ T_ R_ C_): <strongest argument>
council-defer  | C<n> | <scope> | <proposal> | score <n> (D_ B_ F_ T_ R_ C_): trigger <condition>
council-reject | C<n> | <scope> | <proposal> | score <n> / <veto>: <reason>
```

`C<n>` is the next council number in the log. A `council-add` line is the permission `review.md`
requires for a new pattern; `council-reject` lines are not reported again by later reviews unless
their reason stops being true.

## DEFER

Only a Proposal can be deferred. The trigger names a file, screen or case ("a third member of C1
copies play/pause"); "later" or "when needed" makes it REJECT. The next review of a task touching the
same family checks the trigger; met → the proposal comes back. Deferred twice → the user decides.

To dispute a verdict, give the user's word or a new proof (`file:line`, requirement, test) in chat;
the disputed criterion is re-scored with it.
