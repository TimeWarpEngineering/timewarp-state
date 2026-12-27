# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 79c4683207e4246730eb04fb9a429236243d3a7a..32c3042ca3405c3160f7441e2e398967c82c3983
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:81

Violation, now fixed. A store reset reported only the action's own state as removed, so the viewer kept old values for every other removed state. Fix in 6f80f855: StateSnapshotCache keeps the Type beside each JSON entry, and RemoveMissing evicts every cached type that FindState no longer returns. TryRecord adds one state.removed event per missing state, tagged with timewarp.state.state_full_name, including for the enclosing state. Actions with no enclosing state are scanned too. The schema stays at version 2. Recurrence: Report_Each_Removal_On_Reset_And_Restart_Both_Snapshots covers a two-state reset against the real Store.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/topics/devtools.md:86

Opportunity, documentation drift, now fixed. The docs described the deleted InspectorState filter and the old rules for init and load spans. Fix in 6f80f855: the filter paragraph is deleted from devtools.md. devtools.md, telemetry.md and the Telemetry readme now say a sampled listener receives init and load spans with snapshots off. telemetry.md names the full-name and reason tags, and the readme row lists the failed-action case. Both package readmes describe the name tag on removal events.

## Reviewer notes

Reviewed the fix delta 79c46832..32c3042c: the snapshot cache, recorder, telemetry behavior, two test files, two package readmes and two documentation topics, plus the Store code they call.

Removal scan: it runs only for actions. Initialization publishes while holding that state's lock, so leaving the scan out of init and load avoids taking other states' locks there. Eviction removes the exact cache entry it checked, so a snapshot recorded concurrently for a recreated state is not lost. If a handler throws after a reset, the other removed states stay cached and are reported on the next successful action. With snapshots off, the scan is skipped and the span reports option_off.

Cache: Record keeps its Initial, Changed and Unchanged results, and the public overload still works without a type.

Tests: the new reset test uses the real Store and would fail on the round 1 code, because only one removal event was emitted then. The changed assertion in the initialization handler tests follows the intended new event tag, so it does not weaken the check.

Docs: they match the code, and a search found no remaining reference to the deleted filter, tag or constants outside the kanban folder.

Recorded results cover the change. Conclusion: M1 and M2 are fixed, with no new findings.
