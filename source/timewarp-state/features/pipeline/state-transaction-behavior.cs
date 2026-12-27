#region Purpose
// Clone state before the handler runs; on failure, restore that clone only when it is the live state.
#endregion

#region Design
// Clone is outside the try; the catch is a handler failure, not a clone failure.
// ExceptionNotification is published with CancellationToken.None so a cancelled request token cannot skip reporting.
// OperationCanceledException rolls back when this action's clone is live, is not published, and is rethrown.
// Other handler exceptions are published and then rethrown only when TimeWarpStateOptions.RethrowHandlerExceptions is set.
// Otherwise Send returns the default response after rollback.
// Rollback uses ReferenceEquals against the clone this action installed. A different instance is a later action's
// committed clone, so the snapshot stays out of the store and the skip is logged. Actions are not serialized: a
// per-state lock can deadlock a handler that waits on work which re-enters that state, and WaitAsync does not
// remove that deadlock. In-place writes on the live clone are not a separate commit.

// Represents a pipeline behavior in TimeWarp.State that clones the current state before processing a request.
// This behavior ensures that the state can be reverted to its original form in case of an error during the request handling,
// unless a later action has already committed a newer clone of that state.
// A state that implements ICloneable is cloned with that method. Every other state is cloned with the
// delegate the clone source generator registered in TimeWarp.Features.Cloning.StateCloneRegistry.
// The clone does not block, so it stays safe on single-threaded browser WebAssembly. This behavior is
// critical for maintaining application consistency and enables undo functionality.
// This behavior is part of the TimeWarp.State pipeline, intercepting actions (requests) to clone the relevant state before
// proceeding. If an action fails or is cancelled, and the store holds this action's clone, the behavior restores the
// pre-action state. When the store holds a different instance, a concurrent action has committed a newer clone, the
// behavior leaves that state in place, and it logs the skipped rollback. It uses TimeWarp.Mediator's pipeline behavior feature to hook into the request handling
// process.
// The behavior is woven at compile time; TimeWarpStateOptions.UseStateTransactionBehavior turns it off at runtime.
// Analyzer will ensure the following. If IAction it has to be nested in a IState implementation.
// We don't clone the Sender, it is an injected service and not part of state.
// A newer clone belongs to a concurrent action. Restoring this snapshot would discard that commit.
// Cancellation must propagate so callers stop chaining work. Handler exceptions propagate only
// when the host opts in; the default keeps Send from faulting after ExceptionNotification.
// It can be null, but we don't care since TimeWarp.Mediator handles null values gracefully.
#endregion

namespace TimeWarp.Features.StateTransactions;

public sealed class StateTransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull, IAction
{
  private readonly ILogger Logger;
  private readonly IPublisher<ClientPipeline> Publisher;
  private readonly IStore Store;
  private readonly bool Enabled;
  private readonly bool RethrowHandlerExceptions;

  public StateTransactionBehavior
  (
    ILogger<StateTransactionBehavior<TRequest, TResponse>> logger,
    IStore store,
    IPublisher<ClientPipeline> publisher,
    TimeWarpStateOptions timeWarpStateOptions
  )
  {
    Logger = logger;
    Store = store;
    Publisher = publisher;
    Enabled = timeWarpStateOptions.UseStateTransactionBehavior;
    RethrowHandlerExceptions = timeWarpStateOptions.RethrowHandlerExceptions;

    string className = typeof(StateTransactionBehavior<,>).GetSimpleName();

    Logger.LogDebug
    (
      EventIds.StateTransactionBehavior_ConstructingEventId,
      message: "constructing {ClassName}<{RequestType},{ResponseType}>",
      className,
      typeof(TRequest).Name,
      typeof(TResponse).Name
    );
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    if (!Enabled) return await next(request, cancellationToken);

    Type enclosingStateType = typeof(TRequest).GetEnclosingStateType();
    (IState originalState, CancellationToken entryCancellationToken) = Store is Store store
      ? store.GetForDispatch(enclosingStateType)
      : (Store.GetState(enclosingStateType), CancellationToken.None);
    using CancellationTokenSource? linkedCancellationTokenSource =
      entryCancellationToken.CanBeCanceled && cancellationToken.CanBeCanceled && entryCancellationToken != cancellationToken
      ? CancellationTokenSource.CreateLinkedTokenSource(entryCancellationToken, cancellationToken)
      : null;
    CancellationToken actionCancellationToken = linkedCancellationTokenSource?.Token
      ?? (entryCancellationToken.CanBeCanceled ? entryCancellationToken : cancellationToken);
    IState newState = originalState is ICloneable cloneable
      ? (IState)cloneable.Clone()
      : StateCloneRegistry.Clone(originalState);

    newState.Sender = originalState.Sender;

    if (newState.Guid == Guid.Empty)
    {
      throw new InvalidCloneException(enclosingStateType, InvalidCloneException.Cause.EmptyGuid);
    }

    if (originalState.Guid == newState.Guid)
    {
      throw new InvalidCloneException(enclosingStateType, InvalidCloneException.Cause.EqualGuid);
    }

    Logger.LogDebug
    (
      EventIds.StateTransactionBehavior_CloningEventId,
      message: "Cloned State of type {declaringType} originalState.Guid:{originalState_Guid} newState.Guid:{newState_Guid}",
      enclosingStateType,
      originalState.Guid,
      newState.Guid
    );

    if (Store is Store realStore)
    {
      realStore.Commit(enclosingStateType, newState, entryCancellationToken);
    }
    else
    {
      Store.SetState(newState);
    }

    try
    {
      TResponse response = await next(request, actionCancellationToken);
      return response;
    }
    catch (Exception exception)
    {
      bool isCancellation = exception is OperationCanceledException;

      if (!isCancellation)
      {
        Logger.LogWarning
        (
          EventIds.StateTransactionBehavior_ExceptionEventId,
          exception,
          message: "Error handling action. Type:{enclosingStateType}",
          enclosingStateType
        );
      }

      if (TryRollback(enclosingStateType, newState, originalState))
      {
        Logger.LogInformation
        (
          EventIds.StateTransactionBehavior_RestoringEventId,
          message: "Restored State of type: {enclosingStateType}",
          enclosingStateType
        );
      }
      else
      {
        Logger.LogWarning
        (
          EventIds.StateTransactionBehavior_ConcurrentAdvanceEventId,
          message: "Skipping rollback because a concurrent action advanced the state. Type:{enclosingStateType}",
          enclosingStateType
        );
      }

      if (!isCancellation)
      {
        ExceptionNotification exceptionNotification = new
        (
          requestName: nameof(StateTransactionBehavior<TRequest, TResponse>),
          exception: exception
        );

        await Publisher.Publish(exceptionNotification, CancellationToken.None);
      }

      if (isCancellation || RethrowHandlerExceptions)
      {
        throw;
      }

      return default!;
    }
  }

  private bool TryRollback(Type stateType, IState expectedState, IState originalState)
  {
    if (Store is Store store) return store.TryRollback(stateType, expectedState, originalState);
    if (!ReferenceEquals(Store.GetState(stateType), expectedState)) return false;
    Store.SetState(originalState);
    return true;
  }
}
