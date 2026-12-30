#!/usr/bin/env bash
# Builds a zip with the self-contained Windows app: unpack and run PhotoChronicles.Desktop.exe.
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
output="$repo/artifacts"
build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT

dotnet publish "$repo/src/PhotoChronicles.Desktop" -c Release -r win-x64 --self-contained \
    -p:PhotinoGeneration=4 -p:DebugType=none -o "$build/PhotoChronicles"

# Debug symbols of native libraries are larger than the app itself.
find "$build" -name "*.pdb" -delete

mkdir -p "$output"
rm -f "$output/PhotoChronicles-win-x64.zip"
(cd "$build" && zip -qr "$output/PhotoChronicles-win-x64.zip" PhotoChronicles)
echo "Ready: $output/PhotoChronicles-win-x64.zip"
