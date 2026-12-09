#region Purpose
// One row in the DevTools action log.
#endregion

#region Design
// Immutable value copied from a span ingest item. It is not an IState. The list lives on
// InspectorLog, not on InspectorState, because the HTTP ingest scope and the Blazor circuit
// do not share a scoped store. StoreId is the emitting store's Guid. Render is prerender or
// interactive when the host knew; empty leaves the badge as an id prefix. Runtime is server or
// wasm when the exporter stamped it, so those two interactive stores stay distinct.

// Latest snapshot or diff JSON, when the span carried one.
// state.snapshot or state.diff, when JSON is present.
// True when the snapshot event set snapshot.truncated.
// Value of timewarp.state.store. Empty when the span had no store tag.
#endregion

namespace TimeWarp.State.DevTools;

public sealed class ActionLogEntry
{
  public required long Sequence { get; init; }

  public required string Name { get; init; }

  public required string ActionName { get; init; }

  public required string StateTypeName { get; init; }

  public required string Status { get; init; }

  public required double DurationMilliseconds { get; init; }

  public required DateTime StartTimeUtc { get; init; }

  public string SpanId { get; init; } = "";

  public string? SnapshotJson { get; init; }

  public string? SnapshotKind { get; init; }

  public bool SnapshotTruncated { get; init; }

  public string Kind { get; init; } = "";

  public string StoreId { get; init; } = "";

  public string Render { get; init; } = "";

  public string Runtime { get; init; } = "";

  public IReadOnlyDictionary<string, string> Attributes { get; init; } =
    ImmutableDictionary<string, string>.Empty;
}
