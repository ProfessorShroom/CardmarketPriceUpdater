using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Formats.Tar;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace PlutoPrice_Updater.Core
{
    public sealed class CardDatabaseBuilder
    {
        private const string UserAgent = "PlutoPriceUpdater/1.0 (+https://github.com/ProfessorShroom/PlutoPriceUpdater)";
        private const string CardmarketCatalog = "https://downloads.s3.cardmarket.com/productCatalog/productList/products_singles_{0}.json";
        private const string CardmarketPriceGuide = "https://downloads.s3.cardmarket.com/productCatalog/priceGuide/price_guide_{0}.json";
        private const string TcgCsv = "https://tcgcsv.com/tcgplayer";
        private const string ScryfallBulk = "https://api.scryfall.com/bulk-data/default_cards";
        private const string ScryfallSets = "https://api.scryfall.com/sets";
        private const string YgoProDeck = "https://db.ygoprodeck.com/api/v7/cardinfo.php";
        private const string YgoProDeckSets = "https://db.ygoprodeck.com/api/v7/cardsets.php";
        private const string TcgdexArchive = "https://codeload.github.com/tcgdex/cards-database/tar.gz/refs/heads/master";

        private readonly HttpClient _http;
        private readonly Action<string> _log;
        private readonly int _maxRetries;
        private readonly double _retryDelay;

        public CardDatabaseBuilder(HttpClient http, Action<string> log, int maxRetries = 4, double retryDelaySeconds = 2)
        {
            _http = http;
            _log = log;
            _maxRetries = maxRetries;
            _retryDelay = retryDelaySeconds;
        }

        private sealed record CmProduct(int Id, string Name, int Expansion, int Metacard, string? DateAdded);
        private sealed record TcgGroup(int GroupId, GameType Game, string Name, string Abbreviation, string? PublishedOn);
        private sealed record TcgProduct(int ProductId, GameType Game, int? GroupId, string SetName, string Name, string Number, string Rarity, string? ReleaseDate);
        private sealed record Link(int CardmarketId, int TcgplayerId, GameType Game, string Variant, LinkConfidence Confidence, string Source);
        private sealed record Expansion(int ExpansionId, GameType Game, string Name, string Code, int? TcgGroupId);

        private readonly Dictionary<GameType, List<CmProduct>> _cm = new();
        private readonly Dictionary<int, (string Number, string Rarity)> _cmDetails = new();
        private readonly List<TcgGroup> _groups = new();
        private readonly Dictionary<int, TcgProduct> _products = new();
        private readonly Dictionary<int, SortedSet<string>> _printings = new();
        private readonly ConcurrentDictionary<int, decimal> _tcgPrice = new();
        private readonly ConcurrentDictionary<int, HashSet<string>> _tcgMoves = new();
        private readonly List<Link> _links = new();
        private readonly Dictionary<int, Expansion> _expansions = new();
        private readonly Dictionary<string, string> _sources = new();
        private readonly Dictionary<int, string> _fullNames = new();

        public sealed record VerifiedLink(GameType Game, int CardmarketId, int TcgplayerId, string Note);

        public static List<VerifiedLink> ReadVerified(string path)
        {
            var result = new List<VerifiedLink>();
            foreach (var line in File.ReadLines(path).Skip(1))
            {
                var parts = line.Split(',', 4);
                if (parts.Length < 3 || GameTypeExtensions.ParseGame(parts[0].Trim()) is not { } game
                    || !int.TryParse(parts[1].Trim(), out int cm) || !int.TryParse(parts[2].Trim(), out int tcg))
                    continue;
                result.Add(new VerifiedLink(game, cm, tcg, parts.Length > 3 ? parts[3].Trim() : ""));
            }
            return result;
        }

        public async Task BuildAsync(string outputPath, IReadOnlyList<VerifiedLink>? verified = null)
        {
            foreach (var game in new[] { GameType.MTG, GameType.YuGiOh, GameType.Pokemon })
                _cm[game] = await CardmarketProductsAsync(game);

            await TcgplayerAsync(GameType.YuGiOh);
            await TcgplayerAsync(GameType.Pokemon);
            await ScryfallAsync();
            await TcgdexAsync();

            var cmPrices = await CardmarketPricesAsync(GameType.YuGiOh);
            LinkYuGiOh(cmPrices);
            YuGiOhFullNames();
            LinkWorldwideEnglish();
            DropLinksBeforeRelease();
            await YuGiOhSetCodesAsync();
            LinkYuGiOhByCode();
            MatchPokemonExpansions();
            LinkPokemonLeftovers();
            LinkPokemonVariants();
            ApplyVerified(verified ?? Array.Empty<VerifiedLink>());
            await YuGiOhReleaseDatesAsync();

            Write(outputPath);
        }

        private async Task<string> GetStringAsync(string url, string label)
        {
            return await RetryPolicy.RunAsync(async () =>
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
                req.Headers.TryAddWithoutValidation("Accept", "application/json");
                using var resp = await _http.SendAsync(req);
                resp.EnsureSuccessStatusCode();
                return await resp.Content.ReadAsStringAsync();
            }, _maxRetries, _retryDelay, _log, label);
        }

        private async Task<string> DownloadToTempAsync(string url, string label)
        {
            string path = Path.GetTempFileName();
            await RetryPolicy.RunAsync(async () =>
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
                using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
                resp.EnsureSuccessStatusCode();
                await using var body = await resp.Content.ReadAsStreamAsync();
                await using var file = File.Create(path);
                await body.CopyToAsync(file);
                return true;
            }, _maxRetries, _retryDelay, _log, label);
            return path;
        }

        private static int CardmarketGame(GameType game) => game switch
        {
            GameType.MTG => 1,
            GameType.YuGiOh => 3,
            _ => 6
        };

        private static int TcgCategory(GameType game) => game switch
        {
            GameType.MTG => 1,
            GameType.YuGiOh => 2,
            _ => 3
        };

        private async Task<List<CmProduct>> CardmarketProductsAsync(GameType game)
        {
            _log($"Cardmarket: downloading the {game.DisplayName()} product list...");
            string json = await GetStringAsync(string.Format(CultureInfo.InvariantCulture, CardmarketCatalog, CardmarketGame(game)), "Cardmarket product list");
            using var doc = JsonDocument.Parse(json);
            var list = new List<CmProduct>();
            foreach (var p in doc.RootElement.GetProperty("products").EnumerateArray())
            {
                string? added = p.TryGetProperty("dateAdded", out var d) ? d.GetString() : null;
                if (added != null && added.StartsWith("0000", StringComparison.Ordinal))
                    added = null;
                list.Add(new CmProduct(
                    p.GetProperty("idProduct").GetInt32(),
                    p.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                    p.TryGetProperty("idExpansion", out var e) && e.ValueKind == JsonValueKind.Number ? e.GetInt32() : 0,
                    p.TryGetProperty("idMetacard", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : 0,
                    added));
            }
            _sources[$"cardmarket_{game}"] = doc.RootElement.TryGetProperty("createdAt", out var c) ? c.GetString() ?? "" : "";
            _log($"Cardmarket: {list.Count} {game.DisplayName()} products.");
            return list;
        }

        private async Task<Dictionary<int, decimal>> CardmarketPricesAsync(GameType game)
        {
            _log($"Cardmarket: downloading the {game.DisplayName()} price guide (only used to tell versions apart)...");
            string json = await GetStringAsync(string.Format(CultureInfo.InvariantCulture, CardmarketPriceGuide, CardmarketGame(game)), "Cardmarket price guide");
            using var doc = JsonDocument.Parse(json);
            var prices = new Dictionary<int, decimal>();
            foreach (var p in doc.RootElement.GetProperty("priceGuides").EnumerateArray())
            {
                decimal? Num(string f) => p.TryGetProperty(f, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;
                prices[p.GetProperty("idProduct").GetInt32()] = Num("avg30") ?? Num("trend") ?? 0;
            }
            return prices;
        }

        private async Task TcgplayerAsync(GameType game)
        {
            int cat = TcgCategory(game);
            _log($"TCGplayer: downloading {game.DisplayName()} sets from tcgcsv.com...");
            using (var doc = JsonDocument.Parse(await GetStringAsync($"{TcgCsv}/{cat}/groups", "tcgcsv groups")))
            {
                foreach (var g in doc.RootElement.GetProperty("results").EnumerateArray())
                {
                    _groups.Add(new TcgGroup(
                        g.GetProperty("groupId").GetInt32(),
                        game,
                        g.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                        g.TryGetProperty("abbreviation", out var a) ? a.GetString() ?? "" : "",
                        g.TryGetProperty("publishedOn", out var pub) && pub.ValueKind == JsonValueKind.String ? pub.GetString()?[..10] : null));
                }
            }

            var groups = _groups.Where(g => g.Game == game).ToList();
            _log($"TCGplayer: downloading the cards and printings in {groups.Count} {game.DisplayName()} sets...");

            var products = new ConcurrentBag<TcgProduct>();
            var printings = new ConcurrentBag<(int, string)>();
            int done = 0;
            using var gate = new SemaphoreSlim(6);
            await Task.WhenAll(groups.Select(async g =>
            {
                await gate.WaitAsync();
                try
                {
                    using (var doc = JsonDocument.Parse(await GetStringAsync($"{TcgCsv}/{cat}/{g.GroupId}/products", $"tcgcsv products {g.GroupId}")))
                    {
                        foreach (var p in doc.RootElement.GetProperty("results").EnumerateArray())
                        {
                            string number = "", rarity = "";
                            var moves = new HashSet<string>(StringComparer.Ordinal);
                            if (p.TryGetProperty("extendedData", out var ext) && ext.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var e in ext.EnumerateArray())
                                {
                                    string key = e.TryGetProperty("name", out var k) ? k.GetString() ?? "" : "";
                                    string val = e.TryGetProperty("value", out var v) ? v.ToString() : "";
                                    if (key == "Number") number = val;
                                    else if (key == "Rarity") rarity = val;
                                    else if (game == GameType.Pokemon && (key.StartsWith("Attack", StringComparison.Ordinal) || key == "CardText"))
                                        moves.UnionWith(PokemonMoves(key, val));
                                }
                            }
                            if (number.Length == 0 && rarity.Length == 0)
                                continue;
                            int productId = p.GetProperty("productId").GetInt32();
                            products.Add(new TcgProduct(productId, game, g.GroupId, g.Name,
                                p.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "", number, rarity, g.PublishedOn));
                            if (moves.Count > 0)
                                _tcgMoves[productId] = moves;
                        }
                    }

                    using (var doc = JsonDocument.Parse(await GetStringAsync($"{TcgCsv}/{cat}/{g.GroupId}/prices", $"tcgcsv prices {g.GroupId}")))
                    {
                        foreach (var p in doc.RootElement.GetProperty("results").EnumerateArray())
                        {
                            int id = p.GetProperty("productId").GetInt32();
                            string sub = p.TryGetProperty("subTypeName", out var s) ? s.GetString() ?? "" : "";
                            if (sub.Length > 0)
                                printings.Add((id, sub));
                            decimal? Num(string f) => p.TryGetProperty(f, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;
                            decimal price = Num("marketPrice") ?? Num("lowPrice") ?? 0;
                            _tcgPrice.AddOrUpdate(id, price, (_, old) => Math.Max(old, price));
                        }
                    }
                }
                finally
                {
                    gate.Release();
                    int n = Interlocked.Increment(ref done);
                    if (n % 100 == 0)
                        _log($"TCGplayer: {n}/{groups.Count} sets...");
                }
            }));

            foreach (var p in products)
                _products.TryAdd(p.ProductId, p);
            foreach (var (id, sub) in printings)
                AddPrinting(id, sub);
            _log($"TCGplayer: {products.Count} {game.DisplayName()} cards.");
        }

        private void AddPrinting(int productId, string printing)
        {
            if (!_printings.TryGetValue(productId, out var set))
                _printings[productId] = set = new SortedSet<string>(StringComparer.Ordinal);
            set.Add(printing);
        }

        private async Task ScryfallAsync()
        {
            _log("Scryfall: downloading every MTG printing...");
            var setGroups = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var sets = JsonDocument.Parse(await GetStringAsync(ScryfallSets, "Scryfall sets"));
                foreach (var set in sets.RootElement.GetProperty("data").EnumerateArray())
                    if (set.TryGetProperty("code", out var code) && set.TryGetProperty("tcgplayer_id", out var gid) && gid.ValueKind == JsonValueKind.Number)
                        setGroups[code.GetString() ?? ""] = gid.GetInt32();
                _log($"Scryfall: {setGroups.Count} sets have a TCGplayer group.");
            }
            catch (Exception ex)
            {
                _log($"Scryfall: couldn't get the sets list ({ex.Message}), so MTG cards have no TCGplayer group.");
            }
            string uri;
            using (var meta = JsonDocument.Parse(await GetStringAsync(ScryfallBulk, "Scryfall bulk data")))
            {
                var root = meta.RootElement;
                uri = (root.TryGetProperty("jsonl_download_uri", out var j) ? j.GetString() : null)
                      ?? root.GetProperty("download_uri").GetString()!;
                _sources["scryfall"] = root.TryGetProperty("updated_at", out var u) ? u.GetString() ?? "" : "";
            }

            string file = await DownloadToTempAsync(uri, "Scryfall bulk download");
            try
            {
                var bySet = new Dictionary<int, Dictionary<(string, string), int>>();
                var cmIds = _cm[GameType.MTG].ToDictionary(p => p.Id, p => p.Expansion);
                int cards = 0;

                await using var fs = File.OpenRead(file);
                Stream stream = uri.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? new GZipStream(fs, CompressionMode.Decompress) : fs;
                await using var _ = stream;

                foreach (var card in ScryfallCards(stream, uri.Contains(".jsonl", StringComparison.OrdinalIgnoreCase)))
                {
                    var c = card.RootElement;
                    int? Int(string f) => c.TryGetProperty(f, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : null;
                    string Str(string f) => c.TryGetProperty(f, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

                    int? cm = Int("cardmarket_id");
                    int? tcg = Int("tcgplayer_id");
                    int? etched = Int("tcgplayer_etched_id");
                    string name = Str("name"), setName = Str("set_name"), setCode = Str("set").ToUpperInvariant();
                    string number = Str("collector_number"), rarity = Rarity(Str("rarity")), released = Str("released_at");
                    var finishes = c.TryGetProperty("finishes", out var f) && f.ValueKind == JsonValueKind.Array
                        ? f.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                        : new List<string>();
                    card.Dispose();
                    cards++;

                    int? group = setGroups.TryGetValue(setCode, out int g) ? g : null;
                    if (tcg is { } t)
                    {
                        _products.TryAdd(t, new TcgProduct(t, GameType.MTG, group, setName, name, number, rarity, released.Length > 0 ? released : null));
                        foreach (var fin in finishes.Where(x => x != "etched"))
                            AddPrinting(t, fin == "nonfoil" ? "Normal" : "Foil");
                    }
                    if (etched is { } et)
                    {
                        _products.TryAdd(et, new TcgProduct(et, GameType.MTG, group, setName, name + " (Foil Etched)", number, rarity, released.Length > 0 ? released : null));
                        AddPrinting(et, "Foil");
                    }

                    if (cm is { } id && cmIds.TryGetValue(id, out int exp))
                    {
                        _cmDetails.TryAdd(id, (number, rarity));
                        if (tcg is { } t2)
                            _links.Add(new Link(id, t2, GameType.MTG, "", LinkConfidence.Exact, "scryfall"));
                        if (etched is { } et2)
                            _links.Add(new Link(id, et2, GameType.MTG, "Etched", LinkConfidence.Exact, "scryfall"));

                        if (!bySet.TryGetValue(exp, out var names))
                            bySet[exp] = names = new();
                        names[(setName, setCode)] = names.GetValueOrDefault((setName, setCode)) + 1;
                    }
                }

                foreach (var (exp, names) in bySet)
                {
                    var best = names.OrderByDescending(kv => kv.Value).First().Key;
                    _expansions[exp] = new Expansion(exp, GameType.MTG, best.Item1, best.Item2,
                        setGroups.TryGetValue(best.Item2, out int eg) ? eg : null);
                }
                _log($"Scryfall: {cards} MTG printings.");
            }
            finally
            {
                File.Delete(file);
            }
        }

        private static IEnumerable<JsonDocument> ScryfallCards(Stream stream, bool jsonLines)
        {
            if (jsonLines)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8);
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length > 0)
                        yield return JsonDocument.Parse(line);
                }
                yield break;
            }

            foreach (var el in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(stream).ToBlockingEnumerable())
                yield return JsonDocument.Parse(el.GetRawText());
        }

        private static string Rarity(string scryfall) =>
            scryfall.Length == 0 ? "" : char.ToUpperInvariant(scryfall[0]) + scryfall[1..];

        private async Task TcgdexAsync()
        {
            _log("TCGdex: downloading every Pokémon card...");
            string file = await DownloadToTempAsync(TcgdexArchive, "TCGdex download");
            try
            {
                var sets = new Dictionary<string, Dictionary<string, object?>>(StringComparer.Ordinal);
                var cards = new List<(string SetPath, string LocalId, Dictionary<string, object?> Card)>();
                int failed = 0;

                await using (var fs = File.OpenRead(file))
                await using (var gz = new GZipStream(fs, CompressionMode.Decompress))
                {
                    using var tar = new TarReader(gz);
                    TarEntry? entry;
                    while ((entry = await tar.GetNextEntryAsync()) != null)
                    {
                        if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || entry.DataStream == null)
                            continue;

                        var parts = entry.Name.Split('/');
                        if (parts.Length < 4 || parts[1] != "data" || !parts[^1].EndsWith(".ts", StringComparison.Ordinal))
                            continue;

                        string text;
                        using (var reader = new StreamReader(entry.DataStream, Encoding.UTF8))
                            text = await reader.ReadToEndAsync();

                        Dictionary<string, object?>? obj;
                        try
                        {
                            obj = TsLiteral.ParseDefaultObject(text);
                        }
                        catch (FormatException ex)
                        {
                            if (failed++ < 10)
                                _log($"TCGdex: couldn't read {entry.Name}: {ex.Message}");
                            continue;
                        }
                        if (obj == null)
                            continue;

                        if (parts.Length == 4)
                            sets[$"{parts[2]}/{parts[3][..^3]}"] = obj;
                        else if (parts.Length == 5)
                            cards.Add(($"{parts[2]}/{parts[3]}", parts[4][..^3], obj));
                    }
                }

                var cmIds = _cm[GameType.Pokemon].ToDictionary(p => p.Id, p => p.Expansion);
                var expansionNames = new Dictionary<int, Dictionary<string, int>>();
                int linked = 0;

                foreach (var (path, set) in sets)
                {
                    if (Get(set, "thirdParty", "cardmarket") is double cmExp && English(set) is { } setName)
                    {
                        int? tcgGroup = Get(set, "thirdParty", "tcgplayer") is double g ? (int)g : null;
                        string code = Get(set, "abbreviations", "official") as string ?? Get(set, "tcgOnline") as string ?? "";
                        _expansions[(int)cmExp] = new Expansion((int)cmExp, GameType.Pokemon, setName, code, tcgGroup);
                    }
                }

                foreach (var (setPath, localId, card) in cards)
                {
                    if (English(card) == null)
                        continue;
                    string setName = sets.TryGetValue(setPath, out var set) ? English(set) ?? "" : "";
                    string rarity = card.GetValueOrDefault("rarity") as string ?? "";
                    var cardIds = ThirdParty(card.GetValueOrDefault("thirdParty"));

                    foreach (var (label, cm, tcg) in Variants(card, cardIds))
                    {
                        if (cm is not { } c || !cmIds.TryGetValue(c, out int exp))
                            continue;
                        _cmDetails.TryAdd(c, (localId, rarity));
                        if (setName.Length > 0)
                        {
                            if (!expansionNames.TryGetValue(exp, out var names))
                                expansionNames[exp] = names = new();
                            names[setName] = names.GetValueOrDefault(setName) + 1;
                        }
                        if (tcg is { } t)
                        {
                            _links.Add(new Link(c, t, GameType.Pokemon, label, LinkConfidence.Exact, "tcgdex"));
                            linked++;
                        }
                    }
                }

                int dropped = 0;
                foreach (var byCm in _links.Where(l => l.Game == GameType.Pokemon && l.Source == "tcgdex").GroupBy(l => l.CardmarketId).ToList())
                {
                    if (!_cmDetails.TryGetValue(byCm.Key, out var details) || details.Number.Length == 0)
                        continue;
                    var products = byCm.Select(l => l.TcgplayerId).Distinct().Where(_products.ContainsKey).ToList();
                    if (products.Count < 2)
                        continue;
                    string own = NumberKey(details.Number);
                    var mine = products.Where(t => NumberKey(_products[t].Number) == own).ToHashSet();
                    var others = products.Where(t => !mine.Contains(t) && _products[t].Number.Length > 0).ToHashSet();
                    if (mine.Count == 0 || others.Count == 0)
                        continue;
                    dropped += _links.RemoveAll(l => l.CardmarketId == byCm.Key && others.Contains(l.TcgplayerId) && l.Source == "tcgdex");
                }
                if (dropped > 0)
                    _log($"TCGdex: dropped {dropped} links to TCGplayer cards with another card's number.");

                foreach (var (exp, names) in expansionNames)
                {
                    if (!_expansions.ContainsKey(exp))
                        _expansions[exp] = new Expansion(exp, GameType.Pokemon, names.OrderByDescending(kv => kv.Value).First().Key, "", null);
                }

                if (failed > 0)
                    _log($"TCGdex: {failed} file(s) couldn't be read.");
                _log($"TCGdex: {cards.Count} card files, {linked} Cardmarket↔TCGplayer variant links.");
                _sources["tcgdex"] = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            finally
            {
                File.Delete(file);
            }
        }

        private static object? Get(Dictionary<string, object?> obj, params string[] path)
        {
            object? cur = obj;
            foreach (var key in path)
            {
                if (cur is not Dictionary<string, object?> d || !d.TryGetValue(key, out cur))
                    return null;
            }
            return cur;
        }

        private static string? English(Dictionary<string, object?> obj) => obj.GetValueOrDefault("name") switch
        {
            Dictionary<string, object?> names => names.GetValueOrDefault("en") as string,
            string s => s,
            _ => null
        };

        private static (int? Cm, int? Tcg) ThirdParty(object? value)
        {
            if (value is not Dictionary<string, object?> d)
                return (null, null);
            return (d.GetValueOrDefault("cardmarket") is double c ? (int)c : null,
                    d.GetValueOrDefault("tcgplayer") is double t ? (int)t : null);
        }

        private static IEnumerable<(string Label, int? Cm, int? Tcg)> Variants(Dictionary<string, object?> card, (int? Cm, int? Tcg) cardIds)
        {
            switch (card.GetValueOrDefault("variants"))
            {
                case List<object?> list when list.Count > 0:
                    foreach (var v in list.OfType<Dictionary<string, object?>>())
                    {
                        var ids = ThirdParty(v.GetValueOrDefault("thirdParty"));
                        yield return (VariantLabel(v), ids.Cm ?? cardIds.Cm, ids.Tcg ?? cardIds.Tcg);
                    }
                    break;

                case Dictionary<string, object?> flags:
                    var on = flags.Where(kv => kv.Value is true).Select(kv => kv.Key).ToList();
                    if (on.Count == 0)
                        goto default;
                    foreach (var key in on)
                        yield return (VariantLabel(new Dictionary<string, object?> { ["type"] = key }), cardIds.Cm, cardIds.Tcg);
                    break;

                default:
                    if (cardIds.Cm != null)
                        yield return ("", cardIds.Cm, cardIds.Tcg);
                    break;
            }
        }

        internal static string VariantLabel(Dictionary<string, object?> v)
        {
            var parts = new List<string>();

            string type = v.GetValueOrDefault("type") as string ?? "";
            parts.Add(type switch
            {
                "normal" => "Normal",
                "holo" => "Holo",
                "reverse" => "Reverse Holo",
                "firstEdition" => "1st Edition",
                "wPromo" => "W Promo",
                "" => "Normal",
                _ => Title(type)
            });

            if (v.GetValueOrDefault("subtype") is string sub && sub.Length > 0)
                parts.Add(Title(sub));

            if (v.GetValueOrDefault("foil") is string foil && foil.Length > 0)
            {
                parts.Add(foil switch
                {
                    "pokeball" => "Poké Ball foil",
                    "masterball" => "Master Ball foil",
                    _ => Title(foil) + " foil"
                });
            }

            if (v.GetValueOrDefault("stamp") is List<object?> stamps)
            {
                foreach (var s in stamps.OfType<string>())
                    parts.Add(s == "1st-edition" ? "1st Edition" : Title(s) + " stamp");
            }

            if (v.GetValueOrDefault("size") is string size && size != "standard")
                parts.Add(Title(size));

            return string.Join(" · ", parts);
        }

        private static string Title(string s) =>
            string.Join(' ', s.Split('-', '_', ' ').Where(w => w.Length > 0)
                .Select(w => char.IsDigit(w[0]) ? w : char.ToUpperInvariant(w[0]) + w[1..]));

        private static DateTime? ParseDate(string? text) =>
            text != null && DateTime.TryParse(text.Length >= 10 ? text[..10] : text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        private static bool IsReprint(TcgGroup g) => g.Name.Contains("reprint", StringComparison.OrdinalIgnoreCase);

        private static string TcgCardName(string name)
        {
            int paren = name.IndexOf(" (", StringComparison.Ordinal);
            return TcgPlayerSource.Normalize(paren > 0 ? name[..paren] : name);
        }

        private void LinkYuGiOh(Dictionary<int, decimal> cmPrice)
        {
            _log("Linking Yu-Gi-Oh! Cardmarket and TCGplayer IDs...");

            var groups = _groups.Where(g => g.Game == GameType.YuGiOh).ToDictionary(g => g.GroupId);
            var byGroup = _products.Values
                .Where(p => p.Game == GameType.YuGiOh && p.GroupId is { } gid && groups.ContainsKey(gid))
                .GroupBy(p => p.GroupId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(p => p.ProductId).Select(p => (Product: p, Name: TcgCardName(p.Name))).ToList());
            var groupNames = byGroup.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => x.Name).ToHashSet(StringComparer.Ordinal));

            var nameToGroups = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            foreach (var (gid, names) in groupNames)
            {
                foreach (var n in names)
                {
                    if (!nameToGroups.TryGetValue(n, out var set))
                        nameToGroups[n] = set = new HashSet<int>();
                    set.Add(gid);
                }
            }
            var byPrefix = nameToGroups.Keys.GroupBy(n => n.Length >= 3 ? n[..3] : n).ToDictionary(g => g.Key, g => g.ToList());

            var resolved = new Dictionary<string, string>(StringComparer.Ordinal);
            string Resolve(string n)
            {
                if (nameToGroups.ContainsKey(n))
                    return n;
                if (resolved.TryGetValue(n, out var r))
                    return r;
                var pool = byPrefix.GetValueOrDefault(n.Length >= 3 ? n[..3] : n) ?? new List<string>();
                var best = pool.Where(m => Math.Abs(m.Length - n.Length) <= 6)
                    .Select(m => (Score: TcgPlayerSource.Similarity(n, m), Name: m))
                    .OrderByDescending(x => x.Score).Take(2).ToList();
                return resolved[n] = best.Count > 0 && best[0].Score >= 0.8 && (best.Count == 1 || best[1].Score < best[0].Score)
                    ? best[0].Name
                    : n;
            }

            decimal TcgPrice(TcgProduct p) => _tcgPrice.GetValueOrDefault(p.ProductId);
            decimal CmPrice(CmProduct p) => cmPrice.GetValueOrDefault(p.Id);

            var counts = new Dictionary<LinkConfidence, int>();
            int unaligned = 0, ambiguous = 0;

            foreach (var exp in _cm[GameType.YuGiOh].GroupBy(p => p.Expansion))
            {
                var cards = exp.Select(p => (Product: p, Name: Resolve(TcgPlayerSource.Normalize(p.Name)))).ToList();
                var names = cards.Select(c => c.Name).Distinct().ToList();

                var votes = new Dictionary<int, int>();
                foreach (var n in names)
                    foreach (var g in nameToGroups.GetValueOrDefault(n) ?? new HashSet<int>())
                        votes[g] = votes.GetValueOrDefault(g) + 1;

                var candidates = votes.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Take(8)
                    .Where(kv =>
                    {
                        double precision = (double)kv.Value / groupNames[kv.Key].Count;
                        double recall = (double)kv.Value / names.Count;
                        return (precision >= 0.5 && kv.Value >= Math.Min(3, names.Count))
                               || (recall >= 0.99 && groupNames[kv.Key].Count <= 40);
                    })
                    .Select(kv => kv.Key)
                    .ToList();
                if (candidates.Count == 0)
                {
                    unaligned++;
                    continue;
                }

                var main = candidates.Where(g => !IsReprint(groups[g])).ToList();
                if (main.Count == 0)
                    main = candidates;

                var coverage = main.ToDictionary(g => g, g => names.Count(n => Find(g, n).Count > 0));
                int bestCoverage = coverage.Values.Max();
                var top = main.Where(g => coverage[g] >= bestCoverage * 0.9).Select(g => groups[g]).ToList();
                int expSize = names.Count;
                double SizeRatio(int g) => (double)Math.Max(expSize, groupNames[g].Count) / Math.Max(1, Math.Min(expSize, groupNames[g].Count));
                double bestRatio = top.Min(g => SizeRatio(g.GroupId));
                if (expSize >= 20)
                    top = top.Where(g => SizeRatio(g.GroupId) <= bestRatio * 1.3).ToList();
                DateTime? firstAdded = exp.Select(p => ParseDate(p.DateAdded)).Where(d => d != null).Min();
                var primary = firstAdded is { } added && added > new DateTime(2007, 6, 1)
                    ? top.OrderBy(g => Math.Abs(((ParseDate(g.PublishedOn) ?? DateTime.MaxValue) - added).TotalDays)).First()
                    : top.OrderBy(g => ParseDate(g.PublishedOn) ?? DateTime.MaxValue).First();
                _expansions[exp.Key] = new Expansion(exp.Key, GameType.YuGiOh, primary.Name, primary.Abbreviation, primary.GroupId);

                List<TcgProduct> Find(int gid, string name)
                {
                    var products = byGroup[gid];
                    var hits = products.Where(x => x.Name == name).Select(x => x.Product).ToList();
                    if (hits.Count > 0)
                        return hits;
                    var best = groupNames[gid]
                        .Select(m => (Score: TcgPlayerSource.Similarity(name, m), Name: m))
                        .OrderByDescending(x => x.Score).Take(2).ToList();
                    if (best.Count > 0 && best[0].Score >= 0.75 && (best.Count == 1 || best[1].Score < best[0].Score))
                        return products.Where(x => x.Name == best[0].Name).Select(x => x.Product).ToList();
                    return new List<TcgProduct>();
                }

                foreach (var sameName in cards.GroupBy(c => c.Name))
                {
                    var cm = sameName.Select(c => c.Product).ToList();

                    var slots = main.SelectMany(g => Find(g, sameName.Key)).Select(p => new List<TcgProduct> { p }).ToList();
                    foreach (var g in candidates.Except(main))
                    {
                        foreach (var p in Find(g, sameName.Key))
                        {
                            var same = slots.Where(s => s[0].Number.Equals(p.Number, StringComparison.OrdinalIgnoreCase) && s[0].Rarity == p.Rarity).ToList();
                            if (same.Count == 1)
                                same[0].Add(p);
                        }
                    }
                    if (slots.Count == 0)
                        continue;

                    if (cm.Count < slots.Count)
                    {
                        var inPrimary = slots.Where(s => s[0].GroupId == primary.GroupId).ToList();
                        if (inPrimary.Count > 0 && inPrimary.Count <= cm.Count)
                            slots = inPrimary;
                    }

                    var pairs = new List<(CmProduct Cm, List<TcgProduct> Slot)>();
                    LinkConfidence confidence;

                    if (cm.Count == 1 && slots.Count == 1)
                    {
                        confidence = LinkConfidence.Unique;
                        pairs.Add((cm[0], slots[0]));
                    }
                    else if (cm.Count == slots.Count)
                    {
                        confidence = LinkConfidence.Version;
                        var buckets = slots.GroupBy(s => s[0].Rarity)
                            .Select(b => b.ToList())
                            .OrderBy(b => b.Average(s => TcgPrice(s[0])))
                            .ToList();
                        var cmByPrice = cm.OrderBy(CmPrice).ThenBy(p => p.Id).ToList();
                        int i = 0;
                        foreach (var bucket in buckets)
                        {
                            var chunk = cmByPrice.Skip(i).Take(bucket.Count).OrderBy(p => p.Id).ToList();
                            i += bucket.Count;
                            pairs.AddRange(chunk.Zip(bucket.OrderBy(s => s[0].ProductId)));
                        }
                    }
                    else if (slots.Count == 1)
                    {
                        confidence = LinkConfidence.Shared;
                        pairs.AddRange(cm.Select(p => (p, slots[0])));
                    }
                    else
                    {
                        ambiguous += cm.Count;
                        continue;
                    }

                    foreach (var (c, slot) in pairs)
                    {
                        foreach (var t in slot)
                            _links.Add(new Link(c.Id, t.ProductId, GameType.YuGiOh, "", confidence, "derived"));
                        counts[confidence] = counts.GetValueOrDefault(confidence) + 1;
                    }
                }
            }

            _log($"Yu-Gi-Oh!: linked {counts.Values.Sum()} of {_cm[GameType.YuGiOh].Count} Cardmarket products " +
                 $"({string.Join(", ", counts.OrderBy(kv => kv.Key).Select(kv => $"{kv.Value} {kv.Key}"))}); " +
                 $"{ambiguous} left unlinked as ambiguous, {unaligned} expansions with no matching TCGplayer set.");
        }

        private void YuGiOhFullNames()
        {
            var cmNames = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var p in _cm[GameType.YuGiOh])
                cmNames.TryAdd(TcgPlayerSource.Normalize(p.Name), p.Name);

            foreach (var p in _products.Values.Where(p => p.Game == GameType.YuGiOh))
            {
                int paren = p.Name.IndexOf(" (", StringComparison.Ordinal);
                string name = paren > 0 ? p.Name[..paren] : p.Name;
                string expanded = AbbreviatedBlack.Replace(name, "Black");
                if (expanded != name && cmNames.TryGetValue(TcgPlayerSource.Normalize(expanded), out var full))
                    _fullNames[p.ProductId] = full;
            }
            _log($"Yu-Gi-Oh!: full names for {_fullNames.Count} TCGplayer cards with abbreviated names.");
        }

        private static readonly System.Text.RegularExpressions.Regex AbbreviatedBlack = new(@"(?<![\w.])B\.(?=\s)", System.Text.RegularExpressions.RegexOptions.Compiled);

        private async Task YuGiOhReleaseDatesAsync()
        {
            var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var byCode = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var doc = JsonDocument.Parse(await GetStringAsync(YgoProDeckSets, "YGOPRODeck set list"));
                foreach (var set in doc.RootElement.EnumerateArray())
                {
                    string name = set.TryGetProperty("set_name", out var n) ? n.GetString() ?? "" : "";
                    string code = set.TryGetProperty("set_code", out var c) ? c.GetString() ?? "" : "";
                    string date = set.TryGetProperty("tcg_date", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : "";
                    if (ParseDate(date) == null)
                        continue;
                    byName.TryAdd(name, date);
                    if (code.Length > 0)
                    {
                        if (!byCode.TryGetValue(code, out var dates))
                            byCode[code] = dates = new();
                        dates.Add(date);
                    }
                }
            }
            catch (Exception ex)
            {
                _log($"YGOPRODeck: couldn't download set release dates ({ex.Message}) - using TCGplayer's.");
                return;
            }

            var groups = _groups.Where(g => g.Game == GameType.YuGiOh).ToList();
            var sharedCodes = groups.GroupBy(g => g.Abbreviation, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            string? DateFor(TcgGroup g)
            {
                string plain = g.Name.StartsWith("The ", StringComparison.Ordinal) ? g.Name[4..] : g.Name;
                if (byName.TryGetValue(g.Name, out var d) || byName.TryGetValue(plain, out d))
                    return d;
                return !sharedCodes.Contains(g.Abbreviation) && byCode.TryGetValue(g.Abbreviation, out var dates) && dates.Count == 1 ? dates[0] : null;
            }

            var fixedDates = new Dictionary<int, string>();
            foreach (var g in groups.Where(g => !IsReprint(g)))
                if (DateFor(g) is { } date && ParseDate(g.PublishedOn) is { } old && Math.Abs((old - ParseDate(date)!.Value).TotalDays) > 30)
                    fixedDates[g.GroupId] = date;

            for (int i = 0; i < _groups.Count; i++)
                if (fixedDates.TryGetValue(_groups[i].GroupId, out var date))
                    _groups[i] = _groups[i] with { PublishedOn = date };
            foreach (var p in _products.Values.ToList())
                if (p.GroupId is { } gid && fixedDates.TryGetValue(gid, out var date))
                    _products[p.ProductId] = p with { ReleaseDate = date };

            _log($"YGOPRODeck: release dates for {fixedDates.Count} Yu-Gi-Oh! sets where TCGplayer's differ by over a month " +
                 $"({string.Join("; ", groups.Where(g => fixedDates.ContainsKey(g.GroupId)).Select(g => $"{g.Name} {fixedDates[g.GroupId]}"))}).");
        }

        private void LinkYuGiOhByCode()
        {
            var yugioh = _links.Where(l => l.Game == GameType.YuGiOh).ToList();
            var linkedCm = yugioh.Select(l => l.CardmarketId).ToHashSet();
            var linkedTcg = yugioh.Select(l => l.TcgplayerId).ToHashSet();
            var reprints = _groups.Where(g => g.Game == GameType.YuGiOh && g.Name.Contains("Reprint", StringComparison.OrdinalIgnoreCase))
                .Select(g => g.GroupId).ToHashSet();

            var cmByCode = _cm[GameType.YuGiOh]
                .Where(p => !linkedCm.Contains(p.Id) && _cmDetails.TryGetValue(p.Id, out var d)
                            && d.Number.Length > 0 && !d.Number.Contains(" / ", StringComparison.Ordinal))
                .GroupBy(p => _cmDetails[p.Id].Number.ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.ToList());
            var tcgByCode = _products.Values
                .Where(t => t.Game == GameType.YuGiOh && t.Number.Length > 0 && !linkedTcg.Contains(t.ProductId)
                            && !(t.GroupId is { } g && reprints.Contains(g)))
                .GroupBy(t => t.Number.ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.ToList());

            static string RarityKey(string r) => new string(r.Where(char.IsLetter).ToArray()).ToLowerInvariant();

            int linked = 0, rarityDiffers = 0;
            foreach (var (code, cms) in cmByCode)
            {
                if (!tcgByCode.TryGetValue(code, out var tcgs) || tcgs.Count != 1)
                    continue;
                var tcg = tcgs[0];
                if (cms.Count > 1 && cms.Any(p => !_expansions.TryGetValue(p.Expansion, out var e) || e.TcgGroupId != tcg.GroupId))
                    continue;
                if (cms.Any(p => _cmDetails[p.Id].Rarity is { Length: > 0 } r && tcg.Rarity.Length > 0 && RarityKey(r) != RarityKey(tcg.Rarity)))
                {
                    rarityDiffers++;
                    continue;
                }
                var ordered = cms.OrderBy(p => p.Expansion).ThenBy(p => p.Id).ToList();
                for (int i = 0; i < ordered.Count; i++)
                    _links.Add(new Link(ordered[i].Id, tcg.ProductId, GameType.YuGiOh, "", i == 0 ? LinkConfidence.Unique : LinkConfidence.Shared, "code"));
                linked += ordered.Count;
            }
            _log($"Yu-Gi-Oh!: linked {linked} more cards by set code (names differ between the sites, e.g. renamed cards); {rarityDiffers} skipped because the rarities differ.");
        }

        private async Task YuGiOhSetCodesAsync()
        {
            _log("YGOPRODeck: downloading Yu-Gi-Oh! set codes...");
            var codes = new Dictionary<string, List<(string Code, string Rarity)>>(StringComparer.Ordinal);
            try
            {
                using var doc = JsonDocument.Parse(await GetStringAsync(YgoProDeck, "YGOPRODeck card list"));
                foreach (var card in doc.RootElement.GetProperty("data").EnumerateArray())
                {
                    if (!card.TryGetProperty("card_sets", out var sets) || sets.ValueKind != JsonValueKind.Array)
                        continue;
                    string name = TcgPlayerSource.Normalize(card.GetProperty("name").GetString() ?? "");
                    if (!codes.TryGetValue(name, out var list))
                        codes[name] = list = new();
                    foreach (var set in sets.EnumerateArray())
                    {
                        string code = set.TryGetProperty("set_code", out var c) ? c.GetString() ?? "" : "";
                        string rarity = set.TryGetProperty("set_rarity", out var r) ? r.GetString() ?? "" : "";
                        if (code.Length > 0 && !list.Any(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase) && x.Rarity == rarity))
                            list.Add((code.ToUpperInvariant(), rarity));
                    }
                }
                _sources["ygoprodeck"] = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                _log($"YGOPRODeck: couldn't download set codes ({ex.Message}) - unlinked Yu-Gi-Oh! cards will have none.");
                return;
            }

            var linkedCodes = _links.Where(l => l.Game == GameType.YuGiOh)
                .GroupBy(l => l.CardmarketId)
                .ToDictionary(g => g.Key, g => g.Select(l => _products.TryGetValue(l.TcgplayerId, out var p) ? p.Number.ToUpperInvariant() : "").ToList());

            int single = 0, several = 0;
            foreach (var exp in _cm[GameType.YuGiOh].GroupBy(p => p.Expansion))
            {
                if (!_expansions.TryGetValue(exp.Key, out var e) || e.Code.Length == 0)
                    continue;
                string prefix = e.Code.ToUpperInvariant();

                foreach (var sameName in exp.GroupBy(p => TcgPlayerSource.Normalize(p.Name)))
                {
                    var unlinked = sameName.Where(p => !linkedCodes.ContainsKey(p.Id)).ToList();
                    if (unlinked.Count == 0)
                        continue;
                    var taken = sameName.Where(p => linkedCodes.ContainsKey(p.Id)).SelectMany(p => linkedCodes[p.Id]).ToHashSet();
                    var all = codes.GetValueOrDefault(sameName.Key) ?? new List<(string Code, string Rarity)>();

                    var regional = _earlySets.TryGetValue(exp.Key, out var early) && early.Order != null
                        ? OrderedRegionalCodes(early.Order, early.Prefix, sameName.ToList(), unlinked, linkedCodes, all)
                        : RegionalCodes(prefix, sameName.ToList(), unlinked, linkedCodes, all);
                    if (regional != null)
                    {
                        foreach (var (p, code, codeRarity) in regional)
                            _cmDetails[p.Id] = (code, codeRarity);
                        single += regional.Count;
                        continue;
                    }
                    if (all.Count == 0)
                        continue;

                    var free = all.Where(x => TcgPlayerSource.SplitYuGiOhCode(x.Code).Prefix == prefix && !taken.Contains(x.Code)).ToList();
                    if (free.Count == 0)
                        continue;

                    string number = string.Join(" / ", free.Select(x => x.Code).Distinct());
                    string rarity = string.Join(" / ", free.Select(x => x.Rarity).Distinct());
                    foreach (var p in unlinked)
                        _cmDetails[p.Id] = (number, rarity);
                    if (unlinked.Count == 1 && free.Select(x => x.Code).Distinct().Count() == 1) single++;
                    else several += unlinked.Count;
                }
            }
            _log($"YGOPRODeck: set codes for {single} unlinked Yu-Gi-Oh! cards, and possible codes for {several} more.");
        }

        private static string[]? FitOrder(string[] order, int count) =>
            count == order.Length ? order
            : count == order.Length - 1 && order.Contains("E") ? order.Where(r => r != "E").ToArray()
            : null;

        private static List<(CmProduct Product, string Code, string Rarity)>? OrderedRegionalCodes(string[] order, string prefix,
            List<CmProduct> listings, List<CmProduct> unlinked, Dictionary<int, List<string>> linkedCodes, List<(string Code, string Rarity)> all)
        {
            if (FitOrder(order, listings.Count) is not { } fitted || prefix.Length == 0)
                return null;
            order = fitted;
            var sorted = listings.OrderBy(p => p.Id).ToList();
            var eu = new System.Text.RegularExpressions.Regex($"^{System.Text.RegularExpressions.Regex.Escape(prefix)}-E\\d+$");
            var european = all.Where(x => eu.IsMatch(x.Code)).GroupBy(x => x.Code).Select(g => g.First()).ToList();
            int naAt = Array.IndexOf(order, "NA");
            string? naCode = naAt >= 0 && linkedCodes.TryGetValue(sorted[naAt].Id, out var c) ? c.FirstOrDefault() : null;

            var result = new List<(CmProduct, string, string)>();
            for (int i = 0; i < order.Length; i++)
            {
                if (!unlinked.Contains(sorted[i]))
                    continue;
                switch (order[i])
                {
                    case "X":
                        break;
                    case "E" when european.Count == 1:
                        result.Add((sorted[i], european[0].Code, european[0].Rarity));
                        break;
                    case "A" when naCode != null && System.Text.RegularExpressions.Regex.Match(naCode, @"-(\d+)$") is { Success: true } m:
                        result.Add((sorted[i], $"{prefix}-A{m.Groups[1].Value}", all.FirstOrDefault(x => x.Code == naCode).Rarity ?? ""));
                        break;
                    default:
                        return null;
                }
            }
            return result;
        }

        private static List<(CmProduct Product, string Code, string Rarity)>? RegionalCodes(string prefix, List<CmProduct> listings,
            List<CmProduct> unlinked, Dictionary<int, List<string>> linkedCodes, List<(string Code, string Rarity)> all)
        {
            var na = new System.Text.RegularExpressions.Regex($"^{System.Text.RegularExpressions.Regex.Escape(prefix)}-(\\d+)$");
            var en = new System.Text.RegularExpressions.Regex($"^{System.Text.RegularExpressions.Regex.Escape(prefix)}-EN\\d+$");
            var eu = new System.Text.RegularExpressions.Regex($"^{System.Text.RegularExpressions.Regex.Escape(prefix)}-E\\d+$");

            var original = listings.Where(p => linkedCodes.TryGetValue(p.Id, out var c) && c.Any(na.IsMatch)).ToList();
            var worldwide = listings.Where(p => linkedCodes.TryGetValue(p.Id, out var c) && c.Any(en.IsMatch)).ToList();
            if (original.Count != 1 || worldwide.Count != 1 || original[0].Id >= worldwide[0].Id)
                return null;
            if (unlinked.Any(p => p.Id <= original[0].Id || p.Id >= worldwide[0].Id))
                return null;

            string naCode = linkedCodes[original[0].Id].First(na.IsMatch);
            var european = all.Where(x => eu.IsMatch(x.Code)).GroupBy(x => x.Code).Select(g => g.First()).ToList();
            if (european.Count > 1 || (unlinked.Count != european.Count && unlinked.Count != european.Count + 1))
                return null;

            string naRarity = all.FirstOrDefault(x => x.Code == naCode).Rarity ?? "";
            var codes = european.Select(x => (x.Code, x.Rarity)).ToList();
            if (unlinked.Count > european.Count)
                codes.Add(($"{prefix}-A{na.Match(naCode).Groups[1].Value}", naRarity));
            return unlinked.OrderBy(p => p.Id).Zip(codes, (p, c) => (p, c.Item1, c.Item2)).ToList();
        }

        private static readonly Dictionary<string, string[]> EarlyOrders = new(StringComparer.Ordinal)
        {
            ["Legend of Blue Eyes White Dragon"] = ["NA", "E", "A", "EN"],
            ["Metal Raiders"] = ["NA", "E", "EN"],
            ["Labyrinth of Nightmare"] = ["E", "NA", "EN"],
            ["Magic Ruler"] = ["E", "NA"],
            ["Pharaoh's Servant"] = ["NA", "EN", "E"],
            ["Dark Crisis"] = ["NA", "EN"],
            ["Invasion of Chaos"] = ["NA", "EN"],
            ["Legacy of Darkness"] = ["NA", "EN"],
            ["Spell Ruler"] = ["EN", "NA", "X"],
        };

        private static readonly Dictionary<string, string> WorldwideNames = new(StringComparer.Ordinal)
        {
            ["Magic Ruler"] = "Spell Ruler (Worldwide English)",
        };

        private readonly Dictionary<int, (string[]? Order, string Prefix)> _earlySets = new();

        private static readonly Dictionary<int, string> ExpansionSets = new()
        {
            [1250] = "Spell Ruler",
        };

        private void LinkWorldwideEnglish()
        {
            var groups = _groups.Where(g => g.Game == GameType.YuGiOh).ToList();
            foreach (var (id, name) in ExpansionSets)
                if (_expansions.TryGetValue(id, out var fixedExp) && groups.FirstOrDefault(g => g.Name == name) is { } fixedGroup)
                    _expansions[id] = fixedExp with { Name = fixedGroup.Name, Code = fixedGroup.Abbreviation, TcgGroupId = fixedGroup.GroupId };
            var linksByCm = _links.Where(l => l.Game == GameType.YuGiOh).ToLookup(l => l.CardmarketId);
            var redo = new HashSet<int>();
            string Key(TcgProduct p) => _fullNames.TryGetValue(p.ProductId, out var full) ? TcgPlayerSource.Normalize(full) : TcgCardName(p.Name);
            var byGroup = _products.Values.Where(p => p.Game == GameType.YuGiOh && p.GroupId != null)
                .GroupBy(p => p.GroupId!.Value)
                .ToDictionary(g => g.Key, g => g.ToLookup(Key, StringComparer.Ordinal));

            int linked = 0;
            var baseExpansion = new Dictionary<int, int>();
            var englishGroups = new Dictionary<int, (int Na, int? Ww)>();
            foreach (var exp in _cm[GameType.YuGiOh].GroupBy(p => p.Expansion).OrderBy(g => g.Key))
            {
                if (!_expansions.TryGetValue(exp.Key, out var e) || e.TcgGroupId is not { } matchedId)
                    continue;
                string plain = groups.First(g => g.GroupId == matchedId).Name.Replace(" (Worldwide English)", "", StringComparison.Ordinal);
                if (plain.StartsWith("The ", StringComparison.Ordinal))
                    plain = plain[4..];
                var na = groups.FirstOrDefault(g => g.Name == plain) ?? groups.FirstOrDefault(g => g.Name == "The " + plain);
                string wwName = WorldwideNames.GetValueOrDefault(plain, plain + " (Worldwide English)");
                var ww = groups.FirstOrDefault(g => g.Name == wwName);
                if (na == null || ww == null || !byGroup.TryGetValue(na.GroupId, out var baseCards) || !byGroup.TryGetValue(ww.GroupId, out var wwCards))
                    continue;
                if (baseExpansion.TryGetValue(na.GroupId, out int own) && own < exp.Key)
                    continue;
                baseExpansion[na.GroupId] = exp.Key;
                string[]? order = EarlyOrders.GetValueOrDefault(plain);
                englishGroups[exp.Key] = (na.GroupId, order == null || order.Contains("EN") ? ww.GroupId : null);
                string prefix = baseCards.SelectMany(c => c).Select(p => p.Number.ToUpperInvariant())
                    .Select(n => System.Text.RegularExpressions.Regex.Match(n, @"^([A-Z0-9]+)-\d+$"))
                    .FirstOrDefault(m => m.Success)?.Groups[1].Value ?? "";
                _earlySets[exp.Key] = (order, prefix);
                if (matchedId != na.GroupId)
                    _expansions[exp.Key] = e with { Name = na.Name, Code = na.Abbreviation, TcgGroupId = na.GroupId };

                foreach (var card in exp.GroupBy(p => TcgPlayerSource.Normalize(p.Name)))
                {
                    var listings = card.OrderBy(p => p.Id).ToList();
                    if (listings.Count < 2)
                        continue;
                    DateTime? first = ParseDate(listings[0].DateAdded);
                    if (first == null || listings.Skip(1).Any(p => !(ParseDate(p.DateAdded) > first)))
                        continue;
                    var naProducts = baseCards[card.Key].ToList();
                    var wwProducts = wwCards[card.Key].ToList();
                    if (naProducts.Count != 1 || wwProducts.Count != 1)
                        continue;
                    string[]? cardOrder = order == null ? null : FitOrder(order, listings.Count);
                    if (order != null && cardOrder == null)
                        continue;
                    int naAt = cardOrder == null ? 0 : Array.IndexOf(cardOrder, "NA");
                    int wwAt = cardOrder == null ? listings.Count - 1 : Array.IndexOf(cardOrder, "EN");

                    var existing = listings.SelectMany(p => linksByCm[p.Id]).ToList();
                    bool fallback = cardOrder != null
                        || (existing.Count > 0 && existing.All(l => l.Confidence is LinkConfidence.Shared or LinkConfidence.Version));
                    if (fallback)
                        redo.UnionWith(listings.Select(p => p.Id));
                    if (naAt >= 0 && (fallback || !linksByCm[listings[naAt].Id].Any()))
                    {
                        _links.Add(new Link(listings[naAt].Id, naProducts[0].ProductId, GameType.YuGiOh, "", LinkConfidence.Unique, "derived"));
                        linked++;
                    }
                    if (wwAt >= 0 && (fallback || !linksByCm[listings[wwAt].Id].Any()))
                    {
                        _links.Add(new Link(listings[wwAt].Id, wwProducts[0].ProductId, GameType.YuGiOh, "", LinkConfidence.Unique, "derived"));
                        linked++;
                    }
                }
            }
            var added = _links.Skip(_links.Count - linked).ToHashSet();
            var checkedSets = _earlySets.Where(x => x.Value.Order != null).Select(x => x.Key).ToHashSet();
            var expansionOf = _cm[GameType.YuGiOh].ToDictionary(p => p.Id, p => p.Expansion);
            int replaced = _links.RemoveAll(l => !added.Contains(l) && redo.Contains(l.CardmarketId)
                && (l.Confidence is LinkConfidence.Shared or LinkConfidence.Version || checkedSets.Contains(expansionOf[l.CardmarketId])));

            var english = englishGroups.SelectMany(x => new[] { (x.Value.Na, x.Key), (x.Value.Ww ?? 0, x.Key) })
                .Where(x => x.Item1 != 0)
                .GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.First().Key);
            int foreign = _links.RemoveAll(l => l.Game == GameType.YuGiOh
                && _products.TryGetValue(l.TcgplayerId, out var t) && t.GroupId is { } gid
                && english.TryGetValue(gid, out int ownExpansion)
                && expansionOf.TryGetValue(l.CardmarketId, out int x) && x != ownExpansion);
            var newest = new DateTime(2008, 1, 1);
            foreach (var copy in _cm[GameType.YuGiOh].GroupBy(p => p.Expansion))
            {
                if (baseExpansion.ContainsValue(copy.Key) || !_expansions.TryGetValue(copy.Key, out var ce)
                    || ce.TcgGroupId is not { } cg || !english.ContainsKey(cg)
                    || copy.Any(p => !(ParseDate(p.DateAdded) >= newest)))
                    continue;
                var ownName = _expansions[english[cg]].Name;
                _expansions[copy.Key] = ce with { Name = ownName + " (other language)", Code = "", TcgGroupId = null };
            }
            _log($"Yu-Gi-Oh!: linked {linked} North American and Worldwide English prints of early sets, replacing {replaced} links; " +
                 $"dropped {foreign} links from other-language copies of those sets.");
        }

        private void ApplyVerified(IReadOnlyList<VerifiedLink> verified)
        {
            int applied = 0, unchanged = 0, dropped = 0;
            foreach (var v in verified)
            {
                if (!_products.ContainsKey(v.TcgplayerId) || !_cm.TryGetValue(v.Game, out var cms) || cms.All(p => p.Id != v.CardmarketId))
                {
                    _log($"Verified link {v.Game} Cardmarket {v.CardmarketId} -> TCGplayer {v.TcgplayerId}: one of them no longer exists, skipped.");
                    continue;
                }

                var mine = _links.Where(l => l.Game == v.Game && l.CardmarketId == v.CardmarketId).ToList();
                if (mine.Count > 0 && mine.All(l => l.TcgplayerId == v.TcgplayerId))
                {
                    unchanged++;
                    continue;
                }

                dropped += _links.RemoveAll(l => l.Game == v.Game && l.TcgplayerId == v.TcgplayerId
                                                 && l.CardmarketId != v.CardmarketId && l.Confidence == LinkConfidence.Version);
                _links.RemoveAll(l => l.Game == v.Game && l.CardmarketId == v.CardmarketId);
                var variants = mine.Select(l => l.Variant).Distinct().DefaultIfEmpty("");
                foreach (var variant in variants)
                    _links.Add(new Link(v.CardmarketId, v.TcgplayerId, v.Game, variant, LinkConfidence.Exact, "verified"));
                var tcg = _products[v.TcgplayerId];
                (string Number, string Rarity) known = _cmDetails.TryGetValue(v.CardmarketId, out var had) ? had : ("", "");
                if (v.Game == GameType.Pokemon || known.Number.Length == 0)
                    _cmDetails[v.CardmarketId] = (tcg.Number.Split('/')[0], tcg.Rarity.Length > 0 ? tcg.Rarity : known.Rarity);
                applied++;
            }
            if (verified.Count > 0)
                _log($"Verified links: {applied} applied, {unchanged} already right, {dropped} guessed links to those TCGplayer cards dropped.");
        }

        private void DropLinksBeforeRelease()
        {
            var added = _cm[GameType.YuGiOh].ToDictionary(p => p.Id, p => ParseDate(p.DateAdded));
            var recent = DateTime.UtcNow.AddDays(-7);
            var published = _groups.Where(g => g.Game == GameType.YuGiOh && !IsReprint(g))
                .ToDictionary(g => g.GroupId, g => ParseDate(g.PublishedOn) is { } d && d < recent ? d : (DateTime?)null);
            var placeholder = new DateTime(2007, 1, 1);
            bool TooEarly(Link l) =>
                l.Game == GameType.YuGiOh
                && added.GetValueOrDefault(l.CardmarketId) is { } listed && listed > placeholder
                && _products.TryGetValue(l.TcgplayerId, out var t) && t.GroupId is { } gid
                && published.GetValueOrDefault(gid) is { } released && released > listed.AddDays(365);
            var dropped = _links.Where(TooEarly).ToList();
            _links.RemoveAll(TooEarly);
            var bySet = dropped.GroupBy(l => _products[l.TcgplayerId].SetName).OrderByDescending(g => g.Count()).Take(8);
            _log($"Yu-Gi-Oh!: dropped {dropped.Count} links to sets released long after the Cardmarket listing " +
                 $"({string.Join(", ", bySet.Select(g => $"{g.Key} {g.Count()}"))}).");
        }

        private static readonly System.Text.RegularExpressions.Regex HtmlTag = new("<[^>]*>", System.Text.RegularExpressions.RegexOptions.Compiled);
        private static readonly System.Text.RegularExpressions.Regex AbilityName = new(
            @"(?:Ability|Pok[ée]-?(?:POWER|BODY|Power|Body)|Pok[ée]mon Power|Ancient Trait)\s*[—–-]\s*([^\r\n]+)",
            System.Text.RegularExpressions.RegexOptions.Compiled);
        private static readonly System.Text.RegularExpressions.Regex AttackName = new(
            @"^\s*(?:\[[^\]]*\])?\s*(.+?)\s*(?:\([^)]*\))?\s*$", System.Text.RegularExpressions.RegexOptions.Compiled);

        internal static IEnumerable<string> PokemonMoves(string field, string html)
        {
            string text = System.Net.WebUtility.HtmlDecode(HtmlTag.Replace(html, ""));
            if (field == "CardText")
            {
                foreach (System.Text.RegularExpressions.Match m in AbilityName.Matches(text))
                    yield return TcgPlayerSource.Normalize(m.Groups[1].Value);
                yield break;
            }

            string first = text.Split('\n')[0];
            var a = AttackName.Match(first);
            if (a.Success && a.Groups[1].Value.Length > 0)
                yield return TcgPlayerSource.Normalize(a.Groups[1].Value);
        }

        private static (string Name, HashSet<string> Moves) CardmarketPokemonName(string name)
        {
            int bracket = name.IndexOf(" [", StringComparison.Ordinal);
            var moves = new HashSet<string>(StringComparer.Ordinal);
            if (bracket < 0)
                return (TcgPlayerSource.Normalize(TcgPlayerSource.CleanPokemonName(name)), moves);
            foreach (var m in name[(bracket + 2)..].TrimEnd(']').Split('|'))
            {
                string n = TcgPlayerSource.Normalize(m);
                if (n.Length > 0)
                    moves.Add(n);
            }
            return (TcgPlayerSource.Normalize(TcgPlayerSource.CleanPokemonName(name[..bracket])), moves);
        }

        private static string TcgPokemonName(string name)
        {
            foreach (var sep in new[] { " - ", " (" })
            {
                int i = name.IndexOf(sep, StringComparison.Ordinal);
                if (i > 0)
                    name = name[..i];
            }
            return TcgPlayerSource.Normalize(TcgPlayerSource.CleanPokemonName(name));
        }

        private void LinkPokemonLeftovers()
        {
            var linkedCm = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.CardmarketId).ToHashSet();
            var linkedTcg = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.TcgplayerId).ToHashSet();
            var byGroup = _products.Values
                .Where(p => p.Game == GameType.Pokemon && p.GroupId != null && !linkedTcg.Contains(p.ProductId))
                .GroupBy(p => p.GroupId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(p => p.ProductId).ToList());

            var counts = new Dictionary<LinkConfidence, int>();
            foreach (var exp in _cm[GameType.Pokemon].Where(p => !linkedCm.Contains(p.Id)).GroupBy(p => p.Expansion))
            {
                if (!_expansions.TryGetValue(exp.Key, out var e) || e.TcgGroupId is not { } gid || !byGroup.TryGetValue(gid, out var tcg))
                    continue;

                var cmCards = exp.Select(p => (Product: p, Parsed: CardmarketPokemonName(p.Name))).ToList();
                var tcgCards = tcg.Select(p => (Product: p, Name: TcgPokemonName(p.Name), Moves: _tcgMoves.GetValueOrDefault(p.ProductId) ?? new HashSet<string>())).ToList();

                foreach (var cluster in cmCards.GroupBy(c => (c.Parsed.Name, Moves: string.Join("|", c.Parsed.Moves.Order(StringComparer.Ordinal)))))
                {
                    var moves = cluster.First().Parsed.Moves;
                    var cands = tcgCards
                        .Where(t => t.Name == cluster.Key.Name && (moves.Count == 0 || moves.IsSubsetOf(t.Moves)))
                        .Select(t => t.Product)
                        .ToList();
                    var cm = cluster.Select(c => c.Product).OrderBy(p => p.Id).ToList();
                    if (cands.Count == 0 || cm.Count != cands.Count)
                        continue;

                    var confidence = cm.Count == 1 ? LinkConfidence.Unique : LinkConfidence.Version;
                    foreach (var (c, t) in cm.Zip(cands))
                    {
                        _links.Add(new Link(c.Id, t.ProductId, GameType.Pokemon, "", confidence, "derived"));
                        counts[confidence] = counts.GetValueOrDefault(confidence) + 1;
                    }
                }
            }

            _log($"Pokémon: linked {counts.Values.Sum()} more Cardmarket products TCGdex has no IDs for " +
                 $"({string.Join(", ", counts.OrderBy(kv => kv.Key).Select(kv => $"{kv.Value} {kv.Key}"))}).");
        }

        private void MatchPokemonExpansions()
        {
            var linkedCm = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.CardmarketId).ToHashSet();
            var linkedTcg = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.TcgplayerId).ToHashSet();
            var taken = _expansions.Values.Where(e => e.Game == GameType.Pokemon && e.TcgGroupId != null).Select(e => e.TcgGroupId!.Value).ToHashSet();
            var groups = _groups.Where(g => g.Game == GameType.Pokemon && !taken.Contains(g.GroupId)).ToDictionary(g => g.GroupId);

            var groupNames = _products.Values
                .Where(p => p.Game == GameType.Pokemon && p.GroupId is { } gid && groups.ContainsKey(gid) && p.Number.Length > 0 && !linkedTcg.Contains(p.ProductId))
                .GroupBy(p => p.GroupId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(p => TcgPokemonName(p.Name)).ToHashSet(StringComparer.Ordinal));
            var nameToGroups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (var (gid, names) in groupNames)
                foreach (var n in names)
                {
                    if (!nameToGroups.TryGetValue(n, out var list))
                        nameToGroups[n] = list = new();
                    list.Add(gid);
                }

            var scores = new List<(int Expansion, int Group, double Score)>();
            foreach (var exp in _cm[GameType.Pokemon].Where(p => !linkedCm.Contains(p.Id)).GroupBy(p => p.Expansion))
            {
                if (_expansions.TryGetValue(exp.Key, out var e) && e.TcgGroupId != null)
                    continue;
                var names = exp.Select(p => CardmarketPokemonName(p.Name).Name).ToHashSet(StringComparer.Ordinal);
                var votes = new Dictionary<int, int>();
                foreach (var n in names)
                    foreach (var g in nameToGroups.GetValueOrDefault(n) ?? new List<int>())
                        votes[g] = votes.GetValueOrDefault(g) + 1;
                foreach (var (g, v) in votes)
                {
                    double score = (double)v / (names.Count + groupNames[g].Count - v);
                    if (v >= Math.Min(3, names.Count) && score >= 0.5)
                        scores.Add((exp.Key, g, score));
                }
            }

            static bool Best(IEnumerable<(int Expansion, int Group, double Score)> options, (int Expansion, int Group, double Score) pick)
            {
                var top = options.OrderByDescending(o => o.Score).Take(2).ToList();
                return top[0] == pick && (top.Count == 1 || top[1].Score < pick.Score);
            }
            var byExpansion = scores.ToLookup(s => s.Expansion);
            var byGroup = scores.ToLookup(s => s.Group);
            int matched = 0;
            foreach (var s in scores)
            {
                if (!Best(byExpansion[s.Expansion], s) || !Best(byGroup[s.Group], s))
                    continue;
                var g = groups[s.Group];
                _expansions[s.Expansion] = _expansions.TryGetValue(s.Expansion, out var e)
                    ? e with { TcgGroupId = g.GroupId, Code = e.Code.Length > 0 ? e.Code : g.Abbreviation }
                    : new Expansion(s.Expansion, GameType.Pokemon, g.Name, g.Abbreviation, g.GroupId);
                matched++;
            }
            _log($"Pokémon: matched {matched} more Cardmarket expansions to TCGplayer sets by their card names.");
        }

        private static string NumberKey(string number)
        {
            string n = number.Split('/')[0].Trim().ToUpperInvariant();
            int digits = 0;
            while (digits < n.Length && !char.IsDigit(n[digits]))
                digits++;
            string trimmed = n[digits..].TrimStart('0');
            return n[..digits] + (trimmed.Length == 0 && digits < n.Length ? "0" : trimmed);
        }

        private void LinkPokemonVariants()
        {
            var linkedCm = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.CardmarketId).ToHashSet();
            var linkedTcg = _links.Where(l => l.Game == GameType.Pokemon).Select(l => l.TcgplayerId).ToHashSet();
            var groupName = _groups.Where(g => g.Game == GameType.Pokemon).ToDictionary(g => g.GroupId, g => g.Name);

            var free = _products.Values
                .Where(p => p.Game == GameType.Pokemon && p.Number.Length > 0 && !linkedTcg.Contains(p.ProductId))
                .Select(p => (Product: p, Name: TcgPokemonName(p.Name), Number: NumberKey(p.Number),
                              Moves: _tcgMoves.GetValueOrDefault(p.ProductId) ?? new HashSet<string>()))
                .ToList();
            var byNameNumber = free.ToLookup(t => (t.Name, t.Number));
            var byName = free.ToLookup(t => t.Name);

            var cmNumber = _links.Where(l => l.Game == GameType.Pokemon && _products.ContainsKey(l.TcgplayerId))
                .GroupBy(l => l.CardmarketId)
                .ToDictionary(g => g.Key, g => g.Select(l => NumberKey(_products[l.TcgplayerId].Number)).Distinct().ToList());

            var proposals = new List<(CmProduct Cm, TcgProduct Tcg, LinkConfidence Confidence)>();
            foreach (var exp in _cm[GameType.Pokemon].GroupBy(p => p.Expansion))
            {
                if (!_expansions.TryGetValue(exp.Key, out var e))
                    continue;
                var cards = exp.Select(p => (Product: p, Parsed: CardmarketPokemonName(p.Name))).ToList();
                string MovesKey((string Name, HashSet<string> Moves) parsed) => string.Join("|", parsed.Moves.Order(StringComparer.Ordinal));

                var twinNumbers = cards.Where(c => cmNumber.ContainsKey(c.Product.Id))
                    .GroupBy(c => (c.Parsed.Name, MovesKey(c.Parsed)))
                    .ToDictionary(g => g.Key, g => g.SelectMany(c => cmNumber[c.Product.Id]).Distinct().ToList());

                var unlinked = cards.Where(c => !linkedCm.Contains(c.Product.Id)).ToList();
                foreach (var cluster in unlinked.GroupBy(c =>
                {
                    string number = _cmDetails.TryGetValue(c.Product.Id, out var d) && d.Number.Length > 0 ? NumberKey(d.Number)
                        : twinNumbers.TryGetValue((c.Parsed.Name, MovesKey(c.Parsed)), out var twins) && twins.Count == 1 ? twins[0]
                        : "";
                    return (c.Parsed.Name, Moves: MovesKey(c.Parsed), Number: number);
                }))
                {
                    var moves = cluster.First().Parsed.Moves;
                    bool MovesFit(HashSet<string> tcgMoves) => moves.Count == 0 || tcgMoves.Count == 0 || moves.IsSubsetOf(tcgMoves);

                    var cands = cluster.Key.Number.Length > 0
                        ? byNameNumber[(cluster.Key.Name, cluster.Key.Number)].Where(t => MovesFit(t.Moves)).Select(t => t.Product).ToList()
                        : new List<TcgProduct>();
                    if (cands.Count == 0 && e.TcgGroupId is { } gid && groupName.TryGetValue(gid, out var main))
                        cands = byName[cluster.Key.Name]
                            .Where(t => t.Product.GroupId is { } g && g != gid && groupName.TryGetValue(g, out var n)
                                        && n.StartsWith(main + ":", StringComparison.Ordinal) && moves.Count > 0 && MovesFit(t.Moves))
                            .Select(t => t.Product).ToList();

                    var cm = cluster.Select(c => c.Product).OrderBy(p => p.Id).ToList();
                    if (cands.Count == 0 || cands.Count != cm.Count)
                        continue;
                    var confidence = cm.Count == 1 ? LinkConfidence.Unique : LinkConfidence.Version;
                    foreach (var (c, t) in cm.Zip(cands.OrderBy(p => p.ProductId)))
                        proposals.Add((c, t, confidence));
                }
            }

            var clash = proposals.GroupBy(p => p.Tcg.ProductId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
            var counts = new Dictionary<LinkConfidence, int>();
            foreach (var (c, t, confidence) in proposals.Where(p => !clash.Contains(p.Tcg.ProductId)))
            {
                _links.Add(new Link(c.Id, t.ProductId, GameType.Pokemon, "", confidence, "derived"));
                counts[confidence] = counts.GetValueOrDefault(confidence) + 1;
            }
            _log($"Pokémon: linked {counts.Values.Sum()} variants that are separate TCGplayer products " +
                 $"({string.Join(", ", counts.OrderBy(kv => kv.Key).Select(kv => $"{kv.Value} {kv.Key}"))}); {clash.Count} left unlinked as claimed twice.");
        }

        private void Write(string outputPath)
        {
            _log("Writing the database...");
            string temp = outputPath + ".building";
            if (File.Exists(temp))
                File.Delete(temp);

            using (var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temp, Pooling = false }.ToString()))
            {
                conn.Open();
                Exec(conn, "PRAGMA journal_mode = OFF; PRAGMA synchronous = OFF;");
                Exec(conn, CardDatabase.Schema);

                using (var tx = conn.BeginTransaction())
                {
                    Insert(conn, tx, "INSERT INTO tcg_groups VALUES ($1, $2, $3, $4, $5)",
                        _groups.DistinctBy(g => g.GroupId).Select(g => new object?[] { g.GroupId, g.Game.ToString(), g.Name, g.Abbreviation, g.PublishedOn }));

                    Insert(conn, tx, "INSERT INTO tcg_products VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)",
                        _products.Values.Select(p => new object?[] { p.ProductId, p.Game.ToString(), p.GroupId, p.SetName, p.Name, p.Number, p.Rarity, p.ReleaseDate,
                                                                      _fullNames.GetValueOrDefault(p.ProductId, "") }));

                    Insert(conn, tx, "INSERT INTO tcg_printings VALUES ($1, $2)",
                        _printings.Where(kv => _products.ContainsKey(kv.Key))
                            .SelectMany(kv => kv.Value.Select(pr => new object?[] { kv.Key, pr })));

                    Insert(conn, tx, "INSERT INTO cm_expansions VALUES ($1, $2, $3, $4, $5)",
                        _expansions.Values.Select(e => new object?[] { e.ExpansionId, e.Game.ToString(), e.Name, e.Code, e.TcgGroupId }));

                    Insert(conn, tx, "INSERT OR IGNORE INTO cm_products VALUES ($1, $2, $3, $4, $5, $6, $7, $8)",
                        _cm.SelectMany(kv => kv.Value.Select(p =>
                        {
                            var (number, rarity) = _cmDetails.GetValueOrDefault(p.Id, ("", ""));
                            return new object?[] { p.Id, kv.Key.ToString(), p.Name, p.Expansion, p.Metacard, number ?? "", rarity ?? "", p.DateAdded };
                        })));

                    Insert(conn, tx, "INSERT OR IGNORE INTO links VALUES ($1, $2, $3, $4, $5, $6)",
                        _links.Select(l => new object?[] { l.CardmarketId, l.TcgplayerId, l.Game.ToString(), l.Variant, l.Confidence.ToString(), l.Source }));

                    var meta = new Dictionary<string, string>(_sources.Select(kv => new KeyValuePair<string, string>("source_" + kv.Key, kv.Value)))
                    {
                        ["schema_version"] = CardDatabase.SchemaVersion.ToString(CultureInfo.InvariantCulture),
                        ["built_at"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
                    };
                    Insert(conn, tx, "INSERT INTO meta VALUES ($1, $2)", meta.Select(kv => new object?[] { kv.Key, kv.Value }));

                    tx.Commit();
                }

                Exec(conn, "ANALYZE; VACUUM;");
            }

            File.Move(temp, outputPath, true);
            _log($"Wrote {outputPath} ({new FileInfo(outputPath).Length / 1048576.0:0.0} MB).");
        }

        private static void Exec(SqliteConnection conn, string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        private static void Insert(SqliteConnection conn, SqliteTransaction tx, string sql, IEnumerable<object?[]> rows)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            var parameters = new List<SqliteParameter>();
            foreach (var row in rows)
            {
                if (parameters.Count == 0)
                {
                    for (int i = 0; i < row.Length; i++)
                        parameters.Add(cmd.Parameters.Add(new SqliteParameter("$" + (i + 1), null)));
                    cmd.Prepare();
                }
                for (int i = 0; i < row.Length; i++)
                    parameters[i].Value = row[i] ?? DBNull.Value;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
