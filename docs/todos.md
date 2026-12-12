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

## Later phases

- [ ] Phases 2 to 8 as listed in architecture.md
- [ ] Migration guide for Complete Fishbook (pilot runs in its own repository)

## From the foundation review (2026-12-13)

- [ ] Phase 2: measure that two plugins load two different ArsenalUI versions side by side.
- [ ] Release: three texts per release (CHANGELOG, release notes in the GitHub release and
      `PackageReleaseNotes`, package description); inspect the published `.nupkg` (D-07, D-03).
- [ ] README: what LGPL asks of a consuming plugin.
