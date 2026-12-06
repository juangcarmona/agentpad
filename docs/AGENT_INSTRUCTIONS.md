# Putting any agent on AgentPad

Claude Code, Codex, Antigravity CLI and Gemini CLI are wired up automatically by
`scripts/install.sh`, using their own hooks. Anything else can report itself with the `agentpad`
CLI: Cursor, Aider, Cline, Goose, your own agent framework, a CI job, a long script.

There are two ways to do it.

## 1. Tell the agent to do it (paste into its instructions)

Paste this block into the agent's instruction file: `AGENTS.md`, `CLAUDE.md`, `.cursor/rules`,
`.clinerules`, `CONVENTIONS.md` for Aider, or a system prompt. Change `--tool` to the agent's name.

```markdown
## Status keypad

I watch your progress on a status keypad. Report your state with the `agentpad` command
(it's quick, prints nothing, and never fails the task; if it's missing, carry on without it):

- When you start or resume work: `agentpad working "<one-line task>" --tool cursor` (add `--progress 0..100` when progress is measurable)
- When asking a multiple-choice question (2 to 7 options): `agentpad ask "<short question>" "<Option A>" "<Option B>" --recommended 0 --tool cursor`
- When asking a yes/no confirmation: `agentpad confirm "<short question>" --tool cursor`
- Before you stop for free-form input: `agentpad wait "<the question, short>" --tool cursor`
- When you finish: `agentpad done "<one-line result>" --tool cursor`
- If you give up or hit an error you can't fix: `agentpad error "<short reason>" --tool cursor`
- Before starting a big task, check the user's Dialpad steering preference: `agentpad mode` (`mode` + `effort`)
- For a long command, wrap it so the keypad shows activity: `agentpad run --tool cursor -- <command>`

If you start helper agents or parallel tasks, give each one its own key:
`agentpad working "<task>" --tool cursor --parent cursor-<folder> --id <short-unique-id> --role <role>`
and report `done` with the same `--parent`, `--id` and `--role` when it ends.
```

Agents follow this well but not perfectly: they sometimes forget the `wait` call. For agents
that support hooks, prefer hooks (option 2 below, or the installer).

## 2. Call it from code, hooks or scripts

```bash
agentpad working "indexing repo"          # running; each call also counts as activity
agentpad wait "approve the migration?"    # needs you
agentpad done "indexed 1,204 files"       # finished
agentpad error "rate limited"             # stopped
agentpad end                              # remove from the pad

agentpad run --name "nightly" --tool ci -- make test   # wrap a command: output passes
                                                       # through, exit code is preserved
```

Options, or the same thing as environment variables:

| Option | Env var | Meaning |
|---|---|---|
| `--id` | `AGENTPAD_ID` | Which agent this is. Default: `<tool>-<folder name>`. Use the same id on every call. |
| `--tool` | `AGENTPAD_TOOL` | Tool name; its first letter goes on the key's badge. Default `agent`. |
| `--name` | `AGENTPAD_NAME` | Title on the key. Default: the folder name. |
| `--parent` | `AGENTPAD_PARENT` | Show this agent as a sub-agent of that id. |
| `--role` | `AGENTPAD_ROLE` | Sub-agent title, e.g. `reviewer`. |

Setting the variables once, e.g. `export AGENTPAD_TOOL=aider` in the shell you launch the
agent from, keeps the calls short.

### Agent CLIs that have their own hooks

If a tool can run a command on its own events, point those events at the hook script. It
understands the Claude Code, Codex, Gemini CLI and Antigravity payload shapes, so any tool that
copies one of those formats works as is:

```bash
# macOS / Linux:
~/.agentboard/bin/agent-status <toolname>    # hook JSON on stdin

# Windows PowerShell:
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "$HOME\.agentboard\bin\agent-status.ps1" <toolname>
```

### The file format, for anything else

Each agent is one JSON file in `~/.agentboard/slots/<id>.json`, written atomically (write a
temp file, then rename it):

```json
{ "tool": "mybot", "kind": "session", "session": "mybot-1", "project": "billing",
  "state": "running", "detail": "running tests", "ts": 1765040000, "since": 1765039900,
  "beats": [1765039990, 1765039998], "tty": "/dev/ttys004", "pid": 4242 }
```

- `state` is one of `running`, `needs_you`, `done`, `error` or `idle`.
- `beats` is a list of recent activity timestamps; they feed the fire animation.
- `pid` is optional. If you set it, the key disappears when that process exits.
- For a sub-agent, set `"kind": "subagent"`, the parent's `session`, and an `agent_type`.
