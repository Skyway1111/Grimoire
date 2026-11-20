using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// Draws a level, the board being edited, and (while a wave runs) the live world. Pure view: never mutates the sim.
public partial class BoardView : Node2D
{
    public const int Px = 56;
    public static readonly Color[] SchoolColor = [new("ff7a2f"), new("3fa9f5"), new("ffe14d"), new("aef0ff")];

    public Level Level = null!;
    public Board Board = new();
    public World? World;
    public float Alpha, Speed = 1;
    public int Hover = -1;
    public event Action<int, MouseButton>? Clicked;

    readonly List<(Fx Fx, float Age)> fxs = [];
    static readonly Font Font = ThemeDB.FallbackFont;

    public void Absorb(List<Fx> fresh)
    {
        foreach (var f in fresh)
        {
            // One floating label per reaction per spot is plenty.
            if (f.Kind == FxKind.React && fxs.Any(o => o.Fx.Kind == FxKind.React && o.Fx.Arg == f.Arg && o.Age < 0.4f
                && Math.Abs(o.Fx.X0 - f.X0) + Math.Abs(o.Fx.Y0 - f.Y0) < 1200)) continue;
            fxs.Add((f, 0));
        }
    }

    public void ClearFx() => fxs.Clear();

    static float Life(FxKind k) => k switch
    {
        FxKind.Lob => Content.LobTicks / (float)Content.Tps,
        FxKind.React or FxKind.Leak => 0.8f,
        FxKind.Nova or FxKind.Splash or FxKind.Death => 0.3f,
        _ => 0.15f,
    };

