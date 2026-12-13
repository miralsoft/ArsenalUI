# Architecture: ArsenalUI

Status: **approved by the owner on 2026-12-13 (R-01, R-15).** Not built yet. Where a fact about the
platform was looked up rather than assumed, it says where from; everything else is a proposal.

Purpose: the technical architecture of ArsenalUI, a themeable ImGui design system for Dalamud
plugins. It is a library, never a standalone plugin: it is consumed as a NuGet package and only
draws inside the plugin that references it.

## Overview

ArsenalUI separates three things that today live mixed together inside every plugin's `UI/`
folder:

1. **Structure**: which building blocks exist, how they behave, how they lay out, and the
   accessibility guarantees that no theme may remove.
2. **Appearance**: every colour, size, shape, line, ornament, font and effect. This is the theme,
   and it is data.
3. **Policy**: which themes a plugin offers, whether the player may switch, whether a theme editor
   is shown. This belongs to the consuming plugin; the library only offers the means.

A theme change therefore restyles every window built with the library, down to the shape of a
button, without the plugin changing a line of code.

```
plugin code ──calls──▶ ArsenalUI components ──read──▶ ResolvedTheme ◀──resolves── theme chain
                              │                                         (preset → extends →
                              ▼                                          plugin override →
                        ImGui draw list                                  player choice)
```

### Design language in one paragraph

The shared "Arsenal DNA" (art/mockups/round2.html, round3.html): the facet cut as the default
silhouette (corners cut like a ground blade; a theme may switch the shape kind to round or square),
the glint (a light reflex that now and then travels along an edge), the tang (a short bar in the
house colour before every heading), the diamond as state marker, filled markers with an icon, a
status bar at the bottom. Two colour layers: the theme's **house colour** for ornament and lines,
the plugin's **accent** for interaction.

## Components

### Repository layout

Follows `blueprints/dalamud-plugin.md` section 1 where it applies (see decisions.md for the
deviations a library forces):

```
ArsenalUI/
├── .editorconfig  .gitattributes  .gitignore  .miralsoft-enforcement
├── global.json  NuGet.config  Directory.Build.props  Directory.Build.local.props.example
├── ArsenalUI.slnx
├── build.ps1                       one command, same gates as CI (R-18)
├── LICENSE                         LGPL-3.0-or-later
├── README.md                       for plugin developers: what, pictures, quick start, links
├── CHANGELOG.md
├── .github/workflows/ci.yml, release.yml
├── art/mockups/                    the design rounds (HTML sources and renders)
├── docs/                           project memory (M-12), seven files
├── guide/                          developer documentation (see "Documentation")
├── src/
│   ├── ArsenalUI.Core/             pure logic, no Dalamud or ImGui types
│   ├── ArsenalUI/                  the ImGui layer, references Dalamud (not bundled)
│   ├── ArsenalUI.GameUi/           optional: anything that reads game addons (minimap anchor)
│   └── ArsenalUI.Gallery/          dev plugin: every component, theme picker and editor
├── tests/
│   └── ArsenalUI.Core.Tests/
└── tools/
    └── ArsenalUI.DocGen/           writes guide/reference/*.md from the token schema
```

### ArsenalUI.Core (pure, tested)

No reference to Dalamud, ImGui or game data (blueprint section 2). Contains:

