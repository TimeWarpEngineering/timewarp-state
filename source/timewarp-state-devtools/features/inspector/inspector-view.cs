#region Purpose
// What the Inspector page shows for one render: rows, selection, store, fold, and diff.
#endregion

#region Design
// A read-only query over InspectorLog and InspectorState, built once per render so the page and
// its panels read one consistent snapshot. Nothing here dispatches or writes. The fold follows the
// selected row when that row belongs to the shown store, otherwise the store's latest fold.
// SelectedDiff pairs the selected row with its diff, so a panel cannot see one without the other.

// Selected row, or null when nothing is selected or the row is gone.
// True when the fold stops at the selected row.
// States whose type name contains filter. When the filter matches the shown
// store's badge, every state is kept.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public sealed class InspectorView
{
  public required IReadOnlyList<ActionLogEntry> Entries { get; init; }

  public ActionLogEntry? SelectedActionLogEntry { get; init; }

  [TypeStemIdentifier("Pairs with SelectedActionLogEntry; ActionDiffSelectedDiff would only repeat the type.")]
  public ActionDiff? SelectedDiff { get; init; }

  public required IReadOnlyList<StoreSummary> Stores { get; init; }

  public required string StoreId { get; init; }

  public required IReadOnlyList<FoldedState> Folded { get; init; }

  public required IReadOnlyList<FoldedState> States { get; init; }

  public bool StateAfterAction { get; init; }

  public sealed record ActionDiff(ActionLogEntry ActionLogEntry, StateDiff.Result Result);

  public static InspectorView Create(InspectorLog inspectorLog, InspectorState inspectorState)
  {
    ArgumentNullException.ThrowIfNull(inspectorLog);
    ArgumentNullException.ThrowIfNull(inspectorState);

    string filter = inspectorState.Filter.Trim();
    ActionLogEntry? actionLogEntry = SelectedEntry(inspectorLog, inspectorState.SelectedSequence);
    IReadOnlyList<StoreSummary> stores = inspectorLog.ListStores();
    string storeId = StoreSelection.Effective(stores, inspectorState.SelectedStoreId);
    bool stateAfterAction = actionLogEntry is not null
      && string.Equals(actionLogEntry.StoreId, storeId, StringComparison.Ordinal);
    IReadOnlyList<FoldedState> folded = actionLogEntry is not null && stateAfterAction
      ? inspectorLog.FoldThrough(actionLogEntry.Sequence)
      : inspectorLog.FoldStore(storeId);

    return new InspectorView
    {
      Entries = FilterEntries(inspectorLog.Snapshot(), filter),
      SelectedActionLogEntry = actionLogEntry,
      SelectedDiff = actionLogEntry is null ? null : new ActionDiff(actionLogEntry, DiffFor(inspectorLog, actionLogEntry)),
      Stores = stores,
      StoreId = storeId,
      Folded = folded,
      States = FilterStates(folded, stores, storeId, filter),
      StateAfterAction = stateAfterAction
    };
  }

  public static IReadOnlyList<ActionLogEntry> FilterEntries(IReadOnlyList<ActionLogEntry> entries, string filter)
  {
    ArgumentNullException.ThrowIfNull(entries);
    if (string.IsNullOrEmpty(filter))
    {
      return entries;
    }

    return entries
      .Where(actionLogEntry =>
        actionLogEntry.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || actionLogEntry.ActionName.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || actionLogEntry.StateTypeName.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || StoreBadge.Matches(actionLogEntry.StoreId, actionLogEntry.Render, filter, actionLogEntry.Runtime))
      .ToArray();
  }

  public static IReadOnlyList<FoldedState> FilterStates
  (
    IReadOnlyList<FoldedState> folded,
    IReadOnlyList<StoreSummary> stores,
    string storeId,
    string filter
  )
  {
    ArgumentNullException.ThrowIfNull(folded);
    if (string.IsNullOrEmpty(filter) || StoreBadge.Matches(storeId, StoreSelection.RenderOf(stores, storeId), filter))
    {
      return folded;
    }

    return folded
      .Where(foldedState => foldedState.StateTypeName.Contains(filter, StringComparison.OrdinalIgnoreCase))
      .ToArray();
  }

  private static ActionLogEntry? SelectedEntry(InspectorLog inspectorLog, long sequence)
  {
    if (sequence == 0)
    {
      return null;
    }

    return inspectorLog.TryGetEntry(sequence, out ActionLogEntry? actionLogEntry) ? actionLogEntry : null;
  }

  private static StateDiff.Result DiffFor(InspectorLog inspectorLog, ActionLogEntry actionLogEntry)
  {
    string rootName = actionLogEntry.StateTypeName.Length == 0 ? actionLogEntry.Name : actionLogEntry.StateTypeName;
    inspectorLog.TryGetPreviousSnapshot(actionLogEntry.StateTypeName, actionLogEntry.Sequence, out FoldedState? foldedState);
    return StateDiff.Compare
    (
      foldedState?.Json,
      foldedState?.Truncated ?? false,
      actionLogEntry.SnapshotJson,
      actionLogEntry.SnapshotTruncated,
      rootName.Length == 0 ? "state" : rootName
    );
  }
}
