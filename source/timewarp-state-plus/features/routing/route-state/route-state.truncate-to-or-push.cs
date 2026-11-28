#region Purpose
// Shared stack update: drop entries above a URL that is already stored, or push a URL that is not.
#endregion

#region Design
// Stack.ToArray is top-first, and the first match is the nearest copy of that URL. PushRouteInfo and
// RouteStackLocationReconciler both call this, so either order leaves the same stack. An empty incoming title
// keeps a non-empty title already stored for that URL. A URL that is not on the stack is pushed as given.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  private void TruncateToOrPush(string url, string title)
  {
    ArgumentNullException.ThrowIfNull(url);
    string incomingTitle = string.IsNullOrEmpty(title) ? string.Empty : title;

    RouteInfo[] routes = RouteStack.ToArray();
    int matchIndex = Array.FindIndex(routes, routeInfo => routeInfo.Url == url);
    if (matchIndex >= 0)
    {
      if (incomingTitle.Length == 0 && !string.IsNullOrEmpty(routes[matchIndex].PageTitle))
      {
        incomingTitle = routes[matchIndex].PageTitle;
      }

      for (int index = 0; index <= matchIndex; index++)
      {
        RouteStack.Pop();
      }
    }

    RouteStack.Push(new RouteInfo(url, incomingTitle));
  }
}
