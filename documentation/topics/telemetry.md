---
uid: TimeWarpState:Telemetry.md
title: TimeWarp.State Telemetry
---

# Observe actions with OpenTelemetry

`TimeWarp.State.Telemetry` instruments the mediator pipeline. Each dispatched action is a span (type names, duration, success/failure) on ActivitySource `TimeWarp.State`. View the timeline in the Aspire dashboard or any OTel backend.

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

Default spans have **no payload**. Snapshots are opt-in, sampled, and serialized only through caller `JsonSerializerOptions` / `JsonTypeInfo` (the same options as `TimeWarpStateOptions` after task 065). With snapshots on, state initialization emits `{StateTypeName}.Initialized` (`timewarp.state.kind` = `init` and a `state.snapshot`) before the first action. A successful automatic load or explicit reload emits `{StateTypeName}.Loaded` with kind `load` and a `state.snapshot` event. The next diff uses the loaded value as its baseline. Every span is tagged `timewarp.state.store` with that scope's `Store.Guid`. When the host registered `IStateRenderKind` and a component has observed the renderer, the span also carries `timewarp.state.render` (`prerender` or `interactive`). `AddTimeWarpStateBlazor` registers that service. A non-Blazor host omits the tag. See the [package README](../../source/timewarp-state-telemetry/readme.md) for AOT, security, and performance notes.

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

WASM uses the JS OpenTelemetry SDK (Aspire dashboard browser telemetry: OTLP/HTTP + CORS). When the AppHost launches both the app and the dashboard, CORS is automatic. A standalone dashboard needs `DASHBOARD__OTLP__CORS__ALLOWEDORIGINS`. See [Enable browser telemetry](https://aspire.dev/dashboard/enable-browser-telemetry/).

## DevTools app

See the [telemetry sample](../../samples/04-telemetry/overview.md) for Aspire dashboard traces. The [DevTools exporters](xref:TimeWarpState:DevTools.md) can also send action spans to a separate inspector.
