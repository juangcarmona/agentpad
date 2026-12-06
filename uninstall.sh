#!/usr/bin/env bash
# AgentPad one-line uninstaller for macOS:
#   curl -fsSL https://raw.githubusercontent.com/rickcrawford/agentpad/main/uninstall.sh | bash
set -euo pipefail

# If invoked from a local git clone, use its scripts/install.sh directly.
if [ -n "${BASH_SOURCE[0]:-}" ]; then
  SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" 2>/dev/null && pwd || true)"
  if [ -n "$SCRIPT_DIR" ] && [ -f "$SCRIPT_DIR/scripts/install.sh" ] && [ -f "$SCRIPT_DIR/hooks/agent-status" ]; then
    exec bash "$SCRIPT_DIR/scripts/install.sh" --uninstall "$@"
  fi
fi

REPO="${AGENTPAD_REPO:-rickcrawford/agentpad}"
RAW_URL="${AGENTPAD_RAW_URL:-https://raw.githubusercontent.com/$REPO/main}"

curl -fsSL "$RAW_URL/install.sh" | bash -s -- --uninstall "$@"
