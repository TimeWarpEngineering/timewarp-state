# RR-x-06 by gpt-6.3-astra (reviewer-codex)

RR-x-06 Revise

**Corrected claim.** Violation, constructed. When the scoped registration wins and removal cancels the original container-owned `RouteState`, resolving it again within that scope returns an instance whose cancellation token remains cancelled.

`service-collection-extensions.cs:25` uses `TryAddScoped`, but `state-clone-planner.emit.cs:291,338-345` generates transient registration for `ICloneable` states. The test app registers the Plus assembly first (`program.cs:47-65`).

A committed transaction installs a fresh clone (`state-transaction-behavior.cs:83-110`, `route-state.cs:46-54`). Removal then cancels that clone, leaving the original scoped instance untouched. The proposed disposal consequence therefore does not apply after every reset.

Use `TryAddTransient<RouteState>` and retain the scoped reconciler. Exercise reset before the first routing action and verify the generated `PushRouteInfo` token. `ChangeRoute` alone cannot establish the regression because its handler ignores cancellation.


Status: complete
