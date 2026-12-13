using ArsenalUI.Core.Game;
using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Gathering and crafting: schedule, recipe tree, collection, materia, rotation and more.</summary>
internal sealed class CraftingPage
{
    private static readonly ScheduleEntry[] Schedule =
    [
        new("Crimson Kelp", 29723, 4, 8),
        new("Legendary node: Ore", 60438, 0, 2),
        new("Night fish", 29724, 22, 2),
        new("Afternoon herb", 60441, 12, 16),
        new("Always open", 29725, 0, 0),
        new("Evening fish", 29726, 18, 20),
    ];

    private static readonly RecipeNode Rod = new("Rod of the Exarch", 38402, 1)
    {
        Ingredients =
        [
            new RecipeNode("Integral Lumber", 37820, 2)
            {
                Yield = 1,
                Ingredients = [new RecipeNode("Integral Log", 37821, 4), new RecipeNode("Wind Crystal", 8, 2)],
            },
            new RecipeNode("Chondrite Ingot", 37822, 3)
            {
                Yield = 2,
                Ingredients = [new RecipeNode("Chondrite", 37823, 5), new RecipeNode("Fire Crystal", 9, 3)],
            },
            new RecipeNode("Wind Crystal", 8, 4),
        ],
    };

    private static readonly RecipeTotal RodTotal = Recipes.Expand(Rod);
    private static readonly IReadOnlyList<(RecipeNode Material, int Needed)> RodMaterials = Recipes.Materials(RodTotal);

    private static readonly Dictionary<string, int> Inventory = new(StringComparer.Ordinal)
    {
        ["Integral Log"] = 12,
        ["Wind Crystal"] = 3,
        ["Chondrite"] = 4,
        ["Fire Crystal"] = 20,
        ["Integral Lumber"] = 0,
    };

    private static readonly MateriaSlot[] Materia =
    [
        new(20248, "Gatherer's Guile XII"),
        new(20249, "Gatherer's Grasp XII"),
        new(null, null),
        new(20248, "Gatherer's Guile XI", Overmeld: true),
        new(null, null, Overmeld: true),
    ];

    private static readonly ItemCardInfo Kelp = new("Crimson Kelp", 29723, "Seafood") { Rarity = ItemRarity.Uncommon };
    private static readonly ItemCardInfo RodItem = new("Rod of the Exarch", 38402, "Fisher's Primary Tool") { Rarity = ItemRarity.Rare, ItemLevel = 710, HighQuality = true };

    private static readonly string[] StatAxes = ["Gathering", "Perception", "GP", "Craftsmanship", "Control", "CP"];
    private static readonly ChartSeries[] Sets =
    [
        new("Current set", [4820, 4100, 950, 3800, 3600, 610]),
        new("New set", [4960, 4300, 980, 3700, 3900, 640]),
    ];

    private static readonly string[] Weeks = ["Week 1", "Week 2", "Week 3", "Week 4"];
    private static readonly ChartSeries[] Catches =
    [
        new("Ocean", [120, 180, 90, 210]),
        new("River", [80, 60, 140, 110]),
        new("Lake", [40, 70, 60, 95]),
    ];

    private static readonly float[] Ranking = [1284, 1120, 980, 640, 210];
    private static readonly string[] RankingNames = ["Sanaka Sundream", "A very long character name", "Fisher Friend", "Angler", "Newcomer"];

    private static readonly IReadOnlyList<DiffLine> GearDiff = LineDiff.Compare(
        ["Head: Exarch Cap", "Body: Exarch Coat", "Hands: Exarch Gloves", "Legs: Exarch Trousers", "Feet: Exarch Boots"],
        ["Head: Exarch Cap", "Body: Indagator's Coat", "Hands: Exarch Gloves", "Legs: Exarch Trousers", "Feet: Indagator's Boots", "Ring: Guile Ring"]);

    private readonly List<CollectionEntry> collection = [];
    private readonly List<RotationStep> rotation =
    [
        new(1953, "Muscle Memory"),
        new(1954, "Veneration"),
        new(1955, "Groundwork"),
        new(1956, "Innovation"),
        new(1957, "Preparatory Touch"),
        new(1958, "Byregot's Blessing"),
        new(1959, "Careful Synthesis"),
    ];

