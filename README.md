<p align="center">
  <img src="src/Avalonia/Assets/app-icon.png" alt="PlutoPrice Updater" height="300"/>
</p>

<p align="center">
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/actions/workflows/build.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/ProfessorShroom/PlutoPriceUpdater/build.yml?style=for-the-badge&label=build"></a>
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/releases"><img alt="Release" src="https://img.shields.io/github/v/release/ProfessorShroom/PlutoPriceUpdater?style=for-the-badge&label=release&color=8A2BE2"></a> 
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge"> 
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64%20%2F%20Linux%20(Flatpak)-0078D4?style=for-the-badge&logo=windows&logoColor=white"> 
  <a href="https://github.com/ProfessorShroom/PlutoPriceUpdater/blob/main/LICENSE.md"><img alt="License" src="https://img.shields.io/badge/license-Personal%20Use-blue?style=for-the-badge"></a> 
</p>

## PlutoPrice Updater

**_Copyright © Charlie Howard 2025-2026 All rights reserved_**

_Formerly Cardmarket Price Updater._

A C# based GUI/CLI that keeps a spreadsheet of your card collection priced, for collection value purposes in GBP (£), EUR (€) or USD ($). Prices come from [TCGplayer](https://www.tcgplayer.com), priced separately for each printing and edition, with [Cardmarket](https://www.cardmarket.com/en)'s price guide as a backup, and can be adjusted for each card's condition. See [Price sources and condition](#price-sources-and-condition).

Currently supports Magic: The Gathering, Pokémon and Yu-Gi-Oh!

[Current Release Download](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases)

