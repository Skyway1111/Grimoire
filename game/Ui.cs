using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Grimoire;

/// The look: navy panels and hairline gold. Cinzel names things, Source Sans says what they do, Cormorant italics are lore only.
public static class Ui
{
    public static readonly Color Bg = new("0a0e18"), Panel = new("0d1322f2"), PanelHi = new("16203a"), Gold = new("c9a45c"), GoldDim = new("6e5733"),
        GoldBright = new("f2d796"), Text = new("ece2c8"), TextDim = new("a39c86"), Muted = new("5f5a4e"), Red = new("e05050"), Good = new("8ee0a0");

    public static Font Display = null!, Body = null!, Strong = null!, Caps = null!, Flavor = null!;
    public static Theme Theme = null!;

    public static StyleBoxFlat Box(Color bg, Color border, int bw = 1, int padX = 14, int padY = 6) => new()
    {
        BgColor = bg, BorderColor = border, BorderWidthLeft = bw, BorderWidthTop = bw, BorderWidthRight = bw, BorderWidthBottom = bw,
        ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY,
    };

    public static void Init()
    {
        FontFile Load(string f) { var ff = new FontFile { SubpixelPositioning = TextServer.SubpixelPositioning.OneQuarter }; ff.LoadDynamicFont($"res://fonts/{f}"); return ff; }
        Font Var(FontFile f, int wght, int spacing = 0) => new FontVariation { BaseFont = f, VariationOpentype = new() { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), wght } }, SpacingGlyph = spacing };
        var sans = Load("SourceSans3.ttf");
        Display = Var(Load("Cinzel.ttf"), 650, 1);
        Body = Var(sans, 400);
        Strong = Var(sans, 650);
        Caps = Var(sans, 650, 1);
        Flavor = Var(Load("CormorantItalic.ttf"), 500);

        Theme = new Theme { DefaultFont = Body, DefaultFontSize = 17 };
        Theme.SetColor("font_color", "Label", Text);
        Theme.SetStylebox("normal", "Button", Box(new Color("111a2c"), GoldDim));
        Theme.SetStylebox("hover", "Button", Box(new Color("1a2640"), Gold));
        Theme.SetStylebox("pressed", "Button", Box(new Color("223050"), GoldBright));
        Theme.SetStylebox("disabled", "Button", Box(new Color("0e1420"), new Color("2a2a2a")));
        Theme.SetStylebox("focus", "Button", Box(Colors.Transparent, GoldBright, 2));
        foreach (var k in new[] { "font_color", "font_focus_color" }) Theme.SetColor(k, "Button", Text);
        foreach (var k in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) Theme.SetColor(k, "Button", GoldBright);
        Theme.SetColor("font_disabled_color", "Button", Muted);
        Theme.SetFont("font", "Button", Display);
        Theme.SetFontSize("font_size", "Button", 17);
        Theme.SetStylebox("panel", "TooltipPanel", Box(Panel, Gold));
        Theme.SetFontSize("font_size", "TooltipLabel", 15);
        Theme.SetColor("font_color", "TooltipLabel", Text);
    }

    public static Label Label(string text, int size = 17, Color? color = null, Font? font = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) l.AddThemeColorOverride("font_color", c);
        if (font != null) l.AddThemeFontOverride("font", font);
        return l;
    }

    /// Prose. Every glossary word in it is coloured and opens its card on hover; [b] is a small-caps label, [i] is lore.
    public static RichTextLabel Rich(string text, int size = 17, Color? color = null, int depth = 0)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Pass,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Text = Link(text) };
        r.AddThemeFontOverride("normal_font", Body);
        r.AddThemeFontOverride("italics_font", Flavor);
        r.AddThemeFontOverride("bold_font", Caps);
        r.AddThemeFontSizeOverride("normal_font_size", size);
        r.AddThemeFontSizeOverride("bold_font_size", size - 3);
        r.AddThemeFontSizeOverride("italics_font_size", size + 3);
        r.AddThemeConstantOverride("line_separation", 3);
        r.AddThemeColorOverride("default_color", color ?? Text);
        r.MetaHoverStarted += m => Tips.I.Hover(Uri.UnescapeDataString(m.AsString()), true, depth, r);
        r.MetaHoverEnded += m => Tips.I.Hover(Uri.UnescapeDataString(m.AsString()), false, depth, r);
        r.MetaClicked += m => { Tips.I.Clear(); Sfx.Play("ui_click", -6); Tips.Open?.Invoke(Uri.UnescapeDataString(m.AsString())); };
        return r;
    }

    public static Button Button(string text, Action click, int size = 17)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        b.AddThemeFontSizeOverride("font_size", size);
        b.Pressed += () => { Sfx.Play("ui_click", -6); click(); };
        b.MouseEntered += () => Sfx.Play("ui_hover", -12);
        return b;
    }

    static readonly (string Key, string Act)[] Bindings =
    [
        ("1 – 0", "Open school / cycle spells"),
        ("Space", "Start or retry wave"),
        ("R", "Retry current wave"),
        ("P / F", "Pause / Cycle speed"),
        ("G", "Open Grimoire"),
        ("Right-click", "Sell tower / Cancel"),
        ("Right-drag", "Orbit camera (Shift: pan)"),
        ("Scroll / Home", "Zoom / Reset camera"),
    ];

    public static void OpenSettings(Modal modal, Action? onReset = null)
    {
        bool armed = false;
        modal.Open("settings", 520, onReset != null ? 550 : 490, body =>
        {
            body.AddChild(Label("SETTINGS", 28, Text, Display, HorizontalAlignment.Center));
            Button? soundBtn = null;
            soundBtn = Button(Save.D.Muted ? "SOUND: OFF" : "SOUND: ON", () =>
            {
                Save.D.Muted = !Save.D.Muted;
                Sfx.Muted = Save.D.Muted;
                Save.Write();
                soundBtn!.Text = Save.D.Muted ? "SOUND: OFF" : "SOUND: ON";
            }, 17);
            soundBtn.CustomMinimumSize = new Vector2(0, 44);
            body.AddChild(soundBtn);

            body.AddChild(Label("CONTROLS", 13, Gold, Caps, HorizontalAlignment.Center));
            var list = new Control { CustomMinimumSize = new Vector2(0, Bindings.Length * 28), MouseFilter = Control.MouseFilterEnum.Ignore };
            list.Draw += () =>
            {
                for (int i = 0; i < Bindings.Length; i++)
                {
                    float y = i * 28 + 20;
                    list.DrawString(Strong, new Vector2(8, y), Bindings[i].Key, HorizontalAlignment.Left, -1, 15, GoldBright);
                    list.DrawString(Body, new Vector2(0, y), Bindings[i].Act, HorizontalAlignment.Right, list.Size.X - 8, 15, TextDim);
                }
            };
            body.AddChild(list);

            if (onReset != null)
            {
                Button? resetBtn = null;
                resetBtn = Button("RESET PROGRESS", () =>
                {
                    if (!armed) { armed = true; resetBtn!.Text = "CLICK AGAIN TO RESET"; return; }
                    Save.D.Best.Clear();
                    Save.D.Discovered.Clear();
                    Save.Write();
                    modal.Close();
                    onReset();
                }, 15);
                resetBtn.CustomMinimumSize = new Vector2(0, 40);
                body.AddChild(resetBtn);
            }

            var close = Button("CLOSE", modal.Close, 16);
            close.CustomMinimumSize = new Vector2(0, 42);
            body.AddChild(close);
        }, true);
    }

    public static string Hex(Color c) => c.ToHtml(false);

    // ---------- glossary: a capitalised game word, singular or plural, is a link wherever it is written ----------

    static readonly Regex Words = new($@"(?<![=\w])({string.Join("|", Content.Terms.Select(t => Regex.Escape(t.Name)).OrderByDescending(n => n.Length))})(?=s?(?!\w|\[/color\]\[/url\]))");
    static readonly Dictionary<Term, Term[]> refs = [];

    public static bool Known(Term t) => t.Kind != Kind.Law || Save.D.Discovered.Contains(((Reaction)t.Index).ToString());
    public static Color Tint(Term t) => t.Kind switch
    {
        Kind.Law => WorldView.ReactColor((Reaction)t.Index),
        Kind.Support => Pal.SupportColor[t.Index],
        Kind.Foe => new Color("f0a898"),
        Kind.Rule => GoldBright,
        _ => t.Tint is { } s ? Pal.Of(s, 2) : new Color("dfe8f0"),
    };
    /// A term as BBCode: its colour, and a link that opens its card. A law not yet witnessed stays ???.
    public static string Ref(Term t, string? shown = null) =>
        Known(t) ? $"[url={Uri.EscapeDataString(t.Name)}][color=#{Hex(Tint(t))}]{shown ?? t.Name}[/color][/url]" : $"[color=#{Hex(Muted)}]???[/color]";
    public static string Ref(string term, string? shown = null) => Ref(Content.Glossary[term], shown);
    public static string Link(string text) => Words.Replace(text, m => Ref(m.Value));
    /// Every other entry that speaks of this one, and for a school the laws it has a hand in.
    public static Term[] Refs(Term t)
    {
        bool Law(Term o) => t.Kind == Kind.School && o.Kind == Kind.Law && Content.Reactions[o.Index] is var r && ((int)r.A == t.Index || (int?)r.B == t.Index);
        if (!refs.TryGetValue(t, out var found))
            refs[t] = found = Content.Terms.Where(o => o != t && (Law(o) || Words.Matches($"{o.Sub}. {o.Text}").Any(m => m.Value == t.Name))).ToArray();
        return found;
    }

    public static readonly string[] KindName = ["Reactions", "Schools", "Spells", "Statuses", "Supports", "Enemies", "Mechanics"];

    /// The glossary card: who it is, what it does in numbers, and everything else that touches it.
    public static Control TermCard(Term t, float width, int depth)
    {
        bool known = Known(t);
        var tint = known ? Tint(t) : Muted;
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        box.AddThemeConstantOverride("separation", 8);
        var head = new Control { CustomMinimumSize = new Vector2(width, 44), MouseFilter = Control.MouseFilterEnum.Ignore };
        head.Draw += () =>
        {
            float x = 26;
            var dim = known ? Colors.White : new Color(0, 0, 0, 0.75f);
            switch (t.Kind)
            {
                case Kind.School: Pixel(head, Icon24[(School)t.Index], new Rect2(0, 2, 40, 40)); x = 50; break;
                case Kind.Spell: Crest(head, (Spell)t.Index, new Rect2(-2, -2, 46, 46)); x = 50; break;
                case Kind.Support: Pixel(head, SupportIcon[(Support)t.Index], new Rect2(2, 4, 36, 36)); x = 50; break;
                case Kind.Law:
                    var law = Content.Reactions[t.Index];
                    Pixel(head, Icon24[law.A], new Rect2(0, 4, 36, 36), dim);
                    if (law.B is { } second) Pixel(head, Icon24[second], new Rect2(30, 4, 36, 36), dim); else Star(head, new Vector2(48, 22), 10, known ? Gold : Muted);
                    x = 78; break;
                case Kind.Foe:
                    var tex = Sprites.Of(Content.Enemies.Values.ElementAt(t.Index))[0];
                    float k = Mathf.Min(40f / tex.GetWidth(), 40f / tex.GetHeight());
                    Pixel(head, tex, new Rect2(20 - tex.GetWidth() * k / 2, 42 - tex.GetHeight() * k, tex.GetWidth() * k, tex.GetHeight() * k)); x = 50; break;
                default: Star(head, new Vector2(10, 14), 8, tint); break;
            }
            head.DrawString(Display, new Vector2(x, 20), known ? t.Name.ToUpperInvariant() : "???", HorizontalAlignment.Left, -1, 19, tint);
            head.DrawString(Caps, new Vector2(x, 39), known ? t.Sub.ToUpperInvariant() : "??? + ???", HorizontalAlignment.Left, width - x, 12, TextDim);
        };
        box.AddChild(head);
        if (!known) { box.AddChild(Rich("Undiscovered. Combine spells in battle to unlock.", 16, Muted)); return box; }
        box.AddChild(Rich(t.Text, 16, depth: depth));
        var seen = Refs(t).GroupBy(o => o.Kind).OrderBy(g => g.Key)
            .Select(g => $"[b]{KindName[(int)g.Key].ToUpperInvariant()}[/b]  {string.Join($"[color=#{Hex(Muted)}] · [/color]", g.Select(o => Ref(o)))}").ToArray();
        if (seen.Length > 0)
        {
            var rule = new Control { CustomMinimumSize = new Vector2(width, 5), MouseFilter = Control.MouseFilterEnum.Ignore };
            rule.Draw += () => rule.DrawLine(new Vector2(0, 2), new Vector2(rule.Size.X, 2), GoldDim with { A = 0.6f }, 1);
            box.AddChild(rule);
            box.AddChild(Rich(string.Join("\n", seen), 15, TextDim, depth));
        }
        return box;
    }

    /// Pixel glyphs for numbers in the HUD.
    static readonly Dictionary<char, Color> GlyphPal = new()
    {
        ['k'] = Pal.Ink, ['Y'] = new("f0c040"), ['y'] = new("a87a20"), ['W'] = new("fff4c0"), ['R'] = new("e04040"), ['r'] = new("8a1f2a"),
        ['w'] = new("cfc4a4"), ['G'] = new("f2d796"),
    };
    public static readonly Texture2D Coin = Pix.Ascii([
        "..kkkkk..", ".kYYYYyk.", "kYWYYYYyk", "kYWYYYYyk", "kYYYYYYyk", "kYYYYYyyk", "kyYYYyyyk", ".kyyyyyk.", "..kkkkk.."], GlyphPal).Tex();
    public static readonly Texture2D Heart = Pix.Ascii([
        ".kk...kk.", "kRRk.kRRk", "kRWRkRRRk", "kRRRRRRrk", "kRRRRRRrk", ".kRRRRrk.", "..kRRrk..", "...krk...", "....k...."], GlyphPal).Tex();
    public static readonly Texture2D Dmg = Pix.Ascii([
        "....w....", ".w..w..w.", "..w.w.w..", "...www...", "wwwwGwwww", "...www...", "..w.w.w..", ".w..w..w.", "....w...."], GlyphPal).Tex();
    public static readonly Texture2D Cast = Pix.Ascii([
        ".wwwwwww.", ".w.....w.", "..w...w..", "...w.w...", "....w....", "...w.w...", "..w.G.w..", ".wGGGGGw.", ".wwwwwww."], GlyphPal).Tex();
    public static readonly Texture2D RangeG = Pix.Ascii([
        "...www...", ".ww...ww.", ".w.....w.", "w.......w", "w...G...w", "w.......w", ".w.....w.", ".ww...ww.", "...www..."], GlyphPal).Tex();
    public static readonly Texture2D Area = Pix.Ascii([
        "....w....", "...www...", "..w.w.w..", ".ww...ww.", "www.G.www", ".ww...ww.", "..w.w.w..", "...www...", "....w...."], GlyphPal).Tex();

    public static readonly Dictionary<School, Texture2D> Icon24 = Content.AllSchools.ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 24).Tex());
    public static readonly Dictionary<School, Texture2D> Icon16 = Content.AllSchools.ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 16).Tex());
    public static readonly Dictionary<Support, Texture2D> SupportIcon = Enum.GetValues<Support>().ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 16).Tex());

    /// Each spell's crest as rendered by --icons into icons/, at three sizes so it is drawn crisp wherever it appears.
    /// A spell without a rendered crest shows its school's sigil.
    static readonly Dictionary<Spell, Texture2D[]> crests = Content.AllSpells.ToDictionary(s => s, s =>
    {
        string path = ProjectSettings.GlobalizePath($"res://icons/{s.Key()}.png");
        if (!System.IO.File.Exists(path)) return [Icon24[s.SchoolOf()]];
        var full = Image.LoadFromFile(path);
        return new[] { 48, 96, 128, full.GetWidth() }.Select(n =>
        {
            var img = (Image)full.Duplicate();
            if (n != img.GetWidth()) img.Resize(n, n, Image.Interpolation.Lanczos);
            return (Texture2D)ImageTexture.CreateFromImage(img);
        }).ToArray();
    });
    public static Texture2D SpellIcon(Spell s) => crests[s][^1];
    /// Draws a spell's crest into r, from the smallest rendering that fills it.
    public static void Crest(CanvasItem c, Spell s, Rect2 r, Color? mod = null) =>
        c.DrawTextureRect(crests[s].FirstOrDefault(t => t.GetWidth() >= r.Size.X * 0.9f) ?? crests[s][^1], r, false, mod ?? Colors.White);
    public static readonly Texture2D Glow = MakeGlow();

    static Texture2D MakeGlow()
    {
        var p = new Pix(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).Length() / 32f;
                p.Img.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Max(0, 1 - d), 2.2f)));
            }
        var t = p.Tex();
        return t;
    }

    /// Four-point star used as the ornament everywhere (✦).
    public static void Star(CanvasItem c, Vector2 at, float r, Color col)
    {
        c.DrawColoredPolygon([at + new Vector2(0, -r), at + new Vector2(r * 0.28f, -r * 0.28f), at + new Vector2(r, 0), at + new Vector2(r * 0.28f, r * 0.28f),
            at + new Vector2(0, r), at + new Vector2(-r * 0.28f, r * 0.28f), at + new Vector2(-r, 0), at + new Vector2(-r * 0.28f, -r * 0.28f)], col);
    }

    /// Hairline that fades out toward both ends, with a star at its centre.
    public static void Rule(CanvasItem c, Vector2 a, Vector2 b, Color col, bool star = true)
    {
        int n = 24;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1f) / n, k = 1 - Mathf.Abs((t0 + t1) - 1);
            c.DrawLine(a.Lerp(b, t0), a.Lerp(b, t1), col with { A = col.A * k }, 1);
        }
        if (star) Star(c, a.Lerp(b, 0.5f), 4, col);
    }

    public static void Pixel(CanvasItem c, Texture2D t, Rect2 r, Color? mod = null) => c.DrawTextureRect(t, r, false, mod ?? Colors.White);
    public static void Halo(CanvasItem c, Vector2 at, float r, Color col) => c.DrawTextureRect(Glow, new Rect2(at - Vector2.One * r, Vector2.One * 2 * r), false, col);
}