    public override void _Process(double dt)
    {
        for (int i = fxs.Count - 1; i >= 0; i--)
        {
            var (f, age) = fxs[i];
            age += (float)dt * Speed;
            if (age > Life(f.Kind)) fxs.RemoveAt(i); else fxs[i] = (f, age);
        }
        var m = GetLocalMousePosition();
        int x = (int)Mathf.Floor(m.X / Px), y = (int)Mathf.Floor(m.Y / Px);
        Hover = x >= 0 && y >= 0 && x < Level.W && y < Level.H ? y * Level.W + x : -1;
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } mb && Hover >= 0) Clicked?.Invoke(Hover, mb.ButtonIndex);
    }

    static Vector2 P(int x, int y) => new(x * Px / (float)Content.Tile, y * Px / (float)Content.Tile);
    Rect2 R(int t, float inset = 0) => new(t % Level.W * Px + inset, t / Level.W * Px + inset, Px - 2 * inset, Px - 2 * inset);
    Vector2 C(int t) => R(t).GetCenter();

    public override void _Draw()
    {
        var board = World?.Board ?? Board;
        for (int t = 0; t < Level.Map.Length; t++)
        {
            DrawRect(R(t), Level.Map[t] switch
            {
                Terrain.Rock => new Color("15171d"), Terrain.Pad => new Color("2e2840"), Terrain.Spawn => new Color("4a2a2a"),
                Terrain.Goal => new Color("24452f"), _ => new Color("2c303a"),
            });
            if (Level.Map[t] != Terrain.Rock) DrawRect(R(t), new Color(0, 0, 0, 0.25f), false, 1);
            if (Level.Map[t] == Terrain.Pad) DrawArc(C(t), Px * 0.4f, 0, Mathf.Tau, 24, new Color("6a5a9a"), 1.5f);
            if (Level.Map[t] == Terrain.Spring) DrawString(Font, C(t) + new Vector2(-Px / 2, Px * 0.42f), "spring", HorizontalAlignment.Center, Px, 10, new Color(1, 1, 1, 0.35f));
            if (World is { } w)
            {
                var surf = w.Surf[t] switch
                {
                    Surface.Wet => new Color(0.25f, 0.6f, 1, 0.45f), Surface.Ice => new Color(0.82f, 0.95f, 1, 0.75f),
                    Surface.Ember => new Color(1, 0.45f, 0.1f, 0.55f), _ => Colors.Transparent,
                };
                if (surf.A > 0) DrawRect(R(t, 3), surf);
                if (w.Steam[t] > 0) DrawCircle(C(t), Px * 0.62f, new Color(1, 1, 1, 0.3f * Math.Min(1, w.Steam[t] / 20f)));
            }
            else if (Level.Map[t] == Terrain.Spring) DrawRect(R(t, 3), new Color(0.25f, 0.6f, 1, 0.45f));
            if (board.Walls.Contains(t)) { DrawRect(R(t, 4), new Color("6b6f7a")); DrawRect(R(t, 4), new Color("9aa0ad"), false, 2); }
            if (board.Conduits.Contains(t))
            {
                var c = C(t);
                DrawLine(c - new Vector2(Px / 2f, 0), c + new Vector2(Px / 2f, 0), new Color("c87533"), 4);
                DrawLine(c - new Vector2(0, Px / 2f), c + new Vector2(0, Px / 2f), new Color("c87533"), 4);
            }
        }

        foreach (var (t, s) in board.Pedestals) DrawPedestal(C(t), s);
        if (Hover >= 0 && board.Pedestals.TryGetValue(Hover, out var hs))
            DrawArc(C(Hover), hs.Carrier.Def().Range * Px / (float)Content.Tile, 0, Mathf.Tau, 64, SchoolColor[(int)hs.Carrier] with { A = 0.6f }, 2);
        if (Hover >= 0) DrawRect(R(Hover), new Color(1, 1, 1, 0.5f), false, 2);

        if (World is { } world) foreach (var e in world.Enemies) DrawEnemy(e);
        foreach (var (f, age) in fxs) DrawFx(f, age / Life(f.Kind));
    }

    void DrawPedestal(Vector2 c, Socket s)
    {
        float r = Px * 0.32f;
        var a = SchoolColor[(int)s.Carrier];
        DrawCircle(c, r, a);
        if (s.Hybrid)
        {
            var b = SchoolColor[(int)s.Infusion!.Value];
            DrawColoredPolygon(Enumerable.Range(0, 13).Select(i => c + Vector2.FromAngle(-Mathf.Pi / 2 + i * Mathf.Pi / 12) * r).ToArray(), b);
        }
        if (s.Resonant) DrawArc(c, r + 5, 0, Mathf.Tau, 32, a, 3);
        DrawArc(c, r, 0, Mathf.Tau, 32, new Color(0, 0, 0, 0.6f), 2);
        string label = s.Resonant ? s.Carrier.Def().Mastery[..2] : s.Hybrid ? $"{s.Carrier.ToString()[0]}{s.Infusion.ToString()![0]}" : s.Carrier.ToString()[..2];
        DrawString(Font, c + new Vector2(-r, 5), label, HorizontalAlignment.Center, 2 * r, 14, Colors.Black);
    }

    void DrawEnemy(Enemy e)
    {
        var p = P(e.PX, e.PY).Lerp(P(e.X, e.Y), Alpha);
        float r = Px * (e.Def.Mass > 1 ? 0.3f : 0.17f);
        DrawCircle(p, r, e.Def.Armor > 0 ? new Color("9a8f80") : new Color("d8d8d8"));
        if (e.Def.Armor > 0) DrawArc(p, r, 0, Mathf.Tau, 24, new Color("5a524a"), 3);
        if (e.Soaked > 0) DrawArc(p, r + 2, 0, Mathf.Tau, 24, SchoolColor[1], 2);
        if (e.Burning > 0) DrawArc(p, r + 4, 0, Mathf.Tau, 24, SchoolColor[0] with { A = 0.6f + 0.4f * GD.Randf() }, 3);
        if (e.Charged > 0) for (int i = 0; i < 3; i++) DrawCircle(p + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * (r + 3), 2, SchoolColor[2]);
        if (e.Chill > 0) DrawArc(p, r + 6, 0, Mathf.Tau * e.Chill / Content.ChillToFreeze, 24, SchoolColor[3], 2);
        if (e.Frozen > 0) DrawRect(new Rect2(p - Vector2.One * (r + 3), Vector2.One * (2 * r + 6)), SchoolColor[3] with { A = 0.7f });
        if (e.Hp < e.Def.Hp)
        {
            var bar = new Rect2(p + new Vector2(-r, -r - 7), new Vector2(2 * r, 3));
            DrawRect(bar, new Color(0, 0, 0, 0.6f));
            DrawRect(bar with { Size = new Vector2(2 * r * e.Hp / e.Def.Hp, 3) }, new Color("e04848"));
        }
    }

    void DrawFx(Fx f, float k)
    {
        Vector2 a = P(f.X0, f.Y0), b = P(f.X1, f.Y1);
        var col = f.Kind is FxKind.Bolt or FxKind.Cone or FxKind.Nova or FxKind.Lob ? SchoolColor[f.Arg] : Colors.White;
        float fade = 1 - k;
        switch (f.Kind)
        {
            case FxKind.Bolt: DrawPolyline(Zigzag(a, b, 4), col with { A = fade }, 3); break;
            case FxKind.Arc: DrawPolyline(Zigzag(a, b, 3), SchoolColor[2] with { A = fade }, 2); break;
            case FxKind.Cone:
                float ang = (b - a).Angle(), half = Mathf.Acos(Mathf.Sqrt(Content.ConeCosSqPct / 100f)), rr = School.Flame.Def().Range * Px / (float)Content.Tile;
                DrawColoredPolygon(Enumerable.Range(0, 9).Select(i => a + Vector2.FromAngle(ang - half + i * half / 4) * rr).Prepend(a).ToArray(), col with { A = 0.35f * fade });
                break;
            case FxKind.Nova: DrawArc(a, School.Frost.Def().Range * Px / (float)Content.Tile * (0.3f + 0.7f * k), 0, Mathf.Tau, 48, col with { A = fade }, 4); break;
            case FxKind.Lob: DrawCircle(a.Lerp(b, k) + new Vector2(0, -Mathf.Sin(k * Mathf.Pi) * Px * 1.2f), 6, col); break;
            case FxKind.Splash: DrawArc(a, Px * (f.Arg + 0.5f) * (0.5f + 0.5f * k), 0, Mathf.Tau, 32, SchoolColor[1] with { A = fade }, 3); break;
            case FxKind.Death: DrawCircle(a, Px * 0.25f * (1 + k), new Color(1, 1, 1, 0.5f * fade)); break;
            case FxKind.Leak: DrawCircle(a, Px * 0.5f * (1 + k), new Color(1, 0.2f, 0.2f, 0.6f * fade)); break;
            case FxKind.React:
                DrawString(Font, a + new Vector2(-60, -10 - 24 * k), ((Reaction)f.Arg).ToString(), HorizontalAlignment.Center, 120, 15, new Color(1, 1, 1, fade));
                break;
        }
    }

    static Vector2[] Zigzag(Vector2 a, Vector2 b, int n)
    {
        var normal = (b - a).Orthogonal().Normalized();
        return Enumerable.Range(0, n + 1).Select(i => a.Lerp(b, i / (float)n) + (i > 0 && i < n ? normal * (GD.Randf() - 0.5f) * 10 : Vector2.Zero)).ToArray();
    }
}
