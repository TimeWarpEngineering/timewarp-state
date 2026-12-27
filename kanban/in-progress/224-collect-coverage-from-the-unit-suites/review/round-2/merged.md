# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d1aae230c81b870a027bb8dcdb2bd0225e80caf7..89955ddeb964b6ff19048cee5da4c4bcfa7b7602
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: scripts/coverage.xml:6

Violation, fixed in 6171a968. The coverage filter omitted the shipped product assembly timewarp-state-plus.dll. Line 6 now has `plus` in the alternation, and the assembly was not renamed. The report artifacts/coverage/timewarp-state-plus-tests.cobertura.xml contains the timewarp-state-plus package with 554 distinct covered lines (line rate 0.658), which matches work.md. The two include patterns now match the assembly name of every project under source/.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: scripts/run-test-app.cs:49

Violation. The Amuru bump in this fix pass breaks a current caller. Trigger (produced): run `dotnet run --file ./scripts/run-test-app.cs`, the command claude.md:34 gives for starting the test app. Directory.Packages.props moves TimeWarp.Amuru from 3.0.0-beta.18 to 3.0.0-beta.19, where the DotNet.Run() builder takes its target through WithTarget(RunTarget...). The dev CLI call sites were adapted, but this script still calls DotNet.Run().WithProject(...). Targeted command: `dotnet build scripts/run-test-app.cs`. Reason: the script uses the changed builder and no compile of it is recorded. Result: scripts/run-test-app.cs(49,10): error CS1061, 'DotNetRunBuilder' does not contain a definition for 'WithProject'. Impact: the documented local run command fails to compile, and ./bin/dev build passed without catching it. Fix: pass the project through WithTarget with the RunTarget form for a project (I did not confirm that factory's name), and keep the launch-profile arguments working. Then compile every scripts/ runfile that uses Amuru against beta.19 (test.cs, e2e.cs with its included files, build.cs, clean.cs, package.cs, run-test-app.cs) and record the results in work.md. The cached restores found for test.cs and e2e.cs, which CI runs, still use beta.18. Recurrence: a step in dev build or the audit that compiles the scripts/ runfiles would catch this on the next bump; optional here.

## Reviewer summary

Round 2 reviewed the fix pass (dfc83f4b..89955dde). M1 is fixed, and there is one new bug, M2.

M1: scripts/coverage.xml now matches timewarp-state-plus.dll. I parsed the timewarp-state-plus-tests report on disk. It contains the timewarp-state-plus package with 554 distinct covered lines (65.8%), the same numbers work.md records. The filter now matches the assembly name of every project under source/.

M2: the fix pass also took the audit's package updates, including TimeWarp.Amuru beta.18 to beta.19. That release changed the `dotnet run` builder. The three dev CLI call sites were adapted, but scripts/run-test-app.cs was not, and it no longer compiles. claude.md gives that script as the command to run the test app.

I ran one targeted command, `dotnet build scripts/run-test-app.cs`, because the script calls the changed builder and no compile of it was recorded. It failed with CS1061. I ran no full build, test suite, audit or hooks.

Risk: work.md records no compile of any scripts/ runfile after the bump. The cached restores I found for scripts/test.cs and scripts/e2e.cs, which CI runs, still use beta.18. Neither calls the changed builder, so I have no evidence that they break, but the fix pass should compile them and record it.

The implementer's restatement matches the task, so there is no misread. I added the round 2 status to the Review section of work.md.

## Reviewer detail

fix pass needed for open findings M2
