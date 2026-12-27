# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1d45e9d333882baa98a753f4119894565c5f6f25..90e79af048ae195f3cafa63651c15440ce010545
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:150

Violation in round 1: the removal event name was the literal "state.removed" instead of a constant owned by InspectorCapture. Fixed: InspectorCapture now defines RemovedEventName with the same value, its Design region lists the name, and RecordRemoval uses the constant. No literal event name remains in the telemetry source. Adding a name is not a rename, so IngestSchema.CurrentVersion correctly stays unchanged.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-telemetry/readme.md:79

Opportunity in round 1: the removal event, the cache reset and the non-creating read were undocumented. Fixed: the telemetry readme describes state.removed and the full snapshot that follows, the i-store.cs Design region says FindState returns the live instance or null and never creates a state, and the state-snapshot-cache.cs Design region says a removal clears the cached JSON. All three match the code.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs:57

Opportunity in round 1: the missing-state branch in InitializedStateSnapshotHandler had no test. Fixed: Record_Removal_During_Initialization_Then_Snapshot_The_Recreated_State seeds the cache, clears the state, and expects one Ok initialization activity with a single state.removed event and no tags. It then recreates the state with identical JSON and expects state.snapshot, which fails if the cache entry is not cleared. The test was compiled but not run locally; CI runs it.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-state-devtools-export/readme.md:58

Opportunity (documentation drift). The Wire contract section says the span tag and event names are the constants on InspectorCapture and lists them all by name, but the list omits RemovedEventName, which the M1 fix added. The Design region in inspector-capture.cs was updated and this readme was not. Trigger (produced): someone writing the viewer side, such as task 205, reads this package's list and does not see the removal event. Impact: the published list of wire names is incomplete; nothing breaks at run time. Fix: add `RemovedEventName` after `DiffEventName` in that list. Recurrence: replacing the list with a pointer to InspectorCapture would remove the duplicated fact, but that is optional here.

## Reviewer notes

Reviewed the fix delta 1d45e9d3..90e79af0 in source and tests, and re-read the code it reaches: StateSnapshotRecorder, InitializedStateSnapshotHandler, StateSnapshotCache, InspectorCapture, Store.FindState and the persistence post-processor. M1, M2 and M3 are resolved. The constant's value matches the string the tests assert, so the wire name did not change. The new handler test would catch an error status, a stale cache entry or a serialized null in the missing-state branch. No assertion was loosened. A search for the other places that list the wire constants found one that was missed, the DevTools export readme, raised as M4. The recorded Results cover the change, with test execution deferred to CI. No targeted command was needed.
