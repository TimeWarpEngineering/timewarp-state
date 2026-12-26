---
uid: TimeWarp.State:00-StateActionHandler.md
title: TimeWarp.State Blazor Interactive Auto Tutorial
renderMode: InteractiveAuto
description: Learn TimeWarp.State basics using Blazor with Interactive Auto render mode
---

# TimeWarp.State Blazor Interactive Auto Tutorial

> [!TIP]
> View the complete reference implementation for this tutorial:
> - [sample-00-auto Project](https://github.com/TimeWarpEngineering/timewarp-state/tree/master/samples/00-state-action-handler/auto/sample-00-auto)
> - [Client Project with TimeWarp.State](https://github.com/TimeWarpEngineering/timewarp-state/tree/master/samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto-client)
> - [CounterState Implementation](https://github.com/TimeWarpEngineering/timewarp-state/blob/master/samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto-client/features/counter/counter-state.cs)
> - [Counter Page Component](https://github.com/TimeWarpEngineering/timewarp-state/blob/master/samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto-client/pages/Counter.razor)
> - [Program.cs with Service Configuration](https://github.com/TimeWarpEngineering/timewarp-state/blob/master/samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto/program.cs)

## State, Actions, and Handlers

This tutorial will walk you through the steps to create a Blazor application with TimeWarp.State using Interactive Auto render mode.

> [!NOTE]
> This tutorial uses Blazor's Interactive Auto render mode. For tutorials covering other render modes (Server-only or WebAssembly-only), please see the respective tutorials in this series.

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download).

### Creating the Project

- Create a new Blazor project: `dotnet new blazor --use-program-main --interactivity Auto -n sample-00-auto`
- Navigate to the new project: `cd sample-00-auto`
- Test the application: `dotnet run --project ./sample-00-auto/sample-00-auto.csproj`
- Open the URL shown in the command output (e.g., <http://localhost:5256>) and test the counter functionality. Note: Your URL will differ.

> [!NOTE]
> The counter resets to zero when you navigate away and return because each time you leave the page,
> the counter component is destroyed.
> When you return, a new instance of the component is created, starting the count afresh.

### Install TimeWarp.State Package

1. Add the TimeWarp.State, TimeWarp.Mediator, and TimeWarp.Mediator.Generators packages to the Client project:

```bash
dotnet add ./sample-00-auto-client/sample-00-auto-client.csproj package TimeWarp.State
dotnet add ./sample-00-auto-client/sample-00-auto-client.csproj package TimeWarp.Mediator
dotnet add ./sample-00-auto-client/sample-00-auto-client.csproj package TimeWarp.Mediator.Generators
```

`TimeWarp.Mediator` 15.0.0-beta.2 is the contracts package and the bundled analyzer. Set `PrivateAssets="all"` on the `TimeWarp.Mediator.Generators` package reference (generators are build-time only). There is no `TimeWarp.Mediator.Contracts` package and no `TimeWarp.Mediator.Analyzers` package.

Note: The Server project doesn't need the packages directly as it takes a dependency on the Client project.

2. Create GlobalUsings.cs files to centralize common using statements:

For the Client project:
```csharp
// sample-00-auto-client/GlobalUsings.cs
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
global using Microsoft.Extensions.DependencyInjection;
global using TimeWarp.State;
```

For the Server project:
```csharp
// sample-00-auto/GlobalUsings.cs
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.Components.Web;
global using Microsoft.Extensions.DependencyInjection;
global using sample_00_auto.Client.Pages;
global using sample_00_auto.Components;
global using TimeWarp.State;
```

### Configure Services

Make TimeWarp.State functionality available from both Client and Server.

Add a `mediator-scope.cs` (or equivalent) in the Client project so the host joins the generated ClientPipeline:

```csharp
using TimeWarp.Mediator;
using TimeWarp.State;

[assembly: MediatorAssembly]
[assembly: MediatorScope(typeof(ClientPipeline))]
```

#### sample-00-auto-client Program.cs

- Make `Program` Public
- Create `ConfigureServices` method
- Call `ConfigureServices` from `Main`
- Call `AddGeneratedMediator<ClientPipeline>()` **before** `AddTimeWarpState()`

```csharp
// sample-00-auto-client/Program.cs
namespace sample_00_auto.Client;

public class Program
{
  static async Task Main(string[] args)
  {
    var builder = WebAssemblyHostBuilder.CreateDefault(args);
    ConfigureServices(builder.Services);
    await builder.Build().RunAsync();
  }

  public static void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    serviceCollection.AddTimeWarpState();
    serviceCollection.AddTimeWarpStateBlazor();
  }
}
```

#### sample-00-auto Program.cs

- Call `ConfigureServices` from `sample-00-auto-client` `Program.cs`

```csharp
// sample-00-auto/Program.cs
using Microsoft.AspNetCore.Hosting.StaticWebAssets;

namespace sample_00_auto;

public class Program
{
  public static void Main(string[] args)
  {
    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.
    builder.Services.AddRazorComponents()
      .AddInteractiveServerComponents()
      .AddInteractiveWebAssemblyComponents();
    
    sample_00_auto.Client.Program.ConfigureServices(builder.Services); // <=== Add this line.

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
      app.UseWebAssemblyDebugging();
    }
    else
    {
      app.UseExceptionHandler("/Error");
      app.UseHsts();
    }

    app.UseHttpsRedirection();
    StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
    app.MapStaticAssets();
    app.UseAntiforgery();

    app.MapRazorComponents<App>()
      .AddInteractiveServerRenderMode()
      .AddInteractiveWebAssemblyRenderMode()
      .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);

    app.Run();
  }
}
```

#### sample-00-auto/Components/Routes.razor

Because we had to make the `Client` `Program` public, we need to qualify `Program` with `sample_00_auto.Program`.

```html
@* sample-00-auto/Components/Routes.razor *@

<Router AppAssembly="typeof(sample_00_auto.Program).Assembly" AdditionalAssemblies="new[] { typeof(Client._Imports).Assembly }">
    <Found Context="routeData">
        <RouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)" />
        <FocusOnNavigate RouteData="routeData" Selector="h1" />
    </Found>
</Router>
```

Validate the application still runs.

### Add Features

- Create a `Features` folder in the Client project.

#### Add CounterState

- Inside the `Features` folder, add a `Counter` folder.
- Inside `Counter`, add `CounterState.cs`:
- Define `CounterState` as a partial class inheriting from `State<CounterState>`.
- Override `Initialize()` to set `Count` to 3.

```csharp
// CounterState.cs
namespace sample_00_auto.Client.Features.Counter;

internal sealed partial class CounterState : State<CounterState>
{
  public int Count { get; private set; }
  public override void Initialize()
  {
    Count = 3;
  }
}
```

#### UI Integration

Modify `Pages/Counter.razor`:
- Add `@using sample_00_auto.Client.Features.Counter`
- Inherit from `TimeWarpStateComponent`.
- Add a property to access `CounterState`.
- Update display to use `CounterState`.
- Remove the `IncrementCount` implementation.

> Notice that inside the `IncrementCount` method the `currentCount`can no longer be incremented. The `CounterState` class is immutable from the outside.
So lets comment out that line.

The code should look as follows:

```csharp
@page "/counter"
@rendermode InteractiveAuto
@using sample_00_auto.Client.Features.Counter

@inherits TimeWarp.State.TimeWarpStateComponent

<PageTitle>Counter</PageTitle>

<h1>Counter</h1>

<p role="status">Current count: @currentCount</p>

<button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

@code 
{
  CounterState CounterState => GetState<CounterState>();
  private int currentCount => CounterState.Count;

  private void IncrementCount()
  {
    // Empty for now.
  }
}
```

This binds the counter's UI to the state managed by TimeWarp.State.

### Implementing State Mutation through Actions and Handlers

Changes to state are done by sending an Action through the pipeline. The Action is then handled by a Handler which can freely mutate the state.

> [!WARNING]
> State must only be modified through designated handlers.
> Direct mutation of state outside these handlers is not allowed or desired.
> Maintain encapsulation by designing the state's public interface to be unmodifiable externally, with handlers implemented as nested classes within the state they modify.
> The TimeWarp.State.Analyzer will help you enforce this rule.

#### Action and Handler (ActionSet)

Create `CounterState.IncrementCount.cs` in `Features/Counter/Actions`.

Should expose the async `IncrementCount` method.

In this file, the `Action` class should:

* Be a nested class within `IncrementCount`, which in turn is a static class nested in `CounterState`.
* Implement `TimeWarp.Mediator.IAction`.
* Be part of the `sample_00_auto.Client.Features.Counter` namespace.
* Contain the `Amount` property.

The `Handler` class should:

* Be a nested class of the state it will mutate `CounterState`.
* Be a nested class within `IncrementCount`.
* Inherit from `TimeWarp.State.StateActionHandler<TAction>` (not `TimeWarp.Mediator.ActionHandler<T>`, which collides when both namespaces are imported).
* The generic parameter is the Request Type `Action`.
* Override the `Handle` method to mutate state as desired:

```csharp
// CounterState.IncrementCount.cs
namespace sample_00_auto.Client.Features.Counter;

partial class CounterState
{
  public static class IncrementCountActionSet
  {
    public sealed class Action : IAction
    {
      public int Amount { get; }
      public Action(int amount)
      {
        Amount = amount;
      }
    }
    
    public sealed class Handler : StateActionHandler<Action>
    {
      public Handler(IStore store) : base(store) {}      
      
      private CounterState CounterState => Store.GetState<CounterState>();

      public override Task Handle(Action action, CancellationToken cancellationToken)
      {
        CounterState.Count += action.Amount;
        return Task.CompletedTask;
      }
    }
  }
}

```

### Send action through the pipeline

To Send the action through the pipeline when the user clicks the Click me button, In `Pages/Counter.razor` update the IncrementCount function as follows:

```csharp
// Pages/Counter.razor
...
private async Task IncrementCount()
{
  await CounterState.IncrementCount(amount:5);
}
...
```

### Validate

When you run the application with Interactive Auto render mode, you'll notice the following behavior:

1. On initial load, the app starts on the server and the counter works as expected.
2. The first time you navigate away from the counter page and back, the app transitions from Server to WebAssembly rendering. During this one-time transition, the counter state will reset.
3. After this initial transition to WebAssembly, all subsequent navigation will maintain the counter's value, as the app continues running in WebAssembly mode.

> [!NOTE]
> This behavior is expected with Blazor's Interactive Auto render mode. The state reset occurs only during the one-time transition from Server to WebAssembly rendering. After that, the state persists across navigation as the application continues running in WebAssembly mode.

Congratulations, that is the basics of TimeWarp.State.
