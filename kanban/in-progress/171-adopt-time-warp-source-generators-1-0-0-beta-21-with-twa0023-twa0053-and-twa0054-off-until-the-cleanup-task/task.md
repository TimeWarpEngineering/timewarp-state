# Adopt TimeWarp.SourceGenerators 1.0.0-beta.21 with TWA0023, TWA0053 and TWA0054 off until the cleanup task

## Description

This repo pins `TimeWarp.SourceGenerators` 1.0.0-beta.17. 1.0.0-beta.21 is on nuget.org, so
`ganda repo audit` fails `package-pin-currency` on every branch and nothing here can merge
through a wave.

1.0.0-beta.21 turns three rules on by default that beta.17 left off:

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

Where it bit: release-pending wave `20261206T211935Z-5dd746` parked timewarp-mediator 048 at
audit on 2026-12-06. The bump failed the build at about 140 places, and that park blocked
contracts, state, nuru and architecture.

Decision (Steven, 2026-12-07): "follow the nuru route with dedicated cleanup task for all repos
in the wave". The nuru route is in timewarp-nuru `.editorconfig`: take the bump, switch the
three rules off, name the task that removes the lines.

Do this:

1. Bump `TimeWarp.SourceGenerators` to 1.0.0-beta.21, or the latest on nuget.org if newer.
2. In `.editorconfig`, add this block. Task 172 is the cleanup task in this repo.

```
# TimeWarp.SourceGenerators 1.0.0-beta.21 turned TWA0023, TWA0053 and TWA0054 on by default
# (beta.17 left them off). Off here until task 172 fixes the repo and removes these three lines.
dotnet_diagnostic.TWA0023.severity = none # task 172 removes: type-stem identifiers
dotnet_diagnostic.TWA0053.severity = none # task 172 removes: comments outside context regions
dotnet_diagnostic.TWA0054.severity = none # task 172 removes: dated text in regions
```

3. If `.editorconfig` already sets one of these severities, keep one line per rule in the block
   above and delete the older line.
4. Do not fix the findings here. That is task 172.

The `.editorconfig` change is the approved exception for this task. It is not an audit
downgrade to argue about.

## Goal (implementer restatement)

Move the `TimeWarp.SourceGenerators` pin from 1.0.0-beta.17 to the newest nuget.org version (1.0.0-beta.21),
so `package-pin-currency` stops failing the audit. The new rules TWA0023, TWA0053 and TWA0054 go off in
`.editorconfig` in one block that names cleanup task 172, with one line per rule (the old TWA0023 line goes).
No source fixes for those rules here.

Acceptance: pin is 1.0.0-beta.21; `.editorconfig` has exactly one `none` line per rule, each naming task 172;
`./bin/dev build` passes with no source changes; the host audit passes with `package-pin-currency` green.

## Checklist

- [x] `TimeWarp.SourceGenerators` is pinned at 1.0.0-beta.21 or later
- [x] `.editorconfig` has the three `none` lines, each naming task 172
- [x] `./bin/dev build` and the tests pass with no source changes for these three rules
- [ ] `ganda repo audit` passes, with `package-pin-currency` green
- [x] `tools/dev-cli` compiles against `TimeWarp.Nuru.DevCli` 4.0.0-beta.20: `dotnet run --file tools/dev-cli/dev.cs -- ci` passes

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven after the release-pending wave parked
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 03b6fbdf-8138-446b-bd44-b71cbdbae2dc, max-turns 500, Done — 2026-12-06T23:21:32Z
- Review oracle: grok (model grok-4.7), effort 1, roster general, round 1, turn cap 80 (cursor uncapped; no --max-turns flag) — disposition clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session 5e7e56d0-bf4c-4dcf-82c8-575658b33088, max-turns 80 (cursor uncapped), artifacts general.md, merged.md, disposition.md — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 5e7e56d0-bf4c-4dcf-82c8-575658b33088, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-06T23:28:48Z
- Walk failed at open-pr, 2026-12-07: localCi `dotnet run --file tools/dev-cli/dev.cs -- ci` exit 1. The audit fix
  bumped `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` 4.0.0-beta.18 to 4.0.0-beta.20 (also Amuru beta.12, Terminal
  beta.6). The repo's dev CLI source no longer compiles against DevCli beta.20, 5 errors CS1061:
  - `tools/dev-cli/endpoints/workflow/release-pipeline.cs(202)`: `CheckVersionCommand.Handler` has no `Outcome` and
    no `GitHubPackagesFailure`.
  - `tools/dev-cli/endpoints/workflow/ci-artifact-service.cs(129,135,140)`: `PackagesArtifactOutcome` has no
    `Status` and no `Artifact`.
  Fix pass: keep the audit's pins (they are policy, do not revert them). Set those pins in
  `Directory.Packages.props` as the audit left them, read the beta.20 DevCli API (tw-dotnet-inspect), and change
  those call sites to it. Gate: `dotnet run --file tools/dev-cli/dev.cs -- ci` passes. This is a source change
  for the DevCli API only; the TWA0023/0053/0054 findings stay with task 172.
  why: Steven 2026-12-07 "master 171 failed"; launcher session 238ae6bd-c8a4-4ae2-ab79-c907717e47a4
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1b44c256-c0ac-47f3-aa7c-ac3d7477594d, max-turns 500, Done — 2026-12-06T23:50:49Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session GANDA_SESSION 1003399, walk 8d1c1a1644b218feb053f0387f9800dd, effort 3, roster general, round 2, turn cap 200 (cursor uncapped; no --max-turns flag), artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — disposition clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session b9393fc4-2aef-4432-bb6d-273b9d34f19d, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T23:56:41Z

