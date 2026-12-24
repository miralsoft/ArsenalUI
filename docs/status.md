# Status: ArsenalUI

Purpose: the current state of the project. The shared handover channel between sessions and
between different AIs. Update this at the end of every working session (M-08, R-02).

## Release 1.3.0

Published on 2026-12-24: tag `v1.3.0`, release workflow green in about three minutes, both
packages served by nuget.org six minutes after it ended, nine minutes from the tag; downloaded from
there and inspected with `Test-Package.ps1`, GameUi depending only on ArsenalUI 1.3.0, every source
path in the debug data beginning with `/_/`. The GitHub release carries both. Consuming plugins can
raise to 1.3.0 and drop their workarounds in the same change (R-24). The PowerShell check failed once
in CI on a crash of PSScriptAnalyzer itself and passed when run again.

Everything Eorzea Arsenal asked for 1.3.0 is built: the addendum (items 1 to 19) and its second
review (items 20 to 32), in six groups merged one by one, and the two items added after it (33,
the sourcing count form, and 34, a segmented control that can be cleared); plus Complete Fishbook's A-10 and the
inventory in the game's look, corrected twice after the owner saw it in game. Gallery page "New
in 1.3" shows every change; reports in `docs/reports/`, the changelog lists the changed defaults.
The owner went through the gallery in game once more: ingredient and flow block lines, the date
field width, calendar marks, the fitted window, and the companion window's order and width were
corrected. Version 1.3.0 is set with the content of
preview.19, release notes written, the release branch merged into `main`.

