using static Grimoire.Content;

namespace Grimoire;

public enum Surface : byte { Dry, Wet, Ice, Ember, Mire, Pitch }
public enum FxKind : byte { Bolt, Cone, Nova, Lob, Splash, Arc, React, Death, Leak, Spike, Mire, Well, Collapse, Tether, Sigil, Pulse, Beam, Ward, Cast }

/// Something the renderer should show this tick. Arg: Spell for casts, Reaction for React, enemy Id for Death,
/// radius (milli-tiles) for Splash/Mire/Collapse/Pulse, target Lum for Beam.
public readonly record struct Fx(FxKind Kind, int X0, int Y0, int X1, int Y1, int Arg);

public sealed class Enemy
{
    public required int Id;
    public required EnemyDef Def;
    public int Hp, X, Y, PX, PY, To, Tile = -1;
    public int Soaked, Burning, BurnDmg, BurnClock, Charged, Chill, ChillT, Frozen, Cracks, Stamp;
    public int Ironclad, Sunder, Blighted, BlightClock, Rot, Dilated, Echo, Bond, BondT, Lum, LumT, Ward, Grounded, MagStamp;
    public int Pinned, Stasis, Held, HeldRx, AnchorT, AnchorX, AnchorY, AnchorTo, Footprints, Life;
    public bool RedHot, Dead, Septic, Spored, Braced;
    public long BracedUntil;
    /// Proxy: the foe this Effigy stands in for. Martyr: the foe a Martyr's Knot carries this one's overkill to.
    public Enemy? Proxy, Martyr;
    /// The towers that entombed, stilled, anchored or knotted it (their Mastery decides the aftermath).
    public Tower? Entomber, Stiller, Anchorer, Knot;
    public bool Flying => Def.Flying && Grounded == 0;
    public bool Doll => Proxy != null;
    public int Armor => Math.Max(0, Def.Armor - Sunder - (Blighted > 0 ? BlightCorrode : 0));
    public bool Conductive => Frozen == 0 && (Soaked > 0 || Charged > 0 || Ironclad > 0);
}

public sealed class Tower
{
    public required int Tile, X, Y;
    public required Socket Socket;
    public int Ready, Casts;
    public int Cooldown, Potency, Range, Area, Linger, Targets;
    /// The road tile beside it, where its traps hang, its bulb grows and its fuse starts.
    public int Spot = -1;
    /// Icicles grown, the blade cocked, spores fed, charge banked, light gathered; the sweeper's bearing in tenths of a degree.
    public int Charge, Angle, Creep, Haste;
    /// Ticks before a sprung trap can spring again.
    public int Wait;
    /// What its last cast fed on (water drunk, charge spent, light gathered), so a replay of that cast strikes the same.
    public int Fuel;
    /// Static Cage anchors (tiles); Sympathetic Chime: trigger, then receivers.
    public readonly List<int> Anchors = [];
    public readonly List<Tower> Links = [];
    public readonly List<Enemy> Dolls = [];
    public readonly Dictionary<int, int> Sides = [];
    public Tower? Recorded;
    public Spell Spell => Socket.Carrier;
    public SpellDef Def => Socket.Def;
    public bool Mastery => Socket.Mastery;
}

/// A lasting area: a Singularity Well or a Monsoon squall.
public sealed class Field
{
    public required Tower Tower;
    public required int Id;
    public int X, Y, Tile, Radius, Life, Max;
    public bool Derived;
    public Spell Spell => Tower.Spell;
}

/// A moving delivery: a Spark or a Ball Lightning.
public sealed class Shot
{
    public required Tower Tower;
    public required Spell Spell;
    public int Id, X, Y, VX, VY, Life, Bounces;
    public bool Derived;
    public readonly List<int> Hit = [];
}

public sealed class Stats
{
    public static readonly int NReactions = Enum.GetValues<Reaction>().Length;
    public readonly int[] School = new int[Schools.Length], SchoolBlocked = new int[Schools.Length];
    public readonly int[] Reaction = new int[NReactions], ReactionBlocked = new int[NReactions], Triggers = new int[NReactions];
    public int Kills, ReactionKills, Leaks, LivesLost, Warded, Reactions;
    public readonly SortedDictionary<string, int> Leaked = new();
}

/// One wave of one level on one board. Deterministic: integer math, fixed iteration order, no RNG.
/// Tick order: spawn, tiles and clouds, foes, fields and shots, Direct casts, Derived echoes, death triggers, cleanup.
public sealed class World
{
    public readonly Level Level;
    public readonly Board Board;
    public readonly int Wave, Lives;
    public int Tick;
    public readonly Surface[] Surf;
    /// SurfT, Spike: 0 = none or permanent (see Surf); Spike -1 is a permanent spike. Twin: the tile a Waystone copies this one onto.
    public readonly int[] SurfT, Steam, Miasma, Scald, Spike, Caltrop, Static, Prism, Humid, Twin;
    public readonly bool[] Wall, Barbed, Brimstone, TwinCloud;
    public readonly List<Enemy> Enemies = [];
    public readonly List<Tower> Towers;
    public readonly List<Field> Fields = [];
    public readonly List<Shot> Shots = [];
    public readonly List<(int Tick, Tower Tower, int Tile)> Sigils = [];
    public readonly List<(Tower A, Tower B)> Cavities = [];
    public readonly List<Fx> Fx = [];
    public readonly Stats Stats = new();

    readonly int[] dist, next, tileStamp;
    readonly bool[] markable, slowDecay;
    readonly (int Tick, EnemyDef Def, int Tile)[] spawns;
    readonly List<(int Tick, Tower Tower, int Tile, bool Derived)> lobs = [];
    readonly List<(int Tick, Enemy E, int Hit, Reaction R)> echoes = [];
    readonly List<(Enemy E, int Overkill, bool Sunders, bool Derived)> deaths = [];
    readonly List<(int X, int Y)> rx = [], rxPrev = [];
    readonly List<int> hitTiles = [];
    readonly List<Enemy> hitBodies = [], tombs = [];
    readonly List<Tower> mirrors = [];
    int spawned, nextId, stamp, seq, linger = 100, area, fx, fy, carry, applying;
    bool derived;
    readonly HashSet<(int, Tower, int)> derivedSigils = [];
    Tower? current;

    public int Spawned => spawned;
    public int Total => spawns.Length;
    public bool Done => spawned == spawns.Length && Enemies.Count == 0 || Tick >= MaxTicks || Stats.LivesLost >= Lives;
    public WaveResult Result => new(Wave, Tick, Stats, null, Lives);

    public World(Level lv, int wave, Board board, int lives)
    {
        Level = lv; Board = board; Wave = wave; Lives = lives;
        int n = lv.Map.Length;
        Surf = new Surface[n];
        SurfT = new int[n]; Steam = new int[n]; Miasma = new int[n]; Scald = new int[n]; Spike = new int[n]; Caltrop = new int[n];
        Static = new int[n]; Prism = new int[n]; Humid = new int[n]; Twin = new int[n]; tileStamp = new int[n];
        Wall = new bool[n]; Barbed = new bool[n]; Brimstone = new bool[n]; TwinCloud = new bool[n]; slowDecay = new bool[n];
        Array.Fill(Twin, -1);
        markable = Enumerable.Range(0, n).Select(t => lv.Walkable(t) && !board.Walls.Contains(t)).ToArray();
        foreach (int t in board.Walls) Wall[t] = true;
        for (int t = 0; t < n; t++) if (lv.Map[t] == Terrain.Spring) Surf[t] = Surface.Wet;
        (dist, next) = lv.Flow(board.Walls);
        Towers = board.Pedestals.Select(kv =>
        {
            var (x, y) = lv.Center(kv.Key);
            var s = kv.Value;
            return new Tower { Tile = kv.Key, X = x, Y = y, Socket = s, Cooldown = s.Cooldown, Potency = s.Potency, Range = s.Range, Area = s.Area, Linger = s.Linger, Targets = s.Targets };
        }).ToList();
        Wire();
        spawns = lv.Waves[wave].Groups
            .SelectMany(g => Enumerable.Range(0, g.Count).Select(k => (g.Delay + k * g.Every, g.Enemy, lv.Spawns[g.Spawn])))
            .OrderBy(s => s.Item1).ToArray();
    }

    /// What towers know of each other and of the road from the start: their tile beside the road, Metronome reach,
    /// Waystone pairs, Chime wiring and Heliostat cavities.
    void Wire()
    {
        foreach (var t in Towers)
            t.Spot = Enumerable.Range(0, Surf.Length).Where(markable.ElementAt).DefaultIfEmpty(-1)
                .MinBy(s => s < 0 ? long.MaxValue : Sq(Level.Center(s).X - t.X) + Sq(Level.Center(s).Y - t.Y));
        foreach (var m in Towers.Where(t => t.Spell == Spell.MetronomeSpire))
        {
            foreach (var o in Towers) if (o != m && In(m, o.X, o.Y)) o.Haste += m.Mastery && o.Socket.Has(Support.Trigger) ? 2 : 1;
            for (int t = 0; t < Surf.Length; t++) if (markable[t] && In(m, Level.Center(t).X, Level.Center(t).Y)) slowDecay[t] = true;
        }
        var stones = Towers.Where(t => t.Spell == Spell.TwinWaystone && t.Spot >= 0).ToList();
        for (int i = 0; i < stones.Count; i += 2)
        {
            var a = stones[i];
            if (i + 1 < stones.Count)
            {
                var b = stones[i + 1];
                (Twin[a.Spot], Twin[b.Spot]) = (b.Spot, a.Spot);
                TwinCloud[a.Spot] |= a.Mastery; TwinCloud[b.Spot] |= b.Mastery;
            }
            else
            {
                int far = Enumerable.Range(0, Surf.Length).Where(t => markable[t] && dist[t] != int.MaxValue && In(a, Level.Center(t).X, Level.Center(t).Y))
                    .DefaultIfEmpty(-1).MaxBy(t => t < 0 ? -1 : dist[t]);
                if (far >= 0 && far != a.Spot) { Twin[a.Spot] = far; TwinCloud[a.Spot] = a.Mastery; }
            }
        }
        foreach (var c in Towers.Where(t => t.Spell == Spell.SympatheticChime))
            c.Links.AddRange(Towers.Where(o => o != c && In(c, o.X, o.Y)).OrderBy(o => Sq(o.X - c.X) + Sq(o.Y - c.Y)).ThenBy(o => o.Tile).Take(c.Mastery ? 3 : 2));
        var helio = Towers.Where(t => t.Spell == Spell.HeliostatMirror).ToList();
        for (int i = 0; i < helio.Count; i++)
            for (int j = i + 1; j < helio.Count; j++)
                if (In(helio[i], helio[j].X, helio[j].Y) && In(helio[j], helio[i].X, helio[i].Y)) Cavities.Add((helio[i], helio[j]));
    }

    public void Step()
    {
        Fx.Clear();
        rxPrev.Clear(); rxPrev.AddRange(rx); rx.Clear();
        while (spawned < spawns.Length && spawns[spawned].Tick <= Tick) Spawn(spawns[spawned++]);
        UpdateTiles();
        tombs.Clear();
        tombs.AddRange(Enemies.Where(e => e.Entomber != null && e.Frozen > 0 && !e.Flying && !e.Dead));
        foreach (var e in Enemies) UpdateEnemy(e);
        UpdateFields();
        UpdateShots();
        foreach (var l in lobs) if (l.Tick == Tick) { derived = l.Derived; Land(l.Tower, l.Tile); derived = false; }
        lobs.RemoveAll(l => l.Tick <= Tick);
        foreach (var s in Sigils) if (s.Tick == Tick) { derived = derivedSigils.Remove(s); Pulse(s.Tower, s.Tile); derived = false; }
        Sigils.RemoveAll(s => s.Tick <= Tick);
        foreach (var t in Towers) UpdateTower(t);
        Cavity();
        derived = true;
        foreach (var (_, e, hit, _) in echoes.Where(x => x.Tick == Tick)) if (!e.Dead) { React(Reaction.Echo, e); Damage(e, hit, School.Time, Reaction.Echo); }
        echoes.RemoveAll(x => x.Tick <= Tick);
        DeathTriggers();
        derived = false;
        current = null;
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
        bool even = (Tick & 1) == 0;
        for (int t = 0; t < Surf.Length; t++)
        {
            if (Steam[t] > 0 && --Steam[t] == 0 && Surf[t] == Surface.Dry) Set(t, Surface.Wet, CondenseTicks);
            if (SurfT[t] > 0 && (even || !slowDecay[t]) && --SurfT[t] == 0) Set(t, Surf[t] == Surface.Ice ? Surface.Wet : Surface.Dry, Surf[t] == Surface.Ice ? CondenseTicks : 0);
            if (Surf[t] == Surface.Dry && Level.Map[t] == Terrain.Spring) Set(t, Surface.Wet, 0);
            if (Spike[t] > 0) Spike[t]--;
            if (Miasma[t] > 0) Miasma[t]--;
            if (Scald[t] > 0) Scald[t]--;
            if (Caltrop[t] > 0) Caltrop[t]--;
            if (Static[t] > 0) Static[t]--;
            if (Prism[t] > 0) Prism[t]--;
            if (Humid[t] > 0) Humid[t]--;
        }
    }

    /// Paints a tile. While a spell is landing, what it paints on a Waystone's tile appears on the linked tile too (Derived).
    void Set(int t, Surface s, int ticks)
    {
        Surf[t] = s; SurfT[t] = ticks;
        if (s != Surface.Dry && Twin[t] >= 0 && applying > 0 && !derived && markable[Twin[t]] && Level.Map[Twin[t]] != Terrain.Spring)
        {
            derived = true;
            Set(Twin[t], s, ticks);
            Fx.Add(new(FxKind.Tether, Level.Center(t).X, Level.Center(t).Y, Level.Center(Twin[t]).X, Level.Center(Twin[t]).Y, (int)School.Link));
            derived = false;
        }
    }

    int Dur(int ticks) => ticks * linger / 100;

    bool Markable(int t) => markable[t];
    bool Walk(int x, int y) => x >= 0 && y >= 0 && x < Level.W * Tile && y < Level.H * Tile && markable[Level.TileAt(x, y)];
    bool ConductiveTile(int t) => Surf[t] == Surface.Wet || Steam[t] > 0 || Spike[t] != 0 || Static[t] > 0 || Humid[t] > 0;
    int TileAt(Enemy e) => Level.TileAt(e.X, e.Y);
    bool In(Tower t, int x, int y) => Sq(x - t.X) + Sq(y - t.Y) <= Sq(t.Range);

