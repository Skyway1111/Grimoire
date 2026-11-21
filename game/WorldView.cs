using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

public partial class WorldView : SplatScene
{
    public Board Board = new();
    public World? World;
    public float Alpha, Speed = 1, GameClock;
    public int Hover = -1, Selected = -1;
    public Spell? Brush;
    public readonly List<(Reaction R, Vector3 At, float Born)> Callouts = [];

    /// By: the tower that cast it. Tag: a Tether's kind (1 Waystone copy, 2 Martyr's overkill); a Beam's spectrum (10 + the borrowed school + 1).
    readonly record struct Cast(Fx Fx, Vector3 From, Vector3 To, float Born, float Life, int Seed, float Range, Tower? By = null, int Tag = 0);
    readonly List<Cast> casts = [];
    readonly Dictionary<(int, int), Vector3> bodies = [];
    readonly Dictionary<int, Vector3> bonds = [];
    // When a lasting thing (a tomb, a doll, a cage) first appeared, by key; dropped once it is gone.
    readonly Dictionary<int, (float Born, int Seen)> ages = [];
    readonly List<int> stale = [];
    int drawn;
    World? flowOf;
    int[] flowNext = [], flowDist = [];
    readonly List<(Vector3 P, Ramp Ramp, float Born)> dust = [];
    // Pooled catalog models placed per frame.
    readonly Dictionary<string, List<(MultiMeshInstance3D Mesh, Color Tint)>> propPools = [];
    readonly Dictionary<string, int> propCursors = [];

    int[] pads = [], gates = [];
    byte[] surfaceData = [];
    Image surfaceImage = null!;
    ImageTexture surfaceMap = null!;
    int splashes;
    float clock, rumble, lastBeam;
    bool primed;

    public override void _Ready() => GetViewport().SizeChanged += FrameCamera;

    public new void Load(Level lv)
    {
        base.Load(lv);
        surfaceData = new byte[lv.Map.Length];
        surfaceImage = Image.CreateFromData(lv.W, lv.H, false, Image.Format.R8, surfaceData);
        surfaceMap = ImageTexture.CreateFromImage(surfaceImage);
        BindSurfaceMap(surfaceMap);
        propPools.Clear();
        propCursors.Clear();
        pads = Enumerable.Range(0, lv.Map.Length).Where(t => lv.Map[t] == Terrain.Pad).ToArray();
        gates = Enumerable.Range(0, lv.Map.Length).Where(t => lv.Map[t] is Terrain.Spawn or Terrain.Goal).ToArray();
        dust.Clear();
        primed = false;
        ClearFx();
    }

    public void ClearFx()
    {
        casts.Clear();
        Callouts.Clear();
        ages.Clear();
        GameClock = rumble = 0;
        ResetActors();
    }

    void BeginProps()
    {
        foreach (var k in propPools.Keys) propCursors[k] = 0;
    }

    void PlaceProp(string key, Vector3 pos, Vector3 rot, Vector3 scale, Color? tint = null)
    {
        if (!propPools.TryGetValue(key, out var list))
        {
            propPools[key] = list = [];
            propCursors[key] = 0;
        }
        int idx = propCursors[key]++;
        var wantTint = tint ?? Colors.White;
        if (idx == list.Count)
        {
            var m = Model(key);
            if (wantTint != Colors.White) m.SetInstanceShaderParameter("tint", wantTint);
            stage.AddChild(m);
            list.Add((m, wantTint));
        }
        var entry = list[idx];
        var mesh = entry.Mesh;
        mesh.Visible = true;
        mesh.Position = pos;
        mesh.Rotation = rot;
        mesh.Scale = scale;
        if (entry.Tint != wantTint)
        {
            mesh.SetInstanceShaderParameter("tint", wantTint);
            list[idx] = (mesh, wantTint);
        }
    }

    void EndProps()
    {
        foreach (var (key, list) in propPools)
        {
            int used = propCursors[key];
            for (int i = used; i < list.Count; i++) list[i].Mesh.Visible = false;
        }
    }

    static readonly Color[] SpellColors = Content.AllSchools.Select(s => Pal.Of(s, 2).SrgbToLinear()).ToArray();
    static Color SchoolLight(School s, float alpha = 1) => SpellColors[(int)s] with { A = alpha };
    static Color I(Ramp r, float t, float cover = 2) => SplatLight.Ink(r, t, cover);
    static Color I(School s, float t, float cover = 2) => SplatLight.Ink((Ramp)(int)s, t, cover);
    static readonly Ramp[] SupportRamp = [Ramp.Time, Ramp.Blood, Ramp.Frost, Ramp.Blight, Ramp.Force, Ramp.Astral];
    protected override void PedestalChanged(int tile, Socket? socket)
    {
        if (primed && World == null) dust.Add((Tile(tile), socket != null ? (Ramp)(int)socket.School : Ramp.Link, clock));
    }
    static Vector3 Radial(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
    static Vector3 Up(float h) => Vector3.Up * h;
    static float H(int i, int seed, int k) => Noise.H01(i, seed, k);

    public void Absorb(World w)
    {
        if (w.Fx.Count == 0) return;
        float born = (w.Tick - 1) / (float)Content.Tps;
        bodies.Clear();
        foreach (var e in w.Enemies)
            bodies[(e.X, e.Y)] = EnemyAt(e, 1) + Up(EnemyHeight(e, born) * 0.57f);
        (int, int) prism = (-1, -1);
        foreach (var f in w.Fx)
        {
            Vector3 at = FloorAt(f.X0, f.Y0), end = FloorAt(f.X1, f.Y1);
            int tile = level.TileAt(f.X0, f.Y0), tag = 0;
            bool pedestal = w.Board.Pedestals.TryGetValue(tile, out var socket);
            var by = pedestal ? w.Towers.Find(t => t.Tile == tile) : null;
            var from = pedestal ? at + Up(1.44f) : bodies.GetValueOrDefault((f.X0, f.Y0), at + Up(0.53f));
            var to = bodies.GetValueOrDefault((f.X1, f.Y1), end + Up(0.55f));
            float life = 0.32f;
            switch (f.Kind)
            {
                case FxKind.Cast:
                    var spell = (Spell)f.Arg;
                    life = spell switch {
                        Spell.KilnLance or Spell.MaelstromSiphon or Spell.Spark or Spell.BallLightning => 0.42f,
                        Spell.BackdraftCrucible or Spell.PlagueCenser or Spell.AbsoluteZero or Spell.SporePod => 0.85f,
                        Spell.EclipseMonolith or Spell.SluiceGate or Spell.GlacierShelf or Spell.CaltropForge or Spell.AetherTrough or Spell.AnvilBell => 0.75f,
                        Spell.OrbitalSling when !pedestal => 0.4f,
                        Spell.TeslaCapacitor or Spell.StasisDial or Spell.GuillotinePendulum => 0.6f,
                        _ => 0.55f };
                    if (spell is Spell.BackdraftCrucible or Spell.GuillotinePendulum or Spell.EclipseMonolith || spell == Spell.StasisDial && !pedestal) rumble = 0.08f;
                    // The sling that threw it, and the bolts of a Tesla discharge into everything it charged.
                    if (spell == Spell.OrbitalSling && !pedestal)
                        by = w.Towers.Where(t => t.Spell == Spell.OrbitalSling).MinBy(t => (long)(t.X - f.X0) * (t.X - f.X0) + (long)(t.Y - f.Y0) * (t.Y - f.Y0));
                    if (spell == Spell.TeslaCapacitor && by != null)
                        foreach (var e in w.Enemies.Where(e => e.Charged == Content.ChargedTicks && Near(e.X - by.X, e.Y - by.Y, by.Range)).Take(10))
                            casts.Add(new Cast(new Fx(FxKind.Arc, f.X0, f.Y0, e.X, e.Y, 0), from, bodies[(e.X, e.Y)], born, 0.4f, e.Id * 31 + w.Tick, 1));
                    break;
                case FxKind.Tether:
                    tag = f.X0 % Content.Tile == Content.Tile / 2 && f.Y0 % Content.Tile == Content.Tile / 2 && w.Twin[tile] == level.TileAt(f.X1, f.Y1) ? 1
                        : w.Fx.Any(d => d.Kind == FxKind.Death && d.X0 == f.X0 && d.Y0 == f.Y0) ? 2 : 0;
                    if (tag > 0) { from = at + Up(tag == 1 ? 0.1f : 0.5f); life = 0.7f; }
                    break;
                case FxKind.Beam:
                    life = 0.42f;
                    // A Chromatic Prism's beam, and the fan it splits into at its target, carry the element it borrowed there.
                    if (by?.Spell == Spell.ChromaticPrism) prism = (f.X1, f.Y1);
                    if (prism == (f.X1, f.Y1) || prism == (f.X0, f.Y0))
                    {
                        int t = level.TileAt(prism.Item1, prism.Item2);
                        var target = w.Enemies.Find(e => e.X == prism.Item1 && e.Y == prism.Item2);
                        School? lent = w.Steam[t] > 0 ? School.Tide : w.Surf[t] == Surface.Ember ? School.Flame
                            : w.Surf[t] == Surface.Ice || w.Prism[t] > 0 ? School.Frost : target?.Ironclad > 0 ? School.Iron : null;
                        tag = 10 + (lent is { } s ? (int)s + 1 : 0);
                    }
                    break;
                case FxKind.Lob:
                    to = Tile(level.TileAt(f.X1, f.Y1)) + Up(0.12f);
                    life = Content.LobTicks / (float)Content.Tps; break;
                case FxKind.Well or FxKind.Sigil: to = end + Up(0.16f); break;
                case FxKind.Spike: to = end + Up(0.06f); life = 0.55f; break;
                case FxKind.Cone: life = 0.46f; break;
                case FxKind.Splash or FxKind.Mire or FxKind.Pulse or FxKind.Collapse or FxKind.Nova:
                    from = at + Up(0.18f); life = 0.55f; break;
                case FxKind.React:
                    var r = (Reaction)f.Arg;
                    if (!Callouts.Any(c => c.R == r && born - c.Born < 1.6f && c.At.DistanceSquaredTo(from) < 9))
                        Callouts.Add((r, from, born));
                    if (r is Reaction.Shatter or Reaction.Detonate) rumble = 0.095f;
                    life = r is Reaction.Boil or Reaction.Quench ? 1.1f : 0.70f;
                    break;
                case FxKind.Leak: rumble = 0.13f; life = 0.62f; break;
                case FxKind.Death: Fall(f.Arg); life = 0.8f; break;
            }
            // Whatever lands or bursts sends rings across any water near it.
            float splash = f.Kind switch {
                FxKind.Splash => 1.2f, FxKind.Mire or FxKind.Spike or FxKind.Collapse => 0.8f, FxKind.Nova or FxKind.Pulse => 0.6f,
                FxKind.React => (Reaction)f.Arg is Reaction.Detonate or Reaction.Shatter ? 1.4f : 0.7f, FxKind.Death => 0.35f, _ => 0 };
            if (splash > 0)
                for (int i = 0; i < 3; i++)
                    Ripple((f.Kind == FxKind.Death ? to : from) + Radial(splashes++ * 2.4f) * (0.5f + 0.9f * i), splash / (1 + i));
            int seed = unchecked(w.Tick * 73 + f.X1 + f.Y0);
            float range = f.Kind == FxKind.Nova && socket == null ? 1.5f : (socket?.Range ?? 1000) / (float)Content.Tile;
            casts.Add(new Cast(f, from, to, born, life, seed, range, by, tag));
            Sound(f, pedestal);
        }
    }

    static bool Near(long dx, long dy, long r) => dx * dx + dy * dy <= r * r;

    void Sound(Fx f, bool tower)
    {
        bool self = f.X0 == f.X1 && f.Y0 == f.Y1;
        string? sound = f.Kind switch {
            FxKind.React => (Reaction)f.Arg switch {
                Reaction.Boil or Reaction.Quench => "react_steam", Reaction.Shatter or Reaction.Brittle => "react_shatter",
                Reaction.FlashFreeze or Reaction.Blizzard => "react_freeze", Reaction.Melt or Reaction.Thaw => "react_melt",
                Reaction.Conduct => "react_conduct", Reaction.Detonate => "react_detonate", Reaction.Echo => "sigil",
                Reaction.Flashfire => "react_flash", Reaction.WallSlam => "react_slam", _ => "react_generic" },
            FxKind.Death => "death", FxKind.Leak => "leak", FxKind.Ward => "ward", FxKind.Mire => "vial_land",
            FxKind.Splash => "splash", FxKind.Collapse => "well_collapse", FxKind.Pulse => "sigil",
            FxKind.Bolt when tower => "cast_storm", FxKind.Cone => "cast_flame", FxKind.Nova => "cast_frost",
            FxKind.Lob => "cast_tide", FxKind.Spike => "cast_iron",
            FxKind.Cast => ((Spell)f.Arg, tower) switch {
                (Spell.AnvilBell, true) => self ? "gong" : null, (Spell.GuillotinePendulum, true) => "react_slam",
                (Spell.StasisDial, false) => "react_generic", (Spell.RewindPendulum, false) => "cast_time", (Spell.OrbitalSling, false) => "cast_force",
                (var s, true) => $"cast_{s.SchoolOf().ToString().ToLowerInvariant()}", _ => null },
            FxKind.Well => "cast_force", FxKind.Sigil => "cast_time", FxKind.Tether when tower => "cast_link",
            FxKind.Beam when tower && clock - lastBeam > 0.25f => "cast_astral", _ => null };
        if (sound == "cast_astral") lastBeam = clock;
        if (sound != null) Sfx.Play(sound, f.Kind == FxKind.Death ? -10 : -5);
    }

    public static Color ReactColor(Reaction r) => r is Reaction.Boil or Reaction.Quench ? new Color("dfe8f0") : Pal.Of(ReactSchool(r), 2);
    static School ReactSchool(Reaction r) => r switch {
        Reaction.Conduct => School.Storm, Reaction.Boil or Reaction.Quench => School.Iron,
        Reaction.FlashFreeze or Reaction.Shatter or Reaction.Blizzard or Reaction.Brittle => School.Frost, Reaction.Melt or Reaction.Thaw => School.Tide,
        Reaction.RedHot or Reaction.Flashfire => School.Flame, Reaction.Detonate or Reaction.Dilute => School.Blight,
        Reaction.Magnetize or Reaction.WallSlam => School.Force, Reaction.Refract or Reaction.Scatter => School.Astral, Reaction.Mirror => School.Link, _ => School.Time };

    public override void _Process(double dt)
    {
        if (level == null) return;
        float fdt = (float)dt;
        clock += fdt;
        float step = fdt * Speed;
        GameClock = World == null ? GameClock + step : Mathf.Max(0, World.Tick - 1 + Alpha) / Content.Tps;
        var board = World?.Board ?? Board;
        UpdateCamera(fdt);
        UpdateSpinners(fdt);
        UpdateBoard(board, clock);
        rumble = Mathf.MoveToward(rumble, 0, step * 0.3f);
        UpdateActors(World, Alpha, GameClock, step, new Vector2(Mathf.Sin(GameClock * 107), Mathf.Sin(GameClock * 83)) * rumble);

        ClearLights();
        BeginProps();
        Surfaces();
        DrawBoard(board);
        DrawPortals(clock);
        if (World != null) DrawWorld(World);
        for (int i = casts.Count - 1; i >= 0; i--)
        {
            var cast = casts[i];
            float k = (GameClock - cast.Born) / cast.Life;
            if (k >= 1) { casts[i] = casts[^1]; casts.RemoveAt(casts.Count - 1); }
            else if (k >= 0) DrawCast(cast, k);
        }
        EndProps();
        FlushLights();
        Callouts.RemoveAll(c => GameClock - c.Born > 1.6f);
        FlushEffects();
    }

    // One byte per tile drives the varnish on the road splats. Only the cracks, drops and sparks need fresh geometry.
    void Surfaces()
    {
        bool changed = false;
        for (int t = 0; t < level.Map.Length; t++)
        {
            var s = World?.Surf[t] ?? (level.Map[t] == Terrain.Spring ? Surface.Wet : Surface.Dry);
            int left = World?.SurfT[t] ?? 0;
            float cover = left > 0 ? Mathf.Min(2, 0.3f + left / 14f) : 2, time = GameClock, full = Mathf.Min(1, cover);
            byte state = s == Surface.Dry ? (byte)0 : (byte)((int)s * 32 + Mathf.RoundToInt(31 * full));
            if (surfaceData[t] != state) { surfaceData[t] = state; changed = true; }
            if (s == Surface.Dry) continue;
            var top = Tile(t) + Up(0.032f);
            switch (s)
            {
                case Surface.Wet:
                    // A ring now and then, where a drop lands.
                    for (int i = 0; i < 2; i++)
                    {
                        float k = Mathf.PosMod(time * 0.45f + H(t, i, 5), 1);
                        Ring(top + new Vector3(H(t, i, 7) - 0.5f, 0, H(t, i, 9) - 0.5f) * 0.6f, 0.03f + 0.16f * k, 0.004f, I(Ramp.Water, 0.8f, 1.4f * (1 - k) * full), 10);
                    }
                    break;
                case Surface.Ice:
                    for (int i = 0; i < 5; i++)
                    {
                        var g = top + new Vector3(H(t, i, 5) - 0.5f, 0, H(t, i, 7) - 0.5f) * 0.8f;
                        var d = Radial(H(t, i, 9) * Mathf.Tau) * (0.10f + 0.14f * H(t, i, 11));
                        ink.Stroke(g - d, g + d, 0.006f, I(Ramp.Frost, 0.9f, cover));
                        if (i < 3) ink.Stroke(g, g + Up(0.07f + 0.10f * H(t, i, 13)) + d * 0.3f, 0.016f, SplatLight.Lit(Ramp.Ice, 0.6f));
                    }
                    break;
                case Surface.Ember:
                    for (int i = 0; i < 5; i++)
                    {
                        var g = top + new Vector3(H(t, i, 5) - 0.5f, 0, H(t, i, 7) - 0.5f) * 0.8f;
                        var d = Radial(H(t, i, 9) * Mathf.Tau) * (0.08f + 0.12f * H(t, i, 11));
                        ink.Stroke(g - d, g + d, 0.010f, I(Ramp.Flame, 0.45f + 0.2f * Mathf.Sin(time * 3 + i + t), cover));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float k = Mathf.PosMod(time * 1.5f + i * 0.376f + t * 0.61f, 1);
                        var g = top + Radial(t + i * 2.399f) * (0.12f + i % 4 * 0.08f) + Up(k * 0.46f) + Radial(time * 3 + i) * 0.03f * k;
                        ink.Ellipsoid(g, new Vector3(0.030f, 0.060f, 0.030f) * (1.15f - k), I(Ramp.Flame, 0.95f - 0.75f * k, cover));
                    }
                    break;
                case Surface.Mire:
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Mathf.PosMod(time * (0.5f + 0.3f * H(t, i, 3)) + H(t, i, 5), 1);
                        var g = top + new Vector3(H(t, i, 7) - 0.5f, 0, H(t, i, 9) - 0.5f) * 0.7f;
                        ink.Dot(g, 0.012f + 0.03f * k, I(k > 0.9f ? Ramp.Blight : Ramp.Mire, k > 0.9f ? 0.95f : 0.55f + 0.3f * k, cover));
                    }
                    break;
                case Surface.Pitch:
                    // Tar beads with a wet glint, a rope of them toward the next tile of the fuse; a Brimstone Trail smoulders in it.
                    for (int i = 0; i < 4; i++)
                    {
                        var g = top + new Vector3(H(t, i, 5) - 0.5f, 0, H(t, i, 7) - 0.5f) * 0.7f;
                        ink.Ellipsoid(g, new Vector3(0.05f, 0.014f, 0.04f) * (0.7f + 0.6f * H(t, i, 9)), I(Ramp.Shade, 0.6f));
                        if (World?.Brimstone[t] == true && Mathf.Sin(time * 4 + i * 2 + t) > 0.3f) ink.Dot(g + Up(0.015f), 0.012f, I(Ramp.Flame, 0.85f));
                    }
                    foreach (int n in level.Neighbors(t))
                        if (n > t && World?.Surf[n] == Surface.Pitch)
                            for (int i = 1; i < 4; i++) ink.Dot(top.Lerp(Tile(n) + Up(0.032f), i / 4f), 0.035f, I(Ramp.Shade, 0.55f));
                    break;
            }
        }
        if (changed)
        {
            surfaceImage.SetData(level.W, level.H, false, Image.Format.R8, surfaceData);
            surfaceMap.Update(surfaceImage);
        }
    }

