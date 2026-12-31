# TimeWarp.State.NetWasm

This optional adapter targets `net11.0-netwasm`. The main solution excludes the adapter. Repository package discovery still resolves NetWasm.Sdk when evaluating source projects. The adapter defaults to IsPackable=false, so standard pack and release runs skip it. To build and pack the adapter separately, run `dotnet pack source/timewarp-state-netwasm/timewarp-state-netwasm.csproj -c Release -p:IsPackable=true` from the repository root. For an explicit adapter release, publish the resulting `artifacts/packages/TimeWarp.State.NetWasm.<version>.nupkg` separately with `dotnet nuget push` to the same feed as the matching State version. The [NetWasm SDK](https://www.nuget.org/packages/NetWasm.Sdk/0.18.1/License) is a separately licensed build tool. The runtime UI dependency is NwUi.

In a NetWasm.Sdk browser app reference NwUi.Browser, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging.Abstractions, TimeWarp.State, TimeWarp.State.NetWasm, TimeWarp.Mediator and TimeWarp.Mediator.Generators (15.0.0-beta.14 or later). Declare the assembly's ClientPipeline scope and pass its generated registrar directly. Replace Probe with your assembly namespace.

```csharp
using TimeWarp.Mediator.Generated;
using TimeWarp.State.NetWasm;

[assembly: MediatorScope(typeof(ClientPipeline))]

ServiceCollection services = new();
services.AddTimeWarpStateNetWasm(Probe.GeneratedStateRegistration.Register);
services.AddGeneratedMediator<ClientPipeline>();
```

Resolve `StateSignals` and `ISender<ClientPipeline>` from the same scope. During component Build create a selector and read it inside a reactive binding.

```csharp
Computed<int> count = signals.Select<Counters, int>(state => state.Left);
return Strong(Text(() => count.Value.ToString()));
```

NetWasm.UI disposes the computation with the component. Dispose the service scope when its UI is finished. Each observed state has one backing signal per scope. The order-250 behavior refreshes those signals in a single batch after the order-300 transaction settles, including exceptional exits. Reset or removed states are recreated on refresh. Binding errors go to the registered `ILogger<StateSignals>` or, when none is registered, to the browser’s `console.error`. Dispatch keeps its original outcome. A binding that throws stays stale until its component is rebuilt. Selectors may recompute even if the value stays equal. Only a changed result invalidates the binding. Select immutable values for reliable comparisons. Dispatch on the browser UI thread. Overlapping actions follow the store's rollback rules and are never serialized by the adapter.
