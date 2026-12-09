#region Purpose
// Selects the Action, State, Diff, or Manifest tab.
#endregion

#region Design
// Page-local presentation. Does not touch InspectorLog. Unknown values are ignored so a bad dispatch
// cannot blank the pane.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SetDetailTabActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string tab)
      {
        Tab = tab ?? "";
      }

      public string Tab { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if
        (
          action.Tab == DetailTabAction
          || action.Tab == DetailTabState
          || action.Tab == DetailTabDiff
          || action.Tab == DetailTabManifest
        )
        {
          InspectorState.DetailTab = action.Tab;
        }

        return default;
      }
    }
  }
}
