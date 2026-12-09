using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace PlutoPrice_Updater.Core
{
    public enum LinkConfidence
    {
        Exact,
        Unique,
        Version,
        Shared
    }

    public sealed record CardmarketExpansion(int ExpansionId, GameType Game, string Name, string Code, int? TcgplayerGroupId);

    public sealed record CardLink(
        int TcgplayerId,
        string Name,
        string SetName,
        string Number,
        string Rarity,
        IReadOnlyList<string> Printings,
        string Variant,
        LinkConfidence Confidence,
        string Source);

    public sealed record TcgplayerLink(
        int ProductId,
        int? GroupId,
        string SetName,
        string Number,
        string Variant,
        LinkConfidence Confidence,
        bool InExpansionGroup,
        string GroupName,
        string ReleaseDate,
        string Rarity,
        IReadOnlyList<string> Printings);

    public sealed record CardmarketCard(
        int CardmarketId,
        GameType Game,
        string Name,
        int ExpansionId,
        string ExpansionName,
        string Number,
        string Rarity,
        IReadOnlyList<CardLink> Links);

    public sealed class CardDatabase : IDisposable
    {
        public const int SchemaVersion = 2;

        public const string DownloadUrl =
            "https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/download/card-database/cards.db.gz";

        public static readonly TimeSpan RefreshAfter = TimeSpan.FromDays(7);

        internal const string Schema = """
            CREATE TABLE meta (
                key   TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            -- TCGplayer sets (tcgcsv groups). MTG has none: its cards come from Scryfall.
            CREATE TABLE tcg_groups (
                group_id     INTEGER PRIMARY KEY,
                game         TEXT NOT NULL,
                name         TEXT NOT NULL,
                abbreviation TEXT NOT NULL,
                published_on TEXT
            );

            -- One row per TCGplayer product (a card in a set; versions and arts are separate products).
            CREATE TABLE tcg_products (
                product_id INTEGER PRIMARY KEY,
                game       TEXT NOT NULL,
                group_id   INTEGER,
                set_name   TEXT NOT NULL,
                name       TEXT NOT NULL,
                number       TEXT NOT NULL,
                rarity       TEXT NOT NULL,
                release_date TEXT,
                -- Yu-Gi-Oh!: the card's full name where TCGplayer abbreviates it ("Red-Eyes B. Dragon"), else ''.
                full_name    TEXT NOT NULL DEFAULT ''
            );
            CREATE INDEX tcg_products_name ON tcg_products (game, name COLLATE NOCASE);

            -- The printings TCGplayer prices each product in: 1st Edition, Unlimited, Limited,
            -- Normal, Holofoil, Reverse Holofoil, Foil...
            CREATE TABLE tcg_printings (
                product_id INTEGER NOT NULL,
                printing   TEXT NOT NULL,
                PRIMARY KEY (product_id, printing)
            ) WITHOUT ROWID;

            -- Cardmarket's expansion IDs. Cardmarket doesn't publish their names, so they come
            -- from TCGdex (Pokémon), Scryfall (MTG) or the matching TCGplayer set (Yu-Gi-Oh!).
            CREATE TABLE cm_expansions (
                expansion_id INTEGER PRIMARY KEY,
                game         TEXT NOT NULL,
                name         TEXT NOT NULL,
                code         TEXT NOT NULL,
                tcg_group_id INTEGER
            );

            -- Every Cardmarket single. number and rarity are only known for MTG and Pokémon.
            CREATE TABLE cm_products (
                product_id   INTEGER PRIMARY KEY,
                game         TEXT NOT NULL,
                name         TEXT NOT NULL,
                expansion_id INTEGER NOT NULL,
                metacard_id  INTEGER NOT NULL,
                number       TEXT NOT NULL DEFAULT '',
                rarity       TEXT NOT NULL DEFAULT '',
                date_added   TEXT
            );
            CREATE INDEX cm_products_name ON cm_products (game, name COLLATE NOCASE);
            CREATE INDEX cm_products_expansion ON cm_products (expansion_id);

            -- Cardmarket product <-> TCGplayer product. variant is the Pokémon/MTG version the link
            -- is for (Reverse Holo, Holo · 1st Edition, Etched...), '' when there's only one.
            CREATE TABLE links (
                cardmarket_id INTEGER NOT NULL,
                tcgplayer_id  INTEGER NOT NULL,
                game          TEXT NOT NULL,
                variant       TEXT NOT NULL DEFAULT '',
                confidence    TEXT NOT NULL,
                source        TEXT NOT NULL,
                PRIMARY KEY (cardmarket_id, tcgplayer_id, variant)
            ) WITHOUT ROWID;
            CREATE INDEX links_tcgplayer ON links (tcgplayer_id);
            """;

        private readonly SqliteConnection _conn;

        public string Path { get; }

        internal SqliteConnection Connection => _conn;

        private CardDatabase(string path, SqliteConnection conn)
        {
            Path = path;
            _conn = conn;
        }

        public static string DefaultPath => System.IO.Path.Combine(AppConfig.GetConfigDirectory(), "cards.db");

        public static CardDatabase? TryOpen(string? path = null)
        {
            path ??= DefaultPath;
            if (!File.Exists(path))
                return null;

            SqliteConnection? conn = null;
            try
            {
                conn = new SqliteConnection(new SqliteConnectionStringBuilder
                {
                    DataSource = path,
                    Mode = SqliteOpenMode.ReadOnly,
                    Pooling = false
                }.ToString());
                conn.Open();
                conn.CreateFunction("fold", (string? text) => CardSearch.Fold(text), isDeterministic: true);

                var db = new CardDatabase(path, conn);
                if (db.Meta("schema_version") != SchemaVersion.ToString(CultureInfo.InvariantCulture))
                {
                    db.Dispose();
                    return null;
                }
                return db;
            }
            catch
            {
                conn?.Dispose();
                return null;
            }
        }

        public void Dispose() => _conn.Dispose();

        public string? Meta(string key)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT value FROM meta WHERE key = $k";
            cmd.Parameters.AddWithValue("$k", key);
            return cmd.ExecuteScalar() as string;
        }

        public DateTime? BuiltAt =>
            DateTime.TryParse(Meta("built_at"), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t) ? t : null;

        public static DateTime? BuiltAtOf(string path)
        {
            using var db = TryOpen(path);
            return db?.BuiltAt;
        }

        public static async Task<bool> UpdateAsync(HttpClient http, Action<string>? log, bool force = false, string? path = null, string? url = null)
        {
            path ??= DefaultPath;
            DateTime? builtAt = BuiltAtOf(path);
            if (!force && builtAt is { } b && DateTime.UtcNow - b < RefreshAfter)
                return false;

            log?.Invoke(builtAt is null ? "Downloading the card database..." : "Downloading the latest card database...");

            string temp = path + ".download";
            try
            {
                using (var resp = await http.GetAsync(url ?? DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    resp.EnsureSuccessStatusCode();
                    await using var body = await resp.Content.ReadAsStreamAsync();
                    await using var gz = new GZipStream(body, CompressionMode.Decompress);
                    await using var file = File.Create(temp);
                    await gz.CopyToAsync(file);
                }

                DateTime? newBuilt = BuiltAtOf(temp);
                if (newBuilt is null)
                {
                    log?.Invoke("The downloaded card database isn't one this version can read - keeping the current one. Update PlutoPrice Updater to use the newer database.");
                    return false;
                }
                if (builtAt is { } old && newBuilt <= old && !force)
                {
                    log?.Invoke("The card database is already up to date.");
                    return false;
                }

                SqliteConnection.ClearAllPools();
                File.Move(temp, path, true);
                log?.Invoke($"Card database updated (built {newBuilt:yyyy-MM-dd}).");
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke($"Couldn't download the card database: {ex.Message}");
                return false;
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }

        public Dictionary<string, long> Counts()
        {
            var result = new Dictionary<string, long>();
            foreach (var table in new[] { "tcg_groups", "tcg_products", "tcg_printings", "cm_expansions", "cm_products", "links" })
            {
                using var cmd = _conn.CreateCommand();
                cmd.CommandText = $"SELECT COUNT(*) FROM {table}";
                result[table] = (long)cmd.ExecuteScalar()!;
            }
            return result;
        }

        public CardmarketCard? FindCardmarket(GameType game, int cardmarketId)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT p.product_id, p.name, p.expansion_id, COALESCE(e.name, ''), p.number, p.rarity
                FROM cm_products p LEFT JOIN cm_expansions e ON e.expansion_id = p.expansion_id
                WHERE p.product_id = $id AND p.game = $game
                """;
            cmd.Parameters.AddWithValue("$id", cardmarketId);
            cmd.Parameters.AddWithValue("$game", game.ToString());
            return ReadCards(cmd, game).FirstOrDefault();
        }

        public IReadOnlyList<CardmarketCard> Search(GameType game, string text, int limit = 50)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT p.product_id, p.name, p.expansion_id, COALESCE(e.name, ''), p.number, p.rarity
                FROM cm_products p LEFT JOIN cm_expansions e ON e.expansion_id = p.expansion_id
                WHERE p.game = $game AND p.name LIKE $text ESCAPE '\'
                ORDER BY p.product_id DESC
                LIMIT $limit
                """;
            string escaped = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            cmd.Parameters.AddWithValue("$game", game.ToString());
            cmd.Parameters.AddWithValue("$text", $"%{escaped}%");
            cmd.Parameters.AddWithValue("$limit", limit);
            return ReadCards(cmd, game);
        }

        public IReadOnlyList<int> CardmarketIdsFor(int tcgplayerId)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT cardmarket_id FROM links WHERE tcgplayer_id = $id ORDER BY cardmarket_id";
            cmd.Parameters.AddWithValue("$id", tcgplayerId);
            var ids = new List<int>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                ids.Add(r.GetInt32(0));
            return ids;
        }

        private List<CardmarketCard> ReadCards(SqliteCommand cmd, GameType game)
        {
            var rows = new List<(int Id, string Name, int Exp, string ExpName, string Number, string Rarity)>();
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    rows.Add((r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetString(4), r.GetString(5)));
            }
            return rows.Select(x => new CardmarketCard(x.Id, game, x.Name, x.Exp, x.ExpName, x.Number, x.Rarity, Links(x.Id))).ToList();
        }

        public IReadOnlyList<TcgplayerLink> TcgplayerLinks(GameType game, int cardmarketId)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT l.tcgplayer_id, t.group_id, COALESCE(t.set_name, ''), COALESCE(t.number, ''), l.variant, l.confidence,
                       e.tcg_group_id IS NOT NULL AND e.tcg_group_id = t.group_id, COALESCE(g.name, ''), COALESCE(t.release_date, ''),
                       COALESCE(t.rarity, ''), (SELECT group_concat(printing, '|') FROM tcg_printings pr WHERE pr.product_id = l.tcgplayer_id)
                FROM links l
                JOIN cm_products c ON c.product_id = l.cardmarket_id
                LEFT JOIN cm_expansions e ON e.expansion_id = c.expansion_id
                LEFT JOIN tcg_products t ON t.product_id = l.tcgplayer_id
                LEFT JOIN tcg_groups g ON g.group_id = t.group_id
                WHERE l.cardmarket_id = $id AND l.game = $game
                """;
            cmd.Parameters.AddWithValue("$id", cardmarketId);
            cmd.Parameters.AddWithValue("$game", game.ToString());

            var links = new List<TcgplayerLink>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                links.Add(new TcgplayerLink(
                    r.GetInt32(0), r.IsDBNull(1) ? null : r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4),
                    Enum.TryParse<LinkConfidence>(r.GetString(5), out var c) ? c : LinkConfidence.Version,
                    !r.IsDBNull(6) && r.GetInt64(6) != 0, r.GetString(7), r.GetString(8), r.GetString(9),
                    r.IsDBNull(10) ? Array.Empty<string>() : r.GetString(10).Split('|', StringSplitOptions.RemoveEmptyEntries)));
            return links;
        }

        public (int? GroupId, string SetName)? TcgplayerProduct(int productId)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT group_id, set_name FROM tcg_products WHERE product_id = $id";
            cmd.Parameters.AddWithValue("$id", productId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? (r.IsDBNull(0) ? null : r.GetInt32(0), r.GetString(1)) : null;
        }

        private List<CardLink> Links(int cardmarketId)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT l.tcgplayer_id, COALESCE(t.name, ''), COALESCE(t.set_name, ''), COALESCE(t.number, ''),
                       COALESCE(t.rarity, ''), l.variant, l.confidence, l.source,
                       (SELECT group_concat(printing, '|') FROM tcg_printings pr WHERE pr.product_id = l.tcgplayer_id)
                FROM links l LEFT JOIN tcg_products t ON t.product_id = l.tcgplayer_id
                WHERE l.cardmarket_id = $id
                ORDER BY l.tcgplayer_id, l.variant
                """;
            cmd.Parameters.AddWithValue("$id", cardmarketId);

            var links = new List<CardLink>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var printings = r.IsDBNull(8)
                    ? Array.Empty<string>()
                    : r.GetString(8).Split('|', StringSplitOptions.RemoveEmptyEntries);
                links.Add(new CardLink(
                    r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4),
                    printings, r.GetString(5),
                    Enum.TryParse<LinkConfidence>(r.GetString(6), out var c) ? c : LinkConfidence.Version,
                    r.GetString(7)));
            }
            return links;
        }
    }
}
