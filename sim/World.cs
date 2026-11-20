using static Grimoire.Content;

namespace Grimoire;

public enum Surface : byte { Dry, Wet, Ice, Ember, Mire }
public enum FxKind : byte { Bolt, Cone, Nova, Lob, Splash, Arc, React, Death, Leak, Spike, Vial, Mire, Well, Collapse, Tether, Sigil, Pulse, Beam, Ward }

/// Something the renderer should show this tick. Arg: School for casts, Reaction for React, enemy Id for Death,
/// radius (milli-tiles) for Splash/Mire/Collapse/Pulse, target Lum for Beam.
public readonly record struct Fx(FxKind Kind, int X0, int Y0, int X1, int Y1, int Arg);

public sealed class Enemy
{
    public required int Id;
    public required EnemyDef Def;
    public int Hp, X, Y, PX, PY, To;
    public int Soaked, Burning, BurnDmg, BurnClock, Charged, Chill, ChillT, Frozen, Stamp;
    public int Ironclad, Sunder, Blighted, BlightClock, Dilated, Echo, Bond, BondT, Lum, LumT, Ward, Grounded, MagStamp;
    public bool RedHot, Dead;
    public bool Flying => Def.Flying && Grounded == 0;
    public int Armor => Math.Max(0, Def.Armor - Sunder - (Blighted > 0 ? BlightCorrode : 0));
    public bool Conductive => Frozen == 0 && (Soaked > 0 || Charged > 0 || Ironclad > 0);
}

public sealed class Tower
{
    public required int Tile, X, Y;
    public required Socket Socket;
    public int Ready, Casts;
    public int Cooldown, Potency, Range, Area, Linger, Targets;
    public SchoolDef Def => Socket.Carrier.Def();
}

public sealed class Well
{
    public required Tower Tower;
    public required int Id, X, Y, Tile, Radius, Life, Max;
}

public sealed class Stats
{
    public static readonly int NReactions = Enum.GetValues<Reaction>().Length;
    public readonly int[] School = new int[Schools.Length], SchoolBlocked = new int[Schools.Length];
    public readonly int[] Reaction = new int[NReactions], ReactionBlocked = new int[NReactions], Triggers = new int[NReactions];
    public int Kills, ReactionKills, Leaks, LivesLost, Warded;
    public readonly SortedDictionary<string, int> Leaked = new();
}

/// One wave of one level on one board. Deterministic: integer math, fixed iteration order, no RNG.
public sealed class World
{
    public readonly Level Level;
    public readonly Board Board;
    public readonly int Wave, Lives;
    public int Tick;
    public readonly Surface[] Surf;
    public readonly int[] SurfT, Steam, Spike;     // SurfT/Spike: 0 = none or permanent (see Surf), -1 spike permanent
    public readonly bool[] Conduit;
    public readonly List<Enemy> Enemies = [];
    public readonly List<Tower> Towers;
    public readonly List<Well> Wells = [];
    public readonly List<(int Tick, Tower Tower, int Tile)> Sigils = [];
    public readonly List<Fx> Fx = [];
    public readonly Stats Stats = new();

    readonly int[] dist, next, tileStamp;
    readonly bool[] markable;
    readonly (int Tick, EnemyDef Def, int Tile)[] spawns;
    readonly List<(int Tick, Tower Tower, int Tile)> lobs = [];
    readonly List<(int Tick, Enemy E, int Hit, Reaction R)> echoes = [];
    readonly List<(int X, int Y)> rx = [], rxPrev = [];
    readonly List<int> hitTiles = [];
    readonly List<Enemy> hitBodies = [];
    int spawned, nextId, stamp, seq, linger = 100, area, fx, fy;

    public int Spawned => spawned;
    public int Total => spawns.Length;
    public bool Done => spawned == spawns.Length && Enemies.Count == 0 || Tick >= MaxTicks || Stats.LivesLost >= Lives;
    public WaveResult Result => new(Wave, Tick, Stats, null, Lives);

