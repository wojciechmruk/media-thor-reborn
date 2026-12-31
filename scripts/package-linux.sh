#!/usr/bin/env bash
# Builds a portable app: one executable file that needs no installation.
# It fits this generation of Linux. Another one: PHOTINO_GENERATION=3 (WebKitGTK 4.0) or 4 (WebKitGTK 4.1, GLIBC 2.38).
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
project="$repo/src/PhotoChronicles.Desktop"
output="$repo/artifacts"
generation="${PHOTINO_GENERATION:-$(dotnet msbuild "$project" -getProperty:PhotinoGeneration)}"
build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT

# The page files and native libraries have to exist on disk, so the app unpacks itself to ~/.net on the first start.
dotnet publish "$project" -c Release -r linux-x64 --self-contained \
    -p:PhotinoGeneration="$generation" -p:DebugType=none \
    -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true \
    -o "$build"

mkdir -p "$output"
# Move instead of overwriting, because the previous version may be running.
install -m 755 "$build/MediaThor" "$output/MediaThor.new"
mv -f "$output/MediaThor.new" "$output/MediaThor"

# A Linux program cannot carry an icon inside, so the file manager of this computer is told which one to show.
if command -v gio > /dev/null; then
    gio set "$output/MediaThor" metadata::custom-icon "file://$project/icon.png" \
        || echo "The file icon could not be set. The app itself is fine."
fi

echo "Ready: $output/MediaThor"
