#region Purpose
// Tracks [TrackAction] user actions in ActionTrackingState; skips IInternalAction bookkeeping sends.
#endregion

#region Design
// IsInternal / IsTracked are cached per closed generic. IInternalAction replaces the former
// EnsureNotType list for StartProcessing / CompleteProcessing so a forgotten exclusion skips
// tracking instead of throwing. Re-entrant start/complete sends stay on ClientPipeline.
// CompleteProcessing uses CancellationToken.None so a cancelled request cannot leave IsActive stuck.

// Pipeline behavior that tracks [TrackAction] actions in ActionTrackingState.
// Opt-in: the host declares [assembly: MediatorBehavior(typeof(ActiveActionBehavior<,>), order: ..., Scope = typeof(ClientPipeline))].
// Re-entrant sends (start/complete tracking) stay on the ClientPipeline.
// IInternalAction requests skip tracking even when they also carry [TrackAction].
// If an exception is thrown, we still want to complete the tracking
#endregion

namespace TimeWarp.Features.ActionTracking;

using static ActionTrackingState;

public class ActiveActionBehavior<TAction, TResponse> : IPipelineBehavior<TAction, TResponse>
  where TAction : notnull, IAction
{
  private static readonly bool IsInternal = typeof(IInternalAction).IsAssignableFrom(typeof(TAction));
  private static readonly bool IsTracked = typeof(TAction).IsDefined(typeof(TrackActionAttribute), false);
  private readonly ILogger Logger;
  private readonly ISender<ClientPipeline> Sender;
  public ActiveActionBehavior(ISender<ClientPipeline> sender, ILogger<ActiveActionBehavior<TAction, TResponse>> logger)
  {
    Sender = sender;
    Logger = logger;
  }

  public async ValueTask<TResponse> Handle
  (
    TAction action,
    MessageHandlerDelegate<TAction, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    if (IsTracked && !IsInternal)
    {
      Logger.LogDebug
      (
        State.Plus.EventIds.ActionTrackingBehavior_StartTrackingEventId,
        "Start tracking Action of type {actionType}",
        action.GetType().FullName
      );
      StartProcessingActionSet.Action startAction = new(action);
      await Sender.Send(startAction, cancellationToken);
      
      Logger.LogDebug
      (
        State.Plus.EventIds.ActionTrackingBehavior_StartProcessingEventId,
        "Start processing Action of type {actionType}",
        action.GetType().FullName
      );

      TResponse? response; 
      try
      {
        response = await next(action, cancellationToken);
      }
      finally
      {
        Logger.LogDebug
        (
          State.Plus.EventIds.ActionTrackingBehavior_CompletedProcessingEventId,
          "Completed process Action of type {actionType}",
          action.GetType().FullName
        );
        
        try
        {
          CompleteProcessingActionSet.Action completionAction = new(action) { TrackingCancellationToken = startAction.TrackingCancellationToken };
          await Sender.Send(completionAction, CancellationToken.None);
          Logger.LogDebug
          (
            State.Plus.EventIds.ActionTrackingBehavior_CompletedTrackingEventId,
            "Completed tracking Action of type {actionType}",
            action.GetType().FullName
          );
        }
        catch (Exception exception)
        {
          Logger.LogError(exception, "Could not complete action tracking");
        }
      }

      return response;
    }
    else
    { 
      TResponse response = await next(action, cancellationToken);
      return response;
    }
  }
}
