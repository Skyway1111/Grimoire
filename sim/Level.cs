using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Grimoire;

public enum Terrain : byte { Rock, Floor, Pad, Spring, Spawn, Goal }

public sealed record Group(EnemyDef Enemy, int Count, int Every, int Delay, int Spawn);
public sealed record Wave(int Income, Group[] Groups);

public sealed class Level
{
    public required string Id, Name;
    public string? Hint;
    public required int W, H, Gold, Lives;
    public required Terrain[] Map;
    /// The map as written; the view reads decoration glyphs from it ('#' and any unknown glyph are Rock to the sim).
    public required string[] Rows;
    public required int[] Spawns;
    public required School[] Schools;
    public required bool Walls, Conduits;
    public required Wave[] Waves;

    public int Budget(int wave) => Gold + Waves.Take(wave + 1).Sum(w => w.Income);
    public bool Walkable(int t) => Map[t] is Terrain.Floor or Terrain.Spring or Terrain.Spawn or Terrain.Goal;
    public (int X, int Y) Center(int t) => (t % W * Content.Tile + Content.Tile / 2, t / W * Content.Tile + Content.Tile / 2);
    public int TileAt(int x, int y) => y / Content.Tile * W + x / Content.Tile;

    /// 4-neighbours in fixed N,E,S,W order (determinism depends on it).
    public IEnumerable<int> Neighbors(int t)
    {
        int x = t % W, y = t / W;
        if (y > 0) yield return t - W;
        if (x < W - 1) yield return t + 1;
        if (y < H - 1) yield return t + W;
        if (x > 0) yield return t - 1;
    }

    /// BFS from the goal: Dist[t] = steps to goal (int.MaxValue if cut off), Next[t] = the step to take.
    public (int[] Dist, int[] Next) Flow(ICollection<int> walls)
    {
        var dist = new int[Map.Length];
        var next = new int[Map.Length];
        Array.Fill(dist, int.MaxValue);
        Array.Fill(next, -1);
        var q = new Queue<int>();
        for (int t = 0; t < Map.Length; t++)
            if (Map[t] == Terrain.Goal) { dist[t] = 0; q.Enqueue(t); }
        while (q.TryDequeue(out int t))
            foreach (int n in Neighbors(t))
                if (Walkable(n) && !walls.Contains(n) && dist[n] == int.MaxValue) { dist[n] = dist[t] + 1; next[n] = t; q.Enqueue(n); }
        return (dist, next);
    }

    public static IEnumerable<string> All => typeof(Level).Assembly.GetManifestResourceNames().Order();

    /// Built-in level by id (e.g. "1-1"), or a path to a level file.
    public static Level Load(string idOrPath)
    {
        if (File.Exists(idOrPath)) return Parse(Path.GetFileNameWithoutExtension(idOrPath), File.ReadAllText(idOrPath));
        using var s = typeof(Level).Assembly.GetManifestResourceStream(idOrPath) ?? throw new ArgumentException($"no level '{idOrPath}'");
        return Parse(idOrPath, new StreamReader(s).ReadToEnd());
    }

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    sealed record LevelJson(string Name, int Gold, string[] Map, WaveJson[] Waves, string[]? Spells, string[]? Apparatus, int Lives = Content.Lives, string? Hint = null);
    sealed record WaveJson(GroupJson[] Groups, int Income = 0);
    sealed record GroupJson(string Enemy, int Count, double Every = 0, double Delay = 0, int Spawn = 0);

    static Level Parse(string id, string text)
    {
        var j = JsonSerializer.Deserialize<LevelJson>(text, Json)!;
        int h = j.Map.Length, w = j.Map[0].Length;
        var map = new Terrain[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                map[y * w + x] = j.Map[y][x] switch
                {
                    '.' => Terrain.Floor, 'o' => Terrain.Pad, '~' => Terrain.Spring,
                    'S' => Terrain.Spawn, 'G' => Terrain.Goal, _ => Terrain.Rock,
                };
        static int T(double sec) => (int)Math.Round(sec * Content.Tps);
        return new Level
        {
            Id = id, Name = j.Name, Hint = j.Hint, W = w, H = h, Gold = j.Gold, Lives = j.Lives, Map = map, Rows = j.Map,
            Spawns = Enumerable.Range(0, map.Length).Where(t => map[t] == Terrain.Spawn).ToArray(),
            Schools = j.Spells?.Select(s => Enum.Parse<School>(s, true)).ToArray() ?? Content.AllSchools,
            Walls = j.Apparatus?.Contains("wall") ?? true,
            Conduits = j.Apparatus?.Contains("conduit") ?? true,
            Waves = j.Waves.Select(wv => new Wave(wv.Income, wv.Groups.Select(g =>
                new Group(Content.Enemies[g.Enemy], g.Count, T(g.Every), T(g.Delay), g.Spawn)).ToArray())).ToArray(),
        };
    }
}
