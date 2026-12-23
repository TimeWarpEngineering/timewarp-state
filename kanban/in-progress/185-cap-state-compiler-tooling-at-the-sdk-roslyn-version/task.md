# Cap State compiler tooling at the SDK Roslyn version

## Description

Task 184 reproduced CS9057 after upgrading Microsoft.CodeAnalysis.Analyzers, Microsoft.CodeAnalysis.CSharp, and Microsoft.CodeAnalysis.CSharp.Workspaces from 5.12.0 to 5.13.0. The pinned SDK 11.0.101 hosts Roslyn 5.12. Shipped analyzers and generators execute in the SDK compiler host. Follow the SourceGenerators 061 sdk-roslyn ceiling precedent.

## Checklist

- [x] Configure `Microsoft.CodeAnalysis.*=sdk-roslyn` in the repository NuGet update ceiling configuration. Keep the requested scope focused.
- [x] Run a fresh scoped NuGet outdated dry run and document the held version.
- [ ] Run the State build and analyzer, code-fix, and source-generator tests using the pinned SDK. Verify the 5.12 consumer floor remains covered.
- [x] Run the repository audit and retain its baseline fixes. Record commands and results in work.md.

## Session

- Created: 01a298f1-c3b6-74d3-bd0e-a36f0d16333c (2026-12-23)

## Notes

This task removes the recurring update blocker for task 184. Keep package version decisions to the normal audit policy. No release or refresh execution in this task.

## Resume note

2026-12-23

```text
Resume this same parked ceiling task. The user-authorized State recovery includes the necessary safe YamlDotNet patch already proven in parked task 184. Fold that prerequisite into 185 so it can pass full build and CI: copy only the scoped direct YamlDotNet 18.1.2 central/package reference from the 184 branch for DevTools.Hosting to clear existing NU1903 on 18.1.0. Merge latest master, keep the Microsoft.CodeAnalysis.* sdk-roslyn ceiling, retain audit --fix baseline, rerun full build and tests, document why the prerequisite is here, and walk through CI and merge. Leave 184s OpenTelemetry and Aspire updates to 184. No release.
```
