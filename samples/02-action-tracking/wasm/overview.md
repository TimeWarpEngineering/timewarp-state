---
uid: TimeWarp.State:02-ActionTracking.md
title: TimeWarp.State Action Tracking Tutorial
description: Learn how to implement Action Tracking in TimeWarp.State applications
---

# TimeWarp.State Action Tracking Tutorial

Run two actions at once and see which handler is still working after the first one finishes.

## Run the sample

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) matching [global.json](../../../global.json). Start in an empty directory with access to GitHub and NuGet.org. If you already have this checkout, run only the last command from its root.

The [project](sample-02-wasm/sample-02-wasm.csproj) references the local State and Blazor projects, plus TimeWarp.State.Plus. Keep the checkout intact. `dotnet run` builds those references and restores Mediator and its generator at the versions in [Directory.Packages.props](../../../Directory.Packages.props).

```sh
git clone --depth 1 https://github.com/TimeWarpEngineering/timewarp-state.git
cd timewarp-state
dotnet run --project samples/02-action-tracking/wasm/sample-02-wasm/sample-02-wasm.csproj --launch-profile http
```

Open <http://localhost:5165/demo> once the host is listening. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

Select **Start 5-Second Action**, then immediately select **Start 2-Second Action**. Both running flags should turn true. After two seconds only the longer action should remain active. When it finishes, look for **No active actions**.

## Trace the two actions

1. [program.cs](sample-02-wasm/program.cs) includes both the app and the Plus assembly in state discovery. This makes the demo state and the tracking state available to the same component.
2. [mediator-behaviors.cs](sample-02-wasm/mediator-behaviors.cs) registers `ActiveActionBehavior` on `ClientPipeline`. The behavior tracks actions marked with `[TrackAction]`.
3. Compare the [two-second handler](sample-02-wasm/features/demo/demo-state.two-second-action.cs) and [five-second handler](sample-02-wasm/features/demo/demo-state.five-second-action.cs). Each awaits a delay. Neither has to maintain a busy flag.
4. [Demo.razor](sample-02-wasm/pages/Demo.razor) reads `IsActive` for the overall status and uses `IsAnyActive` with each action type for the individual flags. Run just one action to see the difference.

For a simpler dispatch example, try the [WebAssembly counter](../../00-state-action-handler/wasm/overview.md).
