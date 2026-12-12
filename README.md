<p align="center">
  <img src="src/Avalonia/Assets/app-icon.png" alt="PlutoPrice Updater" height="300"/>
</p>

<p align="center">
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/actions/workflows/build.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/ProfessorShroom/PlutoPriceUpdater/build.yml?style=for-the-badge&label=build"></a>
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/releases"><img alt="Release" src="https://img.shields.io/github/v/release/ProfessorShroom/PlutoPriceUpdater?style=for-the-badge&label=release&color=8A2BE2"></a> 
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge"> 
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20%2F%20macOS%2014%2B%20%2F%20Linux%20/%20Linux%20(Flatpak)-0078D4?style=for-the-badge&logo=windows&logoColor=white"> 
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/blob/main/LICENSE.md"><img alt="License" src="https://img.shields.io/badge/license-Personal%20Use-blue?style=for-the-badge"></a> 
</p>

## PlutoPrice Updater

**_Copyright © Charlie Howard 2025-2026 All rights reserved_**

_Formerly Cardmarket Price Updater._

PlutoPrice Updater keeps a spreadsheet of your trading card collection up to date with current prices, so you always know what it's worth. It works with **Yu-Gi-Oh!**, **Pokémon** and **Magic: The Gathering**, in pounds (£), euros (€) or dollars ($).

Your collection is a spreadsheet (`.ods` or `.xlsx`): the app makes a new one for you, and you add cards by searching for them. It finds every card's price, adds a picture of it, and shows your collection as a gallery where you can mark what you own and what you paid. It runs on Windows, Mac and Linux. Prices come from [TCGplayer](https://www.tcgplayer.com), which prices each edition separately, with [Cardmarket](https://www.cardmarket.com/en) as a backup.

**[Download the latest release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest)**

<p align="center">
  <img src="images/plutoPriceUpdater.png" alt="PlutoPrice Updater - Update Prices"/>
</p>

<p align="center">
  <img src="images/plutoPriceUpdaterCollection.png" alt="PlutoPrice Updater - Collection"/>
</p>

<p align="center">
  <img src="images/plutoPriceUpdaterAddCard.png" alt="PlutoPrice Updater - Add a card"/>
</p>

### Getting started

1. **Install it.**
   - **Windows:** download and run `PlutoPriceUpdater-Setup.exe` from the [latest release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest). If Windows says "Windows protected your PC", click **More info**, then **Run anyway**.
   - **Mac:** download `PlutoPriceUpdater-macOS-arm64.zip` (Apple Silicon: M1 and later) or `PlutoPriceUpdater-macOS-x64.zip` (Intel) from the same release, open it and drag **PlutoPrice Updater** into Applications. If macOS won't open it the first time, see [Installing and updating](#installing-and-updating).
   - **Linux:** run this in a terminal, then open PlutoPrice Updater from your app menu:
     ```bash
     curl -sL https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdaterFlatpak.sh | bash
     ```
2. **Make your collection.** In the app, open the **Collection** tab, press **New Collection** and choose where to save it, e.g. `My Collection.ods`. You get an empty spreadsheet with all the columns and totals set up. (For Excel, download `Template.xlsx` from the release instead and delete its example cards.)
3. **Open it next time** with **Open Spreadsheet** or **Recent**.
4. **Add your cards.** Press **+ Add card**, search for a card by name, set or set code (e.g. `dark magician girl`, `eevee jungle`, `LOB-001`), pick the right version and press **Add to spreadsheet**. Its details, price and picture are filled in for you.
5. **Mark what you own.** Click a card to open it, choose which edition you have (or ✔ for owned, ✖ for not), enter what you paid, and press **Save**.
6. **Update prices** whenever you like with the **Update Prices** tab. The totals at the bottom of the Collection tab (and in the spreadsheet) show your collection's value, what you've spent and what's left to collect.

The app checks for new versions itself: when one's out, click the version link at the bottom of the window to update.

### Example spreadsheet

This is the template, with its example cards:

<!-- template-table:start -->

