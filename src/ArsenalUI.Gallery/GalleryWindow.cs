using System.Numerics;
using System.Reflection;
using ArsenalUI.Core.Themes;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;

namespace ArsenalUI.Gallery;

/// <summary>Every component of the current contract in every state, under the chosen theme.</summary>
internal sealed class GalleryWindow : ArsenalWindow
{
    private static readonly string[] Cities = ["Limsa Lominsa", "Gridania", "Ul'dah", "Ishgard", "Kugane"];

    private readonly List<Action<ArFrame>> pages = [];
    private readonly MoreInputsPage moreInputs = new();
    private readonly LayoutPage layoutPage;
    private readonly DisplayPage displayPage = new();
    private readonly FiltersPage filtersPage = new();
    private readonly EorzeaPage eorzeaPage;
    private readonly InteractionPage interactionPage;
    private readonly VisualsPage visualsPage;
    private readonly GameHudPage gameHudPage;
    private readonly ContentPage contentPage;
    private readonly CraftingPage craftingPage;
    private readonly ToolsPage toolsPage = new();
    private readonly WorkshopPage workshopPage;
    private readonly PluginKitPage pluginKitPage;
    private readonly EverydayPage everydayPage;
    private readonly Release12Page release12Page;
    private readonly Release13Page release13Page;
    private readonly OverlaysPage overlaysPage;
    private readonly int tablePageIndex;
    private readonly int themePageIndex;

    private static readonly string[] Views = ["List", "Map", "Timeline"];
    private static readonly string[] TabNames = ["Missing", "Available", "Caught"];
    private static readonly string[] StepNames = ["Travel", "Bait", "Cast", "Catch"];

    private readonly ThemeEditor editor;
    private readonly TablePage tablePage = new();
    private readonly PartsPage partsPage;
    private int view;
    private int tab;
    private int step = 1;
    private float progress = 0.62f;
    private int bait = 12;
    private int tens = 50;
    private readonly TitleButton notes;
    private readonly TitleButton demoTask;
    private bool demoRunning;
    private bool switchA = true;
    private bool switchB;
    private bool chipA = true;
    private bool chipB;
    private bool chipC;
    private bool nativeCheck = true;
    private float slider = 0.4f;
    private float volume = 70f;
    private int city;
    private int nativeCity;
    private string search = string.Empty;
    private string name = "Rotti Puppe";
    private string note = string.Empty;
    private string nativeInput = "Stock text input";
    private int clicks;
    private double smoothedMicroseconds;

