## Session

- Implementation: 01a2b50e-fdb5-7401-b0f1-429d9efe162c (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:24:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session de0d0cf1-7096-4cdb-af4c-84f766468372, max-turns 200, artifacts verdict.json — 2026-12-27T01:27:49Z

## Goal (implementer restatement)

Make loading and saving report their outcome, and never undo a finished action
- **RR-x-04:** The save does not know that the load failed or was not possible.
- **RR-x-02:** Work that runs after a successful handler can undo what the handler did.
- **RR-core-05:** Constructed: first action on an unread persistent state runs before its load finishes.
- **RR-x-07:** Test the store's lifetime rules with the real store.
- **RR-consumers-04:** Eight test app pages are opened by no test.
- Return a closed enum from the load: loaded, nothing stored, storage not available, unreadable. The save reads it.
  - Not available (prerender): no error and no save.
  - Unreadable: log an error, and copy the raw text to a second key before the first save.
- Catch and log around the save, and per subscriber in the render loop. Then a full browser storage or a throwing render check no longer undoes the action.
- Write the rule in the Design region of `core/assembly-marker.cs`: work after `next` must not throw.
- Delete the unreachable catch in `state-initialization-pre-processor.cs`, and wait for the load when the first action creates the state (RR-core-05).
**Tests:** add an in-memory storage double to `tests/client-integration-tests/`. Cover an entry that cannot be parsed, a storage service that throws, and three subscribers where the second throws. Add an end-to-end test for `ServerSidePersistenceTestPage`.
- Test removal during an action, a failed initialization, and a new clone with equal data. Do not add telemetry to test-app-client.
- Decide per page. For render decisions, point a test at sample 06 or at these pages, and delete the other set. Delete the rest unless someone uses them.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7

## Notes

- The current store already logs publication failures and completes initialization. Order 200 now creates the entry through GetForDispatch, waits for its publication, and checks its lifetime before order 300 clones it. Removal during the wait cancels that dispatch. The load commits with the captured lifetime token.
- AddTimeWarpStatePersistence shares the load result across action types in the scope. No result or unavailable storage skips the write. An unreadable value goes to the full key with a `.unreadable` suffix. Backup failure leaves the original intact and the next save retries.
- IPersistenceService.LoadState now returns Task<PersistenceLoadResult>. Custom implementations must return the enum outcome and the loaded state or unreadable text as appropriate.
- Existing real-store tests in tests/timewarp-state-tests/store/store-lifetime-tests.cs cover failed Initialize, removal during a running handler and equal-data clones. New integration tests also remove during a pending load and dispatch a zero increment with three subscribers.
- Keep documented sample 06 for parameter and state render decisions. The two duplicate ShouldRender pages and their private children were removed along with their menu links. The screenshot shows the resulting navigation. Deleted pages have no live route to capture.
- Keep ServerSidePersistenceTestPage for interactive server storage, ActiveActionsPage for in-flight tracking, CustomInputExamplePage for input binding, ClonablePage for the custom clone path, WasmWeatherForecastsPage for WASM-only fetching and ServicesPage for store registration. Each now has a browser test.

## Results

The first action now waits for the store to finish loading. Saving distinguishes loaded, empty, unavailable and unreadable storage, and backs up unreadable text before replacing it. Save and render failures are logged without rolling back completed actions. The client tests cover lifetime changes, storage failures and subscriber isolation. Six browser tests cover the retained pages, and sample 06 replaces the two duplicate render demos.

### How to validate

- Smoke — Run the test app with `./bin/dev run --http -- --no-build -c Release`, open /ServerSidePersistenceTestPage, increment both counters, reload and open a second tab.
- Expect — The first tab restores counts 6 and 5 with unchanged GUIDs. The new tab shares Purple and starts Blue at 2. A malformed Purple entry is preserved under the full key plus `.unreadable`. A quota error leaves the increment visible.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer diagnostics.
- `./bin/dev --capabilities` lists no files parameter for test. The following C# files have no standalone JARIBU_MULTI guard and run in CI.
- `tests/client-integration-tests/pipeline/persistence-tests.cs` compiled, Fixie execution deferred to CI.
- `tests/client-integration-tests/subscriptions/subscriptions-tests.cs` compiled, Fixie execution deferred to CI.
- `tests/timewarp-state-tests/pipeline/state-initialization-pre-processor-tests.cs` compiled, Fixie execution deferred to CI.
- `tests/timewarp-state-plus-tests/features/persistence/persistence-round-trip-tests.cs` compiled, Fixie execution deferred to CI.
- `tests/test-app-end-to-end-tests/client-page-tests.cs` compiled, MSTest execution deferred to CI. Playwright CLI smoke checks passed on all six routes, including server reload and tab identity, malformed JSON recovery and two consecutive quota failures.
- `tests/test-app-end-to-end-tests/render-control.sh` passed with sample 06 running under the http launch profile. An unchanged text wrapper and an unrelated beat both skipped the guarded render.
- [Navigation after removing duplicate pages](evidence/nav-menu.png) · [Evidence notes](evidence/readme.md)
- `ganda repo audit --fix` passed 46 checks with zero failures. Warnings covered build code style, pull request OIDC permissions and four unmatched documentation paths.

### Review

- Round 1, effort 3, roster general, reviewed a2493b82. Seven findings are open (M1 to M7): 2 bug, 4 suggestion, 1 nit. No disposition yet, a fix pass is needed. The goal restatement matches the task, so no misread is recorded.
