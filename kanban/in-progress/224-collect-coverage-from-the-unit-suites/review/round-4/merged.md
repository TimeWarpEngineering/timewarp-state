# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: b3a4770730d8675e1c1473c188e02256c016dacf..fbc61e241760e27f45f1b6a36f035e78871f7d19
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: scripts/coverage.xml:6

Violation, fixed in 6171a968. The coverage filter omitted the shipped product assembly timewarp-state-plus.dll. The include pattern now matches it, and round 2 confirmed 554 distinct covered lines in the timewarp-state-plus package. The round 4 delta does not touch this file.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: scripts/run-test-app.cs:49

Violation, fixed in e014a57f. After the Amuru beta.19 bump the script still called DotNet.Run().WithProject(...) and failed to compile with CS1061. It now uses WithTarget(RunTarget.Project(...)) and WithLaunchProfile("http"), and round 3 confirmed that it compiles. The round 4 delta does not touch this file.

## Reviewer summary

Round 4 reviewed the third fix pass (c826d1cc..fbc61e24), made after CI run 52102635357 went red. There are no new findings. M1 and M2 stay fixed, and the disposition is clean.

The only product-tree change is in tests/test-app-end-to-end-tests/persistence-test-page-tests.cs. TestPersistence now waits for the purple GUID element in the new tab before it checks the value. The page renders that element only after both states have loaded from storage, and the test already waits the same way after a reload.

I read the failed CI log. TestPersistence was the only failure (18 of 19 browser tests passed). It timed out after 5 seconds because the element was not there yet. The page snapshot in the log shows the expected GUID, purple count 11 and blue count 2, so the data was correct and only late. The fix does not weaken the test: every value check and its 5-second limit is unchanged.

The same CI run collected coverage from all nine unit suites and wrote nine Cobertura reports, which had not been done in full locally. The upload step was skipped because the pipeline failed later.

I ran no build, tests, audit or hooks. The fix has not been through the Playwright CI job yet, so the next CI run has to confirm both TestPersistence and the coverage upload.

The implementer's restatement matches the task, so there is no misread. I added the round 4 result to work.md and left it unstaged for the host.