/// Glossary cards. Hovering a linked word opens its card beside the paragraph, where it stays while the pointer is in that
/// paragraph or the card; the card's own words open the next one, as deep as the reader goes.
public partial class Tips : Control
{
    public static Tips I = null!;
    /// Clicking a word turns to its page in the Grimoire.
    public static Action<string>? Open;
    const float W = 392, Dwell = 0.14f, Grace = 0.28f;

    readonly List<(string Term, PanelContainer Card, Control From, float Y)> cards = [];
    (string Term, int Depth, Control From)? hot;
    float dwell, grace;

    public bool Busy => cards.Count > 0 || hot != null;

    public override void _Ready()
    {
        I = this;
        Theme = Ui.Theme;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void Hover(string term, bool on, int depth, Control from)
    {
        if (on) { hot = (term, depth, from); dwell = 0; }
        else if (hot is { } h && h.Term == term && h.From == from) hot = null;
    }

    public void Clear() { Pop(0); hot = null; }

    void Pop(int keep)
    {
        for (int i = cards.Count - 1; i >= keep; i--) cards[i].Card.QueueFree();
        cards.RemoveRange(keep, cards.Count - keep);
    }

    public override void _Process(double dt)
    {
        var m = GetGlobalMousePosition();
        if (hot is { } gone && !(IsInstanceValid(gone.From) && gone.From.IsVisibleInTree())) hot = null;
        bool open = hot is { } h && cards.Count > h.Depth && cards[h.Depth].Term == h.Term;
        if (hot is { } want && !open && (dwell += (float)dt) >= Dwell)
        {
            Pop(want.Depth);
            var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Modulate = Colors.Transparent };
            var box = Ui.Box(new Color("0b1120"), Ui.Gold, 1, 16, 14);
            box.ShadowColor = new Color(0, 0, 0, 0.5f); box.ShadowSize = 12;
            card.AddThemeStyleboxOverride("panel", box);
            card.AddChild(Ui.TermCard(Content.Glossary[want.Term], W - 32, want.Depth + 1));
            AddChild(card);
            cards.Add((want.Term, card, want.From, m.Y));
            open = true;
        }
        int keep = open ? hot!.Value.Depth + 1 : 0;
        for (int i = cards.Count - 1; i >= keep; i--)
            if (cards[i].Card.GetGlobalRect().Grow(8).HasPoint(m) || IsInstanceValid(cards[i].From) && cards[i].From.GetGlobalRect().Grow(14).HasPoint(m)) { keep = i + 1; break; }
        grace = cards.Count > keep ? grace + (float)dt : 0;
        if (grace > Grace) Pop(keep);
        foreach (var (_, card, from, y) in cards)
        {
            card.Size = new Vector2(W, 0);
            if (!IsInstanceValid(from)) continue;
            // Beside the paragraph, never over it: left if there is room, else right.
            var text = from.GetGlobalRect();
            float x = text.Position.X - W - 16 >= 8 ? text.Position.X - W - 16 : Mathf.Min(text.End.X + 16, Size.X - W - 8);
            card.Position = new Vector2(x, Mathf.Clamp(y - 34, 8, Mathf.Max(8, Size.Y - card.Size.Y - 8))).Floor();
            card.Modulate = new Color(1, 1, 1, Mathf.MoveToward(card.Modulate.A, 1, (float)dt * 9));
        }
    }
}

