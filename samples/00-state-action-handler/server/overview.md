---
uid: TimeWarp.State:00-StateActionHandler-Server.md
title: TimeWarp.State Blazor Interactive Server Tutorial
renderMode: InteractiveServer
description: Learn TimeWarp.State basics using Blazor with Interactive Server render mode
---

# TimeWarp.State Blazor Interactive Server Tutorial

Follow a button click from the browser to a counter held in the Blazor server circuit.

## Create the app

Start in an empty folder with the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and access to NuGet.org. Keep the project name shown so the namespaces match. These commands select compatible prerelease packages and defer restore until the first run.

```sh
dotnet new blazor --interactivity Server -n Sample00Server --no-restore
cd Sample00Server
dotnet add package TimeWarp.State --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Blazor --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.Mediator --version 15.0.0-beta.13 --no-restore
dotnet add package TimeWarp.Mediator.Generators --version 15.0.0-beta.13 --no-restore
```

## Add the sample files

Use the paths below relative to `Sample00Server/`. Create missing folders, replace the entire contents of existing files and keep the other template files. The code blocks come from the compiled sample. If you are reading the Markdown source, each include points to a file beside this guide.

Start with the shared imports and the mediator pipeline. The generator uses this configuration to wire up dispatch.

### `GlobalUsings.cs`

[!code-csharp[GlobalUsings.cs](sample-00-server/global-usings.cs)]

### `MediatorScope.cs`

[!code-csharp[MediatorScope.cs](sample-00-server/mediator-scope.cs)]

Define the initial count, then add the action and handler to the same partial class.

### `features/counter/counter-state.cs`

[!code-csharp[counter-state.cs](sample-00-server/features/counter/counter-state.cs)]

### `features/counter/counter-state.increment-count.cs`

[!code-csharp[counter-state.increment-count.cs](sample-00-server/features/counter/counter-state.increment-count.cs)]

Register the services at startup and connect the UI to the store.

### `Program.cs`

[!code-csharp[Program.cs](sample-00-server/program.cs)]

### `Components/Pages/Counter.razor`

[!code-razor[Counter.razor](sample-00-server/components/pages/Counter.razor)]

## Run the app

```sh
dotnet run --launch-profile http
```

Open `/counter` at the HTTP address printed by the host. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

The counter starts at **3**. Select **Click me** twice. The count should go to **8**, then **13**.

## Trace the click

1. `Program.cs` enables interactive server components and registers the generated mediator, the store and Blazor subscriptions. The counter uses `InteractiveServer`, so the click handler runs on the server.
2. Counter.razor inherits `TimeWarpStateComponent` and reads CounterState with `GetState`. The state’s `Initialize` method sets the starting count.
3. The button calls the generated `IncrementCount` method with an amount of 5. `MediatorScope.cs` assigns the assembly to `ClientPipeline`.
4. The action and handler live inside the partial state class. The handler adds the action’s amount to `Count` through its private setter. The subscribed component renders the new value.

To check which part controls the size of a step, change the amount in the component to 1, restart the app and click once. Expect **4**.
