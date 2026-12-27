# TimeWarp.State.Telemetry

OpenTelemetry instrumentation for the TimeWarp.State mediator pipeline. Each dispatched action becomes a span with type names, duration, and outcome on any OTel backend (Aspire dashboard, Jaeger, Seq, Application Insights).

The companion DevTools app reads these spans for the action log, state tree, and diff. OTLP is one-directional.

## Install

```bash
dotnet add package TimeWarp.State.Telemetry
```

The package weaves `TelemetryBehavior<TAction, TResponse>` into `ClientPipeline` the same way `StateTransactionBehavior` is woven (generated mediator, closed types visible to the trimmer). Order 350 sits inside `StateTransactionBehavior` (300) and outside `RenderSubscriptionsPostProcessor` (400): handler failures are recorded as `Error` before the transaction restores state and swallows the exception. Span duration is handler + render, not the clone.

## Register

```csharp
builder.Services.AddGeneratedMediator<ClientPipeline>();
builder.Services.AddTimeWarpState();
builder.Services.AddTimeWarpStateTelemetry();

builder.Services.AddOpenTelemetry()
  .WithTracing(tracing =>
  {
    tracing.AddSource(TimeWarpStateTelemetry.ActivitySourceName);
    // .NET 11 shared framework. OpenTelemetry.Instrumentation.AspNetCore listens to these same sources.
    tracing.AddSource("Microsoft.AspNetCore");
    tracing.AddSource("Microsoft.AspNetCore.Components");
    tracing.AddSource("Microsoft.AspNetCore.Components.Server.Circuits");
    tracing.AddSource("Microsoft.AspNetCore.SignalR.Server");
    tracing.AddOtlpExporter(); // reads OTEL_EXPORTER_OTLP_* (Aspire sets these)
  });
```

`AddTimeWarpStateTelemetry` uses `TryAdd*` so a host can replace options or the snapshot cache.

## What a span contains

With snapshots off, failed actions still include exception data.

| Item | Source |
|------|--------|
| Name | Nested declaring-type chain, e.g. `CounterState.IncrementCountActionSet.Action` |
| `timewarp.state.action` | Nested name relative to the enclosing state, e.g. `IncrementCountActionSet.Action` |
| `timewarp.state.state_type` | Short enclosing state type name |
| `timewarp.state.state_full_name` | Full enclosing type name used by the snapshot cache |
| `timewarp.state.snapshot_reason` | Reason a sampled state span has no snapshot or diff. One of `option_off`, `no_type_info`, `serialization_failed`, or `unchanged`. Absent when the action fails or is cancelled, the span’s own state was removed, or JSON is present |
| `timewarp.state.store` | `Store.Guid` for the scope that handled the action, formatted `D` |
| `timewarp.state.render` | Optional. `prerender` or `interactive` when the host registered `IStateRenderKind` and a component called `Observe`. Absent otherwise |
| Duration | Activity start/stop (handler + render) |
| `timewarp.state.cancelled` | Boolean `true` only for request cancellation |
| Status | `Ok` on success, `Unset` on request cancellation, `Error` with an exception event on failure |

Telemetry treats an `OperationCanceledException` as request cancellation only when it carries the request token and that token is cancelled. It records no exception event in that case. A timeout with a different token still counts as a failure even if the request was cancelled too.

If the exception carries a token linked to the request token, telemetry records an error. It cannot distinguish a linked token from an independent timeout token. For example, `HttpClient.GetFromJsonAsync` can throw with a linked token when the request is cancelled while it reads the response body. To give request cancellation precedence, catch `OperationCanceledException` in the handler and call `cancellationToken.ThrowIfCancellationRequested()` before rethrowing. If the request is still active, `throw;` preserves the original exception.

An action that triggers HTTP is the parent of that HTTP span when the handler runs under `Activity.Current`.

## Opt-in snapshots

Snapshots are **off** unless all of these are true:

1. An Activity listener is attached (`ActivitySource.HasListeners()`).
2. The span is sampled (`IsAllDataRequested`).
3. `TimeWarpStateTelemetryOptions.IncludeSnapshots` is true.
4. Caller-supplied `JsonSerializerOptions.TypeInfoResolver` returns `JsonTypeInfo` for the state type.

```csharp
builder.Services.AddTimeWarpStateTelemetry(options =>
{
  options.IncludeSnapshots = true;
  options.JsonSerializerOptions = timeWarpStateJsonOptions; // TypeInfoResolver required
  options.MaxSnapshotChars = 16_384;
});
```

