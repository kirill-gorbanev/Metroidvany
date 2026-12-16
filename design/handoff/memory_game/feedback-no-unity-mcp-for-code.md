---
name: feedback-no-unity-mcp-for-code
description: Unity editor is driven by the official Unity CLI (com.unity.pipeline); Unity MCP is disabled for Claude Code since 2026-11-25
metadata:
  node_type: memory
  type: feedback
  originSessionId: 16190ed5-71ac-4854-8468-46b5589682c1
  modified: 2026-11-25T15:58:52.964Z
---

Author 2026-11-25: «отключай [MCP] и закоммить» — one channel to drive the editor: the official **Unity CLI** (`unity`, `C:\Users\Kirill\AppData\Local\Unity\bin\unity.exe`), with the Pipeline package `com.unity.pipeline` installed in MetroidvanyGame. Unity MCP stays in `.mcp.json` but is disabled via `"disabledMcpjsonServers": ["UnityMCP"]` in `.claude/settings.json` (remove that line to re-enable, e.g. for map work if the author asks).

**Why:** two control channels to one editor behaved like two sources of truth; MCP kept refusing connections on Unity restarts and dropping sessions, and its 49 tools filled context. The CLI's own guide recommends it over MCP when a shell exists.

**How to apply:**
- `unity status` (state ready), `unity recompile`, `unity command editor.playmode start|stop`, `unity command script eval --code '<C#>'` (call from bash; PowerShell mangles quotes; long code via `--file`), `unity test`, `unity commands --grep <words>`.
- If `unity status` is empty / exit 12: `unity pipeline editors`; the Pipeline server may not autostart when Unity is unfocused → menu Window → Pipeline → Start Server.
- Sim scripts still guard isPlaying + hero started ([[feedback-mcp-sim-guard]]); don't run sims while the author is in Play.
