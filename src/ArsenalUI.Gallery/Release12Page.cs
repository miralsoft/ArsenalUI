using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Everything new or changed in 1.2, in one place, to check it in the game.</summary>
internal sealed class Release12Page
{
    private static readonly LegendEntry[] LegendEntries =
    [
        new(LegendSymbol.Check, "Done"),
        new(LegendSymbol.Clock, "Waiting"),
        new(LegendSymbol.Cross, "Missing"),
        new(LegendSymbol.Filled, "Reached"),
        new(LegendSymbol.Outlined, "Not yet"),
    ];

    private static readonly string[] ManyTabs = ["Overview", "Ausrüstung", "Ziele", "Beschaffung", "Teams", "Kalender", "Teilen", "Statistik", "Einstellungen", "Neuigkeiten"];

    private static readonly PickerItem[] Items =
    [
        new("Versatile Lure") { Subtitle = "Bait · 3 in inventory", GameIcon = 27023, Category = 0 },
        new("Fisher") { Subtitle = "Job · level 100", GameIcon = 62118, Category = 1 },
        new("Merlthor Goby") { Subtitle = "Fish · Lower La Noscea", Icon = FontAwesomeIcon.Fish, Category = 0 },
        new("Little Wobbler") { Subtitle = "Bait", Icon = FontAwesomeIcon.Fish, Category = 0 },
        new("Paladin") { Subtitle = "Job · level 90", Icon = FontAwesomeIcon.ShieldAlt, Category = 1 },
        new("White Mage") { Subtitle = "Job · level 80", Icon = FontAwesomeIcon.Heart, Category = 1 },
        new("Dragoon") { Subtitle = "Job · level 70", Icon = FontAwesomeIcon.Fire, Category = 1 },
        new("Moth Pupa") { Subtitle = "Bait", Icon = FontAwesomeIcon.Bug, Category = 0 },
        new("Lugworm") { Subtitle = "Bait", Icon = FontAwesomeIcon.Bug, Category = 0 },
        new("Fisher's Rod") { Subtitle = "Tool", Icon = FontAwesomeIcon.Wrench, Category = 2 },
    ];

    private static readonly string[] Categories = ["Baits", "Jobs", "Tools"];

    private static readonly MitMechanic[] Mechanics =
    [
        new(-10f, "Pre-pull shield"),
        new(8f, "Raidwide Inferno", true) { Kind = MechanicKind.Raidwide },
        new(12f, "Tank buster on the main tank") { Kind = MechanicKind.TankBuster },
        new(14f, "Spread markers") { Kind = MechanicKind.Spread },
        new(40f, "Stack on the healer") { Kind = MechanicKind.Stack },
        new(62f, "Add phase: kill the adds before they reach the boss", true) { Kind = MechanicKind.Raidwide },
        new(95f, "Enrage cast"),
    ];

    private static readonly MitLane[] Lanes =
    [
        new("Paladin", 62119u, [new MitAction(7f, 2502, "Divine Veil", 30f, 90f), new MitAction(60f, 2502, "Divine Veil", 30f, 90f)]),
        new("White Mage", 62124u, [new MitAction(6f, 2640, "Temperance", 20f, 120f)]),
        new("Dragoon", 62122u, [new MitAction(10f, 2241, "Feint", 10f, 90f)]),
    ];

    private static readonly MitPhase[] Phases = [new(-10f, "Pre-pull"), new(0f, "P1"), new(60f, "P2 Adds"), new(90f, "P3")];

    private static readonly SourceStep[] Sourcing =
    [
        new("Buy the token from the vendor in Radz-at-Han", 65071) { Done = true },
        new("Trade tokens and tomestones for the coat", 65049) { Have = 2, Need = 4, ActionLabel = "Show on map", Counts = [new SourceCount(375, 825, 65049)] },
        new("The old vendor in the Crystarium", 65071) { Unavailable = true },
        new("Upgrade with Twine", 65071) { Have = 0, Need = 1 },
    ];

    private static readonly GearPiece?[] Current =
    [
        new GearPiece(30307, "Credendum Rod", 600), null, new GearPiece(30308, "Credendum Hat", 600), new GearPiece(30309, "Credendum Coat", 600),
        new GearPiece(30310, "Credendum Gloves", 600), null, new GearPiece(30312, "Credendum Boots", 600), new GearPiece(30313, "Credendum Earrings", 600),
        new GearPiece(30314, "Credendum Necklace", 600), new GearPiece(30315, "Credendum Bracelet", 600), new GearPiece(30316, "Credendum Ring", 600), new GearPiece(30316, "Credendum Ring", 600), null,
    ];

