#region Purpose
// ClientPipeline behavior that waits for the enclosing state's initialization task, such as a persistence load,
// before the action is handled.
#endregion

#region Design
// Looks up IStore.FindInitializationTask by the enclosing state type. With no task registered it passes
// straight through and does not create the state. Sealed, closes only onto IAction requests, and logs then
// rethrows initialization failures.

// Pipeline behavior that waits for the enclosing state's initialization (persistence load, etc.)
// to complete before an action is handled. Woven by [assembly: MediatorBehavior] in
// assembly-marker.cs; closes only onto IAction requests.
// Wait for the state initialization to complete before processing the action.
// FindInitializationTask does not create the state; the transaction behavior does that on the way in.
#endregion

namespace TimeWarp.State;

public sealed class StateInitializationPreProcessor<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
  where TMessage : notnull, IAction
{
  private readonly IStore Store;
  private readonly ILogger<StateInitializationPreProcessor<TMessage, TResponse>> Logger;

  public StateInitializationPreProcessor(IStore store, ILogger<StateInitializationPreProcessor<TMessage, TResponse>> logger)
  {
    Store = store;
    Logger = logger;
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

    Task? initializationTask = Store.FindInitializationTask(enclosingStateType);
    if (initializationTask is not null)
    {
      try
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
      catch (Exception exception)
      {
        Logger.LogError(exception, "Error occurred while waiting for state initialization.");
        throw;
      }
    }

    return await next(message, cancellationToken);
  }
}
