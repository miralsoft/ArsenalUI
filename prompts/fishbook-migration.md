# Prompt: migrate Complete Fishbook onto ArsenalUI

For a session working in the Complete Fishbook repository (`Fishing-Completion`). It changes only
that repository; ArsenalUI is read, not changed (M-18).

---

Move Complete Fishbook's interface onto ArsenalUI, the owner's themeable ImGui design system,
without changing what the plugin does.

Read first, in the ArsenalUI repository (`../ArsenalUI`): `guide/migrating.md` (the plan, with a
table that maps every piece of `src/CompleteFishbook/UI` to its ArsenalUI counterpart),
`guide/getting-started.md`, `guide/window-shell.md`, `guide/plugin-parts.md`, and the gallery
plugin in `src/ArsenalUI.Gallery` as a working example.

Constraints:

- Until ArsenalUI 0.1.0 is on nuget.org, reference it from a local package source: run
  `dotnet pack` for `src/ArsenalUI` and `src/ArsenalUI.GameUi` into a folder outside both
  repositories and add that folder to the plugin's `NuGet.config` for the duration of the work;
  switch to nuget.org with an exact version before the plugin is released.
- One step of `guide/migrating.md` per commit; the plugin builds, loads and reloads after each.
- Ship ArsenalUI's `LICENSE` and `COPYING` with the plugin and name ArsenalUI in the README.
- The plugin's theme: Schmiede (`forge`) as default until the owner theme "Arsenal" exists; the
  plugin's accent stays its own. Whether players may switch themes is the owner's call; ask.
- Record the migration and the before-and-after frame cost from Dalamud's plugin statistics in the
  plugin's `docs/decisions.md`.
- Report anything ArsenalUI lacks as a note for the ArsenalUI repository instead of working
  around it in the plugin.
