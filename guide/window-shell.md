# The window shell

`ArsenalWindow` is a Dalamud `Window`, so Dalamud's window system still owns focus, the close
hotkey and the remembered position. ArsenalUI hides ImGui's own title bar and draws everything in
the theme.

## Regions

| Region | How you get it |
|---|---|
| Title bar | Always. `Title` and `Subtitle` set its text. |
| Title bar buttons | `Buttons.Add(new TitleButton(FontAwesomeIcon.Cog, "Settings", OpenSettings))`; `Attention = true` adds a dot, for example for unread notes. Dalamud's own `TitleBarButtons` are drawn as well. |
| Window options | `AllowPinning = true` adds the menu with pin and opacity; `AllowClickthrough = true` adds click-through. |
| Navigation rail | `Navigation.Add(new NavItem("Overview", FontAwesomeIcon.Home))`; `Count` shows a number; `Page` is the chosen entry. |
| Side column | Override `HasContextColumn` and `DrawContext`; `ContextOpen` and `ContextTitle` control it. |
| Status bar | Override `HasStatusBar => true` and `DrawStatus`. |

The side column slides in and out and stays shut when the window is too narrow. If you let the
player close it, offer a way to open it again, for example a title bar button.

## Header region, folding the rail, command palette

- Override `HasHeader` and `DrawHeader` for a strip above the content that does not scroll, for
  search, filters and a view switch. It takes the height of what you draw.
- Override `HasToolbar` and `DrawToolbar` for a band across the whole window under the title bar,
  above the rail and the content: for what belongs to the window on every page, such as its
  progress and its main switch. The header stays the page's; a window may have both. The toolbar is
  hidden while the window is folded, where `DrawCompactStatus` takes over.
- The navigation rail folds to icons with the button at its foot; labels become tooltips.
  `NavFolded` is part of `WindowState`.
- A page that throws while it is drawn shows an error page in the content area instead of
  Dalamud's error panel over the whole window: set `ReportProblem` to connect "Report a problem"
  to the plugin's report window, and handle `PageFailed` to log the error once.
- `ShowTitleText = false` leaves only the window's mark in the title bar.
- Fill `Commands` with `PaletteCommand`s for a command palette: the search button in the title bar
  opens it (no key: in the game Ctrl+K opens the game's own command window), the fuzzy search ranks the commands, Enter runs the first. A command's
  `Shortcut` runs it directly while the window has focus.

## Folding

The arrow in the title bar folds the whole window into a small bar with the title, the window
options, an unfold button and the close button, animated. While folded, the window is exactly the
size of the bar, so the game receives clicks everywhere else. ArsenalUI lifts the window's
minimum size while it is folded; do not set `SizeConstraints` while the window is folded, or the
hidden area takes clicks again. `AllowCompact = false` removes the arrow.

The folded bar can carry the plugin's state and its main switch. Override
`DrawCompactStatus(ArFrame ar)` for one short line, for example the progress and a badge for what
runs; the bar grows to fit it. Set `ShowWhenCompact = true` on a title button to draw it in the bar
as well. Close and unfold stay where they are.

The window options menu takes the plugin's own entries above pin, opacity and click-through:
`WindowMenuItems.Add(new WindowMenuItem("Start fishing", Toggle) { IsChecked = () => running })`.
With `IsChecked` the entry is a switch; without, a menu row with an optional icon. With entries the
menu is offered even when pinning is not.

## Click-through

With click-through on, the window takes no input at all. A small hand stays clickable where the
close button is and turns it off again. That hand is the player's way back; do not hide it.

## Toasts

`ShowToast("Route saved.", ToastKind.Success)` shows a message at the bottom right of the content
for four seconds, with a bar that runs down. At most four at once.

## Saving the window's state

The library writes no file. Keep a `WindowState` in your configuration:

```csharp
main.RestoreState(configuration.MainWindow);          // once, before the first draw
main.StateChanged += (_, _) =>
{
    configuration.MainWindow = main.CaptureState();
    pluginInterface.SavePluginConfig(configuration);
};
```

It holds folded or not, the unfolded size, the side column, the page, pin, opacity and
click-through. Size and opacity are reported once the player lets go of the mouse.

## Overlays

For something on the game screen, a timer or a bite indicator, derive from `ArsenalOverlay`
instead of `ArsenalWindow`: no title bar, sized to its content, a background in the theme whose
opacity the player chooses. Unlocked, the player drags it and right-clicks it for its menu; locked,
it lets every click through to the game. Store `Locked` and `BackgroundOpacity` in the plugin's
configuration and save on `SettingsChanged`.

```csharp
internal sealed class TimerOverlay(ArsenalUi ui) : ArsenalOverlay(ui, "Timer", "timer")
{
    protected override void DrawContent(ArFrame ar) => ar.EorzeaClock();
}
```

### Overlays beside game windows

With `ArsenalUI.GameUi`, an overlay can follow a game window: set
`Placement = new AddonAnchor(gameGui, "ItemDetail", AnchorSide.Right)` and it appears beside the
item tooltip while it is open, on the other side when there is no room. With `HideWhenCovered` it
steps aside when another game window lies over its spot; `MinimapAnchor` does that for the
launcher by default.

## Title, icon, menu, navigation groups

- `ui.WindowIcon = textures.GetFromFile(path)` puts the plugin's icon before the title of every
  window, open, folded and compact; `window.TitleIcon` sets one per window. Both are shared textures
  asked for every frame; without one the theme's diamond stands there.
- `window.KeepTitleCase = true` keeps a title as written where the theme sets titles in capitals,
  for a file name or a proper name.
- `window.ShowWindowMenu = false` takes the three-dot menu away, for a small dialog.
- `new NavItem("Gear", icon) { Group = "Character" }` gives the rail small group headings, like a
  website's sidebar; entries of a group follow each other, and an entry without a group comes
  first. Folded, a thin rule stands between the groups.
- The command palette darkens only the window under it and scrolls through every match, each
  command's shortcut at its right.
- The content keeps its scrollbars inside the frame, clear of the bevel and the resize corner, and
  shows a horizontal one when it is wider than the window.
- `window.Page = -1` shows a page without a rail entry, for example a log reached from the title
  bar: no entry is lit and the rail stays where it is scrolled; `DrawContent` draws that page.
- `new NavItem("Report a problem", icon) { Action = OpenReport }` is an entry that acts instead of
  choosing a page; the page stays as it is.
