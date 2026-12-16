---
name: low-power-rendering
description: "Author's electrical circuit can't take full PC load — run whisper/renders light (few threads, GPU encode, low priority)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 168a33a0-51b0-4a8c-abaf-7902092a2d99
  modified: 2026-11-26T11:43:57.832Z
---

On 2026-11-19, while I was editing, the author said their electrical circuit can't handle the voltage under full load. They asked me to work without loading the PC heavily.

**Why:** the circuit trips or struggles when the CPU runs at full load. whisper with 24 threads was running at the time.

**How to apply:**
- Never run whisper or ffmpeg on all 28 threads. Use `-t 4` or less for whisper.
- For ffmpeg, use `-threads 2 -filter_threads 1` with `-hwaccel cuda` and h264_nvenc, at BELOW_NORMAL priority.
- Avoid repeated full re-transcriptions. Use energy islands from `db20.json` instead.

The episode-1 builder is `D:\obs_vv\long\2026-11-19_20-17-10\build\build.py` + `edit.json`. See [[long-video-edit-style]].

**Speed fix (2026-11-24, ep05):** the per-part render must pass `-t <part source length>` before `-i`; without it ffmpeg's `select` keeps decoding the whole recording to its end, giving 0.1x speed instead of ~4x. Ep05 builder: `D:\obs_vv\long\2026-11-24_ep05\build\build.py` + `edit.json` (adds step tags, ask box, notes, goal badge, smooth zooms, UI sfx). Ep05 renders use 4 threads after the author asked to speed up.

**Ep06 (2026-11-26):** newest builder is `D:\obs_vv\long\2026-11-26_ep06\build\build.py` + `edit.json`; start from it, not ep05. It fixes the zoom pan (ep05 push-ins stayed near frame centre because crop's `iw` is frozen at 1920). Several recordings are joined into `combined.mkv` first (`src.txt`), helpers `prep.py` (db20) and `words2w.py` (w.json, lines.txt) sit in the episode folder. After a render, re-transcribe the draft audio to check that cuts don't clip words.
