using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Grimoire;

/// One level: prep → run → (retry | next wave). Owns the HUD around the map. All rules live in the sim.
public partial class Play : Control
{
    public Action? Exit;
    public Action<string>? Next;

    Level level = null!;
    Board board = new();
    Solution solution = new();
    readonly List<WaveResult> results = [];
    World? world;
    int wave, speed = 1, selected = -1;
    MouseButton dragButton;
    Vector2 dragStart;
    bool dragged;
    bool paused, done;
    double acc;
    Spell? brush;
    Tool tool;
    Solution? replay;

    WorldView view = null!;
    Control map = null!, overlay = null!, top = null!, bottom = null!;
    Modal modal = null!;
    Frame mapFrame = null!, inspector = null!;
    ScrollContainer insScroll = null!;
    VBoxContainer insBody = null!;
    readonly List<Tile> cards = [];
    readonly List<(string Text, float Born, Color Col)> toasts = [];
    (string Big, string Small, float Born) banner;
    string inspectorKey = "";
    Vector2 mapOrigin;
    float clock;

    public int Lives => level.Lives - results.Take(wave).Sum(r => r.Stats.LivesLost) - (world?.Stats.LivesLost ?? 0);
    int Budget => level.Budget(Math.Min(wave, level.Waves.Length - 1));
    int Gold => Budget - board.Cost;
    bool Prep => world == null && !done;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.Theme;

        map = new Control { MouseFilter = MouseFilterEnum.Stop };
        map.GuiInput += MapInput;
        map.MouseExited += () => view.Hover = -1;
        mapFrame = new Frame { Fill = new Color("070b12"), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(mapFrame);
        AddChild(map);
        map.ClipContents = true;
        SplatScene.Mount(map, view = new WorldView { Name = "WorldView" });
        overlay = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
        overlay.Draw += DrawOverlay;
        map.AddChild(overlay);

        top = new Control { MouseFilter = MouseFilterEnum.Ignore };
        top.Draw += DrawTop;
        AddChild(top);
        bottom = new Control { MouseFilter = MouseFilterEnum.Ignore };
        bottom.Draw += DrawBottom;
        AddChild(bottom);
        inspector = new Frame();
        AddChild(inspector);
        insScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        inspector.AddChild(insScroll);
        insBody = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        insBody.AddThemeConstantOverride("separation", 8);
        insScroll.AddChild(insBody);
        Tips.Open = term => { if (modalKind is "" or "grimoire") Book.Open(modal, term); };
        BuildTopButtons();
        BuildCards();
        modal = new Modal();
        AddChild(modal);
        Resized += Layout;
    }

    public void Start(string id, Solution? replaySolution = null)
    {
        level = Level.Load(id);
        view.Load(level);
        board = new Board(); solution = new Solution(); results.Clear();
        wave = 0; world = null; done = false; selected = -1; brush = null; tool = Tool.None; paused = false;
        lastResult = null; acc = 0; view.Hover = -1;
        replay = replaySolution;
        if (replay != null) { board = replay.For(0).Clone(); BeginOrRetry(); }
        banner = (level.Name.ToUpperInvariant(), Chapter, clock);
        for (int i = 0; i < cards.Count; i++) cards[i].Visible = level.Schools.Contains((School)i);
        wallBtn.Visible = level.Walls;
        CloseFan();
        CloseModal();
        Layout();
    }

    string Chapter => Level.Place(level.Id) is { } p ? $"Act {Content.Roman(p.Act)} · Level {p.Stage}" : level.Name;

    // ---------- layout ----------

    const int TopH = 72, BottomH = 132, InsW = 404, Pad = 12, InsBodyW = InsW - 52;

    void Layout()
    {
        if (level == null) return;
        var s = Size;
        top.Position = Vector2.Zero; top.Size = new Vector2(s.X, TopH);
        bottom.Position = new Vector2(0, s.Y - BottomH); bottom.Size = new Vector2(s.X, BottomH);
        inspector.Position = new Vector2(s.X - InsW - Pad, TopH + Pad);
        inspector.Size = new Vector2(InsW, s.Y - TopH - BottomH - 2 * Pad);
        insScroll.Position = new Vector2(22, 20);
        insScroll.Size = inspector.Size - new Vector2(30, 40);
        var area = new Rect2(Pad, TopH + Pad, s.X - InsW - 3 * Pad, s.Y - TopH - BottomH - 2 * Pad);
        var size = (area.Size - Vector2.One * 12).Floor();
        mapOrigin = area.Position + Vector2.One * 6;
        map.Position = mapOrigin; map.Size = size;
        overlay.Size = size;
        mapFrame.Position = mapOrigin - Vector2.One * 8; mapFrame.Size = size + Vector2.One * 16;
        LayoutTopButtons();
        LayoutCards();
        inspectorKey = "";
    }

    // ---------- top bar ----------

    Tile beginBtn = null!, pauseBtn = null!, speedBtn = null!, bookBtn = null!, menuBtn = null!;

    void BuildTopButtons()
    {
        Tile T(Action click, Action<Tile> paint) { var t = new Tile { Click = click, Paint = paint }; top.AddChild(t); return t; }
        beginBtn = T(BeginOrRetry, t => FramedButton(t, world != null ? "RETRY WAVE" : done ? "REPLAY" : "BEGIN WAVE", world != null ? Glyph.Retry : Glyph.Play, true, Prep && board.Pedestals.Count > 0));
        pauseBtn = T(() => { paused = !paused; }, t => FramedButton(t, null, paused ? Glyph.Play : Glyph.Pause, false));
        speedBtn = T(() => speed = speed == 4 ? 1 : speed * 2, t => FramedButton(t, $"{speed}×", Glyph.Fast, false));
        bookBtn = T(OpenGrimoire, t => FramedButton(t, null, Glyph.Book, false));
        menuBtn = T(OpenMenu, t => FramedButton(t, null, Glyph.Menu, false));
        beginBtn.TooltipText = "Start / Retry Wave (Space)"; pauseBtn.TooltipText = "Pause (P)"; speedBtn.TooltipText = "Speed (F)"; bookBtn.TooltipText = "Grimoire (G)"; menuBtn.TooltipText = "Menu (Esc)";
    }

    void LayoutTopButtons()
    {
        float x = Size.X - Pad, y = 15;
        foreach (var (t, w) in new[] { (menuBtn, 46f), (bookBtn, 46f), (speedBtn, 80f), (pauseBtn, 46f), (beginBtn, 196f) })
        {
            x -= w; t.Position = new Vector2(x, y); t.Size = new Vector2(w, 46); x -= 10;
        }
    }

    enum Glyph { Play, Pause, Fast, Retry, Book, Menu }

