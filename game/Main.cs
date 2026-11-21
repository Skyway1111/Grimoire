using System.IO;
using System.Linq;
using Godot;
using Grimoire;

/// Root: title ↔ play. Command line: --replay <level> <solution.json> plays a saved solution;
/// --showcase <level> <solution.json> <wave> <seconds> [x,y] drops into the middle of a wave.
public partial class Main : Node
{
    Title? title;
    Play? play;
    CanvasLayer ui = null!;

    public override void _Ready()
    {
        Ui.Init();
        AddChild(new Sfx());
        Sfx.Muted = Save.D.Muted;
        ui = new CanvasLayer();
        AddChild(ui);
        var above = new CanvasLayer { Layer = 2 };
        AddChild(above);
        above.AddChild(new Tips());
        var args = OS.GetCmdlineUserArgs();
        if (System.Array.IndexOf(args, "--catalog") is int c and >= 0 && c + 1 < args.Length)
        {
            SplatScene.CatalogPath = args[c + 1];
            args = args[..c].Concat(args[(c + 2)..]).ToArray();
        }
        if (System.Array.IndexOf(args, "--debug") is int d and >= 0 && d + 1 < args.Length)
        {
            SplatScene.Debug = int.Parse(args[d + 1]);
            args = args[..d].Concat(args[(d + 2)..]).ToArray();
        }
        if (System.Array.IndexOf(args, "--fov") is int f and >= 0 && f + 1 < args.Length)
        {
            SplatScene.Fov = float.Parse(args[f + 1], System.Globalization.CultureInfo.InvariantCulture);
            args = args[..f].Concat(args[(f + 2)..]).ToArray();
        }
        if (System.Array.IndexOf(args, "--rows") is int r and >= 0 && r + 1 < args.Length)
        {
            SplatScene.Rows = float.Parse(args[r + 1], System.Globalization.CultureInfo.InvariantCulture);
            args = args[..r].Concat(args[(r + 2)..]).ToArray();
        }
        if (System.Array.IndexOf(args, "--shot") is int s and >= 0 && s + 2 < args.Length)
        {
            (shot, shotAt) = (args[s + 1], float.Parse(args[s + 2], System.Globalization.CultureInfo.InvariantCulture));
            args = args[..s].Concat(args[(s + 3)..]).ToArray();
        }
        if (args is ["--replay", var lv, var file]) Open(lv, Solution.Parse(Level.Load(lv), File.ReadAllText(Repo(file))));
        else if (args.Length >= 5 && args[0] == "--showcase")
        {
            Open(args[1]);
            var sel = args.Length > 5 && args[5] != "-" ? args[5].Split(',').Select(int.Parse).ToArray() : null;
            var cam = args.Length > 6 ? args[6].Split(',').Select(float.Parse).ToArray() : null;
            play!.Showcase(Solution.Parse(Level.Load(args[1]), File.ReadAllText(Repo(args[2]))), int.Parse(args[3]) - 1, double.Parse(args[4]),
                sel is [var x, var y] ? new Vector2I(x, y) : null, cam);
        }
        else if (args is ["--autoplay", var al, var plan]) { Open(al); autoplan = plan.Split(';').Select(x => x.Split(':')).ToList(); }
        else if (args is ["--icons", var dir]) RenderIcons(dir);
        else if (args is ["--gallery", var keys, ..]) ShowGallery(keys.Split(','), args.Length > 2 ? float.Parse(args[2]) : 0.3f, args.Length > 3 ? float.Parse(args[3]) : 0.35f, args.Length > 4 ? float.Parse(args[4]) : 0);
        else ShowTitle();
    }

    /// A path as given, or else relative to the repository (Godot runs inside game/).
    static string Repo(string path) => File.Exists(path) ? path : Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", path);

    // --autoplay <level> "<step>;...", one step every tenth of a second through the real input path:
    // <digit>:<x>,<y> hotkey then click that pad, go (Space at 4x, then wait for the next prep), key:<Key>,
    // hover:<x>,<y> / click:<x>,<y> a pad, at:<px>,<py> / tap:<px>,<py> a screen point.
    System.Collections.Generic.List<string[]>? autoplan;
    int autoStep;
    float autoWait;
    // --shot <file.png> <seconds>: print frame and 3D GPU time over the last second, save the window, quit.
    string? shot;
    float shotAt, wall;
    float[] gpu = [];
    int samples;
    Rid[] views = [];
    void Shot(float dt)
    {
        if (views.Length == 0)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            views = FindChildren("*", nameof(SubViewport), true, false).Select(v => ((SubViewport)v).GetViewportRid()).ToArray();
            foreach (var rid in views) RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            gpu = new float[views.Length];
        }
        if (shotAt < 1)
        {
            for (int i = 0; i < views.Length; i++) gpu[i] += (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(views[i]);
            wall += dt * 1000; samples++;
        }
        if ((shotAt -= dt) > 0) return;
        int n = Mathf.Max(samples, 1);
        GD.Print($"shot: frame {wall / n:F2} ms, 3D gpu {gpu.Sum() / n:F2} ms ({string.Join(" + ", gpu.Select(g => (g / n).ToString("F2")))}), {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame):N0} prims, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws");
        GetViewport().GetTexture().GetImage().SavePng(shot);
        GetTree().Quit();
        shot = null;
    }

