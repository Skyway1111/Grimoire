using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// Title and level select, over a living view of the causeway.
public partial class Title : Control
{
    public Action<string>? Pick;
    WorldView view = null!;
    SubViewportContainer holder = null!;
    Control front = null!;
    readonly System.Collections.Generic.List<Tile> cards = [];
    float clock;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        holder = new SubViewportContainer { Stretch = true, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(holder);
        var vp = new SubViewport { Snap2DTransformsToPixel = true, Snap2DVerticesToPixel = true, CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, UseHdr2D = true, OwnWorld3D = true };
        holder.AddChild(vp);
        vp.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Canvas, GlowEnabled = true, GlowIntensity = 0.8f, GlowHdrThreshold = 1.0f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive } });
        view = new WorldView();
        vp.AddChild(view);
        view.Load(Level.Load("1-4"));
        var demo = new Board();
        foreach (var (xy, s) in new[] { ((6, 2), "Tide+Storm"), ((16, 3), "Flame+Flame"), ((8, 5), "Iron"), ((15, 6), "Force"), ((6, 7), "Link"), ((13, 7), "Time"), ((6, 9), "Astral"), ((14, 9), "Frost"), ((11, 11), "Blight"), ((16, 11), "Storm") })
            demo.Pedestals[xy.Item2 * 22 + xy.Item1] = Socket.Parse(s);
        view.Board = demo;

        front = new Control { MouseFilter = MouseFilterEnum.Ignore };
        front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        front.Draw += DrawFront;
        AddChild(front);
        foreach (var id in Level.All)
        {
            var lv = Level.Load(id);
            var t = new Tile { Click = () => Pick?.Invoke(id) };
            t.Paint = c => Card(c, lv);
            AddChild(t);
            cards.Add(t);
        }
        var modal = new Modal();
        var book = Ui.Button("THE GRIMOIRE", () => modal.Open("grimoire", 1500, 900, global::Book.Build), 18);
        var quit = Ui.Button("QUIT", () => GetTree().Quit(), 18);
        book.Name = "book"; quit.Name = "quit";
        AddChild(book); AddChild(quit); AddChild(modal);
        Resized += Layout;
        Layout();
        Sfx.Music(true);
    }

    void Layout()
    {
        var s = Size;
        int art = 22 * WorldView.T, artH = 13 * WorldView.T, k = (int)Math.Ceiling(Math.Max(s.X / art, s.Y / artH));
        holder.StretchShrink = k;
        holder.Size = new Vector2(art, artH) * k;
        holder.Position = ((s - holder.Size) / 2).Floor();
        float cw = 330, gap = 26, x0 = s.X / 2 - (cards.Count * cw + (cards.Count - 1) * gap) / 2;
        for (int i = 0; i < cards.Count; i++) { cards[i].Position = new Vector2(x0 + i * (cw + gap), s.Y * 0.56f); cards[i].Size = new Vector2(cw, 230); }
        var book = GetNode<Button>("book"); var quit = GetNode<Button>("quit");
        book.Size = new Vector2(240, 50); quit.Size = new Vector2(140, 50);
        book.Position = new Vector2(s.X / 2 - 200, s.Y * 0.56f + 270); quit.Position = new Vector2(s.X / 2 + 60, s.Y * 0.56f + 270);
    }

    public override void _Process(double dt) { clock += (float)dt; front.QueueRedraw(); }

    void DrawFront()
    {
        var s = Size;
        front.DrawRect(new Rect2(Vector2.Zero, s), new Color(0.02f, 0.03f, 0.06f, 0.55f));
        for (int i = 0; i < 12; i++) front.DrawRect(new Rect2(0, s.Y - (i + 1) * 30, s.X, 30), new Color(0.02f, 0.03f, 0.06f, 0.05f * (12 - i)));
        var c = new Vector2(s.X / 2, s.Y * 0.2f);
        Ui.Halo(front, c, 260, new Color(0.9f, 0.7f, 0.3f, 0.08f));
        Play.Sigil(front, c, 52, clock * 4);
        front.DrawString(Ui.Cinzel, new Vector2(0, c.Y + 102), "P R O J E C T", HorizontalAlignment.Center, s.X, 22, Ui.TextDim);
        front.DrawString(Ui.CinzelBold, new Vector2(0, c.Y + 190), "GRIMOIRE", HorizontalAlignment.Center, s.X, 104, Ui.Text);
        Ui.Rule(front, new Vector2(s.X / 2 - 320, c.Y + 222), new Vector2(s.X / 2 + 320, c.Y + 222), Ui.Gold);
        front.DrawString(Ui.Italic, new Vector2(0, c.Y + 262), "Ten schools of magic. Fifteen laws between them. Learn them, and hold the causeway.", HorizontalAlignment.Center, s.X, 26, Ui.TextDim);
        front.DrawString(Ui.Cinzel, new Vector2(0, s.Y * 0.56f - 22), "ACT I  ·  THE DROWNED VALE", HorizontalAlignment.Center, s.X, 18, Ui.Gold);
    }

    static readonly string[] Numerals = ["I", "II", "III", "IV", "V", "VI"];

    void Card(Tile c, Level lv)
    {
        int i = cards.IndexOf(c);
        var r = new Rect2(Vector2.Zero, c.Size);
        c.DrawRect(r, new Color(0.05f, 0.075f, 0.13f, 0.92f).Lerp(new Color(0.09f, 0.13f, 0.22f, 0.95f), c.Hot));
        c.DrawRect(r.Grow(-0.5f), Ui.GoldDim.Lerp(Ui.GoldBright, c.Hot), false, 1);
        c.DrawRect(r.Grow(-4.5f), Ui.GoldDim with { A = 0.35f }, false, 1);
        Ui.Halo(c, new Vector2(c.Size.X / 2, 54), 70, new Color(0.9f, 0.7f, 0.3f, 0.1f * c.Hot));
        c.DrawString(Ui.CinzelBold, new Vector2(0, 66), Numerals[Math.Min(i, 5)], HorizontalAlignment.Center, c.Size.X, 44, Ui.Gold.Lerp(Ui.GoldBright, c.Hot));
        c.DrawString(Ui.CinzelBold, new Vector2(0, 112), lv.Name.ToUpperInvariant(), HorizontalAlignment.Center, c.Size.X, 21, Ui.Text);
        Ui.Rule(c, new Vector2(40, 132), new Vector2(c.Size.X - 40, 132), Ui.GoldDim);
        c.DrawString(Ui.Italic, new Vector2(0, 164), $"{lv.Waves.Length} waves · {lv.Gold} gold · {lv.Lives} lives", HorizontalAlignment.Center, c.Size.X, 20, Ui.TextDim);
        var best = Save.D.Best.GetValueOrDefault(lv.Id);
        string line = best == null ? "Unconquered" : $"Best: {best.Gold}g · {Content.Sec(best.Ticks)} · {best.Footprint} tiles";
        c.DrawString(Ui.Cinzel, new Vector2(0, 200), line.ToUpperInvariant(), HorizontalAlignment.Center, c.Size.X, 13, best == null ? Ui.Muted : Ui.Good);
    }
}
