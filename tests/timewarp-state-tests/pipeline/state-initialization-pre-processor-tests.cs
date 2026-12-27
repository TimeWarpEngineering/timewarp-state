#region Purpose
// StateInitializationPreProcessor creates the state and waits for initialization.
#endregion

#region Design
// The lookup store verifies creation precedes the initialization lookup.
#endregion

namespace StateInitializationPreProcessor_;

public class Should_
{
  public async Task Pass_Through_When_No_Initialization_Task_Is_Registered()
  {
    LookupStore lookupStore = new();
    StateInitializationPreProcessor<ProbeState.TickAction, int> stateInitializationPreProcessor = Create(lookupStore);
    int nextCalls = 0;

    int result = await stateInitializationPreProcessor.Handle
    (
      new ProbeState.TickAction(),
      (_, _) =>
      {
        nextCalls++;
        return new ValueTask<int>(7);
      },
      CancellationToken.None
    );

    result.ShouldBe(7);
    nextCalls.ShouldBe(1);
    lookupStore.FindCalls.ShouldBe(1);
  }

  public async Task Wait_For_The_Initialization_Task_Before_Next()
  {
    TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    LookupStore lookupStore = new() { InitializationTask = taskCompletionSource.Task };
    StateInitializationPreProcessor<ProbeState.TickAction, int> stateInitializationPreProcessor = Create(lookupStore);
    int nextCalls = 0;

    ValueTask<int> pending = stateInitializationPreProcessor.Handle
    (
      new ProbeState.TickAction(),
      (_, _) =>
      {
        nextCalls++;
        return new ValueTask<int>(3);
      },
      CancellationToken.None
    );

    nextCalls.ShouldBe(0);
    pending.IsCompleted.ShouldBeFalse();

    taskCompletionSource.SetResult();
    int result = await pending;

    result.ShouldBe(3);
    nextCalls.ShouldBe(1);
  }

  public async Task Rethrow_When_Initialization_Fails()
  {
    TaskCompletionSource taskCompletionSource = new();
    taskCompletionSource.SetException(new InvalidOperationException("load failed"));
    LookupStore lookupStore = new() { InitializationTask = taskCompletionSource.Task };
    StateInitializationPreProcessor<ProbeState.TickAction, int> stateInitializationPreProcessor = Create(lookupStore);
    int nextCalls = 0;

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await stateInitializationPreProcessor.Handle
      (
        new ProbeState.TickAction(),
        (_, _) =>
        {
          nextCalls++;
          return new ValueTask<int>(0);
        },
        CancellationToken.None
      )
    );

    invalidOperationException.Message.ShouldBe("load failed");
    nextCalls.ShouldBe(0);
  }

  private static StateInitializationPreProcessor<ProbeState.TickAction, int> Create(LookupStore lookupStore) =>
    new(lookupStore, NullLogger<StateInitializationPreProcessor<ProbeState.TickAction, int>>.Instance);

  private sealed class ProbeState : State<ProbeState>, ICloneable
  {
    public override void Initialize() { }

    public object Clone() => new ProbeState();

    public sealed class TickAction : IAction;
  }

  private sealed class LookupStore : IStore
  {
    public Task? InitializationTask { get; init; }

    public int FindCalls { get; private set; }

    public Guid Guid => Guid.Empty;

    public Task? FindInitializationTask(Type stateType)
    {
      Created.ShouldBeTrue();
      FindCalls++;
      stateType.ShouldBe(typeof(ProbeState));
      return InitializationTask;
    }

    public TState GetState<TState>() where TState : IState => throw new NotSupportedException();

    public TState? GetPreviousState<TState>() where TState : IState => throw new NotSupportedException();

    private bool Created;

    public IState? FindState(Type stateType) => throw new NotSupportedException();

    public IState GetState(Type stateType)
    {
      stateType.ShouldBe(typeof(ProbeState));
      Created = true;
      return new ProbeState();
    }

    public (IState State, CancellationToken Token) GetForDispatch(Type stateType) => (GetState(stateType), default);

    public void Commit(Type stateType, IState state, CancellationToken cancellationToken) => throw new NotSupportedException();

    public bool TryRollback(Type stateType, IState expectedState, IState originalState) => throw new NotSupportedException();

    public void SetState(IState newState) => throw new NotSupportedException();

    public void RemoveState<TState>() where TState : IState => throw new NotSupportedException();

    public void Reset() => throw new NotSupportedException();

    public Task WaitForInitializationAsync<TState>() where TState : IState => throw new NotSupportedException();
  }
}
