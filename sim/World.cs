using static Grimoire.Content;

namespace Grimoire;

public enum Surface : byte { Dry, Wet, Ice, Ember }
public enum FxKind : byte { Bolt, Cone, Nova, Lob, Splash, Arc, React, Death, Leak }

/// Something the renderer should show this tick. Arg = School for casts, Reaction for React, radius for Splash.
public readonly record struct Fx(FxKind Kind, int X0, int Y0, int X1, int Y1, int Arg);

public sealed class Enemy
{
    public required int Id;
    public required EnemyDef Def;
    public int Hp, X, Y, PX, PY, To;
    public int Soaked, Burning, BurnDmg, BurnClock, Charged, Chill, ChillT, Frozen, Stamp;
    public bool Dead;
    public bool Conductive => Frozen == 0 && (Soaked > 0 || Charged > 0);
}

public sealed class Tower
{
    public required int Tile, X, Y;
    public required Socket Socket;
    public int Ready;
    public SchoolDef Def => Socket.Carrier.Def();
    public int Cooldown => Socket.Hybrid ? Def.Cooldown * HybridCooldownPct / 100 : Def.Cooldown;
}

public sealed class Stats
{
    public readonly int[] School = new int[Schools.Length], SchoolBlocked = new int[Schools.Length];
    public readonly int[] Reaction = new int[Reactions], ReactionBlocked = new int[Reactions], Triggers = new int[Reactions];
    public static readonly int Reactions = Enum.GetValues<Grimoire.Reaction>().Length;
    public int Kills, ReactionKills, Leaks;
    public readonly SortedDictionary<string, int> Leaked = new();
}

/// One wave of one level on one board. Deterministic: integer math, fixed iteration order, no RNG.
public sealed class World
{
    public readonly Level Level;
    public readonly Board Board;
    public readonly int Wave;
    public int Tick;
    public readonly Surface[] Surf;
    public readonly int[] SurfT, Steam;     // SurfT 0 = permanent
    public readonly bool[] Conduit;
    public readonly List<Enemy> Enemies = [];
    public readonly List<Tower> Towers;
    public readonly List<Fx> Fx = [];
    public readonly Stats Stats = new();

    readonly int[] dist, next, tileStamp;
    readonly bool[] markable;
    readonly (int Tick, EnemyDef Def, int Tile)[] spawns;
    readonly List<(int Tick, Tower Tower, int Tile)> lobs = [];
    readonly List<int> hitTiles = [];
    readonly List<Enemy> hitBodies = [];
    int spawned, nextId, stamp;

    public bool Done => spawned == spawns.Length && Enemies.Count == 0 || Tick >= MaxTicks;
    public WaveResult Result => new(Wave, Tick, Stats, null);

    public World(Level lv, int wave, Board board)
    {
        Level = lv; Board = board; Wave = wave;
        int n = lv.Map.Length;
        Surf = new Surface[n]; SurfT = new int[n]; Steam = new int[n]; Conduit = new bool[n]; tileStamp = new int[n];
        markable = Enumerable.Range(0, n).Select(t => lv.Walkable(t) && !board.Walls.Contains(t)).ToArray();
        foreach (int t in board.Conduits) Conduit[t] = true;
        for (int t = 0; t < n; t++) if (lv.Map[t] == Terrain.Spring) Surf[t] = Surface.Wet;
        (dist, next) = lv.Flow(board.Walls);
        Towers = board.Pedestals.Select(kv =>
        {
            var (x, y) = lv.Center(kv.Key);
            return new Tower { Tile = kv.Key, X = x, Y = y, Socket = kv.Value };
        }).ToList();
        spawns = lv.Waves[wave].Groups
            .SelectMany(g => Enumerable.Range(0, g.Count).Select(k => (g.Delay + k * g.Every, g.Enemy, lv.Spawns[g.Spawn])))
            .OrderBy(s => s.Item1).ToArray();
    }

