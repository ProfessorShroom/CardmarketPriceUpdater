# Building & Packaging

## Windows

```
dotnet publish src/Avalonia/PlutoPrice-Updater.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
Output: `src/Avalonia/bin/Release/net10.0/win-x64/publish/PlutoPrice-Updater.exe`

### Installer

`packaging/windows/PlutoPriceUpdater.iss` is an [Inno Setup](https://jrsoftware.org/isinfo.php) script that wraps that exe in `PlutoPriceUpdater-Setup.exe`. Build it on Windows with:
```
ISCC /DAppVersion=x.x.x.x /DSourceExe=C:\full\path\to\PlutoPrice-Updater.exe packaging\windows\PlutoPriceUpdater.iss
```
Output: `installer-output/PlutoPriceUpdater-Setup.exe`

It installs per-user into `%LocalAppData%\Programs\PlutoPrice Updater` (no admin prompt). Never change the `AppId` in the script, because that's how a new setup finds an existing install and upgrades it.

`release-windows.yml` attaches both `PlutoPriceUpdater-Setup.exe` and the portable `PlutoPriceUpdater.exe` to each release. `release-template.yml` attaches `Template.ods`, plus a `Template.xlsx` converted from it by LibreOffice.

### Updating

`update.xml`'s `<url>` points at the installer and `<portableUrl>` at the portable exe. `scripts/update_xml.py` sets both, so they only change once a release has the files. An installed copy (one with `unins000.exe` beside it) downloads the setup and runs it with `/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH=1`. That closes the app, installs over it and reopens it. A portable copy opens `<portableUrl>` instead. Versions from before the installer only read `<url>`, so their download link moves them onto the installer.

Betas have their own file, `update-beta.xml`, with the full beta version (`5.2.0.0b3`) and links to that beta's own tag, because `releases/latest` never points at a prerelease. A full release only reads `update.xml`, so it's never offered a beta. A beta reads both and offers whichever is newer, and a full release counts as newer than any beta of the same version (`5.2.0.0b3` < `5.2.0.0`). So betas update to the next beta or to the full release, and leave the beta channel once they're on a full release. `scripts/update_xml.py` sets whichever file the tag is for, creating `update-beta.xml` on the first beta. 5.2.0.0b1 and b2 came before this and only read `update.xml`, so they only update to full releases.

Update checking no longer uses AutoUpdater.NET.Official - that package depends
on System.Windows.Forms, which forces the whole project onto the
`net10.0-windows` target framework and makes a Linux build impossible.
Instead, `Core/UpdateChecker.cs` is a small dependency-free class that reads
the same `update.xml` (now at the repo root) format over plain HTTP and
compares versions. `release-windows.yml` sets the version in `update.xml` on `main` once
the new files have been uploaded, so it does not need to be bumped by hand.

## macOS

`packaging/macos/build-app.sh <osx-arm64|osx-x64> [output-dir]` runs on a Mac. It publishes the app unbundled (`-p:PublishSingleFile=false`, so every native library can be signed), builds `PlutoPrice Updater.app` with `packaging/macos/Info.plist` and an `AppIcon.icns` made from `src/Avalonia/Assets/app-icon.png`, signs it and zips it with `ditto` as `PlutoPriceUpdater-macOS-arm64.zip` or `-x64.zip`. The app needs macOS 14 or later (`LSMinimumSystemVersion`).

Signing:
- **No secrets:** every Mach-O file and then the bundle get an ad-hoc signature (`codesign --sign -`). Apple Silicon won't run unsigned code, and an ad-hoc signature also stops macOS calling the downloaded app "damaged". Users still see Gatekeeper's "not opened" warning once and use **Open Anyway** in Privacy & Security.
- **Developer ID:** set the repository secrets `MACOS_CERTIFICATE` (the Developer ID Application certificate as a base64 .p12), `MACOS_CERTIFICATE_PASSWORD` and `MACOS_SIGNING_IDENTITY` (e.g. `Developer ID Application: Name (TEAMID)`). The workflow imports the certificate into a temporary keychain and signs with the hardened runtime, a timestamp and `packaging/macos/entitlements.plist` (JIT and unsigned executable memory for .NET, library validation off for the bundled native libraries).
- **Notarisation:** also set `APPLE_ID`, `APPLE_TEAM_ID` and `APPLE_APP_PASSWORD` (an app-specific password). The zip is sent to `notarytool`, the ticket is stapled to the app and it's zipped again, so it opens with no warning at all.

`release-macos.yml` builds both architectures on `macos-latest`. Run it by hand (Actions → Release macOS Build) to get the zips as workflow artifacts without releasing anything. On a version tag, `release-windows.yml` calls it after the Windows build, and it uploads both zips to the release with `gh release upload`.

### Updating

`update.xml` has `<macArm64Url>` and `<macX64Url>`. `scripts/update_xml.py --mac` writes them, and the release workflow only passes `--mac` when the macOS build succeeded, so a failed Mac build never points Macs at a missing file. Windows copies ignore them.

A copy running from inside a `.app` checks for updates like the Windows installer does. Clicking the version link downloads the zip for the Mac's architecture into a hidden folder next to the app, unpacks it with `ditto`, checks it with `codesign --verify --deep --strict`, then starts a small shell script and quits. The script waits for the app to exit, swaps the new app in (putting the old one back if the move fails), and reopens it. Files the app downloads itself don't get the quarantine flag, so updates don't trigger Gatekeeper. If the app's folder isn't writable, it says so and the link opens the download instead. The crash log goes to the config folder on a Mac, because writing inside the `.app` would break its signature.

## Linux (raw binary, no packaging)

```
dotnet publish src/Avalonia/PlutoPrice-Updater.App.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true
```
Output: `src/Avalonia/bin/Release/net10.0/linux-x64/publish/`

This runs directly on Ubuntu, Fedora, or any other x86_64 distro with the usual GUI libraries present (X11 or Wayland, plus the standard font/graphics stack most desktops already have). No .NET install required - it's self-contained.

## Linux (Flatpak - recommended distribution method)

Flatpak is what covers Ubuntu *and* Fedora from a single artifact, and gives you `flatpak update` for free instead of needing your own updater on Linux.

1. Publish the self-contained Linux build into the folder the manifest expects:
   ```
   dotnet publish src/Avalonia/PlutoPrice-Updater.App.csproj -c Release -r linux-x64 \
     --self-contained true -p:PublishSingleFile=true \
     -o packaging/flatpak/publish-linux-x64
   ```

2. Build and install locally to test:
   ```
   cd packaging/flatpak
   flatpak-builder --user --install --force-clean --repo=repo builddir \
     io.github.professorshroom.PlutoPriceUpdater.yml
   ```

3. Run it:
   ```
   flatpak run io.github.professorshroom.PlutoPriceUpdater
   ```

4. To distribute, bundle it into a single `.flatpak` file:
   ```
   flatpak build-bundle repo PlutoPrice-Updater.flatpak \
     io.github.professorshroom.PlutoPriceUpdater
   ```
   which users install with `flatpak install PlutoPrice-Updater.flatpak`.

### Automated releases

`.github/workflows/release-flatpak.yml` runs on any tag matching `v*.*.*.*` (e.g. `v3.0.0.0`). It publishes `linux-x64`, builds the Flatpak from that binary and attaches `PlutoPriceUpdater.flatpak` to the GitHub Release. No extra secrets are needed.

The workflow adds the Flathub remote only to install the Freedesktop runtime and SDK; the app itself is not published there.

The same workflow adds the release to the appdata from `CHANGELOG.md` (using `scripts/appdata_release.py`) before building. `update-readme-changelog.yml` keeps the committed appdata up to date whenever `CHANGELOG.md` is pushed to `main`.

### Sandbox permissions

The Flatpak is given `--filesystem=home` so that the rotating `Backups/` folder
can be created next to whatever spreadsheet the user opens, anywhere in their
home directory. This is broader than the single-file access the file picker
alone would need.
