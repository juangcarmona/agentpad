# Publishing AgentPad to the Logi Marketplace

AgentPad is packaged to work both as a standalone 1-click install from [Logi Marketplace](https://marketplace.logi.com) and via the GitHub release installers.

## How Marketplace installs work without `curl`

1. **On plugin load (`AgentPadPlugin.Load`):** AgentPad extracts its embedded CLI, hook scripts, and stdio MCP server into `~/.agentboard/bin/` (`%USERPROFILE%\.agentboard\bin\` on Windows). It never modifies files outside `~/.agentboard/` automatically on startup.
2. **One-tap hook & MCP setup (`Setup agent hooks & MCP`):** Pressing **Setup agent hooks & MCP** (available under **AgentPad > Agent tools**, on Page 2 of **AgentPad Workspace (all 9 keys)**, and on Page 2 of `AgentPad-Keypad.lp5`) backs up existing configs to `*.agentpad.bak`, wires Claude Code, Codex CLI, Antigravity CLI, and Gemini CLI hooks + MCP, and writes `AgentPad-Keypad.lp5` and `AgentPad-Dialpad.lp5` into `~/Downloads/AgentPad/` (`%USERPROFILE%\Downloads\AgentPad\` on Windows).
3. **Single-button or full-profile layout:** Users can either drag **AgentPad Workspace (all 9 keys)** onto a single button or install the companion `.lp5` profiles alongside the plugin.

## Artifacts to upload

Every tagged GitHub release (or local run of `bash scripts/pack.sh` with `logiplugintool` installed) produces verified Marketplace assets in `dist/`:

- `dist/AgentPad.lplug4` (verified with `logiplugintool pack` and `logiplugintool verify`; universal `AnyCPU` `.NET` assembly for macOS and Windows)
- `dist/AgentPad-Keypad.lp5` (companion MX Creative Keypad profile)
- `dist/AgentPad-Dialpad.lp5` (companion MX Creative Dialpad profile)

## Submission checklist

1. Download `AgentPad.lplug4`, `AgentPad-Keypad.lp5`, and `AgentPad-Dialpad.lp5` from the latest [GitHub Release](https://github.com/rickcrawford/agentpad/releases/latest) (CI runs `logiplugintool pack` and `logiplugintool verify` on every release).
2. Sign in to Logitech's developer submission portal (via the [Actions SDK Maker Program](https://logitech.github.io/actions-sdk-docs/Getting-started/)).
3. Create a **Plugin** listing and upload `AgentPad.lplug4`:
   - **Display name:** `AgentPad`
   - **Supported OS:** macOS and Windows
   - **Supported devices:** MX Creative Console (Keypad + Dialpad), Loupedeck CT / Live / Live S
   - **Minimum Logi Options+ / Plugin Service version:** `6.4`
   - **Icons & screenshots:** `src/AgentPadPlugin/package/metadata/Icon256x256.png` and `docs/screenshot.png`
   - **Support URL:** `https://github.com/rickcrawford/agentpad/issues`
   - **Source / Home URL:** `https://github.com/rickcrawford/agentpad`
4. Optionally attach `AgentPad-Keypad.lp5` and `AgentPad-Dialpad.lp5` as default / companion profiles so Logi Options+ offers to apply the layout right after installing the plugin.
5. In the reviewer notes, mention:
   - AgentPad uses `HasNoApplication` because terminal coding agents run across Terminal, iTerm2, Windows Terminal, Cursor, and VS Code.
   - `Plugin.Load()` only extracts runtime scripts inside `~/.agentboard/bin/`; modifying `~/.claude/settings.json` or other agent configs only happens when the user explicitly presses **Setup agent hooks & MCP** (and creates `.agentpad.bak` backups first).
   - Reviewers without an active coding agent can run `bash scripts/demo.sh` (or launch an app from the idle Launchpad keys) to test live animations, question cards, and terminal switching immediately.
