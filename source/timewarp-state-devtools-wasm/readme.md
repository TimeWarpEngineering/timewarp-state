# TimeWarp.State.DevTools.Wasm

Dev-only browser exporter for the TimeWarp DevTools inspector. A Blazor WebAssembly host posts completed `TimeWarp.State` activities to `POST /ingest/spans`.

This package does not reference OpenTelemetry. The browser has one thread, so the server exporter's blocking `HttpClient.Send` cannot run here. `DevToolsWasmExporter` listens with `ActivityListener` and posts with `HttpClient.SendAsync`. Requests are split at 1 MiB of encoded JSON. A span too large to fit alone is skipped. The browser console shows the first failure on standard error and the next recovery on standard output. The last queued batch can be lost when the page goes away: there is no `sendBeacon` flush.

Each posted span is stamped `timewarp.state.runtime=wasm`. The wire document is the same JSON document the server exporter posts. It is not OTLP.

## Opt in

Call this only from a Development host. A missing origin registers nothing: no listener and no request.

```csharp
string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
(
  builder.HostEnvironment.IsDevelopment(),
  builder.Configuration[TimeWarpStateDevToolsWasm.EndpointConfigurationKey],
  builder.HostEnvironment.BaseAddress
);
builder.Services.AddTimeWarpStateDevToolsWasmExporter(endpoint);
```

That reads, in order:

1. Configuration `TimeWarp:State:DevTools:Endpoint` when it is non-blank.
2. `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` when the configuration value is blank. The browser process does not receive the variable Aspire sets on the server.
3. `GET {base}/_timewarp/state-devtools` on the host. `{base}` is the host base address, including a path base, with a trailing slash. The server maps that route with `MapTimeWarpStateDevToolsClientConfig()` from `TimeWarp.State.DevTools.Export`, and only in Development. The body is `{ "endpoint": "<origin>" }`. An unset or invalid variable returns 204.

A value that is not an absolute http(s) URI is ignored. A loopback origin (`localhost`, `127.0.0.1`, `::1`) is ignored when the app's base address is not loopback, so a browser on a remotely hosted app never posts to its own machine. Outside Development the call returns without calling the route.

To turn on snapshots only when an origin resolves, check that `endpoint` is non-null before enabling them. The [telemetry sample](../../samples/04-telemetry/overview.md) does that for `WasmCounterState`.

## Keep it out of a published bundle

Reference the package only for Development builds, and compile the call out of Release:

```xml
<PackageReference Include="TimeWarp.State.DevTools.Wasm" Condition="'$(Configuration)' == 'Debug'" />
```

Wrap the registration example above in `#if DEBUG` and `#endif`.

Production and `dotnet publish` then contain neither the assembly nor the call. The sample keeps the reference unconditional so the wiring stays visible.

Configure the external inspector to allow browser posts from the inspected app’s origin in Development.
