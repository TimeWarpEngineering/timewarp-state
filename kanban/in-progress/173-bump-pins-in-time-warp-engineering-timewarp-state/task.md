# Bump pins in TimeWarpEngineering/timewarp-state

## Description

Bump pins in TimeWarpEngineering/timewarp-state.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Mediator 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/timewarp-state-devtools/timewarp-state-devtools.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator.Generators 15.0.0-beta.10 -> 15.0.0-beta.11 (dev-only: PrivateAssets=all on source/timewarp-state-devtools/timewarp-state-devtools.csproj)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 12.0.0-beta.20 to 12.0.0-beta.21 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Move the central pins for TimeWarp.Mediator and TimeWarp.Mediator.Generators in
Directory.Packages.props from 15.0.0-beta.10 to the released 15.0.0-beta.11, and bump the
package version in source/Directory.Build.props from 12.0.0-beta.20 to 12.0.0-beta.21.

Acceptance criteria:
- Both Mediator pins read 15.0.0-beta.11.
- `<Version>` reads 12.0.0-beta.21 (dash prerelease suffix).
- `./bin/dev build` passes; the tests that cover Mediator dispatch and the source generator pass.

## Session

- Minted by ganda task wave run 20261206T211935Z-5dd746
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ae2d20b3-087c-4e17-a013-77646640c8f6, max-turns 500, Done — 2026-12-07T05:20:13Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session ed44b217-3b88-43db-9f65-adc4bead6a11, max-turns 80 (effort-1 review budget; harness cursor uncapped), artifacts general.md, merged.md, disposition.md — disposition clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session ed44b217-3b88-43db-9f65-adc4bead6a11, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-07T05:24:04Z

## Results

Moves the central TimeWarp.Mediator and TimeWarp.Mediator.Generators pins in `Directory.Packages.props`
from 15.0.0-beta.10 to the released 15.0.0-beta.11, and bumps the TimeWarp.State package `<Version>`
in `source/Directory.Build.props` from 12.0.0-beta.20 to 12.0.0-beta.21 so the wave can release it
after merge. No source changes were needed: the repository builds and the Mediator-dependent suites
pass against beta.11.

### Gates

- `./bin/dev build` — passed (40 projects).
- No test file was added or edited. The covering tests are Fixie projects, not standalone Jaribu runfiles (no `#if !JARIBU_MULTI` guard), and `./bin/dev test` takes no file arguments, so the two covering projects ran the way `scripts/test.cs` runs them (`dotnet fixie <project>` from `tests/`, `NUGET_PACKAGES=artifacts/nuget-packages`):
  - `dotnet fixie timewarp-state-source-generator-tests` — 188 passed.
  - `dotnet fixie timewarp-state-tests` — 173 passed, 1 skipped.
- `./bin/dev deps check` — not run: this dev CLI has no `deps` command.
- The full suite runs in CI on the pull request.

### How to validate

Smoke:
1. `grep -n "TimeWarp.Mediator" Directory.Packages.props` and `grep -n "<Version>" source/Directory.Build.props`.
2. `./bin/dev build`.
3. `./bin/dev test` (CI).

Expect:
1. Both Mediator pins read `15.0.0-beta.11`; `<Version>` reads `12.0.0-beta.21`.
2. Build succeeds with no warnings promoted to errors.
3. All suites pass.

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix or escalations.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
