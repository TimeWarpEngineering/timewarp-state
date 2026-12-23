# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state

## Description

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

## Session

- Minted by ganda task wave run 20261223T000515Z-1aec6b
- Wave plan: release 12.0.0-beta.26

## Resume note

2026-12-23

```text
Resume existing parked task 184 after ceiling task 185 merged in PR 715. Merge latest origin/master into the same claimed task branch without rebasing. Resolve overlap with the already-landed YamlDotNet 18.1.2 DevTools.Hosting pin and nuspec allow-list, keeping that working prerequisite once. Explicitly restore Microsoft.CodeAnalysis.Analyzers, Microsoft.CodeAnalysis.CSharp, and Microsoft.CodeAnalysis.CSharp.Workspaces to 5.12.0, as the new sdk-roslyn ceiling prevents future 5.13 offers but does not revert staged stale pins. Retain compatible runtime updates, including OpenTelemetry 1.22.0 and Aspire.Hosting and Aspire.Hosting.Dotnet 17.0.2, plus audit fixes and beta.26 as dictated by audit. No discretionary bump or release. Verify fresh scoped dry run, full local CI, build/tests/audit, then review, GitHub CI and merge. Do not launch a duplicate walk.
```