    public GalleryWindow(ArsenalUi ui, Plugin plugin)
        : base(ui, "ArsenalUI Gallery", "main")
    {
        partsPage = new PartsPage(plugin);
        workshopPage = new WorkshopPage(this, plugin);
        pluginKitPage = new PluginKitPage(this, ui, plugin);
        everydayPage = new EverydayPage(this, ui, plugin);
        release12Page = new Release12Page(this, plugin);
        release13Page = new Release13Page(this, plugin);
        layoutPage = new LayoutPage(text => ShowToast(text, ToastKind.Info));
        overlaysPage = new OverlaysPage(this);
        eorzeaPage = new EorzeaPage(text => ShowToast(text, ToastKind.Info));
        interactionPage = new InteractionPage(this);
        visualsPage = new VisualsPage(this);
        gameHudPage = new GameHudPage(this);
        contentPage = new ContentPage(this);
        craftingPage = new CraftingPage(this);
        ShowNotificationCenter = true;
        Subtitle = "contract v1";
        Size = new Vector2(980f, 720f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(640f, 420f) };

        AddPage(new NavItem("Overview", FontAwesomeIcon.Home), DrawOverview);
        AddPage(new NavItem("New in 1.2", FontAwesomeIcon.Star), release12Page.Draw);
        AddPage(new NavItem("New in 1.3", FontAwesomeIcon.Star), release13Page.Draw);
        AddPage(new NavItem("Buttons", FontAwesomeIcon.HandPointer) { Group = "Controls" }, DrawButtons);
        AddPage(new NavItem("Inputs", FontAwesomeIcon.SlidersH) { Group = "Controls" }, DrawInputs);
        AddPage(new NavItem("More inputs", FontAwesomeIcon.Keyboard) { Group = "Controls" }, moreInputs.Draw);
        AddPage(new NavItem("Filters", FontAwesomeIcon.Filter) { Group = "Controls" }, filtersPage.Draw);
        AddPage(new NavItem("Navigation", FontAwesomeIcon.Compass) { Group = "Structure" }, DrawNavigation);
        var layoutIndex = AddPage(new NavItem("Layout", FontAwesomeIcon.ThLarge) { Group = "Structure" }, layoutPage.Draw);
        AddPage(new NavItem("Interaction", FontAwesomeIcon.HandPaper) { Group = "Structure" }, interactionPage.Draw);
        AddPage(new NavItem("Progress", FontAwesomeIcon.ChartPie) { Group = "Showing" }, DrawProgress);
        AddPage(new NavItem("Markers", FontAwesomeIcon.Tags) { Count = 5, Group = "Showing" }, DrawMarkers);
        AddPage(new NavItem("Data", FontAwesomeIcon.ListUl) { Group = "Showing" }, DrawData);
        AddPage(new NavItem("Display", FontAwesomeIcon.ChartBar) { Group = "Showing" }, displayPage.Draw);
        AddPage(new NavItem("Visuals", FontAwesomeIcon.ChartPie) { Group = "Showing" }, visualsPage.Draw);
        AddPage(new NavItem("Eorzea", FontAwesomeIcon.GlobeEurope) { Group = "Game" }, eorzeaPage.Draw);
        AddPage(new NavItem("Game HUD", FontAwesomeIcon.Gamepad) { Group = "Game" }, gameHudPage.Draw);
        AddPage(new NavItem("Content", FontAwesomeIcon.FileAlt) { Group = "Game" }, contentPage.Draw);
        AddPage(new NavItem("Crafting", FontAwesomeIcon.Hammer) { Group = "Game" }, craftingPage.Draw);
        AddPage(new NavItem("Tools", FontAwesomeIcon.Toolbox) { Group = "Plugin" }, toolsPage.Draw);
        AddPage(new NavItem("Workshop", FontAwesomeIcon.Tools) { Group = "Plugin" }, workshopPage.Draw);
        AddPage(new NavItem("Plugin kit", FontAwesomeIcon.BoxOpen) { Group = "Plugin" }, pluginKitPage.Draw);
        AddPage(new NavItem("Everyday", FontAwesomeIcon.Briefcase) { Group = "Plugin" }, everydayPage.Draw);
        AddPage(new NavItem("Feedback", FontAwesomeIcon.CommentDots) { Group = "Plugin" }, DrawFeedback);
        AddPage(new NavItem("Overlays", FontAwesomeIcon.LayerGroup) { Group = "Plugin" }, overlaysPage.Draw);
        tablePageIndex = AddPage(new NavItem("Table", FontAwesomeIcon.Table) { Count = 15, Group = "Plugin" }, DrawTablePage);
        AddPage(new NavItem("Plugin parts", FontAwesomeIcon.PuzzlePiece) { Group = "Plugin" }, partsPage.Draw);
        themePageIndex = AddPage(new NavItem("Theme", FontAwesomeIcon.Palette) { Group = "Look" }, DrawTheme);
        AddPage(new NavItem("Diagnostics", FontAwesomeIcon.InfoCircle) { Group = "Look" }, DrawDiagnostics);

        // An entry that acts rather than showing a page: the chosen page stays.
        AddPage(new NavItem("Report a problem", FontAwesomeIcon.Bug) { Group = "Look", Action = () => ShowToast("A plugin would open its report window here.", ToastKind.Info) }, static _ => { });

        // The command palette: the search button in the title bar.
        for (var i = 0; i < Navigation.Count; i++)
        {
            if (Navigation[i].Action is not null)
            {
                continue;
            }

            var target = i;
            Commands.Add(new PaletteCommand($"Go to {Navigation[i].Label}", () => Page = target, Navigation[i].Icon, "Page of the gallery"));
        }

        Commands.Add(new PaletteCommand("Fold the window", () => SetCompact(true), FontAwesomeIcon.ChevronUp) { Shortcut = new Hotkey(Dalamud.Bindings.ImGui.ImGuiKey.F, Ctrl: true, Shift: true) });
        Commands.Add(new PaletteCommand("Show a toast", () => ShowToast("From the command palette.", ToastKind.Success), FontAwesomeIcon.CommentDots));
        Commands.Add(new PaletteCommand("Open the layout page", () => Page = layoutIndex, FontAwesomeIcon.ThLarge, "Grid, split pane, menus"));

        notes = new TitleButton(FontAwesomeIcon.Star, "Notes (click to mark as read)", () => notes!.Attention = !notes.Attention) { Attention = true };
        Buttons.Add(new TitleButton(FontAwesomeIcon.Cog, "Settings: opens the Theme page", () => Page = themePageIndex));
        Buttons.Add(notes);
        Buttons.Add(new TitleButton(FontAwesomeIcon.Book, "A page without a rail entry", () => Page = -1));
        Buttons.Add(new TitleButton(FontAwesomeIcon.Columns, "Show or hide the side column (Table page)", () => ContextOpen = !ContextOpen));

        // A plugin's main switch: also in the folded bar, and in the window menu with its state.
        demoTask = new TitleButton(FontAwesomeIcon.Play, "Start or stop the demo task (also shown while folded)", ToggleDemoTask) { ShowWhenCompact = true };
        Buttons.Add(demoTask);
        WindowMenuItems.Add(new WindowMenuItem("Demo task running", ToggleDemoTask) { IsChecked = () => demoRunning });
        WindowMenuItems.Add(new WindowMenuItem("Show a toast", () => ShowToast("From the window menu.", ToastKind.Success)) { Icon = FontAwesomeIcon.CommentDots });

        editor = new ThemeEditor(ui);
    }