    private static readonly GearPiece?[] Target =
    [
        new GearPiece(30307, "Credendum Rod", 600), null, new GearPiece(30308, "Credendum Hat", 600), new GearPiece(30340, "Augmented Coat", 610),
        new GearPiece(30310, "Credendum Gloves", 600), new GearPiece(30311, "Credendum Trousers", 600), new GearPiece(30312, "Credendum Boots", 600), new GearPiece(30313, "Credendum Earrings", 600),
        new GearPiece(30314, "Credendum Necklace", 600), new GearPiece(30315, "Credendum Bracelet", 600), new GearPiece(30316, "Credendum Ring", 600), new GearPiece(30316, "Credendum Ring", 600), null,
    ];

    private readonly ArsenalWindow window;
    private readonly Plugin plugin;
    private readonly LogBuffer log = new(200);
    private readonly bool[,] availability = new bool[7, 16];
    private readonly string[] days = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    private bool notify = true;
    private bool sound = true;
    private float volume = 0.6f;
    private string server = "Light";
    private bool newestFirst;
    private bool vertical;
    private int picked = 1;
    private int set;
    private int order;
    private int tab;
    private int armed;
    private bool working;
    private DateOnly? day = DateOnly.FromDateTime(DateTime.Now);
    private DateOnly? date = DateOnly.FromDateTime(DateTime.Now);
    private readonly float share = 0.55f;
    private bool menuCheck = true;
    private string settingsQuery = string.Empty;
    private int narrowCombo;
    private int listChoice;
    private readonly uint[] fiveMarks = new uint[5];
    private readonly uint[] oneMark = new uint[1];

