# ArsenalUI

<!-- Copied from foundation 5.4.0 (entrypoints/for-project-repos/CLAUDE.md) on 2026-12-12 (M-19). -->

You are working on ArsenalUI, a themeable ImGui design system (library) for Dalamud plugins. This file is a signpost, not a
rulebook. The rules are not in this repository; they are in the MIRAL Soft foundation, and they
are read from there rather than copied here.

## The foundation

This project is **external** in the sense of M-12: its documentation lives here in `docs/`, and
nothing is ever written back to the foundation. The foundation is read-only for this repository.

Clone it once, next to nothing else, and pull it at the start of every working session:

```sh
git clone https://github.com/MIRAL-Soft/miralsoft-foundation-docs.git .foundation-docs
cd .foundation-docs && git pull
```

Keep the clone out of this repository through the clone's own exclude file, not through
`.gitignore`:

```sh
echo '.foundation-docs/' >> .git/info/exclude
```

`.git/info/exclude` rather than `.gitignore` on purpose: the exclude file is never committed, so
the arrangement stays a local convenience and does not become a line in a repository that has
nothing to do with it.

## Read in this order, before doing anything

From `.foundation-docs/`:

1. `rules/_meta.md`, the constitution.
2. Every file in `rules/`. They are short.
3. The profiles this project declares in its `docs/project.md` (C#, Dalamud, PowerShell): `rules/languages/<language>.md`
   and `rules/frameworks/<framework>.md`. The framework profile usually carries the constraints
   that can actually break the product, so it is not the optional one.
4. `blueprints/<kind>.md`, if one exists for this kind of project. It is binding (M-14) and says
   how a project of this kind is built. Every entry in it is marked load-bearing, meaning there
   is a stated reason it has to be that way, or convention, meaning any consistent choice would
   work and this one was chosen so that projects look alike. Departing from either is recorded
   in `docs/decisions.md`; departing from a load-bearing entry answers the reason it states.

Then from this repository, in `docs/`:

5. The project memory first: `status.md`, `decisions.md`, `todos.md`, `open-points.md`. This is
   how the previous session hands over, and it is the only handover there is (M-08, I-07).
6. `project.md`, `architecture.md`, `rules-project.md`.

## When this file is new in a repository that already has code

The first session after the foundation is added does an inventory before any other work, and
changes nothing about what the product does while doing it.

1. **List what the repository actually contains**, by file type rather than by what anybody
   remembers:

   ```sh
   git ls-files | sed -n 's/.*\.\([A-Za-z0-9]*\)$/\1/p' | sort | uniq -c | sort -rn
   ```

   Declare every language found in `docs/project.md`, stylesheets included. A language with no
   profile in the foundation is M-13: the profile is written there first, before anything here
   depends on it.
2. **Follow each declared profile's "Adopting this profile" section.** It names the tools to pin,
   the files to copy, and the switches to set in `.miralsoft-enforcement`. The session that
   declares a profile sets its switches; nobody is expected to remember them later, and the hooks
   refuse a commit where a switch is plainly missing, for example Sass sources with no declared
   build.
3. **Where generated output is committed, establish how it was produced before changing it**
   (C-16): the tool version and the invocation come from reproducing the committed output exactly,
   not from what seems likely.
4. **Install the hooks (below) and watch each configured check pass once** on the unchanged
   repository. A check that has never been seen to pass on the real repository is a claim, not a
   check.
5. **Record what was found and decided** in `docs/decisions.md`, including what a client-owned
   repository forces: foundation files kept out of version control, and no CI, which is a deviation
   from R-17 and is written down as one.

## Enforcement

Install the hooks from the foundation into this clone. They are not part of any repository, so a
fresh clone needs them again:

```sh
cp .foundation-docs/enforcement/hooks/commit-msg .git/hooks/commit-msg
cp .foundation-docs/enforcement/hooks/pre-commit .git/hooks/pre-commit
chmod +x .git/hooks/commit-msg .git/hooks/pre-commit
```

`.miralsoft-enforcement` at this repository's root configures them: the committer identity this
project uses (R-03, R-19) and the file patterns checked for em-dashes (I-02). Every check the
hooks perform also runs in CI (R-17), because a hook lives in a clone and gets forgotten.

If a hook blocks a commit, fix the cause. Do not bypass it (R-08).

## While working

- Global rules are binding and read-only. This project may tighten them in `docs/rules-project.md`,
  never weaken or contradict them (M-01, M-04).
- This project is bound by the foundation version it declares in `docs/project.md` (M-17). A rule
  added to the foundation later does not bind it until that declaration is raised. Review the
  declaration whenever a release is cut: read the foundation changelog from the declared version
  onward, then either raise it and do the work, or leave it and record why.
- Update `docs/status.md` at the end of every working session, and append to `docs/decisions.md`
  when something is decided, including the paths that were rejected and why (M-08, M-15).
- An AI is never named as author or co-author, anywhere (R-09, I-06).

No rules are duplicated here. Follow the documents above.
