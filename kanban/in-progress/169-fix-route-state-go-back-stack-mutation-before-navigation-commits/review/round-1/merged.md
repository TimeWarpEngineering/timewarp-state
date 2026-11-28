# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-state-plus/features/routing/route-state/route-state.reconcile-route-stack.cs:36
  (via `route-state.truncate-to-or-push.cs:36`)
- Description: `LocationChanged` reconciliation calls `TruncateToOrPush(url, "")`. A committed URL that is not on
  the stack is pushed with an empty title. `TwPageTitle` pushes only on first render, so these empty entries stay
  after:
  - a query-string change, such as paging or filters
  - a same-page fragment link
  - a page without `TwPageTitle`

  `TwBreadcrumb` then shows crumbs with no text, and an older crumb becomes an empty link. Before this change,
  `LocationChanged` never added entries. The task asks only that reconciliation truncate ("still shrink the stack
  cleanly"). Two `ChangeRoute` tests assert the `""` entry.
- Suggestion: Make reconciliation truncate-only. Share a `TruncateTo(url, title) → bool` (false when there is no
  match), and have `PushRouteInfo` push when it returns false. Order independence still holds. Update the two
  `ChangeRoute` tests. Add a test: a `LocationChanged` to a URL that is not on the stack leaves the stack unchanged.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/timewarp-state-plus/features/routing/route-stack-location-reconciler.cs:61
- Description: An exception from a synchronously completed `Send` escapes the `LocationChanged` handler and fails
  the navigation (`LocationChangeException`). The same exception on the async path is logged and swallowed. This
  only matters when `RethrowHandlerExceptions` is on.
- Suggestion: Put the synchronous path under the same try/catch-and-log.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots were listed for this review and the kitchen has no `evidence/` folder. I viewed none.
