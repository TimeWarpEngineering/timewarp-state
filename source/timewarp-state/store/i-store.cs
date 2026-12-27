#region Purpose
// Store contract: get, set, remove and reset states, previous states, and initialization wait.
#endregion

#region Design
// FindState returns the live instance or null and never creates a state.
// GetForDispatch reads the state and its lifetime token together. Commit rejects a token from
// a removed lifetime with OperationCanceledException. TryRollback restores the original only
// when the expected instance is still live, without creating a missing state.

// Ensures TState exists and returns the task that completes when its
// StateInitializedNotification has finished. The task is already completed when initialization
// finished earlier.
// Returns the initialization task for a state that has already been created, or null when it has not.
// Does not create the state.
#endregion

namespace TimeWarp.State;

public interface IStore
{
  Guid Guid { get; }

  TState GetState<TState>() where TState : IState;

  TState? GetPreviousState<TState>() where TState : IState;

  IState GetState(Type stateType);

  IState? FindState(Type stateType);

  (IState State, CancellationToken Token) GetForDispatch(Type stateType);

  void Commit(Type stateType, IState state, CancellationToken cancellationToken);

  bool TryRollback(Type stateType, IState expectedState, IState originalState);

  void SetState(IState newState);

  void RemoveState<TState>() where TState : IState;

  void Reset();

  Task WaitForInitializationAsync<TState>() where TState : IState;

  Task? FindInitializationTask(Type stateType);
}
