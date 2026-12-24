# Release procedure: ArsenalUI

Purpose: how a version of ArsenalUI reaches nuget.org (D-01), following the foundation's
shared-library blueprint, section 6. Two packages: `ArsenalUI` (library and core) and
`ArsenalUI.GameUi` (optional, depends on `ArsenalUI`).

## Once, before the first release (owner)

1. Create the public GitHub repository `miralsoft/ArsenalUI` and push `main` (R-22: only after the
   owner's go-ahead).
2. On nuget.org, signed in as the account that will own the packages: username, Trusted
   Publishing, add a policy with Repository Owner `miralsoft`, Repository `ArsenalUI`, Workflow
   File `release.yml`, Environment `release`. A policy for a repository that has not published yet
   is active for 7 days; the first successful publish makes it permanent.
3. In the GitHub repository: create the environment `release` (optionally with the owner as
   required reviewer) and the secret `NUGET_USER` with the nuget.org profile name (not the email).

## Local preview packages (before every release)

A release is tried in the plugins before it is published, so a fix never needs a version of its
own. When the work on a release branch is done, and again after every round of corrections, pack
its state into the local folder feed next to the repositories, without publishing:

```powershell
dotnet pack src/ArsenalUI/ArsenalUI.csproj -c Release -p:Version=1.3.0-preview.1 -o C:\Users\User\Documents\ClaudeCode\FF14\Dalamud\local-feed
```

- Every pack takes the next preview number (`preview.2`, `preview.3`, ...); a number is never
  reused, because NuGet caches a package by its version and would keep serving the old content.
- Pack `src/ArsenalUI.GameUi/ArsenalUI.GameUi.csproj` with the same number when a plugin uses it.
- Inspect the package as for a release:
  `.\tools\Test-Package.ps1 -Path "..\local-feed\ArsenalUI.<version>.nupkg" -Assembly ArsenalUI.dll, ArsenalUI.Core.dll`.
- The plugin points a local, uncommitted `nuget.config` at the feed and pins the preview; the
  feed and that file are never part of any repository.
- Record the preview numbers packed in `docs/status.md`.

## Each release

1. Raise `<Version>` in `Directory.Build.props` once for the change (C-13), following SemVer; a new
   Dalamud API level is a major version. Write `release-notes/<version>.md` for plugin developers:
   breaking changes, what they have to do, visible changes to the look (D-17: only what a
   consumer could have met). Update `CHANGELOG.md` and, if the API level changed, the table in
   `README.md` and `guide/upgrading.md`, and the `dalamud-api` tag in both project files.
2. Run `build.ps1` and `dotnet run --project tools/ArsenalUI.DocGen -- check .` locally; commit.
3. Ask the owner before pushing (R-22). Push the commit and wait for CI to pass on it.
4. Ask the owner before pushing the tag (R-22, a metered run). Push `v<version>` on that commit.
   `release.yml` builds, tests, checks the tag against the version, packs, inspects both packages,
   logs in through trusted publishing, pushes both, and creates the GitHub release with the
   release notes and both packages attached.
5. Wait for nuget.org to validate and index. The delay of the first release is measured and
   written here, so a normal wait is not taken for a fault (D-02): for 1.0.0 (2026-12-13) the
   workflow took about 3 minutes, and both packages were served by the flat container about 7
   minutes after it ended, 10 minutes from the tag push; for 1.0.1 the same day, 3 and 6 minutes,
   9 from the tag; for 1.1.0 (2026-12-19), 3 and 4 minutes, 7 from the tag; for 1.2.0 (2026-12-20), 3 and 6 minutes,
   9 from the tag; for 1.3.0 (2026-12-24), 3 and 6 minutes, 9 from the tag.
6. Confirm by inspecting what was published, not by the green run (D-07):

   ```powershell
   $v = '1.3.0'
   Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/arsenalui/$v/arsenalui.$v.nupkg" -OutFile "arsenalui.$v.nupkg"
   .\tools\Test-Package.ps1 -Path "arsenalui.$v.nupkg" -Assembly ArsenalUI.dll, ArsenalUI.Core.dll
   Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/arsenalui.gameui/$v/arsenalui.gameui.$v.nupkg" -OutFile "arsenalui.gameui.$v.nupkg"
   .\tools\Test-Package.ps1 -Path "arsenalui.gameui.$v.nupkg" -Assembly ArsenalUI.GameUi.dll -AllowedDependency ArsenalUI
   ```

   Also check the version inside each package's `.nuspec` and that the release notes are there. The
   source paths in the assemblies' embedded debug data must begin with `/_/`, as the workflow builds
   them: the error page shows them under "Technical details", and a package built locally carries the
   full folder paths of that machine.

## Withdrawing a version

A published version is never deleted. Unlist it on nuget.org (it stays restorable for whoever
pinned it) and record it as withdrawn in `CHANGELOG.md`, in the GitHub release, and in the next
release notes (D-12).
