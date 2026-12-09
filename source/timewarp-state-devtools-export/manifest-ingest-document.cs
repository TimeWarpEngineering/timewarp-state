#region Purpose
// JSON contract posted to the DevTools manifest ingest endpoint.
#endregion

#region Design
// Each entry is one assembly's manifest document kept as the raw JSON text the generator wrote, so the
// receiver parses it with StateManifest.Parse and the exporter needs no manifest model of its own.
// Source-generated JsonTypeInfo keeps the serializer off reflection. Property names follow the span document.
#endregion

namespace TimeWarp.State.DevTools.Export;

public sealed class ManifestIngestDocument
{
  public List<string> Manifests { get; set; } = [];
}

[JsonSerializable(typeof(ManifestIngestDocument))]
public sealed partial class ManifestIngestJsonContext : JsonSerializerContext;
