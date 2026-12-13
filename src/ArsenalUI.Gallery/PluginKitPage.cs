using ArsenalUI.Core.Editing;
using ArsenalUI.Core.Notes;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>What the MIRAL plugins need: release notes, dependencies, settings, tables, views, and their special pieces.</summary>
internal sealed class PluginKitPage
{
    private const string NotesJson = """
        {
          "versions": [
            {
              "version": "0.2.0", "date": "2026-12-12",
              "summary": "Complete Fishbook now fishes the fish your log still misses.",
              "added": ["One switch starts it all.", "Missing bait is skipped until you have it."],
              "changed": ["The table keeps the fish being fished at the top."],
              "fixed": ["The minimap button no longer covers open windows."]
            },
            { "version": "0.1.0", "date": "2026-11-20", "added": ["First release."] }
          ]
        }
        """;

    private static readonly PluginDependency[] Dependencies =
    [
        new("GatherbuddyReborn", "GatherBuddy Reborn") { Purpose = "Travels, waits for weather and time, and casts." },
        new("AutoHook", "AutoHook") { Purpose = "Hooks with the right hookset." },
        new("vnavmesh", "vnavmesh") { Purpose = "Walks and flies to the fishing hole." },
        new("SomethingOptional", "Something optional") { Required = false, Purpose = "Nice to have, not needed.", RepositoryUrl = "https://example.org/repo.json" },
    ];

    private static readonly TableColumn[] Columns = [new("Fish", 2f), new("Bait", 1.5f), new("Status", 1f)];

    private static readonly DependencyCheck[] ChecksMet =
    [
        new("GatherBuddy Reborn answers its automation IPC", CheckState.Ok),
        new("GatherBuddy Reborn: auto-gather on", CheckState.Ok),
        new("GatherBuddy Reborn: use Collectables on", CheckState.Waiting) { Help = "Asked once GatherBuddy Reborn has loaded." },
    ];

    private static readonly DependencyCheck[] ChecksFailing =
    [
        new("GatherBuddy Reborn answers its automation IPC", CheckState.Failed) { Help = "No answer: update GatherBuddy Reborn or reload it." },
        new("GatherBuddy Reborn: auto-gather on", CheckState.Failed) { Help = "Turn it on in GatherBuddy Reborn's settings.", FixLabel = "Open its settings", Fix = static () => { } },
        new("A nice extra", CheckState.Failed) { Required = false },
    ];

    private static readonly TableColumn[] NarrowColumns = [new("Fish", 1.4f), new("Ready to catch", 0.7f), new("Waiting for it", 0.7f), new("Baits", 1.6f)];

    private static readonly (string Name, uint Color)[] Teams = [("Static", 0xFFE8AE5A), ("Free company", 0xFF6FD39B), ("Linkshell", 0xFF5A8CE8)];

    private static readonly MitMechanic[] Mechanics =
    [
        new(12, "Raidwide", true), new(31, "Tankbuster", true), new(55, "Spread"), new(78, "Raidwide", true), new(104, "Enrage cast", true),
    ];

    private static readonly MitLane[] Lanes =
    [
        new("Tank", 62119, [new(10, 3040, "Reprisal", 10, 60), new(29, 3041, "Rampart", 20, 90), new(76, 3040, "Reprisal", 10, 60)]),
        new("Healer", 62124, [new(11, 3042, "Temperance", 20, 120), new(102, 3043, "Liturgy", 12, 180)]),
        new("Melee", 62130, [new(12, 3044, "Feint", 10, 90), new(77, 3044, "Feint", 10, 90)]),
    ];

    private static readonly SourceStep[] Sourcing =
    [
        new("Clear the weekly raid floor 2 for a coffer.", 65049) { Have = 1, Need = 1 },
        new("Collect 4 tomestones of mathematics.", 65073) { Have = 2, Need = 4 },
        new("Trade at the vendor in Solution Nine.", null) { ActionLabel = "Show on map" },
    ];

    private static readonly IReadOnlyList<ReleaseNote> Notes = ReleaseNotes.Parse(NotesJson, out _);

    private readonly ArsenalWindow window;
    private readonly ArsenalUi ui;
    private readonly Plugin plugin;
    private readonly List<(string Fish, string Bait, string Status, bool Busy, bool Blocked)> rows =
    [
        ("Crimson Kelp", "Krill", "Ready", false, false),
        ("Night fish", "Glowworm", "Fishing now", true, false),
        ("Sky Eel", "Fly", "Missing bait", false, true),
        ("Ancient Crab", "Krill", "Ready", false, false),
        ("Lava Toad", "Worm", "Level too low", false, true),
    ];

