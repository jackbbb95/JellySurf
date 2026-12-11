#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

DOTNET_BIN="${DOTNET_BIN:-$(command -v dotnet || true)}"
if [[ -z "$DOTNET_BIN" && -x "/opt/homebrew/opt/dotnet@10/bin/dotnet" ]]; then
    DOTNET_BIN="/opt/homebrew/opt/dotnet@10/bin/dotnet"
fi
if [[ -z "$DOTNET_BIN" ]]; then
    echo "Error: dotnet CLI not found in PATH or /opt/homebrew/opt/dotnet@10/bin/dotnet" >&2
    exit 1
fi

VERSION="1.0.0"
GUID="8d3f9c4b-7a2e-4f18-9c61-2b5e4d8a1f30"
TARGET_ABI="12.4.0.0"
PROJECT_PATH="Jellyfin.Plugin.JellySurf/Jellyfin.Plugin.JellySurf.csproj"
DLL_PATH="Jellyfin.Plugin.JellySurf/bin/Release/net10.0/Jellyfin.Plugin.JellySurf.dll"
DIST_DIR="$ROOT_DIR/dist"
STAGE_DIR="$(mktemp -d)"

cleanup() {
    rm -rf "$STAGE_DIR"
}
trap cleanup EXIT

echo "Building JellySurf ($VERSION) in Release configuration..."
"$DOTNET_BIN" build "$PROJECT_PATH" -c Release

if [[ ! -f "$DLL_PATH" ]]; then
    echo "Error: expected build output not found at $DLL_PATH" >&2
    exit 1
fi

mkdir -p "$DIST_DIR"
cp "$DLL_PATH" "$STAGE_DIR/Jellyfin.Plugin.JellySurf.dll"

TIMESTAMP="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
cat > "$STAGE_DIR/meta.json" <<EOF
{
  "guid": "$GUID",
  "name": "JellySurf",
  "description": "Flip to a random movie or TV episode at a start-biased timestamp.",
  "overview": "Adds a JellySurf button to Jellyfin Web, a native JellySurf channel for TV apps, and API endpoints to jump into a random movie or episode at a start-biased offset.",
  "owner": "JellySurf",
  "category": "General",
  "version": "$VERSION",
  "targetAbi": "$TARGET_ABI",
  "timestamp": "$TIMESTAMP",
  "status": "Active"
}
EOF

ZIP_NAME="jellysurf-${VERSION}.zip"
ZIP_PATH="$DIST_DIR/$ZIP_NAME"
rm -f "$ZIP_PATH"

(
    cd "$STAGE_DIR"
    zip -q -r "$ZIP_PATH" "Jellyfin.Plugin.JellySurf.dll" "meta.json"
)

echo "Created package: $ZIP_PATH"
if command -v shasum >/dev/null 2>&1; then
    shasum -a 256 "$ZIP_PATH"
elif command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$ZIP_PATH"
fi
