#region Purpose
// PushRouteInfo uses a live token after reset and truncates to an existing URL instead of pushing a duplicate.
#endregion

#region Design
// The reset test uses the real store and generated dispatch with a fake sender. Register only the test
// assembly with the store so AddTimeWarpStateRouting supplies RouteState.
// Stack tests call the PushRouteInfo handler directly with a fake store, a NavigationManager whose Uri can be set,
// and an IJSRuntime that answers "import" with a module exporting getDocumentRoute.

// BL0016: this class is a test double for the JS runtime; its own calls are not real interop to guard.
#endregion

// ReSharper disable UnusedType.Global
namespace PushRouteInfo_;

public class PushRouteInfo_Should
{
  private const string UrlA = "http://localhost/a";
  private const string UrlB = "http://localhost/b";
  private const string UrlC = "http://localhost/c";

  internal sealed class MutableNavigationManager : NavigationManager
  {
    public MutableNavigationManager() => Initialize("http://localhost/", "http://localhost/");

    public void SetUri(string uri) => Uri = uri;

    public void RaiseLocationChanged() => NotifyLocationChanged(false);

    protected override void NavigateToCore(string uri, bool forceLoad) => Uri = uri;
  }

#pragma warning disable BL0016
  internal sealed class TitleJsRuntime(NavigationManager navigationManager) : IJSRuntime
  {
    public string Title { get; set; } = "";

    public string? BrowserUrl { get; set; }
    public Task ReadDelay { get; set; } = Task.CompletedTask;
    public Action? OnRead { get; set; }

    public bool ThrowOnImport { get; set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      if (ThrowOnImport)
      {
        throw new JSDisconnectedException("The circuit disconnected.");
      }

      if (identifier != "import")
      {
        throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
      }

      return new ValueTask<TValue>((TValue)(object)new TitleModule(new RouteState.RouteInfo(BrowserUrl ?? navigationManager.Uri, Title), OnRead, ReadDelay));
    }

    private sealed class TitleModule(RouteState.RouteInfo routeInfo, Action? onRead, Task readDelay) : IJSObjectReference
    {
      public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

      public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
      {
        if (identifier != "getDocumentRoute")
        {
          throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
        }

        onRead?.Invoke();
        await readDelay;
        return (TValue)(object)routeInfo;
      }

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
  }
#pragma warning restore BL0016

  private static
  (
    RouteState.PushRouteInfoActionSet.Handler Handler,
    MutableNavigationManager Nav,
    TitleJsRuntime JsRuntime,
    RouteState RouteState
  )
    CreateHandler()
  {
    ISender<ClientPipeline> sender = A.Fake<ISender<ClientPipeline>>();
    MutableNavigationManager mutableNavigationManager = new();
    RouteState routeState = new(sender, new RouteStackLocationReconciler
    (
      mutableNavigationManager, sender, NullLogger<RouteStackLocationReconciler>.Instance
    ));

    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);

    TitleJsRuntime titleJsRuntime = new(mutableNavigationManager);
    RouteState.PushRouteInfoActionSet.Handler handler = new(mutableNavigationManager, titleJsRuntime, store);
    return (handler, mutableNavigationManager, titleJsRuntime, routeState);
  }

  private static async Task PushAsync
  (
    RouteState.PushRouteInfoActionSet.Handler handler,
    MutableNavigationManager mutableNavigationManager,
    TitleJsRuntime titleJsRuntime,
    string url,
    string title
  )
  {
    mutableNavigationManager.SetUri(url);
    titleJsRuntime.Title = title;
    await handler.Handle(new RouteState.PushRouteInfoActionSet.Action(), CancellationToken.None);
  }

  public async Task Discard_A_Read_That_Would_Truncate_Newer_Routes()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlB, "B");

    titleJsRuntime.OnRead = () => mutableNavigationManager.SetUri(UrlB);
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "Stale");
    routeState.Routes.Select(routeInfo => routeInfo.PageTitle).ShouldBe(["B", "A"]);

    titleJsRuntime.OnRead = null;
    titleJsRuntime.BrowserUrl = UrlC;
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "Wrong page");
    routeState.Routes.Select(routeInfo => routeInfo.PageTitle).ShouldBe(["B", "A"]);
  }

  public async Task Send_A_Live_Token_When_Reset_Precedes_The_First_Routing_Action()
  {
    ISender<ClientPipeline> sender = A.Fake<ISender<ClientPipeline>>();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(sender);
    serviceCollection.AddSingleton(A.Fake<IPublisher<ClientPipeline>>());
    serviceCollection.AddSingleton<NavigationManager>(new MutableNavigationManager());
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(PushRouteInfo_Should).Assembly]);
    serviceCollection.AddTimeWarpStateRouting();

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    RouteState originalRouteState = store.GetState<RouteState>();

    store.Reset();
    RouteState replacementRouteState = store.GetState<RouteState>();
    await replacementRouteState.PushRouteInfo();

    A.CallTo(() => sender.Send
    (
      A<RouteState.PushRouteInfoActionSet.Action>._,
      A<CancellationToken>.That.Matches(cancellationToken => cancellationToken.CanBeCanceled && !cancellationToken.IsCancellationRequested)
    )).MustHaveHappenedOnceExactly();
    replacementRouteState.ShouldNotBeSameAs(originalRouteState);
  }

  public async Task Truncate_To_Oldest_When_Revisiting_A_After_A_B_C()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();

    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlB, "B");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlC, "C");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A revisited");

    routeState.Routes.Select(routeInfo => routeInfo.Url).ShouldBe([UrlA]);
    routeState.Routes.Single().PageTitle.ShouldBe("A revisited");
  }

  public async Task Truncate_To_B_When_Revisiting_B_After_A_B_C_Without_GoBack()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();

    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlB, "B");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlC, "C");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlB, "B via browser Back");

    routeState.Routes.Select(routeInfo => routeInfo.Url).ShouldBe([UrlB, UrlA]);
    routeState.Routes.Select(routeInfo => routeInfo.PageTitle).ShouldBe(["B via browser Back", "A"]);
  }

  public async Task Update_Title_In_Place_When_Pushing_The_Same_Url_Twice()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();

    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "First");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "Updated");

    routeState.Routes.Count().ShouldBe(1);
    routeState.Routes.Single().Url.ShouldBe(UrlA);
    routeState.Routes.Single().PageTitle.ShouldBe("Updated");
  }

  public async Task Still_Push_When_The_Url_Is_New()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();

    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlB, "B");
    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlC, "C");

    routeState.Routes.Select(routeInfo => routeInfo.Url).ShouldBe([UrlC, UrlB, UrlA]);
  }

  public async Task Push_With_An_Empty_Title_When_JavaScript_Disconnects()
  {
    (RouteState.PushRouteInfoActionSet.Handler handler, MutableNavigationManager mutableNavigationManager, TitleJsRuntime titleJsRuntime, RouteState routeState) =
      CreateHandler();
    titleJsRuntime.ThrowOnImport = true;

    await PushAsync(handler, mutableNavigationManager, titleJsRuntime, UrlA, "A");

    routeState.Routes.Single().Url.ShouldBe(UrlA);
    routeState.Routes.Single().PageTitle.ShouldBe(string.Empty);
  }
}
