#region Purpose
// CompleteProcessing action set: removes a finished action from ActionTrackingState's active list.
#endregion

#region Design
// An IInternalAction, so action tracking does not track its own bookkeeping. A missing action is logged with the
// current active list and then throws, to surface start/complete mismatches.

// Store resets change the lifetime token. Check it before removal in case the same action was started again.
#endregion

namespace TimeWarp.Features.ActionTracking;

public partial class ActionTrackingState
{
  public static class CompleteProcessingActionSet
  {
    public sealed class Action : IInternalAction
    {
      public IAction TheAction { get; }
      internal CancellationToken TrackingCancellationToken { get; init; }
      public Action(IAction theAction)
      {
        TheAction = theAction;
      }
    }
    
    public sealed class Handler : StateActionHandler<Action>
    {
      private readonly ILogger<Handler> Logger;
      public Handler(IStore store, ILogger<Handler> logger) : base(store)
      {
        Logger = logger;
      }
      private ActionTrackingState ActionTrackingState => Store.GetState<ActionTrackingState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ActionTrackingState actionTrackingState = ActionTrackingState;
        if (action.TrackingCancellationToken.CanBeCanceled && action.TrackingCancellationToken != actionTrackingState.CancellationToken) return default;

        bool wasRemoved = actionTrackingState.ActiveActionList.Remove(action.TheAction);
        if (wasRemoved) return default;

        Logger.LogDebug
          (message: "Action {action} was not found in the active action list.", action.TheAction.GetType().FullName);

        string activeActions = string.Join(", ", actionTrackingState.ActiveActionList.Select(activeAction => activeAction.GetType().FullName));

        Logger.LogDebug(message: "Active actions: {activeActions}", activeActions);

        throw new InvalidOperationException("Action was not found in the active action list.");
      }
    }
  }
}
