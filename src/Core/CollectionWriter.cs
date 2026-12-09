using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public static class CollectionWriter
    {
        private static readonly HashSet<string> BackedUp = new(StringComparer.Ordinal);
        private static readonly object BackupLock = new();

        public static CardEntry Update(string path, CardEntry card, string edition, decimal? boughtFor, bool pulled,
            int backupRetentionCount, Action<string>? log = null)
        {
            edition = edition.Trim();

            return Modify(path, card, backupRetentionCount, log, (ws, Col) =>
            {
                int editionCol = Col("edition"), boughtCol = Col("bought"), ownCol = Col("own");

                if (editionCol == -1)
                    throw new InvalidDataException("This spreadsheet has no Edition column to save to.");
                if (pulled) boughtFor = null;
                if (boughtCol == -1 && (boughtFor != card.BoughtFor || pulled != card.Pulled))
                    throw new InvalidDataException("This spreadsheet has no Bought For column to save to.");

                if (edition.Length == 0) ws.Clear(card.Row, editionCol);
                else ws.SetText(card.Row, editionCol, edition);

                if (boughtCol != -1)
                {
                    if (pulled) ws.SetText(card.Row, boughtCol, CollectionReader.PulledText);
                    else if (boughtFor is { } b) ws.SetNumber(card.Row, boughtCol, b);
                    else ws.Clear(card.Row, boughtCol);
                }

                string ownText = edition.Length == 0 ? string.Empty
                    : CollectionReader.IsCross(edition) ? "✖" : "✔";
                if (ownCol != -1 && !ws.HasFormula(card.Row, ownCol))
                {
                    if (ownText.Length == 0) ws.Clear(card.Row, ownCol);
                    else ws.SetText(card.Row, ownCol, ownText);
                }

                log?.Invoke($"Saved row {card.Row}: Edition \"{edition}\", Bought For {(pulled ? CollectionReader.PulledText : boughtFor?.ToString("0.00") ?? "blank")}.");

                return card with
                {
                    Edition = edition,
                    OwnText = ownCol == -1 ? card.OwnText : ownText,
                    BoughtFor = boughtCol == -1 ? card.BoughtFor : boughtFor,
                    Pulled = boughtCol == -1 ? card.Pulled : pulled,
                    Status = CollectionReader.GetStatus(edition, string.Empty, card.EditionWanted)
                };
            });
        }

        public static CardEntry SetImage(string path, CardEntry card, byte[] image,
            int backupRetentionCount, Action<string>? log = null)
        {
            if (!ImageInfo.IsImage(image))
                throw new InvalidDataException("That file isn't a JPG or PNG image.");

            var updated = Modify(path, card, backupRetentionCount, log, (ws, Col) =>
            {
                int imgCol = Col("image");
                if (imgCol == -1)
                    throw new InvalidDataException("This spreadsheet has no Image column to put the picture in.");

                ws.SetImage(card.Row, imgCol, image);
                log?.Invoke($"Added image to row {card.Row}.");
                return card with { Image = image };
            });

            SaveToImageCache(card, image);
            return updated;
        }

        private static void SaveToImageCache(CardEntry card, byte[] image)
        {
            if (card.CardmarketId is not { } pid)
                return;

            try
            {
                var game = GameTypeExtensions.ParseGame(card.Game) ?? AppConfig.Load().DefaultGame;
                string dir = Path.Combine(AppConfig.GetConfigDirectory(), "ImageCache");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, $"{game}{pid}.img"), image);
            }
            catch
            {
            }
        }

        public static int AddCard(string path, CardPrinting card, int backupRetentionCount, Action<string>? log = null)
        {
            int added = 0;
            Modify(path, null, backupRetentionCount, log, (ws, Col, headerRow) =>
            {
                int pidCol = Col("pid");
                if (card.CardmarketId <= 0 && (card.TcgplayerId == null || Col("tcgid") == -1))
                    throw new InvalidOperationException("That card isn't linked to Cardmarket, and this spreadsheet has no TCGplayer ID column to price it by.");
                int[] identity = new[] { pidCol, Col("setcode"), Col("name"), Col("setname") }.Where(c => c != -1).ToArray();
                bool IsCard(int r) => identity.Any(c => ws.GetText(r, c).Trim().Length > 0);

                int last = headerRow;
                for (int r = headerRow + 1; r <= ws.LastRow; r++)
                {
                    if (!IsCard(r))
                        continue;
                    last = r;

                    int wantedCol = Col("wanted"), rarityCol = Col("rarity"), tcgCol = Col("tcgid");
                    int? rowPid = int.TryParse(ws.GetText(r, pidCol).Trim(), out int pid) && pid > 0 ? pid : null;
                    int? rowTcg = tcgCol != -1 && int.TryParse(ws.GetText(r, tcgCol).Trim(), out int tid) && tid > 0 ? tid : null;
                    if (IsSamePrinting(card, rowPid, rowTcg,
                            wantedCol == -1 ? card.EditionWanted : ws.GetText(r, wantedCol),
                            rarityCol == -1 ? card.Rarity : ws.GetText(r, rarityCol)))
                    {
                        string rowWanted = wantedCol == -1 ? "" : ws.GetText(r, wantedCol).Trim();
                        throw new InvalidOperationException(rowWanted.Length > 0 || card.EditionWanted.Length == 0
                            ? $"That card is already in the spreadsheet (row {r}){(rowWanted.Length > 0 ? $" as {rowWanted}" : "")}."
                            : $"That card is already in the spreadsheet (row {r}), with no Edition Wanted, so that row covers every edition. " +
                              $"To keep a {card.EditionWanted} copy separately, set row {r}'s Edition Wanted first (e.g. to the other edition), then add this.");
                    }
                }
                int row = last + 1;

                void Text(string key, string value)
                {
                    int c = Col(key);
                    if (c != -1 && value.Length > 0)
                        ws.SetText(row, c, value);
                }

                if (card.CardmarketId > 0)
                    ws.SetWholeNumber(row, pidCol, card.CardmarketId);
                if (card.TcgplayerId is { } tcg && Col("tcgid") != -1)
                    ws.SetWholeNumber(row, Col("tcgid"), tcg);
                Text("game", card.GameText);
                Text("name", card.Name);
                Text("setname", card.SetName);
                Text("setcode", card.SetCode);
                Text("rarity", card.Rarity);
                Text("wanted", card.EditionWanted);
                Text("edition", "✖");

                int ownCol = Col("own");
                if (ownCol != -1 && !ws.HasFormula(row, ownCol))
                    ws.SetText(row, ownCol, "✖");

                int releaseCol = Col("release");
                if (releaseCol != -1 && card.ReleaseDate is { } date)
                    ws.SetDate(row, releaseCol, date, DateLike(last > headerRow ? ws.GetText(last, releaseCol) : "", date));

                log?.Invoke($"Added {card.Name} ({card.SetCode}) as row {row}.");
                added = row;
                return null;
            });
            return added;
        }

        public static void RemoveCard(string path, CardEntry card, int backupRetentionCount, Action<string>? log = null)
        {
            Modify(path, card, backupRetentionCount, log, (ws, _) =>
            {
                var header = CollectionReader.FindHeader(ws)
                    ?? throw new InvalidDataException("Could not find the column headers in the spreadsheet.");
                CardRows.Remove(ws, header, card.Row);
                log?.Invoke($"Removed {(card.Name.Length > 0 ? card.Name + " " : "")}({card.SetCode}) from row {card.Row}; the cards below moved up a row.");
                return card;
            });
        }

        public const string TemplateResource = "PlutoPrice_Updater.Core.Template.ods";

        public static void CreateCollection(string path)
        {
            using var stream = typeof(CollectionWriter).Assembly.GetManifestResourceStream(TemplateResource)
                ?? throw new InvalidOperationException("The template spreadsheet is missing from this build.");
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);

            var ods = OdsWorkbook.Load(buffer.ToArray());
            ISheet ws = ods.FirstSheet;
            var header = CollectionReader.FindHeader(ws)
                ?? throw new InvalidDataException("The template spreadsheet has no column headers.");
            CardRows.ClearAll(ws, header);
            SheetStamp.Remove(ws, header);
            ods.RenameFirstSheet(SheetName(Path.GetFileNameWithoutExtension(path)));

            string temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ods");
            try
            {
                ods.Save(temp);
                File.Copy(temp, path, true);
            }
            finally
            {
                try { File.Delete(temp); } catch { }
            }
        }

        public static string SheetName(string fileName)
        {
            var name = new string(fileName.Where(ch => !"[]*?:/\\'".Contains(ch) && !char.IsControl(ch)).ToArray()).Trim();
            if (name.Length > 31)
                name = name[..31].Trim();
            return name.Length == 0 ? "Collection" : name;
        }

        public static bool IsSamePrinting(CardPrinting card, int? cardmarketId, int? tcgplayerId, string editionWanted, string rarity)
        {
            string wanted = editionWanted.Trim();
            bool sameProduct = card.CardmarketId > 0
                ? cardmarketId is { } cm && (cm == card.CardmarketId || card.OtherCardmarketIds.Contains(cm))
                : tcgplayerId != null && tcgplayerId == card.TcgplayerId;
            return sameProduct
                   && (wanted.Length == 0 || card.EditionWanted.Length == 0 || card.OnlyEdition
                       || wanted.Equals(card.EditionWanted, StringComparison.OrdinalIgnoreCase))
                   && rarity.Contains("Reverse", StringComparison.OrdinalIgnoreCase) == card.Rarity.Contains("Reverse", StringComparison.OrdinalIgnoreCase);
        }

        private static string DateLike(string example, DateTime date)
        {
            string e = example.Trim();
            string format = e.Length == 10 && e[4] == '-' ? "yyyy-MM-dd"
                : e.Length == 10 && e[2] == '/' ? "dd/MM/yyyy"
                : e.Length == 10 && e[2] == '.' ? "dd.MM.yyyy"
                : "yyyy-MM-dd";
            return date.ToString(format, CultureInfo.InvariantCulture);
        }

        private static CardEntry Modify(string path, CardEntry card, int backupRetentionCount, Action<string>? log,
            Func<ISheet, Func<string, int>, CardEntry> change) =>
            Modify(path, (CardEntry?)card, backupRetentionCount, log, (ws, col, _) => change(ws, col))!;

        private static CardEntry? Modify(string path, CardEntry? card, int backupRetentionCount, Action<string>? log,
            Func<ISheet, Func<string, int>, int, CardEntry?> change)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Charlie Howard");

            EnsureNotOpenElsewhere(path);

            string full = Path.GetFullPath(path);
            lock (BackupLock)
            {
                if (!BackedUp.Contains(full))
                {
                    Backups.Create(path, backupRetentionCount, log);
                    BackedUp.Add(full);
                }
            }

            bool isOds = string.Equals(Path.GetExtension(path), ".ods", StringComparison.OrdinalIgnoreCase);
            string temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + (isOds ? ".ods" : ".xlsx"));
            File.Copy(path, temp, true);

            try
            {
                using var pkg = isOds ? null : new ExcelPackage(new FileInfo(temp));
                var ods = isOds ? OdsWorkbook.Load(temp) : null;
                ISheet ws = isOds ? ods!.FirstSheet : new EpplusSheet(pkg!.Workbook.Worksheets[0]);

                var header = CollectionReader.FindHeader(ws)
                    ?? throw new InvalidDataException("Could not find the column headers in the spreadsheet.");

                int Col(string key) => header.Cols.TryGetValue(key, out int c) ? c : -1;
                int pidCol = Col("pid"), setCol = Col("setcode");

                if (card != null)
                {
                    string pidNow = ws.GetText(card.Row, pidCol).Trim();
                    string setNow = setCol == -1 ? string.Empty : ws.GetText(card.Row, setCol).Trim();
                    string pidThen = card.CardmarketId?.ToString() ?? string.Empty;
                    if (pidNow != pidThen || setNow != card.SetCode)
                        throw new InvalidOperationException(
                            "The spreadsheet has changed since it was opened, so nothing was saved. Press Reload and try again.");
                }

                var result = change(ws, Col, header.Row);

                if (ods != null)
                {
                    ods.Save(temp);
                }
                else
                {
                    XlsxFormulas.Recalculate(pkg!);
                    pkg!.Save();
                }
                File.Copy(temp, path, true);

                return result;
            }
            finally
            {
                try { File.Delete(temp); } catch { }
            }
        }

        private static void EnsureNotOpenElsewhere(string path)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".";
            string name = Path.GetFileName(path);

            foreach (var lockName in new[] { $".~lock.{name}#", $"~${name}" })
            {
                string lockPath = Path.Combine(dir, lockName);
                if (File.Exists(lockPath))
                    throw new IOException(
                        $"{name} looks like it's open in LibreOffice or Excel. Close it there first so your change isn't overwritten. " +
                        $"(If it isn't open, delete the leftover lock file: {lockPath})");
            }
        }
    }

    internal static class CardRows
    {
        private static readonly string[] IdentityKeys = { "pid", "tcgid", "setcode", "name", "setname" };

        public static int LastColumn(CollectionReader.HeaderInfo header) => header.Cols.Values.Max();

        public static int LastCardRow(ISheet ws, CollectionReader.HeaderInfo header)
        {
            var identity = IdentityKeys.Select(k => header.Cols.TryGetValue(k, out int c) ? c : -1).Where(c => c != -1).ToArray();
            int last = header.Row;
            for (int r = header.Row + 1; r <= ws.LastRow; r++)
                if (identity.Any(c => ws.GetText(r, c).Trim().Length > 0))
                    last = r;
            return last;
        }

        public static void Remove(ISheet ws, CollectionReader.HeaderInfo header, int row)
        {
            int last = LastCardRow(ws, header);
            if (row <= header.Row || row > last)
                throw new InvalidOperationException($"Row {row} isn't a card in this spreadsheet.");

            var columns = CardColumns(ws, header, last);
            for (int r = row; r < last; r++)
                foreach (int c in columns)
                    ws.CopyCell(r + 1, c, r, c);
            ClearRow(ws, last, columns);
        }

        public static void ClearAll(ISheet ws, CollectionReader.HeaderInfo header)
        {
            int last = LastCardRow(ws, header);
            var columns = CardColumns(ws, header, last);
            for (int r = header.Row + 1; r <= last; r++)
                ClearRow(ws, r, columns);
        }

        private static List<int> CardColumns(ISheet ws, CollectionReader.HeaderInfo header, int last)
        {
            int rows = last - header.Row;
            var columns = new List<int>();
            for (int c = 1; c <= LastColumn(header); c++)
            {
                int formulas = 0;
                for (int r = header.Row + 1; r <= last; r++)
                    if (ws.HasFormula(r, c))
                        formulas++;
                if (rows == 0 || formulas * 5 < rows * 4)
                    columns.Add(c);
            }
            return columns;
        }

        private static void ClearRow(ISheet ws, int row, IEnumerable<int> columns)
        {
            foreach (int c in columns)
            {
                ws.RemoveImage(row, c);
                ws.Clear(row, c);
            }
        }
    }
}
