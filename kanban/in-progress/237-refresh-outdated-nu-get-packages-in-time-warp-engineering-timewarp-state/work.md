## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state.
- Filter: TimeWarp.Mediator*
- TimeWarp.Mediator 15.0.0-beta.13 -> 15.0.0-beta.14 (library: source/timewarp-state-telemetry/timewarp-state-telemetry.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator.Generators 15.0.0-beta.13 -> 15.0.0-beta.14 (dev-only: samples/netwasm/probe.csproj)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set `<Version>` in source/Directory.Build.props from 12.0.0-beta.27 to 12.0.0-beta.28 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implementation on 2026-12-31 for wave 20261231T120234Z-bfd3f2.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T12:24:08Z

## Results

Updated TimeWarp.Mediator and TimeWarp.Mediator.Generators together from 15.0.0-beta.13 to 15.0.0-beta.14 so the telemetry library and development hosts use the same release. Set the TimeWarp.State package version to 12.0.0-beta.28 for the release wave.

### How to validate

- Smoke — Run `./bin/dev build`. Expect a clean build. Passed with 0 warnings and 0 errors. No new diagnostic IDs required code fixes.
- Targeted tests did not apply because only package and version properties changed. CI runs the full suite.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failures and 7 warnings covering code style, build settings, coverage, ignore scope, workflow permissions and settings, and unmatched paths.
- Smoke — Run `dotnet restore samples/netwasm/probe.csproj`. Expect both Mediator packages at 15.0.0-beta.14 in the probe's `obj/project.assets.json`. Verified both entries and the runtime package in the telemetry project's assets.
