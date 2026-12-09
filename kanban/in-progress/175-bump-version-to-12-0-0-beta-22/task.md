# Bump version to 12.0.0-beta.22

## Description

`v12.0.0-beta.21` is already tagged and published, so `dev release` refuses.
Master has moved on since then (tasks 172, 173, 174). Bump the package version
so the next release can be cut.

## Goal (implementer restatement)

`v12.0.0-beta.21` is already published, so a release of the current package version is refused.
Set the one package version, `<Version>` in `source/Directory.Build.props`, to `12.0.0-beta.22`
with a hyphen prerelease suffix. `msbuild/repository.props` derives `TimeWarpStateVersion` from
that literal, so no second copy is typed. The release notes file and its `toc.yml` entry for
12.0.0-beta.22 are already on master from tasks 172 and 174. Check them against
`v12.0.0-beta.21..origin/master` and fill any gap. Do not change other product code, and do not
cut the release.

Acceptance:

- `<Version>` reads `12.0.0-beta.22`.
- `documentation/release-notes/release12.0.0-beta.22.md` and the first `toc.yml` entry summarize
  what merged after `v12.0.0-beta.21` (tasks 172 and 174, including the TimeWarp pin moves).
- `./bin/dev build` passes.
- No other product change. `dev release` stays for the launcher after merge.

## Requirements

- `<Version>` in `source/Directory.Build.props` is `12.0.0-beta.22`. That file
  is the only place the version lives (task 165).
- Add release notes for 12.0.0-beta.22 if `documentation/release-notes/` has a
  file per beta; follow the newest existing beta file and its `toc.yml` entry.
  Summarize what merged since `v12.0.0-beta.21` (`git log v12.0.0-beta.21..origin/master`).
- No other product change.
- Cutting the release (`dev release`) is not part of this task. The launcher
  does that from master after this merges and CI is green.

## Checklist

- [x] Bump `<Version>` to `12.0.0-beta.22`
- [x] Release notes and `toc.yml`, if the repo keeps them per beta
- [x] `./bin/dev build` passes

## Results

Bumps `<Version>` in `source/Directory.Build.props` from `12.0.0-beta.21` to `12.0.0-beta.22` so the next `dev release` can be cut. `v12.0.0-beta.21` is already tagged. `TimeWarpStateVersion` stays derived from that one literal. Release notes and `toc.yml` for 12.0.0-beta.22 were already on master from tasks 172 and 174 (the TWA0023, TWA0053, and TWA0054 parameter renames, and the Aspire 17.0.1 / .NET 11.0.1 servicing bumps). This adds the TimeWarp pin moves from the task 172 audit, which landed after those notes were written: TimeWarp.Mediator `15.0.0-beta.12` is the dependency floor of TimeWarp.State and TimeWarp.State.Telemetry. No other product change. Cutting the release stays with the launcher after merge.

- `./bin/dev build` — passed, 0 Warning(s), 0 Error(s), 00:00:45.87. Packed packages are `12.0.0-beta.22`.
- No test file was added or edited. `tests/timewarp-state-tests/packaging/nuspec-dependency-allow-list-tests.cs` and `tests/timewarp-state-devtools-tests/packaged-devtools-app-tests.cs` read `source/Directory.Build.props`. Both live in Fixie projects and are not standalone Jaribu runfiles (no `#if !JARIBU_MULTI` guard). `./bin/dev test` takes no file arguments and would run the full suite, so those files were not run here. CI runs them. Neither hardcodes `12.0.0-beta.21`.
- `./bin/dev deps check` — not run. This change does not edit a package reference, and this dev CLI has no `deps` command.
- `./bin/dev check-version` — passed. Source `12.0.0-beta.22` is 1 prerelease increment ahead of published `12.0.0-beta.21`. Safe to release.

### How to validate

Smoke:

1. `grep -n "<Version>" source/Directory.Build.props`
2. Read `documentation/release-notes/release12.0.0-beta.22.md` and the first entry of `documentation/release-notes/toc.yml`.
3. `./bin/dev build`
4. `./bin/dev check-version`
5. `./bin/dev test` (CI)

Expect:

1. `<Version>` reads `12.0.0-beta.22`.
2. The notes cover the TWA rule renames (task 172), the Aspire 17.0.1 and Microsoft 11.0.1 servicing bumps (task 174), and the TimeWarp pin moves, including Mediator `15.0.0-beta.12`. `toc.yml` lists Release 12.0.0-beta.22 first.
3. Build succeeds with 0 warnings and 0 errors, and the packed packages are version `12.0.0-beta.22`.
4. `check-version` reports source is 1 prerelease increment ahead of `v12.0.0-beta.21` and safe to release.
5. CI suites pass.

### Review

- Rounds: 1. Effort 1, roster `general`.
- Final counts: bug 0, suggestion 0, nit 0. All statuses are 0 open, 0 fixed, 0 wontfix.
- Disposition: **clean**.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/disposition.md`.

## Session

- Created: 93ad4548-013a-4c64-9c90-20b504388d44 (2026-12-09)
- Implementation: implementer-grok (2026-12-09)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b22-2089-72f2-9c59-6e809a1bf0f1, max-turns 500, Done — 2026-12-09T14:14:41Z
- Review oracle: claude (claude-opus-5-5), effort 1, roster general, round 1, disposition clean — 2026-12-09
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1a30e145-fa9d-4581-b61e-6d55943adbc1, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-09T14:15:28Z

## Review

- Round 1: Done

## Notes

Make no hand commits on the bump branch after the bump commit: an unattested
branch tip fails the release job's attestation gate (tw-release).
