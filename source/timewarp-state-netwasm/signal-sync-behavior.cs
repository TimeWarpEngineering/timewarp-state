#region Purpose
// Refresh selectors after the transaction has committed or rolled back.
#endregion

#region Design
// Initialization runs at 200 and the transaction at 300. The finally also runs
// when the transaction propagates cancellation or a handler exception.
#endregion

[assembly: MediatorAssembly]
[assembly: MediatorScope(typeof(ClientPipeline))]
[assembly: MediatorBehavior(typeof(SignalSyncBehavior<,>), order: 250, Scope = typeof(ClientPipeline))]

namespace TimeWarp.State.NetWasm;

public sealed class SignalSyncBehavior<TRequest, TResponse>(StateSignals stateSignals)
  : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull, IAction
{
  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    try
    {
      return await next(request, cancellationToken);
    }
    finally
    {
      stateSignals.Reconcile();
    }
  }
}
