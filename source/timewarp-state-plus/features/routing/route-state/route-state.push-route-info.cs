#region Purpose
// Record the current URI on RouteState, truncating back to it when that URI is already in the stack.
#endregion

#region Design
// Same-URL-on-top updates the title in place (page re-render). An older matching URL pops everything
// above it so sidebar revisits and browser Back shrink the breadcrumb instead of duplicating.
// No stack-depth cap: truncate-on-revisit is the unbounded-duplicate fix; unique-URL growth is a real
// trail (TwBreadcrumb.MaxLinks already limits display). Dropping oldest would hide Home. Revisit if
// a consumer reports unique-URL blowup.
// TwPageTitle passes its snapshot to avoid a second read. Direct callers read it here.
// Reject mismatches both across the interop await and on dispatch. Interop failures still
// record the original address with an empty title if navigation has not moved on.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  public static class PushRouteInfoActionSet
  {
    public sealed class Action : IAction
    {
      internal RouteInfo? SnapshotRouteInfo { get; init; }
    }

    public sealed class Handler : StateActionHandler<Action>
    {
      private readonly NavigationManager NavigationManager;
      private readonly IJSRuntime JsRuntime;
      public Handler(NavigationManager navigationManager, IJSRuntime jsRuntime, IStore store) : base(store)
      {
        NavigationManager = navigationManager;
        JsRuntime = jsRuntime;
      }
      private RouteState RouteState => Store.GetState<RouteState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RouteInfo? routeInfo = action.SnapshotRouteInfo ?? await ReadRouteAsync(NavigationManager, JsRuntime, cancellationToken);
        if (routeInfo is null || routeInfo.Url != NavigationManager.Uri) return;

        if (!RouteState.TruncateTo(routeInfo.Url, routeInfo.PageTitle))
        {
          RouteState.RouteStack.Push(routeInfo);
        }
      }
    }

    internal static async Task<RouteInfo?> ReadRouteAsync
    (
      NavigationManager navigationManager,
      IJSRuntime jsRuntime,
      CancellationToken cancellationToken
    )
    {
      string url = navigationManager.Uri;
      const string modulePath = "./_content/TimeWarp.State.Plus/js/document-title.js";
      try
      {
        await using IJSObjectReference jsObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
        (
          "import",
          cancellationToken,
          modulePath
        );
        RouteInfo routeInfo = await jsObjectReference.InvokeAsync<RouteInfo>("getDocumentRoute", cancellationToken);
        return routeInfo.Url == url ? routeInfo : null;
      }
      catch (Exception exception) when (exception is JSDisconnectedException or JSException or InvalidOperationException)
      {
        return new RouteInfo(url, string.Empty);
      }
    }
  }
}
