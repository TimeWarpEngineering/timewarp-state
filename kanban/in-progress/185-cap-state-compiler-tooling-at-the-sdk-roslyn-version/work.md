## Goal (implementer restatement)

- Cap State compiler tooling at the SDK Roslyn version
- Configure `Microsoft.CodeAnalysis.*=sdk-roslyn` in the repository NuGet update ceiling configuration. Keep the requested scope focused.
- Run a fresh scoped NuGet outdated dry run and document the held version.
- Run the State build and analyzer, code-fix, and source-generator tests using the pinned SDK. Verify the 5.12 consumer floor remains covered.
- Run the repository audit and retain its baseline fixes. Record commands and results in work.md.
This task removes the recurring update blocker for task 184. Keep package version decisions to the normal audit policy. No release or refresh execution in this task.

## Session

- 2026-12-23 · Task 185 implementation, SDK 11.0.101.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-23T01:02:07Z

## Results

The repository now caps Microsoft.CodeAnalysis.* updates at the pinned SDK's Roslyn version. SDK 11.0.101 selects 5.12.0 and defers 5.13.0 for Analyzers, CSharp and CSharp.Workspaces. Both focused suites resolved Microsoft.CodeAnalysis.CSharp/5.12.0 in project.assets.json and passed. The full build remains blocked during restore by a separate YamlDotNet advisory.

### How to validate

- Smoke — Run the scoped dry run, build and two Fixie suites below with SDK 11.0.101. Run the audit last.
- Expect — The three compiler pins stay at 5.12.0, the generator loads without CS9057, both suites pass and the audit is clean.
- `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --dry-run --no-cache` passed. All six matches were current under the ceiling, including BannedApiAnalyzers 5.6.0 and both testing packages at 1.1.4.
- `./bin/dev build` failed on NU1903 for transitive YamlDotNet 18.1.0 in DevTools.Hosting, DevTools tests and the telemetry apphost ([advisory](https://github.com/advisories/GHSA-r5w3-c3gf-w53h)). Task 184 documents the scoped 18.1.2 fix. This task excludes the refresh and the audit did not change that dependency.
- `dotnet tool restore` succeeded after both initial Fixie invocations reported the missing local tool. These are Fixie projects with no individual Jaribu runfiles.
- `dotnet tool run fixie timewarp-state-analyzer-tests` passed 93 tests including code fixes.
- `dotnet tool run fixie timewarp-state-source-generator-tests` passed 188 tests.
- `ganda repo audit --fix` passed 44 checks with no warnings or failures. Retained the source version baseline of 12.0.0-beta.26.

## Blocked

2026-12-23: Apply the scoped YamlDotNet 18.1.2 dependency fix documented in task 184, or authorize it on task 185, then rerun the State build. https://github.com/advisories/GHSA-r5w3-c3gf-w53h

- https://github.com/advisories/GHSA-r5w3-c3gf-w53h
