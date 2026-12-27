## Session

- Implementation: Codex, 2026-12-27, task 202.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:15:58Z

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

## Notes

The recorder still asked the resolver directly. The transaction requires a different Guid on every clone, and the cache compares full JSON. The real store discards a state when Initialize throws. A storage read failure lets dispatch continue but prevents saving over unread data.

## Results

Telemetry now caches a read-only copy of each caller's JSON options and uses TryGetTypeInfo for initialization and action snapshots. The modifier excludes the Guid declared by State<T>, so equal-data clones produce no diff and storage retains the clone identity. An isolated Plus host exercises the generated mediator pipeline, real store and in-memory local storage without changing the browser test app.

### How to validate

- Smoke with `./bin/dev build` — passed with zero warnings and errors after correcting analyzer findings.
- `tests/timewarp-state-plus-tests/features/persistence/state-lifetime-tests.cs` — all four cases passed after matching the activity source by name. Expect an initial snapshot without guid, no event for a fresh equal clone, a restored stored Guid, no resurrection after removal, no live state after Initialize throws and no overwrite after a failed read.
- `tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs` — existing persistence cases passed. Both files are Fixie tests without a standalone JARIBU_MULTI guard. CI runs them. Local smoke with `dotnet tests/timewarp-state-plus-tests/bin/Release/net11.0/TimeWarp.State.Plus.Tests.dll` passed 68 with one intentional example skip.
- `dotnet tests/timewarp-state-telemetry-tests/bin/Release/net11.0/TimeWarp.State.Telemetry.Tests.dll` — 25 passed, including changed-data diffs and unsupported metadata.
- `ganda repo audit --fix` — 45 passed, zero failed, four warnings reported.