| Image | Release Date | Game | Set Name | Set Code | Card Price (£) | Price Override (£) | Price Updated | Price Source | Cardmarket ID | TCGplayer ID | Rarity | Edition Wanted | Own? | Edition Owned | Condition | Bought For (£) | Collection Value (£) | Remaining Cards |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019000000244EF4E4475.jpg" alt="LOB-001" height="64"> | 03/08/2002 | Yu-Gi-Oh! | Legend of Blue-Eyes White Dragon | LOB-001 | £2,315.29 |  | 2026-12-12 | TCGPlayer (1st Edition, lowest listing) | 102241 | 21792 | Ultra Rare | 1st Edition | ✔ | Unlimited | NM | Pulled | £10,139.85 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019900000258691BFA51.jpg" alt="CSOC-EN039" height="64"> | 11/18/2008 | Yu-Gi-Oh! | Crossroads of Chaos | CSOC-EN039 | £653.69 |  | 2026-12-12 | TCGPlayer (1st Edition) | 108490 | 28432 | Ghost Rare | 1st Edition | ✔ | 1st Edition | NM | £500.00 | Amount Spent (£) | Upgrades Remaining |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019A000002583635EE50.jpg" alt="NKC1-EN002" height="64"> | 09/12/2025 | Yu-Gi-Oh! | Nike Collaboration Cards (special) | NKC1-EN002 | £308.70 |  | 2026-12-12 | TCGPlayer (Limited) | 845882 | 682794 | Prismatic Secret Rare | LIMITED EDITION | ✔ | PSA10 | NM | £200.00 | £6,300.00 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/1000000000000145000001C2D0C05B4F.jpg" alt="BS 4" height="64"> | 01/09/1999 | Pokémon | Base Set | BS 4 | £61,741.22 |  | 2026-12-12 | TCGPlayer (1st Edition Holofoil, lowest listing) | 660224 | 106999 | Holo rare | 1st Edition | ✖ | ✖ | LP |  | Amount to Complete Collection (£) | Total Cards |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/10000000000001AF00000258CC53E96F.jpg" alt="PAF 232" height="64"> | 01/26/2024 | Pokémon | Paldean Fates | PAF 232 | £565.52 |  | 2026-12-12 | TCGPlayer (Holofoil) | 751779 | 534919 | SIR |  | ✔ | PSA9 | NM | £600.00 | £61,741.22 | 7 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/10000000000001AF0000025879D6A61F.jpg" alt="LEA" height="64"> | 08/05/1993 | MTG | Alpha | LEA | £5,972.52 |  | 2026-12-12 | Cardmarket | 5465 | 1042 | Rare |  | ✔ | ✔ | MP | £5,000.00 |  | % of Cards Owned |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/cmu0e75b09a64f8bb8a.jpg" alt="MRD-018" height="64"> | 06/26/2002 | Yu-Gi-Oh! | Metal Raiders | MRD-018 | £324.13 |  | 2026-12-12 | TCGPlayer (1st Edition) | 102054 | 21762 | Ultra Rare | 1st Edition | ✔ | 1st Edition |  |  |  | 85.71% |
|  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | Updated With |
|  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | PlutoPrice Updater 5.4.0.3 |

<!-- template-table:end -->

### Advanced

Everything else is below. Click a heading to open it.

<a id="installing-and-updating"></a>
<details>
<summary><strong>Installing and updating</strong></summary>

**Windows.** The [latest release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest) has two downloads:

- **`PlutoPriceUpdater-Setup.exe` (recommended)** installs for your user only, so no admin rights are needed. It adds a Start Menu shortcut, an optional desktop icon and an uninstaller in Apps & Features. When a new version is out, click the version link at the bottom of the app: it downloads the update, installs it and reopens, however many versions behind you are.
- **`PlutoPriceUpdater.exe` (portable)** runs from anywhere with nothing installed. When a new version is out, the version link opens the download, and you replace the old exe with the new one.

Settings are kept in `%AppData%\PlutoPriceUpdater`, so updating, switching between the two or uninstalling never loses them. The exe isn't code-signed, which is why Windows warns about it the first time.

**Mac.** The [latest release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest) has `PlutoPriceUpdater-macOS-arm64.zip` for Apple Silicon Macs (M1 and later) and `PlutoPriceUpdater-macOS-x64.zip` for Intel Macs. It needs macOS 14 Sonoma or later. Open the zip and drag **PlutoPrice Updater** into your Applications folder.

The app isn't notarised by Apple, so the first time you open it macOS says it can't check it for malicious software. Click **Done**, then open **System Settings → Privacy & Security**, scroll down to the message about PlutoPrice Updater, click **Open Anyway** and enter your password. Open it again and click **Open Anyway** once more. After that it opens normally. If macOS instead says the app is damaged, run `xattr -dr com.apple.quarantine "/Applications/PlutoPrice Updater.app"` in Terminal and open it again.

Updates work like the Windows installer: when a new version is out, click the version link at the bottom of the app and it downloads the update, checks its signature, replaces itself and reopens, without the warning above. Settings are kept in `~/.config/PlutoPriceUpdater`.

**Linux (Flatpak).** Run the update script to install, and again whenever you want to update. It only downloads anything when a newer version is out:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdaterFlatpak.sh | bash
```

Or download [`scripts/updatePlutoPriceUpdaterFlatpak.sh`](scripts/updatePlutoPriceUpdaterFlatpak.sh), `chmod +x` it and run it. Launch the app from your app menu or with `flatpak run io.github.professorshroom.PlutoPriceUpdater`.

**Linux without a desktop (servers, headless).** This installs the self-contained command-line version to `~/.local/bin` (make sure that's on your PATH). No Flatpak, GUI runtime or display is needed. Re-run it to update:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdater.sh | bash
```

