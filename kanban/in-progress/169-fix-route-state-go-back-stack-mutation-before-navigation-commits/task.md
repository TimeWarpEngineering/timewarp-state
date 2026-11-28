# Fix RouteState.GoBack stack mutation before navigation commits

## Description

From `timewarp-architecture` RFC task 541 (Objective bug B1, unanimously confirmed across 3 reviewers):

`RouteState.GoBack` (`source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`, lines 49–57) pops `amountToGoBack` entries off `RouteState.RouteStack` **before** calling `NavigationManager.NavigateTo(target.Url)`:

```csharp
for (int i = 0; i < amountToGoBack; i++)
{
  RouteState.RouteStack.Pop();
}

var target = RouteState.RouteStack.Peek();
NavigationManager.NavigateTo(target.Url);
```

Because `NavigationManager.NavigateTo` returns before async location-changing handlers finish (`RemoteNavigationManager.NavigateToCore` / `WebAssemblyNavigationManager.NavigateToCore` start `PerformNavigationAsync` without awaiting it), `StateTransactionBehavior` commits the popped clone immediately. When a `NavigationManager.RegisterLocationChangingHandler` calls `PreventNavigation()` (for example, an unsaved-changes leave guard where the user clicks "Stay"), `PreventNavigation` neither throws nor cancels the `GoBack` action token, leaving `RouteStack` / `TwBreadcrumb` silently corrupted (missing the current route the user stayed on).

