# Round 2 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-state-plus/features/routing/route-state/route-state.reconcile-route-stack.cs:37
- Description: (round 1) `LocationChanged` reconciliation pushed absent URLs with an empty title, which left empty crumbs.
- Source: general
- Disposition notes: Fixed in `ec3f69e3`. `TruncateTo` returns false when the URL is absent, reconciliation discards
  that result, and only `PushRouteInfo` pushes. Covered by
  `LocationChanged_To_A_Url_That_Is_Not_On_The_Stack_Leaves_The_Stack_Unchanged` and
  `PushRouteInfo_And_LocationChanged_Agree_When_The_Url_Is_New`.

### M2 — Severity: nit — Status: fixed
- File: source/timewarp-state-plus/features/routing/route-stack-location-reconciler.cs:57
- Description: (round 1) A fault from a synchronously completed `Send` escaped the `LocationChanged` handler.
- Source: general
- Disposition notes: Fixed in `ec3f69e3`. The synchronous path is in the same try/catch-and-log as the async path.
  Covered by `LocationChanged_Logs_A_Fault_From_A_Completed_Send`.

## Duplicates / conflicts

- None. Single reviewer. No new findings this round.

## Evidence

- No screenshots were listed for this review and the kitchen has no `evidence/` folder. I viewed none.