    void MakeSteam(int t)
    {
        Cloud(Steam, t, Dur(SteamTicks));
        foreach (int n in Level.Neighbors(t)) if (Markable(n)) Cloud(Steam, n, Dur(SteamTicks));
    }

    void Cloud(int[] cloud, int t, int ticks)
    {
        cloud[t] = Math.Max(cloud[t], ticks);
        if (TwinCloud[t] && Twin[t] >= 0 && applying > 0 && !derived) cloud[Twin[t]] = Math.Max(cloud[Twin[t]], ticks);
    }

    void React(Reaction r, int x, int y)
    {
        Stats.Triggers[(int)r]++;
        Stats.Reactions++;
        rx.Add((x, y));
        Fx.Add(new(FxKind.React, x, y, x, y, (int)r));
    }
    void React(Reaction r, Enemy e) => React(r, e.X, e.Y);
    void React(Reaction r, int t) { var (x, y) = Level.Center(t); React(r, x, y); }

    void CastFx(Tower t, int x, int y) => Fx.Add(new(FxKind.Cast, t.X, t.Y, x, y, (int)t.Spell));

    // ---------- foes ----------

    void UpdateEnemy(Enemy e)
    {
        e.PX = e.X; e.PY = e.Y;
        if (e.Dead) return;
        if (e.Doll) { if (e.Proxy!.Dead || --e.Life <= 0) e.Dead = true; return; }
        if (e.Entomber != null && e.Frozen == 0) Break(e);
        int t = TileAt(e);
        bool entered = t != e.Tile, ground = !e.Flying, dilated = e.Dilated > 0, live = !dilated || (Tick & 1) == 0;
        e.Tile = t;
        if (e.Def.Tidebearer && e.Frozen == 0)
        {
            e.Soaked = SoakTicks;
            if (Surf[t] == Surface.Dry && Markable(t)) Set(t, Surface.Wet, WetTicks);
        }
        if (e.Frozen == 0 && (ground && Surf[t] == Surface.Wet || Steam[t] > 0)) e.Soaked = SoakTicks;
        if (ground && Surf[t] == Surface.Ember && e.Frozen == 0)
        {
            if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(t); React(Reaction.Boil, e); }
            else Ignite(e, BurnDamage);
        }
        if (ground && Surf[t] == Surface.Mire)
        {
            if (e.Burning > 0) { Set(t, Surface.Ember, EmberTicks); Detonate(e.X, e.Y, 100); }
            else e.Blighted = Math.Max(e.Blighted, BlightTicks);
        }
        if (Miasma[t] > 0 && e.Frozen == 0)
        {
            if (e.Burning > 0) { Miasma[t] = 0; Detonate(e.X, e.Y, 100); }
            else e.Blighted = Math.Max(e.Blighted, BlightTicks);
        }
        if (ground && Surf[t] == Surface.Pitch && e.Burning > 0) Flash(t);
        if (ground && entered && Caltrop[t] > 0)
        {
            e.Ironclad = IroncladTicks;
            if (Barbed[t]) e.Sunder = Math.Min(e.Def.Armor, e.Sunder + 1);
            Damage(e, 1, School.Iron, null, false, true);
        }
        if (Scald[t] > 0 && Tick % BlightEvery == 0) Damage(e, 3, School.Force, null, true, true);
        if (e.Footprints > 0 && --e.Footprints >= 0 && ground && e.Burning > 0 && Surf[t] == Surface.Dry && Markable(t)) Set(t, Surface.Ember, EmberTicks);
        if (e.Burning > 0 && e.Soaked > 0) { e.Burning = 0; e.Soaked = 0; MakeSteam(t); React(Reaction.Boil, e); }

        int rate = e.Rot > 0 ? RotRate : 1;
        if (e.Burning > 0)
        {
            if ((e.BurnClock -= rate) <= 0)
            {
                e.BurnClock = BurnEvery;
                Damage(e, e.BurnDmg, School.Flame, e.RedHot ? Reaction.RedHot : null, e.RedHot, true);
                foreach (var o in Enemies)
                    if (e.BurnDmg > 1 && o.Burning == 0 && o.Soaked == 0 && o.Frozen == 0 && !o.Dead && !o.Doll && Near(e, o, BurnSpread)) Ignite(o, e.BurnDmg - 1);
            }
            if (live && --e.Burning == 0) { e.BurnDmg = 0; e.RedHot = false; }
        }
        if (e.Blighted > 0)
        {
            if ((e.BlightClock -= rate) <= 0) { e.BlightClock = BlightEvery; Damage(e, 1, School.Blight, null, true, true); }
            if (live) e.Blighted--;
        }
        // Dilated: every state counts down at half speed, never stops.
        if (live)
        {
            if (e.Soaked > 0) e.Soaked--;
            if (e.Charged > 0) e.Charged--;
            if (e.Ironclad > 0) e.Ironclad--;
            if (e.ChillT > 0 && --e.ChillT == 0) e.Chill = 0;
            if (e.BondT > 0 && --e.BondT == 0) e.Bond = 0;
            if (e.LumT > 0 && --e.LumT == 0) e.Lum = 0;
            if (e.Ward > 0) e.Ward--;
            if (e.Rot > 0) e.Rot--;
            if (e.Grounded > 0) e.Grounded--;
            if (e.Pinned > 0) e.Pinned--;
            if (e.AnchorT > 0 && --e.AnchorT == 0) Snap(e);
            if (e.Stasis > 0 && --e.Stasis == 0) Release(e);
        }
        if (e.Dilated > 0) e.Dilated--;
        if (e.Frozen > 0) { if (live) e.Frozen--; return; }
        if (e.Dead || e.Stasis > 0 || e.Pinned > 0) return;

