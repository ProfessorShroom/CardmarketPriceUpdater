# Changelog

## 5.4.2.0

### Added
- A "Prices not updated today" warning now shows at the top of the collection tab, next to the file name, when none of the cards in the sheet have today's date under Price Updated. Hover over it to see the date of the last price update.

### Changed
- The Prices button on the collection tab now sits with the other filter buttons and has a dot like they do: green when prices are shown, red when they're hidden.

## 5.4.1.0

### Added
- You can now hide the price of the card below the image in the collection tab.

## 5.4.0.3

### Fixed
- Under "Price Source", TCGPlayer is now named correctly.

## 5.4.0.2

### Fixed
- Fixed edition labels in the collection view, so it now displays 1st Edition, not 1st, etc.

## 5.4.0.1

### Fixed
- The Mac version for Intel Macs (`PlutoPriceUpdater-macOS-x64.zip`) is now built with each release. In 5.4.0.0 its build failed while signing the app, so only the Apple Silicon version was available.

## 5.4.0.0

### Added
- Mac version: each release has `PlutoPriceUpdater-macOS-arm64.zip` for Apple Silicon Macs and `PlutoPriceUpdater-macOS-x64.zip` for Intel Macs (macOS 14 or later). Drag the app into Applications; the first time, macOS asks you to allow it in System Settings → Privacy & Security. It updates itself like the Windows installer: click the version link when a new version is out and it downloads the update, checks its signature, replaces itself and reopens.
- New Collection on the Collection tab: choose where to save it, and you get an empty collection spreadsheet with all the columns, totals and formatting of Template.ods, ready for + Add card. No need to download the template.
- Remove a card from your collection: select it on the Collection tab and press Remove from collection. Its row is deleted, the cards below move up a row (with their prices and pictures), and the totals update. A backup is made first.
- Update Prices writes which version of PlutoPrice Updater it ran with into the spreadsheet, under an "Updated With" label below the summary cells (Remaining Cards, % of Cards Owned...). Move the label anywhere you like: the version is always written in the cell below it. The log starts with the version too.

### Changed
- The Collection tab's Edition list and quick buttons only offer the editions a card was really printed in (1st Edition, LIMITED EDITION, Unlimited), going by the card database: Dark Beginning 1 only offers Unlimited, and modern Pokémon cards offer neither 1st Edition nor Unlimited. ✔, ✖ and the PSA grades are always there, and so is whatever the row already says. Hover over the list to see what the database says. Without the card database every edition is offered as before.
- The card database can be corrected by hand: pairs of Cardmarket and TCGplayer IDs that have been checked are kept in the repository and override the database's own guesses. The first ones fix Dark Magician Girl LDS3-EN082 (Red/Blue) and MP24-EN009/EN053, Red-Eyes Black Dragon RP01-EN011 and Black Rose Dragon CSOC-EN039 (Ghost Rare), the Hidden Fates Eevees 48 and 49 and the regular and Pokémon Center Eevee SVP 173 (which TCGdex had swapped), and link promos that weren't linked before (RDS-ENSE2, BPT-005, PCJ-EN001, LEDU-EN000, NKC1-EN002, and Eevee promos, World Championship deck cards and Prize Pack cards).
- Update Prices matches cards to TCGplayer using the card database, in the app and on the CLI, so new cards are matched straight away instead of by searching TCGplayer. It only trusts a link when the database is sure of it and it agrees with the row's Set Code and Rarity (and special foils like Cosmos or Cracked Ice). Otherwise a card matched before keeps its old match, and the database's guess is used only for cards that have never been matched. A TCGplayer ID in the sheet always wins. Where the database knows several TCGplayer products for a card, it picks the one matching the row's set code, rarity, edition (1st Edition), Reverse Holo, stamp or etched finish.
- Magic: The Gathering cards are matched to TCGplayer much faster the first time: the card database now knows which TCGplayer set each card is in (from Scryfall), so there's no need to search every set. A Template.ods with an empty cache went from 16 to 3 seconds.
- The README is reorganised: a short Getting started at the top, and everything else under Advanced in sections you can open, plus a new screenshot of Add card (also on the website).
- The card database links Yu-Gi-Oh! cards that Cardmarket and TCGplayer call by different names, by their set code. For example Cardmarket's "Black Dragon's Chick" is TCGplayer's "Red-Eyes B. Chick", so SOD-EN017, SD1-EN007, DR3-EN017 and SDDC-EN007 are now linked, and so are 82 other cards.
- Update Prices downloads the card database the first time and when it's a week old, so CLI and server runs get the same matching and Cardmarket pictures as the app.

