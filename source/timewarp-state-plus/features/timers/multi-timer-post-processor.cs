#region Purpose
// After each non-internal request, resets timers configured with ResetOnActivity.
#endregion

#region Design
// IInternalAction (including ResetTimersOnActivityActionSet.Action) skips the reset so the nested
// Sender.Send does not re-enter this behavior. Cached per closed generic.
// Do not inject TimerState; only Store.GetState assigns Sender. Direct send matches
// ActiveActionBehavior and forwards the request token.

// Pipeline behavior that resets the activity timers after every non-internal request.
// Opt-in: the host declares [assembly: MediatorBehavior(typeof(MultiTimerPostProcessor<,>), order: ..., Scope = typeof(ClientPipeline))].
// IInternalAction requests, including ResetTimersOnActivityActionSet.Action, skip the reset so the nested send does not recurse.
#endregion

namespace TimeWarp.State.Plus.Features.Timers;

using static TimerState;

public sealed class MultiTimerPostProcessor<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull
{
  private static readonly bool IsInternal = typeof(IInternalAction).IsAssignableFrom(typeof(TRequest));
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
    if (IsInternal)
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
