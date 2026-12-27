# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a355300862c49ed3279945a32814ad20068672b0..cea6ab801f09534843e20308111703f60d6ca1e8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state/features/pipeline/exception-notification.cs:23

Violation. `RequestName => RequestType.Name` does not identify the request for the library's standard action shape, so RR-core-06 is only partly fixed. Trigger (produced): any failing action declared as `XActionSet.Action`, for example `RouteState.ChangeRouteActionSet.Action` (source/timewarp-state-plus/features/routing/route-state/route-state.change-route.cs:20). A search of source, tests and samples finds 175 `Action` type declarations. Impact: `RequestName` is the constant "Action" for all of them, so a subscriber that reports it still cannot tell which request failed. The new assertion in tests/timewarp-state-tests/pipeline/state-transaction-behavior-rollback-tests.cs:90 passes only because its fixture is named `ThrowAction`. Fix: derive the name from `RequestType.FullName ?? RequestType.Name`, which matches how ActionTrackingBehavior, RenderSubscriptionsPostProcessor and JsonRequestHandler name requests in their logs. Alternatively delete `RequestName` and keep only `RequestType`, since no reader of `RequestName` was found in the org and the card's fix says to drop the string. Recurrence: if `RequestName` stays, add a rollback test whose failing request is a nested `SomethingActionSet.Action` and assert that the name includes the action set, and update the `ThrowAction` name assertion to the new format.

## Reviewer summary

Round 1 review of task 201 at cea6ab80 (diff master...HEAD). One bug is open, so the walk needs a fix pass.

M1: `ExceptionNotification.RequestName` now returns `RequestType.Name`. By this library's own convention, most actions are a type called `Action` nested inside an action set, such as `RouteState.ChangeRouteActionSet.Action`. For those, `RequestName` is just "Action", so it still does not say which request failed. The new test uses `ThrowAction`, a type without that shape, so it does not show the problem. `RequestType` itself is correct.

The other card items hold up on reading:
- Events 202 and 705 have their own names.
- The process-wide manifest snapshot and `GetComponentOrder` are gone, and both test hosts use the new `ILogger` extension.
- The RR-core-11 deletions left no callers in this repository. A search of the C# and Razor files in the other org repos' master worktrees also found none.
- The converter is unchanged and its current behavior is recorded in tests.
- The no-Blazor Design region names a test that exists and does check public package references.

The implementer's restated goal matches the task, so there is no misread to record.

I ran no build, tests or audit. The recorded results say the build passed with 0 warnings and 0 errors, and the audit passed 45 checks with 0 failures and 4 warnings. The affected Fixie tests were only compiled locally, so they still have to pass in CI. The public API breaks are intended, and the commit is marked breaking.

## Reviewer detail

fix pass needed for open findings M1
