# RR-plus-01 by grok-4.7 (reviewer-grok)

RR-plus-01 Uphold
Samples 02 and 03 reference Plus, call `AddGeneratedMediator<ClientPipeline>()`, and do not call `AddTimeWarpStatePersistence()`. Their launch profiles set `ASPNETCORE_ENVIRONMENT=Development`. Plus is `[assembly: MediatorAssembly]` and `[assembly: MediatorScope(typeof(ClientPipeline))]`, and the mediator generator registers every handler in that graph with `AddScoped`, including `LoadPersistentStateRequestHandler`. That constructor requires `IPersistenceService`, which only `AddTimeWarpStatePersistence()` registers. `WebAssemblyHostBuilder` in Microsoft.AspNetCore.Components.WebAssembly 10.0.10 sets `ValidateOnBuild` when the host environment is Development, so the missing service fails `Build()`. Outside Development that flag is off, and nothing sends a load unless a state is `[PersistentState]`. Making `IPersistenceService` optional matches `PersistenceService`, whose storage services already have defaults; the container turns an unresolved parameter with a default into a constant and does not fail validation.


Status: complete
