# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 593406b5599b19cd3decc5fb5329e5d97a9545e4..1d45e9d333882baa98a753f4119894565c5f6f25
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:150

Violation. The removal event name is the literal "state.removed". The Design region of this file says tag and event names come from InspectorCapture, and the Design region of source/timewarp-state-devtools-export/inspector-capture.cs says callers use the constants and do not copy the strings. Trigger (produced): any snapshot capture that finds no live state adds this event, and span-ingest-mapping.cs forwards every activity event by name, so the string is already on the DevTools wire. Impact: the wire contract has a name its owner does not list, and task 205 and the viewer would have to copy the string. The current viewer matches only the snapshot and diff names, so nothing breaks today. Fix: add a RemovedEventName constant with the value state.removed to InspectorCapture, list it in that file's Design region, and use it in RecordRemoval. Adding a name is not a rename, so IngestSchema.CurrentVersion stays at 1. Recurrence: one owner for the constant; a test or analyzer that rejects literal ActivityEvent names in the telemetry project would enforce it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/readme.md:76

Opportunity (documentation drift). The readme's event list covers state.snapshot, state.diff and equal JSON, but not the new removal event or that the next JSON after a removal is a full state.snapshot. Trigger (produced): a reader or consumer of the package's events sees state.removed, which has no payload, and finds no description. The Design regions have the same gap: source/timewarp-state/store/i-store.cs explains GetForDispatch, Commit, TryRollback and FindInitializationTask but not that FindState returns null and never creates a state, and source/timewarp-state-telemetry/state-snapshot-cache.cs does not say that a removal clears the cached JSON. Impact: the non-creating read, which is the point of this task, is not stated where the next caller chooses between GetState and FindState. Fix: add one readme bullet for state.removed and one sentence to each of the two Design regions. Recurrence: none proposed; this is a judgment item.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:121

Opportunity. The new branch that handles a missing state in InitializedStateSnapshotHandler has no test. The added removal test covers only TelemetryBehavior, and the handler tests only had their counters renamed. Trigger (produced): an earlier StateInitializedNotification handler yields, the state is removed or the store is reset, and this handler then finds no live state. Impact: a regression here, such as an error status, a stale cache entry or a serialized null, would go unnoticed. Fix: add a handler test with RecordingStore.CurrentState set to null that expects one initialization activity with Ok status and a single removal event, and a snapshot event after the state is set again. Recurrence: that test.

## Reviewer summary

Reviewed commit 1d45e9d3 against the task and the implementer's goal restatement. The two match, so no misread was recorded. The core fix is correct: FindState reads the live instance under the per-type gate without creating an entry, telemetry and persistence both use it, and rollback already went through the conditional TryRollback. Three findings are open. M1 (bug): the new state.removed event name is a string literal, but the Design regions require span event names to come from InspectorCapture. M2 (suggestion): the telemetry readme and two Design regions do not mention the removal event or FindState. M3 (suggestion): the new removal branch in InitializedStateSnapshotHandler has no test. I ran no build, tests or audit. The implementer's record shows a clean build and a passing audit, but the changed tests were only compiled, with execution deferred to CI, so CI must be green before merge. Follow-up for task 205: removals are recorded only when an action completes normally. An action that ends in an exception or cancellation, or a removal with no action in flight, records no removal event. I added the round 1 status to Results in work.md; the final disposition waits on the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
