# AGENTS.md

This file serves two audiences:
1. **Agents running on a machine with AgentPad installed** (how to report your status to the user's keypad).
2. **Agents contributing to the AgentPad repository** (architecture, invariants, build, and test commands).

---

## 1. Reporting Your Status to AgentPad

If `agentpad` is on `PATH` (or in `~/.agentboard/bin/agentpad`), report task lifecycle events so the user can monitor progress and answer prompts from their Logitech MX Creative Keypad. Every call is fast, silent, and non-blocking; if `agentpad` is not installed, ignore and continue.

```bash
agentpad working "<short task>" --tool <your-tool-name>
agentpad wait "<short approval question>" --tool <your-tool-name>
agentpad done "<one-line summary>" --tool <your-tool-name>
agentpad error "<short failure reason>" --tool <your-tool-name>
agentpad run --tool <your-tool-name> -- <long-command>
```

For parallel sub-agents, pass `--parent <parent-session-id> --id <unique-sub-id> --role <role-name>` on `working` and `done`. Note: Claude Code, Codex CLI, Antigravity CLI (`agy`), and Gemini CLI already report automatically when installed via `scripts/install.sh` or `scripts/install.ps1`.

---

## 2. Contributing to AgentPad

### Architecture Map

- `src/AgentPad.Core/` — **Pure .NET 10 library with zero external or native dependencies.**
  - `Canvas.cs` — Signed-distance-field (SDF) anti-aliased rasterizer + minimal CRC32/ZLib PNG encoder.
  - `KeyFace.cs` & `Whimsy.cs` — Stateless key renderer (`KeyFace.Render`), campfire heat math, chibi cat animations, and full-pad 9-key Giant Cat show.
  - `Shows.cs` — Cross-key `Choreographer` and `ShowRenderer` (`GiantCat`, `CatParade`, `ShootingStar`, `Confetti`).
  - `Launchpad.cs` — Idle-state 9-key Launchpad catalog, custom vector icons, and macOS/Windows app & terminal launching.
  - `Board.cs` & `SlotStore.cs` — Sticky 9-key slot assignment, urgency preemption, overflow paging, dead-PID cleanup, and TTL expiration.
  - `AgentHub.cs` — FileSystemWatcher + 1 Hz refresh (with dirty-signature diffing so idle keys push zero USB frames) + animation clock.
  - `TerminalFocus.cs` — Focuses `iTerm2`/`Terminal.app` tabs by TTY on macOS (`osascript` via `argv`) and terminal/IDE windows by PID ancestry on Windows (Win32 `EnumWindows` + `SetForegroundWindow`).
- `src/AgentPadPlugin/` — Thin Logi Actions SDK (`Loupedeck`) wrapper. Compiles `AgentPad.Core` sources directly into one `AgentPadPlugin.dll`. Uses local `PluginApi.dll` when Logi Options+ is installed, `LogiPluginApi` from NuGet in CI, or `tools/PluginApiStub` when `-p:StubPluginApi=true`.
- `hooks/` — `agent-status` + `agentpad` (macOS/Linux `bash` + `jq`) and `agent-status.ps1` + `agentpad.ps1` + `agentpad.cmd` (Windows PowerShell, zero external dependencies).
- `scripts/` — `install.sh` (macOS), `install.ps1` (Windows), `pack.sh` (release bundler), `demo.sh`.

### Non-Negotiable Engineering Invariants

1. **Hooks must never break an agent:** `agent-status` and `agent-status.ps1` must print **nothing** to stdout (some CLIs parse hook stdout), never block, write slot files atomically under a per-key lock/mutex, and **always exit `0`**.
2. **Zero command/script injection:** Never interpolate untrusted strings (`tty`, `cwd`, `project`, `detail`) into AppleScript, `sh -c`, or PowerShell source strings. Always pass arguments via `ProcessStartInfo.ArgumentList` / `osascript` `argv` or strict single-quoted literal escaping.
3. **Zero idle USB chatter:** `AgentHub.Refresh()` must only emit `KeyChanged` for keys whose visual signature actually changed.
4. **Keep `AgentPad.Core` dependency-free:** Do not add NuGet packages to `AgentPad.Core`; single-DLL deployment keeps `.lplug4` tiny and cross-platform.

### Build & Verification Commands

Run all three checks before committing:

```bash
# 1. C# unit, renderer, launchpad & adversarial tests (26 tests)
dotnet run --project tests/AgentPad.Tests

# 2. Shell hook, CLI & injection-safety tests (40 tests)
bash tests/hooks-test.sh

# 3. Plugin Release compile check (works without Logi Options+ installed)
dotnet build -c Release -p:StubPluginApi=true src/AgentPadPlugin/AgentPadPlugin.csproj
```

To regenerate documentation GIFs/PNGs (`docs/*.gif`, `docs/launchpad.png`):

```bash
dotnet run --project tests/AgentPad.Tests -- preview /tmp/agentpad-frames
python3 tools/preview.py /tmp/agentpad-frames docs/
rm -f docs/contact-sheet.png
```
