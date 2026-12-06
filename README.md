# AgentPad

Nine live keys for your coding agents and their sub-agents, on a Logitech MX Creative Keypad.

![The board](docs/board.gif)

Each key is one agent or sub-agent (Claude Code, Codex, Antigravity CLI, Gemini CLI, or anything
that calls the `agentpad` CLI). It shows what that agent is doing, and pressing the key jumps to
its terminal tab.

| Key looks like | Meaning |
|---|---|
| Blue light circling the edge, campfire | Working. The fire grows with every tool call and dies down to embers when nothing's happening, so a low fire on a running agent means it's probably stuck. |
| Amber glow, a cat napping with z's | Waiting on you (permission prompt, question). After 2 minutes the key turns red and the cat wakes up and waves. |
| Green outline, checkmark, sparkles | Finished. The summary shows under the title. Finished sub-agents fade out over 10 minutes. |
| Red outline, smoke | Stopped with an error (rate limit, API failure, a failed `agentpad run`). |
| Grey | Idle. |
| `+3` on key 9 | More agents than keys. Coloured dots show the hidden ones' states; press to page through them. |

Agents keep their key, so the pad doesn't reshuffle under your finger. With more than 9 agents,
one that needs you swaps in for the least important visible agent.

**Shows across all nine keys.** When every agent has been busy for a while, all nine keys fuse into
one giant screen where a huge chibi cat pops up, tracks a bouncing ball of yarn, kneads with pink
toe-beans and purrs—or a cat and kitten parade across the rows, or a shooting star sweeps over the
pad. When the last busy agent finishes, confetti falls. Shows never play while something needs you.

![Giant cat across all 9 keys](docs/giant.gif)

![Cat parade](docs/parade.gif)

## Setup (Mac)

