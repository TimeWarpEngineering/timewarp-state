#region Purpose
// Checks RouteState's ICloneable.Clone: new instance and Guid, same Sender, same route URLs.
#endregion

#region Design
// Seed through the same navigation actions as the commit tests.
#endregion

namespace GoBackNavigationCommit_;

public partial class GoBackNavigationCommit_Should
{
  public async Task Clone()
  {
    World world = CreateWorld(UrlA);
    await PushAsync(world, UrlA, "A");
    await PushAsync(world, UrlB, "B");
    RouteState originalRouteState = world.RouteState;
    RouteState clonedRouteState = (RouteState)originalRouteState.Clone();

    clonedRouteState.ShouldNotBeSameAs(originalRouteState);
    clonedRouteState.Sender.ShouldBe(originalRouteState.Sender);
    clonedRouteState.Guid.ShouldNotBe(originalRouteState.Guid);
    Urls(clonedRouteState).ShouldBe([UrlB, UrlA]);
    Titles(clonedRouteState).ShouldBe(["B", "A"]);
  }
}