    public void Step()
    {
        Fx.Clear();
        while (spawned < spawns.Length && spawns[spawned].Tick <= Tick) Spawn(spawns[spawned++]);
        UpdateTiles();
        foreach (var e in Enemies) UpdateEnemy(e);
        foreach (var l in lobs) if (l.Tick == Tick) Land(l.Tower, l.Tile);
        lobs.RemoveAll(l => l.Tick <= Tick);
        foreach (var t in Towers) UpdateTower(t);
        Enemies.RemoveAll(e => e.Dead);
        Tick++;
    }

    // ---------- world ----------

    void Spawn((int Tick, EnemyDef Def, int Tile) s)
    {
        var (x, y) = Level.Center(s.Tile);
        Enemies.Add(new Enemy { Id = nextId++, Def = s.Def, Hp = s.Def.Hp, X = x, Y = y, PX = x, PY = y, To = next[s.Tile] });
    }

    void UpdateTiles()
    {
        for (int t = 0; t < Surf.Length; t++)
        {
            if (Steam[t] > 0 && --Steam[t] == 0 && Surf[t] == Surface.Dry) Set(t, Surface.Wet, CondenseTicks);
            if (SurfT[t] > 0 && --SurfT[t] == 0) Set(t, Surf[t] == Surface.Ice ? Surface.Wet : Surface.Dry, Surf[t] == Surface.Ice ? CondenseTicks : 0);
            if (Surf[t] == Surface.Dry && Level.Map[t] == Terrain.Spring) Set(t, Surface.Wet, 0);
        }
    }

    void Set(int t, Surface s, int ticks) { Surf[t] = s; SurfT[t] = ticks; }

    bool Markable(int t) => markable[t];
    bool ConductiveTile(int t) => Surf[t] == Surface.Wet || Steam[t] > 0 || Conduit[t];
    int TileAt(Enemy e) => Level.TileAt(e.X, e.Y);

    void MakeSteam(int t)
    {
        Steam[t] = SteamTicks;
        foreach (int n in Level.Neighbors(t)) if (Markable(n)) Steam[n] = SteamTicks;
    }

    void React(Reaction r, int x, int y)
    {
        Stats.Triggers[(int)r]++;
        Fx.Add(new(FxKind.React, x, y, x, y, (int)r));
    }
    void React(Reaction r, Enemy e) => React(r, e.X, e.Y);
    void React(Reaction r, int t) { var (x, y) = Level.Center(t); React(r, x, y); }

    // ---------- enemies ----------

    void UpdateEnemy(Enemy e)
    {
        e.PX = e.X; e.PY = e.Y;
        int t = TileAt(e);
        if (e.Frozen == 0 && (Surf[t] == Surface.Wet || Steam[t] > 0)) e.Soaked = SoakTicks;
        if (Surf[t] == Surface.Ember && e.Frozen == 0)
        {
            if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(t); React(Reaction.Steam, e); }
            else Ignite(e, BurnDamage);
        }
        if (e.Burning > 0 && e.Soaked > 0) { e.Burning = 0; e.Soaked = 0; MakeSteam(t); React(Reaction.Steam, e); }

        if (e.Burning > 0)
        {
            if (--e.BurnClock <= 0)
            {
                e.BurnClock = BurnEvery;
                Damage(e, e.BurnDmg, School.Flame);
                foreach (var o in Enemies)
                    if (e.BurnDmg > 1 && o.Burning == 0 && o.Soaked == 0 && o.Frozen == 0 && !o.Dead && Near(e, o, BurnSpread)) Ignite(o, e.BurnDmg - 1);
            }
            if (--e.Burning == 0) e.BurnDmg = 0;
        }
        if (e.Soaked > 0) e.Soaked--;
        if (e.Charged > 0) e.Charged--;
        if (e.ChillT > 0 && --e.ChillT == 0) e.Chill = 0;
        if (e.Frozen > 0) { e.Frozen--; return; }
        if (e.Dead) return;

