# To-dos: ArsenalUI

Purpose: the project to-do list. Checkable items, grouped per code component where applicable.
Phases and their gates are in `architecture.md`, "Build phases and their gates".

## Design

- [x] Round 1: three directions (rejected as base)
- [x] Round 2: Arsenal DNA and four presets
- [x] Round 3: component sheet, theme picker and editor, shape proof
- [ ] Font faces per role (OFL), shown as a design round
- [ ] Theme "Arsenal" (last)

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
- [ ] Owner: load the gallery in game, look at both presets and the round shape
- [ ] Owner: frame cost from the gallery figure and Dalamud's plugin statistics
- [ ] Owner: two plugins on two ArsenalUI versions in one session (foundation waits on it)
- [ ] Fonts per role, after the font-faces round

## Later phases

- [ ] Phases 3 to 8 as listed in architecture.md
- [ ] Migration guide for Complete Fishbook (pilot runs in its own repository)

## Release

- [ ] Three texts per release (CHANGELOG, release notes in the GitHub release and
      `PackageReleaseNotes`, package description); inspect the published `.nupkg` (D-07, D-03).
- [ ] Confirm nuget.org trusted publishing before release.yml is written.
- [x] README: what LGPL asks of a consuming plugin, the API level table.
