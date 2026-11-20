using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Grimoire;

/// Prep → run → (retry | next wave) loop. All game rules live in the sim; this only drives and displays it.
public partial class Main : Node
{
    enum Tool { None, Wall, Conduit }

    Level level = null!;
    Board board = new();
    Solution solution = new();
    readonly List<int> liveTicks = [];
    readonly HashSet<Reaction> discovered = [];
    World? world;
    int wave, speed = 1, socketTile;
    bool paused;
    double acc;
    Tool tool;
    Socket?[] choices = [];
    Solution? replay;

    BoardView view = null!;
    Label waveLabel = null!, goldLabel = null!, status = null!, hover = null!;
    RichTextLabel report = null!, grimoire = null!;
    Button start = null!, pause = null!, speedBtn = null!, wallBtn = null!, conduitBtn = null!;
    VBoxContainer side = null!;
    PopupMenu sockets = null!;
    OptionButton pick = null!;

    public override void _Ready()
    {
        view = new BoardView { Position = new Vector2(16, 64) };
        view.Clicked += OnClick;
        AddChild(view);
        var ui = new CanvasLayer();
        AddChild(ui);

        var top = new HBoxContainer { Position = new Vector2(16, 14) };
        top.AddThemeConstantOverride("separation", 10);
        ui.AddChild(top);
        pick = new OptionButton();
        foreach (var id in Level.All) pick.AddItem($"{id}  {Level.Load(id).Name}");
        pick.ItemSelected += i => LoadLevel(Level.All.ElementAt((int)i));
        top.AddChild(pick);
        waveLabel = Add(top, new Label());
        goldLabel = Add(top, new Label());
        start = Btn(top, "", StartOrRetry);
        pause = Btn(top, "", () => paused = !paused);
        speedBtn = Btn(top, "", () => speed = speed == 4 ? 1 : speed * 2);
        top.AddChild(new VSeparator());
        wallBtn = Btn(top, "Wall", () => tool = tool == Tool.Wall ? Tool.None : Tool.Wall);
        conduitBtn = Btn(top, "Conduit", () => tool = tool == Tool.Conduit ? Tool.None : Tool.Conduit);

        side = new VBoxContainer();
        side.AddThemeConstantOverride("separation", 12);
        ui.AddChild(side);
        status = Add(side, new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart });
        report = Add(side, new RichTextLabel { BbcodeEnabled = true, FitContent = true });
        grimoire = Add(side, new RichTextLabel { BbcodeEnabled = true, FitContent = true });
        hover = Add(side, new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) });

        sockets = new PopupMenu();
        sockets.IdPressed += id => { if (choices[id] is { } s) board.Pedestals[socketTile] = s; else board.Pedestals.Remove(socketTile); };
        ui.AddChild(sockets);

        LoadLevel(Level.All.First());

        // godot -- --replay <level> <solution.json>: watch a saved solution play itself.
        if (OS.GetCmdlineUserArgs() is ["--replay", var lv, var file])
        {
            LoadLevel(lv);
            replay = Solution.Parse(level, File.ReadAllText(file));
            board = replay.For(0).Clone();
            StartOrRetry();
        }
    }

    static T Add<T>(Control parent, T child) where T : Control { parent.AddChild(child); return child; }
    static Button Btn(Control parent, string text, Action click)
    {
        var b = Add(parent, new Button { Text = text, FocusMode = Control.FocusModeEnum.None });
        b.Pressed += click;
        return b;
    }

    void LoadLevel(string id)
    {
        level = Level.Load(id);
        pick.Selected = Level.All.ToList().IndexOf(id);
        board = new Board();
        solution = new Solution();
        liveTicks.Clear();
        wave = 0;
        world = null;
        tool = Tool.None;
        view.Level = level;
        view.ClearFx();
        side.Position = new Vector2(16 + level.W * BoardView.Px + 24, 64);
        side.Size = new Vector2(1280 - side.Position.X - 16, 0);
        foreach (var c in side.GetChildren().OfType<Control>()) c.CustomMinimumSize = new Vector2(side.Size.X, 0);
        report.Text = "";
        status.Text = $"{level.Name}. Spells: {string.Join(", ", level.Spells)}.\nLeft-click a pad to socket spells, right-click to clear. Order matters: Tide+Storm ≠ Storm+Tide.";
    }

    void OnClick(int t, MouseButton button)
    {
        if (world != null) return;
        if (button == MouseButton.Right) { board.Pedestals.Remove(t); board.Walls.Remove(t); board.Conduits.Remove(t); return; }
        if (button != MouseButton.Left) return;
        if (level.Map[t] == Terrain.Pad)
        {
            socketTile = t;
            choices = Socket.All(level.Spells).Prepend(null).ToArray();
            sockets.Clear();
            for (int i = 0; i < choices.Length; i++)
            {
                var s = choices[i];
                if (i > 1 && s!.Infusion == null) sockets.AddSeparator();
                sockets.AddItem(s == null ? "Empty" : $"{s}{(s.Resonant ? $"  ({s.Carrier.Def().Mastery})" : "")}    {s.Cost}g", i);
            }
            sockets.ResetSize();
            sockets.Position = (Vector2I)GetViewport().GetMousePosition();
            sockets.Popup();
        }
        else if (level.Map[t] == Terrain.Floor && tool != Tool.None)
        {
            var (mine, other) = tool == Tool.Wall ? (board.Walls, board.Conduits) : (board.Conduits, board.Walls);
            if (mine.Remove(t)) return;
            other.Remove(t);
            mine.Add(t);
            if (board.Error(level, wave) is { } err && err.Contains("path")) { mine.Remove(t); status.Text = "That wall would seal every path."; }
        }
    }

    void StartOrRetry()
    {
        if (world != null) { world = null; view.ClearFx(); status.Text = $"Wave {wave + 1} rewound. Board intact."; return; }
        if (wave == level.Waves.Length) { LoadLevelKeepBoard(); return; }
        if (board.Error(level, wave) is { } err) { status.Text = err; return; }
        solution.From[wave] = board.Clone();
        world = new World(level, wave, solution.From[wave]);
        acc = 0;
        view.ClearFx();
        status.Text = $"Wave {wave + 1} running.";
    }

    void LoadLevelKeepBoard()
    {
        var keep = board;
        LoadLevel(level.Id);
        board = keep;
    }

    public override void _Process(double dt)
    {
        if (world != null && !paused)
        {
            acc = Math.Min(acc + dt * speed, 0.5 * speed);
            const double step = 1.0 / Content.Tps;
            while (world != null && acc >= step)
            {
                acc -= step;
                world.Step();
                view.Absorb(world.Fx);
                if (world.Done) Finish();
            }
        }
        view.World = world;
        view.Board = board;
        view.Alpha = (float)(acc * Content.Tps);
        view.Speed = paused ? 0 : speed;
        Refresh();
    }

    void Finish()
    {
        var r = world!.Result;
        world = null;
        discovered.UnionWith(Enum.GetValues<Reaction>().Where(x => r.Stats.Triggers[(int)x] > 0));
        report.Text = string.Join("\n", r.Lines().Select((l, i) => i == 0 ? $"[b]{l}[/b]" : l));
        if (!r.Cleared) { status.Text = "Leaked. Edit the board and run the wave again."; return; }
        while (liveTicks.Count <= wave) liveTicks.Add(0);
        liveTicks[wave++] = r.Ticks;
        if (wave < level.Waves.Length)
        {
            status.Text = $"Cleared! Wave {wave + 1} budget: {level.Budget(wave)}g.";
            if (replay != null) { board = replay.For(wave).Clone(); StartOrRetry(); }
            return;
        }

        // Replay the whole solution headless: proves the sim is deterministic and yields the metrics.
        var check = Run.Level(level, solution);
        bool desync = !check.Solved || !check.Waves.Select(w => w.Ticks).SequenceEqual(liveTicks.Take(level.Waves.Length));
        string dir = ProjectSettings.GlobalizePath("user://solutions"), path = Path.Combine(dir, $"{level.Id}.json");
        Directory.CreateDirectory(dir);
        File.WriteAllText(path, solution.ToJson(level));
        status.Text = $"LEVEL SOLVED\nGold {check.Gold}   Time {Content.Sec(check.Ticks)}   Footprint {check.Footprint}"
            + (desync ? "\nDESYNC: headless replay disagrees with what you just watched!" : "") + $"\nSaved {path}";
    }

    void Refresh()
    {
        waveLabel.Text = $"Wave {Math.Min(wave + 1, level.Waves.Length)}/{level.Waves.Length}";
        int budget = level.Budget(Math.Min(wave, level.Waves.Length - 1));
        goldLabel.Text = $"Gold {board.Cost}/{budget}";
        goldLabel.Modulate = board.Cost > budget ? new Color(1, 0.4f, 0.4f) : Colors.White;
        start.Text = world != null ? "Retry Wave" : wave == level.Waves.Length ? "Replay Level" : "Start Wave";
        pause.Text = paused ? "Resume" : "Pause";
        speedBtn.Text = $"{speed}x";
        wallBtn.Visible = level.Walls;
        conduitBtn.Visible = level.Conduits;
        wallBtn.Modulate = tool == Tool.Wall ? new Color(1, 0.85f, 0.4f) : Colors.White;
        conduitBtn.Modulate = tool == Tool.Conduit ? new Color(1, 0.85f, 0.4f) : Colors.White;
        grimoire.Text = "[b]Grimoire[/b]\n" + string.Join("\n", Enum.GetValues<Reaction>().Select(r =>
            discovered.Contains(r) ? Content.Lore[(int)r] : "[color=#777]??? + ??? = ???[/color]"));
        hover.Text = HoverText();
    }

    string HoverText()
    {
        int t = view.Hover;
        if (t < 0) return "";
        var lines = new List<string> { $"({t % level.W},{t / level.W}) {level.Map[t]}" };
        if (board.Pedestals.TryGetValue(t, out var s))
        {
            var d = s.Carrier.Def();
            lines.Add($"{s}: {d.Delivery}, range {d.Range / 1000.0:0.#}, every {Content.Sec(d.Cooldown * (s.Hybrid ? Content.HybridCooldownPct : 100) / 100)}"
                + (s.Hybrid ? $", {Content.HybridPotency}% potency" : s.Resonant ? $", mastery: {d.Mastery}" : ""));
        }
        if (world is { } w)
        {
            if (w.Surf[t] != Surface.Dry) lines.Add($"{w.Surf[t]} {(w.SurfT[t] == 0 ? "(permanent)" : Content.Sec(w.SurfT[t]))}");
            if (w.Steam[t] > 0) lines.Add($"Steam {Content.Sec(w.Steam[t])}");
            foreach (var e in w.Enemies.Where(e => level.TileAt(e.X, e.Y) == t))
                lines.Add($"{e.Def.Name} {e.Hp}/{e.Def.Hp}" + string.Concat(new (string, int)[]
                    { ("soaked", e.Soaked), ("burning", e.Burning), ("charged", e.Charged), ("frozen", e.Frozen), ("chill×" + e.Chill, e.ChillT) }
                    .Where(x => x.Item2 > 0).Select(x => $" · {x.Item1} {Content.Sec(x.Item2)}")));
        }
        return string.Join("\n", lines);
    }
}
