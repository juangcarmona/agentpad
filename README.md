# AgentPad

Turn a **[Logitech MX Creative Keypad](https://link.amazon/B08f9yW2Y)** *(affiliate link)*—and optional **MX Creative Dialpad**—into a live mission-control deck, interactive A/B/C prompt pad, MCP server, and launcher for your AI coding agents on **macOS** and **Windows**.

Stop hunting through a dozen terminal tabs to see which agent finished and which one is waiting on a question. AgentPad gives every session and sub-agent its own live LCD key, lets you answer multiple-choice agent questions straight from physical buttons, and turns into a one-tap **Launchpad** whenever nothing is running.

![AgentPad modes on the MX Creative Keypad](docs/screenshot.png)

## Why AgentPad

- **Live multi-agent triage:** Works automatically with **Claude Code**, **Codex CLI**, **Antigravity CLI (`agy`)**, and **Gemini CLI**, plus Cursor, Aider, Copilot, or custom agents via MCP and CLI.
- **Physical A/B/C question deck (`★ REC`):** When an agent calls `agentpad_ask` (MCP) or `agentpad ask` (CLI), the 9 keys morph into an interactive choice deck with the recommended option highlighted in green—tap a key to answer without touching your keyboard.
- **One press jumps to the right terminal:** Focuses the exact tab in **iTerm2** or **Terminal.app** on macOS, or the owning **Windows Terminal / PowerShell / IDE** window on Windows.
- **MX Creative Dialpad support (opt-in):** Spin the large dial to scrub across active agents or highlight choices `A–G`; roll the horizontal roller to steer agent **effort** (`fast`..`max`), **autonomy** (`plan`..`autopilot`), or keypad **calm/FPS**; bind a tactile corner button to **Accept ★ Recommended** in one blind press.
- **Idle Launchpad:** When nothing is running, the nine keys launch **Claude**, **Antigravity**, **Codex**, **GitHub Copilot**, **Gemini**, **Cursor**, **VS Code**, **iTerm2 / Windows Terminal**, and **Terminal / PowerShell**.

| Live Triage Board | Interactive Question Deck | Full-Pad 9-Key Show |
| :---: | :---: | :---: |
| ![Live board](docs/board.gif) | ![Question deck](docs/question.png) | ![Giant cat across all 9 keys](docs/giant.gif) |

| Key state | What it means |
|---|---|
| **Blue comet + campfire** | Working. Flames scale with tool-call velocity (optional `0–100%` progress bar underneath). |
| **Amber glow + napping cat** | Waiting on you. Escalates to **red + waving cat** after 2 min. |
| **Question card + `A..G` keys** | Interactive multiple-choice prompt (`REC` marks the recommended choice; key 9 types in terminal). |
| **Green outline + sparkles** | Finished. Shows the summary; sub-agents fade out over 10 min. |
| **Red outline + smoke** | Stopped with an error (rate limit, API failure, failed `agentpad run`). |
| **`+N` on key 9** | Overflow when > 9 agents are active. Press to page; waiting agents auto-swap onto page 1. |

## Hardware & Requirements

- **[Logitech MX Creative Keypad](https://link.amazon/B08f9yW2Y)** *(Amazon affiliate link — supports this open-source project at no extra cost to you)*, MX Creative Console (Keypad + Dialpad), or Loupedeck Live / CT
- [Logi Options+](https://www.logitech.com/software/logi-options-plus.html) **6.4+** (macOS or Windows)
- **macOS:** `jq` (`brew install jq`) · **Windows:** PowerShell 5.1+ or 7+ (built in, no `jq` needed)

## Quickstart

### 1. Install (Prebuilt Release — no .NET SDK needed)

**macOS:**
```bash
curl -fsSL https://github.com/rickcrawford/agentpad/releases/latest/download/agentpad-macos.tar.gz | tar -xz
cd agentpad-*
bash scripts/install.sh --with-mcp     # wires hooks, registers MCP server, opens AgentPad.lplug4
```

**Windows (PowerShell):**
Download `agentpad-windows.zip` from [GitHub Releases](https://github.com/rickcrawford/agentpad/releases/latest), extract it, and run:
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

### 2. Map Keys (and Optional Dialpad) in Logi Options+

1. **MX Creative Keypad:** Under **AgentPad → Agent keys**, drag **Agent 1 … Agent 9** onto the nine LCD keys in order.
2. **MX Creative Dialpad (optional):** Under **Agent dialpad**, assign **Scrub agents & choices** to the large dial, **Agent effort roller** (or **Autonomy mode roller** / **Keypad calm roller**) to the horizontal roller, and **Accept recommended / Next waiting** + **Confirm choice** to the tactile buttons.
3. Restart running agent sessions to pick up hooks, or preview immediately with `bash scripts/demo.sh`.

## MCP Server & `agentpad` CLI

Register the zero-dependency stdio MCP server (`bash scripts/install.sh --with-mcp`, or `claude mcp add agentpad -- ~/.agentboard/bin/agentpad mcp`, or `agentpad mcp-config`) to give any MCP agent five hardware tools:

- `agentpad_ask` — ask a multiple-choice question (`A–G`) with `recommended` highlight on the keypad and wait for the user's button press.
- `agentpad_confirm` — 1-tap `Approve` (`★ REC`) / `Reject` hardware confirmation.
- `agentpad_status` — report `working` / `wait` / `done` / `error` + optional `0–100%` `progress` bar and sub-agent `parent_id` / `role`.
- `agentpad_get_steering` — read physical Dialpad `mode` (`plan` | `careful` | `standard` | `autopilot`) and `effort` (`fast` | `balanced` | `deep` | `max`).
- `agentpad_list_agents` — inspect all active agent sessions and pending questions.

Or call the `agentpad` CLI directly from any script, hook, or agent (`~/.agentboard/bin` on `PATH`):

```bash
agentpad working "migrating schema" --progress 60 --tool cursor
CHOICE=$(agentpad ask "Session store?" "Redis" "Postgres" "Memory" --recommended 0)
agentpad confirm "Deploy to staging?" && make deploy
agentpad mode                                # prints {"mode":"standard","effort":"balanced"}
agentpad run --name nightly --tool ci -- make test
```

See [docs/AGENT_INSTRUCTIONS.md](docs/AGENT_INSTRUCTIONS.md) for prompt snippets and JSON schemas.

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

## Build from Source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
dotnet run --project tests/AgentPad.Tests     # 28 core, prompt, dialpad & adversarial unit tests
bash tests/hooks-test.sh                      # 44 hook, CLI, ask & MCP integration tests
dotnet build -c Release src/AgentPadPlugin    # builds & hot-reloads into Logi Plugin Service
bash scripts/pack.sh                          # packages dist/AgentPad.lplug4 + macOS/Windows bundles
```

AI / LLM discovery: [AGENTS.md](AGENTS.md) · [llms.txt](llms.txt).

## Credits & License

Plugin packaging follows Logitech's [Actions SDK](https://github.com/Logitech/actions-sdk).
Released under the **MIT License** — see [LICENSE](LICENSE).
