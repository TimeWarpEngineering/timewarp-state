---
uid: TimeWarp.State:00-StateActionHandler-Wasm.md
title: TimeWarp.State Blazor WebAssembly Tutorial
renderMode: WebAssembly
description: Learn TimeWarp.State basics using Blazor WebAssembly
---

# TimeWarp.State Blazor WebAssembly Tutorial

Dispatch an action and watch a component update entirely in the browser.

## Run the sample

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) matching [global.json](../../../global.json). Start in an empty directory with access to GitHub and NuGet.org. If you already have this checkout, run only the last command from its root.

The [project](sample-00-wasm/sample-00-wasm.csproj) references the local State and Blazor projects. Keep the checkout intact. `dotnet run` builds those references and restores Mediator and its generator at the versions in [Directory.Packages.props](../../../Directory.Packages.props).

```sh
git clone --depth 1 https://github.com/TimeWarpEngineering/timewarp-state.git
cd timewarp-state
dotnet run --project samples/00-state-action-handler/wasm/sample-00-wasm/sample-00-wasm.csproj --launch-profile http
```

Open <http://localhost:5241/counter> once the host is listening. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

The counter starts at **3**. Select **Click me** twice. The count should go to **8**, then **13**.

## Trace the click

1. [program.cs](sample-00-wasm/program.cs) mounts the app at `#app` and registers the generated mediator, the store and Blazor subscriptions in the WebAssembly host.
2. [Counter.razor](sample-00-wasm/pages/Counter.razor) inherits `TimeWarpStateComponent` and reads [CounterState](sample-00-wasm/features/counter/counter-state.cs) with `GetState`. The state’s `Initialize` method sets the starting count.
3. The button calls the generated `IncrementCount` method with an amount of 5. [mediator-scope.cs](sample-00-wasm/mediator-scope.cs) assigns the assembly to `ClientPipeline`.
4. The [action and handler](sample-00-wasm/features/counter/counter-state.increment-count.cs) live inside the partial state class. The handler adds the action’s amount to `Count` through its private setter. The subscribed component renders the new value.

To check which part controls the size of a step, change the amount in the component to 1, restart the app and click once. Expect **4**.
