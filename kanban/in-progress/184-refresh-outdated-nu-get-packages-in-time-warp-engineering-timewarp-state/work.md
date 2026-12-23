## Goal (implementer restatement)

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state.
Filter: (all)
Outdated:
  TimeWarp.Amuru 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru 4.0.0-beta.26 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.26 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Terminal 2.0.0-beta.9 -> 2.0.0-beta.10 (dev-only: tools/dev-cli/Directory.Build.props)
  Microsoft.CodeAnalysis.Analyzers 5.12.0 -> 5.13.0 (dev-only: PrivateAssets=all on Directory.Build.props)
  Microsoft.CodeAnalysis.CSharp 5.12.0 -> 5.13.0 (dev-only: PrivateAssets=all on source/timewarp-state-analyzer/timewarp-state-analyzer.csproj)
  Microsoft.CodeAnalysis.CSharp.Workspaces 5.12.0 -> 5.13.0 (dev-only: PrivateAssets=all on source/timewarp-state-analyzer-code-fixes/timewarp-state-analyzer-code-fixes.csproj)
  Microsoft.Playwright.MSTest.v4 1.65.2 -> 1.66.1 (dev-only: tests/test-app-end-to-end-tests/test-app-end-to-end-tests.csproj)
  OpenTelemetry 1.21.0 -> 1.22.0 (library: source/timewarp-state-devtools-export/timewarp-state-devtools-export.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  OpenTelemetry.Extensions.Hosting 1.21.0 -> 1.22.0 (dev-only: samples/04-telemetry/server/sample-04-server/sample-04-server.csproj)
  OpenTelemetry.Exporter.OpenTelemetryProtocol 1.21.0 -> 1.22.0 (dev-only: samples/04-telemetry/server/sample-04-server/sample-04-server.csproj)
  Aspire.Hosting 17.0.1 -> 17.0.2 (library: source/timewarp-state-devtools-hosting/timewarp-state-devtools-hosting.csproj has no PrivateAssets=all)
  Aspire.Hosting.AppHost 17.0.1 -> 17.0.2 (dev-only: samples/04-telemetry/apphost/sample-04-apphost.csproj)
  Aspire.Hosting.Dotnet 17.0.1 -> 17.0.2 (library: source/timewarp-state-devtools-hosting/timewarp-state-devtools-hosting.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 12.0.0-beta.25 to 12.0.0-beta.26 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

### Resume instructions

- Resume existing parked task 184 after ceiling task 185 merged in PR 715.
- Merge latest origin/master into the same claimed task branch without rebasing.
- Resolve overlap with the already-landed YamlDotNet 18.1.2 DevTools.Hosting pin and nuspec allow-list, keeping that working prerequisite once.
- Explicitly restore Microsoft.CodeAnalysis.Analyzers, Microsoft.CodeAnalysis.CSharp, and Microsoft.CodeAnalysis.CSharp.Workspaces to 5.12.0, as the new sdk-roslyn ceiling prevents future 5.13 offers but does not revert staged stale pins.
- Retain compatible runtime updates, including OpenTelemetry 1.22.0 and Aspire.Hosting and Aspire.Hosting.Dotnet 17.0.2, plus audit fixes and beta.26 as dictated by audit.
- No discretionary bump or release.
- Verify fresh scoped dry run, full local CI, build/tests/audit, then review, GitHub CI and merge.
- Do not launch a duplicate walk.

## Session

- Fix pass 2 addresses M1 by reading the Aspire.Hosting.AppHost pin from Directory.Packages.props when generating the consumer.

- 2026-12-23 — Resume task 184 after PR #715. The host owns review, GitHub CI and PR merge.

- 2026-12-23 — Refresh the 15 central pins and the source prerelease version for wave 20261223T000515Z-1aec6b.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-23T00:35:46Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T01:55:51Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 4193db4d-4df9-4385-88f0-b4a81bf097ca, max-turns 80, artifacts verdict.json — 2026-12-23T01:57:34Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T02:12:30Z

## Previous attempt

Updated all 15 requested package pins and set the source version to 12.0.0-beta.26. Added a YamlDotNet 18.1.2 reference scoped to DevTools.Hosting because Aspire 17.0.2 resolves 18.1.0 (GHSA-r5w3-c3gf-w53h). Restore now succeeds. The requested Roslyn 5.13.0 upgrade prevents the SDK 11.0.101 compiler from loading the shipped source generator. Task 157 documents the 5.12.0 consumer compiler floor. Keeping that floor for shipped tooling requires a change to the requested pins.

### Previous gate results

- Smoke — Run `./bin/dev build` with the supported SDK and inspect the hosting, telemetry AppHost and DevTools test project assets.
- Expect — All three resolve YamlDotNet 18.1.2 and the build loads the generator without CS9057.
- `./bin/dev build` initially failed on NU1903 in those three projects. After the YamlDotNet fix all three resolved 18.1.2 and compilation failed on CS9057 in timewarp-state (generator 5.13.0.0, compiler 5.12.0.0).
- No test files or production types changed. No file tests ran.
- `ganda repo audit --fix` passed all 44 checks with zero warnings.
- `ganda repo fix NU1903 --dry-run` found no fix and proposed zero changes. It exited 1 because the archived task 140 spike declares an inline Roslyn version (NU1008).
- `ganda repo fix CS9057 --dry-run` exited 0 with the same spike warning and no code fix. The scan reported zero remaining, but the compiler rejected the generator during the build.

## Blocked

2026-12-23: Allow the shipped analyzer, code fixes and source generator to retain Roslyn 5.12.0, or provide a supported SDK with Roslyn 5.13 and approve raising the consumer compiler floor.

## Results

Updated OpenTelemetry to 1.22.0, Aspire.Hosting and its companion packages to 17.0.2, and Microsoft.Playwright.MSTest.v4 to 1.66.1. Restored the three Roslyn pins to 5.12.0 so the SDK can load the shipped generator. The branch retains PR #715’s single YamlDotNet 18.1.2 hosting reference and nuspec allowance, the requested TimeWarp tool versions and 12.0.0-beta.26. The packaged DevTools consumer now reads Aspire.Hosting.AppHost from Directory.Packages.props so it tracks the sample AppHost.

### How to validate

- Smoke — Run the scoped NuGet check and build below, then run the local PR pipeline and inspect the restored hosting, telemetry AppHost and DevTools test assets.
- Expect — The SDK ceiling defers Roslyn 5.13.0, the generator loads without CS9057, all three assets resolve YamlDotNet 18.1.2, and the packaged samples build.
- `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --dry-run --no-cache` passed. All six matches were current and the three incompatible upgrades were deferred.
- `./bin/dev build` passed with zero warnings and zero errors. All three asset files confirmed YamlDotNet 18.1.2.
- Fix pass 2 — `./bin/dev build` passed with zero warnings and errors after renaming the XML parameter to xElement. `ganda repo fix TWA0023 --dry-run` reported one diagnostic and no code fix, with the known archived task 140 spike warning.
- `tests/timewarp-state-devtools-tests/packaged-devtools-app-tests.cs` has no `#if !JARIBU_MULTI` guard. CI runs the Fixie test. Expect the generated consumer to build with Aspire.Hosting.AppHost 17.0.2 and serve the inspector from the packed app.
- `ganda repo audit --fix` passed all 44 checks with zero warnings on both the initial update and fix pass 2.
- `./bin/dev workflow --mode pr` passed version validation, clean build, tests, all 12 browser tests and sample verification. The test summaries reported 778 passes including browser and sample checks, with four SkipExample skips.

### Review

- Fix pass 2 addressed M1 by removing the duplicate version literal. The local PR pipeline result above predates this fix.

- Round 1, effort 1, roster `general`, commit fd057c99: 1 open suggestion (M1), 0 bugs, 0 nits. M1: `packaged-devtools-app-tests.cs:100` still pinned Aspire.Hosting.AppHost 17.0.1.
- Round 2, effort 1, roster `general`, commit ab81e45a: M1 fixed, no new findings. Final counts: 0 open, 1 fixed, 0 wontfix.
- Disposition: `clean`.
- The packaged DevTools consumer test has no recorded run since the fix. GitHub CI is its first full run.
- Records: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
