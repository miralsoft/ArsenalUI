using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Reordering, a tree, a list of thousands, favourites, inline editing, a wizard, kanban and the bulk bar.</summary>
internal sealed class InteractionPage
{
    private static readonly string[] WizardSteps = ["Plugins", "Bait", "Route", "Done"];
    private static readonly string[] Columns = ["Missing", "Fishing", "Caught"];

    private readonly ArsenalWindow window;
    private readonly List<string> priorities = ["Big fish first", "Closest spot first", "Cheapest bait first", "Fish with timers first"];
    private readonly bool[] picked = new bool[5000];
    private readonly bool[] favourites = new bool[4];
    private readonly List<(string Name, string Place, int Column)> cards =
    [
        ("Ashen Carp", "Cinder Lake", 0),
        ("Glass Minnow", "Crystal Brook", 0),
        ("Silver Lantern Eel", "Moonlit Shallows", 1),
        ("Copper Loach", "Mill Stream", 2),
    ];

    private readonly Action<int, ArFrame> drawRow;
    private string title = "My fishing plan";
    private string selectedLeaf = "Moonlit Shallows";
    private bool autoRoute = true;
    private int pickedCount;

    public InteractionPage(ArsenalWindow window)
    {
        this.window = window;
        drawRow = DrawRow;
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("Interaction", "Reordering, a tree, a list of five thousand rows, favourites, inline editing, a wizard and kanban.");
        using (ar.Card("Inline editing and favourites", emphasis: true))
        {
            ar.Caption("Double-click the title to rename it");
            using (ar.Font(FontRole.Heading))
            {
                ar.InlineEdit("title", ref title);
            }

            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            string[] fish = ["Ashen Carp", "Glass Minnow", "Silver Lantern Eel", "Copper Loach"];
            for (var i = 0; i < fish.Length; i++)
            {
                ImGui.PushID(i);
                ar.Favorite("##fav", ref favourites[i]);
                ImGui.PopID();
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted(fish[i]);
            }
        }

        ar.Gap();
        using (ar.Card("Reorder"))
        {
            ar.Caption("Drag the dots to change the order");
            ar.ReorderList("priorities", priorities, p => p);
        }

        ar.Gap();
        using (ar.Card("Tree"))
        {
            if (ar.TreeNode("La Noscea", FontAwesomeIcon.Map, 3, defaultOpen: true))
            {
                if (ar.TreeNode("Western La Noscea", null, 2, defaultOpen: true))
                {
                    if (ar.TreeLeaf("Moonlit Shallows", selectedLeaf == "Moonlit Shallows")) { selectedLeaf = "Moonlit Shallows"; }
                    if (ar.TreeLeaf("Harbour Steps", selectedLeaf == "Harbour Steps")) { selectedLeaf = "Harbour Steps"; }
                    ar.TreePop();
                }

                if (ar.TreeLeaf("Cinder Lake", selectedLeaf == "Cinder Lake")) { selectedLeaf = "Cinder Lake"; }
                ar.TreePop();
            }

            if (ar.TreeNode("The Black Shroud", FontAwesomeIcon.Tree, 1))
            {
                if (ar.TreeLeaf("Crystal Brook", selectedLeaf == "Crystal Brook")) { selectedLeaf = "Crystal Brook"; }
                ar.TreePop();
            }
        }

        ar.Gap();
        using (ar.Card("Five thousand rows"))
        {
            ar.Caption("Only the rows in view are drawn. Tick a few: the bulk bar slides up at the bottom.");
            ar.VirtualList("rows", picked.Length, 30f, 220f, drawRow);
        }

        if (pickedCount > 0)
        {
            window.ShowBulkBar(pickedCount,
            [
                new PaletteCommand("Mark caught", () => window.ShowToast($"{pickedCount} marked as caught.", ToastKind.Success)),
                new PaletteCommand("Export", () => window.ShowToast("Exported.", ToastKind.Info)),
            ],
            () =>
            {
                Array.Clear(picked);
                pickedCount = 0;
            });
        }

        ar.Gap();
        using (ar.Card("Wizard"))
        {
            var step = ar.BeginWizard("setup", WizardSteps);
            switch (step)
            {
                case 0:
                    ar.Paragraph("Complete Fishbook works with GatherBuddy Reborn, AutoHook and vnavmesh.");
                    break;
                case 1:
                    ar.Switch("Buy missing bait automatically", ref autoRoute);
                    break;
                case 2:
                    ar.Paragraph("The route is planned by zone, then by time window.");
                    break;
                default:
                    ar.Callout("All set", "Start fishing from the overview.", CalloutKind.Success);
                    break;
            }

            if (ar.EndWizard("setup", WizardSteps.Length) == WizardResult.Finished)
            {
                window.ShowToast("Setup finished.", ToastKind.Success);
                ar.ResetWizard("setup");
            }
        }

        ar.Gap();
        using (ar.Card("Kanban"))
        {
            ar.Caption("Drag a card into another column");
            ar.Kanban("board", Columns, cards, c => c.Column, (c, column) =>
            {
                var index = cards.IndexOf(c);
                cards[index] = c with { Column = column };
            }, c => c.Name, c => c.Place);
        }
    }

    private void DrawRow(int index, ArFrame ar)
    {
        var on = picked[index];
        if (ar.Checkbox($"Fish number {index + 1}##row", ref on))
        {
            picked[index] = on;
            pickedCount += on ? 1 : -1;
        }
    }
}
