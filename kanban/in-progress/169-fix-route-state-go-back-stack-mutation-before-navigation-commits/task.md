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
- [x] Ensure `PushRouteInfo` (`route-state.push-route-info.cs`) and the `LocationChanged` reconciliation share `TruncateTo`. Reconciliation does not push. `PushRouteInfo` pushes when `TruncateTo` returns false, so running both in either order yields the exact same stack and title.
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

`GoBack` reads the target entry and navigates. `RouteStackLocationReconciler` subscribes in its constructor, is registered from `AddTimeWarpStateRouting`, and is created with `RouteState`. `LocationChanged` sends `ReconcileRouteStack`, which calls `TruncateTo` and does not push. `PushRouteInfo` uses the same `TruncateTo` and pushes only when the URL is absent. An empty title keeps a stored title. A fault from a synchronous `Send` is logged and does not leave the location handler. Disposing the scope removes the subscription.

### How to validate

Smoke: seed routes A, B, C (C on top) and call `GoBack` while a location-changing handler calls `PreventNavigation`.
Expect: the URI stays on C and the stack is still C, B, A, including titles. A later `GoBack` that is allowed lands on B with A under it. A `LocationChanged` to a URL that is not on the stack leaves C, B, A in place. A later `ChangeRoute` to a new URL changes the URI and leaves that same stack until `PushRouteInfo` records the new URL with its title.

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `tests/timewarp-state-plus-tests/features/routing/go-back-navigation-commit-tests.cs` — not a Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. Doubles live in `go-back-navigation-commit-doubles.cs` (same partial class). `dotnet fixie timewarp-state-plus-tests --configuration Release --no-build --tests '*GoBackNavigationCommit*'` — 14 passed.
- `tests/timewarp-state-plus-tests/features/routing/push-route-info-tests.cs` — not a Jaribu runfile; CI runs it. `dotnet fixie timewarp-state-plus-tests --configuration Release --no-build --tests '*PushRouteInfo*'` — `PushRouteInfo_Should` 5 passed. The filter also re-ran 4 navigation-commit methods whose names contain PushRouteInfo.
- `ganda repo audit` — pass, 42 passed, 0 failed, 1 warning (`vscode-window-icon`).

### Review

- Round 1 (general, effort 2): 1 bug open, 1 nit open, 0 fixed, 0 wontfix. No disposition yet. Ledger:
  `review/round-1/merged.md`. Framework: `review/review-framework.md`.
  - M1 (bug): reconciliation pushes URLs that are not on the stack with an empty title. That leaves empty
    breadcrumbs after query-string or fragment changes. Make it truncate-only.
  - M2 (nit): an exception from a synchronous `Send` escapes the `LocationChanged` handler.
- Round 2 (general, effort 2): re-reviewed fix delta `ec3f69e3`. M1 fixed, M2 fixed, no new findings.
- Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: **clean** (2 rounds, 0 open). Paths: `review/review-framework.md`, `review/round-2/merged.md`,
  `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Origin: `timewarp-architecture` RFC task 541 (approved by Steven 2026-11-29), Objective bug B1.
- Key files: `source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs`, `source/timewarp-state-plus/features/routing/route-state/route-state.cs`.

## Goal (implementer restatement)

`GoBack` chooses the history entry at the requested depth and calls `NavigationManager.NavigateTo` without popping `RouteStack`. The stack changes only when navigation commits. A scoped `LocationChanged` subscriber, created with `RouteState` and disposed with the scope, truncates to a committed URL that is already on the stack. It does not push a URL that is absent, so a query-string change, a fragment link, or a page without `TwPageTitle` does not add an empty crumb. `PushRouteInfo` uses the same `TruncateTo` and pushes only when that returns false, so either order leaves the same stack and an empty title does not replace a stored title. A fault from a synchronous `Send` is logged and does not fail the navigation. `PreventNavigation` leaves the URI and the stack untouched, including on the next `GoBack` or `ChangeRoute`. `ChangeRoute` still does not pop before navigation commits.

Acceptance: Stay, Leave, a later navigation, title preservation, both orders of `PushRouteInfo` and reconciliation (including a URL that is not yet on the stack), a `LocationChanged` that does not match, and `ChangeRoute` are covered by a navigation double that honors `PreventNavigation`. A completed faulted `Send` does not escape the location handler. `./bin/dev build` succeeds, those tests pass, and `ganda repo audit` is clean.

## Session

- Filed from `timewarp-architecture` RFC task 541 approval (2026-11-29).
- Commit attest failed `package-pin-currency` because `TimeWarp.Terminal` was pinned at 2.0.0-beta.2. Brought the central pin to 2.0.0-beta.3.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T23:40:04Z
- Review oracle round 1 (2026-11-29): reviewer general (claude, model claude-opus-5-5), effort 2, turn cap 120,
  session not reported. 2 open findings (M1 bug, M2 nit) in `review/round-1/merged.md`. A fix pass was requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9fb8fabe-c074-4577-9224-2ac73b556986, max-turns 120, artifacts general.md, merged.md — 2026-11-28T23:43:07Z
- Fix pass implement-fix-2: reconciliation is truncate-only. `TruncateTo` returns false when the URL is absent, and `PushRouteInfo` pushes then. A synchronous `Send` fault is logged and does not escape `LocationChanged`. The commit tests were split so the file stays under the 500-line limit.
- Review oracle round 2 (2026-11-29): reviewer general (claude, model claude-opus-5-5), effort 2, turn cap 120,
  session not reported. Verified M1 and M2 fixed in `ec3f69e3`, no new findings. Disposition clean.
