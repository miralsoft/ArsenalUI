# Plugin parts

## Settings rows

```csharp
using (ar.SettingRow("Show caught fish", "Lists fish already in your log."))
{
    ar.Switch("##caught", ref showCaught);
}
```

The name and a sentence on the left, the control on the right, a rule beneath.

## Language

The library's own words (window buttons, dialogs, picker, editor) exist in English and German and
follow Dalamud's language. If your plugin offers a language setting, pass the player's choice on:

```csharp
using (ar.SettingRow("Language"))
{
    if (ar.LanguageSetting("##language", ref configuration.Language))
    {
        ui.SetLanguage(configuration.Language);   // "auto" follows Dalamud
    }
}
```

## What's new

```csharp
ar.WhatsNew(notes, configuration.LastSeenVersion);   // notes: ReleaseNote(version, date, items)
```

One card per version, versions newer than the last one seen marked new. Store the newest version
once the player has seen it.

## Launcher icon and server info bar entry

```csharp
var launcher = ui.CreateLauncher("Complete Fishbook", main.Toggle, configuration.Launcher);
launcher.StateChanged += (_, _) => Save();
ui.AddServerInfoEntry(dtrBar, "Complete Fishbook", "Fishbook", () => { launcher.Visible = true; main.Toggle(); });
```

The icon opens the plugin on click, moves on drag, and offers hide, attach and reset on a right
click. Without a picture it draws a default from the theme with the plugin's initial. Give it a
picture through `launcher.PictureSource = textures.GetFromFile(path)`: the icon asks for it every
frame, which keeps Dalamud from freeing it. `launcher.Picture` takes a handle instead, and that
texture must stay valid for as long as the icon draws it; a handle taken once from a shared texture
is freed after a few seconds without a request, and drawing it then crashed the game. Once the
player hides the icon, give them a way back: the server info bar entry above, and a setting. Both
are removed when the host is disposed.

Set `ui.ClientState = clientState` and nothing of the library's appears by itself before a
character is logged in: no launcher, no server info bar entry, no `ArsenalOverlay`, and no
`ArsenalWindow` that opened by itself, such as release notes after an update. A window the player
opens on purpose shows at once: the host notes the installer's open and settings buttons itself, and
your command handler calls `ui.MarkOpenedByPlayer()` before it opens a window. What the player
chose stays as it was; `launcher.Visible` is not touched, so no save is triggered. A window that
always has to work on the title screen overrides `ShowBeforeLogin` to return true.

A settings page can offer the icon's menu actions itself: `launcher.Visible`, `launcher.Anchored`
and `launcher.Reset()` change the state and raise `StateChanged` once, like the icon's own menu.

## The minimap anchor (optional package)

```xml
<PackageReference Include="ArsenalUI.GameUi" Version="[1.3.0]" />
```

```csharp
launcher.Anchor = new MinimapAnchor(gameGui, log);
```

This is the only part of ArsenalUI that reads the game's own interface (the minimap's position,
through Dalamud's wrapper). It switches itself off for the session at the first failure; the icon
then stays where it was. Leave the package out and your plugin carries none of it.
