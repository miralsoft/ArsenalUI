# Migrating a plugin

How to move an existing plugin onto ArsenalUI, step by step, so that it works after every step.
The worked example is Complete Fishbook, the pilot. The migration itself happens in the plugin's
own repository; this page is the plan for it.

## Before you start

- Raise nothing else at the same time: no new features, no Dalamud upgrade. A migration that
  changes only the look can be checked by looking.
- The plugin's licence may be anything, including AGPL. Ship ArsenalUI's `LICENSE` and `COPYING`
  with the plugin (for example as `Content` copied to the output, so the packager includes them),
  name ArsenalUI in the plugin's README, and keep `ArsenalUI.dll` and `ArsenalUI.Core.dll` as
  separate files.
- The plugin's target framework may be newer than ArsenalUI's (`net10.0-windows`); Complete
  Fishbook's `net10.0-windows10.0.26100.0` can reference it.

## Steps

1. **Reference the package and create the host.** `PackageReference` with an exact version, one
   `ArsenalUi` in the plugin's constructor with the plugin's theme options, disposed last. Pass the
   plugin's language setting to `ui.SetLanguage`. Nothing looks different yet.
2. **One window at a time onto `ArsenalWindow`.** Start with the smallest. Move `Draw` to
   `DrawContent(ArFrame ar)`, title bar buttons to `Buttons`, and the stored window state to
   `WindowState`. Remove the window's own style pushes: the frame scope pushes the theme.
3. **Replace the hand-made helpers by components**, one helper at a time, until the plugin's own
   theme helper class is empty and can go.
4. **Replace the minimap button and the server info bar entry** by `LauncherIcon` (with
   `ArsenalUI.GameUi`'s `MinimapAnchor`) and `ServerInfoEntry`. Delete the plugin's own code that
   reads `_NaviMap`; that reading now lives in one adapter of the library.
5. **Release notes** move onto `WhatsNew` with the plugin's notes as `ReleaseNote` data.
6. **Measure**: Dalamud's plugin statistics before and after, the same view open. Record both in
   the plugin's `decisions.md`.

## Complete Fishbook, piece by piece

| Today (`src/CompleteFishbook/UI`) | With ArsenalUI |
|---|---|
| `MainWindow : Window`, title `Complete Fishbook###CompleteFishbookMain` | `MainWindow : ArsenalWindow`, `base(ui, title, "main")`; the title follows the language by setting `Title` |
| Title bar links (settings gear, news star with `UnreadColour`) | `Buttons.Add(new TitleButton(FontAwesomeIcon.Cog, ...))`, the star with `Attention = HasUnread(...)` |
| `UiTheme.Muted`, `UiTheme.Wrapped` | `ar.Caption`, `ar.Paragraph` |
| `UiTheme.HelpMarker` | `ImGui.SameLine(); ar.HelpMarker(text)` |
| `UiTheme.Switch(id, label, ref value, help)` | `using (ar.SettingRow(label, help)) { ar.Switch(id, ref value); }` in settings; `ar.Switch(label, ref value)` elsewhere |
| `ImGui.ProgressBar` for the log | `ar.ProgressMeter(share, label)` |
| Colour-coded text (`Good`, `Bad`, `Pending`, `Amber`) | `ar.Badge(text, BadgeState.Ok / Danger / Neutral / Wait)`: state by icon and colour |
| `ImRaii.TabBar` with counts in the labels | `ar.Tabs("lists", ref tab, names)`, or the navigation rail with `NavItem.Count` |
| `ImRaii.Table` for baits and fish | `ar.Table(...)` with `CellBadge` for states and `Row(..., progress)` |
| Empty lists ("nothing here") | `ar.EmptyState(title, text, FontAwesomeIcon.Fish)` |
| `ImGui.Button` actions (desynthesise now, retry) | `ar.Button(text, ButtonKind.Tonal)`; the automation switch stays a `Switch` |
| `ImRaii.Disabled(blocked)` around a button | `ar.Button(text, kind, enabled: !blocked)` |
| `SettingsWindow` with sections | Pages of the main window (see "One main window" below): Settings in the navigation rail, its sections as cards of `SettingRow`s |
| Language combo | `ar.LanguageSetting("##language", ref setting)` plus `ui.SetLanguage(setting)`, next to the plugin's own catalogue |
| `ReleaseNotesWindow` | A page of the main window whose content is `ar.WhatsNew(notes, lastSeen)`; a version's summary goes into `ReleaseNote.Summary` |
| `MinimapButton` (`unsafe`, reads `_NaviMap`, left click main window, right click automation) | `ui.CreateLauncher("Complete Fishbook", main.Toggle, configuration.Launcher)`, `Anchor = new MinimapAnchor(gameGui, log)`, `MenuItems.Add(new LauncherMenuItem(automationText, ToggleAutomation))`, `PictureSource` set to the plugin's icon (`textures.GetFromFile(path)`), never a handle kept from an earlier frame |
| `StatusBarEntry` (`IDtrBar`, text changes with the state) | `ui.AddServerInfoEntry(dtrBar, "Complete Fishbook", "Fishbook", main.Toggle)`; set `Text` and `Tooltip` when the state changes, not every frame |
| Hiding the launcher until a character is logged in | `ui.ClientState = clientState`: before a login the host draws no launcher, no server info bar entry and no window; the player's own `Visible` is left alone |
| Progress and the automation switch above every page | `HasToolbar` and `DrawToolbar`: a band across the window under the title bar, above the rail |
| State shown in the title while folded | `DrawCompactStatus(ar)` for the progress, and `ShowWhenCompact = true` on the automation's title button |
| Start and stop in a menu | `WindowMenuItems.Add(new WindowMenuItem(text, ToggleAutomation) { IsChecked = () => running })` |

## One main window

The owner's preferred shape, and Complete Fishbook's: one main window whose navigation rail decides
what it shows, rather than a window per task. Settings, Requirements and What's new are pages of it,
next to the plugin's own lists.

```csharp
internal sealed class MainWindow : ArsenalWindow
{
    public const int Fish = 0, Baits = 1, Requirements = 2, Settings = 3, News = 4;

    public MainWindow(ArsenalUi ui) : base(ui, "Complete Fishbook", "main")
    {
        Navigation.Add(new NavItem("Fish", FontAwesomeIcon.Fish));
        // ... Baits, Requirements, Settings, What's new
    }

    // Opens the window on a page: the installer's settings button, a news command.
    public void OpenOn(int page)
    {
        Page = page;
        IsOpen = true;
    }

    protected override void DrawContent(ArFrame ar)
    {
        switch (Page) { /* one method per page */ }
    }
}

// In the plugin:
pluginInterface.UiBuilder.OpenMainUi += () => main.OpenOn(MainWindow.Fish);
pluginInterface.UiBuilder.OpenConfigUi += () => main.OpenOn(MainWindow.Settings);
```

The plugin's main state and main switch are then reachable on every page from the title bar and
the window menu, and while folded from the compact bar. A further window is right where a task
needs two things side by side, for example a list next to a detail view.

## What to check after each step

- The plugin loads, unloads and reloads without an error in Dalamud's log.
- Every window still opens from its command, the server info bar and the launcher.
- Folding a window leaves the game clickable around the small bar.
- The frame cost in Dalamud's plugin statistics stays within what it was.
