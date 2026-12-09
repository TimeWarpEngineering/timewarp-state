#region Purpose
// One state's latest snapshot inside a fold of the action log.
#endregion

#region Design
// Immutable value so InspectorLog can hand it out under its lock without the caller seeing later writes.
// Json is the full stored snapshot, including a truncated payload the tree refuses to parse.

// Snapshot JSON. Empty when the entry carried none.
// True when the payload was cut at MaxSnapshotChars or at ingest.
// Store that produced this snapshot. Empty when the span had no store tag.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public sealed class FoldedState
{
  public required string StateTypeName { get; init; }

  public required long Sequence { get; init; }

  public required string Json { get; init; }

  public required bool Truncated { get; init; }

  public string StoreId { get; init; } = "";

  public string Render { get; init; } = "";
}
