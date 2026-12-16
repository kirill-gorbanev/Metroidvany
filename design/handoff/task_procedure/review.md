---
description: Code review — architecture alignment, patterns, state design, and code quality
argument-hint: File path or feature name to review (leave blank to review the current diff)
---

# Code Review

This file is the **single source of truth for code rules** in this repo. `CLAUDE.md` and
`implement.md` point here; when they disagree with this file, this file wins. It is checked
into git, so every machine and every AI tool reviewing this repo applies the same rules.

## Target

$ARGUMENTS

## Instructions

---

### 0. Scope

- **Decision log first.** Before anything else, read `.claude/review-decisions/<branch>.md` (branch
  name with `/` replaced by `-`), if it exists. Never report an item it lists as `declined` or
  `deferred`, unless the changed code makes its stated reason false — then quote the reason and say
  what changed. Items listed as `accepted` are reported only if the fix is missing or wrong.
  Open `council-defer` lines whose trigger is met are reported again as a Proposal, quoting the line.
- **Siblings.** If the diff touches a member or shared core of a `concepts.md` family, check every
  other member: the same change is there, or the member's difference is listed under Allowed
  differences. A member that misses it is a Rule finding quoting the family's Sync rules line.
- **What to review — two rounds, no third.** No `reviewed-at` line in the log → round 1: only the lines
  changed in the diff (`git diff` against the base branch, or the uncommitted diff). Round 1 on a diff that
  changes the logic of purchases/Ports, auth, saved user data or multiplayer (not a field or layout tweak
  on such a screen) is deep: also run `/code-review` high, filtered by this §0 — round 2 never comes back.
  A `reviewed-at` line (the last wins) → round 2: only `git diff <sha>` — each `accepted` fix present and
  correct, any Bug whose path goes through a line changed since `<sha>` (even if it fails in unchanged
  code), Rule findings only on changed lines that are new work, not a fix of a finding. A Bug found late
  in code unchanged since `<sha>` is reported only if it crashes, loses user data or breaks purchase/auth;
  anything else found late is dropped. After round 2, Questions go to the PR; the human decides the merge.
- **Old code is out of scope**, touched files included: a line whose base version (`git show <base>:<path>`)
  already broke the same rule is old code. Listed as **"Old code (not required)"** only when the user asks;
  never fixed as part of "fix everything".
- A `// TODO(review): ...` comment marks a known, deliberately deferred item. Do not report the
  code it describes or the comment itself; mention it only if the reason in the TODO no longer holds.
