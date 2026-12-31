#!/usr/bin/env bash
# Builds a zip with the self-contained Windows app: unpack and run MediaThor.exe.
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
output="$repo/artifacts"
build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT

dotnet publish "$repo/src/PhotoChronicles.Desktop" -c Release -r win-x64 --self-contained \
    -p:PhotinoGeneration=4 -p:DebugType=none -o "$build/MediaThor"

# Debug symbols of native libraries are larger than the app itself.
find "$build" -name "*.pdb" -delete

mkdir -p "$output"
rm -f "$output/MediaThor-win-x64.zip"
(cd "$build" && zip -qr "$output/MediaThor-win-x64.zip" MediaThor)
echo "Ready: $output/MediaThor-win-x64.zip"
