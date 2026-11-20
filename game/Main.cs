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
        if (args is ["--replay", var lv, var file]) { Open(lv); play!.Start(lv, Solution.Parse(Level.Load(lv), File.ReadAllText(file))); }
        else if (args.Length >= 5 && args[0] == "--showcase")
        {
            Open(args[1]);
            var sel = args.Length > 5 ? args[5].Split(',').Select(int.Parse).ToArray() : null;
            play!.Showcase(Solution.Parse(Level.Load(args[1]), File.ReadAllText(args[2])), int.Parse(args[3]) - 1, double.Parse(args[4]), sel == null ? -1 : sel[1] * 22 + sel[0]);
        }
        else if (args is ["--autoplay", var al, var plan]) { Open(al); autoplan = plan.Split(';').Select(x => x.Split(':')).ToList(); }
        else ShowTitle();
    }

    // --autoplay <level> "<key>:<x>,<y>;...": at each prep phase, socket the next steps it can afford, then Space at 4x.
    System.Collections.Generic.List<string[]>? autoplan;
    int autoStep, autoFrame;
    public override void _Process(double dt)
    {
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

    void ShowTitle()
    {
        play?.QueueFree(); play = null;
        title = new Title();
        title.Pick = Open;
        ui.AddChild(title);
    }

    void Open(string id)
    {
        title?.QueueFree(); title = null;
        play?.QueueFree();
        play = new Play { Exit = ShowTitle, Next = Open };
        ui.AddChild(play);
        play.Start(id);
        Sfx.Music(true);
    }
}
