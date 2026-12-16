---
name: project-autonomy-direction
description: Where the production process is headed — local AI running routine by instruction; high-risk bets welcome; Claude publishes for the author, never spends money; declarative fuse
metadata:
  type: project
---

Stated by the author on 2026-12-14:

- **Goal: move routine to a local AI.** After the process is polished with the expensive model, a local model should do montage, articles and "everything else, maybe even code" by instruction. Build toward it in layers that support each other; do NOT start by simulating a local model ("это тупо").
- **Risk:** «мы можем идти на любой риск, запустить самую тупую идею буквально» — high stakes for the biggest reward.
- **Auto-publishing:** he does not want to spend effort on copy-paste; I should publish wherever he is registered. **Money is forbidden at every level** — never use his money or payment methods.
- **Declarative tasks** are, in his words, 90 % of the slow and stupid mistakes and re-checks; he wants a fuse for them.

**Why:** he is the bottleneck and the expensive model is a cost; both must shrink over time.

**How to apply:** what I do by hand twice becomes a script; what he decides once becomes a recorded reference (`etalons` in `D:\Metroidvany\design\marketing\state.json`); write instructions a weak model can follow. Include one cheap wild bet per release. Publishing: I do it in the browser after his "да, публикуй" for that specific package in the current conversation (my own limit: one yes per release, not a standing permission; scheduled tasks never publish); private first, check, then public. On 2026-12-14 the built-in browser had no sign-in on YouTube, itch or DTF, and itch showed a bot check only he can pass. See [[feedback-reactor-implementer-8020]], [[reference-video-project-knowledge]].

Update 2026-12-15: publishing works through Claude in Chrome, not the built-in browser. The author installed the extension in Google Chrome on this PC that day; two browsers are connected to the account, so first call `list_connected_browsers` and `select_browser` the one with `onThisComputer: true` (the other is on another device and has none of his sign-ins). itch page edit done this way: rich-text fields are edited by toggling the editor's HTML mode, selecting all in the code view and typing the HTML (setting the hidden textarea does not stick). I wrongly told him the tab was in Yandex Browser from a process list alone; check the browser list before guessing.

Same day: YouTube Studio and DTF are signed in in that Chrome too. Studio stats read fine with `get_page_text` at `studio.youtube.com/video/<id>/analytics/tab-overview/period-default` and `.../tab-reach_viewers/...`; editor at `.../edit`. DTF: resize the window to ~1400 wide (narrow layout hides «Написать»), click «Написать», type title, Enter, paragraphs; the draft autosaves. Uploading a video file has not been tried.

DTF editor notes (2026-12-15): never press Escape in the editor, it closes the whole modal (draft is kept); close with the X button. `type` with "\n" makes separate paragraphs, so a whole article goes in one call. A new empty block is not saved, so reopen the draft at `dtf.ru/id293242?modal=editor&action=edit&id=<id>` and continue from the last text line. Topic: click the «Без темы» line under the author name, type the name, pick it. Images cannot be added by me: «Фото или видео» opens the native Windows file picker and there is no file input in the page; leave `>>> КАРТИНКА N` markers for the author. YouTube: the channel has not passed the one-time check for clickable external links, so description links are plain text until the author completes it.

Media and editing notes (2026-12-15): neither itch nor DTF expose a file input, so images, GIFs and videos are always dragged in by the author; I prepare files and name where each goes. In the DTF editor each paragraph is its own block: ctrl+End only reaches the end of the current block. To append to an article, scroll the modal to the bottom and click the empty area under the last block, then type. A published post shows «Сохранить» instead of «Опубликовать». The author's reference for what attracts: a moving gameplay header (GIF or short clip) on both DTF and itch, and an explicit "подпишись" with a reason in every piece.

Media route (2026-12-16, the author said «Да, клади»): GIFs and pictures of the game go to the orphan branch `media` of the public repo via `bash tools/marketing/media_push.sh <files>`, which prints raw.githubusercontent.com links for `img` tags on itch and links on DTF. Only that branch is pushed; the working branch and its unpushed commits stay private. The permission covers game media only, not code or documents.
