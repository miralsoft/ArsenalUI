# ArsenalUI developer guide

For plugin developers who use ArsenalUI. The project's own working notes are in `docs/`, not here.

1. [Getting started](getting-started.md): install, the host, a first window.
2. [The window shell](window-shell.md): title bar, navigation, side column, status bar, folding,
   click-through, toasts, saving the window's state.
3. [Components](components.md): every building block, with a line of code each.
4. [Plugin parts](plugin-parts.md): settings rows, language, What's new, launcher icon, server
   info bar entry, the optional minimap anchor.
5. [Theming](theming.md): presets, what a plugin decides, what a player may change, writing a
   theme, the picker and the editor.
6. [Rules for using it well](rules.md): one host, balanced stacks, identifiers, performance.
7. [Upgrading](upgrading.md): versions, the Dalamud API level, release notes.
8. [Migrating a plugin](migrating.md): moving an existing plugin onto ArsenalUI, with Complete
   Fishbook as the worked example.
9. [Token reference](reference/tokens.md): every token, generated from the code.

The gallery plugin in `src/ArsenalUI.Gallery` shows everything described here and is the best
place to see a component before you use it. Build it from the repository and add its DLL as a dev
plugin in Dalamud.
