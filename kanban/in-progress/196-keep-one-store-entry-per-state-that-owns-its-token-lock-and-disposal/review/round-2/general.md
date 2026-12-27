# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 422dbcbef5b595ea4ee40a3a24bfca8b0d9c5f57..3ac3fd5f19f675da0f6bbf92437af44cec001ff5
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state/state/state.cs:47

Violation. Four generator golden tests failed because [IgnoreDataMember] on IsDisposed removed its copy and accessor from every generated clone. Fixed: clone, counter, failures and shapes .verified.txt were regenerated. The diff removes only the IsDisposed copy lines and the accessor class that held them. Results states the reason and records 190 generator tests passing, plus the state and telemetry test projects.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state/store/store.cs:207

Violation. The initialization task faulted when a load failed, so every later action on that state failed. Fixed: PublishInitialization returns a plain Task, logs the exception and completes normally, as it did before this task. Log_Failed_Load_Allow_Actions_And_Retry_After_Removal checks the error log, a later action through the real pre-processor, and a fresh load after removal.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-state/state/state.cs:37

Violation. Reading the token from a removed state threw ObjectDisposedException because the entry's source was disposed. Fixed: Attach stores the CancellationToken value and the property returns it, so a stale reference reads a cancelled token. CancelOperations is also safe on a removed state, because it checks IsCancellationRequested before calling Cancel. The lifetime test reads the token from both the original and the clone after RemoveState.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state/features/pipeline/state-transaction-behavior.cs:84

Opportunity. The behavior tested `Store is Store` in three places and kept a second path that only test fakes used. Fixed: GetForDispatch, Commit and TryRollback are on IStore, the behavior calls them directly, and the fallback branches and private TryRollback are deleted. The overlap, rollback and clone-validation tests now run the same behavior path that ships.

### M5 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state/store/store.cs:158

Violation of the card's scope. The rewrite dropped the store's get, set, remove and 'State was removed while processing' logs. Fixed: GetOrCreate, Commit and Remove log again with event ids 102, 104 and 105, and Commit logs the removed case. The lifetime test asserts the remove event.

### M6 — Severity: nit — Status: fixed

- Location: tests/test-app/test-app-client/features/application/application-state/application-state.reset-store.cs:28

Opportunity. The reset-store handler passed its own token, which Reset had just cancelled, to ChangeRoute. Fixed: it calls ChangeRoute(newRoute: "/") without that token, so the fresh RouteState token applies, and the Design region says why. Results records the reset-store end-to-end test passing in Server and WebAssembly modes.

## Reviewer notes

I reviewed the fix delta 5fcdbe4b..3ac3fd5f and the code it reaches: Store and StateEntry, State<T>, IStore and its test doubles, StateTransactionBehavior, the reset-store handler and ChangeRoute, the four golden files, and the store lifetime tests. I compared the store with its pre-task version at 607e54bc.

All six earlier findings are resolved. The token value is attached before the source, and a removed state reads a cancelled token. Commit rejects a token from an earlier lifetime. Rollback restores only when the expected instance is still live. A failed load completes and is logged, which matches the old behavior.

One assertion in store-get-or-add-tests.cs changed: a check that the second initialization task is a different object became a check for two publications. This is not a weakened check. Completed async tasks can be the same cached object, the new assertion measures the second initialization directly, and Results explains the change.

The recorded results cover the changed test files. They do not list client-integration-tests or timewarp-state-plus-tests. I read the client integration store lifecycle and transaction tests and found no conflict with the new rules, so I leave those runs to CI and raise no finding. There are no new findings.
