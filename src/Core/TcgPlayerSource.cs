using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public sealed record TcgRow(
        int Row,
        GameType Game,
        int CardmarketId,
        string SetName,
        string SetCode,
        string Rarity,
        string CardName,
        string Edition,
        string EditionWanted,
        int? ManualProductId,
        decimal? CardmarketPrice = null);

    public sealed record TcgPrice(int ProductId, string SubType, decimal Usd, bool LowestListing = false);

    internal readonly record struct TcgQuote(decimal? Market, decimal? Low);

    public sealed class TcgPlayerSource
    {
        private const string Base = "https://tcgcsv.com/tcgplayer";
        private const string CardmarketCatalog = "https://downloads.s3.cardmarket.com/productCatalog/productList/products_singles_{0}.json";
        private static readonly TimeSpan ProductCacheAge = TimeSpan.FromDays(7);
        private static readonly TimeSpan RetryNotFoundAfter = TimeSpan.FromDays(7);

        private const int MatcherVersion = 3;
        private const string UserAgent = "PlutoPriceUpdater/1.0 (+https://github.com/ProfessorShroom/PlutoPriceUpdater)";

        private readonly HttpClient _http;
        private readonly Action<string>? _log;
        private readonly int _maxRetries;
        private readonly double _retryDelay;
        private readonly string _cacheDir;
        private readonly string _mapPath;
        private MapFile _map = new();
        private readonly CardDatabase? _cardDb;

        private readonly Dictionary<int, List<TcgGroup>> _groups = new();
        private readonly ConcurrentDictionary<int, List<TcgProduct>> _products = new();
        private readonly Dictionary<int, Dictionary<int, Dictionary<string, TcgQuote>>> _prices = new();
        private readonly Dictionary<GameType, Dictionary<int, string>> _cardmarketNames = new();

        public TcgPlayerSource(HttpClient http, Action<string>? log, int maxRetries, double retryDelaySeconds, CardDatabase? cardDb = null)
        {
            _http = http;
            _cardDb = cardDb;
            _log = log;
            _maxRetries = maxRetries;
            _retryDelay = retryDelaySeconds;

            string configDir = AppConfig.GetConfigDirectory();
            _cacheDir = Path.Combine(configDir, "TcgCache");
            _mapPath = Path.Combine(configDir, "tcgplayer-map.json");
        }

        private static int Category(GameType game) => game switch
        {
            GameType.MTG => 1,
            GameType.YuGiOh => 2,
            GameType.Pokemon => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(game))
        };

        private static string MapKey(GameType game, int cardmarketId) => $"{game}:{cardmarketId}";


        public async Task<Dictionary<int, TcgPrice>> GetPricesAsync(IReadOnlyList<TcgRow> rows, Dictionary<int, int> productIds)
        {
            LoadMap();

            var resolved = new Dictionary<int, MapEntry>();
            var toMatch = new List<TcgRow>();
            int fromDb = 0, fromDbGuessed = 0;

            foreach (var row in rows)
            {
                if (row.ManualProductId is { } manual)
                {
                    var entry = await FromCardDbAsync(row, manual) ?? await FindProductAsync(row, manual);
                    if (entry != null)
                        resolved[row.Row] = entry;
                    else
                        Log($"TCGplayer ID {manual} (row {row.Row}) wasn't found on TCGplayer.");
                    continue;
                }

                var link = _cardDb != null && row.CardmarketId > 0
                    ? PickLink(row, _cardDb.TcgplayerLinks(row.Game, row.CardmarketId))
                    : null;
                bool sure = link?.Confidence is LinkConfidence.Exact or LinkConfidence.Unique && Agrees(row, link);
                if (link != null && sure && await FromCardDbAsync(row, link.ProductId) is { } linked)
                {
                    resolved[row.Row] = linked;
                    fromDb++;
                    continue;
                }

                if (_map.Cards.TryGetValue(MapKey(row.Game, row.CardmarketId), out var cached))
                {
                    if (cached.ProductId > 0)
                    {
                        resolved[row.Row] = cached;
                        continue;
                    }
                    if (link == null && DateTime.UtcNow - cached.Checked < RetryNotFoundAfter)
                        continue;
                }

                if (link != null && !sure && await FromCardDbAsync(row, link.ProductId) is { } guessed)
                {
                    resolved[row.Row] = guessed;
                    fromDb++;
                    fromDbGuessed++;
                    continue;
                }

                toMatch.Add(row);
            }

            if (fromDb > 0)
                Log($"Matched {fromDb} card(s) to TCGplayer from the card database" +
                    (fromDbGuessed > 0 ? $" ({fromDbGuessed} where Cardmarket has several versions and the database guessed which is which - check their TCGplayer IDs)." : "."));

            if (toMatch.Count > 0)
            {
                Log($"Matching {toMatch.Count} card(s) to TCGplayer (only needed once per card)...");

                foreach (var game in toMatch.Select(r => r.Game).Distinct())
                    await GetGroupsAsync(Category(game));
                int found = 0;

                var siblings = rows
                    .GroupBy(r => (r.Game, Code: r.SetCode.Trim().ToUpperInvariant()))
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var game in toMatch.Select(r => r.Game).Distinct())
                {
                    var used = new HashSet<int>(_map.Cards.Values.Where(v => v.ProductId > 0).Select(v => v.ProductId));
                    var done = new HashSet<int>();
                    var deferred = new List<TcgRow>();
                    foreach (var row in toMatch.Where(r => r.Game == game).OrderBy(r => r.CardmarketId))
                    {
                        if (!done.Add(row.CardmarketId))
                        {
                            if (_map.Cards.TryGetValue(MapKey(row.Game, row.CardmarketId), out var again) && again.ProductId > 0)
                                resolved[row.Row] = again;
                            continue;
                        }

                        MapEntry? entry = null;
                        try
                        {
                            entry = game switch
                            {
                                GameType.MTG => await MatchMtgAsync(row),
                                GameType.YuGiOh => await MatchYuGiOhAsync(row, used, siblings[(row.Game, row.SetCode.Trim().ToUpperInvariant())]),
                                GameType.Pokemon => await MatchPokemonAsync(row, used, siblings[(row.Game, row.SetCode.Trim().ToUpperInvariant())]),
                                _ => null
                            };
                        }
                        catch (Exception ex)
                        {
                            Log($"Couldn't match Cardmarket ID {row.CardmarketId} to TCGplayer: {ex.Message}");
                            continue;
                        }

                        if (entry != null)
                        {
                            used.Add(entry.ProductId);
                            resolved[row.Row] = entry;
                            found++;
                        }
                        else if (game is GameType.YuGiOh or GameType.Pokemon
                                 && siblings[(row.Game, row.SetCode.Trim().ToUpperInvariant())].Select(s => s.CardmarketId).Distinct().Count() > 1)
                        {
                            deferred.Add(row);
                            continue;
                        }

                        _map.Cards[MapKey(row.Game, row.CardmarketId)] = entry ?? new MapEntry { Checked = DateTime.UtcNow };
                    }

                    foreach (var (row, entry) in await MatchLeftoverVersionsAsync(deferred, used))
                    {
                        if (entry != null)
                        {
                            used.Add(entry.ProductId);
                            resolved[row.Row] = entry;
                            found++;
                        }
                        _map.Cards[MapKey(row.Game, row.CardmarketId)] = entry ?? new MapEntry { Checked = DateTime.UtcNow };
                    }

                    foreach (var row in rows.Where(r => r.Game == game && !resolved.ContainsKey(r.Row)
                                                        && deferred.Any(d => d.CardmarketId == r.CardmarketId && d.Row != r.Row)))
                    {
                        if (_map.Cards.TryGetValue(MapKey(row.Game, row.CardmarketId), out var again) && again.ProductId > 0)
                            resolved[row.Row] = again;
                    }
                }

                Log($"Matched {found} of {toMatch.Count} new card(s) to TCGplayer.");
                SaveMap();
            }

            var result = new Dictionary<int, TcgPrice>();
            var byRow = rows.ToDictionary(r => r.Row);

            foreach (var (sheetRow, entry) in resolved)
            {
                productIds[sheetRow] = entry.ProductId;
                var row = byRow[sheetRow];
                var prices = await GetGroupPricesAsync(Category(row.Game), entry.GroupId);
                if (!prices.TryGetValue(entry.ProductId, out var subTypes))
                {
                    if (!entry.FromCardDb || !(await GetProductsAsync(Category(row.Game), entry.GroupId)).All(p => p.ProductId != entry.ProductId))
                        continue;
                    if (await FindProductAsync(row, entry.ProductId) is not { } moved || moved.GroupId == entry.GroupId)
                        continue;
                    productIds[sheetRow] = moved.ProductId;
                    prices = await GetGroupPricesAsync(Category(row.Game), moved.GroupId);
                    if (!prices.TryGetValue(moved.ProductId, out subTypes))
                        continue;
                }

                var pick = PickSubType(subTypes, row.EditionWanted.Length > 0 ? row.EditionWanted : row.Edition, row.Rarity);
                if (pick is { } p)
                    result[sheetRow] = new TcgPrice(entry.ProductId, p.SubType, p.Usd, p.LowestListing);
            }

            return result;
        }


        internal static (string SubType, decimal Usd, bool LowestListing)? PickSubType(
            IReadOnlyDictionary<string, TcgQuote> subTypes, string edition, string rarity)
        {
            string e = edition.Trim().ToLowerInvariant();
            string r = rarity.ToLowerInvariant();

            var order = new List<string>();
            bool strict = false;

            if (e.Contains("1st"))
            {
                order.AddRange(new[] { "1st Edition", "1st Edition Holofoil", "1st Edition Normal" });
                strict = true;
            }
            else if (e.Contains("limited") && !e.Contains("unlimited"))
            {
                order.Add("Limited");
                strict = true;
            }
            else if (r.Contains("reverse"))
            {
                order.Add("Reverse Holofoil");
                strict = true;
            }
            else
            {
                if (r.Contains("non-holo") || r.Contains("non holo"))
                    order.AddRange(new[] { "Normal", "Unlimited" });

                order.AddRange(new[] { "Unlimited", "Unlimited Holofoil", "Normal", "Holofoil", "Foil", "Limited" });

                if (!e.Contains("unlimited"))
                    order.AddRange(new[] { "1st Edition", "1st Edition Holofoil", "1st Edition Normal" });
            }

            if (!strict)
                order.Add("Reverse Holofoil");

            foreach (var st in order)
            {
                if (subTypes.TryGetValue(st, out var q))
                {
                    if (q.Market is > 0)
                        return (st, q.Market.Value, false);
                    if (q.Low is > 0)
                        return (st, q.Low.Value, true);
                    return null;
                }
            }

            if (!strict)
            {
                var priced = subTypes.Where(kv => kv.Value.Market is > 0 && !kv.Key.StartsWith("1st", StringComparison.OrdinalIgnoreCase)).ToList();
                if (priced.Count == 1)
                    return (priced[0].Key, priced[0].Value.Market!.Value, false);
            }

            return null;
        }


        private async Task<MapEntry?> MatchMtgAsync(TcgRow row)
        {
            await Task.Delay(110);
            using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.scryfall.com/cards/cardmarket/{row.CardmarketId}");
            req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            req.Headers.TryAddWithoutValidation("Accept", "application/json");

            using var resp = await _http.SendAsync(req);
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            resp.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            if (!root.TryGetProperty("tcgplayer_id", out var idEl) || !idEl.TryGetInt32(out int productId))
                return null;

            string setCode = root.TryGetProperty("set", out var s) ? s.GetString() ?? "" : "";
            string setName = root.TryGetProperty("set_name", out var sn) ? sn.GetString() ?? "" : "";

            foreach (var g in await CandidateGroupsAsync(1, setName, setCode, 5))
            {
                if ((await GetProductsAsync(1, g.GroupId)).Any(p => p.ProductId == productId))
                    return new MapEntry { ProductId = productId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
            }

            return await FindProductAsync(row, productId);
        }

        private static readonly Regex YgoCode = new(@"^([A-Z0-9]+)-([A-Z]*)(\d+)$", RegexOptions.Compiled);

        internal static (string Prefix, string? Number) SplitYuGiOhCode(string code)
        {
            string c = code.Trim().ToUpperInvariant();
            var m = YgoCode.Match(c);
            if (m.Success)
                return (m.Groups[1].Value, m.Groups[3].Value);
            int dash = c.IndexOf('-');
            return (dash > 0 ? c[..dash] : c, null);
        }

        private static readonly string[] Colours = { "blue", "green", "purple", "red", "yellow", "orange", "pink" };

        private static string? ColourInName(string tcgName)
        {
            int paren = tcgName.IndexOf('(');
            if (paren < 0) return null;
            var tokens = Normalize(tcgName[paren..]).Split(' ');
            return Colours.FirstOrDefault(c => tokens.Contains(c));
        }

        private async Task<MapEntry?> MatchYuGiOhAsync(TcgRow row, HashSet<int> used, List<TcgRow> siblings)
        {
            var (prefix, number) = SplitYuGiOhCode(row.SetCode);
            if (number == null)
                return null;

            string name = await CardNameAsync(row);
            if (name.Length == 0)
                return null;

            var rarity = RarityTokens(row.Rarity);
            string? colour = Colours.FirstOrDefault(rarity.Contains);
            rarity.ExceptWith(Colours);

            var claimed = siblings
                .Where(s => s.Row != row.Row)
                .Select(s => Colours.FirstOrDefault(RarityTokens(s.Rarity).Contains))
                .Where(c => c != null)
                .ToHashSet();

            foreach (var (g, sameCard) in await SameCardAsync(row, name))
            {
                var cands = sameCard.Where(p => rarity.Count == 0 || RarityTokens(p.Rarity).SetEquals(rarity)).ToList();

                if (colour != null)
                {
                    cands = cands.Where(p => ColourInName(p.Name) == colour).ToList();
                }
                else if (cands.Count > 1)
                {
                    var plain = cands.Where(p => ColourInName(p.Name) == null).ToList();
                    cands = plain.Count > 0 ? plain : cands.Where(p => !claimed.Contains(ColourInName(p.Name))).ToList();
                }

                if (cands.Count == 0 && siblings.Count == 1 && sameCard.Count == 1)
                    cands = sameCard;

                var pick = cands.FirstOrDefault(p => !used.Contains(p.ProductId)) ?? cands.FirstOrDefault();
                if (pick != null)
                    return new MapEntry { ProductId = pick.ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
            }

            return null;
        }

        private async Task<List<(TcgGroup Group, List<TcgProduct> SameCard)>> SameCardAsync(TcgRow row, string name)
        {
            var (prefix, number) = SplitYuGiOhCode(row.SetCode);
            var result = new List<(TcgGroup, List<TcgProduct>)>();
            if (number == null)
                return result;

            List<TcgProduct> Same(IEnumerable<TcgProduct> products) => products
                .Where(p => SplitYuGiOhCode(p.Number) == (prefix, number))
                .Where(p => NameMatches(p.Name, name))
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ThenBy(p => p.ProductId)
                .ToList();

            foreach (var g in await CandidateGroupsAsync(2, row.SetName, prefix, 5))
            {
                var same = Same(await GetProductsAsync(2, g.GroupId));
                if (same.Count > 0)
                    result.Add((g, same));
            }
            if (result.Count > 0)
                return result;

            var index = await CodeIndexAsync();
            if (index.TryGetValue($"{prefix}-{number}", out var hits))
            {
                var groups = await GetGroupsAsync(2);
                foreach (var hit in hits.GroupBy(h => h.GroupId))
                {
                    var same = Same(hit.Select(h => h.Product));
                    var g = groups.FirstOrDefault(x => x.GroupId == hit.Key);
                    if (same.Count > 0 && g != null)
                        result.Add((g, same));
                }
            }
            return result;
        }

        private Dictionary<string, List<(int GroupId, TcgProduct Product)>>? _codeIndex;

        private async Task<Dictionary<string, List<(int GroupId, TcgProduct Product)>>> CodeIndexAsync()
        {
            if (_codeIndex != null)
                return _codeIndex;

            _codeIndex = new Dictionary<string, List<(int, TcgProduct)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (gid, p) in await AllProductsAsync(2))
            {
                var (pre, num) = SplitYuGiOhCode(p.Number);
                if (num == null)
                    continue;
                string key = $"{pre}-{num}";
                if (!_codeIndex.TryGetValue(key, out var list))
                    _codeIndex[key] = list = new List<(int, TcgProduct)>();
                list.Add((gid, p));
            }
            return _codeIndex;
        }

        private async Task<List<(TcgRow Row, MapEntry? Entry)>> MatchLeftoverVersionsAsync(List<TcgRow> deferred, HashSet<int> used)
        {
            var results = new List<(TcgRow, MapEntry?)>();

            foreach (var cluster in deferred.GroupBy(r => r.SetCode.Trim().ToUpperInvariant()))
            {
                var rows = cluster.GroupBy(r => r.CardmarketId).Select(g => g.First()).ToList();
                var paired = new Dictionary<int, MapEntry>();

                try
                {
                    List<(TcgGroup Group, List<TcgProduct> SameCard)> sets;
                    if (rows[0].Game == GameType.Pokemon)
                    {
                        sets = await PokemonCandidatesAsync(rows[0]);
                    }
                    else
                    {
                        string name = await CardNameAsync(rows[0]);
                        sets = name.Length == 0 ? new() : await SameCardAsync(rows[0], name);
                    }

                    foreach (var (g, sameCard) in sets)
                    {
                        var left = sameCard.Where(p => !used.Contains(p.ProductId)).ToList();
                        if (left.Count == 0)
                            continue;

                        if (rows.Count == 1 && left.Count == 1)
                        {
                            paired[rows[0].Row] = new MapEntry { ProductId = left[0].ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
                            Log($"{rows[0].SetCode}: matched Cardmarket ID {rows[0].CardmarketId} to \"{left[0].Name}\", the only TCGplayer version left - check its TCGplayer ID if that's wrong.");
                            break;
                        }

                        if (rows.Count == left.Count && rows.All(r => r.CardmarketPrice > 0))
                        {
                            var prices = await GetGroupPricesAsync(Category(rows[0].Game), g.GroupId);
                            decimal Usd(TcgProduct p) => prices.TryGetValue(p.ProductId, out var subs)
                                ? subs.Values.Select(q => q.Market ?? q.Low ?? 0).DefaultIfEmpty(0).Max()
                                : 0;
                            if (left.All(p => Usd(p) > 0))
                            {
                                var byCm = rows.OrderBy(r => r.CardmarketPrice).ToList();
                                var byTcg = left.OrderBy(Usd).ToList();
                                for (int i = 0; i < byCm.Count; i++)
                                {
                                    paired[byCm[i].Row] = new MapEntry { ProductId = byTcg[i].ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
                                    Log($"{byCm[i].SetCode}: matched Cardmarket ID {byCm[i].CardmarketId} to \"{byTcg[i].Name}\" by price order - check its TCGplayer ID if that's wrong.");
                                }
                                break;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log($"Couldn't match {cluster.Key} to TCGplayer: {ex.Message}");
                    continue;
                }

                foreach (var row in rows)
                    results.Add((row, paired.TryGetValue(row.Row, out var e) ? e : null));
            }

            return results;
        }

        private static readonly Dictionary<string, string> PokemonPromoSets = new(StringComparer.OrdinalIgnoreCase)
        {
            ["WP"] = "WoTC Promo",
            ["NP"] = "Nintendo Promos",
            ["DP"] = "Diamond and Pearl Promos",
            ["HGSS"] = "HGSS Promos",
            ["BW"] = "Black and White Promos",
            ["XY"] = "XY Promos",
            ["SM"] = "SM Promos",
            ["SWSH"] = "SWSH: Sword & Shield Promo Cards",
            ["SVP"] = "SV: Scarlet & Violet Promo Cards",
            ["MEP"] = "ME: Mega Evolution Promo",
        };

        private static readonly string[] StampWords =
            { "stamp", "prerelease", "staff", "league", "championship", "winner", "pokemon center", "play pokemon", "rally" };

        private static readonly string[] StampedSets = { "League & Championship Cards", "Prize Pack Series Cards" };

        private static readonly Dictionary<string, string> PokemonSetAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Sun & Moon"] = "SM Base Set",
            ["Base Set"] = "Base Set",
        };

        private static readonly Regex PokemonNameNoise = new(@"\s*(\bLv\.?\s*\d+|δ|\bDelta Species\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        internal static string CleanPokemonName(string name) => PokemonNameNoise.Replace(name, " ").Trim();

        private static readonly Regex TrailingNumber = new(@"([0-9]+[a-z]?)$", RegexOptions.Compiled);

        internal static string? PokemonNumber(string text)
        {
            var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return null;
            var m = TrailingNumber.Match(parts[^1].ToLowerInvariant());
            if (!m.Success)
                return null;
            string n = m.Groups[1].Value.TrimStart('0');
            return n.Length == 0 ? "0" : n;
        }

        private async Task<MapEntry?> MatchPokemonAsync(TcgRow row, HashSet<int> used, List<TcgRow> siblings)
        {
            var found = await PokemonCandidatesAsync(row);
            if (found.Count == 0)
                return null;

            var (g, cands) = found[0];

            if (cands.Count > 1 && siblings.Select(x => x.CardmarketId).Distinct().Count() > 1)
                return null;

            var pick = cands.FirstOrDefault(p => !used.Contains(p.ProductId)) ?? cands.First();
            return new MapEntry { ProductId = pick.ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
        }

        private static readonly HashSet<string> QualifierNoise = new(StringComparer.Ordinal) { "stamped", "stamp", "promo", "exclusive", "the", "and" };

        internal static List<string> SetQualifier(string setName)
        {
            var m = Regex.Match(setName, @"\(([^)]*)\)\s*$");
            if (!m.Success)
                return new List<string>();
            return Normalize(m.Groups[1].Value)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => !QualifierNoise.Contains(w) && !w.All(char.IsDigit))
                .ToList();
        }

        private async Task<List<(TcgGroup Group, List<TcgProduct> SameCard)>> PokemonCandidatesAsync(TcgRow row)
        {
            var result = new List<(TcgGroup, List<TcgProduct>)>();

            string code = row.SetCode.Trim();
            string? number = PokemonNumber(code);
            if (number == null)
                return result;

            string name = Normalize(CleanPokemonName(row.CardName.Length > 0 ? row.CardName : await CardNameAsync(row)));
            if (name.Length == 0)
                return result;

            bool stamped = row.Rarity.Contains("stamp", StringComparison.OrdinalIgnoreCase)
                           || row.SetName.Contains("stamp", StringComparison.OrdinalIgnoreCase);
            string prefix = code.Contains(' ') ? code[..code.IndexOf(' ')] : string.Empty;
            string target = Normalize(row.SetName);
            var qualifier = SetQualifier(row.SetName);

            var groups = await CandidateGroupsAsync(3, row.SetName, null, 4);
            var allGroups = await GetGroupsAsync(3);

            if (PokemonSetAliases.TryGetValue(row.SetName.Trim(), out var alias))
            {
                var a = allGroups.FirstOrDefault(g => g.Name.Equals(alias, StringComparison.OrdinalIgnoreCase));
                if (a != null) { groups.RemoveAll(g => g.GroupId == a.GroupId); groups.Insert(0, a); }
            }

            if (stamped)
            {
                foreach (var setName in StampedSets)
                {
                    var sg = allGroups.FirstOrDefault(g => g.Name.Equals(setName, StringComparison.OrdinalIgnoreCase));
                    if (sg != null && groups.All(g => g.GroupId != sg.GroupId))
                        groups.Add(sg);
                }
            }
            if (PokemonPromoSets.TryGetValue(prefix, out var promoName))
            {
                var promo = allGroups.FirstOrDefault(g => g.Name.Equals(promoName, StringComparison.OrdinalIgnoreCase));
                if (promo != null)
                {
                    groups.RemoveAll(g => g.GroupId == promo.GroupId);
                    groups.Insert(0, promo);
                }
            }

            bool SameCard(TcgProduct p) =>
                Normalize(p.Name).StartsWith(name, StringComparison.Ordinal)
                && PokemonNumber(p.Number.Split('/')[0]) == number;

            bool IsStamped(TcgGroup g, TcgProduct p) =>
                StampWords.Any(w => Normalize(p.Name).Contains(w))
                || StampedSets.Any(n => n.Equals(g.Name, StringComparison.OrdinalIgnoreCase));

            List<TcgProduct> Order(IEnumerable<TcgProduct> ps) => ps.OrderBy(p => p.Name.Length).ThenBy(p => p.ProductId).ToList();

            foreach (var g in groups)
            {
                var same = (await GetProductsAsync(3, g.GroupId)).Where(SameCard).ToList();
                if (same.Count == 0)
                    continue;

                var cands = same.Where(p => IsStamped(g, p) == stamped).ToList();

                if (cands.Count == 0 && target.Length > 0 && SetNameScore(Normalize(g.Name), target) >= 0.9)
                    cands = same;

                if (cands.Count > 0)
                    result.Add((g, Order(cands)));
            }
            if (result.Count > 0)
                return result;

            var index = await PokemonIndexAsync();
            if (!index.TryGetValue(number, out var hits))
                return result;

            var matches = hits.Where(h => SameCard(h.Product)).ToList();
            if (qualifier.Count > 0)
            {
                matches = matches.Where(h =>
                {
                    var words = Normalize(h.Product.Name).Split(' ');
                    return qualifier.All(q => words.Contains(q));
                }).ToList();
            }
            else
            {
                var byGroup = allGroups.ToDictionary(g => g.GroupId);
                matches = matches.Where(h => byGroup.TryGetValue(h.GroupId, out var g) && IsStamped(g, h.Product) == stamped).ToList();
                if (matches.Count != 1)
                    return result;
            }

            foreach (var hit in matches.GroupBy(h => h.GroupId))
            {
                var g = allGroups.FirstOrDefault(x => x.GroupId == hit.Key);
                if (g != null)
                    result.Add((g, Order(hit.Select(h => h.Product))));
            }
            return result;
        }

        private Dictionary<string, List<(int GroupId, TcgProduct Product)>>? _pokemonIndex;

        private async Task<Dictionary<string, List<(int GroupId, TcgProduct Product)>>> PokemonIndexAsync()
        {
            if (_pokemonIndex != null)
                return _pokemonIndex;

            _pokemonIndex = new Dictionary<string, List<(int, TcgProduct)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (gid, p) in await AllProductsAsync(3))
            {
                string? num = PokemonNumber(p.Number.Split('/')[0]);
                if (num == null)
                    continue;
                if (!_pokemonIndex.TryGetValue(num, out var list))
                    _pokemonIndex[num] = list = new List<(int, TcgProduct)>();
                list.Add((gid, p));
            }
            return _pokemonIndex;
        }

        private async Task<List<(int GroupId, TcgProduct Product)>> AllProductsAsync(int cat)
        {
            var groups = await GetGroupsAsync(cat);
            Log($"Searching all {groups.Count} {(cat == 3 ? "Pokémon" : "Yu-Gi-Oh!")} sets on TCGplayer for cards filed under other sets, like promos (the first time can take a minute or two)...");

            var products = new ConcurrentBag<(int, TcgProduct)>();
            using var gate = new System.Threading.SemaphoreSlim(6);
            await Task.WhenAll(groups.Select(async g =>
            {
                await gate.WaitAsync();
                try
                {
                    foreach (var p in await GetProductsAsync(cat, g.GroupId))
                        products.Add((g.GroupId, p));
                }
                catch
                {
                }
                finally
                {
                    gate.Release();
                }
            }));
            return products.ToList();
        }

        private async Task<MapEntry?> FromCardDbAsync(TcgRow row, int productId)
        {
            if (_cardDb?.TcgplayerProduct(productId) is not { } product)
                return null;
            if (product.GroupId is { } group)
                return new MapEntry { ProductId = productId, GroupId = group, Checked = DateTime.UtcNow, FromCardDb = true };
            return await FindProductAsync(row with { SetName = product.SetName }, productId);
        }

        internal static TcgplayerLink? PickLink(TcgRow row, IReadOnlyList<TcgplayerLink> links)
        {
            if (links.Count == 0)
                return null;

            string rarity = row.Rarity;
            bool reverse = rarity.Contains("reverse", StringComparison.OrdinalIgnoreCase);
            bool stamped = rarity.Contains("stamp", StringComparison.OrdinalIgnoreCase);
            bool etched = rarity.Contains("etched", StringComparison.OrdinalIgnoreCase)
                          || row.EditionWanted.Contains("etched", StringComparison.OrdinalIgnoreCase)
                          || row.Edition.Contains("etched", StringComparison.OrdinalIgnoreCase);

            string wanted = row.EditionWanted.Length > 0 ? row.EditionWanted : row.Edition;
            bool firstEdition = wanted.Contains("1st", StringComparison.OrdinalIgnoreCase);

            int Score(TcgplayerLink link)
            {
                int score = 0;
                if (!NumberAgrees(row, link)) score += 100;
                if (!RarityAgrees(row, link)) score += 60;
                if (firstEdition && link.Printings.Count > 0 && !link.Printings.Any(p => p.StartsWith("1st", StringComparison.OrdinalIgnoreCase))) score += 60;
                switch (row.Game)
                {
                    case GameType.Pokemon:
                        if (link.Variant.Contains("Reverse Holo", StringComparison.Ordinal) != reverse) score += 100;
                        if (link.Variant.Contains("stamp", StringComparison.OrdinalIgnoreCase) != stamped) score += 50;
                        foreach (var extra in link.Variant.Split(" · ").Skip(1))
                        {
                            string word = extra.Split(' ')[0];
                            if (word.Equals("1st", StringComparison.Ordinal))
                                continue;
                            score += rarity.Contains(word, StringComparison.OrdinalIgnoreCase) ? -30 : 10;
                        }
                        break;
                    case GameType.MTG:
                        if (link.Variant.Equals("Etched", StringComparison.OrdinalIgnoreCase) != etched) score += 100;
                        break;
                }
                if (!link.InExpansionGroup) score += 20;
                if (link.GroupName.Contains("Reprint", StringComparison.OrdinalIgnoreCase)) score += 20;
                return score;
            }

            return links
                .OrderBy(Score)
                .ThenBy(l => l.Confidence)
                .ThenBy(l => l.ReleaseDate.Length == 0 ? "9999" : l.ReleaseDate, StringComparer.Ordinal)
                .ThenBy(l => l.ProductId)
                .First();
        }

        internal static bool Agrees(TcgRow row, TcgplayerLink link) => NumberAgrees(row, link) && RarityAgrees(row, link);

        private static bool NumberAgrees(TcgRow row, TcgplayerLink link)
        {
            string code = row.SetCode.Trim();
            if (code.Length == 0 || link.Number.Length == 0)
                return true;
            switch (row.Game)
            {
                case GameType.YuGiOh:
                    return link.Number.Equals(code, StringComparison.OrdinalIgnoreCase);
                case GameType.Pokemon:
                    string mine = code.Split(' ')[^1].Split('/')[0].TrimStart('0');
                    string theirs = link.Number.Split('/')[0].TrimStart('0');
                    return mine.Length == 0 || !mine.Any(char.IsDigit) || mine.Equals(theirs, StringComparison.OrdinalIgnoreCase);
                default:
                    return true;
            }
        }

        private static readonly string[] PlainFinishWords = { "reverse", "holo", "holofoil", "foil", "stamped", "stamp", "normal", "non", "deck" };

        private static bool IsVersionOrNumber(string word) =>
            word.StartsWith('#') || word.All(c => char.IsDigit(c) || c == '.')
            || (word.Length > 2 && (word[0] == 'V' || word[0] == 'v') && word[1] == '.' && word[2..].All(char.IsDigit));

        private static bool RarityAgrees(TcgRow row, TcgplayerLink link)
        {
            if (row.Game == GameType.Pokemon)
            {
                int open = row.Rarity.IndexOf('(');
                if (open < 0)
                    return true;
                var finish = row.Rarity[(open + 1)..].Split(new[] { ' ', '(', ')', '-' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(w => !PlainFinishWords.Contains(w.ToLowerInvariant()) && !IsVersionOrNumber(w))
                    .ToList();
                if (finish.Count > 0 && row.Rarity.Contains("stamp", StringComparison.OrdinalIgnoreCase))
                    return link.Variant.Contains("stamp", StringComparison.OrdinalIgnoreCase);
                return finish.Count == 0 || finish.Any(w => link.Variant.Contains(w, StringComparison.OrdinalIgnoreCase));
            }
            if (row.Game != GameType.YuGiOh || row.Rarity.Trim().Length == 0 || link.Rarity.Length == 0)
                return true;
            static string Norm(string r) => new string(r.Split('(')[0].Where(char.IsLetter).ToArray()).ToLowerInvariant();
            return Norm(row.Rarity) == Norm(link.Rarity);
        }

        private async Task<MapEntry?> FindProductAsync(TcgRow row, int productId)
        {
            if (_map.Groups.TryGetValue(productId, out int known))
                return new MapEntry { ProductId = productId, GroupId = known, Checked = DateTime.UtcNow };

            int cat = Category(row.Game);
            string? prefix = row.Game == GameType.YuGiOh ? SplitYuGiOhCode(row.SetCode).Prefix : null;

            var likely = await CandidateGroupsAsync(cat, row.SetName, prefix, 8);
            var rest = (await GetGroupsAsync(cat)).Where(g => likely.All(l => l.GroupId != g.GroupId));

            bool warned = false;
            foreach (var g in likely.Concat(rest))
            {
                if (!warned && likely.All(l => l.GroupId != g.GroupId))
                {
                    Log($"Looking through every {row.Game.DisplayName()} set on TCGplayer for product {productId} (one-off, may take a few minutes)...");
                    warned = true;
                }

                if ((await GetProductsAsync(cat, g.GroupId)).Any(p => p.ProductId == productId))
                {
                    _map.Groups[productId] = g.GroupId;
                    SaveMap();
                    return new MapEntry { ProductId = productId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
                }
            }

            return null;
        }

        private async Task<List<TcgGroup>> CandidateGroupsAsync(int cat, string setName, string? abbreviation, int take)
        {
            var groups = await GetGroupsAsync(cat);
            string target = Normalize(setName);

            string? baseAbbrev = abbreviation?.TrimEnd("0123456789".ToCharArray());
            var byAbbrev = string.IsNullOrEmpty(abbreviation)
                ? new List<TcgGroup>()
                : groups.Where(g => string.Equals(g.Abbreviation, abbreviation, StringComparison.OrdinalIgnoreCase)
                                 || (!string.IsNullOrEmpty(baseAbbrev) && baseAbbrev != abbreviation
                                     && string.Equals(g.Abbreviation, baseAbbrev, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

            var byName = target.Length == 0
                ? new List<TcgGroup>()
                : groups.Select(g => (g, score: SetNameScore(Normalize(g.Name), target)))
                    .Where(x => x.score >= 0.55)
                    .OrderByDescending(x => x.score)
                    .Take(take)
                    .Select(x => x.g)
                    .ToList();

            return byAbbrev.Concat(byName)
                .GroupBy(g => g.GroupId).Select(x => x.First())
                .OrderByDescending(g => target.Length == 0 ? 0 : SetNameScore(Normalize(g.Name), target))
                .ToList();
        }

        private static double SetNameScore(string groupName, string setName)
        {
            double score = Similarity(groupName, setName);
            if (score < 0.8 && ContainsWords(groupName, setName))
                score = 0.8;
            return score;
        }

        private static bool ContainsWords(string haystack, string needle) =>
            needle.Length > 0 && $" {haystack} ".Contains($" {needle} ", StringComparison.Ordinal);

        private async Task<string> CardNameAsync(TcgRow row)
        {
            if (!_cardmarketNames.TryGetValue(row.Game, out var names))
            {
                names = new Dictionary<int, string>();
                int idGame = row.Game switch { GameType.MTG => 1, GameType.YuGiOh => 3, _ => 6 };
                try
                {
                    Log($"Downloading Cardmarket {row.Game.DisplayName()} card list (for card names)...");
                    var json = await RetryPolicy.RunAsync(
                        () => _http.GetStringAsync(string.Format(CultureInfo.InvariantCulture, CardmarketCatalog, idGame)),
                        _maxRetries, _retryDelay, _log, "GET Cardmarket card list");
                    using var doc = JsonDocument.Parse(json);
                    foreach (var p in doc.RootElement.GetProperty("products").EnumerateArray())
                    {
                        if (p.TryGetProperty("idProduct", out var id) && id.TryGetInt32(out int pid)
                            && p.TryGetProperty("name", out var n))
                            names[pid] = n.GetString() ?? string.Empty;
                    }
                }
                catch (Exception ex)
                {
                    Log($"Couldn't download the Cardmarket card list: {ex.Message}");
                }
                _cardmarketNames[row.Game] = names;
            }

            string name = names.TryGetValue(row.CardmarketId, out var cm) && cm.Length > 0 ? cm : row.CardName;

            int bracket = name.IndexOf(" [", StringComparison.Ordinal);
            if (bracket > 0)
                name = name[..bracket];

            return name.Trim();
        }


        internal static string Normalize(string s)
        {
            var sb = new StringBuilder();
            bool space = false;
            foreach (char ch in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                    continue;
                if (ch is '\'' or '’')
                    continue;
                if (char.IsLetterOrDigit(ch))
                {
                    if (space && sb.Length > 0) sb.Append(' ');
                    sb.Append(char.ToLowerInvariant(ch));
                    space = false;
                }
                else
                {
                    space = true;
                }
            }
            return sb.ToString();
        }

        private static readonly Regex VariantMarker = new(@"\((v\.?\s*\d+|[a-z])\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        internal static HashSet<string> RarityTokens(string rarity) =>
            Normalize(VariantMarker.Replace(rarity, " ")).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

        internal static bool NameMatches(string tcgName, string cardName)
        {
            string t = tcgName;
            int paren = t.IndexOf(" (", StringComparison.Ordinal);
            if (paren > 0) t = t[..paren];
            int dash = t.IndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0) t = t[..dash];

            string a = Normalize(t), b = Normalize(cardName);
            if (a.Length == 0 || b.Length == 0) return false;
            return a == b || Similarity(a, b) >= 0.75;
        }

        internal static double Similarity(string a, string b)
        {
            if (a == b) return 1;
            if (a.Length == 0 || b.Length == 0) return 0;

            var prev = new int[b.Length + 1];
            var cur = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) prev[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                cur[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
                }
                (prev, cur) = (cur, prev);
            }

            return 1.0 - (double)prev[b.Length] / Math.Max(a.Length, b.Length);
        }


        private async Task<List<TcgGroup>> GetGroupsAsync(int cat)
        {
            if (_groups.TryGetValue(cat, out var cached))
                return cached;

            using var doc = await GetCachedJsonAsync($"{Base}/{cat}/groups", Path.Combine(_cacheDir, cat.ToString(CultureInfo.InvariantCulture), "groups.json"), TimeSpan.FromDays(1));
            var list = new List<TcgGroup>();
            foreach (var g in doc.RootElement.GetProperty("results").EnumerateArray())
            {
                list.Add(new TcgGroup(
                    g.GetProperty("groupId").GetInt32(),
                    g.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                    g.TryGetProperty("abbreviation", out var a) ? a.GetString() ?? "" : ""));
            }
            _groups[cat] = list;
            return list;
        }

        private async Task<List<TcgProduct>> GetProductsAsync(int cat, int groupId)
        {
            if (_products.TryGetValue(groupId, out var cached))
                return cached;

            string cachePath = Path.Combine(_cacheDir, cat.ToString(CultureInfo.InvariantCulture), $"{groupId}.products.json");
            try
            {
                if (File.Exists(cachePath) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath) < ProductCacheAge)
                {
                    var fromDisk = JsonSerializer.Deserialize<List<TcgProduct>>(await File.ReadAllTextAsync(cachePath));
                    if (fromDisk != null)
                        return _products[groupId] = fromDisk;
                }
            }
            catch
            {
            }

            string url = $"{Base}/{cat}/{groupId}/products";
            var json = await RetryPolicy.RunAsync(() => GetStringAsync(url), _maxRetries, _retryDelay, _log, $"GET TCGplayer set {groupId}");
            using var doc = JsonDocument.Parse(json);

            var list = new List<TcgProduct>();
            foreach (var p in doc.RootElement.GetProperty("results").EnumerateArray())
            {
                string number = "", rarity = "";
                if (p.TryGetProperty("extendedData", out var ext) && ext.ValueKind == JsonValueKind.Array)
                {
                    foreach (var e in ext.EnumerateArray())
                    {
                        string key = e.TryGetProperty("name", out var k) ? k.GetString() ?? "" : "";
                        string val = e.TryGetProperty("value", out var v) ? v.ToString() : "";
                        if (key == "Number") number = val;
                        else if (key == "Rarity") rarity = val;
                    }
                }

                list.Add(new TcgProduct(
                    p.GetProperty("productId").GetInt32(),
                    p.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                    number,
                    rarity));
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                await File.WriteAllTextAsync(cachePath, JsonSerializer.Serialize(list));
            }
            catch
            {
            }

            return _products[groupId] = list;
        }

        private async Task<Dictionary<int, Dictionary<string, TcgQuote>>> GetGroupPricesAsync(int cat, int groupId)
        {
            if (_prices.TryGetValue(groupId, out var cached))
                return cached;

            string url = $"{Base}/{cat}/{groupId}/prices";
            var json = await RetryPolicy.RunAsync(() => GetStringAsync(url), _maxRetries, _retryDelay, _log, $"GET TCGplayer prices (set {groupId})");
            using var doc = JsonDocument.Parse(json);

            var map = new Dictionary<int, Dictionary<string, TcgQuote>>();
            foreach (var p in doc.RootElement.GetProperty("results").EnumerateArray())
            {
                int pid = p.GetProperty("productId").GetInt32();
                string sub = p.TryGetProperty("subTypeName", out var s) ? s.GetString() ?? "" : "";
                decimal? Number(string field) => p.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Number
                    ? v.GetDecimal()
                    : null;

                if (!map.TryGetValue(pid, out var subs))
                    map[pid] = subs = new Dictionary<string, TcgQuote>(StringComparer.OrdinalIgnoreCase);
                subs[sub] = new TcgQuote(Number("marketPrice"), Number("lowPrice"));
            }

            _prices[groupId] = map;
            return map;
        }

        private async Task<JsonDocument> GetCachedJsonAsync(string url, string cachePath, TimeSpan maxAge)
        {
            try
            {
                if (File.Exists(cachePath) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath) < maxAge)
                    return JsonDocument.Parse(await File.ReadAllTextAsync(cachePath));
            }
            catch
            {
            }

            var json = await RetryPolicy.RunAsync(() => GetStringAsync(url), _maxRetries, _retryDelay, _log, $"GET {url}");
            var doc = JsonDocument.Parse(json);

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                await File.WriteAllTextAsync(cachePath, json);
            }
            catch
            {
            }

            return doc;
        }

        private async Task<string> GetStringAsync(string url)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            using var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }


        private void LoadMap()
        {
            try
            {
                if (File.Exists(_mapPath))
                    _map = JsonSerializer.Deserialize<MapFile>(File.ReadAllText(_mapPath)) ?? new MapFile();

                if (_map.Matcher < MatcherVersion)
                {
                    foreach (var key in _map.Cards.Where(kv => kv.Value.ProductId == 0).Select(kv => kv.Key).ToList())
                        _map.Cards.Remove(key);
                    _map.Matcher = MatcherVersion;
                }
            }
            catch (Exception ex)
            {
                Log($"Couldn't read {Path.GetFileName(_mapPath)} ({ex.Message}) - cards will be matched again.");
                _map = new MapFile();
            }
        }

        private void SaveMap()
        {
            try
            {
                string tmp = _mapPath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(_map, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, _mapPath, true);
            }
            catch (Exception ex)
            {
                Log($"Couldn't save {Path.GetFileName(_mapPath)}: {ex.Message}");
            }
        }

        private void Log(string msg) => _log?.Invoke(msg);

        private sealed record TcgGroup(int GroupId, string Name, string Abbreviation);

        private sealed record TcgProduct(int ProductId, string Name, string Number, string Rarity);

        private sealed class MapFile
        {
            [JsonPropertyName("cards")]
            public Dictionary<string, MapEntry> Cards { get; set; } = new();

            [JsonPropertyName("groups")]
            public Dictionary<int, int> Groups { get; set; } = new();

            [JsonPropertyName("matcher")]
            public int Matcher { get; set; }
        }

        private sealed class MapEntry
        {
            [JsonPropertyName("productId")]
            public int ProductId { get; set; }

            [JsonPropertyName("groupId")]
            public int GroupId { get; set; }

            [JsonPropertyName("checked")]
            public DateTime Checked { get; set; }

            [JsonIgnore]
            public bool FromCardDb { get; set; }
        }
    }
}
