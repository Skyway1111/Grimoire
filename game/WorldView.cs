using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// One draw pass of the world; WorldView owns several and fills each from its own state.
public partial class Layer : Node2D
{
    public Action<Layer>? Paint;
    public override void _Draw() => Paint?.Invoke(this);
}

/// Draws a level, the board being edited, and (while a wave runs) the live world, in art pixels inside a
/// low-res SubViewport. Pure view: it reads the sim and never mutates it.
public partial class WorldView : Node2D
{
    public const int T = Scenery.T;

    public Level Level = null!;
    public Board Board = new();
    public World? World;
    public float Alpha, Speed = 1;
    public int Hover = -1, Selected = -1;
    public School? Brush;
    public Tool Tool;
    /// Reaction callouts for the full-res overlay: where (art px), what, and when.
    public readonly List<(Reaction R, Vector2 At, float Born)> Callouts = [];
    public float Clock, GameClock;

    Texture2D ground = null!, plinth = null!, light = null!, puff = null!, wallTex = null!;
    List<Prop> props = [];
    readonly Dictionary<School, Texture2D> emblem = [], emblemBig = [], badge = [];
    readonly Dictionary<(Surface, int), Texture2D> surfTex = [];
    readonly List<Spark> sparks = [];
    readonly List<(Fx Fx, float Born, float Life)> fxs = [];
    readonly Dictionary<int, (Vector2 P, Texture2D Tex, bool Flip)> lastSeen = [];
    readonly Dictionary<int, bool> facing = [];
    readonly Dictionary<int, (int Casts, float At)> castFlash = [];
    readonly List<(Vector2 P, Texture2D Tex, bool Flip, float Born)> corpses = [];
    Layer groundL = null!, surfL = null!, lightL = null!, objL = null!, fxL = null!, glowL = null!, hudL = null!;
    float shake;
    readonly RandomNumberGenerator rng = new();

    struct Spark
    {
        public Vector2 P, V;
        public float Born, Life, Grav, Drag, Size;
        public Color C0, C1;
        public bool Glow, Real;   // Real: ages in real time (ambient), else game time
    }

    public override void _Ready()
    {
        Layer L(bool add = false)
        {
            var l = new Layer();
            if (add) l.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            AddChild(l);
            return l;
        }
        groundL = L(); surfL = L(); lightL = L(true); objL = L(); fxL = L(); glowL = L(true); hudL = L();
        groundL.Paint = l => l.DrawTexture(ground, Vector2.Zero);
        surfL.Paint = PaintSurfaces;
        lightL.Paint = PaintLights;
        objL.Paint = PaintObjects;
        fxL.Paint = l => PaintFx(l, false);
        glowL.Paint = l => PaintFx(l, true);
        hudL.Paint = PaintHud;

        plinth = Scenery.Plinth().Tex();
        light = Radial(32, 1.6f);
        puff = Radial(12, 1.2f);
        foreach (var s in Content.AllSchools)
        {
            emblem[s] = Sdf.Icon(s, 13).Tex();
            emblemBig[s] = Sdf.Icon(s, 15).Tex();
            badge[s] = Sdf.Icon(s, 7).Tex();
        }
        foreach (var s in new[] { Surface.Wet, Surface.Ice, Surface.Ember, Surface.Mire })
            for (int m = 0; m < 16; m++) surfTex[(s, m)] = SurfaceTile(s, m);
        var wall = new Pix(14, 16);
        wall.Rect(0, 4, 14, 12, Pal.Ruin[2]); wall.Rect(0, 1, 14, 4, Pal.Ruin[4]); wall.Rect(0, 1, 14, 1, Pal.Ruin[5]);
        for (int y = 5; y < 16; y += 4) wall.Rect(0, y, 14, 1, Pal.Ruin[1]);
        for (int y = 5; y < 16; y++) wall.Set((y / 4 % 2) * 4 + 4, y, Pal.Ruin[1]);
        wallTex = wall.Outline(Pal.Ink).Tex();
    }

    static Texture2D Radial(int n, float pow)
    {
        var p = new Pix(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).Length() / (n / 2f);
                float a = Mathf.Pow(Mathf.Max(0, 1 - d), pow);
                p.Img.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        return p.Tex();
    }

