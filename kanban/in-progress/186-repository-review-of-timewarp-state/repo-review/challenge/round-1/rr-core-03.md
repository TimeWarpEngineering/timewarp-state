# RR-core-03 by grok-4.7 (reviewer-grok)

RR-core-03 Uphold
`State<T>` implements `IDisposable` and `Dispose` cancels and disposes its source (`state.cs` 20, 77–93). `Store` is not `IDisposable`. `RemoveStateByName` calls `CancelOperations` and does not dispose (`store.cs` 191–208). States are `TryAddTransient`, and `GetState` creates them with `GetRequiredService` (`store.cs` 148), so the scope roots every container-created instance until the scope ends. Clones are `new()` outside the container (`counter.verified.txt` 288), so the scope never disposes them. After one committed action the live instance is a clone; circuit disposal cancels only the container-created sources, and an action sent from the clone keeps running. Each `Reset` plus a later `GetState` adds another rooted instance. In WebAssembly that scope is the app lifetime. The lost-race branch at `store.cs` 155–158 disposes an instance that was not stored; it does not dispose a held or removed one. `TimerState.Clone` shares the timer dictionary (`timer-state.cs` 49–60) and `Dispose` is what stops those timers (154–167), so a reset leaves the old timers running beside the new ones. No org repo was found using Plus timers, and the finding already marks that worst case constructed. The produced circuit-end and reset leaks stand without it.


Status: complete
