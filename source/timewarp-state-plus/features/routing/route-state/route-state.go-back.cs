#region Purpose
// GoBack action set: navigates to the entry `amount` steps behind the current address without changing the stack.
#endregion

#region Design
// Until the new page records its title, the top entry is already one step back.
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
        if (action.Amount <= 0 || RouteState.IsRouteStackEmpty) return default;

        RouteInfo[] routes = RouteState.RouteStack.ToArray();
        int firstStep = routes[0].Url == NavigationManager.Uri ? 1 : 0;
        int index = Math.Min(firstStep + (action.Amount - 1), routes.Length - 1);
        if (index < firstStep) return default;

        NavigationManager.NavigateTo(routes[index].Url);
        return default;
      }
    }
  }
}
