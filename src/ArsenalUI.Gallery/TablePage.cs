using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>The table page: sample rows with search, sorting, selection and row progress.</summary>
internal sealed class TablePage
{
    private static readonly TableColumn[] Columns =
    [
        new("Fish", 2.2f),
        new("Place", 2f),
        new("Opens in", 1.1f) { AlignRight = true },
        new("State", 1.6f) { Sortable = false },
    ];

    private static readonly Sample[] Rows =
    [
        new("Silver Lantern Eel", "Moonlit Shallows", 0, BadgeState.Ok, "ready", 1f),
        new("Ashen Carp", "Cinder Lake", 12, BadgeState.Wait, "waiting", 0.4f),
        new("Glass Minnow", "Crystal Brook", 0, BadgeState.Ok, "ready", null),
        new("Ironjaw Pike", "Forge River", 95, BadgeState.Miss, "no bait", 0.15f),
        new("Duskfin Sole", "Harbour Steps", 34, BadgeState.Wait, "waiting", 0.7f),
        new("Starlit Ray", "Night Coast", 240, BadgeState.Neutral, "not yet", null),
        new("Copper Loach", "Mill Stream", 0, BadgeState.Ok, "ready", 0.9f),
        new("Fogbank Trout", "Misty Fen", 61, BadgeState.Wait, "waiting", null),
        new("Ember Gar", "Cinder Lake", 180, BadgeState.Neutral, "not yet", null),
        new("Pale Sturgeon", "Old Canal", 8, BadgeState.Wait, "waiting", 0.55f),
        new("Thornback Crab", "Harbour Steps", 0, BadgeState.Miss, "no bait", null),
        new("Lantern Squid", "Night Coast", 300, BadgeState.Neutral, "not yet", 0.05f),
        new("Mossback Turtle", "Misty Fen", 0, BadgeState.Ok, "ready", null),
        new("Riverglass Perch", "Crystal Brook", 22, BadgeState.Wait, "waiting", null),
        new("Black Tide Grouper", "Moonlit Shallows", 410, BadgeState.Danger, "route failed", null),
    ];

    private static readonly string[] Places = Rows.Select(r => r.Place).Distinct().Order(StringComparer.CurrentCulture).ToArray();

    private readonly bool[] placeFilter = new bool[Places.Length];
    private int[] order = Enumerable.Range(0, Rows.Length).ToArray();
    private int sortColumn;
    private bool ascending = true;
    private int selected = -1;
    private string search = string.Empty;
    private string lastSearch = string.Empty;

    /// <summary>The heading for the context column.</summary>
    public string ContextTitle => selected < 0 ? "Details" : Rows[selected].Name;

    /// <summary>Set when a row was selected this frame, so the window can open its context column.</summary>
    public bool SelectionMade { get; set; }

    public void Draw(ArFrame ar)
    {
        ar.Display("Table", "Search and filters sit in the window's header and stay while the list scrolls. Drag a header border to resize a column; double-click it to reset.");
        using (ar.Card("Fish"))
        {
            if (order.Length == 0)
            {
                ar.EmptyState("No fish match", "Nothing in the list matches the filter. Clear the search to see every fish.", Dalamud.Interface.FontAwesomeIcon.Search);
            }
            else
            {
                using var table = ar.Table("fish", Columns, ref sortColumn, ref ascending, 300f);
                if (table.SortChanged)
                {
                    Sort();
                }

                foreach (var index in order)
                {
                    var row = Rows[index];
                    if (table.Row(index == selected, row.Progress))
                    {
                        selected = index == selected ? -1 : index;
                        SelectionMade = selected >= 0;
                    }

                    table.Cell(row.Name);
                    table.CellMuted(row.Place);
                    if (row.Minutes == 0)
                    {
                        table.Cell("now", ar.Style.AccentText);
                    }
                    else
                    {
                        table.Cell(row.Minutes);
                    }

                    table.CellBadge(row.StateText, row.State);
                }
            }
        }

    }

    /// <summary>The header region of the table page: search and place filters.</summary>
    public void DrawHeader(ArFrame ar)
    {
        if (ar.SearchField("table-search", ref search, "Filter by fish or place") || !ReferenceEquals(search, lastSearch))
        {
            Filter();
        }

        ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
        if (ar.FilterChips("places", Places, placeFilter))
        {
            Filter();
        }
    }

    public void DrawContext(ArFrame ar)
    {
        if (selected < 0)
        {
            ar.Paragraph("Click a row to select it; click it again to clear the selection.");
        }
        else
        {
            var row = Rows[selected];
            ar.KeyValue("Place", row.Place);
            ar.KeyValue("Opens in", row.Minutes == 0 ? "now" : $"{row.Minutes} minutes");
            ar.KeyValue("State", row.StateText);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.ProgressMeter(row.Progress ?? 0f, "Attempts towards the next catch");
            ImGui.Dummy(new Vector2(0f, ar.Px(12f)));
            ar.Badge(row.StateText, row.State);
            ImGui.Dummy(new Vector2(0f, ar.Px(12f)));
            ar.Button("Show route", ButtonKind.Tonal);
            ImGui.SameLine();
            ar.Button("Mark caught", ButtonKind.Text);
        }
    }

    private void Filter()
    {
        lastSearch = search;
        order = Enumerable.Range(0, Rows.Length)
            .Where(i => search.Length == 0
                || Rows[i].Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || Rows[i].Place.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Where(i => !placeFilter.Any(f => f) || placeFilter[Array.IndexOf(Places, Rows[i].Place)])
            .ToArray();
        Sort();
    }

    private void Sort()
    {
        // Sorting allocates a comparison once per click, never per frame.
        Comparison<int> compare = sortColumn switch
        {
            1 => (a, b) => string.Compare(Rows[a].Place, Rows[b].Place, StringComparison.CurrentCulture),
            2 => (a, b) => Rows[a].Minutes.CompareTo(Rows[b].Minutes),
            _ => (a, b) => string.Compare(Rows[a].Name, Rows[b].Name, StringComparison.CurrentCulture),
        };
        Array.Sort(order, ascending ? compare : (a, b) => compare(b, a));
    }

    private sealed record Sample(string Name, string Place, int Minutes, BadgeState State, string StateText, float? Progress);
}
