#!/usr/bin/env bash
# AgentPad one-line installer for macOS:
#   curl -fsSL https://raw.githubusercontent.com/rickcrawford/agentpad/main/install.sh | bash
set -euo pipefail

# If invoked from a local git clone or extracted release folder, delegate directly.
if [ -n "${BASH_SOURCE[0]:-}" ]; then
  SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" 2>/dev/null && pwd || true)"
  if [ -n "$SCRIPT_DIR" ] && [ -f "$SCRIPT_DIR/scripts/install.sh" ] && [ -f "$SCRIPT_DIR/hooks/agent-status" ]; then
    exec bash "$SCRIPT_DIR/scripts/install.sh" --with-mcp "$@"
  fi
fi

REPO="${AGENTPAD_REPO:-rickcrawford/agentpad}"
BASE_URL="${AGENTPAD_RELEASE_URL:-https://github.com/$REPO/releases/latest/download}"
DEST="$HOME/.agentboard/release"
TMP_DIR="$(mktemp -d "${TMPDIR:-/tmp}/agentpad-install.XXXXXX")"
trap 'rm -rf "$TMP_DIR"' EXIT

if ! command -v jq >/dev/null 2>&1; then
  if command -v brew >/dev/null 2>&1; then
    echo "==> Installing jq via Homebrew..."
    brew install jq
  else
    echo "AgentPad needs jq. Install Homebrew (https://brew.sh) and run: brew install jq" >&2
    exit 1
  fi
fi

echo "==> Downloading AgentPad release..."
curl -fsSL "$BASE_URL/agentpad-macos.tar.gz" -o "$TMP_DIR/agentpad-macos.tar.gz"
curl -fsSL "$BASE_URL/SHA256SUMS" -o "$TMP_DIR/SHA256SUMS"

EXPECTED="$(awk '$2 == "agentpad-macos.tar.gz" || $2 == "*agentpad-macos.tar.gz" { print $1; exit }' "$TMP_DIR/SHA256SUMS")"
if [ -z "$EXPECTED" ]; then
  echo "Could not find checksum for agentpad-macos.tar.gz in SHA256SUMS" >&2
  exit 1
fi
if command -v shasum >/dev/null 2>&1; then
  ACTUAL="$(shasum -a 256 "$TMP_DIR/agentpad-macos.tar.gz" | awk '{ print $1 }')"
else
  ACTUAL="$(sha256sum "$TMP_DIR/agentpad-macos.tar.gz" | awk '{ print $1 }')"
fi
if [ "$EXPECTED" != "$ACTUAL" ]; then
  echo "Checksum mismatch for agentpad-macos.tar.gz (expected $EXPECTED, got $ACTUAL)" >&2
  exit 1
fi

mkdir -p "$DEST"
chmod 700 "$HOME/.agentboard" 2>/dev/null || true
rm -rf "$DEST/current"
mkdir -p "$DEST/current"
tar -xzf "$TMP_DIR/agentpad-macos.tar.gz" -C "$DEST/current" --strip-components=1

exec bash "$DEST/current/scripts/install.sh" --with-mcp "$@"
