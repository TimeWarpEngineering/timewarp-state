#region Purpose
// RouteState.ChangeRoute navigates only when the absolute URI differs from the current one.
#endregion

#region Design
// A NavigationManager records NavigateToCore. The handler is called directly. No browser.
#endregion

namespace ChangeRoute_;

public class ChangeRoute_Should
{
  public async Task Navigate_When_The_Route_Differs()
  {
    RecordingNavigationManager recordingNavigationManager = new("http://localhost/current");
    RouteState.ChangeRouteActionSet.Handler handler = Create(recordingNavigationManager);

    await handler.Handle(new RouteState.ChangeRouteActionSet.Action("/next"), CancellationToken.None);

    recordingNavigationManager.Navigated.ShouldBe(["http://localhost/next"]);
  }

  public async Task Skip_Navigation_When_The_Route_Is_Already_Current()
  {
    RecordingNavigationManager recordingNavigationManager = new("http://localhost/current");
    RouteState.ChangeRouteActionSet.Handler handler = Create(recordingNavigationManager);

    await handler.Handle(new RouteState.ChangeRouteActionSet.Action("/current"), CancellationToken.None);

    recordingNavigationManager.Navigated.ShouldBeEmpty();
  }

  private static RouteState.ChangeRouteActionSet.Handler Create(RecordingNavigationManager recordingNavigationManager)
  {
    IStore store = A.Fake<IStore>();
    return new RouteState.ChangeRouteActionSet.Handler
    (
      store,
      recordingNavigationManager,
      NullLogger<RouteState.ChangeRouteActionSet.Handler>.Instance
    );
  }

  private sealed class RecordingNavigationManager : NavigationManager
  {
    public List<string> Navigated { get; } = [];

    public RecordingNavigationManager(string uri) => Initialize("http://localhost/", uri);

    protected override void NavigateToCore(string uri, bool forceLoad) => Navigated.Add(uri);
  }
}
