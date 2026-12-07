using System;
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
    // One spreadsheet row, as far as TCGplayer matching needs it.
    public sealed record TcgRow(
        int Row,
        GameType Game,
        int CardmarketId,
        string SetName,
        string SetCode,
        string Rarity,
        string CardName,
        string Edition,
        int? ManualProductId);

    public sealed record TcgPrice(int ProductId, string SubType, decimal Usd);

    // TCGplayer prices via tcgcsv.com (a free daily mirror of TCGplayer's catalogue and prices - no API key).
    // Cardmarket IDs are mapped to TCGplayer product IDs once and remembered in tcgplayer-map.json:
    //   MTG       - exact, from Scryfall (which stores both IDs)
    //   Yu-Gi-Oh! - set code + rarity + card name
    //   Pokémon   - set name + card number + card name
    public sealed class TcgPlayerSource
    {
        private const string Base = "https://tcgcsv.com/tcgplayer";
        private const string CardmarketCatalog = "https://downloads.s3.cardmarket.com/productCatalog/productList/products_singles_{0}.json";
        private static readonly TimeSpan ProductCacheAge = TimeSpan.FromDays(7);
        private static readonly TimeSpan RetryNotFoundAfter = TimeSpan.FromDays(7);
        private const string UserAgent = "PlutoPriceUpdater/1.0 (+https://github.com/ProfessorShroom/PlutoPriceUpdater)";

        private readonly HttpClient _http;
        private readonly Action<string>? _log;
        private readonly int _maxRetries;
        private readonly double _retryDelay;
        private readonly string _cacheDir;
        private readonly string _mapPath;
        private MapFile _map = new();

        private readonly Dictionary<int, List<TcgGroup>> _groups = new();
        private readonly Dictionary<int, List<TcgProduct>> _products = new();
        private readonly Dictionary<int, Dictionary<int, Dictionary<string, decimal?>>> _prices = new();
        private readonly Dictionary<GameType, Dictionary<int, string>> _cardmarketNames = new();

        public TcgPlayerSource(HttpClient http, Action<string>? log, int maxRetries, double retryDelaySeconds)
        {
            _http = http;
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

        // ---------------------------------------------------------------- public API

        // Works out the TCGplayer product for each row (cached), then fetches today's prices.
        // Returns sheet row -> price; rows with no TCGplayer match or no market price are left out.
        // productIds gets sheet row -> TCGplayer product ID for every row that was matched.
        public async Task<Dictionary<int, TcgPrice>> GetPricesAsync(IReadOnlyList<TcgRow> rows, Dictionary<int, int> productIds)
        {
            LoadMap();

            var resolved = new Dictionary<int, MapEntry>();
            var toMatch = new List<TcgRow>();

            foreach (var row in rows)
            {
                if (row.ManualProductId is { } manual)
                {
                    var entry = await FindProductAsync(row, manual);
                    if (entry != null)
                        resolved[row.Row] = entry;
                    else
                        Log($"TCGplayer ID {manual} (row {row.Row}) wasn't found on TCGplayer.");
                    continue;
                }

                if (_map.Cards.TryGetValue(MapKey(row.Game, row.CardmarketId), out var cached))
                {
                    if (cached.ProductId > 0)
                    {
                        resolved[row.Row] = cached;
                        continue;
                    }
                    if (DateTime.UtcNow - cached.Checked < RetryNotFoundAfter)
                        continue;
                }

                toMatch.Add(row);
            }

            if (toMatch.Count > 0)
            {
                Log($"Matching {toMatch.Count} card(s) to TCGplayer (only needed once per card)...");

                // Load the set lists up front: if tcgcsv is unreachable this throws once and the caller
                // falls back to Cardmarket, instead of every card retrying on its own.
                foreach (var game in toMatch.Select(r => r.Game).Distinct())
                    await GetGroupsAsync(Category(game));
                int found = 0;

                // Lowest Cardmarket ID first, so art variants (V.1, V.2...) line up with TCGplayer's (A), (B)...
                // Rows sharing a set code (art / colour / rarity variants of one card), from the whole sheet.
                var siblings = rows
                    .GroupBy(r => (r.Game, Code: r.SetCode.Trim().ToUpperInvariant()))
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var game in toMatch.Select(r => r.Game).Distinct())
                {
                    var used = new HashSet<int>(_map.Cards.Values.Where(v => v.ProductId > 0).Select(v => v.ProductId));
                    var done = new HashSet<int>();
                    foreach (var row in toMatch.Where(r => r.Game == game).OrderBy(r => r.CardmarketId))
                    {
                        // The same Cardmarket ID on two rows: reuse the first match rather than picking another variant.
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
                                GameType.Pokemon => await MatchPokemonAsync(row, used),
                                _ => null
                            };
                        }
                        catch (Exception ex)
                        {
                            Log($"Couldn't match Cardmarket ID {row.CardmarketId} to TCGplayer: {ex.Message}");
                            continue; // don't remember a failure caused by a network error
                        }

                        if (entry != null)
                        {
                            used.Add(entry.ProductId);
                            resolved[row.Row] = entry;
                            found++;
                        }

                        _map.Cards[MapKey(row.Game, row.CardmarketId)] = entry ?? new MapEntry { Checked = DateTime.UtcNow };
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
                    continue;

                var pick = PickSubType(subTypes, row.Edition, row.Rarity);
                if (pick is { } p)
                    result[sheetRow] = new TcgPrice(entry.ProductId, p.SubType, p.Usd);
            }

            return result;
        }

        // ---------------------------------------------------------------- price selection

        // TCGplayer prices each printing separately (1st Edition / Unlimited / Limited, Normal / Holofoil /
        // Reverse Holofoil, Normal / Foil). Pick the one that matches the sheet's Edition and Rarity.
        // If the owned edition has no market price we return nothing, so the row falls back to Cardmarket
        // rather than being priced as a different edition.
        internal static (string SubType, decimal Usd)? PickSubType(
            IReadOnlyDictionary<string, decimal?> subTypes, string edition, string rarity)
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
            else if (e.Contains("limited"))
            {
                order.Add("Limited");
                strict = true;
            }
            else
            {
                if (r.Contains("reverse"))
                    order.Add("Reverse Holofoil");
                if (r.Contains("non-holo") || r.Contains("non holo"))
                    order.AddRange(new[] { "Normal", "Unlimited" });

                order.AddRange(new[] { "Unlimited", "Unlimited Holofoil", "Normal", "Holofoil", "Foil", "Limited" });

                if (!e.Contains("unlimited"))
                    order.AddRange(new[] { "1st Edition", "1st Edition Holofoil", "1st Edition Normal" });
            }

            if (!strict)
                order.Add("Reverse Holofoil");

            // The first finish/edition in the list that TCGplayer has is the one this card is. If it has no
            // recent sales, use Cardmarket rather than the price of a different finish (e.g. Holofoil for a Normal card).
            foreach (var st in order)
            {
                if (subTypes.TryGetValue(st, out var v))
                    return v is > 0 ? (st, v.Value) : null;
            }

            // Unknown subtype names (TCGplayer adds new ones now and then): take the only priced one if there's just one.
            if (!strict)
            {
                var priced = subTypes.Where(kv => kv.Value is > 0 && !kv.Key.StartsWith("1st", StringComparison.OrdinalIgnoreCase)).ToList();
                if (priced.Count == 1)
                    return (priced[0].Key, priced[0].Value!.Value);
            }

            return null;
        }

        // ---------------------------------------------------------------- matching

        private async Task<MapEntry?> MatchMtgAsync(TcgRow row)
        {
            // Scryfall knows both IDs for every printing. Its rules ask for a User-Agent and ~10 requests a second.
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

        // Duelist League / Legendary Decks colour variants: Cardmarket puts the colour in the rarity
        // ("Blue Rare (V.2)"), TCGplayer in the name ("Dark Magician Girl (Blue)").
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

            // Colours the other rows for this set code ask for - a colourless row shouldn't take one of those.
            var claimed = siblings
                .Where(s => s.Row != row.Row)
                .Select(s => Colours.FirstOrDefault(RarityTokens(s.Rarity).Contains))
                .Where(c => c != null)
                .ToHashSet();

            foreach (var g in await CandidateGroupsAsync(2, row.SetName, prefix, 5))
            {
                var sameCard = (await GetProductsAsync(2, g.GroupId))
                    .Where(p => SplitYuGiOhCode(p.Number) == (prefix, number))
                    .Where(p => NameMatches(p.Name, name))
                    .OrderBy(p => p.Name, StringComparer.Ordinal)
                    .ThenBy(p => p.ProductId)
                    .ToList();

                if (sameCard.Count == 0)
                    continue;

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

                // Cardmarket and TCGplayer sometimes name a rarity differently ("Secret Rare" vs "Prismatic Secret
                // Rare"). If this is the only row for the set code and TCGplayer has just one version, it's that one.
                if (cands.Count == 0 && siblings.Count == 1 && sameCard.Count == 1)
                    cands = sameCard;

                var pick = cands.FirstOrDefault(p => !used.Contains(p.ProductId)) ?? cands.FirstOrDefault();
                if (pick != null)
                    return new MapEntry { ProductId = pick.ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
            }

            return null;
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

        // Stamped cards are often listed in these TCGplayer sets rather than with the original set.
        private static readonly string[] StampedSets = { "League & Championship Cards", "Prize Pack Series Cards" };

        // Cardmarket set names that TCGplayer calls something else entirely.
        private static readonly Dictionary<string, string> PokemonSetAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Sun & Moon"] = "SM Base Set",
            ["Base Set"] = "Base Set",
        };

        private static readonly Regex PokemonNameNoise = new(@"\s*(\bLv\.?\s*\d+|δ|\bDelta Species\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // "Eevee Lv.14" / "Eevee δ Delta Species" -> "Eevee"
        internal static string CleanPokemonName(string name) => PokemonNameNoise.Replace(name, " ").Trim();

        private static readonly Regex TrailingNumber = new(@"([0-9]+[a-z]?)$", RegexOptions.Compiled);

        // "JU 51" -> 51, "POP3 13" -> 13, "HIF SV41" -> 41, "BA22 SWSH065" -> 65, "SUM 101a" -> 101a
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

        private async Task<MapEntry?> MatchPokemonAsync(TcgRow row, HashSet<int> used)
        {
            string code = row.SetCode.Trim();
            string? number = PokemonNumber(code);
            if (number == null)
                return null;

            // The sheet's own card name is usually cleaner than Cardmarket's ("Eevee Lv.14").
            string name = Normalize(CleanPokemonName(row.CardName.Length > 0 ? row.CardName : await CardNameAsync(row)));
            if (name.Length == 0)
                return null;

            bool stamped = row.Rarity.Contains("stamp", StringComparison.OrdinalIgnoreCase);
            string prefix = code.Contains(' ') ? code[..code.IndexOf(' ')] : string.Empty;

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

            foreach (var g in groups)
            {
                var cands = (await GetProductsAsync(3, g.GroupId))
                    .Where(p =>
                    {
                        string pn = Normalize(p.Name);
                        return pn.StartsWith(name, StringComparison.Ordinal)
                            && PokemonNumber(p.Number.Split('/')[0]) == number
                            && StampWords.Any(w => pn.Contains(w)) == stamped;
                    })
                    .OrderBy(p => p.Name.Length)
                    .ThenBy(p => p.ProductId)
                    .ToList();

                var pick = cands.FirstOrDefault(p => !used.Contains(p.ProductId)) ?? cands.FirstOrDefault();
                if (pick != null)
                    return new MapEntry { ProductId = pick.ProductId, GroupId = g.GroupId, Checked = DateTime.UtcNow };
            }

            return null;
        }

        // A TCGplayer ID typed into the sheet: find which set (group) it's in, so we know which price file to read.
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

            // "DL18" is filed under TCGplayer's "DL" (Duelist League Promo), so also try the code without its trailing digits.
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

            // Same abbreviation can be shared by an original set and its reprint (Retro Pack / Retro Pack
            // 2020 Date Reprint), so order everything by how close the name is to the sheet's set name.
            return byAbbrev.Concat(byName)
                .GroupBy(g => g.GroupId).Select(x => x.First())
                .OrderByDescending(g => target.Length == 0 ? 0 : SetNameScore(Normalize(g.Name), target))
                .ToList();
        }

        // "Legendary Treasures" vs "Legendary Treasures: Radiant Collection", "151" vs "SV: Scarlet & Violet 151".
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

            // Cardmarket adds the attacks to Pokémon names: "Eevee [Tail Wag | Quick Attack]".
            int bracket = name.IndexOf(" [", StringComparison.Ordinal);
            if (bracket > 0)
                name = name[..bracket];

            return name.Trim();
        }

        // ---------------------------------------------------------------- text helpers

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

        // TCGplayer names: "Red-Eyes B. Dragon", "Dark Magician Girl (Starlight Rare)", "Eevee - 068/113".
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

        // ---------------------------------------------------------------- tcgcsv data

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

            // Only the fields matching needs are cached - the full product files carry card text and are ~20x bigger.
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

        private async Task<Dictionary<int, Dictionary<string, decimal?>>> GetGroupPricesAsync(int cat, int groupId)
        {
            if (_prices.TryGetValue(groupId, out var cached))
                return cached;

            string url = $"{Base}/{cat}/{groupId}/prices";
            var json = await RetryPolicy.RunAsync(() => GetStringAsync(url), _maxRetries, _retryDelay, _log, $"GET TCGplayer prices (set {groupId})");
            using var doc = JsonDocument.Parse(json);

            var map = new Dictionary<int, Dictionary<string, decimal?>>();
            foreach (var p in doc.RootElement.GetProperty("results").EnumerateArray())
            {
                int pid = p.GetProperty("productId").GetInt32();
                string sub = p.TryGetProperty("subTypeName", out var s) ? s.GetString() ?? "" : "";
                decimal? market = p.TryGetProperty("marketPrice", out var m) && m.ValueKind == JsonValueKind.Number
                    ? m.GetDecimal()
                    : null;

                if (!map.TryGetValue(pid, out var subs))
                    map[pid] = subs = new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);
                subs[sub] = market;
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

        // tcgcsv.com answers 401 to requests without a User-Agent.
        private async Task<string> GetStringAsync(string url)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            using var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }

        // ---------------------------------------------------------------- mapping file

        private void LoadMap()
        {
            try
            {
                if (File.Exists(_mapPath))
                    _map = JsonSerializer.Deserialize<MapFile>(File.ReadAllText(_mapPath)) ?? new MapFile();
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
            // "YuGiOh:109680" -> product. ProductId 0 = looked for and not on TCGplayer (retried after a week).
            [JsonPropertyName("cards")]
            public Dictionary<string, MapEntry> Cards { get; set; } = new();

            // TCGplayer product ID -> set (group) ID, for IDs typed into a sheet's TCGplayer ID column.
            [JsonPropertyName("groups")]
            public Dictionary<int, int> Groups { get; set; } = new();
        }

        private sealed class MapEntry
        {
            [JsonPropertyName("productId")]
            public int ProductId { get; set; }

            [JsonPropertyName("groupId")]
            public int GroupId { get; set; }

            [JsonPropertyName("checked")]
            public DateTime Checked { get; set; }
        }
    }
}
