# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: cea6ab801f09534843e20308111703f60d6ca1e8..1c93a8cda3105a84ef20f3eeb691019dbfffbc16
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state/features/pipeline/exception-notification.cs:23

Violation, now fixed. `RequestName` returned `RequestType.Name`, which is just "Action" for the library's standard `XActionSet.Action` shape, so a subscriber could not tell which request failed. Commit 16b9978e returns `RequestType.FullName ?? RequestType.Name`. It adds the rollback test `Include_Action_Set_In_Notification_When_Nested_Action_Fails`, whose failing request is a nested `FailActionSet.Action`, and updates the `ThrowAction` name assertion to the full name.

## Reviewer notes

Reviewed the changes since round 1 (d46a68bb to 1c93a8cd outside the kanban folder, which is commit 16b9978e) against M1, the task card, the restated goal and the recorded Results, using the tw-review-standards rubric.

M1 is resolved. `RequestName` uses the full type name with the simple name as fallback, the same pattern the telemetry code uses for state keys. For a nested action the full name includes the state and the action set. No reader of `ExceptionNotification.RequestName` outside the tests was found in this repository, so the longer value breaks no caller here.

The new test drives a nested `FailActionSet.Action` through the real behavior and would fail if the name went back to the simple form. `GetEnclosingStateType` walks up through the action set to the state, so the fixture takes the normal path. Making the fixture partial and adding a `CancellationToken` property supports the dispatch method the source generator now emits for that action set. This affects test code only.

The recorded validation covers the fix: the build and audit were rerun on it, and execution of the Fixie tests is left to CI. The restated goal matches the task. No targeted command was needed, no gates were run, and there are no new findings.
