# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a355300862c49ed3279945a32814ad20068672b0..cea6ab801f09534843e20308111703f60d6ca1e8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state/features/pipeline/exception-notification.cs:23

Violation. `RequestName => RequestType.Name` does not identify the request for the library's standard action shape, so RR-core-06 is only partly fixed. Trigger (produced): any failing action declared as `XActionSet.Action`, for example `RouteState.ChangeRouteActionSet.Action` (source/timewarp-state-plus/features/routing/route-state/route-state.change-route.cs:20). A search of source, tests and samples finds 175 `Action` type declarations. Impact: `RequestName` is the constant "Action" for all of them, so a subscriber that reports it still cannot tell which request failed. The new assertion in tests/timewarp-state-tests/pipeline/state-transaction-behavior-rollback-tests.cs:90 passes only because its fixture is named `ThrowAction`. Fix: derive the name from `RequestType.FullName ?? RequestType.Name`, which matches how ActionTrackingBehavior, RenderSubscriptionsPostProcessor and JsonRequestHandler name requests in their logs. Alternatively delete `RequestName` and keep only `RequestType`, since no reader of `RequestName` was found in the org and the card's fix says to drop the string. Recurrence: if `RequestName` stays, add a rollback test whose failing request is a nested `SomethingActionSet.Action` and assert that the name includes the action set, and update the `ThrowAction` name assertion to the new format.

## Reviewer notes

Reviewed the full source and test diff against the task card, the implementer's restated goal and the recorded Results, using the tw-review-standards rubric.

RR-core-06: the behavior passes `typeof(TRequest)` and the notification carries the type, but the derived `RequestName` is "Action" for the standard nested action shape (M1, open).

RR-core-07: events 202 and 705 now have names that match their fields.

RR-core-08: the converter is untouched. The new cases for midpoint rounding, undefined enum numbers and UTC strings turned into local time agree with the code as read, and the DateTime test checks Kind, so it also works on a UTC machine.

RR-core-10: `Read` returns an independent immutable result, the static snapshot and `GetComponentOrder` are gone, and both test hosts call the `ILogger` extension. The exact behavior order is still asserted in the registry test.

RR-core-11: the options, validator, exception type, equality members, five event ids, project entries, usings and empty suppressions file are deleted. Searches of this repository and of C# and Razor files in the other org repos' master worktrees found no remaining callers. `Store` had already lost its two fields and the old lost-race branch in task 198, which the Notes explain. The remaining initialization guard protects against a replaced lifetime and is rightly kept.

RR-core-12: the Design region now states the limit of the manifest check and names an existing test that reads public PackageReference entries.

The restated goal matches the task. The recorded validation covers the change: the build and audit passed, and the Fixie tests were compiled with execution left to CI. No targeted command was needed, and no gates were run.