    protected override bool HasToolbar => true;

    protected override void DrawToolbar(ArFrame ar)
    {
        // What belongs to the window on every page, on one line: its progress, its main switch, and
        // a help link flush right.
        ImGui.PushItemWidth(ar.Px(260f));
        ar.ProgressBar(0.37f, "668/1814", "1814/1814");
        ImGui.PopItemWidth();
        ar.GroupGap();
        var running = demoRunning;
        if (ar.Switch("Demo task", ref running))
        {
            ToggleDemoTask();
        }

        using (ar.AlignEnd("##toolbar-end"))
        {
            ar.Link("Help", LinkKind.Help, "The toolbar belongs to the window, on every page.");
        }
    }

    protected override void DrawCompactStatus(ArFrame ar)
    {
        // What a plugin shows while folded, for example its progress and whether it runs.
        ImGui.TextUnformatted("668/1814");
        ImGui.SameLine();
        ar.Badge(demoRunning ? "running" : "stopped", demoRunning ? BadgeState.Ok : BadgeState.Neutral, compact: true);
    }

    private void ToggleDemoTask()
    {
        demoRunning = !demoRunning;
        demoTask.Icon = demoRunning ? FontAwesomeIcon.Stop : FontAwesomeIcon.Play;
    }

    protected override bool HasStatusBar => true;

    protected override bool HasContextColumn => Page == tablePageIndex;

    protected override bool HasHeader => Page == tablePageIndex;

    protected override void DrawHeader(ArFrame ar) => tablePage.DrawHeader(ar);

    protected override void DrawContext(ArFrame ar) => tablePage.DrawContext(ar);

    protected override void DrawContent(ArFrame ar)
    {
        if (Page >= 0 && Page < pages.Count)
        {
            pages[Page](ar);
        }
        else if (Page == -1)
        {
            // A page without a rail entry, reached from the title bar: no entry is lit.
            ar.Display("A page without an entry", "Reached from the book button in the title bar; no entry of the rail is lit.");
            ar.Paragraph("Choose any entry of the rail to leave it.");
        }
    }

    private int AddPage(NavItem item, Action<ArFrame> draw)
    {
        Navigation.Add(item);
        pages.Add(draw);
        return pages.Count - 1;
    }

    private void DrawTablePage(ArFrame ar)
    {
        tablePage.Draw(ar);
        if (tablePage.SelectionMade)
        {
            tablePage.SelectionMade = false;
            ContextOpen = true;
        }

        ContextTitle = tablePage.ContextTitle;
    }

    private void DrawNavigation(ArFrame ar)
    {
        ar.Display("Navigation", "Choices that switch a view: a segmented control, tabs, and the steps of a process.");
        using (ar.Card("Segmented control", emphasis: true))
        {
            ar.SegmentedControl("view", ref view, Views);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption($"Showing the {Views[view].ToLowerInvariant()} view");
        }

        ar.Gap();
        using (ar.Card("Tabs"))
        {
            ar.Tabs("tabs", ref tab, TabNames);
            ar.Paragraph(tab switch
            {
                0 => "Every fish still missing from the log.",
                1 => "Fish you can catch in the next hour.",
                _ => "Everything already caught.",
            });
        }

        ar.Gap();
        using (ar.Card("Steps"))
        {
            ar.Steps(StepNames, step);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            if (ar.Button("Back##steps", ButtonKind.Tonal, enabled: step > 0))
            {
                step--;
            }

            ImGui.SameLine();
            if (ar.Button("Next##steps", ButtonKind.Fill, enabled: step < StepNames.Length))
            {
                step++;
            }
        }
    }

