using System.Numerics;
using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Overlay, alarms, diagnostics, FATE, hunts, macros, community pieces and workbench controls.</summary>
internal sealed class WorkshopPage
{
    private static readonly string[] FilterKeys = ["lvl", "type", "zone"];
    private static readonly string[] Fish = ["Crimson Kelp (lvl 90, ocean)", "Night fish (lvl 70, river)", "Ancient Crab (lvl 90, ocean)", "Sky Eel (lvl 80, sky)"];

    private static readonly NodeItem[] NodeItems =
    [
        new(37823, "Chondrite", 100, 2),
        new(37824, "Bismuth Ore", 85),
        new(37825, "Ra'Kaznar Ore", 42),
        new(2, "Fire Shard", 100, 5),
        new(8, "Wind Crystal", 100, 3),
        new(37826, "Hidden Ore", 10),
    ];

    private static readonly TeleportEntry[] Aetherytes =
    [
        new("Limsa Lominsa", "La Noscea", 107),
        new("Costa del Sol", "La Noscea", 422),
        new("Ul'dah", "Thanalan", 98),
        new("Camp Drybone", "Thanalan", 362),
        new("Tuliyollal", "Yok Tural", 999),
        new("Ok'hanu", "Yok Tural", 999),
    ];

    private static readonly GlamourPiece[] Glamour =
    [
        new(GearSlot.Head, 38402, "Ranger's Hat") { Dye1 = new DyeColor("Soot Black", 0xFF2A2A2A), Dye2 = new DyeColor("Wine Red", 0xFF2E1A6B) },
        new(GearSlot.Body, 38403, "Angler's Coat") { Dye1 = new DyeColor("Celeste Green", 0xFF8FD69B) },
        new(GearSlot.Hands, 38404, "Fingerless Gloves"),
    ];

    private static readonly ToolbarItem[] Actions =
    [
        new(FontAwesomeIcon.Plus, "New alarm"),
        new(FontAwesomeIcon.FileImport, "Import"),
        new(FontAwesomeIcon.Sync, "Refresh"),
    ];

    private readonly ArsenalWindow window;
    private readonly Plugin plugin;
    private readonly List<Alarm> alarms =
    [
        new("Crimson Kelp", 4, 0, 29723),
        new("Night fish", 22, 0, 29724) { Sound = false },
        new("Evening fish", 18, 30, 29726) { Enabled = false },
    ];

    private readonly HuntMark[] hunts;
    private readonly FateInfo[] fates;
    private readonly PartyFinderInfo listing = new("Sanaka Sundream", "Shiva", "The Aetherfont", "Fresh learning party, any job welcome. Be patient and have fun.")
    {
        DutyIcon = 62021,
        Taken = (1, 0, 2),
        Places = (1, 1, 2),
        Remaining = TimeSpan.FromMinutes(47),
    };

    private readonly LogBuffer errors = new(20);
    private readonly HashSet<string> favourites = new(StringComparer.Ordinal) { "Costa del Sol" };
    private readonly List<string> tabs = ["Sanaka", "Mira", "Kael", "Tobi"];
    private readonly DebugSettings debug = new();
    private string macro = "/ac \"Muscle Memory\" <wait.3>\n/ac \"Veneration\" <wait.2>\n/echo Done <se.1>";
    private Vector2? flag = new Vector2(21.4f, 17.8f);
    private string query = "lvl:90 type:ocean kelp";
    private FontAwesomeIcon icon = FontAwesomeIcon.Fish;
    private uint gameIcon = 29723;
    private int tab;
    private string name = string.Empty;
    private string world = string.Empty;
    private double progressStart = -1;

