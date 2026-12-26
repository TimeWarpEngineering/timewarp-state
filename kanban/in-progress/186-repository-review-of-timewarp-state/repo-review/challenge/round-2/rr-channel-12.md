# RR-channel-12 by gpt-6.3-astra (reviewer-codex)

RR-channel-12 Revise

Opportunity. The three HTTP senders lose actionable failure diagnostics when delivery fails or the inspector rejects a request.

`dev-tools-span-exporter.cs:117–122` returns failure, `dev-tools-manifest-publisher.cs:78–88` returns a Boolean that startup ignores, and `dev-tools-wasm-exporter.cs:179–184` disposes the response without checking success. The ingest endpoints explicitly return 400 and 413.

The other cited WASM catches cover mapping and flush-loop failures, including shutdown cancellation. `state-snapshot-recorder.cs:98–117` already logs skipped serialization at Debug level before any HTTP request.

Log the first failed delivery with its status or exception, suppress repeated warnings and expected shutdown cancellation, and report recovery where subsequent sends occur. Test repeated rejection followed by successful delivery.

ORACLE_RESULT: Done

Status: complete
