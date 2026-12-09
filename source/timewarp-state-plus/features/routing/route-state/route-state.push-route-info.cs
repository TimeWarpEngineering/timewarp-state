#region Purpose
// Record the current URI on RouteState, truncating back to it when that URI is already in the stack.
#endregion

#region Design
// Same-URL-on-top updates the title in place (page re-render). An older matching URL pops everything
// above it so sidebar revisits and browser Back shrink the breadcrumb instead of duplicating.
// No stack-depth cap: truncate-on-revisit is the unbounded-duplicate fix; unique-URL growth is a real
// trail (TwBreadcrumb.MaxLinks already limits display). Dropping oldest would hide Home. Revisit if
// a consumer reports unique-URL blowup.
// The page title comes from the document-title.js module export. eval is not used.
// A disconnected circuit or a host without the script records an empty title and still pushes the URL.
// TruncateTo is shared with LocationChanged reconciliation. Reconciliation does not push. An empty title does
// not replace a stored one. A URL that is not on the stack is pushed here, so either order matches.
// Route updates are not serialized by a store semaphore. The transaction clone is the concurrency story.
// ReadDocumentTitleAsync catches InvalidOperationException for prerender and for tests that have no
// JavaScript runtime, and returns an empty title.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  public static class PushRouteInfoActionSet
  {
    public sealed class Action : IAction;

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
        string currentUri = NavigationManager.Uri;
        string title = await ReadDocumentTitleAsync(cancellationToken);
        string storedTitle = string.IsNullOrEmpty(title) ? string.Empty : title;
        if (!RouteState.TruncateTo(currentUri, storedTitle))
        {
          RouteState.RouteStack.Push(new RouteInfo(currentUri, storedTitle));
        }
      }

      private async Task<string> ReadDocumentTitleAsync(CancellationToken cancellationToken)
      {
        const string modulePath = "./_content/TimeWarp.State.Plus/js/document-title.js";
        try
        {
          await using IJSObjectReference jsObjectReference = await JsRuntime.InvokeAsync<IJSObjectReference>
          (
            "import",
            cancellationToken,
            modulePath
          );
          return await jsObjectReference.InvokeAsync<string>("getDocumentTitle", cancellationToken);
        }
        catch (JSDisconnectedException)
        {
          return string.Empty;
        }
        catch (JSException)
        {
          return string.Empty;
        }
        catch (InvalidOperationException)
        {
          return string.Empty;
        }
      }

    }
  }
}
