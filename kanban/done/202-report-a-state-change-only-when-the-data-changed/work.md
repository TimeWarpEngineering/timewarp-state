## Session

- Implementation: Codex, 2026-12-27, task 202.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:15:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f1421aa0-35b1-402d-a893-ac3e31d9495d, max-turns 120, artifacts verdict.json — 2026-12-27T06:19:13Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:22:29Z

## Goal (implementer restatement)

Report a state change only when the data changed.

- RR-channel-01: Leave the Guid out of the telemetry JSON only. Test an action that changes nothing through the real pipeline.
- RR-channel-13: Build one copy of the JSON options for telemetry, with a modifier that leaves out `State<T>.Guid`, and read type information from it with `TryGetTypeInfo`.
- Do not put `[JsonIgnore]` on `Guid`, because stored states restore it.
- RR-x-07: Test the store's lifetime rules with the real store and an in-memory storage double.
- Test removal during an action.
- Test a failed initialization.
- Test a new clone with equal data through the real transaction.
- Use an isolated host. Do not add telemetry to `test-app-client`.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M2
- Round 2: Done
## Notes

The fix pass reconciles both Design regions with the recorder and keeps invalid JSON metadata from failing a successful action.

The recorder still asked the resolver directly. The transaction requires a different Guid on every clone, and the cache compares full JSON. The real store discards a state when Initialize throws. A storage read failure lets dispatch continue but prevents saving over unread data.

## Results

Telemetry now caches a read-only copy of each caller's JSON options and uses TryGetTypeInfo for initialization and action snapshots. The modifier excludes the Guid declared by State<T>, so equal-data clones produce no diff and storage retains the clone identity. An isolated Plus host exercises the generated mediator pipeline, real store and in-memory local storage without changing the browser test app. Invalid JSON metadata skips the snapshot and leaves a successful action intact.

### How to validate

- Smoke with `./bin/dev build` — passed with zero warnings and errors after correcting analyzer findings.
- `tests/timewarp-state-plus-tests/features/persistence/state-lifetime-tests.cs` — all four cases passed after matching the activity source by name. Expect an initial snapshot without guid, no event for a fresh equal clone, a restored stored Guid, no resurrection after removal, no live state after Initialize throws and no overwrite after a failed read.
- `tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs` — existing persistence cases passed. Both files are Fixie tests without a standalone JARIBU_MULTI guard. CI runs them. Local smoke with `dotnet tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll` passed 68 with one intentional example skip.
- `dotnet tests/timewarp-state-telemetry-tests/bin/Release/net11.0/TimeWarp.State.Telemetry.Tests.dll` — 25 passed, including changed-data diffs and unsupported metadata.
- `ganda repo audit --fix` — 45 passed, zero failed, four warnings reported.

#### Fix pass 2

- Smoke with `./bin/dev build` — passed with zero warnings and errors.
- `tests/timewarp-state-telemetry-tests/telemetry-behavior-tests.cs` is a Fixie file without a standalone JARIBU_MULTI guard. CI runs it. Local smoke with `dotnet tests/timewarp-state-telemetry-tests/bin/Release/net11.0/TimeWarp.State.Telemetry.Tests.dll` passed all 26 tests. Expect colliding JSON property names to leave the activity successful with no event or state lookup.
- `ganda repo audit --fix` — 46 passed, zero failed, three warnings for build code style, pull request OIDC scope and unmatched paths.

### Review

- Round 1 (effort 2, roster `general`), commit c77d6f10. Open: M2 (suggestion), stale Design rules in the telemetry package. Wontfix: M1 (nit, constructed trigger), a state with invalid JSON metadata now throws from `ResolveTypeInfo` outside the snapshot `try`.
- Fix pass 2 addressed M2 in both Design regions and documented the shared rule in StateSnapshotRecorder. It also covered M1 by moving metadata resolution inside the existing snapshot error handler. The round 1 record remains under `review/`.
- Round 2 (effort 1, roster `general`), commit e8a04a26. M1 fixed, M2 fixed, no new findings.
- Disposition: clean after two rounds. Final counts: 0 open, 2 fixed (1 suggestion, 1 nit), 0 wontfix. Records are in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
