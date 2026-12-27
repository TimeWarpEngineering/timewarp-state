# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 90e79af048ae195f3cafa63651c15440ce010545..4662373459bfc3054fbc8289bf48f5683a91bd17
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:150

Violation in round 1: the removal event name was the literal "state.removed" instead of a constant owned by InspectorCapture. Fixed in fix pass 2: InspectorCapture defines RemovedEventName and RecordRemoval uses it. The round 3 delta does not touch this code.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-telemetry/readme.md:79

Opportunity in round 1: the removal event, the cache reset and the non-creating read were undocumented. Fixed in fix pass 2 in the telemetry readme and in the Design regions of i-store.cs and state-snapshot-cache.cs. The round 3 delta does not touch these files.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs:57

Opportunity in round 1: the missing-state branch in InitializedStateSnapshotHandler had no test. Fixed in fix pass 2 by Record_Removal_During_Initialization_Then_Snapshot_The_Recreated_State. The test was compiled but not run locally; execution is deferred to CI.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-state-devtools-export/readme.md:57

Opportunity (documentation drift) in round 2: the Wire contract list omitted RemovedEventName. Fixed in fix pass 3: the name now follows DiffEventName, and the list matches the span tag and event constants in inspector-capture.cs and its Design region.

## Reviewer notes

Reviewed the delta from 90e79af0 to 46623734. Outside the task kitchen it is one line in source/timewarp-state-devtools-export/readme.md. I compared the readme's list with the constants in inspector-capture.cs: every span tag and event name is present, in source order, including RemovedEventName. M4 is fixed, and the delta does not touch the code behind M1, M2 or M3. The goal restatement still matches the task. The recorded results cover the change: the build and audit passed, and test execution is deferred to CI. No new findings.
