#!/usr/bin/env bash
# Builds AgentPad in Release mode and packages distributable artifacts into dist/:
#   dist/AgentPad.lplug4          Logitech Options+ plugin package (macOS & Windows)
#   dist/AgentPad-Keypad.lp5      MX Creative Keypad profile (all 9 keys + Page 2 controls)
#   dist/AgentPad-Dialpad.lp5     MX Creative Dialpad profile (rotary scrubber, effort roller, buttons)
#   dist/agentpad-macos.tar.gz    macOS bundle: AgentPad.lplug4 + bash hooks + installer (no .NET SDK needed)
#   dist/agentpad-windows.zip     Windows bundle: AgentPad.lplug4 + PowerShell hooks + installer (no .NET SDK or jq needed)
#   dist/SHA256SUMS               Checksums for release verification
#
# Usage: bash scripts/pack.sh [version]
set -euo pipefail

HERE="$(cd "$(dirname "$0")/.." && pwd)"
cd "$HERE"

RAW_VERSION="${1:-${GITHUB_REF_NAME:-}}"
if [[ "$RAW_VERSION" =~ ^v?[0-9]+\.[0-9]+\.[0-9]+ ]]; then
  VERSION="${RAW_VERSION#v}"
else
  VERSION="$(awk '/^version:/ { print $2; exit }' src/AgentPadPlugin/package/metadata/LoupedeckPackage.yaml)"
fi

OUT_DIR="$HERE/bin/Release"
DIST_DIR="$HERE/dist"
rm -rf "$OUT_DIR" "$DIST_DIR"
mkdir -p "$DIST_DIR"

# Generate deterministic .lp5 profiles before compiling so embedded resources in AgentPadPlugin.dll match dist/.
python3 scripts/build-profiles.py
cp profiles/AgentPad-Keypad.lp5 profiles/AgentPad-Dialpad.lp5 "$DIST_DIR/"

echo "==> Building AgentPadPlugin ($VERSION)..."
dotnet build -c Release -p:SkipPluginLink=true ${DOTNET_BUILD_ARGS:-} src/AgentPadPlugin/AgentPadPlugin.csproj

# Stamp the release version into the staged package manifest without dirtying the working tree.
YAML="$OUT_DIR/metadata/LoupedeckPackage.yaml"
awk -v ver="$VERSION" '{ if ($1 == "version:") print "version: " ver; else print $0 }' "$YAML" > "$YAML.tmp"
mv "$YAML.tmp" "$YAML"

# Strip debug symbols, XML docs, OS metadata, and any unused transitive native runtimes before packing.
rm -rf "$OUT_DIR/bin/runtimes" "$OUT_DIR/bin/"*.pdb "$OUT_DIR/bin/"*.xml
find "$OUT_DIR" -name '.DS_Store' -delete 2>/dev/null || true

LPLUG="$DIST_DIR/AgentPad.lplug4"
if command -v logiplugintool >/dev/null 2>&1; then
  echo "==> Packing with logiplugintool..."
  logiplugintool pack "$OUT_DIR" "$LPLUG"
  logiplugintool verify "$LPLUG"
else
  echo "==> logiplugintool not found; packing .lplug4 zip archive directly (install LogiPluginTool for official checksum verification)..."
  (cd "$OUT_DIR" && zip -qr "$LPLUG" metadata bin)
fi

# 1. macOS bundle
MAC_STAGE="$DIST_DIR/agentpad-$VERSION"
mkdir -p "$MAC_STAGE/hooks" "$MAC_STAGE/scripts" "$MAC_STAGE/docs" "$MAC_STAGE/profiles"
cp "$LPLUG" "$MAC_STAGE/AgentPad.lplug4"
cp profiles/AgentPad-Keypad.lp5 profiles/AgentPad-Dialpad.lp5 "$MAC_STAGE/profiles/"
cp hooks/agent-status hooks/agentpad hooks/agentpad-mcp.py "$MAC_STAGE/hooks/"
chmod 755 "$MAC_STAGE/hooks/agent-status" "$MAC_STAGE/hooks/agentpad" "$MAC_STAGE/hooks/agentpad-mcp.py"
cp scripts/install.sh scripts/demo.sh "$MAC_STAGE/scripts/"
chmod 755 "$MAC_STAGE/scripts/install.sh" "$MAC_STAGE/scripts/demo.sh"
cp docs/AGENT_INSTRUCTIONS.md "$MAC_STAGE/docs/"
cp README.md LICENSE AGENTS.md llms.txt uninstall.sh "$MAC_STAGE/"
chmod 755 "$MAC_STAGE/uninstall.sh"

TARBALL="$DIST_DIR/agentpad-macos.tar.gz"
COPYFILE_DISABLE=1 tar -C "$DIST_DIR" -czf "$TARBALL" "agentpad-$VERSION"
rm -rf "$MAC_STAGE"

# 2. Windows bundle
WIN_STAGE="$DIST_DIR/agentpad-$VERSION-windows"
mkdir -p "$WIN_STAGE/hooks" "$WIN_STAGE/scripts" "$WIN_STAGE/docs" "$WIN_STAGE/profiles"
cp "$LPLUG" "$WIN_STAGE/AgentPad.lplug4"
cp profiles/AgentPad-Keypad.lp5 profiles/AgentPad-Dialpad.lp5 "$WIN_STAGE/profiles/"
cp hooks/agent-status.ps1 hooks/agentpad.ps1 hooks/agentpad.cmd hooks/agentpad-mcp.py "$WIN_STAGE/hooks/"
cp scripts/install.ps1 "$WIN_STAGE/scripts/"
cp docs/AGENT_INSTRUCTIONS.md "$WIN_STAGE/docs/"
cp README.md LICENSE AGENTS.md llms.txt uninstall.ps1 "$WIN_STAGE/"

WINZIP="$DIST_DIR/agentpad-windows.zip"
(cd "$DIST_DIR" && zip -qr "$WINZIP" "agentpad-$VERSION-windows")
rm -rf "$WIN_STAGE"

(
  cd "$DIST_DIR"
  if command -v shasum >/dev/null 2>&1; then
    shasum -a 256 AgentPad.lplug4 AgentPad-Keypad.lp5 AgentPad-Dialpad.lp5 agentpad-macos.tar.gz agentpad-windows.zip > SHA256SUMS
  elif command -v sha256sum >/dev/null 2>&1; then
    sha256sum AgentPad.lplug4 AgentPad-Keypad.lp5 AgentPad-Dialpad.lp5 agentpad-macos.tar.gz agentpad-windows.zip > SHA256SUMS
  fi
)

echo "==> Packaged in $DIST_DIR:"
ls -lh "$DIST_DIR"
