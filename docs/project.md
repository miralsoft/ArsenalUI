# Project: ArsenalUI

Purpose: the identity card of the project. Who it is, what it is, which rules apply to it.

## Identity

- **Name:** ArsenalUI
- **Slug:** arsenalui
- **Owner:** Sanaka
- **Summary:** A themeable ImGui design system for Dalamud plugins: design tokens, preset
  themes, a window shell, building blocks, effects, and a theme picker and editor that a plugin
  can embed. A library consumed as a NuGet package, never a standalone plugin.
- **Kind:** external (M-12). Documentation lives in this repository under `docs/`; the
  entrypoint is `CLAUDE.md` at the root.
- **Committer identity:** `Sanaka` (private project, R-03, R-19).

## Declared languages, frameworks, and active profiles

- C# (`rules/languages/csharp.md`)
- Dalamud (`rules/frameworks/dalamud.md`)
- PowerShell 5.1 for `build.ps1` and release helpers: `rules/languages/powershell.md`
- The HTML files under `art/mockups/` are design sketches rendered to pictures, not shipped
  product code; see decisions.md.

Blueprint: `blueprints/dalamud-shared-library.md` (from foundation 5.5.0), which names the sections
of `blueprints/dalamud-plugin.md` that apply to a library. Deviations are in decisions.md.

Nothing generated is committed except the guide's token reference, which is produced by
`tools/ArsenalUI.DocGen` (C-16; invocation to be recorded with the tool).

## Targeted foundation version

5.5.0

## Code repositories

- `ArsenalUI` (this repository, public on GitHub once approved): the library, its gallery plugin,
  tests, tools, and the developer guide.

## Hosting and deploy summary

No server. Releases are NuGet packages on nuget.org, built and pushed by the release workflow on a
version tag. Consuming plugins pin an exact version.

## High-level architecture summary

A pure core (tokens, theme documents, resolution, colour maths, geometry, motion, localisation)
under tests, and a thin ImGui layer that draws every component through one shape painter from a
resolved theme. Themes are data, inherit from each other, and are chosen by the consuming plugin.
Full detail in `architecture.md`.
