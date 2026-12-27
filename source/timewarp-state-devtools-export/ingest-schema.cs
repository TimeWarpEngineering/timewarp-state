#region Purpose
// Envelope schema version shared by POST /ingest/spans and POST /ingest/manifest.
#endregion

#region Design
// One number for both routes, so an emitter and a viewer agree on one value, not one per route. The writers set
// SchemaVersion to CurrentVersion. A document with no SchemaVersion property deserializes to 0, and 0 means
// version 1: emitters that predate the property keep working. A reader accepts the current version and, once
// CurrentVersion is above 1, the previous integer. Every other value is rejected. Unknown JSON fields are not a
// version signal and stay ignored. StateManifest.Version inside a manifest entry is the manifest's own format
// number, not this one. TimeWarp.DevTools.State in timewarp-dev-tools applies the same IsAccepted rule.

// Envelope version the writers in this repository emit.
// Value a missing SchemaVersion deserializes to; read as version 1.
// Maps 0 to 1 and returns every other value unchanged.
// True when a reader built against CurrentVersion reads schemaVersion.
#endregion

namespace TimeWarp.State.DevTools.Export;

#if DEVTOOLS_WASM
internal static class IngestSchema
#else
public static class IngestSchema
#endif
{
  public const int MaxBodyBytes = 1024 * 1024;

  public const int CurrentVersion = 1;

  public const int MissingVersion = 0;

  public static int Normalize(int schemaVersion) => schemaVersion == MissingVersion ? 1 : schemaVersion;

  public static bool IsAccepted(int schemaVersion)
  {
    int version = Normalize(schemaVersion);
    return version == CurrentVersion || (CurrentVersion > 1 && version == CurrentVersion - 1);
  }
}
