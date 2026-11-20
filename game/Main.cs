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
        var args = OS.GetCmdlineUserArgs();
        if (System.Array.IndexOf(args, "--catalog") is int c and >= 0 && c + 1 < args.Length)
        {
            SplatScene.CatalogPath = args[c + 1];
            args = args[..c].Concat(args[(c + 2)..]).ToArray();
        }
        if (System.Array.IndexOf(args, "--shot") is int s and >= 0 && s + 2 < args.Length)
        {
            (shot, shotAt) = (args[s + 1], float.Parse(args[s + 2], System.Globalization.CultureInfo.InvariantCulture));
            args = args[..s].Concat(args[(s + 3)..]).ToArray();
        }
        if (args is ["--replay", var lv, var file]) Open(lv, Solution.Parse(Level.Load(lv), File.ReadAllText(file)));
        else if (args.Length >= 5 && args[0] == "--showcase")
        {
            Open(args[1]);
            var sel = args.Length > 5 && args[5] != "-" ? args[5].Split(',').Select(int.Parse).ToArray() : null;
            var cam = args.Length > 6 ? args[6].Split(',').Select(float.Parse).ToArray() : null;
            play!.Showcase(Solution.Parse(Level.Load(args[1]), File.ReadAllText(args[2])), int.Parse(args[3]) - 1, double.Parse(args[4]),
                sel is [var x, var y] ? new Vector2I(x, y) : null, cam);
        }
        else if (args is ["--autoplay", var al, var plan]) { Open(al); autoplan = plan.Split(';').Select(x => x.Split(':')).ToList(); }
        else if (args is ["--gallery", var keys, ..]) ShowGallery(keys.Split(','), args.Length > 2 ? float.Parse(args[2]) : 0.3f, args.Length > 3 ? float.Parse(args[3]) : 0.35f, args.Length > 4 ? float.Parse(args[4]) : 0);
        else ShowTitle();
    }

    // --autoplay <level> "<key>:<x>,<y>;...": at each prep phase, socket the next steps it can afford, then Space at 4x.
    System.Collections.Generic.List<string[]>? autoplan;
    int autoStep, autoFrame;
    // --shot <file.png> <seconds>: print frame and 3D GPU time over the last second, save the window, quit.
    string? shot;
    float shotAt, gpu, wall;
    int samples;
    Rid[] views = [];
    void Shot(float dt)
    {
        if (views.Length == 0)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            views = FindChildren("*", nameof(SubViewport), true, false).Select(v => ((SubViewport)v).GetViewportRid()).ToArray();
            foreach (var rid in views) RenderingServer.ViewportSetMeasureRenderTime(rid, true);
        }
        if (shotAt < 1) { gpu += views.Sum(r => (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(r)); wall += dt * 1000; samples++; }
        if ((shotAt -= dt) > 0) return;
        int n = Mathf.Max(samples, 1);
        GD.Print($"shot: frame {wall / n:F2} ms, 3D gpu {gpu / n:F2} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame):N0} prims, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws");
        GetViewport().GetTexture().GetImage().SavePng(shot);
        GetTree().Quit();
        shot = null;
    }

    public override void _Process(double dt)
    {
        if (shot != null) Shot((float)dt);
        if (autoplan == null || play == null || ++autoFrame % 3 != 0) return;
        var vp = GetViewport();
        void Key(Key k) { foreach (bool down in new[] { true, false }) vp.PushInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down }, true); }
        void Click(Vector2 at) { vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true); foreach (bool down in new[] { true, false }) vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at }, true); }
        if (!play.IsPrep || play.IsDone) return;
        if (autoStep < autoplan.Count && autoFrame % 6 == 0)
        {
            var (k, xy) = (autoplan[autoStep][0], autoplan[autoStep][1].Split(',').Select(int.Parse).ToArray());
            if (k == "go") { autoStep++; Key(Godot.Key.Space); if (autoFrame < 30) { Key(Godot.Key.F); Key(Godot.Key.F); } return; }
            Key(Godot.Key.Key0 + (long)k[0] - '0');
            Click(play.PadScreen(xy[0], xy[1]));
            Key(Godot.Key.Escape);
            autoStep++;
        }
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
