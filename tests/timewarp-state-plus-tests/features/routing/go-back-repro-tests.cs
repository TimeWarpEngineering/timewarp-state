#region Purpose
// Regression tests for RouteState.GoBack's off-by-one: going back the full stack depth must not throw.
#endregion

#region Design
// Seeds RouteState through Initialize and calls the GoBack handler directly with a fake store and a recording
// NavigationManager. The file header calls it a temporary repro; its comments admit seed order is uncertain, so only
// counts and whether navigation happened are asserted.

// Temporary repro test for code-review finding 3 (GoBack off-by-one).
// RouteState.Initialize(Stack) re-pushes in enumeration order (top-first),
// which reverses the stack — so push bottom-to-top here to end up bottom-to-top after the copy...
// To be safe, push in reverse so the LAST element of stackBottomToTop ends up on top.
// seed enumerates top-first; Initialize pushes in that order, so the original bottom ends up on top.
// For this repro only the COUNT matters for the crash, order only matters for the navigation-target assertion.
// Stack depth 1 (only the current page, no history): GoBack is a no-op, not a crash.
// Sanity check that the normal case works: depth 2, go back 1.
#endregion

// ReSharper disable UnusedType.Global
namespace GoBackRepro_;

public class GoBack_Should
{
  private sealed class RecordingNavigationManager : NavigationManager
  {
    public readonly List<string> Navigations = [];
    public RecordingNavigationManager() => Initialize("http://localhost/", "http://localhost/current");
    protected override void NavigateToCore(string uri, bool forceLoad) => Navigations.Add(uri);
  }

  private static (RouteState.GoBackActionSet.Handler Handler, RecordingNavigationManager Nav, RouteState RouteState)
    CreateHandler(params RouteState.RouteInfo[] stackBottomToTop)
  {
    ISender<ClientPipeline> sender = A.Fake<ISender<ClientPipeline>>();
    var routeState = new RouteState(sender);

    Stack<RouteState.RouteInfo> seed = new();
    foreach (RouteState.RouteInfo routeInfo in stackBottomToTop)
    {
      seed.Push(routeInfo);
    }

    routeState.Initialize(seed);

    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);

    var recordingNavigationManager = new RecordingNavigationManager();
    var handler = new RouteState.GoBackActionSet.Handler(store, recordingNavigationManager);
    return (handler, recordingNavigationManager, routeState);
  }

  public async Task Not_Throw_When_Amount_Equals_Stack_Depth_1()
  {
    (RouteState.GoBackActionSet.Handler handler, RecordingNavigationManager recordingNavigationManager, _) =
      CreateHandler(new RouteState.RouteInfo("url1", "Title1"));

    await handler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    recordingNavigationManager.Navigations.ShouldBeEmpty();
  }

  public async Task Not_Throw_When_Amount_Equals_Stack_Depth_2()
  {
    (RouteState.GoBackActionSet.Handler handler, RecordingNavigationManager recordingNavigationManager, _) =
      CreateHandler(new RouteState.RouteInfo("url1", "Title1"), new RouteState.RouteInfo("url2", "Title2"));

    await handler.Handle(new RouteState.GoBackActionSet.Action(amount: 2), CancellationToken.None);

    recordingNavigationManager.Navigations.ShouldNotBeEmpty();
  }

  public async Task Navigate_Back_One_When_Stack_Has_Two()
  {
    (RouteState.GoBackActionSet.Handler handler, RecordingNavigationManager recordingNavigationManager, _) =
      CreateHandler(new RouteState.RouteInfo("url1", "Title1"), new RouteState.RouteInfo("url2", "Title2"));

    await handler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    recordingNavigationManager.Navigations.Count.ShouldBe(1);
  }
}
