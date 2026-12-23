## Goal (implementer restatement)

- Cap State compiler tooling at the SDK Roslyn version
- Configure `Microsoft.CodeAnalysis.*=sdk-roslyn` in the repository NuGet update ceiling configuration. Keep the requested scope focused.
- Run a fresh scoped NuGet outdated dry run and document the held version.
- Run the State build and analyzer, code-fix, and source-generator tests using the pinned SDK. Verify the 5.12 consumer floor remains covered.
- Run the repository audit and retain its baseline fixes. Record commands and results in work.md.
This task removes the recurring update blocker for task 184. Keep package version decisions to the normal audit policy. No release or refresh execution in this task.

- Fold the scoped direct YamlDotNet 18.1.2 central/package reference for DevTools.Hosting into 185 to clear existing NU1903 on 18.1.0.
- Merge latest master, keep the Microsoft.CodeAnalysis.* sdk-roslyn ceiling, retain audit --fix baseline, rerun full build and tests, document why the prerequisite is here, and walk through CI and merge.
- Leave OpenTelemetry and Aspire updates to 184. No release.

## Session

- 2026-12-23 · Task 185 implementation, SDK 11.0.101.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-23T01:02:07Z

- 2026-12-23 · Resumed after the original NU1903 restore failure. Integrated origin/master at 8b74524b. Task 184's branch contained the conditional reference but lacked the central version entry, so the resume note supplied 18.1.2. The generated Hosting nuspec declares this dependency, which requires a matching Hosting allow-list entry for dev pack.
- The first audit removed the central version when the conditional reference lived in Directory.Packages.props. Moved the direct reference to DevTools.Hosting.csproj so the audit can identify its consumer. Retained the audit updates to Amuru, Nuru and Terminal.
- Reinstalled the CLI with `dotnet run --file tools/dev-cli/dev.cs -- self-install` after the allow-list change. Kept the audit baseline at 12.0.0-beta.26.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T01:17:05Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad5e9b84-e15e-4288-a486-e01a5f8b3c7a, max-turns 80, artifacts verdict.json — 2026-12-23T01:18:29Z

## Results

Cap Microsoft.CodeAnalysis.* updates at the SDK compiler version. SDK 11.0.101 holds Analyzers, CSharp and CSharp.Workspaces at 5.12.0 and defers 5.13.0. A direct YamlDotNet 18.1.2 reference scoped to DevTools.Hosting clears NU1903 in Hosting, DevTools tests and the telemetry apphost. The Hosting package allow-list includes that dependency. Aspire and OpenTelemetry remain unchanged.

### How to validate

- Smoke — With SDK 11.0.101, run the scoped dry run, build and Fixie projects below, then audit.
- Expect — The compiler stays at 5.12.0 without CS9057. Hosting, DevTools tests and the telemetry apphost resolve YamlDotNet 18.1.2 without NU1903. Confirmed in project.assets.json.
- `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --dry-run --no-cache` passed. All six matches were current under the ceiling.
- `./bin/dev build` passed with zero warnings and errors, including after the CLI update.
- `dotnet tool run fixie timewarp-state-analyzer-tests` passed 93 tests including code fixes.
- `dotnet tool run fixie timewarp-state-source-generator-tests` passed 188 tests.
- `dotnet tool run fixie timewarp-state-devtools-tests` passed 155 tests including the out-of-tree AppHost.
- `dotnet tool run fixie timewarp-state-tests` passed 173 with one intentional skip, including coverage of PinRoslynAtTheConsumerCompilerFloor in packaging/nuspec-dependency-allow-list-tests.cs. These are Fixie projects without standalone Jaribu runfiles.
- `ganda repo audit --fix` passed all 44 checks with zero warnings. Verified Directory.Packages.props stayed byte-identical on the final pass.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at 58e9de03.
- Counts: bug 0, suggestion 0, nit 0. Open 0.
- Disposition: `clean`. Review files: `review/review-framework.md`, `review/round-1/`.
- The restatement matches the task and its resume note. The blocker below is resolved by the YamlDotNet 18.1.2 pin.

## Blocked

2026-12-23: Apply the scoped YamlDotNet 18.1.2 dependency fix documented in task 184, or authorize it on task 185, then rerun the State build. https://github.com/advisories/GHSA-r5w3-c3gf-w53h

- https://github.com/advisories/GHSA-r5w3-c3gf-w53h

## Review

- Round 1: Done
