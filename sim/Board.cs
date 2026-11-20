using System.Text.Json;

namespace Grimoire;

/// What sits on a pedestal: Carrier alone (pure), Carrier+Infusion (hybrid), or Carrier+Carrier (resonant).
public sealed record Socket(School Carrier, School? Infusion = null)
{
    public bool Resonant => Infusion == Carrier;
    public bool Hybrid => Infusion is { } i && i != Carrier;
    public int Cost => Content.PedestalCost + Carrier.Def().Cost + (Infusion?.Def().Cost ?? 0);
    public override string ToString() => Infusion is { } i ? $"{Carrier}+{i}" : $"{Carrier}";
    public static Socket Parse(string s)
    {
        var p = s.Split('+').Select(x => Enum.Parse<School>(x.Trim(), true)).ToArray();
        return new(p[0], p.Length > 1 ? p[1] : null);
    }

    /// Every socket buildable from these schools: pure, resonant, and ordered hybrids.
    public static IEnumerable<Socket> All(School[] schools) =>
        schools.SelectMany(a => schools.Select(b => new Socket(a, b)).Prepend(new Socket(a)));
}

public sealed class Board
{
    public readonly SortedDictionary<int, Socket> Pedestals = new();
    public readonly SortedSet<int> Walls = new(), Conduits = new();

    public int Cost => Pedestals.Values.Sum(p => p.Cost) + Walls.Count * Content.WallCost + Conduits.Count * Content.ConduitCost;
    public int Footprint => Pedestals.Count + Walls.Count + Conduits.Count;

    public Board Clone()
    {
        var b = new Board();
        foreach (var (t, s) in Pedestals) b.Pedestals[t] = s;
        b.Walls.UnionWith(Walls);
        b.Conduits.UnionWith(Conduits);
        return b;
    }

    /// Null if this board is legal for the given wave, else why not.
    public string? Error(Level lv, int wave)
    {
        foreach (var (t, s) in Pedestals)
        {
            if (lv.Map[t] != Terrain.Pad) return $"pedestal at {Xy(lv, t)} is not on a pad";
            if (!lv.Spells.Contains(s.Carrier) || s.Infusion is { } i && !lv.Spells.Contains(i)) return $"{s} not available here";
        }
        foreach (int t in Walls.Concat(Conduits))
            if (lv.Map[t] != Terrain.Floor) return $"apparatus at {Xy(lv, t)} is not on open floor";
        if (Walls.Count > 0 && !lv.Walls || Conduits.Count > 0 && !lv.Conduits) return "apparatus not available here";
        if (Walls.Overlaps(Conduits)) return "wall and conduit on the same tile";
        var (dist, _) = lv.Flow(Walls);
        if (lv.Spawns.Any(s => dist[s] == int.MaxValue)) return "walls block every path";
        if (Cost > lv.Budget(wave)) return $"costs {Cost}, budget {lv.Budget(wave)}";
        return null;
    }

    static string Xy(Level lv, int t) => $"{t % lv.W},{t / lv.W}";
    static int Tile(Level lv, string xy) { var p = xy.Split(','); return int.Parse(p[1]) * lv.W + int.Parse(p[0]); }

    internal sealed record Json(int Wave = 1, Dictionary<string, string>? Pedestals = null, string[]? Walls = null, string[]? Conduits = null);

    internal Json ToJson(Level lv, int wave) => new(wave + 1,
        Pedestals.ToDictionary(kv => Xy(lv, kv.Key), kv => kv.Value.ToString()),
        Walls.Count > 0 ? Walls.Select(t => Xy(lv, t)).ToArray() : null,
        Conduits.Count > 0 ? Conduits.Select(t => Xy(lv, t)).ToArray() : null);

    internal static Board FromJson(Level lv, Json j)
    {
        var b = new Board();
        foreach (var (xy, s) in j.Pedestals ?? []) b.Pedestals[Tile(lv, xy)] = Socket.Parse(s);
        b.Walls.UnionWith((j.Walls ?? []).Select(xy => Tile(lv, xy)));
        b.Conduits.UnionWith((j.Conduits ?? []).Select(xy => Tile(lv, xy)));
        return b;
    }
}

/// A level attempt: the board in play from each wave onward (wave 0 always present).
public sealed class Solution
{
    public readonly SortedDictionary<int, Board> From = new() { [0] = new Board() };

    public Board For(int wave) => From.Last(kv => kv.Key <= wave).Value;

    public string ToJson(Level lv) => JsonSerializer.Serialize(From.Select(kv => kv.Value.ToJson(lv, kv.Key)), Level.Json);

    public static Solution Parse(Level lv, string json)
    {
        var s = new Solution();
        foreach (var j in JsonSerializer.Deserialize<Board.Json[]>(json, Level.Json)!) s.From[j.Wave - 1] = Board.FromJson(lv, j);
        return s;
    }
}
