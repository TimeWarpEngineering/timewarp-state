#region Purpose
// Exercise state lifetimes and snapshot comparison through the generated client pipeline.
#endregion

#region Design
// Share the round-trip fixture's in-memory storage. Keep telemetry out of the browser test app.
// The default transaction installs a new identity even when SaveAction leaves the data alone.
#endregion

[assembly: MediatorBehavior(typeof(PersistentStatePostProcessor<,>), order: 520, Scope = typeof(ClientPipeline))]

namespace PersistenceRoundTrip_;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PersistenceRoundTrip_Should.LocalWidgetState))]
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
