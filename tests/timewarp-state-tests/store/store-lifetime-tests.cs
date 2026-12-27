#region Purpose
// Exercise lifetime transitions against Store, generated clones and the transaction pipeline.
#endregion

#region Design
// Suspend the handler until removal finishes so cancellation and attempted rollback are deterministic.
#endregion

namespace StoreGetOrAddTests;

public partial class Should_
{
  public Task Cancel_Running_Action_On_Remove() => CheckCancellation(reset: false);

  public Task Cancel_Running_Action_On_Reset() => CheckCancellation(reset: true);

  private static async Task CheckCancellation(bool reset)
  {
    Harness harness = CreateHarness();
    using Store store = harness.Store;
    store.FindState(typeof(ServiceState)).ShouldBeNull();
    ServiceState originalServiceState = store.GetState<ServiceState>();
    store.FindState(typeof(ServiceState)).ShouldBeSameAs(originalServiceState);
    StateTransactionBehavior<ServiceState.TickAction, Unit> stateTransactionBehavior = new
    (
      NullLogger<StateTransactionBehavior<ServiceState.TickAction, Unit>>.Instance,
      store,
      harness.PublisherRecordingPublisher,
      new TimeWarpStateOptions(new ServiceCollection())
    );
    TaskCompletionSource resumeTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    CancellationToken runningCancellationToken = default;
    Task<Unit> action = stateTransactionBehavior.Handle
    (
      new ServiceState.TickAction(),
      async (_, cancellationToken) =>
      {
        runningCancellationToken = cancellationToken;
        await resumeTaskCompletionSource.Task;
        cancellationToken.ThrowIfCancellationRequested();
        return Unit.Value;
      },
      CancellationToken.None
    ).AsTask();

    ServiceState cloneServiceState = store.GetState<ServiceState>();
    cloneServiceState.ShouldNotBeSameAs(originalServiceState);
    cloneServiceState.Count.ShouldBe(originalServiceState.Count);
    store.GetPreviousState<ServiceState>().ShouldBeSameAs(originalServiceState);
    if (reset) store.Reset();
    else store.RemoveState<ServiceState>();
    resumeTaskCompletionSource.SetResult();

    runningCancellationToken.IsCancellationRequested.ShouldBeTrue();
    await Should.ThrowAsync<OperationCanceledException>(() => action);
    store.FindState(typeof(ServiceState)).ShouldBeNull();
    store.FindInitializationTask(typeof(ServiceState)).ShouldBeNull();
    store.GetPreviousState<ServiceState>().ShouldBeNull();
  }

  public void Share_The_Dispatch_Token_Across_Clones_And_Dispose_Only_The_Live_Clone()
  {
    RecordingLogger<Store> recordingLogger = new();
    Harness harness = CreateHarness(recordingLogger);
    using Store store = harness.Store;
    LifetimeState originalLifetimeState = store.GetState<LifetimeState>();
    CancellationToken cancellationToken = originalLifetimeState.DispatchCancellationToken;
    LifetimeState cloneLifetimeState = (LifetimeState)StateCloneRegistry.Clone(originalLifetimeState);
    store.SetState(cloneLifetimeState);
    cloneLifetimeState.DispatchCancellationToken.ShouldBe(cancellationToken);
    store.RemoveState<LifetimeState>();
    cancellationToken.IsCancellationRequested.ShouldBeTrue();
    originalLifetimeState.DispatchCancellationToken.IsCancellationRequested.ShouldBeTrue();
    cloneLifetimeState.DispatchCancellationToken.IsCancellationRequested.ShouldBeTrue();
    recordingLogger.Entries.ShouldContain(logEntry => logEntry.EventId == EventIds.Store_RemoveStateEventId);
    cloneLifetimeState.Disposed.ShouldBeTrue();
    originalLifetimeState.Disposed.ShouldBeFalse();
    store.GetState<LifetimeState>().DispatchCancellationToken.IsCancellationRequested.ShouldBeFalse();

    using LifetimeState freshLifetimeState = (LifetimeState)StateCloneRegistry.Clone(cloneLifetimeState);
    freshLifetimeState.Disposed.ShouldBeFalse();
  }

