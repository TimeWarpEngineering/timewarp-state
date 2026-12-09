#region Purpose
// Host-facing options for opt-in snapshots; default spans need no configuration.
#endregion

#region Design
// IncludeSnapshots defaults false so the hot path never serializes. JsonSerializerOptions is
// caller-supplied (or TimeWarpStateOptions after 065); this type never constructs options.
// MaxSnapshotChars caps the exported span-event payload. Cache and compare use the full JSON.

// When true, attach state snapshots and later diffs as span events. Requires a listener,
// a sampled span (IsAllDataRequested), and JsonTypeInfo for the state
// type from JsonSerializerOptions (or TimeWarpStateOptions.JsonSerializerOptions).
// Default is false: metadata-only spans with no payload.
// Serializer used for opt-in snapshots. When null, TimeWarpStateOptions.JsonSerializerOptions
// is used. The options must expose a JsonSerializerOptions.TypeInfoResolver that can
// produce JsonTypeInfo for each state type. Never constructed by this package.
// Maximum characters written into a snapshot or diff span event. Cache and compare use the
// full JSON; only the event payload is truncated. Truncated events set snapshot.truncated.
#endregion

namespace TimeWarp.State.Telemetry;

public sealed class TimeWarpStateTelemetryOptions
{
  public bool IncludeSnapshots { get; set; }

  public JsonSerializerOptions? JsonSerializerOptions { get; set; }

  public int MaxSnapshotChars { get; set; } = 16_384;
}
