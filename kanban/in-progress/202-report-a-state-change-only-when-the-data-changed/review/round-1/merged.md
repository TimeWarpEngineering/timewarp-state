# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7823ea88a340658bbee2a3a8abfb7d7653161247..c77d6f106bd29004b27698d07156b59c16cc333b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:128

Violation, constructed. A snapshot metadata failure can now fail the action. TryGetTypeInfo configures the type info and throws InvalidOperationException when the metadata is invalid. ResolveTypeInfo is called in TryRecord before its try block. The old resolver lookup returned unconfigured type info, so the same error surfaced in JsonSerializer.Serialize inside TryCaptureJson's try and was only logged at debug. Trigger (constructed): IncludeSnapshots on, a listener attached, and a state with invalid JSON metadata, for example two properties that collide under camelCase. No org state with this was found; the search covered JSON attributes on state classes in timewarp-architecture, timewarp-dev-tools-app and timewarp-state, and would not reveal a name collision. Impact: TelemetryBehavior calls TryRecordSnapshot inside its handler try, so the exception marks the span as an error and reaches StateTransactionBehavior, which rolls back a successful action. That breaks 'Snapshot failures never fail the action' (telemetry-behavior.cs Design) and 'Does not throw' (this file's Design). InitializedStateSnapshotHandler has its own catch and is not affected. Checked with one targeted command, `dotnet run probe.cs` on a throwaway file in /tmp, to compare the two lookups: the old lookup succeeded and Serialize threw; the new TryGetTypeInfo threw the same exception. Fix: catch and debug-log exceptions around the options copy and TryGetTypeInfo in ResolveTypeInfo, and return null. Recurrence: a TelemetryBehavior test with a state whose property names collide, asserting that the action succeeds with no event. Constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/telemetry-behavior.cs:12

Opportunity. Design regions in the telemetry package still state the rule this change replaced. Trigger (produced): telemetry-behavior.cs:12 says 'Serialize through JsonTypeInfo from caller options — never new JsonSerializerOptions()', and timewarp-state-telemetry-options.cs:15-16 says the options are 'Never constructed by this package'. StateSnapshotRecorder.CreateSnapshotOptions now builds a copy with new JsonSerializerOptions(source), as the card requires. The change updated the recorder's Design region and the readme but not these two files. Impact: Design regions are intent evidence in this repo, so a later agent or reviewer can treat the cached copy as a violation and revert to the caller's options, which brings the Guid diffs back. Fix: in both regions, say that the recorder serializes from a cached read-only copy of the caller's options that omits State<T>.Guid, and that the package never creates options without a caller's source. Keep the ban on JsonSerializer.Serialize(object) for an open TState. Recurrence: state the rule once in state-snapshot-recorder.cs and have the other two files point to it.

## Reviewer summary

Round 1 review of task 202 at c77d6f10. The fix does what the card asks. Telemetry serializes from one cached read-only copy of the caller's JSON options, a modifier leaves out State<T>.Guid, and type information comes from TryGetTypeInfo. Persistence still uses the original options, so the Guid is still stored. New tests use the real store, transaction and generated pipeline in an isolated host. They cover an action that changes nothing, removal during an action, a throwing Initialize and a failed storage read. test-app-client is untouched. The implementer's restatement matches the task, so there is no misread to record.

One finding is open. M2 (suggestion): two Design regions still say the telemetry package never constructs JsonSerializerOptions, which this change makes false.

One finding is recorded as wontfix. M1 (nit, constructed trigger): a state whose JSON metadata is invalid now throws outside the snapshot try block, so the snapshot failure fails the action and rolls it back. Before this change it was only a debug log. I confirmed the TryGetTypeInfo throw with a probe and read the rollback path in the code. I found no org state with such metadata from a search of JSON attributes on state classes, which would not reveal a property-name collision. The fix is small, so consider including it in the M2 fix pass.

I did not run the build, tests or audit. The recorded Results cover them: build clean, 68 Plus tests and 25 telemetry tests passed, audit had zero failures and four warnings. The one command I ran was a throwaway `dotnet run probe.cs` in /tmp for M1, since deleted. I added the round 1 status to work.md under Results; the disposition is pending the M2 fix.

## Reviewer detail

fix pass needed for open findings M2
