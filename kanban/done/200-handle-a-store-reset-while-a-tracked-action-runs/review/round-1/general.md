# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2af87f4c1779f9c7993d47879c6358edfb4e8fca..c6ac445b7e416a069be0cbe1442ed7c5ee7a8be7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/client-integration-tests/pipeline/action-tracking-tests.cs:114

Violation. The new test ReportMissingAction_WhenTrackingIsEmptyOrContainsAnotherAction fails. Trigger (produced): any run of this suite. AssertMissingAction expects Send to throw InvalidOperationException, but StateTransactionBehavior catches handler exceptions, publishes ExceptionNotification and returns default unless TimeWarpStateOptions.RethrowHandlerExceptions is set, and the client-integration TestingConvention does not set it. Checked with one targeted command, run from tests/ because reading the code suggested the assertion could not hold: `dotnet fixie client-integration-tests --configuration Release --no-build --tests '*ReportMissingAction*'`. Result: 1 failed, 'should throw System.InvalidOperationException but did not', at line 114. Impact: CI goes red, and the real-mismatch message has no working test. Fix: keep the real pipeline and assert the published exception, as state-transaction-tests.cs PublishExceptionNotification_OnException does: remove ApplicationState before each send, send the unmatched completion, then assert Store.GetState<ApplicationState>().ExceptionMessage is 'Action was not found in the active action list.' for both the empty and the populated list. Do not turn on RethrowHandlerExceptions for the shared host; other tests there rely on Send not throwing. Then run the action tracking tests and record the result in work.md, which now says only that the file compiled. Recurrence: running the new tests before recording Results.

### M2 — Severity: bug — Status: open

- Location: tests/client-integration-tests/pipeline/action-tracking-tests.cs:69

Violation. IgnoreCompletion_WhenResetLeavesTrackingEmpty does not cover the defect this card fixes. Trigger (produced): the old handler with an empty list after a reset. There the seedless Aggregate throws, StateTransactionBehavior swallows the exception and rolls back, and ActiveActions is still empty, so the only assertion holds with or without the fix. This follows from reading the code; the test was not run against the old handler. Impact: the empty-list case the task asks to test could regress unnoticed. Fix: also assert that no exception was published, for example Store.GetState<ApplicationState>().ExceptionMessage.ShouldBeNull() after RunAcrossReset (Store.Reset has already cleared ApplicationState by then). Add the same assertion to PreserveNewStart_WhenSameActionRunsAgainAfterReset before its final completion. Recurrence: the assertion itself, which fails if the token check is removed.

## Reviewer notes

Reviewed the full branch diff against task.md, the implementer's goal restatement, and the recorded Results, along with the code it reaches: Store and StateEntry (token creation, Commit, Remove, Reset), State lifetime attachment, ActionTrackingState.Clone, StateTransactionBehavior, ActiveActionBehavior, its unit tests, and the client integration test host.

Product code: no finding. The start handler reads the state once, so the list it adds to and the token it records belong to the same lifetime. The store re-attaches the same token when it commits a clone, so ordinary clones between start and completion do not look like a reset. Reset and RemoveState cancel and drop the token source, so the next state has a different token. The check runs before removal, which protects the same action instance when it is started again after a reset. A completion built without a token still goes through the mismatch path, and string.Join handles an empty list. The new properties are internal, so the public API does not change.

Tests: two bugs, both because StateTransactionBehavior swallows handler exceptions by default. M1 is a test that fails when run, confirmed with one targeted command. M2 is a test that would also pass on the old handler, established by reading the code.

Record: work.md says the test file compiled and leaves running it to CI, so it does not show the new tests passing. The goal restatement matches the task; no misread to record.