## Results

Pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21, the latest on nuget.org, so `package-pin-currency`
passes. `.editorconfig` turns TWA0023, TWA0053 and TWA0054 off in one block that names cleanup task 172.
The older TWA0023 line in the main TWA list is gone, and `.timewarp/suppression-baseline.json` records
the two new `none` lines (TWA0053, TWA0054), as timewarp-nuru did for its beta.21 bump. The bump also
brought TWA0055 (an override must call its base method). It failed the build at 7 test doubles of
`NavigationManager` whose `NavigateToCore` and `SetNavigationLockState` overrides cannot call base,
because the base methods throw `NotSupportedException`. `.editorconfig` lists those two methods in
`dotnet_diagnostic.TWA0055.exempt_methods`, the same exemption timewarp-architecture uses. The rule
stays on everywhere else. No source files changed.

The audit fix also moved `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` to 4.0.0-beta.20, which renamed four members
the repo's dev CLI reads. `tools/dev-cli/endpoints/workflow/release-pipeline.cs` now reads
`CheckVersionCommand.Handler.LastCheckVersionOutcome` and `GitHubPackageFeedUnreadableException` (were `Outcome` and
`GitHubPackagesFailure`), and `tools/dev-cli/endpoints/workflow/ci-artifact-service.cs` reads
`PackagesArtifactOutcome.PackagesArtifactStatus` and `RunArtifact` (were `Status` and `Artifact`). Behavior is the
same; only the names changed. The audit's pins stay as it left them.

### How to validate

- Smoke: `./bin/dev build`
- Expect: Build succeeded, 0 warnings, 0 errors. No TWA0023, TWA0053, TWA0054 or TWA0055 diagnostics.
- Smoke: `dotnet run --file tools/dev-cli/dev.cs -- ci` on a clean tree
- Expect: `Pipeline SUCCEEDED`; stages assert-version-ssot, build, test, e2e, verify-samples all pass.
- Smoke: `ganda repo audit` (host audit step)
- Expect: `package-pin-currency` green for TimeWarp.SourceGenerators.

Gates:

- `./bin/dev build`: pass (0 warnings, 0 errors). The first run failed with 7 TWA0055 errors in
  tests/timewarp-state-tests/shared/service-state-fixtures.cs and tests/timewarp-state-plus-tests/features/routing/
  (change-route-tests.cs, go-back-repro-tests.cs, go-back-navigation-commit-doubles.cs, push-route-info-tests.cs).
  The `exempt_methods` entry fixed them.
- Tests: no test file was added or edited. The covering suites (timewarp-state-tests, timewarp-state-plus-tests)
  are Fixie projects, not standalone Jaribu runfiles (no `#if !JARIBU_MULTI` guard), and `./bin/dev test`
  takes no file argument, so CI runs them on the pull request.
- `./bin/dev deps check`: not available in this repo's dev CLI.
- Fix pass (DevCli beta.20 API): `dotnet run --file tools/dev-cli/dev.cs -- ci`: pass, exit 0 (stages
  assert-version-ssot, build, test, e2e 12/12, verify-samples pass; CI note written for tree 0f65a050).
  Before the fix it failed with 5 CS1061 errors in release-pipeline.cs and ci-artifact-service.cs.
- Fix pass: `dotnet run --file tools/dev-cli/dev.cs -- self-install` then `./bin/dev build`: pass (0 warnings, 0 errors).

### Review disposition

- Rounds: 2. Round 1 was effort 1, roster general, and clean. Round 2 is effort 3 (894 lines, by-diff), roster general.
- Final counts (round 2): bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix). Round 1 was the same.
- Disposition: **clean**. No wontfix or escalations.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Learnings

- The implementer restatement matches the original task: pin 1.0.0-beta.21, one `none` line per rule in the task 172 block, the old TWA0023 line removed, and no source fixes for those three rules. The TWA0055 `exempt_methods` line and the TWA0053/TWA0054 baseline rows are recorded in Results. The task did not name TWA0055. That is not a misread.
- Round 2 checked the restatement against the original task again. They still match. The DevCli member renames are the fix pass the Session authorized after open-pr localCi failed. That source edit is not a misread, and it does not take on the TWA0023, TWA0053, or TWA0054 cleanup.

## Review

- Round 1: Done
- Round 2: Done
## Notes

Other stale pins the audit names can be bumped in the same change when they build clean.
