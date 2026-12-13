# To-dos: ArsenalUI

Purpose: the project to-do list. Checkable items, grouped per code component where applicable.
Phases and their gates are in `architecture.md`, "Build phases and their gates".

## Design

- [x] Round 1: three directions (rejected as base)
- [x] Round 2: Arsenal DNA and four presets
- [x] Round 3: component sheet, theme picker and editor, shape proof
- [x] Font faces per role (OFL), shown as a design round (round 4), built with the editor picker
- [x] Theme "Arsenal" (last): first draft; tuning with the owner open

## Approval

- [x] Owner approves architecture.md (R-01)
- [x] Owner answers the owner decisions in open-points.md

## Phase 1: skeleton and Core

- [x] git init, enforcement hooks, `.miralsoft-enforcement` for Sanaka
- [x] Build files: global.json, NuGet.config, Directory.Build.props, .editorconfig, build.ps1, CI
- [x] Core: token model, theme document, resolver, colour maths, contrast guards, geometry, tests

## Phase 2: ImGui layer and gallery

- [x] PowerShell profile adopted for build.ps1 (POWERSHELL_TARGET, analyzer, Pester)
- [x] Reference construction decided by building both candidates
- [x] Host object, frame scope, native style mapping, shape painter
- [x] Button, Switch, Chip, Badge, Card, Heading; presets Schmiede and Ätherit as data
- [x] Gallery plugin; one package with both assemblies, checked in CI
- [x] Owner: load the gallery in game, look at both presets and the round shape
- [x] Owner: frame cost from the gallery figure (90 to 108 µs); Dalamud's statistics still to read
- [x] Owner: two plugins on two ArsenalUI versions in one session (passed 2026-12-13)
- [x] Fonts per role, after the font-faces round

## Phase 3: window shell and remaining components (in the gallery, owner reviews)

- [x] More air and type roles; ArsenalWindow with own title bar, rail, status bar
- [x] TextField, SearchField, Combo, Slider
- [ ] Owner review in game of the second batch; tune from the feedback
- [x] Owner review in game of the shell (modern, right way)
- [x] Compact mode with fold animation
- [x] SegmentedControl, Tabs, Steps, ProgressMeter, ProgressRing, NumberField, KeyValue, EmptyState,
      Tooltip, HelpMarker, ConfirmDialog, toasts
- [x] Click-through with a way back
- [x] Table
- [x] FilterChips row, ContextColumn
- [x] Window state (compact, size, context column) kept across reloads

## Later phases

- [x] Phase 4: effects with reduced motion
- [x] Phase 5: four presets, ThemePicker, ThemeEditor
- [x] Phase 6: guide, DocGen, release chain for 0.1.0 (prepared, not published)
- [x] Phase 7: migration guide for Complete Fishbook, handover prompt
- [x] Phase 8: owner theme Arsenal, first draft
- [ ] Owner: tune Arsenal in the gallery
- [x] Migration guide for Complete Fishbook (pilot runs in its own repository)

## Release

- [x] Three texts per release (CHANGELOG, release notes in the GitHub release and
      `PackageReleaseNotes`, package description); inspect the published `.nupkg` (D-07, D-03).
- [x] Confirm nuget.org trusted publishing before release.yml is written.
- [x] README: what LGPL asks of a consuming plugin, the API level table.

## Element set beyond contract v1 (owner, 2026-12-13: "alle Elemente einbauen")

- [x] Foldable rail, field errors, header region, column resizing
- [x] Inputs: checkbox, radio, range, tags, autocomplete, colour, text area, hotkey, Eorzea time
- [x] Layout and navigation: section, grid, split, divider, breadcrumbs, pagination, menus, palette
- [x] Display: game icon, list row, stat tile, charts, gauge, timeline, countdown, heat map,
      skeleton, spinner, callout
- [x] Overlays: popover, drawer, toast actions, notification history, tour
- [x] Filters with icons: job picker, three-way chips, multi-select, active filters
- [x] Beastmaster; display with icons (jobs, items, tiles, stacks)
- [x] FFXIV pieces, modern controls, visuals (owner: "bau alles in dieser Reihenfolge")
- [x] Game HUD and content pieces (owner: "bau alles in dieser Reihenfolge")
- [x] Gathering and crafting pieces (owner: "bau alles in dieser Reihenfolge")
- [x] Tools pieces (owner: "bau alles in dieser Reihenfolge")
- [x] Workshop pieces and the overlay window (owner: "Füge einfach alle noch hinzu")
- [x] Plugin kit from the survey of the four plugins (owner: "Ja, alles bauen")
- [x] Everyday pieces from the second look at the plugins (owner: "Ja, alle bauen")
- [x] Publish 1.0.0 (repository, nuget.org policy, tag; inspected from nuget.org)
- [ ] Optional: narrow the nuget.org policy to "Push only new package versions" now that both packages exist
- [ ] Owner: look at the new gallery pages in game (Game HUD, Content, Crafting, Tools, Workshop, Plugin kit, Everyday, both overlays, the fitted window)
- [ ] Move the four plugins onto ArsenalUI once it is released (their switches, help markers, release notes, minimap buttons and DTR entries are now in the library)
