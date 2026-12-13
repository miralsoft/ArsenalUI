using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Game icons, list rows, figures, charts, gauge, timeline, countdown, heat map, loading and callouts.</summary>
internal sealed class DisplayPage
{
    private static readonly float[] Catches = [3, 5, 4, 8, 6, 9, 12, 10, 14, 13, 17, 15, 19];
    private static readonly float[] Week = [12, 18, 7, 22, 15, 26, 9];
    private static readonly string[] Days = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];
    private static readonly string[] Hours = ["0", "4", "8", "12", "16", "20"];
    private static readonly string[] Zones = ["Limsa", "Gridania", "Ul'dah", "Ishgard"];
    private static readonly float[] Weather = [0.1f, 0.4f, 0.9f, 0.6f, 0.2f, 0.0f, 0.7f, 0.8f, 0.3f, 0.1f, 0.5f, 0.9f, 0.2f, 0.2f, 0.6f, 1.0f, 0.4f, 0.1f, 0.9f, 0.7f, 0.3f, 0.5f, 0.8f, 0.2f];
    private static readonly TimelineEntry[] Events =
    [
        new("02:10", "Silver Lantern Eel caught", "Moonlit Shallows, with Versatile Lure.", BadgeState.Ok),
        new("02:35", "Fog began", "The window for Ashen Carp opens.", BadgeState.Wait),
        new("03:05", "Route failed", "No path to Black Tide Grouper.", BadgeState.Danger),
        new("04:00", "Next check", null, BadgeState.Neutral),
    ];

    private readonly DateTimeOffset target = DateTimeOffset.UtcNow.AddMinutes(12).AddSeconds(34);
    private static readonly (uint Icon, string Name, string? Sub, int? Qty)[] Tiles =
    [
        (62118, "Fisher", "level 100", null),
        (27023, "Versatile Lure", null, 120),
        (62143, "Beastmaster", "limited", null),
        (62136, "Blue Mage", "not unlocked", null),
    ];

    private int selectedRow;
    private int selectedTile = -1;

    public void Draw(ArFrame ar)
    {
        ar.Display("Display", "Game icons, list rows, figures, charts, a gauge, a timeline, a countdown, a heat map, loading states and callouts.");

        using (var grid = ar.Grid("stats", 220f))
        {
            grid.Cell();
            ar.StatTile("Fish caught", "1,284", "+12 today", true, Catches);
            grid.Cell();
            ar.StatTile("Missing", "118", "-3 this week", true, [140, 135, 131, 128, 124, 121, 118]);
            grid.Cell();
            ar.StatTile("Failed routes", "4", "+2 today", false, [1, 1, 2, 1, 2, 3, 4]);
        }

        ar.Gap();
        using (ar.Card("Callouts"))
        {
            ar.Callout("Patch 7.4", "Thirty-four new fish arrived; the list updates on the next refresh.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Callout("Ready", "Every bait for the next three fish is in your inventory.", CalloutKind.Success);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Callout("Bait runs low", "Only three Versatile Lures are left.", CalloutKind.Warning);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Callout("GatherBuddy Reborn is missing", "Install it to fish automatically; the list still works without it.", CalloutKind.Error);
        }

        ar.Gap();
        using (ar.Card("List rows and game icons"))
        {
            ar.Caption("Game icons come from Dalamud's texture service, which the gallery hands to ArsenalUI.");
            ImGui.Dummy(new Vector2(0f, ar.Px(4f)));
            if (ar.ListItem("Versatile Lure", "Bait · 3 in inventory", gameIcon: 27023, trailing: "x3", selected: selectedRow == 0)) { selectedRow = 0; }
            if (ar.ListItem("Fisher", "Job · level 100", gameIcon: 62118, trailing: "100", selected: selectedRow == 1)) { selectedRow = 1; }
            if (ar.ListItem("Moonlit Shallows", "Fishing spot · La Noscea", FontAwesomeIcon.MapMarkerAlt, trailing: "12 fish", selected: selectedRow == 2)) { selectedRow = 2; }
        }

        ar.Gap();
        using (ar.Card("Jobs and items"))
        {
            ar.Caption("Job badges, with name and level");
            ar.JobBadge(18);
            ImGui.SameLine();
            ar.JobBadge(43, showName: true);
            ImGui.SameLine();
            ar.JobBadge(19, showName: true, level: 100);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Which jobs can use it");
            ar.JobIcons([19, 21, 32, 37, 24, 28, 33, 40, 20, 22], 24f, max: 7);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Levels");
            ar.JobLevel(18, 100);
            ar.JobLevel(16, 87);
            ar.JobLevel(43, 30, 50);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Items on one line");
            ar.ItemLabel(27023, "Versatile Lure", 3);
            ar.ItemLabel(29651, "Moonlit Shallows Eel", highQuality: true);
            ar.IconLabel("Available now", FontAwesomeIcon.Clock);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Overlapping icons, for a party or a reward set");
            ar.IconStack([62119, 62124, 62122, 62123, 62125, 62138, 62141, 62143], 28f, 5);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Tiles for collections");
            for (var i = 0; i < Tiles.Length; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine();
                }

                if (ar.IconTile(Tiles[i].Icon, Tiles[i].Name, Tiles[i].Sub, Tiles[i].Qty, selectedTile == i, owned: i != 3))
                {
                    selectedTile = i;
                }
            }
        }

        ar.Gap();
        using (ar.Card("Charts"))
        {
            ar.Caption("Catches per day");
            ar.BarChart("week", Week, Days, 110f);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Caption("Trend");
            ar.Sparkline(Catches, 48f);
        }

        ar.Gap();
        using (ar.Card("Gauge, countdown and time"))
        {
            ar.Gauge(0.91f, "Fishing log");
            ImGui.SameLine(0f, ar.Px(48f));
            ImGui.BeginGroup();
            ar.Countdown(target - DateTimeOffset.UtcNow, "until the next window");
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Countdown(TimeSpan.FromSeconds(Math.Max(0, 59 - (DateTimeOffset.UtcNow.Second))), "last minute, in the house colour");
            ImGui.EndGroup();
        }

        ar.Gap();
        using (ar.Card("Timeline"))
        {
            ar.Timeline(Events);
        }

        ar.Gap();
        using (ar.Card("Heat map"))
        {
            ar.Caption("Chance of fog per zone and Eorzean hour");
            ar.Heatmap("weather", 6, Weather, Hours, Zones);
        }

        ar.Gap();
        using (ar.Card("Loading"))
        {
            ar.Spinner();
            ImGui.SameLine(0f, ar.Px(12f));
            ImGui.TextUnformatted("Loading the fishing log");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Skeleton(3);
        }
    }
}
