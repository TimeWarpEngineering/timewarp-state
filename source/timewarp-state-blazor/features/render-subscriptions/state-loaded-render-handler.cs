#region Purpose
// Refresh components that already display a state loaded from storage.
#endregion

#region Design
// Loads bypass the action pipeline. Use the same subscription filters as action renders.
#endregion

namespace TimeWarp.Features.RenderSubscriptions;

public sealed class StateLoadedRenderHandler(Subscriptions subscriptions) : INotificationHandler<StateLoadedNotification>
{
  public ValueTask Handle(StateLoadedNotification notification, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(notification);
    subscriptions.ReRenderSubscribers(notification.StateType);
    return ValueTask.CompletedTask;
  }
}
