# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: b3a4770730d8675e1c1473c188e02256c016dacf..fbc61e241760e27f45f1b6a36f035e78871f7d19
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: scripts/coverage.xml:6

Violation, fixed in 6171a968. The coverage filter omitted the shipped product assembly timewarp-state-plus.dll. The include pattern now matches it, and round 2 confirmed 554 distinct covered lines in the timewarp-state-plus package. The round 4 delta does not touch this file.

### M2 — Severity: bug — Status: fixed

- Location: scripts/run-test-app.cs:49

Violation, fixed in e014a57f. After the Amuru beta.19 bump the script still called DotNet.Run().WithProject(...) and failed to compile with CS1061. It now uses WithTarget(RunTarget.Project(...)) and WithLaunchProfile("http"), and round 3 confirmed that it compiles. The round 4 delta does not touch this file.

## Reviewer notes

Reviewed the delta c826d1cc..fbc61e24: one test change in persistence-test-page-tests.cs, plus the work.md record. Also read PersistenceTestPage.razor, page-utilities.cs, the coverage upload step in workflow.yml and the failed log of CI run 52102635357.

Cause: the log supports the recorded diagnosis. The assertion at line 96 reported that the element was not found within 5000 ms, in the WebAssembly pass. The snapshot taken at the failure shows the expected purple GUID, purple count 11, a different blue GUID and blue count 2. The page rendered correctly, but late.

Fix: the page renders purple-state-guid only once StorageReady is true, which follows WaitForInitializationAsync for both PurpleState and BlueState. Waiting for that element is therefore a real readiness signal, and it matches the wait already used after a reload. No assertion, expected value or assertion timeout changed, so this does not weaken the check. If storage never loads, the wait still times out and the test fails.

Record: work.md names the CI run, the cause, the build and audit results, and says the browser check is left to CI. The same CI run shows all nine unit suites writing Cobertura reports. The coverage upload was skipped only because the later E2E step failed. The restatement still matches the task. Conclusion: no open findings. The next CI run must confirm the Playwright job and the upload.
