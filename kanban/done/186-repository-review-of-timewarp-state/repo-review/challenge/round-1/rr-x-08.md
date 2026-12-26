# RR-x-08 by grok-4.7 (reviewer-grok)

RR-x-08 Uphold
In `source/`, `PersistentStateAttribute`, `PersistentStateMethod`, and `IPersistenceService` are defined in core and used by Plus and Policies. No core pipeline behavior references them. The Design sentence is on `IPersistenceService`: "Defined in the core package so the pipeline can depend on it" (`i-persistence-service.cs:6-7`). Policies references only `timewarp-state.csproj` (`timewarp-state-policies.csproj:26`). The generator matches the attribute by simple name (`persistence-fact-extractor.cs:43-48`) and emits `Load` calling `TimeWarp.State.Plus.PersistentState.LoadPersistentStateRequest` (`persistence-emitter.cs:44-47`). A core consumer can apply the attribute, and that generated method does not compile without Plus. The analyzer binds the full metadata name, so keeping `TimeWarp.Features.Persistence` keeps that lookup.

`Subscriptions` and `ITimeWarpStateComponent` are used in `source/` by Blazor. `AddTimeWarpState` still does `TryAddScoped<Subscriptions>()` for every host (`service-collection-extensions.add-timewarp-state.cs:50`), including the console samples. Nothing in core states why the type lives there. The eighteen ids at `event-ids.cs:36-40` and `55-69` are the JavaScript, render, and component ids, and only Blazor logs them. They are the core internals Blazor names. `InternalsVisibleTo` for `TimeWarp.State.Blazor` is `timewarp-state.csproj:66`. timewarp-architecture's web-spa takes `Subscriptions` in five files. The namespace is `TimeWarp.State`, and that project already references Blazor, so the move needs no edit there.

Moving `subscriptions.cs` also has to take `EventIds.Subscriptions_*` (`event-ids.cs:42-46`). That file logs them, and they are internal. Deleting the `InternalsVisibleTo` grant compiles only after those five move with the class. Settle the Policies package first, because it uses the attribute and does not reference Plus.

Status: complete
