using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Ring and pie charts, a calendar, comparisons, achievements, the celebration and status dots.</summary>
internal sealed class VisualsPage
{
    private static readonly float[] Zones = [412, 288, 196, 61, 23];
    private static readonly string[] ZoneNames = ["Ocean", "River", "Lake", "Sky", "Lava"];
    private static readonly float[] Caught = [1284, 118];
    private static readonly string[] CaughtNames = ["Caught", "Missing"];

    private readonly ArsenalWindow window;
    private readonly Func<DateOnly, int> marks = date => date.Day % 7 == 0 ? 2 : date.Day % 5 == 0 ? 1 : 0;
    private DateOnly? day;
    private DateTimeOffset? unlockedAt;

    public VisualsPage(ArsenalWindow window) => this.window = window;

    public void Draw(ArFrame ar)
    {
        ar.Display("Visuals", "Ring and pie charts, a calendar, comparisons, achievements, a celebration and status dots.");

        using (var grid = ar.Grid("charts", 340f))
        {
            grid.Cell();
            using (ar.Card("Fish by water"))
            {
                ar.DonutChart("zones", Zones, ZoneNames, "980");
            }

            grid.Cell();
            using (ar.Card("Log"))
            {
                ar.DonutChart("log", Caught, CaughtNames, pie: true);
            }
        }

        ar.Gap();
        using (ar.Card("Calendar"))
        {
            ar.Calendar("events", ref day, marks);
            ar.Caption(day is { } d ? $"Selected: {d:d}" : "Dots mark days with events.");
        }

        ar.Gap();
        using (ar.Card("Comparison"))
        {
            ar.Compare("Item level", "690", "710", 20);
            ar.Compare("Gathering", "4,820", "4,960", 140);
            ar.Compare("Time per fish", "3:20", "3:45", 25, higherIsBetter: false);
            ar.Compare("Perception", "4,100", "4,100", 0);
        }

        ar.Gap();
        using (ar.Card("Achievements and celebration"))
        {
            ar.Achievement("First catch", "Caught your first fish with the plugin.", true, FontAwesomeIcon.Fish);
            ImGui.Dummy(new Vector2(0f, ar.Px(4f)));
            ar.Achievement("Big fish hunter", "Caught ten big fish.", unlockedAt is not null, FontAwesomeIcon.Trophy, unlockedAt: unlockedAt);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            if (ar.Button("Unlock and celebrate"))
            {
                unlockedAt = DateTimeOffset.Now;
                window.Celebrate();
                window.ShowToast("Big fish hunter unlocked.", ToastKind.Success);
            }

            ImGui.SameLine();
            if (ar.Button("Lock again", ButtonKind.Text))
            {
                unlockedAt = null;
            }
        }

        ar.Gap();
        using (ar.Card("Status"))
        {
            ar.StatusDot(StatusKind.Online, "GatherBuddy Reborn");
            ar.StatusDot(StatusKind.Busy, "AutoHook: waiting");
            ar.StatusDot(StatusKind.Error, "vnavmesh: missing");
            ar.StatusDot(StatusKind.Offline, "Automation off");
        }
    }
}
