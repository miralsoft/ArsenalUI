using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

namespace ArsenalUI.Gallery;

/// <summary>The everyday pieces found in the plugins: table cells, settled saving, relative times, blocked buttons and more.</summary>
internal sealed class EverydayPage
{
    private static readonly TableColumn[] Columns =
    [
        new("", 0.4f) { Sortable = false }, new("Job", 0.5f) { Sortable = false }, new("Gear set", 2f), new("Progress", 1.5f), new("Way", 0.6f) { Sortable = false }, new("Use", 0.8f) { Sortable = false }, new("Pick", 0.5f) { Sortable = false },
    ];

    private static readonly string[] JobNames = ["Paladin", "White Mage", "Dragoon", "Fisher"];
    private static readonly uint[] JobIds = [19, 24, 22, 18];

    private readonly ArsenalWindow window;
    private readonly ArsenalUi ui;
    private readonly Plugin plugin;
    private readonly bool[] favourite = [true, false, false, true];
    private readonly bool[] picked = new bool[4];
    private readonly DateTimeOffset[] moments;
    private readonly List<(string Title, IList<string> Items, IReadOnlyList<string> Default)> roles;
    private readonly List<ConsentItem> consent =
    [
        new("Gear sets", "Your gear sets, to compare them with best-in-slot targets.", true) { Required = true },
        new("Retainer inventories", "What your retainers hold, so purchases skip what you own.") { Preview = "{ \"retainer\": \"Mira\", \"items\": [ { \"id\": 5057, \"count\": 12 } ] }" },
        new("Achievements", "Your achievements, for team goals.") { Preview = "{ \"achievements\": [ 2958, 3011 ] }" },
    ];

    private int sortColumn = 2;
    private bool ascending = true;
    private float volume = 0.5f;
    private int saves;
    private bool simulateCombat;
    private int view;
    private bool hooked;

    public EverydayPage(ArsenalWindow window, ArsenalUi ui, Plugin plugin)
    {
        this.window = window;
        this.ui = ui;
        this.plugin = plugin;
        var now = DateTimeOffset.Now;
        moments = [now.AddSeconds(-20), now.AddMinutes(-12), now.AddHours(-5), now.AddDays(-3), now.AddDays(-70), now.AddMinutes(25)];
        roles =
        [
            ("Tanks", new List<string> { "Paladin", "Warrior", "Dark Knight", "Gunbreaker" }, ["Paladin", "Warrior", "Dark Knight", "Gunbreaker"]),
            ("Healers", new List<string> { "White Mage", "Scholar", "Astrologian", "Sage" }, ["White Mage", "Scholar", "Astrologian", "Sage"]),
        ];
    }

