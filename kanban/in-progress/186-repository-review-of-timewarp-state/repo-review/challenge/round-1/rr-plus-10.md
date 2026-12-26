# RR-plus-10 by grok-4.7 (reviewer-grok)

RR-plus-10 Uphold
`CircuitContextSynchronizationContext` is a field initializer set from `SynchronizationContext.Current` (`timer-state.cs:34`). `Clone` constructs a new `TimerState` (`:51-59`), so the initializer runs again and does not copy the original field. `StateTransactionBehavior` uses `ICloneable.Clone` (`state-transaction-behavior.cs:85-86`), and `TimerState` implements it. The Design says the context is captured when the store first constructs the state (`timer-state.cs:13-14`). An action dispatched off the Blazor circuit therefore commits a clone whose context is null. `CreateTimer` closes `DispatchElapsed` over that clone (`:83`, `:104-111`), so a timer added by that action publishes on the thread-pool thread. A handler that touches the UI without `InvokeAsync` then fails. Timers created earlier keep the old instance's delegate and its original context, because the clone shares the dictionary but does not rebind `Elapsed`. The trigger has to add a timer, and no org host registers this feature. Passing the existing context into the clone is the fix. `RemoveState` leaving timers running is the separate disposal finding.


Status: complete