    private readonly ArsenalWindow window;
    private int hour = 4;
    private int minute;
    private int realHour = 20;
    private int realMinute = 30;
    private string search = string.Empty;
    private bool alarms = true;
    private bool sounds;
    private bool caught = true;

    public CraftingPage(ArsenalWindow window)
    {
        this.window = window;
        for (var i = 0; i < 40; i++)
        {
            collection.Add(new CollectionEntry((uint)(4001 + i), $"Mount {i + 1}", i % 3 != 0));
        }
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("Crafting", "Gathering schedule, recipe tree, collection, materia, rotation, charts, comparison and settings search.");

        using (ar.Card("Gathering schedule"))
        {
            ar.GatheringSchedule(Schedule);
            ar.Caption("Open rows first, then by how soon they open; the line is the current Eorzea time, the time on the right is real time.");
        }

        ar.Gap();
        using (ar.Card("Recipe tree"))
        {
            ar.RecipeTree(RodTotal, name => Inventory.TryGetValue(name, out var n) ? n : 0);
            ar.Gap();
            ar.Caption("Materials to gather:");
            foreach (var (material, needed) in RodMaterials)
            {
                ar.Ingredient(material.IconId ?? 0, material.Name, Inventory.TryGetValue(material.Name, out var n) ? n : 0, needed);
            }
        }

        ar.Gap();
        using (ar.Card("Collection"))
        {
            if (ar.CollectionGrid("mounts", collection) is { } entry)
            {
                var index = collection.IndexOf(entry);
                collection[index] = entry with { Owned = !entry.Owned };
            }

            ar.Caption("Click an icon to toggle it. The icon ids are examples.");
        }

        ar.Gap();
        using (var grid = ar.Grid("small", 320f))
        {
            grid.Cell();
            using (ar.Card("Materia and item links"))
            {
                ar.MateriaSlots(Materia);
                ar.Gap();
                ar.Paragraph("Bring");
                ImGui.SameLine();
                ar.ItemLink(Kelp);
                ImGui.SameLine();
                ar.Paragraph("and your");
                ImGui.SameLine();
                ar.ItemLink(RodItem);
            }

            grid.Cell();
            using (ar.Card("Time"))
            {
                ar.TimePicker("Alarm at", ref hour, ref minute, eorzea: true);
                ar.TimePicker("Reminder", ref realHour, ref realMinute);
            }
        }

        ar.Gap();
        using (ar.Card("Rotation and resources"))
        {
            if (ar.CraftRotation("rotation", rotation))
            {
                window.ShowToast("Rotation changed.");
            }

            ar.Caption("Drag to move, right-click to take out.");
            ar.Gap();
            ar.ResourceBar("GP", 650, 950, 100);
            ar.ResourceBar("CP", 612, 612);
            ar.Gap();
            ar.RoleSlots(1, 1, 1, 1, 1, 2);
        }

        ar.Gap();
        using (var grid = ar.Grid("charts", 360f))
        {
            grid.Cell();
            using (ar.Card("Radar"))
            {
                ar.RadarChart("sets", StatAxes, Sets);
            }

            grid.Cell();
            using (ar.Card("Grouped bars"))
            {
                ar.GroupedBarChart("weeks", Weeks, Catches);
            }
        }

        ar.Gap();
        using (ar.Card("Ranking"))
        {
            ar.HorizontalBars(Ranking, RankingNames);
        }

        ar.Gap();
        using (ar.Card("Comparison"))
        {
            ar.CompareView(GearDiff, "Current set", "New set");
        }

        ar.Gap();
        using (ar.Card("Settings search"))
        {
            ar.SettingsSearch("settings", ref search, "Search the settings");
            using (ar.SettingRow("Alarms", "Reminds you before a window opens."))
            {
                ar.Switch("##alarms", ref alarms);
            }

            using (ar.SettingRow("Alarm sound", "Plays a sound with each alarm."))
            {
                ar.Switch("##sounds", ref sounds);
            }

            using (ar.SettingRow("Show caught fish", "Lists fish already in your log."))
            {
                ar.Switch("##caught", ref caught);
            }

            ar.SettingsSearchEnd();
        }
    }
}