    public void Draw(ArFrame ar)
    {
        HookLauncherOnce();
        ar.Display("Everyday", "Table cells, settled saving, relative times, blocked buttons, rich tooltips, chat links and more.");

        using (ar.Card("Controls inside table cells"))
        {
            using (var table = ar.Table("sets", Columns, ref sortColumn, ref ascending))
            {
                for (var i = 0; i < 4; i++)
                {
                    table.Row(picked[i]);
                    table.CellStar(ref favourite[i]);
                    table.CellIcon(62100 + JobIds[i], JobNames[i]);
                    table.Cell($"Set {i + 1}");
                    table.CellProgress(0.25f * (i + 1), $"{25 * (i + 1)}%");
                    using (table.CellContent())
                    {
                        ar.CompassNeedle(i * 1.1f, 16f);
                    }

                    if (table.CellButton($"Equip##{i}"))
                    {
                        window.ShowToast($"Set {i + 1} equipped.");
                    }

                    table.CellCheckbox(ref picked[i]);
                }
            }

            ar.Caption("Star, job icon, bar, compass, button and check box in cells; clicking them does not click the row.");
        }

        ar.Gap();
        using (ar.Card("Save once, when let go"))
        {
            var changed = ar.Slider("Volume", ref volume, 0f, 1f);
            if (ar.SaveWhenSettled("everyday", changed))
            {
                saves++;
            }

            ar.Caption($"Saved {saves} times. Drag the slider: it saves once when you let go, not on every frame.");
        }

        ar.Gap();
        using (var grid = ar.Grid("times", 320f))
        {
            grid.Cell();
            using (ar.Card("Relative times"))
            {
                ar.TimeAgo(moments[0], "Last sync");
                ar.TimeAgo(moments[1], "Last sync");
                ar.TimeAgo(moments[2], "Last used");
                ar.TimeAgo(moments[3], "Last used");
                ar.TimeAgo(moments[4], "Last used");
                ar.TimeAgo(moments[5], "Next poll");
                ar.Caption("The exact time on hover.");
            }

            grid.Cell();
            using (ar.Card("Blocked with a reason"))
            {
                ar.Switch("Pretend to be in combat", ref simulateCombat);
                var real = plugin.GameState.Check();
                var block = simulateCombat ? GameBlock.InCombat : real;
                if (ar.Button("Switch gear set", ar.BlockText(block), ButtonKind.Fill, showReason: true))
                {
                    window.ShowToast("Switched.");
                }

                ar.Caption(real == GameBlock.None ? "The game allows it right now." : $"Right now in the game: {ar.BlockText(real)}");
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("menus", 320f))
        {
            grid.Cell();
            using (ar.Card("Rich tooltip and icon menu"))
            {
                ar.Button("Hover me", ButtonKind.Tonal);
                if (ar.BeginRichTooltip())
                {
                    ar.Heading("Paladin, set 1");
                    ar.Badge("item level 710", BadgeState.Ok, compact: true);
                    ar.Divider();
                    ar.Paragraph("A note the player wrote, wrapped at the tooltip width so it never runs across the screen.");
                    ar.TimeAgo(moments[2], "Last used");
                    ar.EndRichTooltip();
                }

                ImGui.SameLine();
                if (ar.Button("Views", ButtonKind.Tonal))
                {
                    ImGui.OpenPopup("##views");
                }

                ImGui.PushStyleColor(ImGuiCol.PopupBg, ui.Style.Popup);
                if (ImGui.BeginPopup("##views"))
                {
                    string[] names = ["Tanks", "Healers", "Damage", "Crafters"];
                    uint[] icons = [62581, 62582, 62584, 62586];
                    for (var i = 0; i < names.Length; i++)
                    {
                        if (ar.MenuItem(names[i], icons[i], view == i))
                        {
                            view = i;
                        }
                    }

                    ImGui.EndPopup();
                }

                ImGui.PopStyleColor();
            }

            grid.Cell();
            using (ar.Card("Grouped order"))
            {
                ar.GroupedReorder("roles", roles, s => s);
            }
        }

        ar.Gap();
        using (ar.Card("Launcher, server info bar, chat, fitted window"))
        {
            var dimmed = plugin.Launcher.Dimmed;
            if (ar.Switch("Launcher dimmed (as with automation off)", ref dimmed))
            {
                plugin.Launcher.Dimmed = dimmed;
            }

            ar.Caption("Right-click the launcher or the server info entry: it toggles the dimming. Ctrl and a right-click opens the launcher's menu.");
            var picture = plugin.Launcher.PictureSource is not null;
            if (ar.Switch("Launcher shows a picture (a shared texture, asked for every frame)", ref picture))
            {
                plugin.Launcher.PictureSource = picture ? plugin.Textures.GetFromGameIcon(new GameIconLookup(62118)) : null;
            }

            ar.Caption("Log out to the title screen: the launcher, the server info entry and this window wait for a login (ui.ClientState is set).");
            if (ar.Button("Chat line with a link", ButtonKind.Tonal))
            {
                plugin.Messenger.PrintWithLink("An alarm is set.", "Open the gallery", window.Toggle);
            }

            ImGui.SameLine();
            if (ar.Button("Chat line with an item", ButtonKind.Tonal))
            {
                plugin.Messenger.PrintItem("You caught", 4869, "Merlthor Goby");
            }

            ImGui.SameLine();
            var fitted = plugin.Fitted.IsOpen;
            if (ar.Switch("Fitted window", ref fitted))
            {
                plugin.Fitted.IsOpen = fitted;
            }
        }

        ar.Gap();
        using (ar.Card("A picture from a texture"))
        {
            if (ui.Textures is { } textures)
            {
                var wrap = textures.GetFromGameIcon(new GameIconLookup(62118, true)).GetWrapOrEmpty();
                ar.Picture(wrap.Handle, wrap.Size, 120f);
            }

            ar.Caption("Any texture the plugin loaded, for example a downloaded image, fitted to the width.");
        }

        ar.Gap();
        using (ar.Card("What may be shared"))
        {
            ar.ConsentPanel("consent", consent);
        }
    }

    private void HookLauncherOnce()
    {
        if (hooked)
        {
            return;
        }

        hooked = true;
        plugin.Launcher.RightClick = () => plugin.Launcher.Dimmed = !plugin.Launcher.Dimmed;
        plugin.ServerEntry.RightClick = () => plugin.Launcher.Dimmed = !plugin.Launcher.Dimmed;
    }
}
