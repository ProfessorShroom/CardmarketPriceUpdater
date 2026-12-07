#!/bin/bash

REPO="ProfessorShroom/PlutoPriceUpdater"
INSTALL_DIR="$HOME/.local/share/PlutoPriceUpdater"
BIN_DIR="$HOME/.local/bin"
BIN="$BIN_DIR/PlutoPriceUpdater"
VERSION_FILE="$INSTALL_DIR/version.txt"

# Before the rename it was installed as CardmarketPriceUpdater
OLD_INSTALL_DIR="$HOME/.local/share/CardmarketPriceUpdater"
OLD_BIN="$BIN_DIR/CardmarketPriceUpdater"

# Fetch the latest release tag from GitHub API (-L follows GitHub's redirects)
LATEST_TAG=$(curl -fsL "https://api.github.com/repos/$REPO/releases/latest" | grep '"tag_name":' | sed -E 's/.*"([^"]+)".*/\1/')

if [ -z "$LATEST_TAG" ]; then
  echo "Could not determine the latest version (network issue or GitHub rate limit)." >&2
  exit 1
fi

# Read local version or set to none
LOCAL_VERSION=$(cat "$VERSION_FILE" 2>/dev/null || echo "none")

if [ "$LATEST_TAG" = "$LOCAL_VERSION" ] && [ -f "$BIN" ]; then
  echo "PlutoPrice Updater is already up to date ($LATEST_TAG)."
  exit 0
fi

echo "Updating PlutoPrice Updater to version $LATEST_TAG..."

# Create required directories
mkdir -p "$INSTALL_DIR"
mkdir -p "$BIN_DIR"

# Download to a temporary directory, cleaned up on exit
TMP_DIR=$(mktemp -d)
trap 'rm -rf "$TMP_DIR"' EXIT

if ! curl -fsL "https://github.com/$REPO/releases/download/${LATEST_TAG}/PlutoPriceUpdater-linux-x64.tar.gz" -o "$TMP_DIR/update.tar.gz"; then
  echo "Download failed." >&2
  exit 1
fi
tar -xzf "$TMP_DIR/update.tar.gz" -C "$TMP_DIR"

# Move and rename the binary directly into ~/.local/bin
if [ -f "$TMP_DIR/PlutoPrice-Updater" ]; then
  mv "$TMP_DIR/PlutoPrice-Updater" "$BIN"
else
  echo "The download didn't contain the PlutoPrice-Updater binary." >&2
  exit 1
fi
chmod +x "$BIN"

# Replace the old CardmarketPriceUpdater command with a link to the new one, so scripts and
# scheduled tasks that call it keep working
if [ -e "$OLD_BIN" ] || [ -L "$OLD_BIN" ]; then
  rm -f "$OLD_BIN"
  ln -s "$BIN" "$OLD_BIN"
fi
rm -rf "$OLD_INSTALL_DIR"

# Save the new version tag
echo "$LATEST_TAG" > "$VERSION_FILE"
echo "Update complete! You can now run 'PlutoPriceUpdater' from anywhere."
