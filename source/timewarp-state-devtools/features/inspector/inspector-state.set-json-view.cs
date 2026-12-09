#region Purpose
// Selects Tree or Raw for the state panel.
#endregion

#region Design
// Page-local presentation. Does not touch InspectorLog.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SetJsonViewActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string view)
      {
        View = view ?? "";
      }

      public string View { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (action.View == JsonViewTree || action.View == JsonViewRaw)
        {
          InspectorState.JsonView = action.View;
        }

        return default;
      }
    }
  }
}
