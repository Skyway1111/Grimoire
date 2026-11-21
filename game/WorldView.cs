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

    readonly record struct Cast(Fx Fx, Vector3 From, Vector3 To, float Born, float Life, int Seed, float Range);
    readonly List<Cast> casts = [];
    readonly Dictionary<(int, int), Vector3> bodies = [];
    readonly Dictionary<int, Vector3> bonds = [];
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
        foreach (var f in w.Fx)
        {
            Vector3 at = FloorAt(f.X0, f.Y0), end = FloorAt(f.X1, f.Y1);
            int tile = level.TileAt(f.X0, f.Y0);
            bool pedestal = w.Board.Pedestals.TryGetValue(tile, out var socket);
            var from = pedestal ? at + Up(1.44f) : bodies.GetValueOrDefault((f.X0, f.Y0), at + Up(0.53f));
            var to = bodies.GetValueOrDefault((f.X1, f.Y1), end + Up(0.55f));
            float life = 0.32f;
            switch (f.Kind)
            {
                case FxKind.Lob:
                    to = Tile(level.TileAt(f.X1, f.Y1)) + Up(0.12f);
                    life = Content.LobTicks / (float)Content.Tps; break;
                case FxKind.Well or FxKind.Sigil: to = end + Up(0.16f); break;
                case FxKind.Spike: to = end + Up(0.06f); life = 0.55f; break;
                case FxKind.Cone: life = 0.46f; break;
                case FxKind.Beam: life = 0.42f; break;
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
            casts.Add(new Cast(f, from, to, born, life, seed, (socket?.Range ?? 1000) / (float)Content.Tile));
            Sound(f, pedestal);
        }
    }

    void Sound(Fx f, bool tower)
    {
        string? sound = f.Kind switch {
            FxKind.React => (Reaction)f.Arg switch {
                Reaction.Boil or Reaction.Quench => "react_steam", Reaction.Shatter => "react_shatter",
                Reaction.FlashFreeze => "react_freeze", Reaction.Melt or Reaction.Thaw => "react_melt",
                Reaction.Conduct => "react_conduct", Reaction.Detonate => "react_detonate", Reaction.Echo => "sigil", _ => "react_generic" },
            FxKind.Death => "death", FxKind.Leak => "leak", FxKind.Ward => "ward", FxKind.Mire => "vial_land",
            FxKind.Splash => "splash", FxKind.Collapse => "well_collapse", FxKind.Pulse => "sigil",
            FxKind.Bolt when tower => "cast_storm", FxKind.Cone => "cast_flame", FxKind.Nova => "cast_frost",
            FxKind.Lob => "cast_tide", FxKind.Spike => "cast_iron",
            FxKind.Cast when tower => $"cast_{((Spell)f.Arg).SchoolOf().ToString().ToLowerInvariant()}",
            FxKind.Well => "cast_force", FxKind.Sigil => "cast_time", FxKind.Tether when tower => "cast_link",
            FxKind.Beam when tower && clock - lastBeam > 0.25f => "cast_astral", _ => null };
        if (sound == "cast_astral") lastBeam = clock;
        if (sound != null) Sfx.Play(sound, f.Kind == FxKind.Death ? -10 : -5);
    }

    public static Color ReactColor(Reaction r) => r is Reaction.Boil or Reaction.Quench ? new Color("dfe8f0") : Pal.Of(ReactSchool(r), 2);
    static School ReactSchool(Reaction r) => r switch {
        Reaction.Conduct => School.Storm, Reaction.Boil or Reaction.Quench => School.Iron,
        Reaction.FlashFreeze or Reaction.Shatter => School.Frost, Reaction.Melt or Reaction.Thaw => School.Tide,
        Reaction.RedHot => School.Flame, Reaction.Detonate or Reaction.Dilute => School.Blight, Reaction.Magnetize => School.Force,
        Reaction.Refract or Reaction.Scatter => School.Astral, Reaction.Mirror => School.Link, _ => School.Time };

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
        bonds.Clear();
        foreach (var e in w.Enemies)
        {
            float height = EnemyHeight(e, GameClock);
            var at = EnemyAt(e, Alpha) + Up(height * 0.56f);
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
            if (w.Spike[t] != 0)
                PlaceProp("iron_spike", Tile(t), new Vector3(0, (t * 1.7f) % Mathf.Tau, 0), Vector3.One * 0.92f);
            if (w.Steam[t] <= 0) continue;
            for (int i = 0; i < 9; i++)
            {
                float k = Mathf.PosMod(GameClock * 0.32f + i * 0.376f + t * 0.17f, 1);
                var p = Tile(t) + Radial(t + i * 2.399f + GameClock * 0.3f) * (0.12f + i % 4 * 0.09f) + Up(0.22f + k * 0.85f);
                ink.Dot(p, 0.075f + 0.05f * Mathf.Sin(k * Mathf.Pi), I(Ramp.Steam, 0.95f - 0.45f * H(i, t, 3) - 0.25f * k, 0.95f * Mathf.Sin(k * Mathf.Pi)));
            }
        }
        // Singularity: a lightless heart, ink dragged into a tightening spiral, twin rune rings.
        foreach (var well in w.Fields)
        {
            if (well.Spell != Spell.SingularityWell) continue;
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

    void DrawCast(Cast cast, float k)
    {
        var (f, a, b, _, _, seed, range) = cast;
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
                AddLight(b, 4.8f, SchoolLight(School.Astral), 1.45f * fade, 10.0f);
                Heat(b, 0.55f, 0.7f * fade);
                float girth = 0.020f + f.Arg * 0.0022f;
                // (The glow is one ellipse, drawn short so that it dies away at the beam's two ends.)
                light.Stroke(a.Lerp(b, 0.23f), a.Lerp(b, 0.77f), girth * 5, new Color(1.0f, 0.72f, 0.22f, 0.20f * fade));
                ink.Line(a, b, girth * 2.1f, I(Ramp.Astral, 0.55f, 0.7f * fade));
                ink.Line(a, b, girth, I(Ramp.Astral, 0.99f, 2 * fade));
                var beamDir = (b - a).Normalized();
                var side = beamDir.Cross(Vector3.Up).Normalized();
                var lift = side.Cross(beamDir);
                for (int i = 0; i < 14; i++)
                {
                    float u = Mathf.PosMod(i / 14f + GameClock * 0.9f, 1), w = i * 2.4f + GameClock * 7;
                    ink.Dot(a.Lerp(b, u) + (side * Mathf.Cos(w) + lift * Mathf.Sin(w)) * (0.06f + girth), 0.011f, I(Ramp.Astral, 0.85f, 2 * fade));
                }
                float beamYaw = Mathf.Atan2(beamDir.X, beamDir.Z), beamPitch = -Mathf.Asin(Mathf.Clamp(beamDir.Y, -1, 1));
                for (int i = 0; i < 2; i++)
                    PlaceProp("rune_ring", a.Lerp(b, Mathf.PosMod(0.2f + i * 0.45f + GameClock * 0.35f, 0.92f)), new Vector3(Mathf.Pi * 0.5f + beamPitch, beamYaw, GameClock * 4f + i),
                        Vector3.One * 0.2f, Pal.Of(School.Astral, 3));
                Burst(b, Ramp.Astral, Mathf.PosMod(GameClock * 3, 1), seed + (int)(GameClock * 3), 6, 0.45f, 0.012f);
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
    void Chain(Vector3 a, Vector3 b, float fade)
    {
        int n = Math.Clamp((int)(a.DistanceTo(b) * 9f), 4, 60);
        var prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            var next = a.Lerp(b, u) - Up(0.22f * Mathf.Sin(u * Mathf.Pi));
            ink.Stroke(prev, next, i % 2 == 0 ? 0.022f : 0.010f, I(Ramp.Link, i % 2 == 0 ? 0.92f : 0.6f, 2 * fade));
            prev = next;
        }
    }
}

public enum Tool { None, Wall, Conduit }
