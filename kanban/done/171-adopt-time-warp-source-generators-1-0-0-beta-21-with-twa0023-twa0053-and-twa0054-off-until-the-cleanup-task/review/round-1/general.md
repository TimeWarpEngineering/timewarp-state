# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/171-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master` (`.editorconfig`, `Directory.Packages.props`, `.timewarp/suppression-baseline.json`)

## Summary

The change pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21 and turns TWA0023, TWA0053, and TWA0054 off in one `.editorconfig` block under `[*.cs]`. That block matches the task text, including the task 172 comments. The older `TWA0023.severity = none` line in the main list is gone, so each of those three rules has one `none` line. No source file changed. Risk is low. The restatement matches the task. The TWA0055 exemption and the two new baseline rows are deviations the Results record; they are not a misread of the goal.

The suppression baseline adds `TWA0053` and `TWA0054` at count 1 on `.editorconfig`. `TWA0023` stays at 1 because the line moved. The analyzer-suppression ratchet counts a `.severity` of `none`, `silent`, or `suggestion`, and a hand raise of the baseline is what a reviewer is supposed to see. The task names this three-line block as the approved exception. `exempt_methods` is not a severity downgrade, so TWA0055 is not a baseline id.

TWA0055 came in with the bump. Results say the first build failed on 7 overrides in five test files, then `dotnet_diagnostic.TWA0055.exempt_methods` cleared them. Those files contain exactly those 7 overrides (`NavigateToCore` six times, `SetNavigationLockState` once), all on test doubles of `NavigationManager`. Nothing under `source/` overrides those methods. The test double in `go-back-navigation-commit-doubles.cs` says the base `SetNavigationLockState` throws, which is why calling base would break the doubles. The rule stays on for every other method.

Targeted check, not a gate: `strings -el` on `~/.nuget/packages/timewarp.sourcegenerators/1.0.0-beta.21/analyzers/dotnet/cs/timewarp-source-generators.dll`, filtered for `exempt_methods`. Reason: the package readme only shows `dotnet_diagnostic.TWA0055.severity = none`, so the new key might have been ignored and the recorded clean build would not follow. The DLL contains `dotnet_diagnostic.TWA0055.exempt_methods`. `override-calls-base-analyzer.cs` in timewarp-source-generators splits the value on comma and semicolon and matches `Namespace.Type.Method`. Both entries match that form. Not a finding.

The recorded `./bin/dev build` (0 warnings, 0 errors, after the exemption) covers the compile. Results say the Fixie suites were not run here and that CI runs them; no test file was added or edited. Audit is left to the host step, and the checklist leaves that item open. This review did not re-run build, test, or audit. The local package cache tops out at 1.0.0-beta.21, which is the pin the task names.

## Issues

None.
