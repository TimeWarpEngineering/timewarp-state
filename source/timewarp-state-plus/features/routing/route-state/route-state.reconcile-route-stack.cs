#region Purpose
// ReconcileRouteStack action set: truncates the stack to the URL a committed navigation reported.
#endregion

#region Design
// The title is empty. TruncateToOrPush keeps a non-empty title already stored for that URL, so this action and
// PushRouteInfo can run in either order. LocationChanged is the signal that navigation committed; this action
// does not navigate and does not remember a pop count.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  public static class ReconcileRouteStackActionSet
  {
    public sealed class Action : IAction
    {
      public string Url { get; }

      public Action(string url)
      {
        ArgumentNullException.ThrowIfNull(url);
        Url = url;
      }
    }

    public sealed class Handler : StateActionHandler<Action>
    {
      public Handler(IStore store) : base(store) {}

      private RouteState RouteState => Store.GetState<RouteState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RouteState.TruncateToOrPush(action.Url, string.Empty);
        return default;
      }
    }
  }
}
