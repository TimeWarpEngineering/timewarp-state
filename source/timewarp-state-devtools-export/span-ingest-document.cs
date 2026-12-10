#region Purpose
// JSON contract posted to the DevTools ingest endpoint.
#endregion

#region Design
// A narrow document, not OTLP. The 1.19 exporter has no HTTP/JSON protocol, and a protobuf decoder
// is a dependency this dev-only channel does not need. Source-generated JsonTypeInfo keeps the
// serializer off reflection. SchemaVersion is the envelope version from IngestSchema; writers set
// IngestSchema.CurrentVersion, and a document without it reads as version 1. Property names stay PascalCase.
#endregion

namespace TimeWarp.State.DevTools.Export;

#if DEVTOOLS_WASM
internal sealed class SpanIngestDocument
#else
public sealed class SpanIngestDocument
#endif
{
  public int SchemaVersion { get; set; }

  public List<SpanIngestItem> Spans { get; set; } = [];
}

#if DEVTOOLS_WASM
internal sealed class SpanIngestItem
#else
public sealed class SpanIngestItem
#endif
{
  public string Name { get; set; } = "";

  public string TraceId { get; set; } = "";

  public string SpanId { get; set; } = "";

  public string Status { get; set; } = "";

  public long StartTimeUnixMilliseconds { get; set; }

  public double DurationMilliseconds { get; set; }

  public Dictionary<string, string> Attributes { get; set; } = [];

  public List<SpanIngestEvent> Events { get; set; } = [];
}

#if DEVTOOLS_WASM
internal sealed class SpanIngestEvent
#else
public sealed class SpanIngestEvent
#endif
{
  public string Name { get; set; } = "";

  public Dictionary<string, string> Attributes { get; set; } = [];
}

[JsonSerializable(typeof(SpanIngestDocument))]
#if DEVTOOLS_WASM
internal sealed partial class SpanIngestJsonContext : JsonSerializerContext;
#else
public sealed partial class SpanIngestJsonContext : JsonSerializerContext;
#endif
