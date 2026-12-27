# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 593406b5599b19cd3decc5fb5329e5d97a9545e4..1d45e9d333882baa98a753f4119894565c5f6f25
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:150

Violation. The removal event name is the literal "state.removed". The Design region of this file says tag and event names come from InspectorCapture, and the Design region of source/timewarp-state-devtools-export/inspector-capture.cs says callers use the constants and do not copy the strings. Trigger (produced): any snapshot capture that finds no live state adds this event, and span-ingest-mapping.cs forwards every activity event by name, so the string is already on the DevTools wire. Impact: the wire contract has a name its owner does not list, and task 205 and the viewer would have to copy the string. The current viewer matches only the snapshot and diff names, so nothing breaks today. Fix: add a RemovedEventName constant with the value state.removed to InspectorCapture, list it in that file's Design region, and use it in RecordRemoval. Adding a name is not a rename, so IngestSchema.CurrentVersion stays at 1. Recurrence: one owner for the constant; a test or analyzer that rejects literal ActivityEvent names in the telemetry project would enforce it.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-state-telemetry/readme.md:76

Opportunity (documentation drift). The readme's event list covers state.snapshot, state.diff and equal JSON, but not the new removal event or that the next JSON after a removal is a full state.snapshot. Trigger (produced): a reader or consumer of the package's events sees state.removed, which has no payload, and finds no description. The Design regions have the same gap: source/timewarp-state/store/i-store.cs explains GetForDispatch, Commit, TryRollback and FindInitializationTask but not that FindState returns null and never creates a state, and source/timewarp-state-telemetry/state-snapshot-cache.cs does not say that a removal clears the cached JSON. Impact: the non-creating read, which is the point of this task, is not stated where the next caller chooses between GetState and FindState. Fix: add one readme bullet for state.removed and one sentence to each of the two Design regions. Recurrence: none proposed; this is a judgment item.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-state-telemetry/initialized-state-snapshot-handler.cs:121

Opportunity. The new branch that handles a missing state in InitializedStateSnapshotHandler has no test. The added removal test covers only TelemetryBehavior, and the handler tests only had their counters renamed. Trigger (produced): an earlier StateInitializedNotification handler yields, the state is removed or the store is reset, and this handler then finds no live state. Impact: a regression here, such as an error status, a stale cache entry or a serialized null, would go unnoticed. Fix: add a handler test with RecordingStore.CurrentState set to null that expects one initialization activity with Ok status and a single removal event, and a snapshot event after the state is set again. Recurrence: that test.

## Reviewer notes

Reviewed the product and test diff at 1d45e9d3, plus Store, IStore, StateTransactionBehavior, TelemetryBehavior, StateInitializationPreProcessor, PersistenceLoads, the DevTools span mapping, and the viewer's event-name filter in timewarp-dev-tools.

Store: FindState uses TryGetValue and reads LiveState under the entry gate, so it neither creates an entry nor publishes initialization. The gate is reentrant, so a synchronous initialization handler can call it safely. TryRollback already compares the live reference under the same gate and refuses an empty entry, which meets the second store operation the task asks for.

Persistence: the save returns early when no state is live. The existing lifetime-token check still stops a save for a state that was removed and then recreated.

Telemetry: a missing state records a removal and clears the cached JSON, so a recreated state starts with a full snapshot. StateInitializationPreProcessor creates the state before a dispatch, so a false removal for a never-created state is not expected in the normal pipeline. The current viewer ignores event names it does not know, so the new event does not break it.

The implementer's goal restatement matches the task. Removals that happen outside a successfully completed action are not recorded here; task 205 covers sending an event when states are removed, so this is not a finding. The recorded results cover the build and audit, and say plainly that the changed tests were compiled but not run.

Conclusion: the behavior is correct, with one broken contract rule (M1), one documentation gap (M2) and one untested new branch (M3).
