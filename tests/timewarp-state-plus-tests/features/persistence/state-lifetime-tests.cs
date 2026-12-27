#region Purpose
// Exercise state lifetimes and snapshot comparison through the generated client pipeline.
#endregion

#region Design
// The reset test isolates action capture so initialization cannot mask stale cache entries.
// Share the round-trip fixture's in-memory storage. Keep telemetry out of the browser test app.
// The default transaction installs a new identity even when SaveAction leaves the data alone.
#endregion

[assembly: MediatorBehavior(typeof(PersistentStatePostProcessor<,>), order: 520, Scope = typeof(ClientPipeline))]

namespace PersistenceRoundTrip_;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PersistenceRoundTrip_Should.LocalWidgetState))]
[JsonSerializable(typeof(PersistenceRoundTrip_Should.SessionWidgetState))]
internal partial class WidgetJsonContext : JsonSerializerContext;

public partial class PersistenceRoundTrip_Should
{
  private static ServiceProvider CreateHost(StorageHarness storageHarness)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(storageHarness.LocalStorageService);
    serviceCollection.AddSingleton(A.Fake<IJSRuntime>());
    serviceCollection.AddSingleton(A.Fake<NavigationManager>());
    serviceCollection.AddTransient<LocalWidgetState>();
    serviceCollection.AddTransient<FailingState>();
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions =>
    {
      timeWarpStateOptions.Assemblies = [typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly];
      timeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver = WidgetJsonContext.Default;
      timeWarpStateOptions.RethrowHandlerExceptions = true;
    });
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddTimeWarpStatePersistence();
    serviceCollection.AddTimeWarpStateTelemetry(timeWarpStateTelemetryOptions => timeWarpStateTelemetryOptions.IncludeSnapshots = true);
    return serviceCollection.BuildServiceProvider();
  }

  public async Task Omit_Clone_Identity_From_Telemetry_And_Keep_It_In_Storage()
  {
    StorageHarness storageHarness = new();
    using ServiceProvider serviceProvider = CreateHost(storageHarness);
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    List<Activity> activities = [];
    using ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == TimeWarpStateTelemetry.ActivitySourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activities.Add
    };
    ActivitySource.AddActivityListener(activityListener);
    LocalWidgetState originalLocalWidgetState = store.GetState<LocalWidgetState>();
    await store.WaitForInitializationAsync<LocalWidgetState>();
    ActivityEvent snapshotActivityEvent = activities.SelectMany(activity => activity.Events).ShouldHaveSingleItem();
    snapshotActivityEvent.Name.ShouldBe("state.snapshot");
    string json = snapshotActivityEvent.Tags.Single(keyValuePair => keyValuePair.Key == "snapshot.json").Value.ShouldBeOfType<string>();
    json.ShouldContain("kindWidgetKind");
    json.ShouldNotContain("guid");

    activities.Clear();
    await originalLocalWidgetState.Sender.Send(new LocalWidgetState.SaveAction());
    LocalWidgetState clonedLocalWidgetState = store.GetState<LocalWidgetState>();
    clonedLocalWidgetState.Guid.ShouldNotBe(originalLocalWidgetState.Guid);
    clonedLocalWidgetState.KindWidgetKind.ShouldBe(originalLocalWidgetState.KindWidgetKind);
    activities.ShouldHaveSingleItem().Events.ShouldBeEmpty();
    string saved = storageHarness.Items[typeof(LocalWidgetState).FullName!];
    JsonSerializer.Deserialize(saved, WidgetJsonContext.Default.LocalWidgetState)!.Guid.ShouldBe(clonedLocalWidgetState.Guid);
  }

  public async Task Report_Each_Removal_On_Reset_And_Restart_Both_Snapshots()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddTimeWarpState();
    serviceCollection.AddTransient<LocalWidgetState>();
    serviceCollection.AddTransient<SessionWidgetState>();
    serviceCollection.AddSingleton(A.Fake<ISender<ClientPipeline>>());
    serviceCollection.AddSingleton(A.Fake<IPublisher<ClientPipeline>>());
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    StateSnapshotCache stateSnapshotCache = new();
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = true,
      JsonSerializerOptions = WidgetJsonContext.Default.Options
    };
    List<Activity> activities = [];
    using ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == TimeWarpStateTelemetry.ActivitySourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activities.Add
    };
    ActivitySource.AddActivityListener(activityListener);

    async Task Capture<TAction>(TAction action, bool reset = false) where TAction : IAction
    {
      TelemetryBehavior<TAction, Unit> telemetryBehavior = new
      (
        NullLogger<TelemetryBehavior<TAction, Unit>>.Instance,
        store, timeWarpStateTelemetryOptions, stateSnapshotCache: stateSnapshotCache
      );
      await telemetryBehavior.Handle(action, (_, _) =>
      {
        if (reset) store.Reset();
        return ValueTask.FromResult(Unit.Value);
      }, CancellationToken.None);
    }

    async Task CaptureBoth()
    {
      store.GetState<LocalWidgetState>();
      store.GetState<SessionWidgetState>();
      await Capture(new LocalWidgetState.SaveAction());
      await Capture(new SessionWidgetState.SaveAction());
      activities.Count.ShouldBe(2);
      foreach (Activity activity in activities) activity.Events.ShouldHaveSingleItem().Name.ShouldBe("state.snapshot");
      activities.Clear();
    }

    await CaptureBoth();
    await Capture(new LocalWidgetState.SaveAction(), reset: true);
    store.FindState(typeof(LocalWidgetState)).ShouldBeNull();
    store.FindState(typeof(SessionWidgetState)).ShouldBeNull();
    ActivityEvent[] removalActivityEvents = activities.ShouldHaveSingleItem().Events.ToArray();
    removalActivityEvents.Length.ShouldBe(2);
    foreach (ActivityEvent removalActivityEvent in removalActivityEvents)
    {
      removalActivityEvent.Name.ShouldBe("state.removed");
      removalActivityEvent.Tags.ShouldHaveSingleItem().Key.ShouldBe("timewarp.state.state_full_name");
    }
    object?[] names = removalActivityEvents.Select(removalActivityEvent => removalActivityEvent.Tags.Single().Value).ToArray();
    names.ShouldContain(typeof(LocalWidgetState).FullName);
    names.ShouldContain(typeof(SessionWidgetState).FullName);
    activities.Clear();
    await CaptureBoth();
  }

  public async Task Leave_Removed_State_Absent_And_Unsaved_After_Dispatch()
  {
    StorageHarness storageHarness = new();
    using ServiceProvider serviceProvider = CreateHost(storageHarness);
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    (IState state, CancellationToken cancellationToken) = store.GetForDispatch(typeof(LocalWidgetState));
    await state.Sender.Send(new LocalWidgetState.RemoveAction());

    cancellationToken.IsCancellationRequested.ShouldBeTrue();
    store.FindState(typeof(LocalWidgetState)).ShouldBeNull();
    store.FindInitializationTask(typeof(LocalWidgetState)).ShouldBeNull();
    storageHarness.Items.ShouldBeEmpty();
  }

  public static void Discard_A_State_Whose_Initialize_Throws()
  {
    using ServiceProvider serviceProvider = CreateHost(new StorageHarness());
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    Should.Throw<InvalidOperationException>(() => store.GetState<FailingState>()).Message.ShouldBe("Initialization failed");
    store.FindState(typeof(FailingState)).ShouldBeNull();
    store.FindInitializationTask(typeof(FailingState)).ShouldBeNull();
  }

  private sealed class FailingState : State<FailingState>
  {
    public override void Initialize() => throw new InvalidOperationException("Initialization failed");
  }

  public async Task Keep_Stored_Data_When_Initialization_Cannot_Read_It()
  {
    StorageHarness storageHarness = new();
    string key = typeof(LocalWidgetState).FullName!;
    storageHarness.Items[key] = "unavailable";
    A.CallTo(() => storageHarness.LocalStorageService.GetItemAsStringAsync(key, A<CancellationToken>._))
      .Throws(new IOException("Read failed"));
    using ServiceProvider serviceProvider = CreateHost(storageHarness);
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    LocalWidgetState originalLocalWidgetState = store.GetState<LocalWidgetState>();
    await originalLocalWidgetState.Sender.Send(new LocalWidgetState.SaveAction());

    A.CallTo(() => storageHarness.LocalStorageService.GetItemAsStringAsync(key, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    store.GetState<LocalWidgetState>().Guid.ShouldNotBe(originalLocalWidgetState.Guid);
    storageHarness.Items[key].ShouldBe("unavailable");
  }
}
