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
- (2026-12-13) Raised the declared foundation version from 5.4.0 to 5.5.0 and follow
  `blueprints/dalamud-shared-library.md`. It replaces the deviation list of 2026-12-12 (blueprint
  "applied as far as a library allows"), which it covers entry by entry. Read the 5.5.0 changelog:
  the release adds the library blueprint, the profile's "Shared libraries" section and the LGPL
  proposal, and asks nothing of a plugin. Remaining differences from the blueprint: none so far.
- (2026-12-13) The Dalamud API level is not part of the version number. A new API level is a major
  version; the level is stated as the package tag `dalamud-api<N>`, in the description and in a
  README table (blueprint section 5). Rejected: a major number per API level (`15.x`), which leaves
  no number for a break in the library's own API.
- (2026-12-13) Components are instance methods on the frame scope (`ar.Button(...)`), not a static
  facade (`Ar.Button(...)`). Rejected the facade: it needs a static "current host", which is static
  mutable state (UI-01, blueprint section 4).
- (2026-12-13) Adopted the PowerShell profile for `build.ps1` with target Windows PowerShell 5.1:
  `Restore-PinnedModules.ps1`, `PinnedModules.psd1` and `PSScriptAnalyzerSettings.psd1` copied from
  the foundation, `POWERSHELL_TARGET=5.1` and `PSSA_MODULE` set, `.editorconfig` asks for UTF-8 with
  BOM, `powershell-checks.yml` wired into CI, and Pester tests for the script's contract under
  `tests/scripts/`. `build.ps1` rewritten to the normal form (One True Brace Style, console output
  through a `Show-` function, explicit `exit`). Seen passing locally on 5.1: analyzer clean on all
  five files, 5 Pester tests. The Windows runner costs more minutes (R-22); accepted because the
  repository is public, where Actions minutes are free.
- (2026-12-13) The library project is built with `Dalamud.NET.Sdk/15.0.0`, with
  `Use_DalamudPackager=false` and the references it does not compile against switched off
  (FFXIVClientStructs, Lumina, Lumina.Excel, Newtonsoft.Json, ObjectPool). Answers the open
  construction of shared-library blueprint section 3. Both candidates were built and packed on
  2026-12-13 from the same sources: the SDK project, and a plain `Microsoft.NET.Sdk` project
  referencing `Dalamud.dll` and `Dalamud.Bindings.ImGui.dll` from the local installation with
  `Private=false`. Both packages contained only the library's own assemblies, the XML
  documentation and the readme and licence texts, and declared no dependency; neither carried a
  Dalamud or game assembly. Chosen the SDK because it keeps the target framework, platform,
  language version and the lookup of the Dalamud installation (including `DALAMUD_HOME` and the
  Linux and macOS paths) identical to what every consuming plugin uses, so the next API level is
  one version number in one place. Rejected the plain project: it restates all of that by hand and
  drifts from the consumers at the next API level. The package targets `net10.0-windows`, the
  lowest Windows target, so plugins that target a newer Windows SDK (Complete Fishbook targets
  `net10.0-windows10.0.26100.0`) can reference it.
- (2026-12-13) `ArsenalUI.Core` ships inside the `ArsenalUI` package (its assembly and XML
  documentation added to the package by a build target), not as a package of its own (blueprint
  section 3).
- (2026-12-13) The host takes the plugin's identifier from `IDalamudPluginInterface.InternalName`
  instead of a string the plugin passes in. Dalamud already keeps internal names unique among
  loaded plugins, and a parameter could be given a value two plugins share.
- (2026-12-13) The gallery was seen in game for the first time: both presets and the round shape
  render as designed, 90 to 108 µs per frame inside the ArsenalUI scope at scale 1.17. Owner
  feedback: right direction, but too rigid and not modern enough; the title bar matters most.
  Owner decision: no further mockup round; phase 3 is designed directly in the gallery, which the
  owner reloads and reviews.
- (2026-12-13) More air in the base theme: card padding 20, button 34, chip 30, switch 46 by 26,
  status bar 32, and new tokens `titlebar.height`, `field.height`, `nav.itemHeight`, `layout.gap`
  and `type.size.display`. Headings 16, window title 19, page headings 26. Rationale: the first in-game
  look was dense and flat in hierarchy.
- (2026-12-13) Until the font faces are chosen, the sized roles (small, heading, title, display) are
  Dalamud's default font built at the theme's size through the plugin's own font atlas; body text
  stays at the size the player set in Dalamud. Handles are released with the host and rebuilt only
  when a size changes.
- (2026-12-13) `ArsenalWindow` hides ImGui's title bar and draws its own: title, plugin buttons,
  Dalamud's `TitleBarButtons`, and a window-options popup with pin and opacity. Click-through is
  not re-offered yet: with ImGui's title bar gone, a click-through window would also stop taking
  clicks on the title bar that turns it off, leaving the player without a way back (Dalamud
  profile, reachability). To be solved before it is offered.
- (2026-12-13) Fields put their label above the field, not to the right as ImGui does. Rationale: in
  the first in-game look, ImGui's right-hand labels were cut off by the card edge.
- (2026-12-13) The library's own words (close, window options, pin, opacity) are English constants
  until the localisation step brings the en/de catalogue.
- (2026-12-13) Second in-game look of the shell: owner calls it a modern design and the right way.
  The stock ImGui widgets stay as the themed fallback for widgets without an ArsenalUI counterpart
  and for plugins that call ImGui directly; they are not meant to match the own components.
