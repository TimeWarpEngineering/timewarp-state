# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6e3aceb7e4535938e9c8ece4468ffb0574996b17..79c4683207e4246730eb04fb9a429236243d3a7a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:81

Violation. A store reset reports only one of the states it removes. The task says to send an event when states are removed, but TryRecord calls FindState only for the action's enclosing state type, so no other removed state gets an event and its cached JSON stays. Trigger (produced): with snapshots on, ApplicationState.ResetStoreActionSet in timewarp-architecture (web-spa application-state.reset-store.cs:27, sent from CounterPage.razor:19) calls Store.Reset(). The span carries state.removed for ApplicationState only. CounterState and every other captured state were removed too. Impact: the viewer keeps showing their old values until something reads them again, which is the impact RR-channel-03 (merged into RR-x-01) recorded. An action on state A that removes state B has the same gap. Fix: after a successful action, also check the other state types this scope's StateSnapshotCache holds. For each one FindState no longer returns, evict the cache entry and add a state.removed event. Each event must say which state it is about, so put the full state name (StateFullNameTagName) on the event as a tag, for the enclosing state too. The cache needs the Type beside its string key to do this. Keep it within schema 2, because the version may go up only once, and describe the event tag in both package readmes. Recurrence: a telemetry test against the real Store that captures two states, resets the store inside an action on one of them, and expects a removal event naming each state, an empty store afterwards, and a full snapshot when each is recreated. RecordingStore.Reset() is a no-op and holds one state, so the current tests cannot see this.

### M2 — Severity: suggestion — Status: open

- Location: documentation/topics/devtools.md:86

Opportunity, documentation drift. The docs still describe behavior this change removed or altered. Trigger (produced): reading the published topics after this change. (1) documentation/topics/devtools.md:86 says InspectorState spans and spans tagged timewarp.state.inspector=true are dropped on export. The filter and the tag are deleted, and the Export readme now says the opposite. (2) documentation/topics/telemetry.md:34, documentation/topics/devtools.md:40 and source/timewarp-state-telemetry/readme.md:77-78 say init and load spans are emitted with snapshots on. They are now emitted for any sampled listener, with a snapshot_reason when there is no snapshot, so a spans-only host gets extra spans. (3) telemetry.md does not mention the full-name or reason tags. (4) source/timewarp-state-telemetry/readme.md:47 says the reason is absent only on removal and when JSON is present. It is also absent on a failed action, because TelemetryBehavior records no snapshot when the handler throws. Impact: a reader expects a filter that no longer exists and cannot explain the new spans. Fix: delete the devtools.md:86 paragraph, correct the init and load wording in the three places, name the two new tags in telemetry.md, and add the failed-action case to the readme row. Recurrence: none proposed; this is prose.

## Reviewer notes

I reviewed the full diff, the store and lifetime code it reaches, both exporters' shared mapping, the wire constants, the changed tests, the docs, and the recorded Results. I also read the task 186 review evidence, task 198, and the org consumers of this contract: timewarp-architecture and the timewarp-dev-tools viewer.

Full name: TagState sets the short and full names on action, init and load spans, and the full name uses the same expression as the cache key. The filter, InspectorStateTypeName and InspectorTagName are deleted as asked.

Reasons: the recorder sets exactly one of the four values on each skipped capture and none when it writes an event. Init and load failures still end with Error status. Init and load spans now also appear with snapshots off, which follows from sending the reason, but the docs do not say so (M2).

Removals: the event works for the action's own state and evicts its cache entry. It does not cover other states removed by the same action, such as a store reset (M1).

Schema: CurrentVersion goes from 1 to 2 once, and IsAccepted still takes version 1 and a missing version.

RR-x-01: FindState, the locked TryRollback and the persistence skip are in place from task 198.

No check was silenced or weakened. The tests that asserted the filter were replaced because the task removes the filter. The recorded build and test results cover the change except for the store-reset case. The restatement matches the task.
