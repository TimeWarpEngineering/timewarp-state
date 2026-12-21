# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state.
Filter: TimeWarp*
Outdated:
  TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13 (library: source/timewarp-state-devtools/timewarp-state-devtools.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only: PrivateAssets=all on source/timewarp-state-devtools/timewarp-state-devtools.csproj)
  TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only: tools/dev-cli/Directory.Build.props)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 12.0.0-beta.24 to 12.0.0-beta.25 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261221T174011Z-90a06e
- Wave plan: release 12.0.0-beta.25