Local preview packages in `..\local-feed`: `1.3.0-preview.1` (ArsenalUI, the state after items 33
and 34). Eorzea Arsenal tested it and sent items 35 to 43, Complete Fishbook sent A-11; both answered
and packed as `1.3.0-preview.2` (ArsenalUI). Then item 44 (legend from states) and A-12 (the
expanded inventory row by row), packed as `1.3.0-preview.3`. Then Ctrl+K removed from the command palette (owner), packed as
`1.3.0-preview.4`. Then Eorzea Arsenal's walk-through (items 45 to 56), packed as
`1.3.0-preview.5`. Then table clicks (56, seen in game) and the combo list width (57), packed as
`1.3.0-preview.6`. Then `Beside` with a stable height (58), packed as `1.3.0-preview.7`. Then Eorzea Arsenal's 59 to 61 and Complete Fishbook's A-13,
packed as `1.3.0-preview.8`. Then 62 (links wrap), 63 (an error page for a page that throws) and
`ShowTitleText` (owner, for the gallery), packed as `1.3.0-preview.9`. preview 9 crashed the game when the title text was switched off (an
empty span reached ImGui as NULL); every text call now goes through `SafeText` (UI-08), packed as
`1.3.0-preview.10`. The gallery got a setting for its server info bar entry (owner), packed as
`1.3.0-preview.11`. Then a page that shook (the sideways scrollbar flipping), tables past their
card and the gallery's narrow demos reworked, packed as `1.3.0-preview.12` (the shaking is gone, owner). Then flow blocks with and without a
label level on one line, packed as `1.3.0-preview.13`. Then 64 and 65 (search empty state, the setting name's "?"), packed
as `1.3.0-preview.14`. Then 66 (calendar dims the past) and 67 (wrapping flow blocks widened the
content), packed as `1.3.0-preview.15`. Then 68 (a badge on the line's centre), packed as `1.3.0-preview.16`.
Then 69 to 81 (found taking the help pictures: centre lines, flow blocks, field
labels, tooltips, fitted columns, disabled look, numbers in the host's language), packed as
`1.3.0-preview.17`; seen in game by the owner, which gave 82 to 84.
Then 82 to 84 from the look in game at preview 17
(ImGui's "Debug" window beside a companion, labels in plain table cells, a badge after a heading),
packed as `1.3.0-preview.18`; checked outside the game, not seen in game yet.
Then 85 and 86 from preview 18 in the plugin (rows beside their heading in the settings search,
ImGui's stacks after a page error, and a crash found with it), packed as `1.3.0-preview.19`; confirmed
in game (2026-12-24), Eorzea Arsenal has no open items left. No further preview of 1.3.0.

## Release 1.2.0

Published on 2026-12-20: tag `v1.2.0`, release workflow green in about three minutes, both
packages served by nuget.org six minutes after it ended, nine minutes from the tag; downloaded from
there and inspected with `Test-Package.ps1`, GameUi depending only on ArsenalUI 1.2.0. The GitHub
release carries both. Eorzea Arsenal can raise to 1.2.0 and drop its workarounds in the same
change (R-24).

Every item of Eorzea Arsenal 2.0's findings is built, tried in the game by the owner and corrected
there; version 1.2.0 set, release notes written, the release branch merged into `main`. The report
for the plugin is `docs/reports/eorzea-arsenal-1.2.0.md`.

## Release 1.1.0

Published on 2026-12-19: tag `v1.1.0`, release workflow green in about three minutes, both
packages served by nuget.org four minutes after it ended, seven minutes from the tag; downloaded
from there and inspected with `Test-Package.ps1`, GameUi depending only on ArsenalUI 1.1.0. The
GitHub release carries both. Still not seen in game. Complete Fishbook can now raise to 1.1.0 and
drop its three stopgaps in the same change (R-24).

Complete Fishbook's findings A-1 to A-9 are built, with gallery demos, plus the gallery no longer
opening itself. Foundation declaration raised to 6.2.0; windows the player opens from the installer or
a command show before login as 6.0.0 asks. Built and tested, not seen in game. Version 1.1.0 set at the owner's go-ahead, release notes
written, everything released together.

## Release 1.0.1

Published on 2026-12-13: tag `v1.0.1`, release workflow green in about three minutes, both
packages served by nuget.org six minutes after it ended, nine minutes from the tag; downloaded from
there and inspected with `Test-Package.ps1`, GameUi depending only on ArsenalUI 1.0.1. The GitHub
release carries both. Still not seen in game.

Switch shows a cross in its knob when off, the favourite star is hollow when off; version set to
1.0.1 at the owner's choice, release notes written. Foundation declaration 5.6.0. Built and tested; a
new test holds both marks at 3:1 against their knob in all five presets. Not yet seen in game; the
owner's look there is the final judgement.

## Release 1.0.0

Version 1.0.0 published on 2026-12-13: public repository `miralsoft/ArsenalUI`, trusted publishing
policy on nuget.org (owner), environment `release` with `NUGET_USER`, tag `v1.0.0`. Both packages
were downloaded from nuget.org and inspected with `Test-Package.ps1` (D-07); the GitHub release
carries both. Not yet seen in game: the pages built after the first in-game test.

## Overall

All eight phases of architecture.md are built and committed locally (as Sanaka). Foundation
5.5.0 declared; the project follows `blueprints/dalamud-shared-library.md`. **Nothing is pushed
and nothing is published** (R-22: each push needs the owner's go-ahead). No GitHub repository
exists yet, so CI has never run. Version 0.1.0 is ready to release once the repository, the
nuget.org trusted-publishing policy and the owner's go-ahead exist (docs/release.md).

## Seen in game by the owner

Phase 2 gallery (both presets, round shape; 90 to 108 µs per frame), the window shell (title bar,
rail, status bar, fields: "modern, the right way"), and folding (which found the click-area bug,
fixed since). Everything built after that is compiled, tested where it is logic, and in the
gallery, but **not yet seen in game**: tables, filter chips, side column, window state,
click-through, plugin parts, effects, Blaupause, Wappen, Arsenal, picker, editor.

## Since the first status of this session (2026-12-13, later)

- Seen in game by the owner: the font faces (Japanese fixed since), the two-version test with the
  twin plugin (passed, recorded in decisions.md), the theme page.
- Built and committed, **not yet seen in game**: the foldable rail, the header region, field
  errors, resizable columns, the second set of inputs, layout and navigation with the command
  palette, the display set and the overlays; gallery pages More inputs, Layout, Display, Overlays.

## Later the same day

Built and committed, not yet seen in game: filters with icons and the job picker (with
Beastmaster from the game's sheet), icon displays for jobs and items, FFXIV pieces (Eorzea page),
modern controls (Interaction page) and visuals (Visuals page). SDK pin raised to 10.0.405 after the
machine lost 10.0.404. Core 189 tests. Then the missing-icon fix, and the Game HUD, Content and Crafting
pages, then the Tools and Workshop pages and the overlay window, not yet seen in game.
Then the plugin kit and the everyday pieces from the survey of the four plugins. Core 220
tests.

## What exists

- **Core** (169 tests): colours and contrast, token schema v1 (80 tokens), theme documents,
  registry, composer, resolver with contrast guards, geometry, motion (easing, glint, animation
  table, particles), five presets, `ThemeStyle`, `ThemeEdit`, localisation (en, de), release notes.
- **ArsenalUI**: host, frame scope, native style mapping, shape painter, font roles, all v1
  components, `ArsenalWindow` (title bar, buttons, options, rail, side column, status bar,
  folding with animation, click-through with a way back, toasts, `WindowState`), plugin parts
  (setting rows, language, What's new, launcher, server info bar entry), picker, editor, effects.
- **ArsenalUI.GameUi**: `MinimapAnchor`, the only game-interface reader.
- **Gallery**: every page above, saves theme and window state.
- **Docs**: `guide/` for developers, generated token reference (DocGen, checked in CI),
  release notes, release workflow with trusted publishing, `docs/release.md`, migration guide and
  handover prompt for Complete Fishbook.

## Checks run locally on 2026-12-13

`build.ps1` on Windows PowerShell 5.1: restore locked, Release build with warnings as errors,
145 tests, `dotnet format whitespace --verify-no-changes`. DocGen check current. Package check on
both packages passed. PSScriptAnalyzer clean on all PowerShell files; Pester 9 tests passed.

## Open, and whose

- Owner: look at the newer pages in game and tune the Arsenal theme; choose the font faces
  (OFL) per role; create the GitHub repository and the nuget.org policy; go-ahead for pushes.
- Two plugins on two ArsenalUI versions in one session (the foundation waits on it).
- Foundation, after ArsenalUI is finished (owner decision): name ArsenalUI in plugin blueprint
  section 9.