    void Ring(Vector3 p, float r, float width, Color c, int n = 48, int dash = 1, float turn = 0) => ink.Ring(p, r, width, c, n, dash, turn);

    // Sparks thrown up and out under gravity.
    void Burst(Vector3 p, Ramp ramp, float k, int seed, int n, float radius, float size = 0.016f)
    {
        Vector3 At(Vector3 v, float rise, float u) => p + v * u + Up(rise * (2.2f * u - 2.4f * u * u));
        for (int i = 0; i < n; i++)
        {
            var v = Radial(i * 2.39996f + seed % 39) * radius * (0.25f + 0.75f * H(i, seed, 6));
            float rise = (0.5f + H(i, seed, 4)) * Mathf.Min(radius, 1.3f);
            ink.Stroke(At(v, rise, k - 0.05f), At(v, rise, k), size * (1.2f - 0.6f * k), I(ramp, 0.98f - 0.6f * k, 2 * (1 - k * k)));
        }
    }

    // Rising, swelling stippled cloud.
    void Puff(Vector3 p, Ramp ramp, float k, int seed, int n, float spread, float size)
    {
        for (int i = 0; i < n; i++)
        {
            var o = Radial(i * 2.4f + seed) * spread * (0.3f + 0.7f * k) * (0.4f + 0.6f * H(i, seed, 2));
            ink.Dot(p + o + Up(k * (0.5f + 0.5f * H(i, seed, 3)) + 0.05f * Mathf.Sin(i + k * 6)), size * (0.6f + 0.6f * k) * (0.7f + 0.5f * H(i, seed, 5)),
                I(ramp, 0.85f - 0.5f * H(i, seed, 7) - 0.2f * k, 1.3f * (1 - k)));
        }
    }

    void DrawBoard(Board board)
    {
        bool hover = World == null && Hover >= 0 && level.Map[Hover] == Terrain.Pad;
        Preview(Hover, hover && !board.Pedestals.ContainsKey(Hover) ? Brush : null);
        foreach (int t in pads)
        {
            var p = Tile(t);
            if (board.Pedestals.TryGetValue(t, out var s))
            {
                var c = SchoolLight(s.School);
                // The ring the plinth stands in is the infusion's color (the carrier's when pure).
                Ring(p + Up(0.115f), 0.47f, 0.011f, I((s.Infusion ?? s.Carrier).SchoolOf(), 0.74f), 40);
                AddLight(p + Up(1.44f), 4.2f, c, s.Mastery ? 1.05f : 0.78f, 3.0f, 0.95f);
                // Motes shed by the crest drift up and gutter out.
                for (int i = 0; i < (s.Mastery ? 9 : 5); i++)
                {
                    float k = Mathf.PosMod(clock * 0.42f + i * 0.618f + t * 0.37f, 1);
                    var q = p + Up(1.25f + 0.85f * k) + Radial(i * 2.4f + t + clock * 0.6f) * (0.30f - 0.12f * k);
                    ink.Dot(q, 0.016f * (1 - k) + 0.005f, I(s.School, 0.95f - 0.5f * k, 2 * Mathf.Sin(k * Mathf.Pi)));
                }
                if (s.Infusion is { } poured && !s.Mastery)
                    for (int i = 0; i < 6; i++)
                    {
                        // The infusion pours into the carrier.
                        float k = Mathf.PosMod(clock * 0.9f + i / 6f, 1);
                        var from = InfusionAt(t, clock);
                        ink.Dot(from.Lerp(p + Up(1.44f), k) + Up(0.10f * Mathf.Sin(k * Mathf.Pi)), 0.016f * (1 - 0.5f * k), I(poured.SchoolOf(), 0.9f - 0.3f * k));
                    }
                Seal(p, -1, s.A, World == null);
                Seal(p, 1, s.B, World == null);
            }
            else if (World == null)
            {
                // An open pad says so: a rune circle on the ground, which takes the colour of the school in hand and beckons.
                bool held = Brush != null, over = t == Hover;
                float pulse = held ? 0.5f + 0.5f * Mathf.Sin(clock * 3.4f - (t % level.W) * 0.5f) : 0;
                var ramp = held ? (Ramp)(int)Brush!.Value.SchoolOf() : Ramp.Astral;
                var glow = held ? SchoolLight(Brush!.Value.SchoolOf()) : new Color(1.0f, 0.78f, 0.36f);
                PlaceProp("rune_ring", p + Up(0.15f), new Vector3(0, clock * 0.3f + t, 0), Vector3.One * (over ? 0.47f : 0.42f + 0.03f * pulse),
                    held ? Pal.Glow(Brush!.Value.SchoolOf(), 1.1f + 0.5f * pulse) : new Color(1.25f, 0.98f, 0.52f));
                light.Ellipsoid(p + Up(0.105f), new Vector3(0.66f, 0.015f, 0.66f), glow with { A = over ? 0.22f : held ? 0.09f + 0.07f * pulse : 0.06f });
                if (over) AddLight(p + Up(0.6f), 2.6f, glow, 0.9f);
                for (int i = 0; i < (held ? 7 : 3); i++)
                {
                    float k = Mathf.PosMod(clock * 0.5f + i * 0.618f + t * 0.37f, 1);
                    ink.Dot(p + Radial(i * 2.4f + t + clock * 0.5f) * 0.34f + Up(0.14f + (held ? 1.1f : 0.5f) * k), 0.018f * (1 - k) + 0.005f, I(ramp, 0.95f - 0.4f * k, 2 * Mathf.Sin(k * Mathf.Pi)));
                }
            }
        }
        primed = true;
        for (int i = dust.Count - 1; i >= 0; i--)
        {
            var d = dust[i];
            float k = (clock - d.Born) / 0.67f;
            if (k >= 1) dust.RemoveAt(i);
            else
            {
                Burst(d.P + Up(0.2f), d.Ramp, k, i, 18, 0.75f);
                Ring(d.P + Up(0.12f), 0.3f + 0.5f * k, 0.014f, I(d.Ramp, 0.9f - 0.4f * k, 2 * (1 - k)), 32);
            }
        }
        if (Selected >= 0 && board.Pedestals.TryGetValue(Selected, out var selected))
        {
            Range(Selected, selected, true);
            PlaceProp("rune_ring", Tile(Selected) + Up(0.16f), new Vector3(0, clock * 0.42f, 0), Vector3.One * 0.76f, new Color("ffd87a"));
        }
        if (hover && Hover != Selected)
        {
            if (board.Pedestals.TryGetValue(Hover, out var socket)) Range(Hover, socket, false);
            else if (Brush is { } spell) Range(Hover, new Socket(spell), false);
        }
        foreach (int t in board.Conduits)
        {
            var p = Tile(t) + Up(0.10f);
            ink.Dot(p, 0.05f, I(Ramp.Link, 0.62f));
            ink.Dot(p + Up(0.035f), 0.022f, I(Ramp.Flame, 0.7f + 0.25f * Mathf.Sin(clock * 3 + t)));
            foreach (int n in level.Neighbors(t))
                if (board.Conduits.Contains(n) || board.Pedestals.ContainsKey(n)) ink.Stroke(p, p.Lerp(Tile(n) + Up(0.10f), 0.5f), 0.022f, I(Ramp.Link, 0.45f));
        }
        foreach (int t in gates)
        {
            bool goal = level.Map[t] == Terrain.Goal;
            var c = goal ? new Color(1.0f, 0.62f, 0.16f) : new Color(0.42f, 0.18f, 1.0f);
            var p = Tile(t);
            AddLight(p + Up(goal ? 1.33f : 1.06f), goal ? 5.6f : 4.8f, c, goal ? 0.9f : 0.8f, 5.0f, goal ? 1.25f : 1.0f);
            Heat(p + Up(goal ? 1.33f : 1.06f), goal ? 0.75f : 0.6f, 0.45f, true);
            light.Ellipsoid(p + Up(0.10f), new Vector3(0.84f, 0.018f, 0.94f), c with { A = 0.08f });
            for (int i = 0; i < 18; i++)
            {
                float k = Mathf.PosMod(clock * 0.34f + i / 18f, 1);
                ink.Dot(p + Radial(t + i * 2.4f + k * 2.2f) * (0.20f + 0.62f * k) + Up(0.12f + 1.95f * k), 0.016f,
                    I(goal ? Ramp.Astral : Ramp.Rift, 0.9f - 0.4f * k, 2 * Mathf.Sin(k * Mathf.Pi)));
            }
        }
        Wheel(board);
        Motes(new Aabb(new Vector3(-1, 0.1f, -1), new Vector3(level.W + 2, 3.2f, level.H + 2)), clock, 110);
        // Fireflies over the marsh.
        for (int i = 0; i < 28; i++)
        {
            var p = new Vector3(H(i, 8, 2) * level.W, 0.25f + H(i, 4, 2) * 1.4f, H(i, 6, 3) * level.H);
            float a = i * 2.399f + clock * 0.65f, blink = Mathf.Max(0, Mathf.Sin(a));
            if (blink > 0.05f)
                ink.Dot(p + new Vector3(Mathf.Cos(a) * 0.32f, Mathf.Sin(a * 1.5f) * 0.15f, Mathf.Sin(a) * 0.28f), 0.012f,
                    I(i % 4 == 0 ? Ramp.Astral : Ramp.Tide, 0.6f + 0.39f * blink, 2 * blink));
        }
    }

    // The Vale's builders bound its magic in a great wheel laid on the water: a rim graduated like an instrument's limb,
    // a seat on it for each school, and chords from seat to seat that pass beneath the island. A seat wakes while its
    // school stands on the board.
    void Wheel(Board board)
    {
        var center = new Vector3(level.W * 0.5f, -0.455f, level.H * 0.5f);
        Vector3 radii = new(level.W * 0.5f + 2.2f, 0, level.H * 0.5f + 2.9f);
        Vector3 At(float a, float k = 1) => center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radii * k;
        var dim = I(Ramp.Soul, 0.42f);
        for (int i = 0; i < 180; i++)
        {
            float a = i * Mathf.Tau / 180, b = a + Mathf.Tau / 180, turn = clock * 0.008f;
            ink.Stroke(At(a), At(b), 0.014f, I(Ramp.Soul, 0.56f));
            ink.Stroke(At(a + turn, i % 18 == 0 ? 0.90f : i % 6 == 0 ? 0.935f : 0.962f), At(a + turn, 0.99f), 0.009f, dim);
        }
        for (int k = 0; k < 10; k++)
        {
            var school = (School)k;
            float a = k * Mathf.Tau / 10 - Mathf.Tau / 4;
            bool awake = board.Pedestals.Values.Any(s => s.School == school || s.Infusion?.SchoolOf() == school);
            float glow = awake ? 0.82f + 0.12f * Mathf.Sin(clock * 2.1f + k) : 0.42f;
            Vector3 seat = At(a, 1.03f), out_ = (seat - center).Normalized() * 0.34f, side = new Vector3(-out_.Z, 0, out_.X) * 0.62f;
            Vector3[] lozenge = [seat + out_, seat + side, seat - out_, seat - side];
            for (int j = 0; j < 4; j++) ink.Stroke(lozenge[j], lozenge[(j + 1) % 4], awake ? 0.018f : 0.012f, I(school, glow));
            if (awake) ink.Dot(seat + Up(0.02f), 0.05f, I(school, 0.97f));
            // Each seat is bound to the third from it: two five-pointed stars, one for the schools of matter and one for the laws.
            ink.Line(At(a), At(a + 3 * Mathf.Tau / 10), 0.009f, I(Ramp.Soul, 0.32f), 24);
        }
    }

    // Glyph strokes per support in a unit square, drawn to match the HUD icons.
    static readonly float[][] SealGlyph =
    [
        [-.6f, .6f, -.05f, 0, -.05f, 0, -.6f, -.6f, .05f, .6f, .6f, 0, .6f, 0, .05f, -.6f],
        [.2f, .75f, -.3f, .05f, -.3f, .05f, .25f, .05f, .25f, .05f, -.2f, -.75f],
        [-.75f, 0, -.3f, 0, .3f, 0, .75f, 0, 0, .75f, 0, .3f, 0, -.3f, 0, -.75f],
        [0, .8f, -.38f, -.15f, 0, .8f, .38f, -.15f, -.38f, -.15f, -.2f, -.6f, -.2f, -.6f, .2f, -.6f, .2f, -.6f, .38f, -.15f],
        [0, -.8f, 0, 0, 0, 0, -.6f, .7f, 0, 0, 0, .8f, 0, 0, .6f, .7f],
        [-.75f, 0, .75f, 0, 0, -.75f, 0, .75f, -.5f, -.5f, .5f, .5f, -.5f, .5f, .5f, -.5f],
    ];

    // A support socket hung at the viewer's left or right of the plinth: a dark seal ringed in the support's color
    // and cut with its glyph; an empty socket shows as a faint ring while the board can still be edited.
    void Seal(Vector3 plinth, int side, Support? support, bool showEmpty)
    {
        if (support == null && !showEmpty) return;
        var c = plinth + Up(0.56f) + CamRight * (side * 0.50f) + CamBack * 0.5f;
        const float r = 0.15f;
        Vector3 At(float x, float y) => c + (CamRight * x + CamUp * y) * r;
        var ramp = support is { } s ? SupportRamp[(int)s] : Ramp.Link;
        var rim = I(ramp, support == null ? 0.85f : 0.72f);
        for (int i = 0; i < 12; i += support == null ? 2 : 1)
            ink.Stroke(At(Mathf.Cos(i * Mathf.Tau / 12), Mathf.Sin(i * Mathf.Tau / 12)), At(Mathf.Cos((i + 1) * Mathf.Tau / 12), Mathf.Sin((i + 1) * Mathf.Tau / 12)), 0.012f, rim);
        if (support is not { } kind)
        {
            ink.Stroke(At(-0.4f, 0), At(0.4f, 0), 0.010f, rim);
            ink.Stroke(At(0, -0.4f), At(0, 0.4f), 0.010f, rim);
            return;
        }
        ink.Disc(c - CamBack * 0.02f, CamBack, r * 0.62f, I(Ramp.Shade, 0.9f));
        var g = SealGlyph[(int)kind];
        for (int i = 0; i < g.Length; i += 4)
            ink.Stroke(At(g[i], g[i + 1]) + CamBack * 0.02f, At(g[i + 2], g[i + 3]) + CamBack * 0.02f, 0.011f, I(ramp, 0.97f));
        if (kind == Support.Amplify) ink.Dot(c + CamBack * 0.02f, 0.016f, I(ramp, 0.97f));
    }

    void Range(int t, Socket s, bool selected)
    {
        var p = Tile(t) + Up(0.14f);
        var school = s.School;
        if (s.Carrier == Spell.EclipseMonolith)
        {
            // The Monolith's reach is its bearing: a line across the whole map.
            var (bx, by) = World.Bearing[s.Aim];
            var dir = new Vector3(bx, 0, by).Normalized();
            float far = level.W + level.H;
            ink.Line(p, p + dir * far, 0.016f, I(school, 0.85f, selected ? 2 : 0.9f), (int)far * 3);
            for (int i = 1; i < 12; i++) ink.Dot(p + dir * (i * 1.6f + Mathf.PosMod(clock * 1.5f, 1.6f)), 0.03f, I(school, 0.95f));
            return;
        }
        float r = s.Range / (float)Content.Tile;
        Ring(p, r, 0.012f, I(school, 0.72f, selected ? 2 : 0.8f), 96, 2, clock * 0.05f);
        for (int i = 0; i < 8; i++)
        {
            var d = Radial(i * Mathf.Pi / 4 + clock * 0.05f);
            ink.Stroke(p + d * (r - 0.10f), p + d * (r + 0.08f), 0.014f, I(school, 0.85f));
        }
    }

