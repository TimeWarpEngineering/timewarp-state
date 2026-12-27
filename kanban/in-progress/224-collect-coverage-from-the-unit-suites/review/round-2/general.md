# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d1aae230c81b870a027bb8dcdb2bd0225e80caf7..89955ddeb964b6ff19048cee5da4c4bcfa7b7602
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: scripts/coverage.xml:6

Violation, fixed in 6171a968. The coverage filter omitted the shipped product assembly timewarp-state-plus.dll. Line 6 now has `plus` in the alternation, and the assembly was not renamed. The report artifacts/coverage/timewarp-state-plus-tests.cobertura.xml contains the timewarp-state-plus package with 554 distinct covered lines (line rate 0.658), which matches work.md. The two include patterns now match the assembly name of every project under source/.

### M2 — Severity: bug — Status: open

- Location: scripts/run-test-app.cs:49

Violation. The Amuru bump in this fix pass breaks a current caller. Trigger (produced): run `dotnet run --file ./scripts/run-test-app.cs`, the command claude.md:34 gives for starting the test app. Directory.Packages.props moves TimeWarp.Amuru from 3.0.0-beta.18 to 3.0.0-beta.19, where the DotNet.Run() builder takes its target through WithTarget(RunTarget...). The dev CLI call sites were adapted, but this script still calls DotNet.Run().WithProject(...). Targeted command: `dotnet build scripts/run-test-app.cs`. Reason: the script uses the changed builder and no compile of it is recorded. Result: scripts/run-test-app.cs(49,10): error CS1061, 'DotNetRunBuilder' does not contain a definition for 'WithProject'. Impact: the documented local run command fails to compile, and ./bin/dev build passed without catching it. Fix: pass the project through WithTarget with the RunTarget form for a project (I did not confirm that factory's name), and keep the launch-profile arguments working. Then compile every scripts/ runfile that uses Amuru against beta.19 (test.cs, e2e.cs with its included files, build.cs, clean.cs, package.cs, run-test-app.cs) and record the results in work.md. The cached restores found for test.cs and e2e.cs, which CI runs, still use beta.18. Recurrence: a step in dev build or the audit that compiles the scripts/ runfiles would catch this on the next bump; optional here.

## Reviewer notes

Reviewed the delta dfc83f4b..89955dde: the coverage filter, the package pins, the three dev CLI edits and the updated work.md record. Also checked the callers the Amuru bump reaches.

M1 is resolved. The filter matches the Plus assembly, and the report on disk confirms the recorded 554 covered lines. The filter now covers every project under source/.

The package pin updates come from ganda repo audit --fix, which is the intended baseline, so they are not a finding in themselves. The test, e2e and artifact-download edits in the dev CLI follow the new Amuru API, and the build and self-install are recorded as passing after them.

The bump was not carried into scripts/. scripts/run-test-app.cs still calls DotNet.Run().WithProject and fails to compile with CS1061 (M2). I confirmed that with one targeted command, `dotnet build scripts/run-test-app.cs`. No other script calls DotNet.Run(), but no compile of any script against beta.19 is recorded.

The restatement still matches the task. Conclusion: the coverage work is sound, and one caller needs fixing before approval.
