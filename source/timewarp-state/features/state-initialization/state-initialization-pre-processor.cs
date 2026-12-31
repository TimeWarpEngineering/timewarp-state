#region Purpose
// ClientPipeline behavior that waits for the enclosing state's initialization task, such as a persistence load,
// before the action is handled.
#endregion

#region Design
// Create the state before looking up its publication task, even on the first dispatch.
// The store logs publication failures. Persistence decides whether saving is safe.
#endregion

namespace TimeWarp.State;

public sealed class StateInitializationPreProcessor<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
  where TMessage : notnull, IAction
{
  private readonly IStore Store;
  private readonly ILogger<StateInitializationPreProcessor<TMessage, TResponse>> Logger;

  public StateInitializationPreProcessor(IStore store, ILogger<StateInitializationPreProcessor<TMessage, TResponse>>? logger = null)
  {
    Store = store;
    Logger = logger ?? NullLogger<StateInitializationPreProcessor<TMessage, TResponse>>.Instance;
  }

  public async ValueTask<TResponse> Handle
  (
    TMessage message,
    MessageHandlerDelegate<TMessage, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    Type enclosingStateType = typeof(TMessage).GetEnclosingStateType();
    string typeName = enclosingStateType.FullName ?? throw new InvalidOperationException();

    CancellationToken lifetimeCancellationToken = Store.GetForDispatch(enclosingStateType).Token;
    Task? initializationTask = Store.FindInitializationTask(enclosingStateType);
    if (initializationTask is not null)
    {
      Logger.LogTrace
      (
        EventIds.StateInitializationPreProcessor_WaitingEventId,
        "Waiting for state initialization to complete. State type: {StateType}",
        typeName
      );

      await initializationTask;

      Logger.LogTrace
      (
        EventIds.StateInitializationPreProcessor_CompletedEventId,
        "State initialization completed. State type: {StateType}",
        typeName
      );
    }

    lifetimeCancellationToken.ThrowIfCancellationRequested();
    return await next(message, cancellationToken);
  }
}
