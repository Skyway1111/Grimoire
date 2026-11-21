using System;
using System.Linq;
using Godot;
using Grimoire;

public partial class Title : Control
{
    public Action<string>? Pick;
    readonly System.Collections.Generic.List<Tile> chapters = [];
    Control ink = null!;
    Button grimoire = null!, quit = null!;
    float clock;
    SplatScene sculpture = null!;
    bool turned;
    float Left => Size.X * 0.069f;
    const float MenuWidth = 556;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;
        SplatScene.Mount(this, sculpture = SplatScene.Reliquary());
        GuiInput += e =>
        {
            if (e is InputEventMouseMotion m && (m.ButtonMask & (MouseButtonMask.Left | MouseButtonMask.Right | MouseButtonMask.Middle)) != 0)
            {
                sculpture.Orbit(m.Relative);
                turned = true;
                AcceptEvent();
            }
        };

        ink = new Control { MouseFilter = MouseFilterEnum.Ignore };
        ink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ink.Draw += Front;
        AddChild(ink);
        foreach (var id in Level.All)
        {
            int index = chapters.Count;
            var lv = Level.Load(id);
            var entry = new Tile {
                Click = () => Pick?.Invoke(id), Paint = c => Chapter(c, lv, index),
                TooltipText = lv.Hint ?? lv.Name
            };
            AddChild(entry);
            chapters.Add(entry);
        }
        var modal = new Modal();
        grimoire = Ui.Button("Open Grimoire", () => Book.Open(modal), 17);
        Tips.Open = term => Book.Open(modal, term);
        quit = Ui.Button("Quit", () => GetTree().Quit(), 17);
        grimoire.FocusMode = quit.FocusMode = FocusModeEnum.All;
        AddChild(grimoire);
        AddChild(quit);
        AddChild(modal);
        Resized += Layout;
        Layout();
        Sfx.Music(true);
    }

    void Layout()
    {
        for (int i = 0; i < chapters.Count; i++)
        {
            chapters[i].Position = new Vector2(Left, Size.Y * 0.475f + i * 66);
            chapters[i].Size = new Vector2(MenuWidth, 60);
        }
        float footer = Size.Y * 0.475f + chapters.Count * 66 + 24;
        grimoire.Position = new Vector2(Left, footer);
        quit.Position = new Vector2(Left + 218, footer);
        grimoire.Size = new Vector2(204, 49);
        quit.Size = new Vector2(102, 49);
        ink.QueueRedraw();
    }

    public override void _Process(double dt)
    {
        clock += (float)dt;
        if (!turned) sculpture.Orbit(new Vector2((float)dt * 2.1f * Mathf.Cos(clock * 0.065f), 0));
        ink.QueueRedraw();
    }

    void Wash(Rect2 r, Color a, Color b, bool vertical = false)
    {
        ink.DrawPolygon([r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y)],
            vertical ? [a, a, b, b] : [a, b, b, a]);
    }

    void Front()
    {
        var s = Size;
        var night = new Color("07101a");
        float fadeAt = Mathf.Max(s.X * 0.40f, Left + MenuWidth);
        ink.DrawRect(new Rect2(0, 0, fadeAt, s.Y), night);
        Wash(new Rect2(fadeAt, 0, s.X * 0.20f, s.Y), night, night with { A = 0 });
        Wash(new Rect2(fadeAt, 0, s.X - fadeAt, s.Y * 0.29f), night with { A = 0.75f }, night with { A = 0 }, true);
        Wash(new Rect2(fadeAt, s.Y * 0.77f, s.X - fadeAt, s.Y * 0.23f), night with { A = 0 }, night with { A = 0.91f }, true);
        var edge = new Rect2(25, 24, s.X - 50, s.Y - 48);
        ink.DrawRect(edge, Ui.Gold with { A = 0.38f }, false, 1);
        foreach (var p in new[] { edge.Position, new Vector2(edge.End.X, edge.Position.Y), edge.End, new Vector2(edge.Position.X, edge.End.Y) })
            Ui.Star(ink, p, 5, Ui.Gold);

        float header = s.Y * 0.18f;
        Play.Sigil(ink, new Vector2(Left + 28, header - 29), 28, clock * 0.45f);
        ink.DrawString(Ui.Display, new Vector2(Left + 78, header - 22), "P R O J E C T", fontSize: 20, modulate: Ui.Gold);
        ink.DrawString(Ui.Display, new Vector2(Left - 5, header + 79), "Grimoire", fontSize: 103, modulate: Ui.Text);
        ink.DrawLine(new Vector2(Left, header + 109), new Vector2(Left + MenuWidth, header + 109), Ui.GoldDim, 1);
        ink.DrawString(Ui.Flavor, new Vector2(Left, header + 151), "Combine spells. Hold the causeway.", fontSize: 34, modulate: Ui.Text);
        ink.DrawString(Ui.Display, new Vector2(Left, s.Y * 0.475f - 16), "Act I    The Drowned Vale", fontSize: 19, modulate: Ui.GoldBright);

    }

    static void Chapter(Tile tile, Level lv, int index)
    {
        // The first level not yet held is where to go next.
        bool cleared = Save.D.Best.TryGetValue(lv.Id, out var best), next = !cleared && Level.All.FirstOrDefault(id => !Save.D.Best.ContainsKey(id)) == lv.Id;
        float h = tile.Hot, w = tile.Size.X;
        tile.DrawRect(new Rect2(Vector2.Zero, tile.Size), new Color("0e1c29").Lerp(new Color("203746"), h));
        tile.DrawRect(new Rect2(0, 0, next ? 4 : 2, tile.Size.Y), next ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, h));
        tile.DrawLine(new Vector2(58, 12), new Vector2(58, tile.Size.Y - 12), Ui.GoldDim with { A = 0.8f });
        tile.DrawString(Ui.Display, new Vector2(2, 37), Play.Roman(index + 1), HorizontalAlignment.Center, 56, 20, Ui.GoldBright);
        tile.DrawString(Ui.Display, new Vector2(74, 37), lv.Name, fontSize: 20, modulate: Ui.Text);
        string stat = cleared ? $"Held · {best!.Gold} gold" : next ? "Begin here" : $"{lv.Waves.Length} waves";
        tile.DrawString(Ui.Body, new Vector2(w - 262, 36), stat, HorizontalAlignment.Right, 225, 17, cleared ? Ui.Good : next ? Ui.GoldBright : Ui.TextDim);
        var x = w - 23;
        tile.DrawPolyline([new(x - 3, 25), new(x + 2, 30), new(x - 3, 35)], Ui.Gold.Lerp(Ui.GoldBright, h), 1.4f, true);
    }
}