    private void DrawProgress(ArFrame ar)
    {
        ar.Display("Progress", "The amount is always written out as well, never told by length alone.");
        using (ar.Card("Meters", emphasis: true))
        {
            ar.ProgressMeter(progress, "Fishing log");
            ImGui.Dummy(new Vector2(0f, ar.Px(12f)));
            ar.ProgressMeter(7f / 12f, "Big fish this patch", segments: 12);
            ImGui.Dummy(new Vector2(0f, ar.Px(12f)));
            ar.Slider("Move the first meter", ref progress, 0f, 1f, "P0");
        }

        ar.Gap();
        using (ar.Card("Rings"))
        {
            ar.ProgressRing(progress);
            ImGui.SameLine(0f, ar.Px(24f));
            ar.ProgressRing(7f / 12f, 64f, "7/12");
            ImGui.SameLine(0f, ar.Px(24f));
            ar.ProgressRing(1f, 44f);
        }
    }

    private void DrawData(ArFrame ar)
    {
        ar.Display("Data", "Figures, facts and what a view shows when it has nothing to show.");
        using (ar.Card("Number field"))
        {
            ar.NumberField("Bait in inventory", ref bait, 0, 999);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.NumberField("Step of ten", ref tens, 0, 1000, 10);
        }

        ar.Gap();
        using (ar.Card("Key and value"))
        {
            ar.KeyValue("Fish caught", "1,284 of 1,402");
            ar.KeyValue("Big fish", "112");
            ar.KeyValue("Next window", "in 12 minutes");
            ar.KeyValue("Home city", Cities[city]);
        }

        ar.Gap();
        using (ar.Card("Empty state"))
        {
            ar.EmptyState("Nothing to fish right now", "Every fish you can catch at the moment is in your log. The next one becomes available in 12 minutes.", FontAwesomeIcon.Fish);
        }
    }

    private void DrawFeedback(ArFrame ar)
    {
        ar.Display("Feedback", "Toasts, a confirm dialog, tooltips and help markers.");
        using (ar.Card("Toasts", emphasis: true))
        {
            if (ar.Button("Success", ButtonKind.Tonal))
            {
                ShowToast("Route saved.", ToastKind.Success);
            }

            ImGui.SameLine();
            if (ar.Button("Info", ButtonKind.Tonal))
            {
                ShowToast("A new patch adds 34 fish.", ToastKind.Info);
            }

            ImGui.SameLine();
            if (ar.Button("Warning", ButtonKind.Tonal))
            {
                ShowToast("Bait runs low: 3 left.", ToastKind.Warning);
            }

            ImGui.SameLine();
            if (ar.Button("Error", ButtonKind.Tonal))
            {
                ShowToast("The route could not be loaded.", ToastKind.Error, 6f);
            }
        }

        ar.Gap();
        using (ar.Card("Confirm dialog"))
        {
            if (ar.Button("Reset progress", ButtonKind.Danger))
            {
                ar.OpenConfirm("##reset");
            }

            var result = ar.ConfirmDialog("##reset", "Reset progress?", "This clears every fish marked as caught in this plugin. Your in-game log is not touched.", "Reset", destructive: true);
            if (result == ConfirmResult.Confirmed)
            {
                ShowToast("Progress reset.", ToastKind.Success);
            }
            else if (result == ConfirmResult.Cancelled)
            {
                ShowToast("Nothing was changed.", ToastKind.Info);
            }
        }

        ar.Gap();
        using (ar.Card("Tooltips and help"))
        {
            ar.Button("Hover me", ButtonKind.Text);
            ar.Tooltip("Tooltips use the popup surface and wrap at a readable width.");
            ImGui.SameLine(0f, ar.Px(24f));
            ImGui.TextUnformatted("Fisher's Intuition");
            ImGui.SameLine();
            ar.HelpMarker("Some fish only bite while Fisher's Intuition is active. Catch the listed fish first to get it.");
        }
    }