    /// primary: the one thing to press next, filled gold and breathing.
    void FramedButton(Tile t, string? text, Glyph g, bool wide, bool primary = false)
    {
        var r = new Rect2(Vector2.Zero, t.Size);
        float breathe = 0.5f + 0.5f * Mathf.Sin(clock * 3);
        t.DrawRect(r, primary ? Ui.Gold.Lerp(Ui.GoldBright, Mathf.Max(t.Hot, 0.35f * breathe)) : new Color("0f1729").Lerp(new Color("1c2944"), t.Hot));
        t.DrawRect(r.Grow(-0.5f), primary ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, t.Hot), false, 1);
        if (primary) t.DrawRect(r.Grow(2 + 2 * breathe), Ui.GoldBright with { A = 0.35f * (1 - breathe) }, false, 1);
        var col = primary ? Ui.Bg : Ui.Text.Lerp(Ui.GoldBright, t.Hot);
        float cx = text == null ? t.Size.X / 2 : wide ? 26 : 22, cy = t.Size.Y / 2;
        switch (g)
        {
            case Glyph.Play: t.DrawColoredPolygon([new(cx - 6, cy - 8), new(cx + 8, cy), new(cx - 6, cy + 8)], col); break;
            case Glyph.Pause: t.DrawRect(new Rect2(cx - 7, cy - 8, 5, 16), col); t.DrawRect(new Rect2(cx + 2, cy - 8, 5, 16), col); break;
            case Glyph.Fast:
                t.DrawColoredPolygon([new(cx - 10, cy - 8), new(cx, cy), new(cx - 10, cy + 8)], col);
                t.DrawColoredPolygon([new(cx, cy - 8), new(cx + 10, cy), new(cx, cy + 8)], col); break;
            case Glyph.Retry:
                t.DrawArc(new Vector2(cx, cy), 8, -2.4f, 2.2f, 20, col, 2.5f, true);
                t.DrawColoredPolygon([new(cx - 9, cy - 11), new(cx - 2, cy - 6), new(cx - 10, cy - 2)], col); break;
            case Glyph.Book:
                t.DrawRect(new Rect2(cx - 11, cy - 8, 10, 16), col, false, 2); t.DrawRect(new Rect2(cx + 1, cy - 8, 10, 16), col, false, 2);
                Ui.Star(t, new Vector2(cx, cy), 3, Ui.GoldBright); break;
            case Glyph.Menu: for (int i = -1; i <= 1; i++) t.DrawRect(new Rect2(cx - 9, cy + i * 6 - 1, 18, 2.5f), col); break;
        }
        if (text != null) t.DrawString(Ui.Display, new Vector2(wide ? 46 : 40, cy + 7), text, HorizontalAlignment.Left, -1, wide ? 17 : 19, col);
    }

    void DrawTop()
    {
        var c = top;
        float w = c.Size.X;
        c.DrawRect(new Rect2(0, 0, w, TopH), new Color("0b111e"));
        c.DrawLine(new Vector2(0, TopH - 1), new Vector2(w, TopH - 1), Ui.GoldDim, 1);
        c.DrawLine(new Vector2(0, TopH - 4), new Vector2(w, TopH - 4), Ui.GoldDim with { A = 0.3f }, 1);
        if (world is { Total: > 0 } active)
        {
            float progress = (active.Spawned - active.Enemies.Count) / (float)active.Total;
            c.DrawLine(new Vector2(0, TopH - 2), new Vector2(w * progress, TopH - 2), Ui.GoldBright with { A = 0.8f }, 2);
        }
        Sigil(c, new Vector2(52, TopH / 2f), 25, clock);
        c.DrawString(Ui.Caps, new Vector2(90, 32), "PROJECT", HorizontalAlignment.Left, -1, 13, Ui.TextDim);
        c.DrawString(Ui.Display, new Vector2(88, 60), "GRIMOIRE", HorizontalAlignment.Left, -1, 27, Ui.Text);
        Divider(c, 300);

        float right = beginBtn.Position.X - 24;
        // Stats, right-aligned against the buttons: wave, lives, gold.
        string waveText = $"WAVE {Math.Min(wave + 1, level.Waves.Length)} / {level.Waves.Length}";
        float ww = Ui.Display.GetStringSize(waveText, HorizontalAlignment.Left, -1, 22).X;
        c.DrawString(Ui.Display, new Vector2(right - ww, 40), waveText, HorizontalAlignment.Left, -1, 22, Ui.Text);
        // One pip per wave: held, under way, still to come.
        float pip = Mathf.Min(13, ww / level.Waves.Length);
        for (int i = 0; i < level.Waves.Length; i++)
        {
            var at = new Vector2(right - ww + (ww - pip * (level.Waves.Length - 1)) / 2 + i * pip, 55);
            if (i < wave) Ui.Star(c, at, 4.5f, Ui.Gold);
            else if (i == wave && !done) Ui.Star(c, at, 5.5f + (world != null ? Mathf.Sin(clock * 5) : 0), Ui.GoldBright);
            else c.DrawRect(new Rect2(at - Vector2.One * 1.5f, Vector2.One * 3), Ui.GoldDim);
        }
        right -= ww + 26; Divider(c, right); right -= 26;
        string lives = Lives.ToString();
        float lw = Ui.Display.GetStringSize(lives, HorizontalAlignment.Left, -1, 26).X;
        c.DrawString(Ui.Display, new Vector2(right - lw, 49), lives, HorizontalAlignment.Left, -1, 26, Lives <= 5 ? Ui.Red : Ui.Text);
        Ui.Pixel(c, Ui.Heart, new Rect2(right - lw - 40, 25, 27, 27));
        right -= lw + 66; Divider(c, right); right -= 26;
        string gold = Gold.ToString();
        float gw = Ui.Display.GetStringSize(gold, HorizontalAlignment.Left, -1, 26).X;
        c.DrawString(Ui.Display, new Vector2(right - gw, 49), gold, HorizontalAlignment.Left, -1, 26, Gold < 0 ? Ui.Red : Ui.GoldBright);
        Ui.Pixel(c, Ui.Coin, new Rect2(right - gw - 40, 24, 27, 27));
        right -= gw + 66; Divider(c, right);

        var title = Chapter.ToUpperInvariant();
        float mid = (300 + right) / 2, tw = Ui.Display.GetStringSize(title, HorizontalAlignment.Left, -1, 20).X;
        c.DrawString(Ui.Display, new Vector2(mid - tw / 2, 46), title, HorizontalAlignment.Left, -1, 20, Ui.Text);
        Ui.Star(c, new Vector2(mid - tw / 2 - 30, 39), 6, Ui.Gold);
        Ui.Star(c, new Vector2(mid + tw / 2 + 30, 39), 6, Ui.Gold);
    }

    static void Divider(Control c, float x) => c.DrawLine(new Vector2(x, 16), new Vector2(x, TopH - 16), Ui.GoldDim, 1);

    /// The compass-rose seal of the Grimoire.
    public static void Sigil(CanvasItem c, Vector2 at, float r, float t)
    {
        c.DrawArc(at, r, 0, Mathf.Tau, 48, Ui.Gold, 1.5f, true);
        c.DrawArc(at, r * 0.72f, 0, Mathf.Tau, 48, Ui.GoldDim, 1, true);
        for (int i = 0; i < 8; i++)
        {
            var d = Vector2.FromAngle(i * Mathf.Pi / 4 + t * 0.05f);
            c.DrawLine(at + d * r * 0.25f, at + d * r * (i % 2 == 0 ? 1.18f : 0.9f), i % 2 == 0 ? Ui.GoldBright : Ui.Gold, i % 2 == 0 ? 1.5f : 1, true);
        }
        Ui.Star(c, at, r * 0.42f, Ui.Gold);
        c.DrawCircle(at, 2.5f, Ui.Bg);
    }

    // ---------- school bar, and the fan of a school's spells ----------

    Tile wallBtn = null!;
    Frame fanPanel = null!;
    Control fanHeader = null!;
    readonly List<Tile> fanCards = [];
    School? fan;

    void BuildCards()
    {
        foreach (var s in Content.AllSchools)
        {
            var school = s;
            var t = new Tile { Paint = t => Card(t, school), Click = () => OpenFan(school) };
            bottom.AddChild(t);
            cards.Add(t);
        }
        wallBtn = new Tile { Paint = WallCard, Click = () => SetTool(Tool.Wall) };
        bottom.AddChild(wallBtn);
        fanPanel = new Frame { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        AddChild(fanPanel);
        // The title and pointer sit on a layer of their own, above the frame's fill.
        fanHeader = new Control { MouseFilter = MouseFilterEnum.Ignore };
        fanHeader.Draw += DrawFanHeader;
        fanPanel.AddChild(fanHeader);
    }

    const float RingGap = 36, FanW = 172, FanH = 228;

    void LayoutCards()
    {
        // Card width is the full bar's; what this level shows sits centred, the Wall after it.
        const float toolW = 104, toolGap = 28;
        float w = (bottom.Size.X - 128 - RingGap - toolGap - toolW) / cards.Count;
        var shown = cards.Where(c => c.Visible).ToList();
        bool rings = Ring(0) != null && Ring(5) != null;
        float x = (bottom.Size.X - shown.Count * w - (rings ? RingGap : 0) - (wallBtn.Visible ? toolGap + toolW : 0)) / 2;
        foreach (var c in shown)
        {
            if (rings && c == Ring(5)) x += RingGap;
            c.Position = new Vector2(x, 10); c.Size = new Vector2(w, BottomH - 18);
            x += w;
        }
        wallBtn.Position = new Vector2(x + toolGap, 10); wallBtn.Size = new Vector2(toolW, BottomH - 18);
        LayoutFan();
    }

    /// The first shown card of a ring: material schools from 0, esoteric from 5.
    Tile? Ring(int from) => cards.Skip(from).Take(5).FirstOrDefault(c => c.Visible);
    /// A school's spells this level has unlocked.
    Spell[] Unlocked(School s) => Content.SpellsOf(s).Where(level.Spells.Contains).ToArray();

    /// Opens a school's fan of spells over the bar with the spell last used from it in hand; asked again, steps through them.
    void OpenFan(School s)
    {
        if (!level.Schools.Contains(s)) return;
        var spells = Unlocked(s);
        if (fan == s) { SetBrush(spells[(Array.IndexOf(spells, brush ?? spells[^1]) + 1) % spells.Length]); return; }
        fan = s;
        SetBrush(brush is { } b && b.SchoolOf() == s ? b : lastSpell.TryGetValue(s, out var last) && spells.Contains(last) ? last : spells[0]);
        BuildFan();
    }
    readonly Dictionary<School, Spell> lastSpell = [];

    void CloseFan() { if (fan == null) return; fan = null; BuildFan(); }

    void BuildFan()
    {
        foreach (var c in fanCards) c.QueueFree();
        fanCards.Clear();
        fanPanel.Visible = fan != null;
        if (fan is not { } school) return;
        foreach (var spell in Unlocked(school))
        {
            var sp = spell;
            var t = new Tile { Paint = t => SpellCard(t, sp), Click = () => { SetBrush(sp); CloseFan(); } };
            fanPanel.AddChild(t);
            fanCards.Add(t);
        }
        LayoutFan();
    }

    void LayoutFan()
    {
        if (fan is not { } s || cards.Count == 0) return;
        var card = cards[(int)s];
        float w = fanCards.Count * (FanW + 10) + 26, h = FanH + 70;
        float x = Mathf.Clamp(card.Position.X + card.Size.X / 2 - w / 2, Pad, Size.X - w - Pad);
        fanPanel.Position = new Vector2(x, Size.Y - BottomH - h - 4);
        fanPanel.Size = fanHeader.Size = new Vector2(w, h);
        for (int i = 0; i < fanCards.Count; i++) { fanCards[i].Position = new Vector2(18 + i * (FanW + 10), 42); fanCards[i].Size = new Vector2(FanW, FanH); }
        fanHeader.QueueRedraw();
    }

    void DrawFanHeader()
    {
        if (fan is not { } s) return;
        var c = fanHeader;
        c.DrawString(Ui.Display, new Vector2(0, 31), s.Def().Name.ToUpperInvariant(), HorizontalAlignment.Center, c.Size.X, 19, Pal.Of(s, 2).Lerp(Ui.Text, 0.35f));
        c.DrawString(Ui.Body, new Vector2(0, c.Size.Y - 9), $"Press {((int)s + 1) % 10} again to cycle", HorizontalAlignment.Center, c.Size.X, 12, Ui.Muted);
        // A pointer from the fan down to its school's card.
        var card = cards[(int)s];
        float px = card.Position.X + card.Size.X / 2 - fanPanel.Position.X;
        c.DrawColoredPolygon([new(px - 12, c.Size.Y - 1), new(px + 12, c.Size.Y - 1), new(px, c.Size.Y + 12)], Ui.Gold);
    }

    void DrawBottom()
    {
        var c = bottom;
        float w = c.Size.X;
        c.DrawRect(new Rect2(0, 0, w, BottomH), new Color("0b111e"));
        c.DrawLine(new Vector2(0, 0), new Vector2(w, 0), Ui.GoldDim, 1);
        Ui.Star(c, new Vector2(32, BottomH / 2f), 5, Ui.Gold);
        Ui.Star(c, new Vector2(w - 32, BottomH / 2f), 5, Ui.Gold);
        void Rule(float x) => c.DrawLine(new Vector2(x, 24), new Vector2(x, BottomH - 24), Ui.GoldDim with { A = 0.55f }, 1);
        if (Ring(0) != null && Ring(5) is { } esoteric) Rule(esoteric.Position.X - RingGap / 2);
        if (wallBtn.Visible) Rule(wallBtn.Position.X - 14);
    }

    /// The price line every card ends on: a coin and the number, red when the purse is short.
    static void Price(CanvasItem c, float cx, float baseline, int gold, bool poor, int size = 17)
    {
        string text = gold.ToString();
        float tw = Ui.Strong.GetStringSize(text, HorizontalAlignment.Left, -1, size).X, coin = size - 3, x = cx - (coin + 5 + tw) / 2;
        Ui.Pixel(c, Ui.Coin, new Rect2(x, baseline - coin + 1, coin, coin), poor ? new Color(0.75f, 0.45f, 0.45f) : Colors.White);
        c.DrawString(Ui.Strong, new Vector2(x + coin + 5, baseline), text, HorizontalAlignment.Left, -1, size, poor ? Ui.Red : Ui.GoldBright);
    }

    static int TowerCost(Spell s) => s.Def().Cost + Content.PedestalCost;

    /// A school on the bar. Holding one of its spells, the card wears that spell's crest, name, and tower cost.
    void Card(Tile t, School s)
    {
        var held = brush is { } b && b.SchoolOf() == s ? b : (Spell?)null;
        int towerCost = held is { } hs ? TowerCost(hs) : Unlocked(s).Min(TowerCost);
        bool sel = held != null || fan == s, poor = held != null && Gold < towerCost;
        t.Selected = sel;
        float lift = t.Hot * 3, cx = t.Size.X / 2;
        var ic = new Vector2(cx, (held != null ? 36 : 44) - lift);
        if (sel)
        {
            var plate = new Rect2(6, 0, t.Size.X - 12, t.Size.Y);
            t.DrawRect(plate, Pal.Of(s, 0) with { A = 0.35f });
            t.DrawRect(plate.Grow(-0.5f), Pal.Of(s, 2), false, 1);
        }
        Ui.Halo(t, ic, 42 + 6 * t.Hot, Pal.Of(s, 1) * new Color(1, 1, 1, 0.12f + 0.25f * t.Hot));
        var dim = poor && !sel ? new Color(0.45f, 0.45f, 0.5f) : Colors.White;
        if (held is { } h) Ui.Crest(t, h, new Rect2(ic - new Vector2(33, 33), new Vector2(66, 66)), dim);
        else Ui.Pixel(t, Ui.Icon24[s], new Rect2(ic - new Vector2(31, 31), new Vector2(62, 62)), dim);
        string name = (held?.Def().Name ?? s.Def().Name).ToUpperInvariant();
        int size = 16;
        while (size > 11 && Ui.Display.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > t.Size.X - 10) size--;
        t.DrawString(Ui.Display, new Vector2(0, held != null ? 84 : 96), name, HorizontalAlignment.Center, t.Size.X, size, sel ? Ui.GoldBright : Ui.Text.Lerp(Ui.GoldBright, t.Hot));
        if (held != null) Price(t, cx, 106, towerCost, poor, 16);
        t.DrawString(Ui.Strong, new Vector2(14, 18), (((int)s + 1) % 10).ToString(), fontSize: 13, modulate: Ui.TextDim with { A = 0.7f });
    }

    /// One spell in a school's fan: its crest, name, role, and full tower placement cost.
    void SpellCard(Tile t, Spell s)
    {
        var d = s.Def();
        int cost = TowerCost(s);
        bool sel = brush == s, poor = Gold < cost;
        t.Selected = sel;
        var r = new Rect2(Vector2.Zero, t.Size);
        t.DrawRect(r, (sel ? Pal.Of(s.SchoolOf(), 0) with { A = 0.5f } : new Color("0f1729")).Lerp(new Color("1c2944"), t.Hot * 0.6f));
        t.DrawRect(r.Grow(-0.5f), sel ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.Gold, t.Hot), false, 1);
        var ic = new Vector2(t.Size.X / 2, 70 - t.Hot * 4);
        Ui.Halo(t, ic, 64 + 10 * t.Hot, Pal.Of(s.SchoolOf(), 1) * new Color(1, 1, 1, 0.16f + 0.26f * t.Hot));
        Ui.Crest(t, s, new Rect2(ic - Vector2.One * 56, Vector2.One * 112), poor && !sel ? new Color(0.5f, 0.5f, 0.55f) : Colors.White);
        string name = d.Name.ToUpperInvariant();
        int size = 16;
        while (size > 11 && Ui.Display.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > t.Size.X - 12) size--;
        t.DrawString(Ui.Display, new Vector2(0, 152), name, HorizontalAlignment.Center, t.Size.X, size, sel ? Ui.GoldBright : poor ? Ui.Muted : Ui.Text.Lerp(Ui.GoldBright, t.Hot));
        t.DrawString(Ui.Caps, new Vector2(0, 173), d.Verb.ToUpperInvariant(), HorizontalAlignment.Center, t.Size.X, 11, Pal.Of(s.SchoolOf(), 2).Lerp(Ui.TextDim, 0.35f));
        t.DrawString(Ui.Body, new Vector2(0, 192), d.Damage > 0 ? $"{d.Damage} dmg · {d.Cooldown / (double)Content.Tps:0.#}s" : d.Passive ? "Passive" : $"{d.Cooldown / (double)Content.Tps:0.#}s", HorizontalAlignment.Center, t.Size.X, 13, Ui.TextDim);
        Price(t, t.Size.X / 2, 218, cost, poor, 16);
    }

    void WallCard(Tile t)
    {
        bool sel = tool == Tool.Wall;
        t.Selected = sel;
        var r = new Rect2(Vector2.Zero, t.Size).Grow(-4);
        t.DrawRect(r, new Color("0f1729").Lerp(new Color("1a2640"), t.Hot));
        t.DrawRect(r, sel ? Ui.GoldBright : Ui.GoldDim, false, 1);
        var c = new Vector2(t.Size.X / 2, 40);
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
            t.DrawRect(new Rect2(c.X - 18 + i * 12 + (j % 2) * 6 - 3, c.Y - 14 + j * 9, 11, 8), Pal.Ruin[4 - j % 2]);
        t.DrawString(Ui.Display, new Vector2(0, 82), "WALL", HorizontalAlignment.Center, t.Size.X, 13, sel ? Ui.GoldBright : Ui.Text);
        Price(t, t.Size.X / 2, 102, Content.WallCost, Gold < Content.WallCost, 15);
    }

    void SetBrush(Spell? s)
    {
        brush = s; tool = Tool.None; inspectorKey = "";
        if (s is { } spell) { selected = -1; lastSpell[spell.SchoolOf()] = spell; }
        Sfx.Play("ui_click", -8);
    }
    void SetTool(Tool k) { tool = tool == k ? Tool.None : k; brush = null; CloseFan(); inspectorKey = ""; }

    // ---------- map input ----------

    void MapInput(InputEvent e)
    {
        if (e is not InputEventMouse me) return;
        var local = me.Position;
        if (e is InputEventMouseButton { Pressed: true } press)
        {
            if (press.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                view.ZoomAt(local, Mathf.Pow(0.85f, (press.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * press.Factor));
                view.Hover = view.Pick(local, tool == Tool.None, board);
                map.AcceptEvent();
                return;
            }
            if (press.ButtonIndex is MouseButton.Middle or MouseButton.Right
                || (press.ButtonIndex == MouseButton.Left && brush == null && tool == Tool.None))
            {
                dragStart = local; dragButton = press.ButtonIndex; dragged = false;
                map.AcceptEvent();
                return;
            }
        }
        if (e is InputEventMouseMotion motion && dragButton != MouseButton.None)
        {
            if (dragged || local.DistanceSquaredTo(dragStart) >= 25)
            {
                var delta = dragged ? motion.Relative : local - dragStart;
                if (motion.ShiftPressed) view.Pan(local - delta, local);
                else view.Orbit(delta);
                dragged = true; view.Hover = -1;
            }
            map.AcceptEvent();
            return;
        }
        bool sell = false, clickLeft = false;
        if (e is InputEventMouseButton { Pressed: false } release && release.ButtonIndex == dragButton)
        {
            bool inside = new Rect2(Vector2.Zero, map.Size).HasPoint(local);
            sell = !dragged && dragButton == MouseButton.Right && inside;
            clickLeft = !dragged && dragButton == MouseButton.Left && inside;
            dragButton = MouseButton.None;
            dragged = false;
            if (!sell && !clickLeft) { map.AcceptEvent(); return; }
        }
        int t = view.Pick(local, tool == Tool.None, board);
        if (e is InputEventMouseMotion) { view.Hover = t; return; }
        if (t < 0 || !sell && !clickLeft && e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
        map.AcceptEvent();
        CloseFan();
        if (sell)
        {
            if (!Prep) { if (board.Pedestals.ContainsKey(t)) Toast("Can't edit during a wave (press R to retry)"); return; }
            if (board.Pedestals.Remove(t)) { Sfx.Play("remove", -4); if (selected == t) selected = -1; }
            else if (board.Walls.Remove(t)) Sfx.Play("remove", -6);
            else { brush = null; tool = Tool.None; selected = -1; }
            inspectorKey = "";
            return;
        }
        if (level.Map[t] == Terrain.Pad)
        {
            if (brush is { } b && Prep)
            {
                if (board.Pedestals.TryGetValue(t, out var cur))
                {
                    var inf = NormalizeInfusion(cur, b);
                    if (cur.Infusion == inf) { selected = t; inspectorKey = ""; return; }
                    Apply(t, cur with { Infusion = inf }, "socket");
                }
                else Apply(t, new Socket(b), "place");
                selected = t;
            }
            else
            {
                selected = board.Pedestals.ContainsKey(t) && selected != t ? t : -1;
                if (selected >= 0) Sfx.Play("ui_click", -6);
            }
            inspectorKey = "";
        }
        else if (level.Map[t] == Terrain.Floor && tool == Tool.Wall)
        {
            if (!Prep) { Toast("Can't edit during a wave (press R to retry)"); return; }
            if (board.Walls.Remove(t)) { Sfx.Play("remove", -6); return; }
            board.Walls.Add(t);
            if (board.Error(level, wave) is { } err)
            {
                board.Walls.Remove(t);
                Toast(err.Contains("path") ? "Cannot block the only path" : "Not enough gold");
                Sfx.Play("error", -4);
            }
            else Sfx.Play("place", -6);
        }
        else { selected = -1; inspectorKey = ""; }
    }

    /// Cross-school infusions always use that school's foundation spell so players never overpay for the same elemental effect.
    static Spell NormalizeInfusion(Socket cur, Spell picked) =>
        picked.SchoolOf() == cur.School ? picked : picked.SchoolOf().Foundation();

    /// Socket a pedestal if the board can afford it; otherwise say why.
    bool Apply(int t, Socket? s, string sound)
    {
        if (!Prep) { Toast("Can't edit during a wave (press R to retry)"); return false; }
        var old = board.Pedestals.GetValueOrDefault(t);
        if (s == null) board.Pedestals.Remove(t); else board.Pedestals[t] = s;
        var err = board.Error(level, wave);
        if (err != null)
        {
            if (old == null) board.Pedestals.Remove(t); else board.Pedestals[t] = old;
            Toast(err.Contains("budget") ? $"Not enough gold ({(s?.Cost ?? 0) - (old?.Cost ?? 0)} needed)" : err);
            Sfx.Play("error", -4);
            return false;
        }
        Sfx.Play(sound, -4);
        inspectorKey = "";
        return true;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k || level == null) return;
        if (modal.Visible) { if (k.Keycode == Key.G && modalKind == "grimoire") CloseModal(); return; }
        switch (k.Keycode)
        {
            case Key.Home: view.ResetCamera(); view.Hover = -1; break;
            case Key.Q: view.Orbit(new Vector2(-42, 0)); break;
            case Key.E: view.Orbit(new Vector2(42, 0)); break;
            case >= Key.Key0 and <= Key.Key9:
                OpenFan((School)(((int)(k.Keycode - Key.Key0) + 9) % 10));
                Sfx.Play("ui_click", -8);
                break;
            case Key.Bracketleft or Key.Bracketright when selected >= 0 && board.Pedestals.TryGetValue(selected, out var aimed) && aimed.Carrier == Spell.EclipseMonolith:
                Apply(selected, aimed with { Aim = (aimed.Aim + (k.Keycode == Key.Bracketright ? 1 : 7)) % 8 }, "socket");
                break;
            case Key.Space: BeginOrRetry(); break;
            case Key.R: if (world != null) BeginOrRetry(); break;
            case Key.P: paused = !paused; break;
            case Key.F: speed = speed == 4 ? 1 : speed * 2; break;
            case Key.G: OpenGrimoire(); break;
            case Key.Delete or Key.Backspace: if (selected >= 0 && Apply(selected, null, "remove")) selected = -1; break;
            case Key.Escape:
                if (fan != null) CloseFan();
                else if (brush != null || tool != Tool.None || selected >= 0) { brush = null; tool = Tool.None; selected = -1; inspectorKey = ""; }
                else OpenMenu();
                break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    // ---------- the loop ----------

    void BeginOrRetry()
    {
        if (world != null)
        {
            world = null; view.ClearFx();
            Banner($"WAVE {wave + 1}", "Reset to prep");
            Sfx.Play("remove", -4);
            return;
        }
        if (done) { var keep = board; Start(level.Id); board = keep; return; }
        if (board.Error(level, wave) is { } err) { Toast(err); Sfx.Play("error"); return; }
        solution.From[wave] = board.Clone();
        world = new World(level, wave, solution.From[wave], Lives);
        acc = 0;
        paused = false;
        view.ClearFx();
        Banner($"WAVE {wave + 1}", WavePreview(wave));
        Sfx.Play("wave_start", -3);
        inspectorKey = "";
    }

    string WavePreview(int w) => string.Join("  ·  ", level.Waves[w].Groups.GroupBy(g => g.Enemy).Select(g => $"{g.Sum(x => x.Count)} {g.Key.Name}"));

    public override void _Process(double dt)
    {
        if (level == null) return;
        clock += (float)dt;
        if (world != null && !paused && !modal.Visible)
        {
            acc = Math.Min(acc + dt * speed, 0.5 * speed);
            const double step = 1.0 / Content.Tps;
            while (world != null && acc >= step)
            {
                acc -= step;
                world.Step();
                Discover(world.Fx);
                view.Absorb(world);
                if (world.Done) Finish();
            }
        }
        view.World = world;
        view.Board = board;
        view.Alpha = (float)(acc * Content.Tps);
        view.Speed = paused || modal.Visible ? 0 : speed;
        view.Brush = brush;
        view.Selected = selected;
        toasts.RemoveAll(t => clock - t.Born > 2.6f);
        RefreshInspector();
        top.QueueRedraw(); bottom.QueueRedraw(); overlay.QueueRedraw();
    }

    void Discover(List<Fx> fx)
    {
        foreach (var f in fx)
            if (f.Kind == FxKind.React && Save.D.Discovered.Add(((Reaction)f.Arg).ToString()))
            {
                Save.Write();
                var r = ((Reaction)f.Arg).Def();
                Banner($"NEW REACTION · {r.Name.ToUpperInvariant()}", r.Recipe);
                Sfx.Play("discovery", -2);
            }
    }

    void Finish()
    {
        var r = world!.Result;
        world = null;
        while (results.Count <= wave) results.Add(r);
        results[wave] = r;
        lastResult = r;
        inspectorKey = "";
        if (!r.Cleared)
        {
            Sfx.Play("defeat", -2);
            OpenDefeat(r);
            return;
        }
        wave++;
        if (wave < level.Waves.Length)
        {
            Banner($"WAVE {wave} CLEARED", r.Perfect ? $"+{level.Waves[wave].Income} gold" : $"-{r.Stats.LivesLost} {(r.Stats.LivesLost == 1 ? "life" : "lives")} · +{level.Waves[wave].Income} gold");
            Sfx.Play("wave_clear", -3);
            if (replay != null) { board = replay.For(wave).Clone(); BeginOrRetry(); }
            return;
        }
        done = true;
        // Replay the whole solution headless: proves the sim is deterministic and yields the metrics.
        var check = Run.Level(level, solution);
        bool desync = !check.Solved || !check.Waves.Select(w => w.Ticks).SequenceEqual(results.Take(level.Waves.Length).Select(w => w.Ticks));
        var best = Save.D.Best.GetValueOrDefault(level.Id) ?? new Save.Best();
        var prev = new Save.Best { Gold = best.Gold, Ticks = best.Ticks, Footprint = best.Footprint, Lives = best.Lives };
        best.Gold = Math.Min(best.Gold, check.Gold); best.Ticks = Math.Min(best.Ticks, check.Ticks);
        best.Footprint = Math.Min(best.Footprint, check.Footprint); best.Lives = Math.Max(best.Lives, check.LivesLeft);
        Save.D.Best[level.Id] = best;
        Save.Write();
        string dir = ProjectSettings.GlobalizePath("user://solutions");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, $"{level.Id}.json"), solution.ToJson(level));
        Sfx.Play("level_clear", -2);
        OpenComplete(check, prev, desync);
    }

    WaveResult? lastResult;

    // ---------- inspector ----------

    void RefreshInspector()
    {
        var mouse = GetGlobalMousePosition();
        int hoverCard = cards.FindIndex(c => c.Visible && c.GetGlobalRect().HasPoint(mouse));
        int hoverSpell = fanCards.FindIndex(c => c.GetGlobalRect().HasPoint(mouse));
        Spell? showSpell = hoverSpell >= 0 ? Unlocked(fan!.Value)[hoverSpell] : hoverCard < 0 ? brush : null;
        var showTool = wallBtn.Visible && wallBtn.GetGlobalRect().HasPoint(mouse) ? Tool.Wall : tool;
        int hoverPad = view.Hover >= 0 && board.Pedestals.ContainsKey(view.Hover) && selected < 0 && brush == null ? view.Hover : -1;
        string key = selected >= 0 && board.Pedestals.TryGetValue(selected, out var ss) ? $"sock{selected}{ss}{Gold}"
            : showSpell is { } shown ? $"spell{(int)shown}/{Gold}"
            : hoverCard >= 0 ? $"school{hoverCard}/{Gold}"
            : fan is { } open ? $"school{(int)open}/{Gold}"
            : showTool != Tool.None ? $"tool{showTool}"
            : hoverPad >= 0 ? $"sock{hoverPad}{board.Pedestals[hoverPad]}"
            : world != null ? $"live{(int)(clock * 4)}"
            : lastResult != null ? $"report{wave}" : $"level{wave}";
        // A live readout that redraws under the pointer would shut the card being read.
        if (key == inspectorKey || key.StartsWith("live") && inspectorKey.StartsWith("live") && Tips.I.Busy) return;
        inspectorKey = key;
        foreach (var c in insBody.GetChildren()) { insBody.RemoveChild(c); c.QueueFree(); }
        if (key.StartsWith("sock")) InspectSocket(selected >= 0 ? selected : hoverPad, selected >= 0);
        else if (key.StartsWith("spell")) InspectSpell(showSpell!.Value);
        else if (key.StartsWith("school")) InspectSchool(hoverCard >= 0 ? (School)hoverCard : fan!.Value);
        else if (key.StartsWith("tool")) InspectTool(showTool);
        else if (key.StartsWith("live")) InspectLive();
        else if (key.StartsWith("report")) InspectReport(lastResult!);
        else InspectLevel();
        foreach (var c in insBody.GetChildren().OfType<Control>()) c.CustomMinimumSize = c.CustomMinimumSize with { X = InsBodyW };
    }

    Control Add(Control c) { insBody.AddChild(c); return c; }
    Control Painted(float h, Action<Control> paint)
    {
        var c = new Control { CustomMinimumSize = new Vector2(0, h), MouseFilter = MouseFilterEnum.Ignore };
        c.Draw += () => paint(c);
        return Add(c);
    }
    void RuleRow() => Painted(12, c => Ui.Rule(c, new Vector2(10, 6), new Vector2(c.Size.X - 10, 6), Ui.Gold));
    void Para(string text, int size = 17, Color? color = null) => Add(Ui.Rich(text, size, color));
    void Caption(string text, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Left) => Add(Ui.Label(text.ToUpperInvariant(), 13, color ?? Ui.Gold, Ui.Caps, align));
    void Heading(string text, int size = 28)
    {
        while (size > 18 && Ui.Display.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > InsBodyW - 8) size -= 2;
        Add(Ui.Label(text, size, Ui.Text, Ui.Display, HorizontalAlignment.Center));
    }
    /// A label that is itself a glossary word: hover it for what the word means.
    static string Tag(string term) => $"[b]{Ui.Ref(term, term.ToUpperInvariant())}[/b]";

    /// What it costs, where the eye lands first.
    void Prices(params (string Label, int Gold)[] prices) => Painted(54, c =>
    {
        float w = (c.Size.X - 8 * (prices.Length - 1)) / prices.Length;
        for (int i = 0; i < prices.Length; i++)
        {
            var r = new Rect2(i * (w + 8), 0, w, 54);
            bool poor = Gold < prices[i].Gold;
            c.DrawRect(r, new Color("0f1729"));
            c.DrawRect(r.Grow(-0.5f), poor ? Ui.Red with { A = 0.6f } : Ui.GoldDim, false, 1);
            Price(c, r.GetCenter().X, 28, prices[i].Gold, poor, 23);
            c.DrawString(Ui.Caps, new Vector2(r.Position.X, 46), prices[i].Label, HorizontalAlignment.Center, w, 11, Ui.TextDim);
        }
    });

    void StatRows(Socket s)
    {
        var d = s.Def;
        int dmg = d.Damage * s.Potency / 100, inf = s.InfusionDamage;
        string dmgText = dmg + inf == 0 ? "None" : inf > 0 && dmg > 0 ? $"{dmg} + {inf}" : $"{dmg + inf}";
        if (s.School == School.Astral && dmg > 0) dmgText = $"{dmg}–{dmg * (100 + Content.LumRampPct) / 100}" + (inf > 0 ? $" + {inf}" : "");
        if (s.Carrier == Spell.SingularityWell) dmgText = $"{dmg} (+{Content.ImpactPer}/foe)" + (inf > 0 ? $" + {inf}" : "");
        var rows = new List<(Texture2D Icon, string Label, string Value)>
        {
            (Ui.Dmg, "Damage", dmgText),
            (Ui.Cast, d.Passive ? "Interval" : "Cooldown", $"{s.Cooldown / (double)Content.Tps:0.##} s"),
            (Ui.RangeG, "Range", s.Carrier == Spell.EclipseMonolith ? $"Map-wide ({Bearings[s.Aim]})" : $"{Content.Tiles(s.Range)} tiles"),
        };
        if (s.Area > 0 || s.Targets > 1)
        {
            var mods = new List<string>();
            if (s.Area > 0) mods.Add("+1 tile area");
            if (s.Targets > 1) mods.Add($"{s.Targets} targets");
            rows.Add((Ui.Area, "Bonus", string.Join(", ", mods)));
        }
        Painted(rows.Count * 25, c =>
        {
            for (int i = 0; i < rows.Count; i++)
            {
                Ui.Pixel(c, rows[i].Icon, new Rect2(4, i * 25 + 4, 16, 16));
                c.DrawString(Ui.Body, new Vector2(30, i * 25 + 18), rows[i].Label, HorizontalAlignment.Left, -1, 16, Ui.TextDim);
                c.DrawString(Ui.Strong, new Vector2(0, i * 25 + 18), rows[i].Value, HorizontalAlignment.Right, c.Size.X - 4, 16, Ui.Text);
            }
        });
    }

    static readonly string[] Bearings = ["East", "South-East", "South", "South-West", "West", "North-West", "North", "North-East"];

    /// Main spell and infusion icons side by side (school sigil for Hybrid; single haloed crest for Mastery).
    void Crests(Spell carrier, Spell? infusion, bool mastery, bool hybrid = false)
    {
        Painted(92, c =>
        {
            float cx = c.Size.X / 2;
            if (infusion is { } i && !mastery)
            {
                Ui.Halo(c, new Vector2(cx - 58, 46), 54, Pal.Of(carrier.SchoolOf(), 1) * new Color(1, 1, 1, 0.3f));
                Ui.Halo(c, new Vector2(cx + 58, 46), 54, Pal.Of(i.SchoolOf(), 1) * new Color(1, 1, 1, 0.3f));
                Ui.Crest(c, carrier, new Rect2(cx - 102, 2, 88, 88));
                if (hybrid) Ui.Pixel(c, Ui.Icon24[i.SchoolOf()], new Rect2(cx + 22, 10, 72, 72));
                else Ui.Crest(c, i, new Rect2(cx + 14, 2, 88, 88));
                c.DrawString(Ui.Display, new Vector2(cx - 10, 54), "+", HorizontalAlignment.Center, 20, 20, Ui.TextDim);
            }
            else
            {
                Ui.Halo(c, new Vector2(cx, 46), 60, Pal.Of(carrier.SchoolOf(), 1) * new Color(1, 1, 1, 0.35f));
                Ui.Crest(c, carrier, new Rect2(cx - 45, 1, 90, 90));
                if (mastery) c.DrawArc(new Vector2(cx, 46), 50, 0, Mathf.Tau, 64, Pal.Of(carrier.SchoolOf(), 2) with { A = 0.6f }, 1.5f, true);
            }
        });
    }

    void InspectSocket(int t, bool editable)
    {
        var s = board.Pedestals[t];
        var inf = s.Infusion;
        Crests(s.Carrier, inf, s.Mastery, s.Hybrid);
        string title = s.Mastery ? s.Def.Mastery
            : s.Hybrid ? $"{s.Def.Name} + {inf!.Value.SchoolOf().Def().Name}"
            : inf is { } ii ? $"{s.Def.Name} + {ii.Def().Name}"
            : s.Def.Name;
        Heading(title.ToUpperInvariant());
        string sub = s.Mastery ? $"{s.Def.Name} Mastery · {s.Cost} gold"
            : s.Resonance ? $"{s.School.Def().Name} Resonance · {s.Cost} gold"
            : s.Hybrid ? $"Hybrid (-25% dmg, 25% slower) · {s.Cost} gold"
            : $"{s.School.Def().Name} tower · {s.Cost} gold";
        Caption(sub, Ui.TextDim, HorizontalAlignment.Center);
        Slot("MAIN SPELL", s.Def.Name, Ui.SpellIcon(s.Carrier), editable ? () => Picker(t, "carrier") : null, null);
        string infName = inf is not { } x ? "Add infusion"
            : s.Mastery ? $"{x.Def().Name} (Mastery)"
            : s.Hybrid ? $"{x.SchoolOf().Def().Name} (Element)"
            : x.Def().Name;
        Texture2D? infIcon = inf is not { } y ? null : s.Hybrid ? Ui.Icon24[y.SchoolOf()] : Ui.SpellIcon(y);
        Slot("INFUSION", infName, infIcon,
            editable ? () => Picker(t, "infusion") : null, editable && inf != null ? () => Apply(t, s with { Infusion = null }, "remove") : null);
        if (level.Supports.Length > 0) Slot("SUPPORT", s.A?.ToString() ?? "Add support", s.A is { } a ? Ui.SupportIcon[a] : null, editable ? () => Picker(t, "a") : null, editable && s.A != null ? () => Apply(t, s with { A = null }, "remove") : null);
        if (level.Supports.Length > 0) Slot("SUPPORT", s.B?.ToString() ?? "Add support", s.B is { } b2 ? Ui.SupportIcon[b2] : null, editable ? () => Picker(t, "b") : null, editable && s.B != null ? () => Apply(t, s with { B = null }, "remove") : null);
        if (s.Carrier == Spell.EclipseMonolith)
            Slot("AIM  ·  [ / ]", Bearings[s.Aim], null, editable && Prep ? () => Apply(t, s with { Aim = (s.Aim + 1) % 8 }, "socket") : null,
                editable && Prep ? () => Apply(t, s with { Aim = (s.Aim + 7) % 8 }, "socket") : null);
        StatRows(s);
        RuleRow();
        Para(Describe(s), 16);
        if (editable && Prep)
        {
            var sell = Ui.Button($"SELL  ·  +{s.Cost} GOLD", () => { if (Apply(t, null, "remove")) selected = -1; }, 15);
            sell.TooltipText = "Full refund (right-click the tower, or Delete)";
            Add(sell);
        }
        else if (!editable && Prep) Para("Click tower to edit.", 15, Ui.Muted);
    }

    void Slot(string caption, string name, Texture2D? icon, Action? click, Action? clear)
    {
        var t = new Tile { CustomMinimumSize = new Vector2(0, 50), Click = click, RightClick = clear, Disabled = click == null };
        t.Paint = c =>
        {
            var r = new Rect2(Vector2.Zero, c.Size);
            c.DrawRect(r, new Color("0f1729").Lerp(new Color("1a2640"), click == null ? 0 : c.Hot));
            c.DrawRect(r.Grow(-0.5f), Ui.GoldDim.Lerp(Ui.Gold, click == null ? 0 : c.Hot), false, 1);
            if (icon != null) Ui.Pixel(c, icon, new Rect2(10, 5, 40, 40));
            else
            {
                // An open socket asks to be filled.
                var plus = click != null ? Ui.Gold.Lerp(Ui.GoldBright, c.Hot) : Ui.GoldDim with { A = 0.5f };
                c.DrawRect(new Rect2(14, 9, 32, 32), plus with { A = 0.6f }, false, 1);
                if (click != null) { c.DrawLine(new Vector2(23, 25), new Vector2(37, 25), plus, 2); c.DrawLine(new Vector2(30, 18), new Vector2(30, 32), plus, 2); }
            }
            c.DrawString(Ui.Caps, new Vector2(62, 20), caption, HorizontalAlignment.Left, -1, 11, Ui.TextDim);
            c.DrawString(Ui.Display, new Vector2(62, 40), name.ToUpperInvariant(), HorizontalAlignment.Left, -1, 16, icon != null ? Ui.Text : click != null ? Ui.Gold : Ui.Muted);
            if (click != null && icon != null && c.Hot > 0.5f) c.DrawString(Ui.Body, new Vector2(0, 20), clear != null ? "change · right-click clears" : "change", HorizontalAlignment.Right, c.Size.X - 10, 13, Ui.Gold);
        };
        Add(t);
    }

    /// Reactions that actually trigger on the tower itself when Carrier's payload is followed by Infusion's school effect.
    static Reaction? SelfReaction(School carrier, School infusion) => (carrier, infusion) switch
    {
        (School.Tide, School.Storm) => Reaction.Conduct,
        (School.Tide, School.Flame) or (School.Flame, School.Tide) => Reaction.Boil,
        (School.Tide, School.Frost) => Reaction.FlashFreeze,
        (School.Frost, School.Flame) => Reaction.Melt,
        (School.Flame, School.Frost) => Reaction.Quench,
        (School.Frost, School.Iron) => Reaction.Shatter,
        (School.Iron, School.Flame) => Reaction.RedHot,
        (School.Blight, School.Flame) or (School.Flame, School.Blight) => Reaction.Detonate,
        (School.Blight, School.Tide) => Reaction.Dilute,
        _ => null,
    };

    static string Describe(Socket s)
    {
        var a = s.Def;
        string text = a.Text;
        if (s.Mastery) text += $"\n{Tag("Mastery")}  {a.Mastery}: {a.MasteryText}.";
        else if (s.Resonance) text += $"\n{Tag("Resonance")}  {Ui.Ref(s.Infusion!.Value.Def().Name)}: {s.Infusion.Value.Def().Rider}.";
        else if (s.Infusion is { } i)
        {
            var sc = i.SchoolOf();
            text += $"\n{Tag("Infusion")}  {Ui.Ref(sc.Def().Name)}: {sc.Def().Essence}.";
            if (SelfReaction(s.School, sc) is { } rx)
            {
                var def = rx.Def();
                text += Ui.Known(Content.Glossary[def.Name]) ? $" Triggers {def.Name}." : " Triggers an undiscovered reaction.";
            }
        }
        foreach (var sup in s.Supports) text += $"\n{Ui.Ref(sup.ToString())}: {sup.Def().Text}";
        return text;
    }

    void InspectSchool(School s)
    {
        var d = s.Def();
        Painted(92, c =>
        {
            float cx = c.Size.X / 2;
            Ui.Halo(c, new Vector2(cx, 46), 60, Pal.Of(s, 1) * new Color(1, 1, 1, 0.35f));
            Ui.Pixel(c, Ui.Icon24[s], new Rect2(cx - 42, 4, 84, 84));
        });
        Heading(d.Name.ToUpperInvariant(), 30);
        RuleRow();
        Para($"{d.Essence}.");
        Caption("Spells");
        foreach (var sp in Unlocked(s))
        {
            var spell = sp;
            int cost = TowerCost(spell);
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            var pic = new Control { CustomMinimumSize = new Vector2(52, 52), MouseFilter = MouseFilterEnum.Ignore };
            pic.Draw += () => Ui.Crest(pic, spell, new Rect2(0, 0, 52, 52), Gold < cost ? new Color(0.5f, 0.5f, 0.55f) : Colors.White);
            row.AddChild(pic);
            var text = Ui.Rich($"{Ui.Ref(spell.Def().Name)}  [color=#{Ui.Hex(Gold < cost ? Ui.Red : Ui.GoldBright)}]{cost}g[/color]\n[color=#{Ui.Hex(Ui.TextDim)}]{spell.Def().Verb}[/color]", 16);
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(text);
            Add(row);
        }
        var reactions = Ui.Refs(Content.Glossary[d.Name]).Where(t => t.Kind == Kind.Law).Select(t => Ui.Ref(t)).ToArray();
        if (reactions.Length > 0)
            Para($"[b]REACTIONS[/b]  {string.Join($"[color=#{Ui.Hex(Ui.Muted)}] · [/color]", reactions)}", 16, Ui.TextDim);
    }

    void InspectSpell(Spell sp)
    {
        var d = sp.Def();
        Crests(sp, null, false);
        Heading(d.Name.ToUpperInvariant(), 28);
        Caption($"{sp.SchoolOf().Def().Name} · {d.Verb}", Pal.Of(sp.SchoolOf(), 2).Lerp(Ui.TextDim, 0.3f), HorizontalAlignment.Center);
        Prices(("BUILD TOWER", TowerCost(sp)), ("INFUSE", d.Cost));
        RuleRow();
        Para(d.Text);
        StatRows(new Socket(sp));
        RuleRow();
        Para($"{Tag("Mastery")}  [color=#{Ui.Hex(Ui.TextDim)}](2× same spell)[/color]\n{d.Mastery}: {d.MasteryText}.", 16);
        Para($"{Tag("Resonance")}  [color=#{Ui.Hex(Ui.TextDim)}](infuse into {sp.SchoolOf()})[/color]\n{d.Rider}.", 16);
    }

    void InspectTool(Tool k)
    {
        Add(Ui.TermCard(Content.Glossary["Stone Wall"], InsBodyW, 0));
        RuleRow();
        Para("Click a road tile to place or remove.", 15, Ui.Muted);
    }

    void InspectLevel()
    {
        Heading(level.Name.ToUpperInvariant());
        Caption(Chapter, Ui.TextDim, HorizontalAlignment.Center);
        RuleRow();
        var fresh = level.NewSpells.Select(x => x.Def().Name).Concat(level.NewSupports.Select(x => x.ToString())).ToArray();
        if (fresh.Length > 0) Para($"New: {string.Join(", ", fresh)}.", 16);
        if (level.Hint != null) Para(level.Hint, 16);
        if (fresh.Length > 0 || level.Hint != null) RuleRow();
        Approaching();
    }

    void Approaching()
    {
        if (wave >= level.Waves.Length) return;
        Caption($"Next wave · Wave {wave + 1}");
        foreach (var g in level.Waves[wave].Groups.GroupBy(g => g.Enemy))
        {
            var tex = Sprites.Of(g.Key)[0];
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            var pic = new Control { CustomMinimumSize = new Vector2(56, 46), MouseFilter = MouseFilterEnum.Ignore };
            pic.Draw += () => { float k = 3, w = tex.GetWidth() * k, h = tex.GetHeight() * k; Ui.Pixel(pic, tex, new Rect2(26 - w / 2, 44 - h, w, h)); };
            row.AddChild(pic);
            string stats = g.Key.Armor > 0 ? $"{g.Key.Hp} HP · {g.Key.Armor} Armor" : $"{g.Key.Hp} HP";
            var text = Ui.Rich($"[b]{g.Sum(x => x.Count)} ×[/b]  {g.Key.Name}  [color=#{Ui.Hex(Ui.TextDim)}]· {stats}[/color]\n[color=#{Ui.Hex(Ui.TextDim)}]{g.Key.Rule}[/color]", 15);
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(text);
            Add(row);
        }
    }

    void InspectLive()
    {
        var w = world!;
        Heading($"WAVE {wave + 1}");
        int slain = w.Spawned - w.Enemies.Count - w.Stats.Leaks;
        Caption($"{slain} / {w.Total} defeated", Ui.TextDim, HorizontalAlignment.Center);
        RuleRow();
        DamageBars(w.Result);
        var rx = Enum.GetValues<Reaction>().Where(r => w.Stats.Triggers[(int)r] > 0).OrderByDescending(r => w.Stats.Triggers[(int)r]).Take(6).ToArray();
        if (rx.Length > 0)
        {
            RuleRow();
            Caption("Reactions");
            Para(string.Join("\n", rx.Select(r => $"{r.Def().Name}  [color=#{Ui.Hex(Ui.TextDim)}]×{w.Stats.Triggers[(int)r]}[/color]")));
        }
        RuleRow();
        Para("Press R to retry this wave.", 15, Ui.Muted);
    }

    void DamageBars(WaveResult r)
    {
        var dmg = r.Damage().Take(6).ToArray();
        int total = Math.Max(1, dmg.Sum(d => d.Dealt));
        if (dmg.Length == 0) { Para("No damage dealt yet.", 16, Ui.Muted); return; }
        Caption("Damage");
        Painted(dmg.Length * 26, c =>
        {
            for (int i = 0; i < dmg.Length; i++)
            {
                var d = dmg[i];
                var col = d.Reaction ? WorldView.ReactColor((Reaction)d.Index) : Pal.Of((School)d.Index, 2);
                float y = i * 26, frac = d.Dealt / (float)total, bw = (c.Size.X - 160) * frac;
                c.DrawString(Ui.Body, new Vector2(0, y + 18), d.Name, HorizontalAlignment.Left, 106, 16, d.Reaction ? col : Ui.Text);
                c.DrawRect(new Rect2(112, y + 7, c.Size.X - 160, 12), new Color(1, 1, 1, 0.05f));
                c.DrawRect(new Rect2(112, y + 7, Math.Max(2, bw), 12), col with { A = 0.85f });
                c.DrawString(Ui.Strong, new Vector2(0, y + 18), $"{100 * d.Dealt / total}%", HorizontalAlignment.Right, c.Size.X, 15, Ui.TextDim);
            }
        });
    }

    void InspectReport(WaveResult r)
    {
        Heading(r.Cleared ? $"WAVE {r.Wave + 1} CLEARED" : $"WAVE {r.Wave + 1} FAILED", 26);
        Caption($"{Content.Sec(r.Ticks)} · {r.Stats.Kills} kills ({r.Stats.ReactionKills} from reactions)", Ui.TextDim, HorizontalAlignment.Center);
        RuleRow();
        DamageBars(r);
        var diag = r.Diagnostics().ToArray();
        if (diag.Length > 0)
        {
            RuleRow();
            Caption("Battle notes");
            Para(string.Join("\n", diag), 16);
        }
        RuleRow();
        Approaching();
    }

    // ---------- pickers & modals ----------

    void Picker(int t, string slot)
    {
        if (slot == "carrier") { CarrierPicker(t); return; }
        if (slot == "infusion") { InfusionPicker(t); return; }
        var s = board.Pedestals[t];
        Support? equipped = slot == "a" ? s.A : s.B;
        OpenModal("picker", 560, equipped != null ? 625 : 570, body =>
        {
            body.AddChild(Ui.Label("CHOOSE SUPPORT", 22, Ui.Text, Ui.Display, HorizontalAlignment.Center));
            var grid = new GridContainer { Columns = 1 };
            grid.AddThemeConstantOverride("v_separation", 6);
            body.AddChild(grid);
            foreach (var x in level.Supports)
            {
                var result = slot == "a" ? s with { A = x } : s with { B = x };
                bool poor = result.Cost - s.Cost > Gold, current = equipped == x, invalid = result.Error != null;
                var opt = new Tile { CustomMinimumSize = new Vector2(500, 72), Disabled = poor || invalid };
                opt.Paint = c =>
                {
                    var r = new Rect2(Vector2.Zero, c.Size);
                    float hot = opt.Disabled ? 0 : c.Hot;
                    c.DrawRect(r, new Color("0f1729").Lerp(new Color("1c2944"), hot));
                    c.DrawRect(r.Grow(-0.5f), current ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, hot), false, 1);
                    var dim = opt.Disabled ? new Color(0.45f, 0.45f, 0.5f) : Colors.White;
                    Ui.Pixel(c, Ui.SupportIcon[x], new Rect2(10, (c.Size.Y - 40) / 2, 40, 40), dim);
                    c.DrawString(Ui.Display, new Vector2(60, 24), x.ToString().ToUpperInvariant(), HorizontalAlignment.Left, -1, 16, opt.Disabled ? Ui.Muted : Ui.Text);
                    c.DrawMultilineString(Ui.Body, new Vector2(60, 43), invalid ? result.Error! : x.Def().Text, HorizontalAlignment.Left, c.Size.X - 140, 14, 2, invalid ? Ui.Red : Ui.TextDim);
                    if (current) c.DrawString(Ui.Caps, new Vector2(0, c.Size.Y / 2 + 5), "EQUIPPED", HorizontalAlignment.Right, c.Size.X - 14, 11, Ui.GoldBright);
                    else Price(c, c.Size.X - 36, c.Size.Y / 2 + 6, x.Def().Cost, poor, 15);
                };
                opt.Click = () => { if (Apply(t, result, "socket")) CloseModal(); };
                grid.AddChild(opt);
            }
            if (equipped is { } cur)
            {
                var remove = Ui.Button($"REMOVE SUPPORT  (+{cur.Def().Cost} GOLD)", () => { if (Apply(t, slot == "a" ? s with { A = null } : s with { B = null }, "remove")) CloseModal(); }, 15);
                remove.CustomMinimumSize = new Vector2(0, 40);
                body.AddChild(remove);
            }
        });
    }

    /// Structured infusion picker: Mastery upgrade, same-school Resonances, and the other unlocked schools' Elements.
    void InfusionPicker(int t)
    {
        var s = board.Pedestals[t];
        var probe = s with { Infusion = s.School == School.Flame ? Spell.TideBasin : Spell.DragonsBreath, A = null, B = null };
        bool passiveOnly = probe.Error != null;
        Spell[] res = passiveOnly ? [] : Unlocked(s.School).Where(x => x != s.Carrier).ToArray();
        School[] hyb = passiveOnly ? [] : level.Schools.Where(x => x != s.School).ToArray();
        bool masteryOnly = res.Length + hyb.Length == 0;
        static float Rows(int n, int cols, float h) => n == 0 ? 0 : (n + cols - 1) / cols is var r ? r * h + (r - 1) * 8 + 10 : 0;
        float w = masteryOnly ? 640 : 1080;
        float h = (masteryOnly ? 258 : 195 + Rows(res.Length, 2, 74) + (hyb.Length > 0 ? 27 + Rows(hyb.Length, 3, 94) : 0)) + (s.Infusion != null ? 52 : 0);
        OpenModal("picker", w, h, body =>
        {
            body.AddThemeConstantOverride("separation", 10);
            body.AddChild(Ui.Label($"INFUSE {s.Def.Name.ToUpperInvariant()}", 22, Ui.Text, Ui.Display, HorizontalAlignment.Center));
            body.AddChild(Ui.Label(passiveOnly ? "MASTERY UPGRADE  ·  FULL POWER" : $"{s.School.Def().Name.ToUpperInvariant()}  ·  FULL DAMAGE & SPEED", 12, Ui.Gold, Ui.Caps));

            // 1. Mastery card (same spell twice)
            var mResult = s with { Infusion = s.Carrier };
            bool mPoor = mResult.Cost - s.Cost > Gold, mCur = s.Mastery;
            var mTile = new Tile { CustomMinimumSize = new Vector2(w - 60, 74), Disabled = mPoor };
            mTile.Paint = c =>
            {
                var r = new Rect2(Vector2.Zero, c.Size);
                float hot = mPoor ? 0 : c.Hot;
                var sc = Pal.Of(s.School, 0);
                c.DrawRect(r, sc with { A = 0.25f + 0.15f * hot });
                c.DrawRect(r.Grow(-0.5f), mCur ? Ui.GoldBright : Ui.Gold.Lerp(Ui.GoldBright, hot), false, 1);
                Ui.Crest(c, s.Carrier, new Rect2(10, 8, 58, 58), mPoor ? new Color(0.45f, 0.45f, 0.5f) : Colors.White);
                c.DrawArc(new Vector2(39, 37), 31, 0, Mathf.Tau, 48, Pal.Of(s.School, 2) with { A = 0.55f }, 1.2f, true);
                string head = $"MASTERY · {s.Def.Mastery.ToUpperInvariant()}";
                c.DrawString(Ui.Display, new Vector2(80, 27), head, HorizontalAlignment.Left, -1, 16, mPoor ? Ui.Muted : Ui.GoldBright);
                float hw = Ui.Display.GetStringSize(head, HorizontalAlignment.Left, -1, 16).X;
                c.DrawString(Ui.Body, new Vector2(80 + hw + 12, 26), $"2× {s.Def.Name}", HorizontalAlignment.Left, -1, 14, Ui.TextDim);
                c.DrawMultilineString(Ui.Body, new Vector2(80, 48), $"{s.Def.MasteryText}.", HorizontalAlignment.Left, c.Size.X - 180, 15, 2, mPoor ? Ui.Muted : Ui.Text);
                if (mCur) c.DrawString(Ui.Caps, new Vector2(0, c.Size.Y / 2 + 5), "EQUIPPED", HorizontalAlignment.Right, c.Size.X - 16, 12, Ui.GoldBright);
                else Price(c, c.Size.X - 42, c.Size.Y / 2 + 6, s.Def.Cost, mPoor, 17);
            };
            mTile.Click = () => { if (Apply(t, mResult, "socket")) CloseModal(); };
            body.AddChild(mTile);

            if (masteryOnly)
                body.AddChild(Ui.Label(passiveOnly ? $"{s.Def.Name} is passive and can only be upgraded with Mastery." : "Other infusions open as more spells are unlocked.",
                    15, Ui.TextDim, null, HorizontalAlignment.Center));
            if (res.Length > 0)
            {
                // 2. Same-school Resonance cards (the other 4 spells in this school)
                var resGrid = new GridContainer { Columns = 2 };
                resGrid.AddThemeConstantOverride("h_separation", 12);
                resGrid.AddThemeConstantOverride("v_separation", 8);
                foreach (var sp in res)
                {
                    var spell = sp;
                    var result = s with { Infusion = spell };
                    bool poor = result.Cost - s.Cost > Gold, current = s.Resonance && s.Infusion == spell;
                    var opt = new Tile { CustomMinimumSize = new Vector2((w - 72) / 2, 74), Disabled = poor };
                    opt.Paint = c =>
                    {
                        var r = new Rect2(Vector2.Zero, c.Size);
                        float hot = poor ? 0 : c.Hot;
                        c.DrawRect(r, new Color("0f1729").Lerp(new Color("1c2944"), hot));
                        c.DrawRect(r.Grow(-0.5f), current ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, hot), false, 1);
                        Ui.Crest(c, spell, new Rect2(10, 9, 56, 56), poor ? new Color(0.45f, 0.45f, 0.5f) : Colors.White);
                        c.DrawString(Ui.Display, new Vector2(76, 26), spell.Def().Name.ToUpperInvariant(), HorizontalAlignment.Left, c.Size.X - 155, 15, poor ? Ui.Muted : Ui.Text);
                        c.DrawMultilineString(Ui.Body, new Vector2(76, 44), $"{spell.Def().Rider}.", HorizontalAlignment.Left, c.Size.X - 155, 14, 2, poor ? Ui.Muted : Ui.TextDim);
                        if (current) c.DrawString(Ui.Caps, new Vector2(0, c.Size.Y / 2 + 5), "EQUIPPED", HorizontalAlignment.Right, c.Size.X - 14, 11, Ui.GoldBright);
                        else Price(c, c.Size.X - 36, c.Size.Y / 2 + 6, spell.Def().Cost, poor, 15);
                    };
                    opt.Click = () => { if (Apply(t, result, "socket")) CloseModal(); };
                    resGrid.AddChild(opt);
                }
                body.AddChild(resGrid);
            }
            if (hyb.Length > 0)
            {
                // 3. Cross-school Hybrid elements (one card per other school, never duplicate trap spells)
                body.AddChild(Ui.Label($"ADD ANOTHER ELEMENT  ·  TRIGGERS AFTER {s.Def.Name.ToUpperInvariant()}  ·  -25% DAMAGE, 25% SLOWER", 12, Ui.TextDim, Ui.Caps));
                var hybGrid = new GridContainer { Columns = 3 };
                hybGrid.AddThemeConstantOverride("h_separation", 12);
                hybGrid.AddThemeConstantOverride("v_separation", 8);
                foreach (var sc in hyb)
                {
                    var school = sc;
                    var foundation = school.Foundation();
                    var result = s with { Infusion = foundation };
                    bool poor = result.Cost - s.Cost > Gold, current = s.Hybrid && s.Infusion?.SchoolOf() == school;
                    int bonusDmg = result.InfusionDamage;
                    string desc = bonusDmg > 0 ? $"+{bonusDmg} dmg · {school.Def().Summary}" : school.Def().Summary;
                    var rx = SelfReaction(s.School, school);
                    string? badge = rx is { } r ? (Ui.Known(Content.Glossary[r.Def().Name]) ? $"✦ {r.Def().Name}" : "✦ New Reaction") : null;
                    Color badgeCol = rx is { } rr && Ui.Known(Content.Glossary[rr.Def().Name]) ? WorldView.ReactColor(rr) : Ui.GoldBright;
                    var opt = new Tile { CustomMinimumSize = new Vector2((w - 84) / 3, 94), Disabled = poor };
                    opt.Paint = c =>
                    {
                        var r = new Rect2(Vector2.Zero, c.Size);
                        float hot = poor ? 0 : c.Hot;
                        c.DrawRect(r, new Color("0f1729").Lerp(new Color("1c2944"), hot));
                        c.DrawRect(r.Grow(-0.5f), current ? Ui.GoldBright : Ui.GoldDim.Lerp(Pal.Of(school, 2), hot), false, 1);
                        Ui.Halo(c, new Vector2(31, 34), 26, Pal.Of(school, 1) * new Color(1, 1, 1, 0.16f + 0.15f * hot));
                        Ui.Pixel(c, Ui.Icon24[school], new Rect2(10, 13, 42, 42), poor ? new Color(0.45f, 0.45f, 0.5f) : Colors.White);
                        c.DrawString(Ui.Display, new Vector2(60, 24), school.Def().Name.ToUpperInvariant(), HorizontalAlignment.Left, -1, 15, poor ? Ui.Muted : Pal.Of(school, 2).Lerp(Ui.Text, 0.35f));
                        if (current) c.DrawString(Ui.Caps, new Vector2(0, 23), "EQUIPPED", HorizontalAlignment.Right, c.Size.X - 12, 11, Ui.GoldBright);
                        else Price(c, c.Size.X - 30, 24, foundation.Def().Cost, poor, 14);
                        c.DrawMultilineString(Ui.Body, new Vector2(60, 42), desc, HorizontalAlignment.Left, c.Size.X - 70, 13, 2, poor ? Ui.Muted : Ui.TextDim);
                        if (badge != null) c.DrawString(Ui.Strong, new Vector2(60, 84), badge, HorizontalAlignment.Left, -1, 13, poor ? Ui.Muted : badgeCol);
                    };
                    opt.Click = () => { if (Apply(t, result, "socket")) CloseModal(); };
                    hybGrid.AddChild(opt);
                }
                body.AddChild(hybGrid);
            }

            if (s.Infusion is { } curInf)
            {
                var none = Ui.Button($"REMOVE INFUSION  (+{curInf.Def().Cost} GOLD)", () => { if (Apply(t, s with { Infusion = null }, "remove")) CloseModal(); }, 15);
                none.CustomMinimumSize = new Vector2(0, 38);
                body.AddChild(none);
            }
        });
    }

    /// Every unlocked spell, grouped by school, for swapping a tower's main spell.
    void CarrierPicker(int t)
    {
        var s = board.Pedestals[t];
        static string Preview(Spell spell, string? error)
        {
            var d = spell.Def();
            string stats = $"{(d.Damage > 0 ? $"{d.Damage} dmg" : "No dmg")} · {Content.Sec(d.Cooldown)}{(d.Range > 0 ? $" · {Content.Tiles(d.Range)} tiles" : "")}";
            return Ui.Link($"[b]{d.Name.ToUpperInvariant()}[/b]  [color=#{Ui.Hex(Ui.TextDim)}]{spell.SchoolOf()} · {d.Verb} · {stats}[/color]\n" +
                (error != null ? $"[color=#{Ui.Hex(Ui.Red)}]{error}.[/color]" : d.Text));
        }
        var schools = level.Schools;
        int rows = schools.Max(x => Unlocked(x).Length);
        OpenModal("picker", Math.Max(600, schools.Length * 98 + 32), 700 - (5 - rows) * 98, body =>
        {
            body.AddChild(Ui.Label("CHANGE MAIN SPELL", 22, Ui.Text, Ui.Display, HorizontalAlignment.Center));
            var note = Ui.Rich("", 15, Ui.Text);
            note.Text = Preview(s.Carrier, null);
            note.CustomMinimumSize = new Vector2(0, 64);
            var grid = new GridContainer { Columns = schools.Length, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            grid.AddThemeConstantOverride("h_separation", 6); grid.AddThemeConstantOverride("v_separation", 6);
            foreach (var school in schools)
            {
                var head = new Control { CustomMinimumSize = new Vector2(92, 28), MouseFilter = MouseFilterEnum.Ignore };
                var sc = school;
                head.Draw += () => head.DrawString(Ui.Display, new Vector2(0, 20), sc.Def().Name.ToUpperInvariant(), HorizontalAlignment.Center, head.Size.X, 13, Pal.Of(sc, 2).Lerp(Ui.Text, 0.3f));
                grid.AddChild(head);
            }
            for (int row = 0; row < rows; row++)
                foreach (var school in schools)
                {
                    var spell = (Spell)((int)school * 5 + row);
                    if (!level.Spells.Contains(spell)) { grid.AddChild(new Control { CustomMinimumSize = new Vector2(92, 92), MouseFilter = MouseFilterEnum.Ignore }); continue; }
                    var result = s with { Carrier = spell, Aim = spell == Spell.EclipseMonolith ? s.Aim : 0 };
                    if (result.Infusion is { } inf) result = result with { Infusion = NormalizeInfusion(result, inf) };
                    if (result.Error != null) result = result with { A = result.A == Support.Split ? null : result.A, B = result.B == Support.Split ? null : result.B };
                    if (result.Error != null && result.Infusion != null && !result.Mastery) result = result with { Infusion = null };
                    bool poor = result.Cost - s.Cost > Gold || result.Error != null, current = s.Carrier == spell;
                    var opt = new Tile { CustomMinimumSize = new Vector2(92, 92), Disabled = poor };
                    opt.Paint = c =>
                    {
                        var r = new Rect2(Vector2.Zero, c.Size);
                        float hot = poor ? 0 : c.Hot;
                        c.DrawRect(r, new Color("0f1729").Lerp(new Color("1c2944"), hot));
                        c.DrawRect(r.Grow(-0.5f), current ? Ui.GoldBright : Ui.GoldDim.Lerp(Ui.GoldBright, hot) with { A = 0.6f + 0.4f * hot }, false, 1);
                        Ui.Crest(c, spell, new Rect2(10, 2, 72, 72), poor ? new Color(0.4f, 0.4f, 0.45f) : Colors.White);
                        if (current) c.DrawString(Ui.Caps, new Vector2(0, 88), "ACTIVE", HorizontalAlignment.Center, c.Size.X, 10, Ui.GoldBright);
                        else Price(c, c.Size.X / 2, 88, TowerCost(spell), poor, 13);
                    };
                    opt.Hovered = () => note.Text = Preview(spell, result.Error);
                    opt.Click = () => { if (Apply(t, result, "socket")) CloseModal(); };
                    grid.AddChild(opt);
                }
            body.AddChild(grid);
            body.AddChild(note);
        });
    }

    string modalKind => modal.Kind;
    void OpenModal(string kind, float w, float h, Action<VBoxContainer> build) => modal.Open(kind, w, h, build, kind == "picker");
    void CloseModal() => modal.Close();

    static Control Row(params Control[] items)
    {
        var h = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        h.AddThemeConstantOverride("separation", 16);
        foreach (var i in items) h.AddChild(i);
        return h;
    }

    void OpenMenu() => OpenModal("menu", 460, 420, body =>
    {
        body.AddChild(Ui.Label("PAUSED", 30, Ui.Text, Ui.Display, HorizontalAlignment.Center));
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        foreach (var (text, act) in new (string, Action)[]
        {
            ("Resume", CloseModal), ("Restart Level", () => Start(level.Id)), ("Grimoire", OpenGrimoire),
            ("Settings", () => Ui.OpenSettings(modal)),
            ("Main Menu", () => { CloseModal(); Exit?.Invoke(); }),
        })
        {
            var b = Ui.Button(text.ToUpperInvariant(), act, 18);
            b.CustomMinimumSize = new Vector2(0, 48);
            body.AddChild(b);
        }
    });

    void OpenDefeat(WaveResult r) => OpenModal("defeat", 600, 390, body =>
    {
        body.AddChild(Ui.Label("DEFEAT", 34, Ui.Red, Ui.Display, HorizontalAlignment.Center));
        var diag = r.Diagnostics().ToArray();
        string summary = $"Wave {r.Wave + 1} broke through." + (diag.Length > 0 ? "\n" + string.Join("\n", diag) : "");
        body.AddChild(Ui.Rich($"[center]{summary}[/center]", 18));
        body.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        body.AddChild(Ui.Label("Your towers remain placed when you retry this wave.", 15, Ui.TextDim, null, HorizontalAlignment.Center));
        body.AddChild(Row(Ui.Button("EDIT & RETRY", CloseModal, 18), Ui.Button("MAIN MENU", () => { CloseModal(); Exit?.Invoke(); }, 18)));
    });

    void OpenComplete(LevelResult r, Save.Best prev, bool desync) => OpenModal("complete", 740, 500, body =>
    {
        body.AddChild(Ui.Label($"{level.Name.ToUpperInvariant()} CLEARED", 34, Ui.GoldBright, Ui.Display, HorizontalAlignment.Center));
        var c = new Control { CustomMinimumSize = new Vector2(0, 230) };
        (Texture2D, string, string, string)[] rows =
        [
            (Ui.Coin, "GOLD SPENT", $"{r.Gold}", prev.Gold == int.MaxValue ? "first clear" : r.Gold < prev.Gold ? "new best" : $"best {prev.Gold}"),
            (Ui.Cast, "CLEAR TIME", Content.Sec(r.Ticks), prev.Ticks == int.MaxValue ? "" : r.Ticks < prev.Ticks ? "new best" : $"best {Content.Sec(prev.Ticks)}"),
            (Ui.Area, "STRUCTURES", $"{r.Footprint}", prev.Footprint == int.MaxValue ? "" : r.Footprint < prev.Footprint ? "new best" : $"best {prev.Footprint}"),
            (Ui.Heart, "LIVES", $"{r.LivesLeft} / {level.Lives}", r.LivesLeft == level.Lives ? "perfect" : ""),
        ];
        c.Draw += () =>
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var (icon, label, value, note) = rows[i];
                float y = 14 + i * 54;
                Ui.Pixel(c, icon, new Rect2(105, y, 30, 30));
                c.DrawString(Ui.Caps, new Vector2(155, y + 23), label, HorizontalAlignment.Left, -1, 16, Ui.TextDim);
                c.DrawString(Ui.Strong, new Vector2(335, y + 25), value, HorizontalAlignment.Left, -1, 26, Ui.Text);
                c.DrawString(Ui.Body, new Vector2(500, y + 24), note, HorizontalAlignment.Left, -1, 18, note.StartsWith("new") || note == "perfect" || note == "first clear" ? Ui.Good : Ui.Muted);
            }
        };
        body.AddChild(c);
        if (desync) body.AddChild(Ui.Label("DESYNC: the headless replay disagrees with what you watched.", 16, Ui.Red, Ui.Strong, HorizontalAlignment.Center));
        body.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var next = Level.All.SkipWhile(x => x != level.Id).Skip(1).FirstOrDefault();
        var buttons = new List<Control> { Ui.Button("REPLAY", () => { CloseModal(); var keep = board; Start(level.Id); board = keep; }, 18) };
        if (next != null) buttons.Add(Ui.Button($"NEXT · {Level.Load(next).Name.ToUpperInvariant()}", () => { CloseModal(); Next?.Invoke(next); }, 18));
        buttons.Add(Ui.Button("MAIN MENU", () => { CloseModal(); Exit?.Invoke(); }, 18));
        body.AddChild(Row([.. buttons]));
    });

    public void OpenGrimoire()
    {
        if (modalKind == "grimoire") CloseModal();
        else Book.Open(modal);
    }

    // ---------- overlay (full-res, above the pixels) ----------

    void Toast(string text) => toasts.Add((text, clock, Ui.GoldBright));
    void Banner(string big, string small) => banner = (big, small, clock);

    readonly HashSet<Vector2I> badgeCells = [];
    void EnemyLabels(Control o)
    {
        if (world == null) return;
        badgeCells.Clear();
        foreach (var e in world.Enemies)
        {
            var p = view.Project(SplatScene.EnemyAt(e, view.Alpha) + Vector3.Up * SplatScene.EnemyHeight(e, view.GameClock));
            if (!new Rect2(Vector2.Zero, o.Size).HasPoint(p)) continue;
            if (e.Hp < e.Def.Hp)
            {
                float width = e.Def.Hp >= 1000 ? 34 : e.Def.Mass > 1 ? 23 : 16;
                var bar = new Rect2(p.X - width / 2, p.Y - 5, width, 2.4f);
                o.DrawRect(bar.Grow(1), new Color("151422"));
                o.DrawRect(bar, new Color("65343e"));
                o.DrawRect(bar with { Size = new Vector2(width * e.Hp / e.Def.Hp, bar.Size.Y) }, new Color("ed9d97"));
            }
            School? status = e.Frozen > 0 || e.Chill > 0 ? School.Frost : e.Burning > 0 ? School.Flame :
                e.Soaked > 0 && !e.Def.Tidebearer ? School.Tide : e.Blighted > 0 ? School.Blight :
                e.Dilated > 0 ? School.Time : e.Bond != 0 ? School.Link : e.Ironclad > 0 ? School.Iron : e.Charged > 0 ? School.Storm : null;
            if (status is { } school && badgeCells.Add((Vector2I)(p / 16f).Floor()))
                o.DrawTextureRect(Ui.Icon16[school], new Rect2(p - new Vector2(6, 20), Vector2.One * 12), false);
        }
    }

    void DrawOverlay()
    {
        var o = overlay;
        EnemyLabels(o);
        if (world?.Enemies.FirstOrDefault(e => e.Def.Key == "king") is { } king)
        {
            var center = new Vector2(o.Size.X * 0.5f, o.Size.Y - 44);
            var boss = new Rect2(center - new Vector2(221, 31), new Vector2(442, 55));
            o.DrawRect(boss, new Color("081320e8"));
            o.DrawRect(boss, Ui.GoldDim, false, 1);
            o.DrawString(Ui.Display, new Vector2(boss.Position.X, center.Y - 6), king.Def.Name,
                HorizontalAlignment.Center, boss.Size.X, 21, Ui.Text);
            var track = new Rect2(center.X - 196, center.Y + 6, 392, 4);
            o.DrawRect(track, new Color("4b2632"));
            o.DrawRect(track with { Size = new Vector2(track.Size.X * king.Hp / king.Def.Hp, 4) },
                king.Ward == 0 ? new Color("c893ff") : new Color("d98572"));
        }
        // Reaction callouts, like the Grimoire's margin notes.
        var boxes = new List<Rect2>();
        foreach (var (r, at, born) in view.Callouts.OrderBy(c => c.Born).TakeLast(4))
        {
            float age = view.GameClock - born, a = Mathf.Clamp(age / 0.12f, 0, 1) * Mathf.Clamp((1.6f - age) / 0.4f, 0, 1);
            var def = r.Def();
            var parts = Recipe(def);
            float size = 17, w = Ui.Display.GetStringSize(def.Name.ToUpperInvariant() + " · ", HorizontalAlignment.Left, -1, (int)size).X + parts.Sum(p => Ui.Display.GetStringSize(p.Text, HorizontalAlignment.Left, -1, (int)size).X) + 56;
            var point = view.Project(at);
            if (!new Rect2(Vector2.Zero, o.Size).HasPoint(point)) continue;
            var p0 = point + new Vector2(0, -34);
            var box = new Rect2(p0.X - w / 2, p0.Y - 44 - age * 10, w, 34);
            box.Position = new Vector2(Mathf.Clamp(box.Position.X, 4, o.Size.X - w - 4), Mathf.Max(4, box.Position.Y));
            while (boxes.Any(b => b.Intersects(box.Grow(3)))) box.Position -= new Vector2(0, 40);
            boxes.Add(box);
            o.DrawLine(new Vector2(box.GetCenter().X, box.End.Y), point, Ui.Gold with { A = 0.7f * a }, 1, true);
            o.DrawRect(box, new Color(0.04f, 0.06f, 0.1f, 0.92f * a));
            o.DrawRect(box.Grow(-0.5f), Ui.Gold with { A = a }, false, 1);
            o.DrawRect(box.Grow(-3.5f), Ui.GoldDim with { A = 0.5f * a }, false, 1);
            Ui.Star(o, new Vector2(box.Position.X, box.GetCenter().Y), 5, Ui.GoldBright with { A = a });
            Ui.Star(o, new Vector2(box.End.X, box.GetCenter().Y), 5, Ui.GoldBright with { A = a });
            float x = box.Position.X + 28;
            o.DrawString(Ui.Display, new Vector2(x, box.Position.Y + 23), def.Name.ToUpperInvariant() + " · ", HorizontalAlignment.Left, -1, (int)size, Ui.Text with { A = a });
            x += Ui.Display.GetStringSize(def.Name.ToUpperInvariant() + " · ", HorizontalAlignment.Left, -1, (int)size).X;
            foreach (var (text, col) in parts)
            {
                o.DrawString(Ui.Display, new Vector2(x, box.Position.Y + 23), text, HorizontalAlignment.Left, -1, (int)size, col with { A = a });
                x += Ui.Display.GetStringSize(text, HorizontalAlignment.Left, -1, (int)size).X;
            }
        }

        // Banner: a title card across the top of the map.
        float ba = clock - banner.Born, fade = Mathf.Clamp(ba / 0.25f, 0, 1) * Mathf.Clamp((3.2f - ba) / 0.6f, 0, 1);
        if (fade > 0 && banner.Big != null)
        {
            float cy = 70;
            var bw = Math.Max(Ui.Display.GetStringSize(banner.Big, HorizontalAlignment.Left, -1, 34).X, Ui.Body.GetStringSize(banner.Small, HorizontalAlignment.Left, -1, 18).X) + 140;
            bw = Math.Min(bw, o.Size.X - 40);
            var r = new Rect2(o.Size.X / 2 - bw / 2, cy - 44, bw, banner.Small == "" ? 64 : 96);
            o.DrawRect(r, new Color(0.03f, 0.05f, 0.09f, 0.85f * fade));
            o.DrawLine(r.Position, new Vector2(r.End.X, r.Position.Y), Ui.Gold with { A = fade }, 1);
            o.DrawLine(new Vector2(r.Position.X, r.End.Y), r.End, Ui.Gold with { A = fade }, 1);
            Ui.Star(o, new Vector2(r.GetCenter().X, r.Position.Y), 6, Ui.GoldBright with { A = fade });
            o.DrawString(Ui.Display, new Vector2(r.Position.X, cy + 4), banner.Big, HorizontalAlignment.Center, bw, 34, Ui.Text with { A = fade });
            if (banner.Small != "") o.DrawString(Ui.Body, new Vector2(r.Position.X + 20, cy + 37), banner.Small, HorizontalAlignment.Center, bw - 40, 18, Ui.TextDim with { A = fade });
        }

        if (Prep && !modal.Visible && fan == null)
        {
            string? hint = tool != Tool.None ? "Click a road tile to place or remove · Right-click cancels"
                : brush is { } b ? (view.Hover >= 0 && board.Pedestals.ContainsKey(view.Hover) ? null : $"Click a glowing pad to build {b.Def().Name} · click a tower to infuse · Right-click cancels")
                : selected < 0 && board.Pedestals.Count == 0 && wave == 0 ? "Select a school below, then click a glowing pad to build"
                : null;
            if (hint != null)
            {
                float hw = Ui.Body.GetStringSize(hint, HorizontalAlignment.Left, -1, 16).X + 56;
                var pill = new Rect2(o.Size.X / 2 - hw / 2, o.Size.Y - 46, hw, 32);
                o.DrawRect(pill, new Color(0.03f, 0.05f, 0.09f, 0.82f));
                o.DrawRect(pill.Grow(-0.5f), Ui.GoldDim, false, 1);
                Ui.Star(o, new Vector2(pill.Position.X + 18, pill.GetCenter().Y), 4, Ui.Gold);
                o.DrawString(Ui.Body, new Vector2(pill.Position.X + 34, pill.Position.Y + 21), hint, HorizontalAlignment.Left, -1, 16, Ui.Text);
            }
        }
        if (view.Hover >= 0 && view.Hover != selected && brush == null) Loadout(o, view.Hover);
        PriceTag(o);

        for (int i = 0; i < toasts.Count; i++)
        {
            var (text, born, col) = toasts[i];
            float a = Mathf.Clamp((2.6f - (clock - born)) / 0.5f, 0, 1);
            var size = Ui.Strong.GetStringSize(text, HorizontalAlignment.Left, -1, 17);
            var r = new Rect2(o.Size.X / 2 - size.X / 2 - 20, o.Size.Y - 100 - i * 46, size.X + 40, 38);
            o.DrawRect(r, new Color(0.05f, 0.03f, 0.03f, 0.9f * a));
            o.DrawRect(r.Grow(-0.5f), Ui.Red with { A = a }, false, 1);
            o.DrawString(Ui.Strong, new Vector2(r.Position.X, r.Position.Y + 25), text, HorizontalAlignment.Center, r.Size.X, 17, col with { A = a });
        }

        if (paused && world != null) o.DrawString(Ui.Display, new Vector2(0, o.Size.Y / 2), "PAUSED", HorizontalAlignment.Center, o.Size.X, 48, Ui.Text with { A = 0.8f });
        HoverCard(o);
    }

    // What a click here would do and cost, shown at the pad before clicking.
    void PriceTag(Control o)
    {
        if (!Prep || brush is not { } b || view.Hover < 0 || level.Map[view.Hover] != Terrain.Pad) return;
        var cur = board.Pedestals.GetValueOrDefault(view.Hover);
        var inf = cur == null ? b : NormalizeInfusion(cur, b);
        if (cur != null && cur.Infusion == inf) return;
        var next = cur == null ? new Socket(b) : cur with { Infusion = inf };
        var at = view.Project(view.Tile(view.Hover) + Vector3.Up * (cur == null ? 2.1f : 2.5f));
        if (next.Error != null)
        {
            const string blocked = "CANNOT INFUSE";
            float bw = Ui.Caps.GetStringSize(blocked, HorizontalAlignment.Left, -1, 12).X + 28;
            var errBox = new Rect2(Mathf.Clamp(at.X - bw / 2, 4, o.Size.X - bw - 4), Mathf.Max(4, at.Y - 34), bw, 34);
            o.DrawRect(errBox, new Color(0.05f, 0.03f, 0.04f, 0.92f));
            o.DrawRect(errBox.Grow(-0.5f), Ui.Red, false, 1);
            o.DrawString(Ui.Caps, new Vector2(errBox.Position.X, errBox.Position.Y + 22), blocked, HorizontalAlignment.Center, bw, 12, Ui.Red);
            return;
        }
        int cost = next.Cost - (cur?.Cost ?? 0);
        string verb = cur == null ? "BUILD"
            : next.Mastery ? "MASTERY"
            : next.Resonance ? "RESONANCE"
            : $"+ {inf.SchoolOf().Def().Name.ToUpperInvariant()}";
        float tw = Ui.Caps.GetStringSize(verb, HorizontalAlignment.Left, -1, 12).X;
        string numText = cost < 0 ? $"+{-cost}" : cost.ToString();
        float nw = Ui.Strong.GetStringSize(numText, HorizontalAlignment.Left, -1, 19).X, w = 16 + 22 + nw + 12 + tw + 14;
        var box = new Rect2(Mathf.Clamp(at.X - w / 2, 4, o.Size.X - w - 4), Mathf.Max(4, at.Y - 34), w, 34);
        bool poor = cost > Gold;
        o.DrawRect(box, new Color(0.03f, 0.05f, 0.09f, 0.92f));
        o.DrawRect(box.Grow(-0.5f), poor ? Ui.Red : Pal.Of(inf.SchoolOf(), 2), false, 1);
        if (cost < 0)
        {
            Ui.Pixel(o, Ui.Coin, new Rect2(box.Position.X + 14, box.Position.Y + 9, 16, 16));
            o.DrawString(Ui.Strong, new Vector2(box.Position.X + 35, box.Position.Y + 24), numText, HorizontalAlignment.Left, -1, 19, Ui.Good);
        }
        else Price(o, box.Position.X + 16 + (22 + nw) / 2, box.Position.Y + 24, cost, poor, 19);
        o.DrawString(Ui.Caps, new Vector2(box.End.X - 14 - tw, box.Position.Y + 22), verb, HorizontalAlignment.Left, -1, 12, poor ? Ui.Red : Ui.Text);
    }

    // Name-plate over a tower: main spell, infusion, then its two support sockets.
    void Loadout(Control o, int t)
    {
        if (!(world?.Board ?? board).Pedestals.TryGetValue(t, out var s)) return;
        const float icon = 30, gap = 6;
        var at = view.Project(view.Tile(t) + Vector3.Up * 2.35f);
        float w = gap + (icon + gap) * 4 + 22;
        var box = new Rect2(Mathf.Clamp(at.X - w / 2, 4, o.Size.X - w - 4), Mathf.Max(4, at.Y - icon - 12), w, icon + 12);
        o.DrawRect(box, new Color(0.03f, 0.05f, 0.09f, 0.9f));
        o.DrawRect(box.Grow(-0.5f), Pal.Of(s.School, 1), false, 1);
        float x = box.Position.X + gap, y = box.Position.Y + 6;
        void Cell(Texture2D? tex, Spell? spell = null, bool mastery = false)
        {
            var r = new Rect2(x, y, icon, icon);
            if (spell is { } sp) Ui.Crest(o, sp, r.Grow(3));
            else if (tex != null) Ui.Pixel(o, tex, r);
            else o.DrawRect(r.Grow(-5), Ui.GoldDim with { A = 0.7f }, false, 1);
            if (mastery) o.DrawRect(r.Grow(1), Ui.GoldBright, false, 1);
            x += icon + gap;
        }
        Cell(null, s.Carrier);
        if (s.Hybrid && s.Infusion is { } hyb) Cell(Ui.Icon24[hyb.SchoolOf()]);
        else Cell(null, s.Infusion, s.Mastery);
        o.DrawLine(new Vector2(x + 4, y + 2), new Vector2(x + 4, y + icon - 2), Ui.GoldDim, 1);
        x += 14;
        Cell(s.A is { } a ? Ui.SupportIcon[a] : null);
        Cell(s.B is { } b ? Ui.SupportIcon[b] : null);
    }

    static readonly Dictionary<string, School> Words = new()
    {
        ["Wet"] = School.Tide, ["Tide"] = School.Tide, ["Storm"] = School.Storm, ["Flame"] = School.Flame, ["Frost"] = School.Frost, ["Ice"] = School.Frost,
        ["Frozen"] = School.Frost, ["Burning"] = School.Flame, ["Iron"] = School.Iron, ["Ironclad"] = School.Iron, ["Mire"] = School.Blight,
        ["Force"] = School.Force, ["Astral"] = School.Astral, ["Bound"] = School.Link, ["Echoed"] = School.Time, ["Steam"] = School.Tide,
        ["Pitch"] = School.Flame, ["Absolute"] = School.Frost, ["Zero"] = School.Frost, ["Stone"] = School.Iron, ["Wall"] = School.Iron, ["3"] = School.Frost,
    };

    static (string Text, Color Col)[] Recipe(ReactionDef r) =>
        r.Recipe.ToUpperInvariant().Split(' ').Select((w, i) =>
        {
            var key = Words.Keys.FirstOrDefault(k => k.ToUpperInvariant() == w);
            return (w + " ", key != null ? Pal.Of(Words[key], 2) : Ui.TextDim);
        }).ToArray();

    void HoverCard(Control o)
    {
        if (world == null || view.Hover < 0) return;
        var m = o.GetLocalMousePosition();
        Enemy? e = null;
        float nearest = 22 * 22;
        foreach (var enemy in world.Enemies)
        {
            var body = SplatScene.EnemyAt(enemy, view.Alpha) + Vector3.Up * (SplatScene.EnemyHeight(enemy, view.GameClock) * 0.58f);
            float distance = view.Project(body).DistanceSquaredTo(m);
            if (!enemy.Dead && distance < nearest) { e = enemy; nearest = distance; }
        }
        var lines = new List<(string, Color)>();
        string title;
        if (e != null)
        {
            title = $"{e.Def.Name.ToUpperInvariant()}  {e.Hp}/{e.Def.Hp}";
            if (e.Armor > 0 || e.Def.Armor > 0) lines.Add(($"Armor {e.Armor}{(e.Armor < e.Def.Armor ? $" (of {e.Def.Armor})" : "")}", Ui.TextDim));
            foreach (var (name, ticks, s) in new (string, int, School)[]
            {
                ("Soaked", e.Def.Tidebearer ? 0 : e.Soaked, School.Tide), ("Burning", e.Burning, School.Flame), ("Charged", e.Charged, School.Storm), ("Frozen", e.Frozen, School.Frost),
                ($"Chilled ×{e.Chill}", e.ChillT, School.Frost), ("Ironclad", e.Ironclad, School.Iron), ("Blighted", e.Blighted, School.Blight), ("Bound", e.BondT, School.Link),
                ("Dilated", e.Dilated, School.Time), ($"Illuminated ×{e.Lum}", e.LumT, School.Astral), ("Grounded", e.Grounded, School.Force),
                ($"Stasis, holding {e.Held}", e.Stasis, School.Time), ("Anchored", e.AnchorT, School.Time), ("Putrid", e.Rot, School.Blight), ("Pinned", e.Pinned, School.Iron),
            })
                if (ticks > 0) lines.Add(($"{name} {Content.Sec(ticks)}", Pal.Of(s, 2)));
            if (e.Echo > 0) lines.Add(($"Echoed ×{e.Echo}", Pal.Of(School.Time, 2)));
            if (e.RedHot) lines.Add(("Red-Hot", new Color("ff8a3a")));
            if (e.Braced) lines.Add(("Braced", Pal.Of(School.Force, 2)));
            if (e.Entomber != null) lines.Add(("Entombed", Pal.Of(School.Frost, 2)));
            if (e.Frozen > 0 && e.Cracks > 0) lines.Add(($"Cracked ×{e.Cracks} of {Content.BrittleHits}", Pal.Of(School.Frost, 2)));
            if (e.Martyr is { Dead: false } knot) lines.Add(($"Knotted to {knot.Def.Name}", Pal.Of(School.Link, 2)));
            lines.Add((e.Def.Rule, Ui.TextDim));
        }
        else
        {
            int t = view.Hover;
            foreach (var (name, ticks, school) in new (string, int, School)[]
            {
                ("Steam", world.Steam[t], School.Tide), ("Miasma", world.Miasma[t], School.Blight), ("Scalding cloud", world.Scald[t], School.Force),
                ("Iron Spike", world.Spike[t], School.Iron), (world.Barbed[t] ? "Barbed Caltrops" : "Caltrops", world.Caltrop[t], School.Iron),
                ("Charged ground", world.Static[t], School.Storm), ("Prism", world.Prism[t], School.Frost), ("Humid air (conducts)", world.Humid[t], School.Tide),
            })
                if (ticks != 0) lines.Add(($"{name}{(ticks > 0 ? $" {Content.Sec(ticks)}" : "")}", Pal.Of(school, 2)));
            if (world.Surf[t] != Surface.Dry) lines.Insert(0, ($"{world.Surf[t]} {(world.SurfT[t] == 0 ? "(permanent)" : Content.Sec(world.SurfT[t]))}", Ui.Text));
            if (world.Twin[t] >= 0) lines.Add(("Linked tile (Twin Waystone)", Pal.Of(School.Link, 2)));
            if (lines.Count == 0) return;
            title = "GROUND";
        }
        var at = o.GetLocalMousePosition() + new Vector2(22, 18);
        float w = Math.Max(220, lines.Append((title, Ui.Text)).Max(l => Ui.Body.GetStringSize(l.Item1, HorizontalAlignment.Left, -1, 16).X) + 40), h = 40 + lines.Count * 23;
        at = new Vector2(Mathf.Min(at.X, o.Size.X - w - 6), Mathf.Min(at.Y, o.Size.Y - h - 6));
        var box = new Rect2(at, new Vector2(w, h));
        o.DrawRect(box, new Color(0.04f, 0.06f, 0.1f, 0.94f));
        o.DrawRect(box.Grow(-0.5f), Ui.Gold, false, 1);
        o.DrawString(Ui.Display, at + new Vector2(14, 26), title, HorizontalAlignment.Left, w - 28, 15, Ui.Text);
        for (int i = 0; i < lines.Count; i++)
            o.DrawString(Ui.Body, at + new Vector2(14, 50 + i * 23), lines[i].Item1, HorizontalAlignment.Left, w - 28, 16, lines[i].Item2);
    }

    // ---------- dev: drive the real input path (keys, clicks) through a whole level ----------

    public Vector2 PadScreen(int x, int y) => map.GetGlobalTransform() * view.Project(view.Tile(y * level.W + x));
    public bool IsPrep => Prep && !modal.Visible;
    public bool IsDone => done;

    // ---------- dev: drop into a mid-wave moment (for screenshots and showcases) ----------

    public void Showcase(Solution s, int waveIndex, double seconds, Vector2I? select, float[]? cam = null)
    {
        waveIndex = Math.Clamp(waveIndex, 0, level.Waves.Length - 1);
        if (s.For(waveIndex).Error(level, waveIndex) is { } err && !err.StartsWith("costs")) { GD.PushError($"showcase board: {err}"); return; }
        board = s.For(waveIndex).Clone();
        wave = waveIndex;
        foreach (var (start, layout) in s.From)
            if (start <= wave) solution.From[start] = layout.Clone();
        for (int i = 0; i < waveIndex; i++)
            results.Add(Run.Wave(level, i, solution.For(i), Lives));
        world = new World(level, wave, board, Lives);
        int ticks = (int)(seconds * Content.Tps);
        for (int i = 0; i < ticks && !world.Done; i++) { world.Step(); if (i > ticks - Content.Tps) { Discover(world.Fx); view.Absorb(world); } }
        selected = select is { } xy && xy.X >= 0 && xy.X < level.W && xy.Y >= 0 && xy.Y < level.H
            ? xy.Y * level.W + xy.X : -1;
        if (cam is [var y, var p, var z])
            view.SetView(y, p, z, selected >= 0 ? view.Tile(selected) + Vector3.Up * 0.6f : null);
        banner = ("", "", -99);
    }
}
