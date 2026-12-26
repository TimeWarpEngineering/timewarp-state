# RR-inspector-07 by grok-4.7 (reviewer-grok)

RR-inspector-07 Revise
Corrected claim: Violation, constructed. Two bad values pass the ingest checks and fail later. A `StartTimeUnixMilliseconds` greater than `DateTimeOffset.MaxValue` (253402300799999) throws `ArgumentOutOfRangeException` in `TryMap`. Values `<= 0` become Unix epoch and do not throw. If that span is not first, earlier spans in the batch are already stored and the request ends as 500. Snapshot JSON with a repeated property parses: `JsonNode.Parse` keeps the `JsonElement`, and the first read builds a `JsonObject` whose dictionary `Add` throws `ArgumentException` (System.Text.Json 11.0.1). `StateTree.Parse` and `StateDiff.Compare` catch only `JsonException`. That read runs while the page renders (`FoldedStateNode`, `InspectorView.Create`), and this app has no `ErrorBoundary`, so the circuit ends. The exporters send neither value. Map the batch before storing any span, skip an out-of-range time, and parse with `AllowDuplicateProperties = false`, which throws `JsonException`.

`StartTimeUnixMilliseconds` is a `long` (`span-ingest-document.cs` 39). The loop calls `Add` before the next `TryMap`, and `IngestAsync` does not catch. Decompiled `JsonObject(JsonElement)` only stores the element; `InitializeDictionary` is the first read and calls `OrderedDictionary.Add`. Default `JsonDocumentOptions.AllowDuplicateProperties` is true; false makes `ValidateNoDuplicateProperties` throw `JsonException`, which the existing catches already handle. A negative or zero timestamp is a counterexample to “any value outside `DateTimeOffset` throws.”


Status: complete