    protected override void DrawStatus(ArFrame ar)
    {
        smoothedMicroseconds += (Ui.LastFrameMicroseconds - smoothedMicroseconds) * 0.05;
        var theme = Ui.Registry.TryGet(Ui.Selection.ThemeId ?? Ui.Options.DefaultThemeId, out var document) ? document.Name : "?";
        var changes = editor.ChangedCount > 0 ? $", {editor.ChangedCount} changed" : string.Empty;
        ImGui.TextUnformatted($"Theme {theme}{changes}");
        ImGui.SameLine(0f, ar.Px(24f));
        ImGui.TextUnformatted($"{smoothedMicroseconds:0} µs per frame");
        ImGui.SameLine(0f, ar.Px(24f));
        ImGui.TextUnformatted($"scale {ar.Scale:0.00}");
    }

    private void DrawOverview(ArFrame ar)
    {
        ar.Display("Overview", "One theme drives every part of this window: shape, colour, size, type and ornament.");
        ar.SearchField("search", ref search, "Search fish, places, bait");
        ar.Gap();

        using (ar.Card("Today", emphasis: true))
        {
            ar.Paragraph("Three fish are ready right now. The next window opens in 12 minutes.");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Badge("ready", BadgeState.Ok);
            ImGui.SameLine();
            ar.Badge("waiting", BadgeState.Wait);
            ImGui.SameLine();
            ar.Badge("missing bait", BadgeState.Miss);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            if (ar.Button("Start fishing"))
            {
                clicks++;
            }

            ImGui.SameLine();
            ar.Button("Show route", ButtonKind.Tonal);
        }

        ar.Gap();
        using (ar.Card("Filters"))
        {
            ar.Chip("Ocean", ref chipA);
            ImGui.SameLine();
            ar.Chip("River", ref chipB);
            ImGui.SameLine();
            ar.Chip("Lake", ref chipC);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Switch("Only fish available now", ref switchB);
        }
    }

    private void DrawButtons(ArFrame ar)
    {
        ar.Display("Buttons", "Five kinds from strongest to quietest. Disabled buttons lose their fill, not only their colour.");
        using (ar.Card("Kinds", emphasis: true))
        {
            if (ar.Button("Start"))
            {
                clicks++;
            }

            ImGui.SameLine();
            ar.Button("Tonal", ButtonKind.Tonal);
            ImGui.SameLine();
            ar.Button("House", ButtonKind.House);
            ImGui.SameLine();
            ar.Button("Text", ButtonKind.Text);
            ImGui.SameLine();
            ar.Button("Delete", ButtonKind.Danger);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Caption($"Start clicked {clicks} times");
        }

        ar.Gap();
        using (ar.Card("Disabled"))
        {
            ar.Button("Start##disabled", ButtonKind.Fill, enabled: false);
            ImGui.SameLine();
            ar.Button("Tonal##disabled", ButtonKind.Tonal, enabled: false);
            ImGui.SameLine();
            ar.Button("House##disabled", ButtonKind.House, enabled: false);
        }
    }

