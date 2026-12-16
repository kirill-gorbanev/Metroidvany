---
name: feedback-gamedesign-priority
description: Game design outranks marketing and everything else; playtest recordings get transcribed, broken down and turned into slices before any new traffic push
metadata:
  type: feedback
---

On 2026-12-16 the author brought an OBS recording of another developer's first run of the demo and said: analyse it and build it into the process — «это не маркетинг часть, а геймдизайн, ОН в приоритете над всем».

**Why:** the tester played about two minutes, turned back at the start into the dark reception building, then crawled on flat ground and quit before reaching the rock face. The author himself concluded on the recording that the opening was skipped («часть с начальным погружением пропущена полностью») and that the mechanic only works where holds are scarce. Sending viewers to a build that loses them in two minutes wastes the marketing.

**How to apply:** check `gd_backlog` in `D:\Metroidvany\design\marketing\state.json` before any marketing work; an open blocking finding comes first and no new traffic goes to that build. A recording of someone playing is a playtest: transcribe, break down into facts / tester opinions / author decisions in `design/feedback/`, add findings to the backlog. Fix by slices the author feels by hand ([[feedback-no-whole-mechanic]], [[feedback-mechanic-pipeline]]). The author decided on the recording that the mechanic itself stays hard — do not propose simplifying the controls. (My reading: content about the process itself, like the failure post, may still go out.) See [[feedback-reactor-implementer-8020]].
