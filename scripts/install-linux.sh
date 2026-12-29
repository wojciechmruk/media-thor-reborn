#!/usr/bin/env bash
# Builds the self-contained app and adds it to the application menu of the current user.
# Remove with: rm -r ~/.local/opt/photo-chronicles ~/.local/share/applications/photo-chronicles.desktop
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
app="$HOME/.local/opt/photo-chronicles"
menu="$HOME/.local/share/applications"

build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT
dotnet publish "$repo/src/PhotoChronicles.Desktop" -c Release -r linux-x64 --self-contained -o "$build/app"
cp "$repo/src/PhotoChronicles.Desktop/icon.svg" "$build/app/"

# The database and thumbnails live in ~/.local/share/PhotoChronicles and are not touched here.
mkdir -p "$(dirname "$app")" "$menu"
rm -rf "$app"
mv "$build/app" "$app"

cat > "$menu/photo-chronicles.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=PhotoChronicles
Comment=Porządkowanie zdjęć i filmów
Exec="$app/PhotoChronicles.Desktop"
Icon=$app/icon.svg
Terminal=false
Categories=Graphics;Photography;
StartupWMClass=PhotoChronicles.Desktop
EOF

echo "Installed: $app/PhotoChronicles.Desktop"
