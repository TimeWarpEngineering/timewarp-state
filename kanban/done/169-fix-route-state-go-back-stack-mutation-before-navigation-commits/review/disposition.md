# Disposition — task 169

**Date:** 2026-11-29
**Outcome:** clean
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 (general, effort 2) raised M1 (bug: reconciliation pushed empty crumbs for URLs that were not on the stack) and
M2 (nit: a fault from a synchronously completed `Send` escaped the `LocationChanged` handler). The fix pass
`ec3f69e3` made reconciliation truncate-only through a shared `TruncateTo → bool`, made `PushRouteInfo` the only
place that pushes, and put the synchronous path under the same catch-and-log. Round 2 confirmed both fixes against the
diff and the new tests and raised no new findings. Final ledger: `review/round-2/merged.md`.

## Exception log (if accepted-exceptions)

None.

## Escalations

None.
