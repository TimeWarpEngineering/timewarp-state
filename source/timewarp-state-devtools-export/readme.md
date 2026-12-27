# TimeWarp.State.DevTools.Export

Dev-only exporter for the TimeWarp DevTools inspector. It copies completed activities from ActivitySource `TimeWarp.State` to `POST /ingest/spans` on the DevTools app. Other sources, including the .NET 11 framework sources `Microsoft.AspNetCore`, `Microsoft.AspNetCore.Components`, `Microsoft.AspNetCore.Components.Server.Circuits`, and `Microsoft.AspNetCore.SignalR.Server`, stay on the host's OTLP pipeline.

This package has no `IState` types. Referencing it does not register inspector states in `StateCloneRegistry`. Activity tags, including `timewarp.state.store` and `timewarp.state.render`, are copied onto the ingest item.

It is not an OpenTelemetry collector. The body is a small JSON document (name, tags, snapshot events, status, duration), not OTLP. Time-travel and other control operations are not in this package.

## Register

Set `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` to the external inspector origin in the inspected app.

```csharp
builder.Services.AddOpenTelemetry()
  .WithTracing(tracing =>
  {
    tracing.AddSource(TimeWarpStateTelemetry.ActivitySourceName);
    tracing.AddOtlpExporter();
    tracing.AddTimeWarpStateDevToolsExporter();
  });
```

When the variable is unset or blank, `AddTimeWarpStateDevToolsExporter` does nothing. When it is set to a value that is not an absolute HTTP(S) URI, it throws `InvalidOperationException`.

A copied span with no `timewarp.state.runtime` tag is stamped `server`. A tag that is already present is left as it is. The browser exporter stamps `wasm`.

The exporter keeps every state name, including `InspectorState`. Use `timewarp.state.state_full_name` for identity within a store and `timewarp.state.state_type` for display.

Deploy a viewer that accepts schema 2 before upgrading the host. Schema 2 adds full state names and snapshot reasons and carries removals as `state.removed` events without JSON. Each event carries the removed type’s `timewarp.state.state_full_name` tag. Read the name from the event because a reset can remove several states on one action span.

## Browser discovery

The browser does not see `TIMEWARP_STATE_DEVTOOLS_ENDPOINT`. On the server that hosts the WebAssembly app:

```csharp
app.MapTimeWarpStateDevToolsClientConfig();
```

In Development that maps `GET /_timewarp/state-devtools`. A valid endpoint returns `{ "endpoint": "<origin>" }`. An unset or invalid variable returns 204. A loopback collector (`localhost`, `127.0.0.1`, `::1`) also returns 204 when the app origin the browser sees is not loopback. Behind a reverse proxy, call `UseForwardedHeaders` first so the request host is the public one. Other environments do not map the route. `TimeWarp.State.DevTools.Wasm` calls it. This package references the shared ASP.NET Core framework for that one route. It does not add a package dependency.

## Manifest

The State source generator adds a manifest of each assembly's states and actions. Publish it in the background at host start:

```csharp
builder.Services.AddTimeWarpStateDevToolsManifest(typeof(CounterState).Assembly);
```

It registers a hosted service that posts to `POST /ingest/manifest`. The body is `{ "SchemaVersion": 2, "Manifests": [ "<manifest json>", ... ] }`. An assembly with no states adds nothing. When `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` is unset, blank, or not an absolute HTTP(S) URI, the call does nothing and raises no error. Startup proceeds immediately. The publisher retries for up to 15 seconds with a two-second request timeout and a half-second pause between attempts. It stops on success or shutdown.

Both server senders suppress OpenTelemetry instrumentation around their posts. Each reports the first failure and the next recovery. Span requests are capped at 1 MiB of encoded JSON. A single span above the limit is skipped and its neighbors can still be delivered.

This package now references `TimeWarp.State` to read `StateManifestAttribute`. Dispatching actions from DevTools is not implemented yet. The manifest carries the catalog names and parameters that a later dispatch channel will use.

## Wire contract

Both routes take a JSON envelope with PascalCase property names: `{ "SchemaVersion": 2, "Spans": [...] }` and `{ "SchemaVersion": 2, "Manifests": [...] }`. The writers set `SchemaVersion` to `IngestSchema.CurrentVersion`, one number for both routes. A missing `SchemaVersion`, or 0, means version 1. A reader accepts the current version and, once the current version is above 1, the previous one. `IngestSchema.IsAccepted` is that rule; the inspector answers 400 for any other value. Unknown JSON fields are ignored. `StateManifest.Version` inside a manifest entry is a separate number.

The span tag and event names are the constants on `InspectorCapture` (`ActivitySourceName`, `ActionTagName`, `CancelledTagName`, `StateTypeTagName`, `StateFullNameTagName`, `SnapshotReasonTagName`, `SnapshotJsonTagName`, `SnapshotTruncatedTagName`, `SnapshotEventName`, `DiffEventName`, `RemovedEventName`, `KindTagName`, `InitKind`, `LoadKind`, `StoreTagName`, `RenderTagName`, `PrerenderRender`, `InteractiveRender`, `RuntimeTagName`, `ServerRuntime`, `WasmRuntime`). A viewer reads them from this package rather than copying the strings.