Then run `PlutoPriceUpdater /f ./MyCollection.ods` (see [command line](#command-line) below).

**Coming from Cardmarket Price Updater?** Just run the update script: your settings, picture cache and TCGplayer matches are copied over, the old `CardmarketPriceUpdater` command and script names keep working, and the Flatpak update script replaces the old `io.github.professorshroom.CardmarketPriceUpdater` Flatpak with the new one.

</details>

<a id="spreadsheet-columns"></a>
<details>
<summary><strong>Spreadsheet columns</strong></summary>

The program finds its columns by their headers in the first 20 rows, so you can reorder them, rename the others or add your own. Only three are required:

| Column | |
|---|---|
| **Card Price** | Filled in by the program. Put the currency in brackets if you like, e.g. `Card Price (£)`. |
| **Price Updated** | Filled in by the program with the date. |
| **Cardmarket ID** | Which card the row is. **+ Add card** fills it in. To find one yourself, open the card on Cardmarket, right-click its picture and copy the image link: the ID is the number before `.jpg`, e.g. `https://product-images.s3.cardmarket.com/5/1064/105179/105179.jpg` is `105179`. A row can have a TCGplayer ID instead, for cards Cardmarket doesn't list. |

Everything else is optional:

| Column | |
|---|---|
| **Game** | `Yu-Gi-Oh!`, `Pokémon` or `MTG`. Without it (or with a blank cell) the default game is used: Yu-Gi-Oh!, unless you pick another in the app's game list or with `/g`. |
| **Card Name**, **Set Name**, **Set Code**, **Rarity**, **Release Date** | For you, and they help match the card on TCGplayer. Set Code is also needed for pictures. |
| **Image** | The program puts a picture of each card here and makes the rows taller to fit. Rows that already have one are left alone. Pictures come from TCGplayer when possible (they're sharper, and special versions have their own), otherwise from Cardmarket. Turn it off with the "Card images" box, `/noimages`, or `embedImages` in the config file. |
| **TCGplayer ID** | The program fills in the TCGplayer product it priced each card from, so you can check it. If it's wrong, type the right one in (the number in the card's `tcgplayer.com/product/...` link) and it's used from then on. |
| **Price Source** | Where each price came from, e.g. `TCGplayer (1st Edition)`, `TCGplayer (Reverse Holofoil)` or `Cardmarket`. |
| **Price Override** | Type a price here to use it instead of the TCGplayer or Cardmarket one, every run, until you clear it. Handy for graded cards and rare promos the price sources get wrong. Not scaled by condition. |
| **Edition Owned** | Which copy you have: ✔, ✖, 1st Edition, LIMITED EDITION, Unlimited, PSA10, PSA9... A sheet with a single `Edition` column works too. |
| **Edition Wanted** | Which edition the row is for: 1st Edition, LIMITED EDITION or Unlimited. The card is priced as that edition whether you own it or not, so you can keep a 1st Edition and an Unlimited copy as two rows. Blank means "price whatever I own". |
| **Condition** | `NM`, `LP`, `MP`, `HP`, `DMG` (or Cardmarket's `MT`, `EX`, `GD`, `PL`, `PO`). The price is scaled down from Near Mint (see [Prices](#prices)). Blank means Near Mint. Graded cards are never scaled. |
| **Own?**, **Bought For** | For the totals: collection value, amount spent and cost to complete. Put `Pulled` in Bought For for cards you pulled yourself; it counts as nothing spent. |
| **Updated With** | Not a column: the program writes `PlutoPrice Updater <version>` under a cell saying "Updated With", below the summary cells, every time it updates prices, so you can tell which version last ran on the sheet. Move the label anywhere you like. |

Every change the program makes is preceded by a backup (see [Settings, backups and files](#settings-backups-and-files)).

</details>

<a id="prices"></a>
<details>
<summary><strong>Prices</strong></summary>

**Where prices come from.** By default the program uses **TCGplayer** market prices, which come from recent sales and are separate for each printing: 1st Edition / Unlimited / Limited, Normal / Holofoil / Reverse Holofoil. If a card has no recent sales but has copies for sale, the cheapest listing is used and Price Source says `lowest listing`. Treat those as a ceiling, as asking prices can be well above what a card sells for (and may be for a graded copy). Cards TCGplayer doesn't sell, or has no sales or listings for (European prints like `LOB-E056`, Japanese cards, most stamped promos), are priced from **Cardmarket**'s price guide instead. TCGplayer prices are in US dollars and converted to your currency.

To use only Cardmarket, pick "Cardmarket only" in the price source list, use `/p c`, or set `priceSource` to `Cardmarket`. Cardmarket's guide mixes every language and condition of a card into one number, so it's often off for English cards. The Trend / 7-day / 30-day choice applies to Cardmarket prices.

TCGplayer prices come from [tcgcsv.com](https://tcgcsv.com), a free daily copy of TCGplayer's catalogue, updated around 20:00 UTC.

**Matching cards to TCGplayer.** TCGplayer uses different IDs from Cardmarket. The program matches each card using the [card database](#card-database): straight away, when the database is sure of the match and it agrees with the row's Set Code and Rarity. A TCGplayer ID in the sheet always wins. Cards the database isn't sure of are matched by searching TCGplayer by set, number, rarity and name, once, and remembered in `tcgplayer-map.json` next to the config file. Colour, art and stamp variants are told apart where possible; put the stamp in the Rarity, e.g. `Common (Mewtwo Stamp)`. A card that couldn't be matched is tried again after a week. Delete `tcgplayer-map.json` to redo every match.

**Condition.** TCGplayer's free data and Cardmarket's price guide only price Near Mint, so other conditions are worked out from it. Cardmarket's grades line up as EX = LP, GD and "Light Played" = MP, PL = HP, PO = DMG. A bare `LP` means TCGplayer's Lightly Played.

| Condition | % of Near Mint |
|---|---|
| Near Mint / Mint | 100% |
| Lightly Played (EX) | 80% |
| Moderately Played (GD) | 62% |
| Heavily Played (PL) | 45% |
| Damaged (PO) | 30% |

These come from Cardex's comparison of the actual condition prices of about 16,800 English Pokémon printings (medians: LP 66%, MP 46%, HP 33%, DMG 26% for cards up to 2016; 77% / 61% / 44% / 38% for 2017-2019) together with the usual guide and buylist ranges (LP 80-90%, MP 60-75%, HP 40-55%, DMG 20-35%). Older cards lose more value from wear, so for a mostly vintage collection you may want lower numbers. Change them with `conditionPercentages` in the config file.

</details>

<a id="collection-tab"></a>
<details>
<summary><strong>Collection tab</strong></summary>

The **Collection** tab shows a spreadsheet as a gallery: each card's picture, set, rarity, price, edition and what you paid.

- **Filters.** Each card is **Owned** (✔, 1st Edition, PSA9, PSA10...), **Needs upgrade** (Unlimited, unless Edition Wanted is Unlimited, or PSA1 to PSA8) or **Not owned** (✖ or blank). Click a group to show or hide it, or use **Only upgrades**, **Only not owned** or **Show all**.
- **Search** by card name, set, set code, rarity or Cardmarket ID; filter by game; sort by price, release date, set or status.
- **Totals.** The bar at the bottom shows the value of the cards on screen, your collection value, amount spent, cost to complete and how much of the collection you own.
- **Editing.** Click a card, pick its Edition (or use the ✔ / 1st Edition / Limited / Unlimited / ✖ buttons), enter what you paid in **Bought for**, and press **Save** (or Enter). The editions offered are the ones the card was really printed in, according to the card database (hover over the list to see); ✔, ✖ and the PSA grades are always there. Only the Edition and Bought For cells are changed. Saving is refused while the file is open in LibreOffice or Excel, so your change isn't overwritten.
- **Removing a card.** Select it and press **Remove from collection...** at the bottom of the editor, then **Remove**. Its row is deleted and the cards below move up a row, with their prices and pictures; the totals update. A backup is made first.
- **New Collection** makes an empty collection spreadsheet from the built-in template, wherever you choose to save it.
- **Pictures.** If a card's picture couldn't be downloaded, press **Add image...** in the editor to choose one yourself (JPG, PNG, WebP, BMP or GIF).
- **+ Add card** searches every card by name, set or set code (e.g. `dark magician girl MFC`, `eevee jungle`, `LOB-E056`). Each edition is its own result: 1st Edition, Unlimited and Limited for Yu-Gi-Oh!, normal and Reverse Holo for Pokémon. Accents and symbols don't matter (`pokemon`, `eevee gx` and `δ` all work). The new card goes in a row after your last one, as not owned, with whichever of Game, Card Name, Set Name, Set Code, Rarity, Cardmarket ID, TCGplayer ID, Edition Wanted and Release Date your sheet has, and its price and picture are filled in straight away. Cards already in the spreadsheet are marked. Results in orange are worth a check: the TCGplayer card was guessed between several versions, or Cardmarket doesn't say which set code it is. The selected card's picture shows its language code (`LOB-070`, `LOB-E056`, `LOB-EN070`...).
- **Dark mode.** The **☾ Dark** / **☀ Light** button at the top right switches between the gradient and dark looks.
- The **Update Prices** tab's first button updates the spreadsheet open on the Collection tab, then reloads it. **Reload** re-reads the sheet if you've edited it yourself.

</details>

<a id="card-database"></a>
<details>
<summary><strong>Card database</strong></summary>

PlutoPrice Updater uses a database of every Magic: The Gathering, Pokémon and Yu-Gi-Oh! card on Cardmarket and TCGplayer: each card's Cardmarket ID, TCGplayer ID, set, number, rarity and printings, and which Cardmarket product goes with which TCGplayer one. It has no prices. It's rebuilt every Monday (and with each release) by a GitHub Action and published to the [Card Database release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/tag/card-database) as `cards.db.gz`, a SQLite file. The app downloads it the first time it's needed, and again when it's a week old, and saves it as `cards.db` next to the config file. `/carddb` downloads it on the command line.

It's used by **+ Add card**, to match cards to TCGplayer when updating prices, to find Cardmarket pictures, and for the editions offered in the Collection tab's editor.

The links between the two sites come from:

- **Magic: The Gathering** - [Scryfall](https://scryfall.com), which stores both IDs.
- **Pokémon** - [TCGdex](https://tcgdex.dev), which stores both IDs for every variant (Normal, Holo, Reverse Holo, 1st Edition, Poké Ball foil...). Cards TCGdex has no IDs for, mostly promos, are matched by set, name and attacks.
- **Yu-Gi-Oh!** - nothing stores both, so they're worked out: each Cardmarket expansion is matched to the TCGplayer set sharing most of its cards, then each card by name, or by set code when the two sites call it differently (Cardmarket's "Black Dragon's Chick" is TCGplayer's "Red-Eyes B. Chick"). Each link records how sure it is: `Unique` (the only card with that name in the set), `Version` (one of several versions in a set, such as V.1/V.2, alternate arts or colours, paired by rarity, price and age - check these) or `Shared` (Cardmarket lists more copies than TCGplayer, so they share one TCGplayer product). Set codes for cards TCGplayer doesn't sell come from [YGOPRODeck](https://ygoprodeck.com). Where Cardmarket lists several prints of a card without saying which is which, every possible code is shown (`LOB-070 / LOB-E056 / LOB-EN070`).
- **Checked by hand** - [`tools/CardDbBuilder/verified-links.csv`](tools/CardDbBuilder/verified-links.csv) lists pairs of IDs someone has checked, and they override everything above. To find candidates, export a spreadsheet to CSV and run `dotnet run --project tools/CardDbBuilder -- check cards.db Sheet.csv`: it prints a ready-made line for every row the database disagrees with or doesn't link.

</details>

<a id="command-line"></a>
<details>
<summary><strong>Command line</strong></summary>

The same program runs without a window when given these flags. On a Mac, run it from Terminal as `"/Applications/PlutoPrice Updater.app/Contents/MacOS/PlutoPrice-Updater" /f ./Template.ods`.

| Flag | |
|---|---|
| `/f <file>` | Update one spreadsheet: `PlutoPrice-Updater /f ./Template.ods` |
| `/d <folder>` | Update every `.ods` and `.xlsx` in a folder: `PlutoPrice-Updater /d ./` |
| `/r` | With `/d`, include subfolders |
| `/c <e\|p\|u>` | Currency: EUR, GBP or USD. Default is automatic (GBP) |
| `/g <y\|m\|p>` | Game for rows with no Game: Yu-Gi-Oh!, Magic or Pokémon. Default Yu-Gi-Oh! |
| `/p <t\|c>` | Price source: TCGplayer with Cardmarket as backup, or Cardmarket only. Default TCGplayer |
| `/noimages` | Don't add card pictures |
| `/carddb` | Download the latest card database. With `/f` or `/d` it then updates prices as normal |
| `/log <file>` | Also write the output to a file |
| `/q`, `/quiet`, `/s`, `/silent` | No console output |

On a server, run it on a schedule (cron, a systemd timer or at startup) with `/f` or `/d` for each collection. The card database (about 70 MB) is downloaded on the first run and then weekly.

</details>

<a id="settings-backups-and-files"></a>
<details>
<summary><strong>Settings, backups and files</strong></summary>

Settings are saved in a JSON file, created with these defaults the first time the app runs (delete it to reset):

- Windows: `%AppData%\PlutoPriceUpdater\config.json`
- Mac and Linux: `~/.config/PlutoPriceUpdater/config.json`
- Flatpak: `~/.var/app/io.github.professorshroom.PlutoPriceUpdater/config/PlutoPriceUpdater/config.json`

```json
{
  "currencyMode": "AUTO",
  "priceType": "avg30",
  "priceSource": "TCGplayer",
  "conditionPercentages": {
    "NM": 100,
    "LP": 80,
    "MP": 62,
    "HP": 45,
    "DMG": 30
  },
  "defaultGame": "YuGiOh",
  "embedImages": true,
  "darkMode": false,
  "maxRetries": 3,
  "retryDelaySeconds": 2,
  "backupRetentionCount": 5,
  "openLastFileOnStartup": true
}
```

The currency, price source, price type, default game and dark mode you pick in the app are saved here automatically, along with your recent files.

**Backups.** Before changing a spreadsheet, the program copies it into a `Backups` folder next to it, named `<file>.<date-time>.bak`. The newest 5 per spreadsheet are kept (`backupRetentionCount`).

**Retries.** Downloads are retried a few times with a short wait if a site has a hiccup (`maxRetries`, `retryDelaySeconds`).

**Other files next to the config file:** `cards.db` (the card database), `tcgplayer-map.json` (remembered TCGplayer matches), `ImageCache` (downloaded card pictures, so each is only downloaded once) and `TcgCache`.

</details>


#### Changelog

#### Latest Update

**Version 5.4.2.0**

- **_5.4.2.0_** A "Prices not updated today" warning now shows at the top of the collection tab, next to the file name, when none of the cards in the sheet have today's date under Price Updated. Hover over it to see the date of the last price update.
- **_5.4.2.0_** The Prices button on the collection tab now sits with the other filter buttons and has a dot like they do: green when prices are shown, red when they're hidden.


#### Older Updates

<details markdown="1">
<summary><strong>Version 5.x - The PlutoPrice Update</strong></summary>

**Version 5.4.1.0**

- **_5.4.1.0_** You can now hide the price of the card below the image in the collection tab.

**Version 5.4.0.3 / 5.4.0.2 / 5.4.0.1 / 5.4.0.0**

- **_5.4.0.3_** Under "Price Source", TCGPlayer is now named correctly.
- **_5.4.0.2_** Fixed edition labels in the collection view, so it now displays 1st Edition, not 1st, etc.
- **_5.4.0.1_** The Mac version for Intel Macs (`PlutoPriceUpdater-macOS-x64.zip`) is now built with each release. In 5.4.0.0 its build failed while signing the app, so only the Apple Silicon version was available.
- **_5.4.0.0_** Mac version: each release has `PlutoPriceUpdater-macOS-arm64.zip` for Apple Silicon Macs and `PlutoPriceUpdater-macOS-x64.zip` for Intel Macs (macOS 14 or later). Drag the app into Applications; the first time, macOS asks you to allow it in System Settings → Privacy & Security. It updates itself like the Windows installer: click the version link when a new version is out and it downloads the update, checks its signature, replaces itself and reopens.
- **_5.4.0.0_** New Collection on the Collection tab: choose where to save it, and you get an empty collection spreadsheet with all the columns, totals and formatting of Template.ods, ready for + Add card. No need to download the template.
- **_5.4.0.0_** Remove a card from your collection: select it on the Collection tab and press Remove from collection. Its row is deleted, the cards below move up a row (with their prices and pictures), and the totals update. A backup is made first.
- **_5.4.0.0_** Update Prices writes which version of PlutoPrice Updater it ran with into the spreadsheet, under an "Updated With" label below the summary cells (Remaining Cards, % of Cards Owned...). Move the label anywhere you like: the version is always written in the cell below it. The log starts with the version too.
- **_5.4.0.0_** The Collection tab's Edition list and quick buttons only offer the editions a card was really printed in (1st Edition, LIMITED EDITION, Unlimited), going by the card database: Dark Beginning 1 only offers Unlimited, and modern Pokémon cards offer neither 1st Edition nor Unlimited. ✔, ✖ and the PSA grades are always there, and so is whatever the row already says. Hover over the list to see what the database says. Without the card database every edition is offered as before.
- **_5.4.0.0_** The card database can be corrected by hand: pairs of Cardmarket and TCGplayer IDs that have been checked are kept in the repository and override the database's own guesses. The first ones fix Dark Magician Girl LDS3-EN082 (Red/Blue) and MP24-EN009/EN053, Red-Eyes Black Dragon RP01-EN011 and Black Rose Dragon CSOC-EN039 (Ghost Rare), the Hidden Fates Eevees 48 and 49 and the regular and Pokémon Center Eevee SVP 173 (which TCGdex had swapped), and link promos that weren't linked before (RDS-ENSE2, BPT-005, PCJ-EN001, LEDU-EN000, NKC1-EN002, and Eevee promos, World Championship deck cards and Prize Pack cards).
- **_5.4.0.0_** Update Prices matches cards to TCGplayer using the card database, in the app and on the CLI, so new cards are matched straight away instead of by searching TCGplayer. It only trusts a link when the database is sure of it and it agrees with the row's Set Code and Rarity (and special foils like Cosmos or Cracked Ice). Otherwise a card matched before keeps its old match, and the database's guess is used only for cards that have never been matched. A TCGplayer ID in the sheet always wins. Where the database knows several TCGplayer products for a card, it picks the one matching the row's set code, rarity, edition (1st Edition), Reverse Holo, stamp or etched finish.
- **_5.4.0.0_** Magic: The Gathering cards are matched to TCGplayer much faster the first time: the card database now knows which TCGplayer set each card is in (from Scryfall), so there's no need to search every set. A Template.ods with an empty cache went from 16 to 3 seconds.
- **_5.4.0.0_** The README is reorganised: a short Getting started at the top, and everything else under Advanced in sections you can open, plus a new screenshot of Add card (also on the website).
- **_5.4.0.0_** The card database links Yu-Gi-Oh! cards that Cardmarket and TCGplayer call by different names, by their set code. For example Cardmarket's "Black Dragon's Chick" is TCGplayer's "Red-Eyes B. Chick", so SOD-EN017, SD1-EN007, DR3-EN017 and SDDC-EN007 are now linked, and so are 82 other cards.
- **_5.4.0.0_** Update Prices downloads the card database the first time and when it's a week old, so CLI and server runs get the same matching and Cardmarket pictures as the app.
- **_5.4.0.0_** Pictures that are no longer used are dropped from .ods files when they're saved, instead of staying inside the file.
- **_5.4.0.0_** Add card marks a card as already in the spreadsheet as soon as you've added it, instead of only after closing and reopening Add card.
- **_5.4.0.0_** Add card marks a Yu-Gi-Oh! card as already in the spreadsheet when TCGplayer only has one edition of it, even if the row's Edition Wanted says another (Dark Beginning 1 is only Unlimited, so a 1st Edition DB1-EN126 row is the same card).

**Version 5.3.0.0**

- **_5.3.0.0_** Card database: every Magic: The Gathering, Pokémon and Yu-Gi-Oh! card on Cardmarket and TCGplayer, with each card's Cardmarket ID, TCGplayer ID, set, set code, rarity and printings (1st Edition, Unlimited, Limited, Reverse Holo...), and which Cardmarket product goes with which TCGplayer one. It's rebuilt every Monday and with each release, and downloaded the first time you need it. See Card database in the README.
- **_5.3.0.0_** Add card: on the Collection tab, press + Add card, search by card name, set or set code, and add the card to your spreadsheet as a new row with its Cardmarket ID, TCGplayer ID, set, set code, rarity, Edition Wanted and release date filled in. Each edition (1st Edition, Unlimited, Reverse Holo...) is its own result, cards already in the spreadsheet are marked, and a picture of the selected card is shown, so versions Cardmarket doesn't name (LOB-070, LOB-E056, LOB-EN070...) can be told apart by the language code on the picture. Its price and picture are filled in straight away. Accents and symbols don't matter: Pokemon finds Pokémon, Eevee-GX finds Eevee GX, and ◇, ★ and δ find TCGplayer's Prism Star, Star and Delta Species. Cards TCGplayer sells that aren't matched to a Cardmarket product (some promos, stamped cards, Duelist League and World Championship cards) are listed too, and are added with only their TCGplayer ID. Early Yu-Gi-Oh! sets that Cardmarket lists several times (Legend of Blue Eyes White Dragon, Metal Raiders, Magic Ruler, Spell Ruler, Pharaoh's Servant, Labyrinth of Nightmare, Legacy of Darkness, Dark Crisis, Invasion of Chaos) have each print under its own code: North American, European (-E), -A and Worldwide English (-EN). Other-language copies are marked as such.
- **_5.3.0.0_** `/carddb` on the CLI downloads the latest card database.
- **_5.3.0.0_** Update Prices also prices rows that have a TCGplayer ID but no Cardmarket ID, from TCGplayer.
- **_5.3.0.0_** Cardmarket pictures are found again: their folder is the card's Cardmarket expansion, which the card database knows, instead of a folder guessed from the set code. Without the card database the old guesses are still tried.
- **_5.3.0.0_** The Owned, Needs upgrade and Not owned filters on the Collection tab no longer have their counts cut off when a long file name wraps the toolbar.

**Version 5.2.0.0**

- **_5.2.0.0_** Windows installer, PlutoPriceUpdater-Setup.exe, in each release. It installs for your user only, so no admin rights are needed, and adds a Start Menu shortcut, an optional desktop icon and an uninstaller in Apps & Features.
- **_5.2.0.0_** One-click updates when installed: when a new version is out, click the version link at the bottom of the app and it downloads the update, installs it and reopens. However many versions behind you are, it goes straight to the newest.
- **_5.2.0.0_** Template.ods and Template.xlsx are attached to each release.
- **_5.2.0.0_** Betas: test versions such as 5.2.0.0b4 are released as prereleases on GitHub. If you install one, it's offered newer betas and the full release as updates, and once you're on the full release you're only offered full releases again. A full release is never offered a beta. Beta notes are in CHANGELOG-BETA.md.
- **_5.2.0.0_** The portable PlutoPriceUpdater.exe is still in each release. Its version link opens the download for the new exe as before.
- **_5.2.0.0_** On versions from before the installer, the version link's download is now the installer.

**Version 5.1.2.0**

- **_5.1.2.0_** Each card on the Collection tab has a small badge in the corner of its picture saying which version it is: 1st, Limited or Unlim (from Edition Wanted), and Rev Holo for reverse holos. Two rows for the same card are easy to tell apart.
- **_5.1.2.0_** The Collection tab's search and card tooltips include Edition Wanted.

**Version 5.1.1.0**

- **_5.1.1.0_** Optional Edition Wanted column, after Rarity, for collections that keep more than one edition of a card (a 1st Edition and an Unlimited copy as two rows). Each row is priced as the edition it names (1st Edition, LIMITED EDITION or Unlimited) whether you own it yet or not. Leave it blank to price the card by the edition you own, as before.
- **_5.1.1.0_** The template's Edition column is now called Edition Owned, and the template has the new Edition Wanted column. Sheets with a plain Edition column still work.
- **_5.1.1.0_** An owned Unlimited copy whose Edition Wanted is Unlimited counts as owned instead of needing an upgrade, on the Collection tab and in the template's row colours and Upgrades Remaining count.

**Version 5.1.0.1 / 5.1.0.0**

- **_5.1.0.1_** The red/green status line along the top of each card on the Collection tab had square corners that poked out past the card's rounded outline. It now follows the outline.
- **_5.1.0.0_** New look: a blue-to-purple gradient behind the whole app, with see-through panels.
- **_5.1.0.0_** Dark mode button at the top right, to switch to a plain dark look (the gradient stays on the tab strip). The app remembers your choice.
- **_5.1.0.0_** Card images come from TCGplayer when the card has a TCGplayer product: about three times the resolution of Cardmarket's, and special versions (Poké Ball and Master Ball patterns, Cosmos holos) get their own picture. Cards without one still get Cardmarket's image. Pictures already in a sheet are left as they are.
- **_5.1.0.0_** Reverse holo rows (a rarity containing "Reverse") are priced as reverse holos: TCGplayer's Reverse Holofoil price, or Cardmarket's reverse holo price when TCGplayer has none, instead of the normal card's price.

**Version 5.0.3.0**

- **_5.0.3.0_** Optional Price Override column: a price typed into it is used as the card's price and never replaced, for cards the price sources get wrong - graded cards, or fast-moving promos whose averages lag behind. It isn't scaled by condition, Price Source shows "Price Override", and it works on rows without a Cardmarket ID too. The template has the new column, after Card Price.

**Version 5.0.2.0**

- **_5.0.2.0_** A button at the start of the Update Prices tab, named after the spreadsheet open on the Collection tab (e.g. "Update Template"), that updates that spreadsheet without browsing for it, then reloads it.
- **_5.0.2.0_** The screenshots in the README and on the website showed the wrong tabs (the Update Prices one showed an empty Collection tab, and the Collection one showed Update Prices).

**Version 5.0.1.0**

- **_5.0.1.0_** When TCGplayer has no recent sales for a card but has copies for sale, the cheapest listing is used instead of falling back to Cardmarket. Price Source shows it as e.g. `TCGplayer (Unlimited, lowest listing)`, since an asking price can be well above what the card actually sells for. Cards with no sales or listings on TCGplayer still use Cardmarket.
- **_5.0.1.0_** The Price Source column now says which TCGplayer printing each price is for, e.g. `TCGplayer (1st Edition)` or `TCGplayer (Unlimited)`.
- **_5.0.1.0_** Yu-Gi-Oh! promos that TCGplayer files under a different set are now found by their set code - e.g. the Nike NKC1 cards, which are in "Miscellaneous Promotional Cards". The first run after updating searches every TCGplayer set once (cached for a week).
- **_5.0.1.0_** Versions of a Yu-Gi-Oh! card that Cardmarket and TCGplayer name differently are now matched: if only one version is left it's that one, otherwise they're paired by price - e.g. Magnificent Mavens' V.1 / V.2 to Secret / Ultra Pharaoh's Rare. These are logged so you can check them.
- **_5.0.1.0_** Pokémon promos and stamped cards filed under other TCGplayer sets are now found: "Miscellaneous Cards & Products" (Build-A-Bear, Holiday Calendar), "Alternate Art Promos" (e.g. SUM 101a) and the like are searched by card number, using the words in brackets after the set name ("Ancient Origins (Build-A-Bear Workshop stamped)") to pick the right one.
- **_5.0.1.0_** Prize Pack cards are now matched when the sheet says they're stamped, and Battle Academy cards when it doesn't (every Battle Academy card is stamped on TCGplayer). Battle Academy's several stamped versions of one card are paired by price, like Yu-Gi-Oh! versions.
- **_5.0.1.0_** Cards remembered as "not on TCGplayer" are looked for again after updating, instead of waiting a week.
- **_5.0.1.0_** Cards with their Edition set to "Unlimited" were treated as Limited Edition, so they always fell back to the Cardmarket price instead of using TCGplayer's Unlimited price.

**Version 5.0.0.1 / 5.0.0.0 - The PlutoPrice Update**

- **_5.0.0.1_** The Flatpak's ID is now `io.github.professorshroom.PlutoPriceUpdater` to match the new name (it was `io.github.professorshroom.CardmarketPriceUpdater`). The Flatpak update script installs the new app, copies your settings, image cache and TCGplayer matches across, and removes the old one. If you run it with `flatpak run`, use the new ID.
- **_5.0.0.0_** Renamed to PlutoPrice Updater (formerly Cardmarket Price Updater), as prices no longer come only from Cardmarket. Settings, the image cache and TCGplayer matches are copied over from the old config folder the first time it runs, the Flatpak keeps its ID so existing installs update in place, and the old install scripts and `CardmarketPriceUpdater` command still work.
- **_5.0.0.0_** Prices now come from TCGplayer by default (via tcgcsv.com), priced separately for each printing - 1st Edition / Unlimited / Limited and Normal / Holofoil / Reverse Holofoil - with the Cardmarket price guide used for cards TCGplayer doesn't sell or has no recent sales for. Choose "Cardmarket only" in the new price source dropdown, or use `/p c` on the CLI, to keep the old behaviour.
- **_5.0.0.0_** Cards are matched to TCGplayer automatically (exactly via Scryfall for MTG; by set code, rarity and name for Yu-Gi-Oh!; by set, number and name for Pokémon) and remembered, so it's only done once per card.
- **_5.0.0.0_** Optional Condition column: prices are scaled from Near Mint by condition (LP 80%, MP 62%, HP 45%, DMG 30% by default, editable in the config file). Accepts TCGplayer and Cardmarket grades; graded cards aren't discounted.
- **_5.0.0.0_** Optional TCGplayer ID column, filled in with each card's match and used instead if you type a different ID, and an optional Price Source column showing where each price came from.
- **_5.0.0.0_** The template has the new Price Source, TCGplayer ID and Condition columns.
- **_5.0.0.0_** `/d` on the CLI now works with absolute paths on Linux and macOS (they start with `/`, so they were mistaken for the next flag).

</details>

<details markdown="1">
<summary><strong>Version 4.x - The Collection Update</strong></summary>

**Version 4.2.0.1 / 4.2.0.0**

- **_4.2.0.1_** Card images are now found for the 2-Player Starter Set (STAX), the 2006-2007 and 2017 World Championship prize cards (WCPS, 2017) and the Shonen Jump Scholastic and Jump Pack promos (JMPS), whose images Cardmarket keeps under a different set code.
- **_4.2.0.1_** The command line no longer crashes at "Press any key to exit..." when it's run without a console, for example from a script or a scheduled task.
- **_4.2.0.0_** Added a Recent button to the Update Prices tab to update a spreadsheet you've used before without browsing for it.
- **_4.2.0.0_** Collection is now the first tab, so it's what you see when the app opens.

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
