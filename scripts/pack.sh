#!/usr/bin/env bash
# Builds AgentPad in Release mode and packages distributable artifacts into dist/:
#   dist/AgentPad.lplug4          Logitech Options+ plugin package (double-click to install)
#   dist/agentpad-macos.tar.gz    Complete bundle: AgentPad.lplug4 + hooks + CLI + installer (no .NET SDK needed)
#   dist/SHA256SUMS               Checksums for release verification
#
# Usage: bash scripts/pack.sh [version]
set -euo pipefail

HERE="$(cd "$(dirname "$0")/.." && pwd)"
cd "$HERE"

RAW_VERSION="${1:-${GITHUB_REF_NAME:-}}"
if [ -n "$RAW_VERSION" ]; then
  VERSION="${RAW_VERSION#v}"
else
  VERSION="$(awk '/^version:/ { print $2; exit }' src/AgentPadPlugin/package/metadata/LoupedeckPackage.yaml)"
fi

OUT_DIR="$HERE/bin/Release"
DIST_DIR="$HERE/dist"
rm -rf "$OUT_DIR" "$DIST_DIR"
mkdir -p "$DIST_DIR"

echo "==> Building AgentPadPlugin ($VERSION)..."
dotnet build -c Release -p:SkipPluginLink=true ${DOTNET_BUILD_ARGS:-} src/AgentPadPlugin/AgentPadPlugin.csproj

# Stamp the release version into the staged package manifest without dirtying the working tree.
YAML="$OUT_DIR/metadata/LoupedeckPackage.yaml"
awk -v ver="$VERSION" '{ if ($1 == "version:") print "version: " ver; else print $0 }' "$YAML" > "$YAML.tmp"
mv "$YAML.tmp" "$YAML"
rm -f "$OUT_DIR/bin/"*.pdb

LPLUG="$DIST_DIR/AgentPad.lplug4"
if command -v logiplugintool >/dev/null 2>&1; then
  echo "==> Packing with logiplugintool..."
  logiplugintool pack "$OUT_DIR" "$LPLUG"
  logiplugintool verify "$LPLUG"
else
  echo "==> logiplugintool not found; packing .lplug4 zip archive directly (install LogiPluginTool for official checksum verification)..."
  (cd "$OUT_DIR" && zip -qr "$LPLUG" metadata bin)
fi

STAGE="$DIST_DIR/agentpad-$VERSION"
mkdir -p "$STAGE/hooks" "$STAGE/scripts" "$STAGE/docs"
cp "$LPLUG" "$STAGE/AgentPad.lplug4"
cp hooks/agent-status hooks/agentpad "$STAGE/hooks/"
chmod 755 "$STAGE/hooks/agent-status" "$STAGE/hooks/agentpad"
cp scripts/install.sh scripts/demo.sh "$STAGE/scripts/"
chmod 755 "$STAGE/scripts/install.sh" "$STAGE/scripts/demo.sh"
cp docs/AGENT_INSTRUCTIONS.md "$STAGE/docs/"
cp README.md LICENSE "$STAGE/"

TARBALL="$DIST_DIR/agentpad-macos.tar.gz"
tar -C "$DIST_DIR" -czf "$TARBALL" "agentpad-$VERSION"
rm -rf "$STAGE"

(
  cd "$DIST_DIR"
  if command -v shasum >/dev/null 2>&1; then
    shasum -a 256 AgentPad.lplug4 agentpad-macos.tar.gz > SHA256SUMS
  elif command -v sha256sum >/dev/null 2>&1; then
    sha256sum AgentPad.lplug4 agentpad-macos.tar.gz > SHA256SUMS
  fi
)

echo "==> Packaged in $DIST_DIR:"
ls -lh "$DIST_DIR"