    public WorkshopPage(ArsenalWindow window, Plugin plugin)
    {
        this.window = window;
        this.plugin = plugin;
        var now = DateTimeOffset.Now;
        hunts =
        [
            new("Arch Aethereater", 'S', "Shaaloani", now.AddHours(-30), TimeSpan.FromHours(84), TimeSpan.FromHours(132)),
            new("Keheniheyamewi", 'A', "Urqopacha", now.AddHours(-4.5), TimeSpan.FromHours(4), TimeSpan.FromHours(6)),
            new("Mosshorn", 'B', "Kozama'uka", now.AddHours(-7), TimeSpan.FromHours(1), TimeSpan.FromHours(5)),
            new("Unknown mark", 'A', "Yak T'el", null, TimeSpan.FromHours(4), TimeSpan.FromHours(6)),
        ];
        fates =
        [
            new("The Serpentlord Seethes", 60502, 100, 0.64f) { Ends = now.AddMinutes(12), Bonus = true, Distance = 214 },
            new("Cull of the Wild", 60501, 97, 0.18f) { Ends = now.AddMinutes(2), Distance = 88 },
        ];
        errors.Add(LogLevel.Error, "Universalis did not answer within 10 seconds.");
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("Workshop", "Overlay, alarms, diagnostics, FATE, hunts, macros, community pieces and workbench controls.");

        using (ar.Card("Overlay"))
        {
            var overlay = plugin.Overlay;
            var open = overlay.IsOpen;
            if (ar.Switch("Show the overlay", ref open))
            {
                overlay.IsOpen = open;
            }

            var locked = overlay.Locked;
            if (ar.Switch("Locked (clicks pass through)", ref locked))
            {
                overlay.Locked = locked;
            }

            var opacity = overlay.BackgroundOpacity;
            if (ar.Slider("Background", ref opacity, 0f, 1f))
            {
                overlay.BackgroundOpacity = opacity;
            }

            ar.Caption("Unlocked, drag it anywhere and right-click it for its menu; locked, it lets clicks through to the game.");
        }

        ar.Gap();
        using (ar.Card("Alarms"))
        {
            ar.AlarmList("alarms", alarms);
            if (ar.Button("Add alarm", ButtonKind.Tonal))
            {
                alarms.Add(new Alarm("New alarm", (alarms.Count * 5) % 24));
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("fates", 320f))
        {
            grid.Cell();
            using (ar.Card("FATEs"))
            {
                foreach (var fate in fates)
                {
                    ar.FateCard(fate.Name, fate);
                    ar.Gap();
                }
            }

            grid.Cell();
            using (ar.Card("Weather changes"))
            {
                ar.WeatherChange(60202, "Clouds", 60201, "Clear Skies", active: true);
                ImGui.SameLine();
                ar.WeatherChange(60207, "Rain", 60206, "Fog");
                ar.Caption("The outlined one is the change happening now.");
            }
        }

        ar.Gap();
        using (ar.Card("Progress toast and banner"))
        {
            if (ar.Button("Import the fishing log"))
            {
                progressStart = ar.Now;
            }

            if (progressStart >= 0)
            {
                var share = (float)Math.Min(1.0, (ar.Now - progressStart) / 4.0);
                window.ShowProgress("import", share < 1f ? "Importing the fishing log" : "Fishing log imported", share);
                if (share >= 1f)
                {
                    progressStart = -1;
                }
            }

            ImGui.SameLine();
            if (ar.Button("Show a banner", ButtonKind.Tonal))
            {
                window.ShowBanner("Maintenance on Tuesday from 09:00 to 13:00.", ToastKind.Warning, "Details", () => window.ShowToast("Details would open here.", ToastKind.Info));
            }
        }

        ar.Gap();
        using (ar.Card("Hunts"))
        {
            ar.HuntTracker(hunts);
        }

        ar.Gap();
        using (ar.Card("Macro"))
        {
            ar.MacroEditor("Macro", ref macro);
        }

        ar.Gap();
        using (var grid = ar.Grid("game", 320f))
        {
            grid.Cell();
            using (ar.Card("Gathering node"))
            {
                ar.GatheringNode(new GatheringNodeInfo("Mineral Deposit", 60438, 100, NodeItems));
            }

            grid.Cell();
            using (ar.Card("Teleport"))
            {
                if (ar.TeleportList("aetherytes", Aetherytes, favourites) is { } entry)
                {
                    window.ShowToast($"Teleport to {entry.Name}.", ToastKind.Info);
                }
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("social", 320f))
        {
            grid.Cell();
            using (ar.Card("Chat"))
            {
                var now = DateTimeOffset.Now;
                ar.ChatLine(ChatChannel.Party, "Mira", "Ready when you are!", now.AddMinutes(-3));
                ar.ChatLine(ChatChannel.Tell, "Kael", "Did you catch the kelp? It only bites between four and eight, Eorzea time, so do not miss it.", now.AddMinutes(-2));
                ar.ChatLine(ChatChannel.FreeCompany, "Tobi", "Free company night on Friday.", now.AddMinutes(-1));
                ar.ChatLine(ChatChannel.Echo, string.Empty, "Alarm: Crimson Kelp in 1:20.", now);
            }

            grid.Cell();
            using (ar.Card("Glamour and coordinates"))
            {
                ar.GlamourSlots(Glamour);
                ar.Gap();
                ar.CoordinateField("Flag", ref flag);
            }
        }

        ar.Gap();
        using (ar.Card("Party finder"))
        {
            ar.PartyFinderListing("pf", listing);
        }

        ar.Gap();
        using (var grid = ar.Grid("pickers", 320f))
        {
            grid.Cell();
            using (ar.Card("Icon picker"))
            {
                ar.IconPicker("Icon", ref icon);
            }

            grid.Cell();
            using (ar.Card("Game icon browser"))
            {
                ar.GameIconBrowser("game-icons", ref gameIcon);
            }
        }

        ar.Gap();
        using (ar.Card("Carousel"))
        {
            ar.Carousel("tips", 3, page =>
            {
                ar.Heading(page switch { 0 => "Tip: alarms", 1 => "Tip: the overlay", _ => "Tip: shortcuts" });
                ar.Paragraph(page switch
                {
                    0 => "Alarms ring a minute before the window opens, in real time.",
                    1 => "Lock the overlay to let clicks through to the game.",
                    _ => "Press ? in a window to see its keyboard shortcuts.",
                });
            }, 110f, autoSeconds: 6f);
        }

        ar.Gap();
        using (ar.Card("Search with filters"))
        {
            var parsed = ar.TokenSearch("fish-search", ref query, FilterKeys, "Search fish");
            foreach (var fish in Fish)
            {
                var matches = parsed.Tokens.All(t => fish.Contains(t.Value, StringComparison.OrdinalIgnoreCase))
                    && (parsed.Text.Length == 0 || fish.Contains(parsed.Text, StringComparison.OrdinalIgnoreCase));
                if (matches)
                {
                    ar.Paragraph(fish);
                }
            }
        }

        ar.Gap();
        using (ar.Card("Form errors"))
        {
            var formErrors = new List<FormError>();
            if (name.Length == 0)
            {
                formErrors.Add(new FormError("name", "The character name is missing."));
            }

            if (world.Length == 0)
            {
                formErrors.Add(new FormError("world", "The world is missing."));
            }

            ar.FormErrors(formErrors);
            ar.Gap();
            ar.TextField("Character name", ref name);
            ar.FormAnchor("name");
            ar.TextField("World", ref world);
            ar.FormAnchor("world");
        }

        ar.Gap();
        using (ar.Card("Document tabs"))
        {
            ar.DocumentTabs("characters", tabs, ref tab);
            ar.Paragraph(tabs.Count == 0 ? "All tabs closed." : $"Showing {tabs[Math.Min(tab, tabs.Count - 1)]}.");
            if (tabs.Count < 4 && ar.Button("Reopen all", ButtonKind.Text))
            {
                tabs.Clear();
                tabs.AddRange(["Sanaka", "Mira", "Kael", "Tobi"]);
                tab = 0;
            }
        }

        ar.Gap();
        using (ar.Card("Properties"))
        {
            ar.PropertyGrid(debug);
        }

        ar.Gap();
        using (ar.Card("Diagnostics"))
        {
            ar.DiagnosticsPanel([("Gallery pages", "26")], errors);
        }

        if (ar.FloatingActions("actions", Actions) is var chosen and >= 0)
        {
            window.ShowToast($"{Actions[chosen].Tooltip} chosen.", ToastKind.Info);
        }
    }

    /// <summary>Settings shown by the property grid.</summary>
    internal sealed class DebugSettings
    {
        public bool VerboseLogging { get; set; }

        public int RetryCount { get; set; } = 3;

        public float SoundVolume { get; set; } = 0.6f;

        public string CacheFolder { get; set; } = "cache";

        public ToastKind DefaultToast { get; set; } = ToastKind.Info;
    }
}
