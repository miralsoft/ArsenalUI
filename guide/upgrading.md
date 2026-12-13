# Upgrading

## Versions

ArsenalUI follows Semantic Versioning over its public API. A change you can see on screen, such as
a preset's colours, is at least a minor version and is named in the release notes. Each theme
document carries its own `version`.

## The Dalamud API level

| ArsenalUI | Dalamud API level |
|---|---|
| 0.x | 15 |

A new Dalamud API level is always a new major version of ArsenalUI, even when nothing else
changed, and it comes before any other work on the library: your plugin cannot move to the new
API level before ArsenalUI has a build for it. The level is also in the package tags
(`dalamud-api15`).

## Release notes

Each release has notes for plugin developers in the GitHub release and in the package itself:
breaking changes, what you have to do, and visible changes to the look. Read them before you
raise your pinned version.
