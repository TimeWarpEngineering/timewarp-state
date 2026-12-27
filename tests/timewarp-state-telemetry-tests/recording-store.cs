#region Purpose
// IStore double for telemetry tests that counts FindState calls.
#endregion

#region Design
// Holds one current state and returns it for any type. FindStateCallCount lets tests prove TelemetryBehavior does not
// read state when no listener or sampling is active.
#endregion

namespace TimeWarp.State.Telemetry.Tests;

internal sealed class RecordingStore : IStore
{
  public Guid Guid { get; } = Guid.NewGuid();
  public IState? CurrentState { get; set; }
  public int FindStateCallCount { get; private set; }
  public bool ThrowOnFindState { get; set; }

  public RecordingStore(IState currentState)
  {
    CurrentState = currentState;
  }

  public TState GetState<TState>() where TState : IState
  {
    return (TState)GetState(typeof(TState));
  }

  public TState? GetPreviousState<TState>() where TState : IState => default;

  public IState GetState(Type stateType) => throw new NotSupportedException();

  public IState? FindState(Type stateType)
  {
    FindStateCallCount++;
    if (ThrowOnFindState)
    {
      throw new InvalidOperationException("FindState failed");
    }

    return CurrentState;
  }

  public Task WaitForInitializationAsync<TState>() where TState : IState => Task.CompletedTask;

  public Task? FindInitializationTask(Type stateType) => null;

  public (IState State, CancellationToken Token) GetForDispatch(Type stateType) => throw new NotSupportedException();

  public void Commit(Type stateType, IState state, CancellationToken cancellationToken) => throw new NotSupportedException();

  public bool TryRollback(Type stateType, IState expectedState, IState originalState) => throw new NotSupportedException();

  public void SetState(IState newState)
  {
    CurrentState = newState;
  }

  public void RemoveState<TState>() where TState : IState => CurrentState = null;

  public void Reset() { }
}