- **Token model**: the typed definition of every token, with defaults and constraints.
- **Theme document**: the JSON shape, `schemaVersion`, parsing with System.Text.Json (no extra
  dependency, S-04), tolerant reading (unknown keys ignored and logged, invalid values fall back to
  the parent's value, never throw).
- **Resolver**: walks the chain and produces an immutable `ResolvedTheme` of flat structs.
- **Colour maths**: sRGB and OKLab/OKLCH conversion, derived shades (hover, pressed, soft, line)
  from one base colour, WCAG contrast ratio.
- **Guards**: contrast floors and the checks described under "What a theme cannot change".
- **Geometry**: polygon points for each shape kind and corner set, rounding segments, insets for
  edge-plus-fill drawing, layout arithmetic (columns, marker widths, nav rail folding).
- **Motion**: easing curves, the glint schedule, particle paths as pure functions of time and seed.
- **Localisation catalogue** for the library's own strings (picker, editor, dialogs), and the pure
  language resolver of blueprint section 6.
- **Release-notes model** (blueprint section 5) for the shared "What's new" view.

### ArsenalUI (the ImGui layer)

References Dalamud and `Dalamud.Bindings.ImGui` at compile time only; nothing from Dalamud or the
game is shipped in the package (Dalamud profile, "Project layout").

- **`ArsenalUi` host object.** The plugin creates exactly one in its entry point, hands in the
  Dalamud services it needs (the library gets no `[PluginService]` injection of its own), and
  disposes it in its own teardown, in the same reverse-order block as every other registration.
  Everything the library creates (font handles, textures, windows it adds to the plugin's window
  system, the theme state, the animation clock, particle systems) belongs to the plugin through this
  object and is released there; otherwise every reload leaks. **No static mutable state** anywhere in
  the library, for two reasons: a static that holds references can keep the old load context alive
  after a hot reload, and the state that really is shared between plugins is Dalamud's ImGui context
  (style stack, IDs, fonts), so nothing in the library may assume it owns more than its own pushes.
  The plugin hands in an identifier unique to it, and every window, popup or other identifier the
  library creates at the root of the ID stack carries it (shared-library blueprint section 4): a
  top-level window is identified by its name alone, so two plugins drawing a library window under
  the same name would draw into one.
  During a frame the components reach the host through a frame scope
  (`using var ar = ui.BeginFrame();`) rather than a global.
- **Components.** An immediate-mode API in the ImGui idiom, called on the frame scope:
  `if (ar.Button("Start", ButtonKind.Fill))`. A static facade (`Ar.Button`) was rejected because it
  would need a static "current host", which is the static mutable state UI-01 forbids. One file per
  component, each reading its own component style from the resolved theme. Every
  component draws through the same shape painter, which is what makes a shape change reach
  everything.
- **Shape painter and ornaments.** Draws a surface as edge plus inset fill using the Core geometry,
  then applies the ornaments the theme assigns to that component (rivets, facets, seam, ribbon,
  crosshair, glint). Ornaments are named decorators; new ones are code (see "Extending").
- **Native style mapping.** Stock ImGui widgets (text input, combo, scrollbar, tooltip, popup) are
  styled by pushing the matching `ImGuiCol` and `StyleVar` values from the theme, in the window's
  pre-draw and popped unconditionally in post-draw (blueprint section 8, style stack). Every push is
  in a `using` scope.
- **Window shell.** `ArsenalWindow`, a subclass of Dalamud's `Window` so the window system keeps
  owning focus, escape handling and remembered geometry. Regions: title bar, header (search, filter
  chips, view switch), nav rail (sections, icons, counters, fold to a narrow strip), content,
  optional context column, status bar. Stable identity via `Title###Id` (blueprint section 8).
  The title bar is drawn by the library and re-offers Dalamud's own title-bar buttons and menu; a
  plugin adds its own buttons (settings gear, notes star with unread state, anything else) through
  the same list.
- **Launcher icon.** Every plugin gets one: the plugin's picture, or a generated default (accent
  colour, initial, house frame) when it sets none. The player drags it anywhere, may anchor it to the
  minimap, and may hide it; the hide control says how to bring it back, and the server-info-bar
  entry stays as the way back (Dalamud profile, reachability). Free placement is plain ImGui and
  lives here; the minimap anchor reads the game's `_NaviMap` addon and lives in `ArsenalUI.GameUi`.