    /// A puddle/ice/ember/mire patch for one tile; mask bits (N,E,S,W) say which sides continue into a like neighbour.
    static Texture2D SurfaceTile(Surface s, int mask)
    {
        var p = new Pix(T, T);
        int seed = (int)s * 97 + mask;
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                float e = 99;
                if ((mask & 1) == 0) e = Math.Min(e, y);
                if ((mask & 2) == 0) e = Math.Min(e, T - 1 - x);
                if ((mask & 4) == 0) e = Math.Min(e, T - 1 - y);
                if ((mask & 8) == 0) e = Math.Min(e, x);
                float edge = 1.5f + 2.5f * Noise.Value(x, y, 4, seed);
                if (e < edge) continue;
                float n = Noise.Value(x, y, 3, seed + 5);
                Color c = s switch
                {
                    Surface.Wet => e < edge + 1 ? new Color(0.45f, 0.8f, 0.85f, 0.35f) : (x * 3 + y * 5 + seed) % 23 == 0 ? new Color(0.75f, 1f, 1f, 0.4f) : new Color(0.16f, 0.48f, 0.58f, 0.3f + 0.12f * n),
                    Surface.Ice => e < edge + 1 ? new Color(0.9f, 0.97f, 1f, 0.9f) : (x + y * 2) % 9 == 0 ? new Color(1, 1, 1, 0.85f) : new Color(0.62f, 0.85f, 0.95f, 0.72f + 0.1f * n),
                    Surface.Ember => n > 0.62f ? new Color(1f, 0.55f, 0.15f, 0.9f) : new Color(0.3f, 0.08f, 0.04f, 0.75f),
                    _ => e < edge + 1 ? new Color(0.5f, 0.7f, 0.2f, 0.7f) : new Color(0.22f, 0.3f, 0.08f, 0.72f + 0.15f * n),
                };
                p.Img.SetPixel(x, y, c);
            }
        return p.Tex();
    }

    public void Load(Level lv)
    {
        Level = lv;
        shown.Clear();
        primed = false;
        (ground, props) = Scenery.Build(lv);
        ClearFx();
    }

    public void ClearFx()
    {
        fxs.Clear(); sparks.RemoveAll(s => !s.Real); corpses.Clear(); Callouts.Clear(); castFlash.Clear(); lastSeen.Clear();
    }

    public static Vector2 P(int x, int y) => new(x * T / (float)Content.Tile, y * T / (float)Content.Tile);
    static Vector2 C(Level lv, int t) => new(t % lv.W * T + T / 2f, t / lv.W * T + T / 2f);
    Vector2 C(int t) => C(Level, t);
    Vector2 EmblemAt(int t) => C(t) + new Vector2(0, -15);

    // ---------- fx intake ----------

    public void Absorb(List<Fx> fresh)
    {
        foreach (var f in fresh)
        {
            Vector2 a = P(f.X0, f.Y0), b = P(f.X1, f.Y1);
            switch (f.Kind)
            {
                case FxKind.React:
                    var r = (Reaction)f.Arg;
                    Burst(r, a);
                    if (!Callouts.Any(c => c.R == r && GameClock - c.Born < 1.6f && c.At.DistanceTo(a) < 64)) Callouts.Add((r, a, GameClock));
                    break;
                case FxKind.Death:
                    if (lastSeen.TryGetValue(f.Arg, out var ls)) corpses.Add((ls.P, ls.Tex, ls.Flip, GameClock));
                    Sfx.Play("death", -10);
                    for (int i = 0; i < 8; i++) Emit(a + new Vector2(0, -5), Dir(-90, 70) * Rand(4, 12), 0.6f, new Color(0.8f, 0.8f, 0.85f), new Color(0.3f, 0.3f, 0.4f, 0), -6, 1, true);
                    Emit(a + new Vector2(0, -6), new Vector2(0, -14), 0.9f, new Color(1.6f, 1.6f, 1.8f), new Color(0.6f, 0.7f, 1, 0), 0, 1, true);
                    break;
                case FxKind.Leak:
                    shake = Math.Max(shake, 2.5f);
                    for (int i = 0; i < 14; i++) Emit(a, Dir(-90, 180) * Rand(10, 30), 0.6f, new Color(1.8f, 0.3f, 0.2f), new Color(0.5f, 0, 0, 0), 20, 1, true);
                    Sfx.Play("leak");
                    break;
                case FxKind.Ward:
                    Sfx.Play("ward", -6);
                    break;
                case FxKind.Collapse:
                    shake = Math.Max(shake, 1.2f);
                    for (int i = 0; i < 16; i++) Emit(a, Dir(0, 360) * Rand(20, 40), 0.35f, Pal.Glow(School.Force, 2), new Color(0.3f, 0, 0.4f, 0), 0, 1, true);
                    Sfx.Play("well_collapse", -3);
                    break;
                case FxKind.Splash:
                    for (int i = 0; i < 10; i++) Emit(a, Dir(-90, 160) * Rand(15, 35), 0.45f, Pal.Of(School.Tide, 2), Pal.Of(School.Tide, 0) with { A = 0 }, 90, 1, false);
                    Sfx.Play("splash", -4);
                    break;
                case FxKind.Mire:
                    for (int i = 0; i < 10; i++) Emit(a, Dir(-90, 160) * Rand(10, 25), 0.5f, Pal.Of(School.Blight, 2), Pal.Of(School.Blight, 0) with { A = 0 }, 70, 1, false);
                    Sfx.Play("vial_land", -4);
                    break;
                case FxKind.Pulse:
                    Sfx.Play("sigil", -4);
                    break;
                case FxKind.Spike:
                    for (int i = 0; i < 8; i++) Emit(b, Dir(-90, 120) * Rand(10, 25), 0.4f, Pal.Ruin[4], Pal.Ruin[1] with { A = 0 }, 60, 1, false);
                    shake = Math.Max(shake, 0.6f);
                    break;
                case FxKind.Bolt:
                    for (int i = 0; i < 6; i++) Emit(b + new Vector2(0, -5), Dir(0, 360) * Rand(10, 30), 0.25f, Pal.Glow(School.Storm, 2.2f), Pal.Of(School.Storm, 0) with { A = 0 }, 0, 1, true);
                    break;
                case FxKind.Cone:
                    var dir = (b - a).Normalized();
                    float reach = Content.Schools[(int)School.Flame].Range * T / 1000f;
                    for (int i = 0; i < 16; i++)
                        Emit(EmblemAt(Level.TileAt(f.X0, f.Y0)) + new Vector2(0, 4), dir.Rotated(Rand(-0.6f, 0.6f)) * reach * Rand(2.2f, 3.2f), 0.4f,
                            new Color(2f, 1.5f, 0.6f), new Color(0.6f, 0.1f, 0.05f, 0), -10, 3f, true);
                    break;
                case FxKind.Nova:
                    for (int i = 0; i < 14; i++) Emit(a + new Vector2(0, -4), Dir(i * 360f / 14, 10) * Rand(40, 55), 0.35f, Pal.Glow(School.Frost, 1.8f), Pal.Of(School.Frost, 1) with { A = 0 }, 0, 4f, true);
                    break;
            }
            if (f.Kind is FxKind.Bolt or FxKind.Cone or FxKind.Nova or FxKind.Lob or FxKind.Spike or FxKind.Vial or FxKind.Well or FxKind.Sigil or FxKind.Beam or FxKind.Tether
                && Level.TileAt(f.X0, f.Y0) is var tt && Board.Pedestals.ContainsKey(tt))
                CastSound(f);
            fxs.Add((f, GameClock, Life(f.Kind)));
        }
    }

    float lastBeamSound;
    void CastSound(Fx f)
    {
        switch (f.Kind)
        {
            case FxKind.Bolt: Sfx.Play("cast_storm", -4); break;
            case FxKind.Cone: Sfx.Play("cast_flame", -5); break;
            case FxKind.Nova: Sfx.Play("cast_frost", -5); break;
            case FxKind.Lob: Sfx.Play("cast_tide", -6); break;
            case FxKind.Spike: Sfx.Play("cast_iron", -3); break;
            case FxKind.Vial: Sfx.Play("cast_blight", -6); break;
            case FxKind.Well: Sfx.Play("cast_force", -4); break;
            case FxKind.Sigil: Sfx.Play("cast_time", -6); break;
            case FxKind.Tether: Sfx.Play("cast_link", -6); break;
            case FxKind.Beam: if (Clock - lastBeamSound > 0.25f) { lastBeamSound = Clock; Sfx.Play("cast_astral", -12); } break;
        }
    }

    static float Life(FxKind k) => k switch
    {
        FxKind.Lob or FxKind.Vial => Content.LobTicks / (float)Content.Tps,
        FxKind.Sigil => 0.3f,
        FxKind.Beam => 0.42f,
        FxKind.Nova or FxKind.Collapse or FxKind.Pulse => 0.4f,
        FxKind.Splash or FxKind.Mire or FxKind.Spike => 0.45f,
        FxKind.Death => 0.5f,
        FxKind.Leak => 0.8f,
        FxKind.React => 0.5f,
        FxKind.Tether => 0.35f,
        FxKind.Ward => 0.4f,
        FxKind.Well => 0.2f,
        _ => 0.16f,
    };

    void Burst(Reaction r, Vector2 a)
    {
        var up = a + new Vector2(0, -5);
        switch (r)
        {
            case Reaction.Steam:
                for (int i = 0; i < 4; i++) Emit(up + new Vector2(Rand(-5, 5), 0), new Vector2(Rand(-6, 6), Rand(-14, -6)), 1.1f, new Color(0.9f, 0.95f, 1, 0.5f), new Color(1, 1, 1, 0), -2, 0.5f, false, 3);
                Sfx.Play("react_steam", -6); break;
            case Reaction.Conduct:
                for (int i = 0; i < 5; i++) Emit(up, Dir(0, 360) * Rand(15, 35), 0.25f, Pal.Glow(School.Storm, 2.5f), Pal.Of(School.Storm, 0) with { A = 0 }, 0, 1, true);
                Sfx.Play("react_conduct", -5); break;
            case Reaction.FlashFreeze:
                for (int i = 0; i < 10; i++) Emit(up, Dir(0, 360) * Rand(15, 35), 0.4f, Pal.Glow(School.Frost, 2), Pal.Of(School.Frost, 1) with { A = 0 }, 0, 3, true);
                Sfx.Play("react_freeze", -4); break;
            case Reaction.Shatter:
                shake = Math.Max(shake, 2f);
                for (int i = 0; i < 22; i++) Emit(up, Dir(0, 360) * Rand(25, 70), 0.55f, i % 2 == 0 ? new Color(2, 2.2f, 2.4f) : Pal.Of(School.Frost, 2), Pal.Of(School.Iron, 1) with { A = 0 }, 60, 1.5f, true);
                Sfx.Play("react_shatter", -2); break;
            case Reaction.Detonate:
                shake = Math.Max(shake, 3f);
                for (int i = 0; i < 26; i++) Emit(up, Dir(0, 360) * Rand(15, 60), 0.6f, new Color(2.5f, 1.6f, 0.4f), new Color(0.5f, 0.1f, 0.0f, 0), -15, 2.5f, true);
                for (int i = 0; i < 8; i++) Emit(up, Dir(-90, 140) * Rand(5, 15), 1.2f, new Color(0.25f, 0.3f, 0.15f, 0.7f), new Color(0.1f, 0.1f, 0.1f, 0), -8, 0.8f, false, 3);
                Sfx.Play("react_detonate", -1); break;
            case Reaction.Melt or Reaction.Thaw:
                for (int i = 0; i < 6; i++) Emit(up, Dir(-90, 140) * Rand(10, 20), 0.5f, Pal.Of(School.Tide, 2), Pal.Of(School.Tide, 0) with { A = 0 }, 80, 1, false);
                Sfx.Play("react_melt", -6); break;
            case Reaction.Quench:
                for (int i = 0; i < 4; i++) Emit(up, new Vector2(Rand(-5, 5), Rand(-12, -6)), 0.8f, new Color(0.5f, 0.5f, 0.55f, 0.6f), new Color(0.3f, 0.3f, 0.3f, 0), -2, 0.5f, false, 2);
                Sfx.Play("react_steam", -10); break;
            case Reaction.RedHot:
                for (int i = 0; i < 10; i++) Emit(up, Dir(-90, 120) * Rand(15, 35), 0.5f, new Color(2.4f, 1.0f, 0.3f), new Color(0.6f, 0.1f, 0, 0), 60, 1, true);
                Sfx.Play("react_generic", -6); break;
            case Reaction.Echo:
                Sfx.Play("sigil", -8); break;
            default:
                for (int i = 0; i < 8; i++) Emit(up, Dir(0, 360) * Rand(10, 25), 0.45f, ReactColor(r) * 1.8f, ReactColor(r) with { A = 0 }, 0, 1, true);
                Sfx.Play("react_generic", -7); break;
        }
    }

    public static Color ReactColor(Reaction r) => r switch
    {
        Reaction.Conduct => Pal.Of(School.Storm, 2), Reaction.Steam => new Color("dfe8f0"), Reaction.FlashFreeze or Reaction.Shatter => Pal.Of(School.Frost, 2),
        Reaction.Melt or Reaction.Thaw => Pal.Of(School.Tide, 2), Reaction.Quench => new Color("a0a4b0"), Reaction.RedHot => new Color("ff8a3a"),
        Reaction.Detonate or Reaction.Dilute => Pal.Of(School.Blight, 2), Reaction.Magnetize => Pal.Of(School.Force, 2),
        Reaction.Refract or Reaction.Scatter => Pal.Of(School.Astral, 2), Reaction.Mirror => Pal.Of(School.Link, 2), _ => Pal.Of(School.Time, 2),
    };

    float Rand(float a, float b) => rng.RandfRange(a, b);
    Vector2 Dir(float deg, float spread) => Vector2.FromAngle(Mathf.DegToRad(deg + Rand(-spread / 2, spread / 2)));

    void Emit(Vector2 p, Vector2 v, float life, Color c0, Color c1, float grav, float drag, bool glow, float size = 1, bool real = false)
        => sparks.Add(new Spark { P = p, V = v, Born = real ? Clock : GameClock, Life = life * Rand(0.75f, 1.25f), C0 = c0, C1 = c1, Grav = grav, Drag = drag, Glow = glow, Size = size, Real = real });

    // ---------- frame ----------

    public override void _Process(double dt)
    {
        float d = (float)dt, gd = d * Speed;
        Clock += d; GameClock += gd;
        fxs.RemoveAll(f => GameClock - f.Born > f.Life);
        corpses.RemoveAll(c => GameClock - c.Born > 0.5f);
        Callouts.RemoveAll(c => GameClock - c.Born > 1.6f);
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var s = sparks[i];
            float age = (s.Real ? Clock : GameClock) - s.Born, step = s.Real ? d : gd;
            if (age > s.Life) { sparks.RemoveAt(i); continue; }
            s.V *= Mathf.Max(0, 1 - s.Drag * step);
            s.V.Y += s.Grav * step;
            s.P += s.V * step;
            sparks[i] = s;
        }
        Ambient(d);
        Placements();
        if (World != null) Trails(gd);
        shake = Math.Max(0, shake - d * 8);
        Position = shake > 0.05f ? new Vector2(Mathf.Round(Rand(-shake, shake)), Mathf.Round(Rand(-shake, shake))) : Vector2.Zero;
        foreach (var c in GetChildren().OfType<Layer>()) c.QueueRedraw();
    }

    /// Raising, re-socketing, or selling a pedestal answers with a burst in the school's colours (or a puff of dust).
    readonly Dictionary<int, Socket> shown = [];
    bool primed;
    void Placements()
    {
        if (World != null) return;
        bool burst = primed;
        primed = true;
        foreach (var (t, s) in Board.Pedestals)
            if (!shown.TryGetValue(t, out var old) || old != s)
            {
                if (burst)
                    for (int i = 0; i < 18; i++)
                        Emit(C(t) + new Vector2(Rand(-6, 6), Rand(-2, 4)), new Vector2(Rand(-8, 8), Rand(-40, -15)), 0.7f,
                            Pal.Glow(i % 2 == 0 ? s.Carrier : s.Infusion ?? s.Carrier, 2), Pal.Of(s.Carrier, 0) with { A = 0 }, 20, 1.5f, true, 1, true);
                shown[t] = s;
            }
        foreach (int t in shown.Keys.Where(t => !Board.Pedestals.ContainsKey(t)).ToList())
        {
            shown.Remove(t);
            if (burst) for (int i = 0; i < 10; i++) Emit(C(t) + new Vector2(Rand(-5, 5), 0), new Vector2(Rand(-14, 14), Rand(-14, -4)), 0.6f, Pal.Ruin[5], Pal.Ruin[2] with { A = 0 }, 30, 2, false, 1, true);
        }
    }

    float ambientAcc;
    void Ambient(float d)
    {
        ambientAcc += d;
        while (ambientAcc > 0.12f)
        {
            ambientAcc -= 0.12f;
            float w = Level.W * T, h = Level.H * T;
            if (rng.Randf() < 0.7f)   // firefly
                Emit(new Vector2(Rand(0, w), Rand(0, h)), new Vector2(Rand(-3, 3), Rand(-3, 1)), Rand(2, 4), new Color(1.4f, 1.6f, 0.6f, 0.9f), new Color(0.6f, 0.8f, 0.2f, 0), 0, 0, true, 1, true);
            if (rng.Randf() < 0.25f)   // drifting leaf/spore
                Emit(new Vector2(Rand(-10, w), Rand(-10, h * 0.6f)), new Vector2(Rand(6, 12), Rand(3, 6)), Rand(5, 9), new Color(0.35f, 0.5f, 0.3f, 0.7f), new Color(0.2f, 0.3f, 0.2f, 0), 0, 0, false, 1, true);
        }
        foreach (int g in Enumerable.Range(0, Level.Map.Length).Where(t => Level.Map[t] == Terrain.Goal))
            if (rng.Randf() < d * 14) Emit(C(g) + new Vector2(Rand(-5, 5), Rand(-2, 6)), new Vector2(0, Rand(-16, -8)), 0.9f, new Color(2.2f, 1.8f, 0.8f), new Color(1, 0.6f, 0.1f, 0), 0, 0, true, 1, true);
    }

    /// Per-frame emission from live state: flames on burning bodies, drips, embers, flicker on brazier towers.
    void Trails(float gd)
    {
        var w = World!;
        float k = gd * 60;
        foreach (var e in w.Enemies)
        {
            var p = EnemyPos(e);
            if (e.Burning > 0 && rng.Randf() < 0.5f * k) Emit(p + new Vector2(Rand(-3, 3), Rand(-8, -2)), new Vector2(Rand(-3, 3), Rand(-22, -12)), 0.35f, e.RedHot ? new Color(2.6f, 1.2f, 0.3f) : new Color(2.2f, 1.3f, 0.4f), new Color(0.5f, 0.05f, 0, 0), 0, 0, true);
            if (e.Soaked > 0 && rng.Randf() < 0.06f * k) Emit(p + new Vector2(Rand(-3, 3), -4), new Vector2(0, 5), 0.4f, Pal.Of(School.Tide, 2), Pal.Of(School.Tide, 1) with { A = 0 }, 60, 0, false);
            if (e.Charged > 0 && rng.Randf() < 0.2f * k) Emit(p + new Vector2(Rand(-4, 4), Rand(-10, -1)), Dir(0, 360) * 8, 0.12f, Pal.Glow(School.Storm, 2.5f), Pal.Of(School.Storm, 1) with { A = 0 }, 0, 0, true);
            if (e.Blighted > 0 && rng.Randf() < 0.08f * k) Emit(p + new Vector2(Rand(-3, 3), -3), new Vector2(0, -6), 0.6f, Pal.Of(School.Blight, 2), Pal.Of(School.Blight, 0) with { A = 0 }, 0, 0, false);
        }
        for (int t = 0; t < w.Surf.Length; t++)
        {
            if (w.Surf[t] == Surface.Ember && rng.Randf() < 0.05f * k) Emit(C(t) + new Vector2(Rand(-6, 6), Rand(-4, 6)), new Vector2(Rand(-2, 2), Rand(-14, -6)), 0.6f, new Color(2.4f, 1.1f, 0.3f), new Color(0.6f, 0.1f, 0, 0), 0, 0, true);
            if (w.Surf[t] == Surface.Mire && rng.Randf() < 0.02f * k) Emit(C(t) + new Vector2(Rand(-6, 6), Rand(-4, 6)), new Vector2(0, -3), 0.5f, Pal.Of(School.Blight, 3), Pal.Of(School.Blight, 1) with { A = 0 }, 0, 0, false);
            if (w.Steam[t] > 0 && rng.Randf() < 0.06f * k) Emit(C(t) + new Vector2(Rand(-7, 7), Rand(-2, 7)), new Vector2(Rand(-3, 3), Rand(-6, -2)), 1.2f, new Color(0.9f, 0.95f, 1, 0.35f), new Color(1, 1, 1, 0), 0, 0, false, 3);
        }
    }

    /// Where a body is drawn: interpolated between ticks, plus a small fixed per-body offset so a crowd reads as a crowd.
    Vector2 EnemyPos(Enemy e)
    {
        var p = P(e.PX, e.PY).Lerp(P(e.X, e.Y), Alpha);
        return new Vector2(Mathf.Round(p.X) + (e.Id * 7 % 5 - 2), Mathf.Round(p.Y) + (e.Id * 13 % 7 - 3));
    }

    // ---------- layers ----------

    void PaintSurfaces(Layer l)
    {
        var board = World?.Board ?? Board;
        int W = Level.W;
        for (int t = 0; t < Level.Map.Length; t++)
        {
            var s = World?.Surf[t] ?? (Level.Map[t] == Terrain.Spring ? Surface.Wet : Surface.Dry);
            if (s != Surface.Dry)
            {
                bool Same(int n) => (World?.Surf[n] ?? (Level.Map[n] == Terrain.Spring ? Surface.Wet : Surface.Dry)) == s;
                int x = t % W, y = t / W, m = (y > 0 && Same(t - W) ? 1 : 0) | (x < W - 1 && Same(t + 1) ? 2 : 0) | (y < Level.H - 1 && Same(t + W) ? 4 : 0) | (x > 0 && Same(t - 1) ? 8 : 0);
                int left = World?.SurfT[t] ?? 0;
                float a = left == 0 || left > 30 ? 1 : left / 30f;
                l.DrawTexture(surfTex[(s, m)], new Vector2(x * T, y * T), new Color(1, 1, 1, a));
                if (s == Surface.Wet && Noise.H01(t, (int)(Clock * 3), 7) < 0.5f)
                    l.DrawRect(new Rect2(x * T + 3 + (int)(Noise.H01(t, (int)(Clock * 3), 8) * 10), y * T + 4 + (int)(Noise.H01(t, (int)(Clock * 3), 9) * 8), 2, 1), new Color(0.7f, 1, 1, 0.5f));
                if (s == Surface.Ember && Noise.H01(t, (int)(Clock * 8), 3) < 0.6f)
                    l.DrawRect(new Rect2(x * T + 2 + (int)(Noise.H01(t, (int)(Clock * 8), 4) * 12), y * T + 2 + (int)(Noise.H01(t, (int)(Clock * 8), 5) * 12), 1, 1), new Color(1, 0.85f, 0.4f));
            }
            if (board.Conduits.Contains(t))
            {
                var c = C(t);
                var cu = new Color("c87533");
                l.DrawRect(new Rect2(c.X - 1, c.Y - 1, 3, 3), cu);
                foreach (int n in Level.Neighbors(t))
                    if (board.Conduits.Contains(n) || board.Pedestals.ContainsKey(n)) l.DrawLine(c, c.Lerp(C(n), 0.5f), cu, 1);
                if (World != null && (World.Tick + t) % 30 < 3) l.DrawRect(new Rect2(c.X, c.Y, 1, 1), new Color(1.8f, 1.6f, 2.5f));
            }
        }

        // Range rings and placement hints sit on the ground, under everything standing.
        if (Hover >= 0 && Level.Map[Hover] == Terrain.Pad && World == null)
        {
            var s = board.Pedestals.TryGetValue(Hover, out var hs) ? hs : Brush is { } b ? new Socket(b) : null;
            if (s != null) Ring(l, C(Hover), s.Range, Pal.Of(s.Carrier, 2));
        }
        if (Selected >= 0 && board.Pedestals.TryGetValue(Selected, out var ss))
        {
            Ring(l, C(Selected), ss.Range, Pal.Of(ss.Carrier, 2));
            var r = new Rect2(Selected % Level.W * T - 1, Selected / Level.W * T - 10, T + 2, T + 11);
            var g = new Color(2.2f, 1.7f, 0.7f);
            int k = 4, pulse = (int)(Clock * 3) % 2;
            foreach (var (cx, cy, dx, dy) in new[] { (r.Position.X, r.Position.Y, 1, 1), (r.End.X - 1, r.Position.Y, -1, 1), (r.Position.X, r.End.Y - 1, 1, -1), (r.End.X - 1, r.End.Y - 1, -1, -1) })
            {
                float ox = cx - dx * pulse, oy = cy - dy * pulse;
                l.DrawRect(new Rect2(Math.Min(ox, ox + dx * (k - 1)), oy, k, 1), g);
                l.DrawRect(new Rect2(ox, Math.Min(oy, oy + dy * (k - 1)), 1, k), g);
            }
        }
        for (int t = 0; t < Level.Map.Length; t++)
            if (Level.Map[t] == Terrain.Pad && !board.Pedestals.ContainsKey(t))
            {
                var col = Brush is { } bb && World == null ? Pal.Glow(bb, 1.2f) : new Color(1.2f, 0.95f, 0.5f);
                float a = Brush != null && World == null ? 0.75f + 0.25f * Mathf.Sin(Clock * 5) : 0.25f + 0.15f * Mathf.Sin(Clock * 1.5f + t);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.Tau / 8 + Clock * 0.6f;
                    l.DrawRect(new Rect2((C(t) + new Vector2(0, 0.5f) + new Vector2(Mathf.Cos(ang) * 4.5f, Mathf.Sin(ang) * 3.2f)).Round(), Vector2.One), col with { A = a });
                }
            }
    }

    static void Ring(Layer l, Vector2 c, int range, Color col)
    {
        float r = range * T / (float)Content.Tile;
        l.DrawCircle(c, r, col with { A = 0.08f });
        l.DrawArc(c, r, 0, Mathf.Tau, 64, col with { A = 0.55f }, 1);
    }

    void PaintLights(Layer l)
    {
        void Light(Vector2 c, float r, Color col) => l.DrawTextureRect(light, new Rect2(c - Vector2.One * r, Vector2.One * 2 * r), false, col);
        var board = World?.Board ?? Board;
        foreach (var (t, s) in board.Pedestals)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(Clock * 2 + t);
            Light(EmblemAt(t), 22, Pal.Of(s.Carrier, 1) * new Color(1, 1, 1, 0.22f * pulse));
        }
        for (int t = 0; t < Level.Map.Length; t++)
        {
            if (Level.Map[t] == Terrain.Goal) Light(C(t) + new Vector2(0, -4), 34, new Color(1, 0.75f, 0.3f, 0.35f + 0.05f * Mathf.Sin(Clock * 3)));
            if (Level.Map[t] == Terrain.Spawn) Light(C(t) + new Vector2(0, -6), 26, new Color(0.5f, 0.2f, 0.7f, 0.25f));
            if (World?.Surf[t] == Surface.Ember) Light(C(t), 14, new Color(1, 0.4f, 0.1f, 0.25f + 0.08f * Mathf.Sin(Clock * 9 + t)));
        }
        if (World != null)
        {
            foreach (var w in World.Wells) Light(P(w.X, w.Y), 20, new Color(0.7f, 0.2f, 1f, 0.35f));
            foreach (var (f, born, life) in fxs)
            {
                float k = 1 - (GameClock - born) / life;
                if (f.Kind is FxKind.Bolt or FxKind.Beam) Light(P(f.X1, f.Y1), 12, Pal.Of(f.Kind == FxKind.Bolt ? School.Storm : School.Astral, 2) * new Color(1, 1, 1, 0.5f * k));
                if (f.Kind == FxKind.React && (Reaction)f.Arg is Reaction.Detonate or Reaction.Shatter) Light(P(f.X0, f.Y0), 26, ((Reaction)f.Arg == Reaction.Detonate ? new Color(1, 0.5f, 0.15f) : Pal.Of(School.Frost, 2)) * new Color(1, 1, 1, 0.6f * k));
            }
        }
    }

    void PaintObjects(Layer l)
    {
        var board = World?.Board ?? Board;
        var draws = new List<(float Y, Action Draw)>();
        foreach (var p in props) draws.Add((p.Sort, () => Sprite(l, p.Tex, p.Pos, p.Flip, Colors.White)));
        foreach (var (t, s) in board.Pedestals) draws.Add((C(t).Y + 6, () => Tower(l, t, s, 1)));
        if (World == null && Hover >= 0 && Brush is { } br && Level.Map[Hover] == Terrain.Pad && !board.Pedestals.ContainsKey(Hover))
            draws.Add((C(Hover).Y + 6, () => Tower(l, Hover, new Socket(br), 0.45f)));
        foreach (int t in board.Walls) draws.Add((C(t).Y + 7, () => l.DrawTexture(wallTex, C(t) + new Vector2(-7, -9))));
        for (int t = 0; t < Level.Map.Length; t++)
        {
            int tt = t;
            if (Level.Map[t] == Terrain.Goal) draws.Add((C(t).Y + 7, () => Portal(l, C(tt))));
            if (World != null && World.Spike[t] != 0) draws.Add((C(t).Y + 4, () => IronSpike(l, C(tt) + new Vector2(0, 4), 1)));
        }
        if (World != null)
        {
            foreach (var e in World.Enemies) { var en = e; draws.Add((EnemyPos(e).Y, () => DrawEnemy(l, en))); }
            foreach (var c in corpses)
            {
                var cc = c;
                float k = (GameClock - c.Born) / 0.5f;
                draws.Add((c.P.Y, () => Sprite(l, cc.Tex, cc.P, cc.Flip, new Color(2, 2, 2.2f, 1 - k))));
            }
        }
        foreach (var (_, d) in draws.OrderBy(d => d.Y)) d();
    }

    void Sprite(Layer l, Texture2D tex, Vector2 pos, bool flip, Color mod)
    {
        if (!flip) { l.DrawTexture(tex, pos, mod); return; }
        l.DrawSetTransform(pos + new Vector2(tex.GetWidth(), 0), 0, new Vector2(-1, 1));
        l.DrawTexture(tex, Vector2.Zero, mod);
        l.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    void Tower(Layer l, int t, Socket s, float alpha)
    {
        var c = C(t);
        var a = new Color(1, 1, 1, alpha);
        l.DrawTexture(plinth, c + new Vector2(-8, -8), a);
        // Rune band: carrier on the left half, infusion (or carrier again) on the right.
        var inf = s.Infusion ?? s.Carrier;
        for (int i = 0; i < 8; i++) if (i % 3 != 2) l.DrawRect(new Rect2(c.X - 5 + i + (i > 3 ? 1 : 0), c.Y - 1, 1, 1), (i < 4 ? Pal.Glow(s.Carrier, 1.3f) : Pal.Glow(inf, 1.3f)) * a);
        int k = 0;
        foreach (var sup in s.Supports) l.DrawRect(new Rect2(c.X - 4 + 7 * k++, c.Y + 3, 2, 1), Pal.SupportColor[(int)sup] * 1.4f * a);

        float flash = 0;
        if (World != null && World.Towers.FirstOrDefault(x => x.Tile == t) is { } tw)
        {
            if (!castFlash.TryGetValue(t, out var cf) || cf.Casts != tw.Casts) castFlash[t] = cf = (tw.Casts, cf.Casts != tw.Casts && castFlash.ContainsKey(t) ? GameClock : -9);
            flash = Mathf.Max(0, 1 - (GameClock - cf.At) / 0.18f);
        }
        float bob = Mathf.Round(Mathf.Sin(Clock * 2.2f + t * 1.7f) * 1.2f);
        var e = s.Resonant ? emblemBig[s.Carrier] : emblem[s.Carrier];
        var ep = EmblemAt(t) + new Vector2(-e.GetWidth() / 2, -e.GetHeight() / 2 + bob);
        float glow = 1.15f + 0.9f * flash;
        l.DrawTexture(e, ep, new Color(glow, glow, glow, alpha));
        if (s.Resonant) l.DrawArc(EmblemAt(t) + new Vector2(0, bob), 9.5f, 0, Mathf.Tau, 24, Pal.Glow(s.Carrier, 1.4f) * new Color(1, 1, 1, 0.6f * alpha), 1);
        if (s.Hybrid)
        {
            float ang = Clock * 2.5f + t;
            var mote = EmblemAt(t) + new Vector2(Mathf.Cos(ang) * 8, Mathf.Sin(ang) * 3 + bob);
            l.DrawTexture(badge[inf], (mote - new Vector2(3.5f, 3.5f)).Round(), a);
        }
    }

    /// The golden gate the enemies are trying to reach: stone arch, a slowly turning ring of light, motes rising.
    void Portal(Layer l, Vector2 c)
    {
        var stone = Pal.Ruin;
        var center = c + new Vector2(0, -8);
        for (int i = -1; i <= 1; i += 2)
        {
            l.DrawRect(new Rect2(c.X + i * 8 - (i < 0 ? 3 : 0), c.Y - 18, 3, 22), stone[3]);
            l.DrawRect(new Rect2(c.X + i * 8 - (i < 0 ? 3 : 0), c.Y - 18, 1, 22), stone[5]);
            l.DrawRect(new Rect2(c.X + i * 8 - (i < 0 ? 4 : -1), c.Y + 2, 4, 2), stone[2]);
        }
        l.DrawArc(center + new Vector2(0, -2), 9, Mathf.Pi, Mathf.Tau, 16, stone[4], 3);
        l.DrawCircle(center, 6.5f, new Color(0.2f, 0.12f, 0.03f));
        float pulse = 0.5f + 0.5f * Mathf.Sin(Clock * 3);
        l.DrawCircle(center, 5, new Color(1.5f, 1.1f, 0.45f, 0.55f + 0.2f * pulse));
        l.DrawCircle(center, 2.5f, new Color(2.6f, 2.2f, 1.2f));
        l.DrawArc(center, 6.5f, 0, Mathf.Tau, 20, new Color(2f, 1.5f, 0.6f), 1);
        for (int i = 0; i < 6; i++)
        {
            float ang = Clock * 1.2f + i * Mathf.Tau / 6;
            l.DrawRect(new Rect2((center + new Vector2(Mathf.Cos(ang) * 8, Mathf.Sin(ang) * 8)).Round(), Vector2.One), new Color(2.4f, 1.9f, 0.8f));
        }
        Ui.Star(l, (center + new Vector2(0, -12)).Round(), 2, new Color(2.2f, 1.8f, 0.8f));
    }

    void IronSpike(Layer l, Vector2 b, float k)
    {
        int h = (int)(10 * k);
        if (h <= 0) return;
        l.DrawColoredPolygon([b + new Vector2(-3, 0), b + new Vector2(0, -h), b + new Vector2(3, 0)], Pal.Of(School.Iron, 1));
        l.DrawColoredPolygon([b + new Vector2(-3, 0), b + new Vector2(0, -h), b + new Vector2(0, 0)], Pal.Of(School.Iron, 2));
        l.DrawLine(b + new Vector2(-4, 0), b + new Vector2(4, 0), Pal.Ink, 1);
    }

    void DrawEnemy(Layer l, Enemy e)
    {
        var p = EnemyPos(e);
        var frames = Sprites.Of(e.Def);
        bool moving = e.X != e.PX || e.Y != e.PY;
        if (e.X != e.PX) facing[e.Id] = e.X < e.PX;
        bool flip = facing.GetValueOrDefault(e.Id);
        var tex = frames[moving && e.Frozen == 0 && !e.Def.Flying ? (int)(GameClock * 7 + e.Id) % 2 : 0];
        int w = tex.GetWidth(), h = tex.GetHeight();
        float hover = e.Flying ? 5 + Mathf.Round(Mathf.Sin(Clock * 3 + e.Id)) : 0;
        var pos = new Vector2(p.X - w / 2, p.Y - h + 2 - hover);
        lastSeen[e.Id] = (pos, tex, flip);

        l.DrawCircle(p + new Vector2(0, 1), Math.Max(3, w / 2.6f), new Color(0, 0, 0, 0.35f));
        if (e.Dilated > 0) Sprite(l, tex, pos + new Vector2(flip ? 3 : -3, 0), flip, new Color(1.4f, 1.1f, 0.4f, 0.35f));
        Color mod = Colors.White;
        if (e.Chill > 0) mod = mod.Lerp(new Color(0.6f, 0.85f, 1.2f), 0.25f * e.Chill);
        if (e.RedHot) mod = mod.Lerp(new Color(1.6f, 0.7f, 0.4f), 0.5f + 0.2f * Mathf.Sin(Clock * 10));
        else if (e.Ironclad > 0) mod = mod.Lerp(new Color(0.85f, 0.9f, 1.05f), 0.4f);
        if (e.Blighted > 0) mod = mod.Lerp(new Color(0.7f, 1.1f, 0.4f), 0.35f);
        if (e.Lum > 0) mod = mod.Lerp(new Color(1.8f, 1.6f, 1.0f), e.Lum / (float)Content.LumMax * 0.6f);
        if (e.Def.Flying && !e.Flying) mod = mod.Darkened(0.2f);
        Sprite(l, tex, pos, flip, mod);
        if (e.Frozen > 0)
        {
            Sprite(l, tex, pos, flip, new Color(0.7f, 0.95f, 1.1f, 0.9f));
            l.DrawRect(new Rect2(pos + new Vector2(2, 3), Vector2.One), new Color(2.2f, 2.4f, 2.6f));
            l.DrawRect(new Rect2(pos + new Vector2(w - 3, h / 2), Vector2.One), new Color(2.2f, 2.4f, 2.6f));
        }
        if (e.Def.Ward && e.Ward == 0)
            l.DrawArc(p + new Vector2(0, -h / 2f + 1 - hover), h / 2f + 2, 0, Mathf.Tau, 6, new Color(0.8f, 1.3f, 1.8f, 0.6f + 0.2f * Mathf.Sin(Clock * 5)), 1);
    }

    void PaintFx(Layer l, bool glow)
    {
        if (World != null && !glow)
        {
            foreach (var w in World.Wells) Well(l, w);
            foreach (var (tick, _, tile) in World.Sigils) Sigil(l, C(tile), 1 - (tick - World.Tick - Alpha) / Content.SigilTicks);
            // Persistent bonds: chain each bound body to the next in its group.
            foreach (var g in World.Enemies.Where(e => e.Bond != 0).GroupBy(e => e.Bond))
            {
                var list = g.ToList();
                for (int i = 1; i < list.Count; i++) Chain(l, EnemyPos(list[i - 1]) + new Vector2(0, -5), EnemyPos(list[i]) + new Vector2(0, -5), 0.55f);
            }
        }
        foreach (var (f, born, life) in fxs)
        {
            float k = Mathf.Clamp((GameClock - born) / life, 0, 1), fade = 1 - k;
            Vector2 a = P(f.X0, f.Y0), b = P(f.X1, f.Y1);
            bool fromTower = (World?.Board ?? Board).Pedestals.ContainsKey(Level.TileAt(f.X0, f.Y0));
            var src = fromTower ? EmblemAt(Level.TileAt(f.X0, f.Y0)) : a;
            var hit = b + new Vector2(0, -5);
            switch (f.Kind)
            {
                case FxKind.Bolt:
                case FxKind.Arc:
                    {
                        var pts = Zig(f.Kind == FxKind.Bolt ? src : a + new Vector2(0, -4), hit, f.Kind == FxKind.Bolt ? 6 : 3, (int)(born * 1000));
                        if (glow) l.DrawPolyline(pts, Pal.Of(School.Storm, 1) * new Color(1, 1, 1, 0.8f * fade), 3);
                        else { l.DrawPolyline(pts, Pal.Of(School.Storm, 2) * new Color(1, 1, 1, fade), 1); l.DrawPolyline(pts, new Color(2.5f, 2.4f, 3f, fade), -1); }
                        break;
                    }
                case FxKind.Beam:
                    {
                        float width = 1 + f.Arg / 6f, alpha = k < 0.7f ? 1 : (1 - k) / 0.3f;
                        var end = b + new Vector2(0, -5);
                        if (glow) l.DrawLine(src, end, Pal.Of(School.Astral, 1) * new Color(1, 1, 1, 0.5f * alpha), width + 2);
                        else l.DrawLine(src, end, new Color(2.2f, 2f, 1.2f, alpha), Mathf.Max(1, width - 1));
                        break;
                    }
                case FxKind.Lob or FxKind.Vial:
                    {
                        var at = src.Lerp(hit, k) + new Vector2(0, -Mathf.Sin(k * Mathf.Pi) * 18);
                        var col = f.Kind == FxKind.Lob ? School.Tide : School.Blight;
                        if (glow) l.DrawTextureRect(puff, new Rect2(at - Vector2.One * 4, Vector2.One * 8), false, Pal.Of(col, 1) * new Color(1, 1, 1, 0.6f));
                        else if (f.Kind == FxKind.Lob) l.DrawCircle(at.Round(), 2, Pal.Of(col, 2));
                        else { l.DrawRect(new Rect2(at.Round() - new Vector2(1, 2), new Vector2(3, 4)), Pal.Of(col, 2)); l.DrawRect(new Rect2(at.Round() - new Vector2(0, 3), Vector2.One), new Color("c8b090")); }
                        break;
                    }
                case FxKind.Sigil:
                    if (!glow) l.DrawRect(new Rect2(src.Lerp(b, k).Round(), new Vector2(2, 2)), Pal.Glow(School.Time, 1.6f));
                    break;
                case FxKind.Well:
                    if (glow) l.DrawLine(src, b, Pal.Of(School.Force, 1) * new Color(1, 1, 1, fade), 2);
                    break;
                case FxKind.Tether:
                    if (!glow) Chain(l, fromTower ? src : a + new Vector2(0, -5), hit, fade);
                    break;
                case FxKind.Nova:
                    {
                        float r = Content.Schools[(int)School.Frost].Range * T / 1000f * (0.25f + 0.75f * Mathf.Sqrt(k));
                        if (glow) l.DrawArc(a + new Vector2(0, -2), r, 0, Mathf.Tau, 40, Pal.Of(School.Frost, 1) * new Color(1, 1, 1, 0.4f * fade), 2);
                        else l.DrawArc(a + new Vector2(0, -2), r, 0, Mathf.Tau, 40, Pal.Of(School.Frost, 2) with { A = 0.7f * fade }, 1);
                        break;
                    }
                case FxKind.Cone:
                    if (glow)
                    {
                        float ang = (b - a).Angle(), half = Mathf.Acos(Mathf.Sqrt(Content.ConeCosSqPct / 100f)), rr = Content.Schools[0].Range * T / 1000f;
                        l.DrawColoredPolygon(Enumerable.Range(0, 9).Select(i => a + Vector2.FromAngle(ang - half + i * half / 4) * rr).Prepend(a).ToArray(), Pal.Of(School.Flame, 1) * new Color(1, 1, 1, 0.25f * fade));
                    }
                    break;
                case FxKind.Splash or FxKind.Mire or FxKind.Pulse or FxKind.Collapse:
                    {
                        var col = f.Kind switch { FxKind.Splash => School.Tide, FxKind.Mire => School.Blight, FxKind.Pulse => School.Time, _ => School.Force };
                        float r = f.Arg * T / 1000f * (f.Kind == FxKind.Collapse ? 1 - k : 0.3f + 0.7f * k);
                        l.DrawArc(a, Math.Max(1, r), 0, Mathf.Tau, 40, (glow ? Pal.Of(col, 1) : Pal.Glow(col, 1.5f)) * new Color(1, 1, 1, fade), glow ? 3 : 1);
                        break;
                    }
                case FxKind.Spike:
                    if (!glow) IronSpike(l, b + new Vector2(0, 3), Mathf.Min(1, k * 5) * (k < 0.6f ? 1 : (1 - k) / 0.4f));
                    break;
                case FxKind.Ward:
                    if (glow) l.DrawArc(a + new Vector2(0, -6), 8 + 4 * k, 0, Mathf.Tau, 6, new Color(0.6f, 1, 1.6f, fade), 2);
                    break;
                case FxKind.React when (Reaction)f.Arg == Reaction.Echo:
                    if (glow) for (int i = 0; i < 2; i++) l.DrawArc(a + new Vector2(0, -5), 4 + 10 * Mathf.Max(0, k - i * 0.3f), 0, Mathf.Tau, 24, Pal.Of(School.Time, 2) * new Color(1, 1, 1, fade), 1);
                    break;
            }
        }
        foreach (var s in sparks)
        {
            if (s.Glow != glow) continue;
            float age = ((s.Real ? Clock : GameClock) - s.Born) / s.Life;
            var c = s.C0.Lerp(s.C1, age);
            if (s.Size > 1.5f) l.DrawTextureRect(puff, new Rect2(s.P - Vector2.One * s.Size * 2, Vector2.One * s.Size * 4), false, c);
            else l.DrawRect(new Rect2(s.P.Round(), Vector2.One), c);
        }
    }

    void Chain(Layer l, Vector2 a, Vector2 b, float alpha)
    {
        int n = Math.Max(2, (int)(a.DistanceTo(b) / 3));
        for (int i = 0; i <= n; i++)
            l.DrawRect(new Rect2(a.Lerp(b, i / (float)n).Round(), Vector2.One), (i % 2 == 0 ? Pal.Glow(School.Link, 1.3f) : Pal.Of(School.Link, 0)) * new Color(1, 1, 1, alpha));
    }

    void Well(Layer l, Well w)
    {
        var c = P(w.X, w.Y);
        float r = w.Radius * T / 1000f, k = w.Life / (float)w.Max;
        l.DrawCircle(c, 3 + 2 * k, new Color(0.05f, 0, 0.1f, 0.9f));
        l.DrawArc(c, 4 + 2 * k, 0, Mathf.Tau, 20, Pal.Glow(School.Force, 1.8f), 1);
        for (int i = 0; i < 18; i++)
        {
            float f = (Clock * 0.9f + i / 18f) % 1, ang = i * 2.39996f + Clock * 3 * (1 + f);
            var pt = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * r * (1 - f);
            l.DrawRect(new Rect2(pt.Round(), Vector2.One), Pal.Glow(School.Force, 1 + f) with { A = f });
        }
        l.DrawArc(c, r, 0, Mathf.Tau, 48, Pal.Of(School.Force, 2) with { A = 0.25f * k }, 1);
    }

    void Sigil(Layer l, Vector2 c, float k)
    {
        var gold = Pal.Of(School.Time, 2);
        float r = Content.SigilRadius * T / 1000f;
        l.DrawCircle(c, r, gold with { A = 0.06f + 0.06f * k });
        for (int i = 0; i < 12; i++) l.DrawRect(new Rect2((c + Vector2.FromAngle(i * Mathf.Tau / 12) * (r - 1)).Round(), Vector2.One), gold with { A = i < 12 * k ? 0.9f : 0.3f });
        l.DrawArc(c, 4, 0, Mathf.Tau, 12, gold with { A = 0.8f }, 1);
        l.DrawLine(c, (c + Vector2.FromAngle(-Mathf.Pi / 2 + Mathf.Tau * k) * 4).Round(), Pal.Glow(School.Time, 1.6f), 1);
    }

    static Vector2[] Zig(Vector2 a, Vector2 b, int n, int seed)
    {
        var normal = (b - a).Orthogonal().Normalized();
        n = Math.Max(n, (int)(a.DistanceTo(b) / 5));
        return Enumerable.Range(0, n + 1).Select(i => (a.Lerp(b, i / (float)n) + (i > 0 && i < n ? normal * (Noise.H01(i, seed, 3) - 0.5f) * 8 : Vector2.Zero)).Round()).ToArray();
    }

    readonly List<Vector2> placed = [];
    void PaintHud(Layer l)
    {
        placed.Clear();
        if (World == null) return;
        foreach (var e in World.Enemies)
        {
            var p = EnemyPos(e);
            var tex = Sprites.Of(e.Def)[0];
            float top = p.Y - tex.GetHeight() + 1 - (e.Flying ? 6 : 0);
            int bw = e.Def.Hp >= 1000 ? 18 : e.Def.Mass > 1 ? 12 : 9;
            if (e.Hp < e.Def.Hp)
            {
                var bar = new Rect2(Mathf.Round(p.X - bw / 2f), top - 3, bw, 2);
                l.DrawRect(bar.Grow(1), Pal.Ink);
                l.DrawRect(bar, new Color("3a1418"));
                l.DrawRect(bar with { Size = new Vector2(Mathf.Max(1, Mathf.Round(bw * e.Hp / (float)e.Def.Hp)), 2) }, new Color("e04848"));
                l.DrawRect(bar with { Size = new Vector2(Mathf.Max(1, Mathf.Round(bw * e.Hp / (float)e.Def.Hp)), 1) }, new Color("ff8080"));
            }
            // One badge per body, and none where another already sits: a crowd reads as a crowd, not a wall of icons.
            var at = new Vector2(Mathf.Round(p.X - 3.5f), top - (e.Hp < e.Def.Hp ? 11 : 8));
            if (Badges(e).FirstOrDefault(School.Flame) is var icon && Badges(e).Any() && !placed.Any(q => Math.Abs(q.X - at.X) < 11 && Math.Abs(q.Y - at.Y) < 9))
            {
                placed.Add(at);
                l.DrawTexture(badge[icon], at);
            }
        }
    }

    static IEnumerable<School> Badges(Enemy e)
    {
        if (e.Frozen > 0 || e.Chill > 0) yield return School.Frost;
        if (e.Burning > 0) yield return School.Flame;
        if (e.Soaked > 0 && !e.Def.Tidebearer) yield return School.Tide;
        if (e.Blighted > 0) yield return School.Blight;
        if (e.Dilated > 0) yield return School.Time;
        if (e.Bond != 0) yield return School.Link;
        if (e.Ironclad > 0) yield return School.Iron;
        if (e.Charged > 0) yield return School.Storm;
    }
}

public enum Tool { None, Wall, Conduit }