### Fixed
- Pictures that are no longer used are dropped from .ods files when they're saved, instead of staying inside the file.
- Add card marks a card as already in the spreadsheet as soon as you've added it, instead of only after closing and reopening Add card.
- Add card marks a Yu-Gi-Oh! card as already in the spreadsheet when TCGplayer only has one edition of it, even if the row's Edition Wanted says another (Dark Beginning 1 is only Unlimited, so a 1st Edition DB1-EN126 row is the same card).

## 5.3.0.0

### Added
- Card database: every Magic: The Gathering, Pokémon and Yu-Gi-Oh! card on Cardmarket and TCGplayer, with each card's Cardmarket ID, TCGplayer ID, set, set code, rarity and printings (1st Edition, Unlimited, Limited, Reverse Holo...), and which Cardmarket product goes with which TCGplayer one. It's rebuilt every Monday and with each release, and downloaded the first time you need it. See Card database in the README.
- Add card: on the Collection tab, press + Add card, search by card name, set or set code, and add the card to your spreadsheet as a new row with its Cardmarket ID, TCGplayer ID, set, set code, rarity, Edition Wanted and release date filled in. Each edition (1st Edition, Unlimited, Reverse Holo...) is its own result, cards already in the spreadsheet are marked, and a picture of the selected card is shown, so versions Cardmarket doesn't name (LOB-070, LOB-E056, LOB-EN070...) can be told apart by the language code on the picture. Its price and picture are filled in straight away. Accents and symbols don't matter: Pokemon finds Pokémon, Eevee-GX finds Eevee GX, and ◇, ★ and δ find TCGplayer's Prism Star, Star and Delta Species. Cards TCGplayer sells that aren't matched to a Cardmarket product (some promos, stamped cards, Duelist League and World Championship cards) are listed too, and are added with only their TCGplayer ID. Early Yu-Gi-Oh! sets that Cardmarket lists several times (Legend of Blue Eyes White Dragon, Metal Raiders, Magic Ruler, Spell Ruler, Pharaoh's Servant, Labyrinth of Nightmare, Legacy of Darkness, Dark Crisis, Invasion of Chaos) have each print under its own code: North American, European (-E), -A and Worldwide English (-EN). Other-language copies are marked as such.
- `/carddb` on the CLI downloads the latest card database.

### Changed
- Update Prices also prices rows that have a TCGplayer ID but no Cardmarket ID, from TCGplayer.
- Cardmarket pictures are found again: their folder is the card's Cardmarket expansion, which the card database knows, instead of a folder guessed from the set code. Without the card database the old guesses are still tried.

### Fixed
- The Owned, Needs upgrade and Not owned filters on the Collection tab no longer have their counts cut off when a long file name wraps the toolbar.

## 5.2.0.0

### Added
- Windows installer, PlutoPriceUpdater-Setup.exe, in each release. It installs for your user only, so no admin rights are needed, and adds a Start Menu shortcut, an optional desktop icon and an uninstaller in Apps & Features.
- One-click updates when installed: when a new version is out, click the version link at the bottom of the app and it downloads the update, installs it and reopens. However many versions behind you are, it goes straight to the newest.
- Template.ods and Template.xlsx are attached to each release.
- Betas: test versions such as 5.2.0.0b4 are released as prereleases on GitHub. If you install one, it's offered newer betas and the full release as updates, and once you're on the full release you're only offered full releases again. A full release is never offered a beta. Beta notes are in CHANGELOG-BETA.md.

### Changed
- The portable PlutoPriceUpdater.exe is still in each release. Its version link opens the download for the new exe as before.
- On versions from before the installer, the version link's download is now the installer.

## 5.1.2.0

### Added
- Each card on the Collection tab has a small badge in the corner of its picture saying which version it is: 1st, Limited or Unlim (from Edition Wanted), and Rev Holo for reverse holos. Two rows for the same card are easy to tell apart.
- The Collection tab's search and card tooltips include Edition Wanted.

## 5.1.1.0

### Added
- Optional Edition Wanted column, after Rarity, for collections that keep more than one edition of a card (a 1st Edition and an Unlimited copy as two rows). Each row is priced as the edition it names (1st Edition, LIMITED EDITION or Unlimited) whether you own it yet or not. Leave it blank to price the card by the edition you own, as before.

### Changed
- The template's Edition column is now called Edition Owned, and the template has the new Edition Wanted column. Sheets with a plain Edition column still work.
- An owned Unlimited copy whose Edition Wanted is Unlimited counts as owned instead of needing an upgrade, on the Collection tab and in the template's row colours and Upgrades Remaining count.

## 5.1.0.1

### Fixed
- The red/green status line along the top of each card on the Collection tab had square corners that poked out past the card's rounded outline. It now follows the outline.

## 5.1.0.0

### Added
- New look: a blue-to-purple gradient behind the whole app, with see-through panels.
- Dark mode button at the top right, to switch to a plain dark look (the gradient stays on the tab strip). The app remembers your choice.

### Changed
- Card images come from TCGplayer when the card has a TCGplayer product: about three times the resolution of Cardmarket's, and special versions (Poké Ball and Master Ball patterns, Cosmos holos) get their own picture. Cards without one still get Cardmarket's image. Pictures already in a sheet are left as they are.

### Fixed
- Reverse holo rows (a rarity containing "Reverse") are priced as reverse holos: TCGplayer's Reverse Holofoil price, or Cardmarket's reverse holo price when TCGplayer has none, instead of the normal card's price.

## 5.0.3.0

### Added
- Optional Price Override column: a price typed into it is used as the card's price and never replaced, for cards the price sources get wrong - graded cards, or fast-moving promos whose averages lag behind. It isn't scaled by condition, Price Source shows "Price Override", and it works on rows without a Cardmarket ID too. The template has the new column, after Card Price.

## 5.0.2.0

### Added
- A button at the start of the Update Prices tab, named after the spreadsheet open on the Collection tab (e.g. "Update Template"), that updates that spreadsheet without browsing for it, then reloads it.

### Fixed
- The screenshots in the README and on the website showed the wrong tabs (the Update Prices one showed an empty Collection tab, and the Collection one showed Update Prices).

## 5.0.1.0

### Changed
- When TCGplayer has no recent sales for a card but has copies for sale, the cheapest listing is used instead of falling back to Cardmarket. Price Source shows it as e.g. `TCGplayer (Unlimited, lowest listing)`, since an asking price can be well above what the card actually sells for. Cards with no sales or listings on TCGplayer still use Cardmarket.

### Added
- The Price Source column now says which TCGplayer printing each price is for, e.g. `TCGplayer (1st Edition)` or `TCGplayer (Unlimited)`.

### Fixed
- Yu-Gi-Oh! promos that TCGplayer files under a different set are now found by their set code - e.g. the Nike NKC1 cards, which are in "Miscellaneous Promotional Cards". The first run after updating searches every TCGplayer set once (cached for a week).
- Versions of a Yu-Gi-Oh! card that Cardmarket and TCGplayer name differently are now matched: if only one version is left it's that one, otherwise they're paired by price - e.g. Magnificent Mavens' V.1 / V.2 to Secret / Ultra Pharaoh's Rare. These are logged so you can check them.
- Pokémon promos and stamped cards filed under other TCGplayer sets are now found: "Miscellaneous Cards & Products" (Build-A-Bear, Holiday Calendar), "Alternate Art Promos" (e.g. SUM 101a) and the like are searched by card number, using the words in brackets after the set name ("Ancient Origins (Build-A-Bear Workshop stamped)") to pick the right one.
- Prize Pack cards are now matched when the sheet says they're stamped, and Battle Academy cards when it doesn't (every Battle Academy card is stamped on TCGplayer). Battle Academy's several stamped versions of one card are paired by price, like Yu-Gi-Oh! versions.
- Cards remembered as "not on TCGplayer" are looked for again after updating, instead of waiting a week.
- Cards with their Edition set to "Unlimited" were treated as Limited Edition, so they always fell back to the Cardmarket price instead of using TCGplayer's Unlimited price.

## 5.0.0.1

### Changed
- The Flatpak's ID is now `io.github.professorshroom.PlutoPriceUpdater` to match the new name (it was `io.github.professorshroom.CardmarketPriceUpdater`). The Flatpak update script installs the new app, copies your settings, image cache and TCGplayer matches across, and removes the old one. If you run it with `flatpak run`, use the new ID.

## 5.0.0.0 - The PlutoPrice Update

### Changed
- Renamed to PlutoPrice Updater (formerly Cardmarket Price Updater), as prices no longer come only from Cardmarket. Settings, the image cache and TCGplayer matches are copied over from the old config folder the first time it runs, the Flatpak keeps its ID so existing installs update in place, and the old install scripts and `CardmarketPriceUpdater` command still work.

### Added
- Prices now come from TCGplayer by default (via tcgcsv.com), priced separately for each printing - 1st Edition / Unlimited / Limited and Normal / Holofoil / Reverse Holofoil - with the Cardmarket price guide used for cards TCGplayer doesn't sell or has no recent sales for. Choose "Cardmarket only" in the new price source dropdown, or use `/p c` on the CLI, to keep the old behaviour.
- Cards are matched to TCGplayer automatically (exactly via Scryfall for MTG; by set code, rarity and name for Yu-Gi-Oh!; by set, number and name for Pokémon) and remembered, so it's only done once per card.
- Optional Condition column: prices are scaled from Near Mint by condition (LP 80%, MP 62%, HP 45%, DMG 30% by default, editable in the config file). Accepts TCGplayer and Cardmarket grades; graded cards aren't discounted.
- Optional TCGplayer ID column, filled in with each card's match and used instead if you type a different ID, and an optional Price Source column showing where each price came from.
- The template has the new Price Source, TCGplayer ID and Condition columns.

### Fixed
- `/d` on the CLI now works with absolute paths on Linux and macOS (they start with `/`, so they were mistaken for the next flag).

## 4.2.0.1

### Fixed
- Card images are now found for the 2-Player Starter Set (STAX), the 2006-2007 and 2017 World Championship prize cards (WCPS, 2017) and the Shonen Jump Scholastic and Jump Pack promos (JMPS), whose images Cardmarket keeps under a different set code.
- The command line no longer crashes at "Press any key to exit..." when it's run without a console, for example from a script or a scheduled task.

## 4.2.0.0

### Added
- Added a Recent button to the Update Prices tab to update a spreadsheet you've used before without browsing for it.

### Changed
- Collection is now the first tab, so it's what you see when the app opens.

## 4.1.0.0

### Added
- The last spreadsheet you used now opens in the Collection tab when the app starts.
- Added a Recent button to the Collection tab for reopening spreadsheets you've opened or updated before, with an option to clear the list.
- When no spreadsheet is open, the Collection tab lists your recent spreadsheets so you can open one with a single click.

## 4.0.0.0 - The Collection Update

### Added
- Added a Collection tab that shows every card in a spreadsheet as a tile with its image, set, rarity, price, edition and what you paid for it.
- Cards can be shown or hidden by status (Owned, Needs upgrade, Not owned), with quick Only upgrades / Only not owned / Show all buttons.
- Added search by name, set name, set code, rarity or Cardmarket ID, a game filter, and sorting by price, release date, set or status.
- Added a summary bar with the value of the cards shown, collection value, amount spent, cost to complete and the percentage owned.
- Cards can be edited from the Collection tab: click a card to set its Edition and Bought For, then save straight back to the spreadsheet. A backup is made before the first change to each file, and saving is refused while the file is open in LibreOffice or Excel.
- Added an Add image button to the card editor for cards whose image couldn't be downloaded. Pick a JPG, PNG, WebP, BMP or GIF and it is placed in the card's Image cell, replacing any existing picture, and saved to the image cache. Large images are shrunk automatically.
- Cards you pulled yourself can be marked as Pulled in the card editor. This saves "Pulled" in Bought For instead of a price, counts as nothing spent, and the summary bar shows how many cards you pulled and what they're worth.
- Edition badges use the same colours as the template: PSA10 is purple with gold, PSA9 is purple, upgrades are blue, owned is green and not owned is red.

### Changed
- The main window now has two tabs, Update Prices and Collection, and opens larger.
- After a price update the Collection tab loads the updated spreadsheet so the new prices show straight away.

### Fixed
- Totals such as Collection Value and Amount Spent are now correct when the spreadsheet is opened after an update, instead of showing old values until it is recalculated.
- The template's Bought For colouring now shows Pulled in green instead of red.
- Log lines in the app and the CLI no longer show the time twice.
- The template's Total Cards now counts every card rather than only owned ones, so % of Cards Owned is correct.

## 3.0.0.0 - The .NET 10 Update

### Changed
- Upgraded from .NET 8 to .NET 10.
- Upgraded Avalonia from 11.2.1 to 12.2.0.
- Upgraded EPPlus from 8.6.1 to 8.7.3.
- Changed the license from Apache 2.0 to a Personal Use License.
- The Flatpak release information and `update.xml` now update automatically on release.
- `update.xml` is only updated once the new Windows exe is available to download.

### Fixed
- Fixed known security vulnerabilities in packages used by EPPlus (`System.Security.Cryptography.Xml` and `System.Security.Cryptography.Pkcs`).
- Corrected the license, links and release information in the Flatpak metadata.

### Removed
- Removed the leftover Flathub packaging (`nuget-sources.json`, the Flathub manifest and its docs). The Flatpak download on the releases page is unaffected.

## 2.3.0.2

### Fixed
- Corrected how images are download, set codes aren't always consistent. This will require more updates as I go and find additional set codes that don't work.

## 2.3.0.1

### Fixed
- Widened window as the close button was cut off.
- Stopped Cardmarket from rejecting image download requests.

## 2.3.0.0

### Added
- Added an image field to the spreadsheet (this is optional, but a nice touch), the software can download an image of the card from Cardmarket and please at in the first column.

## 2.2.0.1

### Fixed
- Corrected some comments and dates.

## 2.2.0.0

### Added
- Added support for LibreOffice / OpenOffice spreadsheets (`.ods`) alongside `.xlsx`. Prices and the Price Updated date are written straight into the `.ods` file, and the rest of the file (styles, column widths, currency formatting, other sheets) is left untouched. No LibreOffice install is needed.

### Changed
- The GUI file picker now offers `.xlsx` and `.ods` (with an "all spreadsheets" filter), and the CLI `/d` flag now picks up `.ods` files as well as `.xlsx` ones.
- CLI `/d` now matches `.xlsx`/`.ods` case-insensitively on Linux and skips Excel's temporary `~$` lock files.

### Fixed
- An empty sheet no longer crashes the program when it looks for the column headers.

## 2.1.0.0

### Added
- Added a game dropdown to the GUI and a `/g` flag to the CLI (`/g y` Yu-Gi-Oh!, `/g m` Magic: The Gathering, `/g p` Pokémon) to choose the default game. The choice is remembered as `defaultGame` in the config file.

### Changed
- The `Game` column is now optional. If a sheet has no Game column, every row uses the default game, which is Yu-Gi-Oh! unless you choose another.
- Prices are now checked against the correct game for each row instead of all three games at once, and only the price guides for games actually in your sheet are downloaded. Blank or unrecognised Game cells fall back to the default game.

### Fixed
- Fixed a temp file being left behind when the required column headers could not be found.
- Fixed the README config example using the wrong (PascalCase) key names.

## 2.0.3.2

### Fixed
- Fixed Flatpak crash due to missing argument in dotnot build command.

## 2.0.3.1

### Changed
- Moved `update.xml` back to the repo root (pre-2.0 installs expect it there) and updated the update-checker URL, docs, and project layout references to match.

### Fixed
- Fixed the Linux CLI release workflow failing with a 403 - it was missing the `contents: write` permission the other two release workflows already had, so it couldn't create/attach to the release.
- Fixed a few leftover references to the old hyphenated repo name (`Cardmarket-Price-Updater`) in the README and update-checker URL, pointing them at the current `CardmarketPriceUpdater`.

## 2.0.3.0

### Added
- Added a self-contained Linux `linux-x64` CLI build, published alongside the exe and Flatpak on every release - lets headless/server users run the CLI directly with no Flatpak, GUI runtime, or display required.

### Changed
- Releases are now fully automated: pushing a version tag (`vx.x.x.x`) builds and attaches the Windows exe, the Flatpak bundle, and the Linux CLI tarball to the release, no manual upload needed.

### Fixed
- Fixed `packaging/flatpak/io.github.professorshroom.CardmarketPriceUpdater.yml` - it was still cloning an old hyphenated repo name pinned to `v2.0.2.0` instead of building from your local checkout. It now builds from a local publish output, matching what the packaging docs always said it did.

## 2.0.2.0

### Removed
- Removed Flathub compliance, it's too strict and not worth the hassle.

## 2.0.1.0

### Fixed
- Flathub compliance fixes for the Flatpak packaging (metadata/manifest cleanup) - no functional changes to the app itself.

## 2.0.0.0 - The .NET 8 / Avalonia Update

### Added
- Added USD ($) as a third currency alongside GBP and EUR.
- Added a small JSON config file for default currency/price type and retry/backup settings, created automatically on first run.

### Changed
- Rewrote the GUI in Avalonia instead of WinForms, so it now runs on Linux (Ubuntu/Fedora, packaged as a Flatpak) as well as Windows, from one shared codebase.
- Downloads now retry automatically with backoff instead of failing the run on one bad request.
- Backups are now timestamped and kept in a `Backups` folder with automatic pruning, instead of a single overwritten `.bak` file.
- Replaced AutoUpdater.NET.Official (which required WinForms and blocked a Linux build entirely) with a small built-in update checker on Windows - it now shows a "new version available" link instead of silently self-updating.

## 1.4.0.0

### Added
- Added auto update feature.

### Changed
- Changed quiet mode to actually hide the CLI completely.

## 1.3.0.0

### Added
- Added support to select pricing model; Trending Price, 7-Day Average Price and 30-Day Average Price. By default, it is set to 30-Day Average Price, but you can change it to Trending or 7-Day Average Price if you want a more stable price.

### Changed
- Updated GUI to a more modern look.

## 1.2.0.0

### Added
- Added cmd/terminal support.
- /f lets you specify a file.
- /d lets you specify a directory.
- /c lets you specify a currency.
- /log lets you log to a file.
- /q, /quiet, /s, /silent runs the exe silently.

## 1.1.2.0

### Changed
- Updated EUR to GBP conversion link.

## 1.1.1.0

### Changed
- Moved Version/Readme link to [professorshroom.com](https://professorshroom.com)

## 1.1.0.0

### Added
- Added Game to spreadsheet to specify the card game.

### Changed
- Will now check prices against the correct game instead of checking all.
