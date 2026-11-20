namespace Grimoire;

public sealed record WaveResult(int Wave, int Ticks, Stats Stats, string? Error)
{
    public bool Cleared => Error == null && Stats.Leaks == 0 && Ticks < Content.MaxTicks;

    /// The lab report: outcome, damage split (direct vs reaction), reactions fired, armor diagnostics.
    public IEnumerable<string> Lines()
    {
        if (Error != null) { yield return $"wave {Wave + 1}  INVALID  {Error}"; yield break; }
        var s = Stats;
        string head = Cleared ? "CLEARED" : Ticks >= Content.MaxTicks ? "TIMEOUT" : "LEAKED " + string.Join(", ", s.Leaked.Select(kv => $"{kv.Value} {kv.Key}"));
        yield return $"wave {Wave + 1}  {head}  {Content.Sec(Ticks)}  kills {s.Kills} ({s.ReactionKills} by reaction)";
        var dmg = Content.Schools.Select((d, i) => (d.Name, s.School[i], s.SchoolBlocked[i]))
            .Concat(Enum.GetValues<Reaction>().Select(r => (r.ToString(), s.Reaction[(int)r], s.ReactionBlocked[(int)r])))
            .Where(d => d.Item2 + d.Item3 > 0).ToArray();
        int total = Math.Max(1, dmg.Sum(d => d.Item2));
        if (dmg.Length > 0) yield return "dmg  " + string.Join("  ", dmg.Select(d => $"{d.Item1} {100 * d.Item2 / total}%"));
        var rx = Enum.GetValues<Reaction>().Where(r => s.Triggers[(int)r] > 0).Select(r => $"{r} x{s.Triggers[(int)r]}").ToArray();
        if (rx.Length > 0) yield return "rx   " + string.Join("  ", rx);
        foreach (var d in dmg.Where(d => d.Item3 > d.Item2))
            yield return $"lab  armor blocked {100 * d.Item3 / (d.Item2 + d.Item3)}% of {d.Item1} damage";
    }
}

/// Opus Magnum metrics: Gold = priciest board used, Time = summed clear ticks, Footprint = largest board.
public sealed record LevelResult(WaveResult[] Waves, int Gold, int Footprint)
{
    public bool Solved => Waves.All(w => w.Cleared);
    public int Ticks => Waves.Sum(w => w.Ticks);
}

public static class Run
{
    public static WaveResult Wave(Level lv, int wave, Board b)
    {
        if (b.Error(lv, wave) is { } err) return new(wave, 0, new Stats(), err);
        var w = new World(lv, wave, b);
        while (!w.Done) w.Step();
        return w.Result;
    }

    public static LevelResult Level(Level lv, Solution s, bool stopOnFail = false)
    {
        var waves = new List<WaveResult>();
        for (int i = 0; i < lv.Waves.Length; i++)
        {
            waves.Add(Wave(lv, i, s.For(i)));
            if (stopOnFail && !waves[^1].Cleared) break;
        }
        var boards = s.From.Values;
        return new([.. waves], boards.Max(b => b.Cost), boards.Max(b => b.Footprint));
    }
}
