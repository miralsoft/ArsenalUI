using System.Numerics;
using ArsenalUI.Core.Time;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>FFXIV pieces: weather, places, currencies, gear, ingredients, time windows and character cards.</summary>
internal sealed class EorzeaPage
{
    // A sample rate table and sample weather icons; a plugin reads both from the game's sheets.
    private static readonly WeatherRate[] Rates = [new(20, 1), new(50, 2), new(70, 3), new(85, 4), new(100, 7)];
    private static readonly Dictionary<uint, (uint Icon, string Name)> Weathers = new()
    {
        [1] = (60201, "Clear skies"),
        [2] = (60202, "Fair skies"),
        [3] = (60203, "Clouds"),
        [4] = (60204, "Fog"),
        [7] = (60207, "Rain"),
    };

    private static readonly GearPiece?[] Gear =
    [
        new(33720, "Ceremonial Fishing Rod", 710, true),
        null,
        new(40001, "Fisher's Hat", 700),
        new(40002, "Fisher's Vest", 700),
        new(40003, "Fisher's Gloves", 700),
        new(40004, "Fisher's Trousers", 700),
        new(40005, "Fisher's Boots", 700),
        new(40006, "Earrings of Gathering", 690),
        null,
        new(40008, "Bracelet of Gathering", 690),
        new(40009, "Ring of Gathering", 690),
        new(40009, "Ring of Gathering", 690, true),
        new(4560, "Soul of the Fisher", 30),
    ];

    private readonly Action<string> toast;
    private GearSlot? lastSlot;

    public EorzeaPage(Action<string> toast) => this.toast = toast;

    public void Draw(ArFrame ar)
    {
        ar.Display("Eorzea", "Weather, places, currencies, gear, ingredients, time windows and characters. Icon ids are examples.");

        using (ar.Card("Weather", emphasis: true))
        {
            Span<(DateTimeOffset Start, uint WeatherId)> periods = stackalloc (DateTimeOffset, uint)[6];
            EorzeaWeather.Forecast(DateTimeOffset.UtcNow, Rates, periods);
            Span<WeatherSlot> slots = new WeatherSlot[periods.Length];
            for (var i = 0; i < periods.Length; i++)
            {
                var (icon, name) = Weathers[periods[i].WeatherId];
                slots[i] = new WeatherSlot(periods[i].Start, icon, name);
            }

            ar.EorzeaClock();
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.WeatherForecast(slots);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.WeatherBadge(slots[0].IconId, slots[0].Name);
        }

        ar.Gap();
        using (ar.Card("Places and currencies"))
        {
            if (ar.MapLink("Moonlit Shallows", 21.4f, 12.8f))
            {
                toast("A plugin would open the map here.");
            }

            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Currency(65002, 12_480_311, name: "Gil");
            ar.Currency(65023, 1_640, 2_000, "Poetics");
            ar.Currency(65069, 4_000, 4_000, "Scrips");
        }

        ar.Gap();
        using (ar.Card("Gear"))
        {
            var clicked = ar.GearSlots("gear", Gear);
            if (clicked is { } slot)
            {
                lastSlot = slot;
            }

            ar.Caption(lastSlot is { } s ? $"Last clicked: {s}" : "Click a slot.");
        }

        ar.Gap();
        using (ar.Card("Ingredients"))
        {
            ar.Ingredient(5106, "Iron Ore", 12, 9);
            ar.Ingredient(5059, "Lightning Shard", 3, 8);
            ar.Ingredient(5113, "Copper Ore", 2, 2);
        }

        ar.Gap();
        using (ar.Card("Time windows"))
        {
            var now = DateTimeOffset.UtcNow;
            ar.TimeWindow("Ashen Carp", now.AddMinutes(-2), now.AddMinutes(3), 29651);
            ar.TimeWindow("Silver Lantern Eel", now.AddMinutes(12), now.AddMinutes(17), 29652);
            ar.TimeWindow("Duskfin Sole", now.AddMinutes(-20), now.AddMinutes(-5), 29653);
            ImGui.Dummy(new Vector2(0f, ar.Px(4f)));
            ar.Caption($"Next 02:00 ET in {EorzeaTime.UntilHour(now, 2):mm\\:ss} (real time)");
        }

        ar.Gap();
        using (var grid = ar.Grid("characters", 260f))
        {
            grid.Cell();
            ar.CharacterCard("Rotti Puppe", "Shiva", 18, 100, "main");
            grid.Cell();
            ar.CharacterCard("Kleine Kiste", "Shiva", 16, 87, "retainer");
        }
    }
}
