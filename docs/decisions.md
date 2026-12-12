# Decisions: ArsenalUI

Purpose: append-only decision log. Never edit or delete past decisions, only add new ones. A
later decision may supersede an earlier one, but the history stays (M-08).

Each entry: date, decision, short rationale.

## Log

- (2026-12-12) Build our own design system on plain ImGui through Dalamud. Rejected as a base:
  KamiToolKit (real game windows, writes into native UI memory, crash risk in the game process),
  Una.Drawing (barely documented), OtterGui and ECommons (helpers, no design layer), RebornMaterial
  (LGPL, usable as a structural reference for shell, fold window, cards and tokens, but its look is
  GatherBuddy Reborn's and not ours). Rationale: owner requirement, crash safety (Dalamud profile).
- (2026-12-12) Nothing is copied from Tsukimichi or any other plugin's design. Round 1 explored
  three directions (Mondnacht, Tiefsee, Graphit und Messing, art/mockups/round1.html); the owner
  rejected all three as a base because the first leaned on Tsukimichi's look. Rationale: an own,
  recognisable style.
- (2026-12-12) Name: ArsenalUI, under the umbrella brand Arsenal. Checked on nuget.org the same day:
  no package `ArsenalUI` exists and a search returned no similar id.
- (2026-12-12) Licence LGPL-3.0, superseding an earlier choice of AGPL-3.0-or-later on the same day.
  Rationale: AGPL would require every consuming plugin to be AGPL-compatible; LGPL keeps changes to
  the library open while letting plugins under any licence use it. Departs from the blueprint's
  AGPL proposal (section 16), which is written for plugins rather than libraries. Whether it is
  "-or-later" is still open.
- (2026-12-12) Public GitHub repository, package on nuget.org. Rationale: public plugins must be
  able to restore it in CI without extra credentials.
- (2026-12-12) ArsenalUI is a theme system: several ready-made presets, every token overridable per
  plugin, all style elements including shape changeable by a theme, players may switch theme where
  the plugin allows it, plugins may write their own themes on top. Rationale: owner requirement.
- (2026-12-12) Shared design DNA across all themes (facet cut, glint, tang, diamond state marker,
  filled markers, house colour plus plugin accent). Presets: Schmiede and Ätherit first, Blaupause
  and Wappen ship too. Rationale: owner choice after round 2 (art/mockups/round2.html).
- (2026-12-12) The library ships a ThemePicker and a ThemeEditor; whether a plugin embeds them is
  the plugin's decision. Rationale: owner requirement.
- (2026-12-12) No shared theme choice across plugins. Rejected: a common settings file or IPC so one
  switch changes all Arsenal plugins. Rationale: each plugin decides which themes it allows; the
  library only provides the interface.
- (2026-12-12) An owner theme named "Arsenal" is built last, after the standard presets, and is the
  one the owner's plugins enforce. Others may use it too.
- (2026-12-12) Accepted: the same theme may look slightly different in two plugins pinning different
  library versions. Mitigated by versioned theme documents and changelog entries for visual changes.
- (2026-12-12) Blueprint applied as far as a library allows. Not applicable to the package itself:
  manifest, icon, commands, the index chain (sections 3, 4, 10, 14); they apply to the gallery
  plugin only if it is ever published. Release notes (section 5) become a library feature for
  consuming plugins rather than notes of the library itself, which uses CHANGELOG.md.
- (2026-12-13) Owner approved architecture.md with all four recommendations (R-01). Licence is
  LGPL-3.0-or-later.
- (2026-12-13) The gallery plugin is not submitted to the plugin index. The repository is public, so
  developers can build and run it from source; players do not need it in their installer.
- (2026-12-13) The launcher icon is a library component, not a minimap-only feature: every plugin
  has one, a generated default is used when the plugin sets no picture, the player can move it
  anywhere on screen (anchoring to the minimap is one option) and hide it. Anchoring to the minimap
  reads the game's `_NaviMap` addon and therefore lives in the optional package `ArsenalUI.GameUi`
  behind one adapter (Dalamud profile, crash safety); free placement needs only ImGui and lives in
  the main package. Hiding it must not leave the player without a way back (Dalamud profile,
  reachability): the control that hides it says how to bring it back, and the server-info-bar entry
  stays available.
- (2026-12-13) Own title bar that re-offers Dalamud's title-bar buttons and lets the plugin add its
  own buttons, as Dalamud's `TitleBarButtons` do today.
- (2026-12-13) The blueprint is updated to name ArsenalUI for all owner plugins once ArsenalUI is
  finished, not before. The foundation change for shared libraries is handed over as a prompt
  (prompts/foundation-shared-library.md), because this repository never changes the foundation
  (M-18).
