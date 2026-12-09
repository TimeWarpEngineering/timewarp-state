# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/175-bump-version-to-12-0-0-beta-22` vs `master` (`source/Directory.Build.props`, `documentation/release-notes/release12.0.0-beta.22.md`, kanban task move)

## Summary

The change sets `<Version>` in `source/Directory.Build.props` from `12.0.0-beta.21` to
`12.0.0-beta.22` and adds a "TimeWarp pins brought current (task 172)" section to the existing
12.0.0-beta.22 release notes. I checked each pin claim against
`git diff v12.0.0-beta.21 HEAD -- Directory.Packages.props`. Mediator and Mediator.Generators
beta.11→beta.12, SourceGenerators beta.21→beta.22, Build.Tasks 2.0.1-beta.2→beta.3, Nuru and
Nuru.DevCli beta.20→beta.21, and Terminal beta.6→beta.7 all match. The asset claim also holds:
`timewarp-state.csproj:44` and `timewarp-state-telemetry.csproj:13` reference TimeWarp.Mediator
with no `PrivateAssets`, and `timewarp-state-devtools.csproj:13` keeps Generators
`PrivateAssets="all"`. `toc.yml` already lists Release 12.0.0-beta.22 first. No other product file
changed. The Results section records `./bin/dev build` (0 warnings, 0 errors, packed at
beta.22) and `./bin/dev check-version` (1 prerelease step ahead of the published beta.21). It
states that tests are left to CI and that neither props-reading test hardcodes beta.21. That
record covers a one-line version bump. Risk is low.

The implementer restatement matches the task. There is no misread.

Observation, not a finding: `toc.yml` and `documentation/release-notes/` have no entries for
beta.20 or beta.21. That gap came before this change, and the task only asks for the
beta.22 notes.

## Issues

None.