    public override void _Process(double dt)
    {
        if (shot != null) Shot((float)dt);
        if (autoplan == null || play == null || autoStep >= autoplan.Count || (autoWait += (float)dt) < 0.1f) return;
        var vp = GetViewport();
        void Key(Key k) { foreach (bool down in new[] { true, false }) vp.PushInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down }, true); }
        // The pointer itself moves too: hover is read from where it really is.
        void Move(Vector2 at) { vp.WarpMouse(at); vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true); }
        void Click(Vector2 at) { Move(at); foreach (bool down in new[] { true, false }) vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at }, true); }
        var step = autoplan[autoStep];
        var xy = step.Length > 1 && step[0] != "key" ? step[1].Split(',').Select(int.Parse).ToArray() : [];
        if (step[0] is "go" || char.IsDigit(step[0][0])) { if (!play.IsPrep || play.IsDone) return; }
        (autoStep, autoWait) = (autoStep + 1, 0);
        switch (step[0])
        {
            case "go": Key(Godot.Key.Space); if (autoStep == autoplan.FindIndex(s => s[0] == "go") + 1) { Key(Godot.Key.F); Key(Godot.Key.F); } break;
            case "key": Key(System.Enum.Parse<Key>(step[1])); break;
            case "hover": Move(play.PadScreen(xy[0], xy[1])); break;
            case "click": Click(play.PadScreen(xy[0], xy[1])); break;
            case "at": Move(new Vector2(xy[0], xy[1])); break;
            case "tap": Click(new Vector2(xy[0], xy[1])); break;
            default: Key(Godot.Key.Key0 + (long)step[0][0] - '0'); Click(play.PadScreen(xy[0], xy[1])); Key(Godot.Key.Escape); break;
        }
    }

    // --icons <dir>: every spell's crest, rendered on black and on white; the difference between the two is its alpha.
    const int IconSize = 192;
    async void RenderIcons(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        foreach (var spell in Content.AllSpells)
        {
            var shots = new Image[2];
            for (int k = 0; k < 2; k++)
            {
                var view = new SubViewport { Size = new Vector2I(IconSize, IconSize), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
                view.AddChild(SplatScene.Icon(spell, k == 0 ? Colors.Black : Colors.White));
                AddChild(view);
                for (int f = 0; f < 10; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                shots[k] = view.GetTexture().GetImage();
                shots[k].Convert(Image.Format.Rgba8);
                view.QueueFree();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Matte(shots[0], shots[1]).SavePng(System.IO.Path.Combine(dir, $"{spell.Key()}.png"));
            GD.Print($"icon {spell.Key()}");
        }
        GetTree().Quit();
    }

    static Image Matte(Image black, Image white)
    {
        Color b0 = black.GetPixel(1, 1), w0 = white.GetPixel(1, 1);
        float span = (w0.R - b0.R + w0.G - b0.G + w0.B - b0.B) / 3;
        var out_ = Image.CreateEmpty(black.GetWidth(), black.GetHeight(), false, Image.Format.Rgba8);
        for (int y = 0; y < black.GetHeight(); y++)
            for (int x = 0; x < black.GetWidth(); x++)
            {
                Color b = black.GetPixel(x, y), w = white.GetPixel(x, y);
                float a = Mathf.Clamp(1 - (w.R - b.R + w.G - b.G + w.B - b.B) / 3 / span, 0, 1);
                if (a < 0.02f) continue;
                Color c = new((b.R - (1 - a) * b0.R) / a, (b.G - (1 - a) * b0.G) / a, (b.B - (1 - a) * b0.B) / a, a);
                out_.SetPixel(x, y, new Color(Mathf.Clamp(c.R, 0, 1), Mathf.Clamp(c.G, 0, 1), Mathf.Clamp(c.B, 0, 1), a));
            }
        return out_;
    }

    void ShowGallery(string[] keys, float yaw, float pitch, float span)
    {
        var host = new Control();
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui.AddChild(host);
        SplatScene.Mount(host, SplatScene.Gallery(keys, yaw, pitch, span));
    }

    void ShowTitle()
    {
        play?.QueueFree(); play = null;
        title = new Title();
        title.Pick = Open;
        ui.AddChild(title);
    }

    void Open(string id) => Open(id, null);

    void Open(string id, Solution? replay)
    {
        title?.QueueFree(); title = null;
        play?.QueueFree();
        play = new Play { Exit = ShowTitle, Next = Open };
        ui.AddChild(play);
        play.Start(id, replay);
        Sfx.Music(true);
    }
}