    public World(Level lv, int wave, Board board, int lives)
    {
        Level = lv; Board = board; Wave = wave; Lives = lives;
        int n = lv.Map.Length;
        Surf = new Surface[n]; SurfT = new int[n]; Steam = new int[n]; Spike = new int[n]; Conduit = new bool[n]; tileStamp = new int[n];
        markable = Enumerable.Range(0, n).Select(t => lv.Walkable(t) && !board.Walls.Contains(t)).ToArray();
        foreach (int t in board.Conduits) Conduit[t] = true;
        for (int t = 0; t < n; t++) if (lv.Map[t] == Terrain.Spring) Surf[t] = Surface.Wet;
        (dist, next) = lv.Flow(board.Walls);
        Towers = board.Pedestals.Select(kv =>
        {
            var (x, y) = lv.Center(kv.Key);
            var s = kv.Value;
            return new Tower { Tile = kv.Key, X = x, Y = y, Socket = s, Cooldown = s.Cooldown, Potency = s.Potency, Range = s.Range, Area = s.Area, Linger = s.Linger, Targets = s.Targets };
        }).ToList();
        spawns = lv.Waves[wave].Groups
            .SelectMany(g => Enumerable.Range(0, g.Count).Select(k => (g.Delay + k * g.Every, g.Enemy, lv.Spawns[g.Spawn])))
            .OrderBy(s => s.Item1).ToArray();
    }

