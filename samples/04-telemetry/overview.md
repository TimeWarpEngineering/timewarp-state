---
uid: TimeWarp.State:04-Telemetry.md
title: TimeWarp.State Telemetry sample
description: Observe TimeWarp.State actions in the Aspire dashboard via OpenTelemetry
---

# TimeWarp.State Telemetry sample

Blazor Server counter that exports one OpenTelemetry span per dispatched action. View the action timeline in the Aspire dashboard.

Time-travel / commit / import-export are not in this sample.

## What it shows

- `AddTimeWarpStateTelemetry()` plus `tracing.AddSource(TimeWarpStateTelemetry.ActivitySourceName)`
- Subscription to the .NET 11 framework ActivitySources (`NativeTraceSources` in the server project)
- Default metadata-only spans (`CounterState.IncrementCountActionSet.Action`, duration, Ok/Error)
- OTLP export when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (Aspire AppHost sets this)

Snapshots stay off unless `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` is set. The AppHost leaves that variable unset. See the package README for the `JsonTypeInfo` rule.

## Framework spans

The server calls `AddSource` for the ActivitySources the .NET 11 shared framework already emits. It does not reference `OpenTelemetry.Instrumentation.AspNetCore`. That package listens to the same sources; on this runtime the hosting activity already carries the HTTP semantic tags (`http.request.method`, `url.path`, `http.response.status_code`, `server.address`).

| ActivitySource | What it emits |
| --- | --- |
| `Microsoft.AspNetCore` | One HTTP server span per request, operation name `Microsoft.AspNetCore.Hosting.HttpRequestIn` |
| `Microsoft.AspNetCore.Components` | Component spans. A click is named `Event {attribute} -> {component}.{handler}` (Blazor Server and Blazor WebAssembly) |
| `Microsoft.AspNetCore.Components.Server.Circuits` | `Microsoft.AspNetCore.Components.Server.Circuits.StartCircuit` when a circuit starts |
| `Microsoft.AspNetCore.SignalR.Server` | Hub connection and invocation spans for the Blazor Server circuit |

A click on `/counter` is one span on `Microsoft.AspNetCore.Components`, named `Event onclick -> Sample04Server.Components.Pages.Counter.IncrementCount`. `CounterState.IncrementCountActionSet.Action` (`TimeWarp.State`) is that span's only child. The HTTP span and the SignalR invocation are the transport around it. They are separate operations, so the dashboard shows one component span for that click, with the action nested under it.

`Microsoft.AspNetCore.Components` is also the WebAssembly source. Those activities are created in the browser. `TimeWarp.State.DevTools.Wasm` and `TimeWarp.State.DevTools.Export` copy only `TimeWarp.State`, so framework spans stay out of the inspector on both hosts. This sample's WebAssembly host does not open its own OTLP exporter. Server traces reach the dashboard through the AppHost endpoint. Aspire's browser OTLP channel (the JS SDK and `DASHBOARD__OTLP__CORS__ALLOWEDORIGINS`) is unchanged and unused here.

## Run with the Aspire dashboard (AppHost)

This sample project-references `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.Telemetry`. It does not restore them from `artifacts/packages`.

```bash
dotnet run --project samples/04-telemetry/apphost/sample-04-apphost.csproj
```

The Aspire CLI writes `aspire.config.json` beside the AppHost; that file is gitignored.

Open the dashboard URL printed by the AppHost. Follow the `sample-04-server` link, open `/counter`, and click **Click me**. In the dashboard, open **Traces** and select the click event. Expand it to see `CounterState.IncrementCountActionSet.Action` from `TimeWarp.State`.

## Run against a standalone dashboard

```bash
aspire dashboard
```

Note the OTLP HTTP endpoint (commonly `http://localhost:18890` or `http://localhost:4318`). Then:

```bash
export OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:18890
export OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
dotnet run --project samples/04-telemetry/server/sample-04-server/sample-04-server.csproj
```

## WebAssembly counter

`/counter-wasm` is `WasmCounterState` in the browser (`InteractiveWebAssembly`, prerender off). It runs without a viewer. Its actions do not reach the server OTLP exporter.

To export browser actions in Development, configure `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` on the server with the origin of a separate inspector. The browser discovers that origin at `GET /_timewarp/state-devtools`. Allow the sample origin to post to `/ingest/spans` on the inspector.
