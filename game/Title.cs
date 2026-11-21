using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

public partial class Title : Control
{
    public Action<string>? Pick;
    readonly List<Tile> menuItems = [], chapters = [];
    Tile backBtn = null!;
    Control ink = null!;
    Modal modal = null!;
    float clock;
    SplatScene sculpture = null!;
    bool turned, pickingLevels;

    float Left => Size.X * 0.069f;
    const float MenuWidth = 420, ChapterWidth = 540;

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
            var entry = new Tile { Click = () => Pick?.Invoke(id), Paint = c => Chapter(c, lv, index) };
            AddChild(entry);
            chapters.Add(entry);
        }
        backBtn = new Tile { Click = () => SetView(false), Paint = c => MenuRow(c, "BACK", null, false) };
        AddChild(backBtn);

        modal = new Modal();
        Tips.Open = term => Book.Open(modal, term);
        AddChild(modal);
        BuildMenu();
        Resized += Layout;
        SetView(false);
        Sfx.Music(true);
    }

    void BuildMenu()
    {
        foreach (var t in menuItems) { RemoveChild(t); t.QueueFree(); }
        menuItems.Clear();

        var ids = Level.All.ToArray();
        var nextId = ids.FirstOrDefault(id => !Save.D.Best.ContainsKey(id));
        bool anyCleared = Save.D.Best.Count > 0;
        var entries = new List<(string Label, string? Sub, bool Primary, Action Click)>();

        if (nextId != null)
        {
            var nextLv = Level.Load(nextId);
            int idx = Array.IndexOf(ids, nextId);
            entries.Add((anyCleared ? "CONTINUE" : "PLAY", anyCleared ? $"{Play.Roman(idx + 1)} · {nextLv.Name}" : null, true, () => Pick?.Invoke(nextId)));
            entries.Add(("LEVELS", null, false, () => SetView(true)));
        }
        else
        {
            entries.Add(("PLAY", "Select level", true, () => SetView(true)));
        }
        entries.Add(("GRIMOIRE", null, false, () => Book.Open(modal)));
        entries.Add(("SETTINGS", null, false, () => Ui.OpenSettings(modal, () => { BuildMenu(); SetView(false); })));
        entries.Add(("QUIT", null, false, () => GetTree().Quit()));

        foreach (var (label, sub, primary, click) in entries)
        {
            var tile = new Tile { Click = click, Paint = c => MenuRow(c, label, sub, primary) };
            AddChild(tile);
            MoveChild(tile, modal.GetIndex());
            menuItems.Add(tile);
        }
        Layout();
    }

    void SetView(bool levels)
    {
        pickingLevels = levels;
        foreach (var t in menuItems) t.Visible = !levels;
        foreach (var t in chapters) t.Visible = levels;
        backBtn.Visible = levels;
        Layout();
    }

    void Layout()
    {
        float y0 = Size.Y * 0.395f;
        for (int i = 0; i < menuItems.Count; i++)
        {
            menuItems[i].Position = new Vector2(Left, y0 + i * 64);
            menuItems[i].Size = new Vector2(MenuWidth, 54);
        }
        float cy0 = Size.Y * 0.43f;
        for (int i = 0; i < chapters.Count; i++)
        {
            chapters[i].Position = new Vector2(Left, cy0 + i * 66);
            chapters[i].Size = new Vector2(ChapterWidth, 58);
        }
        backBtn.Position = new Vector2(Left, cy0 + chapters.Count * 66 + 18);
        backBtn.Size = new Vector2(160, 48);
        ink.QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!modal.Visible && pickingLevels && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            SetView(false);
            GetViewport().SetInputAsHandled();
        }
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
        float fadeAt = Mathf.Max(s.X * 0.40f, Left + ChapterWidth);
        ink.DrawRect(new Rect2(0, 0, fadeAt, s.Y), night);
        Wash(new Rect2(fadeAt, 0, s.X * 0.20f, s.Y), night, night with { A = 0 });
        Wash(new Rect2(fadeAt, 0, s.X - fadeAt, s.Y * 0.29f), night with { A = 0.75f }, night with { A = 0 }, true);
        Wash(new Rect2(fadeAt, s.Y * 0.77f, s.X - fadeAt, s.Y * 0.23f), night with { A = 0 }, night with { A = 0.91f }, true);
        var edge = new Rect2(25, 24, s.X - 50, s.Y - 48);
        ink.DrawRect(edge, Ui.Gold with { A = 0.38f }, false, 1);
        foreach (var p in new[] { edge.Position, new Vector2(edge.End.X, edge.Position.Y), edge.End, new Vector2(edge.Position.X, edge.End.Y) })
            Ui.Star(ink, p, 5, Ui.Gold);

        float header = s.Y * 0.20f;
        Play.Sigil(ink, new Vector2(Left + 28, header - 29), 28, clock * 0.45f);
        ink.DrawString(Ui.Display, new Vector2(Left + 78, header - 22), "P R O J E C T", fontSize: 20, modulate: Ui.Gold);
        ink.DrawString(Ui.Display, new Vector2(Left - 5, header + 79), "Grimoire", fontSize: 103, modulate: Ui.Text);
        ink.DrawLine(new Vector2(Left, header + 112), new Vector2(Left + ChapterWidth, header + 112), Ui.GoldDim, 1);
        if (pickingLevels)
            ink.DrawString(Ui.Display, new Vector2(Left, s.Y * 0.43f - 18), "Act I    The Drowned Vale", fontSize: 19, modulate: Ui.GoldBright);
    }

    static void MenuRow(Tile tile, string label, string? sub, bool primary)
    {
        float h = tile.Hot, w = tile.Size.X, y = tile.Size.Y;
        var bg = primary ? new Color("152436").Lerp(new Color("243c52"), h) : new Color("0e1c29").Lerp(new Color("1e3344"), h);
        tile.DrawRect(new Rect2(Vector2.Zero, tile.Size), bg);
        tile.DrawRect(new Rect2(0, 0, primary ? 4 : 2, y), primary ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, h));
        tile.DrawRect(new Rect2(Vector2.Zero, tile.Size).Grow(-0.5f), (primary ? Ui.Gold : Ui.GoldDim).Lerp(Ui.GoldBright, h) with { A = 0.45f + 0.4f * h }, false, 1);
        tile.DrawString(Ui.Display, new Vector2(22, y * 0.5f + 7), label, HorizontalAlignment.Left, -1, primary ? 21 : 18, primary ? Ui.GoldBright : Ui.Text.Lerp(Ui.GoldBright, h));
        if (sub != null)
            tile.DrawString(Ui.Body, new Vector2(0, y * 0.5f + 6), sub, HorizontalAlignment.Right, w - 36, 16, Ui.TextDim.Lerp(Ui.Text, h));
        if (primary || sub != null)
        {
            float x = w - 20;
            tile.DrawPolyline([new(x - 3, y * 0.5f - 5), new(x + 2, y * 0.5f), new(x - 3, y * 0.5f + 5)], Ui.Gold.Lerp(Ui.GoldBright, h), 1.4f, true);
        }
    }

    static void Chapter(Tile tile, Level lv, int index)
    {
        bool cleared = Save.D.Best.TryGetValue(lv.Id, out var best);
        bool next = !cleared && Level.All.FirstOrDefault(id => !Save.D.Best.ContainsKey(id)) == lv.Id;
        float h = tile.Hot, w = tile.Size.X, y = tile.Size.Y;
        tile.DrawRect(new Rect2(Vector2.Zero, tile.Size), new Color("0e1c29").Lerp(new Color("203746"), h));
        tile.DrawRect(new Rect2(0, 0, next ? 4 : 2, y), next ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, h));
        tile.DrawLine(new Vector2(58, 12), new Vector2(58, y - 12), Ui.GoldDim with { A = 0.8f });
        tile.DrawString(Ui.Display, new Vector2(2, y * 0.5f + 7), Play.Roman(index + 1), HorizontalAlignment.Center, 56, 20, Ui.GoldBright);
        tile.DrawString(Ui.Display, new Vector2(74, y * 0.5f + 7), lv.Name, fontSize: 20, modulate: Ui.Text);
        string stat = cleared ? $"Cleared · {best!.Gold}g" : $"{lv.Waves.Length} waves";
        tile.DrawString(Ui.Body, new Vector2(w - 262, y * 0.5f + 6), stat, HorizontalAlignment.Right, 225, 16, cleared ? Ui.Good : next ? Ui.GoldBright : Ui.TextDim);
        var x = w - 23;
        tile.DrawPolyline([new(x - 3, y * 0.5f - 5), new(x + 2, y * 0.5f), new(x - 3, y * 0.5f + 5)], Ui.Gold.Lerp(Ui.GoldBright, h), 1.4f, true);
    }
}
