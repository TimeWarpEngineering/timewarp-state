# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 789a79c63d0dc1368ec542f7a22fd401cad34b6e..ec39b7059573f962040993804c3627c71c9475da
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the registration change, the new regression test, and the code they reach: `Store.GetState`, `Reset` and `RemoveStateByName`, `State<T>` cancellation, the generated dispatch emitter, `RouteStackLocationReconciler`, the `RouteState` constructors and `Clone`, the state registration registry, and every caller of `AddTimeWarpStateRouting`.

Correctness: `Reset` cancels the cached state and drops it, and the next `GetState` resolves from dependency injection. With the scoped registration that returned the same cancelled object; with the transient one it returns a new object. The scoped reconciler is still created by the first `RouteState` resolution and shared by later ones, so a reset does not add a second `LocationChanged` subscription. The only direct resolution of `RouteState` outside the store is in one test, which resolves it once. The generated registrar also uses `TryAddTransient`, so both registration paths now agree.

Test: it uses the real store and the generated `PushRouteInfo`, resets before any routing action, and checks both the token and that the instance is new, as the task asked. It registers only the test assembly, so `AddTimeWarpStateRouting` is what supplies `RouteState`. The one targeted run passed.

The Design regions in both changed files match the code, and I found no documentation that states the old lifetime. The change stays within what the card names. No findings.
