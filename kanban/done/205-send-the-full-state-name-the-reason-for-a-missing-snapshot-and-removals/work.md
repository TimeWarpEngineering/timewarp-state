## Goal (implementer restatement)

- Fix M1. Send an event when states are removed, naming each removed state on a store reset.
- Fix M2. Describe the full name, snapshot reasons, sampled init and load spans, and removal events in the documentation.

- Send the full state name, the reason for a missing snapshot, and removals
- **RR-channel-08:** Constructed: a state is identified on the wire by its short name only.
- **RR-inspector-06:** The page tells the user to turn on an option that may already be on.
- **RR-x-01:** Asking the store for a removed state creates it again, and three callers do that by accident.
- Send the full type name in its own tag, and delete the `InspectorState` name filter.
- Send why a snapshot is missing, from a closed set: option off, no type information, serialization failed, unchanged.
- Send an event when states are removed.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Raise `IngestSchema.CurrentVersion` at most once. The viewer must read the new version before a host takes a State release with it. That is the task in timewarp-dev-tools.
- Find a state and return null when there is none.
- Replace the live instance only if it is still the expected one, under the per-type lock.
- Rollback uses the second. Telemetry records a removal, and persistence skips the save.

## Session

- Implementation: 01a2b64a-a6f8-70d2-93fa-5c6f27aa13b2 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:04:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 5f881928-d1f4-4926-ad22-9a119ff402f1, max-turns 120, artifacts verdict.json — 2026-12-27T07:07:05Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:11:58Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Checked RR-x-01 against the claim. Task 198 already supplied FindState, TryRollback under the per-type lock, the persistence skip, and state.removed with cache eviction. Task 202 excludes clone identity from JSON comparisons. The shared recorder retains those behaviors.
- Release order matters. Publish the viewer from TimeWarpEngineering/timewarp-dev-tools#071 before a host adopts schema 2. The viewer owns the inspector panels. No release is part of this change.

## Results

Schema 2 adds the full state type name alongside the short display name and explains missing snapshots on action, initialization and load spans. The shared recorder reports option_off, no_type_info, serialization_failed or unchanged, and emits a state.removed event tagged with the full name of each missing state. After successful actions it checks other cached types too, so a reset clears every captured state. The server and browser exporters now keep application states named InspectorState. Deploy the schema 2 viewer before upgrading hosts.

### How to validate

Smoke with a listener attached and snapshots enabled. Initialize a state, dispatch a no-op, capture a second state, reset the store during an action, then recreate both states. Repeat with snapshots disabled and with missing or invalid JSON metadata.

Expect the same full type name on each span, unchanged on the no-op, two named removal events without JSON followed by fresh snapshots for both types, and the corresponding reason on each skipped capture. Verify an InspectorState span reaches ingest. Both envelopes should carry version 2 and the reader should accept version 1.

- `./bin/dev build` passed with zero warnings and errors.
- The edited files are Fixie tests without a standalone `#if !JARIBU_MULTI` guard. CI runs them. Local checks ran the compiled assemblies sequentially.
- `dotnet tests/timewarp-state-telemetry-tests/bin/Release/net11.0/TimeWarp.State.Telemetry.Tests.dll` passed 26 tests.
- `tests/timewarp-state-telemetry-tests/telemetry-behavior-tests.cs` passed for full names, four reasons, removal and recreation.
- `tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs` passed for init, reload, removal and failure reporting.
- `dotnet tests/timewarp-state-devtools-tests/bin/Release/net11.0/TimeWarp.State.DevTools.Tests.dll` passed 56 tests.
- `tests/timewarp-state-devtools-tests/ingest-schema-tests.cs` passed for schema 2 writers and version 1 compatibility.
- `tests/timewarp-state-devtools-tests/inspector-capture-tests.cs` passed for wire constants.
- `tests/timewarp-state-devtools-tests/span-exporter-tests.cs` passed for name and reason forwarding and source selection.
- `dotnet tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll` passed 69 tests with one intentional example skipped, including the persistence and state lifetime checks.
- `tests/timewarp-state-plus-tests/features/persistence/state-lifetime-tests.cs` passed with a real store reset, both states absent, two named events and two fresh action snapshots.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.

### Review

- Round 1 (effort 2, roster: general, reviewed 79c46832): changes requested. Open: M1 (bug, a store reset reports only the action's own state as removed) and M2 (suggestion, documentation still describes the deleted filter and the old span rules). Fix pass 2 addressed M1 with typed cache entries, named removal events and the two-state regression test. M2 updated both package readmes and the telemetry and DevTools topics.
- Round 2 (effort 2, roster: general, reviewed 32c3042c): M1 and M2 are fixed, with no new findings. Final counts: bug 1 fixed, suggestion 1 fixed, nit 0, open 0, wontfix 0. Disposition: clean. The restatement matches the task. The review trail is `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md`.
