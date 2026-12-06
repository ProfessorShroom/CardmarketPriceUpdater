<p align="center">
  <img src="src/Avalonia/Assets/app-icon.png" alt="Cardmarket Price Updater" height="300"/>
</p>

<p align="center">
  <a href="https://github.com/ProfessorShroom/CardmarketPriceUpdater/actions/workflows/build.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/ProfessorShroom/CardmarketPriceUpdater/build.yml?style=for-the-badge&label=build"></a>
  <a href="https://github.com/ProfessorShroom/CardmarketPriceUpdater/releases"><img alt="Release" src="https://img.shields.io/github/v/release/ProfessorShroom/CardmarketPriceUpdater?style=for-the-badge&label=release&color=8A2BE2"></a> 
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge"> 
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64%20%2F%20Linux%20(Flatpak)-0078D4?style=for-the-badge&logo=windows&logoColor=white"> 
  <a href="https://github.com/ProfessorShroom/CardmarketPriceUpdater/blob/main/LICENSE.md"><img alt="License" src="https://img.shields.io/badge/license-Personal%20Use-blue?style=for-the-badge"></a> 
</p>

## Cardmarket Price Updater

**_Copyright © Charlie Howard 2025-2026 All rights reserved_**

A C# based GUI/CLI that gets prices from [Cardmarket](https://www.cardmarket.com/en) based on spreadsheet contents for collection value purposes in GBP (£), EUR (€) or USD ($).

Currently supports Magic: The Gathering, Pokémon and Yu-Gi-Oh!

