#region Purpose
// GoBack and ChangeRoute leave the route stack alone until navigation commits.
#endregion

#region Design
// A NavigationManager double runs NotifyLocationChangingAsync inside NavigateTo. PreventNavigation skips the URI
// update and LocationChanged. The reconciler is constructed before Handle, so a synchronous LocationChanged still
// truncates through TruncateTo. A committed URL that is not on the stack leaves the stack unchanged until
// PushRouteInfo pushes it. A faulted synchronous Send is logged and does not escape the handler. The DI test
// resolves RouteState, which is what subscribes in a host, and disposes the scope to drop the subscription.
#endregion

// ReSharper disable UnusedType.Global
namespace GoBackNavigationCommit_;

public partial class GoBackNavigationCommit_Should
{
  private const string UrlA = "http://localhost/a";
  private const string UrlB = "http://localhost/b";
  private const string UrlC = "http://localhost/c";
  private const string UrlD = "http://localhost/d";

  public async Task Stay_Leaves_The_Uri_And_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] urlsBefore = Urls(world.RouteState);
    string[] titlesBefore = Titles(world.RouteState);
    string[] during = [];

    using IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      during = Urls(world.RouteState);
      context.PreventNavigation();
      return ValueTask.CompletedTask;
    });

    await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.Navigation.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe(urlsBefore);
    Titles(world.RouteState).ShouldBe(titlesBefore);
    world.Sender.Sends.ShouldBe(0);
  }

  public async Task Leave_Truncates_To_The_Target_And_PushRouteInfo_Sets_The_Title()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      during = Urls(world.RouteState);
      return ValueTask.CompletedTask;
    });

    await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    await PushAsync(world, UrlB, "B rendered");

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.Navigation.Uri.ShouldBe(UrlB);
    Urls(world.RouteState).ShouldBe([UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["B rendered", "A"]);
  }

  public async Task PushRouteInfo_And_LocationChanged_Agree_In_Either_Order()
  {
    (string[] Urls, string[] Titles) locationFirst = await RunOrderAsync(locationChangedFirst: true);
    (string[] Urls, string[] Titles) pushFirst = await RunOrderAsync(locationChangedFirst: false);

    locationFirst.Urls.ShouldBe(pushFirst.Urls);
    locationFirst.Titles.ShouldBe(pushFirst.Titles);
    locationFirst.Urls.ShouldBe([UrlB, UrlA]);
    locationFirst.Titles.ShouldBe(["B rendered", "A"]);
  }

  public async Task GoBack_After_A_Prevented_GoBack_Does_Not_Apply_A_Stale_Pop()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    using (IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      context.PreventNavigation();
      return ValueTask.CompletedTask;
    }))
    {
      await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    }

    world.Navigation.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);

    await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    world.Navigation.Uri.ShouldBe(UrlB);
    Urls(world.RouteState).ShouldBe([UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["B", "A"]);
  }

  public async Task ChangeRoute_After_A_Prevented_GoBack_Leaves_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    using (IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      context.PreventNavigation();
      return ValueTask.CompletedTask;
    }))
    {
      await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    }

    await world.ChangeRoute.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    world.Navigation.Uri.ShouldBe(UrlD);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
  }

  public void LocationChanged_Keeps_A_Stored_Title_When_No_New_Title_Is_Available()
  {
    World world = CreateWorld(UrlB);
    Seed(world.RouteState, Info(UrlA, "Kept"), Info(UrlB, "Current"));

    world.Navigation.SetUri(UrlA);
    world.Navigation.RaiseLocationChanged();

    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["Kept"]);
  }

  public async Task LocationChanged_After_PushRouteInfo_Does_Not_Wipe_The_Title()
  {
    World world = CreateWorld(UrlA);
    await PushAsync(world, UrlA, "Kept");

    world.Navigation.RaiseLocationChanged();

    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["Kept"]);
  }

  public async Task ChangeRoute_Does_Not_Pop_Before_Commit_When_Navigation_Is_Prevented()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      during = Urls(world.RouteState);
      context.PreventNavigation();
      return ValueTask.CompletedTask;
    });

    await world.ChangeRoute.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.Navigation.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
    world.Sender.Sends.ShouldBe(0);
  }

  public async Task ChangeRoute_Keeps_The_Current_Stack_When_The_Committed_Url_Is_New()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable registration = world.Navigation.RegisterLocationChangingHandler(context =>
    {
      during = Urls(world.RouteState);
      return ValueTask.CompletedTask;
    });

    await world.ChangeRoute.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.Navigation.Uri.ShouldBe(UrlD);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
  }

  public void LocationChanged_To_A_Url_That_Is_Not_On_The_Stack_Leaves_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    world.Navigation.SetUri(UrlD);
    world.Navigation.RaiseLocationChanged();

    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
  }

  public async Task PushRouteInfo_And_LocationChanged_Agree_When_The_Url_Is_New()
  {
    (string[] Urls, string[] Titles) locationFirst = await RunNewUrlOrderAsync(locationChangedFirst: true);
    (string[] Urls, string[] Titles) pushFirst = await RunNewUrlOrderAsync(locationChangedFirst: false);

    locationFirst.Urls.ShouldBe(pushFirst.Urls);
    locationFirst.Titles.ShouldBe(pushFirst.Titles);
    locationFirst.Urls.ShouldBe([UrlD, UrlC, UrlB, UrlA]);
    locationFirst.Titles.ShouldBe(["D rendered", "C", "B", "A"]);
  }

  public void LocationChanged_Logs_A_Fault_From_A_Completed_Send()
  {
    CapturingLogger logger = new();
    World world = CreateWorld(UrlC, logger);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    InvalidOperationException fault = new("reconcile failed");
    world.Sender.Fault = fault;

    Should.NotThrow(() => world.Navigation.RaiseLocationChanged());

    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
    logger.Exceptions.ShouldBe([fault]);
  }

  public async Task Leave_Clamps_To_The_Root_When_The_Amount_Exceeds_The_Stack()
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(amount: 10), CancellationToken.None);

    world.Navigation.Uri.ShouldBe(UrlA);
    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["A"]);
  }

  public void Routing_Registration_Subscribes_Before_Navigation_And_Dispose_Unsubscribes()
  {
    GuardingNavigationManager navigation = new(UrlC);
    ReconcileSender sender = new();
    ServiceCollection services = new();
    services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
    services.AddSingleton<NavigationManager>(navigation);
    services.AddSingleton<ISender<ClientPipeline>>(sender);
    services.AddTimeWarpStateRouting();

    ServiceProvider provider = services.BuildServiceProvider();
    using IServiceScope scope = provider.CreateScope();
    RouteState routeState = scope.ServiceProvider.GetRequiredService<RouteState>();
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);
    sender.Handler = new RouteState.ReconcileRouteStackActionSet.Handler(store);
    Seed(routeState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    navigation.NavigateTo(UrlA);

    navigation.Uri.ShouldBe(UrlA);
    Urls(routeState).ShouldBe([UrlA]);
    Titles(routeState).ShouldBe(["A"]);
    sender.Sends.ShouldBe(1);

    scope.Dispose();
    navigation.NavigateTo(UrlB);

    sender.Sends.ShouldBe(1);
    Urls(routeState).ShouldBe([UrlA]);
    provider.Dispose();
  }

  private static async Task<(string[] Urls, string[] Titles)> RunNewUrlOrderAsync(bool locationChangedFirst)
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    if (locationChangedFirst)
    {
      await world.ChangeRoute.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);
      await PushAsync(world, UrlD, "D rendered");
    }
    else
    {
      await PushAsync(world, UrlD, "D rendered");
      world.Navigation.RaiseLocationChanged();
    }

    return (Urls(world.RouteState), Titles(world.RouteState));
  }

  private static async Task<(string[] Urls, string[] Titles)> RunOrderAsync(bool locationChangedFirst)
  {
    World world = CreateWorld(UrlC);
    Seed(world.RouteState, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    if (locationChangedFirst)
    {
      await world.GoBack.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
      await PushAsync(world, UrlB, "B rendered");
    }
    else
    {
      await PushAsync(world, UrlB, "B rendered");
      world.Navigation.RaiseLocationChanged();
    }

    return (Urls(world.RouteState), Titles(world.RouteState));
  }

  private static async Task PushAsync(World world, string url, string title)
  {
    world.Navigation.SetUri(url);
    world.Js.Title = title;
    await world.Push.Handle(new RouteState.PushRouteInfoActionSet.Action(), CancellationToken.None);
  }

  private static World CreateWorld(string currentUri, ILogger<RouteStackLocationReconciler>? logger = null)
  {
    RouteState routeState = new(A.Fake<ISender<ClientPipeline>>());
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);

    GuardingNavigationManager navigation = new(currentUri);
    ReconcileSender sender = new();
    sender.Handler = new RouteState.ReconcileRouteStackActionSet.Handler(store);
    RouteStackLocationReconciler reconciler = new
    (
      navigation,
      sender,
      logger ?? NullLogger<RouteStackLocationReconciler>.Instance
    );
    TitleJsRuntime jsRuntime = new();

    return new World
    (
      routeState,
      navigation,
      sender,
      reconciler,
      jsRuntime,
      new RouteState.GoBackActionSet.Handler(store, navigation),
      new RouteState.ChangeRouteActionSet.Handler
      (
        store,
        navigation,
        NullLogger<RouteState.ChangeRouteActionSet.Handler>.Instance
      ),
      new RouteState.PushRouteInfoActionSet.Handler(navigation, jsRuntime, store)
    );
  }

  private static void Seed(RouteState routeState, params RouteState.RouteInfo[] bottomToTop)
  {
    Stack<RouteState.RouteInfo> seed = new();
    for (int index = bottomToTop.Length - 1; index >= 0; index--)
    {
      seed.Push(bottomToTop[index]);
    }

    routeState.Initialize(seed);
    routeState.Routes.First().Url.ShouldBe(bottomToTop[^1].Url);
  }

  private static RouteState.RouteInfo Info(string url, string title) => new(url, title);

  private static string[] Urls(RouteState routeState) =>
    routeState.Routes.Select(routeInfo => routeInfo.Url).ToArray();

  private static string[] Titles(RouteState routeState) =>
    routeState.Routes.Select(routeInfo => routeInfo.PageTitle).ToArray();
}
