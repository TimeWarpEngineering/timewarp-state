# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state.
Filter: TimeWarp.*
Outdated:
  TimeWarp.Terminal 2.0.0-beta.2 -> 2.0.0-beta.3 (dev-only: tools/dev-cli/Directory.Build.props)
Every outdated pin is dev-only. Bump them. Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
Edit Directory.Packages.props in this repo only.

## Goal (implementer restatement)

The TimeWarp.Terminal pin this repo builds against is one beta behind, and that pin is only used by the dev CLI and a sample, not by a package this repo publishes. Move that pin to 2.0.0-beta.3 so the currency check stays green, and leave the State package version alone so this wave can merge without a release.

Done means:

- `Directory.Packages.props` lists `TimeWarp.Terminal` at `2.0.0-beta.3`.
- `<Version>` in `source/Directory.Build.props` stays `12.0.0-beta.20`.
- No package file outside this repo changes.
- The solution still builds, including sample 09, which references TimeWarp.Terminal.
- `ganda repo audit` passes.

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T23:35:17Z

## Results

- `Directory.Packages.props`: `TimeWarp.Terminal` 2.0.0-beta.2 -> 2.0.0-beta.3. `<Version>` in `source/Directory.Build.props` stays `12.0.0-beta.20`.
- The pin is consumed by `tools/dev-cli` and `samples/09-declared-actions/sample-09-console`. Sample 09 restored `TimeWarp.Terminal/2.0.0-beta.3`. Beta.3 does not change the Terminal library surface (version bump and that repo's own tooling only).

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors). Sample 09 is in that build.
- No test file added or edited. `tests/` has no reference to `TimeWarp.Terminal`, so there is no covering runfile. The dev CLI is a runfile, not a test: `dotnet run --file tools/dev-cli/dev.cs -- --help` compiled against the new pin and exited 0.
- `ganda repo audit` — passed: 42 passed, 0 failed, 1 warning (`vscode-window-icon`, non-blocking).

### How to validate

- Smoke: `grep TimeWarp.Terminal Directory.Packages.props` then `./bin/dev build`.
- Expect: the pin reads `Version="2.0.0-beta.3"`, `<Version>` in `source/Directory.Build.props` is still `12.0.0-beta.20`, and the build succeeds with 0 warnings and 0 errors.