- (2026-12-13) Compact mode, asked for by the owner after GatherBuddy Reborn's: a title bar button
  folds the whole window into a small bar (diamond, title, window options, unfold, close), and the
  fold runs as a time-based animation of the window size in both directions (owner: "wirkt noch
  moderner"), at once under reduced motion. The window keeps its expanded size and returns to it.
  Known limit: ImGui stores the size it last saw, so a window closed while folded may reopen at the
  bar's size after a reload; to be handled with the plugin-side window state.
- (2026-12-13) Toasts belong to the window that shows them (`ArsenalWindow.ShowToast`), at most four,
  drawn last inside the content region. Rejected: toasts on the host, which every window of a
  plugin would draw again; and Dalamud's notification manager, which does not follow the theme.
- (2026-12-13) The table is drawn by the library, not through ImGui's table API: a header row
  whose sortable columns sort on click (direction shown as a triangle), rows with hover and
  selection (fill plus a left bar), an optional progress line along a row, text, number, muted and
  marker cells, and an optional scrolling body. Columns share the width by weight. Rejected:
  styling ImGui's tables, whose look (borders, header, selection) the theme reaches only through a
  few colours, and whose draw splitter would sit on the same draw list as a card's channels. Not in
  v1: resizable and reorderable columns, which ImGui's tables would have given; to be added only if
  a plugin needs them.
- (2026-12-13) `FilterChips` wraps onto further lines instead of scrolling sideways, and offers
  "Clear filters" while any chip is on. The flags live in an array the plugin owns, so the row
  allocates nothing per frame.
- (2026-12-13) The context column is part of `ArsenalWindow` (new token `context.width`, 300): it
  slides in and out over the theme's transition time, stays shut while the window is too narrow to
  leave the content 360 pixels, and carries its own close button. Whoever lets it be closed offers
  a way to open it again (the gallery: a title bar button, and selecting a row).
- (2026-12-13) Owner instruction: work through all remaining phases one after another without
  asking between them; ask only when information from the owner is missing.
- (2026-12-13) Window state is a plain `WindowState` object the plugin keeps in its own
  configuration (folded, size, side column, page, pin, opacity, click-through), with
  `CaptureState`, `RestoreState` and a `StateChanged` event. Changes made by dragging (size,
  opacity) are reported once the mouse is let go, not every frame. The library still writes no
  file of its own.
- (2026-12-13) Click-through is the library's own flag on `ArsenalWindow`, not Dalamud's
  `IsClickthrough`, whose behaviour relies on Dalamud's title bar that this window hides. While it
  is on, the window takes no input, and a small window of its own (named with the plugin id) sits
  where the close button is: a hand that turns click-through off. That is the way back the
  reachability rule asks for.
- (2026-12-13) The library's own words come from embedded en/de JSON catalogues in Core, read into
  a cached text object per language so the draw path does no lookups. The language follows
  Dalamud's (`UiLanguage`, `LanguageChanged`) unless the plugin passes the player's explicit
  choice to `SetLanguage`; the resolver is pure and tested. A test keeps every language complete.
- (2026-12-13) Plugin parts: `SettingRow` (text left, control right, rule beneath),
  `LanguageSetting`, `NewBadge`, `WhatsNew` over a `ReleaseNote` model with "newer than last seen",
  `ServerInfoEntry` over Dalamud's `IDtrBar`, and `LauncherIcon` drawn by the host from the
  plugin's draw callback (released on dispose): click opens, drag moves, right click hides,
  attaches or resets; a default face from the theme when the plugin has no picture. Hiding has a
  way back through the plugin's setting and the server info bar entry.
- (2026-12-13) `ArsenalUI.GameUi` exists as the optional package with one adapter,
  `MinimapAnchor`, reading `_NaviMap` through Dalamud's `AtkUnitBasePtr` wrapper and switching
  itself off for the session at the first failure. Its package depends on `ArsenalUI` through the
  project reference, which NuGet writes as a minimum version; consumers pin both packages exactly.
- (2026-12-13) Phase 4, effects. Hover and state transitions go through one fixed-size animation
  table keyed by ImGui id (no allocation, stale entries reused after two seconds), stepping by
  ImGui's frame time so a transition lasts the same at any frame rate. Applied to buttons, chips,
  the switch (the knob slides), the nav rail and the text button's underline. The glint crosses
  the title bar's house seam and an emphasised card's accent seam on the theme's schedule, the two
  half an interval apart. A new page fades in. Particles are pure functions of index and time
  (embers, shards, bubbles, dust), drawn behind the content, at most 36 per window, only while the
  window is drawn. Everything stops under Dalamud's reduced motion or the plugin's
  `EffectsEnabled` switch.
- (2026-12-13) Fix from the owner's in-game test: a folded window still took the clicks of its old
  area (for example over the game's materia extraction) and could be dragged there. Cause: the
  window's minimum size kept ImGui from shrinking it to the bar, and Dalamud keeps the game from
  receiving clicks over a window's whole rectangle. The minimum size is now lifted while the
  window is folded or folding and given back when it unfolds. A plugin that sets
  `SizeConstraints` again while the window is folded brings the problem back; the guide says so.
- (2026-12-13) Phase 5. Presets Blaupause (`blueprint`: white on blue, square, crosshair marks) and
  Wappen (`heraldry`: gold on wine-red, softly round, a crest, gold dust) join Schmiede and Ätherit;
  all four pass every contrast target. `ThemePicker` shows one tile per offered theme, each a small
  window in that theme with the plugin's accent, resolved once and cached. `ThemeEditor` edits the
  player's override layer through a pure, tested `ThemeEdit` model: every token with a control for
  its kind, search, reset, contrast warnings at the token, copy and paste as JSON. Rejected: an
  editor with its own preview pane; the plugin itself is the preview, which is what the player
  wants to judge.
- (2026-12-13) Phase 6. Developer guide in `guide/` (getting started, window shell, components,
  plugin parts, theming, rules, upgrading, migrating) and the token reference generated by
  `tools/ArsenalUI.DocGen` (`write` or `check`), checked in CI (C-16). The package check is one
  script, `tools/Test-Package.ps1`, with Pester tests that prove it on planted lists; CI and the
  release workflow use it for both packages. Release notes for developers live in
  `release-notes/<version>.md` and become `PackageReleaseNotes` and the GitHub release text.
  `release.yml` uses nuget.org trusted publishing (confirmed against Microsoft's documentation on
  2026-12-13; `NuGet/login` pinned to v1.2.0's commit), checks the tag against the built version,
  inspects both packages before pushing, and runs in the `release` environment. The procedure is
  `docs/release.md`. Nothing is published: that needs the repository, the nuget.org policy and the
  owner's go-ahead for each push (R-22).
- (2026-12-13) Phase 7. `guide/migrating.md` is the plan for moving a plugin onto ArsenalUI, with
  Complete Fishbook's interface (read only, M-18) mapped piece by piece; `prompts/fishbook-migration.md`
  hands it to a session in that repository. Two gaps the mapping found were closed here rather
  than left to the plugin: launcher menu entries of the plugin's own (`LauncherMenuItem`, for
  Fishbook's right-click automation toggle) and a summary line per release note
  (`ReleaseNote.Summary`).
- (2026-12-13) Phase 8, first draft of the owner theme "Arsenal" (`arsenal`, version 0.1.0):
  polished cool steel as the house colour on dark gunmetal, chosen because each of the four other
  presets already owns a warm or a coloured house tone (orange, violet, white-blue, gold); every
  piece of the DNA at once (cut corners, rivets and facets, a faster glint, sparks); the accent
  left to each plugin, so the owner's plugins share the house and keep their own colour. Ships as
  a preset so the owner's plugins and others can use it. To be tuned with the owner in the
  gallery; its version rises with every visible change.
- (2026-12-13) Fonts, from design round 4 (art/mockups/round4-fonts.html), owner: "Yes, build it".
  Eight OFL faces are embedded in `ArsenalUI.dll`, taken unmodified from Google's font repository
  and checked against its blob hashes (src/ArsenalUI/Fonts/SOURCES.md): Inter (text), Rajdhani,
  Oxanium, Marcellus, Chakra Petch, Cinzel (headings), JetBrains Mono, IBM Plex Mono (figures),
  1.9 MB together; the licence texts ship in the package. The game's own fonts (Axis, Jupiter,
  TrumpGothic, Meidinger) come through Dalamud and ship nothing. `font.body`, `font.display` and
  `font.numeric` became choices from this catalogue; only faces the active theme names are loaded,
  embedded faces get missing glyphs (such as Japanese) merged from Dalamud, and a failure falls back
  to Dalamud's font with a diagnostic. Body text keeps the size the player set in Dalamud.
  Deviation from the round's pairings: the body faces Nunito Sans, IBM Plex Sans and Source Sans 3
  (0.5 to 0.65 MB each, variable) were left out to stay within the 1 to 2 MB named to the owner;
  Ätherit, Blaupause and Wappen keep Dalamud's font for body text. Saira Condensed and Exo 2, the
  heading alternatives, were left out for the same reason. Rejected: a separate font package, which
  would leave a preset naming a face without the face. Pairings: Schmiede Rajdhani, Inter, Rajdhani;
  Ätherit Marcellus, Dalamud, Marcellus; Blaupause Chakra Petch, Dalamud, IBM Plex Mono; Wappen
  Cinzel, Dalamud, Dalamud; Arsenal Oxanium, Inter, JetBrains Mono.
- (2026-12-13) Owner's in-game look at the fonts: they render as intended (Oxanium, JetBrains Mono
  under Arsenal). Japanese showed as "???" in an embedded face: Dalamud's own font takes Japanese
  from the game font, while `AttachExtraGlyphsForDalamudLanguage` adds only what the game lacks
  (Chinese, Korean). Embedded faces now merge kana, CJK and full-width glyphs from the game font
  (`AddGameGlyphs`, Axis) as well.
- (2026-12-13) The two-version test is a second dev plugin, `tests/ArsenalUI.TwinPlugin`, built by
  `tools/Build-TwinPlugin.ps1` against a copy of ArsenalUI with the version 0.0.9-twin, in Ätherit.
  Both the twin and the gallery show the ArsenalUI version and the load context they run on.
  Kept out of the solution and of CI: it needs the twin build first and exists for this one
  measurement and for later ones of the same kind.
- (2026-12-13) Two-version test, measured by the owner in one game session: the gallery on
  ArsenalUI 0.1.0 (Arsenal) and the twin plugin on 0.0.9-twin (Ätherit) ran side by side, each in
  its own load context (`ArsenalUI.TwinPlugin` for the twin), each keeping its own theme, neither
  restyling the other, both foldable and drawing toasts independently. This is the measurement the
  foundation's "Shared libraries" section waits on: every consuming plugin loads its own copy, and
  balanced pushes keep the shared ImGui context clean. Method: observed in game, screenshot kept by
  the owner.
- (2026-12-13) Owner: build every element of the proposed list (input, layout and navigation,
  display, feedback) and the architecture items not built yet; as many options as possible.
- (2026-12-13) Architecture items finished: the navigation rail folds to a strip of icons and back
  (animated, labels become tooltips, kept in `WindowState.NavFolded`); text and number fields take
  an `error` that draws a red edge and a line with a mark under the field; `ArsenalWindow` has a
  header region (`HasHeader`, `DrawHeader`) above the content that does not scroll with it and
  takes the height of what is drawn in it; table columns resize by dragging a header border and
  reset on a double-click, the widths kept per table id with the host.
- (2026-12-13) Inputs, second set: `Checkbox`, `RadioGroup` (the Arsenal diamond as the mark),
  `RangeSlider`, `TagInput` and `AutoComplete` over a tested fuzzy match (`Core.Search.FuzzyMatch`),
  `ColorField` with the theme's colours as quick choices, `TextArea`, `HotkeyField` with `Hotkey`
  and key caps (`Kbd`, `Keys`), `EorzeaClock` and `EorzeaWindow` over a tested `Core.Time.EorzeaTime`.
  The suggestion list is a small window of its own with the tooltip flag, so it stays above every
  window without taking the keyboard from the field; it is named with the plugin id. The gallery
  now builds its navigation from a page list.
- (2026-12-13) Layout and navigation: `Section` (collapsible, state kept with the host), `Grid`
  (as many columns as fit, on ImGui's table for the column widths), `Split` (two panes and a
  draggable divider, share kept with the host), `Divider` with an optional label, `Breadcrumbs`,
  `Pagination` with folding runs, menus (`BeginMenu`, `BeginContextMenu`, `MenuItem` with icon,
  shortcut and danger, `MenuSeparator`, `MenuButton`, `SplitButton`), and the command palette on
  `ArsenalWindow` (`Commands`, Ctrl+K or the title bar's search button, fuzzy search, arrow keys
  and Enter, and each command's own shortcut while the window has focus).
- (2026-12-13) Display: `GameIcon` through Dalamud's texture service, which the plugin hands to
  the host (`ArsenalUi.Textures`, optional: without it a placeholder is drawn), `ListItem`,
  `StatTile`, `Sparkline`, `BarChart` over a tested `Core.Charts.ChartMath`, `Gauge`, `Timeline`,
  `Countdown` over a tested `Core.Time.Durations`, `Heatmap`, `Skeleton`, `Spinner` (still under
  reduced motion) and `Callout`. The callout measures its text first and draws its background
  before it, instead of drawing behind itself afterwards through draw channels: it may sit inside
  a card, whose channels are already in use.
- (2026-12-13) Overlays: `BeginPopover` (on click or on hover), a drawer on `ArsenalWindow`
  (`OpenDrawer`, sliding in over a dimmed content), toasts with an action that wait while hovered,
  a notification history behind a bell (`ShowNotificationCenter`, the last thirty toasts), and a
  guided tour (`ar.TourTarget`, `StartTour`) that dims everything outside the current element.
  Toasts, the drawer and the tour are child windows submitted after the content, so they lie
  above it and take its clicks; the toasts used to be drawn into the content's draw list, where
  an action could not have been clicked.
- (2026-12-13) Filters with icons, asked for by the owner ("Klassen oder Berufe ... mit Icon dran",
  "Filter sollte man noch mehr Möglichkeiten haben"): `FilterOption` with icon, game icon, count and
  a short text; `FilterChips` over options, `ChoiceChips`, `TriStateChips` (include, exclude,
  no matter; exclude is a cross and struck-through text, not only red), `IconToggleGrid`,
  `JobPicker` (grouped by role, all and none per role), `MultiSelect` (dropdown with search) and
  `ActiveFilters` (the filters in force, removable). The jobs are a fixed list in
  `Core.Game.Jobs` (ids, abbreviations, English and German names, roles, icon ids from the framed
  set 62100 plus the id), tested; rejected: reading the game's ClassJob sheet in the main package,
  which would make it depend on game data. The bait icon ids in the gallery are examples.
- (2026-12-13) Beastmaster added to the job list, named by the owner. Its data was read from the
  owner's game install with Lumina (ClassJob row 43, BST, "Bestienbändiger" in German, melee,
  limited job, icon 62143 present), not guessed; every other entry was checked against the same
  sheet in English and German and matched. Limited jobs (Blue Mage, Beastmaster) carry
  `IsLimited`. The job list is checked against the game again when a patch adds a job.
- (2026-12-13) Display with icons, asked for by the owner: `JobBadge`, `JobIcons`, `JobLevel`,
  `ItemLabel` (with a high-quality mark drawn as a ringed diamond, not the game's glyph),
  `IconLabel`, `IconTile` and `IconStack`. They share one internal drawing of a game icon that
  falls back to the job's abbreviation or a diamond when the host has no texture service.
- (2026-12-13) .NET SDK pin raised from 10.0.404 to 10.0.405 (global.json, `rollForward: disable`).
  The machine no longer had 10.0.404 installed (only 10.0.303 and 10.0.405, after an update outside
  this project), so restore stopped. A patch release of the same feature band; the full gate
  passed on it. CI's setup-dotnet reads the same file.
- (2026-12-13) FFXIV pieces: `EorzeaWeather` in Core (the game's forecast value from the time,
  periods of 1400 seconds, a rate table to a weather; checked against GatherBuddy Reborn's
  calculation, read only, and tested), `WeatherBadge`, `WeatherForecast`, `MapLink` (returns the
  click; the plugin opens the map), `Currency` with a cap bar, `GearSlots` in the character
  window's layout, `Ingredient` (have and need, tick or clock), `TimeWindow` (in, left, ended) and
  `CharacterCard`. Rate tables, weather names and icons are game data and come from the plugin.
- (2026-12-13) Modern controls: `ReorderList` (drag the grip, the list changes in place),
  `TreeNode`, `TreePop` and `TreeLeaf` (open state kept with the host), `VirtualList` (draws only
  the rows in view, rows of a fixed height, the full height kept for the scrollbar), `Favorite`,
  `InlineEdit` (double-click; Enter or leaving keeps, Escape drops), `BeginWizard` and
  `EndWizard` (the step kept with the host), `Kanban` (cards dragged between columns, the plugin
  told of each move, the carried card drawn on the foreground) and the bulk action bar on
  `ArsenalWindow` (`ShowBulkBar` each frame while something is selected; it slides away when it
  is no longer called). Dragging is done by hand rather than with ImGui's drag-and-drop payloads,
  which would need the items as bytes.
- (2026-12-13) Display and feedback: `DonutChart` (ring or pie, legend, a slice lifts under the
  pointer; a pie slice over half is filled in two convex halves), `Calendar` over a tested
  `Core.Time.CalendarMath` (weeks from Monday, month and weekday names from the catalogue because
  the build runs with invariant globalization), `Compare`, `Achievement` (a shine on a fresh
  unlock), `StatusDot` (online pulses, busy half filled, error a diamond, offline a ring) and the
  window's `Celebrate()`, a confetti burst over tested `Core.Motion.Confetti`, drawn on the
  foreground clipped to the window, nothing under reduced motion.
- (2026-12-13) Fix from the owner's in-game test: the Eorzea page failed with Dalamud's
  `IconNotFoundException` for the example icon id 33720; `ITextureProvider.GetFromGameIcon`
  throws for an id the game does not have, and the window stopped drawing. Every game icon now goes
  through one lookup (`TryGameIcon`) that uses `TryGetFromGameIcon`, catches any failure, draws the
  placeholder, and remembers missing ids so they are not asked again every frame. Crash safety
  (Dalamud profile): a wrong id from a plugin must cost an icon, never the window.
- (2026-12-13) Reorder list cursor, owner feedback: the up-and-down resize arrows read as "cannot be
  moved". Now a hand while over the grip and the move cursor while carrying.
- (2026-12-13) Game HUD and content pieces, owner: "bau alles in dieser Reihenfolge". Game:
  `ActionSlot` (cooldown swept clockwise, seconds, charges, key), `StatusEffects`, `ItemCard` and
  `ItemTooltip` (name in the game's rarity colours, fixed like the job colours because they carry
  game meaning in every theme), `EorzeaDial` (24-hour dial with time windows; named Dial because
  `EorzeaClock` is the existing one-line clock), `MarketPrice`, `PartyList`, `MapView` (pan, zoom
  about the pointer, markers). Content: `LineChart` over tested `ChartMath.NiceTicks`,
  `MarkdownText` over a tested `Core.Text.Markdown` reader (parsed once per text and cached; bold
  is a second pass a hair to the right and emphasis the house text colour, because the embedded
  faces have one weight and no italic), `Checklist`, the window's shortcut list (the ? key or
  `ToggleShortcuts()`, made from palette commands with a shortcut), `CopyField`, `HighlightedText`
  over tested `FuzzyMatch.Positions`, `StackedBar`, `CountUp`, `IconToolbar`, `ImageGallery`,
  `UndoBar` over a tested `Core.Editing.UndoHistory<T>` (named History, not Stack, by CA1711),
  `StarRating`. Every texture, game path or file, goes through a lookup that never throws, like
  the icons.
- (2026-12-13) Gathering and crafting pieces, owner: "bau alles in dieser Reihenfolge".
  `GatheringSchedule` over tested `Core.Time.DaySchedule` (a window across midnight is two
  segments; soonest first, sorted in place without allocating), `RecipeTree` over tested
  `Core.Game.Recipes` (yield rounds crafts up; materials summed by name), `CollectionGrid`,
  `MateriaSlots`, `ItemLink`, `TimePicker` (Eorzean or real), `CraftRotation` (drag to move,
  right-click to remove), `ResourceBar`, `RoleSlots` (role colours fixed like the job colours),
  `RadarChart` (filled as a fan from the middle, which covers any shape seen from it),
  `GroupedBarChart`, `HorizontalBars`, `CompareView` over tested `Core.Text.LineDiff`, and
  `SettingsSearch` with `SettingsSearchEnd`: setting rows that do not contain every word are laid
  out under an empty clip and give their space back, so plugins need no change to their rows.
  Not built, because they already existed and the proposal missed it: the notification centre
  (`ShowNotificationCenter`), the number field (`NumberField`) and the simple `BarChart`.
- (2026-12-13) Owner feedback from the gallery: the navigation rail had no way to reach pages
  below the fold button. It now scrolls: the wheel over it, a thin bar with a draggable thumb, a
  fade at an edge with more beyond, and a page chosen elsewhere (palette) scrolled into view; the
  list ends above the fold button, so the last page is never hidden under it.
- (2026-12-13) Owner feedback: content ran over a card's right edge (the collection grid) and an
  item link after `SameLine` was cut off. Cause: a card insets its content on the left only through
  the cursor, and ImGui's available width runs to the window edge. Every component now measures
  with `AvailableWidth()`, bounded by the open card's inner edge and the open setting row, and an
  item link that does not fit after `SameLine` starts a new line (`WrapIfNeeded`).
- (2026-12-13) Fix from the owner's test: after the rail scrolled, the content area stayed empty.
  The list was clipped with `ImGui.PushClipRect` inside the rail's draw-list-only clip; ImGui's pop
  restores the window's clip from the draw list's top, which was the rail, so the content child
  begun next was clipped to the rail and showed nothing. The rail is now clipped through ImGui
  throughout. Rule kept for this codebase: never nest `ImGui.PushClipRect` inside a draw-list-only
  clip that outlives it.
- (2026-12-13) Tools round, owner: "bau alles in dieser Reihenfolge"; checked against the 160
  existing components first, so nothing was built twice. `BiteIndicator` (tug colours fixed as
  anglers read them across tools), `InventoryGrid`, `LogView` over a tested `Core.Text.LogBuffer`
  ring (draws only the lines in view, follows new lines while at the bottom), `HoldButton`,
  `CooldownButton`, `ResetTimers` over tested `Core.Time.ResetTimes` (15:00 UTC daily, Tuesday
  08:00 UTC weekly, 20:00 UTC Grand Company), `RetainerList`, `DyePalette`, `DutyCard`,
  `JsonView` (parsed once per text into rows with ready labels, at most 5000 nodes), `DateField`
  (the calendar as a dropdown), `BusyOverlay` (covers the previous element and catches the
  pointer) and `AreaChart` (a low-high band of convex quads with a middle line).
- (2026-12-13) Workshop round, owner: "Füge einfach alle noch hinzu". `ArsenalOverlay`, a second
  window type beside `ArsenalWindow`: no title bar, sized to its content, a theme background whose
  opacity the player sets; unlocked it moves by dragging and offers a right-click menu, locked it
  takes `NoMove | NoInputs` so clicks reach the game; Escape does not close it. Components:
  `AlarmList`, `DiagnosticsPanel` (rows rebuilt once a second, copied as text for bug reports),
  `FateCard`, `WeatherChange`, `HuntTracker` over tested `Core.Game.HuntSpawn`, `MacroEditor`
  over tested `Core.Game.Macros` (15 lines, 180 characters, waits), `CoordinateField` over tested
  `Core.Game.MapCoordinates` (a comma between digits is a decimal comma), `GatheringNode`,
  `TeleportList`, `ChatLine` (channel colours fixed as the game's defaults), `GlamourSlots`,
  `PartyFinderListing`, `IconPicker`, `GameIconBrowser`, `PropertyGrid` (reflection, cached per
  type, for debug and expert settings only), `Carousel`, `TokenSearch` over tested
  `Core.Search.QueryTokens` (only known keys become filters), `FormErrors` with `FormAnchor`,
  `DocumentTabs`, `FloatingActions`; on the window `ShowProgress` (a toast found again by key) and
  `ShowBanner`.
- (2026-12-13) Plugin kit, from a read-only survey of the owner's four plugins (Complete
  Fishbook, Fate Compass, Gearbook, Eorzea Arsenal), owner: "Ja, alles bauen". Shared needs:
  release notes with Added/Changed/Fixed/Removed sections and a JSON reader in the plugins' own
  shape (`ReleaseNotes.Parse`, tested); `DependencyPanel` over Dalamud's installed plugins with
  install, enable, update, repository and open actions; `DependsOn` for indented, greyed settings;
  `ArsenalUi.TextScale` (0.8 to 1.6, applied to the scale and to the window font, so popups and
  tooltips keep Dalamud's size); table rows that are greyed or pinned, `MultiSelection` and
  `Pinning` in Core (tested) with `Select` and `SelectAllShortcut`; `SavedViews`. Plugin-specific:
  `CompassNeedle`, `GameTile` and `TileGrid`, `TileStrip`, `LayeredIcon`, `StageTrack`, coloured
  calendar marks with "+N" and `CalendarLegend`, `AvailabilityGrid`, `MitigationTimeline`,
  `SourcingSteps`, `AccountConnect`, `SecretField`, `ArmButton`.
- (2026-12-13) `ArsenalUI.GameUi` now references FFXIVClientStructs (as shipped with Dalamud) and
  allows unsafe code. Rejected alternative: staying on Dalamud's wrappers only, which cannot tell
  which game windows are open, so the overlay could not step aside, and cannot play the chat
  sound. Both the minimap launcher of two plugins and their own code need exactly this. The main
  package stays free of it; GameUi keeps the crash-safety rule (any failure counts as "not
  covered", an anchor that fails once is off for the session). New there: `GameWindows.IsCovered`,
  `AddonAnchor` (an `IOverlayPlacement` for `ArsenalOverlay`, beside a game window, flipping sides
  when there is no room), `MinimapAnchor.HideWhenCovered` (on by default) and `PluginMessenger`
  (tagged chat lines, notifications with optional sound and echo).
- (2026-12-13) Not built from the survey list: horizontal scrolling with a fixed first column for
  the general table. The one place it is used, Eorzea Arsenal's mitigation table, is covered by
  `MitigationTimeline`, which has the fixed row names and a scrolling time axis; the general table
  draws its own columns, and a frozen column there would be a larger change than the need. Game
  hooks (desynthesis, gear set equipping, map markers, game context menu and tooltip text) stay in
  the plugins: they are game logic, not interface.
- (2026-12-13) Everyday pieces from the second look at the four plugins, owner: "Ja, alle
  bauen". Table cells with controls (`CellIcon`, `CellButton`, `CellCheckbox`, `CellStar`,
  `CellProgress`, `CellContent` for any component); the row allows overlap (`SetItemAllowOverlap`,
  the binding has no `SetNextItemAllowOverlap`), so a cell control is not a row click.
  `SaveWhenSettled` saves once when no control is held any more, rather than a per-control
  "deactivated after edit", because the library's controls draw several items each and only a
  frame-level test is reliable. `TimeAgo` over tested `Core.Time.RelativeTime`, with patterns such
  as "vor {0}" split once per language so the draw path allocates nothing. `Button` with a blocked
  reason, `GameBlock` with `BlockText`, and in GameUi `GameState.Check` over Dalamud's conditions.
  `BeginRichTooltip`/`EndRichTooltip`. Launcher: `RightClick` (Ctrl and right-click still open its
  menu) and `Dimmed`; `ILauncherAnchor.Hidden`, so a covered minimap launcher hides instead of
  jumping to its free position. Server info entry: `RightClick`. `ArsenalWindow.FitHeightToContent`.
  `PluginMessenger.PrintWithLink` (one registered link per action, removed on dispose) and
  `PrintItem` built from payloads, because `SeString.CreateItemLink` drags in Lumina, which GameUi
  does not reference. `MenuItem` with a game icon, `GroupedReorder`, `Picture` and
  `GalleryImage.Texture`, `ConsentPanel`.
- (2026-12-13) The first release is 1.0.0, not the planned 0.1.0, at the owner's decision ("Wir
  machen jetzt eine Version 1.0 daraus"): the library is meant to be used now by the owner's
  plugins and by others. Consequence under SemVer: the public API is stable from 1.0.0, and a
  breaking change needs 2.0.0. The repository is public under the owner's account
  (`miralsoft/ArsenalUI`), as the package metadata already said. Foundation declaration reviewed
  for the release (M-17): declared 5.5.0, current 5.5.0, nothing unreleased; no change.
- (2026-12-13) The switch's off state, raised by the foundation session for 5.6.0: `architecture.md`
  promised a tick on the on side and a cross on the off side, the 1.0.0 code drew a tick in the
  knob when on and nothing when off. Owner's choice among three, as recommended: a cross in the
  knob when off, mirroring the tick. The cross is drawn in `surface.field` on the knob in
  `text.muted`, the pair the contrast guard already holds against `surface.card` at 3:1 (field is
  card darkened by 4 %), so no new token and nothing a theme can switch off (UI-03). A test measures both marks
  against their knob in all five presets and requires 3:1, the WCAG figure for a non-text mark;
  contrast is a luminance ratio, so it is the greyscale check, and the knob is the mark's own
  background, so the card behind it, light or dark, does not enter. It fades out
  as the knob passes the middle, where the tick fades in; under reduced motion `Animate` jumps, and
  the mark with it (UI-06). Rejected: the marks on the free half of the track, as the old blueprint
  worded it, because they need a colour pair per track fill that no guard covers yet, and "the on
  side" was ambiguous about which half; leaving the code and correcting the text, because a single
  switch without a neighbour does not say which side means on, and a missing mark is weaker than
  one that is there.
  Searched for the same promise, by: public methods with `ref bool` or a boolean state parameter
  (`value`, `on`, `selected`, `active`, `checked`, `done`, `enabled`, `pinned`, `armed`), every use
  of `Glyphs.Check` and `Glyphs.Cross`, and native `ImGui.Checkbox`, `RadioButton` and
  `Selectable`. This cannot find a state shown only through colour in code that takes neither such
  a parameter nor those glyphs. Found and kept: `Checkbox`, `CellCheckbox` and `Checklist` (an empty
  outlined box against a filled box with a tick, a shape difference), `Chip` (tick and fill when
  on), the three-way filter chip (tick, cross or none), radio and tree leaf (diamond filled or
  hollow), `Segmented` (tick), selected rows, list items, menu items and tiles (accent bar or
  thicker edge beside the fill), `CellStar` (filled against outlined), `ArmButton` (its text and
  running bar), `DependsOn` (greyed with an optional reason; without a reason only the greying
  says it, left as is because the parent switch above it carries the state). Found and fixed:
  `Favorite`, the same filled star in the house colour or a faint grey, now hollow when off.
  Version: proposed 1.1.0 by our rule that a visible change to a preset is at least a minor; the
  owner chose 1.0.1.
- (2026-12-13) Foundation declaration raised from 5.5.0 to 5.6.0 (M-17). 5.6.0 recommends ArsenalUI
  for the plugins, moves the details of the controls from the plugin blueprint to this library
  (see the entry above and `architecture.md`), and fills the shared-library blueprint with what
  1.0.0 measured: the SDK with packaging off, trusted publishing, ten minutes from tag to served
  package. All three match this repository as it is; nothing else to change.
- (2026-12-13) The gallery no longer opens itself when the plugin loads. Owner: it was there on
  every start, even on the title screen before a character was logged in. It had been opened at
  load since the first window shell, as a convenience while developing, never decided. It now
  opens only from `/arsenalgallery`, the launcher icon, the server info bar entry and the
  installer's open button. Rejected: opening it after the first login, because a gallery is looked
  at on purpose and has no reason to appear unasked at any point.
- (2026-12-13) The launcher icon stays off the title screen and the character selection, owner:
  "Ja, ausblenden". New default member `ILauncherAnchor.InGame` (true), checked before anything
  else in the launcher's draw, attached or placed freely; `Hidden` keeps its narrower meaning of
  "covered at the anchored spot". `MinimapAnchor.InGame` is true while the `_NaviMap` addon exists:
  the game creates it at login and removes it at logout, and a minimap the player hid still exists,
  so hiding the minimap does not take the launcher away. Not yet seen in game, so that the addon is
  absent before login is the expectation to confirm there. After a failure it stays true, so the
  icon falls back to its free place as before. Rejected: `MinimapAnchor.Hidden` returning true while
  the minimap is not visible, because it applies only to an attached icon and would also hide the
  launcher from a player who turned the minimap off; `IClientState.IsLoggedIn` passed to the
  anchor, the authoritative signal, because it needs a new constructor overload whose optional
  parameters collide with the existing one on a `null` argument, and the addon already tells the
  same; a check in the main package, which has no way to know without game services. Without an
  anchor the icon still shows from load; the guide says so. Version not set: the owner is
  collecting what the Complete Fishbook migration turns up first; a new public member makes it a
  minor by SemVer.
- (2026-12-13) Complete Fishbook's findings A-1 to A-8 (`Fishing-Completion/docs/upstream/arsenalui.md`),
  owner: "Ja, so umsetzen", as two packages. Choices made while building them:
  - A-4 replaces the unreleased `ILauncherAnchor.InGame` from earlier the same day. The host now
    takes `IClientState` as a property, `ClientState`, rather than a constructor parameter, so the
    existing constructor stays and no overload collides on a `null`; without it nothing changes.
    The login state gates the launcher's draw, the server info entry (the entry keeps what the plugin
    asked for in `Shown` and the host applies "wanted and logged in" once per frame, only on change),
    and `DrawConditions` of `ArsenalWindow` and `ArsenalOverlay`, each with `ShowBeforeLogin`.
    Rejected: reading the minimap's existence (unreleased `InGame`), because it covered only an
    anchored launcher and guessed at a fact Dalamud states; setting `Visible` from the host, which
    is the mix-up Complete Fishbook had to work around.
  - A-5 keeps `Picture` and adds `PictureSource`, asked with `TryGetWrap` every frame: asking is
    what keeps a shared texture alive, and a failed or pending wrap draws the default face, never a
    stale handle. The same warning went onto `Picture` and `GalleryImage.Texture`, which take
    handles too; they were left as they are, since a page draws them only while it is open.
  - A-2 draws the plugin's status inside a group and takes its width from the frame before, because
    the bar's width is needed before the plugin draws; the bar may grow one frame late. Title
    buttons with `ShowWhenCompact` sit before the window options; close and unfold keep their place.
  - A-3 draws an entry with `IsChecked` as a `Switch`, so it carries the switch's tick and cross,
    and a plain one as `MenuItem`.
  - A-6 is an overload with `indent`, not a changed default: indenting only while disabled would
    make the layout jump on every change, which is the fault reported. ImGui reads an indent of 0 as
    its default spacing, so no indent means no call at all.
  - A-7 cuts at the widest prefix that fits with "..." (binary search over `CalcTextSize`, written
    into a stack buffer, nothing allocated per frame) and shows the full text on hover; headers the
    same. Three dots rather than the ellipsis character, which not every font carries.
    `CellWrapped` needs taller rows, so `RowHeight` came with it.
  - A-8 adds `DependencyCheck` rows after the plugins, with the same marks and badges and two new
    catalogue texts ("not met", "checking"), and counts required checks in the panel's result.
  - Not yet seen in game, any of it; the gallery shows each piece (folded bar, window menu, launcher
    picture, logout, checks, narrow table, unindented `DependsOn`).
- (2026-12-13) A-9 from Complete Fishbook, owner: "Ja, so bauen". A toolbar of its own
  (`HasToolbar`/`DrawToolbar`) across the whole window under the title bar, above the rail and the
  content, measured like the header and hidden while folded. Rejected: an option that draws the
  header across the full width, because the header is the page's (search, filters) and the toolbar
  the window's, and a window should be able to have both. Launcher `Anchored` and `Reset()` change
  the state and raise `StateChanged` once, only on a real change; the icon's own menu now goes
  through them and through `Visible`, so there is one way to change the state.
- (2026-12-13) Foundation declaration raised from 5.6.0 to 6.0.0 (M-17), read against this
  repository rule by rule:
  - Resources drawn in later frames (Dalamud profile, crash safety): the library asks for every
    game icon and file texture in the frame it draws it, and `LauncherIcon.PictureSource` does the
    same; `Picture`, `GalleryImage.Texture` and `LauncherIcon.Picture` take handles and say that the
    texture must stay valid. The gallery asks for its picture every frame. Nothing to change.
  - Nothing appears by itself before login, while a window the player opens from the installer may:
    the unreleased A-4 held back every window, which would have left the installer's buttons dead
    before login. Changed: the host notes the installer's open and settings buttons itself, a plugin
    calls `MarkOpenedByPlayer()` from its command, and a window decides when it opens (the first
    `DrawConditions` after a gap) whether the player asked for it within two seconds, and keeps that
    until it closes. Rejected: Dalamud's `OnOpen`, because whether it runs before `DrawConditions` is
    not documented, and a window held back by the condition might never see it; a frame number for
    the request, because a command arrives outside the draw, where ImGui must not be called; so the
    request is a clock reading.
  - File access as expensive: the library reads only its embedded themes and catalogues, once, at
    construction; nothing from disk on the framework thread. Nothing to change.
  - Blueprint section 6, a test for declared keys used nowhere (convention): adopted. It searches
    the quoted key in the library's sources and counts interpolated families such as
    `$"language.{code}"` through their prefix. It found `picker.title` and `editor.title`, which
    nothing drew; removed from both catalogues.
  - Blueprint section 8, one main window and one state reachable from every page: the library offers
    the means (toolbar, compact status, window menu); the gallery shows them.
  - Blueprint section 12, timing the framework update: does not apply, neither the library nor the
    gallery has a framework update.
  - Development builds checked before copying into a running game, and the fixed build in place
    before a restart: taken as practice for the gallery plugin; nothing in the repository to change.
  - C# profile, raising the SDK pin after a machine update: noted; the pin has not moved.
- (2026-12-19) Foundation declaration raised from 6.0.0 to 6.2.0 (M-17), both minor:
  - 6.1.0, M-20 (a public code repository that does not name the foundation): a recommendation for
    a hosted project. ArsenalUI is external (M-12), its documentation lives in this repository and
    names the foundation by design, so M-20 does not apply; nothing changed.
  - 6.2.0, R-24 (a defect is fixed where it lives): every `catch` in the library was read. None
    tolerates a known fault of a dependency: the ones in `GameIcons`, `GameWindows`, `MinimapAnchor`
    and `PluginMessenger` are the Dalamud profile's crash safety around reads of the game's own
    interface and Dalamud's texture lookups, and the JSON ones turn bad input into diagnostics.
    R-24 worked the other way round already: Complete Fishbook's findings A-1 to A-9 were fixed
    here instead of being worked around there, and its stopgaps (suppressing its own save when it
    hid the launcher, the progress in `Title` while folded, renting the launcher texture) go in the
    change that raises it to the release carrying the fixes.
  Noted, not changed: `GameWindows.IsCovered` and the chat sound in `PluginMessenger` give up
  without saying so, where `MinimapAnchor` logs and sets `Problem`. Both are cosmetic (a launcher
  not hidden behind a window, a sound not played), and the crash-safety section asks for the
  feature to stop and say why; a log line on the first failure would close that.
- (2026-12-19) Eorzea Arsenal 2.0's findings for 1.2.0 (its `docs/agents/prompts/arsenalui-1-2-0.md`
  and `arsenalui-gaps-2-0.md`, read only, M-18), owner: all items, no stopping between them. The
  owner's way of working for this release: a branch `release/1.2.0` from `main`, one feature branch
  per group of items merged into it with a merge commit and the release branch pushed after each
  merge; at the end the release branch goes to `main` and the version is cut from there. Pushing the
  release branch was the owner's instruction; the repository is public, so its CI is not a metered
  budget (R-22). Choices made while building:
  - One row height (A1): `ControlHeight` is the larger of `field.height` and `button.height`, and
    ImGui's frame padding is pushed so a stock field is as tall; every ArsenalUI control calls
    `AlignTextToFramePadding` before its item, so text after it on the line centres. Text before a
    control cannot be moved after it is drawn, hence `RowText`. A badge or a value after a taller
    item centres on that item (`CentreOnLine`, from the last item's rectangle). Rejected: a row
    scope that measures and redraws, because ImGui draws in order and a second pass would double
    every item.
  - Spacing (A2): a three-step scale as tokens; the item spacing is the middle step, headings and
    sections add the section step unless they open their window or card.
  - Hand cursor (A3): one helper, `Clickable`, in place of every `InvisibleButton` whose click is
    used; table rows and plain list rows that only select keep the arrow, since their click is not
    an action. A list row that acts says so with `ListEntry.Opens` and the chevron.
  - Font size (A5): sizes derived in `Core.Typography.TypeSizes` and tested; the body is a font
    handle of its own only when its size or face differs from Dalamud's.
  - Readable lines (A7): about forty font sizes, roughly eighty characters.
  - Palette veil (B14): drawn from inside the palette popup in four bands around it, each clipped
    to the window's shape, because the window's own draw list lies under its child panels and the
    foreground list over the palette.
  - Tooltips and menus (C18, C19): a frame drawn at the size ImGui fitted last frame; ImGui hides an
    auto-sized popup on its first frame, so the frame is never seen at a wrong size. Submenus close
    from inside, the only way ImGui allows, and a choice in one closes the chain. Rejected: ImGui's
    own `BeginMenu`, whose rows cannot take the theme's height and accent bar.
  - Settings search (C23): ArsenalUI's own components outside a row or a block leave themselves out
    while searching, only in the window the search runs in; a card is left out when none of its
    rows matched the frame before; a section stays open so its rows can match, without its heading.
    A plugin's own ImGui drawing is guarded with `IsSearchingSettings`.
  - Log view (C24): wrapping with heights measured again only when the log or the width changes;
    selection by line in the buffer, cleared when a full buffer moves its lines.
  - Carousel (D11): stopping at the ends is the new default, as the finding asked; a carousel that
    turns by itself still goes round.
  - Unused texts: a second test checks that every text `LibraryText` reads is used outside it; it
    found `launcher.free` and `launcher.hidden`, removed, and `gear.empty`, now used by the gear
    slots' tooltips.
  Not seen in game; the gallery's page "New in 1.2" shows every piece.
- (2026-12-19) The confirm dialog as a window of its own, found in game by the owner: the first
  build set the focus on the veil and the dialog every frame, which in ImGui clears the item being
  pressed, so neither the dialog's buttons nor any other ImGui window, other plugins' included,
  took a click; only the game's chat still worked (`/arsenalgallery` closed the window and ended
  it). Now the focus is set only on the frame the dialog opens, the veil does not come to the front
  when clicked after that, and a dialog whose window was not drawn in the frame before (closed by
  the launcher or a command) counts as cancelled. Rule kept from this: nothing in the library
  sets the focus every frame.
