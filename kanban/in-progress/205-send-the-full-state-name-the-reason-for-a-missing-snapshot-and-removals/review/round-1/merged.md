# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6e3aceb7e4535938e9c8ece4468ffb0574996b17..79c4683207e4246730eb04fb9a429236243d3a7a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/state-snapshot-recorder.cs:81

Violation. A store reset reports only one of the states it removes. The task says to send an event when states are removed, but TryRecord calls FindState only for the action's enclosing state type, so no other removed state gets an event and its cached JSON stays. Trigger (produced): with snapshots on, ApplicationState.ResetStoreActionSet in timewarp-architecture (web-spa application-state.reset-store.cs:27, sent from CounterPage.razor:19) calls Store.Reset(). The span carries state.removed for ApplicationState only. CounterState and every other captured state were removed too. Impact: the viewer keeps showing their old values until something reads them again, which is the impact RR-channel-03 (merged into RR-x-01) recorded. An action on state A that removes state B has the same gap. Fix: after a successful action, also check the other state types this scope's StateSnapshotCache holds. For each one FindState no longer returns, evict the cache entry and add a state.removed event. Each event must say which state it is about, so put the full state name (StateFullNameTagName) on the event as a tag, for the enclosing state too. The cache needs the Type beside its string key to do this. Keep it within schema 2, because the version may go up only once, and describe the event tag in both package readmes. Recurrence: a telemetry test against the real Store that captures two states, resets the store inside an action on one of them, and expects a removal event naming each state, an empty store afterwards, and a full snapshot when each is recreated. RecordingStore.Reset() is a no-op and holds one state, so the current tests cannot see this.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/devtools.md:86

Opportunity, documentation drift. The docs still describe behavior this change removed or altered. Trigger (produced): reading the published topics after this change. (1) documentation/topics/devtools.md:86 says InspectorState spans and spans tagged timewarp.state.inspector=true are dropped on export. The filter and the tag are deleted, and the Export readme now says the opposite. (2) documentation/topics/telemetry.md:34, documentation/topics/devtools.md:40 and source/timewarp-state-telemetry/readme.md:77-78 say init and load spans are emitted with snapshots on. They are now emitted for any sampled listener, with a snapshot_reason when there is no snapshot, so a spans-only host gets extra spans. (3) telemetry.md does not mention the full-name or reason tags. (4) source/timewarp-state-telemetry/readme.md:47 says the reason is absent only on removal and when JSON is present. It is also absent on a failed action, because TelemetryBehavior records no snapshot when the handler throws. Impact: a reader expects a filter that no longer exists and cannot explain the new spans. Fix: delete the devtools.md:86 paragraph, correct the init and load wording in the three places, name the two new tags in telemetry.md, and add the failed-action case to the readme row. Recurrence: none proposed; this is prose.

## Reviewer summary

I reviewed 79c46832 against the task and the implementer's restatement. Two findings are open, so this round needs a fix pass.

What works:
- The full state name is sent in its own tag on action, init and load spans.
- The four missing-snapshot reasons are wired through one recorder.
- The InspectorState filter and its constants are gone.
- The schema version goes up once, to 2.
- The FindState, TryRollback and persistence parts of RR-x-01 were already delivered by task 198 and still hold.

M1 (bug): removals are only partly reported. When an action resets the whole store, only the action's own state gets a state.removed event. Every other removed state stays in the viewer with its old values. This is the timewarp-architecture ResetStore case that the original review named.

M2 (suggestion): the docs still say InspectorState spans are dropped, and they describe the old rules for init and load spans.

The restatement matches the task, so I recorded no misread. I ran no build, tests or audit and found both issues by reading code. The recorded results cover the change: build clean, 26 telemetry, 56 DevTools and 68 Plus tests passed. They do not include a store-reset case.

Follow-up: the viewer in timewarp-dev-tools still uses the deleted ShouldCapture, InspectorTagName and InspectorStateTypeName. Task 071 there must remove them when it takes this package. That task is in its backlog and says it waits for a State release, while the viewer has to ship schema 2 before a host upgrades. The order is therefore State package, then viewer, then hosts.

I added a round 1 review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
