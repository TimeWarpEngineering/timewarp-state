# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b3a4770730d8675e1c1473c188e02256c016dacf..d1aae230c81b870a027bb8dcdb2bd0225e80caf7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: scripts/coverage.xml:6

Violation. The coverage filter omits a shipped product assembly, timewarp-state-plus.dll. Trigger (produced): every CI run. source/timewarp-state-plus/timewarp-state-plus.csproj sets PackageId but no AssemblyName, so msbuild reports AssemblyName timewarp-state-plus. The first include pattern needs `TimeWarp.State` with a dot, and the second lists only analyzer, analyzer-code-fixes and source-generator, so neither matches. Matching both patterns against the built Release DLLs left timewarp-state-plus.dll as the only product DLL excluded among those checked (the analyzer and generator projects had no DLL in that listing). The client-integration report on disk also has no Plus package, although that DLL is in the suite's output folder. Impact: no report shows any TimeWarp.State.Plus lines, including the one from timewarp-state-plus-tests, whose purpose is to test that library. The task asks for coverage that describes the product, and work.md says the filter selects product assemblies. The run-wide zero-lines guard in scripts/test.cs does not catch it, because other suites cover other assemblies. Fix: add `plus` to the alternation on line 6: `timewarp-state-(analyzer|analyzer-code-fixes|plus|source-generator)`. Do not rename the assembly for this. Then collect timewarp-state-plus-tests once and record in work.md that its report contains the timewarp-state-plus package with covered lines. Recurrence: a check that every source project's AssemblyName matches the filter would catch the next kebab-named assembly; optional here.

## Reviewer summary

Round 1 found one bug. CI now collects Cobertura reports from the nine Fixie unit suites, and the end-to-end collector, its directory reset and the coverlet package are gone, as the task asks. But the module filter in scripts/coverage.xml leaves out timewarp-state-plus.dll, so the shipped TimeWarp.State.Plus library would never appear in the coverage artifact, and nothing would fail to show it.

Checks I ran (no build, test suite, audit or hooks):
- One targeted dotnet-coverage command, wrapping a child script that exits 3, to check that a failing suite still fails the run. The implementer's injected failure replaced the collector itself, so it did not show this. The collector returned 3, so failures do propagate.
- Read-only checks of assembly names, the filter patterns against the built Release DLLs, and the two coverage reports already on disk.

The implementer's restatement matches the task; there is no misread. I added a Review section to work.md.

Risks and follow-ups:
- The recorded results cover three suites (telemetry, architecture, client integration). The other six under the collector, and the Playwright run, are left to CI.
- The recorded audit now warns on ci-code-coverage because that check does not recognize the Fixie wrapper. That is a gap in the ganda check, not a defect in this change.

## Reviewer detail

fix pass needed for open findings M1
