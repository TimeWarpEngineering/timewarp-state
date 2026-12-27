---
uid: TimeWarp.State:00-StateActionHandler.md
title: TimeWarp.State Blazor Interactive Auto Tutorial
renderMode: InteractiveAuto
description: Learn TimeWarp.State basics using Blazor with Interactive Auto render mode
---

# TimeWarp.State Blazor Interactive Auto Tutorial

Follow one counter action through a component that can run on the server or in the browser.

## Create the app

Start in an empty folder with the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and access to NuGet.org. Keep the project name shown so the namespaces match. These commands select compatible prerelease packages and defer restore until the first run. Install the packages in the client. The server references that project and shares its service registration.

```sh
dotnet new blazor --interactivity Auto -n Sample00Auto --no-restore
cd Sample00Auto
cd Sample00Auto.Client
dotnet add package TimeWarp.State --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Blazor --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.Mediator --version 15.0.0-beta.13 --no-restore
dotnet add package TimeWarp.Mediator.Generators --version 15.0.0-beta.13 --no-restore
cd ..
```

In `Sample00Auto.Client/Sample00Auto.Client.csproj`, add `PrivateAssets="all"` to the `PackageReference` for `TimeWarp.Mediator.Generators`. This keeps the generator in the client where the action is defined.

## Add the sample files

Use the paths below relative to `Sample00Auto/`. Create missing folders, replace the entire contents of existing files and keep the other template files. The code blocks come from the compiled sample. If you are reading the Markdown source, each include points to a file beside this guide.

Start with the shared imports and the mediator pipeline. The generator uses this configuration to wire up dispatch.

### `Sample00Auto.Client/GlobalUsings.cs`

[!code-csharp[GlobalUsings.cs](sample-00-auto/sample-00-auto-client/global-usings.cs)]

### `Sample00Auto.Client/MediatorScope.cs`

[!code-csharp[MediatorScope.cs](sample-00-auto/sample-00-auto-client/mediator-scope.cs)]

Define the initial count, then add the action and handler to the same partial class.

### `Sample00Auto.Client/features/counter/counter-state.cs`

[!code-csharp[counter-state.cs](sample-00-auto/sample-00-auto-client/features/counter/counter-state.cs)]

### `Sample00Auto.Client/features/counter/counter-state.increment-count.cs`

[!code-csharp[counter-state.increment-count.cs](sample-00-auto/sample-00-auto-client/features/counter/counter-state.increment-count.cs)]

Register the services at startup and connect the UI to the store.

### `Sample00Auto.Client/Program.cs`

[!code-csharp[Program.cs](sample-00-auto/sample-00-auto-client/program.cs)]

### `Sample00Auto.Client/Pages/Counter.razor`

[!code-razor[Counter.razor](sample-00-auto/sample-00-auto-client/pages/Counter.razor)]

Configure the server to discover the client page and support both interactive render modes.

### `Sample00Auto/GlobalUsings.cs`

[!code-csharp[GlobalUsings.cs](sample-00-auto/sample-00-auto/global-usings.cs)]

### `Sample00Auto/Program.cs`

[!code-csharp[Program.cs](sample-00-auto/sample-00-auto/program.cs)]

### `Sample00Auto/Components/Routes.razor`

[!code-razor[Routes.razor](sample-00-auto/sample-00-auto/components/Routes.razor)]

## Run the app

```sh
dotnet run --project Sample00Auto --launch-profile http
```

Open `/counter` at the HTTP address printed by the host. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

The counter starts at **3**. Select **Click me** twice. The count should go to **8**, then **13**.

## Trace the click

1. The server entry point enables both interactive render modes and calls the client’s ConfigureServices. Both hosts register the generated mediator, the store and Blazor subscriptions. Routes.razor includes the client assembly so the server can find the counter.
2. Counter.razor inherits `TimeWarpStateComponent` and reads CounterState with `GetState`. The state’s `Initialize` method sets the starting count.
3. The button calls the generated `IncrementCount` method with an amount of 5. `MediatorScope.cs` assigns the assembly to `ClientPipeline`.
4. The action and handler live inside the partial state class. The handler adds the action’s amount to `Count` through its private setter. The subscribed component renders the new value.

To check which part controls the size of a step, change the amount in the component to 1, restart the app and click once. Expect **4**.
