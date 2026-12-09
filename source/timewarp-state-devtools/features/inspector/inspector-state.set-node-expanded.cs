#region Purpose
// Records whether one JSON-tree path is expanded.
#endregion

#region Design
// The choice lives on InspectorState so a new log row re-renders without collapsing the tree.
// SetItem replaces the dictionary; the previous map stays with the transaction clone.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SetNodeExpandedActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string path, bool expanded)
      {
        Path = path ?? "";
        Expanded = expanded;
      }

      public string Path { get; }

      public bool Expanded { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (action.Path.Length == 0)
        {
          return default;
        }

        InspectorState.ExpandedNodes = InspectorState.ExpandedNodes.SetItem(action.Path, action.Expanded);
        return default;
      }
    }
  }
}
