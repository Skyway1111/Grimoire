using System.Linq;
using Godot;
using Grimoire;

/// The book of everything: one page per kind of glossary entry. Laws stay hidden until first witnessed in battle.
public static class Book
{
    static Kind page;

    /// Opens at the page holding `term`, with that entry marked; otherwise where the reader left off.
    public static void Open(Modal modal, string? term = null)
    {
        if (term != null) page = Content.Glossary[term].Kind;
        modal.Open("grimoire", 1500, 900, body =>
        {
            int found = Content.Terms.Count(t => t.Kind == Kind.Law && Ui.Known(t));
            body.AddChild(Ui.Label("THE GRIMOIRE", 34, Ui.Text, Ui.Display, HorizontalAlignment.Center));
            var tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            tabs.AddThemeConstantOverride("separation", 8);
            body.AddChild(tabs);
            foreach (var k in System.Enum.GetValues<Kind>())
            {
                var b = Ui.Button(Ui.KindName[(int)k].ToUpperInvariant() + (k == Kind.Law ? $"  {found} / {Content.Reactions.Length}" : ""), () => { page = k; Open(modal); }, 15);
                b.ToggleMode = true; b.ButtonPressed = k == page;
                b.CustomMinimumSize = new Vector2(k == Kind.Law ? 186 : 146, 38);
                tabs.AddChild(b);
            }
            var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            body.AddChild(scroll);
            var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 12);
            scroll.AddChild(grid);
            float w = (body.Size.X - 2 * 14 - 12) / 3;
            foreach (var t in Content.Terms.Where(t => t.Kind == page))
            {
                var cell = new PanelContainer();
                cell.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Known(t) ? new Color("101a2e") : new Color("0b101c"),
                    t.Name == term ? Ui.GoldBright : Ui.Known(t) ? Ui.GoldDim : new Color("2a2a30"), 1, 16, 14));
                cell.AddChild(Ui.TermCard(t, w - 32, 0));
                grid.AddChild(cell);
                if (t.Name == term) scroll.GetTree().CreateTimer(0.05).Timeout += () => { if (GodotObject.IsInstanceValid(cell)) scroll.EnsureControlVisible(cell); };
            }
        }, true);
    }
}
