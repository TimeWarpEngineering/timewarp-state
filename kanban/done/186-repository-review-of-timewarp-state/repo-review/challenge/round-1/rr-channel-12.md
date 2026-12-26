# RR-channel-12 by grok-4.7 (reviewer-grok)

RR-channel-12 Revise
Corrected claim: Opportunity. The three HTTP senders drop an inspector failure without a log. The server exporter turns a non-success status into `ExportResult.Failure` and swallows the exception (`dev-tools-span-exporter.cs` 117–122). The manifest publisher returns false on a non-success status and swallows the exception (`dev-tools-manifest-publisher.cs` 78–82). The browser `PostAsync` disposes the response without reading the status and has an empty catch (`dev-tools-wasm-exporter.cs` 179–184). The ingest route answers 400 for a refused schema and 413 above 1 MiB (`span-ingest-endpoint.cs` 8–10, 54–57, 85–87). A connection failure, including the measured `NotSupportedException` for scheme `localhost`, hits those catches. The Design regions forbid throwing into the app. They do not forbid a log. The empty catches at wasm 132–134 and 160–162 are a mapping failure and the flush loop, and the flush-loop catch includes the cancellation `Dispose` raises, so a warning there fires on shutdown. The Debug lines at `state-snapshot-recorder.cs` 98–117 are a skipped snapshot before any post. They have no status code. Fix: give the three senders a logger, log one warning on the first unsuccessful send with the status code or the exception, skip shutdown cancellation, and log once when a send succeeds again. A test that returns 400 and expects one warning still fits.

ORACLE_RESULT: Done

Status: complete
