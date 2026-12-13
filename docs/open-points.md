# Open points: ArsenalUI

Purpose: open questions and unresolved items, grouped per component. Distinct from `todos.md`
(planned work): these are things still to be decided or clarified.

## Owner decisions

- Font faces: decided in round 4 (2026-12-13); the owner judges them in game and may swap pairings.

(Licence, launcher icon, title bar and gallery publication were answered on 2026-12-13, see
decisions.md.)

## Technical, to verify before building

- Two plugins loading two versions of the library in one game session, measured. The foundation's
  "Shared libraries" section of the Dalamud profile is `unverified` until this is done.
- Embedding font files in the assembly and loading them through `IFontAtlas.NewDelegateFontHandle`:
  memory cost per plugin, measured in game (not yet). Whether variable faces (Inter, Oxanium,
  Cinzel, JetBrains Mono) render their default instance as expected in Dalamud's atlas: to be seen
  in the gallery's Type card.
- How the own title bar re-offers Dalamud's title-bar buttons and its pin, opacity and
  click-through menu; to be read off the installed `Window` class before the shell is built.

## Foundation (to be raised in the foundation repository, not changed from here, M-18)

- `blueprints/dalamud-plugin.md` section 9 says the shared library "arrives with the second plugin"
  and that its version will be recorded in the blueprint. Once ArsenalUI is finished (owner
  decision), the blueprint should name it, record the pinned version, and point plugins at it for
  the shared controls.
- Answers for the foundation (blueprint sections 3 and 6, open point of 2026-12-13): the reference
  construction is settled (the Dalamud SDK with packaging off, both built and packed), and nuget.org
  trusted publishing is confirmed (GitHub OIDC through `NuGet/login`, used by `release.yml`). Still
  to come: the two-version measurement above, and the release chain after the first publish.

(The shared-library blueprint, the "Shared libraries" profile section and the LGPL proposal arrived
with foundation 5.5.0. Settled since: the binding offers what the shape painter needs, read off
`Dalamud.Bindings.ImGui` 15.0.4 by reflection on 2026-12-13: convex polygon fill and closed
polylines over a `ref Vector2`, path arcs, four-corner gradient rectangles, clip rects, and text
from a `ReadOnlySpan<char>` without a managed string.)

## Release and versioning

- The nuget.org validation and indexing delay, measured at the first release (D-02, docs/release.md).

(Trusted publishing was confirmed on 2026-12-13 against Microsoft's documentation: GitHub OIDC through
`NuGet/login`, a one-hour key, a policy per repository and workflow. `release.yml` uses it.)