**Approved fix shape (do NOT pop by remembered count):**
1. `RouteState.GoBack` computes the target entry at depth `amountToGoBack` (clamped to `RouteStack.Count - 1`, matching `CanGoBack`) **without mutating `RouteStack`**, and calls `NavigationManager.NavigateTo(target.Url)`.
2. A long-lived `NavigationManager.LocationChanged` subscriber in `TimeWarp.State.Plus` reconciles `RouteStack` when navigation actually commits by truncating to the committed URL (using the same idempotent `TruncateToOrPush` logic `PushRouteInfo` already uses), **not** by popping a remembered count:
   - A prevented navigation does not raise `LocationChanged`, so nothing mutates on Stay and no stale pending pop is left behind for a later visit.
   - Truncate-to-committed-URL is idempotent with `TwPageTitle.OnAfterRenderAsync` → `PushRouteInfo` (no race between two actions under `StateTransactionBehavior`'s clone model).
   - Pages that do not render `TwPageTitle` (e.g., `ShowInBreadcrumbs=false`, `ForbiddenPage`, `NotFoundPage`) still shrink the stack cleanly when `LocationChanged` fires.
   - **Title preservation:** An empty title from the `LocationChanged` reconciliation must **not** overwrite a non-empty `PageTitle` already stored for that URL (so a late `LocationChanged` cannot wipe the title `TwPageTitle` just wrote).
   - Subscribe before any navigation occurs (including synchronous test doubles that raise `LocationChanged` inside `NavigateTo`).
   - Do not throw from `GoBack` to force a transaction rollback.

## Requirements

- [x] Update `RouteState.GoBack` (`source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`) to compute the target URL without mutating `RouteStack`, then call `NavigationManager.NavigateTo(target.Url)`.
- [x] Add a long-lived `NavigationManager.LocationChanged` reconciliation path in `TimeWarp.State.Plus` (wired through existing `AddTimeWarpState` / Plus DI registration and disposed cleanly with the scope) that truncates `RouteStack` to the committed URL idempotently, preserving any existing non-empty `PageTitle` for that URL.
- [x] Ensure `PushRouteInfo` (`route-state.push-route-info.cs`) and the `LocationChanged` reconciliation share/agree on `TruncateToOrPush` semantics so running both in either order yields the exact same stack and title.
- [x] Add unit tests in `TimeWarp.State.Plus` using a `NavigationManager` test double that invokes `NotifyLocationChangingAsync` and skips URI update + `LocationChanged` when a handler calls `PreventNavigation()`:
  - `GoBack` with a handler that calls `PreventNavigation()` ("Stay"): URI stays unchanged and `RouteStack` is completely unchanged.
  - `GoBack` with a handler that allows navigation ("Leave"): URI updates and `RouteStack` top is the target URL (including when `PushRouteInfo` also runs).
  - Subsequent `ChangeRoute` or `GoBack` after a prevented `GoBack`: no stale pop fires; stack stays accurate.
  - `LocationChanged` reconciliation preserves an existing non-empty `PageTitle` when no new title is available.
  - `ChangeRoute` continues not to pop before commit.
- [x] Run `./bin/dev build` and the affected Fixie tests cleanly (0 warnings, 0 errors). Full `./bin/dev test` is CI; these files are not Jaribu runfiles.

## Checklist

- [x] `RouteState.GoBack` no longer pops `RouteStack` before `NavigationManager.NavigateTo`
- [x] Long-lived `LocationChanged` subscriber truncates to committed URL idempotently without wiping existing titles
- [x] Test double honoring `NotifyLocationChangingAsync` / `PreventNavigation()` covers Stay, Leave, subsequent navigation, `PushRouteInfo` interplay, and `ChangeRoute`
- [x] Design regions updated in `route-state.go-back.cs` and any new/changed files
- [x] `./bin/dev build` passes with 0 warnings. Affected Fixie tests pass. Full `./bin/dev test` is CI.

## Results

`GoBack` reads the target entry and navigates. `RouteStackLocationReconciler` subscribes in its constructor, is registered from `AddTimeWarpStateRouting`, and is created with `RouteState`. `LocationChanged` sends `ReconcileRouteStack`, which shares `TruncateToOrPush` with `PushRouteInfo`. An empty title keeps a stored title. Disposing the scope removes the subscription. The first audit failed on a new `BL0016` pragma in the test double; the double no longer calls through `InvokeAsync`, so the diagnostic is gone and the pragma is not in the tree.

### How to validate

Smoke: seed routes A, B, C (C on top) and call `GoBack` while a location-changing handler calls `PreventNavigation`.
Expect: the URI stays on C and the stack is still C, B, A, including titles. A later `GoBack` that is allowed lands on B with A under it. A later `ChangeRoute` to a new URL pushes that URL above C.

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `tests/timewarp-state-plus-tests/features/routing/go-back-navigation-commit-tests.cs` — not a Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. `dotnet fixie timewarp-state-plus-tests --no-build --tests '*GoBackNavigationCommit*'` — 11 passed.
- `tests/timewarp-state-plus-tests/features/routing/go-back-repro-tests.cs` — not a Jaribu runfile; CI runs it. `dotnet fixie timewarp-state-plus-tests --no-build --tests '*GoBack*'` — `GoBack_Should` 3 passed.
- `tests/timewarp-state-plus-tests/features/routing/push-route-info-tests.cs` — not a Jaribu runfile; CI runs it. `dotnet fixie timewarp-state-plus-tests --no-build --tests '*Route*'` — `PushRouteInfo_Should` 5 passed.
- `tests/timewarp-state-plus-tests/features/routing/change-route-tests.cs` — not a Jaribu runfile; CI runs it. `dotnet fixie timewarp-state-plus-tests --no-build --tests '*Route*'` — `ChangeRoute_Should` 2 passed.
- `ganda repo audit` — pass, 42 passed, 0 failed. The commit hook then failed `package-pin-currency`; `TimeWarp.Terminal` is now 2.0.0-beta.3 and the re-audit passed.

## Notes

- Origin: `timewarp-architecture` RFC task 541 (approved by Steven 2026-11-29), Objective bug B1.
- Key files: `source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.cs`.

## Goal (implementer restatement)

`GoBack` chooses the history entry at the requested depth and calls `NavigationManager.NavigateTo` without popping `RouteStack`. The stack changes only when navigation commits. A scoped `LocationChanged` subscriber, created with `RouteState` and disposed with the scope, truncates to the committed URL using the same `TruncateToOrPush` rules as `PushRouteInfo`. An empty title leaves a stored title in place. `PreventNavigation` leaves the URI and the stack untouched, including on the next `GoBack` or `ChangeRoute`. `ChangeRoute` still does not pop before navigation commits.

Acceptance: Stay, Leave, a later navigation, title preservation, both orders of `PushRouteInfo` and reconciliation, and `ChangeRoute` are covered by a navigation double that honors `PreventNavigation`. `./bin/dev build` succeeds, those tests pass, and `ganda repo audit` is clean.

## Session

- Filed from `timewarp-architecture` RFC task 541 approval (2026-11-29).
- Commit attest failed `package-pin-currency` because `TimeWarp.Terminal` was pinned at 2.0.0-beta.2. Brought the central pin to 2.0.0-beta.3.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T23:40:04Z
