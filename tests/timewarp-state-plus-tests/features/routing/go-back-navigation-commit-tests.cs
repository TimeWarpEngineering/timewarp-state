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

using static PushRouteInfo_.PushRouteInfo_Should;

public partial class GoBackNavigationCommit_Should
{
  private const string UrlA = "http://localhost/a";
  private const string UrlB = "http://localhost/b";
  private const string UrlC = "http://localhost/c";
  private const string UrlD = "http://localhost/d";

  public async Task Stay_Leaves_The_Uri_And_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] urlsBefore = Urls(world.RouteState);
    string[] titlesBefore = Titles(world.RouteState);
    string[] during = [];

    using IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      during = Urls(world.RouteState);
      locationChangingContext.PreventNavigation();
      return ValueTask.CompletedTask;
    });

    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe(urlsBefore);
    Titles(world.RouteState).ShouldBe(titlesBefore);
    world.SenderReconcileSender.Sends.ShouldBe(0);
  }

  public async Task Leave_Truncates_To_The_Target_And_PushRouteInfo_Sets_The_Title()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      during = Urls(world.RouteState);
      return ValueTask.CompletedTask;
    });

    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    await PushAsync(world, UrlB, "B rendered");

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlB);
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
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    using (IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      locationChangingContext.PreventNavigation();
      return ValueTask.CompletedTask;
    }))
    {
      await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    }

    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);

    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);

    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlB);
    Urls(world.RouteState).ShouldBe([UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["B", "A"]);
  }

  public async Task ChangeRoute_After_A_Prevented_GoBack_Leaves_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    using (IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      locationChangingContext.PreventNavigation();
      return ValueTask.CompletedTask;
    }))
    {
      await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    }

    await world.ChangeRouteHandler.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlD);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
  }

  public async Task LocationChanged_Keeps_A_Stored_Title_When_No_New_Title_Is_Available()
  {
    World world = CreateWorld(UrlB);
    await SeedAsync(world, Info(UrlA, "Kept"), Info(UrlB, "Current"));

    world.NavigationGuardingNavigationManager.SetUri(UrlA);
    world.NavigationGuardingNavigationManager.RaiseLocationChanged();

    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["Kept"]);
  }

  public async Task LocationChanged_After_PushRouteInfo_Does_Not_Wipe_The_Title()
  {
    World world = CreateWorld(UrlA);
    await PushAsync(world, UrlA, "Kept");

    world.NavigationGuardingNavigationManager.RaiseLocationChanged();

    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["Kept"]);
  }

  public async Task ChangeRoute_Does_Not_Pop_Before_Commit_When_Navigation_Is_Prevented()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      during = Urls(world.RouteState);
      locationChangingContext.PreventNavigation();
      return ValueTask.CompletedTask;
    });

    await world.ChangeRouteHandler.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlC);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
    world.SenderReconcileSender.Sends.ShouldBe(0);
  }

  public async Task ChangeRoute_Keeps_The_Current_Stack_When_The_Committed_Url_Is_New()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    string[] during = [];

    using IDisposable disposable = world.NavigationGuardingNavigationManager.RegisterLocationChangingHandler(locationChangingContext =>
    {
      during = Urls(world.RouteState);
      return ValueTask.CompletedTask;
    });

    await world.ChangeRouteHandler.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);

    during.ShouldBe([UrlC, UrlB, UrlA]);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlD);
    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
  }

  public async Task LocationChanged_To_A_Url_That_Is_Not_On_The_Stack_Leaves_The_Stack_Unchanged()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    world.NavigationGuardingNavigationManager.SetUri(UrlD);
    world.NavigationGuardingNavigationManager.RaiseLocationChanged();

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

  public async Task LocationChanged_Logs_A_Fault_From_A_Completed_Send()
  {
    CapturingLogger capturingLogger = new();
    World world = CreateWorld(UrlC, capturingLogger);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));
    InvalidOperationException invalidOperationException = new("reconcile failed");
    world.SenderReconcileSender.FaultException = invalidOperationException;

    Should.NotThrow(() => world.NavigationGuardingNavigationManager.RaiseLocationChanged());

    Urls(world.RouteState).ShouldBe([UrlC, UrlB, UrlA]);
    Titles(world.RouteState).ShouldBe(["C", "B", "A"]);
    capturingLogger.Exceptions.ShouldBe([invalidOperationException]);
  }

  public async Task Leave_Clamps_To_The_Root_When_The_Amount_Exceeds_The_Stack()
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(amount: 10), CancellationToken.None);

    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlA);
    Urls(world.RouteState).ShouldBe([UrlA]);
    Titles(world.RouteState).ShouldBe(["A"]);
  }

  public async Task Routing_Registration_Subscribes_Before_Navigation_And_Dispose_Unsubscribes()
  {
    GuardingNavigationManager guardingNavigationManager = new(UrlC);
    ReconcileSender reconcileSender = new();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
    serviceCollection.AddSingleton<NavigationManager>(guardingNavigationManager);
    serviceCollection.AddSingleton<ISender<ClientPipeline>>(reconcileSender);
    serviceCollection.AddTimeWarpStateRouting();

    ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    RouteState routeState = serviceScope.ServiceProvider.GetRequiredService<RouteState>();
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);
    reconcileSender.Handler = new RouteState.ReconcileRouteStackActionSet.Handler(store);
    TitleJsRuntime titleJsRuntime = new(guardingNavigationManager);
    RouteState.PushRouteInfoActionSet.Handler pushHandler = new(guardingNavigationManager, titleJsRuntime, store);
    foreach (string url in new[] { UrlA, UrlB, UrlC })
    {
      guardingNavigationManager.SetUri(url);
      titleJsRuntime.Title = url == UrlA ? "A" : "Other";
      await pushHandler.Handle(new RouteState.PushRouteInfoActionSet.Action(), CancellationToken.None);
    }

    guardingNavigationManager.NavigateTo(UrlA);

    guardingNavigationManager.Uri.ShouldBe(UrlA);
    Urls(routeState).ShouldBe([UrlA]);
    Titles(routeState).ShouldBe(["A"]);
    reconcileSender.Sends.ShouldBe(1);

    serviceScope.Dispose();
    guardingNavigationManager.NavigateTo(UrlB);

    reconcileSender.Sends.ShouldBe(1);
    Urls(routeState).ShouldBe([UrlA]);
    serviceProvider.Dispose();
  }

  private static async Task<(string[] Urls, string[] Titles)> RunNewUrlOrderAsync(bool locationChangedFirst)
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    if (locationChangedFirst)
    {
      await world.ChangeRouteHandler.Handle(new RouteState.ChangeRouteActionSet.Action(UrlD), CancellationToken.None);
      await PushAsync(world, UrlD, "D rendered");
    }
    else
    {
      await PushAsync(world, UrlD, "D rendered");
      world.NavigationGuardingNavigationManager.RaiseLocationChanged();
    }

    return (Urls(world.RouteState), Titles(world.RouteState));
  }

  private static async Task<(string[] Urls, string[] Titles)> RunOrderAsync(bool locationChangedFirst)
  {
    World world = CreateWorld(UrlC);
    await SeedAsync(world, Info(UrlA, "A"), Info(UrlB, "B"), Info(UrlC, "C"));

    if (locationChangedFirst)
    {
      await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
      await PushAsync(world, UrlB, "B rendered");
    }
    else
    {
      await PushAsync(world, UrlB, "B rendered");
      world.NavigationGuardingNavigationManager.RaiseLocationChanged();
    }

    return (Urls(world.RouteState), Titles(world.RouteState));
  }

  private static async Task PushAsync(World world, string url, string title)
  {
    world.NavigationGuardingNavigationManager.SetUri(url);
    world.JsTitleJsRuntime.Title = title;
    await world.PushHandler.Handle(new RouteState.PushRouteInfoActionSet.Action(), CancellationToken.None);
  }

  private static World CreateWorld(string currentUri, ILogger<RouteStackLocationReconciler>? logger = null)
  {
    IStore store = A.Fake<IStore>();
    GuardingNavigationManager guardingNavigationManager = new(currentUri);
    ReconcileSender reconcileSender = new();
    reconcileSender.Handler = new RouteState.ReconcileRouteStackActionSet.Handler(store);
    RouteStackLocationReconciler routeStackLocationReconciler = new
    (
      guardingNavigationManager,
      reconcileSender,
      logger ?? NullLogger<RouteStackLocationReconciler>.Instance
    );
    RouteState routeState = new(reconcileSender, routeStackLocationReconciler);
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);
    TitleJsRuntime titleJsRuntime = new(guardingNavigationManager);

    return new World
    (
      routeState,
      guardingNavigationManager,
      reconcileSender,
      routeStackLocationReconciler,
      titleJsRuntime,
      new RouteState.GoBackActionSet.Handler(store, guardingNavigationManager),
      new RouteState.ChangeRouteActionSet.Handler
      (
        store,
        guardingNavigationManager,
        NullLogger<RouteState.ChangeRouteActionSet.Handler>.Instance
      ),
      new RouteState.PushRouteInfoActionSet.Handler(guardingNavigationManager, titleJsRuntime, store)
    );
  }

  private static async Task SeedAsync(World world, params RouteState.RouteInfo[] bottomToTop)
  {
    foreach (RouteState.RouteInfo routeInfo in bottomToTop)
    {
      await PushAsync(world, routeInfo.Url, routeInfo.PageTitle);
    }
  }

  public async Task Count_An_Unrecorded_Page_Above_The_Top()
  {
    World world = CreateWorld(UrlA);
    await PushAsync(world, UrlA, "A");
    world.RouteState.CanGoBack.ShouldBeFalse();
    world.RouteState.StepsBack(0).ShouldBe(0);
    world.NavigationGuardingNavigationManager.SetUri(UrlC);
    world.RouteState.CanGoBack.ShouldBeTrue();
    world.RouteState.StepsBack(0).ShouldBe(1);
    ((RouteState)world.RouteState.Clone()).CanGoBack.ShouldBeTrue();
    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlA);

    await PushAsync(world, UrlB, "B");
    world.NavigationGuardingNavigationManager.SetUri(UrlC);
    world.RouteState.StepsBack(1).ShouldBe(2);
    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlB);
    Urls(world.RouteState).ShouldBe([UrlB, UrlA]);
  }

  public async Task Stay_On_The_Only_Page_And_Clamp_Exact_Depth_To_Root()
  {
    World world = CreateWorld(UrlA);
    await PushAsync(world, UrlA, "A");
    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    world.SenderReconcileSender.Sends.ShouldBe(0);
    await PushAsync(world, UrlB, "B");
    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(2), CancellationToken.None);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlA);
    Urls(world.RouteState).ShouldBe([UrlA]);
    await PushAsync(world, UrlB, "B");
    await world.GoBackHandler.Handle(new RouteState.GoBackActionSet.Action(), CancellationToken.None);
    world.NavigationGuardingNavigationManager.Uri.ShouldBe(UrlA);
  }

  public void Require_The_Reconciler_When_Resolving_RouteState()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(A.Fake<ISender<ClientPipeline>>());
    serviceCollection.AddTransient<RouteState>();
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    Should.Throw<InvalidOperationException>(() => serviceProvider.GetRequiredService<RouteState>())
      .Message.ShouldContain(nameof(RouteStackLocationReconciler));
  }

  private static RouteState.RouteInfo Info(string url, string title) => new(url, title);

  private static string[] Urls(RouteState routeState) =>
    routeState.Routes.Select(routeInfo => routeInfo.Url).ToArray();

  private static string[] Titles(RouteState routeState) =>
    routeState.Routes.Select(routeInfo => routeInfo.PageTitle).ToArray();
}
