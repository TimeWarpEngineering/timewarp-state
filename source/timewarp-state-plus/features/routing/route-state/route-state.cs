#region Purpose
// State holding the stack of visited routes (URL and page title) for back navigation and breadcrumbs.
#endregion

#region Design
// A detached JSON snapshot has no browser address. Treat its top as current.
// Sealed partial, split by action set. Implements ICloneable to copy the stack directly, because the former AnyClone
// path threw on the mutating stack. Routes is public so it serializes for DevTools.
// The DI constructor takes RouteStackLocationReconciler, so the first resolution subscribes to committed navigations.
// Clones share the existing reconciler. JSON uses the parameterless constructor.

// The collection of RouteInfo that have been navigated to
// Is public so will be serialized and visible in DevTools and maybe UX wants to display the stack.
// Copy the route stack directly instead of the reflection deep clone. The stack is mutated on navigation;
// the former AnyClone path threw CloneException (ILCacheKey / concurrent update) and crashed the Blazor circuit.
#endregion

namespace TimeWarp.Features.Routing;

public sealed partial class RouteState : State<RouteState>, ICloneable
{
  private readonly Stack<RouteInfo> RouteStack = new();
  private readonly RouteStackLocationReconciler? RouteStackLocationReconciler;

  public RouteState
  (
    ISender<ClientPipeline> sender,
    RouteStackLocationReconciler routeStackLocationReconciler
  ) : base(sender)
  {
    ArgumentNullException.ThrowIfNull(routeStackLocationReconciler);
    RouteStackLocationReconciler = routeStackLocationReconciler;
  }

  [JsonConstructor]
  private RouteState() {}

  private bool IsRouteStackEmpty => RouteStack.Count == 0;
  internal int FirstBackIndex =>
    RouteStackLocationReconciler is null ||
    (RouteStack.TryPeek(out RouteInfo? topRouteInfo) && topRouteInfo.Url == RouteStackLocationReconciler.CurrentUri)
      ? 1 : 0;
  public bool CanGoBack => RouteStack.Count > FirstBackIndex;

  internal int StepsBack(int indexFromTop) => indexFromTop + 1 - FirstBackIndex;

  public IEnumerable<RouteInfo> Routes => RouteStack;

  public override void Initialize()
  {
    RouteStack.Clear();
  }

  public object Clone()
  {
    RouteState routeState = RouteStackLocationReconciler is null ? new RouteState() : new RouteState(Sender, RouteStackLocationReconciler);
    foreach (RouteInfo routeInfo in RouteStack.Reverse())
    {
      routeState.RouteStack.Push(routeInfo);
    }

    return routeState;
  }

  public class RouteInfo
  {
    public string Url { get; }
    public string PageTitle { get; }

    public RouteInfo(string url, string pageTitle)
    {
      Url = url;
      PageTitle = pageTitle;
    }

    public override string ToString() => PageTitle;
  }
}
