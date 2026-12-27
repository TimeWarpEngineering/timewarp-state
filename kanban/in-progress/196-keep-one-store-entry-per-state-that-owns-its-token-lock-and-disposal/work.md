## Session

- Implementation by Codex under ganda task work 196 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:04:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9d66f336-f9ab-42d3-b7eb-70b887504ccc, max-turns 120, artifacts verdict.json — 2026-12-27T00:08:27Z

- Fix pass 2 addressed M1 through M6 on 2026-12-27.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:15:44Z

- Fix pass 3 investigated the local CI E2E failure on 2026-12-27.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:39:24Z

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
- Round 2: Done
## Notes

The four dictionaries and per-instance token were still present. Generated dispatch reads the protected token before the transaction clones the state. A stable per-type entry keeps the lock across removal and gives each new lifetime a fresh source. Rollback checks identity under that lock without creating missing state. Replaced snapshots can share resources and remain rollback targets, so the store disposes only the live state. DI retains first instances until scope end as specified.

## Results

Each state type has one store entry that owns initialization, snapshots, locking and cancellation. Removal, reset and scope disposal cancel running actions and dispose the live state. Original and cloned states retain a readable cancelled token. Failed loads are logged and later actions continue. Generated clones start undisposed, so the four golden files drop only the IsDisposed copies and their accessor classes.

The transaction behavior now uses GetForDispatch, Commit and TryRollback on IStore. Custom implementations must implement these three new methods. Store debug events are restored. Reset Store navigates with the fresh route token.

No product change: The failed E2E stage passed unchanged on fix pass 3. The original coverage stopped at the first Go Back URL expectation in Server mode. The log omitted the actual URL. Task 191 saw a similar intermittent failure tracked by task 218 (RR-plus-04). The server exception in the log comes from the deliberate exception fixture.

### How to validate

- Fix pass 3 smoke in `tests/test-app-end-to-end-tests` against the published HTTP server with UseHttp=true and SutPort set to its port. `dotnet vstest bin/Release/net11.0/test-app-end-to-end-tests.dll --Tests:GoBackPageTests.GoBackTests.TestGoBack --Settings:playwright-settings/chrome.runsettings` passed (`go-back-page-tests.cs`, MSTest). Expect JavaScriptInteropPage after one step back and CounterPage after two in both modes.
- `UseHttp=true ./bin/dev e2e --skip-setup` passed all 12 Chromium tests with no skips. The product tree is unchanged since the recorded build.
- Fix pass 3 `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.


Smoke with `./bin/dev build` (passed, zero warnings and errors). The test files have no standalone Jaribu guard. Run `dotnet fixie --no-build -c Release` in each of these test directories in sequence.

- `tests/timewarp-state-source-generator-tests` passed 190 tests after regenerating with `TIMEWARP_STATE_UPDATE_GOLDEN=1 dotnet fixie --no-build -c Release --tests 'GoldenParity_.*'` and inspecting all four diffs.
- `golden-parity-tests.cs` passed. Expect clone, counter, failures and shapes to match without copying IsDisposed.
- `tests/timewarp-state-tests` passed 179 tests and skipped the intentional SkipExample.
- `store/store-get-or-add-tests.cs` passed. Expect one initialization on parallel access and two publications across reset, even when completed tasks are cached.
- `store/store-lifetime-tests.cs` passed. Expect readable cancelled tokens on both snapshots, the removal event, live clone disposal, logged load failure, a subsequent action and a fresh load after removal.
- `pipeline/state-initialization-pre-processor-tests.cs` passed. Expect the processor to wait for existing initialization.
- `pipeline/state-transaction-behavior-fakes.cs` compiled as the shared transaction fixture.
- `pipeline/state-transaction-behavior-rollback-tests.cs` passed. Expect restoration on failure.
- `pipeline/state-transaction-behavior-overlap-tests.cs` passed. Expect newer commits to survive rollback.
- `pipeline/state-transaction-behavior-clone-validation-tests.cs` passed. Expect invalid clones to fail before commit.
- `timewarp-state-component/register-render-trigger-tests.cs` passed with the updated store double.
- `tests/timewarp-state-telemetry-tests` passed 21 tests. Its `recording-store.cs` compiled as a fixture.
- `reset-store-page-tests.cs` passed against the Release test server over HTTP with `dotnet vstest bin/Release/net11.0/test-app-end-to-end-tests.dll --Tests:ResetStorePageTests.ResetStoreTests.TestResetStore --Settings:playwright-settings/chrome.runsettings` in tests/test-app-end-to-end-tests. Expect navigation home in Server and WebAssembly modes.

- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Review disposition

- Round 1 (effort 2, roster `general`, reviewed 422dbcbe): not disposed, fix pass requested. Open: 3 bug, 2 suggestion, 1 nit (M1 to M6). See `review/round-1/`.
- Targeted command: `dotnet fixie --no-build -c Release --tests 'GoldenParity_.*'` in `tests/timewarp-state-source-generator-tests`, to check whether ignoring `IsDisposed` changed the generated clones. Result: 2 passed, 4 failed (M1).
- Round 2 (effort 2, roster `general`, reviewed 3ac3fd5f): clean. Final counts: 0 open, 6 fixed (3 bug, 2 suggestion, 1 nit), 0 wontfix. No new findings and no targeted command. See `review/round-2/`.
