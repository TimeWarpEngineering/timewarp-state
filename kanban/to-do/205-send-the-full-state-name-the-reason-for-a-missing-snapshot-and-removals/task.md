# Send the full state name, the reason for a missing snapshot, and removals

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 198
- 202

## Checklist

- [ ] **RR-channel-08:** Constructed: a state is identified on the wire by its short name only.
- [ ] **RR-inspector-06:** The page tells the user to turn on an option that may already be on.
- [ ] **RR-x-01:** Asking the store for a removed state creates it again, and three callers do that by accident.

## What to do

- Send the full type name in its own tag, and delete the `InspectorState` name filter.
- Send why a snapshot is missing, from a closed set: option off, no type information, serialization failed, unchanged.
- Send an event when states are removed.

Plan the three together, so that `IngestSchema.CurrentVersion` goes up at most once. A viewer refuses a version newer than its own, so publish TimeWarpEngineering/timewarp-dev-tools#071 before a host takes a State release with a higher version.

## Findings

### RR-channel-08

- **Where:** `telemetry/telemetry-behavior.cs:55,115`; `telemetry/initialized-state-snapshot-handler.cs:85,126`;
  `export/inspector-capture.cs:70-85`
- **Final wording:** The wire tag is the short name and the cache uses the full name. Fix: send the full name in its own tag, in one contract step with the viewer in `timewarp-dev-tools`.
- **Fix:** send the full name in its own tag, and delete the filter, `InspectorStateTypeName` and `InspectorTagName`. That changes the wire contract, so the viewer in `timewarp-dev-tools` changes with
  it.

### RR-inspector-06

- **Where:** `components/inspector/DiffPanel.razor:18-21`; `components/inspector/StatePanel.razor:27-30`; `source/timewarp-state-telemetry/state-snapshot-recorder.cs:59-73,108-131`
- **Final wording:** A reset in `timewarp-architecture` sends no snapshot although the option is on. Fix: send the reason with the span. It becomes more common after RR-channel-01.
- **Fix:** send the reason as a span tag and show it. That adds to the wire contract. Make this change together with RR-channel-01.

### RR-x-01

- **Where:** `core/store/store.cs:125-181,210-230`; `core/features/pipeline/state-transaction-behavior.cs:132,141`;
  `telemetry/state-snapshot-recorder.cs:122`; `plus/features/persistence/pipeline/persistent-state-post-processor.cs:84`
- **Final wording:** `GetState` always creates, and `IStore` has no read that does not. Both store operations in the fix match the code. The persistence case was read, not run.
- **Fix:** add two store operations. One finds a state and returns null when there is none. The other replaces the live instance only if it is still the expected one, under the per-type lock. Rollback uses the second. Telemetry and persistence use the first; telemetry
  records a removal, and persistence skips the save.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Raise `IngestSchema.CurrentVersion` at most once. The viewer must read the new version before a host takes a State release with it. That is the task in timewarp-dev-tools.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T17 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
