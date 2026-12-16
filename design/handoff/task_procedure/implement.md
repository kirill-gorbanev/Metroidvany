---
description: Start a feature implementation — loads project architecture context first
argument-hint: Feature or task description
---

# Implementation Starting Point

## Task

$ARGUMENTS

## Step 1 — Load context

Before writing any code, read the architecture memory files from the repo:

- Read `.claude/memory/project_arch.md` — layer structure, DI scopes, assembly defs
- Read `.claude/memory/system_patterns.md` — Result<T>, BaseViewModel, R3 state, VContainer patterns
- Read `.claude/memory/navigation.md` — ScreenId, INavigationService, screen params
- Read `.claude/memory/product_context.md` — features, domain entities
- Read `.claude/memory/concepts.md` — sibling screens of what you touch; every member of a touched family is in scope
- If `Docs/cases/<task>.md` exists, it is the expected behavior. A task with families and cases runs through `/task`, which builds it; do not ask the user to run the `cases` step

## Step 2 — Map

`python3 Tools/app-map/appmap.py` (`screen`, `systems`, `elements`, `blocks`, `like`, `predict`) names the closest screen,
element and shared core; read only those files.

## Step 4 — Implement

Follow the project patterns (CLAUDE.md "Core Patterns"). Code rules come from `.claude/task/review.md` (single source) — read it first, and check your own `git diff` against its §2 line by line before calling the work done.

Built from a Figma node: first search the repo for an existing element that already does it (`task.md` Size → Reuse first), motion comes from the file's own timeline JSON (`task.md` Step 0), declarative items are Inspector parameters after the user confirms (Step 0.5). Then list every child of the node (icon, text, each gap and padding) with the class or token that renders it, and check that each one exists in the USS (an icon name is `icon-` + the name in `Icons.uss`) and that the button style shows it — before saying done, not after a screenshot.

Do NOT introduce patterns that don't already exist in the codebase on your own. When the same behavior has to be written in a sibling screen, or a review produces a Proposal, run the `council` step; apply the pattern only on a `council-add` verdict (or the user's explicit "yes").
