using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace PlutoPrice_Updater.Core
{
    public sealed record CardPrinting(
        GameType Game,
        int CardmarketId,
        int? TcgplayerId,
        string Name,
        string SetName,
        string SetCode,
        string Rarity,
        string EditionWanted,
        DateTime? ReleaseDate,
        LinkConfidence? Confidence)
    {
        public string GameText => Game == GameType.MTG ? "MTG" : Game.DisplayName();

        public string Title => Name;

        public string Details => string.Join(" · ", new[]
        {
            SetCode, SetName, Rarity, EditionWanted,
            ReleaseDate?.ToString("yyyy", CultureInfo.InvariantCulture) ?? ""
        }.Where(s => s.Length > 0));

        public string Ids => (CardmarketId <= 0
                ? $"TCGplayer {TcgplayerId} · not linked to a Cardmarket product (priced from TCGplayer)"
                : TcgplayerId is { } t
                ? $"Cardmarket {CardmarketId} · TCGplayer {t}"
                : $"Cardmarket {CardmarketId} · no TCGplayer match (priced from Cardmarket)")
            + Confidence switch
            {
                LinkConfidence.Version => " · version guessed, check the TCGplayer ID",
                LinkConfidence.Shared when OtherCardmarketIds.Count == 0 => " · shares its TCGplayer card with another Cardmarket one",
                _ => ""
            }
            + (OtherCardmarketIds.Count > 0 ? $" · also listed on Cardmarket as {string.Join(", ", OtherCardmarketIds)}" : "")
            + (CodeUncertain ? " · Cardmarket doesn't say which of these codes it is - check the picture" : "");

        public bool NeedsCheck => CodeUncertain || CardmarketId <= 0 || Confidence is LinkConfidence.Version
            || (Confidence == LinkConfidence.Shared && OtherCardmarketIds.Count == 0);

        public IReadOnlyList<int> OtherCardmarketIds { get; init; } = Array.Empty<int>();

        public int ExpansionId { get; init; }

        public bool OnlyEdition { get; init; }

        public string ImageSetCode { get; init; } = "";

        public bool CodeUncertain => SetCode.Contains(" / ", StringComparison.Ordinal);

        public int? InSheetRow { get; init; }

        public string InSheetText => InSheetRow is { } r ? $"Already in this spreadsheet (row {r})" : "";

        public bool IsInSheet => InSheetRow != null;
    }

    public static class CardSearch
    {
        public static IReadOnlyList<CardPrinting> SearchPrintings(this CardDatabase db, GameType game, string query, int limit = 200)
        {
            var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (words.Length == 0)
                return Array.Empty<CardPrinting>();

            using var cmd = db.Connection.CreateCommand();
            var where = new List<string> { "c.game = $game", "(l.tcgplayer_id IS NOT NULL OR e.name IS NOT NULL)" };
            var tcgWhere = new List<string> { "t.game = $game", "t.number <> ''", "NOT EXISTS (SELECT 1 FROM links x WHERE x.tcgplayer_id = t.product_id)" };
            for (int i = 0; i < words.Length; i++)
            {
                where.Add($"(fold(c.name) LIKE $v{i} ESCAPE '\\' OR c.number LIKE $w{i} ESCAPE '\\' OR fold(t.name) LIKE $v{i} ESCAPE '\\' " +
                          $"OR t.number LIKE $w{i} ESCAPE '\\' OR t.set_name LIKE $w{i} ESCAPE '\\' OR e.name LIKE $w{i} ESCAPE '\\' OR e.code = $x{i} COLLATE NOCASE " +
                          $"OR CAST(c.product_id AS TEXT) = $x{i} OR CAST(t.product_id AS TEXT) = $x{i})");
                tcgWhere.Add($"(fold(t.name) LIKE $v{i} ESCAPE '\\' OR fold(t.full_name) LIKE $v{i} ESCAPE '\\' OR t.number LIKE $w{i} ESCAPE '\\' OR t.set_name LIKE $w{i} ESCAPE '\\' " +
                             $"OR g.abbreviation = $x{i} COLLATE NOCASE OR CAST(t.product_id AS TEXT) = $x{i})");
                string escaped = words[i].Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                cmd.Parameters.AddWithValue($"$w{i}", $"%{escaped}%");
                cmd.Parameters.AddWithValue($"$v{i}", $"%{Fold(words[i]).Replace("_", "\\_")}%");
                cmd.Parameters.AddWithValue($"$x{i}", words[i]);
            }
            cmd.Parameters.AddWithValue("$game", game.ToString());
            cmd.Parameters.AddWithValue("$limit", limit * 20);

            cmd.CommandText = $"""
                SELECT c.product_id, c.name, COALESCE(e.name, ''), COALESCE(e.code, ''), c.number, c.rarity,
                       l.tcgplayer_id, t.name, t.set_name, t.number, t.rarity, t.release_date, l.variant, l.confidence,
                       (SELECT group_concat(printing, '|') FROM tcg_printings pr WHERE pr.product_id = l.tcgplayer_id),
                       e.tcg_group_id IS NOT NULL AND e.tcg_group_id = t.group_id, c.expansion_id
                FROM cm_products c
                LEFT JOIN cm_expansions e ON e.expansion_id = c.expansion_id
                LEFT JOIN links l ON l.cardmarket_id = c.product_id
                LEFT JOIN tcg_products t ON t.product_id = l.tcgplayer_id
                WHERE {string.Join(" AND ", where)}
                ORDER BY t.release_date IS NULL, t.release_date,
                         CASE l.confidence WHEN 'Exact' THEN 0 WHEN 'Unique' THEN 0 WHEN 'Version' THEN 1 ELSE 2 END,
                         c.product_id, l.tcgplayer_id
                LIMIT $limit
                """;

            var found = new List<(CardPrinting Card, int Rank)>();
            var seen = new HashSet<(int, string, string)>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string? S(int i) => r.IsDBNull(i) ? null : r.GetString(i);

                int cmId = r.GetInt32(0);
                string cmName = CleanName(r.GetString(1));
                string expName = r.GetString(2), expCode = r.GetString(3), cmNumber = r.GetString(4), cmRarity = r.GetString(5);
                int? tcgId = r.IsDBNull(6) ? null : r.GetInt32(6);
                string tcgSet = S(8) ?? "", tcgNumber = S(9) ?? "", tcgRarity = S(10) ?? "";
                DateTime? released = DateTime.TryParse(S(11), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
                string variant = S(12) ?? "";
                LinkConfidence? confidence = Enum.TryParse<LinkConfidence>(S(13), out var c) ? c : null;
                var printings = (S(14) ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
                bool primarySet = !r.IsDBNull(15) && r.GetInt64(15) != 0;
                int rank = (confidence == LinkConfidence.Version ? 2 : 0) + (primarySet ? 0 : 1);

                string setName = game == GameType.Pokemon && expName.Length > 0 ? expName : FirstOf(tcgSet, expName);
                string setCode = game switch
                {
                    GameType.YuGiOh => FirstOf(tcgNumber, cmNumber),
                    _ when expCode.Length > 0 && cmNumber.Length > 0 => $"{expCode} {cmNumber}",
                    _ => FirstOf(tcgNumber, cmNumber)
                };
                string rarity = game == GameType.Pokemon ? FirstOf(cmRarity, tcgRarity) : FirstOf(tcgRarity, cmRarity);

                var editions = Printings(game, variant, printings).ToList();
                bool onlyEdition = game == GameType.YuGiOh && editions.Count == 1 && editions[0].Edition.Length > 0;
                foreach (var (edition, suffix) in editions)
                {
                    string fullRarity = suffix.Length > 0 && rarity.Length > 0 ? $"{rarity} ({suffix})" : FirstOf(rarity, suffix);
                    if (!seen.Add((cmId, edition, fullRarity)))
                        continue;
                    string imageCode = setCode.Split(" / ")[0];
                    if (imageCode.Length == 0) imageCode = expCode;
                    found.Add((new CardPrinting(game, cmId, tcgId, cmName, setName, setCode, fullRarity, edition, released, confidence)
                    {
                        ImageSetCode = imageCode,
                        ExpansionId = r.GetInt32(16),
                        OnlyEdition = onlyEdition
                    }, rank));
                }
            }

            r.Close();
            cmd.CommandText = $"""
                SELECT t.product_id, CASE WHEN t.full_name <> '' THEN t.full_name ELSE t.name END, t.set_name, t.number, t.rarity, t.release_date, COALESCE(g.abbreviation, ''),
                       (SELECT group_concat(printing, '|') FROM tcg_printings pr WHERE pr.product_id = t.product_id)
                FROM tcg_products t
                LEFT JOIN tcg_groups g ON g.group_id = t.group_id
                WHERE {string.Join(" AND ", tcgWhere)}
                LIMIT $limit
                """;
            using (var tr = cmd.ExecuteReader())
            {
                while (tr.Read())
                {
                    int tcgId = tr.GetInt32(0);
                    string name = TcgName(game, tr.GetString(1)), set = tr.GetString(2), number = tr.GetString(3), rarity = tr.GetString(4);
                    DateTime? released = !tr.IsDBNull(5) && DateTime.TryParse(tr.GetString(5), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
                    string abbreviation = tr.GetString(6);
                    var printings = (tr.IsDBNull(7) ? "" : tr.GetString(7)).Split('|', StringSplitOptions.RemoveEmptyEntries);
                    string setCode = game == GameType.Pokemon && abbreviation.Length > 0 ? $"{abbreviation} {number.Split('/')[0]}" : number;
                    var editions = TcgOnlyPrintings(game, printings).ToList();
                    bool onlyEdition = game == GameType.YuGiOh && editions.Count == 1 && editions[0].Edition.Length > 0;
                    foreach (var (edition, suffix) in editions)
                    {
                        string fullRarity = suffix.Length > 0 && rarity.Length > 0 ? $"{rarity} ({suffix})" : FirstOf(rarity, suffix);
                        found.Add((new CardPrinting(game, 0, tcgId, name, set, setCode, fullRarity, edition, released, null)
                        {
                            ImageSetCode = setCode,
                            OnlyEdition = onlyEdition
                        }, 3));
                    }
                }
            }

            return found
                .GroupBy(f => f.Card.TcgplayerId is { } t ? (t, f.Card.EditionWanted, f.Card.Rarity) : (-f.Card.CardmarketId, f.Card.EditionWanted, f.Card.Rarity))
                .Select(g =>
                {
                    var best = g.OrderBy(f => f.Rank).ThenBy(f => f.Card.CardmarketId).First().Card;
                    var others = g.Select(f => f.Card.CardmarketId).Where(id => id != best.CardmarketId).Distinct().ToList();
                    return others.Count == 0 ? best : best with { OtherCardmarketIds = others };
                })
                .OrderBy(p => p.ReleaseDate == null).ThenBy(p => p.ReleaseDate)
                .Take(limit)
                .ToList();
        }

        public static readonly IReadOnlyList<string> PrintingEditions = new[] { "1st Edition", "LIMITED EDITION", "Unlimited" };

        public static IReadOnlyList<string>? EditionsFor(this CardDatabase db, GameType game, int? cardmarketId, int? tcgplayerId,
            string setCode, string rarity, string editionWanted)
        {
            if (game == GameType.MTG)
                return null;

            int? product = tcgplayerId is > 0 ? tcgplayerId : null;
            if (product == null && cardmarketId is > 0)
            {
                var row = new TcgRow(0, game, cardmarketId.Value, "", setCode, rarity, "", "", editionWanted, null);
                product = TcgPlayerSource.PickLink(row, db.TcgplayerLinks(game, cardmarketId.Value))?.ProductId;
            }
            if (product == null)
                return null;

            using var cmd = db.Connection.CreateCommand();
            cmd.CommandText = "SELECT printing FROM tcg_printings WHERE product_id = $id";
            cmd.Parameters.AddWithValue("$id", product.Value);
            var printings = new List<string>();
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    printings.Add(r.GetString(0));
            if (printings.Count == 0)
                return null;

            var editions = new HashSet<string>(StringComparer.Ordinal);
            if (game == GameType.YuGiOh)
            {
                foreach (var (edition, _) in Printings(game, "", printings.ToArray()))
                    if (edition.Length > 0)
                        editions.Add(edition);
                if (editions.Count == 0)
                    return null;
            }
            else
            {
                bool first = printings.Any(p => p.StartsWith("1st Edition", StringComparison.Ordinal));
                if (first)
                    editions.Add("1st Edition");
                if (first && printings.Any(p => !p.StartsWith("1st Edition", StringComparison.Ordinal)))
                    editions.Add("Unlimited");
            }
            return PrintingEditions.Where(editions.Contains).ToList();
        }

        public static string Fold(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            string t = text.Replace("&female;", " f ").Replace("&male;", " m ").Replace("♀", " f ").Replace("♂", " m ")
                .Replace("★", " star ").Replace("◇", " prism star ").Replace("δ", " delta ")
                .Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(t.Length);
            bool space = true;
            foreach (char ch in t)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark || ch is '\'' or '’' or '.')
                    continue;
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                    space = false;
                }
                else if (!space)
                {
                    sb.Append(' ');
                    space = true;
                }
            }
            return sb.ToString().TrimEnd();
        }

        private static IEnumerable<(string Edition, string RaritySuffix)> TcgOnlyPrintings(GameType game, string[] printings)
        {
            if (game == GameType.Pokemon)
            {
                bool hasFirst = printings.Any(p => p.StartsWith("1st Edition", StringComparison.Ordinal));
                var seen = new HashSet<(string, string)>();
                foreach (var p in printings.DefaultIfEmpty(""))
                {
                    string edition = p.StartsWith("1st Edition", StringComparison.Ordinal) ? "1st Edition" : hasFirst ? "Unlimited" : "";
                    string suffix = p.Contains("Reverse", StringComparison.Ordinal) ? "Reverse Holo" : "";
                    if (seen.Add((edition, suffix)))
                        yield return (edition, suffix);
                }
                yield break;
            }
            foreach (var printing in Printings(game, "", printings))
                yield return printing;
        }

        private static string TcgName(GameType game, string name)
        {
            foreach (var sep in game == GameType.Pokemon ? new[] { " - ", " (" } : new[] { " (" })
            {
                int i = name.IndexOf(sep, StringComparison.Ordinal);
                if (i > 0)
                    name = name[..i];
            }
            return name;
        }

        private static IEnumerable<(string Edition, string RaritySuffix)> Printings(GameType game, string variant, string[] printings)
        {
            if (game == GameType.Pokemon)
            {
                string suffix = variant.Contains("Reverse Holo", StringComparison.Ordinal) ? "Reverse Holo"
                    : variant.Contains(" stamp", StringComparison.Ordinal) ? "Stamped"
                    : "";
                bool hasFirst = printings.Any(p => p.StartsWith("1st Edition", StringComparison.Ordinal));
                string edition = variant.Contains("1st Edition", StringComparison.Ordinal) ? "1st Edition"
                    : hasFirst ? "Unlimited"
                    : "";
                yield return (edition, suffix);
                yield break;
            }

            if (game == GameType.YuGiOh)
            {
                bool any = false;
                foreach (var p in printings)
                {
                    string? edition = p switch
                    {
                        "1st Edition" => "1st Edition",
                        "Unlimited" => "Unlimited",
                        "Limited" => "LIMITED EDITION",
                        _ => null
                    };
                    if (edition == null)
                        continue;
                    any = true;
                    yield return (edition, "");
                }
                if (!any)
                    yield return ("", "");
                yield break;
            }

            yield return ("", "");
        }

        private static string CleanName(string name)
        {
            int bracket = name.IndexOf(" [", StringComparison.Ordinal);
            return bracket > 0 ? name[..bracket] : name;
        }

        private static string FirstOf(params string[] values) => values.FirstOrDefault(v => v.Length > 0) ?? "";
    }
}

namespace PlutoPrice_Updater.Core
{
    public sealed class CardPictures
    {
        private readonly CardImageProvider _provider;
        private readonly System.Threading.SemaphoreSlim _one = new(1, 1);

        public CardPictures(System.Net.Http.HttpClient http) => _provider = new CardImageProvider(http);

        public async System.Threading.Tasks.Task<byte[]?> GetAsync(CardPrinting card)
        {
            await _one.WaitAsync();
            try
            {
                return await _provider.GetAsync(card.Game, card.CardmarketId, card.ImageSetCode, card.TcgplayerId, card.ExpansionId);
            }
            catch
            {
                return null;
            }
            finally
            {
                _one.Release();
            }
        }
    }
}
