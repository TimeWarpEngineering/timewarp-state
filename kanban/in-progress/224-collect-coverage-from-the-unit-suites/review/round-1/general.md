# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b3a4770730d8675e1c1473c188e02256c016dacf..d1aae230c81b870a027bb8dcdb2bd0225e80caf7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: scripts/coverage.xml:6

Violation. The coverage filter omits a shipped product assembly, timewarp-state-plus.dll. Trigger (produced): every CI run. source/timewarp-state-plus/timewarp-state-plus.csproj sets PackageId but no AssemblyName, so msbuild reports AssemblyName timewarp-state-plus. The first include pattern needs `TimeWarp.State` with a dot, and the second lists only analyzer, analyzer-code-fixes and source-generator, so neither matches. Matching both patterns against the built Release DLLs left timewarp-state-plus.dll as the only product DLL excluded among those checked (the analyzer and generator projects had no DLL in that listing). The client-integration report on disk also has no Plus package, although that DLL is in the suite's output folder. Impact: no report shows any TimeWarp.State.Plus lines, including the one from timewarp-state-plus-tests, whose purpose is to test that library. The task asks for coverage that describes the product, and work.md says the filter selects product assemblies. The run-wide zero-lines guard in scripts/test.cs does not catch it, because other suites cover other assemblies. Fix: add `plus` to the alternation on line 6: `timewarp-state-(analyzer|analyzer-code-fixes|plus|source-generator)`. Do not rename the assembly for this. Then collect timewarp-state-plus-tests once and record in work.md that its report contains the timewarp-state-plus package with covered lines. Recurrence: a check that every source project's AssemblyName matches the filter would catch the next kebab-named assembly; optional here.

## Reviewer notes

Reviewed the full diff at d1aae230 against the task and the implementer's restatement: scripts/test.cs, scripts/coverage.xml, scripts/e2e.cs, scripts/e2e-tests.cs, the workflow, the tool manifest, the coverlet package removal and the recorded results.

Sound: the restatement matches the task. No coverlet reference remains outside kanban history and old release notes. COLLECT_UNIT_COVERAGE is set on the pipeline step, and I saw nothing in dev test that clears it before scripts/test.cs runs. Each old report is deleted before its suite runs, so a missing report fails on load. The upload glob matches the file names the script writes, and artifacts/ is git-ignored. Test assemblies named *.Tests.dll are excluded, and the kebab-named test assemblies match no include pattern.

Targeted command: `dotnet tool run dotnet-coverage -- collect --settings scripts/coverage.xml --output-format cobertura --output <temp file> bash <script that exits 3>`. Reason: the recorded injected failure replaced the collector, so it did not prove that a failing child's exit code survives it. The command exited 3, so a failing suite still fails CI.

Not sound: the include patterns miss timewarp-state-plus.dll (M1).

Conclusion: the approach is right, and one filter fix is needed before approval.
