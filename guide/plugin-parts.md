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
click. Without a picture (`launcher.Picture`) it draws a default from the theme with the plugin's
initial. Once the player hides it, give them a way back: the server info bar entry above, and a
setting. Both are removed when the host is disposed.

## The minimap anchor (optional package)

```xml
<PackageReference Include="ArsenalUI.GameUi" Version="[1.0.1]" />
```

```csharp
launcher.Anchor = new MinimapAnchor(gameGui, log);
```

This is the only part of ArsenalUI that reads the game's own interface (the minimap's position,
through Dalamud's wrapper). It switches itself off for the session at the first failure; the icon
then stays where it was. Leave the package out and your plugin carries none of it.

With the anchor set, the icon stays off the title screen and the character selection: the minimap
only exists once a character is logged in, and the anchor reports that through `InGame`, wherever
the player placed the icon. Without an anchor the main package cannot tell, and the icon shows from
the moment the plugin loads. An anchor of your own can say the same by overriding `InGame`.
