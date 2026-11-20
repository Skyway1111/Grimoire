using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grimoire;

/// The look: navy panels, hairline gold, Cinzel small caps, Cormorant italics. Every screen builds from these.
public static class Ui
{
    public static readonly Color Bg = new("0a0e18"), Panel = new("0d1322f2"), PanelHi = new("16203a"), Gold = new("c9a45c"), GoldDim = new("6e5733"),
        GoldBright = new("f2d796"), Text = new("ece2c8"), TextDim = new("a39c86"), Muted = new("5f5a4e"), Red = new("e05050"), Good = new("8ee0a0");

    public static Font Cinzel = null!, CinzelBold = null!, Italic = null!, Serif = null!;
    public static Theme Theme = null!;

    public static void Init()
    {
        FontFile Load(string f) { var ff = new FontFile(); ff.LoadDynamicFont($"res://fonts/{f}"); return ff; }
        Font Var(FontFile f, int wght, float spacing = 0) => new FontVariation { BaseFont = f, VariationOpentype = new() { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), wght } }, SpacingGlyph = (int)spacing };
        var cinzel = Load("Cinzel.ttf");
        Cinzel = Var(cinzel, 500, 1);
        CinzelBold = Var(cinzel, 700, 2);
        Italic = Var(Load("CormorantItalic.ttf"), 500);
        Serif = Var(Load("Cormorant.ttf"), 600);

        Theme = new Theme { DefaultFont = Cinzel, DefaultFontSize = 18 };
        Theme.SetColor("font_color", "Label", Text);
        StyleBoxFlat Box(Color bg, Color border, int bw = 1) => new()
        {
            BgColor = bg, BorderColor = border, BorderWidthLeft = bw, BorderWidthTop = bw, BorderWidthRight = bw, BorderWidthBottom = bw,
            ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 6, ContentMarginBottom = 6,
        };
        Theme.SetStylebox("normal", "Button", Box(new Color("111a2c"), GoldDim));
        Theme.SetStylebox("hover", "Button", Box(new Color("1a2640"), Gold));
        Theme.SetStylebox("pressed", "Button", Box(new Color("223050"), GoldBright));
        Theme.SetStylebox("disabled", "Button", Box(new Color("0e1420"), new Color("2a2a2a")));
        Theme.SetStylebox("focus", "Button", Box(Colors.Transparent, GoldBright, 2));
        foreach (var k in new[] { "font_color", "font_focus_color" }) Theme.SetColor(k, "Button", Text);
        Theme.SetColor("font_hover_color", "Button", GoldBright);
        Theme.SetColor("font_pressed_color", "Button", GoldBright);
        Theme.SetColor("font_disabled_color", "Button", Muted);
        Theme.SetFont("font", "Button", CinzelBold);
        Theme.SetFontSize("font_size", "Button", 17);
        Theme.SetStylebox("panel", "TooltipPanel", Box(Panel, Gold));
        Theme.SetFont("font", "TooltipLabel", Italic);
        Theme.SetFontSize("font_size", "TooltipLabel", 20);
        Theme.SetColor("font_color", "TooltipLabel", Text);
    }

    public static Label Label(string text, int size = 18, Color? color = null, Font? font = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) l.AddThemeColorOverride("font_color", c);
        if (font != null) l.AddThemeFontOverride("font", font);
        return l;
    }

    public static RichTextLabel Rich(int size = 20, Font? font = null)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        r.AddThemeFontOverride("normal_font", font ?? Italic);
        r.AddThemeFontOverride("italics_font", Italic);
        r.AddThemeFontOverride("bold_font", CinzelBold);
        r.AddThemeFontSizeOverride("normal_font_size", size);
        r.AddThemeFontSizeOverride("bold_font_size", size - 4);
        r.AddThemeFontSizeOverride("italics_font_size", size);
        r.AddThemeColorOverride("default_color", Text);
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

    public static string Hex(Color c) => c.ToHtml(false);
    public static string Name(School s) => $"[color=#{Hex(Pal.Of(s, 2))}]{s.Def().Name}[/color]";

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
    public static readonly Texture2D Skull = Pix.Ascii([
        "..wwwww..", ".wwwwwww.", "wwkkwkkww", "wwkkwkkww", "wwwwkwwww", ".wwwwwww.", "..wkwkw..", "..wwwww..", "........."], GlyphPal).Tex();

    public static readonly Dictionary<School, Texture2D> Icon24 = Content.AllSchools.ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 24).Tex());
    public static readonly Dictionary<School, Texture2D> Icon16 = Content.AllSchools.ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 16).Tex());
    public static readonly Dictionary<Support, Texture2D> SupportIcon = Enum.GetValues<Support>().ToDictionary(s => s, s => (Texture2D)Sdf.Icon(s, 16).Tex());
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
