#region Purpose
// Picks which store the State panel folds: the pinned store, or the default store.
#endregion

#region Design
// The default is the newest store whose render tag is not prerender. A prerender store is thrown
// away with its request, and enhanced navigation can prerender a new page into a fresh store while
// the existing circuit keeps running without a new init. Following the newest store would then
// swap the live fold for a discarded one. When every store is prerender, the newest store wins.
// A store with no render tag counts as live, because the host could not tell.
// A null pin follows the default. An empty pin is the untagged bucket, a real store choice.
// A pin on a store that is no longer listed (trimmed or cleared) falls back to the default.
// PickerHelp is FollowLiveHelp with a lead-in, so the select tooltip and the visible hint
// cannot describe Follow live differently.

// Default and effective store for the State panel.
// What Follow live does: the newest non-prerender store, switching when a newer one appears.
// Newest store whose render is not prerender; the newest store when all are prerender;
// null when stores is empty.
// Stores newest first, as returned by InspectorLog.ListStores.
// Store id the State panel folds: pinnedStoreId when it is listed, otherwise the default.
// Empty when there are no stores.
// Stores newest first.
// Pinned store id. Null follows the default; empty is the untagged bucket.
// True when storeId is non-null and names a store in stores.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public static class StoreSelection
{
  public const string FollowLiveHelp =
    "Follow live follows the newest non-prerender store and switches when a newer one appears.";

  public const string PickerHelp = "Choose a store to pin. " + FollowLiveHelp;

  public static StoreSummary? Default(IReadOnlyList<StoreSummary> stores)
  {
    ArgumentNullException.ThrowIfNull(stores);
    foreach (StoreSummary storeSummary in stores)
    {
      if (!string.Equals(storeSummary.Render, InspectorCapture.PrerenderRender, StringComparison.OrdinalIgnoreCase))
      {
        return storeSummary;
      }
    }

    return stores.Count == 0 ? null : stores[0];
  }

  public static string Effective(IReadOnlyList<StoreSummary> stores, string? pinnedStoreId)
  {
    ArgumentNullException.ThrowIfNull(stores);
    if (IsListed(stores, pinnedStoreId))
    {
      return pinnedStoreId!;
    }

    return Default(stores)?.StoreId ?? "";
  }

  public static bool IsListed(IReadOnlyList<StoreSummary> stores, string? storeId)
  {
    ArgumentNullException.ThrowIfNull(stores);
    if (storeId is null)
    {
      return false;
    }

    foreach (StoreSummary storeSummary in stores)
    {
      if (string.Equals(storeSummary.StoreId, storeId, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  public static string RenderOf(IReadOnlyList<StoreSummary> stores, string storeId)
  {
    ArgumentNullException.ThrowIfNull(stores);
    foreach (StoreSummary storeSummary in stores)
    {
      if (string.Equals(storeSummary.StoreId, storeId, StringComparison.Ordinal))
      {
        return storeSummary.Render;
      }
    }

    return "";
  }
}
