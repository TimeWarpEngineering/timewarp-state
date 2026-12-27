---
uid: TimeWarp.State:03-Routing.md
title: TimeWarp.State Routing Tutorial
description: Learn how to implement stack-based routing in TimeWarp.State applications
---

# TimeWarp.State Routing Tutorial

Build a breadcrumb trail from the pages you visit, then use it to return to an earlier page.

## Run the sample

Install Git and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) matching [global.json](../../../global.json). Start in an empty directory with access to GitHub and NuGet.org. If you already have this checkout, run only the last command from its root.

The [project](sample-03-wasm/sample-03-wasm.csproj) references the local State and Blazor projects, plus TimeWarp.State.Plus. Keep the checkout intact. `dotnet run` builds those references and restores Mediator and its generator at the versions in [Directory.Packages.props](../../../Directory.Packages.props).

```sh
git clone --depth 1 https://github.com/TimeWarpEngineering/timewarp-state.git
cd timewarp-state
dotnet run --project samples/03-routing/wasm/sample-03-wasm/sample-03-wasm.csproj --launch-profile http
```

Open <http://localhost:5239/> once the host is listening. Leave the terminal running while you try the steps below. Press Ctrl+C when finished.

## Try it

From **Home**, select **Counter** and then **Weather** in the navigation menu. Use the links inside the app so the same store stays alive. Look above the weather table for the breadcrumb trail. Select **Counter** in that trail to go back to the counter page.

## Trace the trail

1. [program.cs](sample-03-wasm/program.cs) registers the mediator, State and Blazor services before calling `AddTimeWarpStateRouting()`. [The Razor imports](sample-03-wasm/_imports.razor) bring the routing components into scope.
2. Compare [Home](sample-03-wasm/pages/Home.razor), [Counter](sample-03-wasm/pages/Counter.razor) and [Weather](sample-03-wasm/pages/Weather.razor). Each uses `TwPageTitle` to supply a readable title for its route.
3. [MainLayout.razor](sample-03-wasm/layout/MainLayout.razor) places `TwBreadcrumb` above the page content and sets `MaxLinks` to 3. The [navigation menu](sample-03-wasm/layout/NavMenu.razor) offers fixed destinations. The breadcrumb reflects your path through them.

Try visiting Weather first and then Counter. Compare the order of the breadcrumb entries with your first trip.
