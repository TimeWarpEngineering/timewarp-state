# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7823ea88a340658bbee2a3a8abfb7d7653161247..c77d6f106bd29004b27698d07156b59c16cc333b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:128

Violation, constructed. A snapshot metadata failure can now fail the action. TryGetTypeInfo configures the type info and throws InvalidOperationException when the metadata is invalid. ResolveTypeInfo is called in TryRecord before its try block. The old resolver lookup returned unconfigured type info, so the same error surfaced in JsonSerializer.Serialize inside TryCaptureJson's try and was only logged at debug. Trigger (constructed): IncludeSnapshots on, a listener attached, and a state with invalid JSON metadata, for example two properties that collide under camelCase. No org state with this was found; the search covered JSON attributes on state classes in timewarp-architecture, timewarp-dev-tools-app and timewarp-state, and would not reveal a name collision. Impact: TelemetryBehavior calls TryRecordSnapshot inside its handler try, so the exception marks the span as an error and reaches StateTransactionBehavior, which rolls back a successful action. That breaks 'Snapshot failures never fail the action' (telemetry-behavior.cs Design) and 'Does not throw' (this file's Design). InitializedStateSnapshotHandler has its own catch and is not affected. Checked with one targeted command, `dotnet run probe.cs` on a throwaway file in /tmp, to compare the two lookups: the old lookup succeeded and Serialize threw; the new TryGetTypeInfo threw the same exception. Fix: catch and debug-log exceptions around the options copy and TryGetTypeInfo in ResolveTypeInfo, and return null. Recurrence: a TelemetryBehavior test with a state whose property names collide, asserting that the action succeeds with no event. Constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-state-telemetry/telemetry-behavior.cs:12

Opportunity. Design regions in the telemetry package still state the rule this change replaced. Trigger (produced): telemetry-behavior.cs:12 says 'Serialize through JsonTypeInfo from caller options — never new JsonSerializerOptions()', and timewarp-state-telemetry-options.cs:15-16 says the options are 'Never constructed by this package'. StateSnapshotRecorder.CreateSnapshotOptions now builds a copy with new JsonSerializerOptions(source), as the card requires. The change updated the recorder's Design region and the readme but not these two files. Impact: Design regions are intent evidence in this repo, so a later agent or reviewer can treat the cached copy as a violation and revert to the caller's options, which brings the Guid diffs back. Fix: in both regions, say that the recorder serializes from a cached read-only copy of the caller's options that omits State<T>.Guid, and that the package never creates options without a caller's source. Keep the ban on JsonSerializer.Serialize(object) for an open TState. Recurrence: state the rule once in state-snapshot-recorder.cs and have the other two files point to it.

## Reviewer notes

Reviewed the full branch diff against the task card and the implementer's restatement, plus the code it reaches: TelemetryBehavior, InitializedStateSnapshotHandler, StateSnapshotCache, Store, StateTransactionBehavior, persistence save and load, the existing telemetry tests, and the org apps that enable snapshots.

Correctness: the modifier matches a Guid property declared by State<>, so a user's own Guid properties stay in the snapshot. The copy is separate from the source options, so persistence still writes and restores the identity. The ConditionalWeakTable keeps one copy per source options instance, and making it read-only gives cached type information. The org apps combine a source-generated context with the reflection resolver, and wrapping that resolver is valid. A search of the DevTools inspector source found no code that reads the state Guid from snapshot JSON.

Tests: the four new cases use the real store and generated pipeline with in-memory storage, and they assert the behavior the card names. No existing assertion was weakened. The recorded Results cover the build, both test projects and the audit.

Concluded: the goal is met. One regression in failure handling is recorded as a constructed nit (M1). One stale design rule in two files needs an edit (M2).