        int speed = e.Def.Speed * Math.Max(0, 100 - ChillSlowPct * e.Chill) / 100;
        if (Steam[t] > 0) speed = speed * (100 - SteamSlowPct) / 100;
        if (ground && Surf[t] == Surface.Mire) speed = speed * (100 - MireSlowPct) / 100;
        if (ground && Caltrop[t] > 0 && Barbed[t]) speed = speed * (100 - CaltropSlowPct) / 100;
        if (dilated) speed = speed * (100 - DilateSlowPct) / 100;
        // Nothing on foot walks through a tomb: it waits behind it.
        if (ground && tombs.Count > 0)
            foreach (var tomb in tombs)
                if (tomb != e && OnRoute(t, tomb.Tile) && Remaining(e) > Remaining(tomb))
                    speed = (int)Math.Max(0, Math.Min(speed, Remaining(e) - Remaining(tomb) - TombGap));
        Move(e, speed);
    }

    /// Does the road from tile a run through tile b?
    bool OnRoute(int a, int b)
    {
        for (int k = 0; a >= 0 && k < 400; k++, a = next[a])
        {
            if (a == b) return true;
            if (dist[a] <= dist[b]) return false;
        }
        return false;
    }

    /// Path segments run between adjacent tile centres, so every leg is axis-aligned.
    void Move(Enemy e, int step)
    {
        while (step > 0)
        {
            var (tx, ty) = Level.Center(e.To);
            int dx = tx - e.X, dy = ty - e.Y, d = Math.Abs(dx) + Math.Abs(dy);
            if (d > step) { e.X += Math.Sign(dx) * step; e.Y += Math.Sign(dy) * step; break; }
            e.X = tx; e.Y = ty; step -= d;
            if (dist[e.To] == 0) { Leak(e); return; }
            e.To = next[e.To];
        }
        if (e.Braced && Remaining(e) <= e.BracedUntil) e.Braced = false;
    }

    void Brace(Enemy e, long from) { e.Braced = true; e.BracedUntil = Math.Max(0, from - BraceStride); }

    /// The reverse of Move: walk back toward the spawn along the tiles that flow into this one. Returns what could not be walked.
    int Back(Enemy e, int step)
    {
        while (step > 0)
        {
            var (tx, ty) = Level.Center(e.To);
            int sx = Math.Sign(e.X - tx), sy = Math.Sign(e.Y - ty);
            if (sx == 0 && sy == 0)
            {
                int a = Prev(e.To);
                if (a < 0) return step;
                sx = a % Level.W - e.To % Level.W; sy = a / Level.W - e.To / Level.W;
            }
            int d = Tile - Math.Abs(e.X - tx) - Math.Abs(e.Y - ty);
            if (step < d) { e.X += sx * step; e.Y += sy * step; return 0; }
            e.X = tx + sx * Tile; e.Y = ty + sy * Tile; step -= d;
            e.To = Level.TileAt(e.X, e.Y);
        }
        return 0;
    }

    int Prev(int t)
    {
        foreach (int n in Level.Neighbors(t)) if (next[n] == t && markable[n]) return n;
        return -1;
    }

    /// Move along the path toward a point `rem` milli-tiles from the goal, at most `step`. Never past it.
    void Drag(Enemy e, long rem, int step)
    {
        if (e.Doll || e.Frozen > 0 || e.Stasis > 0) return;
        long r = Remaining(e);
        if (r < rem) Back(e, (int)Math.Min(step, rem - r));
        else if (r > rem) Move(e, (int)Math.Min(step, r - rem));
    }

    /// Tiles along the road: `up` toward the spawn, then this one, then `down` toward the gate, in that order.
    List<int> Road(int tile, int up, int down)
    {
        var line = new List<int> { tile };
        for (int k = 0, a = tile; k < up && (a = Prev(a)) >= 0; k++) line.Insert(0, a);
        for (int k = 0, a = tile; k < down && dist[a] > 0 && next[a] >= 0 && Markable(next[a]); k++) line.Add(a = next[a]);
        return line;
    }

    void Leak(Enemy e)
    {
        e.Dead = true;
        Stats.Leaks++;
        Stats.LivesLost += e.Def.Lives;
        Stats.Leaked[e.Def.Name] = Stats.Leaked.GetValueOrDefault(e.Def.Name) + 1;
        Fx.Add(new(FxKind.Leak, e.X, e.Y, e.X, e.Y, e.Def.Lives));
    }

    /// Weight against pulls and pushes: a Crushing Well's Gravity Anchor halves it.
    int Mass(Enemy e) => Towers.Any(t => t.Spell == Spell.GravityAnchor && t.Mastery && In(t, e.X, e.Y)) ? Math.Max(1, e.Def.Mass / 2) : e.Def.Mass;

    /// Falling blows strike harder inside a Gravity Anchor.
    int Vertical(int dmg, int x, int y) => Towers.Any(t => t.Spell == Spell.GravityAnchor && In(t, x, y)) ? dmg * VerticalPct / 100 : dmg;

    /// Shoves back down the road: Ironclad foes go the whole way (Magnetize), others by their weight, scaled by Potency.
    /// A foe that hits a dead end or stands against a Stone Wall is Wall-Slammed. Leaves the foe Braced until advancing 2 tiles.
    void Shove(Enemy e, int distance, int pot)
    {
        if (e.Doll || e.Braced) return;
        int tile = TileAt(e);
        int d = (e.Ironclad > 0 ? distance : distance / Mass(e)) * pot / 100;
        if (e.Ironclad > 0 && e.MagStamp != -1 - Tick) { e.MagStamp = -1 - Tick; React(Reaction.Magnetize, e); }
        long before = Remaining(e);
        // Ice and stasis hold a foe where it stands: it only slams if a wall is already at its back.
        int left = e.Frozen > 0 || e.Stasis > 0 ? 0 : Back(e, d);
        bool slammed = Blocked(e, left);
        if (slammed) Slam(e, pot);
        if (Remaining(e) > before || slammed) Brace(e, before);
        if (Remaining(e) > before && distance > GaleShove && Surf[tile] == Surface.Ice) Set(tile, Surface.Wet, Dur(WetTicks));
    }

    /// A shove ends against something: a Stone Wall beside the foe, or a dead end of the road (the spawn gate is open, not a wall).
    bool Blocked(Enemy e, int left) => left > 0 && Level.Map[TileAt(e)] != Terrain.Spawn || Level.Neighbors(TileAt(e)).Any(n => Wall[n]);

    void Slam(Enemy e, int pot)
    {
        React(Reaction.WallSlam, e);
        if (e.Frozen > 0) Shatter(e, SlamDamage * e.Def.Mass * pot / 100);
        else Damage(e, SlamDamage * e.Def.Mass * pot / 100, School.Force, Reaction.WallSlam);
    }

    void Ignite(Enemy e, int dmg)
    {
        if (e.Burning == 0) e.BurnClock = BurnEvery;
        e.Burning = BurnTicks;
        e.BurnDmg = Math.Min(BurnCap, Math.Max(e.BurnDmg, dmg));
        e.Chill = 0;
    }

    /// A Ward swallows the hit: cheap touches strip it.
    void Pop(Enemy e)
    {
        if (!e.Def.Ward || e.Ward > 0 || e.Dead) return;
        e.Ward = WardTicks;
        Stats.Warded++;
        Fx.Add(new(FxKind.Ward, e.X, e.Y, e.X, e.Y, e.Id));
    }

    /// dot: a burn or rot tick, which neither cracks ice nor is a hit. unwarded: passes through a Ward.
    void Damage(Enemy e, int hit, School s, Reaction? r = null, bool pierce = false, bool dot = false, bool unwarded = false)
    {
        if (e.Doll) e = e.Proxy!;
        if (e.Dead || hit <= 0) return;
        if (e.Stasis > 0) { e.Held += hit; if (r != null) e.HeldRx++; return; }
        if (!unwarded && e.Def.Ward && e.Ward == 0) { Pop(e); return; }
        if (e.Frozen > 0 && !dot && r == null && ++e.Cracks >= BrittleHits)
        {
            e.Frozen = 0; e.Cracks = 0;
            hit = hit * BrittlePct / 100;
            r = Reaction.Brittle;
            React(Reaction.Brittle, e);
        }
        int raw = pierce ? hit : Math.Max(1, hit - e.Armor), blocked = hit - raw;
        int dealt = Math.Min(raw, e.Hp);
        e.Hp -= dealt;
        if (r is { } rr)
        {
            Stats.Reaction[(int)rr] += dealt; Stats.ReactionBlocked[(int)rr] += blocked;
            if (rr != Reaction.Echo && e.Echo > 0 && !derived && applying > 0) { e.Echo--; echoes.Add((Tick + EchoTicks, e, hit, rr)); }
        }
        else { Stats.School[(int)s] += dealt; Stats.SchoolBlocked[(int)s] += blocked; }
        if (e.Hp > 0) return;
        e.Dead = true;
        Stats.Kills++;
        if (r != null) Stats.ReactionKills++;
        Fx.Add(new(FxKind.Death, e.X, e.Y, e.X, e.Y, e.Id));
        deaths.Add((e, raw - dealt, s == School.Iron || r is Reaction.Shatter or Reaction.Detonate, derived));
    }

    /// Deaths feed Spore Pods, carry overkill down Martyr's Knots and pass on septic rot. A death caused by a Derived blow
    /// triggers nothing.
    void DeathTriggers()
    {
        for (int i = 0; i < deaths.Count; i++)
        {
            var (e, overkill, sunders, fromDerived) = deaths[i];
            if (e.Doll || fromDerived) continue;
            var pods = Towers.Where(p => p.Spell == Spell.SporePod).ToList();
            var fed = pods.Where(p => In(p, e.X, e.Y)).ToList();
            if (e.Spored && fed.Count == 0 && pods.MinBy(p => (Sq(p.X - e.X) + Sq(p.Y - e.Y), p.Tile)) is { } nearest) fed.Add(nearest);
            foreach (var pod in fed) if (++pod.Charge >= PodBloom) Burst(pod);
            if (e.Martyr is { Dead: false } boss && overkill > 0)
            {
                Fx.Add(new(FxKind.Tether, e.X, e.Y, boss.X, boss.Y, (int)School.Link));
                React(Reaction.Mirror, boss);
                if (sunders && e.Knot?.Mastery == true) boss.Sunder = Math.Min(boss.Def.Armor, boss.Sunder + SunderPerHit);
                Damage(boss, overkill, School.Link, null, true);
            }
            if (e.Septic && e.Blighted > 0 && Enemies.Where(o => o != e && !o.Dead && !o.Doll && Near(e, o, 1500)).MinBy(o => (Sq(o.X - e.X) + Sq(o.Y - e.Y), o.Id)) is { } heir)
            {
                heir.Blighted = Math.Max(heir.Blighted, e.Blighted);
                Fx.Add(new(FxKind.Tether, e.X, e.Y, heir.X, heir.Y, (int)School.Blight));
            }
        }
        deaths.Clear();
    }

    static bool Near(Enemy a, Enemy b, long r) => Near(a.X, a.Y, b, r);
    static bool Near(int x, int y, Enemy b, long r) => Sq(x - b.X) + Sq(y - b.Y) <= r * r;
    static long Sq(long v) => v * v;
    long Remaining(Enemy e) { if (e.Doll) e = e.Proxy!; var (x, y) = Level.Center(e.To); return (long)dist[e.To] * Tile + Math.Abs(x - e.X) + Math.Abs(y - e.Y); }
    long Remaining(int t) => (long)dist[t] * Tile;

    // Rewind Pendulum: back to the anchor, and with Split Second the clouds the foe dragged along come too.
    void Snap(Enemy e)
    {
        if (e.Dead) return;
        int from = TileAt(e), to = Level.TileAt(e.AnchorX, e.AnchorY);
        Fx.Add(new(FxKind.Cast, e.X, e.Y, e.AnchorX, e.AnchorY, (int)Spell.RewindPendulum));
        (e.X, e.Y, e.To) = (e.AnchorX, e.AnchorY, e.AnchorTo);
        (e.PX, e.PY) = (e.X, e.Y);
        if (e.Anchorer?.Mastery == true && from != to)
            foreach (var cloud in new[] { Steam, Miasma })
                if (cloud[from] > 0) { cloud[to] = Math.Max(cloud[to], cloud[from]); cloud[from] = 0; }
        e.Anchorer = null;
    }

    // Stasis Dial: what was held lands as one blow; with Singularity Fuse, a law caught inside echoes it.
    void Release(Enemy e)
    {
        int held = e.Held, laws = e.HeldRx;
        e.Held = e.HeldRx = 0;
        Fx.Add(new(FxKind.Cast, e.X, e.Y, e.X, e.Y, (int)Spell.StasisDial));
        Damage(e, held, School.Time, null, false, false, true);
        if (laws > 0 && e.Stiller?.Mastery == true && !e.Dead) echoes.Add((Tick + EchoTicks, e, held, Reaction.Echo));
        e.Stiller = null;
    }

    // Cryo-Tomb: the block breaks; a Mirror Sarcophagus sprays chill and leaves Ice.
    void Break(Enemy e)
    {
        var by = e.Entomber!;
        e.Entomber = null;
        if (!by.Mastery) return;
        var prev = current;
        current = by;
        foreach (var o in Enemies) if (o != e && !o.Dead && !o.Doll && Near(e, o, 1500)) FrostBody(o, 0, 1);
        int t = TileAt(e);
        if (Markable(t) && Surf[t] != Surface.Ember) Set(t, Surface.Ice, IceTicks);
        Fx.Add(new(FxKind.Nova, e.X, e.Y, e.X, e.Y, (int)Spell.CryoTomb));
        current = prev;
    }

    void Shatter(Enemy e, int dmg)
    {
        e.Frozen = 0; e.Cracks = 0;
        int burst = dmg * ShatterPct / 100;
        React(Reaction.Shatter, e);
        Damage(e, burst, School.Iron, Reaction.Shatter, true);
        foreach (var o in Enemies) if (o != e && !o.Dead && !o.Doll && Near(e, o, ShrapnelReach)) Damage(o, burst / 2, School.Iron, Reaction.Shatter);
    }

    // ---------- fields and shots ----------

    void UpdateFields()
    {
        foreach (var w in Fields)
        {
            derived = w.Derived;
            if (w.Spell == Spell.MonsoonSpire)
            {
                if (w.Tower.Mastery)
                {
                    // The eye drifts toward the thickest crowd near it.
                    var crowd = Enemies.Where(o => !o.Dead && !o.Doll && Near(w.X, w.Y, o, 2 * w.Radius)).ToList();
                    if (crowd.Count > 0)
                    {
                        long cx = crowd.Sum(o => (long)o.X) / crowd.Count, cy = crowd.Sum(o => (long)o.Y) / crowd.Count;
                        w.X += (int)Math.Clamp(cx - w.X, -40, 40); w.Y += (int)Math.Clamp(cy - w.Y, -40, 40);
                    }
                }
                if ((w.Max - w.Life) % SquallEvery == 0)
                {
                    Begin(w.X, w.Y);
                    Gather(w.X, w.Y, w.Radius, 0, 0);
                    Apply(w.Tower);
                }
                w.Life--;
                continue;
            }
            long rem = Remaining(w.Tile);
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Doll || e.Frozen > 0 || !Near(w.X, w.Y, e, w.Radius)) continue;
                if (e.Def.Flying) e.Grounded = GroundTicks;
                int pull = WellPull / Mass(e);
                if (e.Ironclad > 0)
                {
                    pull = 2 * WellPull;
                    if (e.MagStamp != w.Id) { e.MagStamp = w.Id; React(Reaction.Magnetize, e); }
                }
                Drag(e, rem, pull);
            }
            if (--w.Life > 0) continue;
            Begin(w.X, w.Y);
            Gather(w.X, w.Y, w.Radius, 0, 0);
            Fx.Add(new(FxKind.Collapse, w.X, w.Y, w.X, w.Y, w.Radius));
            Apply(w.Tower);
        }
        derived = false;
        Fields.RemoveAll(w => w.Life <= 0);
    }

    /// Sparks skitter along the ground and rebound off whatever is not road; Ball Lightning glides through everything.
    void UpdateShots()
    {
        for (int i = 0; i < Shots.Count; i++)
        {
            var s = Shots[i];
            derived = s.Derived;
            if (s.Spell == Spell.Spark)
            {
                bool bx = !Walk(s.X + s.VX, s.Y), by = !Walk(s.X, s.Y + s.VY);
                if (!bx && !by && !Walk(s.X + s.VX, s.Y + s.VY)) bx = by = true;
                if (bx || by)
                {
                    if (s.Tower.Mastery && !s.Derived && bx != by)
                        Shots.Add(new Shot { Tower = s.Tower, Spell = s.Spell, Id = ++seq, X = s.X, Y = s.Y, VX = bx ? s.VX : -s.VX, VY = by ? s.VY : -s.VY, Life = s.Life, Derived = true });
                    if (bx) s.VX = -s.VX;
                    if (by) s.VY = -s.VY;
                    s.Bounces++;
                    s.Hit.Clear();
                }
                else { s.X += s.VX; s.Y += s.VY; }
                foreach (var e in Enemies)
                    if (!e.Dead && !e.Flying && !s.Hit.Contains(e.Id) && Near(s.X, s.Y, e, SparkReach))
                    {
                        s.Hit.Add(e.Id);
                        Begin(s.X, s.Y);
                        hitBodies.Add(e);
                        hitTiles.Add(TileAt(e));
                        Apply(s.Tower);
                    }
            }
            else
            {
                s.X += s.VX; s.Y += s.VY;
                int t = s.X >= 0 && s.Y >= 0 && s.X < Level.W * Tile && s.Y < Level.H * Tile ? Level.TileAt(s.X, s.Y) : -1;
                if (t < 0) s.Life = 0;
                else
                {
                    if (s.Tower.Mastery && Markable(t)) Static[t] = Math.Max(Static[t], StaticTicks);
                    if (s.Life % BallEvery == 0)
                    {
                        Begin(s.X, s.Y);
                        foreach (var e in Enemies) if (!e.Dead && Near(s.X, s.Y, e, BallReach)) hitBodies.Add(e);
                        if (Markable(t)) hitTiles.Add(t);
                        foreach (var e in hitBodies) Pop(e);
                        if (hitBodies.Count > 0 || ConductiveTile(t)) Apply(s.Tower);
                    }
                }
            }
            s.Life--;
        }
        derived = false;
        Shots.RemoveAll(s => s.Life <= 0);
    }

    // ---------- towers ----------

    void UpdateTower(Tower t)
    {
        current = t;
        Always(t);
        if (t.Ready > 0)
        {
            t.Ready -= 1 + (Tick % HasteEvery == 0 ? t.Haste : 0);
            if (t.Ready > 0) return;
            t.Ready = 0;
        }
        if (t.Socket.Has(Support.Trigger) && !rx.Concat(rxPrev).Any(p => Sq(p.X - t.X) + Sq(p.Y - t.Y) <= Sq(TriggerReach))) return;
        int laws = Stats.Reactions;
        if (!Cast(t)) return;
        t.Ready = t.Cooldown;
        t.Casts++;
        // Light for the Monoliths near it, and a law set off wakes whatever is chimed to this tower.
        foreach (var m in Towers) if (m.Spell == Spell.EclipseMonolith && m != t && Sq(m.X - t.X) + Sq(m.Y - t.Y) <= Sq(3 * Tile)) m.Charge = Math.Min(400, m.Charge + LightPerCast);
        // Only a Direct cast rings a Chime: a Sundial's cast is always a replay.
        if (Stats.Reactions == laws || t.Spell == Spell.SundialPrism) return;
        var receivers = Towers.Where(c => c.Spell == Spell.SympatheticChime && c.Links.Count > 1 && c.Links[0] == t).SelectMany(c => c.Links.Skip(1)).ToList();
        if (t.Socket.Resonance && t.Socket.Infusion == Spell.SympatheticChime)
            receivers.AddRange(Towers.Where(o => o != t).OrderBy(o => Sq(o.X - t.X) + Sq(o.Y - t.Y)).ThenBy(o => o.Tile).Take(1));
        if (receivers.Count == 0) return;
        derived = true;
        foreach (var r in receivers)
        {
            Fx.Add(new(FxKind.Cast, t.X, t.Y, r.X, r.Y, (int)Spell.SympatheticChime));
            current = r;
            Cast(r);
        }
        derived = false;
    }

    /// What a tower does every tick, whatever its cooldown: traps spring, wires watch, the sweeper turns, an Anchor holds.
    void Always(Tower t)
    {
        if (t.Wait > 0) t.Wait--;
        switch (t.Spell)
        {
            case Spell.IcicleEaves when t.Charge > 0 && t.Wait == 0 && t.Spot >= 0 && Enemies.Any(e => !e.Dead && !e.Doll && TileAt(e) == t.Spot):
                t.Charge--;
                t.Wait = IcicleWait;
                Begin(Level.Center(t.Spot).X, Level.Center(t.Spot).Y);
                hitTiles.Add(t.Spot);
                hitBodies.AddRange(Enemies.Where(e => !e.Dead && TileAt(e) == t.Spot));
                CastFx(t, fx, fy);
                Apply(t);
                break;
            case Spell.GuillotinePendulum when t.Charge > 0 && t.Spot >= 0 && Enemies.Any(e => !e.Dead && !e.Doll && !e.Flying && TileAt(e) == t.Spot):
                t.Charge = 0;
                t.Ready = t.Cooldown;
                Begin(Level.Center(t.Spot).X, Level.Center(t.Spot).Y);
                hitTiles.Add(t.Spot);
                hitBodies.AddRange(Enemies.Where(e => !e.Dead && !e.Flying && TileAt(e) == t.Spot));
                CastFx(t, fx, fy);
                Apply(t);
                break;
            case Spell.StaticCage: Tripwire(t); break;
            case Spell.CoronaSweeper: t.Angle = (t.Angle + SweepStep) % 3600; break;
            case Spell.GravityAnchor:
                foreach (var e in Enemies) if (e.Def.Flying && !e.Dead && In(t, e.X, e.Y)) e.Grounded = Math.Max(e.Grounded, 2);
                break;
            case Spell.EclipseMonolith: if (Tick % 4 == 0) t.Charge = Math.Min(400, t.Charge + 1); break;
        }
    }

    /// Two facing Heliostats: whatever crosses between them grows brighter.
    void Cavity()
    {
        if (Tick % 4 != 0) return;
        foreach (var (a, b) in Cavities)
        {
            long ax = b.X - a.X, ay = b.Y - a.Y, a2 = Math.Max(1, ax * ax + ay * ay);
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Doll) continue;
                long ox = e.X - a.X, oy = e.Y - a.Y, dot = ox * ax + oy * ay, cross = ox * ay - oy * ax;
                if (dot >= 0 && dot <= a2 && cross * cross <= Sq(LanceWidth) * a2) { e.Lum = Math.Min(LumMax, e.Lum + 1); e.LumT = LumTicks; }
            }
        }
    }

    /// The foes a tower would strike, best first. Each spell picks by its own rule; most take the one nearest the gate.
    List<Enemy> Targets(Tower t)
    {
        var sp = t.Spell;
        bool dolls = sp is not (Spell.ChainHarpoon or Spell.OrbitalSling or Spell.CryoTomb or Spell.StasisDial or Spell.RewindPendulum
            or Spell.MartyrsKnot or Spell.QuarryEffigy or Spell.VitriolVat or Spell.PutrefactionNeedle);
        var near = Enemies.Where(e => !e.Dead && (dolls || !e.Doll) && In(t, e.X, e.Y));
        if (sp == Spell.StasisDial) near = near.Where(e => e.Stasis == 0);
        if (sp == Spell.CryoTomb) near = near.Where(e => e.Entomber == null);
        IOrderedEnumerable<Enemy> order = sp switch
        {
            Spell.VitriolVat => near.OrderByDescending(e => e.Armor).ThenBy(Remaining),
            Spell.MartyrsKnot => near.Where(e => e.Martyr == null).OrderBy(e => e.Hp).ThenBy(Remaining),
            Spell.QuarryEffigy => near.OrderByDescending(e => e.Hp).ThenBy(Remaining),
            Spell.OrbitalSling => near.OrderBy(e => e.Braced ? 1 : 0).ThenBy(e => e.Ironclad > 0 ? 0 : e.Def.Mass).ThenBy(Remaining),
            Spell.ChainHarpoon => near.OrderBy(e => e.Braced ? 1 : 0).ThenBy(Remaining),
            _ => near.OrderBy(Remaining),
        };
        return order.ThenBy(e => e.Id).Take(t.Def.Aimed ? t.Targets : 1).ToList();
    }

    void Begin(int x, int y) { hitTiles.Clear(); hitBodies.Clear(); (fx, fy) = (x, y); }
    void OnTiles(bool flying) { foreach (var e in Enemies) if (!e.Dead && (flying || !e.Flying) && hitTiles.Contains(TileAt(e)) && !hitBodies.Contains(e)) hitBodies.Add(e); }

    /// One cast. False when the spell holds: nothing in reach, or nothing to feed on.
    bool Cast(Tower t)
    {
        var sp = t.Spell;
        bool m = t.Mastery;
        switch (sp)
        {
            case Spell.TwinWaystone or Spell.SympatheticChime or Spell.MetronomeSpire or Spell.SporePod: return false;
            case Spell.IcicleEaves: if (t.Charge < Icicles) t.Charge++; return true;
            case Spell.GuillotinePendulum: t.Charge = 1; return false;
            case Spell.PitchFuse: return Creep(t, s => Surf[s] == Surface.Dry, m);
            case Spell.GlacierShelf:
                if (m && t.Creep++ % 4 == 0)
                    foreach (var e in Enemies) if (!e.Dead && !e.Flying && !e.Doll && In(t, e.X, e.Y) && Surf[TileAt(e)] == Surface.Ice) FrostBody(e, 0, 1);
                return Creep(t, s => Surf[s] == Surface.Dry || m && Surf[s] == Surface.Wet, true);
            case Spell.OozeTrench:
                if (t.Spot < 0) return false;
                t.Creep = Math.Min(t.Creep + 1, OozeCreep + (m ? 2 : 0));
                Begin(Level.Center(t.Spot).X, Level.Center(t.Spot).Y);
                hitTiles.AddRange(Road(t.Spot, 0, t.Creep));
                OnTiles(false);
                Fx.Add(new(FxKind.Mire, fx, fy, fx, fy, (t.Creep + 1) * Tile / 2));
                Apply(t);
                return true;
            case Spell.CaltropForge:
                Begin(t.X, t.Y);
                for (int s = 0; s < Surf.Length; s++) if (Markable(s) && In(t, Level.Center(s).X, Level.Center(s).Y)) hitTiles.Add(s);
                OnTiles(false);
                CastFx(t, t.X, t.Y);
                Apply(t);
                return true;
            case Spell.AetherTrough: return Siphon(t);
            case Spell.SundialPrism:
                if (t.Recorded == null || t.Spot < 0) return true;
                var rec = t.Recorded;
                Begin(Level.Center(t.Spot).X, Level.Center(t.Spot).Y);
                hitTiles.AddRange(m ? Road(t.Spot, 0, 1) : [t.Spot]);
                OnTiles(true);
                CastFx(t, fx, fy);
                bool was = derived;
                derived = true;
                Apply(rec);
                derived = was;
                current = t;
                return true;
            case Spell.TeslaCapacitor:
                if (t.Charge < TeslaMin) return false;
                Begin(t.X, t.Y);
                foreach (var e in Enemies) if (!e.Dead && (e.Conductive || ConductiveTile(TileAt(e))) && In(t, e.X, e.Y)) hitBodies.Add(e);
                for (int s = 0; s < Surf.Length; s++) if (Markable(s) && ConductiveTile(s) && In(t, Level.Center(s).X, Level.Center(s).Y)) hitTiles.Add(s);
                if (hitBodies.Count == 0) return false;
                t.Fuel = t.Charge;
                t.Charge = 0;
                CastFx(t, t.X, t.Y);
                Apply(t);
                return true;
            case Spell.StaticCage:
                // Re-string the wire to whatever stands nearest: an Iron Spike or another tower in range.
                t.Anchors.Clear();
                var anchors = Enumerable.Range(0, Surf.Length).Where(s => Spike[s] != 0 && In(t, Level.Center(s).X, Level.Center(s).Y))
                    .Concat(Towers.Where(o => o != t && In(t, o.X, o.Y)).Select(o => o.Tile));
                t.Anchors.AddRange(anchors.OrderBy(s => Sq(Level.Center(s).X - t.X) + Sq(Level.Center(s).Y - t.Y)).ThenBy(s => s).Take(m ? 2 : 1));
                if (m && t.Anchors.Count == 2)
                {
                    var (ax, ay) = Level.Center(t.Anchors[0]); var (bx, by) = Level.Center(t.Anchors[1]);
                    int cx = (t.X + ax + bx) / 3, cy = (t.Y + ay + by) / 3, c = Level.TileAt(cx, cy);
                    if (Markable(c) && dist[c] != int.MaxValue)
                        foreach (var e in Enemies) if (!e.Dead && Inside(e, (t.X, t.Y), (ax, ay), (bx, by))) Drag(e, Remaining(c), 300 / Mass(e));
                }
                return true;
            case Spell.CoronaSweeper:
                Begin(t.X, t.Y);
                for (int arm = 0; arm < (m ? 2 : 1); arm++)
                {
                    int a = (t.Angle + arm * 1800) % 3600;
                    Line(t, Cos[a], Sin[a], t.Range, LanceWidth, false, out _, out _);
                    if (mirrors.Count > 0) Relay(t, hitBodies.Select(e => e.Lum).DefaultIfEmpty(0).Max(), [.. mirrors]);
                }
                Flashes(t, 1000);
                if (hitBodies.Count == 0) return true;
                Apply(t);
                return true;
            case Spell.EclipseMonolith:
                var (dx, dy) = Bearing[t.Socket.Aim];
                Begin(t.X, t.Y);
                Line(t, dx, dy, (Level.W + Level.H) * Tile, LanceWidth, false, out int ex, out int ey);
                if (mirrors.Count > 0) Relay(t, LumMax / 2, [.. mirrors]);
                if (hitBodies.Count == 0) return false;
                if (m) Flashes(t, RefractReach / 2);
                t.Fuel = t.Charge / 4;
                t.Charge = 0;
                CastFx(t, ex, ey);
                Apply(t);
                return true;
            case Spell.BrimstoneBrazier or Spell.DewBell or Spell.RimeNova or Spell.AbsoluteZero or Spell.GravityAnchor:
                if (sp != Spell.GravityAnchor && !Enemies.Any(e => !e.Dead && In(t, e.X, e.Y))) return false;
                Begin(t.X, t.Y);
                Gather(t.X, t.Y, t.Range, 0, 0);
                if (sp == Spell.RimeNova) Fx.Add(new(FxKind.Nova, t.X, t.Y, t.X, t.Y, (int)sp)); else CastFx(t, t.X, t.Y);
                Apply(t);
                return true;
            case Spell.BackdraftCrucible:
                Begin(t.X, t.Y);
                Gather(t.X, t.Y, t.Range, 0, 0);
                int heat = hitBodies.Sum(e => e.Burning > 0 ? e.BurnDmg + (e.RedHot ? 3 : 0) : 0) + 2 * hitTiles.Count(s => Surf[s] == Surface.Ember);
                if (heat == 0 || hitBodies.Count == 0) return false;
                if (m && t.Spot >= 0) foreach (var e in hitBodies) if (e.Burning > 0) Drag(e, Remaining(t.Spot), Tile);
                CastFx(t, t.X, t.Y);
                Apply(t);
                return true;
            case Spell.AnvilBell:
                Begin(t.X, t.Y);
                foreach (var e in Enemies) if (!e.Dead && !e.Doll && e.Ironclad > 0 && In(t, e.X, e.Y)) hitBodies.Add(e);
                for (int s = 0; s < Surf.Length; s++) if (Spike[s] != 0 && In(t, Level.Center(s).X, Level.Center(s).Y)) hitTiles.Add(s);
                if (hitBodies.Count + hitTiles.Count == 0) return false;
                CastFx(t, t.X, t.Y);
                Apply(t);
                return true;
        }
        var targets = Targets(t);
        if (targets.Count == 0) return false;
        bool fired = false;
        foreach (var target in targets) fired |= Strike(t, target);
        return fired;
    }

    /// An aimed cast at one foe.
    bool Strike(Tower t, Enemy target)
    {
        var sp = t.Spell;
        bool m = t.Mastery;
        int tile = TileAt(target);
        Begin(target.X, target.Y);
        switch (sp)
        {
            case Spell.TideBasin:
                lobs.Add((Tick + LobTicks, t, tile, derived));
                Fx.Add(new(FxKind.Lob, t.X, t.Y, target.X, target.Y, (int)sp));
                return true;
            case Spell.HourglassSigil:
                Sigils.Add((Tick + SigilTicks, t, tile));
                if (derived) derivedSigils.Add((Tick + SigilTicks, t, tile));
                Fx.Add(new(FxKind.Sigil, t.X, t.Y, Level.Center(tile).X, Level.Center(tile).Y, (int)sp));
                return true;
            case Spell.SingularityWell or Spell.MonsoonSpire:
                var (wx, wy) = sp == Spell.SingularityWell ? Level.Center(tile) : (target.X, target.Y);
                int life = sp == Spell.SingularityWell ? Math.Max(4, t.Cooldown * WellLifePct / 100) : Dur2(t, SquallTicks);
                int radius = (sp == Spell.SingularityWell ? WellRadius + (m ? Tile : 0) : SquallRadius) + t.Area;
                Fields.Add(new Field { Tower = t, Id = ++seq, X = wx, Y = wy, Tile = tile, Radius = radius, Life = life, Max = life, Derived = derived });
                Fx.Add(new(sp == Spell.SingularityWell ? FxKind.Well : FxKind.Cast, t.X, t.Y, wx, wy, (int)sp));
                return true;
            case Spell.Spark or Spell.BallLightning:
                int sx = sp == Spell.Spark && t.Spot >= 0 ? Level.Center(t.Spot).X : t.X, sy = sp == Spell.Spark && t.Spot >= 0 ? Level.Center(t.Spot).Y : t.Y;
                long ddx = target.X - sx, ddy = target.Y - sy, d = Math.Max(1, (long)Math.Sqrt(ddx * ddx + ddy * ddy));
                int speed = sp == Spell.Spark ? SparkSpeed : BallSpeed;
                Shots.Add(new Shot { Tower = t, Spell = sp, Id = ++seq, X = sx, Y = sy, VX = (int)(ddx * speed / d), VY = (int)(ddy * speed / d),
                    Life = sp == Spell.Spark ? SparkTicks : BallTicks, Derived = derived });
                CastFx(t, target.X, target.Y);
                return true;
            case Spell.KilnLance or Spell.MaelstromSiphon:
                if (sp == Spell.MaelstromSiphon)
                {
                    int drunk = 0;
                    for (int s = 0; s < Surf.Length; s++)
                    {
                        if (!In(t, Level.Center(s).X, Level.Center(s).Y)) continue;
                        if (Surf[s] == Surface.Wet) { drunk++; if (Level.Map[s] != Terrain.Spring) Set(s, Surface.Dry, 0); }
                        if (m && Steam[s] > 0) { drunk++; Steam[s] = 0; }
                    }
                    if (drunk == 0) return false;
                    t.Fuel = drunk;
                }
                Line(t, target.X - t.X, target.Y - t.Y, sp == Spell.MaelstromSiphon && m ? 3 * t.Range : t.Range, LineWidth, sp == Spell.KilnLance && !m, out int lx, out int ly);
                CastFx(t, lx, ly);
                break;
            case Spell.DragonsBreath or Spell.GaleBellows:
                Gather(t.X, t.Y, t.Range, target.X - t.X, target.Y - t.Y);
                Fx.Add(new(sp == Spell.DragonsBreath ? FxKind.Cone : FxKind.Cast, t.X, t.Y, target.X, target.Y, (int)sp));
                break;
            case Spell.CrucibleSpike:
                hitTiles.Add(tile);
                if (t.Area > 0) hitTiles.AddRange(Level.Neighbors(tile).Where(Markable));
                hitBodies.AddRange(Enemies.Where(e => !e.Dead && hitTiles.Contains(TileAt(e))));
                Fx.Add(new(FxKind.Spike, t.X, t.Y, target.X, target.Y, (int)sp));
                break;
            case Spell.FateTether:
                hitBodies.Add(target);
                int links = (m ? 5 : BondLinks) + (t.Targets - 1) + (t.Area > 0 ? 1 : 0), reach = BondReach + t.Area;
                for (var last = target; hitBodies.Count < links;)
                {
                    var nx = Enemies.Where(o => !o.Dead && !o.Doll && !hitBodies.Contains(o) && Near(last, o, reach)).MinBy(o => (Sq(o.X - last.X) + Sq(o.Y - last.Y), o.Id));
                    if (nx == null) break;
                    Fx.Add(new(FxKind.Tether, last.X, last.Y, nx.X, nx.Y, (int)School.Link));
                    hitBodies.Add(last = nx);
                }
                hitTiles.AddRange(hitBodies.Select(TileAt).Distinct());
                Fx.Add(new(FxKind.Tether, t.X, t.Y, target.X, target.Y, (int)School.Link));
                break;
            case Spell.SluiceGate:
                hitTiles.AddRange(Road(tile, SluiceReach, SluiceReach));
                OnTiles(m);
                CastFx(t, target.X, target.Y);
                break;
            case Spell.PlagueCenser:
                hitTiles.Add(tile);
                foreach (int n in Level.Neighbors(tile)) if (Markable(n)) hitTiles.Add(n);
                if (m && Surf[tile] == Surface.Wet)
                    foreach (int n in hitTiles.ToArray()) foreach (int nn in Level.Neighbors(n)) if (Markable(nn) && !hitTiles.Contains(nn)) hitTiles.Add(nn);
                OnTiles(true);
                CastFx(t, target.X, target.Y);
                break;
            case Spell.ChainHarpoon:
                hitBodies.Add(target);
                if (m)
                {
                    long ax = target.X - t.X, ay = target.Y - t.Y, a2 = Math.Max(1, ax * ax + ay * ay);
                    var second = Enemies.Where(o => !o.Dead && !o.Doll && o != target).Where(o =>
                    {
                        long ox = o.X - t.X, oy = o.Y - t.Y, dot = ox * ax + oy * ay, cross = ox * ay - oy * ax;
                        return dot > 0 && dot <= a2 * 3 / 2 && cross * cross <= Sq(LineWidth * 2) * a2;
                    }).MinBy(o => (Sq(o.X - target.X) + Sq(o.Y - target.Y), o.Id));
                    if (second != null) hitBodies.Add(second);
                }
                hitTiles.Add(tile);
                CastFx(t, target.X, target.Y);
                break;
            case Spell.MartyrsKnot:
                var boss = Enemies.Where(o => !o.Dead && !o.Doll && o != target && In(t, o.X, o.Y)).OrderByDescending(o => o.Hp).ThenBy(o => o.Id).FirstOrDefault();
                if (boss == null || boss.Hp <= target.Hp) return false;
                hitBodies.Add(target); hitBodies.Add(boss);
                Fx.Add(new(FxKind.Tether, target.X, target.Y, boss.X, boss.Y, (int)School.Link));
                break;
            case Spell.QuarryEffigy:
                foreach (var old in t.Dolls) old.Dead = true;
                t.Dolls.Clear();
                foreach (int spot in DollSpots(t))
                {
                    var (dx, dy) = Level.Center(spot);
                    var doll = new Enemy { Id = nextId++, Def = Doll, Hp = Doll.Hp, X = dx, Y = dy, PX = dx, PY = dy, To = spot, Tile = spot, Proxy = target, Life = Dur2(t, EffigyTicks) };
                    Enemies.Add(doll);
                    t.Dolls.Add(doll);
                    Fx.Add(new(FxKind.Cast, t.X, t.Y, dx, dy, (int)sp));
                    Fx.Add(new(FxKind.Tether, dx, dy, target.X, target.Y, (int)School.Link));
                }
                hitBodies.Add(target);
                break;
            default:
                // A single foe: bolt, beam, needle, drip, tomb, dial, pendulum, sling.
                hitBodies.Add(target);
                hitTiles.Add(tile);
                if (sp == Spell.LightningBolt) Fx.Add(new(FxKind.Bolt, t.X, t.Y, target.X, target.Y, (int)sp));
                else if (sp is Spell.SolarLens or Spell.HeliostatMirror or Spell.ChromaticPrism) Fx.Add(new(FxKind.Beam, t.X, t.Y, target.X, target.Y, target.Lum));
                else CastFx(t, target.X, target.Y);
                if (sp is Spell.SolarLens or Spell.ChromaticPrism or Spell.HeliostatMirror) Optics(t, target);
                break;
        }
        Apply(t);
        return true;
    }

    int Dur2(Tower t, int ticks) => ticks * t.Linger / 100;

    /// Where a Quarry Effigy raises its dolls: the road beside it, and with Twin Idol a second stretch at least two tiles off.
    IEnumerable<int> DollSpots(Tower t)
    {
        if (t.Spot < 0) yield break;
        yield return t.Spot;
        if (!t.Mastery) yield break;
        var (sx, sy) = Level.Center(t.Spot);
        int other = Enumerable.Range(0, Surf.Length).Where(s => Markable(s) && Sq(Level.Center(s).X - sx) + Sq(Level.Center(s).Y - sy) >= Sq(2 * Tile))
            .DefaultIfEmpty(-1).MinBy(s => s < 0 ? long.MaxValue : Sq(Level.Center(s).X - t.X) + Sq(Level.Center(s).Y - t.Y));
        if (other >= 0) yield return other;
    }

    /// The light of an Astral beam: Solar Lance pierces, Ice and iron glance it on (Refract), Steam sprays it (Scatter), a
    /// Chromatic Prism fans it, and any Heliostat in reach catches and splits it.
    void Optics(Tower t, Enemy target)
    {
        int tile = TileAt(target);
        carry = 0;
        if (t.Spell == Spell.SolarLens && t.Mastery)
        {
            long ax = target.X - t.X, ay = target.Y - t.Y, a2 = Math.Max(1, ax * ax + ay * ay);
            foreach (var o in Enemies)
            {
                if (o.Dead || o == target) continue;
                long ox = o.X - t.X, oy = o.Y - t.Y, dot = ox * ax + oy * ay, cross = ox * ay - oy * ax;
                if (dot > 0 && dot * dot <= Sq(t.Range) * a2 && cross * cross <= Sq(LanceWidth) * a2) hitBodies.Add(o);
            }
        }
        if (t.Spell != Spell.ChromaticPrism && (Surf[tile] == Surface.Ice || Prism[tile] > 0 || Spike[tile] != 0 || target.Ironclad > 0))
        {
            var o = Enemies.Where(o => !o.Dead && o != target && !hitBodies.Contains(o) && Near(target, o, RefractReach + t.Area)).MinBy(o => (Sq(o.X - target.X) + Sq(o.Y - target.Y), o.Id));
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
        if (t.Spell != Spell.HeliostatMirror) Relay(t, target.Lum, Towers.Where(h => h.Spell == Spell.HeliostatMirror && h != t && In(t, h.X, h.Y)).ToList());
    }

    /// Heliostats pass a beam on, each once, around corners, keeping its ramp (lum).
    void Relay(Tower t, int lum, List<Tower> frontier)
    {
        for (int i = 0; i < frontier.Count; i++)
        {
            var h = frontier[i];
            Fx.Add(new(FxKind.Beam, t.X, t.Y, h.X, h.Y, lum));
            foreach (var o in Enemies.Where(o => !o.Dead && !hitBodies.Contains(o) && In(h, o.X, o.Y)).OrderBy(o => Sq(o.X - h.X) + Sq(o.Y - h.Y)).ThenBy(o => o.Id).Take(h.Mastery ? 3 : RelaySplit).ToList())
            {
                hitBodies.Add(o);
                Fx.Add(new(FxKind.Beam, h.X, h.Y, o.X, o.Y, lum));
            }
            carry = Math.Max(carry, lum);
            foreach (var g in Towers) if (g.Spell == Spell.HeliostatMirror && g != t && !frontier.Contains(g) && In(h, g.X, g.Y)) frontier.Add(g);
        }
    }

    /// Steam and Ice along a sweep or a lance flash: Scatter from Steam, Refract from Ice, Prisms and Iron Spikes.
    void Flashes(Tower t, int reach)
    {
        bool scatter = false, refract = false;
        foreach (int s in hitTiles.ToArray())
        {
            bool steam = Steam[s] > 0, glass = Surf[s] == Surface.Ice || Prism[s] > 0 || Spike[s] != 0;
            if (!steam && !glass) continue;
            var (cx, cy) = Level.Center(s);
            foreach (var o in Enemies) if (!o.Dead && !hitBodies.Contains(o) && Near(cx, cy, o, reach)) { hitBodies.Add(o); Fx.Add(new(FxKind.Beam, cx, cy, o.X, o.Y, o.Lum)); scatter |= steam; refract |= glass; }
        }
        if (scatter) React(Reaction.Scatter, fx, fy);
        if (refract) React(Reaction.Refract, fx, fy);
    }

    static readonly int[] Cos = Enumerable.Range(0, 3600).Select(a => (int)Math.Round(1000 * Math.Cos(a * Math.PI / 1800))).ToArray();
    static readonly int[] Sin = Enumerable.Range(0, 3600).Select(a => (int)Math.Round(1000 * Math.Sin(a * Math.PI / 1800))).ToArray();
    /// The Eclipse Monolith's eight bearings, east first, turning toward the bottom of the map.
    public static readonly (int X, int Y)[] Bearing = [(1000, 0), (707, 707), (0, 1000), (-707, 707), (-1000, 0), (-707, -707), (0, -1000), (707, -707)];

    /// A straight line from the tower along (dx, dy): the road tiles it crosses and the foes within `width` of it. With
    /// `walls`, it stops at the first tile that is not road once it has left the tower.
    void Line(Tower t, long dx, long dy, long length, int width, bool walls, out int ex, out int ey)
    {
        long d = Math.Max(1, (long)Math.Sqrt(dx * dx + dy * dy));
        long reach = length;
        bool left = false;
        for (long k = 0; k <= length; k += 250)
        {
            int x = (int)(t.X + dx * k / d), y = (int)(t.Y + dy * k / d);
            if (x < 0 || y < 0 || x >= Level.W * Tile || y >= Level.H * Tile) { reach = k; break; }
            int s = Level.TileAt(x, y);
            if (s == t.Tile && !left) continue;
            left = true;
            if (!Markable(s))
            {
                if (walls) { reach = k; break; }
                if (Wall[s] && t.Spell == Spell.KilnLance && t.Mastery)
                    foreach (int n in Level.Neighbors(s)) if (Markable(n) && Surf[n] == Surface.Dry) Set(n, Surface.Ember, Dur2(t, EmberTicks));
                continue;
            }
            if (!hitTiles.Contains(s)) hitTiles.Add(s);
        }
        ex = (int)(t.X + dx * reach / d); ey = (int)(t.Y + dy * reach / d);
        mirrors.Clear();
        foreach (var h in Towers)
        {
            if (h == t || h.Spell != Spell.HeliostatMirror) continue;
            long hx = h.X - t.X, hy = h.Y - t.Y, dot = hx * dx + hy * dy, cross = hx * dy - hy * dx;
            if (dot > 0 && dot <= reach * d && cross * cross <= Sq(LanceWidth) * d * d) mirrors.Add(h);
        }
        foreach (var o in Enemies)
        {
            if (o.Dead || hitBodies.Contains(o)) continue;
            long ox = o.X - t.X, oy = o.Y - t.Y, dot = ox * dx + oy * dy, cross = ox * dy - oy * dx;
            if (dot > 0 && dot <= reach * d && cross * cross <= Sq(width) * d * d) hitBodies.Add(o);
        }
    }

    static bool Inside(Enemy e, (int X, int Y) a, (int X, int Y) b, (int X, int Y) c)
    {
        static long S((int X, int Y) p, (int X, int Y) q, int x, int y) => (long)(q.X - p.X) * (y - p.Y) - (long)(q.Y - p.Y) * (x - p.X);
        long s1 = S(a, b, e.X, e.Y), s2 = S(b, c, e.X, e.Y), s3 = S(c, a, e.X, e.Y);
        return (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
    }

    /// Static Cage: a foe crossing a wire between the cage and an anchor is zapped.
    void Tripwire(Tower t)
    {
        for (int k = 0; k < t.Anchors.Count; k++)
        {
            var (ax, ay) = Level.Center(t.Anchors[k]);
            long wx = ax - t.X, wy = ay - t.Y, w2 = Math.Max(1, wx * wx + wy * wy);
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Doll) continue;
                long ox = e.X - t.X, oy = e.Y - t.Y, dot = ox * wx + oy * wy;
                int side = Math.Sign(ox * wy - oy * wx), key = e.Id * 4 + k;
                if (t.Sides.TryGetValue(key, out int was) && was != side && side != 0 && was != 0 && dot >= 0 && dot <= w2)
                {
                    Begin(e.X, e.Y);
                    hitBodies.Add(e);
                    hitTiles.Add(TileAt(e));
                    Fx.Add(new(FxKind.Arc, (int)(t.X + wx * dot / w2), (int)(t.Y + wy * dot / w2), e.X, e.Y, 0));
                    Apply(t);
                }
                if (side != 0) t.Sides[key] = side;
            }
        }
    }

    /// Creeps one tile further from the tower's road tile: Pitch Fuse paints, Glacier Shelf freezes. `everywhere` spreads
    /// down every branch of the road; otherwise only up and down the one lane.
    bool Creep(Tower t, Func<int, bool> takes, bool everywhere)
    {
        if (t.Spot < 0) return false;
        var seen = new HashSet<int> { t.Spot };
        var queue = new List<int> { t.Spot };
        for (int i = 0; i < queue.Count; i++)
        {
            int s = queue[i];
            if (takes(s))
            {
                Begin(Level.Center(s).X, Level.Center(s).Y);
                hitTiles.Add(s);
                OnTiles(false);
                CastFx(t, fx, fy);
                Apply(t);
                return true;
            }
            var onward = everywhere ? Level.Neighbors(s) : new[] { Prev(s), dist[s] > 0 ? next[s] : -1 };
            foreach (int n in onward)
                if (n >= 0 && Markable(n) && seen.Add(n) && In(t, Level.Center(n).X, Level.Center(n).Y)) queue.Add(n);
        }
        return true;
    }

    /// Aether Trough: every cloud in reach is drawn into the road tile beside the tower.
    bool Siphon(Tower t)
    {
        if (t.Spot < 0) return false;
        bool any = false;
        for (int s = 0; s < Surf.Length; s++)
        {
            if (s == t.Spot || !In(t, Level.Center(s).X, Level.Center(s).Y)) continue;
            foreach (var cloud in new[] { Steam, Miasma })
                if (cloud[s] > 0)
                {
                    cloud[t.Spot] = Math.Min(4 * SteamTicks, cloud[t.Spot] + cloud[s] * (t.Mastery ? 2 : 1));
                    cloud[s] = 0;
                    any = true;
                    Fx.Add(new(FxKind.Cast, Level.Center(s).X, Level.Center(s).Y, Level.Center(t.Spot).X, Level.Center(t.Spot).Y, (int)Spell.AetherTrough));
                }
        }
        if (t.Mastery && Steam[t.Spot] > 0 && Miasma[t.Spot] > 0) Scald[t.Spot] = Math.Max(Steam[t.Spot], Miasma[t.Spot]);
        Begin(Level.Center(t.Spot).X, Level.Center(t.Spot).Y);
        hitTiles.Add(t.Spot);
        OnTiles(true);
        if (any || hitBodies.Count > 0) Apply(t);
        return true;
    }

    /// Spore Pod bursts: Mire down the road beside it (Derived).
    void Burst(Tower pod)
    {
        if (pod.Spot < 0) return;
        bool was = derived;
        var prev = current;
        derived = true; current = pod;
        Begin(Level.Center(pod.Spot).X, Level.Center(pod.Spot).Y);
        hitTiles.AddRange(Road(pod.Spot, PodReach, PodReach));
        OnTiles(false);
        if (pod.Mastery) foreach (var e in Enemies) if (!e.Dead && e.Flying && Near(fx, fy, e, 1500) && !hitBodies.Contains(e)) hitBodies.Add(e);
        Fx.Add(new(FxKind.Mire, fx, fy, fx, fy, (2 * PodReach + 1) * Tile / 2));
        CastFx(pod, fx, fy);
        pod.Charge = pod.Mastery ? 1 : 0;
        Apply(pod);
        derived = was; current = prev;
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

    /// A lob (Tide Basin: a cross) arrives.
    void Land(Tower t, int tile)
    {
        current = t;
        var (cx, cy) = Level.Center(tile);
        Begin(cx, cy);
        int x0 = tile % Level.W, y0 = tile / Level.W, r = (t.Mastery ? 2 : 1) + t.Area / Tile;
        for (int d = -r; d <= r; d++)
        {
            int x = x0 + d, y = y0 + d;
            if (x >= 0 && x < Level.W && Markable(y0 * Level.W + x)) hitTiles.Add(y0 * Level.W + x);
            if (d != 0 && y >= 0 && y < Level.H && Markable(y * Level.W + x0)) hitTiles.Add(y * Level.W + x0);
        }
        Fx.Add(new(FxKind.Splash, fx, fy, fx, fy, r * Tile));
        foreach (var e in Enemies) if (!e.Dead && hitTiles.Contains(TileAt(e))) hitBodies.Add(e);
        Apply(t);
    }

    /// A Time sigil goes off.
    void Pulse(Tower t, int tile)
    {
        current = t;
        var (cx, cy) = Level.Center(tile);
        Begin(cx, cy);
        int r = SigilRadius + t.Area;
        Gather(cx, cy, r, 0, 0);
        Fx.Add(new(FxKind.Pulse, cx, cy, cx, cy, r));
        Apply(t);
    }

    // ---------- landing: the carrier's payload, then the infusion ----------

    void Apply(Tower t)
    {
        var s = t.Socket;
        var prev = current;
        current = t;
        linger = t.Linger; area = t.Area;
        // An Effigy is struck in its foe's place.
        for (int i = hitBodies.Count - 1; i >= 0; i--)
            if (hitBodies[i].Doll)
            {
                var foe = hitBodies[i].Proxy!;
                if (foe.Dead || hitBodies.Contains(foe)) hitBodies.RemoveAt(i); else hitBodies[i] = foe;
            }
        // Sympathy: a Direct spell that touches a bound body touches every body bound to it.
        if (!derived)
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
        // A Sundial Prism records the last Direct spell to strike its tile.
        if (!derived)
            foreach (var dial in Towers)
                if (dial.Spell == Spell.SundialPrism && dial != t && dial.Spot >= 0 && (hitTiles.Contains(dial.Spot) || hitBodies.Any(e => TileAt(e) == dial.Spot)))
                    dial.Recorded = t;
        int pot = t.Potency;
        applying++;
        Payload(t, pot);
        if (s.Resonance) Rider(t, s.Infusion!.Value, pot);
        else if (s.Hybrid) Essence(s.Infusion!.Value.SchoolOf(), s.InfusionDamage, pot);
        applying--;
        current = prev ?? t;
    }

    /// The school's shared Essence, as a hybrid infusion (or a plain carrier) lands it.
    void Essence(School s, int dmg, int pot)
    {
        switch (s)
        {
            case School.Tide:
                foreach (int t in hitTiles) TideTile(t);
                foreach (var e in hitBodies) if (!e.Dead) TideBody(e);
                break;
            case School.Flame:
                foreach (int t in hitTiles) FlameTile(t, false, pot);
                foreach (var e in hitBodies) FlameBody(e, dmg, BurnDamage * pot / 100, pot);
                break;
            case School.Frost:
                foreach (int t in hitTiles) FrostTile(t, false);
                foreach (var e in hitBodies) FrostBody(e, dmg, 1);
                break;
            case School.Storm: Storm(dmg, false); break;
            case School.Iron: foreach (var e in hitBodies) IronBody(e, dmg, false); break;
            case School.Blight:
                foreach (int t in hitTiles) BlightTile(t, false, pot);
                foreach (var e in hitBodies) BlightBody(e, false, pot);
                break;
            case School.Force: foreach (var e in hitBodies) ForceBody(e, dmg, false); break;
            case School.Link: Bind(false); break;
            case School.Time: Dilate(false); break;
            case School.Astral: Lum(dmg); break;
        }
    }

    /// The carrier's own landing: its school's Essence shaped by what the spell does, with its Mastery.
    void Payload(Tower t, int pot)
    {
        var sp = t.Spell;
        bool m = t.Mastery;
        int dmg = t.Def.Damage * pot / 100;
        switch (sp)
        {
            case Spell.DragonsBreath:
                foreach (int s in hitTiles) FlameTile(s, m, pot);
                foreach (var e in hitBodies) FlameBody(e, dmg, BurnDamage * pot / 100, pot);
                break;
            case Spell.KilnLance:
                foreach (int s in hitTiles) FlameTile(s, false, pot);
                foreach (var e in hitBodies) FlameBody(e, dmg, BurnDamage * pot / 100, pot, true);
                break;
            case Spell.BrimstoneBrazier:
                foreach (var e in hitBodies)
                    if (!e.Dead && e.Burning > 0)
                    {
                        e.Burning = BurnTicks;
                        e.BurnDmg = Math.Min(BurnCap, e.BurnDmg + 1);
                        if (m) e.Footprints = 2 * t.Cooldown;
                    }
                foreach (int s in hitTiles) if (Surf[s] == Surface.Ember && SurfT[s] > 0) SurfT[s] = Math.Max(SurfT[s], Dur(EmberTicks));
                break;
            case Spell.PitchFuse:
                foreach (int s in hitTiles) if (Surf[s] == Surface.Dry) { Set(s, Surface.Pitch, 0); Brimstone[s] = m; }
                break;
            case Spell.BackdraftCrucible:
                int heat = hitBodies.Sum(e => e.Burning > 0 ? e.BurnDmg + (e.RedHot ? 3 : 0) : 0) + 2 * hitTiles.Count(s => Surf[s] == Surface.Ember);
                foreach (var e in hitBodies) { e.Burning = 0; e.BurnDmg = 0; e.RedHot = false; }
                foreach (int s in hitTiles) if (Surf[s] == Surface.Ember) Set(s, Surface.Dry, 0);
                foreach (var e in hitBodies) Damage(e, dmg + BackdraftPerHeat * heat * pot / 100, School.Flame, null, true);
                break;
            case Spell.TideBasin:
                foreach (int s in hitTiles) TideTile(s);
                foreach (var e in hitBodies) if (!e.Dead) { TideBody(e); if (m) Wash(e, pot); }
                break;
            case Spell.SluiceGate:
                foreach (var e in hitBodies) if (!e.Dead && !e.Flying && Surf[TileAt(e)] is Surface.Wet or Surface.Ice) Wash(e, pot);
                // The surge carries the water and Mire under the foes one tile on toward the gate.
                for (int i = hitTiles.Count - 2; i >= 0; i--)
                {
                    int a = hitTiles[i], b = hitTiles[i + 1];
                    if (Surf[a] is Surface.Wet or Surface.Mire && Level.Map[a] != Terrain.Spring && Surf[b] == Surface.Dry)
                    {
                        Set(b, Surf[a], SurfT[a]);
                        Set(a, Surface.Dry, 0);
                    }
                }
                foreach (var e in hitBodies) if (!e.Dead) TideBody(e);
                if (m) foreach (int s in hitTiles) if (Surf[s] == Surface.Dry) Set(s, Surface.Wet, Dur(WetTicks));
                break;
            case Spell.MonsoonSpire:
                foreach (var e in hitBodies) if (!e.Dead) TideBody(e);
                foreach (int s in hitTiles) if (Surf[s] == Surface.Ember) TideTile(s);
                if (m) { int c = Level.TileAt(fx, fy); if (Markable(c)) TideTile(c); }
                break;
            case Spell.DewBell:
                foreach (var e in hitBodies) { Pop(e); if (!e.Dead) TideBody(e); }
                if (m) foreach (int s in hitTiles) if (Level.Neighbors(s).Any(n => Surf[n] == Surface.Wet || Spike[n] != 0)) Humid[s] = Math.Max(Humid[s], 2 * t.Cooldown);
                break;
            case Spell.MaelstromSiphon:
                foreach (var e in hitBodies) { Damage(e, (t.Def.Damage + SiphonPerTile * Math.Min(t.Fuel, SiphonMax)) * pot / 100, School.Tide, null, true); if (!e.Dead) TideBody(e); }
                break;
            case Spell.LightningBolt: Storm(dmg, m); break;
            case Spell.StaticCage: Storm(dmg, false); break;
            case Spell.Spark or Spell.BallLightning: Storm(dmg, false, false, false); break;
            case Spell.TeslaCapacitor: Storm((t.Def.Damage + TeslaPerCharge * t.Fuel) * pot / 100, false, true); if (m) Dynamo(t); break;
            case Spell.RimeNova:
                foreach (int s in hitTiles) FrostTile(s, m);
                foreach (var e in hitBodies) FrostBody(e, dmg, m ? 2 : 1);
                break;
            case Spell.GlacierShelf:
                foreach (int s in hitTiles)
                    if (Surf[s] == Surface.Dry) Set(s, Surface.Ice, Dur(IceTicks));
                    else FrostTile(s, false);
                break;
            case Spell.IcicleEaves:
                foreach (var e in hitBodies) FrostBody(e, Vertical(dmg, fx, fy), 1);
                if (m) foreach (int s in hitTiles) Prism[s] = Dur(IceTicks);
                break;
            case Spell.CryoTomb:
                foreach (var e in hitBodies.Take(1))
                {
                    FrostBody(e, dmg, 1);
                    if (e.Dead) continue;
                    Freeze(e, Dur(TombTicks));
                    e.Entomber = t;
                }
                break;
            case Spell.AbsoluteZero:
                foreach (var e in hitBodies)
                {
                    Damage(e, dmg, School.Frost);
                    if (e.Dead || e.Frozen > 0) continue;
                    if (e.Burning > 0) { e.Burning = 0; e.BurnDmg = 0; e.RedHot = false; React(Reaction.Quench, e); }
                    else if (e.Soaked > 0) { e.Soaked = 0; Freeze(e, FreezeTicks); React(Reaction.FlashFreeze, e); }
                    else if (e.Chill > 0) { e.Chill = 0; Freeze(e, FreezeTicks); }
                }
                foreach (int s in hitTiles.ToArray())
                {
                    if (Steam[s] == 0) continue;
                    Steam[s] = 0;
                    React(Reaction.Blizzard, s);
                    foreach (var e in Enemies) if (!e.Dead && !e.Doll && TileAt(e) == s && e.Frozen == 0) { e.Soaked = 0; Freeze(e, FreezeTicks); }
                    foreach (int n in m ? Level.Neighbors(s).Prepend(s).ToArray() : [s])
                        if (Markable(n) && Surf[n] is Surface.Dry or Surface.Wet or Surface.Ice)
                            Set(n, Surface.Ice, m && Surf[n] is Surface.Wet or Surface.Ice ? 0 : Dur(IceTicks));
                }
                break;
            case Spell.CrucibleSpike:
                foreach (var e in hitBodies) IronBody(e, Vertical(dmg, fx, fy), m);
                if (m) foreach (int s in hitTiles) Spike[s] = Dur(SpikeTicks);
                break;
            case Spell.CaltropForge:
                foreach (int s in hitTiles) { Barbed[s] = m || Barbed[s] && Caltrop[s] > 0; Caltrop[s] = Math.Max(Caltrop[s], Dur(CaltropTicks) * (m ? 2 : 1)); }
                break;
            case Spell.ChainHarpoon:
                for (int i = 0; i < hitBodies.Count; i++)
                {
                    var e = hitBodies[i];
                    IronBody(e, dmg, false);
                    if (e.Dead || t.Spot < 0) continue;
                    long before = Remaining(e), target = Remaining(t.Spot);
                    if (target <= before || !e.Braced)
                    {
                        Drag(e, target, 6 * Tile);
                        if (Remaining(e) > before) Brace(e, before);
                    }
                    if (m && i == 0) { e.Pinned = PinTicks; if (e.Def.Flying) e.Grounded = Math.Max(e.Grounded, PinTicks); }
                }
                break;
            case Spell.GuillotinePendulum:
                bool shattered = false;
                foreach (var e in hitBodies)
                {
                    shattered |= e.Frozen > 0;
                    if (m) e.Sunder = e.Def.Armor;
                    IronBody(e, Vertical(dmg, fx, fy), true);
                }
                if (m && shattered && t.Spot >= 0)
                    foreach (int s in Road(t.Spot, 0, 2).Skip(1))
                        foreach (var e in Enemies) if (!e.Dead && !e.Doll && TileAt(e) == s) Damage(e, dmg / 2, School.Iron, Reaction.Shatter, true);
                break;
            case Spell.AnvilBell:
                var sources = hitBodies.Select(e => (e.X, e.Y, Body: (Enemy?)e, Reach: BellReach))
                    .Concat(hitTiles.Select(s => (Level.Center(s).X, Level.Center(s).Y, Body: (Enemy?)null, Reach: m ? 2 * BellReach : BellReach))).ToList();
                foreach (var (x, y, body, reach) in sources)
                {
                    Fx.Add(new(FxKind.Cast, t.X, t.Y, x, y, (int)sp));
                    foreach (var o in Enemies)
                        if (!o.Dead && !o.Doll && o != body && Near(x, y, o, reach))
                        {
                            if (o.Frozen > 0) Shatter(o, dmg);
                            else Damage(o, dmg, School.Iron);
                        }
                }
                break;
            case Spell.OozeTrench or Spell.SporePod:
                foreach (int s in hitTiles) BlightTile(s, m && sp == Spell.OozeTrench, pot);
                foreach (var e in hitBodies) BlightBody(e, m && sp == Spell.OozeTrench, pot);
                break;
            case Spell.PlagueCenser:
                foreach (int s in hitTiles)
                {
                    Cloud(Miasma, s, Dur(MiasmaTicks));
                    if (m && Surf[s] == Surface.Dry) Set(s, Surface.Mire, Dur(MireTicks) / 2);
                }
                foreach (var e in hitBodies) BlightBody(e, false, pot);
                break;
            case Spell.VitriolVat:
                foreach (var e in hitBodies)
                {
                    if (e.Dead) continue;
                    e.Sunder = Math.Min(e.Def.Armor, e.Sunder + VitriolSunder);
                    e.Blighted = Math.Max(e.Blighted, Dur(BlightTicks));
                    Damage(e, dmg, School.Blight, null, true);
                    if (m && e.Armor == 0) Damage(e, FumingDamage * pot / 100, School.Blight, null, true, false, true);
                }
                break;
            case Spell.PutrefactionNeedle:
                foreach (var e in hitBodies)
                {
                    Pop(e);
                    if (e.Dead) continue;
                    e.Rot = Math.Max(e.Rot, Dur(RotTicks));
                    e.Blighted = Math.Max(e.Blighted, Dur(BlightTicks));
                    if (m) e.Septic = true;
                    Damage(e, dmg, School.Blight, null, false, false, true);
                }
                break;
            case Spell.SingularityWell:
                foreach (var e in hitBodies) ForceBody(e, dmg, m);
                break;
            case Spell.GaleBellows:
                foreach (var e in hitBodies)
                {
                    if (e.Dead) continue;
                    if (e.Def.Flying) e.Grounded = GroundTicks;
                    Damage(e, dmg + ImpactPer * Math.Min(ImpactMax, hitBodies.Count(o => o != e && !o.Dead && Near(e, o, ImpactReach))), School.Force);
                    if (!e.Dead) Shove(e, GaleShove * (m && Surf[TileAt(e)] == Surface.Ice ? 2 : 1), pot);
                }
                Blow(t, m ? 2 : 1);
                break;
            case Spell.GravityAnchor:
                foreach (var e in hitBodies) if (e.Def.Flying) e.Grounded = Math.Max(e.Grounded, GroundTicks);
                break;
            case Spell.OrbitalSling:
                foreach (var e in hitBodies.Take(1).ToList()) Sling(e, SlingThrow, dmg, pot, m);
                break;
            case Spell.AetherTrough:
                break;
            case Spell.FateTether: Bind(m); break;
            case Spell.QuarryEffigy: break;
            case Spell.MartyrsKnot:
                if (hitBodies.Count >= 2)
                {
                    var weak = hitBodies.MinBy(e => (e.Hp, e.Id))!;
                    var strong = hitBodies.MaxBy(e => (e.Hp, -e.Id))!;
                    if (weak != strong) { weak.Martyr = strong; weak.Knot = t; }
                }
                break;
            case Spell.HourglassSigil: Dilate(m); break;
            case Spell.RewindPendulum:
                foreach (var e in hitBodies)
                    if (!e.Dead && !e.Doll) { (e.AnchorX, e.AnchorY, e.AnchorTo) = (e.X, e.Y, e.To); e.AnchorT = Dur(AnchorTicks); e.Anchorer = t; }
                break;
            case Spell.StasisDial:
                foreach (var e in hitBodies.Take(1)) if (!e.Dead && e.Stasis == 0) { e.Stasis = Dur(StasisTicks); e.Held = e.HeldRx = 0; e.Stiller = t; }
                break;
            case Spell.SolarLens or Spell.CoronaSweeper or Spell.HeliostatMirror:
                Lum(dmg);
                break;
            case Spell.EclipseMonolith:
                Lum((t.Def.Damage + t.Fuel) * pot / 100);
                break;
            case Spell.ChromaticPrism:
                Chromatic(t, dmg, pot, m);
                break;
        }
    }

    /// What an infusion of the same school adds to the carrier's landing (Resonance), at full strength.
    void Rider(Tower t, Spell b, int pot)
    {
        int dmg = t.Def.Damage * pot / 100;
        switch (b)
        {
            case Spell.DragonsBreath: foreach (int s in hitTiles) if (Surf[s] == Surface.Dry) Set(s, Surface.Ember, Dur(EmberTicks)); break;
            case Spell.KilnLance:
                foreach (var e in hitBodies)
                {
                    if (e.Ironclad > 0 && !e.RedHot) { e.RedHot = true; React(Reaction.RedHot, e); }
                    Damage(e, 4 * pot / 100, School.Flame, null, true);
                }
                break;
            case Spell.BrimstoneBrazier: foreach (var e in hitBodies) if (e.Burning > 0) e.BurnDmg = Math.Min(BurnCap, e.BurnDmg + 1); break;
            case Spell.PitchFuse: foreach (int s in hitTiles) if (Surf[s] == Surface.Dry) Set(s, Surface.Pitch, 0); break;
            case Spell.BackdraftCrucible:
                foreach (var e in hitBodies)
                    if (e.Burning > 0) { int h = e.BurnDmg; e.Burning = 0; e.BurnDmg = 0; Damage(e, 2 * BackdraftPerHeat * h * pot / 100, School.Flame, null, true); }
                break;
            case Spell.TideBasin: foreach (int s in hitTiles) TideTile(s); break;
            case Spell.SluiceGate: foreach (var e in hitBodies) if (!e.Dead && !e.Flying && Surf[TileAt(e)] is Surface.Wet or Surface.Ice) Wash(e, pot); break;
            case Spell.MonsoonSpire: foreach (var e in hitBodies) if (!e.Dead && e.Flying) TideBody(e); break;
            case Spell.DewBell or Spell.BallLightning: foreach (var e in hitBodies) Pop(e); break;
            case Spell.MaelstromSiphon:
                int drunk = 0;
                foreach (int s in hitTiles) if (Surf[s] == Surface.Wet && Level.Map[s] != Terrain.Spring) { Set(s, Surface.Dry, 0); drunk++; }
                if (drunk > 0) foreach (var e in hitBodies) Damage(e, SiphonPerTile * Math.Min(drunk, SiphonMax) * pot / 100, School.Tide, null, true);
                break;
            case Spell.LightningBolt:
                var arc = Enemies.Where(o => !o.Dead && !o.Doll && !hitBodies.Contains(o) && hitBodies.Any(e => Near(e, o, 2 * ArcReach))).MinBy(o => (Remaining(o), o.Id));
                if (arc != null && hitBodies.FirstOrDefault() is { } from)
                {
                    Fx.Add(new(FxKind.Arc, from.X, from.Y, arc.X, arc.Y, 0));
                    Damage(arc, Spells[(int)Spell.LightningBolt].Damage * pot / 100, School.Storm);
                    if (!arc.Dead) arc.Charged = ChargedTicks;
                }
                break;
            case Spell.Spark:
                // A spark thrown by a spark would throw another: only a Direct cast throws them.
                if (derived) break;
                foreach (var e in hitBodies.Take(3).ToList())
                {
                    long ddx = e.X - t.X, ddy = e.Y - t.Y, d = Math.Max(1, (long)Math.Sqrt(ddx * ddx + ddy * ddy));
                    Shots.Add(new Shot { Tower = t, Spell = Spell.Spark, Id = ++seq, X = e.X, Y = e.Y, VX = (int)(ddx * SparkSpeed / d), VY = (int)(ddy * SparkSpeed / d), Life = SparkTicks / 2, Derived = true });
                }
                break;
            case Spell.StaticCage: foreach (int s in hitTiles) Static[s] = Math.Max(Static[s], Dur(StaticTicks)); break;
            case Spell.TeslaCapacitor: foreach (var e in hitBodies) if (e.Charged > 0) Damage(e, dmg, School.Storm, null, true); break;
            case Spell.RimeNova: foreach (var e in hitBodies) FrostBody(e, 0, 1); break;
            case Spell.GlacierShelf: foreach (int s in hitTiles) if (Surf[s] == Surface.Dry) Set(s, Surface.Ice, Dur(IceTicks)); break;
            case Spell.IcicleEaves: foreach (var e in hitBodies) Damage(e, Vertical(6 * pot / 100, e.X, e.Y), School.Frost); break;
            case Spell.CryoTomb:
                if (hitBodies.FirstOrDefault(e => !e.Dead && e.Frozen == 0) is { } first) { Freeze(first, Dur(TombTicks) / 2); first.Entomber = t; }
                break;
            case Spell.AbsoluteZero: foreach (var e in hitBodies) if (!e.Dead && e.Chill > 0 && e.Frozen == 0) { e.Chill = 0; Freeze(e, FreezeTicks); } break;
            case Spell.CrucibleSpike: foreach (int s in hitTiles) Spike[s] = Math.Max(Spike[s], Dur(SpikeTicks) / 2); break;
            case Spell.CaltropForge: foreach (int s in hitTiles) Caltrop[s] = Math.Max(Caltrop[s], Dur(CaltropTicks)); break;
            case Spell.ChainHarpoon:
                if (t.Spot >= 0) foreach (var e in hitBodies)
                {
                    long before = Remaining(e), target = Remaining(t.Spot);
                    if (target <= before || !e.Braced) { Drag(e, target, Tile * pot / 100); if (Remaining(e) > before) Brace(e, before); }
                }
                break;
            case Spell.GuillotinePendulum: foreach (var e in hitBodies.ToList()) if (!e.Dead && e.Frozen > 0) Shatter(e, Math.Max(dmg, 10)); break;
            case Spell.AnvilBell:
                foreach (var e in hitBodies.Where(e => e.Ironclad > 0).ToList())
                    foreach (var o in Enemies) if (o != e && !o.Dead && !o.Doll && Near(e, o, BellReach)) Damage(o, 8 * pot / 100, School.Iron);
                break;
            case Spell.OozeTrench: foreach (int s in hitTiles) BlightTile(s, false, pot); break;
            case Spell.PlagueCenser: foreach (int s in hitTiles) Cloud(Miasma, s, Dur(MiasmaTicks)); break;
            case Spell.SporePod: foreach (var e in hitBodies) e.Spored = true; break;
            case Spell.VitriolVat: foreach (var e in hitBodies) e.Sunder = Math.Min(e.Def.Armor, e.Sunder + 2); break;
            case Spell.PutrefactionNeedle: foreach (var e in hitBodies) e.Rot = Math.Max(e.Rot, Dur(RotTicks) / 2); break;
            case Spell.SingularityWell: { int ft = Level.TileAt(fx, fy); if (dist[ft] != int.MaxValue) foreach (var e in hitBodies) Drag(e, Remaining(ft), Tile / Mass(e)); } break;
            case Spell.GaleBellows: foreach (var e in hitBodies.ToList()) if (!e.Dead) Shove(e, Tile, pot); break;
            case Spell.GravityAnchor: foreach (var e in hitBodies) if (e.Def.Flying) e.Grounded = Math.Max(e.Grounded, GroundTicks); break;
            case Spell.OrbitalSling: if (hitBodies.Where(e => !e.Dead).MinBy(e => (e.Def.Mass, e.Id)) is { } light) Sling(light, 2 * Tile, 0, pot, false); break;
            case Spell.AetherTrough:
                foreach (int s in hitTiles.ToArray())
                    foreach (int n in Level.Neighbors(s))
                        foreach (var cloud in new[] { Steam, Miasma }) if (cloud[n] > 0 && !hitTiles.Contains(n)) { cloud[s] = Math.Max(cloud[s], cloud[n]); cloud[n] = 0; }
                break;
            case Spell.FateTether: Bind(false); break;
            case Spell.QuarryEffigy:
                if (!derived && Enemies.Where(o => !o.Dead && !o.Doll && In(t, o.X, o.Y)).MaxBy(o => (o.Hp, -o.Id)) is { } tough && !hitBodies.Contains(tough))
                {
                    derived = true;
                    Fx.Add(new(FxKind.Tether, fx, fy, tough.X, tough.Y, (int)School.Link));
                    Damage(tough, dmg / 2, School.Link);
                    derived = false;
                }
                break;
            case Spell.TwinWaystone:
                foreach (int s in hitTiles.ToArray())
                    if (Surf[s] != Surface.Dry && Road(s, 0, 2) is { Count: 3 } road && Surf[road[2]] == Surface.Dry && Level.Map[road[2]] != Terrain.Spring)
                        Set(road[2], Surf[s], SurfT[s] != 0 || Surf[s] == Surface.Pitch ? SurfT[s] : Dur(Surf[s] switch { Surface.Wet => WetTicks, Surface.Ice => IceTicks, Surface.Ember => EmberTicks, _ => MireTicks }));
                break;
            case Spell.SympatheticChime: break;
            case Spell.MartyrsKnot:
                if (hitBodies.Count >= 2) { var weak = hitBodies.MinBy(e => (e.Hp, e.Id))!; var strong = hitBodies.MaxBy(e => (e.Hp, -e.Id))!; if (weak != strong) { weak.Martyr = strong; weak.Knot = t; } }
                break;
            case Spell.HourglassSigil: foreach (var e in hitBodies) e.Echo++; break;
            case Spell.RewindPendulum:
                foreach (var e in hitBodies) if (!e.Dead && !e.Doll) { (e.AnchorX, e.AnchorY, e.AnchorTo) = (e.X, e.Y, e.To); e.AnchorT = Dur(AnchorTicks); e.Anchorer = t; }
                break;
            case Spell.MetronomeSpire: break;
            case Spell.StasisDial:
                if (hitBodies.FirstOrDefault(e => !e.Dead && e.Stasis == 0) is { } still) { still.Stasis = Dur(StasisTicks) / 2; still.Held = still.HeldRx = 0; still.Stiller = t; }
                break;
            case Spell.SundialPrism:
                if (!derived && Towers.Where(d => d.Spell == Spell.SundialPrism && d != t).MinBy(d => Sq(d.X - t.X) + Sq(d.Y - t.Y)) is { } dial) dial.Recorded = t;
                break;
            case Spell.SolarLens:
                foreach (var e in hitBodies.ToList())
                    if (Enemies.Where(o => !o.Dead && !hitBodies.Contains(o) && Near(e, o, RefractReach)).MinBy(o => (Sq(o.X - e.X) + Sq(o.Y - e.Y), o.Id)) is { } o)
                    {
                        Fx.Add(new(FxKind.Beam, e.X, e.Y, o.X, o.Y, o.Lum));
                        Damage(o, Spells[(int)Spell.SolarLens].Damage * pot / 100 * (100 + LumRampPct * e.Lum / LumMax) / 100, School.Astral);
                    }
                break;
            case Spell.CoronaSweeper:
                foreach (var o in Enemies) if (!o.Dead && hitBodies.Any(e => Near(e, o, Tile))) { o.Lum = Math.Min(LumMax, o.Lum + 1); o.LumT = Dur(LumTicks); }
                break;
            case Spell.HeliostatMirror:
                if (hitBodies.FirstOrDefault() is { } lit && Enemies.Where(o => !o.Dead && !hitBodies.Contains(o) && Near(lit, o, RefractReach)).MinBy(o => (Sq(o.X - lit.X) + Sq(o.Y - lit.Y), o.Id)) is { } split)
                {
                    Fx.Add(new(FxKind.Beam, lit.X, lit.Y, split.X, split.Y, split.Lum));
                    Damage(split, dmg * (100 + LumRampPct * lit.Lum / LumMax) / 100, School.Astral);
                }
                break;
            case Spell.EclipseMonolith: foreach (var e in hitBodies) { e.Lum = Math.Min(LumMax, e.Lum + 1); e.LumT = Dur(LumTicks); } break;
            case Spell.ChromaticPrism:
                foreach (var e in hitBodies.ToList()) if (!e.Dead && Borrowed(e) is { } school) Lend(e, school, pot);
                break;
        }
    }

    // ---------- essences and the laws they set off ----------

    void TideTile(int t)
    {
        switch (Surf[t])
        {
            case Surface.Ember: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Boil, t); break;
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
        if (e.Burning > 0) { e.Burning = 0; e.RedHot = false; MakeSteam(TileAt(e)); React(Reaction.Boil, e); }
        else e.Soaked = SoakTicks;
    }

    /// Deluge and Sluice Gate: a wash a tile back, three across Ice, less for the Heavy, scaled by Potency.
    /// Sliding across Ice cracks it back to Wet, and the washed foe becomes Braced until advancing 2 tiles.
    void Wash(Enemy e, int pot)
    {
        if (e.Doll || e.Frozen > 0 || e.Stasis > 0 || e.Braced) return;
        int tile = TileAt(e);
        bool ice = Surf[tile] == Surface.Ice;
        int n = (ice ? 3 : 1) * Tile * pot / 100 / Mass(e);
        if (n <= 0) return;
        long before = Remaining(e);
        Back(e, n);
        if (Remaining(e) > before)
        {
            Brace(e, before);
            if (ice && Surf[tile] == Surface.Ice) Set(tile, Surface.Wet, Dur(WetTicks));
        }
    }

    void FlameTile(int t, bool wildfire, int pot)
    {
        if (Miasma[t] > 0) { Miasma[t] = 0; var (mx, my) = Level.Center(t); Detonate(mx, my, pot); }
        switch (Surf[t])
        {
            case Surface.Wet: Set(t, Surface.Dry, 0); MakeSteam(t); React(Reaction.Boil, t); break;
            case Surface.Ice: Set(t, Surface.Wet, Dur(WetTicks)); React(Reaction.Melt, t); break;
            case Surface.Mire: Set(t, Surface.Ember, Dur(EmberTicks)); var (x, y) = Level.Center(t); Detonate(x, y, pot); break;
            case Surface.Pitch: Flash(t); break;
            default: if (wildfire) Set(t, Surface.Ember, Dur(EmberTicks)); break;
        }
    }

    /// Flashfire: fire runs down every connected tile of Pitch at once. A Brimstone Trail leaves Ember behind.
    void Flash(int t0)
    {
        var fuse = new List<int> { t0 };
        var seen = new HashSet<int> { t0 };
        for (int i = 0; i < fuse.Count; i++)
            foreach (int n in Level.Neighbors(fuse[i])) if (Surf[n] == Surface.Pitch && seen.Add(n)) fuse.Add(n);
        React(Reaction.Flashfire, t0);
        foreach (int s in fuse)
        {
            Set(s, Brimstone[s] ? Surface.Ember : Surface.Dry, Brimstone[s] ? Dur(EmberTicks) : 0);
            Brimstone[s] = false;
            var (x, y) = Level.Center(s);
            Fx.Add(new(FxKind.Cast, x, y, x, y, (int)Spell.PitchFuse));
            foreach (var e in Enemies)
                if (!e.Dead && !e.Doll && !e.Flying && TileAt(e) == s)
                {
                    Damage(e, FlashDamage, School.Flame, Reaction.Flashfire);
                    if (!e.Dead && e.Soaked == 0 && e.Frozen == 0) Ignite(e, BurnDamage + 1);
                }
        }
    }

    void FlameBody(Enemy e, int dmg, int burn, int pot, bool pierce = false)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Flame, null, pierce);
        if (e.Frozen > 0) { e.Frozen = 0; e.Soaked = SoakTicks; React(Reaction.Thaw, e); }
        else if (e.Soaked > 0) { e.Soaked = 0; MakeSteam(TileAt(e)); React(Reaction.Boil, e); }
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

    void FrostBody(Enemy e, int dmg, int chills)
    {
        if (e.Dead) return;
        Damage(e, dmg, School.Frost);
        if (e.Dead) return;
        if (e.Burning > 0) { e.Burning = 0; e.BurnDmg = 0; e.RedHot = false; React(Reaction.Quench, e); }
        else if (e.Frozen > 0) { }
        else if (e.Soaked > 0) { e.Soaked = 0; Freeze(e, FreezeTicks); React(Reaction.FlashFreeze, e); }
        else if ((e.Chill += chills) >= ChillToFreeze) { e.Chill = 0; Freeze(e, FreezeTicks); }
        else e.ChillT = ChillTicks;
    }

    /// Fresh ice holds for its full Brittle count; ice that is already there keeps its cracks.
    static void Freeze(Enemy e, int ticks)
    {
        if (e.Frozen == 0) e.Cracks = 0;
        e.Frozen = Math.Max(e.Frozen, ticks);
    }

    void IronBody(Enemy e, int dmg, bool crucible)
    {
        if (e.Dead) return;
        if (e.Frozen > 0) Shatter(e, dmg);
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
            if (!o.Dead && !o.Doll && Near(x, y, o, DetonateReach))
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
        int fling = e.Ironclad > 0 ? 2 * Fling : Fling / Mass(e);
        int ft = Level.TileAt(fx, fy);
        if (dist[ft] != int.MaxValue) Drag(e, Remaining(ft), fling);
        int packed = Math.Min(ImpactMax, hitBodies.Count(o => o != e && !o.Dead && Near(e, o, ImpactReach)));
        Damage(e, (dmg + ImpactPer * packed) * (horizon ? 2 : 1), School.Force);
    }

    /// Orbital Sling: the foe is bowled back through its own wave, striking all it passes. Into a wall it slams (twice with Ricochet Throw).
    void Sling(Enemy e, int distance, int dmg, int pot, bool ricochet)
    {
        if (e.Dead || e.Doll || e.Frozen > 0 || e.Stasis > 0) return;
        if (e.Def.Flying) e.Grounded = GroundTicks;
        Damage(e, dmg, School.Force);
        if (e.Dead || e.Braced) return;
        long before = Remaining(e);
        var (sx, sy) = (e.X, e.Y);
        int want = (e.Ironclad > 0 ? distance : distance / Mass(e)) * pot / 100, left = Back(e, want);
        long after = Remaining(e);
        Fx.Add(new(FxKind.Cast, sx, sy, e.X, e.Y, (int)Spell.OrbitalSling));
        foreach (var o in Enemies.ToList())
        {
            if (o == e || o.Dead || o.Doll || o.Flying) continue;
            long r = Remaining(o);
            if (r < before || r > after + 300 || !Near(e, o, distance + 2 * Tile) && !Near(sx, sy, o, distance + 2 * Tile)) continue;
            if (o.Frozen > 0) Shatter(o, SlingHit * pot / 100);
            else Damage(o, SlingHit * pot / 100, School.Force);
        }
        bool slammed = Blocked(e, left);
        if (slammed)
        {
            Slam(e, pot);
            if (ricochet && !e.Dead) { Move(e, Tile / 2); Slam(e, pot); }
        }
        if (after > before || slammed) Brace(e, before);
    }

    /// Gale Bellows blows the clouds in its cone on down the lane, away from the tower.
    void Blow(Tower t, int tiles)
    {
        int dx = Math.Sign(fx - t.X), dy = Math.Sign(fy - t.Y);
        if (Math.Abs(fx - t.X) >= Math.Abs(fy - t.Y)) dy = 0; else dx = 0;
        var from = hitTiles.Where(s => Steam[s] > 0 || Miasma[s] > 0).OrderByDescending(s => (s % Level.W - t.Tile % Level.W) * dx + (s / Level.W - t.Tile / Level.W) * dy).ToList();
        foreach (int s in from)
        {
            int x = s % Level.W + dx * tiles, y = s / Level.W + dy * tiles;
            if (x < 0 || y < 0 || x >= Level.W || y >= Level.H) { Steam[s] = Miasma[s] = 0; continue; }
            int to = y * Level.W + x;
            foreach (var cloud in new[] { Steam, Miasma }) if (cloud[s] > 0) { cloud[to] = Math.Max(cloud[to], cloud[s]); cloud[s] = 0; }
        }
    }

    void Bind(bool web)
    {
        seq++;
        foreach (var e in hitBodies) if (!e.Dead && !e.Doll) { e.Bond = seq; e.BondT = Dur(BondTicks) * (web ? 2 : 1); }
    }

    void Dilate(bool loop)
    {
        foreach (var e in hitBodies)
            if (!e.Dead) { e.Dilated = Math.Max(e.Dilated, Dur(DilateTicks) * (loop ? 2 : 1)); e.Echo = Math.Max(e.Echo, loop ? 2 : 1); }
    }

    void Lum(int dmg)
    {
        foreach (var e in hitBodies)
        {
            if (e.Dead) continue;
            Damage(e, dmg * (100 + LumRampPct * Math.Max(e.Lum, carry) / LumMax) / 100, School.Astral);
            e.Lum = Math.Min(LumMax, e.Lum + 1);
            e.LumT = Dur(LumTicks);
        }
        carry = 0;
    }

    /// The element a Chromatic Prism borrows from where a foe stands: Steam soaks, Ember burns, Ice chills, iron sunders.
    School? Borrowed(Enemy e)
    {
        int t = TileAt(e);
        return Steam[t] > 0 ? School.Tide : Surf[t] == Surface.Ember ? School.Flame : Surf[t] == Surface.Ice || Prism[t] > 0 ? School.Frost : e.Ironclad > 0 ? School.Iron : null;
    }

    void Lend(Enemy e, School s, int pot)
    {
        switch (s)
        {
            case School.Tide: TideBody(e); break;
            case School.Flame: FlameBody(e, 0, BurnDamage * pot / 100, pot); break;
            case School.Frost: FrostBody(e, 0, 1); break;
            case School.Iron: IronBody(e, 0, false); break;
        }
    }

    void Chromatic(Tower t, int dmg, int pot, bool full)
    {
        var target = hitBodies.FirstOrDefault();
        if (target == null) return;
        var school = Borrowed(target);
        int ramp = target.Lum;
        var rays = new List<Enemy>();
        if (school != null)
        {
            rays = Enemies.Where(o => !o.Dead && !o.Doll && !hitBodies.Contains(o) && Near(target, o, RefractReach))
                .OrderBy(o => Sq(o.X - target.X) + Sq(o.Y - target.Y)).ThenBy(o => o.Id).Take(FanRays).ToList();
            foreach (var o in rays) Fx.Add(new(FxKind.Beam, target.X, target.Y, o.X, o.Y, o.Lum));
            if (rays.Count > 0) React(Reaction.Refract, target);
        }
        Lum(dmg);
        foreach (var o in rays) Damage(o, dmg * (100 + (full ? LumRampPct * ramp / LumMax : 0)) / 100, School.Astral);
        if (school is { } lent) foreach (var e in rays.Prepend(target)) if (!e.Dead) Lend(e, lent, pot);
    }

    /// Arc Dynamo: Ironclad foes are yanked toward the nearest Iron Spike, or the capacitor's adjacent road tile.
    void Dynamo(Tower t)
    {
        foreach (var e in hitBodies)
        {
            if (e.Dead || e.Ironclad == 0) continue;
            int target = Enumerable.Range(0, Surf.Length).Where(s => Spike[s] != 0 && dist[s] != int.MaxValue).DefaultIfEmpty(t.Spot)
                .MinBy(s => s < 0 ? long.MaxValue : Sq(Level.Center(s).X - e.X) + Sq(Level.Center(s).Y - e.Y));
            if (target >= 0 && dist[target] != int.MaxValue) Drag(e, Remaining(target), Tile);
        }
    }

    /// Direct hits, then Conduct: flood through wet/steam/spike/static tiles and soaked, charged, or ironclad bodies.
    /// Everything struck ends up Charged, so the next bolt finds a conductor, and every Tesla Capacitor near it banks a charge.
    /// Lightning that runs along the ground (Spark, Ball Lightning) floods through the ground alone, never arcing body to body.
    void Storm(int dmg, bool superconductor, bool pierce = false, bool air = true)
    {
        stamp++;
        var queue = new List<(int Tile, Enemy? Body)>();
        var struck = new List<Enemy>();
        foreach (var e in hitBodies)
        {
            if (e.Dead || e.Stamp == stamp) continue;
            e.Stamp = stamp;
            if (e.Conductive) queue.Add((-1, e));
            Damage(e, dmg, School.Storm, null, pierce);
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
                Damage(o, dmg, School.Storm, Reaction.Conduct, pierce);
                struck.Add(o);
                if (o.Conductive) queue.Add((-1, o));
                Fx.Add(new(FxKind.Arc, sx, sy, o.X, o.Y, 0));
            }
            if (body == null)
            {
                foreach (var o in Enemies) if (!o.Dead && !o.Doll && o.Stamp != stamp && TileAt(o) == tile && (!o.Flying || Steam[tile] > 0)) Body(o);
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
                if (air) foreach (var o in Enemies) if (!o.Dead && !o.Doll && o.Stamp != stamp && o.Conductive && Near(body, o, reach)) Body(o);
            }
        }
        foreach (var e in struck)
        {
            if (e.Dead) continue;
            e.Charged = ChargedTicks;
            if (current?.Spell != Spell.TeslaCapacitor)
                foreach (var cap in Towers) if (cap.Spell == Spell.TeslaCapacitor && In(cap, e.X, e.Y)) cap.Charge = Math.Min(60, cap.Charge + 1);
        }
    }
}
