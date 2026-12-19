# ArsenalUI

A themeable design system for [Dalamud](https://github.com/goatcorp/Dalamud) plugins: design
tokens, ready-made themes, a window shell, building blocks, effects, and a theme picker and theme
editor your plugin can embed. Built on ImGui only; the main package never touches the game's own interface. The optional
`ArsenalUI.GameUi` reads it, to place things beside game windows, and never changes it.

> **Status: 1.1.0, on [nuget.org](https://www.nuget.org/packages/ArsenalUI).** More than two hundred components, the window shell and the frameless overlay,
> the plugin parts, five presets, the theme picker and editor, and the effects, all shown in the
> gallery plugin. Developer guide: [guide/](guide/README.md).

## Why

Most plugins style themselves by hand, so every plugin looks a little different and every plugin
author rebuilds the same switch, card and settings page. ArsenalUI separates three things:

- **Structure**: which building blocks exist and how they behave, including accessibility
  guarantees no theme can remove (a switch always shows its state by the knob's side and a tick,
  markers are filled and carry an icon, "not yet" is grey and never red).
- **Appearance**: every colour, size, shape, line, ornament, font and effect. This is the theme, and
  it is plain data. Change one token, `shape.kind` from `cut` to `round`, and every component follows.
- **Policy**: which themes your plugin offers and whether players may switch. That stays your call.

Design sketches of the presets are in [`art/mockups/`](art/mockups/).

## Supported Dalamud API level

| ArsenalUI | Dalamud API level |
|---|---|
| 1.x | 15 |

A new Dalamud API level is always a new major version of ArsenalUI, even when its own API did not
change. Pin an exact version in your plugin: `<PackageReference Include="ArsenalUI" Version="[1.1.0]" />`.

## Quick start

```csharp
using ArsenalUI;
using ArsenalUI.Core.Themes;

// In your plugin's constructor: one host per plugin.
ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Forge));

// A window drawn entirely in the theme.
internal sealed class MainWindow(ArsenalUi ui) : ArsenalWindow(ui, "Complete Fishbook", "main")
{
    protected override void DrawContent(ArFrame ar)
    {
        using (ar.Card("Today", emphasis: true))
        {
            ar.Badge("ready", BadgeState.Ok);
            if (ar.Button("Start")) { Start(); }
        }
    }
}

// In your plugin's Dispose(), after everything that draws with it:
ui.Dispose();
```

More in the [getting started guide](guide/getting-started.md).

The frame scope pushes the theme onto ImGui's style stack and pops it when it is disposed, in the
same draw call, so other plugins are never restyled by yours.

## What it does not do

- It reads and writes no game memory and changes nothing in the game's own interface. The optional
  minimap anchor for the launcher icon will live in a separate package, `ArsenalUI.GameUi`, which a
  plugin that does not want it never references.
- It stores nothing on its own. A player's theme choice is an object your plugin saves in its own
  configuration.
- It shares nothing between plugins. Each plugin loads its own copy, with its own theme.

## Licence

LGPL-3.0-or-later (see [LICENSE](LICENSE) and [COPYING](COPYING)). Plugins under any licence may use
it. What that asks of a plugin that ships ArsenalUI:

- include the licence texts (LICENSE and COPYING) and say that ArsenalUI is used;
- keep `ArsenalUI.dll` and `ArsenalUI.Core.dll` as separate, replaceable files rather than merging
  or embedding them into your own assembly;
- do not forbid, in your plugin's own terms, modifying ArsenalUI and reverse engineering to debug
  such modifications (LGPL-3.0 section 4).

The embedded fonts are under the SIL Open Font License 1.1; their licence texts are in the package
under `licences/fonts/` and ship with your plugin as well (see `src/ArsenalUI/Fonts/SOURCES.md`).

## Not affiliated

FINAL FANTASY XIV is a registered trademark of Square Enix Holdings Co., Ltd. This project is not
affiliated with or endorsed by Square Enix. Dalamud is a third-party tool that players use at
their own choice and risk.
