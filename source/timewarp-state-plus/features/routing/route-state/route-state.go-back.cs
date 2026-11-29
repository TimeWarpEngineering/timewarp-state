#region Purpose
// GoBack action set: navigates to the entry `amount` steps below the top without changing the stack.
#endregion

#region Design
// The destination is the entry at that depth, clamped to Count - 1 so the root page stays (matches CanGoBack).
// The stack is not popped here. NavigateTo can return while a location-changing handler is still running, and
// PreventNavigation does not fail the action, so a pop here would commit a stack that no longer matches the page
// when the user stays. RouteStackLocationReconciler truncates to the committed URL when that URL is already on
// the stack. A URL that is not on the stack is left for PushRouteInfo.
// A prevented navigation does not raise LocationChanged, so the stack stays as it was. This handler does not throw.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  public static class GoBackActionSet
  {
    public sealed class Action : IAction
    {
      public int Amount { get; }

      public Action(int amount = 1)
      {
        Amount = amount;
      }
    }

    public sealed class Handler : StateActionHandler<Action>
    {
      private readonly NavigationManager NavigationManager;

      public Handler
      (
        IStore store,
        NavigationManager navigationManager
      ) : base(store)
      {
        NavigationManager = navigationManager;
      }

      private RouteState RouteState => Store.GetState<RouteState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (RouteState.IsRouteStackEmpty || action.Amount == 0) return default;

        // The current page occupies the top. The destination must remain, so clamp to Count - 1 (CanGoBack is Count > 1).
        int amountToGoBack = Math.Min(action.Amount, RouteState.RouteStack.Count - 1);
        if (amountToGoBack <= 0) return default;

        // ToArray is top-first. Index amountToGoBack is the entry that would be on top after that many pops.
        RouteInfo[] routes = RouteState.RouteStack.ToArray();
        RouteInfo target = routes[amountToGoBack];
        NavigationManager.NavigateTo(target.Url);
        return default;
      }
    }
  }
}
