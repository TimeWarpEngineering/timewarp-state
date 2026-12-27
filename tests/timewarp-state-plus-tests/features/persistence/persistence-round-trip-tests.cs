#region Purpose
// Persistence save/load share TimeWarpStateOptions JSON and FullName keys.
#endregion

#region Design
// No browser: a StorageHarness backs ILocalStorageService and ISessionStorageService with an in-memory dictionary, so
// the isolated mediator host can exercise the transaction, snapshot recorder and persistence together.
// LocalWidgetState and SessionWidgetState carry an enum so string-enum JSON is checked.

#endregion

// ReSharper disable UnusedType.Global
namespace PersistenceRoundTrip_;

public partial class PersistenceRoundTrip_Should
{
  private static readonly Guid SampleGuid = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  public async Task Skip_Save_When_The_State_Is_Gone_After_The_Action()
  {
    StorageHarness storageHarness = new();
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.FindState(typeof(LocalWidgetState))).Returns(null);
    PersistentStatePostProcessor<LocalWidgetState.SaveAction, object> persistentStatePostProcessor = new
    (
      store,
      NullLogger<PersistentStatePostProcessor<LocalWidgetState.SaveAction, object>>.Instance,
      storageHarness.TimeWarpStateOptions,
      localStorageService: storageHarness.LocalStorageService,
      persistenceLoads: await LoadEmptyStore(storageHarness, store, typeof(LocalWidgetState))
    );

    await persistentStatePostProcessor.Handle(new LocalWidgetState.SaveAction(), (_, _) => ValueTask.FromResult(new object()), CancellationToken.None);

