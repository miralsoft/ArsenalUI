using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Fishing bite, inventory, log, hold and cooldown buttons, resets, retainers and more.</summary>
internal sealed class ToolsPage
{
    private const string Json = """
        {
          "plugin": "Complete Fishbook",
          "version": "1.4.0",
          "alarms": [
            { "fish": "Crimson Kelp", "eorzea": "04:00", "sound": true },
            { "fish": "Night fish", "eorzea": "22:00", "sound": false }
          ],
          "theme": { "preset": "arsenal", "scale": 1.17 },
          "lastSeen": null
        }
        """;

    private static readonly DyeColor[] Dyes =
    [
        new("Snow White", 0xFFF0F0F0),
        new("Soot Black", 0xFF2A2A2A),
        new("Rolanberry Red", 0xFF3A2A9E),
        new("Celeste Green", 0xFF8FD69B),
        new("Ink Blue", 0xFF6B3A1E),
        new("Royal Yellow", 0xFF47C5E8),
        new("Wine Red", 0xFF2E1A6B),
        new("Lavender Purple", 0xFFC79AB8),
        new("Bone White", 0xFFB8D6E0),
        new("Coral Pink", 0xFF8C8CF0),
        new("Turquoise Blue", 0xFFB3A21A),
        new("Pure White", 0xFFFFFFFF),
    ];

    private static readonly DutyInfo Duty = new("The Aetherfont", 62021, "Dungeon")
    {
        Level = 91,
        ItemLevel = 645,
        Party = (1, 1, 2),
        Rewards = [65002, 65049],
        TimeLimit = TimeSpan.FromMinutes(90),
    };

    private readonly InventorySlot?[] bag = new InventorySlot?[35];
    private readonly RetainerInfo[] retainers;
    private readonly LogBuffer log = new(200);
    private readonly float[] low = [11800, 12100, 12500, 12000, 13200, 14100, 14000, 14700, 14300, 15100];
    private readonly float[] high = [13100, 13600, 14200, 13900, 15000, 16400, 15900, 16800, 16100, 17200];
    private readonly float[] middle = [12400, 12900, 13300, 12800, 14100, 15200, 14900, 15800, 15200, 16100];
    private readonly string[] days = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10"];
    private double castAt = -1;
    private string search = string.Empty;
    private int dye = 2;
    private DateOnly? date;
    private bool busy;
    private int lines;

    public ToolsPage()
    {
        string[] names = ["Crimson Kelp", "Chondrite", "Integral Log", "Wind Crystal", "Fire Crystal", "Hi-Cordial", "Gysahl Greens"];
        for (var i = 0; i < 20; i++)
        {
            bag[i] = new InventorySlot((uint)(29723 + (i * 7)), names[i % names.Length], i % 4 == 0 ? 1 : 12 + i, HighQuality: i % 5 == 1);
        }

        var now = DateTimeOffset.Now;
        retainers =
        [
            new("Mira", 18, now.AddMinutes(42), 120),
            new("Kael", 16, now.AddMinutes(-5), 168),
            new("Tobi", 17, null, 60),
        ];
        log.Add(LogLevel.Info, "Gallery started.");
        log.Add(LogLevel.Debug, "Theme arsenal resolved in 0.4 ms.");
        log.Add(LogLevel.Warning, "Icon 999999 is not in the game; a placeholder is drawn.");
        log.Add(LogLevel.Error, "Universalis did not answer within 10 seconds.");
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("Tools", "Fishing bite, inventory, log, hold and cooldown buttons, resets, retainers, dyes, duty, data, date, loading and a band chart.");

        using (ar.Card("Bite"))
        {
            var since = castAt < 0 ? 0f : (float)(ar.Now - castAt);
            var tug = castAt >= 0 && since is >= 18f and < 21f ? BiteTug.Heavy : castAt >= 0 && since is >= 8f and < 9.5f ? BiteTug.Light : BiteTug.None;
            ar.BiteIndicator(tug, since, 15f, 25f);
            if (castAt >= 0 && since > 30f)
            {
                castAt = -1;
            }

            if (ar.Button(castAt < 0 ? "Cast" : "Reel in"))
            {
                castAt = castAt < 0 ? ar.Now : -1;
            }

            ar.Caption("A light tug comes at 8 seconds, a heavy one at 18; the expected fish bites from 15 to 25.");
        }

        ar.Gap();
        using (ar.Card("Inventory"))
        {
            ar.SearchField("bag-search", ref search, "Find in the bag");
            if (ar.InventoryGrid("bag", bag, 7, search) is var slot and >= 0 && bag[slot] is { } item)
            {
                log.Add(LogLevel.Info, $"Clicked {item.Name} in slot {slot + 1}.");
            }
        }

        ar.Gap();
        using (ar.Card("Log"))
        {
            ar.LogView("log", log);
            if (ar.Button("Add lines", ButtonKind.Tonal))
            {
                lines++;
                log.Add((LogLevel)(lines % 4), $"Line {lines}: something happened.");
                log.Add(LogLevel.Info, $"Line {lines}: and something else.");
            }

            ImGui.SameLine();
            if (ar.Button("Clear", ButtonKind.Text))
            {
                log.Clear();
            }
        }

        ar.Gap();
        using (ar.Card("Hold and cooldown"))
        {
            if (ar.HoldButton("Delete all alarms"))
            {
                log.Add(LogLevel.Warning, "All alarms deleted (held to confirm).");
            }

            ImGui.SameLine();
            if (ar.CooldownButton("Refresh prices", 5f, ButtonKind.Tonal))
            {
                log.Add(LogLevel.Info, "Prices requested.");
            }

            ar.Caption("Hold the first for over a second; the second rests five seconds after a click. Both write to the log above.");
        }

        ar.Gap();
        using (var grid = ar.Grid("game", 320f))
        {
            grid.Cell();
            using (ar.Card("Resets"))
            {
                ar.ResetTimers();
            }

            grid.Cell();
            using (ar.Card("Retainers"))
            {
                ar.RetainerList(retainers);
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("more", 320f))
        {
            grid.Cell();
            using (ar.Card("Dyes"))
            {
                ar.DyePalette("dyes", Dyes, ref dye);
                ar.Caption(Dyes[dye].Name);
            }

            grid.Cell();
            using (ar.Card("Duty"))
            {
                ar.DutyCard("duty", Duty);
            }
        }

        ar.Gap();
        using (ar.Card("Data"))
        {
            ar.JsonView("json", Json);
        }

        ar.Gap();
        using (ar.Card("Date and loading"))
        {
            ar.DateField("Remind me on", ref date);
            ar.Gap();
            if (ar.Button(busy ? "Stop loading" : "Load the card below", ButtonKind.Tonal))
            {
                busy = !busy;
            }
        }

        using (ar.Card("A card that loads"))
        {
            ar.Paragraph("While it loads, it is dimmed and its button cannot be clicked.");
            if (ar.Button("Try me"))
            {
                log.Add(LogLevel.Info, "Clicked the card's button.");
            }
        }

        ar.BusyOverlay(busy);

        ar.Gap();
        using (ar.Card("Price band"))
        {
            ar.AreaChart("band", low, high, middle, days);
            ar.Caption("Lowest to highest price per day as a band, the average as a line.");
        }
    }
}
