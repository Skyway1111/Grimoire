using System.Text.Json;

namespace Grimoire;

/// What sits on a pedestal: a Carrier spell alone, with itself (Mastery), with another of its school (Resonance) or of
/// another school (hybrid), plus up to two supports. Aim is the Eclipse Monolith's bearing in eighths of a turn.
public sealed record Socket(Spell Carrier, Spell? Infusion = null, Support? A = null, Support? B = null, int Aim = 0)
{
    public School School => Carrier.SchoolOf();
    public SpellDef Def => Carrier.Def();
    public bool Mastery => Infusion == Carrier;
    public bool Resonance => Infusion is { } i && i != Carrier && i.SchoolOf() == School;
    public bool Hybrid => Infusion is { } i && i.SchoolOf() != School;
    public bool Has(Support s) => A == s || B == s;
    public IEnumerable<Support> Supports => new[] { A, B }.OfType<Support>();
    public int Cost => Content.PedestalCost + Def.Cost + (Infusion?.Def().Cost ?? 0) + Supports.Sum(s => s.Def().Cost);

    static int Pct(int v, params (bool On, int Pct)[] mods) => mods.Where(m => m.On).Aggregate(v, (a, m) => a * m.Pct / 100);
    public int Cooldown => Math.Max(2, Pct(Def.Cooldown, (Hybrid, Content.HybridCooldownPct), (Has(Support.Rapid), 50),
        (Has(Support.Overcharge), 200), (Has(Support.Amplify), Content.AmplifyCdPct), (Has(Support.Trigger), Content.TriggerCdPct),
        (Infusion == Spell.MetronomeSpire && Resonance, 75)));
    public int Potency => Pct(100, (Hybrid, Content.HybridPotency), (Has(Support.Rapid), 50), (Has(Support.Overcharge), 250));
    /// What a hybrid infusion's Essence strikes for: its own damage, cut to its own pace when the carrier casts faster.
    public int InfusionDamage => Hybrid && Infusion!.Value.Def() is var i ? i.Damage * Potency / 100 * Math.Min(Def.Cooldown, i.Cooldown) / i.Cooldown : 0;
    public int Area => Has(Support.Amplify) ? Content.Tile : 0;
    public int Range => Def.Range + (Def.Radial ? Area : 0);
    public int Linger => Has(Support.Lingering) ? 200 : 100;
    public int Targets => Has(Support.Split) ? 3 : 1;

    public override string ToString() => (Infusion is { } i ? $"{Carrier}+{i}" : $"{Carrier}") + string.Concat(Supports.Select(s => $"/{s}")) + (Aim != 0 ? $"@{Aim}" : "");
    /// A school's name stands for its foundation spell.
    static Spell SpellOf(string x) => Enum.TryParse<Spell>(x.Trim(), true, out var s) ? s : Enum.Parse<School>(x.Trim(), true).Foundation();
    public static Socket Parse(string s)
    {
        var at = s.Split('@');
        var parts = at[0].Split('/');
        var p = parts[0].Split('+').Select(SpellOf).ToArray();
        var sup = parts.Skip(1).Select(x => Enum.Parse<Support>(x.Trim(), true)).ToArray();
        return new(p[0], p.Length > 1 ? p[1] : null, sup.Length > 0 ? sup[0] : null, sup.Length > 1 ? sup[1] : null, at.Length > 1 ? int.Parse(at[1]) & 7 : 0);
    }

    /// Null if this socket is well-formed, else why not.
    public string? Error => A != null && A == B ? "Cannot socket the same Support twice"
        : Has(Support.Split) && !Def.Aimed ? $"Split requires a targeted spell, not {Def.Name}"
        : Infusion != null && !Mastery && Carrier is Spell.TwinWaystone or Spell.SympatheticChime or Spell.MetronomeSpire or Spell.SundialPrism ? $"{Def.Name} is passive and can only be upgraded with Mastery"
        : null;

    /// Every spell pairing buildable from these schools: pure, Mastery, Resonance and ordered hybrids (no supports).
    public static IEnumerable<Socket> All(School[] schools)
    {
        var spells = Content.AllSpells.Where(x => schools.Contains(x.SchoolOf())).ToArray();
        return spells.SelectMany(a => spells.Select(b => new Socket(a, b)).Prepend(new Socket(a))).Where(s => s.Error == null);
    }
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
            if (!lv.Schools.Contains(s.School) || s.Infusion is { } i && !lv.Schools.Contains(i.SchoolOf())) return $"{s} not available here";
            if (s.Error is { } e) return $"{s}: {e}";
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
