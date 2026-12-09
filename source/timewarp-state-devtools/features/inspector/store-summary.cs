#region Purpose
// One store in the inspector's store menu.
#endregion

#region Design
// Menu order is the sequence of each store's first span, newest first. LatestSequence is
// the highest sequence, used by callers that care about the last activity. Render is the
// host label when the span carried one.
// StoreId empty is the single bucket for spans that predate the store tag.

// Value of timewarp.state.store. Empty when the span had no store tag.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public sealed class StoreSummary
{
  public required string StoreId { get; init; }

  public string Render { get; init; } = "";

  public required long LatestSequence { get; init; }
}
