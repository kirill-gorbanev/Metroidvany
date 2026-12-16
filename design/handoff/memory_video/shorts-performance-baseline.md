---
name: shorts-performance-baseline
description: "YouTube Shorts results before the 2026-11-14 restyle (281–1230 views, ~0 comments) and what the new streamer style changed"
metadata:
  node_type: memory
  type: project
  originSessionId: a308d2b4-efa5-4adc-8fbf-e5cbef0712b8
  modified: 2026-11-15T17:06:39.140Z
---

As of 2026-11-14 the author's earlier Shorts (HP AI-RPG clips from the 2026-11-03 stream, pixel game + chat-wall layout) got 281–1230 views and almost 0 comments; the best was the ffmpeg-built audio story «Кровь из глаз» (1230).

On 2026-11-14 five shorts from the FAULT horror stream were rebuilt in a new style with a direct ffmpeg pipeline (`D:\obs_vv\shorts\2026-11-14_17-42-54\build\vshort.cjs`). The style: webcam on top, brightened game below, big word-by-word captions, a 2–3 word hook, punch zooms and sound effects, and a comment question at the end.

First results on 2026-11-15, 1–2 days after posting the new-style shorts: «Код» 1523 views, «Озвучка» 1117, «Кирка» 771–1100 (43% average view), still 0 comments on all of them. The question at the end does not bring comments; the next lever is a pinned first comment plus replying to commenters. Long videos: «Правда о тюрьме» (2:12, a narrated history over a picture board) has 3.9k views, the channel's best long video. «Правда о еде» (2026-11-15) continues that series.

**Why:** the author asked to fix weak stats through editing; the old first frame (tiny sprites, half-screen chat text, small hook) was the main suspect.
**How to apply:** when the author reports stats for the new shorts, compare against this baseline before changing style again. Reuse vshort.cjs for streams with a webcam instead of the editor MCP route. See [[stream-to-shorts-pipeline]].
