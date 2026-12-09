#region Purpose
// Short, colour-stable store label for an action-log row.
#endregion

#region Design
// pre and live come from timewarp.state.render. Without that tag the label is the first
// four characters of the store id. Hue is a stable hash of the full id so two stores
// that share a label usually look different; with eight buckets two stores share a colour about one
// time in eight. Eight hues match the stylesheet data-hue rules and the --twe-store-hue-* tokens.
// Matches is a prefix match on the id, the badge word, and the runtime word (wasm or srv).
// A substring match over a Guid hits nearly every row for any hex character or short word, so the
// filter would barely narrow the log. Runtime text is separate from the store badge so interactive
// server and interactive WebAssembly rows are not both only "live".
// Label and Description both switch on KindOf, so the badge word and its explanation cannot drift.
// Tooltip is Description plus the store id when the badge has text. The log row and the Store picker
// both call Tooltip. An empty label (no id and no known render) uses UntaggedDescription, not the
// prefix sentence. DescriptionElementId names one shared element per explanation. The row button
// points at it, so the store id stays in the tooltip and out of the accessible name.

// Number of id characters shown when the render kind is unknown.
// Explanation when the badge is an id prefix because the render kind is unknown.
// Explanation when the row has no store id and no known render kind.
// Badge text. Empty when storeId and render are empty.
// Tooltip text. UntaggedDescription when Label is empty.
// Otherwise Description and, when present, the full store id.
// Short runtime label. Empty when runtime is empty or unknown.
// True when the store id, the store badge, or the runtime label starts with filter, ignoring case.
// Store Guid text.
// Render tag.
// Filter text. Empty matches every row.
// Runtime tag. Empty skips the runtime label.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public static class StoreBadge
{
  public const int PrefixLength = 4;

  public const int HueCount = 8;

  public const string PrerenderLabel = "pre";

  public const string InteractiveLabel = "live";

  public const string PrerenderDescription =
    "Prerender: a short-lived server store created while rendering a page's HTML; discarded after the request.";

  public const string InteractiveDescription = "Live: an interactive store.";

  public const string PrefixDescription = "Store id prefix: render kind unknown.";

  public const string UntaggedDescription = "Untagged: no store id.";

  public const string PrerenderDescriptionId = "store-badge-pre";

  public const string InteractiveDescriptionId = "store-badge-live";

  public const string PrefixDescriptionId = "store-badge-prefix";

  public const string UntaggedDescriptionId = "store-badge-untagged";

  public const string WasmLabel = "wasm";

  public const string ServerLabel = "srv";

  public static string Label(string storeId, string render)
  {
    BadgeKind badgeKind = KindOf(render);
    if (badgeKind == BadgeKind.Prerender)
    {
      return PrerenderLabel;
    }

    if (badgeKind == BadgeKind.Interactive)
    {
      return InteractiveLabel;
    }

    if (storeId.Length == 0)
    {
      return "";
    }

    int length = Math.Min(PrefixLength, storeId.Length);
    return storeId[..length];
  }

  public static string Description(string render)
  {
    BadgeKind badgeKind = KindOf(render);
    if (badgeKind == BadgeKind.Prerender)
    {
      return PrerenderDescription;
    }

    if (badgeKind == BadgeKind.Interactive)
    {
      return InteractiveDescription;
    }

    return PrefixDescription;
  }

  public static string Tooltip(string storeId, string render)
  {
    if (Label(storeId, render).Length == 0)
    {
      return UntaggedDescription;
    }

    string description = Description(render);
    if (storeId.Length == 0)
    {
      return description;
    }

    return description + "\n" + storeId;
  }

  public static string DescriptionElementId(string storeId, string render)
  {
    if (Label(storeId, render).Length == 0)
    {
      return UntaggedDescriptionId;
    }

    BadgeKind badgeKind = KindOf(render);
    if (badgeKind == BadgeKind.Prerender)
    {
      return PrerenderDescriptionId;
    }

    if (badgeKind == BadgeKind.Interactive)
    {
      return InteractiveDescriptionId;
    }

    return PrefixDescriptionId;
  }

  public static string RuntimeLabel(string runtime)
  {
    if (string.Equals(runtime, InspectorCapture.WasmRuntime, StringComparison.OrdinalIgnoreCase))
    {
      return WasmLabel;
    }

    if (string.Equals(runtime, InspectorCapture.ServerRuntime, StringComparison.OrdinalIgnoreCase))
    {
      return ServerLabel;
    }

    return "";
  }

  public static int Hue(string storeId)
  {
    if (storeId.Length == 0)
    {
      return 0;
    }

    unchecked
    {
      int hash = 17;
      foreach (char character in storeId)
      {
        hash = (hash * 31) + character;
      }

      return (hash & 0x7FFFFFFF) % HueCount;
    }
  }

  public static bool Matches(string storeId, string render, string filter, string runtime = "")
  {
    if (filter.Length == 0)
    {
      return true;
    }

    if (storeId.StartsWith(filter, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    string label = Label(storeId, render);
    if (label.Length > 0 && label.StartsWith(filter, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    string runtimeLabel = RuntimeLabel(runtime);
    return runtimeLabel.Length > 0 && runtimeLabel.StartsWith(filter, StringComparison.OrdinalIgnoreCase);
  }

  private static BadgeKind KindOf(string render)
  {
    if (string.Equals(render, InspectorCapture.PrerenderRender, StringComparison.OrdinalIgnoreCase))
    {
      return BadgeKind.Prerender;
    }

    if (string.Equals(render, InspectorCapture.InteractiveRender, StringComparison.OrdinalIgnoreCase))
    {
      return BadgeKind.Interactive;
    }

    return BadgeKind.Unknown;
  }

  private enum BadgeKind
  {
    Prerender,
    Interactive,
    Unknown
  }
}
