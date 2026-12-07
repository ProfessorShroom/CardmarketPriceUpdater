#!/bin/bash

APP_ID="io.github.professorshroom.PlutoPriceUpdater"
OLD_APP_ID="io.github.professorshroom.CardmarketPriceUpdater"
REPO="ProfessorShroom/PlutoPriceUpdater"
INSTALL_DIR="$HOME/.local/share/PlutoPriceUpdater"
VERSION_FILE="$INSTALL_DIR/flatpak-version.txt"
OLD_INSTALL_DIR="$HOME/.local/share/CardmarketPriceUpdater"

LATEST_TAG=$(curl -fsL "https://api.github.com/repos/$REPO/releases/latest" | grep '"tag_name":' | sed -E 's/.*"([^"]+)".*/\1/')

if [ -z "$LATEST_TAG" ]; then
  echo "Could not determine the latest version (network issue or GitHub rate limit)." >&2
  exit 1
fi

LOCAL_VERSION=$(cat "$VERSION_FILE" 2>/dev/null || echo "none")

if [ "$LATEST_TAG" = "$LOCAL_VERSION" ] && flatpak info --user "$APP_ID" >/dev/null 2>&1; then
  echo "PlutoPrice Updater is already up to date ($LATEST_TAG)."
  exit 0
fi

echo "Updating PlutoPrice Updater to version $LATEST_TAG..."
mkdir -p "$INSTALL_DIR"

TMP_DIR=$(mktemp -d)
trap 'rm -rf "$TMP_DIR"' EXIT

if ! curl -fsL "https://github.com/$REPO/releases/download/${LATEST_TAG}/PlutoPriceUpdater.flatpak" -o "$TMP_DIR/PlutoPriceUpdater.flatpak"; then
  echo "Download failed." >&2
  exit 1
fi

OUTPUT=$(flatpak install --user --assumeyes --or-update "$TMP_DIR/PlutoPriceUpdater.flatpak" 2>&1)
STATUS=$?
echo "$OUTPUT"

if [ $STATUS -eq 0 ] || echo "$OUTPUT" | grep -q "is already installed"; then
  OLD_DATA="$HOME/.var/app/$OLD_APP_ID"
  NEW_DATA="$HOME/.var/app/$APP_ID"
  if [ -d "$OLD_DATA" ] && [ ! -e "$NEW_DATA/config" ]; then
    mkdir -p "$NEW_DATA"
    for dir in config data cache; do
      [ -d "$OLD_DATA/$dir" ] && cp -a "$OLD_DATA/$dir" "$NEW_DATA/"
    done
    echo "Copied your settings from the old app."
  fi
  if flatpak info --user "$OLD_APP_ID" >/dev/null 2>&1; then
    flatpak uninstall --user --assumeyes "$OLD_APP_ID" >/dev/null 2>&1 \
      && echo "Removed the old Cardmarket Price Updater app."
  fi

  echo "$LATEST_TAG" > "$VERSION_FILE"
  rm -rf "$OLD_INSTALL_DIR"
  echo "Update complete! Run it with: flatpak run $APP_ID"
else
  echo "Install failed." >&2
  exit 1
fi
