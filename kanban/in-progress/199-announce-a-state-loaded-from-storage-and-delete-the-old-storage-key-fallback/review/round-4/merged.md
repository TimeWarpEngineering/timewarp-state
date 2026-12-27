# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 1a168d2b2215ba171b07064ea72a70e5ca4f4118..3d4b0f7bc992fbeb4eb3a5f5370f440d9ba92bcb
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted. The round 4 delta does not touch the page, and evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and two Design regions described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName, and the Design regions match the code.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: the handler uses InspectorCapture.LoadKind, which the Design region of inspector-capture.cs lists.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe it.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: samples/overview.md:45

Opportunity (documentation drift). The samples index still advertised a simple-name fallback on load. Fixed in 0bbae320: the line says save and load use only Type.FullName.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section said persistence copies the JSON options. Fixed in 0bbae320: it says persistence uses these options directly, resolver included, which matches PersistenceService and the post processor.

## Evidence

- page.png
- persistence-test-page.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 4 review of task 199 at 3d4b0f7b. No findings are open, and the disposition is clean.

Outside the kanban folder, one file changed since round 3: tests/client-integration-tests/pipeline/persistence-tests.cs. Local CI had failed with one failing test in the client integration suite. The work record names it as Wait_For_The_First_Load_Before_Cloning. The test fed the load PascalCase JSON, but the app saves camelCase, and this task removed the case-insensitive reading that used to hide the difference. All three simulated reads now use the app's configured JSON options, the same ones the save code uses. No assertion was changed, so the fix corrects the test data and does not weaken the test. I found no other storage test with the same mismatch.

M1 to M7 stay fixed, because the change touches no product code, page or documentation. I opened all three screenshots. They show restored values, fitting titles and no old-key text.

I ran no build, tests or audit. The work record lists a clean build, an audit with no failures and three warnings, and all 7 persistence integration tests passing after the fix. A full local CI pass after the fix is not recorded. The failed run stopped at the client integration suite, so any suites after it still need to run before merge. The branch is 18 commits behind the local master, but none of the product files changed there overlap with this branch.

The restatement matches the task, so I recorded no misread. I added the round 4 result to work.md and left it unstaged.