    private void DrawInputs(ArFrame ar)
    {
        ar.Display("Inputs", "Labels sit above their fields, so a long label never squeezes the field.");
        using (ar.Card("Fields"))
        {
            ar.TextField("Character name", ref name, 64, error: name.Trim().Length == 0 ? "A character needs a name." : null);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.TextField("Note", ref note, 256, "Anything you want to remember");
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Combo("Home city", ref city, Cities);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Slider("Share of the route", ref slider, 0f, 1f, "P0");
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Slider("Volume", ref volume, 0f, 100f, "0");
        }

        ar.Gap();
        using (ar.Card("Switches"))
        {
            ar.Switch("Show caught fish", ref switchA);
            ar.Switch("Only fish available now", ref switchB);
        }

        ar.Gap();
        using (ar.Card("Stock ImGui widgets under the theme"))
        {
            ar.Paragraph("Not every widget has an ArsenalUI counterpart yet. These are ImGui's own, coloured by the theme.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ImGui.SetNextItemWidth(ar.Px(260f));
            ImGui.InputText("Input", ref nativeInput, 64);
            ImGui.SetNextItemWidth(ar.Px(260f));
            ImGui.Combo("Combo", ref nativeCity, Cities, Cities.Length);
            ImGui.Checkbox("Checkbox", ref nativeCheck);
        }
    }

    private static void DrawMarkers(ArFrame ar)
    {
        ar.Display("Markers", "Each state has its own icon as well as its own colour. Not yet is grey, never red.");
        using (ar.Card("States"))
        {
            ar.Badge("ready", BadgeState.Ok);
            ImGui.SameLine();
            ar.Badge("waiting", BadgeState.Wait);
            ImGui.SameLine();
            ar.Badge("missing", BadgeState.Miss);
            ar.Badge("not yet", BadgeState.Neutral);
            ImGui.SameLine();
            ar.Badge("error", BadgeState.Danger);
            ImGui.SameLine();
            ar.Badge("2", BadgeState.Ok, compact: true);
        }

        ar.Gap();
        using (ar.Card("Nested"))
        {
            ar.Paragraph("A card inside a card draws its outline only.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            using (ar.Card())
            {
                ar.Badge("inside", BadgeState.Neutral, compact: true);
            }
        }
    }

    private void DrawTheme(ArFrame ar)
    {
        ar.Display("Theme", "The plugin decides which themes a player may pick. This gallery offers all four presets.");
        using (ar.Card("Preset", emphasis: true))
        {
            ar.ThemePicker();
        }

        ar.Gap();
        using (ar.Card("Type"))
        {
            ar.Paragraph("The theme picks a face per role; change them in the editor below under font.display, font.body and font.numeric.");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Display("Today at the lake", "A page heading and its line, in the display face.");
            ar.Heading("A card heading");
            ImGui.Dummy(new Vector2(0f, ar.Px(4f)));
            ar.Paragraph("Body text: three fish are ready right now. Größe, Übung, Äußerung. 日本語 falls back to Dalamud's font.", Ui.Style.Text);
            ImGui.Dummy(new Vector2(0f, ar.Px(4f)));
            using (ar.Font(FontRole.Numeric))
            {
                ImGui.TextUnformatted("1.284 / 1.402 · 91 %");
            }

            ar.Caption("A caption in the body face at the small size.");
        }

        ar.Gap();
        using (ar.Card("Title bar"))
        {
            var titleText = ShowTitleText;
            if (ar.Switch("Show the title text", ref titleText))
            {
                ShowTitleText = titleText;
            }

            ar.Caption("Off, the title bar shows only the mark, in the open, folded and compact bar alike. Saved with the window.");
        }

        ar.Gap();
        using (ar.Card("Motion"))
        {
            var effects = Ui.EffectsEnabled;
            if (ar.Switch("Effects: transitions, glint, particles", ref effects))
            {
                Ui.EffectsEnabled = effects;
                NotifyStateChanged();
            }

            ar.Caption("Dalamud's reduced-motion setting switches them off as well.");
        }

        ar.Gap();
        using (ar.Card("Theme editor"))
        {
            ar.Paragraph("Every token of the contract. Changes are your own layer on top of the preset and apply at once; try shape.kind.");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            editor.Draw(ar);
        }
    }

    private void DrawDiagnostics(ArFrame ar)
    {
        ar.Display("Diagnostics", "What the library measured and what it ignored while loading themes.");
        using (ar.Card("Frame"))
        {
            ar.Paragraph($"The ArsenalUI frame scope of this window took {smoothedMicroseconds:0} µs on average.");
            ar.Paragraph($"Plugin id {ar.PluginId}, interface scale {ar.Scale:0.00}, reduced motion {ar.ReducedMotion}.");
            var library = typeof(ArsenalUi).Assembly;
            ar.KeyValue("ArsenalUI version", library.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?");
            ar.KeyValue("Load context", System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(library)?.Name ?? "?");
            ar.Caption("Compare with the twin plugin (/arsenaltwin): each plugin should show its own version and its own load context.");
        }

        ar.Gap();
        using (ar.Card("Theme"))
        {
            if (Ui.Diagnostics.Count == 0)
            {
                ar.Badge("theme clean", BadgeState.Ok, compact: true);
            }

            foreach (var error in Ui.FontLoadErrors)
            {
                ar.Badge("font", BadgeState.Danger, compact: true);
                ImGui.SameLine();
                ImGui.TextUnformatted(error);
            }

            foreach (var diagnostic in Ui.Diagnostics)
            {
                ar.Badge(diagnostic.Code, diagnostic.Severity == DiagnosticSeverity.Info ? BadgeState.Neutral : BadgeState.Wait, compact: true);
                ImGui.SameLine();
                ImGui.TextUnformatted(diagnostic.Message);
            }
        }
    }
}
