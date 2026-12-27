---
uid: TimeWarp.State:02-ActionTracking.md
title: TimeWarp.State Action Tracking Tutorial
description: Learn how to implement Action Tracking in TimeWarp.State applications
---

# TimeWarp.State Action Tracking Tutorial

Run two actions at once and see which handler is still working after the first one finishes.

## Create the app

Start in an empty folder with the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and access to NuGet.org. Keep the project name shown so the namespaces match. These commands select compatible prerelease packages and defer restore until the first run.

```sh
dotnet new blazorwasm -n Sample02Wasm --no-restore
cd Sample02Wasm
dotnet add package TimeWarp.State --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Blazor --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.State.Plus --version 12.0.0-beta.26 --no-restore
dotnet add package TimeWarp.Mediator --version 15.0.0-beta.13 --no-restore
dotnet add package TimeWarp.Mediator.Generators --version 15.0.0-beta.13 --no-restore
```

## Add the sample files

Use the paths below relative to `Sample02Wasm/`. Create missing folders, replace the entire contents of existing files and keep the other template files. The code blocks come from the compiled sample. If you are reading the Markdown source, each include points to a file beside this guide.

Start with the shared imports and the mediator pipeline. The generator uses this configuration to wire up dispatch.

### `GlobalUsings.cs`

[!code-csharp[GlobalUsings.cs](sample-02-wasm/global-usings.cs)]

### `MediatorBehaviors.cs`

[!code-csharp[MediatorBehaviors.cs](sample-02-wasm/mediator-behaviors.cs)]

Define the demo state and its two tracked actions in separate parts of the same class.

### `features/demo/demo-state.cs`

[!code-csharp[demo-state.cs](sample-02-wasm/features/demo/demo-state.cs)]

### `features/demo/demo-state.five-second-action.cs`

[!code-csharp[demo-state.five-second-action.cs](sample-02-wasm/features/demo/demo-state.five-second-action.cs)]

### `features/demo/demo-state.two-second-action.cs`

[!code-csharp[demo-state.two-second-action.cs](sample-02-wasm/features/demo/demo-state.two-second-action.cs)]

Register the services at startup and connect the UI to the store.

### `Program.cs`

[!code-csharp[Program.cs](sample-02-wasm/program.cs)]

Keep `AddTimeWarpStateRouting()` in `Program.cs` and the `TimeWarp.State.Plus.Extensions` import in `GlobalUsings.cs`. Scanning the Plus assembly registers `RouteState`, which needs the reconciler supplied by the routing extension.

**For Plus 12.0.0-beta.26**, add `webAssemblyHostBuilder.Services.AddTimeWarpStatePersistence();` immediately before `await webAssemblyHostBuilder.Build().RunAsync();`. The published package requires `IPersistenceService` when the host validates its handlers, even though this example uses no browser storage.

### `Pages/Demo.razor`

[!code-razor[Demo.razor](sample-02-wasm/pages/Demo.razor)]

## Run the app

```sh
dotnet run --launch-profile http
```

Open `/demo` at the HTTP address printed by the host. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

Select **Start 5-Second Action**, then immediately select **Start 2-Second Action**. Both running flags should turn true. After two seconds only the longer action should remain active. When it finishes, look for **No active actions**.

## Trace the two actions

1. `Program.cs` includes both the app and the Plus assembly in state discovery. This makes the demo state and the tracking state available to the same component.
2. `MediatorBehaviors.cs` registers `ActiveActionBehavior` on `ClientPipeline`. The behavior tracks actions marked with `[TrackAction]`.
3. Compare the two-second handler and five-second handler. Each awaits a delay. Neither has to maintain a busy flag.
4. Demo.razor reads `IsActive` for the overall status and uses `IsAnyActive` with each action type for the individual flags. Run just one action to see the difference.

For a simpler dispatch example, try the [WebAssembly counter](../../00-state-action-handler/wasm/overview.md).
