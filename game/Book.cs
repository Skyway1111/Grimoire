using System.Linq;
using Godot;
using Grimoire;

/// The book of laws: every reaction, hidden until first witnessed in battle.
public static class Book
{
    public static void Build(VBoxContainer body)
    {
        int found = Content.Reactions.Count(r => Save.D.Discovered.Contains(Reaction(r)));
        body.AddChild(Ui.Label("THE GRIMOIRE", 36, Ui.Text, Ui.CinzelBold, HorizontalAlignment.Center));
        body.AddChild(Ui.Label($"LAWS WITNESSED · {found} OF {Content.Reactions.Length}", 15, Ui.Gold, Ui.Cinzel, HorizontalAlignment.Center));
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 12);
        scroll.AddChild(grid);
        float w = (body.Size.X - 2 * 14 - 12) / 3;
        foreach (var r in Content.Reactions)
        {
            bool known = Save.D.Discovered.Contains(Reaction(r));
            var c = new Control { CustomMinimumSize = new Vector2(w, 138) };
            c.Draw += () =>
            {
                var box = new Rect2(Vector2.Zero, c.Size);
                c.DrawRect(box, known ? new Color("101a2e") : new Color("0b101c"));
                c.DrawRect(box.Grow(-0.5f), known ? Ui.GoldDim : new Color("2a2a30"), false, 1);
                var dim = known ? Colors.White : new Color(0, 0, 0, 0.75f);
                if (known) { Ui.Halo(c, new Vector2(38, 44), 34, Pal.Of(r.A, 1) * new Color(1, 1, 1, 0.3f)); Ui.Halo(c, new Vector2(110, 44), 34, Pal.Of(r.B, 1) * new Color(1, 1, 1, 0.3f)); }
                Ui.Pixel(c, Ui.Icon24[r.A], new Rect2(14, 20, 48, 48), dim);
                c.DrawString(Ui.CinzelBold, new Vector2(66, 52), "+", HorizontalAlignment.Left, -1, 22, known ? Ui.Gold : Ui.Muted);
                Ui.Pixel(c, Ui.Icon24[r.B], new Rect2(86, 20, 48, 48), dim);
                var col = known ? WorldView.ReactColor(System.Enum.Parse<Reaction>(Reaction(r))) : Ui.Muted;
                c.DrawString(Ui.CinzelBold, new Vector2(150, 40), known ? r.Name.ToUpperInvariant() : "???", HorizontalAlignment.Left, -1, 21, col);
                c.DrawString(Ui.Cinzel, new Vector2(150, 64), known ? r.Recipe.ToUpperInvariant() : "??? + ???", HorizontalAlignment.Left, -1, 13, Ui.TextDim);
                c.DrawMultilineString(Ui.Italic, new Vector2(16, 98), known ? r.Text : "Not yet witnessed. Combine schools on the battlefield to reveal it.", HorizontalAlignment.Left, c.Size.X - 30, 18, 2, known ? Ui.Text : Ui.Muted);
            };
            grid.AddChild(c);
        }
    }

    static string Reaction(ReactionDef r) => ((Reaction)System.Array.IndexOf(Content.Reactions, r)).ToString();
}
