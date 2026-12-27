# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 607e54bc97d96134045927da1fec67df61def385..422dbcbef5b595ea4ee40a3a24bfca8b0d9c5f57
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state/state/state.cs:39

Violation. Four generator golden tests fail on this commit. Trigger (produced): [IgnoreDataMember] on State<T>.IsDisposed removes the F_IsDisposed copy and its accessor class from every generated clone, but tests/timewarp-state-source-generator-tests/golden/{clone,counter,failures,shapes}.verified.txt still expect them. Targeted command, run to check this one suspicion: `dotnet fixie --no-build -c Release --tests 'GoldenParity_.*'` in tests/timewarp-state-source-generator-tests gave 2 passed, 4 failed. Given_Clone differs at the IsDisposed accessor line; the other three failures match the golden files that contain the same line. Impact: CI goes red. The recorded Results cover only StoreGetOrAddTests, so they do not cover the generator output this change alters. Fix: regenerate the four files with TIMEWARP_STATE_UPDATE_GOLDEN=1, confirm the diff removes only the IsDisposed copy and accessor, state the reason in ## Results, and record a run of the generator test project and the other affected test projects. Recurrence: the golden tests already catch this when they are run.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state/store/store.cs:197

Violation. The initialization task now faults when the StateInitializedNotification publish fails; before, the failure was logged and the task completed. Trigger (produced): a persistence load throws, for example browser storage that cannot be read during prerender, or stored JSON that no longer fits the state (PersistenceService rethrows the JsonException). Impact: StateInitializationPreProcessor awaits the faulted task and rethrows, so every later action on that state fails until RemoveState or Reset, and WaitForInitializationAsync throws in pages. This is option (a) of RR-core-04, which kanban/to-do/197 (RR-x-04) rejects: 'Option (a), failing the action, would break every prerendered page.' It chose option (b), where the pre-processor keeps going. Card 196 does not ask for the change and says to change only what it names. Fix: log and complete normally, as before, and return a plain Task instead of Task<StateInitializedNotification>. Change Report_Failed_Initialization_And_Retry_After_Removal to assert that a failed load is logged, the wait completes, and a fresh load runs after removal. Leave the load outcome to 197. Recurrence: that real-store test, plus an action sent after a failed load.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state/store/store.cs:189

Violation. Release disposes the entry's CancellationTokenSource, but removed state instances still point to it, and State<T>.CancellationToken reads `.Token`, which throws ObjectDisposedException on a disposed source. Trigger (produced): RemoveState or Reset runs while a handler or component holds a state reference across an await, and that code then calls a generated dispatch method (all of them read CancellationToken) or reads the token itself. Impact: the caller gets ObjectDisposedException where it used to get a cancelled token. StateTransactionBehavior does not treat that as cancellation, so it logs a warning, publishes an ExceptionNotification and, by default, returns a default response. Share_The_Dispatch_Token_Across_Clones_And_Dispose_Only_The_Live_Clone misses it because it saves the token before removal. Found by reading the code; not reproduced. Fix: cancel the entry source without disposing it (it has no timer), or have Attach store the CancellationToken value and return that from the property. Recurrence: a real-store test that reads the token from both the original and the clone after RemoveState and expects a cancelled token.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state/features/pipeline/state-transaction-behavior.cs:84

Opportunity. The behavior tests `Store is Store` in three places (lines 84, 118 and 188) and keeps a second path for any other IStore. Store is the only production IStore, so the fallback exists only for test fakes. Trigger (produced): the overlap, rollback and clone-validation tests use RecordingStore, so they exercise the fallback and never reach GetForDispatch, Commit or TryRollback. Impact: the rollback and overlap rules are no longer tested on the path that ships; only the two cancellation tests reach it. Fix: use one path. Put the three operations on one contract that both Store and the fake implement (breaking IStore is allowed), or run those tests on the real Store, and delete the fallback branches. Recurrence: with a single contract, a second path cannot be written.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state/store/store.cs:74

Violation of the card's scope. The rewrite drops the store's debug logs for get, set and remove, and the 'State was removed while processing' log. Trigger (produced): any RemoveState, Reset, or a commit after removal now leaves no store log. Impact: removal and lost commits are harder to diagnose, and the public EventIds Store_GetState (102), Store_SetState (104) and Store_RemoveState (105) have no emitter. The card does not name this and Results does not mention it. Fix: restore the logs in GetOrCreate, Commit and Remove with their existing event ids. If the removal is intended, delete the three ids and say so in Results. Recurrence: a real-store test that asserts the remove event is logged.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: tests/test-app/test-app-client/features/application/application-state/application-state.reset-store.cs:29

Opportunity. ResetStoreActionSet.Handler calls Store.Reset() and then passes its own cancellationToken to RouteState.ChangeRoute. Trigger (produced): with this change, Reset cancels that token, so the follow-up action always starts already cancelled. Impact: it still navigates today, because ChangeRoute and the behaviors I read do not check the token, but it stops working once any of them does, and it is a pattern users of the library may copy. Fix: call ChangeRoute(newRoute: "/") without the external token, so it uses the fresh RouteState entry's token, and add a line to the handler's Design region that Reset cancels the running action. Recurrence: the existing reset-store end-to-end test covers the navigation.

## Reviewer summary

I reviewed 422dbcbe against task 196 and its goal restatement. The core design matches the card. One StateEntry per state type holds the lock, live and previous instances, initialization task and token source. Dispatched actions get the entry's token, rollback checks identity under the lock, and the live state is disposed on removal and at scope end. The restatement matches the task, so I recorded no misread.

Three bugs need a fix pass:
- M1: four generator golden tests now fail, because ignoring IsDisposed changed the generated clones. The recorded results cover only the store tests, so this was missed.
- M2: the initialization task now faults when a load fails, so every later action on that state fails. Card 197 explicitly decided against this because it would break prerendered pages, and card 196 does not ask for it.
- M3: the entry disposes its token source on removal, so a stale state reference throws ObjectDisposedException instead of seeing a cancelled token.

Three smaller findings are also open: production-only branches the transaction tests never reach (M4), dropped store debug logs (M5), and a test-app handler that passes on the token it just cancelled (M6).

I ran one targeted command: `dotnet fixie --no-build -c Release --tests 'GoldenParity_.*'` in tests/timewarp-state-source-generator-tests, to check M1. Result: 2 passed, 4 failed. I ran no build, full test run or audit. M2, M3 and M6 come from reading the code, not from a reproduction. I added the review status to `## Results` in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
