# RR-blazor-04 by gpt-6.3-astra (reviewer-codex)

RR-blazor-04 Revise

Violation. The render diagnostics contain an unused category, a transient category overwritten during normal subscription rendering, and a category reachable under exceptional flag combinations. The claim that three values cannot be reported is too strong.

`UntrackedParameter` has no assignment. `parameter-change-tests.cs:55` explicitly expects `ParameterChanged` for an accepted unregistered parameter. `RenderTrigger` is assigned at `timewarp-state-component.register-render-trigger.cs:96`, but normal registered-condition dispatch subsequently selects `Subscription` in `ShouldRender()`.

`StateHasChanged` is reachable at `timewarp-state-component.cs:123–127` when the event branch is excluded and higher-priority flags are clear. An otherwise clean direct call produces `Event`, consistent with Design step 1. The Design region's descriptions of `ForceRender` and `ReRender` disagree with the implementation. `timewarp-state-component.render-mode.cs:44` also resets the reported reason to `None` after rendering.

Remove unsupported categories or define distinct observable semantics for them. Reconcile the Design region with the chosen behavior and test each retained category during rendering.


Status: complete
