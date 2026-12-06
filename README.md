# AgentPad

Turn a **[Logitech MX Creative Keypad](https://link.amazon/B08f9yW2Y)** *(affiliate link)* into a live mission-control deck and launcher for your AI coding agents on **macOS** and **Windows**.

Stop hunting through a dozen terminal tabs to find which agent finished and which one has been waiting five minutes on a permission prompt. AgentPad gives every session and sub-agent its own live LCD key—and turns into a one-tap **Launchpad** whenever nothing is running.

![AgentPad modes on the MX Creative Keypad](docs/screenshot.png)

## Why AgentPad

- **Instant triage across agents:** Works out of the box with **Claude Code**, **Codex CLI**, **Antigravity CLI (`agy`)**, and **Gemini CLI**, plus Cursor, Aider, Copilot, CI jobs, or any script via the `agentpad` CLI.
- **One press jumps to the right terminal:** Focuses the exact tab in **iTerm2** or **Terminal.app** on macOS, or the owning **Windows Terminal / PowerShell / IDE** window on Windows.
- **Idle Launchpad:** When no agents are active, the nine keys launch **Claude**, **Antigravity**, **Codex**, **GitHub Copilot**, **Gemini**, **Cursor**, **VS Code**, **iTerm2 / Windows Terminal**, and **Terminal / PowerShell**.
- **At-a-glance telemetry, not text walls:** Every animation carries signal—a low campfire on a running agent means tool calls stalled; a waking cat means you left a prompt waiting too long.

| Live Triage Board | Full-Pad 9-Key Show |
| :---: | :---: |
| ![Live board](docs/board.gif) | ![Giant cat across all 9 keys](docs/giant.gif) |

| Key state | What it means |
|---|---|
| **Blue comet + campfire** | Working. Flames grow with tool-call velocity and die to embers if an agent stalls. |
| **Amber glow + napping cat** | Needs your input (permission or question). Escalates to **red + waving cat** after 2 min. |
| **Green outline + sparkles** | Finished. Shows the result summary; finished sub-agents fade out over 10 min. |
| **Red outline + smoke** | Stopped with an error (rate limit, API failure, non-zero `agentpad run`). |
| **`+N` on key 9** | Overflow when > 9 agents are active. Press to page; waiting agents auto-swap onto page 1. |
| **App icon + accent pill** | **Idle Launchpad** when nothing is running (or after pressing *Clear finished*). |

When all 3+ agents are busy and nobody needs you, the nine keys occasionally fuse into **one giant 3×3 screen** with a chibi cat tracking a ball of yarn, or run a cat parade / shooting star. When the last busy agent finishes, confetti falls across the pad.

## Hardware & Requirements

- **[Logitech MX Creative Keypad](https://link.amazon/B08f9yW2Y)** *(Amazon affiliate link — supports this open-source project at no extra cost to you)*, MX Creative Console, or Loupedeck Live / CT
- [Logi Options+](https://www.logitech.com/software/logi-options-plus.html) **6.4+** (macOS or Windows)
- **macOS:** `jq` (`brew install jq`) · **Windows:** PowerShell 5.1+ or 7+ (built in, no `jq` needed)

## Quickstart

### 1. Install (Prebuilt Release — no .NET SDK needed)

**macOS:**
```bash
curl -fsSL https://github.com/rickcrawford/agentpad/releases/latest/download/agentpad-macos.tar.gz | tar -xz
cd agentpad-*
bash scripts/install.sh          # wires agent hooks + opens AgentPad.lplug4 in Logi Options+
```

**Windows (PowerShell):**
Download `agentpad-windows.zip` from [GitHub Releases](https://github.com/rickcrawford/agentpad/releases/latest), extract it, and run:
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

### 2. Map the 9 Keys in Logi Options+

1. Open **Logi Options+**, select your keypad, and choose a profile (*All applications* keeps it visible everywhere).
2. In the right-hand action list under **AgentPad → Agent keys**, drag **Agent 1 … Agent 9** onto the nine keys in order.
3. Optional second page (*Agent tools*, *Agent fun*, *Agent launchers*): **Next waiting agent**, **Clear finished**, **Big cat (all 9 keys)**, **Cat parade**, or dedicated **Launch …** buttons.
4. Restart any already-running agent sessions so they pick up the hooks, or preview immediately with `bash scripts/demo.sh`.

## Any Agent or Script: `agentpad` CLI

Add `~/.agentboard/bin` to your `PATH` to put Cursor, Aider, CI, or custom scripts onto the pad:

```bash
agentpad working "refactoring auth" --tool cursor
agentpad wait "Drop users_old table?"
agentpad done "auth refactored, 42 tests green"
agentpad run --name nightly --tool ci -- make test
```

See [docs/AGENT_INSTRUCTIONS.md](docs/AGENT_INSTRUCTIONS.md) for a ready-to-paste `AGENTS.md` / `.cursor/rules` snippet and the `~/.agentboard/slots/<id>.json` wire format.

## Configuration

Optional `~/.agentboard/config.json`:

```json
{
  "fps": 10,
  "animations": true,
  "shows": true,
  "banners": false,
  "launchpad": true,
  "launchpadCwd": "~/projects",
  "launchers": ["claude", "agy", "codex", "copilot", "gemini", "cursor", "vscode", "iterm", "terminal"]
}
```

Built-in launcher IDs: `claude`, `agy`, `codex`, `copilot`, `gemini`, `aider`, `cursor`, `vscode`, `zed`, `windsurf`, `iterm`, `wt`, `ghostty`, `warp`, `terminal`, `pwsh` (or any CLI command in `PATH`).

## Build from Source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
dotnet run --project tests/AgentPad.Tests     # 26 core, renderer & adversarial unit tests
bash tests/hooks-test.sh                      # 40 hook & CLI integration tests
dotnet build -c Release src/AgentPadPlugin    # builds & hot-reloads into Logi Plugin Service
bash scripts/pack.sh                          # packages dist/AgentPad.lplug4 + OS release bundles
```

AI / LLM discovery files: [AGENTS.md](AGENTS.md) · [llms.txt](llms.txt).

## Credits & License

Plugin packaging follows Logitech's [Actions SDK](https://github.com/Logitech/actions-sdk).
Released under the **MIT License** — see [LICENSE](LICENSE).
