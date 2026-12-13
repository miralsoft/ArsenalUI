# Status: ArsenalUI

Purpose: the current state of the project. The shared handover channel between sessions and
between different AIs. Update this at the end of every working session (M-08, R-02).

## Overall

Architecture approved on 2026-12-13. Foundation 5.5.0 declared; the project follows
`blueprints/dalamud-shared-library.md`. Phase 1 done; phase 2 built and committed locally, but
**not yet seen running in the game**. Nothing pushed (R-22: ask first). No GitHub repository exists
yet, so CI has never run.

## Design

- **Done:** rounds 1 to 3 in art/mockups/ (round 1 rejected; round 2 Arsenal DNA and four presets;
  round 3 component sheet, picker, editor, shape proof).
- **Next:** font faces round (OFL, per role); later the owner theme "Arsenal".

## Core (src/ArsenalUI.Core)

- **Done:** colour maths, token schema v1, theme documents, registry, composer, resolver with
  contrast guards, shape geometry (now also written into a caller's buffer without allocating),
  easing and glint, presets Schmiede (`forge`) and Ätherit (`aetherite`) as embedded JSON,
  `ThemeStyle`. 113 tests; both presets pass every contrast target.

## ImGui layer (src/ArsenalUI) and gallery (src/ArsenalUI.Gallery)

- **Done (compiled, packed, not run in game):** host object `ArsenalUi`, frame scope `ArFrame` with
  the native style mapping, shape painter, components Button, Switch, Chip, Badge, Card, Heading;
  the gallery plugin with theme switch, round-shape override, stock widgets and a cost figure.
- **Reference construction decided** by building both candidates: Dalamud SDK with packaging off
  (decisions.md). The package holds only ArsenalUI.dll, ArsenalUI.Core.dll, their XML docs, README
  and licence texts, and declares no dependency; CI checks that on the built package.
- **Not done in phase 2, and why:** fonts wait for the font-faces round (owner decision), so every
  role uses Dalamud's default font for now. Hover transitions and the glint are phase 4.
- **Phase 2 gate still open:** (1) load the gallery as a dev plugin and look at both presets and
  the round shape; (2) read the cost figure and Dalamud's plugin statistics; (3) two plugins on two
  library versions in one session (the foundation waits on this measurement). All three need the
  game, so they need the owner.

## Checks run locally on 2026-12-13

`build.ps1` on Windows PowerShell 5.1: restore locked, build Release with warnings as errors (0
warnings), 113 tests passed, `dotnet format whitespace --verify-no-changes` clean. PSScriptAnalyzer
1.25.0 clean on all five PowerShell files, Pester 6.2.0: 5 tests passed. The package check from
ci.yml run locally: passed. `dotnet list package --vulnerable --include-transitive`: no finding.

## Foundation

- 5.5.0 brought the shared-library blueprint the prompt asked for. Still to report back once known:
  the two-version measurement and nuget.org trusted publishing (open-points.md). Naming ArsenalUI
  in the plugin blueprint waits until ArsenalUI is finished (owner decision).