If the resolver or the state’s `JsonTypeInfo` is missing, telemetry skips the snapshot and logs at Debug level.

Or set `TypeInfoResolver` on `TimeWarpStateOptions.JsonSerializerOptions` (the same options Store and persistence use): `AddTimeWarpState(options => options.JsonSerializerOptions.TypeInfoResolver = AppStateJsonContext.Default)`. Analyzer **TWS0013** warns on each state in a project that references this package when no `JsonSerializerContext` in the project lists it, and its code fix writes the `[JsonSerializable]` line. Telemetry caches a read-only copy of the supplied options and omits `State<T>.Guid` from snapshots and diffs. Persistence keeps the original options and saves the identity.

A sampled listener receives initialization and load spans even when snapshots are off. Both carry the short and full state names, store id and optional render kind. Successful capture adds a `state.snapshot` event and refreshes the cache for the next diff.

- When `Initialize` finishes, telemetry emits `{StateTypeName}.Initialized` with `timewarp.state.action` and `timewarp.state.kind` set to `init` before `Store.GetState` returns. Blazor prerender and the interactive circuit use separate stores, so a page load can emit two init spans with different store ids.
- A successful automatic load or explicit reload emits `{StateTypeName}.Loaded` with both tags set to `load`.
- First JSON for a state type that was not initialized under snapshots: `state.snapshot` with tag `snapshot.json`
- Later unequal JSON: `state.diff` with the new JSON (string compare of the full JSON, no reflection property walk)
- Equal JSON: no event
- After a successful action, snapshot capture checks the enclosing state and other cached types. Each missing state gets a `state.removed` event with its own `timewarp.state.state_full_name` tag and no JSON. A reset can emit several such events on one span. Capture clears each removed state’s cached JSON. The next capture with a live state emits a full `state.snapshot`, even if the JSON matches the removed state.
- `MaxSnapshotChars` truncates only the event payload and sets boolean tag `snapshot.truncated`

## Performance

The dispatch hot path with no listener is `ActivitySource.HasListeners()` (false) and `next()`. No `GetState`, no JSON, no snapshot cache.

With a listener, `StartActivity` returns null when the sampler drops the span; that path also skips snapshots.

## Security

Even with snapshots off, a failed action records the exception message and stack trace. These can contain user data, as can state JSON. Enable snapshots only in local/dev, pair them with sampling, and redact via `JsonConverter` / source-generated context (omit secrets, tokens, PII). Truncation (`MaxSnapshotChars`) is a size cap, not redaction.

Do not enable `IncludeSnapshots` in production unless the OTel backend is access-controlled and payloads are redacted.

## AOT / trimming

- `IsAotCompatible=true` on this package.
- Span names use `typeof` and declaring types.
- Snapshots require caller `JsonTypeInfo` (typically a `JsonSerializerContext`).
- No `Type.GetType`, no `AssemblyQualifiedName`, no `GetProperties` walk.
- No reflection hydration. State JSON comes from the caller `JsonTypeInfo`.

## Blazor Server

Works out of the box: the circuit runs .NET, so `ActivitySource` spans export over OTLP to the Aspire dashboard (or any backend).

## Blazor WebAssembly / browser telemetry

The [DevTools browser exporter](../timewarp-state-devtools-wasm/readme.md) listens to the .NET `TimeWarp.State` activity source in Blazor WebAssembly. Register it with `AddTimeWarpStateDevToolsWasmExporter(endpoint)`. It posts completed spans as JSON to the inspector.

For separate browser instrumentation with the JavaScript OpenTelemetry SDK, the Aspire dashboard accepts OTLP/HTTP with CORS.

- When the AppHost launches both the app and the dashboard, CORS for the OTLP HTTP endpoint is configured automatically. See [Enable browser telemetry](https://aspire.dev/dashboard/enable-browser-telemetry/).
- A **standalone** dashboard needs `DASHBOARD__OTLP__CORS__ALLOWEDORIGINS` set to the WASM origin (for example `https://localhost:7001`).

## DevTools

The inspector accepts two JSON routes. The [server exporter](../timewarp-state-devtools-export/readme.md) and browser exporter send activities to `POST /ingest/spans`. The server manifest publisher sends state manifests to `POST /ingest/manifest`.

Use this package with [TimeWarp DevTools](../../documentation/topics/devtools.md) for the action log, timing, and snapshots. `UseReduxDevTools()` was removed in 12.0.0-beta.11.

## Sample

`samples/04-telemetry/` is a Blazor Server counter that exports action spans. Run it against the Aspire dashboard (see that sample’s overview).
