# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/173-bump-pins-in-time-warp-engineering-timewarp-state` vs `master` (`Directory.Packages.props`, `source/Directory.Build.props`, `task.md`)

## Summary

The change moves the central pins for `TimeWarp.Mediator` and `TimeWarp.Mediator.Generators` in `Directory.Packages.props` from `15.0.0-beta.10` to `15.0.0-beta.11`, and sets `<Version>` in `source/Directory.Build.props` from `12.0.0-beta.20` to `12.0.0-beta.21`. The prerelease suffix is `-beta.21`. Those are the only product lines changed. Package references to both Mediator packages carry no version of their own, so the central pins apply. `msbuild/repository.props` derives `TimeWarpStateVersion` from that one `<Version>` literal; no second product version was left at `12.0.0-beta.20`.

`source/timewarp-state-devtools/timewarp-state-devtools.csproj` matches the brief: `TimeWarp.Mediator` has no `PrivateAssets="all"`, and `TimeWarp.Mediator.Generators` has `PrivateAssets="all"`. No project edit was required.

The implementer restatement matches the original task (both pins, the version literal, and the hyphen suffix). No misread. Recorded gates cover the change: `./bin/dev build` passed (40 projects); `dotnet fixie timewarp-state-source-generator-tests` 188 passed; `dotnet fixie timewarp-state-tests` 173 passed, 1 skipped. Those two projects are the source-generator and state suites `scripts/test.cs` runs. The full suite is recorded as CI. This review did not re-run build, test, or audit.

Comments and release notes that name Mediator `15.0.0-beta.10` as the version that introduced `GeneratedRequestPattern` (task 043), or as "15.0.0-beta.10 or later", stay accurate. Prose that still says hosts currently consume `15.0.0-beta.10` (`readme.md`, `documentation/overview.md`, `documentation/partials/summary.md`, `claude.md`) was not part of this wave brief, which names only the two pins and `<Version>`. That is not a finding.

## Issues

None.
