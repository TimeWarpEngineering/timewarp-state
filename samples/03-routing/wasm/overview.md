---
uid: TimeWarp.State:03-Routing.md
title: TimeWarp.State Routing Tutorial
description: Learn how to implement stack-based routing in TimeWarp.State applications
---

# TimeWarp.State Routing Tutorial

Build a breadcrumb trail from the pages you visit, then use it to return to an earlier page.

## Create the app

Start in an empty folder with the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and access to NuGet.org. Keep the project name shown so the namespaces match. These commands select compatible prerelease packages and defer restore until the first run.

```sh
dotnet new blazorwasm -n Sample03Wasm --no-restore
cd Sample03Wasm
dotnet add package TimeWarp.State --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Blazor --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Plus --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.Mediator --version 15.0.0-beta.13 --no-restore
dotnet add package TimeWarp.Mediator.Generators --version 15.0.0-beta.13 --no-restore
```

## Add the sample files

Use the paths below relative to `Sample03Wasm/`. Create missing folders, replace the entire contents of existing files and keep the other template files. The code blocks come from the compiled sample. If you are reading the Markdown source, each include points to a file beside this guide.

Start with the shared imports and the mediator pipeline. The generator uses this configuration to wire up dispatch.

### `GlobalUsings.cs`

[!code-csharp[GlobalUsings.cs](sample-03-wasm/global-usings.cs)]

### `MediatorScope.cs`

[!code-csharp[MediatorScope.cs](sample-03-wasm/mediator-scope.cs)]

Define the initial count, then add the action and handler to the same partial class.

### `features/counter/counter-state.cs`

[!code-csharp[counter-state.cs](sample-03-wasm/features/counter/counter-state.cs)]

### `features/counter/counter-state.increment-count.cs`

[!code-csharp[counter-state.increment-count.cs](sample-03-wasm/features/counter/counter-state.increment-count.cs)]

Register the services at startup and connect the UI to the store.

### `Program.cs`

[!code-csharp[Program.cs](sample-03-wasm/program.cs)]

Keep `AddTimeWarpStateRouting()` in `Program.cs` and the `TimeWarp.State.Plus.Extensions` import in `GlobalUsings.cs`. `AddTimeWarpStateRouting()` registers `RouteState` and the reconciler that keeps the route stack in sync with the browser address.

**For Plus 12.0.0-beta.26**, add `webAssemblyHostBuilder.Services.AddTimeWarpStatePersistence();` immediately before `await webAssemblyHostBuilder.Build().RunAsync();`. The published package requires `IPersistenceService` when the host validates its handlers, even though this example uses no browser storage.

### `_Imports.razor`

[!code-razor[_Imports.razor](sample-03-wasm/_imports.razor)]

### `Layout/MainLayout.razor`

[!code-razor[MainLayout.razor](sample-03-wasm/layout/MainLayout.razor)]

### `Pages/Home.razor`

[!code-razor[Home.razor](sample-03-wasm/pages/Home.razor)]

### `Pages/Counter.razor`

[!code-razor[Counter.razor](sample-03-wasm/pages/Counter.razor)]

### `Pages/Weather.razor`

[!code-razor[Weather.razor](sample-03-wasm/pages/Weather.razor)]

## Run the app

```sh
dotnet run --launch-profile http
```

Open `/` at the HTTP address printed by the host. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

From **Home**, select **Counter** and then **Weather** in the navigation menu. Use the links inside the app so the same store stays alive. Look above the weather table for the breadcrumb trail. Select **Counter** in that trail to go back to the counter page.

## Trace the trail

1. `Program.cs` registers the mediator, State and Blazor services before calling `AddTimeWarpStateRouting()`. The Razor imports bring the routing components into scope.
2. Compare Home, Counter and Weather. Each uses `TwPageTitle` to supply a readable title for its route.
3. MainLayout.razor places `TwBreadcrumb` above the page content and sets `MaxLinks` to 3. The template navigation menu offers fixed destinations. The breadcrumb reflects your path through them.

Try visiting Weather first and then Counter. Compare the order of the breadcrumb entries with your first trip.
