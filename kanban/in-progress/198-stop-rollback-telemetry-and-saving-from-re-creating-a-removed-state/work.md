## Session

2026-12-27 · Task 198 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:15:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fe2d846a-07ec-45cd-a29d-8fb13167f26c, max-turns 80, artifacts verdict.json — 2026-12-27T04:17:36Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T04:20:36Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T04:24:08Z

## Goal (implementer restatement)

- RR-x-01: Stop rollback, telemetry and saving from re-creating a removed state.
- Check that each place still looks as described before changing it.
- Add a store operation that finds a state and returns null when there is none.
- Add one that replaces the live instance only if it is still the expected one, under the per-type lock.
- Rollback uses the second.
- Telemetry uses the first and records a removal. Task 205 sends the removal to the viewer.
- Persistence uses the first and skips the save for a removed state.
- Change only what this card names. Stop before a release.

- M1 — Define RemovedEventName in InspectorCapture and use it in RecordRemoval.
- M2 — Document the non-creating read, removal event and cache reset.
- M3 — Test removal during initialization and a full snapshot after recreation.
- M4 — Add `RemovedEventName` after `DiffEventName` in the DevTools export wire contract.

## Review

- Round 1 requested changes. Fix pass 2 addressed M1, M2 and M3.
- Round 2 requested changes. Fix pass 3 addressed M4.
- Round 3: Done
## Notes

The claimed branch already routes StateTransactionBehavior through Store.TryRollback. StateEntry.Commit checks the live reference under Gate and rejects an empty entry. The lifetime tests now check absence directly after the suspended handler resumes. The snapshot recorder and persistence post-processor still used GetState, including after the persistence lifetime check. FindState reads under the same gate without creating an entry or publishing initialization.

## Results

Telemetry and persistence now use IStore.FindState to read the live instance without initializing a missing state. When a snapshot lookup finds no state, telemetry records a state.removed activity event and clears the cached JSON so recreation starts with a full snapshot. Persistence skips the write. The existing conditional rollback remains in place. Task 205 covers delivery to the viewer.

### How to validate
- Smoke — Compare the DevTools export wire contract with `InspectorCapture`.
- Expect — `RemovedEventName` follows `DiffEventName` in the list and identifies `state.removed` in the source.

- Smoke — Remove or reset a state during a suspended action, then resume it. Capture snapshots around removal and recreation. Complete a persistent action with no live state.
- Smoke — Seed the snapshot cache, clear the live state before the initialization handler runs, then recreate it with identical JSON and dispatch an action.
- Expect — One successful initialization activity carries only a payload-free `state.removed` event. The action emits `state.snapshot`.
- Expect — Rollback leaves the state absent, telemetry reports removal followed by a full snapshot on recreation, and storage receives no write for the missing state.
- `./bin/dev build` passed on fix pass 3, with zero warnings and zero errors.
- `tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-telemetry-tests/initialized-state-snapshot-handler-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-telemetry-tests/recording-store.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-telemetry-tests/telemetry-behavior-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-tests/pipeline/state-initialization-pre-processor-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-tests/pipeline/state-transaction-behavior-fakes.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-tests/store/store-lifetime-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `tests/timewarp-state-tests/timewarp-state-component/register-render-trigger-tests.cs` — no standalone runfile guard. Compiled successfully, execution deferred to CI.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 4 warnings (build-code-style, kanban-landed for active task 208, pull-request-id-token, written-paths).

### Review

- Round 1 (effort 1, roster: general, reviewed 1d45e9d3): Fix pass 2 moved the removal event name to InspectorCapture (M1), documented FindState and snapshot cache behavior (M2), and covered removal during initialization (M3). See `review/round-1/`.
- Round 2 (effort 1, roster: general, reviewed 90e79af0): M1, M2 and M3 are fixed. Fix pass 3 added `RemovedEventName` to the DevTools export wire contract (M4). See `review/round-2/`.
- Round 3 (effort 1, roster: general, reviewed 46623734): M4 is fixed and there are no new findings. See `review/round-3/`.
- Final counts: bug 1 fixed, suggestion 2 fixed, nit 1 fixed; 0 open, 0 wontfix.
- Disposition: clean. The changed tests were compiled but not run locally, so CI must pass before merge.