- **Fonts.** One font role per purpose (body, display, numeric), loaded through Dalamud's
  `IFontAtlas.NewDelegateFontHandle` (present in the installed Dalamud 15.0.4 documentation XML) and
  **only for the faces the active theme uses**. Faces are OFL-licensed and embedded in the assembly.
  Sizes follow Dalamud's global scale (`ImGuiHelpers.GlobalScale`, `UiBuilder.DefaultGlobalScaleChanged`).
  If a face fails to load, the role falls back to Dalamud's default font and a log line says so (S-11).
- **Effects.** All motion is computed from elapsed time, never from frame counts. Off entirely when
  the player chose so or Dalamud reports `UiBuilder.ShouldUseReducedMotion` (present in the
  installed documentation XML). Particles run only while their window is visible, with a hard cap
  per window.
- **Theme services.** `ThemeRegistry` (built-in presets plus themes the plugin registers),
  `ThemeOptions` (default theme, allowed themes, whether the player may switch, accent override,
  keep-accent flag), and a serialisable `ThemeSelection` the plugin stores in its own configuration.
- **Ready-made pieces.** `ThemePicker`, `ThemeEditor`, the settings-row family, the "What's new"
  view, the confirm dialog, toasts, and the server-info-bar entry (through Dalamud's `IDtrBar`).

### ArsenalUI.Gallery (development plugin)

A plugin in the repository that shows every component in every state, the theme picker, the theme
editor, and a performance overlay with the library's own frame cost. It is the tuning tool, the
visual test bed and the source of the screenshots in the guide. It is not part of the NuGet
package and is not submitted to the plugin index; developers build it from the public repository.

### ArsenalUI.GameUi (optional package)

Everything that reads the game's own addon memory, starting with the minimap anchor of the
launcher icon. One adapter, the Dalamud profile's crash-safety rules in full: every pointer checked
on every path, the feature switches itself off for the session at the first failure and says so,
reading stops at the first sign of teardown. Plugins that only need ImGui never reference it.

### Component list, contract v1

| Area | Components |
|---|---|
| Shell | ArsenalWindow, TitleBar (unread state for notes), Header, SearchField, FilterChips, NavRail (sections, counters, fold), ContextColumn, StatusBar |
| Actions | Button (fill, tonal, house, text, danger, icon; sizes; disabled), SegmentedControl, Tabs |
| Input | Switch, LabelledSwitch, TextField (focus, error), Combo, Slider, NumberField |
| Display | Card (accent seam, ornaments), Chip, Badge/Marker (min width, icon), Counter, NewBadge, Table (sortable header, selection, hover, row progress), ProgressMeter (segmented or continuous), ProgressRing, Steps, EmptyState, KeyValueList |
| Feedback | Toast (ok, warning, error, with timer bar), Tooltip, ConfirmDialog, HelpMarker |
| Plugin parts | SettingsPage and SettingRow, LanguageSetting (follows Dalamud, blueprint section 6), WhatsNewView, ThemePicker, ThemeEditor, ServerInfoEntry, LauncherIcon (minimap anchor via GameUi) |
| Effects | Glint, hover and page transitions, particles (embers, shards, bubbles, dust) |
## Contract between components

### Token layers

| Layer | Examples | Who usually sets it |
|---|---|---|
| Primitives | palette ramps, spacing scale, type scale, durations, easing | the preset |
| Semantic | `surface.window`, `surface.card`, `text.primary`, `text.muted`, `line.edge`, `house`, `accent`, `state.ok/wait/miss/neutral/danger` | the preset; `accent` by the plugin |
| Component | `button.shape`, `button.padding`, `card.ornaments`, `badge.minWidth`, `switch.knobInset`, `table.rowHeight` | the preset; anyone may override |
| Shape | `shape.kind` (`cut`, `round`, `square`) plus a corner size per component | the preset; one switch changes everything |
| Effects | `glint.interval`, `transition.page`, `particles.kind`, `particles.density` | the preset; the player can switch effects off |
| Typography | font face per role, sizes per level, tracking, case | the preset |

A theme states only what differs. Every component token has a default derived from semantic
tokens, so a theme written before a component existed still renders that component coherently.

### Theme document

```jsonc
{
  "schemaVersion": 1,
  "id": "forge",
  "name": "Schmiede",            // a localisation key for presets, plain text for custom themes
  "version": "1.0.0",
  "extends": "base",
  "tokens": {
    "house": "#FF8F3F",
    "shape.kind": "cut",
    "card.cut": 12,
    "card.ornaments": ["rivets", "seam"],
    "particles.kind": "embers"
  }
}
```

**Resolution order**, each later layer overriding the earlier:

> library base → preset (with its `extends` chain) → plugin override → player choice

The player's choice replaces the preset; with keep-accent on (the default), the plugin's accent
survives the switch. The resolver runs once per change, never per frame, and produces flat
immutable structs; components read fields, not dictionaries.

**Data only.** A theme file contains values, never code, so a theme shared by a player can be
loaded without risk (S-05). Drawing something new needs a code-level decorator registered by the
plugin.

### What a theme cannot change

These live in component code (UI-03). Since foundation 5.6.0 the plugin blueprint leaves the
details of the controls to this library and keeps one principle, that a state is never told by
colour alone; the entries below are how the library keeps it, taken over from the former
blueprint section 9:

- the switch carries a mark in its knob in every state, a tick when on and a cross when off, so a
  single switch reads without another to compare with; the favourite star is filled when on and
  hollow when off;
- markers are filled and carry an icon next to the word, with a shared minimum width in a column;
- "not yet" is neutral grey, never the danger colour;
- a visible focus indicator on every interactive element;
- sizes scale with Dalamud's global scale.

**Contrast guards.** On load, the resolver measures text against the surfaces it sits on. Below
3:1 the theme is rejected and its parent is used, with a log line naming the token pair (S-11,
S-12). Between 3:1 and 4.5:1 for body text it loads and warns; the editor shows the same values
live. Clamping a colour into range is not done, because it would invent a colour nobody chose.

### Extending

- **New components** add their component tokens with derived defaults; existing themes keep working.
- **New presets** are a JSON file plus pictures in the guide; nothing else changes.
- **Plugin themes**: a plugin registers its own documents (`extends` any preset) or builds one in
  code with a fluent builder that produces the same document.
- **New ornaments or particle kinds**: an interface (`IOrnament`, `IParticleKind`) a plugin can
  implement and register; themes refer to it by name and ignore names they do not know.
- **Schema changes**: `schemaVersion` raises only when a token changes meaning; loading migrates
  forward one step at a time (blueprint section 7 applied to themes).

### Theme picker and editor (library-provided, plugin-embedded)

- `ThemePicker.Draw(ui, options, ref selection)`: tiles for the allowed themes with a live preview,
  the keep-accent switch. Shows nothing the plugin did not allow.
- `ThemeEditor.Draw(ui, ref draft)`: token list grouped by layer, colour and shape controls, live
  preview on the plugin's own windows, contrast readout, undo, reset to parent, import and export
  (clipboard, or a file in the plugin's own configuration directory). A plugin that does not call it
  has no editor.

### Performance budget

- Target: well below 1 ms per frame for the library's share in the gallery's busiest page, measured
  with Dalamud's plugin statistics before every release (Dalamud profile, "Services and lifecycle").
- Cached per theme: resolved structs, shape polygons per size bucket, text measurements of static
  labels, particle paths. No allocation in the per-frame path of a component.

### Localisation

The library's own strings use a catalogue in Core with the blueprint section 6 rules (keys as
constants, flat JSON per language, completeness test). The plugin passes its resolved language code
to the host object, so library and plugin always speak the same language. Shipped at first: `en`,
`de`.

## Deploy and update mechanism

- **NuGet, nuget.org**, package `ArsenalUI` containing `ArsenalUI.dll` and `ArsenalUI.Core.dll`
  (one package, so a consumer cannot mix versions of the two). SemVer. Plugins pin an exact version.
- **Each plugin loads its own copy** in its own load context, so different plugins may run different
  versions side by side. This is expected from how Dalamud loads plugins but not yet measured; it is
  checked in phase 2 with two plugins on two library versions. Consequence: library types cannot be
  passed between plugins (for example over IPC), because each load context has its own type.
- **Coupled to the Dalamud API level.** The library is built against one API level. A Dalamud major
  takes priority over all other library work, because no consuming plugin can move before the
  library does. A change of API level is a major version of ArsenalUI even when its own API is
  unchanged; the API level is not written into the version number, but stated as a package tag
  (`dalamud-api15`), a sentence in the description and a table in the README, one row per major
  (shared-library blueprint section 5).
- **Visual changes to a preset** are at least a minor version and named in the release notes; the
  theme document carries its own `version` so a plugin can tell which look it has.
- **Three texts per release** (D-12): `CHANGELOG.md` for maintainers; release notes for the
  consuming developers in the GitHub release and in `PackageReleaseNotes`, carrying breaking changes
  and visible changes to the look; the package description on nuget.org for developers deciding
  whether to use it.
- **Release workflow** on a version tag: build, test, check the tag against the built version, pack,
  push to nuget.org, attach the package to the GitHub release. Preferred over a stored API key:
  nuget.org's trusted publishing (a short-lived key through GitHub's OIDC), to be confirmed on
  nuget.org's documentation before the workflow is written (S-02, S-03). nuget.org's validation and
  indexing delay is documented in the release procedure (D-02).
