using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Sections, grid, split pane, dividers, breadcrumbs, pagination and menus.</summary>
internal sealed class LayoutPage
{
    private static readonly string[] Path = ["Fishbook", "La Noscea", "Moonlit Shallows"];
    private readonly Action<string> toast;
    private int page = 3;
    private string lastChoice = "nothing yet";

    public LayoutPage(Action<string> toast) => this.toast = toast;

    public void Draw(ArFrame ar)
    {
        ar.Display("Layout", "Sections, a grid, a split pane, dividers, breadcrumbs, pages and menus. The search button in the title bar opens the command palette.");

        var crumb = ar.Breadcrumbs("path", Path);
        if (crumb >= 0)
        {
            toast($"Back to {Path[crumb]}");
        }

        ar.Gap();
        if (ar.Section("Grid", badge: "6 cells"))
        {
            using var grid = ar.Grid("cells", 220f);
            for (var i = 0; i < 6; i++)
            {
                grid.Cell();
                using (ar.Card($"Cell {i + 1}"))
                {
                    ar.Paragraph(i % 2 == 0 ? "Cells share the width; narrow the window and they wrap." : "A second line of text in this cell.");
                }
            }
        }

        if (ar.Section("Split pane"))
        {
            using var split = ar.Split("split", 0.35f, 140f);
            ar.Heading("List");
            ar.Paragraph("Drag the divider.");
            split.Next();
            ar.Heading("Details");
            ar.Paragraph("The share of the first pane is kept while the plugin runs.");
        }

        if (ar.Section("Menus"))
        {
            ar.Paragraph($"Last choice: {lastChoice}. Right-click the text button for a context menu.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            if (ar.MenuButton("Sort by", "##sort"))
            {
                lastChoice = "opened the sort menu";
            }

            if (ar.BeginMenu("##sort"))
            {
                if (ar.MenuItem("Name", FontAwesomeIcon.SortAlphaDown)) { lastChoice = "Name"; }
                if (ar.MenuItem("Opens in", FontAwesomeIcon.Clock)) { lastChoice = "Opens in"; }
                if (ar.MenuItem("Place", FontAwesomeIcon.MapMarkerAlt)) { lastChoice = "Place"; }
                ar.EndMenu();
            }

            ImGui.SameLine();
            if (ar.SplitButton("Start fishing", "##start-more"))
            {
                lastChoice = "Start fishing";
            }

            if (ar.BeginMenu("##start-more"))
            {
                if (ar.MenuItem("Start with travel", FontAwesomeIcon.Route)) { lastChoice = "Start with travel"; }
                if (ar.MenuItem("Start here only", FontAwesomeIcon.MapPin)) { lastChoice = "Start here only"; }
                ar.MenuSeparator();
                if (ar.MenuItem("Stop everything", FontAwesomeIcon.Stop, danger: true)) { lastChoice = "Stop everything"; }
                ar.EndMenu();
            }

            ImGui.SameLine();
            ar.Button("Right-click me", ButtonKind.Text);
            if (ar.BeginContextMenu("##context"))
            {
                if (ar.MenuItem("Copy name", FontAwesomeIcon.Copy, "Ctrl+C")) { lastChoice = "Copy name"; }
                if (ar.MenuItem("Pin to top", FontAwesomeIcon.Thumbtack)) { lastChoice = "Pin to top"; }
                ar.MenuSeparator();
                if (ar.MenuItem("Remove", FontAwesomeIcon.Trash, "Del", danger: true)) { lastChoice = "Remove"; }
                if (ar.MenuItem("Not available", FontAwesomeIcon.Ban, enabled: false)) { lastChoice = "?"; }
                ar.EndMenu();
            }
        }

        if (ar.Section("Dividers and pages", defaultOpen: false))
        {
            ar.Divider();
            ar.Divider("or");
            ar.Divider("Older entries");
            ar.Pagination("pages", ref page, 12);
            ar.Caption($"Page {page + 1} of 12");
        }
    }
}