You need: an MX Creative Keypad, [Logi Options+](https://www.logitech.com/software/logi-options-plus.html)
6.4 or newer, and `jq` (`brew install jq`).

### Option A: Prebuilt release (no .NET SDK needed)

Download `agentpad-macos.tar.gz` from [GitHub Releases](https://github.com/rickcrawford/agentpad/releases/latest), extract it, and run:

```bash
curl -fsSL https://github.com/rickcrawford/agentpad/releases/latest/download/agentpad-macos.tar.gz | tar -xz
cd agentpad-*
bash scripts/install.sh            # installs hooks + opens AgentPad.lplug4 in Logi Options+
```

### Option B: Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
# 1. Hooks: wires up every agent CLI it finds (backs up each config file first)
bash scripts/install.sh --hooks-only   # --dry-run to preview, --uninstall to remove

# 2. Plugin: builds, links into the Logi Plugin Service and reloads it
dotnet build -c Release src/AgentPadPlugin
```

3. **Put the keys on the keypad.** In Options+, select the keypad and pick the profile you want.
   *All applications* puts it everywhere; a Terminal or iTerm2 profile shows it only there. Under
   **AgentPad** in the action list, drag **Agent 1 … Agent 9** onto the nine keys in order.
4. **Try it without agents:** `bash scripts/demo.sh` puts a pretend team on the pad for 90 seconds.
5. Restart any agent sessions that were already running, so they pick up the hooks.

The first time you press a key, macOS asks whether *Logi Plugin Service* may control Terminal
(or iTerm2). Allow it: that's how the key jumps to the right tab.

### Extra actions

These are in the same action list, under *Agent tools* and *Agent fun*. Put them on a second keypad
page, or on the two buttons below the screen if your Options+ version lets you remap those.

- **Next waiting agent**: jumps to the agent that has waited longest. Press again for the next one.
  The key shows how many agents are waiting.
- **Clear finished**: clears done and idle agents off the pad. They come back on their next event.
- **Big cat (all 9 keys) / Cat parade / Shooting star / Confetti**: play a show now.

## Other agents: the `agentpad` CLI

Anything can put itself on the pad: Cursor, Aider, your own agent, CI jobs, long scripts.

```bash
agentpad working "refactoring auth" --tool cursor
agentpad wait "OK to drop the users_old table?"
agentpad done "auth refactored, tests green"
agentpad run --name nightly --tool ci -- make test     # wraps a command and reports it
```

[docs/AGENT_INSTRUCTIONS.md](docs/AGENT_INSTRUCTIONS.md) has a block you can paste into an
`AGENTS.md`, `CLAUDE.md` or Cursor rules file, so an agent reports its own status. It also covers
sub-agents, environment variables and the file format.

## What each tool reports

| | Working | Needs you | Done | Error | Sub-agents |
|---|---|---|---|---|---|
| Claude Code | ✓ | ✓ permission prompts, questions | ✓ with last message | ✓ API failures | ✓ each gets its own key |
| Codex CLI | ✓ | only if your version has a permission hook (it shows in `/hooks`) | ✓ with last message | | |
| Antigravity CLI | ✓ | ✗ agy has no approval event | ✓ | ✓ | |
| Gemini CLI | ✓ | ✓ tool permission notifications | ✓ | | |
| `agentpad` CLI | ✓ | ✓ | ✓ | ✓ | ✓ `--parent` |

Jumping to a terminal tab works in **Terminal.app** and **iTerm2**, which tell AppleScript which tab
owns which terminal. Ghostty, Warp and VS Code's terminal don't, so in those the key shows status
but can't focus the tab.

## Settings

Optional `~/.agentboard/config.json`:

```json
{ "fps": 10, "animations": true, "shows": true, "banners": false }
```

- `fps`: animation frame rate (2–30). Lower it if the keypad stutters.
- `animations: false`: keeps the colours but freezes the motion.
- `shows: false`: turns off the cross-key shows.
- `banners: true`: also posts a macOS notification when something needs you.

## How it works

```
agent hooks / agentpad CLI ──► hooks/agent-status ──► ~/.agentboard/slots/<agent>.json
                                                              │  (watched)
MX Creative Keypad ◄── Logi Plugin Service ◄── AgentPad plugin: board + renderer
```

- `hooks/agent-status` turns each tool's hook payload into one small JSON file per agent or
  sub-agent. It writes atomically, makes the file owner-only, prints nothing and always exits 0,
  so it can never break an agent.
- `src/AgentPad.Core` reads those files and applies lifecycle rules: it drops crashed sessions
  (dead pid), marks interrupted sub-agents done, ages out old results, keeps keys stable and
  handles overflow. Then it draws each key with a small dependency-free rasterizer: anti-aliased
  shapes to PNG, with text drawn by the SDK on top.
- `src/AgentPadPlugin` is the thin Logi Actions SDK layer: nine slot actions, the utility actions,
  and the animation clock.

## Development

```bash
dotnet run --project tests/AgentPad.Tests                  # core tests (no Logitech SDK needed)
bash tests/hooks-test.sh                                   # hook script + CLI tests
dotnet build src/AgentPadPlugin -p:StubPluginApi=true      # compile check without Logi Options+

# Render the animations to GIFs without a keypad:
dotnet run --project tests/AgentPad.Tests -- preview /tmp/frames
python3 tools/preview.py /tmp/frames docs/
```

To package a `.lplug4` and release tarball locally (or in GitHub Actions via `.github/workflows/build.yml` on `v*` tags):

```bash
dotnet tool install --global LogiPluginTool   # optional locally; used in CI for checksum verification
bash scripts/pack.sh                          # writes dist/AgentPad.lplug4 + dist/agentpad-macos.tar.gz
```

The plugin log is in `~/Library/Application Support/Logi/LogiPluginService/Logs/plugin_logs/AgentPad.log`.

## Credits

The plugin structure follows Logitech's [Actions SDK samples](https://github.com/Logitech/actions-sdk).

## License

MIT — see [LICENSE](LICENSE).
