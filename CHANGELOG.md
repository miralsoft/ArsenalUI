# Changelog

All notable changes are recorded here for whoever works on ArsenalUI. The format follows Keep a
Changelog and the project uses Semantic Versioning. Release notes for plugin developers are written
separately for each release.

## [Unreleased]

### Added

- Repository skeleton from the MIRAL Soft foundation template: project memory in `docs/`, build
  settings, enforcement configuration, CI with build, tests, layout check and dependency audit.
- Design rounds 1 to 3 as HTML sources and renders in `art/mockups/`.
- `ArsenalUI.Core`: colour maths (sRGB, OKLab, WCAG contrast), the token schema of contract v1,
  theme documents (tolerant JSON reading, export), registry with `extends` chains, composition of
  preset, plugin override and player choice, the resolver with derived defaults, reference and
  cycle handling and contrast guards, shape geometry for cut, round and square corners, easing and
  the glint schedule.
- Tests for all of the above.
