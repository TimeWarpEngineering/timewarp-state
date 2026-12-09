#region Purpose
// Sets the action-log filter text.
#endregion

#region Design
// Page-local presentation. Does not touch InspectorLog.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SetFilterActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string filter)
      {
        Filter = filter ?? "";
      }

      public string Filter { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.Filter = action.Filter;
        return default;
      }
    }
  }
}