    public Release12Page(ArsenalWindow window, Plugin plugin)
    {
        this.window = window;
        this.plugin = plugin;
        log.Add(LogLevel.Info, "Connected to the server; request id 7f3c-12ab-90de, everything in order.");
        log.Add(LogLevel.Debug, "Read 2,041 fish from the log in 12 ms.");
        log.Add(LogLevel.Warning, "GatherBuddy Reborn answered late (1.8 s); the plan waits for it before it moves on to the next fishing hole.");
        log.Add(LogLevel.Error, "The upload failed: the server said 503 Service Unavailable. It is tried again in a minute.");
        log.Add(LogLevel.Info, "Moving to the fishing hole Moraby Drydocks.");
        for (var d = 1; d < 6; d++)
        {
            for (var r = 4; r < 12; r++)
            {
                availability[d, r] = (d + r) % 3 != 0;
            }
        }
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("New in 1.2", "Everything Eorzea Arsenal 2.0 asked for, to check in the game.");

        using (ar.Card("This window"))
        {
            var keep = window.KeepTitleCase;
            if (ar.Switch("Keep the title's case where the theme sets capitals##keep", ref keep))
            {
                window.KeepTitleCase = keep;
            }

            var menu = window.ShowWindowMenu;
            if (ar.Switch("Offer the window menu behind the three dots##menu", ref menu))
            {
                window.ShowWindowMenu = menu;
            }

            ar.Caption("The icon before the title is the host's WindowIcon; the navigation has groups; the toolbar ends with a link on the right.");
        }

        ar.Gap();

        using (ar.Card("One row, one centre line"))
        {
            ar.RowText("Text, then controls:");
            ImGui.SameLine();
            ar.Button("Button", ButtonKind.Tonal);
            ImGui.SameLine();
            var on = notify;
            if (ar.Switch("Switch##row", ref on))
            {
                notify = on;
            }

            ImGui.SameLine();
            ar.Badge("ready", BadgeState.Ok, compact: true);
            ImGui.SameLine();
            ar.Value("6/11");
            ImGui.SameLine();
            ar.Link("Help", LinkKind.Help, "Opens the help page");
            ar.Space(Spacing.Section);
            ar.Link("Open on the website", LinkKind.External, "https://example.org");
            ImGui.SameLine(0f, ar.Px(24f));
            ar.Link("Go to the settings", LinkKind.Internal);
            ImGui.SameLine(0f, ar.Px(24f));
            ar.Button("With an icon", FontAwesomeIcon.Sync, ButtonKind.Tonal, true, "A button can carry an icon and a description on hover.");
            ar.Space(Spacing.Section);
            ar.ProgressBar(share, null);
            ar.ProgressBar(0.4f, "6/11", "11/11");
        }

        ar.Gap();
        using (ar.Card("States, legend and notices"))
        {
            ar.Legend(LegendEntries);
            ar.Space();
            ar.StateLine(BadgeState.Ok, "Every piece of the set is there and melded as planned.");
            ar.StateLine(BadgeState.Partly, "The coat is the right item, but with other materia than the set wants; this line wraps where the window is narrow, beneath itself rather than beneath the icon.");
            ar.StateLine(BadgeState.Miss, "The trousers are missing.");
            ar.Badge("other materia", BadgeState.Partly);
            ar.Space();
            ar.Callout("A notice without a title, for a page hint that needs no heading.", CalloutKind.Info);
        }

        ar.Gap();
        using (ar.Card("List rows and sections"))
        {
            if (ar.ListItem(new ListEntry("Fisher##row1") { Subtitle = "Job, level 100. A long second line that wraps beneath the title rather than running out of the row.", GameIcon = 62118, Trailing = "x3", Count = 4, Opens = true, Selected = listChoice == 0 }))
            {
                listChoice = 0;
            }

            if (ar.ListItem(new ListEntry("Versatile Lure##row2") { Subtitle = "Opens nothing: no chevron.", GameIcon = 27023, Selected = listChoice == 1 }))
            {
                listChoice = 1;
            }

            ar.ListItem(new ListEntry("Shown only##row3") { Subtitle = "Not clickable: no hover, no hand.", Icon = FontAwesomeIcon.InfoCircle, Clickable = false });
            if (ar.Section("Still needed for this set##needs10"))
            {
                ar.Paragraph("The section shows its title without the part after ##.");
            }

            ar.Caption("A combo keeps the width set with ImGui.SetNextItemWidth:");
            ImGui.SetNextItemWidth(ar.Px(180f));
            ar.Combo("Narrow##combo", ref narrowCombo, ["One", "Two", "Three"]);
        }

        ar.Gap();
        ar.SettingsSearch("##search12", ref settingsQuery, "Search these settings, for example: sound");
        using (ar.Card("Settings rows"))
        {
            using (ar.SettingRow("Notifications", null, "A longer explanation behind the question mark, right after the name, so the control column stays clean."))
            {
                ar.Switch("##notify", ref notify);
            }

            using (ar.DependsOn(notify, "Needs notifications on."))
            {
                using (ar.SettingRow("Sound", "Child row: the name is indented, the control and the rule stay in the parent's column."))
                {
                    ar.Switch("##sound", ref sound);
                }

                using (ar.SettingRow("Volume"))
                {
                    ar.Slider("##volume", ref volume, 0f, 1f, "P0");
                    if (ar.SettingAction("Test"))
                    {
                        window.ShowToast("Ping.", ToastKind.Info);
                    }
                }
            }

            ar.SettingTextField("Server", "The data centre to ask first.", ref server, "for example Light");
            ar.LauncherSettings(plugin.Launcher);
        }

        using (ar.Card("A card with nothing to find"))
        {
            ar.Paragraph("While searching, this card stays away: none of its rows match.");
            using (ar.SettingRow("Colour blind mode"))
            {
                var off = false;
                ar.Switch("##colour", ref off);
            }
        }

        using (ar.SettingsBlock("connection account discord link"))
        {
            ar.Callout("A block found by its keywords: search for connection.", CalloutKind.Info);
        }

        ar.SettingsSearchEnd();

        ar.Gap();
        using (ar.Card("Log"))
        {
            ar.Switch("Newest first##log", ref newestFirst);
            if (ar.Button("Add a line", ButtonKind.Tonal))
            {
                log.Add(LogLevel.Info, "A new line at " + DateTime.Now.ToString("T", System.Globalization.CultureInfo.CurrentCulture) + ".");
            }

            ar.LogView("log12", log, new LogViewOptions { Height = 180f, NewestFirst = newestFirst, AllowClear = true });
        }

        ar.Gap();
        using (ar.Card("Picker, flow and dialogs"))
        {
            using (ar.Flow())
            {
                using (ar.FlowBlock("Item"))
                {
                    ar.Picker("##item", ref picked, Items, null, Categories);
                }

                using (ar.FlowBlock("Set", 160f))
                {
                    ar.Combo("##set", ref set, ["Raid", "Savage", "Ultimate"]);
                }

                using (ar.FlowBlock("Order", 160f))
                {
                    ar.SegmentedControl("##order", ref order, ["Name", "Level"]);
                }
            }

            ar.Space(Spacing.Section);
            if (ar.ArmButton("Delete the plan", !working, 4f, ButtonKind.Danger))
            {
                armed++;
                window.ShowToast("Deleted, " + armed.ToString(System.Globalization.CultureInfo.CurrentCulture) + " times.", ToastKind.Success);
            }

            ImGui.SameLine();
            ar.Button("Neighbour stays put", ButtonKind.Tonal);
            ar.Switch("A call is running (greys the confirm button)##busy", ref working);
            if (ar.Button("Open a dialog", ButtonKind.Tonal))
            {
                ar.OpenConfirm("##confirm12");
            }

            ar.ConfirmDialog("##confirm12", "Leave the team?", "You can join again with an invitation.", "Leave", destructive: true, confirmEnabled: !working);
            if (ar.BeginContextMenu("##menu12"))
            {
                ar.MenuHeader("Gallery", FontAwesomeIcon.Fish);
                ar.MenuItem("Copy", FontAwesomeIcon.Copy, "Ctrl+C");
                if (ar.MenuCheck("Show in the list", menuCheck, FontAwesomeIcon.Eye))
                {
                    menuCheck = !menuCheck;
                }

                if (ar.BeginSubmenu("Move to", FontAwesomeIcon.FolderOpen))
                {
                    ar.MenuItem("Raid set");
                    ar.MenuItem("Crafting set");
                    ar.EndMenu();
                }

                ar.MenuSeparator();
                ar.MenuItem("Delete", FontAwesomeIcon.Trash, danger: true);
                ar.EndMenu();
            }

            ar.Caption("Right-click the dialog button for the menu with a submenu.");
        }

        ar.Gap();
        using (ar.Card("Tabs, calendar and dates"))
        {
            ar.Tabs("##many", ref tab, ManyTabs);
            ar.DateField("Day", ref date);
            if (ar.Button("Back to this month", ButtonKind.Text))
            {
                ar.SetCalendarMonth("##cal12", DateOnly.FromDateTime(DateTime.Now));
            }

            ar.SetCalendarRange("##cal12", DateOnly.FromDateTime(DateTime.Now).AddMonths(-2), DateOnly.FromDateTime(DateTime.Now).AddMonths(3));
            for (var i = 0; i < fiveMarks.Length; i++)
            {
                fiveMarks[i] = ar.SeriesColor(i);
            }

            oneMark[0] = ar.SeriesColor(1);
            ar.Calendar("##cal12", ref day, d => d.Day % 5 == 0 ? fiveMarks : d.Day % 3 == 0 ? oneMark : []);
        }

        ar.Gap();
        using (ar.Card("Mitigation timeline"))
        {
            ar.Switch("Time running down##vertical", ref vertical);
            ar.MitigationTimeline("##mit12", Mechanics, Lanes, 120f, new MitTimelineOptions { Vertical = vertical, Phases = Phases, PixelsPerSecond = 6f, Height = 320f });
        }

        ar.Gap();
        using (ar.Card("Gear"))
        {
            ar.GearSlots("##gear12", Current, new GearSlotsOptions
            {
                States = slot => slot == GearSlot.Body ? BadgeState.Partly : slot == GearSlot.Legs ? BadgeState.Miss : BadgeState.Ok,
                ContextMenu = slot =>
                {
                    ar.MenuItem("Show the target piece", FontAwesomeIcon.Bullseye);
                    ar.MenuItem("Mark as done", FontAwesomeIcon.Check);
                },
            });
            ar.Space(Spacing.Section);
            ar.GearCompare("##compare12", Current, Target, slot => slot == GearSlot.Body ? GearMatch.OtherMateria : slot == GearSlot.Legs ? GearMatch.Missing : GearMatch.Same);
            ar.Space(Spacing.Section);
            ar.SourcingSteps(Sourcing);
            ImGui.Button("Hover for the steps in a tooltip");
            if (ar.BeginRichTooltip(420f))
            {
                ar.SourcingSteps(Sourcing);
                ar.Divider();
                ar.Caption("Cards and the width they set do not squeeze a tooltip.");
                ar.EndRichTooltip();
            }
        }

        ar.Gap();
        using (ar.Card("Carousel and availability"))
        {
            ar.Carousel("##carousel12", 3, page =>
            {
                ar.Heading("Page " + (page + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
                ar.Paragraph("The frame is as tall as the page; the arrows stop at the first and the last page.");
                if (page == 1)
                {
                    ar.GearCompare("##carousel-compare", Current, Target);
                }
            }, new CarouselOptions());
            if (ar.Button("Show the last page", ButtonKind.Text))
            {
                ar.SetCarouselPage("##carousel12", 2);
            }

            ar.AvailabilityGrid("##availability12", availability, days, 36, null, readOnly: true);
            ar.Caption("Read only: shown, not edited.");
        }
    }
}