[Current Release Download](https://github.com/ProfessorShroom/CardmarketPriceUpdater/releases)

At the moment, the cardmarket ID is manual, but when Cardmarket open up their API again, I will try to automate it.

The prices are based on an average of everything, so 1st Edition and Unlimited, etc. Once Cardmarket open up the API, I will be able to specify this to 1st Edition as this is what collectors want.

### Screenshots

<p align="center">
  <img src="images/cardmarketPriceUpdater.png" alt="Cardmarket Price Updater - Update Prices"/>
</p>

<p align="center">
  <img src="images/cardmarketPriceUpdaterCollection.png" alt="Cardmarket Price Updater - Collection"/>
</p>

### Platforms

- **Windows** - Self-contained exe
- **Ubuntu / Fedora** - via Flatpak
- **Headless / any Linux x86_64** - self-contained CLI binary (no Flatpak, GUI runtime, or display required)

### Installation & Updating (Linux via Flatpak)

To install or update to the latest release, run the included `updateCardmarketPriceUpdaterFlatpak.sh` script. It checks the latest release, and only downloads and installs it if you're not already up to date:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/scripts/updateCardmarketPriceUpdaterFlatpak.sh | bash
```

Or, if you'd rather download the script and run it yourself:

```bash
chmod +x scripts/updateCardmarketPriceUpdaterFlatpak.sh
./scripts/updateCardmarketPriceUpdaterFlatpak.sh
```

Once installed, launch it with `flatpak run io.github.professorshroom.CardmarketPriceUpdater` or from your app menu.

### Installation & Updating (Linux CLI / headless)

For headless servers, or anywhere you just want the CLI with no Flatpak, GUI runtime, or display required, use the included `updateCardmarketPriceUpdater.sh` script. It installs the self-contained Linux binary to `~/.local/bin` (make sure that's on your PATH), and re-running it later updates to the latest release only if a newer one is available:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/scripts/updateCardmarketPriceUpdater.sh | bash
```

Or, if you'd rather download the script and run it yourself:

```bash
chmod +x scripts/updateCardmarketPriceUpdater.sh
./scripts/updateCardmarketPriceUpdater.sh
```

Then run from anywhere - see [CLI Usage](#cli-usage) below for the available flags:

```bash
CardmarketPriceUpdater /f ./Template.ods
```

### Usage

Use the included Template.ods (both `.xlsx` and `.ods` are supported). The only 3 columns that are required are Card Price, Price Updated, and Cardmarket ID (Game is optional, see below). The other columns are just there for you.

The template has 4 prefilled rows to show you how to fill it out.

Release Date isn't required, it's just for you. So you know when a card/set was released.

Game is so the program knows which card game to compare prices to, at the moment you can select MTG (Magic: The Gathering), Pokémon or Yu-Gi-Oh! It's optional: if there's no Game column (or a row's Game cell is blank/unrecognised), the program uses the default game, which is Yu-Gi-Oh! unless you pick another one in the app's game dropdown or with `/g` on the CLI. Only the price guides for the games actually in your sheet are downloaded.

Set Name isn't required, but is just so you know what set that card is from, if, for example, the card has been released in multiple sets.

Set Code is only really used for Yu-Gi-Oh! from what I can tell, as that has a code on the card, eg, LOB-001, whereas others like MTG and Pokémon do not.

Image is optional. If your sheet has a column with the header `Image` (and a `Set Code` column), the program downloads a small thumbnail of each card from Cardmarket and places it in that column, making the rows taller so it fits. It works out each card's image folder from its Set Code (for example `LOB-001` uses `.../5/LOB/...` and `YAC1-JP001` uses `.../5/YAC1-JP/...`) and checks it by actually requesting the image. Images are saved in an `ImageCache` folder next to the config file so each card is only downloaded once, and rows that already have a picture are left alone. To turn it off untick the "Card images" box in the app, use the `/noimages` flag, or set `embedImages` to `false` in the config file.

Card Price and Price Updated are filled out by the program, so leave them blank; they will get overwritten if you fill them out.

Cardmarket ID is the important part; this is the ID from Cardmarket's site that the program will use to find the correct card. For example, if you want to get the price of [LOB-001 Blue-Eyes White Dragon](https://www.cardmarket.com/en/YuGiOh/Products/Singles/Legend-of-Blue-Eyes-White-Dragon/Blue-Eyes-White-Dragon-V1-Ultra-Rare), the ID would be 577919. The easiest way to obtain this ID is to go to the URL of the card you want, right click on the card image and press either "Open Image in New Tab" or "Copy Image Link". That link will look like this [https://product-images.s3.cardmarket.com/5/LOB/577919/577919.jpg](https://product-images.s3.cardmarket.com/5/LOB/577919/577919.jpg), that 6 digit number before .jpg is our ID.

Another way to obtain the ID is by going to the card listing page and opening inspect (right click and press inspect, or press F12) and in that search box that opens, type in idProduct and hit enter, which will result in something like this

```json
<input type="hidden" name="idProduct" value="577919">
```

The value is what you put in Cardmarket ID.

Own? and Bought For are only required if you want to use the collection value part of the sheet, as this will add up the values of the cards you own and show you the amount left to spend. These values are an average so not 100% accurate but it's better than nothing. If you pulled a card yourself, put `Pulled` in Bought For instead of a price; it counts as nothing spent.

### Collection Viewer

Open the **Collection** tab in the app to browse a spreadsheet visually: every card is shown as a tile with its image, set, rarity, price, edition and what you paid for it.

- **Status filters** - each card is put into one of three groups, using the same rules as the template's Edition column:
  - **Owned** - ✔, 1st Edition, PSA9, PSA10, etc.
  - **Needs upgrade** - Unlimited, or PSA1 to PSA8
  - **Not owned** - ✖ (or blank)

  Click a group to show or hide it, or use **Only upgrades** / **Only not owned** / **Show all**.
- **Search** by card name, set name, set code, rarity or Cardmarket ID, filter by game, and sort by price, release date, set or status.
- The bar at the bottom shows the value of the cards on screen, your collection value, amount spent, cost to complete and how much of the collection you own.
- Images come from the sheet's Image column, or from the app's `ImageCache` if the sheet doesn't have one.
- If a card's image couldn't be downloaded, open it in the editor and press **Add image...** to choose a picture yourself (JPG, PNG, WebP, BMP or GIF). It goes into the card's Image cell, replacing any picture already there, and into the `ImageCache` so price updates reuse it.
- **Editing** - click a card to open it in the side panel, pick its Edition (or use the ✔ / 1st Edition / Limited / Unlimited / ✖ buttons), enter what you paid in **Bought for**, and press **Save** (or Enter). Only the Edition and Bought For cells are changed; Own? and the summary cells update themselves. A backup is made before the first change to each file, and saving is refused while the file is open in LibreOffice or Excel, so your change isn't overwritten.
- After you update prices on the **Update Prices** tab, the Collection tab loads that spreadsheet automatically. **Reload** re-reads it if you've edited the file yourself.

### Backups

Every run copies your spreadsheet into a `Backups` folder next to it before making any changes, named `<filename>.<timestamp>.bak`. By default the 5 most recent backups per file are kept and older ones are pruned automatically; change this in the config file (see below) if you want more or fewer.

### Retries

Downloads (price guide + FX rate) automatically retry a few times with a short backoff if Cardmarket or the FX API has a hiccup, instead of failing the whole run on one bad request. Retry count and delay are configurable (see below).

### Config file

Your last-used currency, price type and default game are remembered automatically. Retry and backup settings live in a small JSON config file:

- Windows: `%AppData%\CardmarketPriceUpdater\config.json`
- Linux: `~/.config/CardmarketPriceUpdater/config.json` (or the Flatpak-sandboxed equivalent)

```json
{
  "currencyMode": "AUTO",
  "priceType": "avg30",
  "defaultGame": "YuGiOh",
  "embedImages": true,
  "maxRetries": 3,
  "retryDelaySeconds": 2,
  "backupRetentionCount": 5
}
```

It's created automatically on first run with these defaults - delete it to reset.

### CLI Usage

Run the executable from a terminal using these commands for headless use (same on Windows and Linux):

- /f to specify a filename, for example: `./Cardmarket-Price-Updater /f ./Template.ods`
- /d to specify a directory, this will run through every .xlsx and .ods in that directory, for example: `./Cardmarket-Price-Updater /d ./`
- /r combined with /d, also searches subdirectories
- /c to specify a currency, by default it's set to auto which will use GBP, for example: `./Cardmarket-Price-Updater /c e /f ./Template.ods` (`/c e` is EUR €, `/c p` is GBP £, `/c u` is USD $)
- /g to specify the game used when the spreadsheet has no Game column (or a blank Game cell), for example: `./Cardmarket-Price-Updater /g p /f ./Template.ods` (`/g y` is Yu-Gi-Oh!, `/g m` is Magic: The Gathering, `/g p` is Pokémon; defaults to Yu-Gi-Oh!)
- /noimages to skip adding card images, even if the sheet has an Image column
- /log to log output to a file, for example: `./Cardmarket-Price-Updater /f ./Template.ods /log ./log.txt`
- /q, /quiet, /s, /silent all allow you to run silently with no console output at all, for example `./Cardmarket-Price-Updater /f ./Template.ods /s`

### Example Spreadsheet

<!-- template-table:start -->

| Image | Release Date | Game | Set Name | Set Code | Card Price (£) | Price Updated | Cardmarket ID | Rarity | Own? | Edition | Bought For (£) | Collection Value (£) | Remaining Cards |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000FB0000016E5926FE43.jpg" alt="LOB-001" height="64"> | 03/08/2002 | Yu-Gi-Oh! | Legend of Blue-Eyes White Dragon | LOB-001 | £142.91 | 2026-12-06 | 102241 | Ultra Rare | ✔ | Unlimited | Pulled | £10,973.35 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000F60000016410A8A756.jpg" alt="CSOC-EN039" height="64"> | 11/18/2008 | Yu-Gi-Oh! | Crossroads of Chaos | CSOC-EN039 | £305.88 | 2026-12-06 | 108490 | Ghost Rare | ✔ | ✔ | £500.00 | Amount Spent (£) | Upgrades Remaining |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000F1000001665A2A8404.jpg" alt="NKC1-EN002" height="64"> | 09/12/2025 | Yu-Gi-Oh! | Nike Collaboration Cards (special) | NKC1-EN002 | £392.18 | 2026-12-06 | 845882 | Prismatic Secret Rare | ✔ | PSA10 | £200.00 | £6,300.00 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000FF00000169DFA7ED96.jpg" alt="BS 4" height="64"> | 01/09/1999 | Pokémon | Base Set | BS 4 | £2,047.59 | 2026-12-06 | 660224 | Holo rare | ✖ | ✖ |  | Amount to Complete Collection (£) | Total Cards |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000FF000001699AE408D4.jpg" alt="PAF 232" height="64"> | 01/26/2024 | Pokémon | Paldean Fates | PAF 232 | £509.90 | 2026-12-06 | 751779 | SIR | ✔ | PSA9 | £600.00 | £2,047.59 | 6 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/CardmarketPriceUpdater/main/images/template/10000000000000D20000012CD1046F33.jpg" alt="LEA" height="64"> | 08/05/1993 | MTG | Alpha | LEA | £9,622.48 | 2026-12-06 | 5465 | Rare | ✔ | ✔ | £5,000.00 |  | % of Cards Owned |
|  |  |  |  |  |  |  |  |  |  |  |  |  | 83.33% |

<!-- template-table:end -->

#### Changelog

#### Latest Update

**Version 4.2.0.1 / 4.2.0.0**

- **_4.2.0.1_** Card images are now found for the 2-Player Starter Set (STAX), the 2006-2007 and 2017 World Championship prize cards (WCPS, 2017) and the Shonen Jump Scholastic and Jump Pack promos (JMPS), whose images Cardmarket keeps under a different set code.
- **_4.2.0.1_** The command line no longer crashes at "Press any key to exit..." when it's run without a console, for example from a script or a scheduled task.
- **_4.2.0.0_** Added a Recent button to the Update Prices tab to update a spreadsheet you've used before without browsing for it.
- **_4.2.0.0_** Collection is now the first tab, so it's what you see when the app opens.


#### Older Updates

<details markdown="1">
<summary><strong>Version 4.x - The Collection Update</strong></summary>

**Version 4.1.0.0**

- **_4.1.0.0_** The last spreadsheet you used now opens in the Collection tab when the app starts.
- **_4.1.0.0_** Added a Recent button to the Collection tab for reopening spreadsheets you've opened or updated before, with an option to clear the list.
- **_4.1.0.0_** When no spreadsheet is open, the Collection tab lists your recent spreadsheets so you can open one with a single click.

**Version 4.0.0.0 - The Collection Update**

- **_4.0.0.0_** Added a Collection tab that shows every card in a spreadsheet as a tile with its image, set, rarity, price, edition and what you paid for it.
- **_4.0.0.0_** Cards can be shown or hidden by status (Owned, Needs upgrade, Not owned), with quick Only upgrades / Only not owned / Show all buttons.
- **_4.0.0.0_** Added search by name, set name, set code, rarity or Cardmarket ID, a game filter, and sorting by price, release date, set or status.
- **_4.0.0.0_** Added a summary bar with the value of the cards shown, collection value, amount spent, cost to complete and the percentage owned.
- **_4.0.0.0_** Cards can be edited from the Collection tab: click a card to set its Edition and Bought For, then save straight back to the spreadsheet. A backup is made before the first change to each file, and saving is refused while the file is open in LibreOffice or Excel.
- **_4.0.0.0_** Added an Add image button to the card editor for cards whose image couldn't be downloaded. Pick a JPG, PNG, WebP, BMP or GIF and it is placed in the card's Image cell, replacing any existing picture, and saved to the image cache. Large images are shrunk automatically.
- **_4.0.0.0_** Cards you pulled yourself can be marked as Pulled in the card editor. This saves "Pulled" in Bought For instead of a price, counts as nothing spent, and the summary bar shows how many cards you pulled and what they're worth.
- **_4.0.0.0_** Edition badges use the same colours as the template: PSA10 is purple with gold, PSA9 is purple, upgrades are blue, owned is green and not owned is red.
- **_4.0.0.0_** The main window now has two tabs, Update Prices and Collection, and opens larger.
- **_4.0.0.0_** After a price update the Collection tab loads the updated spreadsheet so the new prices show straight away.
- **_4.0.0.0_** Totals such as Collection Value and Amount Spent are now correct when the spreadsheet is opened after an update, instead of showing old values until it is recalculated.
- **_4.0.0.0_** The template's Bought For colouring now shows Pulled in green instead of red.
- **_4.0.0.0_** Log lines in the app and the CLI no longer show the time twice.
- **_4.0.0.0_** The template's Total Cards now counts every card rather than only owned ones, so % of Cards Owned is correct.

</details>

<details markdown="1">
<summary><strong>Version 3.x - The .NET 10 Update</strong></summary>

**Version 3.0.0.0 - The .NET 10 Update**

- **_3.0.0.0_** Upgraded from .NET 8 to .NET 10.
- **_3.0.0.0_** Upgraded Avalonia from 11.2.1 to 12.2.0.
- **_3.0.0.0_** Upgraded EPPlus from 8.6.1 to 8.7.3.
- **_3.0.0.0_** Changed the license from Apache 2.0 to a Personal Use License.
- **_3.0.0.0_** The Flatpak release information and `update.xml` now update automatically on release.
- **_3.0.0.0_** `update.xml` is only updated once the new Windows exe is available to download.
- **_3.0.0.0_** Fixed known security vulnerabilities in packages used by EPPlus (`System.Security.Cryptography.Xml` and `System.Security.Cryptography.Pkcs`).
- **_3.0.0.0_** Corrected the license, links and release information in the Flatpak metadata.
- **_3.0.0.0_** Removed the leftover Flathub packaging (`nuget-sources.json`, the Flathub manifest and its docs). The Flatpak download on the releases page is unaffected.

</details>

<details markdown="1">
<summary><strong>Version 2.x - The .NET 8 / Avalonia Update</strong></summary>

**Version 2.3.0.2 / 2.3.0.1 / 2.3.0.0**

- **_2.3.0.2_** Corrected how images are download, set codes aren't always consistent. This will require more updates as I go and find additional set codes that don't work.
- **_2.3.0.1_** Widened window as the close button was cut off.
- **_2.3.0.1_** Stopped Cardmarket from rejecting image download requests.
- **_2.3.0.0_** Added an image field to the spreadsheet (this is optional, but a nice touch), the software can download an image of the card from Cardmarket and please at in the first column.

**Version 2.2.0.1 / 2.2.0.0**

- **_2.2.0.1_** Corrected some comments and dates.
- **_2.2.0.0_** Added support for LibreOffice / OpenOffice spreadsheets (`.ods`) alongside `.xlsx`. Prices and the Price Updated date are written straight into the `.ods` file, and the rest of the file (styles, column widths, currency formatting, other sheets) is left untouched. No LibreOffice install is needed.
- **_2.2.0.0_** The GUI file picker now offers `.xlsx` and `.ods` (with an "all spreadsheets" filter), and the CLI `/d` flag now picks up `.ods` files as well as `.xlsx` ones.
- **_2.2.0.0_** CLI `/d` now matches `.xlsx`/`.ods` case-insensitively on Linux and skips Excel's temporary `~$` lock files.
- **_2.2.0.0_** An empty sheet no longer crashes the program when it looks for the column headers.

**Version 2.1.0.0**

- **_2.1.0.0_** Added a game dropdown to the GUI and a `/g` flag to the CLI (`/g y` Yu-Gi-Oh!, `/g m` Magic: The Gathering, `/g p` Pokémon) to choose the default game. The choice is remembered as `defaultGame` in the config file.
- **_2.1.0.0_** The `Game` column is now optional. If a sheet has no Game column, every row uses the default game, which is Yu-Gi-Oh! unless you choose another.
- **_2.1.0.0_** Prices are now checked against the correct game for each row instead of all three games at once, and only the price guides for games actually in your sheet are downloaded. Blank or unrecognised Game cells fall back to the default game.
- **_2.1.0.0_** Fixed a temp file being left behind when the required column headers could not be found.
- **_2.1.0.0_** Fixed the README config example using the wrong (PascalCase) key names.

**Version 2.0.3.2 / 2.0.3.1 / 2.0.3.0**

- **_2.0.3.2_** Fixed Flatpak crash due to missing argument in dotnot build command.
- **_2.0.3.1_** Moved `update.xml` back to the repo root (pre-2.0 installs expect it there) and updated the update-checker URL, docs, and project layout references to match.
- **_2.0.3.1_** Fixed the Linux CLI release workflow failing with a 403 - it was missing the `contents: write` permission the other two release workflows already had, so it couldn't create/attach to the release.
- **_2.0.3.1_** Fixed a few leftover references to the old hyphenated repo name (`Cardmarket-Price-Updater`) in the README and update-checker URL, pointing them at the current `CardmarketPriceUpdater`.
- **_2.0.3.0_** Added a self-contained Linux `linux-x64` CLI build, published alongside the exe and Flatpak on every release - lets headless/server users run the CLI directly with no Flatpak, GUI runtime, or display required.
- **_2.0.3.0_** Releases are now fully automated: pushing a version tag (`vx.x.x.x`) builds and attaches the Windows exe, the Flatpak bundle, and the Linux CLI tarball to the release, no manual upload needed.
- **_2.0.3.0_** Fixed `packaging/flatpak/io.github.professorshroom.CardmarketPriceUpdater.yml` - it was still cloning an old hyphenated repo name pinned to `v2.0.2.0` instead of building from your local checkout. It now builds from a local publish output, matching what the packaging docs always said it did.

**Version 2.0.2.0**

- **_2.0.2.0_** Removed Flathub compliance, it's too strict and not worth the hassle.

**Version 2.0.1.0**

- **_2.0.1.0_** Flathub compliance fixes for the Flatpak packaging (metadata/manifest cleanup) - no functional changes to the app itself.

**Version 2.0.0.0 - The .NET 8 / Avalonia Update**

- **_2.0.0.0_** Added USD ($) as a third currency alongside GBP and EUR.
- **_2.0.0.0_** Added a small JSON config file for default currency/price type and retry/backup settings, created automatically on first run.
- **_2.0.0.0_** Rewrote the GUI in Avalonia instead of WinForms, so it now runs on Linux (Ubuntu/Fedora, packaged as a Flatpak) as well as Windows, from one shared codebase.
- **_2.0.0.0_** Downloads now retry automatically with backoff instead of failing the run on one bad request.
- **_2.0.0.0_** Backups are now timestamped and kept in a `Backups` folder with automatic pruning, instead of a single overwritten `.bak` file.
- **_2.0.0.0_** Replaced AutoUpdater.NET.Official (which required WinForms and blocked a Linux build entirely) with a small built-in update checker on Windows - it now shows a "new version available" link instead of silently self-updating.

</details>

<details markdown="1">
<summary><strong>Version 1.x - The Initial Release</strong></summary>

**Version 1.4.0.0**

- **_1.4.0.0_** Added auto update feature.
- **_1.4.0.0_** Changed quiet mode to actually hide the CLI completely.

**Version 1.3.0.0**

- **_1.3.0.0_** Added support to select pricing model; Trending Price, 7-Day Average Price and 30-Day Average Price. By default, it is set to 30-Day Average Price, but you can change it to Trending or 7-Day Average Price if you want a more stable price.
- **_1.3.0.0_** Updated GUI to a more modern look.

**Version 1.2.0.0**

- **_1.2.0.0_** Added cmd/terminal support.
- **_1.2.0.0_** /f lets you specify a file.
- **_1.2.0.0_** /d lets you specify a directory.
- **_1.2.0.0_** /c lets you specify a currency.
- **_1.2.0.0_** /log lets you log to a file.
- **_1.2.0.0_** /q, /quiet, /s, /silent runs the exe silently.

**Version 1.1.2.0**

- **_1.1.2.0_** Updated EUR to GBP conversion link.

**Version 1.1.1.0**

- **_1.1.1.0_** Moved Version/Readme link to [professorshroom.com](https://professorshroom.com)

**Version 1.1.0.0**

- **_1.1.0.0_** Added Game to spreadsheet to specify the card game.
- **_1.1.0.0_** Will now check prices against the correct game instead of checking all.

</details>
