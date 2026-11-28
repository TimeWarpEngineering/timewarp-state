# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs `master`: `route-state.go-back.cs`, `route-state.change-route.cs`, `route-state.cs`,
`route-state.push-route-info.cs`, new `route-state.truncate-to-or-push.cs`, `route-state.reconcile-route-stack.cs`,
`route-stack-location-reconciler.cs`, `service-collection-extensions.cs`, global usings, the `TimeWarp.Terminal`
pin bump, and `go-back-navigation-commit-tests.cs`. I also read the call sites they depend on: `Store.GetState`,
`StateTransactionBehavior`, `TwPageTitle.razor`, and `TwBreadcrumb.razor`.

## Summary

`GoBack` now reads the target at the clamped depth and navigates without popping. A scoped
`RouteStackLocationReconciler` subscribes to `LocationChanged` when `RouteState` is first resolved through DI. It
sends `ReconcileRouteStack`, which shares `TruncateToOrPush` with `PushRouteInfo`, and an empty title keeps a
stored title. That fixes the Stay case and keeps the two actions order-independent. DI constructor selection
((), (sender), (sender, reconciler)) is unambiguous, and the DI test covers subscribing and unsubscribing.
`StateTransactionBehavior` installs the clone as the live state and later reads go through `Store.GetState`, so
nesting a reconcile inside a synchronous `NavigateTo` does not lose an update.

The main risk is that reconciliation also **pushes** URLs that are not on the stack, with an empty title. Before
this change, a `LocationChanged` never added a breadcrumb entry. Now every committed URL change does, including
changes that `TwPageTitle` (first render only) never records.

The goal restatement matches the task. No misread.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-state-plus/features/routing/route-state/route-state.reconcile-route-stack.cs:36
  (via `route-state.truncate-to-or-push.cs:36`)
- Description: `ReconcileRouteStack` calls `TruncateToOrPush(url, "")`. When the committed URL is not on the stack,
  it pushes a new entry with an empty title. `TwPageTitle` calls `PushRouteInfo` only on `firstRender`. So when a
  URL change re-renders the same page component, no titled push follows: a query-string change (`NavigateTo("/items?page=2")`,
  filters, paging) or a same-page fragment link. The stack keeps an empty-title top entry, and `TwBreadcrumb`
  renders a crumb with no text. Each change adds another one, and an older crumb becomes an empty `<a>` link.
  Pages that never render `TwPageTitle` (error or not-found pages, pages without a title component) also now get
  empty-title crumbs, where before they did not appear at all. Before this change, `LocationChanged` added nothing
  to the stack.
  The task only asks reconciliation to *truncate*: "truncates `RouteStack` to the committed URL", and "pages that do
  not render `TwPageTitle` still shrink the stack cleanly". Pushing is not required. The task does name the shared
  `TruncateToOrPush`, so this follows the brief literally, but the push half changes visible behavior beyond what
  the task asks.
  `ChangeRoute_Pushes_The_New_Url_And_Keeps_The_Current_One` and
  `ChangeRoute_After_A_Prevented_GoBack_Pushes_The_New_Url` assert the `""` entry, so the tests lock this behavior in.
- Suggestion: Make reconciliation truncate-only. When the URL is on the stack, pop down to it and keep its stored
  title. When it is not, change nothing and let `PushRouteInfo` add it with its real title. For example, split
  `TruncateToOrPush` into a shared `TruncateTo(url, title) → bool` (returns false when there is no match) used by both,
  with `PushRouteInfo` pushing on false. Order independence still holds:
  - Reconcile first, URL not on the stack: no-op, then `PushRouteInfo` pushes.
  - Push first: reconcile matches index 0 and keeps the title.

  Update the two `ChangeRoute` tests to expect the stack unchanged after commit (`[C, B, A]`), or unchanged until
  `PushRouteInfo` runs. Add a test: a `LocationChanged` to a URL that is not on the stack leaves the stack unchanged.
  The GoBack Leave, Stay, stale-pop, and title tests are unaffected, because a GoBack target is always on the stack.
- Status: open

### Issue 2 — Severity: nit
- File: source/timewarp-state-plus/features/routing/route-stack-location-reconciler.cs:61
- Description: The two paths handle errors differently. When `Send` completes synchronously and faulted (or throws
  synchronously), the exception propagates out of the `LocationChanged` handler. `NavigationManager` wraps it in
  `LocationChangeException` and fails the navigation. When `Send` completes asynchronously, the error is logged and
  swallowed. With the default `RethrowHandlerExceptions = false`, the pipeline swallows handler errors anyway, so
  this matters only for hosts that opt into rethrow.
- Suggestion: Wrap the synchronous path in the same try/catch-and-log, so a reconciliation failure never breaks
  navigation.
- Status: open

## Recorded gates

`## Results` / `### How to validate` record `./bin/dev build` with 0 warnings and targeted Fixie runs: 11
`GoBackNavigationCommit`, plus `GoBack`, `PushRouteInfo`, and `ChangeRoute` suites. They also record `ganda repo audit`
passing after the `TimeWarp.Terminal` 2.0.0-beta.3 pin bump, which was audit-driven and is policy. The record covers
the change. I ran no gates.
