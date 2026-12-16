---
name: long-video-edit-style
description: "How the author wants long narrated YouTube videos edited: story-like dissolves, no transition sounds or effects, tight pauses, no end title"
metadata:
  node_type: memory
  type: feedback
  originSessionId: a308d2b4-efa5-4adc-8fbf-e5cbef0712b8
  modified: 2026-11-15T17:06:36.286Z
---

This applies to long YouTube videos the author narrates over a Figma board of pictures with red mono captions, such as the «Правда о …» series. Version 1 of «Правда о еде» on 2026-11-15 had a whoosh on every slide, slide-in transitions and booms. The author rejected it as "like a PowerPoint presentation, but this is a story", said it gets annoying, and said not to pile on effects or fly-throughs. They also said pauses were uneven (some fine, some long), that the pace was too low, and that a «Продолжение следует...» end title is not wanted.

**Why:** the author treats these videos as stories, not slide decks. Visible transitions and sound effects break the narration.

**How to apply:**
- Soft dissolves of about 0.5 s that finish as the new phrase starts.
- No sounds on transitions.
- No punch zooms or slides.
- Captions fade in rather than type out.
- Long-held pictures get story-driven reframes: a wide shot, then a close-up on the detail the phrase is about.
- Compress every pause in proportion (breaths count as pauses; −33 dB threshold) to roughly 0.16–0.42 s.
- Voice at 1.08x.
- End with a fade to black, with no end title.

The builder is `D:\obs_vv\long\2026-11-15_21-17-33\build\long.cjs` with `edit.json`. Related: [[shorts-performance-baseline]].
