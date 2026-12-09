using System.Diagnostics;
using System.Text;
using PlutoPrice_Updater.Core;

static void Log(string msg) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {msg}");

if (args.Length >= 2 && args[0] == "build")
{
    var sw = Stopwatch.StartNew();
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    string verifiedPath = args.Length >= 3 ? args[2] : Path.Combine(AppContext.BaseDirectory, "verified-links.csv");
    var verified = File.Exists(verifiedPath) ? CardDatabaseBuilder.ReadVerified(verifiedPath) : new List<CardDatabaseBuilder.VerifiedLink>();
    Log($"{verified.Count} verified link(s) from {verifiedPath}.");
    await new CardDatabaseBuilder(http, Log).BuildAsync(Path.GetFullPath(args[1]), verified);

    using var db = CardDatabase.TryOpen(Path.GetFullPath(args[1])) ?? throw new InvalidOperationException("The new database couldn't be opened.");
    foreach (var (table, count) in db.Counts())
        Log($"{table}: {count}");
    Log($"Done in {sw.Elapsed:mm\\:ss}.");
    return 0;
}

if (args.Length >= 3 && args[0] == "check")
{
    using var db = CardDatabase.TryOpen(Path.GetFullPath(args[1])) ?? throw new InvalidOperationException("Couldn't open " + args[1]);
    int ok = 0, wrong = 0, missing = 0, unknown = 0;
    var suggestions = new List<string>();
    var byConfidence = new Dictionary<string, (int Ok, int Wrong)>();

    foreach (var file in args.Skip(2))
    {
        var rows = ReadCsv(file);
        if (rows.Count == 0)
            continue;
        var header = rows[0];
        int cmCol = header.FindIndex(h => h.Trim().Equals("Cardmarket ID", StringComparison.OrdinalIgnoreCase));
        int tcgCol = header.FindIndex(h => h.Trim().Equals("TCGplayer ID", StringComparison.OrdinalIgnoreCase));
        int gameCol = header.FindIndex(h => h.Trim().Equals("Game", StringComparison.OrdinalIgnoreCase));
        int codeCol = header.FindIndex(h => h.Trim().Equals("Set Code", StringComparison.OrdinalIgnoreCase));
        if (cmCol < 0 || tcgCol < 0)
        {
            Log($"{file}: no Cardmarket ID / TCGplayer ID columns.");
            continue;
        }

        foreach (var row in rows.Skip(1))
        {
            if (row.Count <= Math.Max(cmCol, tcgCol)
                || !int.TryParse(row[cmCol], out int cm) || !int.TryParse(row[tcgCol], out int tcg))
                continue;
            var game = (gameCol >= 0 && gameCol < row.Count ? GameTypeExtensions.ParseGame(row[gameCol]) : null) ?? GameType.YuGiOh;
            string code = codeCol >= 0 && codeCol < row.Count ? row[codeCol] : "";

            var card = db.FindCardmarket(game, cm);
            if (card == null)
            {
                unknown++;
                Log($"  NOT IN DB  {game} {code} Cardmarket {cm}");
                continue;
            }
            if (card.Links.Count == 0)
            {
                missing++;
                Log($"  UNLINKED   {game} {code} Cardmarket {cm} (want TCGplayer {tcg})");
                suggestions.Add($"{game},{cm},{tcg},{code} {Path.GetFileNameWithoutExtension(file)}");
                continue;
            }

            string conf = card.Links[0].Confidence.ToString();
            var tally = byConfidence.GetValueOrDefault(conf);
            if (card.Links.Any(l => l.TcgplayerId == tcg))
            {
                ok++;
                byConfidence[conf] = (tally.Ok + 1, tally.Wrong);
            }
            else
            {
                wrong++;
                byConfidence[conf] = (tally.Ok, tally.Wrong + 1);
                Log($"  WRONG      {game} {code} Cardmarket {cm}: want TCGplayer {tcg}, got " +
                    string.Join(", ", card.Links.Select(l => $"{l.TcgplayerId} {l.Name} {l.Number} ({l.Confidence})")));
                suggestions.Add($"{game},{cm},{tcg},{code} {Path.GetFileNameWithoutExtension(file)}");
            }
        }
    }

    Log($"Right {ok}, wrong {wrong}, unlinked {missing}, not in database {unknown}.");
    foreach (var (conf, (o, w)) in byConfidence.OrderBy(kv => kv.Key))
        Log($"  {conf}: {o} right, {w} wrong");
    if (suggestions.Count > 0)
    {
        Console.WriteLine();
        Console.WriteLine("Lines for tools/CardDbBuilder/verified-links.csv, for the rows where the sheet is right:");
        foreach (var line in suggestions.Distinct())
            Console.WriteLine(line);
    }
    return 0;
}

if (args.Length >= 3 && args[0] == "find")
{
    using var db = CardDatabase.TryOpen(Path.GetFullPath(args[1])) ?? throw new InvalidOperationException("Couldn't open " + args[1]);
    var game = args.Length >= 4 ? GameTypeExtensions.ParseGame(args[3]) ?? GameType.YuGiOh : GameType.YuGiOh;
    var cards = int.TryParse(args[2], out int id)
        ? new[] { db.FindCardmarket(game, id) }.OfType<CardmarketCard>().ToList()
        : db.Search(game, args[2], 20).ToList();
    foreach (var c in cards)
    {
        Console.WriteLine($"Cardmarket {c.CardmarketId}  {c.Name}  [{c.ExpansionName}] {c.Number} {c.Rarity}");
        foreach (var l in c.Links)
            Console.WriteLine($"    TCGplayer {l.TcgplayerId}  {l.Name}  {l.SetName} {l.Number} {l.Rarity}  " +
                              $"printings: {string.Join("/", l.Printings)}  {(l.Variant.Length > 0 ? "variant: " + l.Variant + "  " : "")}({l.Confidence}, {l.Source})");
    }
    return 0;
}

Console.Error.WriteLine("Usage: CardDbBuilder build <out.db> | check <db> <sheet.csv>... | find <db> <cardmarket id or name> [game]");
return 1;

static List<List<string>> ReadCsv(string path)
{
    var rows = new List<List<string>>();
    var row = new List<string>();
    var cell = new StringBuilder();
    bool quoted = false;
    string text = File.ReadAllText(path);
    for (int i = 0; i < text.Length; i++)
    {
        char c = text[i];
        if (quoted)
        {
            if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
            else if (c == '"') quoted = false;
            else cell.Append(c);
        }
        else if (c == '"') quoted = true;
        else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
        else if (c == '\n')
        {
            row.Add(cell.ToString().TrimEnd('\r')); cell.Clear();
            rows.Add(row); row = new List<string>();
        }
        else cell.Append(c);
    }
    if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
    return rows;
}
