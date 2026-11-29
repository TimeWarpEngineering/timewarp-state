#region Purpose
// ReconcileRouteStack action set: truncates the stack to the URL a committed navigation reported.
#endregion

#region Design
// The title is empty. TruncateTo keeps a non-empty title already stored for that URL and returns false when the
// URL is not on the stack. This action does not push, so a query-string change, a fragment link, or a page without
// TwPageTitle leaves the stack alone until PushRouteInfo records a title. LocationChanged is the signal that
// navigation committed; this action does not navigate and does not remember a pop count.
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
        _ = RouteState.TruncateTo(action.Url, string.Empty);
        return default;
      }
    }
  }
}
