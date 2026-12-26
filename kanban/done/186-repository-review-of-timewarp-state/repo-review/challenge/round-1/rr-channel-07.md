# RR-channel-07 by grok-4.7 (reviewer-grok)

RR-channel-07 Uphold
The server exporter uses `BatchActivityExportProcessor` with only `scheduledDelayMilliseconds: 200` (`timewarp-state-dev-tools-export.cs` 56–63). OpenTelemetry 1.22.0 defaults `MaxExportBatchSize` to 512. The browser exporter posts up to 64 queued spans (`dev-tools-wasm-exporter.cs` 148–157) and ignores the status code (`PostAsync`, 179–180). `SpanIngestEndpoint` answers 413 when `ContentLength` or the request body exceeds 1,048,576 bytes, before any span is stored (`span-ingest-endpoint.cs` 28, 54–57, 79–81). `MaxSnapshotChars` defaults to 16,384 and applies only to the event text (`timewarp-state-telemetry-options.cs` 29); the outer document still wraps that text, and `SpanIngestJsonContext` has no custom encoder. One oversized body drops every span in that batch, including small ones. No org app was measured at that size, so the constructed mark is right. Splitting the batch by byte size before the post matches the endpoint limit.

ORACLE_RESULT: Done

Status: complete
