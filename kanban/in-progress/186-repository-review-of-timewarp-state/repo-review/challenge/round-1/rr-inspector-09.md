# RR-inspector-09 by grok-4.7 (reviewer-grok)

RR-inspector-09 Uphold
While the log is not paused, each accepted span calls `Add`, which invokes `Changed` before the next span (`span-ingest-endpoint.cs` 92–102, `inspector-log.cs` 197–203). `Inspector.razor` handles that by dispatching `NoteDataChanged`. That action is nested in `InspectorState`, so `StateTransactionBehavior` (order 300, on by default) clones the state, and `RenderSubscriptionsPostProcessor` (order 400) re-renders subscribers. The render builds `InspectorView` again, including up to 500 rows. The server exporter constructs `BatchActivityExportProcessor` with only `scheduledDelayMilliseconds: 200` (`timewarp-state-dev-tools-export.cs` 56–63), so the batch size stays the SDK default of 512, which is also `MaxSpansPerRequest`. `InspectorManifest.SetAll` already takes one lock and raises `Changed` once; its Design says a request must not re-render N times. The span path has no `AddRange`. While paused, `Add` stores the row and does not raise `Changed`, so the N-event cost is the live path. “A busy app makes the page slow” is a hypothesis; counting renders for one 512-span request is the right measurement. One `AddRange` that raises `Changed` once matches the manifest.


Status: complete
