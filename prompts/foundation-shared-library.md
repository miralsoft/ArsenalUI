# Prompt for the foundation repository: shared Dalamud libraries

Hand this to a session started in the foundation repository (`miralsoft-foundation-docs`). It is
written from the ArsenalUI project, which may not change the foundation itself (M-18). Everything
below the line is the prompt.

---

Please extend the foundation so that a **shared library for Dalamud plugins** is a first-class
project kind, the way a Dalamud plugin already is. Work in this repository as usual: read
`rules/_meta.md` and the rules first, follow `docs/release.md` for the version and the changelog,
and ask me before raising the version (C-13).

## Why

The first such library exists: **ArsenalUI**, a themeable ImGui design system for my Dalamud
plugins (public on GitHub, package on nuget.org, licence LGPL-3.0-or-later). It is an external
project (M-12) and follows `blueprints/dalamud-plugin.md` as far as it can, but that blueprint and
`rules/frameworks/dalamud.md` are written for plugins. ArsenalUI had to record a list of deviations
in its own `docs/decisions.md` (entry of 2026-12-12, "Blueprint applied as far as a library
allows"). The next library would have to work out the same list again. Read that file and
ArsenalUI's `docs/architecture.md` for the concrete case.

## What a shared library differs in

Please cover at least these points, marked load-bearing or convention like the plugin blueprint:

1. **No plugin identity.** No manifest, no `InternalName`, no icon, no text commands, no entry in
   the aggregate plugin index (plugin blueprint sections 3, 4, 10, 14 do not apply). A demo or
   gallery plugin may live in the repository for development; it is built from source and not
   submitted to the index unless decided otherwise.
2. **Delivery is NuGet, not the plugin index.** The release workflow on a version tag builds,
   tests, checks the tag against the built version, packs, and pushes to nuget.org with a scoped
   API key held as a CI secret (S-02, S-03, S-13). The package is confirmed by inspecting what was
   published, not by a green workflow (D-07 style).
3. **Dalamud is referenced, never shipped.** The library compiles against the local Dalamud
   installation and the package must not contain any Dalamud or game assembly. How a class library
   is best set up for that (the Dalamud SDK with packaging off, or plain references with
   `Private=false`) is being measured in ArsenalUI; please leave a clearly marked placeholder or
   read the answer from ArsenalUI's decisions.md once it is there.
4. **Every consuming plugin loads its own copy** in its own load context, so two plugins may run
   different versions side by side. Consequences: consumers pin an exact version; the library keeps
   no static mutable state (hot reload, several copies in one process); a shared setting across
   plugins is not available for free.
5. **Public API and SemVer.** Breaking API changes are a major version; consumers review a major
   bump before adopting it rather than following it (as the plugin blueprint already says in
   section 9 for the future library).
6. **Documentation for developers, not players.** README for developers, a guide folder, XML
   documentation shipped in the package, generated reference pages checked in CI (C-16). The
   plugin blueprint's "three audiences" section (15) needs its library equivalent: changelog for
   maintainers, guide for consuming developers, no player-facing release notes of the library
   itself.
7. **Crash safety is inherited by every consumer.** Anything that reads game addon memory sits in
   a separate optional package behind one adapter, so consumers that only need ImGui never carry
   unsafe code.
8. **Licence.** The plugin proposal is AGPL-3.0-or-later. For a library, add a note that
   LGPL-3.0-or-later is the usual choice, because AGPL would force every consuming plugin to be
   AGPL-compatible while LGPL keeps changes to the library open and lets plugins under any licence
   use it.

Whether this becomes a new file (`blueprints/dalamud-shared-library.md`) or a section in the plugin
blueprint is your call; a separate file that references the plugin blueprint for what is shared
(repository layout, Core split, build script, CI, enforcement) seems cleaner to me.

## Not part of this change

Updating plugin blueprint section 9 to name ArsenalUI as the shared library for all my plugins,
with its pinned version, comes later, when ArsenalUI is finished. Please do not do that yet.
