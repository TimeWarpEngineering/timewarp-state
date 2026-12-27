#region Purpose
// Reset activity timers after requests that count as user activity.
#endregion

#region Design
// Cache the decision per request type. Internal actions include the nested reset itself.
// INonActivityAction lets handlers send actions without extending the session.
// Do not inject TimerState. Only Store.GetState assigns Sender. Direct send matches
// ActiveActionBehavior and forwards the request token.
#endregion

namespace TimeWarp.State.Plus.Features.Timers;

using static TimerState;

public sealed class MultiTimerPostProcessor<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull
{
  private static readonly bool SkipReset =
    typeof(IInternalAction).IsAssignableFrom(typeof(TRequest)) ||
    typeof(INonActivityAction).IsAssignableFrom(typeof(TRequest));
  private readonly ILogger<MultiTimerPostProcessor<TRequest, TResponse>> Logger;
  private readonly ISender<ClientPipeline> Sender;

  public MultiTimerPostProcessor
  (
    ILogger<MultiTimerPostProcessor<TRequest, TResponse>> logger,
    ISender<ClientPipeline> sender
  )
  {
    Logger = logger;
    Sender = sender;
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    TResponse response = await next(request, cancellationToken);
    if (SkipReset)
    {
      return response;
    }

    Logger.LogDebug(EventIds.MultiTimerPostProcessor_ProcessingRequestEventId, message: "Processing request and checking timers");
    try
    {
      await Sender.Send(new ResetTimersOnActivityActionSet.Action(), cancellationToken);
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Could not reset activity timers");
    }
    return response;
  }
}
