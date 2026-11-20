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
    public School? Brush;
    public readonly List<(Reaction R, Vector3 At, float Born)> Callouts = [];

    readonly record struct Cast(Fx Fx, Vector3 From, Vector3 To, float Born, float Life, int Seed, float Range);
    readonly List<Cast> casts = [];
    readonly Dictionary<(int, int), Vector3> bodies = [];
    readonly Dictionary<int, Vector3> bonds = [];
    readonly List<(Vector3 P, Color Color, float Born)> dust = [];
    readonly SplatLight light = new();
    readonly MultiMeshInstance3D ground = new();

    // Zero-allocation pooled 3D splat props for projectiles, spikes, ice crystals & rotating rune rings!
    readonly Dictionary<string, List<(MultiMeshInstance3D Mesh, Color Tint)>> propPools = [];
    readonly Dictionary<string, int> propCursors = [];

    float[] patches = [];
    int[] pads = [], gates = [];
    float clock, rumble, lastBeam;
    World? groundWorld;
    int groundTick;
    bool primed;

    public override void _Ready()
    {
        AddChild(light);
        AddChild(ground);
        ground.MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://splats/ground.gdshader"), RenderPriority = 2 };
        ground.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        GetViewport().SizeChanged += FrameCamera;
    }

    public new void Load(Level lv)
    {
        base.Load(lv);
        propPools.Clear();
        propCursors.Clear();
        pads = Enumerable.Range(0, lv.Map.Length).Where(t => lv.Map[t] == Terrain.Pad).ToArray();
        gates = Enumerable.Range(0, lv.Map.Length).Where(t => lv.Map[t] is Terrain.Spawn or Terrain.Goal).ToArray();
        var bounds = new Aabb(new Vector3(-8, -2, -8), new Vector3(lv.W + 16, 12, lv.H + 16));
        light.CustomAabb = ground.CustomAabb = bounds;
        ground.Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true, Mesh = new PlaneMesh { Size = Vector2.One }, InstanceCount = lv.Map.Length, VisibleInstanceCount = 0 };
        patches = new float[lv.Map.Length * 16];
        dust.Clear();
        primed = false;
        ClearFx();
    }

    public void ClearFx()
    {
        casts.Clear();
        Callouts.Clear();
        GameClock = rumble = 0;
        groundTick = -2;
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
    protected override void PedestalChanged(int tile, Socket? socket)
    {
        if (primed && World == null) dust.Add((Tile(tile), socket != null ? SchoolLight(socket.Carrier) : new Color(0.48f, 0.34f, 0.20f), clock));
    }
    static Vector3 Radial(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
    static Vector3 Up(float h) => Vector3.Up * h;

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
                case FxKind.Lob or FxKind.Vial:
                    to = Tile(level.TileAt(f.X1, f.Y1)) + Up(0.12f);
                    life = Content.LobTicks / (float)Content.Tps; break;
                case FxKind.Well or FxKind.Sigil: to = end + Up(0.16f); break;
                case FxKind.Spike: to = end + Up(0.06f); life = 0.45f; break;
                case FxKind.Beam: life = 0.42f; break;
                case FxKind.Splash or FxKind.Mire or FxKind.Pulse or FxKind.Collapse or FxKind.Nova:
                    from = at + Up(0.18f); life = 0.50f; break;
                case FxKind.React:
                    var r = (Reaction)f.Arg;
                    if (!Callouts.Any(c => c.R == r && born - c.Born < 1.6f && c.At.DistanceSquaredTo(from) < 9))
                        Callouts.Add((r, from, born));
                    if (r is Reaction.Shatter or Reaction.Detonate) rumble = 0.095f;
                    life = r is Reaction.Steam or Reaction.Quench ? 0.96f : 0.60f;
                    break;
                case FxKind.Leak: rumble = 0.13f; life = 0.62f; break;
                case FxKind.Death: Fall(f.Arg); life = 0.67f; break;
            }
            int seed = unchecked(w.Tick * 73 + f.X1 + f.Y0);
            casts.Add(new Cast(f, from, to, born, life, seed, (socket?.Range ?? 1000) / (float)Content.Tile));
            Sound(f, pedestal);
        }
    }

    void Sound(Fx f, bool tower)
    {
        string? sound = f.Kind switch {
            FxKind.React => (Reaction)f.Arg switch {
                Reaction.Steam or Reaction.Quench => "react_steam", Reaction.Shatter => "react_shatter",
                Reaction.FlashFreeze => "react_freeze", Reaction.Melt or Reaction.Thaw => "react_melt",
                Reaction.Conduct => "react_conduct", Reaction.Detonate => "react_detonate", Reaction.Echo => "sigil", _ => "react_generic" },
            FxKind.Death => "death", FxKind.Leak => "leak", FxKind.Ward => "ward", FxKind.Mire => "vial_land",
            FxKind.Splash => "splash", FxKind.Collapse => "well_collapse", FxKind.Pulse => "sigil",
            FxKind.Bolt when tower => "cast_storm", FxKind.Cone => "cast_flame", FxKind.Nova => "cast_frost",
            FxKind.Lob => "cast_tide", FxKind.Vial => "cast_blight", FxKind.Spike => "cast_iron",
            FxKind.Well => "cast_force", FxKind.Sigil => "cast_time", FxKind.Tether when tower => "cast_link",
            FxKind.Beam when tower && clock - lastBeam > 0.25f => "cast_astral", _ => null };
        if (sound == "cast_astral") lastBeam = clock;
        if (sound != null) Sfx.Play(sound, f.Kind == FxKind.Death ? -10 : -5);
    }

    public static Color ReactColor(Reaction r) => r switch {
        Reaction.Conduct => Pal.Of(School.Storm, 2), Reaction.Steam => new Color("dfe8f0"),
        Reaction.FlashFreeze or Reaction.Shatter => Pal.Of(School.Frost, 2), Reaction.Melt or Reaction.Thaw => Pal.Of(School.Tide, 2),
        Reaction.Quench => new Color("a0a4b0"), Reaction.RedHot => new Color("ff8a3a"),
        Reaction.Detonate or Reaction.Dilute => Pal.Of(School.Blight, 2), Reaction.Magnetize => Pal.Of(School.Force, 2),
        Reaction.Refract or Reaction.Scatter => Pal.Of(School.Astral, 2), Reaction.Mirror => Pal.Of(School.Link, 2), _ => Pal.Of(School.Time, 2) };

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
        GroundPatches();

        ClearLights();
        BeginProps();
        DrawBoard(board);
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
        light.Flush();
    }

    void GroundPatches()
    {
        int tick = World?.Tick ?? -1;
        if (groundTick == tick && groundWorld == World) return;
        groundTick = tick;
        groundWorld = World;
        Surface At(int t) => World?.Surf[t] ?? (level.Map[t] == Terrain.Spring ? Surface.Wet : Surface.Dry);
        int count = 0;
        for (int t = 0; t < level.Map.Length; t++)
        {
            var s = At(t);
            if (s == Surface.Dry) continue;
            int x = t % level.W, z = t / level.W;
            int mask = (x > 0 && At(t - 1) == s ? 1 : 0) | (x + 1 < level.W && At(t + 1) == s ? 2 : 0)
                | (z > 0 && At(t - level.W) == s ? 4 : 0) | (z + 1 < level.H && At(t + level.W) == s ? 8 : 0);
            int left = World?.SurfT[t] ?? 0;
            WriteInstance(patches, count++ * 16, Basis.Identity, Tile(t) + Up(0.068f),
                new Color((int)s, mask, left > 0 ? Mathf.Min(1, left / 24f) : 1, 0));
        }
        if (count > 0) ground.Multimesh.Buffer = patches;
        ground.Multimesh.VisibleInstanceCount = count;
    }

    void Ring(Vector3 p, float r, float width, Color c, int n = 48)
    {
        var prev = p + Vector3.Right * r;
        for (int i = 1; i <= n; i++)
        {
            var next = p + Radial(i * Mathf.Tau / n) * r;
            light.Stroke(prev, next, width, c);
            prev = next;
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
                var c = SchoolLight(s.Carrier);
                light.Ellipsoid(p + Up(0.105f), new Vector3(0.78f, 0.015f, 0.78f), c with { A = 0.095f });
                light.Ellipsoid(p + Up(0.74f), new Vector3(0.32f, 0.040f, 0.32f), c with { A = 0.24f });
                light.Dot(p + Up(1.44f), 0.38f, c with { A = 0.11f });
                // Each tower casts real colored light onto nearby stonework, road & water!
                AddLight(p + Up(1.35f), 4.2f, c, s.Resonant ? 1.05f : 0.78f, 3.0f);
                var orbit = Radial(clock * 0.65f + t) * 0.37f;
                if (s.A is { } first) light.Dot(p + Up(0.46f) + orbit, 0.068f, Pal.SupportColor[(int)first].SrgbToLinear());
                if (s.B is { } second) light.Dot(p + Up(0.46f) - orbit, 0.068f, Pal.SupportColor[(int)second].SrgbToLinear());
            }
            else
            {
                var c = Brush is { } br && World == null ? SchoolLight(br) : new Color(0.86f, 0.58f, 0.24f);
                for (int i = 0; i < 4; i++)
                    light.Dot(p + Radial(i * Mathf.Pi / 2 + clock * 0.48f) * 0.30f + Up(0.125f), 0.028f, c);
            }
        }
        primed = true;
        for (int i = dust.Count - 1; i >= 0; i--)
        {
            var d = dust[i];
            float k = (clock - d.Born) / 0.67f;
            if (k >= 1) dust.RemoveAt(i);
            else Burst(d.P + Up(0.2f), d.Color, k, i, 16, 0.75f);
        }
        if (Selected >= 0 && board.Pedestals.TryGetValue(Selected, out var selected))
        {
            Range(Selected, selected.Range, selected.Carrier, true);
            // Ornate 3D golden selection sigil ring hovering around selected pedestal (like GameMoodboard.png!)
            PlaceProp("rune_ring", Tile(Selected) + Up(0.16f), new Vector3(0, clock * 0.42f, 0), Vector3.One * 0.76f, new Color("ffd87a"));
        }
        if (hover && Hover != Selected)
        {
            if (board.Pedestals.TryGetValue(Hover, out var socket)) Range(Hover, socket.Range, socket.Carrier, false);
            else if (Brush is { } school) Range(Hover, school.Def().Range, school, false);
        }
        foreach (int t in board.Conduits)
        {
            var p = Tile(t) + Up(0.10f);
            var c = new Color(0.80f, 0.34f, 0.095f);
            light.Dot(p, 0.078f, c);
            foreach (int n in level.Neighbors(t))
                if (board.Conduits.Contains(n) || board.Pedestals.ContainsKey(n)) light.Stroke(p, p.Lerp(Tile(n) + Up(0.10f), 0.5f), 0.026f, c);
        }
        foreach (int t in gates)
        {
            bool goal = level.Map[t] == Terrain.Goal;
            var c = goal ? new Color(1.0f, 0.62f, 0.16f) : new Color(0.42f, 0.18f, 1.0f);
            var p = Tile(t);
            AddLight(p + Up(1.1f), goal ? 6.2f : 5.2f, c, goal ? 1.20f : 1.05f, 5.0f);
            light.Ellipsoid(p + Up(0.10f), new Vector3(0.84f, 0.018f, 0.94f), c with { A = 0.11f });
            for (int i = 0; i < 18; i++)
            {
                float k = Mathf.PosMod(clock * 0.34f + i / 18f, 1);
                light.Dot(p + Radial(t + i * 2.4f + k * 2.2f) * (0.20f + 0.62f * k) + Up(0.12f + 1.95f * k), 0.036f, c with { A = Mathf.Sin(k * Mathf.Pi) });
            }
        }
        Shafts(level.W, level.H, clock);
        // Atmospheric bioluminescent sanctuary fireflies drifting above the marsh & trees
        for (int i = 0; i < 52; i++)
        {
            var p = new Vector3(Noise.H01(i, 8, 2) * level.W, 0.25f + Noise.H01(i, 4, 2) * 1.4f, Noise.H01(i, 6, 3) * level.H);
            float a = i * 2.399f + clock * 0.65f;
            var col = i % 4 == 0 ? new Color(1.0f, 0.78f, 0.36f, Mathf.Max(0, Mathf.Sin(a)) * 0.9f)
                : new Color(0.32f, 0.94f, 0.76f, Mathf.Max(0, Mathf.Sin(a)) * 0.85f);
            light.Dot(p + new Vector3(Mathf.Cos(a) * 0.32f, Mathf.Sin(a * 1.5f) * 0.15f, Mathf.Sin(a) * 0.28f), 0.032f, col);
        }
    }

    void Shafts(float w, float h, float time)
    {
        for (int i = 0; i < 3; i++)
            Shaft(light, new Vector3((0.12f + 0.76f * Noise.H01(i, 11, 5)) * w, 0.05f, (0.15f + 0.7f * Noise.H01(i, 13, 7)) * h),
                0.16f + 0.14f * Noise.H01(i, 3, 3), time, i);
    }

    void Range(int t, int range, School school, bool selected)
    {
        var c = SchoolLight(school, selected ? 0.36f : 0.24f);
        var p = Tile(t) + Up(0.14f);
        float r = range / (float)Content.Tile;
        Ring(p, r, 0.022f, c, 72);
        if (selected) Ring(p, r * 0.94f, 0.011f, c with { A = 0.16f }, 48);
        // 8 sacred-geometry compass ticks along the perimeter + 4 corner selection brackets
        for (int i = 0; i < 8; i++)
        {
            var d = Radial(i * Mathf.Pi / 4 + clock * 0.08f);
            light.Stroke(p + d * (r - 0.12f), p + d * (r + 0.10f), 0.020f, c with { A = 0.72f });
        }
        for (int i = 0; i < 4; i++)
        {
            var a = Radial(i * Mathf.Pi / 2 + Mathf.Pi / 4);
            light.Stroke(p + a * 0.48f, p + a * 0.74f, 0.034f, c with { A = 1 });
        }
    }

    void DrawWorld(World w)
    {
        bonds.Clear();
        foreach (var e in w.Enemies)
        {
            var at = EnemyAt(e, Alpha) + Up(EnemyHeight(e, GameClock) * 0.56f);
            if (e.Bond != 0)
            {
                if (bonds.TryGetValue(e.Bond, out var previous)) Chain(previous, at, SchoolLight(School.Link, 0.74f));
                Ring(at - Up(EnemyHeight(e, GameClock) * 0.5f), 0.26f, 0.014f, SchoolLight(School.Link, 0.45f), 14);
                bonds[e.Bond] = at;
            }
            if (e.Def.Ward && e.Ward == 0) Ring(at - Up(EnemyHeight(e, GameClock) * 0.5f), 0.34f, 0.018f, SchoolLight(School.Frost, 0.5f), 14);
            if (e.Burning > 0 || e.Charged > 0 || e.Blighted > 0 || e.Soaked > 0)
            {
                School school = e.Burning > 0 ? School.Flame : e.Charged > 0 ? School.Storm : e.Blighted > 0 ? School.Blight : School.Tide;
                var c = SchoolLight(school, 0.68f);
                for (int j = 0; j < 3; j++)
                {
                    float k = Mathf.PosMod(GameClock * 1.7f + e.Id * 0.37f + j / 3f, 1);
                    var p = at + Radial(e.Id + j * 2.4f + k * 1.4f) * 0.21f + Up((school == School.Tide ? -k : k) * 0.48f);
                    light.Ellipsoid(p, new Vector3(0.036f, 0.074f, 0.036f), c with { A = (1 - k) * 0.76f });
                }
            }
        }
        for (int t = 0; t < w.Surf.Length; t++)
        {
            // Real sculpted 3D Gothic Iron Spikes standing on the road!
            if (w.Spike[t] != 0)
                PlaceProp("iron_spike", Tile(t), new Vector3(0, (t * 1.7f) % Mathf.Tau, 0), Vector3.One * 0.92f);
            if (w.Steam[t] <= 0 && w.Surf[t] != Surface.Ember) continue;
            bool steam = w.Steam[t] > 0;
            for (int i = 0; i < (steam ? 5 : 7); i++)
            {
                float k = Mathf.PosMod(GameClock * (steam ? 0.72f : 1.8f) + i * 0.376f + t, 1);
                var p = Tile(t) + Radial(t + i * 2.399f) * (0.14f + i % 4 * 0.08f) + Up(0.14f + k * (steam ? 0.92f : 0.52f));
                var c = steam ? new Color(0.58f, 0.82f, 0.88f, 0.14f) : new Color(1.1f, 0.22f + k * 0.24f, 0.03f, 0.90f);
                light.Ellipsoid(p, (steam ? new Vector3(0.17f, 0.14f, 0.17f) : new Vector3(0.075f, 0.21f, 0.075f)) * (1.1f - k * 0.55f), c with { A = c.A * (1 - k) });
            }
        }
        // True 3D swirling Force Singularity Wells with twin counter-rotating 3D rune rings!
        foreach (var well in w.Wells)
        {
            var p = FloorAt(well.X, well.Y) + Up(0.28f);
            float r = well.Radius / (float)Content.Tile;
            var fc = SchoolLight(School.Force);
            AddLight(p + Up(0.4f), r * 2.2f, fc, 1.35f, 8.0f);
            PlaceProp("rune_ring", p, new Vector3(0.22f * Mathf.Sin(GameClock * 2.4f), GameClock * 1.9f, 0.16f), Vector3.One * (r * 0.82f), Pal.Of(School.Force, 2));
            PlaceProp("rune_ring", p + Up(0.18f), new Vector3(-0.32f, -GameClock * 2.6f, 0.25f * Mathf.Cos(GameClock * 1.8f)), Vector3.One * (r * 0.48f), Pal.Of(School.Force, 3));
            Ring(p, r, 0.026f, fc with { A = 0.45f });
            for (int i = 0; i < 36; i++)
            {
                float k = Mathf.PosMod(GameClock * 1.05f + i / 36f, 1);
                var q = p + Radial(i * 2.399f + k * 5.2f) * r * (1 - k) + Up(k * k * 0.84f);
                light.Stroke(q, q + Radial(i * 2.399f + k * 5.2f + 0.4f) * 0.12f, 0.036f + k * 0.025f, fc with { A = Mathf.Sin(k * Mathf.Pi) });
            }
        }
        // True 3D rotating Chronos Time Sigil Astrolabe!
        foreach (var (tick, tower, tile) in w.Sigils)
        {
            var p = Tile(tile) + Up(0.20f);
            float r = (Content.SigilRadius + tower.Area) / (float)Content.Tile;
            float k = 1 - (tick - w.Tick - Alpha) / Content.SigilTicks;
            var tc = SchoolLight(School.Time);
            AddLight(p + Up(0.3f), r * 2.0f, tc, 1.15f, 7.0f);
            PlaceProp("rune_ring", p, new Vector3(0, GameClock * 1.2f, 0), Vector3.One * (r * 0.92f), Pal.Of(School.Time, 2));
            Ring(p, r, 0.024f, tc with { A = 0.56f }, 24);
            light.Stroke(p, p + Radial(k * Mathf.Tau) * (r * 0.72f), 0.042f, tc);
            light.Stroke(p, p + Radial(k * Mathf.Tau * 0.25f) * (r * 0.45f), 0.030f, tc with { A = 0.8f });
        }
    }

    void DrawCast(Cast cast, float k)
    {
        var (f, a, b, _, _, seed, range) = cast;
        float fade = 1 - k;
        switch (f.Kind)
        {
            case FxKind.Bolt or FxKind.Arc:
                Lightning(a, b, seed, fade);
                var sc = SchoolLight(School.Storm);
                AddLight(a.Lerp(b, 0.65f), 5.0f, sc, 1.85f * fade, 12.0f);
                light.Ellipsoid(b with { Y = 0.11f }, new Vector3(0.76f, 0.022f, 0.76f), sc with { A = 0.34f * fade });
                light.Dot(b, 0.20f * fade, new Color(0.95f, 0.88f, 1.4f, fade));
                break;

            case FxKind.Beam:
                var ac = SchoolLight(School.Astral);
                AddLight(b, 4.8f, ac, 1.45f * fade, 10.0f);
                light.Stroke(a, b, 0.115f, ac with { A = 0.38f * fade });
                light.Stroke(a, b, 0.032f + f.Arg * 0.004f, new Color(1.45f, 1.25f, 0.80f, fade));
                // Rotating 3D focus rune rings spaced along the solar lance!
                var beamDir = (b - a).Normalized();
                float beamYaw = Mathf.Atan2(beamDir.X, beamDir.Z);
                float beamPitch = -Mathf.Asin(Mathf.Clamp(beamDir.Y, -1, 1));
                for (int i = 0; i < 3; i++)
                {
                    float u = Mathf.PosMod(0.18f + i * 0.32f + k * 0.4f, 0.92f);
                    PlaceProp("rune_ring", a.Lerp(b, u), new Vector3(Mathf.Pi * 0.5f + beamPitch, beamYaw, GameClock * 4f + i),
                        Vector3.One * (0.28f + 0.08f * fade), Pal.Of(School.Astral, 3));
                }
                light.Dot(b, 0.22f * (0.6f + 0.4f * fade), new Color(1.5f, 1.3f, 0.75f, fade));
                break;

            case FxKind.Lob or FxKind.Vial:
                bool vial = f.Kind == FxKind.Vial;
                var pc = SchoolLight(vial ? School.Blight : School.Tide);
                var head = a.Lerp(b, k) + Up(5.6f * k * (1 - k));
                // True sculpted 3D tumbling splat projectile (crescent wave orb / alchemical blight vial)!
                PlaceProp(vial ? "proj_vial" : "proj_tide", head,
                    new Vector3(k * 9.5f + seed, k * 6.2f, k * 4.5f),
                    Vector3.One * (vial ? 1.15f : 1.25f));
                AddLight(head, 3.2f, pc, 0.95f, 6.0f);
                // Luminous 3D droplet/vapor tail
                for (int i = 1; i < 9; i++)
                {
                    float u = Mathf.Max(0, k - i * 0.026f);
                    var tp = a.Lerp(b, u) + Up(5.6f * u * (1 - u));
                    light.Ellipsoid(tp, new Vector3(0.11f, 0.11f, 0.11f) * (1 - i * 0.09f), pc with { A = 0.34f * (1 - i / 9f) });
                }
                break;

            case FxKind.Cone:
                var dir = new Vector3(b.X - a.X, 0, b.Z - a.Z).Normalized();
                float halfAngle = Mathf.Acos(Mathf.Sqrt(Content.ConeCosSqPct / 100f));
                AddLight(a + dir * (range * 0.55f), range * 2.1f, new Color(1.2f, 0.44f, 0.08f), 1.65f * fade, 11.0f);
                for (int i = 0; i < 42; i++)
                {
                    float u = Mathf.Clamp(k * 0.76f + Noise.H01(i, seed, 2) * 0.46f, 0, 1);
                    var aim = dir.Rotated(Vector3.Up, (Noise.H01(i, seed, 1) * 2 - 1) * halfAngle);
                    var p = a + aim * (u * range) + Up(-0.92f * u + Mathf.Sin(u * 8 + i) * 0.22f);
                    var flame = new Color(1.45f, 0.18f + 0.68f * (1 - u), 0.03f, fade);
                    light.Stroke(p - aim * 0.30f, p + aim * 0.22f + Up(0.22f), 0.095f + u * 0.085f, flame);
                }
                break;

            case FxKind.Nova:
                var nc = SchoolLight(School.Frost);
                float nr = range * Mathf.Sqrt(k + 0.001f);
                AddLight(a + Up(0.5f), range * 2.2f, nc, 1.55f * fade, 11.0f);
                Ring(a, nr, 0.068f * fade + 0.022f, nc with { A = fade });
                // 8 sculpted 3D frost crystal clusters bursting radially outward!
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.Pi / 4 + seed * 0.3f;
                    var sp = a + Radial(ang) * (nr * 0.85f);
                    float grow = Mathf.Sin(k * Mathf.Pi);
                    PlaceProp("ice_shard", sp, new Vector3(0.25f, ang, 0), Vector3.One * (0.85f * grow));
                }
                Burst(a, nc, k, seed, 20, range * 0.82f);
                break;

            case FxKind.Spike:
                // Sculpted 3D Gothic Iron Spear Cluster erupting explosively from the cobblestones!
                float rise = Mathf.Sin(k * Mathf.Pi);
                PlaceProp("iron_spike", b + Up(-0.25f + 0.28f * rise), new Vector3(0, seed * 1.1f, 0),
                    new Vector3(1.1f, 0.4f + 0.85f * rise, 1.1f));
                Burst(b + Up(0.15f), SchoolLight(School.Iron), k, seed, 8, 0.65f);
                break;

            case FxKind.Sigil or FxKind.Well:
                bool isSigil = f.Kind == FxKind.Sigil;
                var wc = SchoolLight(isSigil ? School.Time : School.Force);
                var mid = a.Lerp(b, k) + Up(0.65f * Mathf.Sin(k * Mathf.Pi));
                PlaceProp("rune_ring", mid, new Vector3(k * 3f, k * 6f, 0), Vector3.One * 0.34f,
                    Pal.Of(isSigil ? School.Time : School.Force, 2));
                light.Dot(mid, 0.16f, wc);
                break;

            case FxKind.Tether:
                Chain(a, b, SchoolLight(School.Link, fade));
                break;

            case FxKind.Splash or FxKind.Mire or FxKind.Pulse or FxKind.Collapse:
                var school = f.Kind switch { FxKind.Splash => School.Tide, FxKind.Mire => School.Blight, FxKind.Pulse => School.Time, _ => School.Force };
                var ec = SchoolLight(school);
                float r = f.Arg / (float)Content.Tile;
                AddLight(a + Up(0.3f), r * 2.0f + 1.5f, ec, 1.25f * fade, 9.0f);
                Ring(a, r * (f.Kind == FxKind.Collapse ? fade : 0.16f + k * 0.84f), 0.056f, ec with { A = fade });
                if (f.Kind is FxKind.Pulse or FxKind.Collapse)
                    PlaceProp("rune_ring", a + Up(0.08f), new Vector3(0, k * 4.2f, 0),
                        Vector3.One * (r * (f.Kind == FxKind.Collapse ? fade : 0.25f + 0.75f * k)), Pal.Of(school, 2));
                Burst(a, ec, k, seed, 16, r * 0.72f);
                break;

            case FxKind.Ward:
                Ring(a + Up(k * 0.42f), 0.45f + k * 0.35f, 0.048f, SchoolLight(School.Frost, fade), 12);
                break;

            case FxKind.React:
                var reaction = (Reaction)f.Arg;
                var ink = reaction == Reaction.Detonate ? new Color(1.55f, 0.36f, 0.04f) : ReactColor(reaction).SrgbToLinear();
                AddLight(a + Up(0.4f), reaction is Reaction.Detonate or Reaction.Shatter ? 6.2f : 4.2f, ink, 1.75f * fade, 13.0f);
                if (reaction is Reaction.Steam or Reaction.Quench)
                {
                    for (int i = 0; i < 9; i++)
                        light.Dot(a + Radial(i * 2.4f) * k * 0.48f + Up(k * (0.85f + i * 0.07f)), 0.18f + k * 0.16f, ink with { A = fade * 0.17f });
                }
                else
                {
                    if (reaction is Reaction.Shatter or Reaction.FlashFreeze)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            float ang = i * Mathf.Pi / 3 + seed;
                            var fp = a + Radial(ang) * (k * 1.35f) + Up(0.65f * Mathf.Sin(k * Mathf.Pi));
                            PlaceProp("ice_shard", fp, new Vector3(k * 5f + i, ang, k * 4f), Vector3.One * (0.68f * fade));
                        }
                    }
                    else if (reaction is Reaction.Detonate)
                    {
                        Ring(a, 0.25f + k * 1.65f, 0.09f * fade, ink with { A = fade });
                        light.Dot(a + Up(0.25f), 0.55f * fade, new Color(1.8f, 0.65f, 0.12f, fade));
                    }
                    Burst(a, ink, k, seed, 20, reaction is Reaction.Shatter or Reaction.Detonate ? 1.75f : 0.92f);
                }
                break;

            case FxKind.Leak or FxKind.Death:
                var dc = f.Kind == FxKind.Leak ? new Color(1.2f, 0.18f, 0.10f) : new Color(0.38f, 0.72f, 0.92f);
                Burst(a, dc, k, seed, 11, 0.78f);
                break;
        }
    }

    void Lightning(Vector3 a, Vector3 b, int seed, float fade)
    {
        int steps = Math.Clamp((int)(a.DistanceTo(b) * 5.5f), 5, 28);
        var prev = a;
        for (int i = 1; i <= steps; i++)
        {
            var p = a.Lerp(b, i / (float)steps);
            var branch = Radial(Noise.H01(i, seed, 1) * Mathf.Tau) * 0.26f + Up((Noise.H01(i, seed, 3) - 0.5f) * 0.38f);
            if (i < steps) p += branch;
            light.Stroke(prev, p, 0.095f, SchoolLight(School.Storm, 0.46f * fade));
            light.Stroke(prev, p, 0.030f, new Color(0.95f, 0.88f, 1.5f, fade));
            if (i % 3 == 1) light.Stroke(p, p + branch * 1.9f, 0.025f, SchoolLight(School.Storm, fade * 0.9f));
            prev = p;
        }
    }

    void Chain(Vector3 a, Vector3 b, Color c)
    {
        int n = Math.Clamp((int)(a.DistanceTo(b) * 6.5f), 3, 50);
        var prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            var next = a.Lerp(b, u) - Up(0.22f * Mathf.Sin(u * Mathf.Pi));
            light.Stroke(prev, next, i % 2 == 0 ? 0.036f : 0.020f, c);
            if (i % 2 == 0) light.Dot(next, 0.056f, c);
            prev = next;
        }
    }

    void Burst(Vector3 p, Color c, float k, int seed, int n, float radius)
    {
        for (int i = 0; i < n; i++)
        {
            var v = Radial(i * 2.39996f + seed % 39) * radius * (0.25f + 0.75f * Noise.H01(i, seed, 6));
            v.Y = (0.44f + Noise.H01(i, seed, 4)) * Mathf.Min(radius, 1.45f);
            var q = p + v * k + Up(0.40f * Mathf.Sin(Mathf.Pi * k));
            light.Stroke(q - v * 0.13f, q, 0.042f + 0.028f * (1 - k), c with { A = (1 - k) * 0.94f });
        }
    }
}

public enum Tool { None, Wall, Conduit }
