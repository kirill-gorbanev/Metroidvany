---
name: obs-multitrack-recording
description: "Since 2026-11-14 OBS recordings in D:\\obs_vv have 3 audio tracks — 1 mix, 2 mic only, 3 desktop (game+Discord); final mic chain"
metadata:
  node_type: memory
  type: project
  originSessionId: a308d2b4-efa5-4adc-8fbf-e5cbef0712b8
  modified: 2026-11-14T17:14:23.807Z
---

On 2026-11-14 the author's OBS (D:\AddData\obs-studio, profile/collection «Безымянный») was reconfigured. The final state, which the author confirmed sounds OK:
- Recording quality "Small" instead of "same as stream". Three audio tracks: 1 = mix (what goes to the stream), 2 = mic only (fifine USB), 3 = desktop only.
- Mic chain: RNNoise → gain +5 → expander (disabled; only for streaming without headphones) → compressor 3:1 −20 dB +5 → limiter −1.5. Voice comes out ≈ −17.7 LUFS and the game ≈ −30 LUFS.
- Desktop audio uses device "default" (follows headphones/speakers), has no filters, and its fader is at −10 dB.
- Tried and rejected: ducking the game under the voice and an aggressive expander. They caused audible pumping and choppy word starts, and the author said quality "dropped sharply". Don't bring them back.
- The original chain had compressed the mic with desktop audio as its sidechain, which made the voice −27…−31 LUFS. Backups are in %APPDATA%\obs-studio\backup-before-claude-2026-11-14.
- The author now streams with Bluetooth JBL Tune 520BT headphones (A2DP Stereo). The headset's Hands-Free mic must not be selected anywhere.

**Why:** speaker bleed into the mic, too quiet a voice, and weak shorts audio.
**How to apply:** when cutting shorts from recordings made after this date, take the voice from audio track 2 (`-map 0:a:1`) and the game from track 3. See [[shorts-performance-baseline]].

**Conversations (2026-11-23, ep.4):** when the author talks with someone through the PC, the other voice is clean on track 3 but also bleeds into track 2 at 11–38 ms variable lag. The author rejected the bleed-only sound («в записи должно было быть отлично»). Don't sum tracks (comb/echo); switch instead: where track 3 > −45 dB and the mic isn't clearly louder, duck the mic to 15% and use track 3 gained to ≈ −20 dBFS. Also transcribe track 3 separately to tell speakers apart. Script lives in `D:\obs_vv\long\2026-11-22_ep04` (voice48_mic.wav → voice48.wav).
