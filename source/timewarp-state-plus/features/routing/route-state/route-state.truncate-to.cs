#region Purpose
// Drop entries above a URL that is already stored, and report when that URL is absent.
#endregion

#region Design
// Stack.ToArray is top-first, and the first match is the nearest copy of that URL.
// PushRouteInfo and ReconcileRouteStack both call this. False means the URL is not on the stack, and only
// PushRouteInfo pushes in that case. An empty incoming title keeps a non-empty title already stored for that URL.
// Either order therefore leaves the same stack: a new URL is recorded only by PushRouteInfo, and a URL already
// stored is truncated to that entry.
#endregion

namespace TimeWarp.Features.Routing;

public partial class RouteState
{
  private bool TruncateTo(string url, string title)
  {
    ArgumentNullException.ThrowIfNull(url);
    string incomingTitle = string.IsNullOrEmpty(title) ? string.Empty : title;

    RouteInfo[] routes = RouteStack.ToArray();
    int matchIndex = Array.FindIndex(routes, routeInfo => routeInfo.Url == url);
    if (matchIndex < 0)
    {
      return false;
    }

    if (incomingTitle.Length == 0 && !string.IsNullOrEmpty(routes[matchIndex].PageTitle))
    {
      incomingTitle = routes[matchIndex].PageTitle;
    }

    for (int index = 0; index <= matchIndex; index++)
    {
      RouteStack.Pop();
    }

    RouteStack.Push(new RouteInfo(url, incomingTitle));
    return true;
  }
}
