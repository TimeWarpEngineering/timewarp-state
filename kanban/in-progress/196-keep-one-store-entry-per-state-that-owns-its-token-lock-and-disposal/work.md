## Session

- Implementation by Codex under ganda task work 196 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:04:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9d66f336-f9ab-42d3-b7eb-70b887504ccc, max-turns 120, artifacts verdict.json — 2026-12-27T00:08:27Z

## Goal (implementer restatement)

- Keep one store entry per state that owns its token, lock and disposal
- **RR-core-09:** One store entry per state would replace four parallel dictionaries.
- **RR-core-01:** `RemoveState` and `Reset` do not cancel running actions.
- **RR-core-03:** The store never disposes the states it holds or removes.
- **RR-x-07:** Test the store's lifetime rules with the real store.
- Replace the four dictionaries in `core/store/store.cs:30-37` with one private entry per state. The entry holds the instance, the lock, the token source and the initialization task.
- Dispatched actions get the entry's token, so `RemoveState` and `Reset` cancel actions that are already running.
- The store disposes the live state on removal and at the end of its scope. Keep creating states through the container.
- Keep `IsDisposed` out of the clone. Otherwise a clone of a disposed state is never disposed.
- Test with the real store: removal while an action runs, and an initialization that fails. A small leak stays, because the container holds each first instance until the scope ends.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Roll back if still expected. Nothing outside the entry touches its fields.
- Test a new clone with equal data with the real store and an in-memory storage double.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6

## Notes

The four dictionaries and per-instance token were still present. Generated dispatch reads the protected token before the transaction clones the state. A stable per-type entry keeps the lock across removal and gives each new lifetime a fresh source. Rollback checks identity under that lock without creating missing state. Replaced snapshots can share resources and remain rollback targets, so the store disposes only the live state. DI retains first instances until scope end as specified.

## Results

Each state type now has one store entry that owns initialization, snapshots, locking and cancellation. Removal, reset and scope disposal cancel running actions and dispose the live state. A failed handler cannot restore a removed clone. Failed initialization is visible to callers, and a fresh clone starts undisposed.

### How to validate

- Smoke with `./bin/dev build` (passed after fixing analyzer naming diagnostics).
- Smoke from `tests/timewarp-state-tests` with `dotnet fixie --no-build -c Release --tests 'StoreGetOrAddTests.*'` (10 passed). Both files are Fixie tests without a standalone Jaribu guard and also run in CI.
- `store/store-get-or-add-tests.cs` passed 4 tests. Expect one initialization on parallel access and fresh state after reset or removal.
- `store/store-lifetime-tests.cs` passed 6 tests. Expect cancellation without resurrection, shared tokens for equal-data clones, live clone disposal, and recovery from failed construction-time initialization or storage load.
- `ganda repo audit --fix` passed 45 checks with 0 failures and 4 warnings.

### Review disposition

- Round 1 (effort 2, roster `general`, reviewed 422dbcbe): not disposed, fix pass requested. Open: 3 bug, 2 suggestion, 1 nit (M1 to M6). See `review/round-1/`.
- Targeted command: `dotnet fixie --no-build -c Release --tests 'GoldenParity_.*'` in `tests/timewarp-state-source-generator-tests`, to check whether ignoring `IsDisposed` changed the generated clones. Result: 2 passed, 4 failed (M1).