  public void Dispose_Live_Clone_When_Scope_Ends()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<ISender<ClientPipeline>>(new ThrowingSender());
    serviceCollection.AddTransient<LifetimeState>();
    serviceCollection.AddScoped(serviceProvider => new Store(NullLogger<Store>.Instance, serviceProvider, new TimeWarpStateOptions(serviceCollection), new RecordingPublisher()));
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    LifetimeState cloneLifetimeState;
    using (IServiceScope serviceScope = serviceProvider.CreateScope())
    {
      Store store = serviceScope.ServiceProvider.GetRequiredService<Store>();
      cloneLifetimeState = (LifetimeState)StateCloneRegistry.Clone(store.GetState<LifetimeState>());
      store.SetState(cloneLifetimeState);
    }

    cloneLifetimeState.Disposed.ShouldBeTrue();
  }

  public void Discard_Failed_Instance_And_Retry_Initialization()
  {
    LifetimeState failedLifetimeState = new() { FailInitialization = true };
    int attempts = 0;
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<ISender<ClientPipeline>>(new ThrowingSender());
    serviceCollection.AddTransient(_ => ++attempts == 1 ? failedLifetimeState : new LifetimeState());
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    RecordingPublisher recordingPublisher = new();
    using Store store = new(NullLogger<Store>.Instance, serviceProvider, new TimeWarpStateOptions(serviceCollection), recordingPublisher);

    Should.Throw<InvalidOperationException>(() => store.GetState<LifetimeState>());
    failedLifetimeState.Disposed.ShouldBeTrue();
    store.FindInitializationTask(typeof(LifetimeState)).ShouldBeNull();
    recordingPublisher.Publications.ShouldBeEmpty();
    store.GetState<LifetimeState>().ShouldNotBeSameAs(failedLifetimeState);
    recordingPublisher.Publications.Count.ShouldBe(1);
  }

  public async Task Log_Failed_Load_Allow_Actions_And_Retry_After_Removal()
  {
    RecordingLogger<Store> recordingLogger = new();
    Harness harness = CreateHarness(recordingLogger);
    using Store store = harness.Store;
    Dictionary<Type, Task> storage = new()
    {
      [typeof(ServiceState)] = Task.FromException(new InvalidOperationException("load failed"))
    };
    harness.PublisherRecordingPublisher.Load = type => storage[type];
    await store.WaitForInitializationAsync<ServiceState>();
    recordingLogger.Entries.ShouldContain(logEntry =>
      logEntry.LevelLogLevel == LogLevel.Error && logEntry.Message.Contains("initialization", StringComparison.Ordinal));

    StateInitializationPreProcessor<ServiceState.TickAction, int> stateInitializationPreProcessor = new
    (
      store,
      NullLogger<StateInitializationPreProcessor<ServiceState.TickAction, int>>.Instance
    );
    int result = await stateInitializationPreProcessor.Handle
    (
      new ServiceState.TickAction(),
      (_, _) => new ValueTask<int>(42),
      CancellationToken.None
    );
    result.ShouldBe(42);
    store.RemoveState<ServiceState>();
    storage[typeof(ServiceState)] = Task.CompletedTask;
    await store.WaitForInitializationAsync<ServiceState>();
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(2);
    recordingLogger.Entries.Count(logEntry => logEntry.LevelLogLevel == LogLevel.Error).ShouldBe(1);
  }
}

[NotTest]
public sealed class LifetimeState : State<LifetimeState>
{
  public CancellationToken DispatchCancellationToken => CancellationToken;
  public bool Disposed => IsDisposed;
  public bool FailInitialization { get; init; }

  public override void Initialize()
  {
    if (FailInitialization) throw new InvalidOperationException("Initialize failed");
  }
}
