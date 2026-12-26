# RR-channel-05 by grok-4.7 (reviewer-grok)

RR-channel-05 Uphold
`DevToolsSpanExporter.ExportActivities` calls `HttpClient.Send` with no `SuppressInstrumentationScope` (`dev-tools-span-exporter.cs` 109–117). timewarp-architecture turns on outbound HTTP tracing in `ConfigureOpenTelemetry` (`service-defaults-extensions.cs` 91–95) through `AddServiceDefaults` (`web-server/program.cs` 180), and `WebServerStateDevTools.AddExport` adds this exporter in that same process. `HttpClient` instrumentation listens for every `HttpClient`, including one built with `new`. `ShouldExport` keeps only the `TimeWarp.State` source (`dev-tools-span-exporter.cs` 74–83), so the `POST /ingest/spans` span reaches the Aspire dashboard and is not posted again. Sample 04 does not add HTTP client instrumentation, so this noise is the architecture host. `SuppressInstrumentationScope.Begin()` around the send is the same guard the OTLP exporter uses.

Status: complete
