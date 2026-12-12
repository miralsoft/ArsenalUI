# Status: ArsenalUI

Purpose: the current state of the project. The shared handover channel between sessions and
between different AIs. Update this at the end of every working session (M-08, R-02).

## Overall

Architecture approved on 2026-12-13. Phase 1 (skeleton and Core) is done and committed locally;
nothing pushed (R-22: ask first). No GitHub repository exists yet.

## Design

- **Done:** rounds 1 to 3 in art/mockups/ (round 1 rejected; round 2 Arsenal DNA and four presets;
  round 3 component sheet, picker, editor, shape proof).
- **Next:** font faces round (OFL, per role); later the owner theme "Arsenal".

## Core (src/ArsenalUI.Core)

- **Done:** colour maths, token schema v1 (base theme passes every contrast target, tested), theme
  documents, registry, composer, resolver with contrast guards, shape geometry, easing and glint.
  103 tests. Gates run locally with `build.ps1`: build with warnings as errors (0 warnings), tests
  (103 passed), `dotnet format whitespace --verify-no-changes` (clean); `dotnet list package
  --vulnerable --include-transitive` reported no known vulnerable packages. CI has not run yet,
  because nothing is pushed.
- **Found by the tests and fixed:** a reference cycle produced transparent black instead of the
  default (cycles are now removed before evaluation, including cycles through schema defaults); an
  inset cut lost its parallel edge when the corner was clamped (corners are now fitted per side,
  as CSS does with radii).
- **Next:** phase 2: decide by building how a library references Dalamud (open-points.md), the
  ImGui layer (host object, shape painter, native style mapping, fonts), first components, gallery.

## Foundation

- Prompt for a shared-library blueprint handed to the owner (prompts/foundation-shared-library.md).
  The foundation session's review raised points that also change this project; they are taken into
  architecture.md (lifecycle, UI-01 rationale, API-level coupling, three release texts, trusted
  publishing, LGPL obligations, `.nupkg` inspection) and listed in todos.md and open-points.md.
