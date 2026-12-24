using ArsenalUI.Core.Editing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Content and tools: line chart, formatted text, checklist, shortcuts and the smaller helpers.</summary>
internal sealed class ContentPage
{
    private const string Help = """
        # Getting started
        The plugin keeps your **fishing log** in step with the game. Open it with `/fishbook`.

        ## What it does
        - Shows every fish with its *time window* and weather
        - Marks what you have caught
          - updated as you fish
        1. Pick a fish
        2. Follow the [guide](https://github.com)

        > Tip: the search button in the title bar opens the command palette.
        ---
        Plain text after a rule.
        """;

    private static readonly ChartSeries[] Prices =
    [
        new("Shiva", [12400, 12900, 13300, 12800, 14100, 15200, 14900, 15800]),
        new("Odin", [11200, 11500, 11900, 12300, 12100, 12800, 13400, 13100]),
    ];

    private static readonly string[] Days = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun", "Today"];
    private static readonly string[] Steps = ["Install the plugin", "Choose a theme", "Import your fishing log", "Set up alarms", "Catch a big fish"];
    private static readonly float[] Log = [1284, 302, 118];
    private static readonly string[] LogNames = ["Caught", "Available", "Locked"];
    private static readonly string[] Results = ["GatherBuddy Reborn", "Gearset Helper", "Complete Fishbook", "Fate Helper", "AutoHook"];

    private static readonly ToolbarItem[] Tools =
    [
        new(FontAwesomeIcon.ThList, "List"),
        new(FontAwesomeIcon.Th, "Grid"),
        new(FontAwesomeIcon.MapMarkedAlt, "Map"),
        new(FontAwesomeIcon.Clock, "Timeline"),
    ];

    private static readonly GalleryImage[] Images =
    [
        new("Fisher") { GameIcon = 62118 },
        new("Botanist") { GameIcon = 62117 },
        new("Miner") { GameIcon = 62116 },
        new("Beastmaster") { GameIcon = 62143 },
        new("Missing picture") { GameIcon = 999999 },
    ];

    private readonly ArsenalWindow window;
    private readonly bool[] done = [true, true, false, false, false];
    private readonly UndoHistory<int> history = new(3, "Start");
    private string query = "gbr";
    private double caught = 1284;
    private int tool;
    private int rating = 4;
    private int value = 3;

    public ContentPage(ArsenalWindow window) => this.window = window;

    public void Draw(ArFrame ar)
    {
        ar.Display("Content", "Line chart, formatted text, checklist, shortcuts and the smaller helpers.");

        using (ar.Card("Line chart"))
        {
            ar.LineChart("prices", Prices, Days);
        }

        ar.Gap();
        using (ar.Card("Formatted text"))
        {
            ar.MarkdownText(Help);
        }

        ar.Gap();
        using (var grid = ar.Grid("lists", 320f))
        {
            grid.Cell();
            using (ar.Card("Checklist"))
            {
                if (ar.Checklist("setup", Steps, done) && Array.TrueForAll(done, d => d))
                {
                    window.Celebrate();
                }
            }

            grid.Cell();
            using (ar.Card("Keyboard shortcuts"))
            {
                ar.Paragraph("Press ? in this window, or:");
                if (ar.Button("Show shortcuts", ButtonKind.Tonal))
                {
                    window.ToggleShortcuts();
                }

                ar.Caption("The list comes from the palette commands that have a shortcut.");
            }
        }

        ar.Gap();
        using (ar.Card("Copy, highlight, count"))
        {
            ar.CopyField("command", "/fishbook alarm add \"Crimson Kelp\"");
            ar.Gap();
            ar.SearchField("search", ref query, "Search the plugins");
            foreach (var result in Results)
            {
                ar.HighlightedText(result, query);
            }

            ar.Gap();
            ar.CountUp("caught", caught);
            if (ar.Button("Catch 25 more"))
            {
                caught += 25;
            }
        }

        ar.Gap();
        using (ar.Card("Stacked bar"))
        {
            ar.StackedBar("log", Log, LogNames);
        }

        ar.Gap();
        using (ar.Card("Toolbar, rating, undo"))
        {
            ar.IconToolbar("views", Tools, ref tool);
            ImGui.SameLine();
            ar.Paragraph($"View: {Tools[tool].Tooltip}");
            ar.Gap();
            ar.StarRating("rating", ref rating);
            ar.Gap();
            ar.UndoBar("undo", history, v => value = v);
            ImGui.SameLine();
            ar.Paragraph($"Value: {value}");
            if (ar.Button("+1"))
            {
                value++;
                history.Record($"Set to {value}", value);
            }

            ImGui.SameLine();
            if (ar.Button("-1"))
            {
                value--;
                history.Record($"Set to {value}", value);
            }

            ar.Caption("Ctrl+Z and Ctrl+Y work while the window has focus.");
        }

        ar.Gap();
        using (ar.Card("Image gallery"))
        {
            ar.ImageGallery("jobs", Images);
            ar.Caption("Click a picture; the arrow keys go through them.");
        }
    }
}
