#region Purpose
// Announces that storage supplied a replacement for the state in the store.
#endregion

#region Design
// Core owns the notification so subscribers need no persistence package reference.
#endregion

namespace TimeWarp.State;

public sealed class StateLoadedNotification(Type stateType) : INotification
{
  public Type StateType { get; } = stateType;
}
