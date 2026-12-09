#!/usr/bin/env bash
set -euo pipefail

rid="${1:?usage: build-app.sh <osx-arm64|osx-x64> [output-dir]}"
out="${2:-mac-output}"
root="$(cd "$(dirname "$0")/../.." && pwd)"
here="$root/packaging/macos"
project="$root/src/Avalonia/PlutoPrice-Updater.App.csproj"
arch="${rid#osx-}"
app_name="PlutoPrice Updater.app"
zip_name="PlutoPriceUpdater-macOS-$arch.zip"

version=$(sed -n 's/.*<AssemblyVersion>\([^<]*\)<\/AssemblyVersion>.*/\1/p' "$project" | head -1)
short_version=$(echo "$version" | cut -d. -f1-3)

identity="${MACOS_SIGNING_IDENTITY:-}"
[ -n "$identity" ] || identity="-"

mkdir -p "$out"
out="$(cd "$out" && pwd)"
work="$out/work-$arch"
rm -rf "$work"
mkdir -p "$work"

echo "Publishing $rid ($version)"
dotnet publish "$project" -c Release -r "$rid" --self-contained true \
  -p:PublishSingleFile=false -p:UseAppHost=true -o "$work/publish"

app="$work/$app_name"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp -R "$work/publish/." "$app/Contents/MacOS/"
find "$app/Contents/MacOS" -name "*.pdb" -delete
sed -e "s/@VERSION@/$version/" -e "s/@SHORT_VERSION@/$short_version/" "$here/Info.plist" > "$app/Contents/Info.plist"
printf 'APPL????' > "$app/Contents/PkgInfo"

iconset="$work/AppIcon.iconset"
mkdir -p "$iconset"
icon="$root/src/Avalonia/Assets/app-icon.png"
for size in 16 32 128 256 512; do
  sips -z $size $size "$icon" --out "$iconset/icon_${size}x${size}.png" >/dev/null
  sips -z $((size * 2)) $((size * 2)) "$icon" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$iconset" -o "$app/Contents/Resources/AppIcon.icns"

sign() {
  if [ "$identity" = "-" ]; then
    codesign --force --sign - "$@"
  else
    codesign --force --timestamp --options runtime --entitlements "$here/entitlements.plist" --sign "$identity" "$@"
  fi
}

echo "Signing with ${identity/#-/an ad-hoc signature}"
main_exe="$app/Contents/MacOS/PlutoPrice-Updater"
while IFS= read -r -d '' file; do
  [ "$file" = "$main_exe" ] && continue
  if ! file -b "$file" | grep -q "Mach-O"; then
    chmod -x "$file"
  fi
  sign "$file"
done < <(find "$app/Contents/MacOS" -type f -print0)
sign "$app"
codesign --verify --deep --strict --verbose=2 "$app"

zip="$out/$zip_name"
rm -f "$zip"
ditto -c -k --sequesterRsrc --keepParent "$app" "$zip"

if [ "$identity" != "-" ] && [ -n "${APPLE_ID:-}" ] && [ -n "${APPLE_TEAM_ID:-}" ] && [ -n "${APPLE_APP_PASSWORD:-}" ]; then
  echo "Notarising"
  xcrun notarytool submit "$zip" --apple-id "$APPLE_ID" --team-id "$APPLE_TEAM_ID" --password "$APPLE_APP_PASSWORD" --wait
  xcrun stapler staple "$app"
  rm -f "$zip"
  ditto -c -k --sequesterRsrc --keepParent "$app" "$zip"
  spctl --assess --type execute --verbose=2 "$app"
fi

rm -rf "$work"
echo "Built $zip"
