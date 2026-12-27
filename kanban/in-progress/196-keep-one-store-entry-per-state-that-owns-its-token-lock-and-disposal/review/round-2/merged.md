# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 422dbcbef5b595ea4ee40a3a24bfca8b0d9c5f57..3ac3fd5f19f675da0f6bbf92437af44cec001ff5
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state/state/state.cs:47

Violation. Four generator golden tests failed because [IgnoreDataMember] on IsDisposed removed its copy and accessor from every generated clone. Fixed: clone, counter, failures and shapes .verified.txt were regenerated. The diff removes only the IsDisposed copy lines and the accessor class that held them. Results states the reason and records 190 generator tests passing, plus the state and telemetry test projects.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state/store/store.cs:207

Violation. The initialization task faulted when a load failed, so every later action on that state failed. Fixed: PublishInitialization returns a plain Task, logs the exception and completes normally, as it did before this task. Log_Failed_Load_Allow_Actions_And_Retry_After_Removal checks the error log, a later action through the real pre-processor, and a fresh load after removal.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state/state/state.cs:37

Violation. Reading the token from a removed state threw ObjectDisposedException because the entry's source was disposed. Fixed: Attach stores the CancellationToken value and the property returns it, so a stale reference reads a cancelled token. CancelOperations is also safe on a removed state, because it checks IsCancellationRequested before calling Cancel. The lifetime test reads the token from both the original and the clone after RemoveState.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state/features/pipeline/state-transaction-behavior.cs:84

Opportunity. The behavior tested `Store is Store` in three places and kept a second path that only test fakes used. Fixed: GetForDispatch, Commit and TryRollback are on IStore, the behavior calls them directly, and the fallback branches and private TryRollback are deleted. The overlap, rollback and clone-validation tests now run the same behavior path that ships.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state/store/store.cs:158

Violation of the card's scope. The rewrite dropped the store's get, set, remove and 'State was removed while processing' logs. Fixed: GetOrCreate, Commit and Remove log again with event ids 102, 104 and 105, and Commit logs the removed case. The lifetime test asserts the remove event.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/test-app/test-app-client/features/application/application-state/application-state.reset-store.cs:28

Opportunity. The reset-store handler passed its own token, which Reset had just cancelled, to ChangeRoute. Fixed: it calls ChangeRoute(newRoute: "/") without that token, so the fresh RouteState token applies, and the Design region says why. Results records the reset-store end-to-end test passing in Server and WebAssembly modes.

## Reviewer summary

Round 2 is clean. I reviewed the fix delta 5fcdbe4b..3ac3fd5f and re-checked all six round 1 findings. All six are fixed, and I found nothing new.

- M1: the four golden files lose only the IsDisposed copies and their accessor class. Results gives the reason and records a pass of 190 generator tests.
- M2: a failed state load is logged and the initialization task completes, so later actions still run. A real-store test covers this.
- M3: states keep the token value itself, so a stale reference reads a cancelled token instead of throwing.
- M4: the transaction behavior has one path through IStore, and the `Store is Store` branches are gone.
- M5: the store's get, set, remove and "removed while processing" logs are back with their event ids.
- M6: the reset-store handler no longer passes on the token it just cancelled.

The goal restatement still matches the task, so I recorded no misread.

I ran no build, tests or audit and needed no targeted command. My conclusions come from reading the code and the recorded results. Those results cover the generator, state and telemetry test projects and the reset-store end-to-end test. They do not list a run of client-integration-tests or timewarp-state-plus-tests. I read the client integration store lifecycle and transaction tests and saw no conflict with the new rules, but CI has to confirm both projects.

IStore gains three public members, which breaks any custom implementation. Results says so. The four IStore test doubles in the repo are updated. The release notes should mention it when the next version is cut.

I added the round 2 disposition to `## Results` in work.md and left it unstaged.
