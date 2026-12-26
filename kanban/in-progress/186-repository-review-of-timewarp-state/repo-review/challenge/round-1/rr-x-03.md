# RR-x-03 by grok-4.7 (reviewer-grok)

RR-x-03 Revise
Corrected claim: a load from storage does not re-render subscribers. It is not true that telemetry credits the stored values to the next action.

`LoadPersistentStateRequest` is an `IRequest`. Its handler calls `Store.SetState` and publishes nothing (`load-persistent-state-request.cs:61-66`). `ReRenderSubscribers` runs only from the render post-processor after an `IAction` (`render-subscriptions-post-processor.cs:50-68`). A component that already rendered therefore keeps the initial values. `PersistenceTestPage.razor:19-31`, `ServerSidePersistenceTestPage.razor:19-31`, and sample 05 `Home.razor:26-27` wait on `WaitForInitializationAsync` for that reason.

Telemetry does not only react to `IAction`. `InitializedStateSnapshotHandler` handles `StateInitializedNotification` (`initialized-state-snapshot-handler.cs:47-66`). The pinned TimeWarp.Mediator 15.0.0-beta.13 generator awaits notification handlers in display-name order. `TimeWarp.State.Plus.PersistentState.StateInitializedNotificationHandler` sorts before `TimeWarp.State.Telemetry.InitializedStateSnapshotHandler`, and the Plus handler awaits `LoadPersistentStateRequest` through `SetState` before it returns. The snapshot then reads the store, so the init span and the cache hold the loaded JSON. The next action's diff does not contain the load. That order is an accident of the type names.

Fix: publish one notification after the load's `SetState`, and re-render from that. Point the snapshot at that same notification so the cache does not depend on handler order. The waits that exist only to hide the stale first render can go.


Status: complete
