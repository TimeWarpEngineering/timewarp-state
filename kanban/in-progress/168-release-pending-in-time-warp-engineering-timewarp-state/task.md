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
- Boy-scout: the commit hook's audit failed `package-pin-currency` on five dev-only pins. `ganda repo audit --fix` moved them in `Directory.Packages.props`: TimeWarp.Amuru and TimeWarp.Amuru.Tools `3.0.0-beta.10` → `3.0.0-beta.11`, TimeWarp.Build.Tasks `2.0.1-beta.1` → `2.0.1-beta.2`, TimeWarp.Nuru and TimeWarp.Nuru.DevCli `4.0.0-beta.17` → `4.0.0-beta.18`. `<Version>` stayed `12.0.0-beta.20`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T20:50:11Z

## Results

- `source/Directory.Build.props`: `<Version>` `12.0.0-beta.19` → `12.0.0-beta.20` (suffix `-beta.20`).
- `dotnet msbuild msbuild/repository.props -nologo -getProperty:TimeWarpStateVersion` → `12.0.0-beta.20`.
- `Directory.Packages.props` (audit `--fix`, dev-only): Amuru and Amuru.Tools `3.0.0-beta.11`, Build.Tasks `2.0.1-beta.2`, Nuru and Nuru.DevCli `4.0.0-beta.18`.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors). Packed packages use `12.0.0-beta.20`. Rerun after the pin fix — passed (0 warnings, 0 errors).
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` — passed. The dev CLI compiles and installs on the new Nuru, DevCli, and Amuru pins.
- No test file added or edited. `nuspec-dependency-allow-list-tests.cs` and `packaged-devtools-app-tests.cs` read `source/Directory.Build.props` but are Fixie projects, not standalone Jaribu runfiles (no `#if !JARIBU_MULTI`). CI runs them.
- `./bin/dev check-version` — passed. Source `12.0.0-beta.20`, NuGet latest `12.0.0-beta.19`, one prerelease increment ahead, safe to release.
- `ganda repo audit` — the commit-hook run failed `package-pin-currency` (five dev-only pins). `ganda repo audit --fix` then passed (43 passed, 0 failed, 0 warnings).

### How to validate

- Smoke: `grep -n Version source/Directory.Build.props && ./bin/dev check-version`
- Expect: the props file shows `<Version>12.0.0-beta.20</Version>`, and check-version reports source one prerelease increment ahead of NuGet `12.0.0-beta.19` and "safe to release".
