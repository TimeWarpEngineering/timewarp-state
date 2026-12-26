# RR-core-09 by grok-4.7 (reviewer-grok)

RR-core-09 Uphold
`store.cs` keeps four dictionaries under one type-name key: `States`, `PreviousStates`, and `StateInitializationLocks` at lines 30–32, and `StateInitializationTasks` at line 37. `Reset` at lines 79–82 unions the first, second, and fourth, and leaves the lock dictionary in place. `SetState` at lines 214–224 writes `PreviousStates` and `States` and takes no lock. `RemoveStateByName` at lines 203–206 drops the previous state, the live state, and the initialization task, then calls `CancelOperations` on the instance. The token source is the instance field at `state.cs` line 24, and `Dispose` is on the state at lines 77–93. The store has no field for either. No `Initialize` in this repo calls `GetState` for its own type, so the dictionaries still have to be updated by hand on every store operation. A private entry that owns the lock, both instances, the initialization task, and the token source is the smaller shape, and a two-state machine would not give those fields one owner.


Status: complete
