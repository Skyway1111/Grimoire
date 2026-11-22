using Grimoire;
using static Grimoire.Content;

switch (args.FirstOrDefault())
{
    case "levels":
        foreach (var id in Level.All) Console.WriteLine($"{id,-6} {Level.Load(id).Name}");
        break;
    case "show" when args.Length >= 2:
        Show(Level.Load(args[1]), args.Length > 2 ? args[2] : null);
        break;
    case "run" when args.Length >= 3:
        RunSolution(Level.Load(args[1]), args[2]);
        break;
    case "lab" when args.Length >= 4:
        Lab(Level.Load(args[1]), int.Parse(args[2]) - 1, args[3]);
        break;
    case "sweep" when args.Length >= 2:
        Sweep(Level.Load(args[1]), args.Length > 2 ? int.Parse(args[2]) : 20000, args.Length > 3 ? int.Parse(args[3]) : 1);
        break;
    default:
        Console.WriteLine("""
            sim levels                        list built-in levels
            sim show  <level> [solution]      map with coordinates (and board)
            sim run   <level> <solution>      play every wave, print the lab report
            sim sweep <level> [n] [seed]      random boards -> histograms + dominant sockets
            sim lab   <level> <wave> <board>  one wave on a board, budget ignored: "x,y=Socket;x,y=Socket;wall x,y"
            """);
        break;
}

static void Show(Level lv, string? path)
{
    var b = path == null ? new Board() : Solution.Parse(lv, File.ReadAllText(path)).For(lv.Waves.Length - 1);
    Console.WriteLine($"{lv.Id} {lv.Name}   gold {lv.Gold}   {string.Join(" ", lv.Spells.Select(x => x.ToString()).Concat(lv.Supports.Select(x => $"/{x}")))}{(lv.Walls ? " walls" : "")}");
    Console.WriteLine("   " + string.Concat(Enumerable.Range(0, lv.W).Select(x => x % 10)));
    for (int y = 0; y < lv.H; y++)
    {
        var row = Enumerable.Range(0, lv.W).Select(x =>
        {
            int t = y * lv.W + x;
            if (b.Pedestals.TryGetValue(t, out var s)) return s.Mastery ? char.ToUpper(s.School.ToString()[0]) : char.ToLower(s.School.ToString()[0]);
            if (b.Walls.Contains(t)) return 'W';
            return " .o~SG"[(int)lv.Map[t]] is var c && c == ' ' ? '#' : c;
        });
        Console.WriteLine($"{y,2} {string.Concat(row)}");
    }
    foreach (var (t, s) in b.Pedestals) Console.WriteLine($"   {t % lv.W},{t / lv.W}  {s}");
}

static void RunSolution(Level lv, string path)
{
    var r = Run.Level(lv, Solution.Parse(lv, File.ReadAllText(path)));
    Console.WriteLine($"{lv.Id} {lv.Name}");
    foreach (var w in r.Waves)
        foreach (var (line, i) in w.Lines().Select((l, i) => (l, i))) Console.WriteLine(i == 0 ? line : "        " + line);
    Console.WriteLine(r.Solved ? $"SOLVED  gold {r.Gold}  time {Sec(r.Ticks)}  footprint {r.Footprint}  lives {r.LivesLeft}/{lv.Lives}" : "FAILED");
}

