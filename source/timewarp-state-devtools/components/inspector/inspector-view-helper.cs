#region Purpose
// Pure formatting for the Inspector page and its panels: labels, CSS classes, and tab lists.
#endregion

#region Design
// Static and stateless. Each method takes the values it formats, so the components read state and
// pass it in, and nothing here touches InspectorLog or dispatches.

// Store picker value for the current pin, or follow when the pin is not listed.
// Row classes: row, plus selected and init when they apply.
// Store badge classes, prefixed with prefix when given.
#endregion

namespace TimeWarp.State.DevTools.Components.Inspector;

public static class InspectorViewHelper
{
  public sealed record Tab(string Value, string Label, string Qa);

  public static IReadOnlyList<Tab> DetailTabs { get; } =
  [
    new(InspectorState.DetailTabAction, "Action", "tab-action"),
    new(InspectorState.DetailTabState, "State", "tab-state"),
    new(InspectorState.DetailTabDiff, "Diff", "tab-diff"),
    new(InspectorState.DetailTabManifest, "Manifest", "tab-manifest")
  ];

  public static IReadOnlyList<Tab> JsonViewTabs { get; } =
  [
    new(InspectorState.JsonViewTree, "Tree", "view-tree"),
    new(InspectorState.JsonViewRaw, "Raw", "view-raw")
  ];

  public static string ThemeLabel(string theme) =>
    theme switch
    {
      InspectorState.ThemeDark => "Dark",
      InspectorState.ThemeLight => "Light",
      _ => "System"
    };

  public static string TruncatedHint(StateDiff.Result result)
  {
    ArgumentNullException.ThrowIfNull(result);
    return (result.BeforeTruncated, result.AfterTruncated) switch
    {
      (true, true) => "The previous and selected snapshots are truncated.",
      (true, false) => "The previous snapshot is truncated.",
      _ => "The selected snapshot is truncated."
    };
  }

  public static string StoreSelectValue(IReadOnlyList<StoreSummary> stores, string? pinnedStoreId)
  {
    if (!StoreSelection.IsListed(stores, pinnedStoreId) || pinnedStoreId is null)
    {
      return InspectorState.StoreOptionFollow;
    }

    return pinnedStoreId.Length == 0 ? InspectorState.StoreOptionUntagged : pinnedStoreId;
  }

  public static string StoreOptionValue(StoreSummary storeSummary)
  {
    ArgumentNullException.ThrowIfNull(storeSummary);
    return storeSummary.StoreId.Length == 0 ? InspectorState.StoreOptionUntagged : storeSummary.StoreId;
  }

  public static string StoreOptionText(StoreSummary storeSummary)
  {
    ArgumentNullException.ThrowIfNull(storeSummary);
    if (storeSummary.StoreId.Length == 0)
    {
      return "(untagged)";
    }

    string label = StoreBadge.Label(storeSummary.StoreId, storeSummary.Render);
    if (label.Length == 0)
    {
      return storeSummary.StoreId;
    }

    return label + " " + storeSummary.StoreId;
  }

  public static string RowClass(ActionLogEntry actionLogEntry, long selectedSequence)
  {
    ArgumentNullException.ThrowIfNull(actionLogEntry);
    string css = "row";
    if (actionLogEntry.Sequence == selectedSequence)
    {
      css += " selected";
    }

    if (string.Equals(actionLogEntry.Kind, InspectorCapture.InitKind, StringComparison.Ordinal))
    {
      css += " init";
    }

    return css;
  }

  public static string TabClass(string tab, string current) =>
    tab == current ? "tab active" : "tab";

  public static string BadgeClass(string? prefix, string label)
  {
    ArgumentNullException.ThrowIfNull(label);
    string css = label.Length == 0 ? "store-badge" : "store-badge on";
    return string.IsNullOrEmpty(prefix) ? css : prefix + " " + css;
  }

  public static string RowTime(DateTime startTimeUtc) =>
    startTimeUtc.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);

  public static string Duration(double milliseconds) =>
    milliseconds.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
}
