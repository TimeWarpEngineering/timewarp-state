---
uid: TimeWarpState:Telemetry.md
title: TimeWarp.State Telemetry
---

# Observe actions with OpenTelemetry

`TimeWarp.State.Telemetry` instruments the mediator pipeline. Each dispatched action is a span (type names, duration, outcome) on ActivitySource `TimeWarp.State`. View the timeline in the Aspire dashboard or any OTel backend.

This is the **observation** half of Redux DevTools (action log, timing, optional snapshots). Time-travel, commit, and import/export need a control channel and stay out of this package.

## Register (Blazor Server)

```csharp
builder.Services.AddGeneratedMediator<ClientPipeline>();
builder.Services.AddTimeWarpState();
builder.Services.AddTimeWarpStateBlazor();
builder.Services.AddTimeWarpStateTelemetry();

builder.Services.AddOpenTelemetry()
  .WithTracing(tracing =>
  {
    tracing.AddSource(TimeWarpStateTelemetry.ActivitySourceName);
    tracing.AddSource("Microsoft.AspNetCore");
    tracing.AddSource("Microsoft.AspNetCore.Components");
    tracing.AddSource("Microsoft.AspNetCore.Components.Server.Circuits");
    tracing.AddSource("Microsoft.AspNetCore.SignalR.Server");
    tracing.AddOtlpExporter();
  });
```

On .NET 11 the shared framework emits those four sources and stamps HTTP semantic tags on `Microsoft.AspNetCore`. Subscribing with `AddSource` is the trace setup. The [telemetry sample](../../samples/04-telemetry/overview.md) lists each span.

Failed actions include the exception message and stack trace even with snapshots off. Telemetry recognizes request cancellation only when an `OperationCanceledException` carries the request token and that token is cancelled. It leaves the span status unset and adds `timewarp.state.cancelled=true` without an exception event. An exception carrying a linked token or an independent timeout token still counts as an error, even if the request was also cancelled.

Snapshots are opt-in, sampled, and serialized only through caller `JsonSerializerOptions` / `JsonTypeInfo` (the same options as `TimeWarpStateOptions` after task 065). A sampled listener receives `{StateTypeName}.Initialized` (kind `init`) before the first action and `{StateTypeName}.Loaded` (kind `load`) after a successful automatic load or explicit reload. Each successful capture adds a `state.snapshot` event and sets the baseline for later diffs.

The `timewarp.state.state_full_name` tag identifies the state on action, initialization and load spans. When capture skips JSON, `timewarp.state.snapshot_reason` reports `option_off`, `no_type_info`, `serialization_failed` or `unchanged`. A failed action skips capture entirely. A reset can emit several `state.removed` events, each tagged with the removed state's full name.

Every span is tagged `timewarp.state.store` with that scope's `Store.Guid`. When the host registered `IStateRenderKind` and a component has observed the renderer, the span also carries `timewarp.state.render` (`prerender` or `interactive`). `AddTimeWarpStateBlazor` registers that service. A non-Blazor host omits the tag. See the [package README](../../source/timewarp-state-telemetry/readme.md) for AOT, security, and performance notes.

### Snapshot type info

A snapshot needs `JsonTypeInfo` for the state type. Without it the state is skipped with only a debug log. List each state on a `JsonSerializerContext` and set it as the resolver, either on `TimeWarpStateOptions` (shared with persistence) or on the telemetry options:

```csharp
[JsonSerializable(typeof(CounterState))]
internal sealed partial class AppStateJsonContext : JsonSerializerContext;

builder.Services.AddTimeWarpState(options =>
  options.JsonSerializerOptions.TypeInfoResolver = AppStateJsonContext.Default);
builder.Services.AddTimeWarpStateTelemetry(options => options.IncludeSnapshots = true);
```

In a project that references `TimeWarp.State.Telemetry`, analyzer **TWS0013** warns on each state no context lists. Its code fix adds the `[JsonSerializable]` line, or creates `StateJsonContext` when the project has no context. The analyzer cannot see `IncludeSnapshots`, so it warns even with snapshots off. A spans-only project sets `dotnet_diagnostic.TWS0013.severity = none` in `.editorconfig`. See [Analyzers](xref:TimeWarpState:Analyzers.md).

## Sample

[04-Telemetry](../../samples/04-telemetry/overview.md) is a Blazor Server counter wired to the Aspire dashboard.

## Blazor WebAssembly

In Blazor WebAssembly, `TimeWarp.State.DevTools.Wasm` exports .NET action spans to the inspector. Separate browser instrumentation can use the JS OpenTelemetry SDK (Aspire dashboard browser telemetry: OTLP/HTTP + CORS). When the AppHost launches both the app and the dashboard, CORS is automatic. A standalone dashboard needs `DASHBOARD__OTLP__CORS__ALLOWEDORIGINS`. See [Enable browser telemetry](https://aspire.dev/dashboard/enable-browser-telemetry/).

## DevTools app

See the [telemetry sample](../../samples/04-telemetry/overview.md) for Aspire dashboard traces. The [DevTools exporters](xref:TimeWarpState:DevTools.md) can also send action spans to a separate inspector.
