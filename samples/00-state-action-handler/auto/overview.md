---
uid: TimeWarp.State:00-StateActionHandler.md
title: TimeWarp.State Blazor Interactive Auto Tutorial
renderMode: InteractiveAuto
description: Learn TimeWarp.State basics using Blazor with Interactive Auto render mode
---

# TimeWarp.State Blazor Interactive Auto Tutorial

Follow one counter action through a component that can run on the server or in the browser.

## Run the sample

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) matching [global.json](../../../global.json). Start in an empty directory with access to GitHub and NuGet.org. If you already have this checkout, run only the last command from its root.

The [client project](sample-00-auto/sample-00-auto-client/sample-00-auto-client.csproj) consumes the State and Blazor NuGet packages. The command pins both to the published `12.0.0-beta.26` for this run because the checkout targets a development version. Start the **server** project. It builds the client too.

```sh
git clone --depth 1 https://github.com/TimeWarpEngineering/timewarp-state.git
cd timewarp-state
dotnet run --project samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto/sample-00-auto.csproj --launch-profile http -p:TimeWarpStateVersion=12.0.0-beta.26
```

Open <http://localhost:5249/counter> once the host is listening. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

The counter starts at **3**. Select **Click me** twice. The count should go to **8**, then **13**.

## Trace the click

1. The [server entry point](sample-00-auto/sample-00-auto/program.cs) enables both interactive render modes and calls the [client’s ConfigureServices](sample-00-auto/sample-00-auto-client/program.cs). Both hosts register the generated mediator, the store and Blazor subscriptions. [Routes.razor](sample-00-auto/sample-00-auto/components/Routes.razor) includes the client assembly so the server can find the counter.
2. [Counter.razor](sample-00-auto/sample-00-auto-client/pages/Counter.razor) inherits `TimeWarpStateComponent` and reads [CounterState](sample-00-auto/sample-00-auto-client/features/counter/counter-state.cs) with `GetState`. The state’s `Initialize` method sets the starting count.
3. The button calls the generated `IncrementCount` method with an amount of 5. [mediator-scope.cs](sample-00-auto/sample-00-auto-client/mediator-scope.cs) assigns the assembly to `ClientPipeline`.
4. The [action and handler](sample-00-auto/sample-00-auto-client/features/counter/counter-state.increment-count.cs) live inside the partial state class. The handler adds the action’s amount to `Count` through its private setter. The subscribed component renders the new value.

To check which part controls the size of a step, change the amount in the component to 1, restart the app and click once. Expect **4**.
