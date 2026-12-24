using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>What Eorzea Arsenal found walking through every page on preview 3 (items 45 to 56).</summary>
internal sealed partial class Release13Polish
{
    private static readonly string[] Sources = ["Raid", "Relic", "Tome+", "Extreme", "Stones", "Crafted+", "Crafted", "Other", "Dungeon", "Ultimate"];

    private static readonly PickerItem[] Pieces =
    [
        new("Augmented Credendum Ring") { Category = 1 }, new("Quetzalli Earring") { Category = 0 },
        new("Ultimate Necklace") { Category = 9 }, new("Dungeon Bracelet") { Category = 8 },
    ];

    private static readonly StageState[] RelicStages = MakeRelicStages();

    private static readonly TableColumn[] TrackColumns =
    [
        new("Narrow column") { Width = 300f, Sortable = false },
        new("What it shows", 1f) { Sortable = false },
    ];

    private static readonly TableColumn[] Plans =
    [
        new("Piece") { Fit = true, Sortable = false },
        new("Actions", 1f) { Sortable = false },
    ];

    private int piece;
    private bool throwNow;
    private readonly bool[] owned = new bool[2];
    private int planSort;
    private bool planAscending = true;

    private static StageState[] MakeRelicStages()
    {
        var stages = new StageState[16];
        for (var i = 0; i < stages.Length; i++)
        {
            stages[i] = i < 11 ? (i % 3 == 0 ? StageState.Ticked : StageState.Held) : StageState.Missing;
        }

        return stages;
    }

    private void Walkthrough(ArFrame ar)
    {
        if (throwNow)
        {
            throwNow = false;
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 0.5f);
            ImGui.PushStyleColor(ImGuiCol.Text, 0xFF0000FFu);
            ImGui.PushID("left open");
            ImGui.BeginGroup();
            throw new InvalidOperationException("A test error from the gallery, to show the error page.");
        }

        ar.Gap();
        using (ar.Card("From the walk-through of preview 3"))
        {
            using (ar.SameWidth("sync13"))
            {
                ar.Button("Sync inventory", ButtonKind.Tonal);
                ImGui.SameLine();
                ar.TimeAgo(DateTimeOffset.Now.AddMinutes(-8), "Last sync");
                ar.Button("Sync checklist", ButtonKind.Tonal);
                ImGui.SameLine();
                ar.TimeAgo(DateTimeOffset.Now.AddHours(-2), "Last sync");
            }

            ar.Caption("Buttons under each other share the widest one's width, so what follows them starts on one line.");

            ar.Space(Spacing.Section);
            ar.ListItem(new ListEntry("To do") { Subtitle = "Three weekly tasks", Icon = FontAwesomeIcon.Tasks, Trailing = "1 of 3", Opens = true });
            ar.Caption("The chevron of an opening row at its right end, where the lit area ends.");

            ar.Space(Spacing.Section);
            ar.Picker("##piece13", ref piece, Pieces, null, Sources);
            ar.Caption("The source chips of a picker wrap inside its popup.");

            ar.Space(Spacing.Section);
            using (var table = ar.Table("narrow-tracks13", TrackColumns, ref narrowSort, ref narrowAscending))
            {
                NarrowRow(ar, table, "With Collapse: the done stages as one element; a click opens the full track.", () => ar.StageTrack("##relic13", RelicStages, new StageTrackOptions { Collapse = true }));
                NarrowRow(ar, table, "Without: shorter lines, smaller stages, and then the track alone scrolls.", () => ar.StageTrack("##relic13-full", RelicStages));
                NarrowRow(ar, table, "A long link wraps like other text, its lines under its first letter, one hover over all of them.", () => ar.Link("Next stage: Phantomschwert Penumbrae + Phantom-Drachenschild Penumbrae"));
            }

            ar.Caption("Sixteen stages and a long link in a short room.");

            ar.Space(Spacing.Section);
            ImGui.PushItemWidth(ar.Px(360f));
            using (var table = ar.Table("plans13", Plans, ref planSort, ref planAscending))
            {
                for (var i = 0; i < 2; i++)
                {
                    table.Row();
                    table.Cell(i == 0 ? "Blitzimprägnierte Glasur" : "Ohrring");
                    using (table.CellContent())
                    {
                        if (ar.Button(owned[i] ? "Undo" : "Have it", ButtonKind.Tonal))
                        {
                            owned[i] = !owned[i];
                        }

                        ImGui.SameLine();
                        ar.Button("Not interested", ButtonKind.Text);
                    }
                }
            }

            ImGui.PopItemWidth();
            ar.Caption("In a narrow table a fitted column cuts its text, and the buttons of a cell wrap inside it, the row grows, and they react to a click.");

            ar.Space(Spacing.Section);
            if (ar.Button("Throw an error on this page", ButtonKind.Text))
            {
                throwNow = true;
            }

            ar.Caption("A page that throws shows the error page in the window, the rail still works, and what it left open is closed; \"Try again\" draws it anew.");
        }
    }
}
