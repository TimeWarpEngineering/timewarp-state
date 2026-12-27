#region Purpose
// After an action is handled, re-render components subscribed to the enclosing state unless suppressed.
#endregion

#region Design
// [SuppressRender] is cached per closed generic. Distinct from IInternalAction: Start/Complete
// processing must still re-render ActionTracking UI.

// Pipeline behavior that re-renders the subscribers of the enclosing state after an action is handled.
// Woven by [assembly: MediatorBehavior] in the TimeWarp.State.Blazor assembly marker; closes only onto IAction requests.
// Public (not internal): the consuming host's generated mediator resolves the closed behavior type by name.
#endregion

namespace TimeWarp.Features.RenderSubscriptions;

public sealed class RenderSubscriptionsPostProcessor<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull, IAction
{
  private static readonly bool SuppressRender =
    typeof(TRequest).IsDefined(typeof(SuppressRenderAttribute), inherit: true);

  private readonly ILogger Logger;
  private readonly Subscriptions Subscriptions;

  public RenderSubscriptionsPostProcessor
  (
    ILogger<RenderSubscriptionsPostProcessor<TRequest, TResponse>> logger,
    Subscriptions subscriptions
  )
  {
    Logger = logger;
    Subscriptions = subscriptions;
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    TResponse response = await next(request, cancellationToken);

    Type requestType = typeof(TRequest);

    try
    {
      if (SuppressRender)
      {
        Logger.LogDebug
        (
          EventIds.RenderSubscriptionsPostProcessor_SkippedReRenderEventId,
          "Skipped re-rendering subscribers for action: {ActionType}",
          requestType.FullName
        );
      }
      else
      {
        Subscriptions.ReRenderSubscribers(requestType.GetEnclosingStateType());
      }
    }
    catch (Exception exception)
    {
      Logger.LogError
      (
        EventIds.RenderSubscriptionsPostProcessor_ExceptionEventId,
        exception,
        "Error re-rendering subscriptions"
      );
    }

    return response;
  }
}
