#region Purpose
// Own the live state and its action lifetime for each state type in this scope.
#endregion

#region Design
// Keep the empty entry after removal so concurrent callers always use the same lock.
// A fresh lifetime starts on the next successful creation. Replaced instances may
// still be rollback targets and share resources with the live clone.
#endregion

namespace TimeWarp.State;

internal sealed partial class Store : IStore, IDisposable
{
  private readonly ConcurrentDictionary<Type, StateEntry> Entries = new();
  private readonly ILogger Logger;
  private readonly IServiceProvider ServiceProvider;
  private readonly IPublisher<ClientPipeline> Publisher;
  private int Disposed;

  public Guid Guid { get; } = Guid.NewGuid();

  public Store
  (
    ILogger<Store> logger,
    IServiceProvider serviceProvider,
    TimeWarpStateOptions timeWarpStateOptions,
    IPublisher<ClientPipeline> publisher
  )
  {
    Logger = logger;
    Logger.LogDebug(EventIds.Store_ConstructingEventId, "constructing {StoreName} with guid:{Guid}", nameof(Store), Guid);
    ServiceProvider = serviceProvider;
    Publisher = publisher;
  }

  public TState GetState<TState>() where TState : IState => (TState)GetState(typeof(TState));

  public IState GetState(Type stateType) => GetForDispatch(stateType).State;

  public IState? FindState(Type stateType) =>
    Entries.TryGetValue(stateType, out StateEntry? stateEntry) ? stateEntry.GetLive() : null;

  public (IState State, CancellationToken Token) GetForDispatch(Type stateType) =>
    Entries.GetOrAdd(stateType, static (_, logger) => new StateEntry(logger), Logger).GetOrCreate(this, stateType);

  public TState? GetPreviousState<TState>() where TState : IState => (TState?)GetPreviousState(typeof(TState));

  public object? GetPreviousState(Type stateType) =>
    Entries.TryGetValue(stateType, out StateEntry? stateEntry) ? stateEntry.GetPrevious() : null;

  public Task WaitForInitializationAsync<TState>() where TState : IState
  {
    _ = GetState<TState>();
    return FindInitializationTask(typeof(TState)) ?? Task.CompletedTask;
  }

  public Task? FindInitializationTask(Type stateType) =>
    Entries.TryGetValue(stateType, out StateEntry? stateEntry) ? stateEntry.GetInitialization() : null;

  public void SetState(IState newState)
  {
    if (Entries.TryGetValue(newState.GetType(), out StateEntry? stateEntry))
    {
      stateEntry.Commit(newState);
    }
  }

  public void Commit(Type stateType, IState state, CancellationToken cancellationToken)
  {
    if (!Entries[stateType].Commit(state, cancellationToken: cancellationToken)) throw new OperationCanceledException(cancellationToken);
  }

  public bool TryRollback(Type stateType, IState expectedState, IState originalState) =>
    Entries.TryGetValue(stateType, out StateEntry? stateEntry) && stateEntry.Commit(originalState, expectedState);

  public void RemoveState<TState>() where TState : IState
  {
    if (Entries.TryGetValue(typeof(TState), out StateEntry? stateEntry))
    {
      stateEntry.Remove();
    }
  }

  public void Reset()
  {
    List<Exception>? exceptions = null;
    foreach (StateEntry stateEntry in Entries.Values)
    {
      try
      {
        stateEntry.Remove();
      }
      catch (Exception exception)
      {
        (exceptions ??= []).Add(exception);
      }
    }

    if (exceptions is not null) throw new AggregateException(exceptions);
  }

  public void Dispose()
  {
    if (Interlocked.Exchange(ref Disposed, 1) == 0) Reset();
  }

  private sealed class StateEntry(ILogger logger)
  {
    private readonly object Gate = new();
    private IState? LiveState;
    private IState? PreviousState;
    private Task? Initialization;
    private CancellationTokenSource? CancellationTokenSource;

    public (IState State, CancellationToken Token) GetOrCreate(Store store, Type stateType)
    {
      lock (Gate)
      {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref store.Disposed) != 0, store);
        if (LiveState is not null)
        {
          logger.LogDebug(EventIds.Store_GetStateEventId, "State of type ({typeName}) exists with Guid: {state_Guid}", stateType.FullName, LiveState.Guid);
          return (LiveState, CancellationTokenSource!.Token);
        }

        logger.LogDebug(EventIds.Store_CreateStateEventId, "Creating State of type: {typeName}", stateType.FullName);
        IState state = (IState)store.ServiceProvider.GetRequiredService(stateType);
        CancellationTokenSource cancellationTokenSource = new();
        try
        {
          state.Sender = store.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
          if (state is IStateLifetime stateLifetime) stateLifetime.Attach(cancellationTokenSource);
          state.Initialize();
        }
        catch
        {
          Release(state, cancellationTokenSource);
          throw;
        }

        CancellationTokenSource = cancellationTokenSource;
        LiveState = state;
        CancellationToken cancellationToken = cancellationTokenSource.Token;
        Task publication = store.PublishInitialization(new StateInitializedNotification(stateType));
        if (ReferenceEquals(CancellationTokenSource, cancellationTokenSource)) Initialization = publication;
        return (state, cancellationToken);
      }
    }

    public Task? GetInitialization()
    {
      lock (Gate) return Initialization;
    }

    public IState? GetLive()
    {
      lock (Gate) return LiveState;
    }

    public IState? GetPrevious()
    {
      lock (Gate) return PreviousState;
    }

    public bool Commit(IState state, IState? expectedState = null, CancellationToken cancellationToken = default)
    {
      lock (Gate)
      {
        if (LiveState is null || (cancellationToken.CanBeCanceled && cancellationToken != CancellationTokenSource!.Token))
        {
          logger.LogDebug("State was removed while processing. Type:{typeName}", state.GetType().FullName);
          return false;
        }

        if (expectedState is not null && !ReferenceEquals(LiveState, expectedState)) return false;
        logger.LogDebug(EventIds.Store_SetStateEventId, "Assigning State. Type:{typeName}, Guid:{stateGuid}", state.GetType().FullName, state.Guid);
        if (state is IStateLifetime stateLifetime) stateLifetime.Attach(CancellationTokenSource!);
        PreviousState = LiveState;
        LiveState = state;
        return true;
      }
    }

    public void Remove()
    {
      IState state;
      CancellationTokenSource cancellationTokenSource;
      lock (Gate)
      {
        if (LiveState is null) return;
        state = LiveState;
        logger.LogDebug(EventIds.Store_RemoveStateEventId, "{Timestamp:O} Removing State: {TypeName}", DateTime.UtcNow, state.GetType().FullName);
        cancellationTokenSource = CancellationTokenSource!;
        LiveState = null;
        CancellationTokenSource = null;
        PreviousState = null;
        Initialization = null;
      }

      Release(state, cancellationTokenSource);
    }

    private static void Release(IState state, CancellationTokenSource cancellationTokenSource)
    {
      using (cancellationTokenSource)
      using (state as IDisposable)
      {
        cancellationTokenSource.Cancel();
        state.CancelOperations();
      }
    }
  }

  private async Task PublishInitialization(StateInitializedNotification stateInitializedNotification)
  {
    try
    {
      await Publisher.Publish(stateInitializedNotification);
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Error occurred while publishing state initialization notification.");
    }
  }
}