/// A panel with the ornate frame: fill, gold hairline, inner rule, and bracketed corners.
public partial class Frame : Control
{
    public Color Fill = Ui.Panel;
    public bool Corners = true, Inner = true;

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, Fill);
        DrawRect(r.Grow(-0.5f), Ui.GoldDim, false, 1);
        if (Inner) DrawRect(r.Grow(-4.5f), Ui.GoldDim with { A = 0.35f }, false, 1);
        if (!Corners) return;
        foreach (var (p, dx, dy) in new[] { (r.Position, 1, 1), (new Vector2(r.End.X, r.Position.Y), -1, 1), (new Vector2(r.Position.X, r.End.Y), 1, -1), (r.End, -1, -1) })
        {
            var c = p + new Vector2(dx, dy) * 0.5f;
            DrawLine(c, c + new Vector2(dx * 16, 0), Ui.Gold, 2);
            DrawLine(c, c + new Vector2(0, dy * 16), Ui.Gold, 2);
            Ui.Star(this, p + new Vector2(dx * 7, dy * 7), 4, Ui.GoldBright);
        }
    }
}

/// A clickable framed box that lights up on hover; draws whatever its Paint says inside.
public partial class Tile : Control
{
    public Action<Tile>? Paint;
    public Action? Click, RightClick, Hovered;
    public bool Selected, Disabled;
    public float Hot;

