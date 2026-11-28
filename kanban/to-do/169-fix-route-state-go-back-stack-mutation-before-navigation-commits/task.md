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

- [ ] Update `RouteState.GoBack` (`source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`) to compute the target URL without mutating `RouteStack`, then call `NavigationManager.NavigateTo(target.Url)`.
- [ ] Add a long-lived `NavigationManager.LocationChanged` reconciliation path in `TimeWarp.State.Plus` (wired through existing `AddTimeWarpState` / Plus DI registration and disposed cleanly with the scope) that truncates `RouteStack` to the committed URL idempotently, preserving any existing non-empty `PageTitle` for that URL.
- [ ] Ensure `PushRouteInfo` (`route-state.push-route-info.cs`) and the `LocationChanged` reconciliation share/agree on `TruncateToOrPush` semantics so running both in either order yields the exact same stack and title.
- [ ] Add unit tests in `TimeWarp.State.Plus` using a `NavigationManager` test double that invokes `NotifyLocationChangingAsync` and skips URI update + `LocationChanged` when a handler calls `PreventNavigation()`:
  - `GoBack` with a handler that calls `PreventNavigation()` ("Stay"): URI stays unchanged and `RouteStack` is completely unchanged.
  - `GoBack` with a handler that allows navigation ("Leave"): URI updates and `RouteStack` top is the target URL (including when `PushRouteInfo` also runs).
  - Subsequent `ChangeRoute` or `GoBack` after a prevented `GoBack`: no stale pop fires; stack stays accurate.
  - `LocationChanged` reconciliation preserves an existing non-empty `PageTitle` when no new title is available.
  - `ChangeRoute` continues not to pop before commit.
- [ ] Run `./bin/dev build` and `./bin/dev test` cleanly (0 warnings, 0 errors).

## Checklist

- [ ] `RouteState.GoBack` no longer pops `RouteStack` before `NavigationManager.NavigateTo`
- [ ] Long-lived `LocationChanged` subscriber truncates to committed URL idempotently without wiping existing titles
- [ ] Test double honoring `NotifyLocationChangingAsync` / `PreventNavigation()` covers Stay, Leave, subsequent navigation, `PushRouteInfo` interplay, and `ChangeRoute`
- [ ] Design regions updated in `route-state.go-back.cs` and any new/changed files
- [ ] `./bin/dev build` and `./bin/dev test` pass with 0 warnings

## Notes

- Origin: `timewarp-architecture` RFC task 541 (approved by Steven 2026-11-29), Objective bug B1.
- Key files: `source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.cs`.

## Session

- Filed from `timewarp-architecture` RFC task 541 approval (2026-11-29).