    private readonly MultiSelection<string> selection = new(StringComparer.Ordinal);
    private readonly List<SavedView> views = [new("Ocean", "type:ocean"), new("Ready", "status:ready")];
    private readonly bool[,] availability = new bool[7, 16];
    private readonly int[,] othersAvailable = new int[7, 16];
    private readonly StageState[] relic = [StageState.Held, StageState.Held, StageState.Ticked, StageState.Missing, StageState.Missing];
    private int sortColumn;
    private bool ascending = true;
    private string viewState = "type:ocean";
    private bool alarms = true;
    private bool sound = true;
    private bool checksMet = true;
    private bool requirementMet = true;
    private bool automation;
    private int narrowSort;
    private bool narrowAscending = true;
    private float textScale = 1f;
    private string apiKey = string.Empty;
    private AccountState account = new(AccountStatus.Disconnected);
    private double accountSince;
    private DateOnly? day;
    private float heading;

    public PluginKitPage(ArsenalWindow window, ArsenalUi ui, Plugin plugin)
    {
        this.window = window;
        this.ui = ui;
        this.plugin = plugin;
        for (var d = 0; d < 7; d++)
        {
            for (var h = 0; h < 16; h++)
            {
                othersAvailable[d, h] = (d * 3 + h) % 5;
            }
        }
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("Plugin kit", "Pieces your plugins built themselves, now in the library.");

        using (ar.Card("Release notes with sections"))
        {
            ar.WhatsNew(Notes, "0.1.0");
        }

        ar.Gap();
        using (ar.Card("Dependencies"))
        {
            ar.Switch("The plugin's own checks pass##checks", ref checksMet);
            ar.Gap();
            var ready = ar.DependencyPanel(Dependencies, checksMet ? ChecksMet : ChecksFailing);
            ar.Caption(ready ? "Everything required is ready." : "Something required is missing; the buttons open Dalamud's installer.");
        }

        ar.Gap();
        using (ar.Card("Settings that depend on others"))
        {
            using (ar.SettingRow("Alarms", "Ring before a window opens."))
            {
                ar.Switch("##alarms", ref alarms);
            }

            using (ar.DependsOn(alarms, "Needs alarms on."))
            {
                using (ar.SettingRow("Sound", "Play the chat sound with each alarm."))
                {
                    ar.Switch("##sound", ref sound);
                }
            }

            ar.Gap();
            ar.Switch("Requirement met##requirement", ref requirementMet);
            using (ar.DependsOn(requirementMet, "Needs GatherBuddy Reborn ready.", indent: false))
            {
                ar.Switch("Automation (greyed, not indented, while a requirement is missing)", ref automation);
            }

            ar.Gap();
            if (ar.TextScaleSetting("Text size of this plugin", ref textScale))
            {
                ui.TextScale = textScale;
            }
        }

        ar.Gap();
        using (ar.Card("Table: selection, pinned and greyed rows"))
        {
            if (ar.SavedViews("views", views, viewState) is { } view)
            {
                Apply(view);
            }
            ar.Gap();
            var order = rows.Select(r => r.Fish).ToList();
            ar.SelectAllShortcut(selection, order);
            using (var table = ar.Table("fish", Columns, ref sortColumn, ref ascending))
            {
                foreach (var row in rows)
                {
                    if (table.Row(selection.Contains(row.Fish), null, row.Blocked, row.Busy))
                    {
                        ar.Select(selection, row.Fish, order);
                    }

                    table.Cell(row.Fish);
                    table.Cell(row.Bait);
                    table.Cell(row.Status);
                }
            }

            ar.Caption($"{selection.Count} selected. Click, Ctrl+click, Shift+click, Ctrl+A. The fish being fished is pinned; blocked ones are greyed.");
        }

        ar.Gap();
        using (ar.Card("Table: narrow columns, cut and wrapped text"))
        {
            using (var table = ar.Table("narrow", NarrowColumns, ref narrowSort, ref narrowAscending))
            {
                table.RowHeight(48f);
                table.Row();
                table.Cell("Merlthor Goby");
                table.Cell(3);
                table.Cell(12);
                table.CellWrapped("Versatile Lure (156), Little Wobbler (12), Moth Pupa (40), Lugworm (3)");
                table.Row();
                table.Cell("A fish with a remarkably long name indeed");
                table.Cell(0);
                table.Cell(1);
                table.Cell("Versatile Lure (156), Little Wobbler (12)");
            }

            ar.Caption("Headers and cells too long for their column end in \"...\" and show in full on hover; the last column of the first row wraps.");
        }

        ar.Gap();
        using (ar.Card("Game: overlays and chat"))
        {
            var tooltipOverlay = plugin.TooltipOverlay;
            var open = tooltipOverlay.IsOpen;
            if (ar.Switch("Show a note beside the game's item tooltip", ref open))
            {
                tooltipOverlay.IsOpen = open;
            }

            if (ar.Button("Write to chat", ButtonKind.Tonal))
            {
                plugin.Messenger.Print("Hello from the gallery.");
            }

            ImGui.SameLine();
            if (ar.Button("Notify with sound", ButtonKind.Tonal))
            {
                plugin.Messenger.Notify("ArsenalUI", "A new FATE appeared.", ToastKind.Info, sound: true);
            }

            ar.Caption("The launcher icon now steps aside when a game window covers it.");
        }

        ar.Gap();
        using (var grid = ar.Grid("compass", 320f))
        {
            grid.Cell();
            using (ar.Card("Compass and tiles"))
            {
                heading = (float)(ar.Now * 0.8 % Math.Tau);
                ar.CompassNeedle(heading - MathF.PI);
                ImGui.SameLine();
                ar.CompassNeedle(0.1f);
                ImGui.SameLine();
                ar.CompassNeedle(0f, arrived: true);
                ar.Gap();
                ar.TileGrid(4, i => ar.GameTile($"set{i}", (uint)(62118 + i), new GameTileMarks
                {
                    Corner = (710 - (i * 5)).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Favourite = i == 0,
                    Active = i == 1,
                    Unavailable = i == 3,
                    Wash = 0xFF3B9A4A,
                    Tooltip = $"Gear set {i + 1}",
                }));
                ar.Gap();
                ar.LayeredIcon(62574, 0xC03B9A4A, overlayIcon: 62009);
                ImGui.SameLine();
                ar.LayeredIcon(62575, 0xC0C9783B, overlayGlyph: FontAwesomeIcon.Hammer);
            }

            grid.Cell();
            using (ar.Card("Relic stages"))
            {
                if (ar.StageTrack("relic", relic, ["Base", "Awakened", "Anima", "Hyperconductive", "Reconditioned"]) is var stage and >= 0)
                {
                    relic[stage] = (StageState)(((int)relic[stage] + 1) % 3);
                }

                ar.Caption("Click a stage to cycle it.");
            }
        }

        ar.Gap();
        using (ar.Card("Tile strip"))
        {
            ar.TileStrip("fates", 8, i =>
            {
                ar.Heading($"#{i + 1}");
                ar.Paragraph(i < 6 ? "FATE" : "Inactive");
                ar.CompassNeedle(i * 0.7f, 18f);
            }, 100f, 130f, pinnedRight: 2);
        }

        ar.Gap();
        using (var grid = ar.Grid("team", 340f))
        {
            grid.Cell();
            using (ar.Card("Team calendar"))
            {
                ar.Calendar("team-days", ref day, date => date.Day % 6 == 0 ? [Teams[0].Color, Teams[1].Color, Teams[2].Color, Teams[0].Color, Teams[1].Color] : date.Day % 4 == 0 ? [Teams[1].Color] : []);
                ar.CalendarLegend(Teams);
            }

            grid.Cell();
            using (ar.Card("When can you play?"))
            {
                ar.AvailabilityGrid("availability", availability, ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"], 36, othersAvailable);
                ar.Caption("Drag to mark; the warmer the cell, the more others can.");
            }
        }

        ar.Gap();
        using (ar.Card("Mitigation plan"))
        {
            ar.MitigationTimeline("mit", Mechanics, Lanes, 120f);
            ar.Caption("The second Reprisal is too early: still on cooldown.");
        }

        ar.Gap();
        using (ar.Card("How to get it"))
        {
            if (ar.SourcingSteps(Sourcing) is var step and >= 0)
            {
                window.ShowToast($"{Sourcing[step].ActionLabel}.", ToastKind.Info);
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("account", 340f))
        {
            grid.Cell();
            using (ar.Card("Account"))
            {
                // A pretend connection: the code is confirmed after eight seconds.
                if (account.Status == AccountStatus.AwaitingCode && ar.Now - accountSince > 8)
                {
                    account = new AccountState(AccountStatus.Connected) { AccountName = "Sanaka Sundream @ Shiva" };
                }

                switch (ar.AccountConnect("account", account))
                {
                    case AccountAction.Connect:
                        accountSince = ar.Now;
                        account = new AccountState(AccountStatus.AwaitingCode) { UserCode = "KX7-42Q", VerificationUrl = "https://example.org/device", CodeExpires = DateTimeOffset.Now.AddMinutes(10) };
                        break;
                    case AccountAction.Cancel:
                    case AccountAction.Disconnect:
                        account = new AccountState(AccountStatus.Disconnected);
                        break;
                }
            }

            grid.Cell();
            using (ar.Card("API key and confirm"))
            {
                ar.SecretField("API key", ref apiKey, "Paste your key");
                ar.Gap();
                if (ar.ArmButton("Delete all goals"))
                {
                    window.ShowToast("All goals deleted.", ToastKind.Warning);
                }
            }
        }
    }

    private void Apply(SavedView view)
    {
        viewState = view.State;
        window.ShowToast($"View \"{view.Name}\" applied.", ToastKind.Info);
    }
}