- (2026-12-20) One frame for everything that floats over a window, owner's choice of three
  ("Klammer-Karte"): a soft shadow, the surface in the theme's shape, the two cut corners traced in
  the accent (brackets at the same corners for round and square themes), and a small pointer to the
  element where the panel belongs to one (click popovers, the notification list, the tour's card).
  Tooltips, popovers, menus, the confirm dialog, the palette, the notification list and the tour's
  card use it. Rejected: a translucent "glass" panel, which reads poorly over a busy game scene, and
  a speech bubble with a pointer everywhere, which does not fit tooltips that follow the pointer.
  A hover popover has no pointer: it overlaps its element by a pixel so the pointer never crosses
  a gap on its way in.
- (2026-12-20) 1.3.0, owner: the addendum of Eorzea Arsenal and Complete Fishbook's A-10 together,
  as a minor because three of the four bring new API (`guide/upgrading.md`); a 1.2.1 could have held
  only the disconnect button and `Page = -1`.
  - WhatsNew: an overload that folds the older notes rather than a changed default, so a plugin
    showing all cards keeps that until it asks for folding. An unseen version always stands open.
  - Rail: `Page = -1` was already drawable; what it needed was the scroll not to jump, and the
    documentation that it is supported. An action entry is a `NavItem` with `Action`, so the rail's
    order, groups and counts stay one list.
  - Disconnect: the arm-to-confirm button in the danger kind; it already asked a second click, it
    looked like a link.
  - Where an item lies (A-10): `ItemLocation` with the bag, the slot as the game counts it, row and
    column, and the bag at 44 pixels a slot. The 1.1.0 grid was tiny in a tooltip because it shrank
    to the tooltip's own width; it now keeps its size there. Counts are clipped to their slot, the
    marked slot has a thick accent frame and a glow. Missing icons in the owner's screenshot are not
    a fault of the grid: without `ui.Textures` the library has no texture service and draws the
    empty frame; the report asks the plugin to check that. Rejected for now: marking the slot in the
    game's own inventory window, because it means reading the node trees of the normal, large and
    expanded inventory layouts, each with its own addon; it would belong in `ArsenalUI.GameUi` and
    waits for a plugin that needs more than the tooltip.
- (2026-12-20) `Inventory` in 1.3.0, owner: the game's inventory as a component, one, two or all
  bags as the game's settings offer, usable in a window and smaller in a dialog, with a menu per
  item so a plugin can build an inventory of its own. Three sizes rather than a free pixel size, so
  plugins look alike; the view (layout and bag) is a small object the plugin may save, as the
  window state is. In a tooltip the bags stand two to a row and never shrink. Rejected for now: a
  reader in `ArsenalUI.GameUi` that fills the bags from the game, because item names and icons come
  from the game's data sheets (Lumina), which GameUi deliberately does not reference; the plugin
  reads its inventory and hands the bags in, as it does for every other component.
- (2026-12-20) The inventory looks like the game's, owner after seeing the first version: the
  layouts, tabs, slot tiles, key items and crystal table follow the game so a player finds an item
  where the game shows it; the theme gives only the colours. Crystals are a list of eighteen slots
  in the game's order (fire, ice, wind, earth, lightning, water; shard, crystal, cluster), not a
  type of their own, so the plugin fills them as it fills the bags. Rejected: one free-size grid
  per bag in rows, which read as a spreadsheet and not as the inventory the player knows.
- (2026-12-20) Popovers are placed by the size they had the frame before: below the element if
  they fit, otherwise above if there is more room there, and never larger than that room, so
  ImGui scrolls them. Rejected: the fixed limit of 420 by 480 pixels, which cut a two-bag inventory
  off and left nothing to scroll.
- (2026-12-20) Single-line text wraps at the content edge, owner: a caption ran past its card.
  Done once in the shared line drawing, so every caption, label and heading does it rather than
  each call site measuring. The popover's scrollbar is drawn again over its frame, because ImGui
  draws it when the window begins and the frame painted afterwards hides it; rejected: a child
  window inside the popover, which would need a fixed height and lose the popover's own sizing.
- (2026-12-20) Key items and crystals on one raster, owner: the few rows of key items looked lost
  beside the crystal table, and a table at full slot size looked too heavy. The key items are
  filled with empty rows to a bag's height, as the game's own key item page is a full page, and
  the crystal table keeps the slot rows with icons and counts at about three quarters of a slot.
- (2026-12-20) Eorzea Arsenal's second review (`arsenalui-1-3-0.md`, items 4 to 32) all in 1.3.0,
  owner: "alle Gruppen komplett", in six groups on their own branches. The choices:
  - Centre line: short inline items (job badge, stage track, status dot, time) claim a line as
    high as a control and centre on it, so they share a button's centre whichever comes first;
    text and state lines centre on a taller item before them. Rejected: centring only on the item
    before, which leaves a badge high when the button comes after it.
  - Table content cells are centred by the height they had last frame, as other measured layouts
    are; rejected: a channel split, which cards already use and ImGui does not nest.
  - A child row measures its width at the parent's column, so the indent moves only the name.
  - Counts: numbers and words are split into runs, numbers in the figure face, the rest in the
    current face, for every value slot (list values, progress values, key values), so a plugin's
    existing "1 von 3" reads right without a change; `Value(have, need)` writes it in the language.
  - `FlowBlock`'s width is now that of its controls and defaults to the label's width; the block
    takes its content's width from last frame. The old default of 200 pixels was the guess the
    plugin complained about.
  - `ArsenalWindow.FitToContent` with limits beside the older `FitHeightToContent`, which stays
    for compact views; the width stays the window's, since controls fill whatever width they get
    and so give no natural width to measure.
  - The calendar's panel is sized by last frame for the same reason as table cells.
  - One fold look: the section's chevron everywhere, counts as a badge right after the title.
  - The list row's right side stays within a readable line of the text (40 em), for every row,
    so values still line up in a column.
  - `ArmButton` was as wide as "Zum Bestätigen erneut klicken": it now asks "Sicher?" in the width
    of its label, with the full hint as tooltip. This was the heavy "Leeren" of the log.
  - Two new states, `Owned` (a box) and `Best` (a dash), appended to `BadgeState` so existing
    values keep their numbers; all state glyphs now come from one function.
  - Picker text size: ImGui keeps the text scale per window and every popup is a window; all
    popups, tooltips, menus and dialogs now set it when they begin.
  - `GearCompare` keeps its old overload interactive (it returns the clicked slot, so a caller may
    use it); the new options overload is quiet unless `OnClick` is given. Both leave out an empty
    off-hand row.
  - Phase times: the plan is converted once to pull times, cached weakly by the plugin's mechanics
    list, and the axis shows times from each phase's start. A phase without a start follows the
    one before by its `Length`, or by its last entry and ten seconds. Rejected: one timeline per
    phase in the library, which is what the plugin does today and what it asked to stop.
  - `BeginCompanion` is a window of its own with the floating frame, placed by the plugin every
    frame and kept on the screen, not taking the pointer unless asked, so the game's tooltip under
    it stays. Rejected: reusing `ArsenalOverlay`, which is for windows the player drags and locks.
  - Process: the gallery sections for groups B and C did not land with their merges (a text edit
    that silently matched nothing on CRLF files); added with group D. Every gallery edit is now
    checked by counting what it inserted.
- (2026-12-20) Before a release is published, its state is packed as a prerelease
  (`<version>-preview.N`) into the local folder feed `..\local-feed` and tried in the plugins; owner
  decision, asked for by Eorzea Arsenal. A new preview number for every pack, never reused (NuGet
  caches by version). Rationale: the plugins can only test what they can restore, and publishing
  versions to find out wastes version numbers on nuget.org, which cannot be deleted, only unlisted.
  Rejected: publishing previews to nuget.org (public, permanent, and noise for other users);
  referencing ArsenalUI by project path from the plugins (changes the plugins' build and does not
  test the package as shipped: its contents, licence files and dependencies).
- (2026-12-20) Eorzea Arsenal's findings from 1.3.0-preview.1 (items 35 to 43), answered on
  `release/1.3.0`:
  - Tooltips: the timeline shows one tooltip per frame, and a second themed tooltip in a frame
    does not draw its frame again. Cause found: ImGui appends a second `BeginTooltip` of a frame to
    the same window. Rejected: `BeginTooltipEx` with override, internal API for a case the
    library can avoid.
  - Wrapping: the library wraps text itself (spaces, after hyphens, one long word cut with "...",
    separators dropped at a break) for every component that wraps in the draw list. Tooltips and
    callouts keep ImGui's wrapping for now: prose in a wide frame, where the fault does not show.
  - Row hover inside a card: a step lighter than the card (lerp towards the text colour), so it
    works in light and dark themes without a new token. Rejected: a new token, which would need a
    derived default in every theme (UI-07) for a colour derivable from two existing ones.
  - Flow blocks keep their width by their place in the flow (window, line, index), with an
    optional id; a combo or picker in a block without a width measures its widest entry, cached by
    list and text size. Rejected: keying by label (the fault) and by an id scope the plugin opens.
  - Table: `Fit` and `Width` per column, fitted widths measured from last frame's cells; drag
    handles only between weighted columns.
  - Several lines beside an icon: an explicit `Beside()` block. Rejected: guessing the end of a
    group the plugin opens, which ImGui does not expose.
  - Companion: the window name carries the plugin's internal name; the whole window clamped at
    last frame's size; `outerWidth`.
- (2026-12-20) Complete Fishbook's A-11: `ItemLocation` in the player's inventory layout, a
  collectable mark, dimming in percent. The plugin passes the layout; rejected: reading the
  game's inventory size setting in the library, which would give `ArsenalUI` a game service it has
  nowhere else (game access lives in `ArsenalUI.GameUi`), for a value the plugin reads in one line
  next to the bags it reads anyway. Marks limited to high quality and collectable: the others the
  game draws do not help to tell one stack from another. Dimming scales the look between lit and
  today's dimmed values, so the default of 75 percent changes nothing.
- (2026-12-20) Eorzea Arsenal's item 44 and Complete Fishbook's A-12, for preview 3. Legend
  entries come from the states themselves: the state line's, the gear tile's and the stage track's
  marks were moved into shared methods (`StateMark`, `StateDisc`, `StageMark`) that the components
  and the legend both call. Rejected: more fixed `LegendSymbol` values, which only move the problem
  to the next state. The fixed symbols stay for compatibility; those a state or stage also has draw
  through its code. `InventoryLayout.All` is row by row, as the owner compared in the game; the
  columns-first order came from the earlier documentation, not from the game.
- (2026-12-20) Ctrl+K no longer opens the command palette (owner decision): in the game the key
  opens the game's own command window, so the binding never worked there. The search button in the
  title bar and `OpenPalette()` stay; the commands' own shortcuts and the ? list stay. Rejected:
  another key combination, which would compete with the game's key bindings the same way.
- (2026-12-20) Eorzea Arsenal's walk-through of preview 3 (items 45 to 56), packed as preview 5
  (preview 4 was already used for the Ctrl+K removal; numbers are never reused). Choices: equal
  button widths as a `SameWidth` block measured last frame (rejected: a width parameter, which
  brings back guessed numbers per language); `StageTrack` steps in the operator's order, collapsing
  only with `Collapse`, the expanded state kept per track for the session; table rows grow from
  last frame's content height, cells clipped, buttons wrap only inside a content cell (rejected:
  wrapping every button after `SameLine` everywhere, which would move toolbars); settings search
  headings tracked like cards, by their order in the frame; menus sized to their longest entry.
  Found on the way: `Table` never popped its id scope.
