# Open points: ArsenalUI

Purpose: open questions and unresolved items, grouped per component. Distinct from `todos.md`
(planned work): these are things still to be decided or clarified.

## Owner decisions

- Choice of the OFL font faces per role (body, display, numeric); to be shown as a design round.

(Licence, launcher icon, title bar and gallery publication were answered on 2026-12-13, see
decisions.md.)

## Technical, to verify before building

- How a class library that references Dalamud is best built: `Dalamud.NET.Sdk` with packaging
  switched off, or a plain SDK project referencing the Dalamud assemblies from the local
  installation with `Private=false`. To be settled by building both, not by reading.
- Embedding font files in the assembly and loading them through `IFontAtlas.NewDelegateFontHandle`:
  memory cost per plugin, measured.
- Whether `Dalamud.Bindings.ImGui` exposes everything the shape painter needs (convex polygon fill,
  path arcs, four-corner gradient, clip rects); to be read off the installed binding by reflection.
- How the own title bar re-offers Dalamud's title-bar buttons and its pin, opacity and
  click-through menu; to be read off the installed `Window` class before the shell is built.

## Foundation (to be raised in the foundation repository, not changed from here, M-18)

Handed over as `prompts/foundation-shared-library.md` (shared-library section and the LGPL note).
The first point below waits until ArsenalUI is finished, by owner decision.

- `blueprints/dalamud-plugin.md` section 9 says the shared library "arrives with the second plugin"
  and that its version will be recorded in the blueprint. ArsenalUI now exists: the blueprint
  should name it, record the pinned version, and point plugins at it for the shared controls.
- The blueprint and the Dalamud profile are written for plugins. A shared library has no manifest,
  icon, commands or index entry, publishes to NuGet, and needs its own release chain. A short
  section or a separate blueprint for "Dalamud shared library" would avoid every library repeating
  the deviation list in decisions.md.
- The licence proposal (AGPL-3.0-or-later) is stated for plugins; a note that a library may take
  LGPL so plugins under other licences can consume it would save the next library the discussion.

## Release and versioning

- How the package version shows the Dalamud API level it is built against (for example a major
  per API level, or the API level in the package metadata and README). To be settled with the
  foundation's shared-library blueprint, which is raising the same question.
- nuget.org trusted publishing (OIDC from GitHub Actions) instead of a stored API key: to be
  confirmed on nuget.org's documentation before release.yml is written.
