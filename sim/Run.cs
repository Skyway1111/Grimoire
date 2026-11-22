namespace Grimoire;

public sealed record WaveResult(int Wave, int Ticks, Stats Stats, string? Error, int Lives)
{
    public bool Cleared => Error == null && Ticks < Content.MaxTicks && Stats.LivesLost < Lives;
    public bool Perfect => Cleared && Stats.Leaks == 0;

    /// Damage dealt per source, largest first: schools as direct hits, reactions as themselves.
    public IEnumerable<(string Name, int Dealt, int Blocked, bool Reaction, int Index)> Damage() =>
        Content.Schools.Select((d, i) => (d.Name, Stats.School[i], Stats.SchoolBlocked[i], false, i))
            .Concat(Content.Reactions.Select((r, i) => (r.Name, Stats.Reaction[i], Stats.ReactionBlocked[i], true, i)))
            .Where(d => d.Item2 + d.Item3 > 0).OrderByDescending(d => d.Item2);

    /// The lab diagnostic: what held, what leaked, and why.
    public IEnumerable<string> Diagnostics()
    {
        var s = Stats;
        foreach (var d in Damage().Where(d => d.Blocked > d.Dealt))
            yield return $"Armor blocked {100 * d.Blocked / (d.Dealt + d.Blocked)}% of {d.Name} damage.";
        if (s.Warded > 0) yield return $"Wards blocked {s.Warded} {(s.Warded == 1 ? "hit" : "hits")}.";
        if (s.Leaks > 0) yield return $"Leaked {string.Join(", ", s.Leaked.Select(kv => $"{kv.Value} {kv.Key}"))} with {s.LeakedHp} HP left (-{s.LivesLost} {(s.LivesLost == 1 ? "life" : "lives")}).";
    }

    public IEnumerable<string> Lines()
    {
        if (Error != null) { yield return $"wave {Wave + 1}  INVALID  {Error}"; yield break; }
        var s = Stats;
        string head = Cleared ? (Perfect ? "CLEARED" : $"HELD (-{s.LivesLost} lives)") : Ticks >= Content.MaxTicks ? "TIMEOUT" : "FALLEN";
        yield return $"wave {Wave + 1}  {head}  {Content.Sec(Ticks)}  kills {s.Kills} ({s.ReactionKills} by reaction)";
        var dmg = Damage().ToArray();
        int total = Math.Max(1, dmg.Sum(d => d.Dealt));
        if (dmg.Length > 0) yield return $"dmg  {total}: " + string.Join("  ", dmg.Select(d => $"{d.Name} {100 * d.Dealt / total}%"));
        var rx = Enum.GetValues<Reaction>().Where(r => s.Triggers[(int)r] > 0).Select(r => $"{r.Def().Name} x{s.Triggers[(int)r]}").ToArray();
        if (rx.Length > 0) yield return "rx   " + string.Join("  ", rx);
        foreach (var d in Diagnostics()) yield return "lab  " + d;
    }
}

/// Opus Magnum metrics: Gold = priciest board used, Time = summed clear ticks, Footprint = largest board.
public sealed record LevelResult(WaveResult[] Waves, int Gold, int Footprint, int LivesLeft)
{
    public bool Solved => Waves.All(w => w.Cleared);
    public int Ticks => Waves.Sum(w => w.Ticks);
}

public static class Run
{
    public static WaveResult Wave(Level lv, int wave, Board b, int lives)
    {
        if (b.Error(lv, wave) is { } err) return new(wave, 0, new Stats(), err, lives);
        var w = new World(lv, wave, b, lives);
        while (!w.Done) w.Step();
        return w.Result;
    }

    public static LevelResult Level(Level lv, Solution s, bool stopOnFail = false)
    {
        var waves = new List<WaveResult>();
        int lives = lv.Lives;
        for (int i = 0; i < lv.Waves.Length; i++)
        {
            waves.Add(Wave(lv, i, s.For(i), lives));
            lives -= waves[^1].Stats.LivesLost;
            if (stopOnFail && !waves[^1].Cleared) break;
        }
        var boards = s.From.Values;
        return new([.. waves], boards.Max(b => b.Cost), boards.Max(b => b.Footprint), lives);
    }
}
