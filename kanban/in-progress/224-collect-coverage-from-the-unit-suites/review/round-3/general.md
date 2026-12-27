# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 89955ddeb964b6ff19048cee5da4c4bcfa7b7602..c826d1cce31e9d75b812d91c96a77e9d09ac97c5
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: scripts/coverage.xml:6

Violation, fixed in 6171a968. The coverage filter omitted the shipped product assembly timewarp-state-plus.dll. The include pattern now matches it, and round 2 confirmed 554 distinct covered lines in the timewarp-state-plus package. The round 3 delta does not touch this file.

### M2 — Severity: bug — Status: fixed

- Location: scripts/run-test-app.cs:49

Violation, fixed in e014a57f. After the Amuru beta.19 bump the script still called DotNet.Run().WithProject(...) and failed to compile with CS1061. It now uses WithTarget(RunTarget.Project(...)) and WithLaunchProfile("http"). Targeted command: `dotnet build scripts/run-test-app.cs`. Reason: confirm that the build that failed in round 2 now compiles. Result: it succeeded. The same commit fixes scripts/build.cs:84, which passed the verbosity as a string (CS1503). work.md records a passing compile of all six runfiles, and their restore files on disk resolve to beta.19.

## Reviewer notes

Reviewed the delta 89955dde..c826d1cc: two product edits, in scripts/run-test-app.cs and scripts/build.cs, plus the updated work.md record. Also checked the other files that use Amuru.

M2 is resolved. The script uses the beta.19 target and launch-profile calls, and the http profile exists in launchSettings.json. The targeted compile that failed in round 2 now succeeds. work.md also records a smoke run that returned HTTP 200 on port 5058.

The scripts/build.cs change swaps a string for the Verbosity.Minimal enum and keeps the same verbosity. No other WithVerbosity call and no remaining DotNet.Run().WithProject call exists in scripts, tools, tests or source.

The record covers the change: all six runfiles have a compile recorded, and the restore files on disk confirm they resolved to beta.19. The restatement still matches the task. Conclusion: no open findings.
