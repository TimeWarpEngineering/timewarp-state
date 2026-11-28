# Round 2 — general
**Date:** 2026-11-29
**Scope reviewed:** fix delta `ec3f69e3` (fix: keep route reconciliation from pushing an empty crumb) against round-1
`merged.md`, plus the updated `## Results` and `### How to validate` on `task.md`.

## Summary

The fix pass replaces `TruncateToOrPush` with `TruncateTo(url, title) → bool`. `ReconcileRouteStack` discards the
result and never pushes. `PushRouteInfo` pushes only when `TruncateTo` returns false. Either order now gives the same
stack: a new URL is recorded only by `PushRouteInfo`, and a URL already stored is truncated to that entry, keeping a
stored title when the incoming title is empty. `RouteStackLocationReconciler.OnLocationChanged` now wraps both the
synchronous `Send` call and `GetResult()` on a completed `ValueTask` in the same catch-and-log as the async path. Tests
were updated: the two `ChangeRoute` cases now expect an unchanged stack. New tests cover a `LocationChanged` that does
not match, both orders for a new URL, and a faulted completed `Send` (`ReconcileSender.Fault`, `CapturingLogger`). The
doubles moved to a partial file (371 + 204 lines, both under 500). No source references to `TruncateToOrPush` remain.
The only matches are stale `bin/` and `obj/` DLLs.

## Prior findings

- **M1 (bug): fixed.** `route-state.reconcile-route-stack.cs:37` calls `_ = RouteState.TruncateTo(action.Url, string.Empty)`.
  `route-state.truncate-to.cs:24-27` returns false without mutating when the URL is absent.
  `route-state.push-route-info.cs:41-45` pushes on false. The test
  `LocationChanged_To_A_Url_That_Is_Not_On_The_Stack_Leaves_The_Stack_Unchanged` covers the case M1 asked for, and
  `PushRouteInfo_And_LocationChanged_Agree_When_The_Url_Is_New` covers order independence.
- **M2 (nit): fixed.** `route-stack-location-reconciler.cs:57-76`: the try block covers `Sender.Send(...)` and
  `send.GetAwaiter().GetResult()`, and the catch logs through the shared `LogReconciliationFailure`.
  `LocationChanged_Logs_A_Fault_From_A_Completed_Send` asserts no throw, an unchanged stack, and the logged exception.

## Issues

None new.

Notes, not findings:
- Before `PushRouteInfo` runs (and on pages that never render `TwPageTitle`), the top of the stack is the previous
  page, not the current URI. A `GoBack` from there targets one entry deeper than the user might expect. `master` does
  the same, because `LocationChanged` did nothing there and `GoBack` popped by count. This is not a regression, and the
  task scopes it out by approving truncate-only reconciliation.
- The implementer edited the `## Requirements` line from "using `TruncateToOrPush`" to "share `TruncateTo`.
  Reconciliation does not push." That is the deliberate spec change round-1 M1 asked for, and `## Session` records it.
  The spec was not weakened silently.

## Recorded gates

`## Results` records `./bin/dev build` (0 warnings, 0 errors), the targeted Fixie runs (`*GoBackNavigationCommit*` 14
passed, `*PushRouteInfo*` 5 passed), and `ganda repo audit` (42 passed, 1 warning). That covers the delta. No gate was
re-run.