    public override void _Ready()
    {
        MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusMode = Disabled ? FocusModeEnum.None : FocusModeEnum.All;
        MouseEntered += () => { Sfx.Play("ui_hover", -14); Hovered?.Invoke(); };
    }
    public override void _Process(double dt)
    {
        float target = IsHovered() || HasFocus() || Selected ? 1 : 0;
        Hot = Mathf.MoveToward(Hot, target, (float)dt * 8);
        QueueRedraw();
    }
    bool IsHovered() => GetGlobalRect().HasPoint(GetGlobalMousePosition()) && IsVisibleInTree();
    public override void _GuiInput(InputEvent e)
    {
        if (Disabled) return;
        if (Click != null && (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter }))
        {
            Sfx.Play("ui_click", -6);
            Click();
            AcceptEvent();
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && RightClick != null)
        {
            RightClick();
            AcceptEvent();
        }
    }
    public override void _Draw() => Paint?.Invoke(this);
}

/// A dimmed overlay holding one framed dialog at a time.
public partial class Modal : Control
{
    public string Kind = "";

    public override void _Ready() { MouseFilter = MouseFilterEnum.Stop; Visible = false; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

    public void Open(string kind, float w, float h, Action<VBoxContainer> build, bool clickOutsideCloses = false)
    {
        Close();
        Kind = kind;
        Visible = true;
        var dim = new ColorRect { Color = new Color(0.01f, 0.02f, 0.05f, 0.72f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (clickOutsideCloses) dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) Close(); };
        AddChild(dim);
        w = Math.Min(w, Size.X - 60); h = Math.Min(h, Size.Y - 60);
        var f = new Frame { Size = new Vector2(w, h), Position = ((Size - new Vector2(w, h)) / 2).Floor() };
        AddChild(f);
        var body = new VBoxContainer { Position = new Vector2(30, 28), Size = new Vector2(w - 60, h - 56) };
        body.AddThemeConstantOverride("separation", 14);
        f.AddChild(body);
        build(body);
        Sfx.Play("ui_click", -8);
    }

    public void Close()
    {
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        Visible = false;
        Kind = "";
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Visible && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
