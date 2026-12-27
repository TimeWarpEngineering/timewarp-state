# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 1a168d2b2215ba171b07064ea72a70e5ca4f4118..3d4b0f7bc992fbeb4eb3a5f5370f440d9ba92bcb
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:109

Violation. The sample 05 page told users that load accepts an entry stored under the simple type name. Fixed in f55d8bf4: the sentences are deleted. The round 4 delta does not touch the page, and evidence/page.png shows the corrected copy.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/readme.md:32

Opportunity (documentation drift). The Plus readme and two Design regions described the deleted fallback. Fixed in f55d8bf4: the readme says save and load use only FullName, and the Design regions match the code.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:50

Violation. The load span kind was a string literal outside the wire contract. Fixed in f55d8bf4: the handler uses InspectorCapture.LoadKind, which the Design region of inspector-capture.cs lists.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-telemetry/readme.md:75

Opportunity (documentation drift). The telemetry docs did not mention the Loaded span. Fixed in f55d8bf4: the telemetry readme, documentation/topics/telemetry.md and documentation/topics/devtools.md describe it.

### M5 — Severity: nit — Status: fixed

- Location: samples/05-persistence/wasm/sample-05-wasm/pages/Home.razor:20

Opportunity (stale comments). Page comments said a load does not re-render. Fixed in f55d8bf4 on all three pages: the waits stay, and the comments give only the remaining reason.

### M6 — Severity: suggestion — Status: fixed

- Location: samples/overview.md:45

Opportunity (documentation drift). The samples index still advertised a simple-name fallback on load. Fixed in 0bbae320: the line says save and load use only Type.FullName.

### M7 — Severity: suggestion — Status: fixed

- Location: documentation/topics/persistence.md:66

Opportunity (documentation drift). The Trimming and AOT section said persistence copies the JSON options. Fixed in 0bbae320: it says persistence uses these options directly, resolver included, which matches PersistenceService and the post processor.

## Reviewer notes

Reviewed the delta since round 3 (3ea7d422..3d4b0f7b). Outside the kanban folder it is one test file, persistence-tests.cs, changed in eadc86b4 to answer the local CI failure.

Cause: the three pending reads were serialized with default PascalCase options. TimeWarpStateOptions defaults to camelCase, and PersistenceService now reads with those options directly, so the fixture no longer matched the JSON the app saves. The old case-insensitive copy had hidden this. The new Serialize helper takes JsonSerializerOptions from the client's own service provider. PersistentStatePostProcessor.SerializeState uses the same configured options, so the fixture now has the shape of saved data.

Weakening check: no assertion, input range or skip changed. The test still requires a previous count of 40 and a new count of 41. The PascalCase case was dropped because the task explicitly removes the case-insensitive read, and work.md states the reason.

Sibling check: searched the tests and samples for other serialized storage fixtures and found none that skip the configured options.

Record: work.md covers the delta with a repeated build, an audit and 7 of 7 passing persistence integration cases. A full local CI pass after the fix is not recorded; that belongs to the host's next local-ci run.

The restatement matches the task. Viewed all three screenshots: titles match the content, restored values and buttons are present, and sample 05 shows only full-name keys. No gates or targeted commands were run. No new findings; disposition clean.