static void Lab(Level lv, int wave, string spec)
{
    // A sandbox: every spell and support, whatever the campaign has unlocked.
    (lv.Spells, lv.Supports) = (AllSpells, Enum.GetValues<Support>());
    var b = new Board();
    int Xy(string xy) { var p = xy.Split(','); return int.Parse(p[1]) * lv.W + int.Parse(p[0]); }
    foreach (var part in spec.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        if (part.StartsWith("wall ")) b.Walls.Add(Xy(part[5..]));
        else { var kv = part.Split('='); b.Pedestals[Xy(kv[0])] = Socket.Parse(kv[1]); }
    if (b.Error(lv, wave) is { } err && !err.StartsWith("costs")) { Console.WriteLine($"INVALID  {err}"); return; }
    var w = new World(lv, wave, b, lv.Lives);
    while (!w.Done) w.Step();
    foreach (var line in w.Result.Lines()) Console.WriteLine(line);
}

static void Sweep(Level lv, int n, int seed)
{
    var pads = Enumerable.Range(0, lv.Map.Length).Where(t => lv.Map[t] == Terrain.Pad).ToArray();
    var sockets = Socket.All(lv.Spells).ToArray();
    var supports = lv.Supports;
    var rng = new Random(seed);
    var seen = new HashSet<string>();
    var sols = new List<Solution>();
    for (int k = 0; k < n * 20 && sols.Count < n; k++)
    {
        // Grow a board wave by wave, spending each wave's budget on random sockets.
        var s = new Solution();
        var b = new Board();
        for (int w = 0; w < lv.Waves.Length; w++)
        {
            b = b.Clone();
            int before = b.Pedestals.Count;
            foreach (int t in pads.OrderBy(_ => rng.Next()))
            {
                var sock = sockets[rng.Next(sockets.Length)];
                // A third of pedestals get a support; drop it if it doesn't fit the spell (Split on an unaimed one).
                if (supports.Length > 0 && rng.Next(3) == 0 && (sock with { A = supports[rng.Next(supports.Length)] }) is { Error: null } withSupport) sock = withSupport;
                if (!b.Pedestals.ContainsKey(t) && rng.Next(2) == 0 && b.Cost + sock.Cost <= lv.Budget(w)) b.Pedestals[t] = sock;
            }
            if (w == 0 || b.Pedestals.Count != before) s.From[w] = b;
        }
        if (seen.Add(s.ToJson(lv))) sols.Add(s);
    }

    var results = new LevelResult[sols.Count];
    var clock = System.Diagnostics.Stopwatch.StartNew();
    Parallel.For(0, sols.Count, i => results[i] = Run.Level(lv, sols[i], stopOnFail: true));
    var won = Enumerable.Range(0, sols.Count).Where(i => results[i].Solved).ToArray();
    Console.WriteLine($"{lv.Id} {lv.Name}: solved {won.Length} / {sols.Count} distinct boards ({clock.Elapsed.TotalSeconds:0.0}s)");
    // Where the losers fell: the level's difficulty curve.
    Console.WriteLine("fell at " + string.Join("  ", Enumerable.Range(0, lv.Waves.Length).Select(w => $"w{w + 1}:{results.Count(r => !r.Solved && r.Waves.Length == w + 1)}")));
    if (won.Length == 0) return;

    Histogram("gold", won.Select(i => results[i].Gold).ToArray(), v => $"{v}");
    Histogram("time", won.Select(i => results[i].Ticks).ToArray(), Sec);
    Histogram("footprint", won.Select(i => results[i].Footprint).ToArray(), v => $"{v}");

    Console.WriteLine("\nsocket            in wins   in all   lift");
    string[] Has(int i) => sols[i].From.Values.SelectMany(b => b.Pedestals.Values)
        .SelectMany(p => p.Supports.Select(x => $"/{x}").Prepend((p with { A = null, B = null }).ToString())).Distinct().ToArray();
    var all = Enumerable.Range(0, sols.Count).Select(Has).ToArray();
    // Top = candidates for dominance; bottom = sockets failing the many-uses test (magic.md).
    var table = sockets.Select(x => x.ToString()).Concat(supports.Select(x => $"/{x}"))
        .Select(x => (Name: x, Win: won.Count(i => all[i].Contains(x)) / (double)won.Length, All: all.Count(h => h.Contains(x)) / (double)sols.Count))
        .OrderByDescending(x => x.Win / Math.Max(x.All, 1e-9)).ToArray();
    foreach (var (row, i) in table.Select((r, i) => (r, i)).Where(x => x.i < 6 || x.i >= table.Length - 4))
        Console.WriteLine((i == table.Length - 4 && table.Length > 10 ? "...\n" : "") + $"{row.Name,-16} {row.Win,7:P0} {row.All,8:P0} {row.Win / Math.Max(row.All, 1e-9),6:0.0}x");

    // Each spell anywhere on a board, carrier or infusion: the many-uses test (magic.md) for the whole catalogue.
    Console.WriteLine("\nspell             in wins   in all   lift");
    var spells = lv.Spells
        .Select(x => (Name: x.ToString(), Win: won.Count(i => sols[i].From.Values.Any(b => b.Pedestals.Values.Any(p => p.Carrier == x || p.Infusion == x))) / (double)won.Length,
            All: sols.Count(so => so.From.Values.Any(b => b.Pedestals.Values.Any(p => p.Carrier == x || p.Infusion == x))) / (double)sols.Count))
        .OrderByDescending(x => x.Win / Math.Max(x.All, 1e-9));
    foreach (var row in spells) Console.WriteLine($"{row.Name,-16} {row.Win,7:P0} {row.All,8:P0} {row.Win / Math.Max(row.All, 1e-9),6:0.00}x");

    // Each pad built on at any wave: where the map's puzzle actually lives.
    Console.WriteLine("\npad      in wins   in all   lift");
    foreach (var row in pads.Select(t => (Name: $"{t % lv.W},{t / lv.W}",
            Win: won.Count(i => sols[i].From.Values.Any(b => b.Pedestals.ContainsKey(t))) / (double)won.Length,
            All: sols.Count(so => so.From.Values.Any(b => b.Pedestals.ContainsKey(t))) / (double)sols.Count))
        .OrderByDescending(x => x.Win / Math.Max(x.All, 1e-9)))
        Console.WriteLine($"{row.Name,-8} {row.Win,7:P0} {row.All,8:P0} {row.Win / Math.Max(row.All, 1e-9),6:0.00}x");

    foreach (var (label, key) in new (string, Func<LevelResult, int>)[] { ("gold", r => r.Gold), ("time", r => r.Ticks), ("footprint", r => r.Footprint) })
    {
        int best = won.MinBy(i => (key(results[i]), results[i].Ticks))!;
        Console.WriteLine($"\nbest {label}: gold {results[best].Gold}  time {Sec(results[best].Ticks)}  footprint {results[best].Footprint}");
        Console.WriteLine(sols[best].ToJson(lv).ReplaceLineEndings(" ").Replace("  ", ""));
    }
}

static void Histogram(string name, int[] v, Func<int, string> fmt)
{
    int lo = v.Min(), hi = v.Max(), bins = Math.Min(10, hi - lo + 1), width = (hi - lo) / bins + 1;
    var counts = new int[bins];
    foreach (int x in v) counts[Math.Min(bins - 1, (x - lo) / width)]++;
    Console.WriteLine($"\n{name}");
    for (int i = 0; i < bins; i++)
        Console.WriteLine($"  {fmt(lo + i * width),8} {new string('#', (int)Math.Ceiling(40.0 * counts[i] / counts.Max()))} {counts[i]}");
}
