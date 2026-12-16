---
name: voice-keep-original-sound
description: "Long episodes: author preferred the untouched mic track + normal music level over an EQ/denoise/compressor chain (ep06, 2026-11-26)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 09813efd-e40b-4e4e-a2ce-a4dfbfd4e485
  modified: 2026-11-26T12:29:16.220Z
---

On 2026-11-26 (ep06) the author asked to raise voice quality ("как будто шум на фоне", mic not pleasant). I remixed with highpass, afftdn, low-mid cut, presence and air boost, de-esser, compressor, and music 5 dB quieter. After comparing both files he picked the old sound: «вот это норм».

**Why:** about the processed version he said «это слишком свистит и шипит». The presence boost (+4.5 dB at 3.4 kHz) and air shelf (+6 dB at 7.5 kHz) were too much; the plain OBS chain (see [[obs-multitrack-recording]]) is what he had already tuned and approved.

**How to apply:** keep the voice from track 2 as is and the music at the ep05/ep06 levels (`music_db` -18, segments -10..-15). Don't add a voice FX chain by default. If he complains about sound again, offer one small change at a time with an A/B file instead of a full chain. The builder still supports optional `voice_fx` and `music_trim` keys in `edit.json` ([[low-power-rendering]]).
