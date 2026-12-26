# RR-x-04 by grok-4.7 (reviewer-grok)

RR-x-04 Uphold
`Store.GetState` stores the `ContinueWith` of the initialization publish (`store.cs:164-178`). The continuation logs `t.Exception` and does not rethrow, so the task in `StateInitializationTasks` completes successfully when the publish faults. `StateInitializationPreProcessor` awaits that task and its catch rethrows (`state-initialization-pre-processor.cs:42-67`). Its Design region says it rethrows initialization failures. With this store the awaited task never faults, so that catch does not run. `WaitForInitializationAsync` reports success too.

`PersistenceService.LoadState` (`persistence-service.cs:52-101`) returns a state, returns null when nothing is stored or the storage service is null, and throws `JsonException` when the JSON cannot be deserialized. The load handler does not catch that throw (`load-persistent-state-request.cs:61-66`), so the publish faults, the continuation logs it, and the store keeps the initial instance. The next action runs on those initial values. The post-processor then writes them over the entry that could not be read (`persistent-state-post-processor.cs:75-122`).

A read during static prerender is the other produced failure. The storage service is registered, and `GetItemAsStringAsync` calls JavaScript that is not available yet, so the load throws and the same continuation logs the error. An action sent on that prerender calls the save, the save throws, and the order-300 transaction undoes the handler. `PersistenceTestPage` avoids the read while `IsPreRendering` is true; `timewarp-architecture` holds `FormDraftState` actions back until the page is interactive. Those guards are the workaround.

A closed outcome enum is the right contract. Not available (null service or JavaScript not reachable) means no error and no save. Unreadable means log, copy the raw text aside, and still allow a later save. The pre-processor can keep going, and its catch and the Design sentence that says it rethrows can go. Failing the action instead would fail every prerendered page that touches a persistent state.


Status: complete
