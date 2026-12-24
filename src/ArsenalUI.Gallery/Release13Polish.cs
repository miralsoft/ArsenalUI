using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>The polish of 1.3 that Eorzea Arsenal asked for, on the page "New in 1.3", group by group.</summary>
internal sealed partial class Release13Polish
{
    private static readonly TableColumn[] LineUp =
    [
        new("Player", 1.5f) { Sortable = false }, new("Jobs", 2f) { Sortable = false }, new("Note", 2f) { Sortable = false },
    ];

    private static readonly StageState[] Stages = [StageState.Held, StageState.Held, StageState.Ticked, StageState.Missing];

    private readonly ArsenalWindow window;
    private readonly Plugin plugin;
    private int lineUpSort;
    private bool lineUpAscending = true;
    private int view;

    public Release13Polish(ArsenalWindow window, Plugin plugin)
    {
        this.window = window;
        this.plugin = plugin;
    }

    public void Draw(ArFrame ar)
    {
        CentreLine(ar);
        SettingsRows(ar);
        Counts(ar);
        Layout(ar);
        States(ar);
        Components(ar);
        Preview(ar);
        Walkthrough(ar);
        HelpPictures(ar);
        SearchUnderHeadings(ar);
    }

    private void CentreLine(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("On the row's centre line"))
        {
            ar.Caption("A job badge, a stage track, a status dot and a time beside a button share its centre line, whichever comes first.");
            ar.JobBadge(19, level: 100);
            ImGui.SameLine();
            ar.Button("Refresh", ButtonKind.Tonal);
            ImGui.SameLine();
            ar.HelpMarker("The \"?\" after a control stands on its centre line.");
            ImGui.SameLine();
            ar.StageTrack("##stages13", Stages);
            ImGui.SameLine();
            ar.StatusDot(StatusKind.Online, "Connected");
            ImGui.SameLine();
            ar.TimeAgo(DateTimeOffset.Now.AddHours(-9), "Last upload");

            var options = new[] { "Gear", "Stats" };
            ar.SegmentedControl("##view13", ref view, options);
            ImGui.SameLine();
            ar.HelpMarker("Help after a segmented control.");

            ar.Badge("Past", BadgeState.Neutral, compact: true);
            ImGui.SameLine();
            ar.RowText("Your answer: yes");
            ImGui.SameLine();
            ar.HelpMarker("A compact badge first on a line shares its centre line with the text and the \"?\" after it.");

            ar.Space(Spacing.Section);
            ar.Caption("Beside a taller game icon: a state line, plain text, and the arrow between an item and what it becomes.");
            ar.GameIcon(27023, 40f);
            ImGui.SameLine();
            ar.StateLine(BadgeState.Ok, "Equipped and at its best");
            ar.GameIcon(27004, 40f);
            ImGui.SameLine();
            ar.Paragraph("A paragraph beside an icon is centred on it.");
            ar.GameIcon(27002, 40f);
            ImGui.SameLine();
            ar.Symbol(FontAwesomeIcon.ArrowRight);
            ImGui.SameLine();
            ar.GameIcon(27005, 40f);

            ar.Space(Spacing.Section);
            ar.Caption("A table cell with components is centred in its row like the text beside it.");
            using (var table = ar.Table("lineup13", LineUp, ref lineUpSort, ref lineUpAscending))
            {
                for (var i = 0; i < 3; i++)
                {
                    table.Row();
                    table.Cell(i == 0 ? "Rotti Puppe" : i == 1 ? "Mira Sol" : "Kael Varn");
                    using (table.CellContent())
                    {
                        ar.JobBadge((uint)(19 + i));
                        ImGui.SameLine();
                        ar.JobBadge((uint)(24 + i));
                    }

                    table.Cell(i == 1 ? "Healer swap" : "Main tank");
                }
            }
        }
    }
}
