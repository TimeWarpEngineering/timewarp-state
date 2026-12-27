# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1d45e9d333882baa98a753f4119894565c5f6f25..90e79af048ae195f3cafa63651c15440ce010545
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:150

Violation in round 1: the removal event name was the literal "state.removed" instead of a constant owned by InspectorCapture. Fixed: InspectorCapture now defines RemovedEventName with the same value, its Design region lists the name, and RecordRemoval uses the constant. No literal event name remains in the telemetry source. Adding a name is not a rename, so IngestSchema.CurrentVersion correctly stays unchanged.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:79

Opportunity in round 1: the removal event, the cache reset and the non-creating read were undocumented. Fixed: the telemetry readme describes state.removed and the full snapshot that follows, the i-store.cs Design region says FindState returns the live instance or null and never creates a state, and the state-snapshot-cache.cs Design region says a removal clears the cached JSON. All three match the code.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs:57

Opportunity in round 1: the missing-state branch in InitializedStateSnapshotHandler had no test. Fixed: Record_Removal_During_Initialization_Then_Snapshot_The_Recreated_State seeds the cache, clears the state, and expects one Ok initialization activity with a single state.removed event and no tags. It then recreates the state with identical JSON and expects state.snapshot, which fails if the cache entry is not cleared. The test was compiled but not run locally; CI runs it.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-devtools-export/readme.md:58

Opportunity (documentation drift). The Wire contract section says the span tag and event names are the constants on InspectorCapture and lists them all by name, but the list omits RemovedEventName, which the M1 fix added. The Design region in inspector-capture.cs was updated and this readme was not. Trigger (produced): someone writing the viewer side, such as task 205, reads this package's list and does not see the removal event. Impact: the published list of wire names is incomplete; nothing breaks at run time. Fix: add `RemovedEventName` after `DiffEventName` in that list. Recurrence: replacing the list with a pointer to InspectorCapture would remove the duplicated fact, but that is optional here.

## Reviewer summary

Round 2 reviewed the fix delta from 1d45e9d3 to 90e79af0. M1, M2 and M3 are fixed. One new nit, M4, is open: the DevTools export readme lists every InspectorCapture wire constant except the new RemovedEventName. The fix is one added name.

The implementation still matches the task and the goal restatement, so no misread was recorded. I ran no build, tests or audit. The implementer's record shows a clean build and a passing audit, but the changed tests were only compiled, with execution deferred to CI, so CI must be green before merge.

Carried over from round 1 for task 205: a removal is recorded only when a later snapshot capture finds no live state, so an action that ends in an exception or cancellation, or a removal with no action in flight, records no removal event at that time. I added the round 2 status to Results in work.md.

## Reviewer detail

fix pass needed for open findings M4
