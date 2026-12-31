#!/usr/bin/env bash
# Builds the self-contained app and adds it to the application menu of the current user.
# Remove with: rm -r ~/.local/opt/mediathor ~/.local/share/applications/mediathor.desktop
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
app="$HOME/.local/opt/mediathor"
menu="$HOME/.local/share/applications"

build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT
dotnet publish "$repo/src/PhotoChronicles.Desktop" -c Release -r linux-x64 --self-contained -o "$build/app"
cp "$repo/src/PhotoChronicles.Desktop/icon.png" "$build/app/"

# The database and thumbnails live in ~/.local/share/PhotoChronicles and are not touched here.
mkdir -p "$(dirname "$app")" "$menu"
rm -rf "$app"
mv "$build/app" "$app"

cat > "$menu/mediathor.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=MediaThor Reborn
Comment=Porządkowanie zdjęć i filmów
Exec="$app/MediaThor"
Icon=$app/icon.png
Terminal=false
Categories=Graphics;Photography;
StartupWMClass=MediaThor
EOF

# The program had another name before.
rm -rf "$HOME/.local/opt/photo-chronicles"
rm -f "$menu/photo-chronicles.desktop"

echo "Installed: $app/MediaThor"