        int speed = e.Def.Speed * (100 - ChillSlowPct * e.Chill) / 100;
        if (Steam[t] > 0) speed = speed * (100 - SteamSlowPct) / 100;
        Move(e, speed);
    }

    /// Path segments run between adjacent tile centres, so every leg is axis-aligned.
    void Move(Enemy e, int step)
    {
        while (step > 0)
        {
            var (tx, ty) = Level.Center(e.To);
            int dx = tx - e.X, dy = ty - e.Y, d = Math.Abs(dx) + Math.Abs(dy);
            if (d > step) { e.X += Math.Sign(dx) * step; e.Y += Math.Sign(dy) * step; return; }
            e.X = tx; e.Y = ty; step -= d;
            if (dist[e.To] == 0) { Leak(e); return; }
            e.To = next[e.To];
        }
    }

    void Leak(Enemy e)
    {
        e.Dead = true;
        Stats.Leaks++;
        Stats.Leaked[e.Def.Name] = Stats.Leaked.GetValueOrDefault(e.Def.Name) + 1;
        Fx.Add(new(FxKind.Leak, e.X, e.Y, e.X, e.Y, 0));
    }

    /// Deluge: wash back along the path. Ice triples the slide; mass divides it.
    void Push(Enemy e)
    {
        int t = TileAt(e), n = (Surf[t] == Surface.Ice ? 3 : 1) / e.Def.Mass;
        if (n == 0) return;
        for (; n > 0; n--)
        {
            int back = Level.Neighbors(t).FirstOrDefault(b => dist[b] == dist[t] + 1, -1);
            if (back < 0) break;
            t = back;
        }
        (e.X, e.Y) = Level.Center(t);
        e.To = next[t];
    }

    void Ignite(Enemy e, int dmg)
    {
        if (e.Burning == 0) e.BurnClock = BurnEvery;
        e.Burning = BurnTicks;
        e.BurnDmg = Math.Max(e.BurnDmg, dmg);
        e.Chill = 0;
    }

    void Damage(Enemy e, int hit, School s, Reaction? r = null)
    {
        if (e.Dead || hit <= 0) return;
        int dealt = Math.Max(1, hit - e.Def.Armor), blocked = hit - dealt;
        dealt = Math.Min(dealt, e.Hp);
        e.Hp -= dealt;
        if (r is { } rr) { Stats.Reaction[(int)rr] += dealt; Stats.ReactionBlocked[(int)rr] += blocked; }
        else { Stats.School[(int)s] += dealt; Stats.SchoolBlocked[(int)s] += blocked; }
        if (e.Hp > 0) return;
        e.Dead = true;
        Stats.Kills++;
        if (r != null) Stats.ReactionKills++;
        Fx.Add(new(FxKind.Death, e.X, e.Y, e.X, e.Y, 0));
    }

    static bool Near(Enemy a, Enemy b, long r) => Sq(a.X - b.X) + Sq(a.Y - b.Y) <= r * r;
    static long Sq(long v) => v * v;
    long Remaining(Enemy e) { var (x, y) = Level.Center(e.To); return (long)dist[e.To] * Tile + Math.Abs(x - e.X) + Math.Abs(y - e.Y); }

    // ---------- towers & deliveries ----------

    void UpdateTower(Tower t)
    {
        if (t.Ready > 0 && --t.Ready > 0) return;
        var def = t.Def;
        long r2 = Sq(def.Range);
        Enemy? target = null;
        long best = long.MaxValue;
        foreach (var e in Enemies)
        {
            if (e.Dead || Sq(e.X - t.X) + Sq(e.Y - t.Y) > r2) continue;
            long rem = Remaining(e);
            if (rem < best) { best = rem; target = e; }
        }
        if (target == null) return;
        t.Ready = t.Cooldown;
        int school = (int)t.Socket.Carrier;
        hitTiles.Clear(); hitBodies.Clear();
        switch (def.Delivery)
        {
            case Delivery.Lob:
                lobs.Add((Tick + LobTicks, t, TileAt(target)));
                Fx.Add(new(FxKind.Lob, t.X, t.Y, target.X, target.Y, school));
                return;
            case Delivery.Bolt:
                hitBodies.Add(target);
                hitTiles.Add(TileAt(target));
                Fx.Add(new(FxKind.Bolt, t.X, t.Y, target.X, target.Y, school));
                break;
            case Delivery.Nova:
                Gather(t.X, t.Y, def.Range, 0, 0);
                Fx.Add(new(FxKind.Nova, t.X, t.Y, t.X, t.Y, school));
                break;
            case Delivery.Cone:
                Gather(t.X, t.Y, def.Range, target.X - t.X, target.Y - t.Y);
                Fx.Add(new(FxKind.Cone, t.X, t.Y, target.X, target.Y, school));
                break;
        }
        Apply(t);
    }

    /// Tiles and bodies within radius r of (cx,cy); if (ax,ay) is non-zero, only inside the cone around it.
    void Gather(int cx, int cy, int r, int ax, int ay)
    {
        long r2 = Sq(r), a2 = Sq(ax) + Sq(ay);
        bool In(int x, int y)
        {
            long dx = x - cx, dy = y - cy, d2 = dx * dx + dy * dy;
            if (d2 > r2) return false;
            if (a2 == 0) return true;
            long dot = dx * ax + dy * ay;
            return dot > 0 && dot * dot * 100 >= ConeCosSqPct * d2 * a2;
        }
        for (int t = 0; t < Surf.Length; t++)
            if (Markable(t) && In(Level.Center(t).X, Level.Center(t).Y)) hitTiles.Add(t);
        foreach (var e in Enemies) if (!e.Dead && In(e.X, e.Y)) hitBodies.Add(e);
    }

    void Land(Tower t, int tile)
    {
        hitTiles.Clear(); hitBodies.Clear();
        int r = t.Socket.Resonant ? 2 : 1, x0 = tile % Level.W, y0 = tile / Level.W;
        for (int d = -r; d <= r; d++)
        {
            int x = x0 + d, y = y0 + d;
            if (x >= 0 && x < Level.W && Markable(y0 * Level.W + x)) hitTiles.Add(y0 * Level.W + x);
            if (d != 0 && y >= 0 && y < Level.H && Markable(y * Level.W + x0)) hitTiles.Add(y * Level.W + x0);
        }
        foreach (var e in Enemies) if (!e.Dead && hitTiles.Contains(TileAt(e))) hitBodies.Add(e);
        var (cx, cy) = Level.Center(tile);
        Fx.Add(new(FxKind.Splash, cx, cy, cx, cy, r));
        Apply(t);
    }

    void Apply(Tower t)
    {
        var s = t.Socket;
        int pot = s.Hybrid ? HybridPotency : 100;
        Essence(s.Carrier, pot, s.Resonant);
        if (s.Hybrid) Essence(s.Infusion!.Value, pot, false);
    }

    // ---------- essences: the reaction table ----------

    void Essence(School s, int pot, bool mastery)
    {
        int dmg = s.Def().Damage * pot / 100;
        switch (s)
        {
            case School.Tide:
                foreach (int t in hitTiles) TideTile(t);
                foreach (var e in hitBodies) if (!e.Dead) { TideBody(e); if (mastery) Push(e); }
                break;
            case School.Flame:
                foreach (int t in hitTiles) FlameTile(t, mastery);
                foreach (var e in hitBodies) FlameBody(e, dmg, BurnDamage * pot / 100);
                break;
            case School.Frost:
                foreach (int t in hitTiles) FrostTile(t, mastery);
                foreach (var e in hitBodies) FrostBody(e, dmg, mastery);
                break;
            case School.Storm:
                Storm(dmg, mastery);
                break;
        }
    }

    void TideTile(int t)
    {
        switch (Surf[t])
        {
            case Surface.Ember: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Steam, t); break;
            case Surface.Wet: if (SurfT[t] != 0) SurfT[t] = WetTicks; break;
            case Surface.Dry: Set(t, Surface.Wet, WetTicks); break;
        }
    }

    void TideBody(Enemy e)
    {
        if (e.Frozen > 0) return;
        if (e.Burning > 0) { e.Burning = 0; MakeSteam(TileAt(e)); React(Reaction.Steam, e); }
        else e.Soaked = SoakTicks;
    }

    void FlameTile(int t, bool wildfire)
    {
        switch (Surf[t])
        {
            case Surface.Wet: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Steam, t); break;
            case Surface.Ice: Set(t, Surface.Wet, WetTicks); React(Reaction.Melt, t); break;
            default: if (wildfire) Set(t, Surface.Ember, EmberTicks); break;
        }
    }

    void FlameBody(Enemy e, int dmg, int burn)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Flame);
        if (e.Frozen > 0) { e.Frozen = 0; e.Soaked = SoakTicks; React(Reaction.Thaw, e); }
        else if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(TileAt(e)); React(Reaction.Steam, e); }
        else Ignite(e, burn);
    }

    void FrostTile(int t, bool permafrost)
    {
        switch (Surf[t])
        {
            case Surface.Wet: Set(t, Surface.Ice, permafrost ? 0 : IceTicks); React(Reaction.FlashFreeze, t); break;
            case Surface.Ember: Set(t, Surface.Dry, 0); React(Reaction.Quench, t); break;
            case Surface.Ice: if (permafrost) SurfT[t] = 0; break;
        }
    }

    void FrostBody(Enemy e, int dmg, bool permafrost)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Frost);
        if (e.Burning > 0) { e.Burning = 0; e.BurnDmg = 0; React(Reaction.Quench, e); }
        else if (e.Frozen > 0) { }
        else if (e.Soaked > 0) { e.Soaked = 0; e.Frozen = FreezeTicks; React(Reaction.FlashFreeze, e); }
        else if (permafrost || ++e.Chill >= ChillToFreeze) { e.Chill = 0; e.Frozen = FreezeTicks; }
        else e.ChillT = ChillTicks;
    }

    /// Direct hits, then Conduct: flood through wet/steam/conduit tiles and soaked/charged bodies.
    /// Everything struck ends up Charged, so the next bolt finds a conductor.
    void Storm(int dmg, bool superconductor)
    {
        stamp++;
        var queue = new List<(int Tile, Enemy? Body)>();
        var struck = new List<Enemy>();
        foreach (var e in hitBodies)
        {
            if (e.Dead || e.Stamp == stamp) continue;
            e.Stamp = stamp;
            if (e.Conductive) queue.Add((-1, e));
            Damage(e, dmg, School.Storm);
            struck.Add(e);
        }
        foreach (int t in hitTiles)
            if (ConductiveTile(t) && tileStamp[t] != stamp) { tileStamp[t] = stamp; queue.Add((t, null)); }
        if (queue.Count > 0) { var (x, y) = queue[0].Body is { } b ? (b.X, b.Y) : Level.Center(queue[0].Tile); React(Reaction.Conduct, x, y); }

        int reach = superconductor ? 2 * ArcReach : ArcReach;
        for (int i = 0; i < queue.Count; i++)
        {
            var (tile, body) = queue[i];
            var (fx, fy) = body is { } bb ? (bb.X, bb.Y) : Level.Center(tile);
            void Tile(int n)
            {
                if (tileStamp[n] == stamp || !ConductiveTile(n)) return;
                tileStamp[n] = stamp;
                queue.Add((n, null));
                var (nx, ny) = Level.Center(n);
                Fx.Add(new(FxKind.Arc, fx, fy, nx, ny, 0));
            }
            void Body(Enemy o)
            {
                o.Stamp = stamp;
                Damage(o, dmg, School.Storm, Reaction.Conduct);
                struck.Add(o);
                if (o.Conductive) queue.Add((-1, o));
                Fx.Add(new(FxKind.Arc, fx, fy, o.X, o.Y, 0));
            }
            if (body == null)
            {
                foreach (var o in Enemies) if (!o.Dead && o.Stamp != stamp && TileAt(o) == tile) Body(o);
                foreach (int n in Level.Neighbors(tile))
                {
                    Tile(n);
                    int far = n + (n - tile);   // two steps straight; only valid if on the same row/column
                    if (superconductor && !ConductiveTile(n) && far >= 0 && far < Surf.Length && (far % Level.W == tile % Level.W || far / Level.W == tile / Level.W))
                        Tile(far);
                }
            }
            else
            {
                Tile(TileAt(body));
                foreach (var o in Enemies) if (!o.Dead && o.Stamp != stamp && o.Conductive && Near(body, o, reach)) Body(o);
            }
        }
        foreach (var e in struck) if (!e.Dead) e.Charged = ChargedTicks;
    }
}