Each card is identified by its Cardmarket ID, which you add yourself (see [Usage](#usage)); the matching TCGplayer product is found automatically.

### Screenshots

<p align="center">
  <img src="images/plutoPriceUpdater.png" alt="PlutoPrice Updater - Update Prices"/>
</p>

<p align="center">
  <img src="images/plutoPriceUpdaterCollection.png" alt="PlutoPrice Updater - Collection"/>
</p>

### Platforms

- **Windows** - Installer with one-click updates, or a portable exe
- **Ubuntu / Fedora** - via Flatpak
- **Headless / any Linux x86_64** - self-contained CLI binary (no Flatpak, GUI runtime, or display required)

### Installation & Updating (Windows)

From the [latest release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest), download either:

- **`PlutoPriceUpdater-Setup.exe` (recommended).** Installs PlutoPrice Updater for your user only, so no admin rights are needed. It adds a Start Menu shortcut, an optional desktop icon and an uninstaller in Apps & Features. When a new version is out, the version link at the bottom of the app says so. Click it and the app downloads the update, installs it and reopens. It doesn't matter how many versions behind you are: you go straight to the newest one.
- **`PlutoPriceUpdater.exe` (portable).** A single exe that runs from anywhere with nothing installed. When a new version is out, the version link opens the download, and you replace the old exe with the new one.

Your settings are kept in `%AppData%\PlutoPriceUpdater`, so updating, switching between the installer and the portable exe, or uninstalling never loses them.

Windows may show "Windows protected your PC" the first time you run either download, because the exe isn't code-signed. Click **More info**, then **Run anyway**.

You'll also find `Template.ods` and `Template.xlsx` in each release (see [Usage](#usage)).

### Installation & Updating (Linux via Flatpak)

To install or update to the latest release, run the included `updatePlutoPriceUpdaterFlatpak.sh` script. It checks the latest release, and only downloads and installs it if you're not already up to date:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdaterFlatpak.sh | bash
```

Or, if you'd rather download the script and run it yourself:

```bash
chmod +x scripts/updatePlutoPriceUpdaterFlatpak.sh
./scripts/updatePlutoPriceUpdaterFlatpak.sh
```

Once installed, launch it with `flatpak run io.github.professorshroom.PlutoPriceUpdater` or from your app menu.

### Installation & Updating (Linux CLI / headless)

Installed it before the rename? Just run the update script again - your settings are carried over, and the old `CardmarketPriceUpdater` command keeps working. The old script names still work too. The Flatpak's ID changed from `io.github.professorshroom.CardmarketPriceUpdater` to `io.github.professorshroom.PlutoPriceUpdater`; the Flatpak update script installs the new one, copies your settings and removes the old one.

For headless servers, or anywhere you just want the CLI with no Flatpak, GUI runtime, or display required, use the included `updatePlutoPriceUpdater.sh` script. It installs the self-contained Linux binary to `~/.local/bin` (make sure that's on your PATH), and re-running it later updates to the latest release only if a newer one is available:

```bash
curl -sL https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdater.sh | bash
```

Or, if you'd rather download the script and run it yourself:

```bash
chmod +x scripts/updatePlutoPriceUpdater.sh
./scripts/updatePlutoPriceUpdater.sh
```

Then run from anywhere - see [CLI Usage](#cli-usage) below for the available flags:

```bash
PlutoPriceUpdater /f ./Template.ods
```

### Usage

Use the included Template.ods (both `.xlsx` and `.ods` are supported). The only 3 columns that are required are Card Price, Price Updated, and Cardmarket ID (Game is optional, see below). The other columns are just there for you.

The template has 4 prefilled rows to show you how to fill it out.

Release Date isn't required, it's just for you. So you know when a card/set was released.

Game is so the program knows which card game to compare prices to, at the moment you can select MTG (Magic: The Gathering), Pokémon or Yu-Gi-Oh! It's optional: if there's no Game column (or a row's Game cell is blank/unrecognised), the program uses the default game, which is Yu-Gi-Oh! unless you pick another one in the app's game dropdown or with `/g` on the CLI. Only the price guides for the games actually in your sheet are downloaded.

Set Name isn't required, but is just so you know what set that card is from, if, for example, the card has been released in multiple sets.

Set Code is only really used for Yu-Gi-Oh! from what I can tell, as that has a code on the card, eg, LOB-001, whereas others like MTG and Pokémon do not.

Image is optional. If your sheet has a column with the header `Image` (and a `Set Code` column), the program downloads a picture of each card and places it in that column, making the rows taller so it fits. Pictures come from TCGplayer when the card has a TCGplayer product (they're sharper, and special versions like Poké Ball patterns have their own), and from Cardmarket otherwise. For Cardmarket pictures it works out each card's image folder from its Set Code (for example `LOB-001` uses `.../5/LOB/...` and `YAC1-JP001` uses `.../5/YAC1-JP/...`) and checks it by actually requesting the image. Images are saved in an `ImageCache` folder next to the config file so each card is only downloaded once, and rows that already have a picture are left alone. To turn it off untick the "Card images" box in the app, use the `/noimages` flag, or set `embedImages` to `false` in the config file.

Card Price and Price Updated are filled out by the program, so leave them blank; they will get overwritten if you fill them out.

Cardmarket ID is the important part; this is the ID from Cardmarket's site that the program will use to find the correct card. For example, if you want to get the price of [LOB-001 Blue-Eyes White Dragon](https://www.cardmarket.com/en/YuGiOh/Products/Singles/Legend-of-Blue-Eyes-White-Dragon/Blue-Eyes-White-Dragon-V1-Ultra-Rare), the ID would be 577919. The easiest way to obtain this ID is to go to the URL of the card you want, right click on the card image and press either "Open Image in New Tab" or "Copy Image Link". That link will look like this [https://product-images.s3.cardmarket.com/5/LOB/577919/577919.jpg](https://product-images.s3.cardmarket.com/5/LOB/577919/577919.jpg), that 6 digit number before .jpg is our ID.

Another way to obtain the ID is by going to the card listing page and opening inspect (right click and press inspect, or press F12) and in that search box that opens, type in idProduct and hit enter, which will result in something like this

```json
<input type="hidden" name="idProduct" value="577919">
```

The value is what you put in Cardmarket ID.

Condition is optional. If your sheet has a `Condition` column, each card's price is scaled down from the Near Mint price by its condition (see [Price sources and condition](#price-sources-and-condition)). Leave it blank for Near Mint. Graded cards (an Edition of PSA, BGS, CGC or SGC) are never discounted.

Edition Wanted is optional too. The `Edition Owned` column says which copy of a card you have (✔, 1st Edition, Unlimited, PSA10, ✖ and so on); `Edition Wanted` says which edition the row is for: 1st Edition, LIMITED EDITION or Unlimited. When it's filled in, the card is priced as that edition whether you own it or not, so a collection can keep a 1st Edition and an Unlimited copy of the same card as two rows. An owned Unlimited copy normally counts as needing an upgrade; with Edition Wanted set to Unlimited it counts as owned. Leave it blank to price each card by its Edition Owned, as before. Sheets with a single `Edition` column still work.

Price Override is optional too. Type a price into a card's `Price Override` cell and it's used as that card's price instead of the TCGplayer or Cardmarket one, every run, until you clear it. Use it for cards the price sources get wrong: graded cards (both sources only price ungraded copies), or rare promos whose averages lag behind what they actually sell for. Overrides aren't scaled by condition, and Price Source shows `Price Override`.

TCGplayer ID and Price Source are optional too. With a `TCGplayer ID` column, the program fills in the TCGplayer product it matched each card to, so you can check it; if a match is wrong, type the right ID in (it's the number in the card's tcgplayer.com/product/... link) and it's used from then on. With a `Price Source` column, each row says where its price came from, including which TCGplayer printing was used - for example `TCGplayer (1st Edition)`, `TCGplayer (Reverse Holofoil)` or `Cardmarket`.

Own? and Bought For are only required if you want to use the collection value part of the sheet, as this will add up the values of the cards you own and show you the amount left to spend. These values are an average so not 100% accurate but it's better than nothing. If you pulled a card yourself, put `Pulled` in Bought For instead of a price; it counts as nothing spent.

### Price sources and condition

Cardmarket's free price guide mixes every language and condition of a card into one number, so for English cards (especially 1st Edition and US prints) it's often off. By default the program now uses **TCGplayer** market prices (worked out from recent sales, priced separately for each printing - 1st Edition / Unlimited / Limited, Normal / Holofoil / Reverse Holofoil) If a card has no recent sales on TCGplayer but has copies for sale, the cheapest listing is used instead, and Price Source says `lowest listing` - treat those as a ceiling, as asking prices can be well above what a card sells for. The **Cardmarket** price is used for any card TCGplayer doesn't have, or has no sales or listings for. TCGplayer prices are in US dollars and converted to your currency. Pick "Cardmarket only" in the price source dropdown, use `/p c` on the CLI, or set `priceSource` to `Cardmarket` to go back to the old behaviour. The Trend / 7-day / 30-day choice applies to Cardmarket prices.

TCGplayer prices come from [tcgcsv.com](https://tcgcsv.com), a free daily copy of TCGplayer's catalogue (updated around 20:00 UTC). TCGplayer uses different IDs from Cardmarket, so each card is matched once and remembered in `tcgplayer-map.json` next to the config file:

- **Magic: The Gathering** - exact, using [Scryfall](https://scryfall.com), which stores both IDs.
- **Yu-Gi-Oh!** - by set code, rarity and card name (Set Code and Rarity columns needed). Colour variants (Duelist League, Legendary Decks) and art variants (Rarity Collection A/B/C) are told apart. Promos TCGplayer files under another set (the Nike NKC1 cards are in "Miscellaneous Promotional Cards") are found by their set code. When the versions of one card are named differently on each site (Magnificent Mavens' V.1 / V.2 vs Secret / Ultra Pharaoh's Rare), they're paired by price, cheapest to dearest, and the log says so - check those TCGplayer IDs.
- **Pokémon** - by set name, card number and card name (Set Name and Set Code columns needed). Promos and stamped cards that TCGplayer files elsewhere ("Miscellaneous Cards & Products", "Alternate Art Promos", Prize Packs) are found by card number; put the stamp in brackets after the set name, e.g. `Ancient Origins (Build-A-Bear Workshop stamped)`, so the right one is picked.

Cards that aren't sold on TCGplayer - EU-only prints like `LOB-E056`, Japanese cards, most stamped promos - keep using Cardmarket. A card that couldn't be matched is tried again after a week. To redo every match, delete `tcgplayer-map.json`.

**Condition.** The Condition column takes TCGplayer's grades (`NM`, `LP`, `MP`, `HP`, `DMG`) or Cardmarket's (`MT`, `NM`, `EX`, `GD`, `Light Played`, `PL`, `PO`), written out or abbreviated. A bare `LP` means TCGplayer's Lightly Played; Cardmarket's grades line up as EX = LP, GD and "Light Played" = MP, PL = HP, PO = DMG. Neither TCGplayer's free data nor Cardmarket's price guide has prices per condition, so the Near Mint price is multiplied by:

| Condition | % of Near Mint |
|---|---|
| Near Mint / Mint | 100% |
| Lightly Played (EX) | 80% |
| Moderately Played (GD) | 62% |
| Heavily Played (PL) | 45% |
| Damaged (PO) | 30% |

These come from Cardex's comparison of the actual condition prices of about 16,800 English Pokémon printings (medians: LP 66%, MP 46%, HP 33%, DMG 26% for cards up to 2016; 77% / 61% / 44% / 38% for 2017-2019) together with the usual guide and buylist ranges (LP 80-90%, MP 60-75%, HP 40-55%, DMG 20-35%). Older cards lose more value from wear than newer ones, so if your collection is mostly vintage you may want lower numbers. Change them with `conditionPercentages` in the config file.

### Collection Viewer

Open the **Collection** tab in the app to browse a spreadsheet visually: every card is shown as a tile with its image, set, rarity, price, edition and what you paid for it.

The app has a blue-to-purple gradient look; the **☾ Dark** button at the top right switches to dark mode (and **☀ Light** back), and the app remembers your choice (`darkMode` in the config file).

- **Status filters** - each card is put into one of three groups, using the same rules as the template's Edition column:
  - **Owned** - ✔, 1st Edition, PSA9, PSA10, etc.
  - **Needs upgrade** - Unlimited (unless Edition Wanted is Unlimited), or PSA1 to PSA8
  - **Not owned** - ✖ (or blank)

  Click a group to show or hide it, or use **Only upgrades** / **Only not owned** / **Show all**.
- **Search** by card name, set name, set code, rarity or Cardmarket ID, filter by game, and sort by price, release date, set or status.
- The bar at the bottom shows the value of the cards on screen, your collection value, amount spent, cost to complete and how much of the collection you own.
- Images come from the sheet's Image column, or from the app's `ImageCache` if the sheet doesn't have one.
- **+ Add card** - search every card by name, set or set code (e.g. `dark magician girl MFC`, `eevee jungle`, `LOB-E056`) and add one to the spreadsheet. It goes in a new row after your last card, as not owned (✖), with Game, Card Name, Set Name, Set Code, Rarity, Cardmarket ID, TCGplayer ID, Edition Wanted and Release Date filled in (only the columns your sheet has). Each edition is its own result - 1st Edition, Unlimited and Limited for Yu-Gi-Oh!, normal and Reverse Holo for Pokémon. Cards already in the spreadsheet are marked, and a row with no Edition Wanted counts for every edition. Results in orange are worth a check: the TCGplayer card was guessed between several versions, or Cardmarket doesn't say which set code it is - the picture of the selected card shows its language code. Update Prices fills in the new card's price and picture. A backup is made first, as with any edit.
- If a card's image couldn't be downloaded, open it in the editor and press **Add image...** to choose a picture yourself (JPG, PNG, WebP, BMP or GIF). It goes into the card's Image cell, replacing any picture already there, and into the `ImageCache` so price updates reuse it.
- **Editing** - click a card to open it in the side panel, pick its Edition (or use the ✔ / 1st Edition / Limited / Unlimited / ✖ buttons), enter what you paid in **Bought for**, and press **Save** (or Enter). Only the Edition and Bought For cells are changed; Own? and the summary cells update themselves. A backup is made before the first change to each file, and saving is refused while the file is open in LibreOffice or Excel, so your change isn't overwritten.
- The first button on the **Update Prices** tab is named after the spreadsheet open on the Collection tab (e.g. **Update Template**) and updates it, then reloads it.
- After you update prices on the **Update Prices** tab, the Collection tab loads that spreadsheet automatically. **Reload** re-reads it if you've edited the file yourself.

### Backups

Every run copies your spreadsheet into a `Backups` folder next to it before making any changes, named `<filename>.<timestamp>.bak`. By default the 5 most recent backups per file are kept and older ones are pruned automatically; change this in the config file (see below) if you want more or fewer.

### Retries

Downloads (price guide, TCGplayer prices + FX rate) automatically retry a few times with a short backoff if Cardmarket or the FX API has a hiccup, instead of failing the whole run on one bad request. Retry count and delay are configurable (see below).

### Config file

Your last-used currency, price source, price type and default game are remembered automatically. Retry and backup settings live in a small JSON config file:

- Windows: `%AppData%\PlutoPriceUpdater\config.json`
- Linux: `~/.config/PlutoPriceUpdater/config.json` (or the Flatpak-sandboxed equivalent)

If you used the app before it was renamed, your settings, image cache and TCGplayer matches are copied over from the old `CardmarketPriceUpdater` folder the first time it runs.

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
  "backupRetentionCount": 5
}
```

It's created automatically on first run with these defaults - delete it to reset.

### Card database

PlutoPrice Updater keeps a database of every Magic: The Gathering, Pokémon and Yu-Gi-Oh! card on Cardmarket and TCGplayer. It lists each card's Cardmarket ID, TCGplayer ID, set, number and rarity, the printings TCGplayer sells it in (1st Edition, Unlimited, Limited, Normal, Holofoil, Reverse Holofoil, Foil...), and which Cardmarket product goes with which TCGplayer one. It's rebuilt every Monday by a GitHub Action and published to the [Card Database release](https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/tag/card-database) as `cards.db.gz`, a SQLite file. It has no prices: prices are still downloaded fresh on every run.

The links between Cardmarket and TCGplayer IDs come from:

- **Magic: The Gathering** - [Scryfall](https://scryfall.com), which stores both IDs.
- **Pokémon** - [TCGdex](https://tcgdex.dev), which stores both IDs for every variant (Normal, Holo, Reverse Holo, 1st Edition, Poké Ball foil...). Cards TCGdex doesn't have IDs for, mostly promos, are matched by set, name and attacks.
- **Yu-Gi-Oh!** - nothing stores both, so they're worked out: each Cardmarket expansion is matched to the TCGplayer set sharing most of its cards, then each card by name. Each link records how sure it is: `Unique` (the only card with that name in the set - reliable), `Version` (one of several versions of a card in a set, such as V.1/V.2, alternate arts or colours, paired by rarity, price and age - check these), or `Shared` (Cardmarket lists more copies of the card than TCGplayer, so they're all linked to the one TCGplayer product). Cards with several versions that couldn't be told apart are left unlinked rather than guessed.

The Collection tab's **+ Add card** uses it (see [Collection Viewer](#collection-viewer)), downloading it the first time and again when it's a week old. To download it from the CLI, run `/carddb`. It's saved as `cards.db` next to the config file.

Cardmarket doesn't publish set codes, so Yu-Gi-Oh! cards that aren't on TCGplayer (European prints such as LOB-E056, Asian-English prints) get theirs from [YGOPRODeck](https://ygoprodeck.com). When Cardmarket has several versions of a card in one set and nothing says which is which, each shows every code that could be its own (LOB-070 / LOB-E056 / LOB-EN070); Cardmarket's picture of each has its language code on it.

### CLI Usage

Run the executable from a terminal using these commands for headless use (same on Windows and Linux):

- /f to specify a filename, for example: `./PlutoPrice-Updater /f ./Template.ods`
- /d to specify a directory, this will run through every .xlsx and .ods in that directory, for example: `./PlutoPrice-Updater /d ./`
- /r combined with /d, also searches subdirectories
- /c to specify a currency, by default it's set to auto which will use GBP, for example: `./PlutoPrice-Updater /c e /f ./Template.ods` (`/c e` is EUR €, `/c p` is GBP £, `/c u` is USD $)
- /g to specify the game used when the spreadsheet has no Game column (or a blank Game cell), for example: `./PlutoPrice-Updater /g p /f ./Template.ods` (`/g y` is Yu-Gi-Oh!, `/g m` is Magic: The Gathering, `/g p` is Pokémon; defaults to Yu-Gi-Oh!)
- /p to specify the price source, for example: `./PlutoPrice-Updater /p c /f ./Template.ods` (`/p t` is TCGplayer with Cardmarket as backup, `/p c` is Cardmarket only; defaults to TCGplayer)
- /noimages to skip adding card images, even if the sheet has an Image column
- /carddb to download the latest [card database](#card-database), for example: `./PlutoPrice-Updater /carddb`. On its own it just downloads the database; with /f or /d it then updates prices as normal
- /log to log output to a file, for example: `./PlutoPrice-Updater /f ./Template.ods /log ./log.txt`
- /q, /quiet, /s, /silent all allow you to run silently with no console output at all, for example `./PlutoPrice-Updater /f ./Template.ods /s`

### Example Spreadsheet

<!-- template-table:start -->

| Image | Release Date | Game | Set Name | Set Code | Card Price (£) | Price Override (£) | Price Updated | Price Source | Cardmarket ID | TCGplayer ID | Rarity | Edition Wanted | Own? | Edition Owned | Condition | Bought For (£) | Collection Value (£) | Remaining Cards |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019000000244EF4E4475.jpg" alt="LOB-001" height="64"> | 03/08/2002 | Yu-Gi-Oh! | Legend of Blue-Eyes White Dragon | LOB-001 | £91.54 |  | 2026-12-07 | TCGplayer (Unlimited) | 102241 | 21792 | Ultra Rare | 1st Edition | ✔ | Unlimited | NM | Pulled | £7,256.11 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019900000258691BFA51.jpg" alt="CSOC-EN039" height="64"> | 11/18/2008 | Yu-Gi-Oh! | Crossroads of Chaos | CSOC-EN039 | £315.50 |  | 2026-12-07 | TCGplayer (Unlimited) | 108490 | 28432 | Ghost Rare | 1st Edition | ✔ | 1st Edition | NM | £500.00 | Amount Spent (£) | Upgrades Remaining |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/100000000000019A000002583635EE50.jpg" alt="NKC1-EN002" height="64"> | 09/12/2025 | Yu-Gi-Oh! | Nike Collaboration Cards (special) | NKC1-EN002 | £308.90 |  | 2026-12-07 | TCGplayer (Limited) | 845882 | 682794 | Prismatic Secret Rare | LIMITED EDITION | ✔ | PSA10 | NM | £200.00 | £6,300.00 | 1 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/1000000000000145000001C2D0C05B4F.jpg" alt="BS 4" height="64"> | 01/09/1999 | Pokémon | Base Set | BS 4 | £593.76 |  | 2026-12-07 | TCGplayer (Holofoil) | 660224 | 42382 | Holo rare | 1st Edition | ✖ | ✖ | LP |  | Amount to Complete Collection (£) | Total Cards |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/10000000000001AF00000258CC53E96F.jpg" alt="PAF 232" height="64"> | 01/26/2024 | Pokémon | Paldean Fates | PAF 232 | £574.23 |  | 2026-12-07 | TCGplayer (Holofoil) | 751779 | 534919 | SIR |  | ✔ | PSA9 | NM | £600.00 | £593.76 | 7 |
| <img src="https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/images/template/10000000000001AF0000025879D6A61F.jpg" alt="LEA" height="64"> | 08/05/1993 | MTG | Alpha | LEA | £5,965.94 |  | 2026-12-07 | Cardmarket | 5465 | 1042 | Rare |  | ✔ | ✔ | MP | £5,000.00 |  | % of Cards Owned |
|  | 06/26/2002 | Yu-Gi-Oh! | Metal Raiders | MRD-018 |  |  |  |  | 102054 | 21762 | Ultra Rare | 1st Edition | ✔ | 1st Edition |  |  |  | 85.71% |

<!-- template-table:end -->

#### Changelog

#### Latest Update

**Version 5.3.0.0**

- **_5.3.0.0_** Card database: every Magic: The Gathering, Pokémon and Yu-Gi-Oh! card on Cardmarket and TCGplayer, with each card's Cardmarket ID, TCGplayer ID, set, set code, rarity and printings (1st Edition, Unlimited, Limited, Reverse Holo...), and which Cardmarket product goes with which TCGplayer one. It's rebuilt every Monday and with each release, and downloaded the first time you need it. See Card database in the README.
- **_5.3.0.0_** Add card: on the Collection tab, press + Add card, search by card name, set or set code, and add the card to your spreadsheet as a new row with its Cardmarket ID, TCGplayer ID, set, set code, rarity, Edition Wanted and release date filled in. Each edition (1st Edition, Unlimited, Reverse Holo...) is its own result, cards already in the spreadsheet are marked, and a picture of the selected card is shown, so versions Cardmarket doesn't name (LOB-070, LOB-E056, LOB-EN070...) can be told apart by the language code on the picture. Its price and picture are filled in straight away. Accents and symbols don't matter: Pokemon finds Pokémon, Eevee-GX finds Eevee GX, and ◇, ★ and δ find TCGplayer's Prism Star, Star and Delta Species. Cards TCGplayer sells that aren't matched to a Cardmarket product (some promos, stamped cards, Duelist League and World Championship cards) are listed too, and are added with only their TCGplayer ID. Early Yu-Gi-Oh! sets that Cardmarket lists several times (Legend of Blue Eyes White Dragon, Metal Raiders, Magic Ruler, Spell Ruler, Pharaoh's Servant, Labyrinth of Nightmare, Legacy of Darkness, Dark Crisis, Invasion of Chaos) have each print under its own code: North American, European (-E), -A and Worldwide English (-EN). Other-language copies are marked as such.
- **_5.3.0.0_** `/carddb` on the CLI downloads the latest card database.
- **_5.3.0.0_** Update Prices also prices rows that have a TCGplayer ID but no Cardmarket ID, from TCGplayer.
- **_5.3.0.0_** Cardmarket pictures are found again: their folder is the card's Cardmarket expansion, which the card database knows, instead of a folder guessed from the set code. Without the card database the old guesses are still tried.
- **_5.3.0.0_** The Owned, Needs upgrade and Not owned filters on the Collection tab no longer have their counts cut off when a long file name wraps the toolbar.


#### Older Updates

<details markdown="1">
<summary><strong>Version 5.x - The PlutoPrice Update</strong></summary>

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
