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
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1d346834-38a5-4c2c-ad7a-c0c3e3647148, max-turns 80, artifacts verdict.json — 2026-12-31T12:27:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T12:32:35Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T12:37:24Z

## Results

Updated TimeWarp.Mediator and TimeWarp.Mediator.Generators together from 15.0.0-beta.13 to 15.0.0-beta.14 so the telemetry library and development hosts use the same release. Set the TimeWarp.State package version to 12.0.0-beta.28 for the release wave. Mediator beta.14 registers handlers through constructor factories, which leave ImplementationType null and hide missing dependencies from ValidateOnBuild. Both host tests now check a known handler by ServiceType and resolve every concrete library registration from AddGeneratedMediator in a scope, covering hosts without Redux DevTools or persistence. The Plus host also resolves the telemetry handlers without calling AddTimeWarpStateTelemetry.

### How to validate

- Smoke — Run `./bin/dev build`. Expect a clean build. Passed with 0 warnings and 0 errors. The first fix-pass build flagged TWA0023 in the new queries. `ganda repo fix TWA0023 --dry-run` found no code fix and reported NU1008 in an archived task 140 spike. Renamed both lambda parameters to serviceDescriptor by hand before the successful rebuild.
- The two host tests are Fixie tests without standalone JARIBU_MULTI guards. Smoke each project after the Release build. Expect both hosts to resolve their handlers and no failures.
- `tests/timewarp-state-tests/architecture/add-timewarp-state-blazor-tests.cs` — `dotnet vstest tests/timewarp-state-tests/bin/Release/net11.0/timewarp-state-tests.dll` passed 197, skipped SkipExample.
- `tests/timewarp-state-plus-tests/features/persistence/plus-host-tests.cs` — `dotnet vstest tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll` passed all 73, including the Plus host with the M4 telemetry assertion in fix pass 3.
- `dotnet vstest tests/client-integration-tests/bin/Release/net11.0/Client.Integration.Tests.dll` passed 76, skipped SkipExample.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failures and 7 warnings covering code style, build settings, coverage, ignore scope, workflow permissions and settings, and unmatched paths.
- Smoke — Run `dotnet restore samples/netwasm/probe.csproj`. Expect both Mediator packages at 15.0.0-beta.14 in the probe's `obj/project.assets.json`. Verified both entries and the runtime package in the telemetry project's assets.

### Fix pass

- M1 and M2 addressed by exercising the factories in both hosts and correcting the Design notes. M3 addressed by running all three test projects that call AddGeneratedMediator.
- M4 addressed by excluding only the test assembly from the Plus host query and requiring InitializedStateSnapshotHandler. This includes closed TelemetryBehavior registrations without maintaining a list of library assemblies.

### Review

- Round 1, effort 1, roster `general`, commit 37dae161: 2 open bugs (M1, M2), 1 open suggestion (M3), 0 nits. No disposition yet; a fix pass is needed.
- M1: Mediator beta.14 registers generated handlers through factories, so `ImplementationType` is null and `PlusHostTests.Should_.ValidateOnBuild_Without_Persistence` fails at `plus-host-tests.cs:34`.
- M2: `ValidateOnBuild` no longer sees missing handler dependencies, so the two host validation tests lost that coverage and their Design text is wrong.
- M3: `How to validate` says tests did not apply. They do.
- The reviewer ran one targeted command for M1, with no build: `dotnet vstest tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll --TestCaseFilter:'FullyQualifiedName~ValidateOnBuild_Without_Persistence'`. The Fixie adapter ignored the filter and ran the whole project: 1 failed, 72 passed.
- Findings: `review/round-1/merged.md`.
- Round 2, effort 2, roster `general`, commit ce248460: M1, M2 and M3 fixed; 1 new open bug (M4). No disposition yet; a fix pass is needed.
- M4: the Plus host test's assembly list leaves out TimeWarp.State.Telemetry, so 15 generated telemetry registrations that beta.13 validated are no longer checked, and "every concrete library registration" above is not yet true.
- Round 2 ran no build or tests. The reviewer decompiled the existing test binaries and the beta.13 and beta.14 generators to compare registrations.
- Findings: `review/round-2/merged.md`.
- Round 3, effort 1, roster `general`, commit badd0c23: M4 fixed in 8ba08c60; no new findings. Round 3 ran no build or tests.
- Final counts: 3 bugs fixed (M1, M2, M4), 1 suggestion fixed (M3), 0 open, 0 wontfix.
- Disposition: clean, after 3 rounds.
- Findings: `review/round-3/merged.md`. Framework: `review/review-framework.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