    A.CallTo(() => store.FindState(typeof(LocalWidgetState))).MustHaveHappenedOnceExactly();
    A.CallTo(() => store.GetState(typeof(LocalWidgetState))).MustNotHaveHappened();
    A.CallTo(() => storageHarness.LocalStorageService.SetItemAsStringAsync(A<string>._, A<string>._, A<CancellationToken>._))
      .MustNotHaveHappened();
  }

  public async Task Save_A_Finished_Action_Despite_Caller_Cancellation()
  {
    StorageHarness storageHarness = new();
    LocalWidgetState localWidgetState = new(SampleGuid, WidgetKind.Beta);
    PersistentStatePostProcessor<LocalWidgetState.SaveAction, object> persistentStatePostProcessor =
      await CreateLocalProcessor(storageHarness, localWidgetState);
    using CancellationTokenSource cancellationTokenSource = new();
    await persistentStatePostProcessor.Handle
    (
      new LocalWidgetState.SaveAction(),
      (_, _) =>
      {
        cancellationTokenSource.Cancel();
        return ValueTask.FromResult(new object());
      },
      cancellationTokenSource.Token
    );

    A.CallTo(() => storageHarness.LocalStorageService.SetItemAsStringAsync(typeof(LocalWidgetState).FullName!, A<string>._, CancellationToken.None))
      .MustHaveHappenedOnceExactly();
  }

  public async Task Warn_On_Storage_Failure_But_Only_Debug_On_Prerender()
  {
    await CheckReadFailure(new InvalidOperationException("JavaScript interop calls cannot be issued at this time. The component is being statically rendered."), LogLevel.Debug);
    await CheckReadFailure(new TimeoutException(), LogLevel.Warning);
    await CheckReadFailure(new InvalidOperationException("Storage blocked"), LogLevel.Warning);
  }

  private static async Task CheckReadFailure(Exception exception, LogLevel expectedLogLevel)
  {
    StorageHarness storageHarness = new();
    ILogger<PersistenceService> logger = A.Fake<ILogger<PersistenceService>>();
    A.CallTo(() => storageHarness.LocalStorageService.GetItemAsStringAsync(A<string>._, A<CancellationToken>._)).Throws(exception);
    PersistenceService persistenceService = new(storageHarness.Sender, logger, storageHarness.TimeWarpStateOptions, localStorageService: storageHarness.LocalStorageService);
    PersistenceLoadResult persistenceLoadResult = await persistenceService.LoadState(typeof(LocalWidgetState), PersistentStateMethod.LocalStorage);
    persistenceLoadResult.PersistenceLoadOutcome.ShouldBe(PersistenceLoadOutcome.StorageNotAvailable);
    Fake.GetCalls(logger).Single(completedFakeObjectCall => completedFakeObjectCall.Method.Name == nameof(ILogger.Log) && ReferenceEquals(completedFakeObjectCall.Arguments[3], exception))
      .Arguments[0].ShouldBe(expectedLogLevel);
  }

  public async Task Round_Trip_Enum_As_String_Under_FullName_Key()
  {
    StorageHarness storageHarness = new();
    LocalWidgetState localWidgetState = new(SampleGuid, WidgetKind.Beta);
    PersistentStatePostProcessor<LocalWidgetState.SaveAction, object> persistentStatePostProcessor =
      await CreateLocalProcessor(storageHarness, localWidgetState);

    await persistentStatePostProcessor.Handle(new LocalWidgetState.SaveAction(), (_, _) => new ValueTask<object>(new object()), CancellationToken.None);

    string expectedKey = typeof(LocalWidgetState).FullName!;
    storageHarness.Items.Keys.ShouldBe([expectedKey]);
    storageHarness.Items[expectedKey].ShouldContain("\"kindWidgetKind\":\"Beta\"");

    PersistenceService persistenceService = CreatePersistenceService(storageHarness);
    PersistenceLoadResult persistenceLoadResult = await persistenceService.LoadState(typeof(LocalWidgetState), PersistentStateMethod.LocalStorage);
    persistenceLoadResult.PersistenceLoadOutcome.ShouldBe(PersistenceLoadOutcome.Loaded);

    LocalWidgetState loadedStateLocalWidgetState = persistenceLoadResult.State.ShouldBeOfType<LocalWidgetState>();
    loadedStateLocalWidgetState.KindWidgetKind.ShouldBe(WidgetKind.Beta);
    loadedStateLocalWidgetState.Guid.ShouldBe(SampleGuid);
    loadedStateLocalWidgetState.Sender.ShouldBe(storageHarness.Sender);
  }

  public async Task Ignore_Simple_Name_Key()
  {
    StorageHarness storageHarness = new();
    string legacyJson = JsonSerializer.Serialize
    (
      new LocalWidgetState(SampleGuid, WidgetKind.Alpha),
      typeof(LocalWidgetState),
      storageHarness.TimeWarpStateOptions.JsonSerializerOptions
    );
    storageHarness.Items[typeof(LocalWidgetState).Name] = legacyJson;

    PersistenceService persistenceService = CreatePersistenceService(storageHarness);
    PersistenceLoadResult persistenceLoadResult = await persistenceService.LoadState(typeof(LocalWidgetState), PersistentStateMethod.LocalStorage);
    persistenceLoadResult.PersistenceLoadOutcome.ShouldBe(PersistenceLoadOutcome.NothingStored);
    persistenceLoadResult.State.ShouldBeNull();
  }

  public async Task Announce_Only_The_Replacement_Accepted_By_The_Store()
  {
    Type stateType = typeof(LocalWidgetState);
    LocalWidgetState initialLocalWidgetState = new(SampleGuid, WidgetKind.Alpha);
    LocalWidgetState loadedLocalWidgetState = new(SampleGuid, WidgetKind.Beta);
    IStore store = A.Fake<IStore>();
    IPublisher<ClientPipeline> publisher = A.Fake<IPublisher<ClientPipeline>>();
    IPersistenceService persistenceService = A.Fake<IPersistenceService>();
    A.CallTo(() => store.GetForDispatch(stateType)).Returns((initialLocalWidgetState, CancellationToken.None));
    A.CallTo(() => persistenceService.LoadState(stateType, PersistentStateMethod.LocalStorage))
      .ReturnsNextFromSequence
      (
        new PersistenceLoadResult(PersistenceLoadOutcome.NothingStored),
        new PersistenceLoadResult(PersistenceLoadOutcome.Loaded, loadedLocalWidgetState),
        new PersistenceLoadResult(PersistenceLoadOutcome.Loaded, loadedLocalWidgetState)
      );
    A.CallTo(() => store.TryRollback(stateType, initialLocalWidgetState, loadedLocalWidgetState)).ReturnsNextFromSequence(false, true);
    LoadPersistentStateRequestHandler loadPersistentStateRequestHandler = new
    (
      store,
      publisher,
      NullLogger<LoadPersistentStateRequestHandler>.Instance,
      persistenceService
    );
    LoadPersistentStateRequest loadPersistentStateRequest = new(stateType);

    await loadPersistentStateRequestHandler.Handle(loadPersistentStateRequest, CancellationToken.None);
    await loadPersistentStateRequestHandler.Handle(loadPersistentStateRequest, CancellationToken.None);
    Fake.GetCalls(publisher).ShouldBeEmpty();

    await loadPersistentStateRequestHandler.Handle(loadPersistentStateRequest, CancellationToken.None);
    Fake.GetCalls(publisher).ShouldHaveSingleItem().Arguments[0].ShouldBeOfType<StateLoadedNotification>().StateType.ShouldBe(stateType);
  }

  public async Task Load_Prefers_FullName_Over_Simple_Name()
  {
    StorageHarness storageHarness = new();
    JsonSerializerOptions jsonSerializerOptions = storageHarness.TimeWarpStateOptions.JsonSerializerOptions;
    storageHarness.Items[typeof(LocalWidgetState).Name] = JsonSerializer.Serialize
    (
      new LocalWidgetState(SampleGuid, WidgetKind.Alpha),
      typeof(LocalWidgetState),
      jsonSerializerOptions
    );
    storageHarness.Items[typeof(LocalWidgetState).FullName!] = JsonSerializer.Serialize
    (
      new LocalWidgetState(SampleGuid, WidgetKind.Beta),
      typeof(LocalWidgetState),
      jsonSerializerOptions
    );

    PersistenceService persistenceService = CreatePersistenceService(storageHarness);
    PersistenceLoadResult persistenceLoadResult = await persistenceService.LoadState(typeof(LocalWidgetState), PersistentStateMethod.LocalStorage);
    persistenceLoadResult.PersistenceLoadOutcome.ShouldBe(PersistenceLoadOutcome.Loaded);

    persistenceLoadResult.State.ShouldBeOfType<LocalWidgetState>().KindWidgetKind.ShouldBe(WidgetKind.Beta);
  }

  public async Task Validate_Without_Persistence_And_Warn_Only_For_Persistent_Loads()
  {
    ServiceCollection serviceCollection = new();
    IStore store = A.Fake<IStore>();
    ILogger<LoadPersistentStateRequestHandler> logger = A.Fake<ILogger<LoadPersistentStateRequestHandler>>();
    serviceCollection.AddSingleton(store);
    serviceCollection.AddSingleton(A.Fake<IPublisher<ClientPipeline>>());
    serviceCollection.AddSingleton(logger);
    serviceCollection.AddScoped<LoadPersistentStateRequestHandler>();

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider
    (
      new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
    );
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    LoadPersistentStateRequestHandler loadPersistentStateRequestHandler = serviceScope.ServiceProvider.GetRequiredService<LoadPersistentStateRequestHandler>();

    await loadPersistentStateRequestHandler.Handle(new LoadPersistentStateRequest(typeof(RouteState)), CancellationToken.None);
    WarningCount().ShouldBe(0);

    await loadPersistentStateRequestHandler.Handle(new LoadPersistentStateRequest(typeof(LocalWidgetState)), CancellationToken.None);
    WarningCount().ShouldBe(1);
    A.CallTo(() => store.SetState(A<IState>._)).MustNotHaveHappened();

    int WarningCount() => Fake.GetCalls(logger).Count
    (
      completedFakeObjectCall => completedFakeObjectCall.Method.Name == nameof(ILogger.Log) && Equals(completedFakeObjectCall.Arguments[0], LogLevel.Warning)
    );
  }

  public async Task Skip_Save_When_Storage_Is_Not_Registered()
  {
    TimeWarpStateOptions timeWarpStateOptions = CreateOptions();
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.FindState(typeof(LocalWidgetState))).Returns(new LocalWidgetState(SampleGuid, WidgetKind.Beta));

    PersistentStatePostProcessor<LocalWidgetState.SaveAction, object> persistentStatePostProcessor = new
    (
      store,
      NullLogger<PersistentStatePostProcessor<LocalWidgetState.SaveAction, object>>.Instance,
      timeWarpStateOptions
    );

    object response = await persistentStatePostProcessor.Handle
    (
      new LocalWidgetState.SaveAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    response.ShouldNotBeNull();
  }

  public async Task Session_Storage_Write_Uses_FullName_And_String()
  {
    StorageHarness storageHarness = new();
    SessionWidgetState sessionWidgetState = new(SampleGuid, WidgetKind.Beta);
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.FindState(typeof(SessionWidgetState))).Returns(sessionWidgetState);

    PersistentStatePostProcessor<SessionWidgetState.SaveAction, object> persistentStatePostProcessor = new
    (
      store,
      NullLogger<PersistentStatePostProcessor<SessionWidgetState.SaveAction, object>>.Instance,
      storageHarness.TimeWarpStateOptions,
      storageHarness.SessionStorageService,
      persistenceLoads: await LoadEmptyStore(storageHarness, store, typeof(SessionWidgetState))
    );

    await persistentStatePostProcessor.Handle(new SessionWidgetState.SaveAction(), (_, _) => new ValueTask<object>(new object()), CancellationToken.None);

    string expectedKey = typeof(SessionWidgetState).FullName!;
    storageHarness.Items.Keys.ShouldBe([expectedKey]);
    storageHarness.Items[expectedKey].ShouldContain("\"kindWidgetKind\":\"Beta\"");

    PersistenceService persistenceService = CreatePersistenceService(storageHarness);
    PersistenceLoadResult persistenceLoadResult = await persistenceService.LoadState(typeof(SessionWidgetState), PersistentStateMethod.SessionStorage);
    persistenceLoadResult.PersistenceLoadOutcome.ShouldBe(PersistenceLoadOutcome.Loaded);
    persistenceLoadResult.State.ShouldBeOfType<SessionWidgetState>().KindWidgetKind.ShouldBe(WidgetKind.Beta);
  }

  private static async Task<PersistentStatePostProcessor<LocalWidgetState.SaveAction, object>> CreateLocalProcessor
  (
    StorageHarness storageHarness,
    LocalWidgetState localWidgetState
  )
  {
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.FindState(typeof(LocalWidgetState))).Returns(localWidgetState);
    return new
    (
      store,
      NullLogger<PersistentStatePostProcessor<LocalWidgetState.SaveAction, object>>.Instance,
      storageHarness.TimeWarpStateOptions,
      localStorageService: storageHarness.LocalStorageService,
      persistenceLoads: await LoadEmptyStore(storageHarness, store, typeof(LocalWidgetState))
    );
  }

  private static async Task<PersistenceLoads> LoadEmptyStore(StorageHarness storageHarness, IStore store, Type stateType)
  {
    PersistenceLoads persistenceLoads = new();
    LoadPersistentStateRequestHandler loadPersistentStateRequestHandler = new
    (
      store,
      A.Fake<IPublisher<ClientPipeline>>(),
      NullLogger<LoadPersistentStateRequestHandler>.Instance,
      CreatePersistenceService(storageHarness),
      persistenceLoads
    );
    await loadPersistentStateRequestHandler.Handle(new LoadPersistentStateRequest(stateType), CancellationToken.None);
    return persistenceLoads;
  }

  private static PersistenceService CreatePersistenceService(StorageHarness storageHarness) =>
    new
    (
      storageHarness.Sender,
      NullLogger<PersistenceService>.Instance,
      storageHarness.TimeWarpStateOptions,
      storageHarness.SessionStorageService,
      storageHarness.LocalStorageService
    );

  private static TimeWarpStateOptions CreateOptions()
  {
    TimeWarpStateOptions timeWarpStateOptions = new(new ServiceCollection());
    timeWarpStateOptions.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    return timeWarpStateOptions;
  }

  private sealed class StorageHarness
  {
    public Dictionary<string, string> Items { get; } = new(StringComparer.Ordinal);
    public ILocalStorageService LocalStorageService { get; }
    public ISessionStorageService SessionStorageService { get; }
    public ISender<ClientPipeline> Sender { get; }
    public TimeWarpStateOptions TimeWarpStateOptions { get; }

    public StorageHarness()
    {
      TimeWarpStateOptions = CreateOptions();
      Sender = A.Fake<ISender<ClientPipeline>>();
      LocalStorageService = A.Fake<ILocalStorageService>();
      SessionStorageService = A.Fake<ISessionStorageService>();
      WireLocal();
      WireSession();
    }

    private void WireLocal()
    {
      A.CallTo(() => LocalStorageService.SetItemAsStringAsync(A<string>._, A<string>._, A<CancellationToken>._))
        .ReturnsLazily(fakeObjectCall =>
        {
          Items[fakeObjectCall.GetArgument<string>(0)!] = fakeObjectCall.GetArgument<string>(1)!;
          return ValueTask.CompletedTask;
        });
      A.CallTo(() => LocalStorageService.GetItemAsStringAsync(A<string>._, A<CancellationToken>._))
        .ReturnsLazily(fakeObjectCall =>
        {
          Items.TryGetValue(fakeObjectCall.GetArgument<string>(0)!, out string? value);
          return new ValueTask<string?>(value);
        });
    }

    private void WireSession()
    {
      A.CallTo(() => SessionStorageService.SetItemAsStringAsync(A<string>._, A<string>._, A<CancellationToken>._))
        .ReturnsLazily(fakeObjectCall =>
        {
          Items[fakeObjectCall.GetArgument<string>(0)!] = fakeObjectCall.GetArgument<string>(1)!;
          return ValueTask.CompletedTask;
        });
      A.CallTo(() => SessionStorageService.GetItemAsStringAsync(A<string>._, A<CancellationToken>._))
        .ReturnsLazily(fakeObjectCall =>
        {
          Items.TryGetValue(fakeObjectCall.GetArgument<string>(0)!, out string? value);
          return new ValueTask<string?>(value);
        });
    }
  }

  public enum WidgetKind
  {
    Alpha,
    Beta
  }

  [PersistentState(PersistentStateMethod.LocalStorage)]
  public sealed class LocalWidgetState : State<LocalWidgetState>, ICloneable
  {
    public WidgetKind KindWidgetKind { get; private set; }

    public LocalWidgetState() { }

    [JsonConstructor]
    public LocalWidgetState(Guid guid, WidgetKind kindWidgetKind)
    {
      Guid = guid;
      KindWidgetKind = kindWidgetKind;
    }

    public override void Initialize() => KindWidgetKind = WidgetKind.Alpha;

    public object Clone() => new LocalWidgetState(Guid.NewGuid(), KindWidgetKind);

    public sealed class RemoveAction : IAction;

    public sealed class RemoveHandler(IStore store) : IRequestHandler<RemoveAction>
    {
      public ValueTask Handle(RemoveAction request, CancellationToken cancellationToken)
      {
        store.RemoveState<LocalWidgetState>();
        return ValueTask.CompletedTask;
      }
    }

    public sealed class SaveAction : IAction;

    public sealed class SaveHandler : IRequestHandler<SaveAction>
    {
      public ValueTask Handle(SaveAction request, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
  }

  [PersistentState(PersistentStateMethod.SessionStorage)]
  public sealed class SessionWidgetState : State<SessionWidgetState>
  {
    public WidgetKind KindWidgetKind { get; private set; }

    public SessionWidgetState() { }

    [JsonConstructor]
    public SessionWidgetState(Guid guid, WidgetKind kindWidgetKind)
    {
      Guid = guid;
      KindWidgetKind = kindWidgetKind;
    }

    public override void Initialize() => KindWidgetKind = WidgetKind.Alpha;

    public sealed class SaveAction : IAction;

    public sealed class SaveHandler : IRequestHandler<SaveAction>
    {
      public ValueTask Handle(SaveAction request, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
  }
}