- **Every finding is exactly one of Rule, Bug or Question, with its proof.** Anything else is not reported.
  - **Rule** — quote the checklist line from §2 (or the numbered scenario from a memory file) that the
    changed line breaks. No quote → no Rule finding.
  - **Bug** — a concrete failure scenario: the input/state/call order, the path through the changed
    code (file:line for each step), and the wrong observable result. Before reporting, read the code
    on that path, including callers and tests (`grep` the tests for the line — a pinned or
    `Description`-ed test means the behavior is deliberate).
  - **Question** — the changed code breaks a written contract (a doc comment, a memory file, a test),
    or a Bug scenario is concrete except for one fact you could not confirm from the code. Quote the
    contract or show the scenario, and state that one fact as a yes/no question (e.g. "can `Foo()` be
    called again before `Bar()` completes?"). Never drop such a candidate silently, and never present
    it as a Blocker.
  Hardening, "for safety", "consider", alternative designs and readability opinions without a §2 rule
  or a written contract are not findings — drop them. `Looks clean` is expected; no minimum of findings.
- **"Fix everything" applies Blockers only, through the `fix-review` step** (a Bug is fixed only after a test
  shows it red). Proposals (new abstractions, interfaces, extracted
  classes, moving code between layers) go to the `council` step, whose verdict decides unless the user
  overrides it; Questions wait for the user's answer.
- Hand-tuned layout code without test coverage (`BorderContainer`,
  `BottomStackHeightSync`, `Bottom*View`) — report only, never auto-fix.

---

### 1. Read context

Read `.claude/memory/system_patterns.md` and `.claude/memory/project_arch.md` before reviewing, plus the
memory file of each area the diff touches (`navigation.md`, the drawing/multiplayer files). Ports or Shop →
also check the code against each numbered scenario in `.claude/memory/buy_ports_scenarios.md`.

---

### 2. Rules / checklist

#### Layer rules
- [ ] Domain layer has no Unity or gRPC references
- [ ] Presentation layer has no gRPC/Protobuf types
- [ ] Proto → entity mapping lives in the feature's `Mapper.cs` (`internal static class Mapper`, `ToEntity(...)` overloads); proto types never leak out of Infrastructure
- [ ] Repositories injected via interface, not concrete class

#### ViewModel
- [ ] Extends `BaseViewModel<TState>`, not raw MonoBehaviour with logic
- [ ] Dependencies injected via constructor (not `FindObjectOfType`, singletons, or static access)
- [ ] Business logic (rules, purchase/navigation decisions, data) is in the ViewModel. Gestures, zoom, animation and layout code may live in the View
- [ ] `OnInitialize()` for one-time setup, `OnViewOpenedInternal()` for per-open refresh
- [ ] `UnityEngine` usage limited to data types (`Color`, `Vector2/3`, `Texture`, `Sprite`); no `Component`/`MonoBehaviour`/`GameObject`/`Transform`

#### State design
- [ ] UI state is a single `record` class, not scattered fields on the ViewModel
- [ ] No multiple boolean flags collapsible into an enum or state variant (e.g. `isLoading + isError + isEmpty` → `enum LoadState`)
- [ ] Partial changes use `UpdateState(s => s with { ... })`; `SetState(next)` is fine when the whole new state is computed at once
- [ ] Collections use interfaces like `IReadOnlyList<T>`, `IEnumerable<T>`, `IReadOnlyCollection<T>` etc, not implementations like `List<T>`

#### Async / Result
- [ ] All async methods return `UniTask`, `UniTaskVoid` or `UniTask<Result<T>>`, not `Task` or `async void`
- [ ] gRPC calls wrapped in try/catch → `Result.Failure(ex.Message)`, never throwing to caller
- [ ] `CancellationToken` passed and stored where needed; a result that arrives after its screen closed, or after the ViewModel disposed the state item it writes to, does not navigate or touch that screen or item
- [ ] No silent fire-and-forget (`_ = SomeAsync()`) without clear intent
- [ ] Prefer `DOTween` over coroutines for animations and time-based operations, use coroutines only for complex asynchronous logic that cannot be expressed with tweens

#### Subscriptions / memory leaks
- [ ] ViewModel: all R3 subscriptions use `.AddTo(ref Disposables)`
- [ ] ViewModel: C# events unsubscribed via `Disposable.Create(() => source.Event -= Handler).AddTo(ref Disposables)`
- [ ] No subscriptions created in `OnViewOpenedInternal()` without cleanup in `OnViewClosedInternal()` (double-subscription risk)
- [ ] View: subscribe in `OnEnable`, unsubscribe in `OnDisable` (screens are cached and re-enabled). `OnDestroy` only releases what was created in `Awake`
- [ ] Do not **subscribe** a lambda to a C# event / `UnityEvent` (it cannot be unsubscribed). Exceptions: R3 `.Subscribe(x => ...)` (returns `IDisposable`), the unsubscribe lambda inside `Disposable.Create`, and wiring an own child button once in `Awake`
- [ ] Never `UnityEvent.RemoveAllListeners()` — it removes other systems' listeners too. Rebindable clicks: `ReactiveCommand` wired once in `Awake` + `DisposableBag` cleared on rebind (see `AMandalaElementView`)
- [ ] Cache frequently used asynchronous yield instructions (e.g., `WaitForSeconds`) to avoid unnecessary allocations
- [ ] Do not access or modify `material` directly unless instantiation is explicitly required, see `sharedMaterial` for read-only operations and material sharing
- [ ] Ref-counted caches (`ITextureCacheRepository` loads, figure leases): one release per successful acquire, on the same lifecycle edge; a cancelled or failed load releases nothing

#### Seekable sliders (standard since 2026-10-22, PU-290)
- [ ] Every progress slider the user can drag (music players, mandala / animation players, any track or timeline) grows while the finger holds it — the line +30% in thickness, the thumb (handle) ×3 — and shrinks back on release **and** when the finger is taken away (lost pointer capture, sheet swipe). The change is smooth (≈0.15 s ease-out) and uses scale, never width/height/padding, so nothing around it moves
- [ ] UI Toolkit: use `ProgressBarElement` with `seekable="true"` — the effect is its `progress-bar--dragging` class (`ProgressBarElement.DraggingClass`) + the `scale` transition in `ProgressBarElement.uss`; never a hand-made copy. Another element or uGUI slider gets the same look and timings and a test like `ProgressBarElementTests.Drag_PressedThenReleased_EnlargesOnlyWhileHeld` / `Drag_PointerCaptureLost_ShrinksBack`
- [ ] A screen that adds or ports such a slider without the effect is a Rule finding

#### Scroll feel (standard since 2026-10-29, UI Toolkit)
- [ ] A UI Toolkit `ScrollView` is set up only through `SetupTouchScroll` (vertical pages and lists; `VirtualList` calls it) or `SetupCarouselScroll` (horizontal strips) from `ScrollViewTouchExtensions`; a screen never sets `touchScrollBehavior`, inertia or elasticity and never adds the scroll manipulators itself (`ScrollFeelRuleTests` fails on it)
- [ ] Every scroll number (drag threshold, inertia, edge pull, pull-to-refresh, refresh gap, scroll-to-top) lives in `ScrollFeel` (`UI.Toolkit/Elements/ScrollFeel.cs`), so one change there changes every screen; a screen that wants its own value is a Question for the user, never a local constant

#### Dates and times (standard since 2026-12-11)
- [ ] A date or a time shown to the user goes only through `DateTimeSegmentExtensions` (a date: «13 фев», «13-20 фев», «Фев 2026», «13 февраля 2026», «Ноябрь 2026») or `PublishedTimeFormatter` (when something happened: «15s ago» … «14 фев 2025»); a new format string, `CultureInfo` month name, cut month name, hand-made range or «ago» formatter is a Rule finding (CLAUDE.md «Dates and times»)

#### Navigation
- [ ] Uses `ScreenId` static fields, not magic strings
- [ ] Screen params implement `IScreenParams`, not passed via static/global state

#### General architecture
- [ ] No duplicated code: nothing that already exists in a repository, service, `Common/Extensions` or a block in `appmap.py blocks`, no statement or call repeated back-to-back; `appmap.py drift`, `outliers <screen>` and `uss <screen>` list nothing new for a touched screen
- [ ] No new patterns/abstractions that don't already exist in the codebase unless the user asked for them or the decision log has a `council-add` line for it (the `council` step)
- [ ] No direct `new GrpcXxxRepository(...)` — must go through DI
- [ ] Dialogs via `IPopupService.Show(PopupContent)` — the new UI Toolkit popup (title + optional text + the action + an optional `Cancel`; a red action is `IsDestructive`, never Main — `popups.md`); choices via the action sheet, input or a form via a context-menu screen. **Blocker:** any old popup identifier in the diff (`CreatePopup()`, `OpenPopup`, `CurrentPopup`, `PopupType`, `PopupButtonData`, `PopupDataBuilder`, `ContainerButtonType`, `*PopupData`, `OpenedPopups`) — the old system was deleted 2026-11-06; a merge brings it back only by the conflict rule in `popups.md`
- [ ] No new `static` members unless the user explicitly asked, or it's an extension method. Existing `Mapper` classes, `Result.Success/Failure` and constants are fine

#### Code quality & style
- [ ] Naming follows the codebase (PascalCase methods, `_camelCase` fields); no plausible-but-wrong words (`Boarder` vs `Border`), no single/double-letter names except loop counters and math conventions
- [ ] No dead code, unused variables, or commented-out blocks
- [ ] No magic numbers — use named constants or `MagicNumber`
- [ ] Avoid multi-line lambda expressions (3+ lines), extract them into named methods instead.
- [ ] Control flow: never condition and body on one line (`if (x) Do();`, `if (x) { Do(); }`); braces are optional only for one simple statement on the next line (`return`, `throw`, `continue`, `break`, a call, an assignment), required when the body is itself a control-flow statement (a `foreach` with an unbraced `if`) or several statements
- [ ] **No `[FormerlySerializedAs]`** — never add it. Renaming a serialized field means renaming its key in every `.prefab`/`.unity`/`.asset` YAML that uses the script, in the same diff
- [ ] No null checks on values guaranteed by DI, `[SerializeField]` wiring or the framework — and don't suggest adding them
- [ ] **No new `//` comments** (`// TODO(review): <reason>` markers are the only exception); XML doc `/// <summary>` on types and public members is wanted (user 2026-10-29: «нам /// самери нужны») — keep it true to the code. Rationale goes to the chat or `.claude/memory/*.md`. Never reword an existing comment: when a change makes it stale, delete it (and the rest of its block) instead. Untouched comments elsewhere are old code — leave them. Functional markers the tools read (`// <auto-generated>` from the Figma converter) are not comments for this rule

---

### 3. Output format

Three severities only:

**Blocker** — a proven Bug, or a Rule violation whose fix needs no new abstraction. Must be fixed
(or declined with a reason in the decision log).  
**Proposal** — a Rule violation whose fix is architectural (see §0). Goes to the `council` step.  
**Question** — see §0. Not fixed until the user answers; a "yes" turns it into a Blocker, a "no"
goes to the decision log as `declined` with the answer as the reason.

For each issue: `file:line`, the proof (quoted rule, step-by-step scenario, or quoted contract plus
the yes/no question), and the minimal fix — the smallest change that removes the violation,
touching no other lines (no refactor, rename or "while here" edit in the fix commit).

End with `X blockers, Y proposals, Z questions` or `Looks clean`, then write `reviewed-at: <HEAD>` to the
decision log — always, even when clean — and offer to append the findings. Write findings only after the
user answers, with the status the user gave each item — never decide `accepted`/`declined`/`deferred`
yourself.

Decision log format (`.claude/review-decisions/<branch>.md`, committed with the branch so every
reviewer sees it):

```
reviewed-at: <sha>
accepted | file:line | finding | fixed in <sha>
declined | file:line | finding | reason
deferred | file:line | finding | reason
```
