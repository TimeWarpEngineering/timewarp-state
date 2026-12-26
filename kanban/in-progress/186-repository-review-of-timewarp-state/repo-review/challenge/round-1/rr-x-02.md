# RR-x-02 by grok-4.7 (reviewer-grok)

RR-x-02 Uphold
`StateTransactionBehavior` is order 300 (`assembly-marker.cs:31-32`). Its Design region says order 300 is outside later behaviors, and host behaviors are declared at order 500 or higher so they run inside this pipeline. Render is order 400. The save is order 520 in the test app and sample 05, and order 540 in `timewarp-architecture`. `UseStateTransactionBehavior` defaults to true (`timewarp-state-options.cs:35`). Any exception from `next` is treated as a handler failure and restores the clone (`state-transaction-behavior.cs:112-141`).

The save has no catch (`persistent-state-post-processor.cs:163`). A full browser quota, disabled browser storage, or a disconnected circuit makes `SetItemAsStringAsync` throw. The handler has already returned, and the transaction puts the previous state back. A missing storage service only logs (`persistent-state-post-processor.cs:90-94`), so a registered service that throws is the opposite path. Because the save runs inside render's `await next`, `ReRenderSubscribers` never runs.

`ReRenderSubscribers` (`subscriptions.cs:109-126`) has no per-subscriber catch. The render post-processor logs and rethrows (`render-subscriptions-post-processor.cs:71-79`), so one throwing `ShouldReRender` or `ReRender` also reaches the transaction. Earlier subscribers may already have rendered the state that rollback then removes, and later ones are not called. No such throwing check was found; the produced case is the save.

The assembly-marker Design region puts host work inside the pipeline and does not say a failure after the handler should undo the handler. Catching around each subscriber and around the write, then stating that work after `next` must not throw, matches both sites. Leaving the transaction to ignore every post-handler exception would keep the new state and still skip the render when the save throws.


Status: complete