    public void Step()
    {
        Fx.Clear();
        rxPrev.Clear(); rxPrev.AddRange(rx); rx.Clear();
        while (spawned < spawns.Length && spawns[spawned].Tick <= Tick) Spawn(spawns[spawned++]);
        UpdateTiles();
        foreach (var e in Enemies) UpdateEnemy(e);
        UpdateWells();
        foreach (var l in lobs) if (l.Tick == Tick) Land(l.Tower, l.Tile);
        lobs.RemoveAll(l => l.Tick <= Tick);
        foreach (var s in Sigils) if (s.Tick == Tick) Pulse(s.Tower, s.Tile);
        Sigils.RemoveAll(s => s.Tick <= Tick);
        foreach (var (_, e, hit, _) in echoes.Where(x => x.Tick == Tick)) if (!e.Dead) { React(Reaction.Echo, e); Damage(e, hit, School.Time, Reaction.Echo); }
        echoes.RemoveAll(x => x.Tick <= Tick);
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
            if (Spike[t] > 0) Spike[t]--;
        }
    }

    void Set(int t, Surface s, int ticks) { Surf[t] = s; SurfT[t] = ticks; }
    int Dur(int ticks) => ticks * linger / 100;

    bool Markable(int t) => markable[t];
    bool ConductiveTile(int t) => Surf[t] == Surface.Wet || Steam[t] > 0 || Conduit[t] || Spike[t] != 0;
    int TileAt(Enemy e) => Level.TileAt(e.X, e.Y);

    void MakeSteam(int t)
    {
        Steam[t] = Dur(SteamTicks);
        foreach (int n in Level.Neighbors(t)) if (Markable(n)) Steam[n] = Dur(SteamTicks);
    }

    void React(Reaction r, int x, int y)
    {
        Stats.Triggers[(int)r]++;
        rx.Add((x, y));
        Fx.Add(new(FxKind.React, x, y, x, y, (int)r));
    }
    void React(Reaction r, Enemy e) => React(r, e.X, e.Y);
    void React(Reaction r, int t) { var (x, y) = Level.Center(t); React(r, x, y); }

    // ---------- enemies ----------

    void UpdateEnemy(Enemy e)
    {
        e.PX = e.X; e.PY = e.Y;
        int t = TileAt(e);
        bool ground = !e.Flying, live = e.Dilated == 0;
        if (e.Def.Tidebearer && e.Frozen == 0)
        {
            e.Soaked = SoakTicks;
            if (Surf[t] == Surface.Dry && Markable(t)) Set(t, Surface.Wet, WetTicks);
        }
        if (e.Frozen == 0 && (ground && Surf[t] == Surface.Wet || Steam[t] > 0)) e.Soaked = SoakTicks;
        if (ground && Surf[t] == Surface.Ember && e.Frozen == 0)
        {
            if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(t); React(Reaction.Steam, e); }
            else Ignite(e, BurnDamage);
        }
        if (ground && Surf[t] == Surface.Mire)
        {
            if (e.Burning > 0) { Set(t, Surface.Ember, EmberTicks); Detonate(e.X, e.Y, 100); }
            else e.Blighted = Math.Max(e.Blighted, BlightTicks);
        }
        if (e.Burning > 0 && e.Soaked > 0) { e.Burning = 0; e.Soaked = 0; MakeSteam(t); React(Reaction.Steam, e); }

        if (e.Burning > 0)
        {
            if (--e.BurnClock <= 0)
            {
                e.BurnClock = BurnEvery;
                Damage(e, e.BurnDmg, School.Flame, e.RedHot ? Reaction.RedHot : null, e.RedHot);
                foreach (var o in Enemies)
                    if (e.BurnDmg > 1 && o.Burning == 0 && o.Soaked == 0 && o.Frozen == 0 && !o.Dead && Near(e, o, BurnSpread)) Ignite(o, e.BurnDmg - 1);
            }
            if (live && --e.Burning == 0) { e.BurnDmg = 0; e.RedHot = false; }
        }
        if (e.Blighted > 0)
        {
            if (--e.BlightClock <= 0) { e.BlightClock = BlightEvery; Damage(e, 1, School.Blight, null, true); }
            if (live) e.Blighted--;
        }
        if (live)
        {
            if (e.Soaked > 0) e.Soaked--;
            if (e.Charged > 0) e.Charged--;
            if (e.Ironclad > 0) e.Ironclad--;
            if (e.ChillT > 0 && --e.ChillT == 0) e.Chill = 0;
            if (e.BondT > 0 && --e.BondT == 0) e.Bond = 0;
            if (e.LumT > 0 && --e.LumT == 0) e.Lum = 0;
            if (e.Ward > 0) e.Ward--;
        }
        if (e.Dilated > 0) e.Dilated--;
        if (e.Grounded > 0) e.Grounded--;
        if (e.Frozen > 0) { if (live) e.Frozen--; return; }
        if (e.Dead) return;

        int speed = e.Def.Speed * (100 - ChillSlowPct * e.Chill) / 100;
        if (Steam[t] > 0) speed = speed * (100 - SteamSlowPct) / 100;
        if (ground && Surf[t] == Surface.Mire) speed = speed * (100 - MireSlowPct) / 100;
        if (!live) speed = speed * (100 - DilateSlowPct) / 100;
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

    /// The reverse of Move: walk back toward the spawn along the tiles that flow into this one.
    void Back(Enemy e, int step)
    {
        while (step > 0)
        {
            var (tx, ty) = Level.Center(e.To);
            int sx = Math.Sign(e.X - tx), sy = Math.Sign(e.Y - ty);
            if (sx == 0 && sy == 0)
            {
                int a = Prev(e.To);
                if (a < 0) return;
                sx = a % Level.W - e.To % Level.W; sy = a / Level.W - e.To / Level.W;
            }
            int d = Tile - Math.Abs(e.X - tx) - Math.Abs(e.Y - ty);
            if (step < d) { e.X += sx * step; e.Y += sy * step; return; }
            e.X = tx + sx * Tile; e.Y = ty + sy * Tile; step -= d;
            e.To = Level.TileAt(e.X, e.Y);
        }
    }

    int Prev(int t)
    {
        foreach (int n in Level.Neighbors(t)) if (next[n] == t) return n;
        return -1;
    }

    /// Move along the path toward a point `rem` milli-tiles from the goal, at most `step`.
    void Drag(Enemy e, long rem, int step)
    {
        long r = Remaining(e);
        if (r < rem) Back(e, (int)Math.Min(step, rem - r));
        else if (r > rem) Move(e, (int)Math.Min(step, r - rem));
    }

    void Leak(Enemy e)
    {
        e.Dead = true;
        Stats.Leaks++;
        Stats.LivesLost += e.Def.Lives;
        Stats.Leaked[e.Def.Name] = Stats.Leaked.GetValueOrDefault(e.Def.Name) + 1;
        Fx.Add(new(FxKind.Leak, e.X, e.Y, e.X, e.Y, e.Def.Lives));
    }

    /// Deluge: wash back along the path. Ice triples the slide; mass divides it.
    void Push(Enemy e)
    {
        int t = TileAt(e), n = (Surf[t] == Surface.Ice ? 3 : 1) / e.Def.Mass;
        if (n > 0) Back(e, n * Tile);
    }

    void Ignite(Enemy e, int dmg)
    {
        if (e.Burning == 0) e.BurnClock = BurnEvery;
        e.Burning = BurnTicks;
        e.BurnDmg = Math.Max(e.BurnDmg, dmg);
        e.Chill = 0;
    }

    void Damage(Enemy e, int hit, School s, Reaction? r = null, bool pierce = false)
    {
        if (e.Dead || hit <= 0) return;
        if (e.Def.Ward && e.Ward == 0)
        {
            e.Ward = WardTicks;
            Stats.Warded++;
            Fx.Add(new(FxKind.Ward, e.X, e.Y, e.X, e.Y, e.Id));
            return;
        }
        int dealt = pierce ? hit : Math.Max(1, hit - e.Armor), blocked = hit - dealt;
        dealt = Math.Min(dealt, e.Hp);
        e.Hp -= dealt;
        if (r is { } rr)
        {
            Stats.Reaction[(int)rr] += dealt; Stats.ReactionBlocked[(int)rr] += blocked;
            if (rr != Reaction.Echo && e.Echo > 0) { e.Echo--; echoes.Add((Tick + EchoTicks, e, hit, rr)); }
        }
        else { Stats.School[(int)s] += dealt; Stats.SchoolBlocked[(int)s] += blocked; }
        if (e.Hp > 0) return;
        e.Dead = true;
        Stats.Kills++;
        if (r != null) Stats.ReactionKills++;
        Fx.Add(new(FxKind.Death, e.X, e.Y, e.X, e.Y, e.Id));
    }

    static bool Near(Enemy a, Enemy b, long r) => Near(a.X, a.Y, b, r);
    static bool Near(int x, int y, Enemy b, long r) => Sq(x - b.X) + Sq(y - b.Y) <= r * r;
    static long Sq(long v) => v * v;
    long Remaining(Enemy e) { var (x, y) = Level.Center(e.To); return (long)dist[e.To] * Tile + Math.Abs(x - e.X) + Math.Abs(y - e.Y); }
    long Remaining(int t) => (long)dist[t] * Tile;

    // ---------- towers & deliveries ----------

    void UpdateTower(Tower t)
    {
        if (t.Ready > 0 && --t.Ready > 0) return;
        if (t.Socket.Has(Support.Trigger) && !rx.Concat(rxPrev).Any(p => Sq(p.X - t.X) + Sq(p.Y - t.Y) <= Sq(TriggerReach))) return;
        long r2 = Sq(t.Range);
        var targets = Enemies.Where(e => !e.Dead && Sq(e.X - t.X) + Sq(e.Y - t.Y) <= r2)
            .OrderBy(e => Remaining(e)).ThenBy(e => e.Id).Take(t.Targets).ToList();
        if (targets.Count == 0) return;
        t.Ready = t.Cooldown;
        t.Casts++;
        foreach (var target in targets) Deliver(t, target);
    }

    void Deliver(Tower t, Enemy target)
    {
        var def = t.Def;
        int school = (int)t.Socket.Carrier, tile = TileAt(target);
        bool mastery = t.Socket.Resonant;
        hitTiles.Clear(); hitBodies.Clear();
        (fx, fy) = (target.X, target.Y);
        switch (def.Delivery)
        {
            case Delivery.Lob or Delivery.Vial:
                lobs.Add((Tick + LobTicks, t, tile));
                Fx.Add(new(def.Delivery == Delivery.Lob ? FxKind.Lob : FxKind.Vial, t.X, t.Y, target.X, target.Y, school));
                return;
            case Delivery.Sigil:
                Sigils.Add((Tick + SigilTicks, t, tile));
                var (sx, sy) = Level.Center(tile);
                Fx.Add(new(FxKind.Sigil, t.X, t.Y, sx, sy, school));
                return;
            case Delivery.Well:
                var (wx, wy) = Level.Center(tile);
                int life = Math.Max(4, t.Cooldown * WellLifePct / 100);
                Wells.Add(new Well { Tower = t, Id = ++seq, X = wx, Y = wy, Tile = tile, Radius = WellRadius + t.Area + (mastery ? Tile : 0), Life = life, Max = life });
                Fx.Add(new(FxKind.Well, t.X, t.Y, wx, wy, school));
                return;
            case Delivery.Bolt:
                hitBodies.Add(target);
                hitTiles.Add(tile);
                Fx.Add(new(FxKind.Bolt, t.X, t.Y, target.X, target.Y, school));
                break;
            case Delivery.Nova:
                Gather(t.X, t.Y, t.Range, 0, 0);
                (fx, fy) = (t.X, t.Y);
                Fx.Add(new(FxKind.Nova, t.X, t.Y, t.X, t.Y, school));
                break;
            case Delivery.Cone:
                Gather(t.X, t.Y, t.Range, target.X - t.X, target.Y - t.Y);
                Fx.Add(new(FxKind.Cone, t.X, t.Y, target.X, target.Y, school));
                break;
            case Delivery.Spike:
                hitTiles.Add(tile);
                if (t.Area > 0) hitTiles.AddRange(Level.Neighbors(tile).Where(Markable));
                hitBodies.AddRange(Enemies.Where(e => !e.Dead && hitTiles.Contains(TileAt(e))));
                Fx.Add(new(FxKind.Spike, t.X, t.Y, target.X, target.Y, school));
                break;
            case Delivery.Tether:
                hitBodies.Add(target);
                int links = (mastery ? 5 : BondLinks) + (t.Targets - 1) + (t.Area > 0 ? 1 : 0), reach = BondReach + t.Area;
                for (var last = target; hitBodies.Count < links;)
                {
                    var nx = Enemies.Where(o => !o.Dead && !hitBodies.Contains(o) && Near(last, o, reach)).MinBy(o => (Sq(o.X - last.X) + Sq(o.Y - last.Y), o.Id));
                    if (nx == null) break;
                    Fx.Add(new(FxKind.Tether, last.X, last.Y, nx.X, nx.Y, school));
                    hitBodies.Add(last = nx);
                }
                hitTiles.AddRange(hitBodies.Select(TileAt).Distinct());
                Fx.Add(new(FxKind.Tether, t.X, t.Y, target.X, target.Y, school));
                break;
            case Delivery.Beam:
                hitBodies.Add(target);
                hitTiles.Add(tile);
                Fx.Add(new(FxKind.Beam, t.X, t.Y, target.X, target.Y, target.Lum));
                if (mastery)
                {
                    // Solar Lance: everything within reach of the ray from the tower through the target, out to range.
                    long ax = target.X - t.X, ay = target.Y - t.Y, a2 = Math.Max(1, ax * ax + ay * ay);
                    foreach (var o in Enemies)
                    {
                        if (o.Dead || o == target) continue;
                        long ox = o.X - t.X, oy = o.Y - t.Y, dot = ox * ax + oy * ay, cross = ox * ay - oy * ax;
                        if (dot > 0 && dot * dot <= Sq(t.Range) * a2 && cross * cross <= Sq(LanceWidth) * a2) hitBodies.Add(o);
                    }
                }
                else if (Surf[tile] == Surface.Ice || Spike[tile] != 0 || target.Ironclad > 0)
                {
                    var o = Enemies.Where(o => !o.Dead && o != target && Near(target, o, RefractReach + t.Area)).MinBy(o => (Sq(o.X - target.X) + Sq(o.Y - target.Y), o.Id));
                    if (o != null) { hitBodies.Add(o); React(Reaction.Refract, target); Fx.Add(new(FxKind.Beam, target.X, target.Y, o.X, o.Y, o.Lum)); }
                }
                if (Steam[tile] > 0)
                {
                    int before = hitBodies.Count;
                    foreach (var o in Enemies)
                        if (!o.Dead && !hitBodies.Contains(o) && Steam[TileAt(o)] > 0 && Near(target, o, ScatterReach + t.Area))
                        { hitBodies.Add(o); Fx.Add(new(FxKind.Beam, target.X, target.Y, o.X, o.Y, o.Lum)); }
                    if (hitBodies.Count > before) React(Reaction.Scatter, target);
                }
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

    /// A lob (Tide: a cross) or a vial (Blight: a stretch of path) arrives.
    void Land(Tower t, int tile)
    {
        hitTiles.Clear(); hitBodies.Clear();
        (fx, fy) = Level.Center(tile);
        int x0 = tile % Level.W, y0 = tile / Level.W, ext = t.Area / Tile;
        if (t.Def.Delivery == Delivery.Lob)
        {
            int r = (t.Socket.Resonant ? 2 : 1) + ext;
            for (int d = -r; d <= r; d++)
            {
                int x = x0 + d, y = y0 + d;
                if (x >= 0 && x < Level.W && Markable(y0 * Level.W + x)) hitTiles.Add(y0 * Level.W + x);
                if (d != 0 && y >= 0 && y < Level.H && Markable(y * Level.W + x0)) hitTiles.Add(y * Level.W + x0);
            }
            Fx.Add(new(FxKind.Splash, fx, fy, fx, fy, r * Tile));
        }
        else
        {
            hitTiles.Add(tile);
            for (int k = 0, a = tile, b = tile; k < 1 + ext; k++)
            {
                if (dist[a] > 0 && next[a] >= 0 && Markable(next[a])) hitTiles.Add(a = next[a]);
                if (Prev(b) is var p && p >= 0 && Markable(p)) hitTiles.Add(b = p);
            }
            Fx.Add(new(FxKind.Mire, fx, fy, fx, fy, (1 + ext) * Tile));
        }
        foreach (var e in Enemies) if (!e.Dead && hitTiles.Contains(TileAt(e))) hitBodies.Add(e);
        Apply(t);
    }

    /// A Time sigil goes off.
    void Pulse(Tower t, int tile)
    {
        hitTiles.Clear(); hitBodies.Clear();
        var (cx, cy) = Level.Center(tile);
        (fx, fy) = (cx, cy);
        int r = SigilRadius + t.Area;
        Gather(cx, cy, r, 0, 0);
        Fx.Add(new(FxKind.Pulse, cx, cy, cx, cy, r));
        Apply(t);
    }

    /// Wells drag everything nearby toward their centre along the path, then collapse onto the cluster.
    void UpdateWells()
    {
        foreach (var w in Wells)
        {
            long rem = Remaining(w.Tile);
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Frozen > 0 || !Near(w.X, w.Y, e, w.Radius)) continue;
                if (e.Def.Flying) e.Grounded = GroundTicks;
                int pull = WellPull / e.Def.Mass;
                if (e.Ironclad > 0)
                {
                    pull = 2 * WellPull;
                    if (e.MagStamp != w.Id) { e.MagStamp = w.Id; React(Reaction.Magnetize, e); }
                }
                Drag(e, rem, pull);
            }
            if (--w.Life > 0) continue;
            hitTiles.Clear(); hitBodies.Clear();
            (fx, fy) = (w.X, w.Y);
            Gather(w.X, w.Y, w.Radius, 0, 0);
            Fx.Add(new(FxKind.Collapse, w.X, w.Y, w.X, w.Y, w.Radius));
            Apply(w.Tower);
        }
        Wells.RemoveAll(w => w.Life <= 0);
    }

    void Apply(Tower t)
    {
        var s = t.Socket;
        linger = t.Linger; area = t.Area;
        // Sympathy: whatever touches a bound body touches every body bound to it.
        for (int i = 0, n = hitBodies.Count; i < n; i++)
        {
            var e = hitBodies[i];
            if (e.Bond == 0 || e.Dead) continue;
            bool any = false;
            foreach (var o in Enemies)
                if (!o.Dead && o.Bond == e.Bond && !hitBodies.Contains(o))
                {
                    hitBodies.Add(o);
                    Fx.Add(new(FxKind.Tether, e.X, e.Y, o.X, o.Y, (int)School.Link));
                    any = true;
                }
            if (any) React(Reaction.Mirror, e);
        }
        Essence(s.Carrier, t.Potency, s.Resonant);
        if (s.Hybrid) Essence(s.Infusion!.Value, t.Potency, false);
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
                foreach (int t in hitTiles) FlameTile(t, mastery, pot);
                foreach (var e in hitBodies) FlameBody(e, dmg, BurnDamage * pot / 100, pot);
                break;
            case School.Frost:
                foreach (int t in hitTiles) FrostTile(t, mastery);
                foreach (var e in hitBodies) FrostBody(e, dmg, mastery);
                break;
            case School.Storm:
                Storm(dmg, mastery);
                break;
            case School.Iron:
                foreach (var e in hitBodies) IronBody(e, dmg, mastery);
                if (mastery) foreach (int t in hitTiles) Spike[t] = Dur(SpikeTicks);
                break;
            case School.Blight:
                foreach (int t in hitTiles) BlightTile(t, mastery, pot);
                foreach (var e in hitBodies) BlightBody(e, mastery, pot);
                break;
            case School.Force:
                foreach (var e in hitBodies) ForceBody(e, dmg, mastery);
                break;
            case School.Link:
                seq++;
                foreach (var e in hitBodies) if (!e.Dead) { e.Bond = seq; e.BondT = Dur(BondTicks) * (mastery ? 2 : 1); }
                break;
            case School.Time:
                foreach (var e in hitBodies)
                    if (!e.Dead) { e.Dilated = Math.Max(e.Dilated, Dur(DilateTicks) * (mastery ? 2 : 1)); e.Echo = Math.Max(e.Echo, mastery ? 2 : 1); }
                break;
            case School.Astral:
                foreach (var e in hitBodies)
                {
                    if (e.Dead) continue;
                    Damage(e, dmg * (100 + LumRampPct * e.Lum / LumMax) / 100, School.Astral);
                    e.Lum = Math.Min(LumMax, e.Lum + 1);
                    e.LumT = Dur(LumTicks);
                }
                break;
        }
    }

    void TideTile(int t)
    {
        switch (Surf[t])
        {
            case Surface.Ember: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Steam, t); break;
            case Surface.Mire:
                int left = SurfT[t];
                foreach (int n in Level.Neighbors(t))
                    if (Markable(n) && Surf[n] is Surface.Dry or Surface.Wet) Set(n, Surface.Mire, left == 0 ? 0 : Dur(MireTicks));
                React(Reaction.Dilute, t);
                break;
            case Surface.Wet: if (SurfT[t] != 0) SurfT[t] = Math.Max(SurfT[t], Dur(WetTicks)); break;
            case Surface.Dry: Set(t, Surface.Wet, Dur(WetTicks)); break;
        }
    }

    void TideBody(Enemy e)
    {
        if (e.Frozen > 0) return;
        if (e.Burning > 0) { e.Burning = 0; e.RedHot = false; MakeSteam(TileAt(e)); React(Reaction.Steam, e); }
        else e.Soaked = SoakTicks;
    }

    void FlameTile(int t, bool wildfire, int pot)
    {
        switch (Surf[t])
        {
            case Surface.Wet: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Steam, t); break;
            case Surface.Ice: Set(t, Surface.Wet, Dur(WetTicks)); React(Reaction.Melt, t); break;
            case Surface.Mire: Set(t, Surface.Ember, Dur(EmberTicks)); var (x, y) = Level.Center(t); Detonate(x, y, pot); break;
            default: if (wildfire) Set(t, Surface.Ember, Dur(EmberTicks)); break;
        }
    }

    void FlameBody(Enemy e, int dmg, int burn, int pot)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Flame);
        if (e.Frozen > 0) { e.Frozen = 0; e.Soaked = SoakTicks; React(Reaction.Thaw, e); }
        else if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(TileAt(e)); React(Reaction.Steam, e); }
        else if (e.Blighted > 0) { e.Blighted = 0; Detonate(e.X, e.Y, pot); }
        else
        {
            if (e.Ironclad > 0 && !e.RedHot) { e.RedHot = true; React(Reaction.RedHot, e); }
            Ignite(e, e.RedHot ? 2 * burn : burn);
        }
    }

    void FrostTile(int t, bool permafrost)
    {
        switch (Surf[t])
        {
            case Surface.Wet: Set(t, Surface.Ice, permafrost ? 0 : Dur(IceTicks)); React(Reaction.FlashFreeze, t); break;
            case Surface.Ember: Set(t, Surface.Dry, 0); React(Reaction.Quench, t); break;
            case Surface.Ice: if (permafrost) SurfT[t] = 0; break;
        }
    }

    void FrostBody(Enemy e, int dmg, bool permafrost)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Frost);
        if (e.Burning > 0) { e.Burning = 0; e.BurnDmg = 0; e.RedHot = false; React(Reaction.Quench, e); }
        else if (e.Frozen > 0) { }
        else if (e.Soaked > 0) { e.Soaked = 0; e.Frozen = FreezeTicks; React(Reaction.FlashFreeze, e); }
        else if (permafrost || ++e.Chill >= ChillToFreeze) { e.Chill = 0; e.Frozen = FreezeTicks; }
        else e.ChillT = ChillTicks;
    }

    void IronBody(Enemy e, int dmg, bool crucible)
    {
        if (e.Dead) return;
        if (e.Frozen > 0)
        {
            e.Frozen = 0;
            int burst = dmg * ShatterPct / 100;
            React(Reaction.Shatter, e);
            Damage(e, burst, School.Iron, Reaction.Shatter, true);
            foreach (var o in Enemies) if (o != e && !o.Dead && Near(e, o, ShrapnelReach)) Damage(o, burst / 2, School.Iron, Reaction.Shatter);
        }
        else Damage(e, dmg, School.Iron, null, crucible);
        e.Sunder = Math.Min(e.Def.Armor, e.Sunder + SunderPerHit);
        e.Ironclad = Dur(IroncladTicks);
    }

    void BlightTile(int t, bool ruin, int pot)
    {
        switch (Surf[t])
        {
            case Surface.Ember: Set(t, Surface.Dry, 0); var (x, y) = Level.Center(t); Detonate(x, y, pot); break;
            case Surface.Dry or Surface.Wet or Surface.Mire: if (!(Surf[t] == Surface.Mire && SurfT[t] == 0)) Set(t, Surface.Mire, ruin ? 0 : Dur(MireTicks)); break;
        }
    }

    void BlightBody(Enemy e, bool ruin, int pot)
    {
        if (e.Dead) return;
        if (e.Burning > 0) { e.Burning = 0; e.RedHot = false; Detonate(e.X, e.Y, pot); return; }
        e.Blighted = Math.Max(e.Blighted, Dur(BlightTicks));
        if (ruin) e.Sunder = Math.Min(e.Def.Armor, e.Sunder + 1);
    }

    /// Volatile rot meets fire: armor-piercing blast that also cracks plate.
    void Detonate(int x, int y, int pot)
    {
        React(Reaction.Detonate, x, y);
        foreach (var o in Enemies)
            if (!o.Dead && Near(x, y, o, DetonateReach))
            {
                o.Sunder = Math.Min(o.Def.Armor, o.Sunder + SunderPerHit);
                Damage(o, DetonateDamage * pot / 100, School.Blight, Reaction.Detonate, true);
            }
    }

    /// Fling toward the focus, then crush: every other body packed close adds to the blow.
    void ForceBody(Enemy e, int dmg, bool horizon)
    {
        if (e.Dead) return;
        if (e.Def.Flying) e.Grounded = GroundTicks;
        int fling = e.Ironclad > 0 ? 2 * Fling : Fling / e.Def.Mass;
        int ft = Level.TileAt(fx, fy);
        if (dist[ft] != int.MaxValue) Drag(e, Remaining(ft), fling);
        int packed = Math.Min(ImpactMax, hitBodies.Count(o => o != e && !o.Dead && Near(e, o, ImpactReach)));
        Damage(e, (dmg + ImpactPer * packed) * (horizon ? 2 : 1), School.Force);
    }

    /// Direct hits, then Conduct: flood through wet/steam/conduit/spike tiles and soaked, charged, or ironclad bodies.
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

        int reach = (superconductor ? 2 * ArcReach : ArcReach) + area;
        for (int i = 0; i < queue.Count; i++)
        {
            var (tile, body) = queue[i];
            var (sx, sy) = body is { } bb ? (bb.X, bb.Y) : Level.Center(tile);
            void Tile(int n)
            {
                if (tileStamp[n] == stamp || !ConductiveTile(n)) return;
                tileStamp[n] = stamp;
                queue.Add((n, null));
                var (nx, ny) = Level.Center(n);
                Fx.Add(new(FxKind.Arc, sx, sy, nx, ny, 0));
            }
            void Body(Enemy o)
            {
                o.Stamp = stamp;
                Damage(o, dmg, School.Storm, Reaction.Conduct);
                struck.Add(o);
                if (o.Conductive) queue.Add((-1, o));
                Fx.Add(new(FxKind.Arc, sx, sy, o.X, o.Y, 0));
            }
            if (body == null)
            {
                foreach (var o in Enemies) if (!o.Dead && o.Stamp != stamp && TileAt(o) == tile && (!o.Flying || Steam[tile] > 0)) Body(o);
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