- (2026-12-20) Table rows take their click after their cells: the row's invisible button is
  submitted at the start of the next row (or the table's end) instead of before the cells, so a
  control in a cell wins the press, and `Row()` reports a row click one frame later. Rejected:
  ImGui's overlap flag, which in the ImGui of Dalamud's bindings exists only as the internal
  `AllowItemOverlap` button flag and the old `SetItemAllowOverlap`, which did not stop the row from
  taking the press.
- (2026-12-20) `Beside` keeps its height by its order in the window (under the id stack) or an id
  the plugin gives, and moves its content inside a group that starts at the line's top. Rejected:
  keying by position, which made a page of blocks never settle (Eorzea Arsenal's item 58).
- (2026-12-20) For preview 8: the content area's sideways scrollbar follows last frame's overflow
  (more than a scrollbar's width), rather than chasing every component that might draw a few pixels
  past the view; a button wider than its table cell turns to its icon or a cut label rather than
  being clipped; the launcher menu's header is `LauncherIcon.Title` (manifest name by default),
  leaving `Tooltip` free for several lines. Item 59's tiny item width was guarded, not traced: it
  could not be reproduced outside the plugin.
- (2026-12-20) Pages that throw (Eorzea Arsenal's 63): the library catches the exception around
  `DrawContent`, closes its own scopes and then ImGui's open windows and stacks down to the content
  area with ImGui's own `ErrorCheckEndWindowRecover`, and shows an error page for that page until it
  is tried again. Rejected: letting Dalamud's error panel replace the window (the rail and the other
  pages are lost), and catching around the whole window (the library could not tell what to close).
  Companion windows and overlays are not wrapped: their content is the plugin's code between begin
  and end. `ShowTitleText` added for the gallery at the owner's wish, saved in `WindowState`.
- (2026-12-20) Game crash with preview 9 (owner): switching the gallery's title text off ended the
  game. Cause: `Styled` drew the empty title from an empty `stackalloc` buffer, a span without a
  pointer, which Dalamud's (Hexa-generated) bindings pass to ImGui as NULL; ImGui's `AddText` and
  `CalcTextSize` then call `strlen(NULL)`. Empty cells from `string.Empty` never crashed because
  their span has a pointer. Decided: every text call goes through `SafeText`, which passes an empty
  text as `string.Empty` or draws nothing (566 calls changed), with a test that fails the build on
  a direct call (UI-08). Rejected: try/catch around drawing as the protection: an access violation
  in native code ends the process before any .NET handler runs; the error page (item 63) covers
  managed exceptions only.
- (2026-12-20) The owner saw lines shake by a few pixels and the narrow demos look misplaced
  (preview 10). Causes: the sideways scrollbar of item 61 switched on and off each frame (its height
  changes the view, the page jumped), and a table under an indent took the full item width and ran
  past its card, which made the overflow in the first place. Fixed with a margin each way for the
  scrollbar, tables bounded by the room they have, and `Beside` on whole pixels. The gallery's
  narrow-column demos now stand in a real narrow table column with the explanation beside them,
  instead of an indented strip at the right edge that read as a layout fault.
- (2026-12-24) Limits belong to the window they were opened in (Eorzea Arsenal's 78): card, cell and
  setting row are ignored in any other window, and a tooltip or flow block opens a room of its own
  (`Room.cs`). Rejected: clearing the limits when a tooltip begins, which has to be repeated for
  every kind of window and restored on every way out.
- (2026-12-24) A short item first on a line takes the height of what followed it last frame (70).
  Rejected: always a control-high line, which makes lists of labels looser.
- (2026-12-24) A flow block is measured in the flow's whole width (71). Rejected: forgetting the kept
  width when the window changes, which still depends on what was shown before.
- (2026-12-24) Disabled look through a second, faded `ThemeStyle` chosen by ImGui's own disabled flag
  (80), so no component needs a parameter. Rejected: ImGui's style alpha, which the library's draw
  lists do not go through.
- (2026-12-24) Changes to drawing are checked outside the game first, with the real cimgui and Dalamud
  replaced, before and after. The program lives outside the repository; it shows layout, not the
  game's own behaviour, so the owner's look in game stays the last check.
- (2026-12-24) ImGui's current window is only read, through `CurrentWindow` (Eorzea Arsenal's 82):
  `GetCurrentWindow` marks a window as written to, and outside of every window that shows ImGui's
  "Debug" window. A test guards it. Rejected: only closing the line in `EndCompanion`, which leaves
  every other call a frame scope outside of a window can reach.
- (2026-12-24) What the settings search leaves out undoes a `SameLine` before it by putting ImGui's
  line back as it was after the item before (85). Rejected: `ImGui.NewLine`, which counts the gap
  into the content's width and adds a line's distance; keeping every component after a heading,
  which would leave captions and badges of settings that are not shown.
- (2026-12-24) After a page error the stacks go back to levels noted right before the page (86), not
  to ImGui's own note at the start of the child window, which includes the style variable and the
  colour pushed only for beginning it. Rejected: popping these before the child begins, which
  repairs this one case and still leaves fonts, widths and wrapping.
- (2026-12-24) Every scope notes its window when it opens and ends what is still open inside it
  before it pops (`ScopeMark`), because a `using` closes scopes during an exception, before the
  error page can recover, and popping in the wrong window reads past an empty stack in native code.
  Rejected: recovery in the error page alone, which comes too late.
