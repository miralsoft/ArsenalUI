# Project rules: ArsenalUI

Purpose: project-specific rules that extend or tighten the global rules, plus any additional
rule prefixes this project introduces.

> Reminder: these rules may only add to or tighten the global rules. They may never weaken,
> contradict, or override them (M-01, M-04). A project rule that contradicts a global rule is
> invalid and must be removed.

## Added prefixes

- `UI` rules for the design system.

## Rules

- **UI-01** The library holds no static mutable state. Everything a frame needs hangs off the host
  object the plugin creates and disposes. A static that holds references can keep the old load
  context alive after a hot reload, and the only state really shared between plugins is Dalamud's
  ImGui context, which the library touches only through balanced pushes.
- **UI-02** A theme is data and never code. Loading a theme document cannot execute anything.
- **UI-03** The accessibility invariants listed in architecture.md ("What a theme cannot change")
  live in component code and no token can switch them off.
- **UI-04** Every style push is in a `using` scope, and no early return sits between a push and its
  scope (blueprint section 8).
- **UI-05** No allocation and no theme lookup by string in the per-frame path of a component; it
  reads the resolved structs.
- **UI-06** Motion is computed from elapsed time, and every effect stops under reduced motion.
- **UI-07** A new component token always has a default derived from semantic tokens, so every
  existing theme keeps rendering the new component.
- **UI-08** Nothing the library does may end the game process. Text reaches ImGui only through
  `SafeText` (`Drawing/SafeText.cs`): Dalamud's bindings pass a span without a pointer (an empty
  `stackalloc`, `default`) to ImGui as NULL, ImGui reads it with `strlen`, and the game crashes with
  an access violation that no exception handler can catch. `SafeTextGuardTests` fails the build on
  any direct `AddText`, `CalcTextSize`, `TextUnformatted` or `TextColored` in the library. Other
  calls into native ImGui take strings, or spans that are known to have a pointer. A scope the
  caller closes (`IDisposable`) returns to its own window through `ScopeMark` before it pops anything:
  popping in another window reads past an empty stack, with the same end.
