# RR-x-01 by grok-4.7 (reviewer-grok)

RR-x-01 Uphold
`Store.GetState` (`store.cs:125-181`) creates a missing state, calls `Initialize`, and publishes `StateInitializedNotification`. `IStore` (`i-store.cs:22-36`) has no current-state read that leaves a missing entry missing. The store Design region states that a later `GetState` starts a new instance. All three callers use that method after a removal is possible.

Rollback (`state-transaction-behavior.cs:132-150`) calls `GetState` to see whether its clone is still live. After `RemoveState` or `Reset`, that call inserts a new instance, `ReferenceEquals` fails, and the log says a concurrent action advanced the state. `SetState` (`store.cs:210-230`) then assigns with no identity check, so a commit that lands between `TryGetValue` and the indexer is overwritten, and a removal that lands in that same window is put back. The transaction Design region says a newer clone must stay; the check and the write are not one step under the per-type lock.

Telemetry calls the same `GetState` from `state-snapshot-recorder.cs:122` after a successful handler (`telemetry-behavior.cs:122-124`), and only when snapshots are on. `ApplicationState.ResetStore` in the test app and in `timewarp-architecture` empties the store inside the handler. The snapshot then creates that action's own state again. Nothing in the recorder emits a removal.

The persistence post-processor (`persistent-state-post-processor.cs:84-120`) does it for the action's enclosing `[PersistentState]` type. `GetState` returns the new initial instance before the load's storage read finishes (`Publisher.Publish` yields on that read). `WriteAsync` serializes that captured instance, so the stored entry is replaced with initial values. The load was already sent, so when its read returns the previous JSON, `SetState` puts those old values in memory. Storage keeps the initial JSON until a later save. The shipped reset action is not itself on a persistent state; this path is an in-flight persistent action overlapping a removal. The test app and `timewarp-architecture` both have that pair.

The two new store operations in the remedy match the code: a non-creating lookup for telemetry and persistence, and a locked compare-and-swap for rollback. That lock covers only the swap, so it does not reintroduce the handler deadlock the transaction Design region refuses.


Status: complete
