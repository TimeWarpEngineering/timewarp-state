#region Purpose
// Flips one JSON-tree node between open and closed.
#endregion

#region Design
// Reads IsNodeExpanded inside the handler so the tree's click only dispatches the path.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class ToggleNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string path)
      {
        Path = path ?? "";
      }

      public string Path { get; }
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

        bool expanded = InspectorState.IsNodeExpanded(action.Path);
        InspectorState.ExpandedNodes = InspectorState.ExpandedNodes.SetItem(action.Path, !expanded);
        return default;
      }
    }
  }
}
