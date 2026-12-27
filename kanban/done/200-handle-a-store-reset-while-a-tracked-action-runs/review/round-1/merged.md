# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2af87f4c1779f9c7993d47879c6358edfb4e8fca..c6ac445b7e416a069be0cbe1442ed7c5ee7a8be7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/client-integration-tests/pipeline/action-tracking-tests.cs:114

Violation. The new test ReportMissingAction_WhenTrackingIsEmptyOrContainsAnotherAction fails. Trigger (produced): any run of this suite. AssertMissingAction expects Send to throw InvalidOperationException, but StateTransactionBehavior catches handler exceptions, publishes ExceptionNotification and returns default unless TimeWarpStateOptions.RethrowHandlerExceptions is set, and the client-integration TestingConvention does not set it. Checked with one targeted command, run from tests/ because reading the code suggested the assertion could not hold: `dotnet fixie client-integration-tests --configuration Release --no-build --tests '*ReportMissingAction*'`. Result: 1 failed, 'should throw System.InvalidOperationException but did not', at line 114. Impact: CI goes red, and the real-mismatch message has no working test. Fix: keep the real pipeline and assert the published exception, as state-transaction-tests.cs PublishExceptionNotification_OnException does: remove ApplicationState before each send, send the unmatched completion, then assert Store.GetState<ApplicationState>().ExceptionMessage is 'Action was not found in the active action list.' for both the empty and the populated list. Do not turn on RethrowHandlerExceptions for the shared host; other tests there rely on Send not throwing. Then run the action tracking tests and record the result in work.md, which now says only that the file compiled. Recurrence: running the new tests before recording Results.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tests/client-integration-tests/pipeline/action-tracking-tests.cs:69

Violation. IgnoreCompletion_WhenResetLeavesTrackingEmpty does not cover the defect this card fixes. Trigger (produced): the old handler with an empty list after a reset. There the seedless Aggregate throws, StateTransactionBehavior swallows the exception and rolls back, and ActiveActions is still empty, so the only assertion holds with or without the fix. This follows from reading the code; the test was not run against the old handler. Impact: the empty-list case the task asks to test could regress unnoticed. Fix: also assert that no exception was published, for example Store.GetState<ApplicationState>().ExceptionMessage.ShouldBeNull() after RunAcrossReset (Store.Reset has already cleared ApplicationState by then). Add the same assertion to PreserveNewStart_WhenSameActionRunsAgainAfterReset before its final completion. Recurrence: the assertion itself, which fails if the token check is removed.

## Reviewer summary

The product fix for RR-plus-05 looks correct, but the new tests need a fix pass: one fails, and one cannot catch the bug it is meant to cover.

The fix: the start handler records the ActionTrackingState lifetime token, and the behavior passes it to the completion. The completion handler ignores a completion whose token is from before the reset. Real mismatches still reach the intended exception, now built with string.Join. I found no product-code defect by reading the store, clone and transaction paths.

M1: ReportMissingAction_WhenTrackingIsEmptyOrContainsAnotherAction expects Send to throw. StateTransactionBehavior swallows handler exceptions unless RethrowHandlerExceptions is set, and this test host does not set it. I ran that one test against the existing Release build and it failed with "should throw System.InvalidOperationException but did not". CI will be red.

M2: for the same reason, IgnoreCompletion_WhenResetLeavesTrackingEmpty should also pass on the old handler, so it does not cover the empty-list case. This comes from reading the code; I did not run it against the old handler.

The work.md record says the test file compiled and that CI runs it, so the implementer never saw the failure. The implementer's restated goal matches the task, so there is no misread. I ran no full build, full test run or audit, and I did not run the other two new tests. I added a round 1 review note to work.md under Results.

## Reviewer detail

fix pass needed for open findings M1, M2