- **A release is confirmed by inspecting what was published** (D-07): download the published
  `.nupkg` and check that it contains `ArsenalUI.dll`, `ArsenalUI.Core.dll`, the XML documentation and
  the licence texts, and no Dalamud or game assembly (D-03).
- **What LGPL asks of a consuming plugin**, stated in the README: ship the licence texts with the
  plugin, and keep ArsenalUI as its own replaceable DLL rather than merging or embedding it into the
  plugin assembly.

## Documentation

- `README.md`: what it is, the preset pictures, install, a fifteen-line quick start, links into the
  guide, licence, non-affiliation notice.
- `guide/`: getting started; one page per component with picture and code; theming (writing,
  extending, overriding, embedding picker and editor); migrating a plugin; upgrading between
  versions.
- `guide/reference/`: the token reference, **generated** by `tools/ArsenalUI.DocGen` from the token
  model and checked in CI to be current (C-12, C-16, I-13).
- XML documentation on every public member, shipped in the package for IntelliSense.

## Build phases and their gates (R-14)

Every phase passes: build with warnings as errors, `dotnet format whitespace --verify-no-changes`,
`dotnet test`, `dotnet list package --vulnerable --include-transitive`, and the local-props check.
Phases from 3 on add an in-game measurement with Dalamud's plugin statistics and a style-stack
review of every push site.

1. Repository skeleton, enforcement, CI; Core token model, theme document, resolver, colour maths,
   contrast guards, geometry, with tests.
2. ImGui layer: host object, shape painter, native style mapping, fonts; first components (Button,
   Card, Switch, Badge, Chip); gallery plugin.
3. Remaining v1 components and the window shell.
4. Effects (glint, transitions, particles) with reduced motion.
5. Presets Schmiede and Ätherit finished, Blaupause and Wappen included; ThemePicker and ThemeEditor.
6. Documentation, DocGen, first package `1.0.0` (planned as `0.1.0`; the owner chose 1.0.0) (after the owner's go-ahead for the push, R-22).
7. Migration guide for Complete Fishbook (the pilot runs in its own repository, M-18).
8. The owner's own theme "Arsenal", tuned with the owner.
