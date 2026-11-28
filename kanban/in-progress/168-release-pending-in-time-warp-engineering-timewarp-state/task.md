# Release pending in TimeWarpEngineering/timewarp-state

## Description

Release pending in TimeWarpEngineering/timewarp-state.
State: needs-release
shipping commits on the default branch since v12.0.0-beta.19
The version is not already ahead of the feed. Plan one bump for this change. Do not bump twice.

Version: set <Version> in source/Directory.Build.props from 12.0.0-beta.19 to 12.0.0-beta.20 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Ship the commits that landed on the default branch after the v12.0.0-beta.19 tag by moving the package version one step, from 12.0.0-beta.19 to 12.0.0-beta.20. The source is not already ahead of the feed, so this pull request is the bump. The wave publishes after merge.

Acceptance:
- `<Version>` in `source/Directory.Build.props` is `12.0.0-beta.20`. The prerelease suffix is `-beta.20`, never `+beta.20`.
- That file is bumped once. No other version literal is introduced.
- `./bin/dev build` succeeds and `ganda repo audit` passes.

## Session

- Minted by ganda task wave run 20261128T201439Z-9785fe
- `<Version>` in `source/Directory.Build.props` moved from 12.0.0-beta.19 to 12.0.0-beta.20. `TimeWarpStateVersion` is derived from that literal, so it was not typed a second time.

## Results

- `source/Directory.Build.props`: `<Version>` `12.0.0-beta.19` → `12.0.0-beta.20` (suffix `-beta.20`).
- `dotnet msbuild msbuild/repository.props -nologo -getProperty:TimeWarpStateVersion` → `12.0.0-beta.20`.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors). Packed packages use `12.0.0-beta.20`.
- No test file added or edited. `nuspec-dependency-allow-list-tests.cs` and `packaged-devtools-app-tests.cs` read `source/Directory.Build.props` but are Fixie projects, not standalone Jaribu runfiles (no `#if !JARIBU_MULTI`). CI runs them.
- `./bin/dev check-version` — passed. Source `12.0.0-beta.20`, NuGet latest `12.0.0-beta.19`, one prerelease increment ahead, safe to release.
- `ganda repo audit` — passed (42 passed, 0 failed, 1 warning: `vscode-window-icon`).

### How to validate

- Smoke: `grep -n Version source/Directory.Build.props && ./bin/dev check-version`
- Expect: the props file shows `<Version>12.0.0-beta.20</Version>`, and check-version reports source one prerelease increment ahead of NuGet `12.0.0-beta.19` and "safe to release".
