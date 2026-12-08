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
compares versions. The behaviour is different from before: it no longer
silently downloads and replaces the running executable, it just shows a
"new version available" link in the GUI that opens the download page. `release-windows.yml` sets the version in `update.xml` on `main` once
the new exe has been uploaded, so it does not need to be bumped by hand.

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