    void DrawWorld(World w)
    {
        drawn++;
        if (flowOf != w) { (flowDist, flowNext) = level.Flow(w.Board.Walls); flowOf = w; }
        bonds.Clear();
        foreach (var e in w.Enemies)
        {
            float height = EnemyHeight(e, GameClock);
            var feet = EnemyAt(e, Alpha);
            var at = feet + Up(height * 0.56f);
            if (e.Doll) { Effigy(e, feet); continue; }
            Held(e, feet, at, height);
            if (e.Bond != 0)
            {
                if (bonds.TryGetValue(e.Bond, out var previous)) Chain(previous, at, 1);
                Ring(at - Up(height * 0.3f), 0.24f, 0.012f, I(School.Link, 0.8f), 12, 2, GameClock * 2);
                bonds[e.Bond] = at;
            }
            if (e.Def.Ward && e.Ward == 0)
                for (int j = 0; j < 6; j++)
                    ink.Dot(at + Radial(GameClock * 2.2f + j * Mathf.Tau / 6) * 0.32f + Up(0.12f * Mathf.Sin(GameClock * 3 + j * 2)), 0.02f, I(School.Frost, 0.9f));
            int flick = (int)(GameClock * 14);
            for (int j = 0; j < 4; j++)
            {
                float k = Mathf.PosMod(GameClock * 1.9f + e.Id * 0.37f + j / 4f, 1);
                var around = Radial(e.Id + j * 2.4f + k * 1.4f) * 0.19f;
                if (e.Burning > 0)
                    ink.Ellipsoid(at + around * (1 - 0.5f * k) + Up(-0.1f + k * 0.62f), new Vector3(0.034f, 0.07f, 0.034f) * (1.2f - k), I(Ramp.Flame, 0.97f - 0.7f * k));
                if (e.Charged > 0 && j < 2 && H(j, e.Id, flick) > 0.45f)
                {
                    var a = at + around * 1.2f + Up(H(j, e.Id, flick + 3) * 0.4f - 0.2f);
                    ink.Stroke(a, a + new Vector3(H(j, 1, flick) - 0.5f, H(j, 2, flick) - 0.5f, H(j, 3, flick) - 0.5f) * 0.3f, 0.010f, I(Ramp.Storm, 0.98f));
                }
                if (e.Blighted > 0 && j < 3)
                    ink.Dot(at + around + Up(0.2f - k * 0.5f), 0.022f * (1 - k) + 0.006f, I(Ramp.Blight, 0.85f - 0.5f * k));
                if (e.Soaked > 0 && j < 3)
                    ink.Ellipsoid(at + around + Up(0.25f - k * k * 0.6f), new Vector3(0.012f, 0.030f, 0.012f), I(Ramp.Tide, 0.9f - 0.3f * k));
            }
            if (e.Burning > 0) AddLight(at, 1.6f, new Color(1.2f, 0.44f, 0.08f), 0.6f, 0.5f);
        }
        for (int t = 0; t < w.Surf.Length; t++)
        {
            var p0 = Tile(t);
            if (w.Spike[t] != 0)
                PlaceProp("iron_spike", p0, new Vector3(0, (t * 1.7f) % Mathf.Tau, 0), Vector3.One * 0.92f);
            if (w.Caltrop[t] > 0)
                PlaceProp("caltrops", p0 + Up(-0.06f * (1 - Mathf.Min(1, w.Caltrop[t] / 20f))), new Vector3(0, t * 2.3f, 0), Vector3.One, w.Barbed[t] ? new Color(1.35f, 0.72f, 0.55f) : null);
            if (w.Prism[t] > 0)
            {
                // Hoarfrost: the fallen shards stand on the tile as prisms that catch the light.
                float stand = Mathf.Min(1, w.Prism[t] / 20f);
                for (int i = 0; i < 3; i++)
                    PlaceProp("ice_shard", p0 + Radial(t + i * 2.1f) * 0.22f, new Vector3(0.18f * (H(t, i, 2) - 0.5f), t + i * 1.7f, 0.18f * (H(t, i, 3) - 0.5f)), Vector3.One * (0.62f * stand));
                if (H(t, (int)(GameClock * 6), 4) > 0.6f) light.Dot(p0 + Radial(t + GameClock) * 0.2f + Up(0.35f), 0.12f, new Color(0.6f, 0.9f, 1.3f, 0.3f));
            }
            if (w.Static[t] > 0)
            {
                // Ion wake: the ground still crackles.
                int flick = (int)(GameClock * 16);
                float live = w.Static[t] / (float)Content.StaticTicks;
                for (int i = 0; i < 2; i++)
                    if (H(t, i, flick) < 0.25f + 0.6f * live)
                    {
                        var q = p0 + new Vector3(H(t, i, flick + 1) - 0.5f, 0, H(t, i, flick + 2) - 0.5f) * 0.7f + Up(0.04f);
                        var d = Radial(H(t, i, flick + 3) * Mathf.Tau) * 0.12f;
                        ink.Stroke(q - d, q + d * 0.3f + Up(0.03f), 0.008f, I(Ramp.Storm, 0.97f));
                        ink.Stroke(q + d * 0.3f + Up(0.03f), q + d + Radial(flick) * 0.05f, 0.007f, I(Ramp.Storm, 0.9f));
                    }
            }
            if (w.Humid[t] > 0)
                // Resonant mist: a damp shimmer hanging low.
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.PosMod(GameClock * 0.25f + i * 0.33f + t * 0.13f, 1);
                    ink.Dot(p0 + Radial(t + i * 2.4f + GameClock * 0.2f) * 0.3f + Up(0.15f + 0.2f * k), 0.012f, I(i == 0 ? Ramp.Astral : Ramp.Tide, 0.9f, 2 * Mathf.Sin(k * Mathf.Pi)));
                }
            if (w.Scald[t] > 0) Clouds(t, p0, 2, w.Scald[t]);
            else
            {
                if (w.Miasma[t] > 0) Clouds(t, p0, 1, w.Miasma[t]);
                if (w.Steam[t] > 0) Clouds(t, p0, 0, w.Steam[t]);
            }
        }
        DrawTowers(w);
        DrawShots(w);
        stale.Clear();
        foreach (var (key, v) in ages) if (v.Seen != drawn) stale.Add(key);
        foreach (int key in stale) ages.Remove(key);
        // Singularity: a lightless heart, ink dragged into a tightening spiral, twin rune rings.
        foreach (var well in w.Fields)
        {
            if (well.Spell == Spell.MonsoonSpire) { Squall(well); continue; }
            var p = FloorAt(well.X, well.Y) + Up(0.34f);
            float r = well.Radius / (float)Content.Tile;
            AddLight(p + Up(0.4f), r * 2.2f, SchoolLight(School.Force), 1.35f, 8.0f);
            Heat(p + Up(0.1f), r * 1.05f, 0.9f, true);
            PlaceProp("rune_ring", p - Up(0.06f), new Vector3(0.22f * Mathf.Sin(GameClock * 2.4f), GameClock * 1.9f, 0.16f), Vector3.One * (r * 0.82f), Pal.Of(School.Force, 2));
            PlaceProp("rune_ring", p + Up(0.18f), new Vector3(-0.32f, -GameClock * 2.6f, 0.25f * Mathf.Cos(GameClock * 1.8f)), Vector3.One * (r * 0.48f), Pal.Of(School.Force, 3));
            ink.Dot(p + Up(0.1f), 0.085f, I(Ramp.Shade, 0));
            Ring(p + Up(0.1f), 0.16f, 0.014f, I(School.Force, 0.97f), 14, 1, -GameClock * 5);
            for (int i = 0; i < 44; i++)
            {
                float k = Mathf.PosMod(GameClock * 0.9f + i / 44f, 1), a = i * 2.399f + k * 5.2f;
                var q = p + Radial(a) * r * (1 - k) + Up(0.1f * k);
                ink.Stroke(q, q + Radial(a + 1.2f) * (0.05f + 0.10f * k), 0.012f + 0.010f * k, I(School.Force, 0.35f + 0.6f * k, 2 * Mathf.Min(1, k * 4)));
            }
        }
        foreach (var (tick, tower, tile) in w.Sigils)
        {
            var p = Tile(tile) + Up(0.20f);
            float r = (Content.SigilRadius + tower.Area) / (float)Content.Tile;
            float k = 1 - (tick - w.Tick - Alpha) / Content.SigilTicks;
            AddLight(p + Up(0.3f), r * 2.0f, SchoolLight(School.Time), 1.15f, 7.0f);
            PlaceProp("rune_ring", p, new Vector3(0, GameClock * 1.2f, 0), Vector3.One * (r * 0.92f), Pal.Of(School.Time, 2));
            for (int i = 0; i < 12; i++) ink.Dot(p + Radial(i * Mathf.Tau / 12) * r * 0.62f, i % 3 == 0 ? 0.022f : 0.012f, I(School.Time, 0.8f));
            ink.Stroke(p, p + Radial(k * Mathf.Tau - Mathf.Pi / 2) * (r * 0.60f), 0.016f, I(School.Time, 0.98f));
            ink.Stroke(p, p + Radial(k * Mathf.Tau * 12 - Mathf.Pi / 2) * (r * 0.40f), 0.012f, I(School.Time, 0.8f));
            ink.Dot(p, 0.03f, I(School.Time, 0.99f));
        }
    }

    float Age(int key)
    {
        var (born, _) = ages.TryGetValue(key, out var v) ? v : (GameClock, 0);
        ages[key] = (born, drawn);
        return Mathf.Max(0, GameClock - born);
    }
    static Vector3 Rot(Vector3 d) { d = d.Normalized(); return new(-Mathf.Asin(Mathf.Clamp(d.Y, -1, 1)), Mathf.Atan2(d.X, d.Z), 0); }
    static Vector3 Flat(Vector3 d) => new Vector3(d.X, 0, d.Z).Normalized();
    static Vector3 IcicleAt(int i) => i == 0 ? Vector3.Zero : Radial(i * 2.3f) * 0.2f;
    Vector3 Eave(Tower t) => Tile(t.Spot).Lerp(Tile(t.Tile), 0.05f) + Up(1.32f);
    Vector3 PodAt(Tower t) => Tile(t.Spot).Lerp(Tile(t.Tile), 0.32f);

    // The road through a tile: `up` tiles toward the spawn, it, then `down` toward the gate.
    List<int> Lane(int tile, int up, int down)
    {
        var line = new List<int> { tile };
        if (flowOf == null) return line;
        for (int k = 0, t = tile; k < up && (t = Upstream(t)) >= 0; k++) line.Insert(0, t);
        for (int k = 0, t = tile; k < down && flowDist[t] > 0 && flowNext[t] >= 0; k++) line.Add(t = flowNext[t]);
        return line;
    }
    int Upstream(int t)
    {
        foreach (int n in level.Neighbors(t)) if (flowNext[n] == t && level.Walkable(n) && !flowOf!.Board.Walls.Contains(n)) return n;
        return -1;
    }
    /// The yaw that turns a gallows (posts along x) across the road at a tile.
    float Across(int t)
    {
        if (flowOf == null) return 0;
        int n = flowDist[t] > 0 && flowNext[t] >= 0 ? flowNext[t] : Upstream(t);
        return n >= 0 && n / level.W == t / level.W ? Mathf.Pi / 2 : 0;
    }
    /// Toward the nearest edge of the road at a tile.
    Vector3 Beside(int t)
    {
        foreach (int n in level.Neighbors(t)) if (!level.Walkable(n)) return Tile(n) - Tile(t);
        return Vector3.Zero;
    }

    // A circle of strokes in the plane of u and v.
    void Hoop(Vector3 c, Vector3 u, Vector3 v, float r, float width, Color col, int n = 16)
    {
        var prev = c + u * r;
        for (int i = 1; i <= n; i++)
        {
            float a = i * Mathf.Tau / n;
            var q = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
            ink.Stroke(prev, q, width, col);
            prev = q;
        }
    }

    // Steam rises white; Miasma rolls low, sick green and grey; Scald boils up yellow-green, both at once.
    void Clouds(int t, Vector3 p0, int kind, int left)
    {
        float k, life = Mathf.Min(1, left / 15f);
        switch (kind)
        {
            case 0:
                for (int i = 0; i < 9; i++)
                {
                    k = Mathf.PosMod(GameClock * 0.32f + i * 0.376f + t * 0.17f, 1);
                    var p = p0 + Radial(t + i * 2.399f + GameClock * 0.3f) * (0.12f + i % 4 * 0.09f) + Up(0.22f + k * 0.85f);
                    ink.Dot(p, 0.075f + 0.05f * Mathf.Sin(k * Mathf.Pi), I(Ramp.Steam, 0.95f - 0.45f * H(i, t, 3) - 0.25f * k, 0.95f * Mathf.Sin(k * Mathf.Pi)));
                }
                break;
            case 1:
                for (int i = 0; i < 18; i++)
                {
                    k = Mathf.PosMod(GameClock * 0.2f + i * 0.382f + t * 0.17f, 1);
                    float s = Mathf.Sin(k * Mathf.Pi);
                    var p = p0 + Radial(t * 0.7f + i * 2.399f + k * 1.6f) * (0.06f + 0.38f * k) + Up(0.06f + 0.16f * s * H(i, t, 5));
                    if (i % 6 == 5) ink.Dot(p + Up(0.06f), 0.013f, I(Ramp.Blight, 0.85f, 2 * s * life));
                    else ink.Ellipsoid(p, new Vector3(0.11f, 0.045f, 0.11f) * (0.6f + 0.6f * s), i % 3 == 0 ? I(Ramp.Steam, 0.28f + 0.15f * H(i, t, 3), s * life) : I(Ramp.Mire, 0.58f + 0.17f * H(i, t, 4), s * life));
                }
                break;
            default:
                for (int i = 0; i < 11; i++)
                {
                    k = Mathf.PosMod(GameClock * 0.7f + i * 0.376f + t * 0.17f, 1);
                    var p = p0 + Radial(t + i * 2.399f - GameClock * 0.8f) * (0.1f + i % 4 * 0.08f) * (1 + k) + Up(0.12f + k * 1.0f);
                    ink.Dot(p, 0.06f + 0.06f * Mathf.Sin(k * Mathf.Pi), i % 3 == 0 ? I(Ramp.Blight, 0.75f - 0.3f * k, 1.2f * Mathf.Sin(k * Mathf.Pi)) : I(Ramp.Steam, 0.9f - 0.3f * k, Mathf.Sin(k * Mathf.Pi)));
                }
                for (int i = 0; i < 3; i++)
                {
                    k = Mathf.PosMod(GameClock * 1.3f + i * 0.33f + t * 0.3f, 1);
                    ink.Dot(p0 + new Vector3(H(t, i, 5) - 0.5f, 0, H(t, i, 6) - 0.5f) * 0.6f + Up(0.04f), 0.01f + 0.03f * k, I(Ramp.Blight, 0.9f, 2 * (1 - k)));
                }
                light.Dot(p0 + Up(0.4f), 0.45f, new Color(0.6f, 0.9f, 0.2f, 0.05f));
                break;
        }
    }

    // What the new spells hold a foe in: a tomb, a stasis cage, an anchor, a harpoon, rot, a knot to a stronger foe.
    void Held(Enemy e, Vector3 feet, Vector3 at, float height)
    {
        if (e.Entomber != null && e.Frozen > 0)
        {
            float grow = Mathf.SmoothStep(0, 1, Age(e.Id * 8 + 1) / 0.22f), s = height * 0.9f;
            PlaceProp("ice_tomb", feet, new Vector3(0, e.Id * 1.3f, 0), new Vector3(1.3f * s, grow * s, 1.3f * s));
            Ring(feet + Up(0.04f), 0.48f, 0.012f, I(Ramp.Frost, 0.85f, 1.6f), 20, 2, e.Id);
            // About to break: cracks run over the ice.
            if (e.Frozen < 8)
                for (int i = 0; i < 5; i++)
                {
                    var c = feet + Up(height * (0.2f + 0.6f * H(i, e.Id, 1))) + CamBack * 0.36f + CamRight * (0.3f * (H(i, e.Id, 2) - 0.5f));
                    var d = (CamRight * (H(i, e.Id, 3) - 0.5f) + CamUp * (H(i, e.Id, 4) - 0.5f)) * (0.12f + 0.03f * (8 - e.Frozen));
                    ink.Stroke(c - d, c + d, 0.008f, I(Ramp.Frost, 0.99f));
                }
        }
        if (e.Stasis > 0)
        {
            // Brass rings snap shut round it; the spark inside swells with every blow it holds.
            float snap = Mathf.SmoothStep(0, 1, Age(e.Id * 8 + 2) / 0.18f), r = height * (0.62f - 0.22f * snap);
            var brass = new Color(1.25f, 1.0f, 0.6f);
            PlaceProp("astrolabe", at, new Vector3(0, e.Id + GameClock * 0.15f, 0), Vector3.One * r, brass);
            PlaceProp("astrolabe", at, new Vector3(Mathf.Pi / 2, e.Id, GameClock * 0.1f), Vector3.One * (r * 0.92f), brass);
            float held = Mathf.Min(e.Held, 80) / 80f;
            ink.Dot(at + CamBack * 0.3f, 0.03f + 0.07f * held, I(Ramp.Time, 0.99f));
            light.Dot(at, 0.3f + 0.4f * held, new Color(1.3f, 1.0f, 0.4f, 0.15f + 0.25f * held));
            AddLight(at, 2.4f, SchoolLight(School.Time), 0.6f + 0.9f * held, 5);
        }
        if (e.AnchorT > 0)
        {
            // The anchor stands where it will be snapped back to, a gold thread back to it, a hand counting down.
            var anchor = FloorAt(e.AnchorX, e.AnchorY);
            float drop = Mathf.Max(0, 1 - Age(e.Id * 8 + 3) / 0.18f);
            PlaceProp("chrono_anchor", anchor + Up(1.2f * drop * drop), new Vector3(0, e.Id, 0), Vector3.One * 1.3f);
            int n = Math.Clamp((int)(anchor.DistanceTo(feet) * 5), 2, 30);
            for (int i = 1; i < n; i++) ink.Dot(anchor.Lerp(at, i / (float)n) + Up(0.3f * (1 - i / (float)n)), 0.01f, I(Ramp.Time, 0.85f, 1.4f));
            float left = Mathf.Clamp(e.AnchorT / (float)Content.AnchorTicks, 0, 1);
            for (int i = 0; i < 16 * left; i++)
            {
                float a = -Mathf.Pi / 2 + i * Mathf.Tau / 16;
                ink.Stroke(anchor + Up(0.05f) + Radial(a) * 0.36f, anchor + Up(0.05f) + Radial(a + Mathf.Tau / 16) * 0.36f, 0.016f, I(Ramp.Time, 0.95f));
            }
        }
        if (e.Pinned > 0) PlaceProp("harpoon", feet + Up(0.2f), Rot(new Vector3(0.35f, -1, 0.25f)), Vector3.One * 1.2f);
        if (e.Rot > 0)
        {
            // Putrid: rot pulsing in it three times over, thorns of it standing out.
            float beat = Mathf.PosMod(GameClock * 3.6f + e.Id * 0.3f, 1);
            Ring(at - Up(height * 0.15f), 0.34f * (1 - beat) + 0.08f, 0.014f, I(Ramp.Blight, 0.95f, 2 * beat), 14);
            for (int i = 0; i < 4; i++)
            {
                var d = new Vector3(Mathf.Cos(i * 1.6f + e.Id), 0.5f * (H(i, e.Id, 1) - 0.3f), Mathf.Sin(i * 1.6f + e.Id));
                ink.Stroke(at + d * 0.12f, at + d * 0.3f, 0.01f, I(Ramp.Mire, 0.75f));
            }
        }
        if (e.Martyr is { Dead: false } boss)
        {
            // Martyr's Knot: a crimson cord from the weak to the strong, a noose round the weak one's neck.
            var to = EnemyAt(boss, Alpha) + Up(EnemyHeight(boss, GameClock) * 0.56f);
            int n = Math.Clamp((int)(at.DistanceTo(to) * 8), 4, 50);
            var prev = at;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n;
                var q = at.Lerp(to, u) - Up(0.18f * Mathf.Sin(u * Mathf.Pi)) + Up(0.02f * Mathf.Sin(u * 30 + GameClock * 4));
                ink.Stroke(prev, q, i % 2 == 0 ? 0.014f : 0.009f, i % 3 == 0 ? I(Ramp.Time, 0.9f) : I(Ramp.Blood, 0.8f));
                prev = q;
            }
            Ring(at + Up(height * 0.18f), 0.13f, 0.012f, I(Ramp.Blood, 0.9f), 12);
        }
        if (e.Def.Flying && e.Grounded > 0)
            // Grounded: weight bears down on it.
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.PosMod(GameClock * 1.6f + i / 3f, 1);
                Ring(at + Up(0.75f - 0.6f * u), 0.25f - 0.1f * u, 0.012f, I(Ramp.Force, 0.9f, 2 * Mathf.Sin(u * Mathf.Pi)), 14, 2, i);
            }
    }

    // A Quarry Effigy's doll: a stone idol risen by the road, gold wire running from its heart to the foe it stands for.
    void Effigy(Enemy doll, Vector3 feet)
    {
        var foe = doll.Proxy!;
        var target = EnemyAt(foe, Alpha) + Up(EnemyHeight(foe, GameClock) * 0.56f);
        float rise = Mathf.SmoothStep(0, 1, Age(doll.Id * 8 + 4) / 0.35f) * Mathf.Min(1, doll.Life / 10f);
        var face = target - feet;
        PlaceProp("effigy", feet + Up(-0.95f * (1 - rise)), new Vector3(0, Mathf.Atan2(face.X, face.Z), 0), Vector3.One * 1.1f);
        var heart = feet + Up(0.6f * rise);
        int n = Math.Clamp((int)(heart.DistanceTo(target) * 4), 3, 40);
        ink.Line(heart, target, 0.006f, I(Ramp.Link, 0.92f, 1.4f * rise), n);
        for (int i = 0; i < 4; i++) ink.Dot(heart.Lerp(target, Mathf.PosMod(GameClock * 0.7f + i / 4f, 1)), 0.022f, I(Ramp.Link, 0.99f, 2 * rise));
        light.Dot(heart, 0.22f, new Color(1.2f, 0.85f, 0.4f, 0.12f * rise));
        Ring(feet + Up(0.05f), 0.32f, 0.01f, I(Ramp.Link, 0.85f, 1.6f * rise), 20, 2, GameClock);
    }

    // A Monsoon squall: a bank of cloud, dark beneath and paler on top, raining across its reach, rings where the drops land.
    void Squall(Field f)
    {
        var c = FloorAt(f.X, f.Y);
        float r = f.Radius / (float)Content.Tile, life = Mathf.Min(1, (f.Max - f.Life + Alpha) / 8f) * Mathf.Min(1, Mathf.Max(0, f.Life - Alpha) / 10f);
        for (int i = 0; i < 44; i++)
        {
            float top = H(i, f.Id, 3);
            var p = c + Radial(i * 2.4f + GameClock * 0.15f) * r * 0.85f * Mathf.Sqrt(H(i, f.Id, 1)) + Up(1.8f + 0.25f * top + 0.06f * Mathf.Sin(GameClock * 0.9f + i));
            ink.Ellipsoid(p, new Vector3(0.16f, 0.08f, 0.16f) * (0.7f + 0.5f * H(i, f.Id, 2)) * life, I(Ramp.Steam, 0.04f + 0.42f * top * top, 1.1f));
        }
        for (int i = 0; i < 56; i++)
        {
            float u = Mathf.PosMod(GameClock * 2.4f + H(i, f.Id, 4), 1);
            var p = c + Radial(H(i, f.Id, 5) * Mathf.Tau) * r * 0.85f * Mathf.Sqrt(H(i, f.Id, 6)) + Up(1.75f * (1 - u)) + new Vector3(0.12f, 0, 0.05f) * u;
            ink.Stroke(p, p + Up(0.26f) - new Vector3(0.03f, 0, 0.012f), 0.011f, I(Ramp.Tide, 0.88f, 2 * life));
        }
        for (int i = 0; i < 9; i++)
        {
            float u = Mathf.PosMod(GameClock * 1.7f + H(i, f.Id, 7), 1);
            Ring(c + Radial(H(i, f.Id, 8) * Mathf.Tau + (int)(GameClock * 1.7f + H(i, f.Id, 7))) * r * 0.7f * H(i, f.Id, 9) + Up(0.04f), 0.03f + 0.16f * u, 0.008f, I(Ramp.Tide, 0.85f, 2 * (1 - u) * life), 12);
        }
        AddLight(c + Up(1.4f), r * 1.8f, new Color(0.35f, 0.6f, 0.8f), 0.6f * life, 4);
    }

    // Sparks skitter along the road trailing jagged tails; Ball Lightning glides inside its gyroscope of rings and pulses.
    // A Derived shot is silvered.
    void DrawShots(World w)
    {
        int flick = (int)(GameClock * 24);
        foreach (var s in w.Shots)
        {
            var p = FloorAt(s.X - (int)(s.VX * (1 - Alpha)), s.Y - (int)(s.VY * (1 - Alpha)));
            var v = new Vector3(s.VX, 0, s.VY).Normalized();
            var ramp = s.Derived ? Ramp.Soul : Ramp.Storm;
            if (s.Spell == Spell.Spark)
            {
                p += Up(0.1f);
                light.Dot(p, 0.16f, new Color(0.6f, 0.5f, 1.3f, s.Derived ? 0.2f : 0.4f));
                ink.Dot(p + CamBack * 0.04f, s.Derived ? 0.022f : 0.032f, I(ramp, 0.99f));
                var prev = p;
                for (int j = 0; j < 5; j++)
                {
                    var q = p - v * (0.08f * (j + 1)) + new Vector3(H(j, s.Id, flick) - 0.5f, (H(j, s.Id, flick + 1) - 0.5f) * 0.5f, H(j, s.Id, flick + 2) - 0.5f) * (0.035f * (j + 1));
                    ink.Stroke(prev, q, 0.013f * (1 - j / 5f), I(ramp, 0.95f - 0.08f * j));
                    prev = q;
                }
                if (H(s.Id, flick, 3) > 0.5f) ink.Stroke(p, p + Radial(flick + s.Id) * 0.14f - Up(0.09f), 0.007f, I(ramp, 0.9f));
                continue;
            }
            p += Up(0.55f);
            AddLight(p, 3.2f, SchoolLight(School.Storm), s.Derived ? 0.5f : 0.9f, 7);
            light.Dot(p, 0.3f, new Color(0.6f, 0.5f, 1.3f, 0.1f));
            ink.Dot(p, 0.1f, I(ramp, 0.6f, 1.6f));
            ink.Dot(p + CamBack * 0.12f, 0.055f, I(ramp, 0.97f));
            for (int j = 0; j < 3; j++)
            {
                float a = GameClock * (2.2f + j) + j * 2.1f;
                var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var n = new Vector3(-Mathf.Sin(a) * Mathf.Sin(j + 0.7f), Mathf.Cos(j + 0.7f), Mathf.Cos(a) * Mathf.Sin(j + 0.7f));
                Hoop(p, u, n.Cross(u).Normalized(), 0.2f + 0.03f * j, 0.011f, I(Ramp.Link, 0.8f), 14);
            }
            if (H(s.Id, flick, 5) > 0.55f)
                Lightning(p, p with { Y = 0 } + Radial(flick * 1.7f + s.Id) * (0.3f + 0.4f * H(s.Id, flick, 6)), flick * 13 + s.Id, 0.9f, 0.35f);
            // Each pulse of Conduct rings out across the ground beneath it.
            float pulse = (Content.BallEvery - 1 - s.Life % Content.BallEvery + Alpha) / Content.BallEvery;
            Ring(p with { Y = 0.06f }, Content.BallReach / 1000f * pulse, 0.014f, I(ramp, 0.95f, 2 * (1 - pulse)), 24);
        }
    }

    // What stands by a tower between its casts: hung icicles, a cocked blade, a swelling bulb, banked charge, live wires,
    // strings, a far waystone, a recorded ghost, a sweeping ray, gathered light, and the auras of the passive towers.
    void DrawTowers(World w)
    {
        foreach (var t in w.Towers)
        {
            var foot = Tile(t.Tile);
            var crest = foot + Up(1.44f);
            float r = t.Range / (float)Content.Tile;
            var road = t.Spot >= 0 ? Tile(t.Spot) : foot;
            switch (t.Spell)
            {
                case Spell.IcicleEaves when t.Spot >= 0:
                {
                    // A rime crust reaches from the tower over the road; up to three icicles hang from it.
                    var hang = Eave(t);
                    ink.Stroke(crest - Up(0.25f), hang + Up(0.02f), 0.05f, I(Ramp.Frost, 0.3f));
                    ink.Stroke(crest - Up(0.18f), hang + Up(0.06f), 0.024f, I(Ramp.Frost, 0.85f));
                    for (int i = 0; i < t.Charge; i++)
                        PlaceProp("icicles", hang + IcicleAt(i), new Vector3(0, i * 2.1f + t.Tile, 0), Vector3.One * 0.8f);
                    if (t.Charge > 0)
                    {
                        float u = Mathf.PosMod(GameClock * 0.8f + t.Tile * 0.3f, 1);
                        ink.Ellipsoid(hang - Up(0.42f + 1.0f * u * u), new Vector3(0.009f, 0.022f, 0.009f), I(Ramp.Frost, 0.95f, 2 * (1 - u)));
                    }
                    break;
                }
                case Spell.GuillotinePendulum when t.Spot >= 0:
                {
                    // The gallows straddles the road; the blade cranks up as the tower readies and waits at the top.
                    float yaw = Across(t.Spot), up = t.Charge > 0 ? 1 : Mathf.Clamp(1 - (t.Ready - Alpha) / Math.Max(1, t.Cooldown), 0, 1);
                    PlaceProp("guillotine", road, new Vector3(0, yaw, 0), Vector3.One);
                    var blade = road + Up(0.47f + 1.25f * up);
                    PlaceProp("guillotine_blade", blade, new Vector3(0, yaw, 0), Vector3.One);
                    if (t.Charge > 0)
                    {
                        var along = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
                        float g = Mathf.PosMod(GameClock * 0.6f + t.Tile * 0.2f, 1.6f) - 0.3f;
                        if (g < 1) light.Dot(blade + along * (0.76f * g - 0.38f) - Up(0.4f - 0.14f * g) + CamBack * 0.05f, 0.08f, new Color(1.2f, 1.1f, 1.0f, 0.5f));
                    }
                    break;
                }
                case Spell.SporePod when t.Spot >= 0:
                {
                    // The bulb swells with each death near it and beats faster as it nears bloom.
                    float full = t.Charge / (float)Content.PodBloom, s = (0.35f + 0.65f * full) * (1 + 0.05f * Mathf.Sin(GameClock * (2.5f + 7 * full) + t.Tile));
                    var pod = PodAt(t);
                    PlaceProp("spore_pod", pod, new Vector3(0, t.Tile, 0), Vector3.One * s);
                    for (int i = 0; i < 2 + 3 * t.Charge; i++)
                    {
                        float u = Mathf.PosMod(GameClock * 0.3f + i * 0.618f, 1);
                        ink.Dot(pod + Radial(i * 2.4f + GameClock * 0.4f) * (0.12f * (1 + u)) + Up(0.5f * s + 0.6f * u), 0.012f * (1 - u) + 0.004f, I(Ramp.Blight, 0.95f - 0.4f * u, 2 * Mathf.Sin(u * Mathf.Pi)));
                    }
                    light.Dot(pod + Up(0.3f * s), 0.35f * s, new Color(0.5f, 1.0f, 0.2f, 0.05f + 0.1f * full));
                    break;
                }
                case Spell.TeslaCapacitor:
                {
                    // Banked charge orbits the coils as beads; once there is enough to discharge they crackle.
                    int beads = Math.Min(t.Charge, 12);
                    bool primed = t.Charge >= Content.TeslaMin;
                    int flick = (int)(GameClock * 14);
                    for (int i = 0; i < beads; i++)
                        ink.Dot(crest - Up(0.3f) + Radial(GameClock * (primed ? 3.5f : 1.5f) + i * Mathf.Tau / 12) * 0.38f + Up(0.06f * Mathf.Sin(GameClock * 5 + i)), 0.024f, I(Ramp.Storm, primed ? 0.98f : 0.75f));
                    if (primed && H(t.Tile, flick, 1) > 0.5f)
                        Lightning(crest - Up(0.3f) + Radial(flick) * 0.38f, crest + Up(0.1f), flick * 7 + t.Tile, 0.9f, 0.3f);
                    if (beads > 0) light.Dot(crest - Up(0.3f), 0.25f + 0.025f * beads, new Color(0.6f, 0.5f, 1.3f, 0.04f + 0.02f * beads));
                    break;
                }
                case Spell.EclipseMonolith:
                {
                    // Light from nearby casts spirals into the slit, which burns brighter as it fills; its bearing shows faintly.
                    float fill = t.Charge / 400f;
                    for (int i = 0; i < 3 + (int)(fill * 12); i++)
                    {
                        float u = Mathf.PosMod(GameClock * 0.45f + i * 0.618f, 1);
                        ink.Dot(crest + Radial(i * 2.4f + u * 4) * (1.3f * (1 - u)) - Up(0.5f * (1 - u)), 0.014f * (0.4f + u), I(Ramp.Astral, 0.7f + 0.29f * u, 2 * Mathf.Sin(u * Mathf.Pi)));
                    }
                    light.Stroke(crest - Up(0.45f), crest + Up(0.4f), 0.04f + 0.08f * fill, new Color(1.2f, 0.85f, 0.35f, 0.08f + 0.3f * fill));
                    var (bx, bz) = World.Bearing[t.Socket.Aim];
                    var dir = new Vector3(bx, 0, bz).Normalized();
                    for (int i = 1; i < 6; i++) ink.Dot(foot + Up(0.08f) + dir * (0.4f + i * 0.32f), 0.018f, I(Ramp.Astral, 0.85f, 1.4f * (1 - i / 7f)));
                    break;
                }
                case Spell.CoronaSweeper:
                    for (int arm = 0; arm < (t.Mastery ? 2 : 1); arm++)
                    {
                        // The bar of light sweeps round, the ground it has just crossed still glowing.
                        float a = ((t.Angle + Content.SweepStep * Alpha) / 10f + arm * 180) * Mathf.Pi / 180;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        var end = foot + dir * r + Up(0.4f);
                        light.Stroke(crest.Lerp(end, 0.2f), end, 0.15f, new Color(1.2f, 0.85f, 0.3f, 0.18f));
                        ink.Line(crest - Up(0.1f), end, 0.016f, I(Ramp.Astral, 0.97f), 10);
                        for (int j = 1; j < 6; j++)
                        {
                            var back = new Vector3(Mathf.Cos(a - j * 0.09f), 0, Mathf.Sin(a - j * 0.09f));
                            light.Stroke(foot + back * 0.6f + Up(0.05f), foot + back * r + Up(0.05f), 0.12f, new Color(1.1f, 0.8f, 0.3f, 0.09f * (1 - j / 6f)));
                        }
                        AddLight(foot + dir * (r * 0.6f) + Up(0.5f), 2.4f, SchoolLight(School.Astral), 0.8f, 4);
                    }
                    break;
                case Spell.StaticCage:
                {
                    // Live wire to each anchor; with two, the ground of the triangle drifts in toward its heart.
                    var top = foot + Up(1.0f);
                    foreach (int an in t.Anchors)
                        Wire(top, Tile(an) + Up(w.Board.Pedestals.ContainsKey(an) ? 1.0f : w.Spike[an] != 0 ? 0.7f : 0.14f), t.Tile * 31 + an);
                    if (t.Anchors.Count == 2)
                    {
                        Vector3 b = Tile(t.Anchors[0]), c = Tile(t.Anchors[1]), mid = (foot + b + c) / 3;
                        for (int i = 0; i < 12; i++)
                        {
                            float u = Mathf.PosMod(GameClock * 0.5f + i / 12f, 1), p = H(i, t.Tile, 1), q = H(i, t.Tile, 2);
                            if (p + q > 1) (p, q) = (1 - p, 1 - q);
                            var start = foot + (b - foot) * p + (c - foot) * q;
                            ink.Dot(start.Lerp(mid, u) + Up(0.06f), 0.014f, I(Ramp.Storm, 0.9f, 2 * Mathf.Sin(u * Mathf.Pi)));
                        }
                    }
                    break;
                }
                case Spell.SympatheticChime when t.Links.Count > 1:
                    // Copper strings: from the trigger tower to the chime, and on to each tower it wakes.
                    Strand(Tile(t.Links[0].Tile) + Up(1.3f), crest, t.Tile);
                    for (int i = 1; i < t.Links.Count; i++) Strand(crest, Tile(t.Links[i].Tile) + Up(1.3f), t.Tile + i);
                    break;
                case Spell.TwinWaystone when t.Spot >= 0 && w.Twin[t.Spot] >= 0:
                {
                    // Amber glyphs on the two linked tiles, a faint arc between them; alone, a split stone marks the far end.
                    int far = w.Twin[t.Spot];
                    var pair = w.Towers.Find(o => o != t && o.Spell == Spell.TwinWaystone && o.Spot == far);
                    if (pair == null)
                    {
                        var edge = Beside(far);
                        PlaceProp("waystone", Tile(far) + edge * 0.36f, new Vector3(0, Mathf.Atan2(-edge.X, -edge.Z), 0), Vector3.One * 0.8f);
                    }
                    Glyph(road, t.Tile);
                    Glyph(Tile(far), t.Tile + 1);
                    if (pair == null || t.Tile < pair.Tile) Arch(road, Tile(far), 0.35f, Mathf.PosMod(GameClock * 0.4f + t.Tile * 0.3f, 1));
                    break;
                }
                case Spell.SundialPrism when t.Spot >= 0:
                {
                    // The gnomon's shadow sweeps the road tile toward the next replay; a ghost of the recorded crest hangs over it.
                    float turn = 1 - t.Ready / (float)Math.Max(1, t.Cooldown);
                    var face = road + Up(0.045f);
                    Ring(face, 0.42f, 0.008f, I(Ramp.Time, 0.75f, 1.3f), 24, 2);
                    for (int i = 0; i < 12; i++) ink.Dot(face + Radial(i * Mathf.Tau / 12) * 0.36f, i % 3 == 0 ? 0.018f : 0.01f, I(Ramp.Time, 0.85f));
                    ink.Stroke(face, face + Radial(turn * Mathf.Tau - Mathf.Pi / 2) * 0.4f, 0.024f, I(Ramp.Shade, 0.5f));
                    if (t.Recorded is { } rec)
                        PlaceProp(rec.Spell.Key(), road + Up(0.8f + 0.05f * Mathf.Sin(GameClock * 1.7f)), new Vector3(0, Mathf.Atan2(CamBack.X, CamBack.Z) + Mathf.Sin(GameClock * 0.5f) * 0.3f, 0), Vector3.One * 0.42f, new Color(0.6f, 0.75f, 1.05f));
                    break;
                }
                case Spell.GravityAnchor:
                    // Heavy ground: a slow rune ring at its reach, motes driven down hard, the field a shade darker.
                    Ring(foot + Up(0.05f), r, 0.014f, I(School.Force, 0.7f, 1.3f), 72, 3, GameClock * 0.08f);
                    shade.Ellipsoid(foot + Up(0.03f), new Vector3(r, 0.004f, r), new Color(0.62f, 0.52f, 0.85f, 0.3f));
                    for (int i = 0; i < 14; i++)
                    {
                        float u = Mathf.PosMod(GameClock * 0.7f + H(i, t.Tile, 1), 1);
                        var p = foot + Radial(H(i, t.Tile, 2) * Mathf.Tau) * r * Mathf.Sqrt(H(i, t.Tile, 3)) + Up(1.6f * (1 - u * u) + 0.03f);
                        ink.Stroke(p, p + Up(0.06f + 0.14f * u), 0.009f, I(School.Force, 0.85f, 2 * Mathf.Sin(u * Mathf.Pi)));
                    }
                    break;
                case Spell.MetronomeSpire:
                {
                    // Twelve ticks round its reach light in turn with the world's ticks; each beat a pulse runs to every
                    // pedestal it hastens.
                    for (int i = 0; i < 12; i++)
                    {
                        bool now = w.Tick % 12 == i;
                        var d = Radial(i * Mathf.Tau / 12 - Mathf.Pi / 2);
                        ink.Stroke(foot + d * (r - 0.14f) + Up(0.05f), foot + d * (r + 0.06f) + Up(0.05f), now ? 0.024f : 0.012f, I(Ramp.Time, now ? 0.98f : 0.62f, now ? 2 : 1.2f));
                    }
                    float beat = (w.Tick % Content.HasteEvery + Alpha) / Content.HasteEvery;
                    foreach (var o in w.Towers)
                        if (o != t && Tile(o.Tile).DistanceTo(foot) <= r)
                            ink.Dot(crest.Lerp(Tile(o.Tile) + Up(1.3f), beat) + Up(0.3f * Mathf.Sin(beat * Mathf.Pi)), 0.026f, I(Ramp.Time, 0.97f, 2 * Mathf.Sin(beat * Mathf.Pi)));
                    break;
                }
                case Spell.BrimstoneBrazier:
                    // A ring of coals at its reach, and embers lifting off the hot ground inside.
                    Ring(foot + Up(0.05f), r, 0.02f, I(Ramp.Flame, 0.6f + 0.15f * Mathf.Sin(GameClock * 2 + t.Tile)), 60, 3, GameClock * 0.05f);
                    for (int i = 0; i < 10; i++)
                    {
                        float u = Mathf.PosMod(GameClock * 0.4f + H(i, t.Tile, 1), 1);
                        ink.Dot(foot + Radial(H(i, t.Tile, 2) * Mathf.Tau + u) * r * Mathf.Sqrt(H(i, t.Tile, 3)) + Up(0.05f + 0.9f * u), 0.014f * (1 - u) + 0.004f, I(Ramp.Flame, 0.95f - 0.5f * u, 2 * Mathf.Sin(u * Mathf.Pi)));
                    }
                    break;
                case Spell.DewBell:
                    // Iridescent droplets hang drifting in the air of its reach.
                    for (int i = 0; i < 12; i++)
                    {
                        float a = H(i, t.Tile, 1) * Mathf.Tau + GameClock * 0.2f, u = Mathf.PosMod(GameClock * 0.25f + H(i, t.Tile, 2), 1);
                        ink.Dot(foot + Radial(a) * r * Mathf.Sqrt(H(i, t.Tile, 3)) + Up(0.3f + 0.8f * H(i, t.Tile, 4) + 0.1f * Mathf.Sin(GameClock + i)), 0.011f, I(Sheen[i % Sheen.Length], 0.92f, 2 * Mathf.Sin(u * Mathf.Pi)));
                    }
                    break;
                case Spell.AetherTrough when t.Spot >= 0:
                    // A slow pale vortex over the tile it feeds.
                    for (int i = 0; i < 10; i++)
                    {
                        float u = Mathf.PosMod(GameClock * 0.35f + i / 10f, 1);
                        ink.Dot(road + Radial(i * 2.4f + u * 6) * 0.45f * (1 - u) + Up(0.9f * (1 - u) + 0.1f), 0.02f, I(Ramp.Steam, 0.9f, 1.6f * Mathf.Sin(u * Mathf.Pi)));
                    }
                    break;
            }
        }
        // Two facing Heliostats hold a standing wave of light between them.
        foreach (var (a, b) in w.Cavities)
        {
            Vector3 p = Tile(a.Tile) + Up(1.35f), q = Tile(b.Tile) + Up(1.35f);
            light.Stroke(p, q, 0.05f, new Color(1.2f, 0.85f, 0.3f, 0.12f));
            int n = Math.Clamp((int)(p.DistanceTo(q) * 7), 4, 60);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                ink.Dot(p.Lerp(q, u) + Up(0.07f * Mathf.Sin(u * Mathf.Pi * 4) * Mathf.Sin(GameClock * 7)), 0.012f, I(Ramp.Astral, 0.9f, 1.6f));
            }
        }
    }
    static readonly Ramp[] Sheen = [Ramp.Tide, Ramp.Frost, Ramp.Astral, Ramp.Force, Ramp.Link];

    // A live wire, jittering with current.
    void Wire(Vector3 a, Vector3 b, int seed)
    {
        int n = Math.Clamp((int)(a.DistanceTo(b) * 5), 4, 24), flick = (int)(GameClock * 18);
        var prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            var q = a.Lerp(b, u) - Up(0.1f * Mathf.Sin(u * Mathf.Pi));
            if (i < n) q += new Vector3(H(i, seed, flick) - 0.5f, H(i, seed, flick + 1) - 0.5f, H(i, seed, flick + 2) - 0.5f) * 0.05f;
            ink.Stroke(prev, q, 0.009f, I(Ramp.Storm, 0.88f + 0.11f * H(i, seed, flick + 3)));
            prev = q;
        }
        light.Stroke(a, b, 0.06f, new Color(0.5f, 0.4f, 1.2f, 0.1f));
    }

    // A thin copper string, humming.
    void Strand(Vector3 a, Vector3 b, int seed)
    {
        int n = Math.Clamp((int)(a.DistanceTo(b) * 5), 4, 30);
        var prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            var q = a.Lerp(b, u) + Up(0.015f * Mathf.Sin(u * Mathf.Pi) * Mathf.Sin(GameClock * 40 + seed));
            ink.Stroke(prev, q, 0.006f, I(Ramp.Link, 0.8f, 1.6f));
            prev = q;
        }
    }

    // An amber diamond in a ring, set into a road tile.
    void Glyph(Vector3 p, int seed)
    {
        p += Up(0.05f);
        Ring(p, 0.34f, 0.01f, I(Ramp.Link, 0.85f, 1.5f), 24, 2, GameClock * 0.1f + seed);
        for (int i = 0; i < 4; i++) ink.Stroke(p + Radial(i * Mathf.Pi / 2) * 0.2f, p + Radial((i + 1) * Mathf.Pi / 2) * 0.2f, 0.012f, I(Ramp.Link, 0.95f, 1.5f));
    }

    // A high dotted arc between two tiles, with a bright bead at u along it.
    void Arch(Vector3 a, Vector3 b, float fade, float u)
    {
        float h = 0.3f * a.DistanceTo(b) + 0.4f;
        Vector3 At(float v) => a.Lerp(b, v) + Up(h * Mathf.Sin(v * Mathf.Pi));
        int n = Math.Clamp((int)(a.DistanceTo(b) * 3), 6, 40);
        for (int i = 1; i < n; i++) ink.Dot(At(i / (float)n), 0.01f, I(Ramp.Link, 0.85f, 2 * fade));
        ink.Dot(At(u), 0.035f, I(Ramp.Link, 0.98f, 2 * Mathf.Min(1, fade * 2.5f)));
        light.Dot(At(u), 0.2f, new Color(1.2f, 0.75f, 0.3f, 0.25f * fade));
    }

    void DrawCast(Cast cast, float k)
    {
        var (f, a, b, _, _, seed, range, _, _) = cast;
        float fade = 1 - k;
        switch (f.Kind)
        {
            case FxKind.Bolt or FxKind.Arc:
                // The bolt restrikes down a new path several times as it dies; each strike flashes the stone and water about it.
                // A chained arc is a lesser thing than the bolt that began it.
                int strike = (int)(k * 6);
                bool bolt = f.Kind == FxKind.Bolt;
                float flash = fade * (0.5f + 0.5f * H(strike, seed, 5));
                Lightning(a, b, seed + strike * 17, fade, bolt ? 1 : 0.6f);
                AddLight(b + Up(0.3f), bolt ? 6.0f : 3.2f, SchoolLight(School.Storm), (bolt ? 2.4f : 1.1f) * flash, bolt ? 12.0f : 4.0f);
                if (bolt)
                {
                    AddLight(a, 3.5f, SchoolLight(School.Storm), 1.3f * flash, 6.0f);
                    Ring(b with { Y = 0.075f }, 0.12f + 0.5f * k, 0.010f, I(Ramp.Storm, 0.9f, 2 * fade), 20);
                }
                light.Dot(b, (bolt ? 0.30f : 0.18f) * fade, new Color(0.7f, 0.6f, 1.2f, 0.5f * flash));
                Burst(b, Ramp.Storm, k, seed, bolt ? 9 : 4, 0.7f, 0.012f);
                break;

            case FxKind.Beam:
                // A Chromatic Prism's beam is split white light; its fan takes the colour of the element it borrowed.
                var hue = cast.Tag > 10 ? (Ramp)(cast.Tag - 11) : Ramp.Astral;
                AddLight(b, 4.8f, SchoolLight((School)(int)hue), 1.45f * fade, 10.0f);
                Heat(b, 0.55f, 0.7f * fade);
                float girth = 0.020f + f.Arg * 0.0022f;
                // (The glow is one ellipse, drawn short so that it dies away at the beam's two ends.)
                light.Stroke(a.Lerp(b, 0.23f), a.Lerp(b, 0.77f), girth * 5, new Color(1.0f, 0.72f, 0.22f, 0.20f * fade));
                ink.Line(a, b, girth * 2.1f, I(hue, 0.55f, 0.7f * fade));
                ink.Line(a, b, girth, I(hue, 0.99f, 2 * fade));
                var beamDir = (b - a).Normalized();
                var side = beamDir.Cross(Vector3.Up).Normalized();
                var lift = side.Cross(beamDir);
                if (cast.Tag >= 10)
                    for (int j = 0; j < 3; j++)
                        ink.Line(a + (side * (j - 1) + lift) * 0.045f, b + (side * (j - 1) + lift) * 0.045f, girth * 0.7f, I(Spectrum[j], 0.92f, 1.6f * fade));
                for (int i = 0; i < 14; i++)
                {
                    float u = Mathf.PosMod(i / 14f + GameClock * 0.9f, 1), w = i * 2.4f + GameClock * 7;
                    ink.Dot(a.Lerp(b, u) + (side * Mathf.Cos(w) + lift * Mathf.Sin(w)) * (0.06f + girth), 0.011f, I(Ramp.Astral, 0.85f, 2 * fade));
                }
                float beamYaw = Mathf.Atan2(beamDir.X, beamDir.Z), beamPitch = -Mathf.Asin(Mathf.Clamp(beamDir.Y, -1, 1));
                for (int i = 0; i < 2; i++)
                    PlaceProp("rune_ring", a.Lerp(b, Mathf.PosMod(0.2f + i * 0.45f + GameClock * 0.35f, 0.92f)), new Vector3(Mathf.Pi * 0.5f + beamPitch, beamYaw, GameClock * 4f + i),
                        Vector3.One * 0.2f, Pal.Of(School.Astral, 3));
                Burst(b, hue, Mathf.PosMod(GameClock * 3, 1), seed + (int)(GameClock * 3), 6, 0.45f, 0.012f);
                break;

            case FxKind.Cast:
                DrawSpell(cast, k);
                break;

            case FxKind.Lob:
                bool vial = false;
                var school = School.Tide;
                Vector3 Arc(float u) => a.Lerp(b, u) + Up(5.6f * u * (1 - u));
                var head = Arc(k);
                PlaceProp(vial ? "proj_vial" : "proj_tide", head, new Vector3(k * 9.5f + seed, k * 6.2f, k * 4.5f), Vector3.One * (vial ? 1.15f : 1.25f));
                AddLight(head, 3.2f, SchoolLight(school), 0.95f, 6.0f);
                for (int i = 1; i < 14; i++)
                {
                    float u = k - i * 0.018f;
                    if (u < 0) break;
                    var drop = Arc(u) + new Vector3(H(i, seed, 1) - 0.5f, H(i, seed, 2) - 0.5f - i * 0.012f, H(i, seed, 3) - 0.5f) * 0.12f;
                    ink.Dot(drop, 0.030f * (1 - i / 14f) + 0.006f, I(school, 0.9f - i * 0.045f));
                }
                break;

            case FxKind.Cone:
                var dir = new Vector3(b.X - a.X, 0, b.Z - a.Z).Normalized();
                float halfAngle = Mathf.Acos(Mathf.Sqrt(Content.ConeCosSqPct / 100f));
                AddLight(a + dir * (range * 0.55f), range * 2.1f, new Color(1.2f, 0.44f, 0.08f), 1.65f * fade, 11.0f);
                Heat(a + dir * (range * 0.55f) + Up(0.3f), range * 0.9f, 1.1f * fade);
                // Three fires in one breath: tongues of the hottest flame drawn out along their flight, the rolling body
                // that cools from yellow to red, and smoke that curls up and aside as it leaves the heat.
                for (int i = 0; i < 110; i++)
                {
                    float u = k * 1.25f - H(i, seed, 2) * 0.42f;
                    if (u is < 0 or > 1) continue;
                    var aim = dir.Rotated(Vector3.Up, (H(i, seed, 1) * 2 - 1) * halfAngle);
                    float curl = Mathf.Sin(u * 9 + i) * 0.10f * u;
                    var p = a + aim * (u * range) + Up(-0.95f * u * (1 - 0.45f * u) + curl + 0.30f * u * u * H(i, seed, 4));
                    float swell = Mathf.Sin(Mathf.Pi * Mathf.Min(1, u * 1.4f)), size = (0.035f + 0.085f * swell) * (0.7f + 0.6f * H(i, seed, 5));
                    switch (i % 5)
                    {
                        case 0 when u > 0.55f:
                            var drift = Up(0.6f * (u - 0.55f) + 0.1f * Mathf.Sin(u * 14 + i)) + aim.Cross(Vector3.Up) * (0.18f * Mathf.Sin(u * 11 + i * 2));
                            ink.Dot(p + drift, size * 1.3f, I(Ramp.Smoke, 0.75f - 0.5f * u, 1.6f * (1 - u)));
                            break;
                        case 1:
                            ink.Stroke(p - aim * (0.10f + 0.12f * swell), p + aim * 0.06f, size * 0.42f, I(Ramp.Flame, 1.0f - 0.55f * u));
                            break;
                        default:
                            ink.Ellipsoid(p, new Vector3(size, size * 1.25f, size), I(Ramp.Flame, 0.9f - 0.85f * u - 0.12f * H(i, seed, 6), 2 - 1.1f * u));
                            break;
                    }
                }
                // Embers thrown clear, rising on the heat.
                for (int i = 0; i < 16; i++)
                {
                    float u = Mathf.PosMod(k * 1.1f + H(i, seed, 11), 1);
                    var e = a + dir.Rotated(Vector3.Up, (H(i, seed, 12) * 2 - 1) * halfAngle * 1.2f) * (range * (0.4f + 0.7f * u))
                        + Up(-0.5f + 1.3f * u * u + 0.1f * Mathf.Sin(u * 20 + i));
                    ink.Stroke(e, e + Up(0.07f) + dir * 0.03f, 0.008f, I(Ramp.Flame, 0.95f - 0.5f * u, 2 * (1 - u) * fade));
                }
                light.Ellipsoid(a + dir * (range * 0.5f) + Up(-0.3f), new Vector3(range * 0.45f, 0.3f, range * 0.45f), new Color(1.2f, 0.4f, 0.06f, 0.10f * fade));
                break;

            case FxKind.Nova:
                float nr = range * Mathf.Sqrt(k + 0.001f);
                AddLight(a + Up(0.5f), range * 2.2f, SchoolLight(School.Frost), 1.55f * fade, 11.0f);
                for (int i = 0; i < 56; i++)
                {
                    float ang = i * Mathf.Tau / 56 + seed, jag = 0.86f + 0.14f * H(i, seed, 2);
                    var q = a + Radial(ang) * nr * jag;
                    ink.Stroke(q - Radial(ang) * 0.16f, q + Up(0.04f + 0.10f * H(i, seed, 3)), 0.020f, I(Ramp.Frost, 0.98f - 0.5f * k - 0.2f * H(i, seed, 4), 2 * fade));
                }
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.Pi / 4 + seed * 0.3f;
                    PlaceProp("ice_shard", a + Radial(ang) * (nr * 0.85f), new Vector3(0.25f, ang, 0), Vector3.One * (0.85f * Mathf.Sin(k * Mathf.Pi)));
                }
                // Rime races out over the ground under the ring, and the air glitters with it.
                for (int i = 0; i < 14; i++)
                {
                    var at = a + Radial(i * 2.4f + seed) * (nr * (0.3f + 0.6f * H(i, seed, 5)));
                    ink.Ellipsoid(at with { Y = 0.03f }, new Vector3(0.17f, 0.005f, 0.17f) * fade, SplatLight.Lit(Ramp.Ice, 0.5f));
                    if (H(i, seed + (int)(GameClock * 14), 6) > 0.55f)
                        ink.Dot(at + Up(0.05f + 0.5f * H(i, seed, 7)), 0.011f, I(Ramp.Frost, 0.99f, 2 * fade));
                }
                Burst(a, Ramp.Frost, k, seed, 22, range * 0.82f);
                break;

            case FxKind.Spike:
                float rise = Mathf.Min(1, k * 5) * (1 - Mathf.SmoothStep(0.7f, 1, k));
                PlaceProp("iron_spike", b + Up(-0.75f + 0.78f * rise), new Vector3(0, seed * 1.1f, 0), new Vector3(1.1f, 0.4f + 0.85f * rise, 1.1f));
                Burst(b + Up(0.1f), Ramp.Iron, k, seed, 14, 0.7f, 0.024f);
                Puff(b, Ramp.Smoke, k, seed, 7, 0.4f, 0.07f);
                break;

            case FxKind.Sigil or FxKind.Well:
                var travel = f.Kind == FxKind.Sigil ? School.Time : School.Force;
                Vector3 Hop(float u) => a.Lerp(b, u) + Up(0.65f * Mathf.Sin(u * Mathf.Pi));
                PlaceProp("rune_ring", Hop(k), new Vector3(k * 3f, k * 6f, 0), Vector3.One * 0.30f, Pal.Of(travel, 2));
                ink.Dot(Hop(k), 0.05f, I(travel, 0.98f));
                for (int i = 1; i < 8; i++)
                    if (k - i * 0.03f > 0) ink.Dot(Hop(k - i * 0.03f), 0.03f * (1 - i / 8f), I(travel, 0.8f - i * 0.08f));
                break;

            case FxKind.Tether when cast.Tag == 1:
                // A Waystone carries what was painted here to its twin: a bead of amber along the arc, a ring where it lands.
                Arch(a, b, fade, Mathf.Min(1, k * 1.6f));
                if (k > 0.6f) Ring(b + Up(0.04f), 0.15f + 0.8f * (k - 0.6f), 0.02f, I(Ramp.Link, 0.95f, 2 * fade), 24);
                break;
            case FxKind.Tether when cast.Tag == 2:
            {
                // Overkill runs down the Martyr's Knot into the strong foe as a surge of blood.
                float u = Mathf.Min(1, k * 2.2f);
                ink.Line(a, a.Lerp(b, u), 0.03f * fade + 0.008f, I(Ramp.Blood, 0.85f, 2 * fade), Math.Clamp((int)(a.DistanceTo(b) * 4), 3, 40));
                ink.Dot(a.Lerp(b, u), 0.07f, I(Ramp.Blood, 0.97f, 2 * fade));
                if (k > 0.45f) Burst(b, Ramp.Blood, (k - 0.45f) / 0.55f, seed, 18, 0.7f, 0.02f);
                AddLight(a.Lerp(b, u), 2.5f, new Color(1.3f, 0.2f, 0.15f), 1.4f * fade, 8);
                break;
            }
            case FxKind.Tether when (School)f.Arg == School.Blight:
                // Septic rot jumps on to the next body as a writhing green tendril.
                for (int i = 0; i < 16; i++)
                {
                    float u = Mathf.Min(1, k * 2) * i / 15f;
                    ink.Dot(a.Lerp(b, u) + Up(0.12f * Mathf.Sin(u * 10 + GameClock * 9)), 0.025f * (1 - 0.5f * u), I(Ramp.Blight, 0.7f + 0.25f * u, 2 * fade));
                }
                break;
            case FxKind.Tether:
                Chain(a, b, fade);
                break;

            case FxKind.Splash or FxKind.Mire or FxKind.Pulse or FxKind.Collapse:
                var es = f.Kind switch { FxKind.Splash => School.Tide, FxKind.Mire => School.Blight, FxKind.Pulse => School.Time, _ => School.Force };
                float r = f.Arg / (float)Content.Tile, grow = f.Kind == FxKind.Collapse ? fade : 0.16f + 0.84f * Mathf.Sqrt(k);
                AddLight(a + Up(0.3f), r * 2.0f + 1.5f, SchoolLight(es), 1.25f * fade, 9.0f);
                // A sheet of water (or mire) thrown flat across the stones before it settles into them.
                if (f.Kind is FxKind.Splash or FxKind.Mire)
                    ink.Ellipsoid(a with { Y = 0.02f }, new Vector3(r * grow, 0.006f, r * grow) * 0.85f * fade, SplatLight.Lit(f.Kind == FxKind.Splash ? Ramp.Water : Ramp.Mire, 0.24f));
                Ring(a, r * grow, 0.022f, I(es, 0.95f - 0.4f * k, 2 * fade), 40);
                Ring(a, r * grow * 0.8f, 0.012f, I(es, 0.7f, 1.2f * fade), 28, 2);
                if (f.Kind is FxKind.Pulse or FxKind.Collapse)
                    PlaceProp("rune_ring", a + Up(0.08f), new Vector3(0, k * 4.2f, 0), Vector3.One * (r * (f.Kind == FxKind.Collapse ? fade : 0.25f + 0.75f * k)), Pal.Of(es, 2));
                else
                    for (int i = 0; i < 16; i++)
                    {
                        // The crown of a splash: droplets flung up off the rim.
                        var q = a + Radial(i * Mathf.Tau / 16 + seed) * r * grow * 0.7f;
                        float h = 0.55f * Mathf.Sin(Mathf.Pi * Mathf.Min(1, k * 1.4f)) * (0.5f + H(i, seed, 2));
                        ink.Stroke(q + Up(h * 0.6f), q + Up(h), 0.022f * fade + 0.006f, I(es, 0.75f + 0.2f * H(i, seed, 3)));
                    }
                Burst(a, (Ramp)(int)es, k, seed, 18, r * 0.72f);
                break;

            case FxKind.Ward:
                for (int i = 0; i < 14; i++)
                    ink.Dot(a + Radial(i * Mathf.Tau / 14 + k * 2) * (0.40f + k * 0.35f) + Up(k * 0.42f), 0.026f * fade + 0.006f, I(School.Frost, 0.95f - 0.4f * k));
                break;

            case FxKind.React:
                var reaction = (Reaction)f.Arg;
                var rs = ReactSchool(reaction);
                AddLight(a + Up(0.4f), reaction is Reaction.Detonate or Reaction.Shatter ? 6.2f : 4.2f,
                    reaction == Reaction.Detonate ? new Color(1.55f, 0.36f, 0.04f) : SchoolLight(rs), 1.75f * fade, 13.0f);
                switch (reaction)
                {
                    case Reaction.Boil or Reaction.Quench:
                        Puff(a, Ramp.Steam, k, seed, 14, 0.5f, 0.11f);
                        break;
                    case Reaction.Shatter or Reaction.FlashFreeze:
                        for (int i = 0; i < 6; i++)
                        {
                            float ang = i * Mathf.Pi / 3 + seed;
                            PlaceProp("ice_shard", a + Radial(ang) * (k * 1.35f) + Up(0.65f * Mathf.Sin(k * Mathf.Pi)), new Vector3(k * 5f + i, ang, k * 4f), Vector3.One * (0.68f * fade));
                        }
                        Burst(a, Ramp.Frost, k, seed, 26, reaction == Reaction.Shatter ? 1.75f : 0.92f, 0.022f);
                        break;
                    case Reaction.Detonate:
                        Heat(a + Up(0.5f), 1.9f, 1.6f * fade);
                        // Fireball swelling from white heat through orange to rolling smoke.
                        for (int i = 0; i < 40; i++)
                        {
                            var o = (Radial(i * 2.4f + seed) * (0.3f + 0.7f * H(i, seed, 1)) + Up(H(i, seed, 2) * 0.9f)) * (1.1f * Mathf.Sqrt(k));
                            // Fire that has cooled to red is already smoke.
                            float heat = 1.05f - 1.1f * k - 0.2f * H(i, seed, 4);
                            bool smoke = k > 0.45f && i % 2 == 0 || heat < 0.32f;
                            ink.Dot(a + o + Up(0.3f * k), 0.14f * (0.5f + H(i, seed, 3)) * (0.4f + 0.9f * Mathf.Sin(Mathf.Pi * Mathf.Min(1, k * 1.3f))),
                                smoke ? I(Ramp.Smoke, 0.8f - 0.5f * k, 2 * fade) : I(Ramp.Flame, heat, 2 * Mathf.Min(1, fade * 2)));
                        }
                        Ring(a, 0.25f + k * 1.65f, 0.03f * fade, I(Ramp.Flame, 0.9f, 2 * fade), 44);
                        // The blast scorches the ground it stood on; its light hangs in the air a moment longer.
                        ink.Ellipsoid(a with { Y = 0.018f }, new Vector3(1, 0.005f, 1) * (0.9f * Mathf.Min(1, k * 4)), SplatLight.Lit(Ramp.Smoke, 0.08f));
                        light.Dot(a + Up(0.5f), 0.9f * Mathf.Sin(Mathf.Pi * Mathf.Min(1, k * 1.6f)), new Color(1.3f, 0.42f, 0.06f, 0.3f * fade));
                        Burst(a, Ramp.Flame, k, seed, 24, 1.75f, 0.022f);
                        break;
                    case Reaction.Flashfire:
                        // The fuse catches: a column of white fire where it was touched.
                        for (int i = 0; i < 20; i++)
                        {
                            float u = Mathf.PosMod(k * 2 + H(i, seed, 1), 1);
                            ink.Ellipsoid(a with { Y = 0 } + Radial(i * 2.4f + seed) * 0.3f * H(i, seed, 2) + Up(0.1f + 1.3f * u * fade), new Vector3(0.05f, 0.1f, 0.05f) * (1.2f - u), I(Ramp.Flame, 0.99f - 0.7f * u, 2 * fade));
                        }
                        Ring(a with { Y = 0.05f }, 0.2f + 0.9f * k, 0.03f * fade, I(Ramp.Flame, 0.95f, 2 * fade), 32);
                        Burst(a, Ramp.Flame, k, seed, 18, 1.0f);
                        break;
                    case Reaction.Blizzard:
                        // A whirl of snow over the tile, everything in it frozen, the road below iced.
                        for (int i = 0; i < 40; i++)
                        {
                            float u = Mathf.PosMod(k * 1.4f + H(i, seed, 1), 1);
                            var q = a with { Y = 0 } + Radial(i * 2.4f + k * 14 + u * 3) * (0.2f + 0.7f * H(i, seed, 2)) + Up(1.5f * (1 - u) + 0.05f);
                            ink.Stroke(q, q + Up(0.04f) + Radial(i + k * 14) * 0.06f, 0.012f, I(Ramp.Frost, 0.97f, 2 * fade));
                        }
                        ink.Ellipsoid(a with { Y = 0.03f }, new Vector3(0.6f, 0.005f, 0.6f) * Mathf.Min(1, k * 4), SplatLight.Lit(Ramp.Ice, 0.6f));
                        Puff(a - Up(0.3f), Ramp.Steam, k, seed, 10, 0.6f, 0.1f);
                        break;
                    case Reaction.Brittle:
                        // The ice gives: cracks race across it and it falls away in shards.
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = i * Mathf.Tau / 8 + seed;
                            var d = CamRight * Mathf.Cos(ang) + CamUp * Mathf.Sin(ang);
                            var q = a + CamBack * 0.35f;
                            ink.Stroke(q + d * 0.04f, q + d * (0.1f + 0.3f * Mathf.Min(1, k * 5)) + (CamRight * (H(i, seed, 1) - 0.5f)) * 0.08f, 0.01f, I(Ramp.Frost, 0.99f, 2 * fade));
                        }
                        for (int i = 0; i < 3; i++)
                            PlaceProp("ice_shard", a + Radial(i * 2.1f + seed) * (k * 0.8f) + Up(0.4f * Mathf.Sin(k * Mathf.Pi) - 0.3f * k), new Vector3(k * 6 + i, i * 2.1f, k * 3), Vector3.One * (0.45f * fade));
                        Burst(a, Ramp.Frost, k, seed, 14, 0.7f, 0.016f);
                        break;
                    case Reaction.WallSlam:
                        // Driven into the stone: a shock of weight, dust and grit.
                        Ring(a with { Y = 0.06f }, 0.2f + 0.8f * k, 0.035f * fade, I(Ramp.Force, 0.92f, 2 * fade), 28);
                        Puff(a with { Y = 0.05f }, Ramp.Smoke, k, seed, 10, 0.7f, 0.08f);
                        Burst(a, Ramp.Iron, k, seed, 16, 0.9f, 0.02f);
                        break;
                    default:
                        Ring(a - Up(0.2f), 0.2f + 0.6f * k, 0.016f, I(rs, 0.9f, 2 * fade), 28);
                        Burst(a, (Ramp)(int)rs, k, seed, 20, 0.92f);
                        break;
                }
                break;

            case FxKind.Leak:
                Burst(a, Ramp.Blood, k, seed, 16, 0.78f, 0.022f);
                break;

            case FxKind.Death:
                // The hollowed soul unravels upward.
                for (int i = 0; i < 12; i++)
                {
                    float u = Mathf.Clamp(k * 1.3f - i * 0.02f, 0, 1), w = i * 1.3f + u * 5 + seed;
                    ink.Dot(a + Radial(w) * (0.16f * (1 - u) + 0.03f) + Up(-0.2f + u * 1.0f), 0.030f * (1 - u) + 0.005f, I(Ramp.Soul, 0.95f - 0.5f * u, 2 * (1 - u)));
                }
                Burst(a, Ramp.Soul, k, seed, 8, 0.6f, 0.012f);
                break;
        }
    }

    static readonly Ramp[] Spectrum = [Ramp.Flame, Ramp.Blight, Ramp.Force];

    // A spell's own cast, drawn as what it does: a jet, a surge, a drop, a haul, a throw, a snap.
    void DrawSpell(Cast c, float k)
    {
        var (f, a, b, _, _, seed, range, by, _) = c;
        float fade = 1 - k;
        var spell = (Spell)f.Arg;
        Vector3 g0 = FloorAt(f.X0, f.Y0), g1 = FloorAt(f.X1, f.Y1);
        bool self = f.X0 == f.X1 && f.Y0 == f.Y1, fromTower = by != null && f.X0 == by.X && f.Y0 == by.Y;
        switch (spell)
        {
            case Spell.KilnLance:
            {
                // A white-hot jet, flame peeling off its skin, sparks where it stops.
                var end = g1 + Up(0.45f);
                float len = a.DistanceTo(end);
                var tip = a.Lerp(end, Mathf.Min(1, k * 7));
                var side = (end - a).Cross(Vector3.Up).Normalized();
                int pieces = (int)(len * 3) + 2;
                AddLight(a.Lerp(tip, 0.5f), len * 0.6f + 1.5f, new Color(1.3f, 0.75f, 0.25f), 2.0f * fade, 11);
                Heat(a.Lerp(tip, 0.6f), len * 0.45f, 1.2f * fade);
                light.Stroke(a.Lerp(tip, 0.1f), a.Lerp(tip, 0.9f), 0.16f * fade + 0.04f, new Color(1.3f, 0.7f, 0.2f, 0.28f * fade));
                ink.Line(a, tip, 0.055f * fade + 0.012f, I(Ramp.Flame, 0.72f, 2 * fade), pieces);
                ink.Line(a + CamBack * 0.04f, tip + CamBack * 0.04f, 0.02f, I(Ramp.Flame, 0.99f, 2 * fade), pieces);
                for (int i = 0; i < 28; i++)
                {
                    float u = H(i, seed, 1) * Mathf.Min(1, k * 7), age = Mathf.PosMod(k * 2.5f + H(i, seed, 2), 1);
                    var p = a.Lerp(end, u) + side * ((H(i, seed, 3) - 0.5f) * 0.12f * (1 + age)) + Up(0.25f * age * age);
                    ink.Ellipsoid(p, new Vector3(0.03f, 0.05f, 0.03f) * (1.1f - age), I(Ramp.Flame, 0.95f - 0.6f * age, 2 * fade));
                }
                Burst(tip, Ramp.Flame, k, seed, 10, 0.55f, 0.014f);
                break;
            }
            case Spell.BrimstoneBrazier:
                // Each pulse rolls a ring of live coals out across its reach, and the heat breathes with it.
                Ring(g0 + Up(0.06f), 0.45f + (range - 0.45f) * k, 0.016f * fade + 0.006f, I(Ramp.Flame, 0.85f - 0.4f * k, 2 * fade), 72, 3, seed);
                AddLight(g0 + Up(0.8f), range * 1.5f, new Color(1.2f, 0.42f, 0.08f), 0.5f * fade, 4);
                Heat(g0 + Up(0.4f), range * 0.7f, 0.4f * fade);
                break;
            case Spell.PitchFuse when self:
            {
                // Flashfire: tongues of fire stand up off the whole tile at once, white at the root, and die.
                float rise = Mathf.Sin(Mathf.Pi * Mathf.Min(1, k * 1.4f));
                for (int i = 0; i < 18; i++)
                {
                    var root = g1 + new Vector3(H(i, seed, 1) - 0.5f, 0.04f, H(i, seed, 2) - 0.5f) * 0.85f;
                    float h = (0.3f + 0.8f * H(i, seed, 4)) * rise, sway = Mathf.Sin(GameClock * 9 + i) * 0.04f;
                    for (int j = 0; j < 3; j++)
                        ink.Ellipsoid(root + Up(h * (0.12f + 0.32f * j)) + Radial(i) * sway * j, new Vector3(0.055f, 0.12f, 0.055f) * (1 - 0.28f * j) * (0.4f + 0.6f * rise),
                            I(Ramp.Flame, 0.9f - 0.2f * j - 0.3f * k, 2 * fade));
                }
                AddLight(g1 + Up(0.5f), 2.4f, new Color(1.4f, 0.6f, 0.12f), 0.9f * fade, 7);
                break;
            }
            case Spell.PitchFuse:
            {
                // The coiled fuse pays out a rope of tar, ember-beads in it, onto the next tile of the fuse.
                Vector3 Pour(float u) => a.Lerp(g1 + Up(0.04f), u) + Up(1.1f * u * (1 - u));
                for (int i = 0; i < 16; i++)
                {
                    float u = k * 1.4f - i * 0.035f;
                    if (u is < 0 or > 1) continue;
                    ink.Dot(Pour(u), 0.034f * (1 - i / 22f), i % 4 == 3 ? I(Ramp.Flame, 0.85f) : I(Ramp.Smoke, 0.15f + 0.25f * H(i, seed, 1)));
                }
                if (k > 0.6f) ink.Ellipsoid(g1 with { Y = 0.03f }, new Vector3(0.3f, 0.005f, 0.3f) * ((k - 0.6f) / 0.4f), I(Ramp.Shade, 0.6f));
                break;
            }
            case Spell.BackdraftCrucible when k < 0.3f:
            {
                // Heat is drawn off everything in reach into the crucible's black heart in curling streaks...
                float u = k / 0.3f;
                var bell = a + Up(0.14f);
                for (int i = 0; i < 36; i++)
                {
                    float ang = H(i, seed, 1) * Mathf.Tau, r0 = range * (0.35f + 0.65f * H(i, seed, 2));
                    Vector3 P(float v) => g0.Lerp(bell, v * v) + Radial(ang - v * 2.2f) * r0 * (1 - v) + Up(0.15f * (1 - v));
                    ink.Stroke(P(Mathf.Max(0, u - 0.09f)), P(u), 0.016f, I(Ramp.Flame, 0.5f + 0.4f * u));
                }
                ink.Dot(bell, 0.06f + 0.1f * u, I(Ramp.Flame, 0.99f));
                AddLight(bell, 3, new Color(1.4f, 0.55f, 0.1f), 0.8f + 1.4f * u, 9);
                break;
            }
            case Spell.BackdraftCrucible:
            {
                // ...and spent at once in a blast that rolls out across the whole reach.
                float u = (k - 0.3f) / 0.7f, v = 1 - u, rr = range * Mathf.Sqrt(u);
                for (int i = 0; i < 48; i++)
                {
                    var o = Radial(i * 2.4f + seed) * rr * (0.35f + 0.65f * H(i, seed, 1)) + Up(0.1f + 0.7f * H(i, seed, 2) * Mathf.Sqrt(u));
                    float heat = 0.92f - 1.0f * u - 0.2f * H(i, seed, 4);
                    bool smoke = u > 0.4f && i % 2 == 0 || heat < 0.32f;
                    ink.Dot(g0 + o, 0.16f * (0.5f + H(i, seed, 3)) * Mathf.Sin(Mathf.Pi * Mathf.Min(1, u * 1.25f + 0.1f)),
                        smoke ? I(Ramp.Smoke, 0.75f - 0.5f * u, 2 * v) : I(Ramp.Flame, heat, 2 * Mathf.Min(1, v * 2)));
                }
                Ring(g0 + Up(0.05f), 0.3f + rr, 0.04f * v, I(Ramp.Flame, 0.95f, 2 * v), 56);
                light.Dot(g0 + Up(0.6f), rr * 0.7f, new Color(1.4f, 0.5f, 0.1f, 0.12f * v));
                AddLight(g0 + Up(0.7f), range * 2.4f, new Color(1.55f, 0.5f, 0.08f), 1.8f * v, 13);
                Heat(g0 + Up(0.5f), range, 1.5f * v);
                Burst(g0 + Up(0.2f), Ramp.Flame, u, seed, 26, range, 0.022f);
                break;
            }
            case Spell.SluiceGate:
            {
                // Water drops from the sluice onto the far end of the lane, and a surge runs back up it against the flow.
                var lane = Lane(level.TileAt(f.X1, f.Y1), Content.SluiceReach, Content.SluiceReach);
                int n = lane.Count;
                if (k < 0.3f)
                    for (int i = 0; i < 18; i++)
                    {
                        float u = Mathf.PosMod(k * 4 + i / 18f, 1);
                        ink.Dot(a.Lerp(Tile(lane[n - 1]) + Up(0.1f), u) + Up(0.4f * u * (1 - u)) + new Vector3(H(i, seed, 1) - 0.5f, 0, H(i, seed, 2) - 0.5f) * 0.15f,
                            0.03f, I(Ramp.Tide, 0.7f + 0.25f * H(i, seed, 3), 2 * (1 - k / 0.3f)));
                    }
                if (n < 2) break;
                float s = (n - 1) * (1 - Mathf.Min(1, k * 1.25f)), hgt = 0.55f * Mathf.Min(1, k * 6) * (1 - 0.5f * k);
                int i0 = Math.Min((int)s, n - 2);
                var crest = Tile(lane[i0]).Lerp(Tile(lane[i0 + 1]), s - i0);
                var dir = (Tile(lane[i0]) - Tile(lane[i0 + 1])).Normalized();
                var across = dir.Cross(Vector3.Up);
                // The wave seen from any side: a steep face under a curling lip of foam, its back sloping away behind it.
                for (int j = -5; j <= 5; j++)
                {
                    float x = j / 5f, h = hgt * (1 - 0.35f * x * x) * (0.85f + 0.3f * H(j + 7, seed, 1));
                    var foot = crest + across * (x * 0.46f);
                    for (int m = 0; m < 6; m++)
                        ink.Ellipsoid(foot - dir * (m * 0.11f) + Up(h * (1 - m / 6f) * (1 - m / 6f) * 0.85f + 0.04f), new Vector3(0.07f, 0.06f, 0.07f),
                            I(Ramp.Water, 0.75f - 0.06f * m + 0.1f * H(j + 7, m, seed)));
                    var lip = foot + Up(h) + dir * (0.08f + 0.04f * Mathf.Sin(GameClock * 14 + j));
                    ink.Dot(lip, 0.045f, I(Ramp.Tide, 0.97f));
                    for (int m = 0; m < 2; m++)
                    {
                        float u = Mathf.PosMod(GameClock * 3 + H(j + 7, m, seed), 1);
                        ink.Dot(lip + dir * (0.3f * u) + Up(0.25f * u - 0.5f * u * u) + across * ((H(j, m, 3) - 0.5f) * 0.1f), 0.018f * (1 - u) + 0.005f, I(Ramp.Tide, 0.92f, 2 * (1 - u)));
                    }
                }
                for (int i = i0 + 1; i < n; i++) ink.Ellipsoid(Tile(lane[i]) with { Y = 0.025f }, new Vector3(0.48f, 0.004f, 0.48f) * fade, SplatLight.Lit(Ramp.Water, 0.3f));
                AddLight(crest + Up(0.4f), 3f, SchoolLight(School.Tide), 1.2f * fade, 8);
                break;
            }
            case Spell.MonsoonSpire:
            {
                // Mist boils off the spire and runs out to gather into the squall.
                var cloud = g1 + Up(1.9f);
                for (int i = 0; i < 20; i++)
                {
                    float u = Mathf.Clamp(k * 1.4f - H(i, seed, 1) * 0.4f, 0, 1);
                    if (u is <= 0 or >= 1) continue;
                    ink.Dot(a.Lerp(cloud, u) + Up(0.6f * Mathf.Sin(u * Mathf.Pi)) + Radial(i * 2.4f + u * 3) * 0.15f * u, 0.05f + 0.07f * u, I(Ramp.Steam, 0.75f - 0.3f * u, 1.6f * (1 - u * u)));
                }
                break;
            }
            case Spell.DewBell:
            {
                // The bell rings a fine, iridescent mist out over its reach.
                float rr = range * Mathf.Sqrt(k);
                int flick = (int)(GameClock * 12);
                for (int i = 0; i < 40; i++)
                {
                    bool glint = H(i, seed + flick, 3) > 0.6f;
                    ink.Dot(g0 + Radial(i * 2.4f + seed) * rr * (0.45f + 0.55f * H(i, seed, 1)) + Up(0.25f + 1.0f * H(i, seed, 2) + 0.15f * k),
                        glint ? 0.016f : 0.01f, I(Sheen[i % Sheen.Length], glint ? 0.97f : 0.75f, 2 * fade));
                }
                for (int j = 0; j < 2; j++) Ring(a - Up(0.35f + 0.1f * j), 0.15f + 0.9f * k + 0.2f * j, 0.012f, I(Ramp.Tide, 0.9f, 2 * fade), 24, 2, seed);
                break;
            }
            case Spell.MaelstromSiphon:
            {
                // Threads of the drunk puddles spiral up into the funnel, and leave as a razor jet.
                var end = g1 + Up(0.45f);
                float draw = Mathf.Clamp(1 - k * 1.8f, 0, 1);
                for (int i = 0; i < 30; i++)
                {
                    float u = Mathf.PosMod(k * 1.8f + i / 30f, 1), ang = i % 6 * Mathf.Tau / 6 + u * 5;
                    ink.Dot(g0 + Radial(ang) * (range * 0.45f * (1 - u) + 0.08f) + Up(0.05f + 1.3f * u * u), 0.02f + 0.01f * u, I(Ramp.Tide, 0.55f + 0.4f * u, 2 * draw));
                }
                var tip = a.Lerp(end, Mathf.Min(1, k * 8));
                int pieces = (int)(a.DistanceTo(end) * 3) + 2;
                light.Stroke(a, tip, 0.08f, new Color(0.3f, 0.9f, 1.1f, 0.22f * fade));
                ink.Line(a, tip, 0.03f * fade + 0.008f, I(Ramp.Water, 0.7f, 2 * fade), pieces);
                ink.Line(a + CamBack * 0.03f, tip + CamBack * 0.03f, 0.011f, I(Ramp.Tide, 0.99f, 2 * fade), pieces);
                AddLight(tip, 2.5f, SchoolLight(School.Tide), 1.2f * fade, 8);
                Burst(tip, Ramp.Tide, k, seed, 12, 0.6f, 0.014f);
                break;
            }
            case Spell.Spark:
            {
                // The fork spits its spark down onto the road beside it.
                var road = by is { Spot: >= 0 } t ? Tile(t.Spot) + Up(0.09f) : g1;
                if (k < 0.5f) Lightning(a, road, seed + (int)(k * 12) * 7, 1 - k * 2, 0.4f);
                Burst(road, Ramp.Storm, k, seed, 6, 0.4f, 0.01f);
                break;
            }
            case Spell.BallLightning:
                light.Dot(a, 0.5f * fade, new Color(0.6f, 0.5f, 1.3f, 0.4f * fade));
                Burst(a, Ramp.Storm, k, seed, 10, 0.5f, 0.012f);
                break;
            case Spell.TeslaCapacitor:
                // Overload: the bank empties in a ring of bolts to the ground all round.
                Ring(g0 + Up(0.06f), 0.3f + range * Mathf.Sqrt(k), 0.025f * fade, I(Ramp.Storm, 0.95f, 2 * fade), 48);
                if (k < 0.5f)
                    for (int i = 0; i < 6; i++)
                        Lightning(a, g0 + Radial(i * Mathf.Tau / 6 + seed) * range * (0.5f + 0.4f * H(i, seed, 1)), seed + i * 13 + (int)(k * 10) * 7, 1 - 2 * k, 0.55f);
                AddLight(a, range * 2, SchoolLight(School.Storm), 2.2f * fade, 12);
                light.Dot(a, 0.5f * fade, new Color(0.7f, 0.6f, 1.3f, 0.22f * fade));
                break;
            case Spell.GlacierShelf:
            {
                // Frost creeps out from the tower's foot and the road tile heaves up in shards.
                float u = Mathf.Min(1, k * 3);
                for (int i = 0; i < 12; i++)
                {
                    var p = g0.Lerp(g1, i / 12f * u) + Up(0.03f);
                    var d = Radial(i * 2.2f + seed) * 0.12f;
                    ink.Stroke(p - d, p + d, 0.01f, I(Ramp.Frost, 0.9f, 2 * fade));
                }
                if (k > 0.3f)
                {
                    float v = (k - 0.3f) / 0.7f, heave = Mathf.Sin(Mathf.Min(1, v * 2.5f) * Mathf.Pi * 0.5f) * (1 - 0.5f * v);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * 1.26f + seed;
                        PlaceProp("ice_shard", g1 + Radial(ang) * 0.25f * H(i, seed, 2) + Up(-0.1f), new Vector3(0.3f * (H(i, seed, 3) - 0.5f), ang, 0.3f * (H(i, seed, 4) - 0.5f)), Vector3.One * (0.8f * heave));
                    }
                    ink.Ellipsoid(g1 with { Y = 0.03f }, new Vector3(0.5f, 0.005f, 0.5f) * Mathf.Min(1, v * 3), SplatLight.Lit(Ramp.Ice, 0.55f));
                    Burst(g1, Ramp.Frost, v, seed, 12, 0.6f, 0.014f);
                }
                AddLight(g1 + Up(0.4f), 2.4f, SchoolLight(School.Frost), 1.0f * fade, 6);
                break;
            }
            case Spell.IcicleEaves:
            {
                // The icicle snaps off the eave, falls, and bursts on the road.
                int idx = by?.Charge ?? 0;
                var hang = (by is { Spot: >= 0 } ? Eave(by) : g1 + Up(1.45f)) + IcicleAt(idx);
                float fall = Mathf.Min(1, k / 0.2f);
                if (fall < 1)
                {
                    var p = hang - Up(1.3f * fall * fall);
                    PlaceProp("icicles", p, new Vector3(0, idx * 2.1f, 0), Vector3.One * 0.8f);
                    ink.Stroke(p + Up(0.1f), hang, 0.01f, I(Ramp.Frost, 0.9f, 1.2f));
                    break;
                }
                float v = (k - 0.2f) / 0.8f;
                for (int i = 0; i < 6; i++)
                {
                    float ang = i * Mathf.Tau / 6 + seed;
                    PlaceProp("ice_shard", g1 + Radial(ang) * (v * 0.9f) + Up(0.5f * Mathf.Sin(v * Mathf.Pi)), new Vector3(v * 6 + i, ang, v * 4), Vector3.One * (0.5f * (1 - v)));
                }
                Ring(g1 + Up(0.05f), 0.15f + 0.7f * v, 0.02f * (1 - v), I(Ramp.Frost, 0.95f, 2 * (1 - v)), 28);
                Burst(g1 + Up(0.1f), Ramp.Frost, v, seed, 18, 0.8f, 0.018f);
                AddLight(g1 + Up(0.4f), 2.6f, SchoolLight(School.Frost), 1.5f * (1 - v), 8);
                break;
            }
            case Spell.CryoTomb:
            {
                // A helix of frost winds out to the foe and closes over it.
                var axis = (b - a).Normalized();
                var side = axis.Cross(Vector3.Up).Normalized();
                var lift = side.Cross(axis);
                for (int i = 0; i < 24; i++)
                {
                    float u = k * 1.7f - i * 0.025f, w = u * 14 + i;
                    if (u is < 0 or > 1) continue;
                    ink.Dot(a.Lerp(b, u) + (side * Mathf.Cos(w) + lift * Mathf.Sin(w)) * 0.12f * (1 - u * 0.5f), 0.022f * (1 - i / 30f), I(Ramp.Frost, 0.95f - i * 0.015f));
                }
                if (k > 0.55f) Burst(b, Ramp.Frost, (k - 0.55f) / 0.45f, seed, 18, 0.7f, 0.018f);
                AddLight(b, 2.6f, SchoolLight(School.Frost), 1.3f * fade, 7);
                break;
            }
            case Spell.AbsoluteZero:
            {
                // Cold is drawn inward into the void in dark blue streaks, then snaps outward white across the reach.
                float u = Mathf.Min(1, k / 0.5f);
                for (int i = 0; i < 44; i++)
                {
                    float ang = H(i, seed, 1) * Mathf.Tau + u * 1.2f, r0 = range * (0.4f + 0.6f * H(i, seed, 2));
                    Vector3 P(float v) => g0.Lerp(a, v * v) + Radial(ang - v * 1.2f) * r0 * (1 - v) + Up(0.2f + 0.4f * H(i, seed, 3) * (1 - v));
                    ink.Stroke(P(Mathf.Max(0, u - 0.12f)), P(u), 0.022f, I(Ramp.Frost, 0.6f + 0.38f * u, 2 * (1 - u * u)));
                }
                ink.Dot(a, 0.05f + 0.12f * u * fade, I(Ramp.Frost, 0.99f));
                AddLight(a, 3, SchoolLight(School.Frost), 1.4f * u * fade, 9);
                if (k > 0.45f)
                {
                    float v = (k - 0.45f) / 0.55f, rr = range * Mathf.Sqrt(v);
                    for (int i = 0; i < 48; i++)
                    {
                        float ang = i * Mathf.Tau / 48 + seed;
                        var q = g0 + Radial(ang) * rr * (0.9f + 0.1f * H(i, seed, 4));
                        ink.Stroke(q + Up(0.02f), q + Up(0.1f + 0.2f * H(i, seed, 5)) - Radial(ang) * 0.08f, 0.02f, I(Ramp.Frost, 0.99f - 0.4f * v, 2 * (1 - v)));
                    }
                    AddLight(a, range * 2.2f, SchoolLight(School.Frost), 2.2f * (1 - v), 12);
                    light.Dot(a, 0.7f * (1 - v), new Color(0.6f, 0.9f, 1.3f, 0.4f * (1 - v)));
                }
                break;
            }
            case Spell.CaltropForge:
                // The hopper flings caltrops, molten at the tips, in arcs over the road it covers.
                for (int t = 0; t < level.Map.Length; t++)
                {
                    var land = Tile(t);
                    if (!level.Walkable(t) || land.DistanceTo(g0) > range || H(t, seed, 1) > 0.45f) continue;
                    land += new Vector3(H(t, seed, 2) - 0.5f, 0, H(t, seed, 3) - 0.5f) * 0.6f;
                    float u = Mathf.Clamp(k * 1.5f - H(t, seed, 4) * 0.4f, 0, 1);
                    if (u <= 0) continue;
                    if (u >= 1) { ink.Dot(land + Up(0.04f), 0.02f * fade, I(Ramp.Flame, 0.8f, 2 * fade)); continue; }
                    var p = a.Lerp(land, u) + Up(0.45f * u * (1 - u) * a.DistanceTo(land));
                    ink.Dot(p, 0.026f, I(Ramp.Iron, 0.35f));
                    ink.Dot(p + Up(0.02f), 0.012f, I(Ramp.Flame, 0.9f));
                }
                Burst(a - Up(0.3f), Ramp.Flame, k, seed, 8, 0.5f, 0.012f);
                break;
            case Spell.ChainHarpoon:
            {
                // The harpoon flies out on its chain, bites, and hauls the foe back to the road beside the tower.
                var haul = by is { Spot: >= 0 } t ? Tile(t.Spot) + Up(0.55f) : b;
                float back = Mathf.SmoothStep(0, 1, (k - 0.15f) / 0.3f);
                var head = k < 0.15f ? a.Lerp(b, k / 0.15f) : b.Lerp(haul, back);
                PlaceProp("harpoon", head, Rot(b - a), Vector3.One * 1.3f);
                Chain(a, head, k < 0.5f ? 1 : 2 * fade, Ramp.Iron);
                if (k >= 0.15f)
                {
                    Burst(b, Ramp.Iron, Mathf.Min(1, (k - 0.15f) * 3), seed, 12, 0.6f, 0.018f);
                    if (back < 1) Puff(head with { Y = 0.05f }, Ramp.Smoke, back, seed, 4, 0.2f, 0.05f);
                }
                break;
            }
            case Spell.GuillotinePendulum:
            {
                // The blade comes down in a smear of steel, and the road cracks and shudders under it.
                float yaw = Across(level.TileAt(f.X1, f.Y1));
                var along = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
                if (k < 0.15f)
                    for (int i = -3; i <= 3; i++)
                        ink.Stroke(g1 + along * (i * 0.11f) + Up(0.2f), g1 + along * (i * 0.11f) + Up(1.3f), 0.012f, I(Ramp.Iron, 0.95f, 2 * (1 - k / 0.15f)));
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.Tau / 8 + seed;
                    var p = g1 + Up(0.035f);
                    ink.Stroke(p + Radial(ang) * 0.08f, p + Radial(ang + 0.2f * (H(i, seed, 2) - 0.5f)) * (0.3f + 0.35f * H(i, seed, 1)) * Mathf.Min(1, k * 6), 0.012f, I(Ramp.Shade, 0.5f, 2 * fade));
                }
                Ring(g1 + Up(0.05f), 0.2f + 1.2f * k, 0.03f * fade, I(Ramp.Iron, 0.9f, 2 * fade), 32);
                Burst(g1 + Up(0.1f), Ramp.Iron, k, seed, 20, 0.9f, 0.02f);
                Burst(g1 + Up(0.1f), Ramp.Flame, k, seed + 5, 8, 0.7f, 0.012f);
                Puff(g1, Ramp.Smoke, k, seed, 8, 0.6f, 0.08f);
                AddLight(g1 + Up(0.4f), 3f, new Color(1f, 0.95f, 0.9f), 1.6f * fade, 9);
                break;
            }
            case Spell.AnvilBell when self:
                // The gong's note rolls out in bronze rings.
                for (int j = 0; j < 3; j++)
                {
                    float u = k * 1.4f - j * 0.2f;
                    if (u is <= 0 or >= 1) continue;
                    Ring(a - Up(0.2f + 0.25f * j), 0.25f + range * 0.8f * u, 0.022f * (1 - u) + 0.006f, I(Ramp.Link, 0.92f - 0.3f * u, 2 * (1 - u)), 48);
                }
                AddLight(a, 4, new Color(1.2f, 0.8f, 0.4f), 1.2f * fade, 7);
                break;
            case Spell.AnvilBell:
            {
                // The note runs out to each ringing iron, which shivers and throws shrapnel about it.
                var p = g1 + Up(0.5f);
                int n = Math.Clamp((int)(a.DistanceTo(p) * 8), 6, 40);
                for (int i = 0; i < n && i < n * k * 3; i++)
                {
                    float u = i / (float)n;
                    ink.Dot(a.Lerp(p, u) + Up(0.06f * Mathf.Sin(u * 40 - GameClock * 40)), 0.012f, I(Ramp.Link, 0.9f, 1.5f * fade));
                }
                if (k > 0.3f)
                {
                    float v = (k - 0.3f) / 0.7f;
                    Ring(g1 + Up(0.08f), 0.15f + v * Content.BellReach / (float)Content.Tile, 0.025f * (1 - v), I(Ramp.Iron, 0.95f, 2 * (1 - v)), 28);
                    Hoop(p, CamRight, CamUp, 0.22f + 0.02f * Mathf.Sin(GameClock * 60), 0.01f, I(Ramp.Link, 0.95f, 2 * (1 - v)), 14);
                    Burst(p, Ramp.Iron, v, seed, 14, 1f, 0.018f);
                }
                break;
            }
            case Spell.PlagueCenser:
                // A plume of green rot curls out of the censer and settles over the foe.
                for (int i = 0; i < 26; i++)
                {
                    float u = Mathf.Clamp(k * 1.6f - i * 0.025f, 0, 1);
                    if (u <= 0) continue;
                    var p = a.Lerp(g1 + Up(0.35f), u) + Up(0.8f * u * (1 - u)) + Radial(i * 2.4f + u * 4) * (0.06f + 0.3f * u * u);
                    ink.Dot(p, 0.05f + 0.08f * u * (0.6f + 0.6f * H(i, seed, 1)),
                        i % 3 == 0 ? I(Ramp.Blight, 0.7f, 1.6f * (1 - k * k)) : I(Ramp.Mire, 0.5f + 0.2f * H(i, seed, 2), 1.6f * (1 - k * k)));
                }
                break;
            case Spell.SporePod:
            {
                // The bulb bursts: a cloud of glowing spores and a spray of rot down the road.
                var pod = by is { Spot: >= 0 } ? PodAt(by) : g1;
                Puff(pod + Up(0.2f), Ramp.Blight, k, seed, 22, 1.2f, 0.12f);
                Burst(pod + Up(0.3f), Ramp.Blight, k, seed, 30, 2.5f, 0.024f);
                AddLight(pod + Up(0.5f), 4, SchoolLight(School.Blight), 1.6f * fade, 9);
                break;
            }
            case Spell.VitriolVat:
            {
                // One incandescent drop is lobbed over the foe and falls on its armour, which hisses and smokes.
                var over = b + Up(0.9f);
                Vector3 Drop(float u) => u < 0.7f ? a.Lerp(over, u / 0.7f) + Up(0.5f * Mathf.Sin(u / 0.7f * Mathf.Pi)) : over.Lerp(b, (u - 0.7f) / 0.3f);
                if (k < 0.5f)
                {
                    float u = k / 0.5f;
                    ink.Ellipsoid(Drop(u), new Vector3(0.035f, 0.05f, 0.035f), I(Ramp.Blight, 0.98f));
                    for (int i = 1; i < 6 && u - i * 0.04f > 0; i++) ink.Dot(Drop(u - i * 0.04f), 0.02f * (1 - i / 6f), I(Ramp.Blight, 0.9f - i * 0.06f));
                    AddLight(Drop(u), 1.8f, SchoolLight(School.Blight), 1.0f, 6);
                    break;
                }
                float v = (k - 0.5f) / 0.5f;
                Puff(b - Up(0.2f), Ramp.Smoke, v, seed, 10, 0.35f, 0.06f);
                Burst(b, Ramp.Blight, v, seed, 16, 0.5f, 0.012f);
                Burst(b, Ramp.Iron, v, seed + 3, 6, 0.4f, 0.016f);
                light.Dot(b, 0.3f * (1 - v), new Color(0.7f, 1.2f, 0.3f, 0.3f * (1 - v)));
                break;
            }
            case Spell.PutrefactionNeedle:
            {
                // A thin spine flies true and sinks in; thorns of rot flare round the wound.
                float u = Mathf.Min(1, k / 0.18f);
                var dir = (b - a).Normalized();
                if (u < 1)
                {
                    var tip = a.Lerp(b, u);
                    ink.Stroke(tip - dir * 0.3f, tip, 0.01f, I(Ramp.Mire, 0.6f));
                    ink.Dot(tip, 0.016f, I(Ramp.Blight, 0.98f));
                    break;
                }
                float v = (k - 0.18f) / 0.82f;
                ink.Stroke(b - dir * 0.3f, b + dir * 0.05f, 0.01f, I(Ramp.Mire, 0.6f, 2 * (1 - v)));
                for (int i = 0; i < 10; i++)
                {
                    var d = new Vector3(H(i, seed, 1) - 0.5f, H(i, seed, 2) - 0.5f, H(i, seed, 3) - 0.5f).Normalized();
                    ink.Stroke(b + d * 0.05f, b + d * (0.1f + 0.25f * Mathf.Sin(Mathf.Min(1, v * 3) * Mathf.Pi * 0.5f)), 0.008f, I(Ramp.Blight, 0.9f - 0.3f * v, 2 * (1 - v)));
                }
                Ring(b - Up(0.2f), 0.4f * (1 - v) + 0.05f, 0.012f, I(Ramp.Blight, 0.9f, 2 * (1 - v)), 20);
                break;
            }
            case Spell.GaleBellows:
            {
                // Streaks of wind race out through the cone, rings of pressure pulsing after them.
                var dir = Flat(b - a);
                float half = Mathf.Acos(Mathf.Sqrt(Content.ConeCosSqPct / 100f));
                for (int i = 0; i < 40; i++)
                {
                    float u = k * 1.3f - H(i, seed, 2) * 0.35f;
                    if (u is < 0 or > 1) continue;
                    var aim = dir.Rotated(Vector3.Up, (H(i, seed, 1) * 2 - 1) * half);
                    var p = g0 + aim * (0.3f + range * u) + Up(0.2f + 0.6f * H(i, seed, 3)) + aim.Cross(Vector3.Up) * (0.1f * Mathf.Sin(u * 8 + i));
                    ink.Stroke(p - aim * (0.18f + 0.2f * u), p, 0.012f, I(Ramp.Steam, 0.95f - 0.3f * u, 2 * (1 - u)));
                }
                for (int j = 0; j < 3; j++)
                {
                    float u = k * 1.4f - j * 0.18f, rr = 0.4f + range * u;
                    if (u is <= 0 or >= 1) continue;
                    for (int i = 0; i < 12; i++)
                        ink.Stroke(g0 + dir.Rotated(Vector3.Up, (i / 6f - 1) * half) * rr + Up(0.45f), g0 + dir.Rotated(Vector3.Up, ((i + 1) / 6f - 1) * half) * rr + Up(0.45f),
                            0.016f * (1 - u), I(Ramp.Force, 0.85f, 2 * (1 - u)));
                }
                break;
            }
            case Spell.GravityAnchor:
            {
                // The field presses down: a ring of weight falls out of the air and drives dust out along the ground.
                float u = Mathf.Min(1, k / 0.35f);
                if (u < 1) { Ring(g0 + Up(1.6f * (1 - u * u)), range * 0.9f, 0.02f, I(Ramp.Force, 0.9f, 1.6f), 48, 2, seed); break; }
                float v = (k - 0.35f) / 0.65f;
                Ring(g0 + Up(0.05f), range * (0.9f + 0.3f * v), 0.03f * (1 - v), I(Ramp.Force, 0.9f, 2 * (1 - v)), 48);
                for (int i = 0; i < 6; i++) Puff(g0 + Radial(i * Mathf.Tau / 6 + seed) * range * 0.9f, Ramp.Smoke, v, seed + i, 4, 0.3f, 0.06f);
                break;
            }
            case Spell.OrbitalSling when fromTower:
            {
                // The arm swings out round its counterweight and snatches the foe.
                float u = Mathf.Min(1, k * 2.5f);
                var mid = a.Lerp(b, 0.5f) + Flat(b - a).Cross(Vector3.Up) * a.DistanceTo(b) * 0.35f + Up(0.4f);
                Vector3 P(float v) => a.Lerp(mid, v).Lerp(mid.Lerp(b, v), v);
                for (int i = 0; i < 16; i++) ink.Dot(P(u * i / 15f), 0.03f * (0.5f + 0.5f * i / 15f), I(Ramp.Force, 0.6f + 0.35f * i / 15f, 2 * fade));
                ink.Dot(P(u), 0.06f, I(Ramp.Force, 0.97f, 2 * fade));
                break;
            }
            case Spell.OrbitalSling:
            {
                // The thrown foe is a comet arcing back over its own wave, and lands in a ring of dust.
                float d = a.DistanceTo(b);
                Vector3 Arc(float v) => a.Lerp(b, v) + Up(d * 0.35f * Mathf.Sin(v * Mathf.Pi));
                for (int i = 0; i < 14 && k - i * 0.03f >= 0; i++) ink.Dot(Arc(k - i * 0.03f), 0.07f * (1 - i / 14f), I(Ramp.Force, 0.95f - i * 0.04f));
                AddLight(Arc(k), 2.5f, SchoolLight(School.Force), 1.2f, 7);
                if (k > 0.75f)
                {
                    float v = (k - 0.75f) / 0.25f;
                    Ring(g1 + Up(0.05f), 0.2f + 0.6f * v, 0.02f, I(Ramp.Force, 0.9f, 2 * (1 - v)), 24);
                    Puff(g1, Ramp.Smoke, v, seed, 8, 0.6f, 0.07f);
                }
                break;
            }
            case Spell.AetherTrough:
            {
                // Pale ribbons of cloud stream along the trough into the one tile it feeds.
                Vector3 from = g0 + Up(0.4f), to = g1 + Up(0.3f), side = Flat(to - from).Cross(Vector3.Up);
                for (int i = 0; i < 16; i++)
                {
                    float u = Mathf.Clamp(k * 1.5f - i * 0.03f, 0, 1);
                    if (u is <= 0 or >= 1) continue;
                    ink.Dot(from.Lerp(to, u) + side * (0.15f * Mathf.Sin(u * 9 + i * 0.4f)) + Up(0.25f * Mathf.Sin(u * Mathf.Pi)), 0.05f * (1 - 0.5f * u), I(Ramp.Steam, 0.85f - 0.3f * H(i, seed, 1), 1.5f * (1 - u)));
                }
                break;
            }
            case Spell.QuarryEffigy:
                // The doll is raised in a ring of gold dust.
                Ring(g1 + Up(0.06f), 0.2f + 0.5f * k, 0.02f * fade, I(Ramp.Link, 0.95f, 2 * fade), 24);
                Burst(g1 + Up(0.1f), Ramp.Link, k, seed, 14, 0.6f, 0.016f);
                Puff(g1, Ramp.Smoke, k, seed, 8, 0.5f, 0.07f);
                break;
            case Spell.SympatheticChime:
            {
                // A bright note runs along the strings from the trigger, through the chime, to the receiver, which rings.
                var to = Tile(level.TileAt(f.X1, f.Y1)) + Up(1.44f);
                var via = World?.Towers.Find(t => t.Spell == Spell.SympatheticChime && t.Links.Count > 1 && t.Links[0] == by) is { } chime ? Tile(chime.Tile) + Up(1.44f) : a.Lerp(to, 0.5f) + Up(0.8f);
                float u = Mathf.Min(1, k * 2);
                Vector3 Along(float v) => v < 0.5f ? a.Lerp(via, v * 2) : via.Lerp(to, v * 2 - 1);
                for (int i = 0; i < 6; i++) ink.Dot(Along(Mathf.Max(0, u - i * 0.03f)), 0.045f * (1 - i / 6f), I(Ramp.Link, 0.99f - i * 0.05f, 2 * fade));
                light.Dot(Along(u), 0.25f, new Color(1.2f, 0.85f, 0.4f, 0.3f * fade));
                if (k > 0.5f) for (int j = 0; j < 2; j++) Ring(to - Up(0.3f * j), 0.1f + (k - 0.5f) * 1.6f + 0.15f * j, 0.012f, I(Ramp.Link, 0.95f, 2 * fade), 20);
                AddLight(Along(u), 2.2f, SchoolLight(School.Link), 1f * fade, 6);
                break;
            }
            case Spell.RewindPendulum when fromTower:
            {
                // The pendulum swings out to where the foe stands and drops its anchor there.
                float u = Mathf.Min(1, k * 2.2f);
                var bob = a.Lerp(b, Mathf.SmoothStep(0, 1, u)) + Up(0.6f * Mathf.Sin(u * Mathf.Pi));
                ink.Stroke(a + Up(0.2f), bob, 0.008f, I(Ramp.Time, 0.85f, 2 * fade));
                ink.Dot(bob, 0.05f, I(Ramp.Time, 0.97f, 2 * fade));
                if (k > 0.45f) Ring(g1 + Up(0.06f), 0.15f + 0.4f * (k - 0.45f) / 0.55f, 0.016f, I(Ramp.Time, 0.95f, 2 * fade), 24);
                break;
            }
            case Spell.RewindPendulum:
            {
                // Snapped back: the foe's path unwinds in gold, and a clock face at the anchor spins backwards.
                for (int i = 0; i < 20; i++)
                {
                    float u = Mathf.Lerp(Mathf.Min(1, k * 1.5f), 1, i / 19f);
                    ink.Dot(a.Lerp(b, u) + Up(0.12f * Mathf.Sin(u * 12 + GameClock * 10)), 0.028f, I(Ramp.Time, 0.7f + 0.28f * u, 2 * fade));
                }
                PlaceProp("rune_ring", g1 + Up(0.08f), new Vector3(0, -k * 9, 0), Vector3.One * (0.55f * fade + 0.2f), Pal.Of(School.Time, 2));
                ink.Stroke(g1 + Up(0.1f), g1 + Up(0.1f) + Radial(-k * 18) * 0.4f, 0.016f, I(Ramp.Time, 0.98f, 2 * fade));
                AddLight(b, 2.5f, SchoolLight(School.Time), 1.4f * fade, 8);
                break;
            }
            case Spell.StasisDial when fromTower:
            {
                // Brass rings fly out to the foe, closing as they go.
                float u = Mathf.Min(1, k * 2.5f);
                PlaceProp("astrolabe", a.Lerp(b, u) + Up(0.4f * Mathf.Sin(u * Mathf.Pi)), new Vector3(k * 8, k * 5, 0), Vector3.One * (0.3f + 0.3f * (1 - u)), new Color(1.25f, 1.0f, 0.6f));
                AddLight(a.Lerp(b, u), 2.2f, SchoolLight(School.Time), 1f * fade, 6);
                break;
            }
            case Spell.StasisDial:
                // Release: everything held lands at once in a burst of gold, the rings flung wide.
                Ring(g1 + Up(0.08f), 0.2f + 1.4f * Mathf.Sqrt(k), 0.035f * fade, I(Ramp.Time, 0.97f, 2 * fade), 48);
                for (int i = 0; i < 2; i++)
                    PlaceProp("astrolabe", b, new Vector3(i * Mathf.Pi / 2 + k * 3, i * 1.6f, 0), Vector3.One * (0.4f + 1.1f * k) * fade, Pal.Of(School.Time, 2));
                Burst(b, Ramp.Time, k, seed, 20, 1.4f, 0.02f);
                light.Dot(b, 0.5f * fade, new Color(1.3f, 1.0f, 0.4f, 0.14f * fade));
                AddLight(b, 4, SchoolLight(School.Time), 1.3f * fade, 13);
                break;
            case Spell.SundialPrism:
            {
                // A silvered echo of the recorded spell plays over the road tile.
                var ramp = by?.Recorded is { } rec ? (Ramp)(int)rec.Spell.SchoolOf() : Ramp.Time;
                for (int j = 0; j < 3; j++)
                {
                    float u = k * 1.3f - j * 0.15f;
                    if (u is <= 0 or >= 1) continue;
                    Ring(g1 + Up(0.06f + 0.3f * j * u), 0.2f + 0.7f * u, 0.014f, I(ramp, 0.85f, 1.2f * (1 - u)), 32, 2, seed);
                }
                Burst(g1 + Up(0.2f), Ramp.Soul, k, seed, 16, 0.8f, 0.014f);
                Burst(g1 + Up(0.2f), ramp, k, seed + 9, 12, 0.7f, 0.012f);
                break;
            }
            case Spell.EclipseMonolith:
            {
                // A lance of starlight across the whole map, fired from the eclipse at the monolith's brow.
                a += Up(0.4f);
                var end = g1 + Up(0.6f);
                var dir = (end - a).Normalized();
                float girth = 0.06f * (1 - k * k) + 0.01f;
                int pieces = (int)(a.DistanceTo(end) * 2) + 2;
                light.Stroke(a, end, 0.3f * fade + 0.05f, new Color(1.2f, 0.85f, 0.35f, 0.22f * fade));
                ink.Line(a, end, girth * 2.2f, I(Ramp.Astral, 0.65f, 2 * fade), pieces);
                ink.Line(a + CamBack * 0.03f, end + CamBack * 0.03f, girth, I(Ramp.Astral, 0.99f, 2 * fade), pieces);
                for (int i = 1; i <= 3; i++) AddLight(a.Lerp(end, i / 4f), 4.5f, SchoolLight(School.Astral), 2.2f * fade, 12);
                float yaw = Mathf.Atan2(dir.X, dir.Z), pitch = -Mathf.Asin(Mathf.Clamp(dir.Y, -1, 1));
                for (int i = 0; i < 4; i++)
                    PlaceProp("rune_ring", a.Lerp(end, Mathf.PosMod(k * 1.5f + i * 0.25f, 1)), new Vector3(Mathf.Pi * 0.5f + pitch, yaw, k * 6 + i), Vector3.One * (0.3f + 0.4f * k), Pal.Of(School.Astral, 3));
                ink.Disc(a + CamBack * 0.1f, CamBack, 0.16f * fade + 0.05f, I(Ramp.Shade, 0.2f));
                Hoop(a + CamBack * 0.11f, CamRight, CamUp, 0.18f * fade + 0.06f, 0.02f, I(Ramp.Astral, 0.99f, 2 * fade), 20);
                Heat(a.Lerp(end, 0.3f), 2f, 1.2f * fade);
                break;
            }
            default:
                Burst(b, (Ramp)(int)spell.SchoolOf(), k, seed, 12, 0.6f);
                break;
        }
    }

    // A bolt is a fractal path pinned at both ends: white-hot core in a violet sheath, a breath of glow around the
    // trunk, forks that leave where it kinks, thin out and die short of the ground.
    void Lightning(Vector3 a, Vector3 b, int seed, float fade, float girth = 1)
    {
        int n = girth > 0.7f ? 16 : 8;
        Span<Vector3> path = stackalloc Vector3[n + 1];
        path[0] = a;
        path[n] = b;
        float sway = a.DistanceTo(b) * 0.2f;
        for (int stride = n; stride > 1; stride /= 2, sway *= 0.55f)
            for (int i = stride / 2; i < n; i += stride)
                path[i] = (path[i - stride / 2] + path[i + stride / 2]) * 0.5f + new Vector3(H(i, seed, 1) - 0.5f, H(i, seed, 2) - 0.5f, H(i, seed, 3) - 0.5f) * sway;
        for (int i = 0; i < n; i++)
        {
            ink.Stroke(path[i], path[i + 1], 0.040f * girth, I(Ramp.Storm, 0.55f, 0.8f * fade));
            ink.Stroke(path[i], path[i + 1], 0.015f * girth, I(Ramp.Storm, 0.99f, 2 * fade));
            if (girth == 1 && i % 4 == 0) light.Stroke(path[i], path[i + 4], 0.13f, new Color(0.55f, 0.42f, 1.2f, 0.22f * fade));
            if (girth > 0.7f && H(i, seed, 7) > 0.74f)
            {
                var onward = (path[i + 1] - path[i]).Normalized() + new Vector3(H(i, seed, 8) - 0.5f, -0.25f, H(i, seed, 9) - 0.5f) * 1.6f;
                Lightning(path[i], path[i] + onward * (0.35f + 0.5f * H(i, seed, 10)) * girth, seed + i * 31, fade, girth * 0.5f);
            }
        }
    }

    // Sagging chain of alternating links.
    void Chain(Vector3 a, Vector3 b, float fade, Ramp ramp = Ramp.Link)
    {
        int n = Math.Clamp((int)(a.DistanceTo(b) * 9f), 4, 60);
        var prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            var next = a.Lerp(b, u) - Up(0.22f * Mathf.Sin(u * Mathf.Pi));
            ink.Stroke(prev, next, i % 2 == 0 ? 0.022f : 0.010f, I(ramp, (i % 2 == 0 ? 0.92f : 0.6f) - (ramp == Ramp.Iron ? 0.25f : 0), 2 * fade));
            prev = next;
        }
    }
}

public enum Tool { None, Wall, Conduit }
