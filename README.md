# ArsenalUI

A themeable design system for [Dalamud](https://github.com/goatcorp/Dalamud) plugins: design
tokens, ready-made themes, a window shell, building blocks, effects, and a theme picker and theme
editor your plugin can embed. Built on ImGui only; it never touches the game's own interface.

> **Status: early development.** The core (tokens, theme documents, resolution, colour maths,
> contrast guards, geometry) exists and is tested. The ImGui layer, the components and the first
> package are next. Nothing is on nuget.org yet.

## Why

Most plugins style themselves by hand, so every plugin looks a little different and every plugin
author rebuilds the same switch, card and settings page. ArsenalUI separates three things:

- **Structure**: which building blocks exist and how they behave, including accessibility
  guarantees no theme can remove (a switch always shows a tick or a cross, markers are filled and
  carry an icon, "not yet" is grey and never red).
- **Appearance**: every colour, size, shape, line, ornament, font and effect. This is the theme, and
  it is plain data. Change one token, `shape.kind` from `cut` to `round`, and every component follows.
- **Policy**: which themes your plugin offers and whether players may switch. That stays your call.

Design sketches of the presets are in [`art/mockups/`](art/mockups/).

## Licence

LGPL-3.0-or-later (see [LICENSE](LICENSE) and [COPYING](COPYING)). Plugins under any licence may use
it. What that asks of a plugin that ships ArsenalUI: include the licence texts, and keep
`ArsenalUI.dll` and `ArsenalUI.Core.dll` as separate, replaceable files rather than merging them
into your own assembly.

## Not affiliated

FINAL FANTASY XIV is a registered trademark of Square Enix Holdings Co., Ltd. This project is not
affiliated with or endorsed by Square Enix. Dalamud is a third-party tool that players use at
their own choice and risk.
